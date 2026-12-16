using System;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>整片土層的一件文物輪廓視圖；可與其他文物共用覆土。盤心為原點，X／Z 為公尺。</summary>
    public sealed class DigSoilGrid
    {
        readonly bool[] artifactMask;
        readonly double[] soil;
        readonly int artifactCells;
        bool[] fastMask;
        bool[] coverMask;
        double[] artifactTops;
        internal void SetArtifactTops(double[] values) => artifactTops = values;
        double ArtifactTop(int index) => artifactTops == null ? (CoversArtifact(index) ? DigSoilProfile.ArtifactTop : DigSoilProfile.Bottom) : Math.Max(DigSoilProfile.Bottom, artifactTops[index]);
        public double SurfaceHeight(int index) => soil[index] <= .2 + 1e-9 ? DigSoilProfile.Bottom : Math.Max(DigSoilProfile.SoilHeight(soil[index], false), CoversArtifact(index) ? ArtifactTop(index) + .001 : DigSoilProfile.Bottom);
        /// <summary>蓋住文物所需的最低土面；外觀的邊坡可以削到這個高度，不會提早露出文物。</summary>
        internal double CoverHeight(int index) => ArtifactTop(index) + .001;
        bool[] hitMask;
        internal void SetHitMask(bool[] mask) => hitMask = mask;
        int[] areaWeights, visibleSamples;
        long totalWeight;
        internal void SetAreaWeights(int[] weights, int[] samples)
        {
            areaWeights = weights; visibleSamples = samples; totalWeight = 0;
            foreach (int weight in weights) totalWeight += weight;
        }

        public int Columns { get; }
        public int Rows { get; }
        public double Width { get; }
        public double Depth { get; }
        public int CellCount => soil.Length;
        public int BrushSteps { get; private set; }
        public int HeightRejectedCells { get; private set; }
        public int ChangedCells { get; private set; }

        public DigSoilGrid(int columns, int rows, double width, double depth, bool[] mask, double[] sharedSoil = null)
        {
            if (columns <= 0 || rows <= 0 || (long)columns * rows > 65536)
                throw new ArgumentOutOfRangeException(nameof(columns), "格子總數需介於 1 到 65536。 ");
            DigBrushSettings.RequirePositive(width, nameof(width));
            DigBrushSettings.RequirePositive(depth, nameof(depth));
            if (mask == null || mask.Length != columns * rows)
                throw new ArgumentException("文物輪廓必須對應每一格。", nameof(mask));
            artifactMask = (bool[])mask.Clone();
            foreach (bool covered in artifactMask) if (covered) artifactCells++;
            if (artifactCells == 0) throw new ArgumentException("文物輪廓不可為空。", nameof(mask));
            Columns = columns; Rows = rows; Width = width; Depth = depth;
            if (sharedSoil != null && sharedSoil.Length != mask.Length) throw new ArgumentException("共用土量尺寸不符。", nameof(sharedSoil));
            soil = sharedSoil ?? new double[mask.Length];
            Reset();
        }

        internal double[] SoilStorage => soil;
        internal bool SharesSoil(DigSoilGrid other) => ReferenceEquals(soil, other.soil);
        internal void SetFastMask(bool[] mask) => fastMask = mask;

        public void ArtifactBounds(out double x, out double z, out double width, out double depth)
        {
            double minX = Width, maxX = -Width, minZ = Depth, maxZ = -Depth;
            for (int i = 0; i < CellCount; i++) if (artifactMask[i])
            {
                double px = (i % Columns + .5) * Width / Columns - Width / 2;
                double pz = (i / Columns + .5) * Depth / Rows - Depth / 2;
                minX = Math.Min(minX, px); maxX = Math.Max(maxX, px);
                minZ = Math.Min(minZ, pz); maxZ = Math.Max(maxZ, pz);
            }
            x = (minX + maxX) / 2; z = (minZ + maxZ) / 2;
            width = maxX - minX + Width / Columns; depth = maxZ - minZ + Depth / Rows;
        }

        internal bool TouchesStroke(DigBrushSample from, DigBrushSample to, double hitScale)
        {
            ArtifactBounds(out double cx, out double cz, out double w, out double d);
            double dx = to.X - from.X, dz = to.Z - from.Z, length = dx * dx + dz * dz;
            if (length <= 1e-12) return false;
            for (int i = 0; i < CellCount; i++) if ((hitMask ?? artifactMask)[i])
            {
                double x = (i % Columns + .5) * Width / Columns - Width / 2;
                double z = (i / Columns + .5) * Depth / Rows - Depth / 2;
                if (hitMask == null && (Math.Abs(x - cx) > w * hitScale / 2 || Math.Abs(z - cz) > d * hitScale / 2)) continue;
                double t = Math.Max(0, Math.Min(1, ((x - from.X) * dx + (z - from.Z) * dz) / length));
                double ox = x - from.X - t * dx, oz = z - from.Z - t * dz;
                if (ox * ox + oz * oz <= to.Radius * to.Radius) return true;
            }
            return false;
        }

        public double GetSoil(int index) => soil[index];
        public bool IsArtifactCell(int index) => artifactMask[index];
        public bool CoversArtifact(int index) => (coverMask ?? artifactMask)[index];
        internal void SetCoverMask(bool[] mask) => coverMask = mask;

        /// <summary>輪廓內覆土剩餘不超過 20% 的格子，才列入露出面積。</summary>
        public double RevealedRatio
        {
            get
            {
                long count = 0;
                for (int i = 0; i < soil.Length; i++)
                    if (artifactMask[i] && soil[i] <= 0.2 + 1e-9) count += areaWeights == null ? 1 : areaWeights[i];
                return (double)count / (areaWeights == null ? artifactCells : totalWeight);
            }
        }

        public bool HasVisibleArtifact
        {
            get
            {
                for (int i = 0; i < soil.Length; i++)
                    if (artifactMask[i] && soil[i] <= 0.5 + 1e-9) return true;
                return false;
            }
        }

        public bool HasVisibleArtifactPixels(double opacity, int minimumSamples)
        {
            int visible = 0;
            for (int i = 0; i < soil.Length; i++)
                if (artifactMask[i] && soil[i] <= opacity + 1e-9)
                { visible += visibleSamples == null ? 1 : visibleSamples[i]; if (visible >= minimumSamples) return true; }
            return false;
        }

        public bool TryContactHeight(double x, double z, double radius, double tipHeight, out double height)
        {
            height = double.NegativeInfinity;
            if (!DigSoilProfile.AcceptsTipHeight(tipHeight)) return false;
            for (int i = 0; i < soil.Length; i++)
            {
                double dx = (i % Columns + .5) * Width / Columns - Width / 2 - x;
                double dz = (i / Columns + .5) * Depth / Rows - Depth / 2 - z;
                if (dx * dx + dz * dz <= radius * radius)
                    height = Math.Max(height, Math.Max(SurfaceHeight(i), ArtifactTop(i)));
            }
            // 當地土高只供深壓回饋。接觸資格使用固定作業區間，避免清掉一層便失聯。
            return !double.IsNegativeInfinity(height);
        }

        /// <summary>以刷頭圓形沿線段掃過格心，單一步驟每格只清一次；回傳是否經過文物輪廓。</summary>
        public bool Brush(double fromX, double fromZ, double toX, double toZ, double radius, double amount,
            double artifactEfficiency = 1, double hitScale = 1, double? fromHeight = null, double? toHeight = null)
        {
            RequireCoordinate(fromX); RequireCoordinate(fromZ);
            RequireCoordinate(toX); RequireCoordinate(toZ);
            DigBrushSettings.RequirePositive(radius, nameof(radius));
            DigBrushSettings.RequireNonNegative(amount, nameof(amount));
            double dx = toX - fromX, dz = toZ - fromZ;
            double lengthSquared = dx * dx + dz * dz;
            if (lengthSquared <= 1e-12 || amount == 0) return false;
            BrushSteps++;
            bool touchesArtifact = false;
            double extentX = 0, extentZ = 0;
            for (int i = 0; i < soil.Length; i++)
                if (artifactMask[i])
                {
                    extentX = Math.Max(extentX, Math.Abs((i % Columns + .5) * Width / Columns - Width / 2) + Width / Columns / 2);
                    extentZ = Math.Max(extentZ, Math.Abs((i / Columns + .5) * Depth / Rows - Depth / 2) + Depth / Rows / 2);
                }
            for (int row = 0; row < Rows; row++)
            for (int col = 0; col < Columns; col++)
            {
                double x = (col + 0.5) * Width / Columns - Width * 0.5;
                double z = (row + 0.5) * Depth / Rows - Depth * 0.5;
                double t = Math.Max(0, Math.Min(1, ((x - fromX) * dx + (z - fromZ) * dz) / lengthSquared));
                double offsetX = x - fromX - t * dx, offsetZ = z - fromZ - t * dz;
                if (offsetX * offsetX + offsetZ * offsetZ > radius * radius) continue;
                int index = row * Columns + col;
                if (fromHeight.HasValue && toHeight.HasValue)
                {
                    double h = fromHeight.Value + (toHeight.Value - fromHeight.Value) * t;
                    if (!DigSoilProfile.AcceptsTipHeight(h))
                    { HeightRejectedCells++; continue; }
                }
                touchesArtifact |= artifactMask[index] && Math.Abs(x) <= extentX * hitScale && Math.Abs(z) <= extentZ * hitScale;
                double next = Math.Max(0, soil[index] - amount * ((fastMask ?? artifactMask)[index] ? artifactEfficiency : 1));
                if (next < soil[index]) ChangedCells++;
                soil[index] = next;
            }
            return touchesArtifact;
        }

        public void Reset()
        {
            BrushSteps = HeightRejectedCells = ChangedCells = 0;
            for (int i = 0; i < soil.Length; i++) soil[i] = 1;
        }

        internal void Clear()
        {
            Array.Clear(soil, 0, soil.Length);
        }

        static void RequireCoordinate(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new ArgumentOutOfRangeException(nameof(value));
        }
    }
}

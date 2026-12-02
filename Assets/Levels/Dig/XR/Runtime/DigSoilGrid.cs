using System;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>一區土盤的等面積格子。座標以區域中心為原點，X／Z 為公尺。</summary>
    public sealed class DigSoilGrid
    {
        readonly bool[] artifactMask;
        readonly double[] soil;
        readonly int artifactCells;

        public int Columns { get; }
        public int Rows { get; }
        public double Width { get; }
        public double Depth { get; }
        public int CellCount => soil.Length;

        public DigSoilGrid(int columns, int rows, double width, double depth, bool[] mask)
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
            soil = new double[mask.Length];
            Reset();
        }

        public double GetSoil(int index) => soil[index];
        public bool IsArtifactCell(int index) => artifactMask[index];

        /// <summary>輪廓內覆土剩餘不超過 20% 的格子，才列入露出面積。</summary>
        public double RevealedRatio
        {
            get
            {
                int count = 0;
                for (int i = 0; i < soil.Length; i++)
                    if (artifactMask[i] && soil[i] <= 0.2 + 1e-9) count++;
                return (double)count / artifactCells;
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

        /// <summary>以刷頭圓形沿線段掃過格心，單一步驟每格只清一次；回傳是否經過文物輪廓。</summary>
        public bool Brush(double fromX, double fromZ, double toX, double toZ, double radius, double amount)
        {
            RequireCoordinate(fromX); RequireCoordinate(fromZ);
            RequireCoordinate(toX); RequireCoordinate(toZ);
            DigBrushSettings.RequirePositive(radius, nameof(radius));
            DigBrushSettings.RequireNonNegative(amount, nameof(amount));
            double dx = toX - fromX, dz = toZ - fromZ;
            double lengthSquared = dx * dx + dz * dz;
            if (lengthSquared <= 1e-12 || amount == 0) return false;
            bool touchesArtifact = false;
            for (int row = 0; row < Rows; row++)
            for (int col = 0; col < Columns; col++)
            {
                double x = (col + 0.5) * Width / Columns - Width * 0.5;
                double z = (row + 0.5) * Depth / Rows - Depth * 0.5;
                double t = Math.Max(0, Math.Min(1, ((x - fromX) * dx + (z - fromZ) * dz) / lengthSquared));
                double offsetX = x - fromX - t * dx, offsetZ = z - fromZ - t * dz;
                if (offsetX * offsetX + offsetZ * offsetZ > radius * radius) continue;
                int index = row * Columns + col;
                touchesArtifact |= artifactMask[index];
                soil[index] = Math.Max(0, soil[index] - amount);
            }
            return touchesArtifact;
        }

        public void Reset()
        {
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

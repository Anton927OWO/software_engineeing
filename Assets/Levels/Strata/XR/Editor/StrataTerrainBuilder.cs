using System;
using System.Collections.Generic;
using UnityEngine;
using static XunJiYiDa.Levels.Strata.XR.Editor.StrataMeshUtility;

namespace XunJiYiDa.Levels.Strata.XR.Editor
{
    /// <summary>
    /// 階梯式探坑：四層土由前往後一階比一階高，每階的平面有一個凹坑放文物。
    /// 土色直接取自期中版地層插圖，前坡看得到該層的斷面。索引 0 是最上面的表土層。
    /// </summary>
    static class StrataTerrainBuilder
    {
        public const int Count = 4;
        public const float Width = .92f, Front = -.15f, StepDepth = .111f, StepHeight = .032f, LowestTop = .034f;
        const float Slope = .023f, HollowDepth = .016f, HollowX = .06f;
        static readonly Vector2 HollowRadius = new Vector2(.064f, .037f);
        const int TextureWidth = 2048, TextureHeight = 256;
        const int Columns = 170, SlopeRows = 7, TreadRows = 22;

        // 插圖中每一層的上下界（由下往上的比例），避開層與層之間的漸變。
        static readonly Vector2[] Bands =
        {
            new Vector2(1 - 222f / 926, 1), new Vector2(1 - 454f / 926, 1 - 228f / 926),
            new Vector2(1 - 660f / 926, 1 - 460f / 926), new Vector2(0, 1 - 676f / 926),
        };

        public static float Top(int layer) => LowestTop + (Count - 1 - layer) * StepHeight;
        static float Bottom(int layer) => layer == Count - 1 ? 0 : Top(layer + 1);
        static float Start(int layer) => Front + (Count - 1 - layer) * StepDepth;
        static float Back => Front + Count * StepDepth;

        /// <summary>凹坑底部中心，相對桌面。</summary>
        public static Vector3 Hollow(int layer)
            => new Vector3(HollowX, Top(layer) - HollowDepth + .001f, Start(layer) + Slope + .045f);

        /// <summary>前坡中央，用來放層名牌。</summary>
        public static Vector3 SlopeCentre(int layer, float x)
            => new Vector3(x, (Top(layer) + Bottom(layer)) * .5f, Start(layer) + Slope * .5f);

        /// <summary>前坡底、前坡頂、平面後緣；X 是深度、Y 是高度。</summary>
        public static Vector2[] Profile(int layer) => new[]
        {
            new Vector2(Start(layer), Bottom(layer)), new Vector2(Start(layer) + Slope, Top(layer)), new Vector2(Start(layer) + StepDepth, Top(layer)),
        };

        static float Wobble(int layer, float x)
            => Noise(x * 9, layer * 7.3f) * .005f + Noise(x * 31, layer * 3.1f + 9) * .0018f;

        static float TreadHeight(int layer, float x, float z)
        {
            float height = Top(layer) + Noise(x * 14, z * 14 + layer * 5) * .0022f + Noise(x * 55, z * 55 + layer * 11) * .0009f;
            var centre = Hollow(layer);
            float dx = (x - centre.x) / HollowRadius.x, dz = (z - centre.z) / HollowRadius.y, angle = Mathf.Atan2(dz, dx);
            float d = Mathf.Sqrt(dx * dx + dz * dz) / (1 + Noise(Mathf.Cos(angle) * 1.6f + layer, Mathf.Sin(angle) * 1.6f) * .07f);
            height -= HollowDepth * Mathf.SmoothStep(0, 1, (1.10f - d) / .32f);
            float rim = (d - 1.2f) / .13f;
            return height + .0022f * Mathf.Exp(-rim * rim);
        }

        /// <summary>圍在凹坑邊緣的測量繩，標出文物要放的位置。四層都有，不洩漏答案。</summary>
        public static GameObject Rope(int layer)
        {
            const int steps = 72, around = 7; const float radius = .0022f;
            var centre = Hollow(layer); var points = new Vector3[steps];
            for (int i = 0; i < steps; i++)
            {
                float angle = i * Mathf.PI * 2 / steps;
                float x = centre.x + Mathf.Cos(angle) * HollowRadius.x * 1.2f, z = centre.z + Mathf.Sin(angle) * HollowRadius.y * 1.2f;
                points[i] = new Vector3(x, TreadHeight(layer, x, z) + radius * .8f, z);
            }
            var vertices = new List<Vector3>(); var uvs = new List<Vector2>(); var triangles = new List<int>();
            for (int i = 0; i < steps; i++)
            {
                var forward = (points[(i + 1) % steps] - points[(i + steps - 1) % steps]).normalized;
                var side = Vector3.Cross(Vector3.up, forward).normalized; var up = Vector3.Cross(forward, side);
                for (int j = 0; j < around; j++)
                {
                    // 截面沿著繩子扭轉，看起來像搓過的麻繩。
                    float angle = j * Mathf.PI * 2 / around + i * .55f, r = radius * (1 + .22f * Mathf.Cos(angle * 2));
                    vertices.Add(points[i] + (side * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * r); uvs.Add(Vector2.zero);
                }
            }
            for (int i = 0; i < steps; i++)
            for (int j = 0; j < around; j++)
            {
                int a = i * around, b = (i + 1) % steps * around, k = (j + 1) % around;
                Quad(triangles, a + j, a + k, b + k, b + j);
            }
            string name = "StrataRope_" + layer;
            return SavePrefab(name, SaveMesh(name, vertices, uvs, triangles), SaveMaterial("StrataRope", null, null, .05f, new Color(.95f, .89f, .72f)));
        }

        public static GameObject Build(int layer)
        {
            var band = LoadPixels("Assets/Levels/Strata/Art/StrataLayers.png", TextureWidth, TextureHeight, Bands[layer].x, Bands[layer].y);
            var detail = Detail(band, TextureWidth, TextureHeight, 14);
            var heights = new float[detail.Length];
            for (int i = 0; i < heights.Length; i++) heights[i] = detail[i] * .0032f;
            string name = "StrataLayer_" + layer;
            var material = SaveMaterial(name, SaveTexture(name + "_Surface", band, TextureWidth, TextureHeight, false),
                SaveNormals(name + "_Normal", heights, TextureWidth, TextureHeight, Width, .14f), .06f, Color.white);

            var vertices = new List<Vector3>(); var uvs = new List<Vector2>(); var triangles = new List<int>();
            Surface(layer, vertices, uvs, triangles);
            Walls(layer, vertices, uvs, triangles);
            new Debris(layer, band, vertices, uvs, triangles).Scatter();
            return SavePrefab(name, SaveMesh(name, vertices, uvs, triangles), material);
        }

        static void Surface(int layer, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
        {
            const int rows = SlopeRows + TreadRows, stride = Columns + 1;
            // 平面往後多延伸一點，藏到上一層的坡腳底下，不留縫隙。
            float end = layer == 0 ? Back : Start(layer - 1) + .012f;
            for (int row = 0; row <= rows; row++)
            for (int column = 0; column <= Columns; column++)
            {
                float x = (column / (float)Columns - .5f) * Width, start = Start(layer) + Wobble(layer, x), y, z, v;
                if (row <= SlopeRows)
                {
                    float t = row / (float)SlopeRows;
                    z = start + Slope * t;
                    y = Mathf.Lerp(Bottom(layer) - .004f, TreadHeight(layer, x, z) - .002f, Mathf.Pow(t, .85f));
                    z += Noise(x * 40, t * 3 + layer * 17) * .0028f * Mathf.Sin(t * Mathf.PI);
                    v = Mathf.Lerp(.02f, .40f, t);
                }
                else
                {
                    float t = (row - SlopeRows) / (float)TreadRows;
                    z = Mathf.Lerp(start + Slope, end, t);
                    y = TreadHeight(layer, x, z);
                    v = Mathf.Lerp(.40f, .98f, t);
                }
                vertices.Add(new Vector3(x, y, z)); uvs.Add(new Vector2(column / (float)Columns, v));
            }
            for (int row = 0; row < rows; row++)
            for (int column = 0; column < Columns; column++)
            {
                int a = row * stride + column;
                Quad(triangles, a, a + stride, a + stride + 1, a + 1);
            }
        }

        /// <summary>左右與背面的斷面，從側面看也是一層疊一層。</summary>
        static void Walls(int layer, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
        {
            float top = Top(layer), bottom = Bottom(layer);
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * Width * .5f, start = Start(layer) + Wobble(layer, x);
                var points = new List<Vector2> { new Vector2(start, bottom), new Vector2(start + Slope * .5f, Mathf.Lerp(bottom, top, .55f)) };
                for (float z = start + Slope; z < Back; z += .01f)
                    points.Add(new Vector2(z, layer == 0 || z < Start(layer - 1) ? TreadHeight(layer, x, z) : top));
                points.Add(new Vector2(Back, top));
                int first = vertices.Count;
                foreach (var point in points)
                foreach (float y in new[] { Mathf.Min(bottom, point.y), point.y })
                {
                    vertices.Add(new Vector3(x, y, point.x));
                    uvs.Add(new Vector2((point.x - Front) / Width, Mathf.Lerp(.05f, .95f, (y - bottom) / StepHeight)));
                }
                for (int i = 0; i < points.Count - 1; i++)
                {
                    int a = first + i * 2;
                    if (side > 0) Quad(triangles, a, a + 1, a + 3, a + 2); else Quad(triangles, a, a + 2, a + 3, a + 1);
                }
            }
            int b = vertices.Count;
            foreach (float x in new[] { -.5f, .5f })
            foreach (float y in new[] { bottom, top })
            { vertices.Add(new Vector3(x * Width, y, Back)); uvs.Add(new Vector2(x + .5f, y == bottom ? .05f : .95f)); }
            Quad(triangles, b, b + 2, b + 3, b + 1);
        }

        /// <summary>散落的小石頭；舊社文化層夾陶片碎屑，表土層露出樹根。顏色直接取插圖上的點。</summary>
        sealed class Debris
        {
            readonly int layer;
            readonly Color[] band;
            readonly List<Vector3> vertices;
            readonly List<Vector2> uvs;
            readonly List<int> triangles;
            readonly System.Random random;

            public Debris(int layer, Color[] band, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
            {
                this.layer = layer; this.band = band; this.vertices = vertices; this.uvs = uvs; this.triangles = triangles;
                random = new System.Random(40 + layer);
            }

            float Next(float min, float max) => min + (float)random.NextDouble() * (max - min);

            /// <summary>在插圖上隨機試幾點，挑分數最高的顏色。</summary>
            Vector2 Pick(Func<Color, float> score)
            {
                float best = float.MinValue; var uv = Vector2.zero;
                for (int i = 0; i < 60; i++)
                {
                    int x = random.Next(TextureWidth), y = random.Next(TextureHeight);
                    float value = score(band[y * TextureWidth + x]);
                    if (value <= best) continue;
                    best = value; uv = new Vector2((x + .5f) / TextureWidth, (y + .5f) / TextureHeight);
                }
                return uv;
            }

            public void Scatter()
            {
                var centre = Hollow(layer);
                for (int i = 0; i < 34; i++)
                {
                    float x = Next(-.44f, .44f), z = Start(layer) + Slope + Next(.006f, StepDepth - Slope - .012f);
                    if (Mathf.Abs(x - centre.x) < HollowRadius.x * 1.35f && Mathf.Abs(z - centre.z) < HollowRadius.y * 1.35f) continue;
                    bool sherd = layer == 2 && i % 3 == 0;
                    float size = sherd ? Next(.005f, .009f) : Next(.002f, layer == 3 ? .0045f : .006f);
                    Rock(new Vector3(x, TreadHeight(layer, x, z), z), new Vector3(size, size * (sherd ? .3f : .62f), size * Next(.65f, 1)),
                        Quaternion.Euler(Next(-18, 18), Next(0, 360), Next(-18, 18)), sherd ? Pick(c => c.r - c.g) : Pick(c => c.grayscale));
                }
                if (layer == 0)
                    for (int i = 0; i < 13; i++) Root();
            }

            void Rock(Vector3 position, Vector3 size, Quaternion rotation, Vector2 uv)
            {
                const int around = 7, rings = 4; int first = vertices.Count;
                for (int ring = 0; ring <= rings; ring++)
                for (int side = 0; side < around; side++)
                {
                    float polar = ring * Mathf.PI / rings, angle = side * Mathf.PI * 2 / around;
                    var p = new Vector3(Mathf.Sin(polar) * Mathf.Cos(angle), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(angle)) * Next(.82f, 1.1f);
                    vertices.Add(position + rotation * Vector3.Scale(p, size)); uvs.Add(uv);
                }
                Tube(first, rings, around);
            }

            void Root()
            {
                const int around = 5, steps = 6; int first = vertices.Count;
                float x = Next(-.44f, .44f), radius = Next(.0007f, .0015f), length = Next(.35f, .95f), drift = 0;
                var uv = Pick(c => c.grayscale);
                for (int step = 0; step <= steps; step++)
                {
                    float t = step / (float)steps * length;
                    drift += Next(-.0035f, .0035f);
                    float px = x + drift, r = radius * (1 - .75f * step / steps);
                    var centre = new Vector3(px, Mathf.Lerp(Top(0) + .0005f, Bottom(0) + .003f, t), Start(0) + Wobble(0, px) + Slope * (1 - t) - .0012f);
                    for (int side = 0; side < around; side++)
                    {
                        float angle = side * Mathf.PI * 2 / around;
                        vertices.Add(centre + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * r); uvs.Add(uv);
                    }
                }
                Tube(first, steps, around);
            }

            void Tube(int first, int rings, int around)
            {
                for (int ring = 0; ring < rings; ring++)
                for (int side = 0; side < around; side++)
                {
                    int next = (side + 1) % around, a = first + ring * around;
                    Quad(triangles, a + side, a + next, a + around + next, a + around + side);
                }
            }
        }
    }
}

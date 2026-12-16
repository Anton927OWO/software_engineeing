using System.Collections.Generic;
using UnityEngine;
using static XunJiYiDa.Levels.Strata.XR.Editor.StrataMeshUtility;

namespace XunJiYiDa.Levels.Strata.XR.Editor
{
    /// <summary>
    /// 待修的陶片：同一種紋飾做成缺了中段的左右兩片，加上剛好補進缺口的碎片。
    /// 紋路依期中版的三張紋飾圖重畫，凹槽是真的刻進模型；三塊碎片輪廓相同，只能靠紋路分辨。
    /// 索引 0 菱形紋、1 折線紋、2 平行線紋。
    /// </summary>
    static class StrataSherdBuilder
    {
        const float Length = .46f, Depth = .12f, Gap = .15f, Thickness = .012f, GrooveDepth = .0024f, Peak = .026f;
        const int TextureWidth = 2048, TextureHeight = 512, Rows = 48;

        /// <summary>碎片底部比整塊陶片的底部高多少；補進缺口時要對齊這個高度。</summary>
        public const float PieceLift = Peak - Thickness;

        public static void Build(int pattern, out GameObject display, out GameObject piece)
        {
            string name = "StrataSherd_" + pattern;
            var material = Surface(name, pattern);

            var builder = new SherdMesh(pattern, 0);
            builder.Add(-Length * .5f, -Gap * .5f, .0005f);
            builder.Add(Gap * .5f, Length * .5f, .0005f);
            display = builder.Save(name + "_Display", material);

            builder = new SherdMesh(pattern, PieceLift);
            builder.Add(-Gap * .5f, Gap * .5f, -.0005f);
            piece = builder.Save(name + "_Piece", material);
        }

        /// <summary>陶片是圓弧的器壁，中央最高。</summary>
        static float Arch(float s) => Peak - .28f * s * s;

        static float Line(float distance, float halfWidth) => Mathf.SmoothStep(0, 1, 1 - distance / halfWidth);

        /// <summary>1 是凹槽最深處，0 是器表。s 沿長邊、w 沿短邊，單位公尺。</summary>
        static float Groove(int pattern, float s, float w)
        {
            const float half = .039f, period = .075f, line = .0036f;
            float depth = Line(Mathf.Abs(Mathf.Abs(w) - .046f), line * .8f);
            if (Mathf.Abs(w) > half + .003f) return depth;
            float wave = Mathf.Abs(Mathf.Repeat(s, period) / period - .5f) * 2;
            if (pattern == 0)
            {
                // 一格格相連的斜方格，裡面再套兩圈。
                float d = wave + Mathf.Abs(w) / half; const float unit = half * .70f;
                depth = Mathf.Max(depth, Line(Mathf.Abs(d - 1) * unit, line), Line(Mathf.Abs(d - .64f) * unit, line), Line(Mathf.Abs(d - .28f) * unit, line));
            }
            else if (pattern == 1)
                for (int i = -1; i <= 1; i++) depth = Mathf.Max(depth, Line(Mathf.Abs(w - (wave - .5f) * .040f - i * .0135f) * .70f, line));
            else
                for (int i = 0; i < 4; i++) depth = Mathf.Max(depth, Line(Mathf.Abs(w - (i - 1.5f) * .0185f), line));
            return depth;
        }

        static Material Surface(string name, int pattern)
        {
            var heights = new float[TextureWidth * TextureHeight]; var pixels = new Color[heights.Length];
            for (int y = 0; y < TextureHeight; y++)
            for (int x = 0; x < TextureWidth; x++)
            {
                float s = ((x + .5f) / TextureWidth - .5f) * Length, w = ((y + .5f) / TextureHeight - .5f) * Depth;
                // 手工刻的線會微微抖動。
                float groove = Groove(pattern, s + Noise(s * 60, w * 60) * .0006f, w + Noise(s * 60 + 40, w * 60) * .0006f);
                float grain = Noise(s * 900, w * 900) * .5f + Noise(s * 320, w * 320) * .5f, stain = Noise(s * 26, w * 26);
                float pit = Mathf.SmoothStep(0, 1, (Noise(s * 210 + 17, w * 210) - .62f) * 6);
                int i = y * TextureWidth + x;
                heights[i] = -groove * GrooveDepth * .85f + grain * .00016f - pit * .0007f;
                var clay = Color.Lerp(new Color(.60f, .40f, .26f), new Color(.74f, .51f, .34f), .5f + stain * .42f);
                pixels[i] = clay * (1 + grain * .10f) * Mathf.Lerp(1, .44f, Mathf.Max(groove, pit * .7f));
            }
            return SaveMaterial(name, SaveTexture(name + "_Surface", pixels, TextureWidth, TextureHeight, false),
                SaveNormals(name + "_Normal", heights, TextureWidth, TextureHeight, Length, Depth), .10f, new Color(.90f, .84f, .80f));
        }

        sealed class SherdMesh
        {
            readonly int pattern;
            readonly float lift;
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector2> uvs = new List<Vector2>();
            readonly List<Vector3> normals = new List<Vector3>();
            readonly List<int> triangles = new List<int>();

            /// <param name="lift">把模型往下移多少，讓底部中央落在 y = 0。</param>
            public SherdMesh(int pattern, float lift) { this.pattern = pattern; this.lift = lift; }

            public GameObject Save(string name, Material material)
                => SavePrefab(name, SaveMesh(name, vertices, uvs, triangles, normals), material);

            /// <summary>左右斷口。缺口兩側和碎片用同一條曲線，補進去才會密合。</summary>
            static float Edge(float s, float w, float clearance)
            {
                float side = Mathf.Sign(s);
                if (Mathf.Abs(s) > Length * .45f) return s - side * .012f + Noise(w * 34, s * 10) * .010f + Noise(w * 110, s * 10) * .003f;
                return s + side * clearance + Noise(w * 60, side * 5) * .0042f + Noise(w * 190, side * 5) * .0014f;
            }

            public void Add(float left, float right, float clearance)
            {
                int columns = Mathf.RoundToInt((right - left) / .0026f), stride = columns + 1, first = vertices.Count;
                for (int face = 0; face < 2; face++)
                for (int row = 0; row <= Rows; row++)
                for (int column = 0; column <= columns; column++)
                {
                    float side = row / (float)Rows * 2 - 1, middle = side * Depth * .5f;
                    float s = Mathf.Lerp(Edge(left, middle, clearance), Edge(right, middle, clearance), column / (float)columns);
                    float w = side * (Depth * .5f - .003f + Noise(s * 38, side > 0 ? 3 : 8) * .0026f);
                    float y = Arch(s) - lift - (face == 0 ? GrooveDepth * Groove(pattern, s, w) : Thickness);
                    // 凹槽的明暗交給法線貼圖，網格法線只表示器壁的弧度，避免兩者重複。
                    var normal = new Vector3(.56f * s, 1, 0).normalized;
                    vertices.Add(new Vector3(s, y, w));
                    uvs.Add(new Vector2(s / Length + .5f, w / Depth + .5f));
                    normals.Add(face == 0 ? normal : -normal);
                }
                int back = first + stride * (Rows + 1);
                for (int row = 0; row < Rows; row++)
                for (int column = 0; column < columns; column++)
                {
                    int a = first + row * stride + column, b = back + row * stride + column;
                    Quad(triangles, a, a + stride, a + stride + 1, a + 1);
                    Quad(triangles, b, b + 1, b + stride + 1, b + stride);
                }
                for (int column = 0; column < columns; column++)
                {
                    Wall(column, column + 1);
                    Wall(Rows * stride + column + 1, Rows * stride + column);
                }
                for (int row = 0; row < Rows; row++)
                {
                    Wall((row + 1) * stride, row * stride);
                    Wall(row * stride + columns, (row + 1) * stride + columns);
                }

                void Wall(int from, int to)
                {
                    int w = vertices.Count;
                    Vector3 p0 = vertices[first + from], p1 = vertices[first + to], q0 = vertices[back + from], q1 = vertices[back + to];
                    var normal = Vector3.Cross(p0 - q0, p1 - q0).normalized;
                    // 斷面取最外側沒有刻紋的胎土，不會把凹槽拉成直條。
                    float v = uvs[first + from].y < .5f ? .02f : .95f, u0 = uvs[first + from].x, u1 = uvs[first + to].x;
                    if (Mathf.Abs(u1 - u0) < .002f) { u0 += uvs[first + from].y * .2f; u1 += uvs[first + to].y * .2f; }
                    Corner(q0, u0, v, normal); Corner(p0, u0, v + .03f, normal); Corner(p1, u1, v + .03f, normal); Corner(q1, u1, v, normal);
                    Quad(triangles, w, w + 1, w + 2, w + 3);
                }
            }

            void Corner(Vector3 position, float u, float v, Vector3 normal)
            { vertices.Add(position); uvs.Add(new Vector2(u, v)); normals.Add(normal); }
        }
    }
}

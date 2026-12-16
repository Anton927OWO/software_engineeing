using System.Collections.Generic;
using TrackingNIU.XR.Editor;
using UnityEngine;

namespace XunJiYiDa.Levels.Junting.XR.Editor
{
    /// <summary>
    /// 依終章的 2D 插圖（Finale/Sprites/Artifact_01.png）重做金鯉魚：彎月形的銅線編物，
    /// 一圈圈長髮夾狀的線從內緣垂到外緣，左端是線圈、右端是扇形尾片。
    /// +Y 是插圖正面，+Z 是插圖上方，底部在 y = 0。背面沒有圖可以參考，做成和正面相同。
    /// </summary>
    static class GoldenCarpBuilder
    {
        const string Folder = "Assets/Levels/Junting/XR/GeneratedModels/";
        const string Name = "GoldenCarpWeave";
        const float Size = .12f;
        const float WireRadius = .00052f;
        const int Loops = 84;

        // 由插圖描下來的座標，單位是插圖邊長的千分之一，原點在左上角。兩條線上同一個編號互相對應。
        static readonly Vector2[] Inner =
        {
            new Vector2(163, 298), new Vector2(205, 365), new Vector2(262, 432), new Vector2(325, 490), new Vector2(395, 535), new Vector2(470, 560),
            new Vector2(552, 566), new Vector2(630, 548), new Vector2(700, 505), new Vector2(762, 440), new Vector2(812, 365), new Vector2(846, 296),
        };
        static readonly Vector2[] Outer =
        {
            new Vector2(150, 345), new Vector2(152, 450), new Vector2(186, 540), new Vector2(252, 628), new Vector2(340, 700), new Vector2(440, 742),
            new Vector2(552, 755), new Vector2(664, 730), new Vector2(764, 672), new Vector2(842, 576), new Vector2(884, 462), new Vector2(888, 330),
        };

        sealed class Wires
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector2> Uvs = new List<Vector2>();
            public readonly List<int> Triangles = new List<int>();

            /// <summary>沿著 path 產生圓線。貼圖沿線重複，呈現兩股銅線扭在一起的紋路。</summary>
            public void Add(List<Vector3> path, float radius, int around, bool closed = false)
            {
                int first = Vertices.Count, count = path.Count; float length = 0;
                var side = Vector3.zero;
                for (int i = 0; i < count; i++)
                {
                    Vector3 before = path[closed ? (i + count - 1) % count : Mathf.Max(0, i - 1)], after = path[closed ? (i + 1) % count : Mathf.Min(count - 1, i + 1)];
                    var forward = (after - before).normalized;
                    if (i > 0) length += Vector3.Distance(path[i], path[i - 1]);
                    side = side == Vector3.zero ? Vector3.Cross(Mathf.Abs(forward.y) > .9f ? Vector3.right : Vector3.up, forward) : Vector3.ProjectOnPlane(side, forward);
                    side.Normalize();
                    var up = Vector3.Cross(forward, side);
                    for (int j = 0; j <= around; j++)
                    {
                        float angle = j * Mathf.PI * 2 / around;
                        Vertices.Add(path[i] + (side * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * radius);
                        Uvs.Add(new Vector2(length / (radius * 9), j / (float)around));
                    }
                }
                for (int i = 0; i < (closed ? count : count - 1); i++)
                for (int j = 0; j < around; j++)
                {
                    int a = first + i * (around + 1) + j, b = first + (i + 1) % count * (around + 1) + j;
                    foreach (int k in new[] { a, a + 1, b + 1, a, b + 1, b }) Triangles.Add(k);
                }
            }
        }

        public static GameObject Build()
        {
            var wires = new Wires(); var random = new System.Random(11);
            float Next(float min, float max) => min + (float)random.NextDouble() * (max - min);

            // 主體：每一圈從內緣出發，繞過外緣再回來，和左右兩圈互相壓疊。
            for (int loop = 0; loop < Loops; loop++)
            {
                float t = (loop + .5f) / Loops, width = 1.05f / Loops, sway = Next(-.25f, .25f) / Loops, reach = Next(.965f, 1.01f);
                var path = new List<Vector3>(); const int leg = 13, bend = 7;
                for (int i = 0; i <= leg; i++) path.Add(Leg(i / (float)leg, -1));
                for (int i = 1; i < bend; i++)
                {
                    // 外緣的圓弧。
                    float angle = i * Mathf.PI / bend;
                    path.Add(Surface(t + sway - Mathf.Cos(angle) * width * 1.1f, reach + Mathf.Sin(angle) * .045f, Mathf.Cos(angle) * .0007f));
                }
                for (int i = leg; i >= 0; i--) path.Add(Leg(i / (float)leg, 1));
                wires.Add(path, WireRadius, 6);

                Vector3 Leg(float depth, int side)
                {
                    // 靠近內緣有一道折彎，中段收攏，外緣張開。
                    float kink = Mathf.Exp(-Mathf.Pow((depth - .20f) / .07f, 2)) * .9f / Loops;
                    float spread = width * Mathf.Lerp(.42f, 1.1f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, .95f, depth))) + width * .35f * Mathf.Exp(-depth * 14);
                    return Surface(t + sway * depth + kink + side * spread, depth * reach, -side * .0007f * Mathf.Cos(depth * Mathf.PI * 3));
                }
            }

            // 內緣與外緣各有一條互扣的辮線，把每一圈串在一起。
            foreach (var (depth, turns, swing, radius) in new[] { (.0f, 74f, .0011f, WireRadius * 1.15f), (.055f, 74f, .0009f, WireRadius), (.955f, 66f, .0009f, WireRadius * .95f) })
                for (int strand = 0; strand < 2; strand++)
                {
                    var path = new List<Vector3>(); const int steps = 560;
                    for (int i = 0; i <= steps; i++)
                    {
                        float t = i / (float)steps, angle = t * turns * Mathf.PI * 2 + strand * Mathf.PI;
                        path.Add(Surface(t, depth + Mathf.Cos(angle) * swing / .022f, Mathf.Sin(angle) * swing));
                    }
                    wires.Add(path, radius, 5);
                }

            // 左端：兩股線往上擰成一束，頂端留一個小線圈。
            for (int strand = 0; strand < 2; strand++)
            {
                var path = new List<Vector3>();
                for (int i = 0; i <= 46; i++)
                {
                    float t = i / 46f, angle = t * Mathf.PI * 9 + strand * Mathf.PI;
                    path.Add(Lift(Plane(new Vector2(Mathf.Lerp(160, 162, t), Mathf.Lerp(330, 262, t))), Mathf.Sin(angle) * .0009f) + Vector3.right * (Mathf.Cos(angle) * .0009f));
                }
                wires.Add(path, WireRadius * 1.2f, 6);
            }
            wires.Add(Ring(new Vector2(162, 248), 8.5f, 17f, 0, 20), WireRadius * 1.25f, 6, true);

            // 右端：兩個相扣的線圈接著扇形尾片。
            wires.Add(Ring(new Vector2(866, 290), 15f, 21f, .0006f, 24), WireRadius * 1.15f, 6, true);
            wires.Add(Ring(new Vector2(878, 256), 13f, 18f, -.0006f, 22), WireRadius * 1.15f, 6, true);
            foreach (float offset in new[] { -7f, 0f, 7f })
            {
                var path = new List<Vector3>();
                for (int i = 0; i <= 12; i++)
                {
                    float t = i / 12f;
                    path.Add(Lift(Plane(Vector2.Lerp(new Vector2(886, 240), new Vector2(869 + offset, 198), t) + new Vector2(offset * .6f * Mathf.Sin(t * Mathf.PI), 0)), 0));
                }
                wires.Add(path, WireRadius * 1.5f, 6);
            }
            wires.Add(new List<Vector3> { Lift(Plane(new Vector2(856, 205)), .0006f), Lift(Plane(new Vector2(870, 199)), .0010f), Lift(Plane(new Vector2(885, 192)), .0006f) }, WireRadius * 1.7f, 7);
            Tail(wires);

            float low = float.MaxValue;
            foreach (var vertex in wires.Vertices) low = Mathf.Min(low, vertex.y);
            for (int i = 0; i < wires.Vertices.Count; i++) wires.Vertices[i] -= Vector3.up * low;

            Textures(out var colour, out var normal);
            var material = GeneratedModelUtility.SaveMaterial(Folder + Name, colour, normal, .58f, Color.white, .62f);
            return GeneratedModelUtility.SavePrefab(Folder + Name, GeneratedModelUtility.SaveMesh(Folder + Name, wires.Vertices, wires.Uvs, wires.Triangles), material);
        }

        static Vector3 Plane(Vector2 point) => new Vector3((point.x / 1024f - .5f) * Size, 0, (.5f - point.y / 1024f) * Size);

        /// <summary>整件略微彎曲，像垂掛在頸前的飾物，不是一張平板。</summary>
        static Vector3 Lift(Vector3 point, float height) { point.y = height - point.x * point.x * 1.6f; return point; }

        /// <summary>t 沿著彎月，depth 從內緣 0 到外緣 1；中段微微鼓起。</summary>
        static Vector3 Surface(float t, float depth, float height)
        {
            var inner = Along(Inner, t); var outer = Along(Outer, t);
            return Lift(Plane(Vector2.LerpUnclamped(inner, outer, depth)), height + .0032f * Mathf.Sin(Mathf.Clamp01(depth) * Mathf.PI));
        }

        static Vector2 Along(Vector2[] points, float t)
        {
            float x = Mathf.Clamp01(t) * (points.Length - 1); int i = Mathf.Min((int)x, points.Length - 2); x -= i;
            Vector2 a = points[Mathf.Max(0, i - 1)], b = points[i], c = points[i + 1], d = points[Mathf.Min(points.Length - 1, i + 2)];
            return .5f * (2 * b + (c - a) * x + (2 * a - 5 * b + 4 * c - d) * x * x + (3 * b - a - 3 * c + d) * x * x * x);
        }

        static List<Vector3> Ring(Vector2 centre, float width, float height, float lift, int steps)
        {
            var path = new List<Vector3>();
            for (int i = 0; i < steps; i++)
            {
                float angle = i * Mathf.PI * 2 / steps;
                path.Add(Lift(Plane(centre + new Vector2(Mathf.Cos(angle) * width, Mathf.Sin(angle) * height)), lift + Mathf.Sin(angle) * .0005f));
            }
            return path;
        }

        /// <summary>扇形尾片：有厚度的金屬片，四邊收圓。</summary>
        static void Tail(Wires wires)
        {
            Vector2[] corners = { new Vector2(859, 200), new Vector2(831, 172), new Vector2(884, 143), new Vector2(886, 192) };
            const int steps = 10; int first = wires.Vertices.Count;
            for (int face = 0; face < 2; face++)
            for (int y = 0; y <= steps; y++)
            for (int x = 0; x <= steps; x++)
            {
                float u = x / (float)steps, v = y / (float)steps;
                var point = Vector2.Lerp(Vector2.Lerp(corners[0], corners[1], v), Vector2.Lerp(corners[3], corners[2], v), u);
                float rim = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v)), thickness = .0011f * Mathf.Sqrt(Mathf.Clamp01(rim / .12f)) - .0003f * Mathf.SmoothStep(0, 1, (rim - .12f) / .12f);
                wires.Vertices.Add(Lift(Plane(point), face == 0 ? thickness : -thickness)); wires.Uvs.Add(new Vector2(u * .6f, v * .35f));
            }
            for (int face = 0; face < 2; face++)
            for (int y = 0; y < steps; y++)
            for (int x = 0; x < steps; x++)
            {
                int a = first + face * (steps + 1) * (steps + 1) + y * (steps + 1) + x, b = a + steps + 1;
                foreach (int k in face == 0 ? new[] { a, b, b + 1, a, b + 1, a + 1 } : new[] { a, b + 1, b, a, a + 1, b + 1 }) wires.Triangles.Add(k);
            }
        }

        /// <summary>兩股線斜向扭轉的小塊貼圖，可以沿線重複。凹處留著暗色的氧化痕跡。</summary>
        static void Textures(out Texture2D colour, out Texture2D normal)
        {
            const int size = 128; var pixels = new Color[size * size]; var heights = new float[pixels.Length];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size, strand = Mathf.Abs(Mathf.Sin((u + v * 2) * Mathf.PI));
                float stain = Mathf.PerlinNoise(8 + Mathf.Cos(u * Mathf.PI * 2) * 1.7f, 8 + Mathf.Sin(u * Mathf.PI * 2) * 1.7f + v * 2);
                heights[y * size + x] = Mathf.Sqrt(strand) * .00042f;
                pixels[y * size + x] = Color.Lerp(new Color(.36f, .20f, .06f), Color.Lerp(new Color(.92f, .62f, .20f), new Color(1f, .80f, .36f), stain), Mathf.SmoothStep(0, 1, strand * 1.9f));
            }
            colour = GeneratedModelUtility.SaveTexture(Folder + Name + "_Surface", pixels, size, size, false, TextureWrapMode.Repeat);
            normal = GeneratedModelUtility.SaveNormals(Folder + Name + "_Normal", heights, size, size, .0047f, .0033f, TextureWrapMode.Repeat);
        }
    }
}

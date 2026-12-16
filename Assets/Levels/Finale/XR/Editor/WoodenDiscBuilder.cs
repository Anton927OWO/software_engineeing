using System;
using System.Collections.Generic;
using System.IO;
using TrackingNIU.XR.Editor;
using UnityEngine;

namespace XunJiYiDa.Levels.Finale.XR.Editor
{
    /// <summary>
    /// 依終章的 2D 插圖（Finale/Sprites/Artifact_05.png）重做木質圓形雕板：
    /// 兩圈折線紋與外緣的刻痕都刻進網格，顏色直接使用插圖。
    /// +Y 是插圖正面，+Z 是插圖上方，底部在 y = 0。背面沒有圖可以參考，做成素面木板。
    /// </summary>
    static class WoodenDiscBuilder
    {
        const string Picture = "Assets/unity其中素材/Finale/Sprites/Artifact_05.png";
        const string Name = "WoodenDiscCarved";
        const int Segments = 374; // 17 與 22 的公倍數，兩圈折線的尖角都落在頂點上
        const float Radius = .052f;
        const float Thickness = .010f;

        // 由插圖量到的位置，單位是像素（插圖邊長 1024），原點在左上角。
        static readonly Vector2 Centre = new Vector2(524, 500);
        const float Edge = 338, Crop = 352;

        // 由中心往外的環；靠近凸起邊界的地方排得比較密。
        static readonly float[] Rings =
        {
            0, 14, 26, 36, 46, 56, 64, 72, 100, 130, 152, 160, 165, 169, 174, 181, 188, 195, 202, 209, 215, 219, 223,
            228, 234, 240, 245, 249, 254, 261, 268, 275, 282, 289, 294, 298, 303, 310, 317, 324, 330, 335, 338
        };

        public static GameObject Build()
        {
            string path = GeneratedModelUtility.ArtifactFolder + Name;
            Surface(path, out var colour, out var normal);
            var material = GeneratedModelUtility.SaveMaterial(path, colour, normal, .28f, Color.white);

            var vertices = new List<Vector3>(); var uvs = new List<Vector2>(); var triangles = new List<int>();
            int stride = Segments + 1;
            foreach (float ring in Rings)
                for (int i = 0; i <= Segments; i++)
                    Add(ring, i, Height(ring, i * Mathf.PI * 2 / Segments), ring);
            Strips(0, Rings.Length - 1);

            // 側邊收圓，最後接到素面的背面。
            int side = vertices.Count;
            float rim = Rings[Rings.Length - 1], top = Thickness - .0006f;
            foreach (var (radius, height, sample) in new[]
            {
                (rim, top, rim), (rim + 5, top - .0012f, rim - 4), (rim + 8, top - .0030f, rim - 9), (rim + 8, .0030f, rim - 22),
                (rim + 5, .0012f, rim - 28), (rim, .0003f, rim - 32)
            })
                for (int i = 0; i <= Segments; i++) Add(radius, i, height, sample);
            Strips(side, 5);

            int back = vertices.Count;
            foreach (float radius in new[] { rim, 0f })
                for (int i = 0; i <= Segments; i++)
                {
                    float angle = i * Mathf.PI * 2 / Segments;
                    vertices.Add(Point(radius, angle, radius > 0 ? .0003f : 0));
                    // 取中央素面的一小塊木紋，避開雕紋與方孔。
                    uvs.Add(Uv(new Vector2(95, 0) + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (radius / rim * 55)));
                }
            Strips(back, 1);

            return GeneratedModelUtility.SavePrefab(path, GeneratedModelUtility.SaveMesh(path, vertices, uvs, triangles), material);

            void Add(float radius, int i, float height, float sample)
            {
                float angle = i * Mathf.PI * 2 / Segments;
                vertices.Add(Point(radius, angle, height));
                uvs.Add(Uv(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * sample));
            }

            void Strips(int first, int count)
            {
                for (int ring = 0; ring < count; ring++)
                for (int i = 0; i < Segments; i++)
                {
                    int a = first + ring * stride + i, b = a + stride;
                    foreach (int k in new[] { a, b + 1, b, a, a + 1, b + 1 }) triangles.Add(k);
                }
            }
        }

        static Vector3 Point(float radius, float angle, float height)
            => new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius) * (Radius / Edge) + Vector3.up * height;

        static Vector2 Uv(Vector2 offset) => offset / (Crop * 2) + Vector2.one * .5f;

        /// <summary>正面的高度：中央圓面、內圈折線、凸環、外圈折線、帶刻痕的外緣。</summary>
        static float Height(float radius, float angle)
        {
            const float depth = .0026f;
            float fromTop = angle - Mathf.PI * .5f;
            float plateau = Mathf.Max(Band(radius, -1, 166), Mathf.Max(Band(radius, 220, 246), Band(radius, 296, 345)));
            float zigzag = Mathf.Max(Zigzag(radius, fromTop, 17, 168, 218), Zigzag(radius, fromTop, 22, 248, 298)) * .72f;
            float height = Thickness - depth + depth * Mathf.Max(plateau, zigzag);

            // 外緣一格一格的刻痕。
            float notch = Mathf.Pow(Mathf.Clamp01(Mathf.Cos(fromTop * 62) * .5f + .5f), 3) * Band(radius, 303, 328);
            height -= notch * .0009f;

            // 中央的長圓孔。
            float x = Mathf.Cos(angle) * radius, y = Mathf.Sin(angle) * radius - 6;
            float slot = new Vector2(x, Mathf.Max(0, Mathf.Abs(y) - 36)).magnitude;
            height -= Mathf.SmoothStep(1, 0, Mathf.InverseLerp(20, 30, slot)) * .0052f;
            return height - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(326, Edge, radius)) * .0006f;
        }

        static float Band(float radius, float from, float to)
            => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from - 5, from + 3, radius)) * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(to - 3, to + 5, radius));

        /// <summary>沿著圓周折返的凸線，正上方是一個朝外的尖角。</summary>
        static float Zigzag(float radius, float angle, int points, float inner, float outer)
        {
            float phase = Mathf.Repeat(angle / (Mathf.PI * 2) * points, 1), tip = Mathf.Abs(phase * 2 - 1);
            float ridge = Mathf.Lerp(inner, outer, tip), slope = (outer - inner) * 2 * points / (Mathf.PI * 2 * (inner + outer) * .5f);
            float distance = Mathf.Abs(radius - ridge) / Mathf.Sqrt(1 + slope * slope);
            return radius < inner - 4 || radius > outer + 4 ? 0 : Mathf.SmoothStep(1, 0, Mathf.InverseLerp(3, 11, distance));
        }

        /// <summary>裁出圓板的部分；輪廓外沿用邊緣的顏色，側面才不會取到插圖去背的雜色。</summary>
        static void Surface(string path, out Texture2D colour, out Texture2D normal)
        {
            const int size = 1024;
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!source.LoadImage(File.ReadAllBytes(Picture))) throw new InvalidOperationException("找不到插圖 " + Picture);
            var pixels = new Color[size * size]; var heights = new float[pixels.Length];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var offset = (new Vector2(x + .5f, y + .5f) / size - Vector2.one * .5f) * (Crop * 2);
                if (offset.magnitude > Edge - 4) offset = offset.normalized * (Edge - 4);
                var pixel = source.GetPixelBilinear((Centre.x + offset.x) / source.width, 1 - (Centre.y - offset.y) / source.height);
                pixel.a = 1;
                pixels[y * size + x] = pixel;
                heights[y * size + x] = pixel.grayscale * .0007f;
            }
            UnityEngine.Object.DestroyImmediate(source);
            float metres = Crop * 2 * Radius / Edge;
            colour = GeneratedModelUtility.SaveTexture(path + "_Surface", pixels, size, size, false);
            normal = GeneratedModelUtility.SaveNormals(path + "_Normal", heights, size, size, metres, metres);
        }
    }
}

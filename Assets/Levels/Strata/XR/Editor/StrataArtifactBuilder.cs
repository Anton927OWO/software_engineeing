using System;
using System.Collections.Generic;
using UnityEngine;
using static XunJiYiDa.Levels.Strata.XR.Editor.StrataMeshUtility;

namespace XunJiYiDa.Levels.Strata.XR.Editor
{
    /// <summary>
    /// 依期中版 2D 插圖做出三件文物的立體模型：輪廓與顏色取自插圖，厚度與起伏另外建模。
    /// 背面沒有圖可以參考，是推定外觀。+Y 是插圖正面，+Z 是插圖上方，底部在 y = 0。
    /// </summary>
    static class StrataArtifactBuilder
    {
        /// <summary>整張插圖對應的邊長（公尺）。</summary>
        const float Size = .094f;
        const int Resolution = 1024, Sides = 132, Rings = 46;
        const string Art = "Assets/Levels/Strata/Art/";

        /// <summary>依序為磚瓦殘片、玻璃珠、印紋陶片。</summary>
        public static GameObject[] BuildAll() => new[]
        {
            Slab("StrataBrick3D", "BrickFragment", .017f, .0022f, .10f, _ => 0),
            Beads(),
            // 陶器的殘片帶一點弧度，中央比兩側高。
            Slab("StrataPottery3D", "PotteryFragment", .009f, .0030f, .12f, u => .007f * (1 - Mathf.Pow((u - .5f) * 2, 2))),
        };

        static GameObject Slab(string name, string image, float thickness, float relief, float smoothness, Func<float, float> bulge)
            => Build(name, image, relief, smoothness, (u, v, t, detail) =>
            {
                float cap = Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(t, 16))), arch = bulge(u);
                float front = arch + cap * (thickness * .62f + detail * relief * 4 * (1 - Mathf.Pow(t, 10)));
                return new Vector2(front, arch - thickness * .38f * cap);
            });

        /// <summary>
        /// 兩顆獨立的珠子。貼圖依弧長包覆，側面不會拉成直條；背面鏡射正面。
        /// 藍珠右下角在插圖裡被黃珠遮住，那個方向只取遮住之前的顏色。
        /// </summary>
        static GameObject Beads()
        {
            const string name = "StrataGlassBeads3D";
            var pixels = LoadPixels(Art + "GlassBead.png", Resolution, Resolution);
            Bleed(pixels);
            var heights = Detail(pixels, Resolution, Resolution, 20);
            for (int i = 0; i < heights.Length; i++) heights[i] *= .00022f;
            var vertices = new List<Vector3>(); var uvs = new List<Vector2>(); var triangles = new List<int>();
            var small = new Vector4(.745f, .347f, .228f, .222f);
            Bead(new Vector4(.388f, .561f, .345f, .325f), small, .030f, new Vector4(.218f, .494f, .085f, .100f), .013f);
            Bead(small, Vector4.zero, .021f, new Vector4(.617f, .297f, .050f, .066f), .008f);
            var material = SaveMaterial(name, SaveTexture(name + "_Surface", pixels, Resolution, Resolution, false),
                SaveNormals(name + "_Normal", heights, Resolution, Resolution, Size, Size), .78f, new Color(.95f, .95f, .95f));
            return SavePrefab(name, SaveMesh(name, vertices, uvs, triangles), material);

            // 向量依序是插圖上的中心 u、v 與半徑 u、v。
            void Bead(Vector4 ball, Vector4 cover, float radius, Vector4 hole, float holeDepth)
            {
                const int sides = 64, rings = 40; int first = vertices.Count;
                var visible = new float[sides];
                for (int side = 0; side < sides; side++)
                {
                    float angle = side * Mathf.PI * 2 / sides, t = 0;
                    while (t < .96f && !(cover.z > 0 && Inside(cover, ball.x + Mathf.Cos(angle) * ball.z * t, ball.y + Mathf.Sin(angle) * ball.w * t, 1.08f))) t += .01f;
                    visible[side] = t;
                }
                // 相鄰方向慢慢縮短，遮住的邊界才不會出現扭曲的折痕。
                for (int pass = 0; pass < 10; pass++)
                {
                    var next = (float[])visible.Clone();
                    for (int side = 0; side < sides; side++)
                        next[side] = Mathf.Min(visible[side], (visible[(side + 1) % sides] + visible[(side + sides - 1) % sides]) * .5f + .035f);
                    visible = next;
                }
                for (int ring = 0; ring <= rings; ring++)
                for (int side = 0; side <= sides; side++)
                {
                    float angle = side % sides * Mathf.PI * 2 / sides, polar = ring * Mathf.PI / rings;
                    float reach = Mathf.Min(polar, Mathf.PI - polar) / (Mathf.PI * .5f) * visible[side % sides];
                    float u = ball.x + Mathf.Cos(angle) * ball.z * reach, v = ball.y + Mathf.Sin(angle) * ball.w * reach;
                    float hx = (u - hole.x) / hole.z, hy = (v - hole.y) / hole.w;
                    float dent = polar < Mathf.PI * .5f ? Mathf.SmoothStep(0, 1, (1 - Mathf.Sqrt(hx * hx + hy * hy)) * 2.2f) * holeDepth / radius : 0;
                    var p = new Vector3(Mathf.Sin(polar) * Mathf.Cos(angle), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(angle)) * (1 - dent);
                    vertices.Add(new Vector3((ball.x - .5f + p.x * ball.z) * Size, (p.y + 1) * radius, (ball.y - .5f + p.z * ball.w) * Size));
                    uvs.Add(new Vector2(u, v));
                }
                for (int ring = 0; ring < rings; ring++)
                for (int side = 0; side < sides; side++)
                {
                    int a = first + ring * (sides + 1) + side;
                    Quad(triangles, a, a + 1, a + sides + 2, a + sides + 1);
                }
            }
            bool Inside(Vector4 ball, float u, float v, float margin)
            { float x = (u - ball.x) / (ball.z * margin), y = (v - ball.y) / (ball.w * margin); return x * x + y * y < 1; }
        }

        /// <summary>
        /// 以輪廓為邊界的放射狀網格，正反面在輪廓上密合，側面看也是完整的物件。
        /// profile 的參數是貼圖座標、離中心的比例（輪廓上為 1）與插圖細節，傳回正反兩面的高度。
        /// </summary>
        static GameObject Build(string name, string image, float relief, float smoothness, Func<float, float, float, float, Vector2> profile)
        {
            var pixels = LoadPixels(Art + image + ".png", Resolution, Resolution);
            var alpha = new float[pixels.Length];
            float cu = 0, cv = 0, total = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                alpha[i] = pixels[i].a;
                total += alpha[i]; cu += alpha[i] * (i % Resolution); cv += alpha[i] * (i / Resolution);
            }
            cu /= total * Resolution; cv /= total * Resolution;
            Bleed(pixels);
            var detail = Detail(pixels, Resolution, Resolution, 20);
            var heights = new float[detail.Length];
            for (int i = 0; i < heights.Length; i++) heights[i] = detail[i] * relief;

            bool Opaque(float u, float v) => u >= 0 && v >= 0 && u < 1 && v < 1 && alpha[(int)(v * Resolution) * Resolution + (int)(u * Resolution)] > .5f;
            var edge = new float[Sides];
            for (int side = 0; side < Sides; side++)
            {
                float angle = side * Mathf.PI * 2 / Sides, distance = .72f;
                while (distance > 0 && !Opaque(cu + Mathf.Cos(angle) * distance, cv + Mathf.Sin(angle) * distance)) distance -= .0007f;
                edge[side] = distance;
            }

            var vertices = new List<Vector3>(); var uvs = new List<Vector2>(); var triangles = new List<int>();
            float low = float.MaxValue;
            var reach = new float[Sides + 1]; var previous = new Vector2[Sides + 1];
            for (int face = 0; face < 2; face++)
            {
                int start = vertices.Count;
                for (int ring = 0; ring <= Rings; ring++)
                for (int side = 0; side <= Sides; side++)
                {
                    float angle = side % Sides * Mathf.PI * 2 / Sides, r = edge[side % Sides], x = ring / (float)Rings;
                    // 越靠近輪廓越密，邊緣才有足夠的點做出厚度。
                    float t = Mathf.Lerp(x, Mathf.Sin(x * Mathf.PI * .5f), .75f);
                    float u = cu + Mathf.Cos(angle) * r * t, v = cv + Mathf.Sin(angle) * r * t;
                    var height = profile(u, v, t, Sample(detail, Resolution, Resolution, u, v));
                    float y = face == 0 ? height.x : height.y;
                    low = Mathf.Min(low, y);
                    // 走到陡峭的側面時，貼圖改成往回取，長度和側面相同，不會把輪廓上的一圈像素拉成直條。
                    var point = new Vector2(r * t * Size, y);
                    if (ring == 0) reach[side] = 0;
                    else
                    {
                        var step = point - previous[side];
                        reach[side] += (t > .8f && Mathf.Abs(step.y) > step.x * .8f ? -step.magnitude : step.x) / (r * Size);
                    }
                    previous[side] = point;
                    float inner = reach[side];
                    vertices.Add(new Vector3((u - .5f) * Size, y, (v - .5f) * Size));
                    uvs.Add(new Vector2(cu + Mathf.Cos(angle) * r * inner, cv + Mathf.Sin(angle) * r * inner));
                }
                for (int ring = 0; ring < Rings; ring++)
                for (int side = 0; side < Sides; side++)
                {
                    int a = start + ring * (Sides + 1) + side, b = a + 1, c = a + Sides + 2, d = a + Sides + 1;
                    if (face == 0) Quad(triangles, a, b, c, d); else Quad(triangles, a, d, c, b);
                }
            }
            for (int i = 0; i < vertices.Count; i++) vertices[i] -= Vector3.up * low;
            // 插圖本身已經畫了亮部，略為壓暗，加上場景燈光才不會過曝。
            var material = SaveMaterial(name, SaveTexture(name + "_Surface", pixels, Resolution, Resolution, false),
                SaveNormals(name + "_Normal", heights, Resolution, Resolution, Size, Size), smoothness, new Color(.93f, .92f, .91f));
            return SavePrefab(name, SaveMesh(name, vertices, uvs, triangles), material);
        }

        /// <summary>把邊緣顏色往透明區延伸，輪廓才不會取到透明像素的雜色。</summary>
        static void Bleed(Color[] pixels)
        {
            const int outline = 6;
            bool Solid(int x, int y) => x >= 0 && y >= 0 && x < Resolution && y < Resolution && pixels[y * Resolution + x].a > .95f;
            var queue = new Queue<int>(); var filled = new bool[pixels.Length];
            for (int y = 0; y < Resolution; y++)
            for (int x = 0; x < Resolution; x++)
                if (Solid(x, y) && Solid(x - outline, y) && Solid(x + outline, y) && Solid(x, y - outline) && Solid(x, y + outline))
                { filled[y * Resolution + x] = true; queue.Enqueue(y * Resolution + x); }
            void Spread(int from, int x, int y)
            {
                if (x < 0 || y < 0 || x >= Resolution || y >= Resolution) return;
                int to = y * Resolution + x;
                if (filled[to]) return;
                filled[to] = true; pixels[to] = pixels[from]; queue.Enqueue(to);
            }
            while (queue.Count > 0)
            {
                int i = queue.Dequeue(), x = i % Resolution, y = i / Resolution;
                Spread(i, x - 1, y); Spread(i, x + 1, y); Spread(i, x, y - 1); Spread(i, x, y + 1);
            }
        }
    }
}

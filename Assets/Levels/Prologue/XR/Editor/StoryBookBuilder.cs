using System.Collections.Generic;
using System.Linq;
using TMPro;
using TrackingNIU.XR.Editor;
using UnityEngine;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;

namespace XunJiYiDa.Levels.Prologue.XR.Editor
{
    /// <summary>
    /// 產生會翻開的故事書：書身、封面、三張書頁，以及左頁像立體書一樣立起來的小模型。
    /// 立體模型是示意造景，不是實景復刻。
    /// </summary>
    static class StoryBookBuilder
    {
        /// <summary>闔上時的寬、高、厚（公尺），書箱的格子依這個尺寸排列。</summary>
        public static readonly Vector3 Size = new Vector3(0.046f, 0.06f, 0.0135f);

        const string MaterialFolder = "Assets/Levels/Prologue/XR/Materials";
        const float Reading = 5.65f;      // 閱讀時放大的倍數，和 StoryBook.readingScale 相同
        const float Board = 0.0018f;      // 封面板厚
        const int SheetCount = 3;
        static readonly Color Ink = new Color32(62, 44, 30, 255);

        public static StoryBook Build(Transform root, string id, string place, string coverHex, string titleHex, string title, string[] body)
        {
            var cover = GetOrCreateMaterial($"{MaterialFolder}/Book_{char.ToUpper(id[0])}{id.Substring(1)}.mat", Hex(coverHex));
            var pages = GetOrCreateMaterial(MaterialFolder + "/Book_Pages.mat", Hex("#F3E6C8"));
            var gold = GetOrCreateMaterial(MaterialFolder + "/Book_Gold.mat", Hex("#E6B54A"));
            gold.SetFloat("_Metallic", 0.4f);
            gold.SetFloat("_Smoothness", 0.5f);

            Vector3 half = Size / 2f;
            var front = -half.z + Board;   // 書頁最上面一張的位置，封面與紙張的支點都在這個深度

            var book = CampusMapModel.CreateModel("Book_" + id, root, Body(cover, pages, gold, half));
            var hinge = new GameObject("CoverHinge").transform;
            hinge.SetParent(book.transform, false);
            hinge.localPosition = new Vector3(-half.x, 0f, front);
            CampusMapModel.CreateModel("BookCover_" + id, hinge, Cover(cover, gold, half));

            var width = Size.x - Board - 0.002f;
            var sheetMesh = new LowPolyMesh();
            sheetMesh.Box(pages, new Vector3(0.0004f, -half.y + 0.002f, -0.00006f), new Vector3(width, half.y - 0.002f, 0.00006f), true);
            var sheets = new Transform[SheetCount];
            for (var i = 0; i < SheetCount; i++)
            {
                // 先翻的紙離封面最近，翻過去後剛好疊在最底下。
                sheets[i] = new GameObject("Sheet_" + (i + 1)).transform;
                sheets[i].SetParent(book.transform, false);
                sheets[i].localPosition = new Vector3(-half.x, 0f, front);
                var paper = CampusMapModel.CreateModel("BookSheet", sheets[i], sheetMesh);
                paper.transform.localPosition = new Vector3(0f, 0f, -0.00016f * (SheetCount - i));
            }

            // 頁面內容以閱讀時的公尺數排版，再縮回小書的尺寸。
            var right = Page("RightPage", book.transform, new Vector3(-half.x + width / 2f, 0f, front - 0.00005f), Quaternion.identity);
            var left = Page("LeftPage", sheets[SheetCount - 1], new Vector3(width / 2f, 0f, 0.00002f), Quaternion.Euler(0f, 180f, 0f));
            var lines = new List<TMP_Text> { Line(right, title, 0.0285f, Hex(titleHex), 0.118f, TextAlignmentOptions.Center, 0f) };
            lines[0].fontStyle = FontStyles.Bold;
            for (var i = 0; i < body.Length; i++)
                lines.Add(Line(right, body[i], 0.0194f, Ink, 0.066f - i * 0.0345f, TextAlignmentOptions.Left, 0.006f));
            var rule = new LowPolyMesh();
            rule.Box(gold, new Vector3(-0.085f, 0.0925f, -0.0012f), new Vector3(0.085f, 0.0945f, -0.0004f), true);
            CampusMapModel.CreateModel("BookRule", right, rule);
            var caption = Line(left, place, 0.0235f, Ink, -0.128f, TextAlignmentOptions.Center, 0f);
            caption.fontStyle = FontStyles.Bold;

            var popups = Diorama(id).Select((mesh, i) => CampusMapModel.CreateModel($"Popup_{id}_{i + 1}", left, mesh).transform).ToArray();

            var story = book.AddComponent<StoryBook>();
            SetString(story, "bookId", id);
            SetRef(story, "cover", hinge);
            SetRefs(story, "sheets", sheets);
            SetRefs(story, "lines", lines.ToArray());
            SetRef(story, "caption", caption);
            SetRefs(story, "popups", popups);
            book.SetActive(false);
            return story;
        }

        static Transform Page(string name, Transform parent, Vector3 position, Quaternion rotation)
        {
            var page = new GameObject(name).transform;
            page.SetParent(parent, false);
            page.SetLocalPositionAndRotation(position, rotation);
            page.localScale = Vector3.one / Reading;
            return page;
        }

        static TextMeshPro Line(Transform page, string text, float size, Color color, float y, TextAlignmentOptions alignment, float x)
        {
            var line = CampusMapModel.CreateText("Line", page, LoadFont(), text, size, color, new Vector3(x, y, -0.0012f));
            line.rectTransform.sizeDelta = new Vector2(21f, 4f);
            line.alignment = alignment;
            return line;
        }

        // ───────────── 書 ─────────────

        /// <summary>封底、書背與書頁；書背在 -X，封面朝 -Z。</summary>
        static LowPolyMesh Body(Material cover, Material pages, Material gold, Vector3 half)
        {
            var mesh = new LowPolyMesh();
            mesh.Box(cover, new Vector3(-half.x, -half.y, half.z - Board), new Vector3(half.x, half.y, half.z), true);
            mesh.Box(cover, new Vector3(-half.x - 0.0012f, -half.y, -half.z), new Vector3(-half.x + 0.0003f, half.y, half.z), true);
            mesh.Box(pages, new Vector3(-half.x + 0.0003f, -half.y + 0.002f, -half.z + Board), new Vector3(half.x - 0.002f, half.y - 0.002f, half.z - Board), true);
            foreach (var y in new[] { -0.021f, -0.009f, 0.009f, 0.021f })
                mesh.Box(gold, new Vector3(-half.x - 0.0016f, y - 0.0009f, -half.z - 0.0003f), new Vector3(-half.x + 0.0002f, y + 0.0009f, half.z + 0.0003f), true);
            Ornament(mesh, gold, half, half.z, 0f, 1f);
            return mesh;
        }

        /// <summary>封面，支點在書背，所以座標從 x = 0 開始。</summary>
        static LowPolyMesh Cover(Material cover, Material gold, Vector3 half)
        {
            var mesh = new LowPolyMesh();
            // 和書頁之間留一點縫，放得下翻動的紙。
            mesh.Box(cover, new Vector3(0f, -half.y, -Board), new Vector3(Size.x, half.y, -0.0007f), true);
            Ornament(mesh, gold, half, -Board - 0.0003f, half.x, -1f);
            return mesh;
        }

        /// <summary>金色邊框與中央菱形。side 是朝外的方向（-1 為封面）。</summary>
        static void Ornament(LowPolyMesh mesh, Material gold, Vector3 half, float z0, float shift, float side)
        {
            float z1 = z0 + 0.0003f, w = 0.0009f;
            float l = shift - half.x + 0.0055f, r = shift + half.x - 0.0035f, b = -half.y + 0.004f, t = half.y - 0.004f;
            mesh.Box(gold, new Vector3(l, b, z0), new Vector3(r, b + w, z1), true);
            mesh.Box(gold, new Vector3(l, t - w, z0), new Vector3(r, t, z1), true);
            mesh.Box(gold, new Vector3(l, b + w, z0), new Vector3(l + w, t - w, z1), true);
            mesh.Box(gold, new Vector3(r - w, b + w, z0), new Vector3(r, t - w, z1), true);
            var z = side < 0f ? z0 : z1;
            Vector3 up = new Vector3(shift + 0.001f, 0.013f, z), down = new Vector3(shift + 0.001f, -0.013f, z),
                left = new Vector3(shift - 0.0075f, 0f, z), right = new Vector3(shift + 0.0095f, 0f, z);
            if (side < 0f) mesh.Quad(gold, left, up, right, down);
            else mesh.Quad(gold, left, down, right, up);
        }

        // ───────────── 左頁的立體造景（單位是閱讀時的公尺，紙面在 z = 0、往 -Z 長出來）─────────────

        static LowPolyMesh[] Diorama(string id) => id switch
        {
            "red" => Gate(),
            "blue" => Kavalan(),
            _ => Site(),
        };

        static Material Mat(string name, string hex) => GetOrCreateMaterial($"{MaterialFolder}/Popup/{name}.mat", Hex(hex));

        /// <summary>校門口：遠山、草地與步道、校門、兩側的樹。</summary>
        static LowPolyMesh[] Gate()
        {
            Material grass = Mat("Grass", "#8DB86C"), road = Mat("Road", "#E7D3A8"), far = Mat("Mountain", "#9DBBA6"), wall = Mat("Wall", "#E9D6B0"),
                brick = Mat("Brick", "#A9523A"), gold = Mat("Gold", "#E6B54A");
            var ground = new LowPolyMesh();
            Hill(ground, far, -0.1f, 0.01f, -0.075f, 0.05f, 0.004f);
            Hill(ground, far, -0.03f, 0.1f, -0.075f, 0.085f, 0.003f);
            ground.Box(grass, new Vector3(-0.1f, -0.09f, -0.06f), new Vector3(0.1f, -0.075f, 0f), true);
            ground.Box(road, new Vector3(-0.026f, -0.0752f, -0.0605f), new Vector3(0.026f, -0.0738f, -0.004f), true);

            var gate = new LowPolyMesh();
            foreach (var side in new[] { -1f, 1f })
            {
                gate.Box(brick, new Vector3(side * 0.047f - 0.011f, -0.075f, -0.043f), new Vector3(side * 0.047f + 0.011f, -0.060f, -0.019f), true);
                gate.Box(wall, new Vector3(side * 0.047f - 0.0085f, -0.060f, -0.040f), new Vector3(side * 0.047f + 0.0085f, 0.018f, -0.022f), true);
            }
            gate.Box(wall, new Vector3(-0.064f, 0.018f, -0.042f), new Vector3(0.064f, 0.040f, -0.020f), true);
            gate.Box(brick, new Vector3(-0.072f, 0.040f, -0.047f), new Vector3(0.072f, 0.048f, -0.015f), true);
            gate.Box(gold, new Vector3(-0.030f, 0.023f, -0.0435f), new Vector3(0.030f, 0.035f, -0.041f), true);

            var trees = new LowPolyMesh();
            Tree(trees, new Vector3(-0.084f, -0.075f, -0.030f), 0.95f);
            Tree(trees, new Vector3(0.084f, -0.075f, -0.034f), 1.1f);
            Tree(trees, new Vector3(-0.080f, -0.075f, -0.050f), 0.55f);
            return new[] { ground, gate, trees };
        }

        /// <summary>噶瑪蘭文化廊道：水岸、干欄式家屋、船與魚。</summary>
        static LowPolyMesh[] Kavalan()
        {
            Material sand = Mat("Sand", "#DCC592"), water = Mat("Water", "#5FA9CC"), foam = Mat("Foam", "#CFE9F2"), wood = Mat("Wood", "#8B5E3A"),
                bamboo = Mat("Bamboo", "#C99A5B"), thatch = Mat("Thatch", "#B8904E"), dark = Mat("WoodDark", "#5E3E28"), fish = Mat("Fish", "#E58A4E");
            var shore = new LowPolyMesh();
            shore.Box(sand, new Vector3(-0.1f, -0.09f, -0.045f), new Vector3(0.045f, -0.066f, 0f), true);
            shore.Box(water, new Vector3(-0.1f, -0.09f, -0.066f), new Vector3(0.1f, -0.077f, -0.0455f), true);
            shore.Box(water, new Vector3(0.0452f, -0.09f, -0.0453f), new Vector3(0.1f, -0.077f, 0f), true);
            for (var i = 0; i < 5; i++)
                shore.Box(foam, new Vector3(-0.092f + i * 0.04f, -0.0772f, -0.0665f), new Vector3(-0.072f + i * 0.04f, -0.0755f, -0.0645f), true);

            var house = new LowPolyMesh();
            foreach (var x in new[] { -0.078f, -0.046f, -0.014f, 0.018f })
            foreach (var z in new[] { -0.036f, -0.008f })
                house.Box(dark, new Vector3(x - 0.0025f, -0.066f, z - 0.0025f), new Vector3(x + 0.0025f, -0.036f, z + 0.0025f), true);
            house.Box(wood, new Vector3(-0.088f, -0.036f, -0.044f), new Vector3(0.028f, -0.030f, -0.001f), true);
            house.Box(bamboo, new Vector3(-0.078f, -0.030f, -0.036f), new Vector3(0.018f, 0.012f, -0.004f), true);
            for (var i = 0; i < 8; i++)
                house.Box(wood, new Vector3(-0.0735f + i * 0.0125f, -0.030f, -0.0368f), new Vector3(-0.0715f + i * 0.0125f, 0.012f, -0.0358f), true);
            house.Box(dark, new Vector3(-0.038f, -0.030f, -0.0375f), new Vector3(-0.020f, 0.002f, -0.0362f), true);
            Roof(house, thatch, -0.094f, 0.034f, 0.012f, 0.062f, -0.052f);
            house.Box(dark, new Vector3(-0.080f, 0.0585f, -0.008f), new Vector3(0.020f, 0.064f, 0f), true);

            var boat = new LowPolyMesh();
            boat.Prism(wood, new[]
            {
                new Vector2(0.038f, -0.056f), new Vector2(0.046f, -0.0475f), new Vector2(0.084f, -0.0475f), new Vector2(0.094f, -0.056f),
                new Vector2(0.084f, -0.0645f), new Vector2(0.046f, -0.0645f),
            }, -0.077f, -0.066f, 1.12f);
            boat.Box(bamboo, new Vector3(0.063f, -0.066f, -0.0575f), new Vector3(0.0655f, -0.018f, -0.0550f), true);
            boat.Quad(foam, new Vector3(0.0665f, -0.058f, -0.0562f), new Vector3(0.0665f, -0.022f, -0.0562f), new Vector3(0.090f, -0.040f, -0.0562f), new Vector3(0.088f, -0.058f, -0.0562f));
            boat.Blob(fish, new Vector3(0.078f, 0.018f, -0.018f), new Vector3(0.014f, 0.008f, 0.005f));
            boat.Triangle(fish, new Vector3(0.089f, 0.018f, -0.018f), new Vector3(0.099f, 0.027f, -0.018f), new Vector3(0.099f, 0.009f, -0.018f));
            return new[] { shore, house, boat };
        }

        /// <summary>萬斌廳：地底的土層、地面上的建築，以及埋在土裡的文物。</summary>
        static LowPolyMesh[] Site()
        {
            Material grass = Mat("Grass", "#8DB86C"), top = Mat("Soil_1", "#8E6A48"), second = Mat("Soil_2", "#B58A58"), third = Mat("Soil_3", "#7A5238"),
                deep = Mat("Soil_4", "#C9A877"), wall = Mat("Wall", "#E9D6B0"), window = Mat("Window", "#5F7F8C"), roof = Mat("RoofDark", "#6B5347"),
                clay = Mat("Clay", "#C9683F"), agate = Mat("Agate", "#D9482B"), gold = Mat("Gold", "#E6B54A");
            var soil = new LowPolyMesh();
            foreach (var (material, y0, y1, depth) in new[]
            {
                (deep, -0.105f, -0.083f, 0.052f), (third, -0.083f, -0.052f, 0.048f), (second, -0.052f, -0.028f, 0.044f), (top, -0.028f, -0.010f, 0.040f),
                (grass, -0.010f, -0.004f, 0.042f),
            })
                soil.Box(material, new Vector3(-0.1f, y0, -depth), new Vector3(0.1f, y1, 0f), true);

            var hall = new LowPolyMesh();
            hall.Box(wall, new Vector3(-0.062f, -0.004f, -0.032f), new Vector3(0.062f, 0.070f, -0.002f), true);
            for (var row = 0; row < 2; row++)
            for (var i = 0; i < 5; i++)
            {
                if (row == 0 && i == 2)
                    continue;
                var x = -0.047f + i * 0.0235f;
                hall.Box(window, new Vector3(x - 0.007f, 0.010f + row * 0.032f, -0.0330f), new Vector3(x + 0.007f, 0.027f + row * 0.032f, -0.0318f), true);
            }
            hall.Box(roof, new Vector3(-0.009f, -0.004f, -0.0335f), new Vector3(0.009f, 0.024f, -0.0318f), true);
            hall.Box(roof, new Vector3(-0.068f, 0.070f, -0.038f), new Vector3(0.068f, 0.077f, 0f), true);
            hall.Box(wall, new Vector3(-0.022f, 0.077f, -0.028f), new Vector3(0.022f, 0.092f, -0.004f), true);
            hall.Box(roof, new Vector3(-0.026f, 0.092f, -0.032f), new Vector3(0.026f, 0.097f, 0f), true);
            Tree(hall, new Vector3(0.084f, -0.004f, -0.020f), 0.8f);

            var finds = new LowPolyMesh();
            // 陶罐：一圈圈由窄到寬再收口。
            var jar = new Vector2(-0.055f, -0.051f);
            foreach (var (y0, y1, radius, scale) in new[]
            {
                (-0.081f, -0.073f, 0.008f, 1.6f), (-0.073f, -0.064f, 0.0128f, 1.0f), (-0.064f, -0.058f, 0.0128f, 0.62f), (-0.058f, -0.054f, 0.0079f, 1.2f),
            })
                finds.Ellipse(clay, jar, Vector2.one * radius, y0, y1, 14, scale);
            for (var i = 0; i < 4; i++)
                finds.Blob(agate, new Vector3(0.002f + i * 0.0125f, -0.066f + Mathf.Sin(i * 1.4f) * 0.003f, -0.051f), new Vector3(0.0055f, 0.0042f, 0.0042f));
            finds.Blob(gold, new Vector3(0.076f, -0.041f, -0.046f), new Vector3(0.0105f, 0.0075f, 0.003f));
            return new[] { soil, hall, finds };
        }

        static void Tree(LowPolyMesh mesh, Vector3 foot, float scale)
        {
            Material trunk = Mat("Trunk", "#7A5638"), leaf = Mat("Leaf", "#5F9A50"), light = Mat("LeafLight", "#7DB564");
            mesh.Box(trunk, foot + new Vector3(-0.0025f, 0f, -0.0025f) * scale, foot + new Vector3(0.0025f, 0.026f, 0.0025f) * scale, true);
            mesh.Blob(leaf, foot + new Vector3(0f, 0.037f, 0f) * scale, new Vector3(0.0165f, 0.017f, 0.0150f) * scale);
            mesh.Blob(light, foot + new Vector3(0.005f, 0.052f, -0.003f) * scale, new Vector3(0.0105f, 0.0105f, 0.0100f) * scale);
        }

        /// <summary>紙面前的山形薄片。</summary>
        static void Hill(LowPolyMesh mesh, Material material, float x0, float x1, float y0, float y1, float depth)
        {
            const int steps = 10;
            for (var i = 0; i < steps; i++)
            {
                float a = i / (float)steps, b = (i + 1) / (float)steps;
                Vector3 At(float t, bool high) => new Vector3(Mathf.Lerp(x0, x1, t), high ? Mathf.Lerp(y0, y1, Mathf.Sin(t * Mathf.PI)) : y0, -depth);
                mesh.Quad(material, At(a, false), At(a, true), At(b, true), At(b, false));
            }
        }

        /// <summary>屋脊沿 X 的斜屋頂，只做看得到的正面、底面與兩側。</summary>
        static void Roof(LowPolyMesh mesh, Material material, float x0, float x1, float y0, float y1, float front)
        {
            const float inset = 0.014f;
            Vector3 a = new Vector3(x0, y0, front), b = new Vector3(x0 + inset, y1, -0.004f), c = new Vector3(x1 - inset, y1, -0.004f), d = new Vector3(x1, y0, front);
            Vector3 backLeft = new Vector3(x0, y0, 0f), backRight = new Vector3(x1, y0, 0f);
            mesh.Quad(material, a, b, c, d);
            mesh.Triangle(material, backLeft, b, a);
            mesh.Triangle(material, d, c, backRight);
            mesh.Quad(material, backLeft, a, d, backRight);
        }
    }
}

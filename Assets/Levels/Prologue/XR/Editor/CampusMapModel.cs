using TMPro;
using UnityEditor;
using UnityEngine;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;

namespace XunJiYiDa.Levels.Prologue.XR.Editor
{
    /// <summary>
    /// 把 2D 序章的校園地圖（Prologue/Art/CampusMap.png，1300×820，北方朝上）做成桌上的立體模型。
    /// 建築的位置與大小直接使用圖片座標（左上角為原點，y 向下），高度是示意。
    /// </summary>
    static class CampusMapModel
    {
        const string MaterialFolder = "Assets/Levels/Prologue/XR/Materials/Campus";
        const string ModelFolder = "Assets/Levels/Prologue/XR/Models";

        /// <summary>1 圖片像素對應的公尺數。校園約 0.9 × 0.55 公尺。</summary>
        public const float Scale = 0.00083f;
        /// <summary>地面高度（桌面座標）。</summary>
        public const float Ground = 0.012f;
        const float Floor = 0.0095f;   // 一層樓的高度
        const float Layer = 0.0007f;   // 地面上各層之間的高度差，避免閃爍

        public static Vector2 Flat(float px, float py) => new Vector2((px - 647f) * Scale, (430f - py) * Scale);
        public static Vector3 Point(float px, float py, float height = Ground)
        {
            var p = Flat(px, py);
            return new Vector3(p.x, height, p.y);
        }

        enum Roof { Red, Brown, Green, Dark }

        readonly struct Building
        {
            public readonly string Name;
            public readonly Rect Area;   // 圖片座標
            public readonly int Floors;
            public readonly Roof Roof;
            public Building(string name, float x0, float y0, float x1, float y1, int floors, Roof roof)
            {
                Name = name; Area = Rect.MinMaxRect(x0, y0, x1, y1); Floors = floors; Roof = roof;
            }
        }

        static readonly Building[] s_buildings =
        {
            new Building("延英樓", 118, 250, 214, 382, 4, Roof.Brown),
            new Building("時化學舍", 118, 413, 215, 564, 4, Roof.Brown),
            new Building("礪金滋蘭學舍", 115, 597, 241, 755, 4, Roof.Brown),
            new Building("工學院", 286, 597, 385, 755, 4, Roof.Red),
            new Building("時習大樓", 395, 597, 443, 755, 3, Roof.Red),
            new Building("電資學院", 453, 597, 542, 693, 3, Roof.Red),
            new Building("電資二館", 453, 701, 542, 755, 2, Roof.Red),
            new Building("經德大樓", 580, 115, 640, 247, 4, Roof.Red),
            new Building("資源回收屋", 648, 114, 683, 202, 1, Roof.Brown),
            new Building("實驗動物中心", 691, 114, 748, 166, 1, Roof.Brown),
            new Building("生資大樓", 580, 275, 722, 382, 4, Roof.Red),
            new Building("教穡大樓", 580, 417, 726, 564, 5, Roof.Red),
            new Building("小劇場", 735, 417, 800, 482, 2, Roof.Brown),
            new Building("體育館", 653, 597, 797, 755, 3, Roof.Brown),
            new Building("圖資大樓", 837, 113, 926, 232, 5, Roof.Green),
            new Building("", 926, 146, 970, 232, 4, Roof.Green),
            new Building("校友服務中心", 987, 114, 1040, 230, 2, Roof.Brown),
            new Building("人文及管理學院", 837, 267, 890, 383, 3, Roof.Red),
            new Building("食品系實習工廠", 900, 267, 968, 325, 1, Roof.Brown),
            new Building("通識中心", 900, 335, 968, 383, 2, Roof.Brown),
            new Building("語言中心", 987, 267, 1027, 383, 2, Roof.Brown),
            new Building("學生活動中心", 1052, 238, 1129, 388, 3, Roof.Red),
            new Building("綜合教學大樓", 837, 417, 988, 447, 3, Roof.Red),
            new Building("綜合教學大樓", 837, 534, 988, 565, 3, Roof.Red),
            new Building("行政大樓", 991, 417, 1027, 565, 4, Roof.Red),
            new Building("宜大紅樓", 1159, 106, 1187, 247, 2, Roof.Red),
            new Building("警衛室", 1159, 257, 1187, 383, 1, Roof.Dark),
        };

        // 2D 地圖上畫出的樹，加上幾棵行道樹。
        static readonly Vector2[] s_trees =
        {
            new Vector2(522, 126), new Vector2(495, 146), new Vector2(294, 206), new Vector2(321, 232), new Vector2(294, 260),
            new Vector2(402, 441), new Vector2(348, 461), new Vector2(375, 502), new Vector2(335, 528), new Vector2(430, 545),
            new Vector2(1068, 132), new Vector2(1115, 139), new Vector2(1088, 172), new Vector2(1115, 199), new Vector2(1072, 213),
            new Vector2(150, 140), new Vector2(190, 175), new Vector2(140, 200), new Vector2(240, 130), new Vector2(375, 150),
            new Vector2(400, 200), new Vector2(360, 265), new Vector2(225, 225), new Vector2(690, 225), new Vector2(660, 240),
            new Vector2(1065, 432), new Vector2(1115, 432), new Vector2(1065, 547), new Vector2(1115, 547),
            new Vector2(850, 465), new Vector2(850, 515), new Vector2(975, 465), new Vector2(975, 515),
            new Vector2(1110, 620), new Vector2(1110, 660), new Vector2(1110, 700), new Vector2(1110, 735),
            new Vector2(745, 225), new Vector2(787, 225), new Vector2(745, 368), new Vector2(787, 368),
        };

        sealed class Palette
        {
            public Material Wood, Grass, Lawn, Road, Earth, Wall, Plaza, Water, Court, Track, Tree, TreeDark, Trunk, Window,
                MountainNear, MountainFar, Gold, RoofRed, RoofBrown, RoofGreen, RoofDark;

            public static Palette Load() => new Palette
            {
                Wood = Mat("Wood", "#8A5A3A"), Grass = Mat("Grass", "#BFD79B"), Lawn = Mat("Lawn", "#8DB86C"),
                Road = Mat("Road", "#EAD9B5"), Earth = Mat("Earth", "#D3C09A"), Wall = Mat("Wall", "#F0DDBA"),
                Plaza = Mat("Plaza", "#D9C49C"), Water = Mat("Water", "#7FC0DC", 0.85f), Court = Mat("Court", "#8FB2CC"),
                Track = Mat("Track", "#C4624C"), Tree = Mat("Tree", "#6FA558"), TreeDark = Mat("TreeDark", "#558A49"),
                Trunk = Mat("Trunk", "#7A5638"), Window = Mat("Window", "#5F7F8C", 0.7f),
                MountainNear = Mat("MountainNear", "#6E9478"), MountainFar = Mat("MountainFar", "#95B4A0"),
                Gold = Mat("Gold", "#EDB95A"), RoofRed = Mat("RoofRed", "#B05C42"), RoofBrown = Mat("RoofBrown", "#94694A"),
                RoofGreen = Mat("RoofGreen", "#4F8A6E"), RoofDark = Mat("RoofDark", "#554A42"),
            };

            public Material Of(Roof roof) => roof switch
            {
                Roof.Red => RoofRed,
                Roof.Brown => RoofBrown,
                Roof.Green => RoofGreen,
                _ => RoofDark,
            };
        }

        public static Material Mat(string name, string hex, float smoothness = 0.12f)
        {
            var material = GetOrCreateMaterial($"{MaterialFolder}/{name}.mat", Hex(hex));
            material.SetFloat("_Smoothness", smoothness);
            material.enableInstancing = true;
            return material;
        }

        /// <summary>建立地圖模型。標籤是獨立的 3D 文字，其他幾何合併成一個 Mesh。</summary>
        public static Transform Build(Transform parent)
        {
            var p = Palette.Load();
            var mesh = new LowPolyMesh();
            BuildGround(mesh, p);
            BuildMountains(mesh, p);
            foreach (var b in s_buildings)
                BuildBuilding(mesh, p, b);
            BuildDetails(mesh, p);
            for (var i = 0; i < s_trees.Length; i++)
                BuildTree(mesh, p, s_trees[i], i);

            var go = CreateModel("CampusMap", parent, mesh);
            BuildLabels(go.transform);
            return go.transform;
        }

        public static GameObject CreateModel(string name, Transform parent, LowPolyMesh source)
        {
            EnsureFolder(ModelFolder);
            var path = $"{ModelFolder}/{name}.asset";
            var built = source.ToMesh(name);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = built;
                AssetDatabase.CreateAsset(mesh, path);
            }
            else
            {
                // 保留 GUID，重複建置時場景參照不會斷。
                EditorUtility.CopySerialized(built, mesh);
                Object.DestroyImmediate(built);
            }

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = source.Materials;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        static void Slab(LowPolyMesh mesh, Material m, float x0, float y0, float x1, float y1, float bottom, float top)
        {
            var a = Flat(x0, y1);
            var b = Flat(x1, y0);
            mesh.Box(m, new Vector3(a.x, bottom, a.y), new Vector3(b.x, top, b.y));
        }

        static void Area(LowPolyMesh mesh, Material m, float x0, float y0, float x1, float y1, int layer)
            => Slab(mesh, m, x0, y0, x1, y1, Ground, Ground + Layer * layer);

        static void BuildGround(LowPolyMesh mesh, Palette p)
        {
            // 木框底座，北側留一條放山。
            Slab(mesh, p.Wood, 84, 62, 1212, 776, 0f, Ground - 0.003f);
            Slab(mesh, p.Wood, 84, 764, 1212, 776, 0f, Ground + 0.003f);
            Slab(mesh, p.Wood, 84, 62, 96, 776, 0f, Ground + 0.003f);
            Slab(mesh, p.Wood, 1200, 62, 1212, 776, 0f, Ground + 0.003f);
            Slab(mesh, p.Road, 96, 70, 1200, 764, Ground - 0.003f, Ground - 0.0005f);
            Slab(mesh, p.Grass, 105, 102, 1152, 760, Ground - 0.0005f, Ground);

            // 道路
            Area(mesh, p.Road, 220, 387, 1046, 413, 1);
            Area(mesh, p.Road, 220, 568, 1046, 592, 1);
            Area(mesh, p.Road, 550, 102, 571, 760, 1);
            Area(mesh, p.Road, 805, 102, 831, 760, 1);
            Area(mesh, p.Road, 220, 413, 242, 568, 1);
            Area(mesh, p.Road, 249, 592, 275, 755, 1);
            Area(mesh, p.Road, 831, 235, 1046, 261, 1);
            Area(mesh, p.Road, 1028, 261, 1046, 387, 1);
            Area(mesh, p.Road, 1028, 413, 1046, 568, 1);
            Area(mesh, p.Road, 571, 252, 641, 271, 1);
            Area(mesh, p.Road, 1046, 454, 1152, 523, 1);

            // 草坪、球場、空地
            Area(mesh, p.Earth, 249, 291, 542, 382, 1);
            Area(mesh, p.Earth, 432, 116, 542, 290, 1);
            Area(mesh, p.Earth, 757, 114, 798, 202, 1);
            Area(mesh, p.Lawn, 733, 208, 798, 381, 1);
            Area(mesh, p.Lawn, 300, 417, 542, 564, 1);
            Area(mesh, p.Lawn, 735, 487, 800, 562, 1);
            Area(mesh, p.Lawn, 1050, 114, 1130, 231, 1);
            Area(mesh, p.Lawn, 1050, 419, 1130, 445, 1);
            Area(mesh, p.Lawn, 1050, 534, 1130, 560, 1);
            Area(mesh, p.Court, 249, 417, 291, 564, 1);
            Area(mesh, p.Court, 580, 597, 646, 755, 1);
            Area(mesh, p.Court, 837, 597, 1132, 755, 1);

            // 球場白線
            CourtLines(mesh, p.Wall, 254, 422, 286, 559);
            CourtLines(mesh, p.Wall, 586, 603, 640, 749);

            // 操場：跑道、邊線、草地
            var track = Flat(932, 669);
            mesh.Ellipse(p.Track, track, new Vector2(89, 55) * Scale, Ground, Ground + Layer * 2, 48);
            mesh.Ellipse(p.Wall, track, new Vector2(77, 43) * Scale, Ground, Ground + Layer * 3, 48);
            mesh.Ellipse(p.Lawn, track, new Vector2(75, 41) * Scale, Ground, Ground + Layer * 4, 48);

            // 景觀中庭的水池：石砌邊框和水面
            var pond = Flat(493, 487);
            mesh.Ellipse(p.Plaza, pond, new Vector2(35, 60) * Scale, Ground, Ground + Layer * 3, 32);
            mesh.Ellipse(p.Water, pond, new Vector2(30, 55) * Scale, Ground, Ground + Layer * 4, 32);

            // 萬斌廳在地下一樓，地面上是金色的下沉廣場。
            var hall = Flat(924, 491);
            mesh.Ellipse(p.Wall, hall, new Vector2(29, 41) * Scale, Ground, Ground + 0.003f, 32);
            mesh.Ellipse(p.Gold, hall, new Vector2(24, 36) * Scale, Ground, Ground + 0.0042f, 32);
        }

        static void CourtLines(LowPolyMesh mesh, Material m, float x0, float y0, float x1, float y1)
        {
            const float w = 1.2f;
            Area(mesh, m, x0, y0, x1, y0 + w, 2);
            Area(mesh, m, x0, y1 - w, x1, y1, 2);
            Area(mesh, m, x0, y0, x0 + w, y1, 2);
            Area(mesh, m, x1 - w, y0, x1, y1, 2);
            var middle = (y0 + y1) / 2f;
            Area(mesh, m, x0, middle - w / 2f, x1, middle + w / 2f, 2);
        }

        static void BuildMountains(LowPolyMesh mesh, Palette p)
        {
            // 北側的遠山：前後兩排，讓地圖後方有蘭陽平原群山的輪廓。
            var far = new[] { new Vector3(190, 130, 42), new Vector3(420, 150, 52), new Vector3(660, 150, 46), new Vector3(900, 155, 55), new Vector3(1100, 98, 40) };
            var near = new[] { new Vector3(160, 64, 24), new Vector3(300, 120, 34), new Vector3(540, 110, 30), new Vector3(780, 130, 36), new Vector3(1010, 110, 30), new Vector3(1135, 62, 26) };
            foreach (var m in far)
                Ridge(mesh, p.MountainFar, m.x, 70f, 8f, m.y, m.z / 1000f);
            foreach (var m in near)
                Ridge(mesh, p.MountainNear, m.x, 84f, 12f, m.y, m.z / 1000f);
        }

        static void Ridge(LowPolyMesh mesh, Material m, float px, float py, float depth, float halfWidth, float height)
        {
            var left = Point(px - halfWidth, py, Ground - 0.001f);
            var right = Point(px + halfWidth, py, Ground - 0.001f);
            var front = Point(px, py + depth, Ground - 0.001f);
            var back = Point(px, py - depth, Ground - 0.001f);
            var peak = Point(px + halfWidth * 0.08f, py, Ground + height);
            var shoulderL = Vector3.Lerp(left, peak, 0.55f) + new Vector3(0f, height * 0.06f, 0f);
            var shoulderR = Vector3.Lerp(right, peak, 0.5f) + new Vector3(0f, height * 0.1f, 0f);
            foreach (var (edge, flip) in new[] { (front, false), (back, true) })
            {
                Face(left, shoulderL, edge, flip);
                Face(shoulderL, peak, edge, flip);
                Face(peak, shoulderR, edge, flip);
                Face(shoulderR, right, edge, flip);
            }

            void Face(Vector3 a, Vector3 b, Vector3 c, bool flip)
            {
                if (flip) mesh.Triangle(m, b, a, c);
                else mesh.Triangle(m, a, b, c);
            }
        }

        static float HeightOf(Building b) => b.Floors * Floor + 0.003f;

        static void BuildBuilding(LowPolyMesh mesh, Palette p, Building b)
        {
            var min = Flat(b.Area.xMin, b.Area.yMax);
            var max = Flat(b.Area.xMax, b.Area.yMin);
            const float inset = 0.0016f, eave = 0.0012f, slab = 0.0022f, parapet = 0.0018f, rim = 0.002f;
            var top = Ground + HeightOf(b);
            var roof = p.Of(b.Roof);

            // 基座、牆面、屋頂板
            mesh.Box(p.Plaza, new Vector3(min.x - 0.001f, Ground, min.y - 0.001f), new Vector3(max.x + 0.001f, Ground + 0.0016f, max.y + 0.001f));
            var wallMin = min + Vector2.one * inset;
            var wallMax = max - Vector2.one * inset;
            mesh.Box(p.Wall, new Vector3(wallMin.x, Ground, wallMin.y), new Vector3(wallMax.x, top, wallMax.y));
            var roofMin = wallMin - Vector2.one * eave;
            var roofMax = wallMax + Vector2.one * eave;
            mesh.Box(roof, new Vector3(roofMin.x, top, roofMin.y), new Vector3(roofMax.x, top + slab, roofMax.y), bottom: true);

            // 女兒牆
            var y0 = top + slab;
            var y1 = y0 + parapet;
            mesh.Box(roof, new Vector3(roofMin.x, y0, roofMin.y), new Vector3(roofMax.x, y1, roofMin.y + rim));
            mesh.Box(roof, new Vector3(roofMin.x, y0, roofMax.y - rim), new Vector3(roofMax.x, y1, roofMax.y));
            mesh.Box(roof, new Vector3(roofMin.x, y0, roofMin.y + rim), new Vector3(roofMin.x + rim, y1, roofMax.y - rim));
            mesh.Box(roof, new Vector3(roofMax.x - rim, y0, roofMin.y + rim), new Vector3(roofMax.x, y1, roofMax.y - rim));

            // 樓梯間，放在北側，不擋名稱
            if (b.Floors >= 3 && max.y - min.y > 0.06f)
            {
                var center = (min.x + max.x) / 2f;
                var half = Mathf.Min(0.008f, (max.x - min.x) * 0.25f);
                mesh.Box(p.Wall, new Vector3(center - half, y0, roofMax.y - rim - 0.011f), new Vector3(center + half, y0 + 0.0075f, roofMax.y - rim - 0.001f));
                mesh.Box(roof, new Vector3(center - half - 0.001f, y0 + 0.0075f, roofMax.y - rim - 0.012f), new Vector3(center + half + 0.001f, y0 + 0.009f, roofMax.y - rim));
            }

            for (var floor = 0; floor < b.Floors; floor++)
            {
                var y = Ground + 0.0035f + floor * Floor;
                Windows(mesh, p, new Vector3(wallMin.x, y, wallMin.y), Vector3.right, wallMax.x - wallMin.x, Vector3.back, floor == 0);
                Windows(mesh, p, new Vector3(wallMax.x, y, wallMin.y), Vector3.forward, wallMax.y - wallMin.y, Vector3.right, false);
                Windows(mesh, p, new Vector3(wallMin.x, y, wallMax.y), Vector3.back, wallMax.y - wallMin.y, Vector3.left, false);
            }
        }

        /// <summary>沿著牆面排一列窗戶；door 為 true 時中間改成大門。</summary>
        static void Windows(LowPolyMesh mesh, Palette p, Vector3 start, Vector3 along, float length, Vector3 outward, bool door)
        {
            const float width = 0.0042f, height = 0.0048f, pitch = 0.0078f;
            var count = Mathf.FloorToInt((length - 0.003f) / pitch);
            if (count < 1)
                return;
            var first = (length - (count - 1) * pitch) / 2f;
            for (var i = 0; i < count; i++)
            {
                var isDoor = door && i == count / 2;
                var w = isDoor ? 0.006f : width;
                var offset = outward * 0.0004f;
                var a = start + along * (first + i * pitch - w / 2f) + offset;
                if (isDoor)
                    a.y = Ground + 0.0016f;
                var up = Vector3.up * (isDoor ? 0.0072f : height);
                mesh.Quad(isDoor ? p.Trunk : p.Window, a, a + up, a + up + along * w, a + along * w);
            }
        }

        static void BuildDetails(LowPolyMesh mesh, Palette p)
        {
            // 神農路的校門：兩側立柱加橫樑
            foreach (var y in new[] { 446f, 531f })
            {
                Slab(mesh, p.RoofRed, 1144, y - 8, 1160, y + 8, Ground, Ground + 0.022f);
                Slab(mesh, p.Wall, 1141, y - 11, 1163, y + 11, Ground + 0.022f, Ground + 0.0245f);
            }
            Slab(mesh, p.RoofRed, 1148, 454, 1156, 523, Ground + 0.0175f, Ground + 0.021f);

            // 其他小門
            foreach (var g in new[] { new Vector2(561, 103), new Vector2(817, 103), new Vector2(976, 103), new Vector2(262, 759), new Vector2(561, 759), new Vector2(818, 759) })
            {
                Slab(mesh, p.RoofBrown, g.x - 16, g.y - 3, g.x - 11, g.y + 3, Ground, Ground + 0.009f);
                Slab(mesh, p.RoofBrown, g.x + 11, g.y - 3, g.x + 16, g.y + 3, Ground, Ground + 0.009f);
            }

            // 半戶外球場的屋頂：四根柱子加拱形頂
            const float eaveY = Ground + 0.024f;
            foreach (var x in new[] { 583f, 641f })
            foreach (var y in new[] { 601f, 676f, 749f })
                Slab(mesh, p.Wall, x - 1.5f, y - 1.5f, x + 1.5f, y + 1.5f, Ground, eaveY);
            const int segments = 8;
            for (var i = 0; i < segments; i++)
            {
                Vector3 Arch(int k, float py)
                {
                    var t = k / (float)segments;
                    return Point(Mathf.Lerp(580f, 646f, t), py, eaveY + Mathf.Sin(t * Mathf.PI) * 0.011f);
                }
                Vector3 a = Arch(i, 755), b = Arch(i, 690), c = Arch(i + 1, 690), d = Arch(i + 1, 755);
                mesh.Quad(p.RoofBrown, a, b, c, d);
                mesh.Quad(p.RoofBrown, d, c, b, a);
            }

            // 文化廊道兩側的矮燈柱
            for (var y = 120f; y < 755f; y += 42f)
            {
                if (y > 225f && y < 270f || y > 375f && y < 425f || y > 560f && y < 605f)
                    continue;
                foreach (var x in new[] { 808f, 828f })
                {
                    Slab(mesh, p.Trunk, x - 0.9f, y - 0.9f, x + 0.9f, y + 0.9f, Ground, Ground + 0.008f);
                    mesh.Blob(p.Gold, Point(x, y, Ground + 0.0092f), Vector3.one * 0.0016f);
                }
            }
        }

        static void BuildTree(LowPolyMesh mesh, Palette p, Vector2 at, int seed)
        {
            var size = 0.85f + (seed * 37 % 10) * 0.035f;
            var center = Point(at.x, at.y);
            Slab(mesh, p.Trunk, at.x - 1.6f, at.y - 1.6f, at.x + 1.6f, at.y + 1.6f, Ground, Ground + 0.008f * size);
            mesh.Blob(seed % 3 == 0 ? p.TreeDark : p.Tree, center + Vector3.up * 0.0125f * size, new Vector3(0.0085f, 0.0078f, 0.0085f) * size);
            mesh.Blob(seed % 3 == 0 ? p.Tree : p.TreeDark, center + new Vector3(0.0022f, 0.0185f, 0.001f) * size, new Vector3(0.0058f, 0.0055f, 0.0058f) * size);
        }

        static void BuildLabels(Transform map)
        {
            var font = LoadFont();
            var white = new Color32(255, 250, 236, 255);
            var brown = new Color32(110, 78, 52, 255);
            var green = new Color32(38, 70, 44, 255);

            foreach (var b in s_buildings)
            {
                if (b.Name.Length == 0)
                    continue;
                var area = b.Area;
                if (b.Floors >= 3 && area.height * Scale > 0.06f)
                    area.yMin += 18f;   // 讓開樓梯間
                FlatLabel(map, font, b.Name, area, Ground + HeightOf(b) + 0.0027f, white, 0.0125f);
            }

            FlatLabel(map, font, "景觀中庭", Rect.MinMaxRect(350, 470, 455, 502), Ground + Layer + 0.0005f, green, 0.011f);
            FlatLabel(map, font, "操場", Rect.MinMaxRect(1030, 650, 1100, 690), Ground + Layer + 0.0005f, green, 0.012f);
            FlatLabel(map, font, "第三學生宿舍預定地", Rect.MinMaxRect(280, 318, 515, 358), Ground + Layer + 0.0005f, brown, 0.0115f);
            FlatLabel(map, font, "北大路", Rect.MinMaxRect(320, 388, 430, 412), Ground + Layer + 0.0005f, brown, 0.011f);
            FlatLabel(map, font, "南大路", Rect.MinMaxRect(320, 568, 430, 592), Ground + Layer + 0.0005f, brown, 0.011f);
            FlatLabel(map, font, "機車停車場", Rect.MinMaxRect(757, 114, 798, 202), Ground + Layer + 0.0005f, brown, 0.011f);
            FlatLabel(map, font, "神農路", Rect.MinMaxRect(1160, 455, 1196, 523), Ground + 0.0003f, brown, 0.011f);
        }

        /// <summary>平放在表面上的文字。窄長的區域改成直排，和 2D 地圖一樣。</summary>
        static void FlatLabel(Transform map, TMP_FontAsset font, string text, Rect area, float height, Color color, float maxSize)
        {
            var width = area.width * Scale - 0.007f;
            var depth = area.height * Scale - 0.007f;
            var vertical = area.height > area.width * 1.25f && text.Length > 2;
            var size = vertical
                ? Mathf.Min(width, depth / (text.Length * 1.08f))
                : Mathf.Min(depth, width / text.Length);
            if (!vertical && text.Length >= 6 && depth > size * 2.4f)
            {
                // 長名稱折成兩行，字可以更大。
                var half = (text.Length + 1) / 2;
                text = text.Substring(0, half) + "\n" + text.Substring(half);
                size = Mathf.Min(depth / 2.3f, width / half);
            }
            if (vertical)
                text = string.Join("\n", text.ToCharArray());

            var label = CreateText("Label_" + text.Replace("\n", ""), map, font, text, Mathf.Min(size, maxSize), color,
                Point(area.center.x, area.center.y, height));
            label.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            label.lineSpacing = -35f;
        }

        /// <summary>建立 3D 文字，size 是字高（公尺）。</summary>
        public static TextMeshPro CreateText(string name, Transform parent, TMP_FontAsset font, string text, float size,
            Color color, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * 0.01f;   // TMP 在公釐尺寸下精度不足，用公分排版再縮小
            var label = go.AddComponent<TextMeshPro>();
            label.font = font;
            label.text = text;
            label.fontSize = size * 1000f;                  // TMP 3D 的字級 10 = 1 單位
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta = new Vector2(20f, 10f);
            // RectTransform 存檔時以 anchoredPosition 為準，只設 localPosition 重新載入後會跑掉。
            label.rectTransform.anchoredPosition3D = position;
            return label;
        }
    }
}

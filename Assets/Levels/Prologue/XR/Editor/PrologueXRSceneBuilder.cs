using System.Linq;
using TMPro;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEditor;
using UnityEngine;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;

namespace XunJiYiDa.Levels.Prologue.XR.Editor
{
    /// <summary>
    /// 產生序章 MR 場景 L_Prologue_XR：立體校園地圖、三個地點、三本書與書箱。
    /// 可以重複執行，會覆蓋場景與 Models 底下的模型。
    /// </summary>
    public static class PrologueXRSceneBuilder
    {
        const string Folder = "Assets/Levels/Prologue/XR";
        const string ScenePath = Folder + "/L_Prologue_XR.unity";
        const string MaterialFolder = Folder + "/Materials";

        static readonly Vector3 BookSize = new Vector3(0.046f, 0.06f, 0.0135f);   // 寬、高、厚

        sealed class Spot
        {
            public string Id, Name, BookName, BookHex, TextHex, Title, Body;
            public Vector2 Pin;   // CampusMap.png 的座標
        }

        // 地點與座標沿用 2D 版（PrologueCampusMapBuilder）；知識卡是它的精簡版，校對內容時兩邊要一起改。
        // 標題在 10 字內，內文每行 21 字內並自行換行，避免面板自動斷行留下孤字。
        static readonly Spot[] s_spots =
        {
            new Spot
            {
                Id = "red", BookName = "紅色", BookHex = "#B8322A", TextHex = "#D9483B",
                Name = "校門口", Pin = new Vector2(1098, 489), Title = "百年農林的起點",
                Body = "宜大的前身是日治時期設立的農林學校，\n從培育農業人才，發展成今天的綜合大學。\n2026 年，宜大迎來創校一百週年。",
            },
            new Spot
            {
                Id = "blue", BookName = "藍色", BookHex = "#27508C", TextHex = "#3D7CC9",
                Name = "噶瑪蘭文化廊道", Pin = new Vector2(818, 690), Title = "蘭陽平原的主人",
                Body = "噶瑪蘭族很早就生活在蘭陽平原，\n沿著河流與海岸建立聚落，稱為「社」。\n他們擅長捕魚、種稻，也以香蕉絲織布聞名。",
            },
            new Spot
            {
                Id = "yellow", BookName = "黃色", BookHex = "#E2A91C", TextHex = "#C99A1E",
                Name = "萬斌廳", Pin = new Vector2(924, 491), Title = "從土裡讀歷史",
                Body = "宜大校園底下有一座「宜蘭農校遺址」，\n出土了陶罐、瑪瑙珠與金屬飾品等文物。\n土層越深，年代通常越久遠。",
            },
        };

        [MenuItem("尋跡宜大/MR 原型/關卡/序章（L_Prologue_XR）", priority = 20)]
        static void Build()
        {
            if (!TryNewScene(out var scene))
                return;

            var root = CreateLevelRoot(new Vector2(0.95f, 0.6f)).transform;
            AddTestLauncher(root, LevelId.Prologue);

            var map = CampusMapModel.Build(root);
            var socket = BuildBookBox(root, out var slots);
            var landmarks = s_spots.Select(spot => BuildLandmark(root, spot)).ToArray();

            var controllerGo = new GameObject("PrologueXRController");
            controllerGo.transform.SetParent(root, false);
            var sfx = controllerGo.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0.6f;
            var controller = controllerGo.AddComponent<PrologueXRController>();

            SetRefs(controller, "landmarks", landmarks);
            SetRefs(controller, "boxSlots", slots);
            SetRef(controller, "bookBox", socket);
            SetRef(controller, "mapModel", map);
            SetRef(controller, "sfx", sfx);
            SetRef(controller, "clickClip", LoadClip("select_001"));
            SetRef(controller, "correctClip", LoadClip("drop_001"));
            SetRef(controller, "completeClip", LoadClip("confirmation_001"));

            AssetDatabase.SaveAssets();
            SaveScene(scene, ScenePath);
        }

        static CampusLandmark BuildLandmark(Transform root, Spot spot)
        {
            var go = new GameObject("Landmark_" + spot.Name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = CampusMapModel.Point(spot.Pin.x, spot.Pin.y);

            // 地面上的金色圓環，書出現後仍標示地點。
            var gold = CampusMapModel.Mat("Gold", "#EDB95A");
            var ring = new LowPolyMesh();
            ring.Ellipse(gold, Vector2.zero, Vector2.one * 0.014f, 0f, 0.0062f, 24, 0.85f);
            CampusMapModel.CreateModel("LandmarkBase", go.transform, ring);

            var pinRed = GetOrCreateMaterial(MaterialFolder + "/Pin_Waiting.mat", Hex("#D9432F"));
            var collected = GetOrCreateMaterial(MaterialFolder + "/Sign_Collected.mat", Hex("#4D8C5C"));
            var pinMesh = new LowPolyMesh();
            pinMesh.Ellipse(pinRed, Vector2.zero, Vector2.one * 0.0012f, 0.007f, 0.036f, 16, 8.5f);
            pinMesh.Blob(pinRed, new Vector3(0f, 0.04f, 0f), Vector3.one * 0.0135f);
            var pin = CampusMapModel.CreateModel("LandmarkPin", go.transform, pinMesh);
            var mark = CampusMapModel.CreateText("Mark", pin.transform, LoadFont(), "?", 0.02f, Color.white,
                new Vector3(0f, 0.0425f, -0.0142f));
            mark.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);

            var sign = Sign(go.transform, spot.Name, 0.1f);

            // 比圖釘大一圈的碰觸範圍，手把戳或射線瞄準都容易選到。
            var touch = new GameObject("Touch");
            touch.transform.SetParent(go.transform, false);
            touch.transform.localPosition = new Vector3(0f, 0.042f, 0f);
            touch.AddComponent<SphereCollider>().radius = 0.028f;
            var poke = MakePokeTarget(touch);

            var book = BuildBook(root, spot, go.transform.localPosition + new Vector3(0f, 0.045f, 0f));

            var landmark = go.AddComponent<CampusLandmark>();
            SetString(landmark, "displayName", spot.Name);
            SetString(landmark, "cardTitle", spot.Title);
            SetString(landmark, "cardBody", spot.Body);
            SetString(landmark, "bookName", spot.BookName);
            SetString(landmark, "bookColorHex", spot.TextHex);
            SetRef(landmark, "book", book);
            SetRef(landmark, "pokeTarget", poke);
            SetRef(landmark, "pin", pin.transform);
            SetRef(landmark, "signPlate", sign.Find("Plate").GetComponent<Renderer>());
            SetRef(landmark, "signText", sign.GetComponentInChildren<TMP_Text>());
            SetRef(landmark, "collectedMaterial", collected);
            return landmark;
        }

        /// <summary>立在地圖上的名牌，稍微後仰讓低頭看的玩家容易讀。</summary>
        static Transform Sign(Transform parent, string text, float height)
        {
            var paper = GetOrCreateMaterial(MaterialFolder + "/Sign.mat", Hex("#FAF4E9"));
            var sign = new GameObject("Sign").transform;
            sign.SetParent(parent, false);
            sign.localPosition = new Vector3(0f, height, 0f);
            sign.localRotation = Quaternion.Euler(25f, 0f, 0f);
            CreateBox("Plate", sign, Vector3.zero, new Vector3(text.Length * 0.0145f + 0.012f, 0.021f, 0.002f), paper, keepCollider: false);
            CampusMapModel.CreateText("Text", sign, LoadFont(), text, 0.0145f, new Color32(36, 61, 50, 255),
                new Vector3(0f, 0f, -0.0014f));
            return sign;
        }

        static XRGrabbable BuildBook(Transform root, Spot spot, Vector3 position)
        {
            var cover = GetOrCreateMaterial($"{MaterialFolder}/Book_{char.ToUpper(spot.Id[0])}{spot.Id.Substring(1)}.mat", Hex(spot.BookHex));
            var pages = GetOrCreateMaterial(MaterialFolder + "/Book_Pages.mat", Hex("#F3E6C8"));
            var gold = GetOrCreateMaterial(MaterialFolder + "/Book_Gold.mat", Hex("#E6B54A"));
            gold.SetFloat("_Metallic", 0.4f);
            gold.SetFloat("_Smoothness", 0.5f);

            var mesh = new LowPolyMesh();
            Vector3 half = BookSize / 2f;
            const float board = 0.0018f;
            // 書背在 -X，封面朝 -Z。
            mesh.Box(cover, new Vector3(-half.x, -half.y, -half.z), new Vector3(half.x, half.y, -half.z + board), true);
            mesh.Box(cover, new Vector3(-half.x, -half.y, half.z - board), new Vector3(half.x, half.y, half.z), true);
            mesh.Box(cover, new Vector3(-half.x - 0.0012f, -half.y, -half.z), new Vector3(-half.x + board, half.y, half.z), true);
            mesh.Box(pages, new Vector3(-half.x + board, -half.y + 0.002f, -half.z + board), new Vector3(half.x - 0.002f, half.y - 0.002f, half.z - board), true);

            // 書背的金色橫帶
            foreach (var y in new[] { -0.021f, -0.009f, 0.009f, 0.021f })
                mesh.Box(gold, new Vector3(-half.x - 0.0016f, y - 0.0009f, -half.z - 0.0003f), new Vector3(-half.x + 0.002f, y + 0.0009f, half.z + 0.0003f), true);

            // 封面、封底的金色邊框與中央菱形
            foreach (var side in new[] { -1f, 1f })
            {
                var z0 = side < 0f ? -half.z - 0.0003f : half.z;
                var z1 = z0 + 0.0003f;
                float l = -half.x + 0.0055f, r = half.x - 0.0035f, b = -half.y + 0.004f, t = half.y - 0.004f, w = 0.0009f;
                mesh.Box(gold, new Vector3(l, b, z0), new Vector3(r, b + w, z1), true);
                mesh.Box(gold, new Vector3(l, t - w, z0), new Vector3(r, t, z1), true);
                mesh.Box(gold, new Vector3(l, b + w, z0), new Vector3(l + w, t - w, z1), true);
                mesh.Box(gold, new Vector3(r - w, b + w, z0), new Vector3(r, t - w, z1), true);
                var z = side < 0f ? z0 : z1;
                Vector3 up = new Vector3(0.001f, 0.013f, z), down = new Vector3(0.001f, -0.013f, z),
                    left = new Vector3(-0.0075f, 0f, z), right = new Vector3(0.0095f, 0f, z);
                if (side < 0f) mesh.Quad(gold, left, up, right, down);
                else mesh.Quad(gold, left, down, right, up);
            }

            var book = CampusMapModel.CreateModel("Book_" + spot.Id, root, mesh);
            book.transform.localPosition = position;
            book.transform.localRotation = Quaternion.Euler(12f, 14f, 0f);
            book.AddComponent<BoxCollider>().size = BookSize + new Vector3(0.012f, 0.012f, 0.016f);
            return MakeGrabbable(book, spot.Id);
        }

        /// <summary>「知識之林」的書箱，位置和 2D 地圖相同：圖資大樓西側的草坪。</summary>
        static XRSnapSocket BuildBookBox(Transform root, out Transform[] slots)
        {
            var wood = GetOrCreateMaterial(MaterialFolder + "/BookBox.mat", Hex("#A8703C"));
            var trim = GetOrCreateMaterial(MaterialFolder + "/BookBox_Trim.mat", Hex("#7B4E28"));
            var brass = GetOrCreateMaterial(MaterialFolder + "/Book_Gold.mat", Hex("#E6B54A"));

            const float w = 0.031f, d = 0.0285f, h = 0.034f, t = 0.0035f;   // 半寬、半深、高、板厚
            var mesh = new LowPolyMesh();
            mesh.Box(trim, new Vector3(-w, 0f, -d), new Vector3(w, 0.003f, d));
            foreach (var row in new[] { 0f, 1f, 2f })
            {
                // 每面三片木板，中間留縫
                float y0 = 0.003f + row * 0.0104f, y1 = y0 + 0.0097f;
                mesh.Box(wood, new Vector3(-w, y0, -d), new Vector3(w, y1, -d + t), true);
                mesh.Box(wood, new Vector3(-w, y0, d - t), new Vector3(w, y1, d), true);
                mesh.Box(wood, new Vector3(-w, y0, -d + t), new Vector3(-w + t, y1, d - t), true);
                mesh.Box(wood, new Vector3(w - t, y0, -d + t), new Vector3(w, y1, d - t), true);
            }
            foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
            {
                Vector3 corner = new Vector3(sx * (w - 0.002f), 0f, sz * (d - 0.002f));
                mesh.Box(trim, corner + new Vector3(-0.003f, 0f, -0.003f), corner + new Vector3(0.003f, h, 0.003f));
                mesh.Box(brass, corner + new Vector3(-0.0035f, h - 0.004f, -0.0035f), corner + new Vector3(0.0035f, h + 0.001f, 0.0035f), true);
                mesh.Box(brass, corner + new Vector3(-0.0035f, 0f, -0.0035f), corner + new Vector3(0.0035f, 0.004f, 0.0035f));
            }

            var box = CampusMapModel.CreateModel("BookBox", root, mesh).transform;
            box.localPosition = CampusMapModel.Point(766, 295);

            slots = new Transform[s_spots.Length];
            for (var i = 0; i < slots.Length; i++)
            {
                slots[i] = new GameObject($"Slot_{i + 1}").transform;
                slots[i].SetParent(box, false);
                slots[i].localPosition = new Vector3((i - 1) * 0.0165f, 0.0035f + BookSize.y / 2f, 0f);
                slots[i].localRotation = Quaternion.Euler(0f, -90f, 0f);   // 書背朝向玩家
            }
            Sign(box, "知識之林", 0.1f);

            var socketGo = new GameObject("BoxSocket");
            socketGo.transform.SetParent(box, false);
            socketGo.transform.localPosition = new Vector3(0f, 0.045f, 0f);
            // 能不能收由 PrologueXRController 判斷，插槽本身不鎖、可重複使用。
            return MakeSocket(socketGo, 0.05f, null, lockOnAccept: false, singleUse: false);
        }

        static AudioClip LoadClip(string name)
        {
            var path = $"Assets/Levels/Prologue/Audio/{name}.ogg";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
                Debug.LogWarning($"[序章 MR] 找不到音效 {path}");
            return clip;
        }
    }
}

using System;
using System.Linq;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;

namespace XunJiYiDa.Levels.Dig.XR.Editor
{
    /// <summary>只產生 Dig 自己的灰盒資產與場景，不變更 Build Settings。</summary>
    public static class DigXRSceneBuilder
    {
        public const string ScenePath = "Assets/Levels/Dig/XR/L_Dig_XR.unity";
        const string Folder = "Assets/Levels/Dig/XR";
        const int Columns = 8, Rows = 8;
        const float Width = .24f, Depth = .23f;

        [MenuItem("尋跡宜大/MR 原型/關卡/考古小隊（L_Dig_XR）", priority = 21)]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("請先停止 Play 再建立 Dig 場景。");
            // 不儲存或關閉其他人的未儲存場景，也不彈出無人可回答的對話框。
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                if (EditorSceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("目前有未儲存的場景，請先自行儲存或關閉後再建立 Dig。");
            if (!TryNewScene(out var scene)) return;

            var root = CreateLevelRoot(new Vector2(1, .6f));
            AddTestLauncher(root.transform, LevelId.Dig);
            var light = new GameObject("DigLight").AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.transform.localRotation = Quaternion.Euler(50, -25, 0);
            light.type = LightType.Directional;
            light.intensity = .8f;
            light.shadows = LightShadows.None;

            var wood = Material("TrayWood", "#A77B50");
            var soil = Material("Soil", "#805C3C");
            var bristles = Material("Bristles", "#E8D6AA");
            var gold = Material("GoldPlaceholder", "#D7AE42");
            var agate = Material("AgatePlaceholder", "#A65E49");
            var pottery = Material("PotteryPlaceholder", "#C6A184");
            var ink = Material("Pattern", "#533E32");

            CreateBox("ShallowTray", root.transform, new Vector3(0, .009f, .015f), new Vector3(.9f, .018f, .29f), wood);
            CreateBox("BackRim", root.transform, new Vector3(0, .027f, .165f), new Vector3(.92f, .036f, .015f), wood);
            CreateBox("LeftRim", root.transform, new Vector3(-.46f, .027f, .015f), new Vector3(.015f, .036f, .315f), wood);
            CreateBox("RightRim", root.transform, new Vector3(.46f, .027f, .015f), new Vector3(.015f, .036f, .315f), wood);

            var controllerObject = new GameObject("DigController");
            controllerObject.transform.SetParent(root.transform, false);
            var controller = controllerObject.AddComponent<DigXRController>();
            var flow = controllerObject.AddComponent<DigXRFlow>();
            SetRef(flow, "controller", controller);
            SetRef(flow, "knowledge", Knowledge());
            var zones = new DigXRBrushSurface[3];
            var views = new DigSoilMeshView[3];
            for (int i = 0; i < 3; i++)
            {
                var zone = new GameObject("SoilZone_" + (i + 1));
                zone.transform.SetParent(root.transform, false);
                zone.transform.localPosition = new Vector3((i - 1) * .29f, .019f, .015f);
                var collider = zone.AddComponent<BoxCollider>();
                collider.isTrigger = true;
                collider.center = new Vector3(0, .025f, 0);
                collider.size = new Vector3(Width, .05f, Depth);
                zones[i] = zone.AddComponent<DigXRBrushSurface>();
                zones[i].ConfigureGrid(Columns, Rows, Width, Depth, MakeMask(i));

                var soilObject = new GameObject("GridSoilMesh");
                soilObject.transform.SetParent(zone.transform, false);
                soilObject.AddComponent<MeshFilter>().sharedMesh = PreviewMesh();
                var renderer = soilObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = soil;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                views[i] = soilObject.AddComponent<DigSoilMeshView>();
                SetRef(views[i], "controller", controller);
                SetRef(views[i], "surface", zones[i]);

                var artifact = new GameObject("ArtifactModelSlot");
                artifact.transform.SetParent(zone.transform, false);
                artifact.transform.localPosition = new Vector3(0, .003f, 0);
                var placeholder = new GameObject("Placeholder");
                placeholder.transform.SetParent(artifact.transform, false);
                placeholder.transform.localPosition = new Vector3(0, -.003f, 0);
                var modelView = artifact.AddComponent<DigArtifactView>();
                SetRef(modelView, "placeholder", placeholder);

                if (i == 0)
                    CreateBox("GoldFoilPlaceholder", placeholder.transform, new Vector3(0, .011f, 0), new Vector3(.14f, .016f, .12f), gold, false);
                else if (i == 1)
                    CreatePrimitive(PrimitiveType.Sphere, "AgateBeadPlaceholder", placeholder.transform,
                        new Vector3(0, .011f, 0), new Vector3(.14f, .016f, .14f), agate, false);
                else
                {
                    CreateBox("PotteryFragmentPlaceholder", placeholder.transform, new Vector3(0, .011f, 0),
                        new Vector3(.15f, .016f, .11f), pottery, false);
                    for (int stripe = 0; stripe < 3; stripe++)
                        CreateBox("PatternStripe_" + stripe, placeholder.transform, new Vector3(0, .020f, (stripe - 1) * .025f),
                            new Vector3(.11f, .002f, .005f), ink, false);
                }
            }
            SetRefs(controller, "surfaces", new UnityEngine.Object[] { zones[0], zones[1], zones[2] });

            var brushObject = new GameObject("DigBrush");
            brushObject.transform.SetParent(root.transform, false);
            brushObject.transform.localPosition = new Vector3(.30f, .07f, -.23f);
            CreateBox("Handle", brushObject.transform, Vector3.zero, new Vector3(.025f, .025f, .16f), wood);
            CreateBox("Bristles", brushObject.transform, new Vector3(0, -.005f, .095f), new Vector3(.05f, .025f, .04f), bristles);
            var tip = new GameObject("Tip").transform;
            tip.SetParent(brushObject.transform, false);
            tip.localPosition = new Vector3(0, -.018f, .095f);
            var brush = MakeGrabbable(brushObject, "dig-brush");
            SetRef(flow, "brush", brush);
            var tool = brushObject.AddComponent<BrushTool>();
            SetRef(tool, "tip", tip);
            var toolSettings = new SerializedObject(tool);
            toolSettings.FindProperty("radius").floatValue = .026f;
            toolSettings.ApplyModifiedPropertiesWithoutUndo();

            var uiObject = new GameObject("DigGrayboxUI");
            uiObject.transform.SetParent(root.transform, false);
            var ui = uiObject.AddComponent<DigXRGrayboxUI>();
            SetRef(ui, "flow", flow);
            SetVector3(ui, "panelPosition", new Vector3(0, .20f, .25f));
            var audio = controllerObject.AddComponent<DigXRAudio>();
            SetRef(audio, "controller", controller);
            SetRef(audio, "flow", flow);
            SetRef(audio, "tool", tool);
            SetRefs(audio, "surfaces", new UnityEngine.Object[] { zones[0], zones[1], zones[2] });
            CopyOriginalAudio(audio);
            SaveScene(scene, ScenePath, addToBuild: false);
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { Folder }))
                AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid)));
        }

        static bool[] MakeMask(int artifact)
        {
            var mask = new bool[Columns * Rows];
            for (int row = 0; row < Rows; row++)
            for (int col = 0; col < Columns; col++)
            {
                float x = (col + .5f) * Width / Columns - Width / 2;
                float z = (row + .5f) * Depth / Rows - Depth / 2;
                mask[row * Columns + col] = artifact == 1 ? x * x + z * z <= .07f * .07f
                    : Mathf.Abs(x) <= (artifact == 0 ? .07f : .075f) && Mathf.Abs(z) <= (artifact == 0 ? .06f : .055f);
            }
            return mask;
        }

        static Mesh PreviewMesh()
        {
            const string path = Folder + "/Meshes/SoilGrid.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;
            EnsureFolder(Folder + "/Meshes");
            var mask = new bool[Columns * Rows];
            for (int i = 0; i < mask.Length; i++) mask[i] = true;
            var mesh = DigSoilMeshView.CreateMesh(new DigSoilGrid(Columns, Rows, Width, Depth, mask));
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static Material Material(string name, string hex) => GetOrCreateMaterial(Folder + "/Materials/" + name + ".mat", Hex(hex));

        static DigXRKnowledgeCatalog Knowledge()
        {
            const string path = Folder + "/Data/DigXRKnowledge.asset";
            var existing = AssetDatabase.LoadAssetAtPath<DigXRKnowledgeCatalog>(path);
            if (existing != null) return existing;
            var source = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Levels/Dig/DigArtifactCatalog.asset"));
            var entries = source.FindProperty("entries");
            var cards = new DigXRKnowledgeEntry[entries.arraySize];
            for (int i = 0; i < cards.Length; i++)
            {
                var item = entries.GetArrayElementAtIndex(i);
                cards[i] = new DigXRKnowledgeEntry(item.FindPropertyRelative("id").stringValue,
                    item.FindPropertyRelative("displayName").stringValue, item.FindPropertyRelative("introduction").stringValue,
                    item.FindPropertyRelative("source").stringValue, item.FindPropertyRelative("illustration").objectReferenceValue as Sprite);
            }
            var catalog = ScriptableObject.CreateInstance<DigXRKnowledgeCatalog>();
            catalog.Configure(cards);
            EnsureFolder(Folder + "/Data");
            AssetDatabase.CreateAsset(catalog, path);
            return catalog;
        }

        static void CopyOriginalAudio(DigXRAudio target)
        {
            var preview = EditorSceneManager.OpenPreviewScene("Assets/Levels/Dig/L_Dig.unity");
            try
            {
                var original = preview.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true))
                    .FirstOrDefault(component => component != null && component.GetType().Name == "DigLevelAudio");
                if (original == null) throw new InvalidOperationException("原版 Dig 音效設定遺失。");
                var source = new SerializedObject(original);
                foreach (string name in new[] { "buttonClick", "brushLoop", "artifactDiscovery", "artifactDamage", "challengeSuccess", "challengeFailure", "levelBgm" })
                    SetRef(target, name, source.FindProperty(name).objectReferenceValue);
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }
    }
}

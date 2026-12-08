using System;
using System.Linq;
using TMPro;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;
namespace XunJiYiDa.Levels.Strata.XR.Editor
{
    /// <summary>只建立 Strata MR 資產；不變更 Build Settings 或原版場景。</summary>
    public static class StrataXRSceneBuilder
    {
        public const string Folder = "Assets/Levels/Strata/XR";
        public const string ScenePath = Folder + "/L_Strata_XR.unity";
        [MenuItem("尋跡宜大/MR 原型/關卡/地層解碼（L_Strata_XR）", priority = 22)]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("請先停止 Play。");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("請先儲存或關閉未儲存場景，再重建 Strata 灰盒。");
            if (!TryNewScene(out var scene)) return;
            var root = CreateLevelRoot(new Vector2(1, .6f)); AddTestLauncher(root.transform, LevelId.Strata);
            var light = new GameObject("StrataLight"); light.transform.SetParent(root.transform, false);
            light.transform.localRotation = Quaternion.Euler(45, -25, 0);
            var illumination = light.AddComponent<Light>(); illumination.type = LightType.Directional; illumination.intensity = .8f; illumination.shadows = LightShadows.None;
            var cream = Mat("Tray", "#E8DCC4"); var brick = Mat("Brick", "#A87353"); var glass = Mat("Glass", "#4F8D86");
            var pottery = Mat("Pottery", "#BD925E"); var well = Mat("Socket", "#557C63");
            CreateBox("Tray", root.transform, new Vector3(0, .008f, -.18f), new Vector3(.94f, .016f, .22f), cream);
            var first = Child("LayerStage", root.transform); var second = Child("PatternStage", root.transform);
            var controllerGo = Child("StrataXRController", root.transform);
            var controller = controllerGo.AddComponent<StrataXRController>(); var content = Content();
            SetRef(controller, "content", content); SetRef(controller, "layerRoot", first); SetRef(controller, "patternRoot", second);
            var layerSockets = new XRSnapSocket[4];
            string[] names = { "表土層", "堆積土層", "舊社文化層", "生土層" };
            string[] colors = { "#9D805D", "#AF9873", "#80674F", "#C6B88E" };
            for (int i = 0; i < 4; i++)
            {
                float y = .35f - i * .1f;
                CreateBox("Layer_" + (i + 1), first.transform, new Vector3(-.23f, y, .17f), new Vector3(.42f, .09f, .09f), Mat("Layer" + i, colors[i]));
                Label(names[i], first.transform, new Vector3(-.23f, y, .117f), 2.1f, .25f);
                var socketGo = Child("LayerSocket_" + (i + 1), first.transform); socketGo.transform.localPosition = new Vector3(-.23f, y, .06f);
                layerSockets[i] = Socket(socketGo, new Vector3(.28f, .045f, .13f));
                CreateBox("PlacementShelf_" + i, first.transform, new Vector3(-.23f, y - .027f, .06f), new Vector3(.30f, .008f, .13f), well, false);
            }
            var artifacts = new XRGrabbable[3]; string[] ids = { "brick_fragment", "glass_bead", "pottery_fragment" };
            for (int i = 0; i < 3; i++)
            {
                var item = Child("Artifact_" + ids[i], first.transform); item.transform.localPosition = new Vector3((i - 1) * .27f, .05f, -.18f);
                item.AddComponent<BoxCollider>().size = new Vector3(.11f, .045f, .07f);
                var placeholder = Child("Placeholder", item.transform);
                if (i == 1) CreatePrimitive(PrimitiveType.Sphere, "Bead", placeholder.transform, Vector3.zero, new Vector3(.065f, .04f, .065f), glass, false);
                else CreateBox("Fragment", placeholder.transform, Vector3.zero, new Vector3(.11f, .035f, .07f), i == 0 ? brick : pottery, false);
                var slot = Child("ModelSlot", item.transform).AddComponent<StrataModelSlot>(); SetRef(slot, "placeholder", placeholder);
                artifacts[i] = MakeGrabbable(item, ids[i]);
                Label(content.Card(i).Title, item.transform, new Vector3(0, .043f, 0), 1.5f, .16f);
            }
            var patterns = new XRGrabbable[3]; var completed = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                var item = Child("Pattern_" + i, second.transform); item.transform.localPosition = new Vector3((i - 1) * .27f, .05f, -.18f);
                item.AddComponent<BoxCollider>().size = new Vector3(.17f, .025f, .085f);
                var placeholder = Child("Placeholder", item.transform);
                CreateBox("CardBase", placeholder.transform, Vector3.zero, new Vector3(.18f, .012f, .09f), cream, false);
                PatternVisual(placeholder.transform, i, content, new Vector3(0, .008f, 0));
                var slot = Child("ModelSlot", item.transform).AddComponent<StrataModelSlot>(); SetRef(slot, "placeholder", placeholder);
                patterns[i] = MakeGrabbable(item, "pattern_" + (char)('a' + i));
                completed[i] = Child("CompletedPattern_" + i, second.transform);
                completed[i].transform.localPosition = new Vector3((i - 1) * .26f, .04f, .17f);
                PatternVisual(completed[i].transform, i, content, Vector3.zero);
                Label(content.PatternName(i) + " ✓", completed[i].transform, new Vector3(0, .045f, .02f), 1.5f, .20f);
                completed[i].SetActive(false);
            }
            CreateBox("PotteryDisplay", second.transform, new Vector3(0, .025f, .01f), new Vector3(.26f, .05f, .16f), pottery);
            var target = Child("PatternSocket", second.transform); target.transform.localPosition = new Vector3(0, .075f, .01f);
            var patternSocket = Socket(target, new Vector3(.25f, .10f, .16f));
            Label("紋飾配對槽", second.transform, new Vector3(0, .105f, .01f), 1.7f, .26f);
            SetRefs(controller, "artifacts", artifacts); SetRefs(controller, "patterns", patterns); SetRefs(controller, "layers", layerSockets);
            SetRefs(controller, "completedPatterns", completed); SetRef(controller, "patternSocket", patternSocket);
            var ui = Child("StrataGrayboxUI", root.transform).AddComponent<StrataXRGrayboxUI>(); SetRef(ui, "controller", controller);
            var audio = controllerGo.AddComponent<StrataXRAudio>(); SetRef(audio, "controller", controller); CopyAudio(audio);
            SaveScene(scene, ScenePath, addToBuild: false);
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { Folder }))
                AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid)));
        }
        static GameObject Child(string name, Transform parent) { var go = new GameObject(name); go.transform.SetParent(parent, false); return go; }
        static Material Mat(string name, string color) => GetOrCreateMaterial(Folder + "/Materials/" + name + ".mat", Hex(color));
        static XRSnapSocket Socket(GameObject go, Vector3 size)
        {
            var point = Child("Attach", go.transform).transform;
            var socket = MakeSocket(go, .06f, null, false, false, point);
            UnityEngine.Object.DestroyImmediate(go.GetComponent<SphereCollider>());
            var trigger = go.AddComponent<BoxCollider>(); trigger.isTrigger = true; trigger.size = size;
            var interactor = go.GetComponent<XRSocketInteractor>();
            interactor.attachTransform = point; interactor.showInteractableHoverMeshes = false;
            return socket;
        }
        static void Label(string text, Transform parent, Vector3 position, float fontSize, float width)
        {
            var label = Child("Label_" + text, parent).AddComponent<TextMeshPro>();
            label.transform.localPosition = position; label.font = LoadFont(); label.text = text; label.fontSize = fontSize;
            label.color = Hex("#203D32"); label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(width, .05f); label.textWrappingMode = TextWrappingModes.NoWrap;
        }
        static void PatternVisual(Transform parent, int index, StrataXRContent content, Vector3 position)
        {
            EnsureFolder(Folder + "/Meshes"); EnsureFolder(Folder + "/Materials");
            string path = Folder + "/Meshes/Pattern_" + index + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                var sprite = content.Pattern(index); var crop = content.Region(index); Rect rect = sprite.rect;
                float x = (rect.x + crop.x * rect.width) / sprite.texture.width, y = (rect.y + crop.y * rect.height) / sprite.texture.height;
                float w = crop.width * rect.width / sprite.texture.width, h = crop.height * rect.height / sprite.texture.height;
                mesh = new Mesh { name = "StrataPattern_" + index,
                    vertices = new[] { new Vector3(-.08f,0,-.027f), new Vector3(.08f,0,-.027f), new Vector3(.08f,0,.027f), new Vector3(-.08f,0,.027f) },
                    uv = new[] { new Vector2(x,y), new Vector2(x+w,y), new Vector2(x+w,y+h), new Vector2(x,y+h) }, triangles = new[] { 0,2,1,0,3,2 } };
                mesh.RecalculateNormals(); mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh, path);
            }
            var mat = GetOrCreateMaterial(Folder + "/Materials/Pattern_" + index + ".mat", Color.white);
            mat.mainTexture = content.Pattern(index).texture;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", content.Pattern(index).texture);
            var face = Child("PatternVisual", parent); face.transform.localPosition = position;
            face.AddComponent<MeshFilter>().sharedMesh = mesh; face.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }
        static StrataXRContent Content()
        {
            const string path = Folder + "/Data/StrataXRContent.asset";
            var existing = AssetDatabase.LoadAssetAtPath<StrataXRContent>(path); if (existing != null) return existing;
            var knowledge = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Levels/Strata/Resources/StrataKnowledgeCatalog.asset"));
            var entries = knowledge.FindProperty("entries"); var cards = new StrataXRKnowledgeEntry[3];
            for (int i = 0; i < 3; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i); cards[i] = new StrataXRKnowledgeEntry(entry.FindPropertyRelative("id").stringValue,
                    entry.FindPropertyRelative("title").stringValue, entry.FindPropertyRelative("body").stringValue,
                    entry.FindPropertyRelative("source").stringValue, entry.FindPropertyRelative("image").objectReferenceValue as Sprite);
            }
            var questions = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Levels/Strata/StrataPatternQuestionSet.asset"));
            var list = questions.FindProperty("questions"); var sprites = new Sprite[3]; var crops = new Rect[3];
            for (int i = 0; i < 3; i++) { var q = list.GetArrayElementAtIndex(i); sprites[i] = q.FindPropertyRelative("artifactImage").objectReferenceValue as Sprite; crops[i] = q.FindPropertyRelative("focusRegion").rectValue; }
            var data = ScriptableObject.CreateInstance<StrataXRContent>(); data.Configure(cards, sprites, crops,
                questions.FindProperty("contentNotice").stringValue, questions.FindProperty("source").stringValue);
            EnsureFolder(Folder + "/Data"); AssetDatabase.CreateAsset(data, path); return data;
        }
        static void CopyAudio(StrataXRAudio target)
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Levels/Strata/L_Strata.unity");
            try
            {
                var original = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<MonoBehaviour>(true)).First(c => c != null && c.GetType().Name == "StrataLevelAudio");
                var source = new SerializedObject(original);
                foreach (string name in new[] { "buttonClick", "correct", "incorrect", "failure", "stageSwitch", "levelBgm" }) SetRef(target, name, source.FindProperty(name).objectReferenceValue);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}

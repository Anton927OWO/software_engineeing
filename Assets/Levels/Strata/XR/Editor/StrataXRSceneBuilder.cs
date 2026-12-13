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
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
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
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                var existing = EditorSceneManager.OpenScene(ScenePath);
                if (existing.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<StrataXRController>(true)).Any())
                {
                    UpgradePresentation(existing);
                    SaveScene(existing, ScenePath, addToBuild: false);
                    SaveMaterials();
                    return;
                }
            }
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
            UpgradePresentation(scene);
            SaveScene(scene, ScenePath, addToBuild: false);
            SaveMaterials();
        }
        static void SaveMaterials()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { Folder }))
                AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid)));
        }
        static void UpgradePresentation(Scene scene)
        {
            var root = scene.GetRootGameObjects().Single(r => r.GetComponent<XRLevelRoot>() != null);
            var controller = root.GetComponentInChildren<StrataXRController>(true);
            var config = new SerializedObject(controller);
            var content = config.FindProperty("content").objectReferenceValue as StrataXRContent;
            var controls = controller.GetComponent<StrataXRSimulatorControls>();
            if (controls == null) controls = controller.gameObject.AddComponent<StrataXRSimulatorControls>();
            SetRef(controls, "controller", controller);
            var ui = root.GetComponentInChildren<StrataXRGrayboxUI>(true);
            var uiConfig = new SerializedObject(ui);
            if ((uiConfig.FindProperty("panelPosition").vector3Value - new Vector3(0, .36f, .25f)).sqrMagnitude < .000001f)
                SetVector3(ui, "panelPosition", new Vector3(.36f, .08f, .16f));

            if ((uiConfig.FindProperty("panelPosition").vector3Value - new Vector3(.29f, .18f, .23f)).sqrMagnitude < .000001f)
                SetVector3(ui, "panelPosition", new Vector3(.36f, .08f, .16f));
            if ((uiConfig.FindProperty("panelPosition").vector3Value - new Vector3(.36f, .08f, .16f)).sqrMagnitude < .000001f)
                SetVector3(ui, "panelPosition", new Vector3(.46f, .08f, .10f));
            if (Mathf.Abs(uiConfig.FindProperty("hudScale").floatValue - .55f) < .0001f)
            {
                var sizeConfig = new SerializedObject(ui);
                sizeConfig.FindProperty("hudScale").floatValue = .70f;
                sizeConfig.ApplyModifiedPropertiesWithoutUndo();
            }
            var hudConfig = new SerializedObject(ui);
            var hudOffset = hudConfig.FindProperty("hudViewOffset");
            if ((hudOffset.vector3Value - new Vector3(.48f, .10f, 1.05f)).sqrMagnitude < .000001f)
            {
                hudOffset.vector3Value = new Vector3(.36f, .07f, .75f);
                hudConfig.ApplyModifiedPropertiesWithoutUndo();
            }
            hudConfig.Update();
            if ((hudOffset.vector3Value - new Vector3(.36f, .07f, .75f)).sqrMagnitude < .000001f)
                hudOffset.vector3Value = new Vector3(.28f, .05f, .55f);
            var menuDistance = hudConfig.FindProperty("menuDistance");
            if (Mathf.Abs(menuDistance.floatValue - .65f) < .0001f) menuDistance.floatValue = .50f;
            hudConfig.ApplyModifiedPropertiesWithoutUndo();
            hudConfig.Update();
            if ((hudOffset.vector3Value - new Vector3(.28f, .05f, .55f)).sqrMagnitude < .000001f)
                hudOffset.vector3Value = new Vector3(.32f, .06f, .65f);
            if (Mathf.Abs(menuDistance.floatValue - .50f) < .0001f) menuDistance.floatValue = .58f;
            hudConfig.ApplyModifiedPropertiesWithoutUndo();
            string[] layerNames = { "表土層", "堆積土層", "舊社文化層", "生土層" };
            var layerStage = (GameObject)config.FindProperty("layerRoot").objectReferenceValue;
            for (int i = 0; i < layerNames.Length; i++)
            {
                var label = layerStage.GetComponentsInChildren<TextMeshPro>(true).First(t => t.text == layerNames[i]);
                // 名稱獨立放在斷面右側，不被前方吸附平台或已歸位文物遮住。
                label.transform.localPosition = new Vector3(.06f, .35f - i * .1f, .111f);
                label.rectTransform.sizeDelta = new Vector2(.18f, .065f);
                label.fontStyle = FontStyles.Bold;
                label.color = Hex("#FFF4D8");
                var backing = layerStage.transform.Find("LayerNameBacking_" + i);
                if (backing == null)
                    CreateBox("LayerNameBacking_" + i, layerStage.transform,
                        new Vector3(.045f, .35f - i * .1f, .119f), new Vector3(.134f, .049f, .004f),
                        Mat("LayerNameBacking", "#FFF4D8"), false);
                backing = layerStage.transform.Find("LayerNameBacking_" + i);
                backing.localPosition = new Vector3(.06f, .35f - i * .1f, .119f);
                backing.localScale = new Vector3(.194f, .069f, .004f);
                backing.GetComponent<MeshRenderer>().sharedMaterial = Mat("LayerNameDark", "#493B2C");
                // 僅隱藏灰盒平台渲染，不變更插槽、碰撞或附著點。
                var shelf = layerStage.transform.Find("PlacementShelf_" + i);
                if (shelf != null) shelf.GetComponent<MeshRenderer>().enabled = false;
                if (layerStage.transform.Find("PlacementFrame_" + i) == null)
                {
                    var frame = Child("PlacementFrame_" + i, layerStage.transform);
                    frame.transform.localPosition = new Vector3(-.23f, .35f - i * .1f - .022f, .06f);
                    var edge = Mat("PlacementFrame", "#E6D39B");
                    CreateBox("Front", frame.transform, new Vector3(0, 0, -.065f), new Vector3(.30f, .002f, .003f), edge, false);
                    CreateBox("Back", frame.transform, new Vector3(0, 0, .065f), new Vector3(.30f, .002f, .003f), edge, false);
                    CreateBox("Left", frame.transform, new Vector3(-.15f, 0, 0), new Vector3(.003f, .002f, .13f), edge, false);
                    CreateBox("Right", frame.transform, new Vector3(.15f, 0, 0), new Vector3(.003f, .002f, .13f), edge, false);
                }
            }

            foreach (string field in new[] { "artifacts", "patterns" })
            {
                var list = config.FindProperty(field);
                for (int i = 0; i < list.arraySize; i++)
                {
                    var item = (XRGrabbable)list.GetArrayElementAtIndex(i).objectReferenceValue;
                    var slot = item.GetComponentInChildren<StrataModelSlot>(true);
                    if (slot.ModelPrefab == null)
                    {
                        SetVector3(slot, "fitSize", field == "artifacts" ? new Vector3(.11f, .04f, .07f) : new Vector3(.18f, .012f, .09f));
                        if (field == "artifacts")
                        {
                            slot.transform.localPosition = new Vector3(0, -.02f, 0);
                            SetRef(slot, "modelPrefab", OriginalArtifact(i, content));
                        }
                    }
                    if (field == "artifacts" && slot.ModelPrefab != null &&
                        AssetDatabase.GetAssetPath(slot.ModelPrefab).StartsWith(Folder + "/Prefabs/OriginalArtifact_"))
                        SetVector3(slot, "fitSize", new Vector3(.145f, .055f, .10f));
                    var grab = item.GetComponent<XRGrabInteractable>();
                    if (grab.attachTransform == null)
                    {
                        grab.attachTransform = Child("GripPoint", item.transform).transform;
                        grab.useDynamicAttach = false;
                        grab.farAttachMode = InteractableFarAttachMode.Near;
                    }
                    var feedback = item.GetComponent<StrataXRGrabFeedback>();
                    if (feedback == null) feedback = item.gameObject.AddComponent<StrataXRGrabFeedback>();
                    SetRef(feedback, "controller", controller);
                    if (field == "artifacts")
                    {
                        var feedbackSettings = new SerializedObject(feedback);
                        feedbackSettings.FindProperty("artifactIndex").intValue = i;
                        feedbackSettings.ApplyModifiedPropertiesWithoutUndo();
                        var name = item.GetComponentsInChildren<TextMeshPro>(true).FirstOrDefault(t => t.text == content.Card(i).Title);
                        if (name != null) SetRef(feedback, "nameIndicator", name.gameObject);
                        var complete = item.transform.Find("PlacedIndicator");
                        if (complete == null)
                        {
                            Label(content.Card(i).Title + "｜已歸層", item.transform, new Vector3(0, .043f, 0), 1.4f, .27f);
                            complete = item.transform.GetChild(item.transform.childCount - 1); complete.name = "PlacedIndicator";
                            complete.gameObject.SetActive(false);
                        }
                        SetRef(feedback, "completedIndicator", complete.gameObject);
                    }
                }
            }
            var first = (GameObject)config.FindProperty("layerRoot").objectReferenceValue;
            var second = (GameObject)config.FindProperty("patternRoot").objectReferenceValue;
            EnsureEnvironmentSlot(root.transform, "TrayModelSlot", new Vector3(0, 0, -.18f), new Vector3(.94f, .016f, .22f), new[] { root.transform.Find("Tray").gameObject });
            var traySlot = root.transform.Find("TrayModelSlot").GetComponent<StrataModelSlot>();
            if (traySlot.ModelPrefab == null)
                foreach (var renderer in traySlot.GetComponentsInChildren<MeshRenderer>(true))
                    renderer.sharedMaterial = Mat("ExcavationCloth", "#9B8463");
            var layers = Enumerable.Range(1, 4).Select(i => first.transform.Find("Layer_" + i).gameObject).ToArray();
            EnsureEnvironmentSlot(first.transform, "LayerSectionModelSlot", new Vector3(-.23f, .005f, .17f), new Vector3(.42f, .39f, .09f), layers);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Levels/Strata/Art/StrataLayers.png");
            for (int i = 0; i < 4; i++)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Layer" + i + ".mat");
                if (material != null && material.GetTexture("_BaseMap") == null)
                {
                    material.SetTexture("_BaseMap", texture);
                    material.SetColor("_BaseColor", Color.white);
                    material.SetTextureScale("_BaseMap", new Vector2(1, .25f));
                    material.SetTextureOffset("_BaseMap", new Vector2(0, (3 - i) * .25f));
                    EditorUtility.SetDirty(material);
                }
            }
            EnsureEnvironmentSlot(second.transform, "PotteryDisplayModelSlot", new Vector3(0, 0, .01f), new Vector3(.26f, .05f, .16f), new[] { second.transform.Find("PotteryDisplay").gameObject });
            for (int i = 0; i < 3; i++)
            {
                var display = (GameObject)config.FindProperty("completedPatterns").GetArrayElementAtIndex(i).objectReferenceValue;
                if (display.GetComponentInChildren<StrataModelSlot>(true) != null) continue;
                var placeholder = Child("PatternPlaceholder", display.transform);
                foreach (var mesh in display.GetComponentsInChildren<MeshFilter>(true).ToArray()) mesh.transform.SetParent(placeholder.transform, true);
                var slot = Child("ModelSlot", display.transform).AddComponent<StrataModelSlot>();
                SetRef(slot, "placeholder", placeholder); SetVector3(slot, "fitSize", new Vector3(.16f, .012f, .054f));
            }
            var illustration = ui.GetComponent<StrataXRKnowledgeIllustration>();
            if (illustration == null)
            {
                illustration = ui.gameObject.AddComponent<StrataXRKnowledgeIllustration>();
                var card = Child("KnowledgeIllustrationCard", ui.transform);
                CreateBox("CardBacking", card.transform, Vector3.zero, new Vector3(.20f, .004f, .20f), Mat("Tray", "#E8DCC4"), false);
                var picture = Child("OriginalArtifactIllustration", card.transform).AddComponent<SpriteRenderer>();
                picture.transform.localPosition = new Vector3(0, .003f, 0);
                picture.transform.localRotation = Quaternion.Euler(90, 0, 0);
                SetRef(illustration, "card", card); SetRef(illustration, "picture", picture);
                card.SetActive(false);
            }
            SetRef(ui, "illustration", illustration);
            // 只調整第二階段放置區的距離，碰撞範圍、答案與附著點相對配置不變。
            foreach (string name in new[] { "PatternSocket", "PotteryDisplay", "PotteryDisplayModelSlot", "Label_紋飾配對槽" })
            {
                var target = second.transform.Find(name);
                if (target != null && Mathf.Abs(target.localPosition.z - .01f) < .0001f)
                {
                    var position = target.localPosition;
                    position.z += .12f;
                    target.localPosition = position;
                }
            }
            foreach (var display in second.GetComponentsInChildren<Transform>(true))
                if (display.name.StartsWith("CompletedPattern_") && Mathf.Abs(display.localPosition.z - .17f) < .0001f)
                {
                    var position = display.localPosition; position.z += .12f; display.localPosition = position;
                }
            // 世界空間文字必須限制實際顯示範圍，包含尚未啟用的完成標籤。
            foreach (var label in root.GetComponentsInChildren<TextMeshPro>(true))
            {
                label.rectTransform.sizeDelta = new Vector2(label.rectTransform.sizeDelta.x, .065f);
                FitLabel(label);
                if (!layerNames.Contains(label.text)) label.color = Hex("#21180F");
            }

        }
        static GameObject OriginalArtifact(int index, StrataXRContent content)
        {
            EnsureFolder(Folder + "/Prefabs");
            string path = Folder + "/Prefabs/OriginalArtifact_" + index + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null) return prefab;
            var model = new GameObject("OriginalArtifact_" + index);
            try
            {
                var sprite = Child("OriginalIllustration", model.transform).AddComponent<SpriteRenderer>();
                sprite.sprite = content.Card(index).Image;
                sprite.transform.localRotation = Quaternion.Euler(90, 0, 0);
                return PrefabUtility.SaveAsPrefabAsset(model, path);
            }
            finally { UnityEngine.Object.DestroyImmediate(model); }
        }
        static void EnsureEnvironmentSlot(Transform parent, string name, Vector3 position, Vector3 size, GameObject[] originals)
        {
            if (parent.Find(name) != null) return;
            var slot = Child(name, parent).AddComponent<StrataModelSlot>(); slot.transform.localPosition = position;
            var placeholder = Child("Placeholder", slot.transform);
            // 只複製渲染外觀；原碰撞體、插槽及位置保留，不隨美術替換停用。
            foreach (var original in originals)
            {
                var renderer = original.GetComponent<MeshRenderer>();
                var visual = Child(original.name + "Visual", placeholder.transform);
                visual.transform.SetPositionAndRotation(original.transform.position, original.transform.rotation);
                visual.transform.localScale = original.transform.lossyScale;
                visual.AddComponent<MeshFilter>().sharedMesh = original.GetComponent<MeshFilter>().sharedMesh;
                visual.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
                renderer.enabled = false;
            }
            SetRef(slot, "placeholder", placeholder); SetVector3(slot, "fitSize", size);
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
            label.color = Hex("#21180F"); label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(width, .05f); label.textWrappingMode = TextWrappingModes.NoWrap;
            FitLabel(label);
        }
        static void FitLabel(TextMeshPro label)
        {
            label.enableAutoSizing = true;
            label.fontSizeMin = .08f;
            label.fontSizeMax = .38f;
            label.fontSize = .38f;
            label.overflowMode = TextOverflowModes.Truncate;
            label.textWrappingMode = TextWrappingModes.NoWrap;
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

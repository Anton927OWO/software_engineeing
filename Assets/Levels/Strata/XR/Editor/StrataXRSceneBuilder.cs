using System;
using System.Linq;
using TMPro;
using TrackingNIU;
using TrackingNIU.XR;
using TrackingNIU.XR.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;

namespace XunJiYiDa.Levels.Strata.XR.Editor
{
    /// <summary>
    /// 重新產生整個 Strata MR 場景與模型；不變更 Build Settings 或原版 2D 場景。
    /// 選單會覆蓋 L_Strata_XR，手動調整請改在這裡。
    /// </summary>
    public static class StrataXRSceneBuilder
    {
        public const string Folder = "Assets/Levels/Strata/XR";
        public const string ScenePath = Folder + "/L_Strata_XR.unity";
        const float TrayHeight = .016f, TrayZ = -.233f;
        static readonly string[] LayerNames = { "表土層", "堆積土層", "舊社文化層", "生土層" };
        static readonly string[] ArtifactIds = { "brick_fragment", "glass_bead", "pottery_fragment" };

        [MenuItem("尋跡宜大/MR 原型/關卡/地層解碼（L_Strata_XR）", priority = 22)]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("請先停止 Play。");
            if (!TryNewScene(out var scene)) return;
            EnsureFolder(Folder + "/GeneratedModels");
            var content = AssetDatabase.LoadAssetAtPath<StrataXRContent>(Folder + "/Data/StrataXRContent.asset");
            if (content == null) throw new InvalidOperationException("缺少 StrataXRContent.asset。");

            var root = CreateLevelRoot(new Vector2(1, .6f)).transform;
            AddTestLauncher(root, LevelId.Strata);
            var light = Child("StrataLight", root).gameObject.AddComponent<Light>();
            light.transform.localRotation = Quaternion.Euler(48, -32, 0);
            light.type = LightType.Directional; light.intensity = .85f; light.shadows = LightShadows.None;

            var controller = Child("StrataXRController", root).gameObject.AddComponent<StrataXRController>();
            SetRef(controller, "content", content);
            SetRef(controller, "tray", Tray(root));

            var artifactModels = StrataArtifactBuilder.BuildAll();
            var first = Child("LayerStage", root);
            Terrace(first, controller);
            Artifacts(first, controller, content, artifactModels);
            var second = Child("PatternStage", root);
            Sherds(second, controller);
            SetRef(controller, "layerRoot", first.gameObject);
            SetRef(controller, "patternRoot", second.gameObject);

            var ui = Child("StrataGrayboxUI", root).gameObject.AddComponent<StrataXRGrayboxUI>();
            SetRef(ui, "controller", controller);
            SetRef(ui, "exhibit", ArtifactExhibitBuilder.Create(ui.transform, artifactModels, Folder + "/Materials"));
            var audio = controller.gameObject.AddComponent<StrataXRAudio>();
            SetRef(audio, "controller", controller); CopyAudio(audio);
            SetRef(controller.gameObject.AddComponent<StrataXRSimulatorControls>(), "controller", controller);

            SaveScene(scene, ScenePath, addToBuild: false);
            AssetDatabase.SaveAssets();
        }

        static GameObject Tray(Transform root)
        {
            var tray = Child("Tray", root);
            var wood = Mat("TrayWood", "#5B4130"); var cloth = Mat("ExcavationCloth", "#9B8463");
            CreateBox("Cloth", tray, new Vector3(0, TrayHeight * .5f - .001f, TrayZ), new Vector3(.86f, TrayHeight - .002f, .128f), cloth, false);
            foreach (float z in new[] { -.067f, .067f })
                CreateBox("RimLong", tray, new Vector3(0, .0105f, TrayZ + z), new Vector3(.884f, .021f, .010f), wood, false);
            foreach (float x in new[] { -.437f, .437f })
                CreateBox("RimShort", tray, new Vector3(x, .0105f, TrayZ), new Vector3(.010f, .021f, .128f), wood, false);
            return tray.gameObject;
        }

        static void Terrace(Transform stage, StrataXRController controller)
        {
            var plate = Mat("LayerNameDark", "#33271C"); var edge = Mat("LayerNameEdge", "#B79A62");
            var sockets = new XRSnapSocket[StrataTerrainBuilder.Count];
            for (int i = 0; i < sockets.Length; i++)
            {
                Place(StrataTerrainBuilder.Build(i), stage, Vector3.zero, Quaternion.identity);
                var rope = Place(StrataTerrainBuilder.Rope(i), stage, Vector3.zero, Quaternion.identity);

                // 名牌斜靠在前坡上，從上往下看也讀得到。
                var sign = Child("LayerName_" + i, stage);
                sign.localPosition = StrataTerrainBuilder.SlopeCentre(i, -.30f) + new Vector3(0, .012f, -.006f);
                sign.localRotation = Quaternion.Euler(-42, 0, 0);
                var frame = CreateBox("Edge", sign, new Vector3(0, -.0012f, 0), new Vector3(.190f, .004f, .046f), edge, false);
                var face = CreateBox("Plate", sign, Vector3.zero, new Vector3(.184f, .004f, .040f), plate, false);
                Label(LayerNames[i], sign, new Vector3(0, .0026f, 0), .30f, new Vector2(.178f, .038f), Hex("#FFF4D8"));

                // 觸發範圍故意重疊，實際放進哪一層由 StrataLayerZone 看離哪一層最近。
                var socket = Child("LayerSocket_" + (i + 1), stage);
                socket.localPosition = StrataTerrainBuilder.Hollow(i);
                sockets[i] = Socket(socket.gameObject, new Vector3(-.06f, .03f, -.01f), new Vector3(1.0f, .24f, .32f),
                    new Vector3(0, .012f, -.006f), Quaternion.Euler(-34, 0, 0));
                var zone = socket.gameObject.AddComponent<StrataLayerZone>();
                var config = new SerializedObject(zone); var profile = config.FindProperty("profile"); var points = StrataTerrainBuilder.Profile(i);
                profile.arraySize = points.Length;
                for (int k = 0; k < points.Length; k++) profile.GetArrayElementAtIndex(k).vector2Value = points[k];
                config.ApplyModifiedPropertiesWithoutUndo();
                SetRefs(zone, "highlighted", new UnityEngine.Object[] { rope.GetComponent<MeshRenderer>(), frame.GetComponent<MeshRenderer>(), face.GetComponent<MeshRenderer>() });
                var glow = Glow("LayerHighlight", "#FFD45A", "#E59A1E");
                SetRefs(zone, "highlights", new UnityEngine.Object[] { glow, glow, Glow("LayerNameHighlight", "#B5561A", "#5A2405") });
            }
            SetRefs(controller, "layers", sockets);
        }

        static void Artifacts(Transform stage, StrataXRController controller, StrataXRContent content, GameObject[] models)
        {
            var items = new XRGrabbable[3]; var labels = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * StrataXRController.TraySpacing;
                var item = Child("Artifact_" + ArtifactIds[i], stage);
                item.localPosition = new Vector3(x - .048f, TrayHeight, TrayZ);
                items[i] = Grabbable(item, ArtifactIds[i], models[i]);
                labels[i] = Label(content.Card(i).Title, stage, new Vector3(x + .055f, TrayHeight + .0015f, TrayZ), .20f, new Vector2(.10f, .05f), Hex("#2A1E13"));
            }
            SetRefs(controller, "artifacts", items);
            SetRefs(controller, "artifactLabels", labels);
        }

        static void Sherds(Transform stage, StrataXRController controller)
        {
            // 修復架斜放，玩家坐著也看得到整條紋路。
            var stand = Child("RepairStand", stage);
            stand.localPosition = new Vector3(0, .062f, .075f);
            stand.localRotation = Quaternion.Euler(-30, 0, 0);
            CreateBox("Board", stand, new Vector3(0, -.006f, 0), new Vector3(.52f, .012f, .168f), Mat("TrayWood", "#5B4130"), false);
            CreateBox("Recess", stand, new Vector3(0, .0008f, 0), new Vector3(.484f, .002f, .134f), Mat("RepairRecess", "#2A211B"), false);
            foreach (float x in new[] { -.20f, .20f })
                CreateBox("Leg", stage, new Vector3(x, .045f, .128f), new Vector3(.020f, .090f, .016f), Mat("TrayWood", "#5B4130"), false);

            var items = new XRGrabbable[3]; var displays = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                StrataSherdBuilder.Build(i, out var display, out var piece);
                displays[i] = Place(display, stand, new Vector3(0, .002f, 0), Quaternion.identity);
                displays[i].SetActive(false);
                var item = Child("Pattern_" + i, stage);
                item.localPosition = new Vector3((i - 1) * StrataXRController.TraySpacing, TrayHeight, TrayZ);
                items[i] = Grabbable(item, "pattern_" + (char)('a' + i), piece);
            }
            var target = Child("PatternSocket", stand);
            target.localPosition = new Vector3(0, .002f + StrataSherdBuilder.PieceLift, 0);
            var socket = Socket(target.gameObject, new Vector3(0, .03f, 0), new Vector3(.34f, .12f, .17f), Vector3.zero, Quaternion.identity);
            SetRefs(controller, "patterns", items);
            SetRefs(controller, "patternDisplays", displays);
            SetRef(controller, "patternSocket", socket);
        }

        static XRGrabbable Grabbable(Transform item, string id, GameObject model)
        {
            Place(model, item, Vector3.zero, Quaternion.identity);
            var bounds = model.GetComponent<MeshFilter>().sharedMesh.bounds;
            var collider = item.gameObject.AddComponent<BoxCollider>();
            // 薄的物件把碰撞加高一點，手伸過去比較好抓。
            collider.center = new Vector3(bounds.center.x, Mathf.Max(bounds.size.y, .035f) * .5f, bounds.center.z);
            collider.size = new Vector3(bounds.size.x, Mathf.Max(bounds.size.y, .035f), bounds.size.z);
            var grabbable = MakeGrabbable(item.gameObject, id);
            // 不論伸手拿或用射線拿，文物都貼在手上，放手的位置才和眼睛看到的一致。
            var grab = item.GetComponent<XRGrabInteractable>();
            grab.attachTransform = Child("GripPoint", item);
            grab.useDynamicAttach = false;
            grab.farAttachMode = InteractableFarAttachMode.Near;
            return grabbable;
        }

        static XRSnapSocket Socket(GameObject go, Vector3 centre, Vector3 size, Vector3 attachPosition, Quaternion attachRotation)
        {
            var point = Child("Attach", go.transform);
            point.localPosition = attachPosition; point.localRotation = attachRotation;
            var socket = MakeSocket(go, .06f, null, false, false, point);
            UnityEngine.Object.DestroyImmediate(go.GetComponent<SphereCollider>());
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true; trigger.center = centre; trigger.size = size;
            go.GetComponent<XRSocketInteractor>().attachTransform = point;
            return socket;
        }

        static GameObject Place(GameObject prefab, Transform parent, Vector3 position, Quaternion rotation)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.localPosition = position; instance.transform.localRotation = rotation;
            return instance;
        }

        static Transform Child(string name, Transform parent)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        static Material Glow(string name, string color, string emission)
        {
            var material = Mat(name, color);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.SetColor("_EmissionColor", Hex(emission));
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material Mat(string name, string color) => GetOrCreateMaterial(Folder + "/Materials/" + name + ".mat", Hex(color));

        /// <summary>平貼在表面上的文字，字的上方朝 +Z。</summary>
        static Transform Label(string text, Transform parent, Vector3 position, float fontSize, Vector2 size, Color color)
        {
            var label = Child("Label_" + text, parent).gameObject.AddComponent<TextMeshPro>();
            label.font = LoadFont(); label.text = text; label.color = color; label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center; label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true; label.fontSizeMin = .08f; label.fontSizeMax = fontSize;
            label.rectTransform.sizeDelta = size;
            label.rectTransform.localRotation = Quaternion.Euler(90, 0, 0);
            // 場景重新載入時會依錨點還原位置，只設 localPosition 會遺失高度。
            label.rectTransform.anchoredPosition3D = position;
            return label.transform;
        }

        static void CopyAudio(StrataXRAudio target)
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Levels/Strata/L_Strata.unity");
            try
            {
                var original = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<MonoBehaviour>(true))
                    .First(c => c != null && c.GetType().Name == "StrataLevelAudio");
                var source = new SerializedObject(original);
                foreach (string name in new[] { "buttonClick", "correct", "incorrect", "failure", "stageSwitch", "levelBgm" })
                    SetRef(target, name, source.FindProperty(name).objectReferenceValue);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}

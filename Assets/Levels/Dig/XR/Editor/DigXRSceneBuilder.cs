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
        const int Columns = 128, Rows = 74;
        const float Width = .9f, Depth = 750 * DigContinuousLayout.MetresPerUIUnit;

        [MenuItem("尋跡宜大/MR 原型/關卡/考古小隊（L_Dig_XR）", priority = 21)]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("請先停止 Play 再建立 Dig 場景。");
            // 不儲存或關閉其他人的未儲存場景，也不彈出無人可回答的對話框。
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                if (EditorSceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("目前有未儲存的場景，請先自行儲存或關閉後再建立 Dig。");
            // 已遷移場景再次執行僅開啟，保留正式素材與 Inspector 設定。
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                var existing = EditorSceneManager.OpenScene(ScenePath);
                if (existing.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<DigContinuousLayout>(true)).Any())
                {
                    bool changed = EnsureTrayProtection(existing);
                    changed |= EnsureOriginalPresentation(existing);
                    changed |= EnsureExcavationLook(existing);
                    if (changed) SaveScene(existing, ScenePath, addToBuild: false);
                    return;
                }
            }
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

            var traySlot = new GameObject("TrayModelSlot");
            traySlot.transform.SetParent(root.transform, false);
            var trayPlaceholder = new GameObject("Graybox");
            trayPlaceholder.transform.SetParent(traySlot.transform, false);
            CreateBox("ShallowTray", trayPlaceholder.transform, new Vector3(0, .009f, 0), new Vector3(.94f, .018f, Depth + .04f), wood, false);
            CreateBox("BackRim", trayPlaceholder.transform, new Vector3(0, .027f, Depth / 2 + .012f), new Vector3(.94f, .036f, .015f), wood, false);
            CreateBox("LeftRim", trayPlaceholder.transform, new Vector3(-.462f, .027f, 0), new Vector3(.015f, .036f, Depth + .04f), wood, false);
            CreateBox("RightRim", trayPlaceholder.transform, new Vector3(.462f, .027f, 0), new Vector3(.015f, .036f, Depth + .04f), wood, false);
            var trayModel = traySlot.AddComponent<DigModelSlot>();
            SetRef(trayModel, "placeholder", trayPlaceholder);
            SetVector3(trayModel, "fitSize", new Vector3(.94f, .04f, Depth + .04f));
            var tableModel = new GameObject("TableDecorationModelSlot");
            tableModel.transform.SetParent(root.transform, false);
            tableModel.transform.localPosition = new Vector3(0, -.04f, 0);
            SetVector3(tableModel.AddComponent<DigModelSlot>(), "fitSize", new Vector3(1, .04f, .6f));
            var controllerObject = new GameObject("DigController");
            controllerObject.transform.SetParent(root.transform, false);
            var controller = controllerObject.AddComponent<DigXRController>();
            var flow = controllerObject.AddComponent<DigXRFlow>();
            SetRef(flow, "controller", controller);
            SetRef(flow, "knowledge", Knowledge());
            var zone = new GameObject("ContinuousSoil");
            zone.transform.SetParent(root.transform, false);
            zone.transform.localPosition = new Vector3(0, .019f, 0);
            var collider = zone.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.center = new Vector3(0, .019f, 0);
            collider.size = new Vector3(Width, .08f, Depth);
            var surface = zone.AddComponent<DigXRBrushSurface>();
            var layout = zone.AddComponent<DigContinuousLayout>();
            SetRef(surface, "continuousLayout", layout);
            var soilObject = new GameObject("GridSoilMesh");
            soilObject.transform.SetParent(zone.transform, false);
            soilObject.AddComponent<MeshFilter>().sharedMesh = PreviewMesh();
            var renderer = soilObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = soil;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var view = soilObject.AddComponent<DigSoilMeshView>();
            SetRef(view, "controller", controller);
            SetRef(view, "surface", surface);
            var artifacts = new UnityEngine.Object[3];
            var outlines = new UnityEngine.Object[3];
            for (int i = 0; i < 3; i++)
            {
                var artifact = new GameObject("ArtifactModelSlot_" + i);
                artifact.transform.SetParent(zone.transform, false);
                artifacts[i] = artifact.transform;
                outlines[i] = Knowledge().Get(i).Illustration;
                var placeholder = new GameObject("Graybox");
                placeholder.transform.SetParent(artifact.transform, false);
                var modelView = artifact.AddComponent<DigArtifactView>();

                SetRef(modelView, "controller", controller);
                var artifactSettings = new SerializedObject(modelView);
                artifactSettings.FindProperty("zone").intValue = i;
                artifactSettings.ApplyModifiedPropertiesWithoutUndo();
                var slot = artifact.AddComponent<DigModelSlot>();
                SetRef(slot, "placeholder", placeholder);
                float side = 160 * DigContinuousLayout.MetresPerUIUnit;
                if (i == 1)
                    CreatePrimitive(PrimitiveType.Sphere, "Graybox", placeholder.transform, new Vector3(0,.008f,0), new Vector3(side,.016f,side), agate, false);
                else CreateBox("Graybox", placeholder.transform, new Vector3(0,.008f,0), new Vector3(side,.016f,side), i == 0 ? gold : pottery, false);
                foreach (var gray in placeholder.GetComponentsInChildren<Renderer>()) gray.enabled = false;
                var artifactPicture = new GameObject("OriginalOutlinePlaceholder").AddComponent<SpriteRenderer>();
                artifactPicture.transform.SetParent(placeholder.transform, false);
                artifactPicture.transform.localPosition = new Vector3(0, .016f, 0);
                artifactPicture.transform.localRotation = Quaternion.Euler(90, 0, 0);
                artifactPicture.sprite = (Sprite)outlines[i];
                var spriteSize = artifactPicture.sprite.bounds.size;
                artifactPicture.transform.localScale = new Vector3(side / spriteSize.x, side / spriteSize.y, 1);
            }
            SetRefs(layout, "artifacts", artifacts);
            SetRefs(layout, "outlines", outlines);
            layout.SetSeed(20261209);
            layout.CreateGrids();
            layout.SetSeed(0);
            SetRefs(controller, "surfaces", new UnityEngine.Object[] { surface });
            var brushObject = new GameObject("DigBrush");
            brushObject.transform.SetParent(root.transform, false);
            brushObject.transform.localPosition = new Vector3(.30f, .07f, -.285f);
            brushObject.transform.localRotation = Quaternion.Euler(0, 90, 0);
            var brushVisual = new GameObject("BrushModelSlot");
            brushVisual.transform.SetParent(brushObject.transform, false);
            var brushPlaceholder = new GameObject("Graybox");
            brushPlaceholder.transform.SetParent(brushVisual.transform, false);
            var brushSlot = brushVisual.AddComponent<DigModelSlot>();
            SetRef(brushSlot, "placeholder", brushPlaceholder);
            SetVector3(brushSlot, "fitSize", new Vector3(.0264f, .025f, .195f));
            SetVector3(brushSlot, "modelOffset", new Vector3(0, -.0175f, .0175f));
            CreateBox("Handle", brushPlaceholder.transform, Vector3.zero, new Vector3(.025f, .025f, .16f), wood, false);
            var gripCollider = brushObject.AddComponent<BoxCollider>();
            gripCollider.size = new Vector3(.025f, .025f, .16f);
            CreateBox("Bristles", brushPlaceholder.transform, new Vector3(0, -.005f, .095f), new Vector3(.0264f, .025f, .0264f), bristles, false);
            var tip = new GameObject("Tip").transform;
            tip.SetParent(brushObject.transform, false);
            tip.localPosition = new Vector3(0, -.018f, .095f);
            var brush = MakeGrabbable(brushObject, "dig-brush");
            brushObject.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>().farAttachMode = UnityEngine.XR.Interaction.Toolkit.Attachment.InteractableFarAttachMode.Near;
            SetBool(brushObject.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>(), "m_UseDynamicAttach", false);
            var gripPoint = new GameObject("GripPoint").transform;
            gripPoint.SetParent(brushObject.transform, false);
            SetRef(brushObject.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>(), "m_AttachTransform", gripPoint);
            SetRef(flow, "brush", brush);
            var tool = brushObject.AddComponent<BrushTool>();
            SetRef(tool, "tip", tip);
            var toolSettings = new SerializedObject(tool);
            toolSettings.FindProperty("radius").floatValue = 15f / 1024 * Width;
            toolSettings.ApplyModifiedPropertiesWithoutUndo();
            var brushFeedback = brushObject.AddComponent<DigXRBrushFeedback>();
            SetRef(brushObject.AddComponent<DigXRSimulatorBrushMode>(), "item", brush);
            SetRef(brushFeedback, "item", brush);
            SetRef(brushFeedback, "flow", flow);

            var uiObject = new GameObject("DigGrayboxUI");
            uiObject.transform.SetParent(root.transform, false);
            var ui = uiObject.AddComponent<DigXRGrayboxUI>();
            SetRef(ui, "flow", flow);
            SetVector3(ui, "panelPosition", new Vector3(0, .035f, .31f));
            var illustration = uiObject.AddComponent<DigXRKnowledgeIllustration>();
            var card = new GameObject("KnowledgeIllustrationCard");
            card.transform.SetParent(uiObject.transform, false);
            card.transform.localPosition = new Vector3(0, .12f, -.06f);
            CreateBox("CardBacking", card.transform, Vector3.zero, new Vector3(.20f, .004f, .20f), bristles, false);
            var picture = new GameObject("OriginalArtifactIllustration").AddComponent<SpriteRenderer>();
            picture.transform.SetParent(card.transform, false);
            picture.transform.localPosition = new Vector3(0, .003f, 0);
            picture.transform.localRotation = Quaternion.Euler(90, 0, 0);
            SetRef(illustration, "picture", picture);
            SetRef(illustration, "card", card);
            SetRef(ui, "illustration", illustration);
            card.SetActive(false);
            var audio = controllerObject.AddComponent<DigXRAudio>();
            SetRef(audio, "controller", controller);
            SetRef(audio, "flow", flow);
            SetRef(audio, "tool", tool);
            SetRef(brushFeedback, "audioFeedback", audio);
            SetRefs(audio, "surfaces", new UnityEngine.Object[] { surface, surface, surface });
            var diagnostics = controllerObject.AddComponent<DigBrushDiagnostics>();
            SetRef(diagnostics, "tool", tool);
            SetRef(diagnostics, "surface", surface);
            CopyOriginalAudio(audio);
            EnsureTrayProtection(scene);
            EnsureOriginalPresentation(scene);
            EnsureExcavationLook(scene);
            SaveScene(scene, ScenePath, addToBuild: false);
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { Folder }))
                AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid)));
        }

        static bool EnsureOriginalPresentation(UnityEngine.SceneManagement.Scene scene)
        {
            bool changed = false;
            var roots = scene.GetRootGameObjects();
            var ui = roots.SelectMany(r => r.GetComponentsInChildren<DigXRGrayboxUI>(true)).Single();
            var settings = new SerializedObject(ui);
            if ((settings.FindProperty("panelPosition").vector3Value - new Vector3(0, .20f, .25f)).sqrMagnitude < .000001f)
            {
                SetVector3(ui, "panelPosition", new Vector3(0, .035f, .31f));
                changed = true;
            }
            settings.Update();
            if ((settings.FindProperty("panelPosition").vector3Value - new Vector3(0, .035f, .31f)).sqrMagnitude < .000001f &&
                (settings.FindProperty("panelRotation").vector3Value - new Vector3(30, 0, 0)).sqrMagnitude < .000001f)
            {
                SetVector3(ui, "panelRotation", new Vector3(60, 0, 0));
                changed = true;
            }
            var soilMaterial = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Soil.mat");
            if (soilMaterial != null && soilMaterial.GetTexture("_BaseMap") == null)
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Levels/Dig/Art/Soil.png");
                soilMaterial.SetTexture("_BaseMap", texture);
                if (soilMaterial.HasProperty("_MainTex")) soilMaterial.SetTexture("_MainTex", texture);
                soilMaterial.SetColor("_BaseColor", Color.white);
                EditorUtility.SetDirty(soilMaterial);
                AssetDatabase.SaveAssetIfDirty(soilMaterial);
                changed = true;
            }
            var tool = roots.SelectMany(r => r.GetComponentsInChildren<BrushTool>(true)).Single();
            var slot = tool.GetComponentInChildren<DigModelSlot>(true);
            if (slot.ModelPrefab == null)
            {
                SetRef(slot, "modelPrefab", OriginalBrushPrefab());
                SetBool(slot, "autoFit", false);
                SetVector3(slot, "modelOffset", Vector3.zero);
                SetVector3(slot, "modelRotation", Vector3.zero);
                changed = true;
            }
            return changed;
        }

        static bool EnsureExcavationLook(UnityEngine.SceneManagement.Scene scene)
        {
            var slots = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<DigModelSlot>(true)).ToArray();
            var earth = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Soil.mat");
            var wood = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/TrayWood.mat");
            var cord = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Bristles.mat");
            bool changed = false;
            var levelRoot = scene.GetRootGameObjects().Single(r => r.GetComponent<XRLevelRoot>() != null);
            if (levelRoot.GetComponent<DigExcavationPresentation>() == null)
            { levelRoot.AddComponent<DigExcavationPresentation>(); changed = true; }
            var tool = levelRoot.GetComponentInChildren<BrushTool>(true);
            if ((tool.transform.localPosition - new Vector3(.30f, .07f, -.285f)).sqrMagnitude < .000001f)
            {
                // 工具移到中央淺色暫放布上，避免原右前角細長圖片不易辨識／對準。
                tool.transform.localPosition = new Vector3(0, .12f, -.285f);
                changed = true;
            }
            var tray = slots.Single(slot => slot.name == "TrayModelSlot");
            var traySettings = new SerializedObject(tray);
            var oldTray = traySettings.FindProperty("placeholder").objectReferenceValue as GameObject;
            if (tray.ModelPrefab == null && (oldTray == null || oldTray.name == "Graybox"))
            {
                if (oldTray != null) oldTray.SetActive(false);
                var dressing = new GameObject("ExcavationPlaceholder");
                dressing.transform.SetParent(tray.transform, false);
                CreateBox("PitSoilBase", dressing.transform, new Vector3(0, .009f, 0), new Vector3(.94f, .018f, Depth + .04f), earth, false);
                float z = Depth / 2 + .025f;
                foreach (float x in new[] { -.47f, .47f }) foreach (float side in new[] { -z, z })
                    CreatePrimitive(PrimitiveType.Cylinder, "SurveyStake", dressing.transform, new Vector3(x, .04f, side), new Vector3(.012f, .05f, .012f), wood, false);
                foreach (float side in new[] { -z, z })
                    CreateBox("SurveyCord", dressing.transform, new Vector3(0, .08f, side), new Vector3(.94f, .0025f, .0025f), cord, false);
                foreach (float x in new[] { -.47f, .47f })
                    CreateBox("SurveyCord", dressing.transform, new Vector3(x, .08f, 0), new Vector3(.0025f, .0025f, z * 2), cord, false);
                SetRef(tray, "placeholder", dressing);
                changed = true;
            }
            var ground = slots.Single(slot => slot.name == "TableDecorationModelSlot");
            var groundSettings = new SerializedObject(ground);
            var oldGround = groundSettings.FindProperty("placeholder").objectReferenceValue as GameObject;
            if (ground.ModelPrefab == null && (oldGround == null || oldGround.name == "ExcavationGroundPlaceholder"))
            {
                if (oldGround != null) oldGround.SetActive(false);
                var dressing = new GameObject("ExcavationSitePlaceholder");
                dressing.transform.SetParent(ground.transform, false);
                float innerDepth = Depth + .04f;
                float stripWidth = (1.04f - .94f) / 2, stripDepth = (.64f - innerDepth) / 2;
                float topCenter = .10f - ground.transform.localPosition.y;
                foreach (float side in new[] { -1f, 1f })
                {
                    CreateBox("SurroundingGround", dressing.transform, new Vector3(0, topCenter, side * (.64f + innerDepth) / 4),
                        new Vector3(1.04f, .02f, stripDepth), earth, false);
                    CreateBox("SurroundingGround", dressing.transform, new Vector3(side * (1.04f + .94f) / 4, topCenter, 0),
                        new Vector3(stripWidth, .02f, innerDepth), earth, false);
                    CreateBox("TrenchSection", dressing.transform, new Vector3(0, .064f - ground.transform.localPosition.y, side * innerDepth / 2),
                        new Vector3(.94f, .092f, .012f), earth, false);
                    CreateBox("TrenchSection", dressing.transform, new Vector3(side * .47f, .064f - ground.transform.localPosition.y, 0),
                        new Vector3(.012f, .092f, innerDepth), earth, false);
                }
                CreateBox("ToolCloth", dressing.transform, new Vector3(0, .112f - ground.transform.localPosition.y, -.285f),
                    new Vector3(.24f, .004f, .04f), cord, false);
                SetRef(ground, "placeholder", dressing);
                changed = true;
            }
            return changed;
        }

        static GameObject OriginalBrushPrefab()
        {
            const string path = Folder + "/Prefabs/Original2DBrush.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            EnsureFolder(Folder + "/Prefabs");
            var root = new GameObject("Original2DBrush");
            try
            {
                var fit = new GameObject("ArtFit").transform;
                fit.SetParent(root.transform, false);
                var picture = new GameObject("OriginalBrushPicture").AddComponent<SpriteRenderer>();
                picture.transform.SetParent(fit, false);
                picture.sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Levels/Dig/Art/ArchaeologyBrush.png").OfType<Sprite>().First();
                // 將原圖左下的刷毛轉至本刷子+Z端，外觀包在既有握柄／刷頭長寬內。
                picture.transform.localRotation = Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, 0, -124);
                var bounds = picture.bounds;
                fit.localScale = new Vector3(.0264f / bounds.size.x, 1, .195f / bounds.size.z);
                picture.transform.localPosition = new Vector3(-bounds.center.x, -.005f, -bounds.center.z);
                // 外觀中心與原Handle／Bristles整體包圍盒一致，不移動GripPoint、Tip或碰撞盒。
                fit.localPosition = new Vector3(0, 0, .0175f);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                return prefab;
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static bool EnsureTrayProtection(UnityEngine.SceneManagement.Scene scene)
        {
            var objects = scene.GetRootGameObjects();
            var surface = objects.SelectMany(r => r.GetComponentsInChildren<DigXRBrushSurface>(true)).Single();
            var tool = objects.SelectMany(r => r.GetComponentsInChildren<BrushTool>(true)).Single();
            // 已設定過的碰撞尺寸、正式素材與Transformer順序均保留。
            if (tool.GetComponent<DigBrushFloorConstraint>() != null) return false;
            var floorObject = new GameObject("TrayBottomPhysics");
            floorObject.transform.SetParent(surface.transform, false);
            var floor = floorObject.AddComponent<BoxCollider>();
            // 與灰盒土盤底板對齊；獨立於可被替換／停用的TrayModelSlot。
            floor.center = new Vector3(0, -.010f, 0);
            floor.size = new Vector3(Width + .04f, .018f, Depth + .04f);
            floor.isTrigger = false;
            var headObject = new GameObject("BrushHeadPhysics");
            headObject.transform.SetParent(tool.Tip, false);
            var head = headObject.AddComponent<BoxCollider>();
            head.center = new Vector3(0, .013f, 0);
            head.size = new Vector3(.0264f, .025f, .0264f);
            head.isTrigger = false;
            var constraint = tool.gameObject.AddComponent<DigBrushFloorConstraint>();
            constraint.Configure(floor, head);
            var grab = tool.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            var general = tool.GetComponent<UnityEngine.XR.Interaction.Toolkit.Transformers.XRGeneralGrabTransformer>();
            if (grab.startingSingleGrabTransformers.Count == 0) grab.startingSingleGrabTransformers.Add(general);
            grab.startingSingleGrabTransformers.Add(constraint);
            if (grab.startingMultipleGrabTransformers.Count == 0) grab.startingMultipleGrabTransformers.Add(general);
            grab.startingMultipleGrabTransformers.Add(constraint);
            EditorUtility.SetDirty(grab);
            return true;
        }

        static Mesh PreviewMesh()
        {
            const string path = Folder + "/Meshes/SoilGrid.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            EnsureFolder(Folder + "/Meshes");
            var mask = new bool[Columns * Rows];
            for (int i = 0; i < mask.Length; i++) mask[i] = true;
            var mesh = DigSoilMeshView.CreateMesh(new DigSoilGrid(Columns, Rows, Width, Depth, mask));
            if (existing == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, existing);
            UnityEngine.Object.DestroyImmediate(mesh);
            AssetDatabase.SaveAssetIfDirty(existing);
            return existing;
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

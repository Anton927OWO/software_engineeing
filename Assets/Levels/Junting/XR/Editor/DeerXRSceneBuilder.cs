using TrackingNIU;
using TrackingNIU.XR.Editor;
using UnityEditor;
using UnityEngine;
using XunJiYiDa.Levels.Shared.XR;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;

namespace XunJiYiDa.Levels.Junting.XR.Editor
{
    public static class DeerXRSceneBuilder
    {
        private const string ScenePath = "Assets/Levels/Junting/XR/L_Deer_XR.unity";
        private const string PanelPath = "Assets/Levels/Shared/XR/Prefabs/XRLevelUI.prefab";

        [MenuItem("尋跡宜大/MR 原型/關卡/草澤擋鹿（L_Deer_XR）", priority = 40)]
        public static void Build()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PanelPath);
            if (prefab == null)
            {
                Debug.LogError("找不到 MR 共用面板，請確認已合併共用面板分支。");
                return;
            }
            if (!TryNewScene(out var scene))
                return;

            var root = CreateLevelRoot(new Vector2(1f, 0.55f));
            AddTestLauncher(root.transform, LevelId.Deer);
            var panel = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            var controller = root.AddComponent<DeerXRController>();
            SetRef(controller, "ui", panel.GetComponent<XRLevelUI>());
            SetRef(controller, "font", LoadFont());
            SetRef(controller, "exhibit", ArtifactExhibitBuilder.Create(root.transform, new[] { GoldenCarpBuilder.Build() },
                "Assets/Levels/Junting/XR/Materials"));
            AddMusic(root.transform, "Exploration Theme.ogg", .35f);
            SaveScene(scene, ScenePath, addToBuild: false);
            AssetDatabase.SaveAssets();
        }
    }
}

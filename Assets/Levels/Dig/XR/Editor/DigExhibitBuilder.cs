using System.Linq;
using TrackingNIU.XR;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;

namespace XunJiYiDa.Levels.Dig.XR.Editor
{
    /// <summary>建立過關後的文物展示台，並連到關卡面板。可以重複執行。</summary>
    static class DigExhibitBuilder
    {
        public static void Apply(Scene scene)
        {
            var root = scene.GetRootGameObjects().Single(r => r.GetComponent<XRLevelRoot>() != null);
            var ui = root.GetComponentInChildren<DigXRGrayboxUI>(true);
            foreach (string legacy in new[] { "KnowledgeIllustrationCard", "ArtifactExhibit" })
            {
                var old = ui.transform.Find(legacy);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(ui.gameObject);

            var go = new GameObject("ArtifactExhibit");
            go.transform.SetParent(ui.transform, false);
            var exhibit = go.AddComponent<DigArtifactExhibit>();
            var stage = new GameObject("Stage");
            stage.transform.SetParent(go.transform, false);
            var mount = new GameObject("Mount").transform;
            mount.SetParent(stage.transform, false);

            const string materials = "Assets/Levels/Dig/XR/Materials/";
            var wood = GetOrCreateMaterial(materials + "ExhibitBase.mat", Hex("#5B3E2B"));
            var trim = GetOrCreateMaterial(materials + "ExhibitTrim.mat", Hex("#8A6A3C"));
            // 圓柱原始高度是 2 單位，所以 Y 縮放是實際高度的一半。
            CreatePrimitive(PrimitiveType.Cylinder, "Base", stage.transform, new Vector3(0, -.135f, 0), new Vector3(.19f, .009f, .19f), wood, false);
            CreatePrimitive(PrimitiveType.Cylinder, "Trim", stage.transform, new Vector3(0, -.124f, 0), new Vector3(.175f, .002f, .175f), trim, false);

            var slots = root.GetComponentsInChildren<DigModelSlot>(true);
            SetRefs(exhibit, "models", Enumerable.Range(0, 3)
                .Select(i => (Object)slots.Single(slot => slot.name == "ArtifactModelSlot_" + i).ModelPrefab).ToArray());
            SetRef(exhibit, "stage", stage);
            SetRef(exhibit, "mount", mount);
            SetRef(ui, "exhibit", exhibit);
            stage.SetActive(false);
        }
    }
}

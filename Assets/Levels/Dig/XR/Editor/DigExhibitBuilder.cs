using System.Linq;
using TrackingNIU.XR;
using TrackingNIU.XR.Editor;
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

            var slots = root.GetComponentsInChildren<DigModelSlot>(true);
            var models = Enumerable.Range(0, 3)
                .Select(i => slots.Single(slot => slot.name == "ArtifactModelSlot_" + i).ModelPrefab).ToArray();
            SetRef(ui, "exhibit", ArtifactExhibitBuilder.Create(ui.transform, models, "Assets/Levels/Dig/XR/Materials"));
        }
    }
}

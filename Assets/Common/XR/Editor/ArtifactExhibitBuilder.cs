using System.Linq;
using UnityEngine;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;

namespace TrackingNIU.XR.Editor
{
    /// <summary>建立過關後的文物展示台，各關共用同一種外觀。</summary>
    public static class ArtifactExhibitBuilder
    {
        /// <param name="models">依知識卡順序排列的文物 prefab，+Y 是正面、+Z 是上方。</param>
        /// <param name="materialFolder">展示台材質要放的資料夾，結尾不含斜線。</param>
        public static ArtifactExhibit Create(Transform parent, GameObject[] models, string materialFolder)
        {
            var go = new GameObject("ArtifactExhibit");
            go.transform.SetParent(parent, false);
            var exhibit = go.AddComponent<ArtifactExhibit>();
            var stage = new GameObject("Stage");
            stage.transform.SetParent(go.transform, false);
            var mount = new GameObject("Mount").transform;
            mount.SetParent(stage.transform, false);

            var wood = GetOrCreateMaterial(materialFolder + "/ExhibitBase.mat", Hex("#5B3E2B"));
            var trim = GetOrCreateMaterial(materialFolder + "/ExhibitTrim.mat", Hex("#8A6A3C"));
            // 圓柱原始高度是 2 單位，所以 Y 縮放是實際高度的一半。
            CreatePrimitive(PrimitiveType.Cylinder, "Base", stage.transform, new Vector3(0, -.135f, 0), new Vector3(.19f, .009f, .19f), wood, false);
            CreatePrimitive(PrimitiveType.Cylinder, "Trim", stage.transform, new Vector3(0, -.124f, 0), new Vector3(.175f, .002f, .175f), trim, false);

            SetRefs(exhibit, "models", models.Cast<Object>().ToArray());
            SetRef(exhibit, "stage", stage);
            SetRef(exhibit, "mount", mount);
            stage.SetActive(false);
            return exhibit;
        }
    }
}

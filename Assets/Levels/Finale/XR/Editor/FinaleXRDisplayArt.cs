using System.Linq;
using TrackingNIU.XR.Editor;
using UnityEditor;
using UnityEngine;
using XunJiYiDa.Levels.Shared.XR.Editor;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;
using static XunJiYiDa.Levels.Shared.XR.Editor.XRTabletopArt;

namespace XunJiYiDa.Levels.Finale.XR.Editor
{
    internal sealed class FinaleXRDisplayArt
    {
        // 和考古小隊、草澤擋鹿展示的是同一批模型；空白的由 WoodenDiscBuilder 產生。
        private static readonly string[] Models =
        {
            "GoldenCarpWeave", "DigGoldFoil3D", "DigPotteryFragment3D", "", "DigAgateBead3D"
        };

        internal readonly Material WoodFinish;
        internal readonly Material Brass;
        internal readonly Material Linings;

        private readonly Material pedestal;

        internal FinaleXRDisplayArt(string folder)
        {
            WoodFinish = Finish(folder, "Wood", "#C2A487", smoothness: .3f, texture: Walnut);
            Linings = Finish(folder, "TableRunner", "#B4BDC3", smoothness: .12f, texture: Bookcloth);
            Brass = Finish(folder, "MatchGold", "#D0AE68", .37f, .41f);
            pedestal = Finish(folder, "Pedestal", "#263936", smoothness: .31f);
        }

        internal GameObject Exhibit(Transform parent, int index)
        {
            var group = XRLevelPrefabBuilder.Group($"文物_{index + 1:00}", parent,
                new Vector3((index - (FinaleXRController.PairCount - 1) * .5f) * .175f, .012f, .150f));
            Rounded("展臺", group, new Vector3(0f, .001f, 0f), new Vector3(.156f, .022f, .100f), pedestal);
            Frame("展臺銅框", group, new Vector3(0f, .0125f, 0f), new Vector3(.150f, .0018f, .094f), Brass);
            Rounded("文物承托", group, new Vector3(0f, .013f, .015f), new Vector3(.120f, .006f, .050f), Linings);
            XRLevelPrefabBuilder.Label(group, new Vector3(0f, .014f, -.029f),
                new Vector2(.142f, .028f), FinaleXRController.ArtifactName(index), 20f);

            PlaceArtifact(group, index);
            group.gameObject.SetActive(false);
            return group.gameObject;
        }

        internal static void PlaceArtifact(Transform exhibit, int index)
        {
            var asset = Models[index].Length == 0 ? WoodenDiscBuilder.Build()
                : AssetDatabase.LoadAssetAtPath<GameObject>(GeneratedModelUtility.ArtifactFolder + Models[index] + ".prefab");
            if (asset == null)
                throw new System.IO.FileNotFoundException("找不到共用文物模型。", Models[index]);

            // 模型的 +Y 是正面、+Z 是上方：立起來略微後仰，正面朝向玩家。
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, exhibit);
            model.transform.localRotation = Quaternion.Euler(-62f, 0f, 0f);
            var mesh = model.GetComponent<MeshFilter>().sharedMesh;
            var points = mesh.vertices.Select(point => model.transform.localRotation * point).ToArray();
            var min = points.Aggregate(Vector3.Min);
            var max = points.Aggregate(Vector3.Max);
            var scale = Mathf.Min(.118f / (max.x - min.x), .086f / (max.y - min.y));
            model.transform.localScale = Vector3.one * scale;
            model.transform.localPosition = new Vector3(0f, .016f, .015f)
                - new Vector3((min.x + max.x) * .5f, min.y, (min.z + max.z) * .5f) * scale;
        }
    }
}

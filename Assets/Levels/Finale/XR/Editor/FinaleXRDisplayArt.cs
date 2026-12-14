using UnityEngine;
using XunJiYiDa.Levels.Shared.XR.Editor;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;
using static XunJiYiDa.Levels.Shared.XR.Editor.XRTabletopArt;

namespace XunJiYiDa.Levels.Finale.XR.Editor
{
    internal sealed class FinaleXRDisplayArt
    {
        private static readonly string[] Models =
        {
            "GoldenCarp", "GoldFoil", "PotteryJar", "WoodenSpade", "WoodenDisc", "AgateBead"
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
                new Vector3((index - 2.5f) * .124f, .012f, .157f));
            Rounded("展臺", group, new Vector3(0f, .001f, 0f), new Vector3(.111f, .022f, .094f), pedestal);
            Frame("展臺銅框", group, new Vector3(0f, .0125f, 0f), new Vector3(.105f, .0018f, .088f), Brass);
            Rounded("文物承托", group, new Vector3(0f, .013f, .009f), new Vector3(.077f, .006f, .049f), Linings);
            XRLevelPrefabBuilder.Label(group, new Vector3(0f, .014f, -.028f),
                new Vector2(.098f, .022f), FinaleXRController.ArtifactName(index), 16f);

            PlaceArtifact(group, index);
            group.gameObject.SetActive(false);
            return group.gameObject;
        }

        internal static void PlaceArtifact(Transform exhibit, int index)
        {
            var tilt = index is 1 or 3 or 4 ? -55f : 0f;
            PlaceSharedModel($"Assets/Art3D/Artifacts/{Models[index]}.fbx", exhibit,
                new Vector3(0f, .017f, .012f), new Vector3(.088f, .083f, .062f), Quaternion.Euler(tilt, 0f, 0f));
        }
    }
}

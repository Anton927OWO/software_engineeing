using System.Linq;
using TrackingNIU;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using XunJiYiDa.Levels.Shared.XR.Editor;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;
using static XunJiYiDa.Levels.Shared.XR.Editor.XRTabletopArt;

namespace XunJiYiDa.Levels.Finale.XR.Editor
{
    public static class FinaleXRSceneBuilder
    {
        private const string Folder = "Assets/Levels/Finale/XR";
        private const string SourcePictures = "Assets/unity其中素材/Finale/Sprites";
        // 插圖檔名的編號，順序和 FinaleXRController 的文物相同；4 號是木鏟，MR 版不使用。
        private static readonly int[] PictureNumbers = { 1, 2, 3, 5, 6 };
        private static readonly Vector3 CardSize = new Vector3(.160f, .012f, .155f);

        [MenuItem("尋跡宜大/MR 原型/關卡/文物記憶翻牌", priority = 23)]
        public static void Build()
        {
            if (!TryNewScene(out var scene))
                return;

            var root = CreateLevelRoot(new Vector2(1f, 0.6f));
            var controller = XRLevelPrefabBuilder.AddController<FinaleXRController>(root, LevelId.Finale);
            var display = new FinaleXRDisplayArt(Folder);
            var back = Finish(Folder, "CardBack", "#A8B6BD", smoothness: .21f, texture: Bookcloth);
            var front = Finish(Folder, "CardFront", "#293B3E", smoothness: .22f);
            Table(root.transform, display.WoodFinish, display.Brass);
            var trayCenter = new Vector3(0f, .006f, -.123f);
            Rounded("胡桃木翻牌托盤", root.transform, trayCenter, new Vector3(.910f, .010f, .352f), display.WoodFinish);
            Rounded("托盤布襯", root.transform, trayCenter + Vector3.up * .0059f,
                new Vector3(.888f, .002f, .330f), display.Linings);
            Frame("托盤鑲線", root.transform, trayCenter + Vector3.up * .0063f,
                new Vector3(.893f, .0017f, .335f), display.Brass);

            var cards = new FinaleXRCard[FinaleXRController.PairCount * 2];
            for (var index = 0; index < cards.Length; index++)
                cards[index] = BuildCard(root.transform, index, back, front, display.Brass);

            var pictures = new Sprite[FinaleXRController.PairCount];
            var exhibits = new GameObject[FinaleXRController.PairCount];
            for (var index = 0; index < pictures.Length; index++)
            {
                pictures[index] = AssetDatabase.LoadAllAssetsAtPath($"{SourcePictures}/Artifact_{PictureNumbers[index]:00}.png")
                    .OfType<Sprite>().First();
                exhibits[index] = display.Exhibit(root.transform, index);
            }

            SetRefs(controller, "cards", cards.Cast<Object>().ToArray());
            SetRefs(controller, "pictures", pictures.Cast<Object>().ToArray());
            SetRefs(controller, "exhibits", exhibits.Cast<Object>().ToArray());
            AddMusic(root.transform, "cynicmusic - Happy Lullaby (song17).mp3", .12f);
            SaveScene(scene, Folder + "/L_Finale_XR.unity", addToBuild: false);
            AssetDatabase.SaveAssets();
        }

        private static FinaleXRCard BuildCard(Transform parent, int index, Material back, Material front, Material gold)
        {
            var columns = FinaleXRController.PairCount;
            var x = (index % columns - (columns - 1) * .5f) * .175f;
            var z = index < columns ? -.205f : -.041f;
            var card = XRLevelPrefabBuilder.Group($"牌_{index + 1:00}", parent, new Vector3(x, 0.027f, z));
            var size = CardSize;
            var collider = card.gameObject.AddComponent<BoxCollider>();
            collider.size = new Vector3(size.x, 0.023f, size.z);
            var target = MakePokeTarget(card.gameObject);
            var filter = card.gameObject.AddComponent<XRPokeFilter>();
            filter.pokeConfiguration.Value.pokeDirection = PokeAxis.NegativeY;
            filter.pokeConfiguration.Value.interactionDepthOffset = 0.006f;
            EditorUtility.SetDirty(filter);
            var view = card.gameObject.AddComponent<FinaleXRCard>();
            var pivot = XRLevelPrefabBuilder.Group("翻牌軸", card, Vector3.zero);
            var cover = XRLevelPrefabBuilder.Group("牌背", pivot, Vector3.zero);
            Rounded("布面牌背", cover, Vector3.zero, size, back);
            Frame("牌背燙金外框", cover, new Vector3(0f, .0067f, 0f),
                new Vector3(size.x - .014f, .001f, size.z - .014f), gold);
            var seal = Frame("收藏印飾", cover, new Vector3(0f, .007f, 0f),
                new Vector3(.055f, .0006f, .055f), gold);
            seal.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

            var face = XRLevelPrefabBuilder.Group("牌面", pivot, Vector3.zero);
            Rounded("牌面底板", face, Vector3.zero, size, front);
            Frame("牌面襯框", face, new Vector3(0f, .0065f, 0f),
                new Vector3(size.x - .003f, .0008f, size.z - .003f), gold);
            var art = XRLevelPrefabBuilder.Picture(face, new Vector3(0f, 0.0068f, .020f), null, Vector2.one);
            var clue = XRLevelPrefabBuilder.Label(face, new Vector3(0f, 0.0071f, 0f),
                new Vector2(.148f, .12f), "", 25f);
            var caption = XRLevelPrefabBuilder.Label(face, new Vector3(0f, .0071f, -.056f), new Vector2(.148f, .03f), "", 22f);
            caption.fontStyle = clue.fontStyle = TMPro.FontStyles.Bold;
            // 放不下時縮小字級，不自動斷行，避免最後一行只剩一個字。
            caption.textWrappingMode = clue.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            var marker = Rounded("配對標記", card, new Vector3(0f, -.002f, size.z * .5f + .002f),
                new Vector3(size.x * .9f, .009f, .005f), gold);
            face.gameObject.SetActive(false);
            marker.SetActive(false);
            SetRef(view, "target", target);
            SetRef(view, "pivot", pivot);
            SetRef(view, "cover", cover.gameObject);
            SetRef(view, "front", face.gameObject);
            SetRef(view, "picture", art);
            SetRef(view, "clue", clue);
            SetRef(view, "caption", caption);
            SetRef(view, "matchedMarker", marker);
            return view;
        }

    }
}

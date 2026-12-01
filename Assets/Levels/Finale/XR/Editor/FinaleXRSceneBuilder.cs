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
            var trayCenter = new Vector3(0f, .006f, -.055f);
            Rounded("胡桃木翻牌托盤", root.transform, trayCenter, new Vector3(.79f, .010f, .408f), display.WoodFinish);
            Rounded("托盤布襯", root.transform, trayCenter + Vector3.up * .0059f,
                new Vector3(.766f, .002f, .383f), display.Linings);
            Frame("托盤鑲線", root.transform, trayCenter + Vector3.up * .0063f,
                new Vector3(.771f, .0017f, .389f), display.Brass);

            var cards = new FinaleXRCard[FinaleMemoryBoard.CardCount];
            for (var index = 0; index < cards.Length; index++)
                cards[index] = BuildCard(root.transform, index, back, front, display.Brass);

            var pictures = new Sprite[FinaleMemoryBoard.PairCount];
            var exhibits = new GameObject[FinaleMemoryBoard.PairCount];
            for (var index = 0; index < pictures.Length; index++)
            {
                pictures[index] = AssetDatabase.LoadAllAssetsAtPath($"{SourcePictures}/CardFace_{index + 1:00}.png")
                    .OfType<Sprite>().First();
                exhibits[index] = display.Exhibit(root.transform, index);
            }

            SetRef(controller, "artifactFacts", AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Levels/Finale/Data/ArtifactFacts.json"));
            SetRefs(controller, "cards", cards.Cast<Object>().ToArray());
            SetRefs(controller, "pictures", pictures.Cast<Object>().ToArray());
            SetRefs(controller, "exhibits", exhibits.Cast<Object>().ToArray());
            SaveScene(scene, Folder + "/L_Finale_XR.unity", addToBuild: false);
            AssetDatabase.SaveAssets();
        }

        private static FinaleXRCard BuildCard(Transform parent, int index, Material back, Material front, Material gold)
        {
            var x = (index % 6 - 2.5f) * 0.123f;
            var z = index < 6 ? -0.129f : 0.008f;
            var card = XRLevelPrefabBuilder.Group($"牌_{index + 1:00}", parent, new Vector3(x, 0.027f, z));
            var size = new Vector3(0.108f, 0.012f, 0.118f);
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
                new Vector3(.096f, .001f, .106f), gold);
            var seal = Frame("收藏印飾", cover, new Vector3(0f, .007f, 0f),
                new Vector3(.039f, .0006f, .039f), gold);
            seal.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            XRLevelPrefabBuilder.Label(cover, new Vector3(0f, 0.0075f, 0f), new Vector2(.075f, .047f), "尋跡", 19f);

            var face = XRLevelPrefabBuilder.Group("牌面", pivot, Vector3.zero);
            Rounded("牌面底板", face, Vector3.zero, size, front);
            Frame("牌面襯框", face, new Vector3(0f, .0065f, 0f),
                new Vector3(.105f, .0008f, .116f), gold);
            var art = XRLevelPrefabBuilder.Picture(face, new Vector3(0f, 0.0068f, 0f), null, Vector2.one);
            var clue = XRLevelPrefabBuilder.Label(face, new Vector3(0f, 0.0071f, 0f),
                new Vector2(0.095f, 0.103f), "");
            var marker = Rounded("配對標記", card, new Vector3(0f, -.002f, .0615f),
                new Vector3(.10f, .009f, .006f), gold);
            face.gameObject.SetActive(false);
            marker.SetActive(false);
            SetRef(view, "target", target);
            SetRef(view, "pivot", pivot);
            SetRef(view, "cover", cover.gameObject);
            SetRef(view, "front", face.gameObject);
            SetRef(view, "picture", art);
            SetRef(view, "clue", clue);
            SetRef(view, "matchedMarker", marker);
            return view;
        }

    }
}

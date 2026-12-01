using System.Linq;
using TrackingNIU;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using XunJiYiDa.Levels.Shared.XR.Editor;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;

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
            var green = Material("TableRunner", "#2B473D");
            var back = Material("CardBack", "#36576D");
            var front = Material("CardFront", "#294554");
            var gold = Material("MatchGold", "#D1A754");
            var clay = Material("Clay", "#BF7C59");
            var wood = Material("Wood", "#A7805E");
            var agate = Material("Agate", "#B45E47");
            CreateBox("牌桌", root.transform, new Vector3(0f, 0.005f, -0.055f),
                new Vector3(0.77f, 0.01f, 0.395f), green, false);

            var cards = new FinaleXRCard[FinaleMemoryBoard.CardCount];
            for (var index = 0; index < cards.Length; index++)
                cards[index] = BuildCard(root.transform, index, back, front, gold);

            var pictures = new Sprite[FinaleMemoryBoard.PairCount];
            var exhibits = new GameObject[FinaleMemoryBoard.PairCount];
            for (var index = 0; index < pictures.Length; index++)
            {
                pictures[index] = AssetDatabase.LoadAllAssetsAtPath($"{SourcePictures}/CardFace_{index + 1:00}.png")
                    .OfType<Sprite>().First();
                exhibits[index] = BuildExhibit(root.transform, index, green, gold, clay, wood, agate);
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
            CreateBox("牌背底板", cover, Vector3.zero, size, back, false);
            XRLevelPrefabBuilder.Label(cover, new Vector3(0f, 0.0075f, 0f), new Vector2(0.1f, 0.07f), "尋跡", 24f);

            var face = XRLevelPrefabBuilder.Group("牌面", pivot, Vector3.zero);
            CreateBox("牌面底板", face, Vector3.zero, size, front, false);
            var art = XRLevelPrefabBuilder.Picture(face, new Vector3(0f, 0.0068f, 0f), null, Vector2.one);
            var clue = XRLevelPrefabBuilder.Label(face, new Vector3(0f, 0.0071f, 0f),
                new Vector2(0.095f, 0.103f), "");
            var marker = CreateBox("配對標記", card, new Vector3(0f, -0.002f, 0.0615f),
                new Vector3(0.1f, 0.009f, 0.006f), gold, false);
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

        private static GameObject BuildExhibit(Transform parent, int index, Material pedestal,
            Material gold, Material clay, Material wood, Material agate)
        {
            var group = XRLevelPrefabBuilder.Group($"文物_{index + 1:00}", parent,
                new Vector3((index - 2.5f) * 0.124f, 0.012f, 0.157f));
            CreateBox("展臺", group, Vector3.zero, new Vector3(0.111f, 0.022f, 0.094f), pedestal, false);
            XRLevelPrefabBuilder.Label(group, new Vector3(0f, 0.013f, -0.031f),
                new Vector2(0.107f, 0.025f), FinaleXRController.ArtifactName(index));

            GameObject Shape(string name, PrimitiveType type, Vector3 position, Vector3 size, Material material)
                => CreatePrimitive(type, name, group, position, size, material, false);

            var middle = new Vector3(0f, 0.053f, 0.008f);
            switch (index)
            {
                case 0:
                    Shape("魚身", PrimitiveType.Sphere, middle, new Vector3(0.075f, 0.047f, 0.024f), gold);
                    Shape("魚尾", PrimitiveType.Cube, middle + Vector3.right * 0.040f,
                        new Vector3(0.028f, 0.025f, 0.012f), gold).transform.localRotation = Quaternion.Euler(0, 0, 45);
                    break;
                case 1:
                    Shape("金箔", PrimitiveType.Sphere, middle, new Vector3(0.053f, 0.075f, 0.008f), gold);
                    break;
                case 2:
                    Shape("陶罐身", PrimitiveType.Sphere, middle, new Vector3(0.067f, 0.072f, 0.067f), clay);
                    Shape("罐口", PrimitiveType.Cylinder, middle + Vector3.up * 0.033f,
                        new Vector3(0.042f, 0.009f, 0.042f), clay);
                    break;
                case 3:
                    Shape("鏟面", PrimitiveType.Cube, middle + Vector3.down * 0.015f,
                        new Vector3(0.046f, 0.042f, 0.012f), wood);
                    Shape("鏟柄", PrimitiveType.Cylinder, middle + Vector3.up * 0.019f,
                        new Vector3(0.012f, 0.039f, 0.012f), wood);
                    break;
                case 4:
                    Shape("圓雕板", PrimitiveType.Cylinder, middle, new Vector3(0.072f, 0.006f, 0.072f), wood)
                        .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    break;
                case 5:
                    for (var i = 0; i < 3; i++)
                        Shape("瑪瑙珠", PrimitiveType.Sphere, middle + new Vector3((i - 1) * 0.023f, -0.013f, 0f),
                            new Vector3(0.023f, 0.026f, 0.026f), agate);
                    break;
            }
            group.gameObject.SetActive(false);
            return group.gameObject;
        }

        private static Material Material(string name, string color)
            => GetOrCreateMaterial(Folder + "/Materials/" + name + ".mat", Hex(color));
    }
}

using System.Linq;
using TrackingNIU;
using TrackingNIU.XR;
using TrackingNIU.XR.Editor;
using UnityEditor;
using UnityEngine;
using XunJiYiDa.Levels.Shared.XR.Editor;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;
using static XunJiYiDa.Levels.Shared.XR.Editor.XRTabletopArt;

namespace XunJiYiDa.Levels.Timeline.XR.Editor
{
    public static class TimelineXRSceneBuilder
    {
        private const string Folder = "Assets/Levels/Timeline/XR";
        private const string ArchiveAtlas = Folder + "/Art/SchoolHistoryVignettes.png";
        private static readonly Vector2 PictureSize = new Vector2(.115f, .069f);

        [MenuItem("尋跡宜大/MR 原型/關卡/百年軌跡", priority = 22)]
        public static void Build()
        {
            if (!TryNewScene(out var scene))
                return;

            var root = CreateLevelRoot(new Vector2(1f, 0.6f));
            var controller = XRLevelPrefabBuilder.AddController<TimelineXRController>(root, LevelId.Timeline);
            var walnut = Finish(Folder, "Rail", "#D1BDA7", smoothness: .34f, texture: Walnut);
            var cloth = Finish(Folder, "Card", "#9EACB4", texture: Bookcloth);
            var slotMaterial = Finish(Folder, "Slot", "#243F46", smoothness: .24f);
            var brass = Finish(Folder, "Inlay", "#AE9060", .31f, .38f);
            var paper = Finish(Folder, "PhotoPaper", "#DFD5BE", smoothness: .2f);
            var slotLip = Finish(Folder, "SlotLip", "#25332F", .08f, .27f);
            Table(root.transform, walnut, brass);

            var railPosition = new Vector3(0f, .012f, .089f);
            Rounded("胡桃木年代展示架", root.transform, railPosition, new Vector3(.929f, .019f, .247f), walnut);
            Frame("展示架黃銅嵌線", root.transform, railPosition + Vector3.up * .01f,
                new Vector3(.923f, .002f, .241f), brass);

            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(ArchiveAtlas);
            var stages = TimelineHistory.Stages;
            var cards = new XRGrabbable[stages.Count];
            var slots = new XRSnapSocket[stages.Count];
            for (var index = 0; index < stages.Count; index++)
            {
                var stage = stages[index];
                var x = (index - 2) * 0.18f;
                var id = stage.Year.ToString();
                var card = XRLevelPrefabBuilder.Group("校史卡_" + stage.ShortName, root.transform, new Vector3(x, .019f, -.16f));
                var collider = card.gameObject.AddComponent<BoxCollider>();
                collider.size = new Vector3(.142f, .018f, .125f);
                Rounded("布面相卡", card, Vector3.zero, collider.size, cloth);
                Frame("卡邊燙金細線", card, Vector3.up * .0093f, new Vector3(.134f, .0009f, .116f), brass);
                Rounded("相紙襯底", card, new Vector3(0f, .0095f, .016f), new Vector3(.121f, .0011f, .076f), paper);
                AddPicture(card, index, id, atlas);
                XRLevelPrefabBuilder.Label(card, new Vector3(0f, .0112f, -.036f),
                    new Vector2(.127f, .028f), stage.ShortName);
                cards[index] = MakeGrabbable(card.gameObject, id);

                var slot = XRLevelPrefabBuilder.Group("年代槽_" + id, root.transform, new Vector3(x, .032f, .066f));
                var recess = new Vector3(x, .0225f, .066f);
                Rounded("植絨定位底", root.transform, recess, new Vector3(.152f, .002f, .128f), slotMaterial);
                Frame("定位槽邊", root.transform, recess + Vector3.up * .0013f,
                    new Vector3(.154f, .0025f, .13f), slotLip);
                Rounded("年代銘牌", root.transform, new Vector3(x, .022f, .163f),
                    new Vector3(.116f, .0035f, .034f), slotLip);
                XRLevelPrefabBuilder.Label(root.transform, new Vector3(x, .0245f, .163f),
                    new Vector2(.15f, .033f), id, 26f);
                slots[index] = MakeSocket(slot.gameObject, .061f, new[] { id }, true, true, slot);
                slot.gameObject.AddComponent<SocketCenterFilter>();
            }

            SetRefs(controller, "cards", cards.Cast<Object>().ToArray());
            SetRefs(controller, "slots", slots.Cast<Object>().ToArray());
            SetRef(controller, "exhibit", ArtifactExhibitBuilder.Create(root.transform,
                new[] { AssetDatabase.LoadAssetAtPath<GameObject>(GeneratedModelUtility.ArtifactFolder + "WoodenDiscCarved.prefab") },
                Folder + "/Materials"));
            AddMusic(root.transform, "Kistol - Snowfall (Looped ver.).ogg", .37f);
            SaveScene(scene, Folder + "/L_Timeline_XR.unity", addToBuild: false);
            AssetDatabase.SaveAssets();
        }

        private static void AddPicture(Transform card, int index, string year, Texture2D atlas)
        {
            var position = new Vector3(0f, .0104f, .016f);
            if (atlas == null)
            {
                var photo = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Levels/Timeline/Sprites/School_{index + 1:00}_{year}.png");
                XRLevelPrefabBuilder.Picture(card, position, photo, PictureSize);
                return;
            }

            // 從共用圖集取樣，略過每格的邊緣並裁切成相卡比例。
            var photoMaterial = Finish(Folder, $"SchoolVignette{index + 1}", "#FFFFFF", smoothness: .18f);
            photoMaterial.SetTexture("_BaseMap", atlas);
            var cell = new Vector2(1f / 3f, .5f);
            var crop = cell * .88f;
            var cellAspect = atlas.width * crop.x / (atlas.height * crop.y);
            var targetAspect = PictureSize.x / PictureSize.y;
            if (cellAspect > targetAspect)
                crop.x *= targetAspect / cellAspect;
            else
                crop.y *= cellAspect / targetAspect;
            photoMaterial.SetTextureScale("_BaseMap", crop);
            photoMaterial.SetTextureOffset("_BaseMap",
                new Vector2(index % 3 * cell.x, (1 - index / 3) * cell.y) + (cell - crop) * .5f);
            EditorUtility.SetDirty(photoMaterial);
            var photoPanel = CreatePrimitive(PrimitiveType.Quad, "校史意象圖", card, position,
                new Vector3(PictureSize.x, PictureSize.y, 1f), photoMaterial, keepCollider: false);
            photoPanel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
    }
}

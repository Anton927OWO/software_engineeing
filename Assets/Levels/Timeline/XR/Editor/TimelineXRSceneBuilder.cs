using System.Linq;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEditor;
using UnityEngine;
using XunJiYiDa.Levels.Shared.XR.Editor;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;

namespace XunJiYiDa.Levels.Timeline.XR.Editor
{
    public static class TimelineXRSceneBuilder
    {
        private const string Folder = "Assets/Levels/Timeline/XR";

        [MenuItem("尋跡宜大/MR 原型/關卡/百年軌跡", priority = 22)]
        public static void Build()
        {
            if (!TryNewScene(out var scene))
                return;

            var root = CreateLevelRoot(new Vector2(1f, 0.6f));
            var controller = XRLevelPrefabBuilder.AddController<TimelineXRController>(root, LevelId.Timeline);
            var cardMaterial = GetOrCreateMaterial(Folder + "/Materials/Card.mat", Hex("#2D465B"));
            var slotMaterial = GetOrCreateMaterial(Folder + "/Materials/Slot.mat", Hex("#4B6A5E"));
            var railMaterial = GetOrCreateMaterial(Folder + "/Materials/Rail.mat", Hex("#28352F"));
            CreateBox("年代軸", root.transform, new Vector3(0f, 0.006f, 0.085f),
                new Vector3(0.92f, 0.012f, 0.235f), railMaterial, false);

            var stages = TimelineHistory.Stages;
            var cards = new XRGrabbable[stages.Count];
            var slots = new XRSnapSocket[stages.Count];
            for (var index = 0; index < stages.Count; index++)
            {
                var stage = stages[index];
                var x = (index - 2) * 0.18f;
                var id = stage.Year.ToString();
                var card = XRLevelPrefabBuilder.Group("校史卡_" + stage.ShortName, root.transform, new Vector3(x, 0.019f, -0.16f));
                var collider = card.gameObject.AddComponent<BoxCollider>();
                collider.size = new Vector3(0.142f, 0.018f, 0.125f);
                CreateBox("卡面", card, Vector3.zero, collider.size, cardMaterial, false);
                var photo = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Levels/Timeline/Sprites/School_{index + 1:00}_{id}.png");
                XRLevelPrefabBuilder.Picture(card, new Vector3(0f, 0.0105f, 0.02f), photo, new Vector2(0.118f, 0.063f));
                XRLevelPrefabBuilder.Label(card, new Vector3(0f, 0.0112f, -0.040f), new Vector2(0.137f, 0.03f), stage.ShortName);
                cards[index] = MakeGrabbable(card.gameObject, id);

                var slot = XRLevelPrefabBuilder.Group("年代槽_" + id, root.transform, new Vector3(x, 0.032f, 0.066f));
                CreateBox("放置區", root.transform, new Vector3(x, 0.016f, 0.066f),
                    new Vector3(0.151f, 0.009f, 0.127f), slotMaterial, false);
                XRLevelPrefabBuilder.Label(root.transform, new Vector3(x, 0.022f, 0.162f),
                    new Vector2(0.15f, 0.033f), id, 28f);
                slots[index] = MakeSocket(slot.gameObject, 0.061f, new[] { id }, true, true, slot);
                slot.gameObject.AddComponent<TimelineXRSocketFilter>();
            }

            SetRefs(controller, "cards", cards.Cast<Object>().ToArray());
            SetRefs(controller, "slots", slots.Cast<Object>().ToArray());
            SaveScene(scene, Folder + "/L_Timeline_XR.unity", addToBuild: false);
            AssetDatabase.SaveAssets();
        }
    }
}

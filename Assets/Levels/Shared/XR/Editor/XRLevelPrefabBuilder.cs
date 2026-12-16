using System;
using TMPro;
using TrackingNIU;
using UnityEditor;
using UnityEngine;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;

namespace XunJiYiDa.Levels.Shared.XR.Editor
{
    public static class XRLevelPrefabBuilder
    {
        public const string PanelPath = "Assets/Levels/Shared/XR/Prefabs/XRLevelUI.prefab";

        [MenuItem("尋跡宜大/MR 原型/關卡/共用面板", priority = 21)]
        public static void BuildPanel()
        {
            if (AssetDatabase.LoadAssetAtPath<XRLevelUI>(PanelPath) != null)
                return;
            EnsureFolder("Assets/Levels/Shared/XR/Prefabs");
            var go = new GameObject("XRLevelUI", typeof(XRLevelUI));
            try
            {
                if (PrefabUtility.SaveAsPrefabAsset(go, PanelPath) == null)
                    throw new InvalidOperationException("無法儲存 MR 共用面板。");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        public static T AddController<T>(GameObject root, LevelId id) where T : XRLevelController
        {
            BuildPanel();
            AddTestLauncher(root.transform, id);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PanelPath);
            var ui = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            var controller = root.AddComponent<T>();
            SetRef(controller, "ui", ui.GetComponent<XRLevelUI>());

            var light = new GameObject("TableLight", typeof(Light));
            light.transform.SetParent(root.transform, false);
            light.transform.localRotation = Quaternion.Euler(52f, -24f, 0f);
            var fixture = light.GetComponent<Light>();
            fixture.type = LightType.Directional;
            fixture.color = new Color(1f, .92f, .82f);
            fixture.intensity = 1.05f;
            RenderSettings.ambientLight = new Color(.44f, .48f, .53f);
            fixture.shadows = LightShadows.Soft;
            fixture.shadowStrength = .58f;
            fixture.shadowBias = .07f;
            fixture.shadowNormalBias = .20f;
            return controller;
        }

        public static Transform Group(string name, Transform parent, Vector3 position)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            return group;
        }

        public static TextMeshPro Label(Transform parent, Vector3 position, Vector2 size, string value,
            float fontSize = 20f)
        {
            var label = new GameObject("文字標籤", typeof(RectTransform), typeof(TextMeshPro)).GetComponent<TextMeshPro>();
            label.transform.SetParent(parent, false);
            label.transform.localPosition = position;
            label.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            label.transform.localScale = Vector3.one * 0.01f;
            label.rectTransform.sizeDelta = size * 100f;
            label.font = LoadFont();
            label.text = value;
            label.fontSize = fontSize;
            label.enableAutoSizing = true;
            label.fontSizeMin = 9f;
            label.fontSizeMax = fontSize;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color32(255, 250, 229, 255);
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }

        public static SpriteRenderer Picture(Transform parent, Vector3 position, Sprite sprite, Vector2 size)
        {
            var picture = new GameObject("圖像", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            picture.transform.SetParent(parent, false);
            picture.transform.localPosition = position;
            picture.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            FitPicture(picture, sprite, size);
            return picture;
        }

        private static void FitPicture(SpriteRenderer picture, Sprite sprite, Vector2 size)
        {
            if (sprite == null)
                return;
            picture.sprite = sprite;
            var nativeSize = sprite.bounds.size;
            var scale = Mathf.Min(size.x / nativeSize.x, size.y / nativeSize.y);
            picture.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}

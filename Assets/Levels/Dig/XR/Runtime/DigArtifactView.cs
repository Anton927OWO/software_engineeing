using System.Collections.Generic;
using UnityEngine;
using TrackingNIU.XR;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>文物受損紅閃；完成後保留獨立勾選標記，不改變文物原色。</summary>
    public sealed class DigArtifactView : MonoBehaviour
    {
        [SerializeField] private DigXRController controller;
        [SerializeField] private int zone;
        Renderer[] renderers;
        float flashUntil;
        Color flashColor;
        MaterialPropertyBlock block;
        Transform completionMarker;
        Material markerMaterial;
        readonly Dictionary<SpriteRenderer, Color> spriteColors = new Dictionary<SpriteRenderer, Color>();
        void Awake() => block = new MaterialPropertyBlock();

        void Start()
        {
            renderers = GetComponentsInChildren<Renderer>();
        }
        void OnEnable() { if (controller != null) controller.Feedback += OnFeedback; }
        void OnDisable()
        {
            if (controller != null) controller.Feedback -= OnFeedback;
            flashUntil = 0; Paint(false);
        }
        void OnFeedback(int index, DigBrushFeedback flags)
        {
            if (index != zone) return;
            if ((flags & DigBrushFeedback.Damage) != 0)
            {
                flashColor = new Color32(255, 90, 90, 255);
                flashUntil = Time.unscaledTime + .3f;
            }
            else return;
            Paint(true);
        }
        void Update()
        {
            if (flashUntil <= 0 || Time.unscaledTime < flashUntil) return;
            flashUntil = 0; Paint(false);
        }
        void LateUpdate()
        {
            bool completed = controller != null && controller.Rule != null && controller.Rule.IsCompleted(zone);
            if (completed && completionMarker == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) return;
                markerMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                markerMaterial.SetColor("_BaseColor", new Color32(255, 243, 194, 255));
                completionMarker = new GameObject("CompletedMarker").transform;
                completionMarker.SetParent(transform, false);
                var line = completionMarker.gameObject.AddComponent<LineRenderer>();
                line.sharedMaterial = markerMaterial;
                line.useWorldSpace = false;
                line.widthMultiplier = .004f;
                line.numCapVertices = 3;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.positionCount = 3;
                line.SetPositions(new[] { new Vector3(-.017f, 0, 0), new Vector3(-.005f, -.012f, 0), new Vector3(.019f, .016f, 0) });
            }
            if (completionMarker == null) return;
            completionMarker.gameObject.SetActive(completed);
            if (!completed) return;
            completionMarker.position = transform.position + Vector3.up * .085f;
            var head = MRCore.Instance != null ? MRCore.Instance.Head : null;
            if (head != null && (completionMarker.position - head.position).sqrMagnitude > .0001f)
                completionMarker.rotation = Quaternion.LookRotation(completionMarker.position - head.position, Vector3.up);
        }
        void OnDestroy()
        {
            if (markerMaterial != null) Destroy(markerMaterial);
        }
        void Paint(bool flash)
        {
            // 外觀可以在執行期間替換，不能快取舊模型的 renderer。
            renderers = GetComponentsInChildren<Renderer>();
            if (renderers == null || block == null) return;
            foreach (var renderer in renderers)
            {
                // 灰盒使用期中插圖；Sprite的頂點色須透過SpriteRenderer設定，與模型材質無關。
                if (renderer is SpriteRenderer sprite)
                {
                    if (flash)
                    {
                        if (!spriteColors.ContainsKey(sprite)) spriteColors.Add(sprite, sprite.color);
                        sprite.color = flashColor;
                    }
                    else if (spriteColors.TryGetValue(sprite, out Color color)) sprite.color = color;
                    continue;
                }
                block.Clear();
                if (flash)
                {
                    block.SetColor("_BaseColor", flashColor);
                    block.SetColor("_Color", flashColor);
                }
                renderer.SetPropertyBlock(block);
            }
            if (!flash) spriteColors.Clear();
        }
    }
}

using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>灰盒知識卡的原版插圖展示；正式共用圖文面板接管後可停用整個物件。</summary>
    public sealed class DigXRKnowledgeIllustration : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer picture;
        [SerializeField] private GameObject card;
        public Sprite Illustration => picture != null && card.activeSelf ? picture.sprite : null;

        public void AlignTo(RectTransform panel)
        {
            if (card == null || !card.activeSelf || panel == null) return;
            // 圖片放在知識面板左側上方，與文字一起定位，不再平放於探坑下方。
            var rect = panel.rect;
            card.transform.position = panel.TransformPoint(new Vector3(rect.xMin, rect.yMin + rect.height * .72f, 0))
                - panel.right * .13f - panel.forward * .01f;
            card.transform.rotation = panel.rotation * Quaternion.Euler(-90, 0, 0);
        }

        public void Show(Sprite sprite)
        {
            if (picture == null || card == null) return;
            card.SetActive(sprite != null);
            picture.sprite = sprite;
            if (sprite == null) return;
            var size = sprite.bounds.size;
            float scale = .17f / Mathf.Max(.001f, size.x, size.y);
            picture.transform.localScale = Vector3.one * scale;
        }
    }
}

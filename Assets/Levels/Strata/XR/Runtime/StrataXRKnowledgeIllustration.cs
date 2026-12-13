using UnityEngine;

namespace XunJiYiDa.Levels.Strata.XR
{
    /// <summary>知識卡原圖；獨立於可替換的文物模型。</summary>
    public sealed class StrataXRKnowledgeIllustration : MonoBehaviour
    {
        [SerializeField] private GameObject card;
        [SerializeField] private SpriteRenderer picture;
        public Sprite Illustration => picture != null && card != null && card.activeSelf ? picture.sprite : null;
        public void Show(Sprite image)
        {
            if (card == null || picture == null) return;
            card.SetActive(image != null); picture.sprite = image;
            if (image == null) return;
            picture.transform.localScale = Vector3.one * (.17f / Mathf.Max(.001f, image.bounds.size.x, image.bounds.size.y));
        }
        public void AlignTo(RectTransform panel)
        {
            if (panel == null || card == null || !card.activeSelf) return;
            card.transform.position = panel.TransformPoint(new Vector3(panel.rect.xMin, panel.rect.height * .72f, 0))
                - panel.right * .13f - panel.forward * .01f;
            card.transform.rotation = panel.rotation * Quaternion.Euler(-90, 0, 0);
        }
    }
}

using UnityEngine;
namespace XunJiYiDa.Levels.Strata.XR
{
    /// <summary>替換靜態美術外觀；抓取、ID 與簡單碰撞體留在外層。</summary>
    public sealed class StrataModelSlot : MonoBehaviour
    {
        [SerializeField] private GameObject placeholder;
        [SerializeField] private GameObject modelPrefab;
        public GameObject ModelPrefab => modelPrefab;
        void Start()
        {
            if (modelPrefab == null) return;
            var model = Instantiate(modelPrefab, transform);
            model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity;
            foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            if (placeholder != null) placeholder.SetActive(false);
        }
    }
}

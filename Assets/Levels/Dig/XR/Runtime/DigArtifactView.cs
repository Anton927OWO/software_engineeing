using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>固定文物的模型替換點；替換外觀後仍需依俯視外形更新同區的輪廓遮罩。</summary>
    public sealed class DigArtifactView : MonoBehaviour
    {
        [SerializeField] private GameObject placeholder;
        [SerializeField] private GameObject modelPrefab;
        public GameObject ModelPrefab => modelPrefab;

        void Start()
        {
            if (modelPrefab == null) return;
            var model = Instantiate(modelPrefab, transform);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            if (placeholder != null) placeholder.SetActive(false);
        }
    }
}

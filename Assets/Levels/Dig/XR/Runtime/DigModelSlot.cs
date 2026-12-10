using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>純外觀插槽；模型碰撞、剛體不參與關卡判定，抓取點與刷毛點位於插槽之外。</summary>
    public sealed class DigModelSlot : MonoBehaviour
    {
        [SerializeField] private GameObject modelPrefab;
        [SerializeField] private GameObject placeholder;
        [SerializeField] private Vector3 fitSize = new Vector3(.11f, .016f, .11f);
        [SerializeField] private bool autoFit = true;
        [SerializeField] private Vector3 modelRotation;
        [SerializeField] private Vector3 modelOffset;
        [SerializeField] private Vector3 modelScale = Vector3.one;
        GameObject instance;
        public GameObject ModelPrefab => modelPrefab;
        public GameObject Instance => instance;
        public void SetFitSize(Vector3 value) => fitSize = value;
        public void SetModel(GameObject prefab) { modelPrefab = prefab; if (Application.isPlaying) Apply(); }
        void Start() => Apply();
        public void Apply()
        {
            if (instance != null) { instance.SetActive(false); if (Application.isPlaying) Destroy(instance); else DestroyImmediate(instance); }
            if (placeholder != null) placeholder.SetActive(modelPrefab == null);
            instance = null;
            if (modelPrefab == null) return;
            instance = Instantiate(modelPrefab, transform);
            instance.SetActive(true);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.Euler(modelRotation);
            instance.transform.localScale = Vector3.one;
            foreach (var collider in instance.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var body in instance.GetComponentsInChildren<Rigidbody>(true)) { body.isKinematic = true; body.detectCollisions = false; }
            // 在插槽座標量測所有子 renderer；不要求模型底部原點或特定階層。
            var bounds = new Bounds(); bool any = false;
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                var b = renderer.localBounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    var p = b.center + Vector3.Scale(b.extents, new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                    p = transform.InverseTransformPoint(renderer.transform.TransformPoint(p));
                    if (!any) { bounds = new Bounds(p, Vector3.zero); any = true; } else bounds.Encapsulate(p);
                }
            }
            var scale = Vector3.one;
            if (autoFit && any)
            {
                scale = new Vector3(fitSize.x / Mathf.Max(.00001f, bounds.size.x), fitSize.y / Mathf.Max(.00001f, bounds.size.y), fitSize.z / Mathf.Max(.00001f, bounds.size.z));
                instance.transform.localScale = Vector3.Scale(scale, modelScale);
                instance.transform.localPosition = -Vector3.Scale(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z), instance.transform.localScale);
            }
            else instance.transform.localScale = modelScale;
            instance.transform.localPosition += modelOffset;
            GetComponentInParent<DigXRBrushFeedback>()?.RefreshVisuals();
        }
    }
}

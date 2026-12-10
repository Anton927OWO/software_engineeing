using UnityEngine;
namespace XunJiYiDa.Levels.Strata.XR
{
    /// <summary>純外觀插槽；尺寸與原點可適配，抓取、ID 與判定留在外層。</summary>
    public sealed class StrataModelSlot : MonoBehaviour
    {
        [SerializeField] private GameObject placeholder;
        [SerializeField] private GameObject modelPrefab;
        [SerializeField] private bool autoFit = true;
        [SerializeField] private Vector3 fitSize = new Vector3(.11f, .04f, .07f);
        [SerializeField] private Vector3 modelRotation;
        [SerializeField] private Vector3 modelOffset;
        [SerializeField] private Vector3 modelScale = Vector3.one;
        GameObject instance;
        public GameObject ModelPrefab => modelPrefab;
        public GameObject Instance => instance;
        public void SetModel(GameObject prefab) { modelPrefab = prefab; if (Application.isPlaying) Apply(); }
        void Start() => Apply();
        public void Apply()
        {
            if (instance != null)
            { instance.SetActive(false); if (Application.isPlaying) Destroy(instance); else DestroyImmediate(instance); }
            instance = null;
            if (placeholder != null) placeholder.SetActive(modelPrefab == null);
            if (modelPrefab == null) return;
            instance = Instantiate(modelPrefab, transform);
            instance.SetActive(true);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.Euler(modelRotation);
            instance.transform.localScale = Vector3.one;
            foreach (var collider in instance.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var body in instance.GetComponentsInChildren<Rigidbody>(true))
            { body.isKinematic = true; body.detectCollisions = false; }
            var bounds = new Bounds(); bool any = false;
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            for (int corner = 0; corner < 8; corner++)
            {
                var b = renderer.localBounds;
                var sign = new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1);
                var p = transform.InverseTransformPoint(renderer.transform.TransformPoint(b.center + Vector3.Scale(b.extents, sign)));
                if (!any) { bounds = new Bounds(p, Vector3.zero); any = true; } else bounds.Encapsulate(p);
            }
            float scale = 1;
            if (autoFit && any)
                scale = Mathf.Min(fitSize.x / Mathf.Max(.00001f, bounds.size.x),
                    fitSize.y / Mathf.Max(.00001f, bounds.size.y), fitSize.z / Mathf.Max(.00001f, bounds.size.z));
            instance.transform.localScale = modelScale * scale;
            if (autoFit && any)
                instance.transform.localPosition = -Vector3.Scale(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z), instance.transform.localScale);
            instance.transform.localPosition += modelOffset;
        }
    }
}

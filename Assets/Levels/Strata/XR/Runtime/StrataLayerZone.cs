using System.Collections.Generic;
using TrackingNIU.XR;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace XunJiYiDa.Levels.Strata.XR
{
    /// <summary>
    /// 一層土的放置範圍。文物離哪一層的土面最近，就算放進那一層；高度也算進去，
    /// 所以從低角度看也和眼睛看到的一致。會放進去的那一層名牌與繩圈會亮起來。
    /// </summary>
    [RequireComponent(typeof(XRSocketInteractor))]
    public sealed class StrataLayerZone : MonoBehaviour, IXRHoverFilter, IXRSelectFilter
    {
        /// <summary>離土面超過這個距離就算放在空中（公尺）。</summary>
        public const float Reach = .10f;
        const float HalfWidth = .50f;
        /// <summary>探坑前緣再往前就是托盤，那裡的文物不算放進土裡。</summary>
        const float TrayEdge = -.165f;

        [SerializeField, Tooltip("前坡底、前坡頂、平面後緣；X 是深度、Y 是高度，以探坑根物件為準")]
        private Vector2[] profile = new Vector2[3];
        [SerializeField, Tooltip("亮起時要換材質的物件")] private Renderer[] highlighted;
        [SerializeField, Tooltip("亮起時的材質，順序和上面相同")] private Material[] highlights;
        static readonly List<StrataLayerZone> Zones = new List<StrataLayerZone>();
        XRSocketInteractor socket;
        Material[] normal;
        bool isLit;

        public bool canProcess => isActiveAndEnabled;
        public bool IsLit => isLit;

        void Awake()
        {
            socket = GetComponent<XRSocketInteractor>();
            normal = new Material[highlighted.Length];
            for (int i = 0; i < normal.Length; i++) normal[i] = highlighted[i].sharedMaterial;
        }
        void OnEnable() { Zones.Add(this); socket.hoverFilters.Add(this); socket.selectFilters.Add(this); }
        void OnDisable() { Zones.Remove(this); socket.hoverFilters.Remove(this); socket.selectFilters.Remove(this); SetLit(false); }

        public bool Process(IXRHoverInteractor interactor, IXRHoverInteractable interactable) => Nearest(interactable.transform.position) == this;
        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable) => Nearest(interactable.transform.position) == this;

        /// <summary>離這個位置最近的土層；太遠或在左右兩側之外時傳回 null。</summary>
        public static StrataLayerZone Nearest(Vector3 position)
        {
            StrataLayerZone nearest = null; float best = Reach;
            foreach (var zone in Zones)
            {
                float distance = zone.Distance(position);
                if (distance >= best) continue;
                best = distance; nearest = zone;
            }
            return nearest;
        }

        float Distance(Vector3 position)
        {
            var local = transform.parent.InverseTransformPoint(position);
            if (Mathf.Abs(local.x) > HalfWidth || local.z < TrayEdge) return float.MaxValue;
            var point = new Vector2(local.z, local.y); float best = float.MaxValue;
            for (int i = 1; i < profile.Length; i++)
            {
                var side = profile[i] - profile[i - 1];
                float t = Mathf.Clamp01(Vector2.Dot(point - profile[i - 1], side) / side.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(point, profile[i - 1] + side * t));
            }
            return best;
        }

        public void SetLit(bool lit)
        {
            if (isLit == lit) return;
            isLit = lit;
            for (int i = 0; i < highlighted.Length; i++) highlighted[i].sharedMaterial = lit ? highlights[i] : normal[i];
        }

        /// <summary>只點亮 held 會放進去的那一層；沒有拿東西時全部熄滅。</summary>
        public static void Highlight(XRGrabbable held)
        {
            var target = held != null ? Nearest(held.transform.position) : null;
            foreach (var zone in Zones) zone.SetLit(zone == target && zone.socket.enabled);
        }
    }
}

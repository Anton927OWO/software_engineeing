using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace XunJiYiDa.Levels.Timeline.XR
{
    [RequireComponent(typeof(XRSocketInteractor))]
    public sealed class TimelineXRSocketFilter : MonoBehaviour, IXRHoverFilter, IXRSelectFilter
    {
        [SerializeField] private Vector2 halfSize = new Vector2(0.075f, 0.065f);

        private XRSocketInteractor socket;
        public bool canProcess => isActiveAndEnabled;

        private void OnEnable()
        {
            socket = GetComponent<XRSocketInteractor>();
            socket.hoverFilters.Add(this);
            socket.selectFilters.Add(this);
        }

        private void OnDisable()
        {
            socket.hoverFilters.Remove(this);
            socket.selectFilters.Remove(this);
        }

        public bool Process(IXRHoverInteractor interactor, IXRHoverInteractable interactable)
            => IsCentered(interactable.transform);

        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
            => IsCentered(interactable.transform);

        private bool IsCentered(Transform item)
        {
            // 卡片邊緣可能碰到相鄰插槽，只讓卡片中心所在的槽接手。
            var position = transform.InverseTransformPoint(item.position);
            return Mathf.Abs(position.x) <= halfSize.x && Mathf.Abs(position.z) <= halfSize.y;
        }
    }
}

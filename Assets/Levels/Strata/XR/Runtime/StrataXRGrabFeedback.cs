using TrackingNIU.XR;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace XunJiYiDa.Levels.Strata.XR
{
    /// <summary>單按拿起／再按放下；歸位或停用後歸還手把模式，不改共用抓取元件。</summary>
    [RequireComponent(typeof(XRGrabbable))]
    public sealed class StrataXRGrabFeedback : MonoBehaviour
    {
        [SerializeField] private StrataXRController controller;
        [SerializeField] private int artifactIndex = -1;
        [SerializeField] private GameObject completedIndicator;
        [SerializeField] private GameObject nameIndicator;
        [SerializeField] private Transform captionAnchor;
        XRGrabbable item;
        XRBaseInputInteractor holder;
        XRBaseInputInteractor.InputTriggerType previous;
        void Awake() => item = GetComponent<XRGrabbable>();
        void OnEnable()
        {
            item.Grabbed += Grabbed;
            item.Interactable.selectExited.AddListener(Exited);
        }
        void OnDisable()
        {
            item.Grabbed -= Grabbed;
            item.Interactable.selectExited.RemoveListener(Exited);
            Restore();
        }
        void Grabbed(XRGrabbable value)
        {
            Restore();
            holder = value.LastHolder as XRBaseInputInteractor;
            if (holder != null)
            {
                previous = holder.selectActionTrigger;
                holder.selectActionTrigger = XRBaseInputInteractor.InputTriggerType.Toggle;
            }
            Haptics.Play(value.LastHolder, HapticPreset.Tick);
        }
        // 鎖定時共用XRGrabbable不發Released，須直接接XRI退出事件還原模式。
        void Exited(SelectExitEventArgs _) => Restore();
        void Restore()
        {
            if (holder != null && holder.selectActionTrigger == XRBaseInputInteractor.InputTriggerType.Toggle)
                holder.selectActionTrigger = previous;
            holder = null;
        }
        void LateUpdate()
        {
            if (captionAnchor != null) captionAnchor.gameObject.SetActive(item != null && !item.IsHeld);
            var head = MRCore.Instance != null ? MRCore.Instance.Head : null;
            if (captionAnchor != null && head != null && (captionAnchor.position - head.position).sqrMagnitude > .0001f)
                captionAnchor.rotation = Quaternion.LookRotation(captionAnchor.position - head.position, Vector3.up);
            if (completedIndicator != null)
            {
                bool done = controller != null && controller.Rule != null && artifactIndex >= 0 && controller.Rule.IsPlaced(artifactIndex);
                completedIndicator.SetActive(done);
                if (nameIndicator != null) nameIndicator.SetActive(!done);
            }
        }
    }
}

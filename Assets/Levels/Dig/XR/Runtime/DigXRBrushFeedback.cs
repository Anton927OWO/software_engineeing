using TrackingNIU.XR;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>只訂閱共用抓取事件；握住時刷毛變色，並提供聲音與握把震動。</summary>
    public sealed class DigXRBrushFeedback : MonoBehaviour
    {
        [SerializeField] private XRGrabbable item;
        [SerializeField] private DigXRFlow flow;
        [SerializeField] private DigXRAudio audioFeedback;
        Renderer[] renderers;
        MaterialPropertyBlock block;
        XRBaseInputInteractor toggleHolder;
        XRBaseInputInteractor.InputTriggerType previousGrabMode;
        public bool Held { get; private set; }

        void Awake() { block = new MaterialPropertyBlock(); renderers = GetComponentsInChildren<Renderer>(); }
        void OnEnable()
        {
            item.Grabbed += OnGrabbed; item.Released += OnReleased;
            item.ReturnedHome += OnReleased;
        }
        void OnDisable()
        {
            RestoreGrabMode();
            item.Grabbed -= OnGrabbed; item.Released -= OnReleased;
            item.ReturnedHome -= OnReleased;
            Paint(false);
        }
        void OnGrabbed(XRGrabbable grabbable)
        {
            // 只在本刷子被選取期間借用持握手的XRI模式；不修改共用Prefab。
            RestoreGrabMode();
            if (grabbable.LastHolder is XRBaseInputInteractor holder)
            {
                toggleHolder = holder;
                previousGrabMode = holder.selectActionTrigger;
                holder.selectActionTrigger = XRBaseInputInteractor.InputTriggerType.Toggle;
            }
            Paint(true);
            Haptics.Play(grabbable.LastHolder, HapticPreset.Tick);
            if (audioFeedback != null) audioFeedback.ToolClick(transform.position);
        }
        void OnReleased(XRGrabbable grabbable)
        {
            RestoreGrabMode();
            bool wasHeld = Held;
            Paint(false);
            if (wasHeld && flow.Rule.State == DigChallengeState.Playing && audioFeedback != null)
                audioFeedback.ToolClick(transform.position);
        }
        void Paint(bool held)
        {
            Held = held;
            renderers = GetComponentsInChildren<Renderer>();
            if (renderers == null || block == null) return;
            foreach (var renderer in renderers)
            {
                block.Clear();
                if (held)
                {
                    block.SetColor("_BaseColor", new Color(.45f, .85f, .65f));
                    block.SetColor("_Color", new Color(.45f, .85f, .65f));
                }
                renderer.SetPropertyBlock(block);
            }
        }
        internal void RefreshVisuals() => Paint(Held);

        void RestoreGrabMode()
        {
            if (toggleHolder != null && toggleHolder.selectActionTrigger == XRBaseInputInteractor.InputTriggerType.Toggle)
                toggleHolder.selectActionTrigger = previousGrabMode;
            toggleHolder = null;
        }
    }
}

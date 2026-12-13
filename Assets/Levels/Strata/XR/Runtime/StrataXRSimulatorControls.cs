using System.Collections;
using TrackingNIU.XR;
using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
#endif

namespace XunJiYiDa.Levels.Strata.XR
{
    /// <summary>僅Editor：進場定位、右鍵看四周及手把平移；Quest使用原生追蹤。</summary>
    [DefaultExecutionOrder(-29992)]
    public sealed class StrataXRSimulatorControls : MonoBehaviour
    {
        [SerializeField] private StrataXRController controller;
#if UNITY_EDITOR
        XRInteractionSimulator sim;
        Vector3 savedSpeeds;
        bool ownsSpeeds, looking, holding, originalPointMode, lookPointMode;
        TargetedDevices lookTarget, heldTarget, originalHeldTarget, startupTarget;
        XRGrabbable heldItem;
        XRInputValueReader<float> savedX, savedY, savedZ;
        XRInputValueReader<Vector2> savedRotation, startupRotation;
        bool startupPointMode;
        readonly XRInputValueReader<float> zero = new XRInputValueReader<float>("Strata看四周時不平移", XRInputValueReader.InputSourceMode.ManualValue);
        static MRCore retryCore;
        static Vector3 retryHead;
#endif
        public static void PrepareRetry()
        {
#if UNITY_EDITOR
            var core = MRCore.Instance;
            retryCore = core != null && core.IsSimulated && core.Head != null ? core : null;
            if (retryCore != null) retryHead = core.Head.position;
#endif
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ClearRetry()
        {
#if UNITY_EDITOR
            retryCore = null;
#endif
        }
        IEnumerator Start()
        {
#if UNITY_EDITOR
            for (int i = 0; i < 120 && (MRCore.Instance == null || !MRCore.Instance.IsSimulated || XRInteractionSimulator.instance == null); i++) yield return null;
            var core = MRCore.Instance;
            if (core == null || !core.IsSimulated || core.Head == null || core.Table == null) yield break;
            sim = XRInteractionSimulator.instance;
            if (sim == null) yield break;
            for (int i = 0; i < 8; i++) yield return null;
            if (core == null || core.Head == null || core.Table == null) yield break;
            if (retryCore == core && core.Head.parent != null)
            { core.Head.parent.position += retryHead - core.Head.position; retryCore = null; }
            float until = Time.realtimeSinceStartup + 3, stable = 0;
            var last = core.Head.position;
            while (stable < .25f && Time.realtimeSinceStartup < until)
            {
                yield return null;
                if (core == null || core.Head == null || core.Table == null) yield break;
                var p = core.Head.position;
                stable = Vector3.Distance(last, p) < .002f && p.y > core.Table.transform.position.y + .15f ? stable + Time.unscaledDeltaTime : 0;
                last = p;
            }
            if (controller.Rule == null || controller.Rule.Phase != StrataPhase.Ready || core.Table.IsRealTable) yield break;
            core.Table.Recenter(core.Head);
            savedRotation = sim.keyboardRotationDeltaInput;
            startupRotation = new XRInputValueReader<Vector2>("Strata進場平視介紹", XRInputValueReader.InputSourceMode.ManualValue);
            startupPointMode = sim.usePointAndClick;
#pragma warning disable CS0618
            startupTarget = sim.targetedDeviceInput;
            sim.targetedDeviceInput = TargetedDevices.HMD;
#pragma warning restore CS0618
            sim.usePointAndClick = false; sim.keyboardRotationDeltaInput = startupRotation;
            for (int i = 0; i < 120 && core != null && core.Head != null && core.Table != null && sim != null; i++)
            {
                if (sim.toggleMouseInput.ReadIsPerformed() || sim.toggleManipulateHeadInput.ReadWasPerformedThisFrame()) break;
                var dir = core.Table.transform.position - core.Head.position; dir.y = 0;
                if (dir.sqrMagnitude < .001f) break;
                var desired = Quaternion.LookRotation(dir, Vector3.up);
                if (core.Head.parent != null) desired = Quaternion.Inverse(core.Head.parent.rotation) * desired;
                float pitch = Mathf.DeltaAngle(core.Head.localEulerAngles.x, desired.eulerAngles.x);
                float yaw = Mathf.DeltaAngle(core.Head.localEulerAngles.y, desired.eulerAngles.y);
                if (Mathf.Abs(pitch) < .3f && Mathf.Abs(yaw) < .3f) break;
                startupRotation.manualValue = new Vector2(Mathf.Clamp(yaw * .1f, -3, 3) / Mathf.Max(.001f, sim.rotateXSensitivity),
                    Mathf.Clamp(pitch * .1f, -3, 3) / (Mathf.Max(.001f, sim.rotateYSensitivity) * (sim.rotateYInvert ? 1 : -1)));
                yield return null;
            }
            RestoreStartup();
#endif
            yield break;
        }
        public void FinishStartup()
        {
            StopAllCoroutines();
#if UNITY_EDITOR
            RestoreStartup();
#endif
        }
        void Update()
        {
#if UNITY_EDITOR
            if (MRCore.Instance == null || !MRCore.Instance.IsSimulated) return;
            if (sim == null) sim = XRInteractionSimulator.instance;
            if (sim == null) return;
            if (!ownsSpeeds) { savedSpeeds = new Vector3(sim.translateXSpeed, sim.translateYSpeed, sim.translateZSpeed); ownsSpeeds = true; }
            sim.translateXSpeed = sim.translateYSpeed = sim.translateZSpeed = .25f / Mathf.Max(.0001f, sim.bodyTranslateMultiplier);
            if (sim.toggleMouseInput.ReadIsPerformed())
            {
                if (looking) return;
                FinishStartup(); looking = true;
#pragma warning disable CS0618
                lookTarget = WithoutFps(sim.targetedDeviceInput);
                sim.targetedDeviceInput = TargetedDevices.HMD;
#pragma warning restore CS0618
                lookPointMode = sim.usePointAndClick; sim.usePointAndClick = false;
                savedX = sim.translateXInput; savedY = sim.translateYInput; savedZ = sim.translateZInput;
                sim.translateXInput = sim.translateYInput = sim.translateZInput = zero;
                return;
            }
            RestoreLook();
            XRGrabbable selected = null;
            foreach (var item in controller.Artifacts) if (item.IsHeld) { selected = item; break; }
            if (selected == null) foreach (var item in controller.Patterns) if (item.IsHeld) { selected = item; break; }
            if (selected == heldItem) return;
            RestoreHeld();
            if (selected == null) return;
            FinishStartup(); heldItem = selected; holding = true;
            originalPointMode = sim.usePointAndClick; sim.usePointAndClick = false;
#pragma warning disable CS0618
            originalHeldTarget = sim.targetedDeviceInput;
            var holder = selected.LastHolder as XRBaseInteractor;
            heldTarget = holder != null && holder.handedness == InteractorHandedness.Left ? TargetedDevices.LeftDevice : TargetedDevices.RightDevice;
            sim.targetedDeviceInput = heldTarget;
#pragma warning restore CS0618
#endif
        }
#if UNITY_EDITOR
        static TargetedDevices WithoutFps(TargetedDevices value)
        { var target = value & ~TargetedDevices.FPS; return target == 0 ? TargetedDevices.RightDevice : target; }
        void RestoreStartup()
        {
            if (sim == null || startupRotation == null) return;
            startupRotation.manualValue = Vector2.zero;
            if (ReferenceEquals(sim.keyboardRotationDeltaInput, startupRotation)) sim.keyboardRotationDeltaInput = savedRotation;
            sim.usePointAndClick = startupPointMode;
#pragma warning disable CS0618
            sim.targetedDeviceInput = WithoutFps(startupTarget);
#pragma warning restore CS0618
            startupRotation = null;
        }
        void RestoreLook()
        {
            if (!looking || sim == null) return;
            if (ReferenceEquals(sim.translateXInput, zero)) sim.translateXInput = savedX;
            if (ReferenceEquals(sim.translateYInput, zero)) sim.translateYInput = savedY;
            if (ReferenceEquals(sim.translateZInput, zero)) sim.translateZInput = savedZ;
            sim.usePointAndClick = lookPointMode;
#pragma warning disable CS0618
            sim.targetedDeviceInput = lookTarget;
#pragma warning restore CS0618
            looking = false;
        }
        void RestoreHeld()
        {
            if (holding && sim != null)
            {
                sim.usePointAndClick = originalPointMode;
#pragma warning disable CS0618
                if (sim.targetedDeviceInput == heldTarget) sim.targetedDeviceInput = WithoutFps(originalHeldTarget);
#pragma warning restore CS0618
            }
            heldItem = null; holding = false;
        }
#endif
        void OnDisable()
        {
            FinishStartup();
#if UNITY_EDITOR
            RestoreLook(); RestoreHeld();
            if (ownsSpeeds && sim != null)
            { sim.translateXSpeed = savedSpeeds.x; sim.translateYSpeed = savedSpeeds.y; sim.translateZSpeed = savedSpeeds.z; }
            ownsSpeeds = false;
#endif
        }
    }
}

using System.Collections;
using TrackingNIU.XR;
using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
#endif

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>Editor進場自動看向桌心；持刷時避免Point-and-click自動轉向改變刷毛落點。</summary>
    [DefaultExecutionOrder(-29992)] // 在XRI模擬器(-29991)取樣前套用Dig的輸入模式。
    public sealed class DigXRSimulatorBrushMode : MonoBehaviour
    {
        [SerializeField] private XRGrabbable item;
        [SerializeField, Min(.00001f)] private float mouseMetresPerPixel = DigContinuousLayout.MetresPerUIUnit;
#if UNITY_EDITOR
        XRInteractionSimulator simulator;
        XRInteractionSimulator speedSimulator;
        Vector3 previousSpeeds;
        XRInteractionSimulator brushSimulator;
        XRInputValueReader<float> previousBrushX, previousBrushZ;
        readonly XRInputValueReader<float> brushX = new XRInputValueReader<float>(
            "Dig滑鼠刷土X", XRInputValueReader.InputSourceMode.ManualValue);
        readonly XRInputValueReader<float> brushZ = new XRInputValueReader<float>(
            "Dig滑鼠刷土Z", XRInputValueReader.InputSourceMode.ManualValue);
        bool ownsMode, previousMode;
        TargetedDevices previousTarget, heldTarget;
        bool ownsTarget;
        XRInteractionSimulator viewSimulator;
        XRInputValueReader<Vector2> previousRotation, startupRotation;
        TargetedDevices viewTarget;
        bool viewPointAndClick;
        static MRCore retryCore;
        static Vector3 retryHeadPosition;
        XRInteractionSimulator lookSimulator;
        TargetedDevices lookTarget;
        bool lookPointAndClick;
        XRInputValueReader<float> previousLookX, previousLookY, previousLookZ;
        readonly XRInputValueReader<float> noLookTranslation = new XRInputValueReader<float>(
            "Dig看四周時固定頭部位置", XRInputValueReader.InputSourceMode.ManualValue);
#endif
        void Update()
        {
#if UNITY_EDITOR
            var core = MRCore.Instance;
            var sim = XRInteractionSimulator.instance;
            if (core == null || !core.IsSimulated || sim == null)
            { RestoreMouseLook(); RestoreBrushInput(); return; }
            if (speedSimulator != sim)
            {
                RestoreSpeeds();
                speedSimulator = sim;
                previousSpeeds = new Vector3(sim.translateXSpeed, sim.translateYSpeed, sim.translateZSpeed);
            }
            // 套件預設0.2×5=1m/s，已超過2D換算的快刷門檻；只換算Editor操作速度。
            // 滑鼠直接轉換位移，由BrushTool的真實Tip軌跡判定速度，不提供快刷模式按鈕。
            // Quest直接採真實手速，不啟用此Editor轉接。
            float speed = .25f / Mathf.Max(.0001f, sim.bodyTranslateMultiplier);
            sim.translateXSpeed = sim.translateYSpeed = sim.translateZSpeed = speed;
            if (sim.toggleMouseInput.ReadIsPerformed())
            {
                RestoreBrushInput();
                if (lookSimulator != null) return;
                FinishStartupView();
                lookSimulator = sim;
#pragma warning disable CS0618
                lookTarget = sim.targetedDeviceInput & (TargetedDevices.LeftDevice | TargetedDevices.RightDevice);
                if (lookTarget == 0) lookTarget = TargetedDevices.RightDevice;
                sim.targetedDeviceInput = TargetedDevices.HMD;
#pragma warning restore CS0618
                lookPointAndClick = sim.usePointAndClick;
                sim.usePointAndClick = false;
                previousLookX = sim.translateXInput;
                previousLookY = sim.translateYInput;
                previousLookZ = sim.translateZInput;
                // 右鍵只轉頭，不讓同時按住的WASD把視角移離桌面；放開即還原手把平移。
                sim.translateXInput = noLookTranslation;
                sim.translateYInput = noLookTranslation;
                sim.translateZInput = noLookTranslation;
            }
            else
            {
                RestoreMouseLook();
                if (item.IsHeld) UpdateBrushInput(sim);
                else RestoreBrushInput();
            }
#endif
        }

#if UNITY_EDITOR
        void UpdateBrushInput(XRInteractionSimulator sim)
        {
            if (brushSimulator != sim)
            {
                RestoreBrushInput();
                brushSimulator = sim;
                previousBrushX = sim.translateXInput;
                previousBrushZ = sim.translateZInput;
                sim.translateXInput = brushX;
                sim.translateZInput = brushZ;
            }
            // 沿用模擬器平移鏈發出追蹤事件，再由XRI移動刷子；不直接寫Transform或規則。
            // SDK會再乘速度與deltaTime，所以在此將滑鼠像素距離換成輸入幅度。
            // 原2D CanvasScaler：1920×1080、MatchWidthOrHeight=0.5。
            // SoilBrush先除Canvas.scaleFactor再計算速度；此處等比換算，避免QHD把速度放大。
            float canvasScale = Mathf.Sqrt(Mathf.Max(1, Screen.width) / 1920f * Mathf.Max(1, Screen.height) / 1080f);
            var delta = sim.mouseRotationDeltaInput.ReadValue() * (mouseMetresPerPixel / Mathf.Max(.01f, canvasScale));
            float distancePerFrame = .25f * Mathf.Max(.0001f, Time.deltaTime);
            brushX.manualValue = previousBrushX.ReadValue() + delta.x / distancePerFrame;
            brushZ.manualValue = previousBrushZ.ReadValue() + delta.y / distancePerFrame;
        }
#endif

        void RestoreBrushInput()
        {
#if UNITY_EDITOR
            if (brushSimulator == null) return;
            if (ReferenceEquals(brushSimulator.translateXInput, brushX)) brushSimulator.translateXInput = previousBrushX;
            if (ReferenceEquals(brushSimulator.translateZInput, brushZ)) brushSimulator.translateZInput = previousBrushZ;
            brushX.manualValue = brushZ.manualValue = 0;
            brushSimulator = null;
#endif
        }

        void RestoreMouseLook()
        {
#if UNITY_EDITOR
            if (lookSimulator == null) return;
            if (ReferenceEquals(lookSimulator.translateXInput, noLookTranslation)) lookSimulator.translateXInput = previousLookX;
            if (ReferenceEquals(lookSimulator.translateYInput, noLookTranslation)) lookSimulator.translateYInput = previousLookY;
            if (ReferenceEquals(lookSimulator.translateZInput, noLookTranslation)) lookSimulator.translateZInput = previousLookZ;
            lookSimulator.usePointAndClick = lookPointAndClick;
#pragma warning disable CS0618
            lookSimulator.targetedDeviceInput = lookTarget;
#pragma warning restore CS0618
            lookSimulator = null;
#endif
        }
        public static void PrepareRetry()
        {
#if UNITY_EDITOR
            var core = MRCore.Instance;
            retryCore = core != null && core.IsSimulated && core.Head != null ? core : null;
            if (retryCore != null) retryHeadPosition = core.Head.position;
#endif
        }

        /// <summary>開始時結束進場引導，保留桌面、視角與使用者選取的頭部／手把模式。</summary>
        public void FinishStartupView()
        {
#if UNITY_EDITOR
            StopAllCoroutines();
            RestoreStartupView();
            var core = MRCore.Instance;
            var sim = XRInteractionSimulator.instance;
            if (core == null || !core.IsSimulated || sim == null) return;
#pragma warning disable CS0618
            // 使用者已按H切到頭部時必須保留，不能因按「開始」又強制切回手把。
            sim.targetedDeviceInput = WithoutFps(sim.targetedDeviceInput);
#pragma warning restore CS0618
#endif
        }

#if UNITY_EDITOR
        static TargetedDevices WithoutFps(TargetedDevices target)
        {
            var independent = target & ~TargetedDevices.FPS;
            return independent == 0 ? TargetedDevices.RightDevice : independent;
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRetryView()
        {
#if UNITY_EDITOR
            retryCore = null;
#endif
        }
        IEnumerator Start()
        {
#if UNITY_EDITOR
            // 等共用核心、桌面與模擬追蹤完成初始化；不介入頭盔追蹤。
            for (int frame = 0; frame < 120 && XRInteractionSimulator.instance == null; frame++)
                yield return null;
            var core = MRCore.Instance;
            var sim = XRInteractionSimulator.instance;
            if (core == null || !core.IsSimulated || sim == null || core.Head == null || core.Table == null)
                yield break;
            for (int frame = 0; frame < 8; frame++) yield return null;
            if (core == null || core.Head == null || core.Table == null || sim == null) yield break;
            if (retryCore == core)
            {
                // 套件sceneLoaded會重設模擬Camera Offset；只補回Dig本次重試前的追蹤空間位置。
                // 同一追蹤空間下的雙手一起補償，不寫入共用Prefab或實機追蹤。
                if (core.Head.parent != null) core.Head.parent.position += retryHeadPosition - core.Head.position;
                retryCore = null;
            }
            // AR模擬追蹤可能晚於模擬器物件出現；等頭部位置穩定後才決定桌面與視線。
            // 只初始化一次，不在Update持續鎖定頭部。
            float deadline = Time.realtimeSinceStartup + 3;
            float stableFor = 0;
            var lastHeadPosition = core.Head.position;
            while (stableFor < .25f && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                if (core == null || core.Head == null || core.Table == null || sim == null) yield break;
                var position = core.Head.position;
                bool settled = Vector3.Distance(position, lastHeadPosition) < .002f &&
                    position.y > core.Table.transform.position.y + .15f;
                stableFor = settled ? stableFor + Time.unscaledDeltaTime : 0;
                lastHeadPosition = position;
            }
            if (item.IsHeld || core.Table.IsRealTable) yield break;
            core.Table.Recenter(core.Head);
            viewSimulator = sim;
            previousRotation = sim.keyboardRotationDeltaInput;
            startupRotation = new XRInputValueReader<Vector2>("Dig進場視角", XRInputValueReader.InputSourceMode.ManualValue);
            viewPointAndClick = sim.usePointAndClick;
#pragma warning disable CS0618
            viewTarget = sim.targetedDeviceInput;
            sim.targetedDeviceInput = TargetedDevices.HMD;
#pragma warning restore CS0618
            sim.usePointAndClick = false;
            sim.keyboardRotationDeltaInput = startupRotation;
            // 經套件公開輸入旋轉模擬頭部，不旋轉XR Origin，保留手把的平移座標。
            for (int frame = 0; frame < 120 && !item.IsHeld && core != null && core.Head != null && core.Table != null && sim != null; frame++)
            {
                // 玩家已開始看四周時交還控制權，不覆寫其H切換或滑鼠轉向。
                if (sim.toggleManipulateHeadInput.ReadWasPerformedThisFrame() || sim.toggleMouseInput.ReadIsPerformed())
                {
                    viewTarget = sim.currentState.targetedDeviceInput;
                    break;
                }
                var direction = core.Table.transform.position - core.Head.position;
                // 先平視眼前介紹，開始後由玩家自行往下看探坑，不再強制低頭。
                direction.y = 0;
                if (direction.sqrMagnitude < .001f) break;
                var desired = Quaternion.LookRotation(direction, Vector3.up);
                var local = core.Head.parent != null ? Quaternion.Inverse(core.Head.parent.rotation) * desired : desired;
                var current = core.Head.localEulerAngles;
                float pitch = Mathf.DeltaAngle(current.x, local.eulerAngles.x);
                float yaw = Mathf.DeltaAngle(current.y, local.eulerAngles.y);
                if (Mathf.Abs(pitch) < .3f && Mathf.Abs(yaw) < .3f) break;
                startupRotation.manualValue = new Vector2(
                    Mathf.Clamp(yaw * .1f, -3, 3) / Mathf.Max(.001f, sim.rotateXSensitivity),
                    Mathf.Clamp(pitch * .1f, -3, 3) / (Mathf.Max(.001f, sim.rotateYSensitivity) * (sim.rotateYInvert ? 1 : -1)));
                yield return null;
            }
            RestoreStartupView();
#endif
            yield break;
        }

        void RestoreStartupView()
        {
#if UNITY_EDITOR
            if (viewSimulator == null) return;
            startupRotation.manualValue = Vector2.zero;
            if (ReferenceEquals(viewSimulator.keyboardRotationDeltaInput, startupRotation))
                viewSimulator.keyboardRotationDeltaInput = previousRotation;
            viewSimulator.usePointAndClick = viewPointAndClick;
#pragma warning disable CS0618
            // 進場置中後保留視角；預設FPS會讓拿刷子前的WASD連頭部一起移動。
            viewSimulator.targetedDeviceInput = WithoutFps(viewTarget);
#pragma warning restore CS0618
            viewSimulator = null;
#endif
        }
        void OnEnable()
        {
            item.Grabbed += Grabbed;
            item.Released += Released;
        }
        void OnDisable()
        {
            StopAllCoroutines();
            RestoreMouseLook();
            RestoreBrushInput();
            RestoreStartupView();
            RestoreSpeeds();
            item.Grabbed -= Grabbed;
            item.Released -= Released;
            Restore();
        }

        void RestoreSpeeds()
        {
#if UNITY_EDITOR
            if (speedSimulator == null) return;
            speedSimulator.translateXSpeed = previousSpeeds.x;
            speedSimulator.translateYSpeed = previousSpeeds.y;
            speedSimulator.translateZSpeed = previousSpeeds.z;
            speedSimulator = null;
#endif
        }
        void Grabbed(XRGrabbable _)
        {
#if UNITY_EDITOR
            RestoreMouseLook();
            RestoreStartupView();
            if (ownsMode) return;
            simulator = XRInteractionSimulator.instance;
            if (simulator == null) return;
            previousMode = simulator.usePointAndClick;
            simulator.usePointAndClick = false;
            ownsMode = true;
            // 預設FPS＋右手會連HMD一起平移，不能當作手持刷子的輸入。
            // 只借用套件公開接口選取實際持握的手，不改相機、追蹤姿態或遊戲高度門檻。
            if (_.LastHolder is XRBaseInteractor interactor && interactor.handedness != InteractorHandedness.None)
            {
                heldTarget = interactor.handedness == InteractorHandedness.Left ? TargetedDevices.LeftDevice : TargetedDevices.RightDevice;
#pragma warning disable CS0618 // 此版currentState的setter為internal，使用套件保留的公開請求接口。
                previousTarget = simulator.targetedDeviceInput;
                simulator.targetedDeviceInput = heldTarget;
#pragma warning restore CS0618
                ownsTarget = true;
            }
#endif
        }
        void Released(XRGrabbable _)
        {
            RestoreMouseLook();
            RestoreBrushInput();
            Restore();
        }
        void Restore()
        {
#if UNITY_EDITOR
            // 使用者若已自行切回模式，不覆蓋其操作；此處不儲存Prefab或專案設定。
            if (ownsMode && simulator != null && !simulator.usePointAndClick) simulator.usePointAndClick = previousMode;
            if (ownsTarget && simulator != null)
            {
#pragma warning disable CS0618
                // 若使用者已自行切到頭部或另一隻手，不覆蓋其選擇。
                if (simulator.targetedDeviceInput == heldTarget) simulator.targetedDeviceInput = previousTarget;
#pragma warning restore CS0618
            }
            ownsTarget = false;
            ownsMode = false;
            simulator = null;
#endif
        }
    }
}

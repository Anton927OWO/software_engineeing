using System;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>與畫面無關的關卡流程；正式共用面板可訂閱此元件，取代灰盒 UI。</summary>
    [DefaultExecutionOrder(150)]
    public sealed class DigXRFlow : MonoBehaviour
    {
        [SerializeField] private DigXRController controller;
        [SerializeField] private XRGrabbable brush;
        [SerializeField] private DigXRKnowledgeCatalog knowledge;
        [SerializeField, Tooltip("正式暫停面板接管選單鍵時關閉，避免切換兩次。")]
        private bool listenForMenu = true;

        bool initialized, wired, transitioning;
        bool ownsPauseScale;
        float previousTimeScale;
        TableAnchor table;
        LevelContext context;

        public DigXRController Controller => controller;
        public DigChallengeRule Rule => controller != null ? controller.Rule : null;
        public DigXRKnowledgeCatalog Knowledge => knowledge;
        public DigXRResult Result { get; private set; }
        public bool HasExited { get; private set; }
        public bool IsBrushHeld => brush != null && brush.IsHeld;
        public bool IsBrushTargeted => brush != null && brush.Interactable != null && brush.Interactable.isHovered;
        public bool CanRetry => OwnsSession && !transitioning && (Rule.State == DigChallengeState.Paused || Rule.HasEnded);
        public bool CanContinue => OwnsSession && !transitioning && Result != null && LevelSession.HasReported;
        bool OwnsSession => initialized && !HasExited && context != null && ReferenceEquals(LevelSession.Current, context);

        public event Action Updated;
        public event Action<int, DigBrushFeedback> Feedback;
        public event Action ActionInvoked;
        public void NotifyPanelAction() => ActionInvoked?.Invoke();

        void Start() => Initialize(controller, brush, knowledge);

        public void Initialize(DigXRController challenge, XRGrabbable tool, DigXRKnowledgeCatalog cards)
        {
            if (initialized) return;
            if (challenge == null || challenge.Rule == null || tool == null || cards == null || cards.Count != 3)
                throw new InvalidOperationException("Dig 流程需要已初始化的規則、刷子與三件文物知識。");
            controller = challenge; brush = tool; knowledge = cards;
            context = LevelSession.Current;
            if (context != null && context.LevelId != LevelId.Dig)
                throw new InvalidOperationException("目前 Session 不是 Dig。");
            initialized = true;
            Wire();
            OnUpdated();
        }

        void OnEnable()
        {
            if (initialized) { Wire(); OnUpdated(); }
        }

        void Wire()
        {
            if (wired) return;
            wired = true;
            controller.Updated += OnUpdated;
            controller.Feedback += OnFeedback;
            brush.Released += OnBrushReleased;
            if (listenForMenu) MRCore.MenuPressed += TogglePause;
            table = TableAnchor.Current;
            if (table != null) table.Moved += OnTableMoved;
        }

        void OnDisable()
        {
            RestoreTimeScale();
            if (!wired) return;
            wired = false;
            controller.Updated -= OnUpdated;
            controller.Feedback -= OnFeedback;
            brush.Released -= OnBrushReleased;
            MRCore.MenuPressed -= TogglePause;
            if (table != null) table.Moved -= OnTableMoved;
            if (!HasExited) controller.SetPaused(true);
            SetBrushEnabled(false);
        }

        void OnTableMoved()
        {
            if (Rule.State == DigChallengeState.Playing) SetPaused(true);
        }

        void OnBrushReleased(XRGrabbable _) => controller.ClearBrushContact();

        void OnApplicationPause(bool paused)
        {
            if (paused && initialized) SetPaused(true);
        }

        void OnApplicationFocus(bool focused)
        {
            // 沿用2D：失去應用程式焦點時暫停，不在背景繼續倒數或累積損傷。
            if (!focused && initialized) SetPaused(true);
        }

        public bool BeginPlay()
        {
            if (!initialized || HasExited || transitioning || (context != null && !OwnsSession) || Rule.State != DigChallengeState.Ready) return false;
            XRLevelRoot.ShowCurrentContent();
            brush.GetComponent<DigXRSimulatorBrushMode>()?.FinishStartupView();
            ActionInvoked?.Invoke();
            controller.BeginChallenge();
            return true;
        }

        public void TogglePause()
        {
            if (!initialized) return;
            if (Rule.State == DigChallengeState.Playing) SetPaused(true);
            else if (Rule.State == DigChallengeState.Paused) SetPaused(false);
        }

        public bool SetPaused(bool paused)
        {
            if (!initialized || HasExited || transitioning) return false;
            if (paused ? Rule.State != DigChallengeState.Playing : Rule.State != DigChallengeState.Paused) return false;
            ActionInvoked?.Invoke();
            if (Application.isPlaying)
            {
                if (paused)
                {
                    previousTimeScale = Time.timeScale;
                    ownsPauseScale = true;
                    Time.timeScale = 0;
                }
                else RestoreTimeScale();
            }
            controller.SetPaused(paused);
            return true;
        }

        public bool Retry()
        {
            if (!CanRetry) return false;
            transitioning = true;
            RestoreTimeScale();
            ActionInvoked?.Invoke();
            SetBrushEnabled(false);
            DigXRSimulatorBrushMode.PrepareRetry();
            LevelSession.Retry();
            return true;
        }

        public bool Continue()
        {
            if (!CanContinue) return false;
            HasExited = true;
            RestoreTimeScale();
            ActionInvoked?.Invoke();
            SetBrushEnabled(false);
            Updated?.Invoke();
            // Exit 可能立即載入下一場景，此行之後不再操作任何場景物件。
            LevelSession.Exit();
            return true;
        }

        public bool AbandonAndContinue()
        {
            if (!OwnsSession || transitioning || Rule.State != DigChallengeState.Paused) return false;
            controller.AbandonChallenge();
            return Continue();
        }

        void OnFeedback(int zone, DigBrushFeedback feedback) => Feedback?.Invoke(zone, feedback);

        void OnUpdated()
        {
            if (Rule.HasEnded && Result == null)
                Result = new DigXRResult(Rule, OwnsSession && LevelSession.HasReported ? LevelSession.Score : ScoreBreakdown.NotScored, context);
            SetBrushEnabled(!HasExited && Rule.State == DigChallengeState.Playing);
            Updated?.Invoke();
        }

        void SetBrushEnabled(bool enabled)
        {
            if (brush != null && brush.Interactable != null) brush.SetGrabEnabled(enabled);
        }

        void RestoreTimeScale()
        {
            if (!ownsPauseScale) return;
            Time.timeScale = previousTimeScale;
            ownsPauseScale = false;
        }
    }
}

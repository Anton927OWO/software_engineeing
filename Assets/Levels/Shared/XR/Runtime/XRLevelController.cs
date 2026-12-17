using TrackingNIU;
using TrackingNIU.XR;
using UnityEngine;
using TeamResult = TrackingNIU.LevelResult;
using TeamSession = TrackingNIU.LevelSession;

namespace XunJiYiDa.Levels.Shared.XR
{
    /// <summary>管理介紹、計時、暫停和回報時機。各關只處理玩法。</summary>
    public abstract class XRLevelController : MonoBehaviour
    {
        private static readonly Vector3 RewardPanelPosition = new Vector3(0f, 0.20f, 0.28f);
        private static readonly Vector3 RewardPosition = new Vector3(0f, 0.145f, 0f);

        [SerializeField] private XRLevelUI ui;
        [SerializeField, Tooltip("過關後展示的文物；沒有獎勵的關卡留空")] private ArtifactExhibit exhibit;

        private LevelContext context;
        private bool transitioning;
        private bool controlsDirty;
        private ScoreBreakdown score;
        protected LevelSession Attempt { get; private set; }
        protected LevelContext Context => context;
        protected bool IsPlaying => !transitioning && Attempt != null && Attempt.CanInteract;
        protected abstract LevelId Id { get; }
        protected abstract string Instructions { get; }
        protected abstract string Progress { get; }
        protected abstract string Message { get; }
        protected abstract string Knowledge { get; }
        protected virtual int MatchedPairs => 0;
        /// <summary>看解說或播動畫時傳回 false，不扣玩家的作答時間。</summary>
        protected virtual bool IsClockRunning => true;
        /// <summary>有文字時，HUD 會多一個按鈕讓玩家決定何時往下走。</summary>
        protected virtual string NextLabel => null;
        /// <summary>關卡目標已達成、只剩看說明時傳回 true。這時不再顯示暫停。</summary>
        protected virtual bool IsFinished => false;
        /// <summary>過關後展示文物時的說明，最多兩行。</summary>
        protected virtual string RewardText => "";

        protected void Start()
        {
            context = TeamSession.Current;
            if (context == null || context.LevelId != Id || ui == null)
            {
                Debug.LogError($"[MR 關卡] {Id} 缺少對應的 LevelSession 或共用面板。", this);
                return;
            }

            Attempt = new LevelSession(Id.ToString(), context.HasTimeLimit ? context.TimeLimit : float.MaxValue);
            Prepare();
            SetPlayControls(false);
            Attempt.StateChanged += OnStateChanged;
            Attempt.Completed += Report;
            MRCore.MenuPressed += TogglePause;
            ui.ShowIntro(context, () =>
            {
                XRLevelRoot.ShowCurrentContent();
                Attempt.Begin();
            }, Instructions);
        }

        protected void OnDestroy()
        {
            MRCore.MenuPressed -= TogglePause;
            if (Attempt == null)
                return;
            Attempt.StateChanged -= OnStateChanged;
            Attempt.Completed -= Report;
        }

        protected void Update()
        {
            if (!IsPlaying)
                return;

            var seconds = Time.unscaledDeltaTime;
            if (IsClockRunning)
                Attempt.Tick(seconds);
            if (IsPlaying)
                Advance(seconds);
            if (IsPlaying)
                RefreshHud();
        }

        protected void LateUpdate()
        {
            if (!controlsDirty)
                return;
            controlsDirty = false;
            SetPlayControls(IsPlaying);
        }

        protected void RecordMistake() => Attempt.RecordMistake();
        protected void CompleteLevel() => Attempt.Succeed();

        protected abstract void Prepare();
        protected abstract void SetPlayControls(bool enabled);
        protected virtual void Advance(float seconds) { }
        protected virtual void OnNext() { }

        /// <summary>展示本關的文物，看完再看分數。</summary>
        private void ShowReward()
        {
            ui.ShowPage(LevelCatalog.GetArtifactName(context.Artifact), RewardText, RewardPanelPosition, ("看分數", ShowScore));
            var viewer = MRCore.Instance != null && MRCore.Instance.Head != null
                ? MRCore.Instance.Head.position : transform.TransformPoint(new Vector3(0f, 0.4f, -0.5f));
            exhibit.Show(0, transform.TransformPoint(RewardPosition), viewer);
        }

        /// <summary>文物看完後的得分頁，可以回去再看一次文物。</summary>
        private void ShowScore()
        {
            exhibit.Hide();
            ui.ShowPage("通關", score.IsScored ? $"本關得分 {score.Total} 分" : "", null, ("繼續", Continue), ("再看文物", ShowReward));
        }

        private void TogglePause()
        {
            if (transitioning || Attempt == null)
                return;
            if (Attempt.State == LevelState.Running && !IsFinished)
                Attempt.SetPaused(PauseReason.Manual, true);
            else if (Attempt.State == LevelState.Paused && Attempt.PauseReasons.HasFlag(PauseReason.Manual))
                Resume();
        }

        private void Resume() => Attempt.SetPaused(PauseReason.Manual, false);

        private void OnStateChanged(LevelState state)
        {
            controlsDirty = true;
            MusicPlayer.SetPaused(state == LevelState.Paused);
            if (state == LevelState.Running)
                RefreshHud();
            else if (state == LevelState.Paused)
                ui.ShowPause(Resume, Retry, LeaveAttempt);
        }

        private void RefreshHud()
            => ui.ShowHud(context, Attempt.RemainingTime, Attempt.MistakeCount, Progress, Message,
                IsFinished ? null : TogglePause, NextLabel, OnNext);

        private TeamResult Payload(bool cleared)
            => new TeamResult
            {
                Cleared = cleared,
                RemainingTime = context.HasTimeLimit ? Attempt.RemainingTime : 0f,
                Mistakes = Attempt.MistakeCount,
                MatchedPairs = MatchedPairs
            };

        private void Report(LevelResult result)
        {
            var payload = Payload(result.Success);
            score = TeamSession.Report(payload);
            if (!payload.Cleared)
                MusicPlayer.Stop();
            if (payload.Cleared && exhibit != null)
            {
                exhibit.HideLevel();
                ShowReward();
                return;
            }
            ui.ShowResult(payload, score, Continue, Retry, Knowledge);
        }

        protected void Continue()
        {
            if (transitioning)
                return;
            transitioning = true;
            ui.Hide();
            TeamSession.Exit();
        }

        private void LeaveAttempt()
        {
            if (transitioning)
                return;
            if (!TeamSession.HasReported)
                TeamSession.Report(Payload(false));
            Continue();
        }

        private void Retry()
        {
            if (transitioning)
                return;
            transitioning = true;
            SetPlayControls(false);
            ui.Hide();
            TeamSession.Retry();
        }
    }
}

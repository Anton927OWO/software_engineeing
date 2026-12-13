using System;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>收集刷子接觸，每物理步驟統一推進一次規則；以事件提供後續視覺與面板串接。</summary>
    [DefaultExecutionOrder(100)]
    public sealed class DigXRController : MonoBehaviour
    {
        [SerializeField] private DigXRBrushSurface[] surfaces = Array.Empty<DigXRBrushSurface>();
        [SerializeField, Min(0.001f)] private float removalPerSecond = 8;
        [SerializeField, Min(0.001f)] private float fastSpeed = 950f * .9f / 1300;
        [SerializeField, Min(0.001f)] private float warningAfter = 0.08f;
        [SerializeField, Min(0.001f)] private float damageAfter = 0.2f;
        [SerializeField, Min(0.001f)] private float dangerDecay = 0.5f;
        [SerializeField, Min(0)] private float firstSeenProtection = 0.3f;
        [SerializeField, Min(0)] private float damageCooldown = 1;
        [SerializeField, Min(0.001f)] private float deepThreshold = 0.03f;
        [SerializeField, Min(0.001f)] private float maxStrokeDistance = 0.15f;

        readonly DigBrushSample[] samples = new DigBrushSample[3];
        readonly BrushTool[] tools = new BrushTool[3];
        LevelContext sessionContext;

        public DigChallengeRule Rule { get; private set; }
        /// <summary>土量、進度或狀態更新；訂閱者從 Rule 讀取目前資料。</summary>
        public event Action Updated;
        /// <summary>區域索引與首次發現／完成／警告／深壓／損傷回饋。</summary>
        public event Action<int, DigBrushFeedback> Feedback;
        public event Action<DigChallengeState> Finished;

        void Awake()
        {
            if (surfaces.Length == 3 || surfaces.Length == 1) Initialize(surfaces);
        }

        public void Initialize(DigXRBrushSurface[] zones, DigBrushSettings settings = null)
        {
            if (Rule != null) throw new InvalidOperationException("關卡已初始化，請使用 ResetChallenge。");
            if (zones == null || (zones.Length != 3 && zones.Length != 1)) throw new ArgumentException("必須指定完整土盤。", nameof(zones));
            var grids = zones.Length == 1 ? zones[0].CreateArtifactGrids() : new DigSoilGrid[3];
            for (int i = 0; i < zones.Length; i++)
            {
                if (zones[i] == null) throw new ArgumentException("土區引用不可為空。", nameof(zones));
                for (int j = 0; j < i; j++)
                    if (zones[i] == zones[j]) throw new ArgumentException("三區不可重複。", nameof(zones));
                zones[i].ValidateOwner(this);
                if (zones.Length == 3) grids[i] = zones[i].CreateGrid();
            }
            settings = settings ?? new DigBrushSettings(removalPerSecond, fastSpeed, warningAfter,
                damageAfter, dangerDecay, firstSeenProtection, damageCooldown, deepThreshold, maxStrokeDistance);
            var context = LevelSession.Current;
            if (context != null && context.LevelId != LevelId.Dig)
                throw new InvalidOperationException("目前的 LevelSession 不是考古小隊。");
            sessionContext = context;
            Rule = new DigChallengeRule(grids, context != null ? context.TimeLimit : LevelCatalog.Get(LevelId.Dig).TimeLimit, settings);
            surfaces = (DigXRBrushSurface[])zones.Clone();
            for (int i = 0; i < surfaces.Length; i++) surfaces[i].Bind(this, i);
        }

        public void BeginChallenge()
        {
            if (Rule == null) Initialize(surfaces);
            Rule.Begin();
            Updated?.Invoke();
        }

        public void SetPaused(bool paused)
        {
            Rule?.SetPaused(paused);
            ClearPendingContact();
            Updated?.Invoke();
        }

        public void ClearBrushContact()
        {
            Rule?.ClearContact();
            ClearPendingContact();
        }

        /// <summary>供尚未回報結果的灰盒重設；正式重試使用 LevelSession.Retry，重新載入場景。</summary>
        public void ResetChallenge()
        {
            if (LevelSession.IsActive && LevelSession.HasReported)
                throw new InvalidOperationException("已回報的關卡請透過 LevelSession.Retry 重試。");
            Rule?.Reset();
            ClearPendingContact();
            Updated?.Invoke();
        }

        internal void RecordContact(int zone, DigBrushSample sample, BrushTool tool)
        {
            if (!isActiveAndEnabled || Rule == null || Rule.State != DigChallengeState.Playing || samples[zone].HasContact) return;
            samples[zone] = sample; tools[zone] = tool;
            if (Rule.IsContinuousField) for (int i = 0; i < 3; i++) { samples[i] = sample; tools[i] = tool; }
        }

        void FixedUpdate() => AdvancePhysics(Time.fixedDeltaTime);

        public bool AbandonChallenge()
        {
            if (Rule == null || !Rule.Abandon()) return false;
            ClearPendingContact();
            PublishUpdate();
            return true;
        }

        internal void AdvancePhysics(double deltaTime)
        {
            if (Rule == null || Rule.State != DigChallengeState.Playing)
            {
                ClearPendingContact();
                return;
            }
            Rule.Step(deltaTime, samples);
            PublishUpdate();
        }

        void PublishUpdate()
        {
            // 先回報並凍結結局，再通知外部；避免 UI 回呼重入時重複結算。
            bool ended = Rule.HasEnded;
            var outcome = Rule.State;
            if (ended && sessionContext != null && ReferenceEquals(LevelSession.Current, sessionContext) && !LevelSession.HasReported)
                LevelSession.Report(new LevelResult
                {
                    Cleared = outcome == DigChallengeState.Succeeded,
                    RemainingTime = (float)Rule.RemainingTime,
                    Mistakes = Rule.DamageCount
                });
            for (int i = 0; i < 3; i++)
            {
                var result = Rule.GetFeedback(i);
                if (result == DigBrushFeedback.None) continue;
                if (tools[i] != null)
                {
                    if ((result & DigBrushFeedback.Damage) != 0) tools[i].Pulse(HapticPreset.Wrong);
                    else if ((result & DigBrushFeedback.Completed) != 0) tools[i].Pulse(HapticPreset.Correct);
                    else if ((result & (DigBrushFeedback.Warning | DigBrushFeedback.Deep)) != 0) tools[i].Pulse(HapticPreset.Warning);
                }
                Feedback?.Invoke(i, result);
            }
            ClearPendingContact();
            Updated?.Invoke();
            if (ended) Finished?.Invoke(outcome);
        }

        internal void OnDisable()
        {
            Rule?.SetPaused(true);
            ClearPendingContact();
        }

        void ClearPendingContact()
        {
            Array.Clear(samples, 0, 3); Array.Clear(tools, 0, 3);
        }
    }
}

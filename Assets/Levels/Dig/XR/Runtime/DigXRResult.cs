using TrackingNIU;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>結束時凍結的顯示資料。得分直接取自共用 Session，不在關卡重算。</summary>
    public sealed class DigXRResult
    {
        public DigChallengeState State { get; }
        public bool Cleared => State == DigChallengeState.Succeeded;
        public int FoundCount { get; }
        public int DamageCount { get; }
        public double RemainingTime { get; }
        public ScoreBreakdown Score { get; }
        public ArtifactId Reward { get; }
        public bool IsTestRun { get; }

        internal DigXRResult(DigChallengeRule rule, ScoreBreakdown score, LevelContext context)
        {
            State = rule.State; FoundCount = rule.FoundCount; DamageCount = rule.DamageCount;
            RemainingTime = rule.RemainingTime; Score = score;
            Reward = context != null ? context.Artifact : ArtifactId.None;
            IsTestRun = context == null || context.IsTestRun;
        }
    }
}

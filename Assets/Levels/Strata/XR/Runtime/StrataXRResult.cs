using TrackingNIU;
namespace XunJiYiDa.Levels.Strata.XR
{
    public sealed class StrataXRResult
    {
        public StrataPhase Phase { get; }
        public bool Cleared => Phase == StrataPhase.Succeeded;
        public double RemainingTime { get; }
        public int Layers { get; }
        public int Patterns { get; }
        public int Mistakes { get; }
        public ScoreBreakdown Score { get; }
        public ArtifactId Reward { get; }
        public bool IsTestRun { get; }
        internal StrataXRResult(StrataChallengeRule rule, ScoreBreakdown score, LevelContext context)
        {
            Phase = rule.Phase; RemainingTime = rule.RemainingTime; Layers = rule.LayerCount;
            Patterns = rule.PatternCount; Mistakes = rule.Mistakes; Score = score;
            Reward = context != null ? context.Artifact : ArtifactId.None; IsTestRun = context == null || context.IsTestRun;
        }
    }
}

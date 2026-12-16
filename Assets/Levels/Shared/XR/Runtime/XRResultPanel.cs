using TrackingNIU;

namespace XunJiYiDa.Levels.Shared.XR
{
    internal static class XRResultPanel
    {
        internal static string Body(TrackingNIU.LevelResult result, ScoreBreakdown score, string knowledge)
        {
            var pairs = result.LevelId == LevelId.Finale && !result.Cleared ? $"配對 {result.MatchedPairs} 組　｜　" : "";
            // 只給玩家看總分，計分公式留在 Console 紀錄。
            var report = pairs + (score.IsScored ? $"本關得分 {score.Total} 分" : $"失誤 {result.Mistakes} 次");
            return string.IsNullOrWhiteSpace(knowledge) ? report : $"{report}\n{knowledge}";
        }
    }
}

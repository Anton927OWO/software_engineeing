using TrackingNIU;

namespace XunJiYiDa.Levels.Shared.XR
{
    internal static class XRResultPanel
    {
        internal static string Body(TrackingNIU.LevelResult result, ScoreBreakdown score, string knowledge)
        {
            var pairs = result.LevelId == LevelId.Finale ? $"配對 {result.MatchedPairs} 組　｜　" : "";
            var report = $"{pairs}失誤 {result.Mistakes} 次";
            if (score.IsScored)
                report += $"\n{score}";
            return string.IsNullOrWhiteSpace(knowledge) ? report : $"{report}\n{knowledge}";
        }
    }
}

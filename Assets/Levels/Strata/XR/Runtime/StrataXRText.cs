using System;
using System.Collections.Generic;
using System.Text;
using TrackingNIU;
namespace XunJiYiDa.Levels.Strata.XR
{
    public static class StrataXRText
    {
        public static string Score(ScoreBreakdown s) => $"通關基礎　{s.ClearBonus}\n時間獎勵　{s.TimeBonus}\n失誤扣分　−{s.MistakePenalty}\n本關得分　{s.Total}";
        public static string[] Pages(string text)
        {
            var lines = new List<string>();
            foreach (string line in (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                var part = new StringBuilder(); int columns = 0;
                foreach (char c in line)
                {
                    int width = c <= 255 ? 1 : 2;
                    if (columns + width > 40) { lines.Add(part.ToString()); part.Clear(); columns = 0; }
                    part.Append(c); columns += width;
                }
                lines.Add(part.ToString());
            }
            var pages = new string[Math.Max(1, (lines.Count + 3) / 4)];
            for (int i = 0; i < pages.Length; i++) pages[i] = string.Join("\n", lines.GetRange(i * 4, Math.Min(4, lines.Count - i * 4)));
            return pages;
        }
    }
}

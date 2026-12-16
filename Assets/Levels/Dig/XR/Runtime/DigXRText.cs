using System;
using System.Collections.Generic;
using System.Text;
using TrackingNIU;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>灰盒面板共用的文字與四行分頁，不參與計分。</summary>
    public static class DigXRText
    {
        public static string ScoreDetails(ScoreBreakdown score) => score.IsScored
            ? $"通關基礎　{score.ClearBonus}\n時間獎勵　{score.TimeBonus}\n失誤扣分　−{score.MistakePenalty}\n本關得分　{score.Total}"
            : "本次尚無共用系統得分。";

        public static string[] Pages(string text)
        {
            var original = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            var lines = new List<string>();
            foreach (var line in original)
            {
                var current = new StringBuilder();
                int columns = 0;
                foreach (char character in line)
                {
                    int width = character <= 255 ? 1 : 2;
                    if (columns + width > 40)
                    {
                        lines.Add(current.ToString()); current.Clear(); columns = 0;
                    }
                    current.Append(character); columns += width;
                }
                lines.Add(current.ToString());
            }
            var pages = new string[Math.Max(1, (lines.Count + 3) / 4)];
            for (int page = 0; page < pages.Length; page++)
                pages[page] = string.Join("\n", lines.GetRange(page * 4, Math.Min(4, lines.Count - page * 4)));
            return pages;
        }
    }
}

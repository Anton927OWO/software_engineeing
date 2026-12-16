namespace XunJiYiDa.Levels.Shared.XR
{
    /// <summary>各關面板共用的文字樣式：答對綠色、答錯紅色，說明在逗號換行。</summary>
    public static class XRText
    {
        public static string Correct(string text) => $"<b><color=#2F7A46>{text}</color></b>";
        public static string Wrong(string text) => $"<b><color=#B5452C>{text}</color></b>";

        /// <summary>在第一個逗號換行，避免面板自動斷行留下單獨一個字。</summary>
        public static string BreakAtComma(string text)
        {
            var comma = text.IndexOf('，');
            return comma < 0 || comma == text.Length - 1 ? text : text.Insert(comma + 1, "\n");
        }
    }
}

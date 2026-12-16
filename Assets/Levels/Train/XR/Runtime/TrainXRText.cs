using System;
using System.Collections.Generic;

namespace XunJiYiDa.Levels.Train.XR
{
    /// <summary>車廂標籤與解說的斷行。題庫和 2D 版共用，所以斷行只寫在 MR 這裡。</summary>
    public static class TrainXRText
    {
        /// <summary>車廂頂板一行最多放得下的字數。</summary>
        public const int MaxLabelColumns = 7;

        // 以「｜」標出詞與詞之間的斷行點。新增超過七個字的選項時，在這裡補一行。
        private static readonly string[] Breaks =
        {
            "臺灣省立宜蘭｜農業職業學校", "台北州立｜宜蘭農林學校", "國立宜蘭｜農工專科學校",
            "圖書館、｜美術館、音樂廳", "博物館、｜科學館、天文台", "圖書館、｜博物館、檔案館",
            "校園地景、｜師生物件與故事", "全臺各地｜博物館的借展品", "宜蘭縣的｜戶政與地籍檔案",
            "土壤長年乾燥，｜隔絕了水分", "木器外層｜包著金屬保護", "地下水豐沛，｜形成泡水環境",
            "推測為農具，｜尚非確定用途", "已確定是｜祭祀法器", "已確定是｜划船用的槳",
            "家屋、漁獵、｜工藝與植物", "日式宿舍、｜神社與校門", "梯田、礦坑｜與鐵道",
            "每件展示都｜保證是出土原件", "只展示照片，｜沒有立體展品", "以仿真復刻結合｜圖文呈現遺址",
        };

        private static readonly Dictionary<string, string> Labels = BuildLabels();

        /// <summary>找不到斷行設定時傳回原文，由文字元件自動換行。</summary>
        public static string Label(string option)
            => option != null && Labels.TryGetValue(option, out var label) ? label : option;

        /// <summary>在第一個逗號換行，避免面板自動斷行留下單獨一個字。</summary>
        public static string Explanation(string text)
        {
            var comma = text.IndexOf('，');
            return comma < 0 || comma == text.Length - 1 ? text : text.Insert(comma + 1, "\n");
        }

        private static Dictionary<string, string> BuildLabels()
        {
            var labels = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var entry in Breaks)
                labels[entry.Replace("｜", "")] = entry.Replace('｜', '\n');
            return labels;
        }
    }
}

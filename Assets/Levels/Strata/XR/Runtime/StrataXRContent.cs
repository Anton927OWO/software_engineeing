using System;
using UnityEngine;
namespace XunJiYiDa.Levels.Strata.XR
{
    /// <summary>由原版目錄複製的教育內容與圖片引用；不依賴 Assembly-CSharp。</summary>
    public sealed class StrataXRContent : ScriptableObject
    {
        [SerializeField] private StrataXRKnowledgeEntry[] knowledge;
        [SerializeField] private Sprite[] patterns;
        [SerializeField] private Rect[] regions;
        [SerializeField, TextArea] private string patternNotice;
        [SerializeField, TextArea] private string patternSource;
        public string PatternNotice => patternNotice;
        public string PatternSource => patternSource;
        public StrataXRKnowledgeEntry Card(int index) => knowledge[index];
        public Sprite Pattern(int index) => patterns[index];
        public Rect Region(int index) => regions[index];
        [SerializeField, Tooltip("過關展示用的短說明；完整內容保留在知識卡")]
        private string[] exhibitTexts = new string[3];
        [SerializeField, Tooltip("放錯地層時的線索")]
        private string[] layerClues = new string[3];
        public string ExhibitText(int index) => exhibitTexts[index];
        public string LayerClue(int index) => layerClues[index];
        public string PatternName(int index) => index == 0 ? "菱形紋" : index == 1 ? "折線紋" : "平行線紋";
        public string Hint(int index) => index == 0 ? "斜方格一格格相連" : index == 1 ? "線條上下來回彎折，像鋸齒" : "一條條直線並排，間隔相近";
        public void Configure(StrataXRKnowledgeEntry[] cards, Sprite[] images, Rect[] crops, string notice, string source)
        {
            if (cards == null || cards.Length != 3 || images == null || images.Length != 3 || crops == null || crops.Length != 3)
                throw new ArgumentException("需要三張知識卡與三種紋飾圖。");
            for (int i = 0; i < 3; i++)
            {
                if (cards[i] == null || string.IsNullOrWhiteSpace(cards[i].Id) || string.IsNullOrWhiteSpace(cards[i].Body) ||
                    string.IsNullOrWhiteSpace(cards[i].Title) || string.IsNullOrWhiteSpace(cards[i].Source) || cards[i].Image == null || images[i] == null ||
                    crops[i].width <= 0 || crops[i].height <= 0 || crops[i].x < 0 || crops[i].y < 0 || crops[i].xMax > 1 || crops[i].yMax > 1)
                    throw new ArgumentException("教育內容、圖片或裁切範圍不完整。");
                for (int j = 0; j < i; j++) if (cards[j].Id == cards[i].Id) throw new ArgumentException("文物 ID 不可重複。");
            }
            knowledge = (StrataXRKnowledgeEntry[])cards.Clone(); patterns = (Sprite[])images.Clone(); regions = (Rect[])crops.Clone();
            patternNotice = notice; patternSource = source;
        }
    }
}

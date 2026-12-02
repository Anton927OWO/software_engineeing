using System;
using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR
{
    [CreateAssetMenu(menuName = "尋跡宜大/MR 原型/考古小隊知識卡")]
    public sealed class DigXRKnowledgeCatalog : ScriptableObject
    {
        [SerializeField] private DigXRKnowledgeEntry[] entries = Array.Empty<DigXRKnowledgeEntry>();
        public int Count => entries.Length;
        public DigXRKnowledgeEntry Get(int index) => entries[index];

        public void Configure(params DigXRKnowledgeEntry[] cards)
        {
            if (cards == null || cards.Length != 3) throw new ArgumentException("考古小隊需有三件文物知識。", nameof(cards));
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] == null) throw new ArgumentException("知識卡不可為空。", nameof(cards));
                for (int j = 0; j < i; j++)
                    if (cards[i].Id == cards[j].Id) throw new ArgumentException("文物編號不可重複。", nameof(cards));
            }
            entries = (DigXRKnowledgeEntry[])cards.Clone();
        }
    }
}

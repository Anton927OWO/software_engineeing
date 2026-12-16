using System;
using UnityEngine;
namespace XunJiYiDa.Levels.Strata.XR
{
    [Serializable]
    public sealed class StrataXRKnowledgeEntry
    {
        [SerializeField] private string id;
        [SerializeField] private string title;
        [SerializeField, TextArea(3, 8)] private string body;
        [SerializeField, TextArea(2, 5)] private string source;
        [SerializeField] private Sprite image;
        public string Id => id;
        public string Title => title;
        public string Body => body;
        public string Source => source;
        public Sprite Image => image;
        public StrataXRKnowledgeEntry(string id, string title, string body, string source, Sprite image)
        { this.id = id; this.title = title; this.body = body; this.source = source; this.image = image; }
    }
}

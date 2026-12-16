using System;
using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>沿用原版的文物知識與來源，供灰盒或正式共用面板讀取。</summary>
    [Serializable]
    public sealed class DigXRKnowledgeEntry
    {
        [SerializeField] private string id;
        [SerializeField] private string title;
        [SerializeField, TextArea] private string body;
        [SerializeField, TextArea] private string source;
        [SerializeField] private Sprite illustration;

        public string Id => id;
        public string Title => title;
        public string Body => body;
        public string Source => source;
        public Sprite Illustration => illustration;

        public DigXRKnowledgeEntry(string id, string title, string body, string source, Sprite illustration = null)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(body))
                throw new ArgumentException("文物需有編號、標題與知識內容。");
            this.id = id; this.title = title; this.body = body;
            this.source = source ?? ""; this.illustration = illustration;
        }
    }
}

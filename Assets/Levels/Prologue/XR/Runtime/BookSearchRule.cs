using System;
using System.Collections.Generic;

namespace XunJiYiDa.Levels.Prologue.XR
{
    /// <summary>
    /// 序章的尋書規則：先在地圖上找到書，才能把它收進書箱；順序不限。
    /// 不依賴 Unity，可以直接寫測試。
    /// </summary>
    public sealed class BookSearchRule
    {
        readonly HashSet<string> _all;
        readonly HashSet<string> _found = new HashSet<string>();
        readonly HashSet<string> _collected = new HashSet<string>();

        public BookSearchRule(params string[] bookIds)
        {
            if (bookIds == null || bookIds.Length == 0)
                throw new ArgumentException("至少要有一本書", nameof(bookIds));
            _all = new HashSet<string>(bookIds);
            if (_all.Count != bookIds.Length)
                throw new ArgumentException("書的 ID 不能重複", nameof(bookIds));
        }

        public int Total => _all.Count;
        public int Found => _found.Count;
        public int Collected => _collected.Count;
        public bool IsComplete => _collected.Count == _all.Count;

        /// <summary>讀完知識卡，找到一本書。已經找到過或不存在時回傳 false。</summary>
        public bool TryFind(string id) => id != null && _all.Contains(id) && _found.Add(id);

        /// <summary>這本書已經找到、還沒收進書箱。</summary>
        public bool CanCollect(string id) => id != null && _found.Contains(id) && !_collected.Contains(id);

        public bool TryCollect(string id) => CanCollect(id) && _collected.Add(id);
    }
}

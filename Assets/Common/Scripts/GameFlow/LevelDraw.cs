using System;
using System.Collections.Generic;

namespace TrackingNIU
{
    /// <summary>從關卡池中隨機抽出不重複的關卡。</summary>
    public static class LevelDraw
    {
        /// <summary>回傳 GameManager 這一局要用的關卡池。</summary>
        public static List<LevelId> GetPool(LevelPool pool, bool includeFinalsLevels) =>
            GetPool(pool, includeFinalsLevels, null);

        /// <param name="isPlayable">額外篩選，例如 MR 模式只留下已經有 MR 版 Scene 的關卡；null 代表不篩選。</param>
        public static List<LevelId> GetPool(LevelPool pool, bool includeFinalsLevels, Func<LevelId, bool> isPlayable)
        {
            var levels = new List<LevelId>();
            foreach (var level in LevelCatalog.All)
            {
                if (level.Pool == pool && level.Enabled && (level.AvailableInMidterm || includeFinalsLevels)
                    && (isPlayable == null || isPlayable(level.Id)))
                    levels.Add(level.Id);
            }
            return levels;
        }

        /// <summary>用 Fisher–Yates 洗牌抽出 count 個關卡，順序也是隨機的。</summary>
        public static List<LevelId> Draw(IReadOnlyList<LevelId> pool, int count, Random random)
        {
            if (pool == null)
                throw new ArgumentNullException(nameof(pool));
            if (random == null)
                throw new ArgumentNullException(nameof(random));
            if (count < 0 || count > pool.Count)
                throw new ArgumentOutOfRangeException(nameof(count), count, $"關卡池只有 {pool.Count} 關，無法抽出 {count} 關");

            var shuffled = new List<LevelId>(pool);
            for (int i = 0; i < count; i++)
            {
                int j = random.Next(i, shuffled.Count);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }
            return shuffled.GetRange(0, count);
        }

        /// <summary>優先抽上一局沒出現的關卡，不夠時才從上一局的補。lastRun 為 null 時就是一般的抽法。</summary>
        public static List<LevelId> Draw(IReadOnlyList<LevelId> pool, int count, Random random, ICollection<LevelId> lastRun)
        {
            if (lastRun == null || lastRun.Count == 0)
                return Draw(pool, count, random);

            var fresh = new List<LevelId>();
            var repeated = new List<LevelId>();
            foreach (var id in pool)
                (lastRun.Contains(id) ? repeated : fresh).Add(id);

            int freshCount = Math.Min(count, fresh.Count);
            var drawn = Draw(fresh, freshCount, random);
            drawn.AddRange(Draw(repeated, count - freshCount, random));
            // 再洗一次順序，新關卡才不會永遠排第一個。
            return Draw(drawn, drawn.Count, random);
        }
    }
}

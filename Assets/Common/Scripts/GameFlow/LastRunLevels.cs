using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrackingNIU
{
    /// <summary>
    /// 記住上一局抽到的關卡，下一局優先抽沒出現過的。關掉遊戲再開也有效。
    /// 每個關卡占一個位元，存在 PlayerPrefs。
    /// </summary>
    public static class LastRunLevels
    {
        public const string PrefsKey = "TrackingNIU.LastRunLevels";

        public static List<LevelId> Load()
        {
            int mask = PlayerPrefs.GetInt(PrefsKey, 0);
            var levels = new List<LevelId>();
            foreach (LevelId id in Enum.GetValues(typeof(LevelId)))
            {
                if ((mask & (1 << (int)id)) != 0)
                    levels.Add(id);
            }
            return levels;
        }

        public static void Save(GameRun run)
        {
            int mask = 0;
            foreach (var id in run.IndoorLevels)
                mask |= 1 << (int)id;
            foreach (var id in run.OutdoorLevels)
                mask |= 1 << (int)id;
            PlayerPrefs.SetInt(PrefsKey, mask);
            PlayerPrefs.Save();
        }
    }
}

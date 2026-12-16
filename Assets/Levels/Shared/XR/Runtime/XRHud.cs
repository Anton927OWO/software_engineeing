using System;
using TrackingNIU;

namespace XunJiYiDa.Levels.Shared.XR
{
    internal static class XRHud
    {
        internal static string Title(LevelContext context, float time, int mistakes, string progress)
        {
            var clock = context.HasTimeLimit ? $"{Math.Ceiling(Math.Max(0, time))} 秒　" : "";
            return string.IsNullOrEmpty(progress)
                ? $"{clock}失誤 {mistakes}"
                : $"{clock}失誤 {mistakes}　｜　{progress}";
        }
    }
}

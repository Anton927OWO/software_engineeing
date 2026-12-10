using System;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>灰盒土面共用的公尺高度；刷頭 Tip 位於刷毛底部，不再減一次球半徑。</summary>
    public static class DigSoilProfile
    {
        public const double Bottom = .003;
        public const double FullHeight = .045;
        public const double ArtifactTop = .021;
        public const double ContactTolerance = .004;
        public const double MinimumTipHeight = -.015;
        // 作業區間固定在淺盤原土面；不讓玩家追逐每格下降的視覺土高。
        public const double WorkingHeight = Bottom + FullHeight;
        public static bool AcceptsTipHeight(double height) =>
            height >= MinimumTipHeight && height <= WorkingHeight + ContactTolerance;

        public static double SoilHeight(double soil, bool artifact) => soil <= .2 + 1e-9 ? Bottom
            : Math.Max(Bottom + FullHeight * soil, artifact ? ArtifactTop + .001 : Bottom);

        public static double ContactHeight(double soil, bool artifact) =>
            Math.Max(SoilHeight(soil, artifact), artifact ? ArtifactTop : Bottom);
    }
}

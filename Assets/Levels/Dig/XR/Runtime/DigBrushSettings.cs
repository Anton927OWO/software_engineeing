using System;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>刷土規則的調整值。速度為公尺／秒，時間為秒；不依賴 Unity。</summary>
    public sealed class DigBrushSettings
    {
        public double RemovalPerSecond { get; }
        public double FastSpeed { get; }
        public double LowSpeed { get; }
        public double SafeSpeed { get; }
        public double SpeedWindow { get; }
        public double FastRemovalEfficiency { get; }
        public double FirstVisibleOpacity { get; }
        public int FirstVisibleSamples { get; }
        public double ArtifactHitScale { get; }
        public double WarningAfter { get; }
        public double DamageAfter { get; }
        public double DangerDecay { get; }
        public double FirstSeenProtection { get; }
        public double DamageCooldown { get; }
        public double DeepThreshold { get; }
        public double MaxStrokeDistance { get; }
        public double BrushMotionTimeout { get; }

        // 原場景 1300 UI 單位對應 0.9 m 土盤；950／700／450 轉成 m/s。
        public DigBrushSettings(double removalPerSecond = 8, double fastSpeed = 950.0 * .9 / 1300,
            double warningAfter = 0.08, double damageAfter = 0.2, double dangerDecay = 0.5,
            double firstSeenProtection = 0.3, double damageCooldown = 1,
            double deepThreshold = 0.03, double maxStrokeDistance = 0.15,
            double lowSpeed = -1, double safeSpeed = -1, double speedWindow = .25,
            double fastRemovalEfficiency = .3, double firstVisibleOpacity = .2,
            int firstVisibleSamples = 12, double artifactHitScale = .9, double brushMotionTimeout = .05)
        {
            RequirePositive(removalPerSecond, nameof(removalPerSecond));
            RequirePositive(fastSpeed, nameof(fastSpeed));
            RequirePositive(warningAfter, nameof(warningAfter));
            RequirePositive(damageAfter, nameof(damageAfter));
            RequirePositive(dangerDecay, nameof(dangerDecay));
            RequireNonNegative(firstSeenProtection, nameof(firstSeenProtection));
            RequireNonNegative(damageCooldown, nameof(damageCooldown));
            RequirePositive(deepThreshold, nameof(deepThreshold));
            RequirePositive(maxStrokeDistance, nameof(maxStrokeDistance));
            RequirePositive(brushMotionTimeout, nameof(brushMotionTimeout));
            if (warningAfter >= damageAfter)
                throw new ArgumentException("警告門檻必須小於損傷門檻。", nameof(warningAfter));
            lowSpeed = lowSpeed < 0 ? fastSpeed * 700 / 950 : lowSpeed;
            safeSpeed = safeSpeed < 0 ? fastSpeed * 450 / 950 : safeSpeed;
            RequirePositive(lowSpeed, nameof(lowSpeed));
            RequirePositive(safeSpeed, nameof(safeSpeed));
            RequirePositive(speedWindow, nameof(speedWindow));
            if (safeSpeed > lowSpeed || lowSpeed > fastSpeed ||
                fastRemovalEfficiency < 0 || fastRemovalEfficiency > 1 || double.IsNaN(fastRemovalEfficiency) ||
                firstVisibleOpacity < 0 || firstVisibleOpacity > 1 || double.IsNaN(firstVisibleOpacity) ||
                firstVisibleSamples < 1 || artifactHitScale <= 0 || artifactHitScale > 1 || double.IsNaN(artifactHitScale))
                throw new ArgumentException("速度遲滯、效率或露出設定無效。");
            RemovalPerSecond = removalPerSecond;
            LowSpeed = lowSpeed; SafeSpeed = safeSpeed; SpeedWindow = speedWindow;
            FastRemovalEfficiency = fastRemovalEfficiency;
            FirstVisibleOpacity = firstVisibleOpacity; FirstVisibleSamples = firstVisibleSamples;
            ArtifactHitScale = artifactHitScale;
            FastSpeed = fastSpeed;
            WarningAfter = warningAfter;
            DamageAfter = damageAfter;
            DangerDecay = dangerDecay;
            FirstSeenProtection = firstSeenProtection;
            DamageCooldown = damageCooldown;
            DeepThreshold = deepThreshold;
            MaxStrokeDistance = maxStrokeDistance;
            BrushMotionTimeout = brushMotionTimeout;
        }

        internal static void RequirePositive(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0)
                throw new ArgumentOutOfRangeException(name);
        }

        internal static void RequireNonNegative(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
                throw new ArgumentOutOfRangeException(name);
        }
    }
}

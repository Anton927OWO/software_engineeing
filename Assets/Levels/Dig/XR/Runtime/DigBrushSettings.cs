using System;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>刷土規則的調整值。速度為公尺／秒，時間為秒；不依賴 Unity。</summary>
    public sealed class DigBrushSettings
    {
        public double RemovalPerMeter { get; }
        public double FastSpeed { get; }
        public double WarningAfter { get; }
        public double DamageAfter { get; }
        public double DangerDecay { get; }
        public double FirstSeenProtection { get; }
        public double DamageCooldown { get; }
        public double DeepThreshold { get; }
        public double MaxStrokeDistance { get; }

        public DigBrushSettings(double removalPerMeter = 4, double fastSpeed = 0.8,
            double warningAfter = 0.15, double damageAfter = 0.6, double dangerDecay = 1,
            double firstSeenProtection = 0.5, double damageCooldown = 1,
            double deepThreshold = 0.03, double maxStrokeDistance = 0.15)
        {
            RequirePositive(removalPerMeter, nameof(removalPerMeter));
            RequirePositive(fastSpeed, nameof(fastSpeed));
            RequirePositive(warningAfter, nameof(warningAfter));
            RequirePositive(damageAfter, nameof(damageAfter));
            RequirePositive(dangerDecay, nameof(dangerDecay));
            RequireNonNegative(firstSeenProtection, nameof(firstSeenProtection));
            RequireNonNegative(damageCooldown, nameof(damageCooldown));
            RequirePositive(deepThreshold, nameof(deepThreshold));
            RequirePositive(maxStrokeDistance, nameof(maxStrokeDistance));
            if (warningAfter >= damageAfter)
                throw new ArgumentException("警告門檻必須小於損傷門檻。", nameof(warningAfter));
            RemovalPerMeter = removalPerMeter;
            FastSpeed = fastSpeed;
            WarningAfter = warningAfter;
            DamageAfter = damageAfter;
            DangerDecay = dangerDecay;
            FirstSeenProtection = firstSeenProtection;
            DamageCooldown = damageCooldown;
            DeepThreshold = deepThreshold;
            MaxStrokeDistance = maxStrokeDistance;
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

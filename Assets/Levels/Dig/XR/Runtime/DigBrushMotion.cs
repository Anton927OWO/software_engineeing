using System.Collections.Generic;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>沿用 2D 的時間窗平均速度、高低門檻遲滯及立即慢刷安全閘。</summary>
    internal sealed class DigBrushMotion
    {
        readonly Queue<(double time, double distance)> samples = new Queue<(double, double)>();
        double total;
        double lastSampleTime = double.NaN, lastMotionTime = double.NaN;
        public bool Fast { get; private set; }
        public double InstantSpeed { get; private set; }
        public double AverageSpeed { get; private set; }
        public void EndFastStroke() => Fast = false;

        public void Reset()
        {
            samples.Clear(); total = 0;
            Fast = false; InstantSpeed = AverageSpeed = 0;
            lastSampleTime = lastMotionTime = double.NaN;
        }

        public void Seed(double time) { if (double.IsNaN(lastSampleTime)) lastSampleTime = time; }

        public void Idle(double time, DigBrushSettings settings)
        {
            if (double.IsNaN(lastMotionTime) || time - lastMotionTime > settings.BrushMotionTimeout)
                Fast = false;
        }

        public void Step(double time, double delta, double distance, bool continuous, DigBrushSettings settings)
        {
            // 2D只在拖曳事件取樣；沒有移動不加入零距離樣本，也不立即清掉0.25秒平均窗。
            if (!continuous || distance <= 1e-6) { Idle(time, settings); return; }
            double elapsed = double.IsNaN(lastSampleTime) ? delta : time - lastSampleTime;
            if (elapsed > settings.SpeedWindow) { samples.Clear(); total = 0; }
            lastSampleTime = lastMotionTime = time;
            samples.Enqueue((time, distance)); total += distance;
            while (samples.Count > 0 && time - samples.Peek().time > settings.SpeedWindow)
                total -= samples.Dequeue().distance;
            InstantSpeed = distance / System.Math.Max(.001, System.Math.Min(.05, elapsed));
            AverageSpeed = System.Math.Max(0, total) / settings.SpeedWindow;
            if (InstantSpeed < settings.SafeSpeed) Fast = false;
            else Fast = AverageSpeed >= (Fast ? settings.LowSpeed : settings.FastSpeed);
        }
    }
}

using System;
using System.Collections.Generic;

namespace XunJiYiDa.Levels.Dig.XR
{
    public enum DigChallengeState { Ready, Playing, Paused, Succeeded, TimedOut, DamagedOut, Abandoned }

    [Flags]
    public enum DigBrushFeedback { None = 0, FirstSeen = 1, Completed = 2, Warning = 4, Deep = 8, Damage = 16 }

    /// <summary>三件文物的清土、計時與損傷規則；呼叫端每物理步驟只推進一次，不依賴 Unity。</summary>
    public sealed class DigChallengeRule
    {
        readonly DigSoilGrid[] grids;
        readonly DigBrushSettings settings;
        readonly double duration;
        readonly bool[] seen = new bool[3], completed = new bool[3], deep = new bool[3];
        readonly bool[] brushing = new bool[3];
        readonly double[] protectedUntil = new double[3], danger = new double[3];
        readonly DigBrushSample[] previous = new DigBrushSample[3];
        readonly DigBrushFeedback[] feedback = new DigBrushFeedback[3];
        double elapsed, cooldownUntil;

        public DigChallengeState State { get; private set; }
        public double RemainingTime => Math.Max(0, duration - elapsed);
        public int DamageCount { get; private set; }
        public int FoundCount { get; private set; }
        public bool HasEnded => State == DigChallengeState.Succeeded || State == DigChallengeState.TimedOut || State == DigChallengeState.DamagedOut || State == DigChallengeState.Abandoned;

        public DigChallengeRule(DigSoilGrid[] grids, double duration = 60, DigBrushSettings settings = null)
        {
            if (grids == null || grids.Length != 3) throw new ArgumentException("必須有三個獨立土區。", nameof(grids));
            for (int i = 0; i < grids.Length; i++)
            {
                if (grids[i] == null) throw new ArgumentException("土區不可為空。", nameof(grids));
                for (int j = 0; j < i; j++)
                    if (ReferenceEquals(grids[i], grids[j])) throw new ArgumentException("土區不可共用同一份狀態。", nameof(grids));
            }
            DigBrushSettings.RequirePositive(duration, nameof(duration));
            this.grids = (DigSoilGrid[])grids.Clone();
            this.duration = duration;
            this.settings = settings ?? new DigBrushSettings();
            Reset();
        }

        public DigSoilGrid GetGrid(int index) => grids[index];
        public bool IsFirstSeen(int index) => seen[index];
        public bool IsCompleted(int index) => completed[index];
        public double GetDanger(int index) => danger[index];
        public bool IsDeep(int index) => deep[index];
        public bool IsBrushing(int index) => brushing[index];
        public bool IsWarning(int index) => danger[index] + 1e-9 >= settings.WarningAfter;
        public DigBrushFeedback GetFeedback(int index) => feedback[index];

        public void Begin()
        {
            if (State == DigChallengeState.Ready) State = DigChallengeState.Playing;
        }

        public void SetPaused(bool paused)
        {
            if (paused && State == DigChallengeState.Playing) State = DigChallengeState.Paused;
            else if (!paused && State == DigChallengeState.Paused) State = DigChallengeState.Playing;
            else return;
            ClearContact();
        }

        public void Reset()
        {
            State = DigChallengeState.Ready;
            elapsed = cooldownUntil = 0;
            DamageCount = FoundCount = 0;
            Array.Clear(seen, 0, 3); Array.Clear(completed, 0, 3);
            Array.Clear(protectedUntil, 0, 3); Array.Clear(danger, 0, 3);
            ClearContact();
            foreach (var grid in grids) grid.Reset();
        }

        public bool Abandon()
        {
            if (State != DigChallengeState.Playing && State != DigChallengeState.Paused) return false;
            State = DigChallengeState.Abandoned;
            ClearContact();
            return true;
        }

        public void ClearContact()
        {
            Array.Clear(previous, 0, 3); Array.Clear(deep, 0, 3); Array.Clear(feedback, 0, 3);
            Array.Clear(brushing, 0, 3);
        }

        /// <summary>samples 的索引對應三個土區；null 代表全部離開土面。到期時優先判定超時。</summary>
        public void Step(double deltaTime, IReadOnlyList<DigBrushSample> samples = null)
        {
            DigBrushSettings.RequirePositive(deltaTime, nameof(deltaTime));
            if (samples != null && samples.Count != 3) throw new ArgumentException("接觸資料必須對應三區。", nameof(samples));
            Array.Clear(feedback, 0, 3);
            Array.Clear(brushing, 0, 3);
            if (State != DigChallengeState.Playing) return;
            double start = elapsed;
            elapsed = Math.Min(duration, elapsed + deltaTime);
            if (elapsed >= duration)
            {
                State = DigChallengeState.TimedOut;
                ClearContact();
                return;
            }

            for (int i = 0; i < 3; i++)
            {
                var sample = samples != null ? samples[i] : default;
                bool wasWarning = IsWarning(i);
                bool wasSeen = seen[i];
                bool wasDeep = deep[i];
                deep[i] = sample.HasContact && !completed[i] && sample.Depth > settings.DeepThreshold;
                if (deep[i] && !wasDeep) feedback[i] |= DigBrushFeedback.Deep;

                double dx = sample.X - previous[i].X, dz = sample.Z - previous[i].Z;
                double distance = Math.Sqrt(dx * dx + dz * dz);
                bool continuous = sample.HasContact && previous[i].HasContact &&
                    sample.ToolId == previous[i].ToolId && distance <= settings.MaxStrokeDistance;
                bool touched = false;
                double speed = continuous ? distance / deltaTime : 0;
                brushing[i] = continuous && !completed[i] && distance > 1e-6 &&
                    Math.Abs(sample.X) <= grids[i].Width / 2 + sample.Radius &&
                    Math.Abs(sample.Z) <= grids[i].Depth / 2 + sample.Radius;
                if (continuous && !completed[i])
                    touched = grids[i].Brush(previous[i].X, previous[i].Z, sample.X, sample.Z,
                        sample.Radius, distance * settings.RemovalPerMeter);
                previous[i] = sample;

                if (!seen[i] && grids[i].HasVisibleArtifact)
                {
                    seen[i] = true;
                    protectedUntil[i] = elapsed + settings.FirstSeenProtection;
                    feedback[i] |= DigBrushFeedback.FirstSeen;
                }
                if (!completed[i] && grids[i].RevealedRatio >= 0.7)
                {
                    completed[i] = true; FoundCount++;
                    danger[i] = 0; deep[i] = false; brushing[i] = false;
                    grids[i].Clear();
                    feedback[i] |= DigBrushFeedback.Completed;
                    continue;
                }

                bool risky = wasSeen && !completed[i] && touched && speed >= settings.FastSpeed;
                double eligible = risky ? Math.Max(0, elapsed - Math.Max(start, Math.Max(protectedUntil[i], cooldownUntil))) : 0;
                // 只有未受保護且不在冷卻的片段可累積；其他時間都讓危險值衰退。
                danger[i] = Math.Max(0, danger[i] - settings.DangerDecay * (deltaTime - eligible));
                danger[i] = Math.Min(settings.DamageAfter, danger[i] + eligible);
                if (!wasWarning && IsWarning(i)) feedback[i] |= DigBrushFeedback.Warning;
                // 即使遇到很長的步驟，也必須先有一個警告步驟，才可能記損傷。
                if (risky && eligible > 0 && wasWarning && danger[i] + 1e-9 >= settings.DamageAfter)
                {
                    DamageCount++;
                    cooldownUntil = elapsed + settings.DamageCooldown;
                    Array.Clear(danger, 0, 3);
                    feedback[i] |= DigBrushFeedback.Damage;
                    if (DamageCount >= 3)
                    {
                        State = DigChallengeState.DamagedOut;
                        Array.Clear(previous, 0, 3); Array.Clear(deep, 0, 3);
                        Array.Clear(brushing, 0, 3);
                        break;
                    }
                }
            }
            if (State == DigChallengeState.Playing && FoundCount == 3)
            {
                State = DigChallengeState.Succeeded;
                Array.Clear(previous, 0, 3); Array.Clear(deep, 0, 3);
                Array.Clear(brushing, 0, 3);
            }
        }
    }
}

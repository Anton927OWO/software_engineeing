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
        readonly DigBrushMotion[] motion = { new DigBrushMotion(), new DigBrushMotion(), new DigBrushMotion() };
        double elapsed, cooldownUntil;
        readonly bool continuousField;
        readonly bool[] fastMask;
        int dangerArtifact = -1;
        double lastMotionAt = double.NegativeInfinity;
        public bool IsContinuousField => continuousField;

        public DigChallengeState State { get; private set; }
        public double RemainingTime => Math.Max(0, duration - elapsed);
        public int DamageCount { get; private set; }
        public int FoundCount { get; private set; }
        public bool HasEnded => State == DigChallengeState.Succeeded || State == DigChallengeState.TimedOut || State == DigChallengeState.DamagedOut || State == DigChallengeState.Abandoned;

        public DigChallengeRule(DigSoilGrid[] grids, double duration = 60, DigBrushSettings settings = null)
        {
            if (grids == null || grids.Length != 3) throw new ArgumentException("必須有三件文物的獨立輪廓。", nameof(grids));
            for (int i = 0; i < grids.Length; i++)
            {
                if (grids[i] == null) throw new ArgumentException("土區不可為空。", nameof(grids));
                for (int j = 0; j < i; j++)
                    if (ReferenceEquals(grids[i], grids[j])) throw new ArgumentException("輪廓視圖不可重複；覆土可共用。", nameof(grids));
            }
            DigBrushSettings.RequirePositive(duration, nameof(duration));
            this.grids = (DigSoilGrid[])grids.Clone();
            continuousField = grids[0].SharesSoil(grids[1]) && grids[0].SharesSoil(grids[2]);
            fastMask = new bool[grids[0].CellCount];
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
        public double GetInstantSpeed(int index) => motion[index].InstantSpeed;
        public double GetAverageSpeed(int index) => motion[index].AverageSpeed;
        public bool IsFast(int index) => motion[index].Fast;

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
            foreach (var item in motion) item.Reset();
            dangerArtifact = -1;
            lastMotionAt = double.NegativeInfinity;
        }

        /// <summary>samples 索引對應三件文物；單盤傳相同接觸。null 代表離開土面，到期優先超時。</summary>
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

            if (continuousField)
            {
                for (int cell = 0; cell < fastMask.Length; cell++)
                {
                    fastMask[cell] = false;
                    for (int a = 0; a < 3; a++) fastMask[cell] |= !completed[a] && grids[a].IsArtifactCell(cell);
                }
                grids[0].SetFastMask(fastMask);
            }
            bool newMotion = false;
            for (int i = 0; i < 3; i++)
            {
                var next = samples != null ? samples[i] : default;
                double mx = next.X - previous[i].X, mz = next.Z - previous[i].Z;
                double moved = Math.Sqrt(mx * mx + mz * mz);
                newMotion |= next.HasContact && previous[i].HasContact && next.ToolId == previous[i].ToolId &&
                    moved > 1e-6 && moved <= settings.MaxStrokeDistance;
            }
            if (newMotion) { dangerArtifact = -1; lastMotionAt = elapsed; }
            else if (elapsed - lastMotionAt > settings.BrushMotionTimeout) dangerArtifact = -1;
            bool targetResolved = !newMotion;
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
                if (sample.HasContact && !previous[i].HasContact) motion[i].Seed(elapsed);
                if (sample.HasContact && previous[i].HasContact &&
                    (sample.ToolId != previous[i].ToolId || distance > settings.MaxStrokeDistance)) motion[i].Reset();
                motion[i].Step(elapsed, deltaTime, distance, continuous, settings);
                brushing[i] = continuous && distance > 1e-6 &&
                    Math.Abs(sample.X) <= grids[i].Width / 2 + sample.Radius &&
                    Math.Abs(sample.Z) <= grids[i].Depth / 2 + sample.Radius;
                if (brushing[i] && (!continuousField || i == 0))
                    touched = grids[i].Brush(previous[i].X, previous[i].Z, sample.X, sample.Z,
                        sample.Radius, deltaTime * settings.RemovalPerSecond,
                        (continuousField || !completed[i]) && motion[i].Fast && motion[i].InstantSpeed >= settings.FastSpeed ? settings.FastRemovalEfficiency : 1,
                        settings.ArtifactHitScale, previous[i].Height, sample.Height);
                if (continuousField && brushing[i]) touched = grids[i].TouchesStroke(previous[i], sample, settings.ArtifactHitScale);
                previous[i] = sample;

                if (!seen[i] && grids[i].HasVisibleArtifactPixels(settings.FirstVisibleOpacity, settings.FirstVisibleSamples))
                {
                    seen[i] = true;
                    protectedUntil[i] = elapsed + settings.FirstSeenProtection;
                    feedback[i] |= DigBrushFeedback.FirstSeen;
                }
                if (!completed[i] && grids[i].RevealedRatio >= 0.7)
                {
                    completed[i] = true; FoundCount++;
                    danger[i] = 0; deep[i] = false; brushing[i] = false;
                    // 原版只標記完成與免傷，不自動清除剩餘覆土；共用盤尤其不能清掉其他文物。
                    feedback[i] |= DigBrushFeedback.Completed;
                    continue;
                }

                // 2D依文物順序只選一件本次筆劃碰到且已可受損的文物，不把同一筆危險充到多件。
                if (!targetResolved && brushing[i] && wasSeen && !completed[i] && elapsed >= protectedUntil[i] && touched && motion[i].Fast)
                { dangerArtifact = i; targetResolved = true; }
                bool canDamage = wasSeen && !completed[i] && elapsed >= protectedUntil[i];
                bool risky = canDamage && dangerArtifact == i && motion[i].Fast;
                double eligible = risky && elapsed >= cooldownUntil ? Math.Max(0, elapsed - Math.Max(start, protectedUntil[i])) : 0;
                // 只有未受保護且不在冷卻的片段可累積；其他時間都讓危險值衰退。
                danger[i] = Math.Max(0, danger[i] - settings.DangerDecay * (deltaTime - eligible));
                danger[i] = Math.Min(settings.DamageAfter, danger[i] + eligible);
                if (!canDamage) danger[i] = 0;
                if (!wasWarning && IsWarning(i)) feedback[i] |= DigBrushFeedback.Warning;
                // 與2D一樣達門檻即致損；不額外要求前一個物理步驟已顯示警告。
                if (canDamage && dangerArtifact == i && elapsed >= cooldownUntil && danger[i] + 1e-9 >= settings.DamageAfter)
                {
                    DamageCount++;
                    cooldownUntil = elapsed + settings.DamageCooldown;
                    motion[i].EndFastStroke();
                    danger[i] = 0;
                    foreach (var item in motion) item.EndFastStroke();
                    dangerArtifact = -1;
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

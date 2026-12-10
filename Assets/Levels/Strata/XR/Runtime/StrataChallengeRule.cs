using System;
namespace XunJiYiDa.Levels.Strata.XR
{
    public enum StrataPhase { Ready, Layers, Observation, Patterns, PatternReveal, Paused, Succeeded, TimedOut, Abandoned }
    public enum StrataAnswer { Ignored, Correct, Wrong }
    /// <summary>兩階段共用倒數；輸入、暫停及結局不依賴 Unity 或 UI。</summary>
    public sealed class StrataChallengeRule
    {
        readonly double duration;
        readonly Random random;
        readonly bool[] placed = new bool[3];
        readonly int[] questions = new int[3];
        readonly int[,] options = new int[3, 3];
        StrataPhase resumePhase;
        double revealLeft;
        public StrataPhase Phase { get; private set; }
        public double RemainingTime { get; private set; }
        public int LayerCount { get; private set; }
        public int PatternCount { get; private set; }
        public int LastPattern { get; private set; } = -1;
        public int LayerMistakes { get; private set; }
        public int PatternMistakes { get; private set; }
        public int Mistakes => LayerMistakes + PatternMistakes;
        public bool HasEnded => Phase == StrataPhase.Succeeded || Phase == StrataPhase.TimedOut || Phase == StrataPhase.Abandoned;
        public bool IsRunning => Phase == StrataPhase.Layers || Phase == StrataPhase.Observation || Phase == StrataPhase.Patterns || Phase == StrataPhase.PatternReveal;
        public int Question => questions[Math.Min(PatternCount, 2)];
        public int OptionAt(int slot) => slot >= 0 && slot < 3 ? options[Math.Min(PatternCount, 2), slot] : throw new ArgumentOutOfRangeException(nameof(slot));
        public bool IsPlaced(int index) => index >= 0 && index < 3 && placed[index];
        public StrataChallengeRule(double seconds = 60, int seed = 0)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds <= 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            duration = seconds; random = new Random(seed); Reset();
        }
        public void Reset()
        {
            Phase = StrataPhase.Ready; RemainingTime = duration;
            LayerCount = PatternCount = LayerMistakes = PatternMistakes = 0; revealLeft = 0;
            LastPattern = -1;
            Array.Clear(placed, 0, placed.Length);
            for (int i = 0; i < 3; i++) questions[i] = i;
            Shuffle(questions);
            for (int row = 0; row < 3; row++)
            {
                int[] order = { 0, 1, 2 }; Shuffle(order);
                for (int col = 0; col < 3; col++) options[row, col] = order[col];
            }
        }
        void Shuffle(int[] values)
        {
            for (int i = values.Length - 1; i > 0; i--)
            { int j = random.Next(i + 1); int saved = values[i]; values[i] = values[j]; values[j] = saved; }
        }
        public bool Begin()
        { if (Phase != StrataPhase.Ready) return false; Phase = StrataPhase.Layers; return true; }
        public void Step(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            if (!IsRunning) return;
            RemainingTime = Math.Max(0, RemainingTime - seconds);
            if (RemainingTime <= 0) { Phase = StrataPhase.TimedOut; return; }
            if (Phase == StrataPhase.PatternReveal)
            { revealLeft -= seconds; if (revealLeft <= 0) Phase = StrataPhase.Patterns; }
        }
        public StrataAnswer Place(int artifact, int layer)
        {
            if (Phase != StrataPhase.Layers || artifact < 0 || artifact > 2 || layer < 1 || layer > 4 || placed[artifact]) return StrataAnswer.Ignored;
            if (artifact + 1 != layer) { LayerMistakes++; return StrataAnswer.Wrong; }
            placed[artifact] = true; LayerCount++;
            if (LayerCount == 3) Phase = StrataPhase.Observation;
            return StrataAnswer.Correct;
        }
        public StrataAnswer Observe(bool correct)
        {
            if (Phase != StrataPhase.Observation) return StrataAnswer.Ignored;
            if (!correct) { LayerMistakes++; return StrataAnswer.Wrong; }
            Phase = StrataPhase.Patterns; return StrataAnswer.Correct;
        }
        /// <summary>沿用2D：拖曳結束卻未放到任何有效目標，也算一次失誤。</summary>
        public StrataAnswer DropOutside()
        {
            if (Phase == StrataPhase.Layers) LayerMistakes++;
            else if (Phase == StrataPhase.Patterns) PatternMistakes++;
            else return StrataAnswer.Ignored;
            return StrataAnswer.Wrong;
        }
        public StrataAnswer Match(int pattern)
        {
            if (Phase != StrataPhase.Patterns || pattern < 0 || pattern > 2) return StrataAnswer.Ignored;
            if (pattern != Question) { PatternMistakes++; return StrataAnswer.Wrong; }
            LastPattern = Question; PatternCount++;
            Phase = PatternCount == 3 ? StrataPhase.Succeeded : StrataPhase.PatternReveal;
            revealLeft = .9; return StrataAnswer.Correct;
        }
        public bool SetPaused(bool paused)
        {
            if (paused && IsRunning) { resumePhase = Phase; Phase = StrataPhase.Paused; return true; }
            if (!paused && Phase == StrataPhase.Paused) { Phase = resumePhase; return true; }
            return false;
        }
        public bool Abandon()
        { if (!IsRunning && Phase != StrataPhase.Paused) return false; Phase = StrataPhase.Abandoned; return true; }
    }
}

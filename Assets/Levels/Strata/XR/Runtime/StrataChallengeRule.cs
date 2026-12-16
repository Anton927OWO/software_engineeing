using System;
namespace XunJiYiDa.Levels.Strata.XR
{
    public enum StrataPhase { Ready, Layers, LayerReveal, Observation, ObservationReveal, Patterns, PatternReveal, Paused, Succeeded, TimedOut, Abandoned }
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
        /// <summary>三件都放對後，讓玩家看一眼成果再換到觀察題。</summary>
        public const double LayerRevealSeconds = 1.6;
        double revealLeft;
        public StrataPhase Phase { get; private set; }
        public double RemainingTime { get; private set; }
        public int LayerCount { get; private set; }
        public int PatternCount { get; private set; }
        public int LastPattern { get; private set; } = -1;
        public int LayerMistakes { get; private set; }
        public int PatternMistakes { get; private set; }
        public int ObservationMistakes { get; private set; }
        public int Mistakes => LayerMistakes + PatternMistakes;
        public bool HasEnded => Phase == StrataPhase.Succeeded || Phase == StrataPhase.TimedOut || Phase == StrataPhase.Abandoned;
        /// <summary>正在作答，倒數會往下走。</summary>
        public bool IsAnswering => Phase == StrataPhase.Layers || Phase == StrataPhase.Observation || Phase == StrataPhase.Patterns;
        public bool IsRunning => IsAnswering || Phase == StrataPhase.LayerReveal || Phase == StrataPhase.ObservationReveal || Phase == StrataPhase.PatternReveal;
        /// <summary>暫停時傳回暫停前的階段，用來決定桌上要留下什麼。</summary>
        public StrataPhase ActivePhase => Phase == StrataPhase.Paused ? resumePhase : Phase;
        public int Question => questions[Math.Min(PatternCount, 2)];
        public int OptionAt(int slot) => slot >= 0 && slot < 3 ? options[Math.Min(PatternCount, 2), slot] : throw new ArgumentOutOfRangeException(nameof(slot));
        public bool IsPlaced(int index) => index >= 0 && index < 3 && placed[index];
        public StrataChallengeRule(double seconds = 90, int seed = 0)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds <= 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            duration = seconds; random = new Random(seed); Reset();
        }
        public void Reset()
        {
            Phase = StrataPhase.Ready; RemainingTime = duration;
            LayerCount = PatternCount = LayerMistakes = PatternMistakes = ObservationMistakes = 0; revealLeft = 0;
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
            if (Phase == StrataPhase.LayerReveal)
            { revealLeft -= seconds; if (revealLeft <= 0) Phase = StrataPhase.Observation; return; }
            // 看說明時不扣時間。
            if (!IsAnswering) return;
            RemainingTime = Math.Max(0, RemainingTime - seconds);
            if (RemainingTime <= 0) Phase = StrataPhase.TimedOut;
        }
        public StrataAnswer Place(int artifact, int layer)
        {
            if (Phase != StrataPhase.Layers || artifact < 0 || artifact > 2 || layer < 1 || layer > 4 || placed[artifact]) return StrataAnswer.Ignored;
            if (artifact + 1 != layer) { LayerMistakes++; return StrataAnswer.Wrong; }
            placed[artifact] = true; LayerCount++;
            if (LayerCount == 3) { Phase = StrataPhase.LayerReveal; revealLeft = LayerRevealSeconds; }
            return StrataAnswer.Correct;
        }
        public StrataAnswer Observe(bool correct)
        {
            if (Phase != StrataPhase.Observation) return StrataAnswer.Ignored;
            if (!correct) { LayerMistakes++; ObservationMistakes++; return StrataAnswer.Wrong; }
            Phase = StrataPhase.ObservationReveal; return StrataAnswer.Correct;
        }
        /// <summary>玩家看完說明，按按鈕往下走。</summary>
        public bool Next()
        {
            if (Phase != StrataPhase.ObservationReveal && Phase != StrataPhase.PatternReveal) return false;
            Phase = PatternCount == 3 ? StrataPhase.Succeeded : StrataPhase.Patterns;
            return true;
        }
        public StrataAnswer Match(int pattern)
        {
            if (Phase != StrataPhase.Patterns || pattern < 0 || pattern > 2) return StrataAnswer.Ignored;
            if (pattern != Question) { PatternMistakes++; return StrataAnswer.Wrong; }
            LastPattern = Question; PatternCount++;
            Phase = StrataPhase.PatternReveal; return StrataAnswer.Correct;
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

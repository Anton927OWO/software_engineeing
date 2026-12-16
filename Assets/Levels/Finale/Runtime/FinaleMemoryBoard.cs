using System;

namespace XunJiYiDa.Levels.Finale
{
    /// <summary>Pair-selection contract; presentation and time belong to the scene controller.
    /// Each artifact has one picture card and one clue card; a pair is a picture and its clue.</summary>
    public sealed class FinaleMemoryBoard
    {
        public const int CardCount = 12;
        public const int PairCount = 6;
        private readonly int[] artifacts;
        private readonly bool[] clues;
        private readonly bool[] faceUp;
        private readonly bool[] matched;
        private int first = -1;
        private int second = -1;

        /// <param name="pairs">2D 版六組；MR 版拿掉木鏟，只有五組。</param>
        public FinaleMemoryBoard(int seed, int pairs = PairCount)
        {
            Pairs = pairs;
            artifacts = new int[Cards];
            clues = new bool[Cards];
            faceUp = new bool[Cards];
            matched = new bool[Cards];
            for (int i = 0; i < Cards; i++) { artifacts[i] = i / 2; clues[i] = i % 2 == 1; }
            var random = new Random(seed);
            for (int i = Cards - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                int value = artifacts[i]; artifacts[i] = artifacts[j]; artifacts[j] = value;
                bool clue = clues[i]; clues[i] = clues[j]; clues[j] = clue;
            }
        }

        public int Pairs { get; }
        public int Cards => Pairs * 2;
        public int ArtifactAt(int index) => artifacts[index];
        public bool IsClueCard(int index) => clues[index];
        public bool IsFaceUp(int index) => faceUp[index];
        public bool IsMatched(int index) => matched[index];
        public bool PairReady => second >= 0;
        public bool PairMatches => PairReady && artifacts[first] == artifacts[second];
        public int MatchedPairs { get; private set; }
        public bool IsComplete => MatchedPairs == Pairs;

        public bool TryReveal(int index)
        {
            if (index < 0 || index >= Cards || PairReady || faceUp[index] || IsComplete) return false;
            faceUp[index] = true;
            if (first < 0) first = index;
            else second = index;
            return true;
        }

        public bool ResolvePair()
        {
            if (!PairReady) return false;
            bool correct = PairMatches;
            if (correct)
            {
                matched[first] = matched[second] = true;
                MatchedPairs++;
            }
            else faceUp[first] = faceUp[second] = false;
            first = second = -1;
            return correct;
        }

        public void CancelPendingSelection()
        {
            for (int i = 0; i < Cards; i++) faceUp[i] = matched[i];
            first = second = -1;
        }
    }
}

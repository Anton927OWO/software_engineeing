using System;

namespace XunJiYiDa.Levels.Timeline.XR
{
    public sealed class TimelineXRRule
    {
        private readonly bool[] placed;

        public TimelineXRRule(int count) => placed = new bool[count > 0 ? count :
            throw new ArgumentOutOfRangeException(nameof(count))];

        public int Count { get; private set; }
        public bool Complete => Count == placed.Length;
        public bool IsPlaced(int slot) => placed[slot];

        public bool CanPlace(int card, int slot)
            => slot >= 0 && slot < placed.Length && card == slot && !placed[slot];

        public bool Place(int card, int slot)
        {
            if (!CanPlace(card, slot))
                return false;
            placed[slot] = true;
            Count++;
            return true;
        }
    }
}

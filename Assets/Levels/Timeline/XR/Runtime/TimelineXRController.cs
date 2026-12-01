using System;
using System.Linq;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEngine;
using XunJiYiDa.Levels.Shared.XR;

namespace XunJiYiDa.Levels.Timeline.XR
{
    public sealed class TimelineXRController : XRLevelController
    {
        [SerializeField] private XRGrabbable[] cards;
        [SerializeField] private XRSnapSocket[] slots;

        private TimelineXRRule rule;
        private string feedback;
        protected override LevelId Id => LevelId.Timeline;
        protected override string Instructions => "握住校史卡，放進正確的年代槽。\n配完五張卡即可通關。";
        protected override string Progress => $"已定位 {rule.Count}／{slots.Length}";
        protected override string Message => feedback;
        protected override string Knowledge => "宜大由 1926 年的農林學校，走到 2003 年的國立宜蘭大學。";

        protected override void Prepare()
        {
            rule = new TimelineXRRule(slots.Length);
            var positions = cards.Select(card => card.transform.localPosition).ToArray();
            var shuffled = Enumerable.Range(0, cards.Length).ToArray();
            for (var index = shuffled.Length - 1; index > 0; index--)
            {
                var other = UnityEngine.Random.Range(0, index + 1);
                (shuffled[index], shuffled[other]) = (shuffled[other], shuffled[index]);
            }
            if (shuffled.Length > 1 && !shuffled.Where((value, index) => value != index).Any())
                (shuffled[0], shuffled[1]) = (shuffled[1], shuffled[0]);

            for (var index = 0; index < cards.Length; index++)
            {
                cards[index].transform.localPosition = positions[shuffled[index]];
                cards[index].RecordHome();
            }

            for (var index = 0; index < slots.Length; index++)
            {
                var slot = index;
                slots[index].Validator = item => IsPlaying && rule.CanPlace(Array.IndexOf(cards, item), slot);
                slots[index].Accepted += (_, item) => Accept(item, slot);
                slots[index].Rejected += (_, item) => Reject(item);
            }

            feedback = "把校史卡放到對應的年份。";
        }

        protected override void SetPlayControls(bool enabled)
        {
            foreach (var card in cards)
                card.SetGrabEnabled(enabled);
            for (var index = 0; index < slots.Length; index++)
                slots[index].Socket.socketActive = enabled && !rule.IsPlaced(index);
        }

        private void Accept(XRGrabbable card, int slot)
        {
            if (!IsPlaying || !rule.Place(Array.IndexOf(cards, card), slot))
                return;

            feedback = TimelineHistory.Stages[slot].Feedback;
            Haptics.Play(card.LastHolder, HapticPreset.Correct);
            if (rule.Complete)
                CompleteLevel();
        }

        private void Reject(XRGrabbable card)
        {
            var index = Array.IndexOf(cards, card);
            if (!IsPlaying || index < 0)
                return;

            RecordMistake();
            feedback = $"線索｜{TimelineHistory.Stages[index].Clue}";
            Haptics.Play(card.LastHolder, HapticPreset.Wrong);
        }
    }
}

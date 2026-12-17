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
        private bool isFinished;
        protected override LevelId Id => LevelId.Timeline;
        protected override string Instructions => "用側鍵抓住校史卡，放進對應的年份。\n五張都放對就通關。";
        protected override string Progress => $"已定位 {rule.Count}／{slots.Length}";
        protected override string Message => feedback;
        protected override string Knowledge => rule.Complete ? null : $"還有 {slots.Length - rule.Count} 張校史卡沒放好。";

        // 最後一張放對後先停在說明，玩家按「查看文物」才結算並展示。
        protected override bool IsFinished => isFinished;
        protected override string RewardText => "圓形木器，正面刻著兩道同心圓折線紋。\n圓框與細緻雕紋，展現木器的工藝特色。";
        protected override bool IsClockRunning => !isFinished;
        protected override string NextLabel => isFinished ? "查看文物" : null;
        protected override void OnNext()
        {
            if (IsPlaying && isFinished)
                CompleteLevel();
        }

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
                slots[index].Rejected += (_, item) => Reject(item, slot);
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

            var stage = TimelineHistory.Stages[slot];
            feedback = $"{XRText.Correct($"放對了，{stage.Year} 年")}\n{XRText.BreakAtComma(stage.Change)}";
            Haptics.Play(card.LastHolder, HapticPreset.Correct);
            isFinished = rule.Complete;
        }

        private void Reject(XRGrabbable card, int slot)
        {
            var index = Array.IndexOf(cards, card);
            if (!IsPlaying || index < 0)
                return;

            RecordMistake();
            var stage = TimelineHistory.Stages[index];
            feedback = $"{XRText.Wrong($"「{stage.ShortName}」要再{(slot > index ? "早" : "晚")}一點")}\n{stage.Clue}";
            Haptics.Play(card.LastHolder, HapticPreset.Wrong);
        }
    }
}

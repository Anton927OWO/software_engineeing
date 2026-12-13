using NUnit.Framework;

namespace XunJiYiDa.Levels.Timeline.XR.Tests
{
    public sealed class TimelineXRRuleTests
    {
        [Test]
        public void WrongOrOutOfRangePlacementDoesNotFillASlot()
        {
            var rule = new TimelineXRRule(5);
            Assert.That(rule.Place(0, 1), Is.False);
            Assert.That(rule.Place(5, 5), Is.False);
            Assert.That(rule.Count, Is.Zero);
        }

        [Test]
        public void EachCorrectSlotCountsOnceAndAllFiveAreRequired()
        {
            var rule = new TimelineXRRule(5);
            Assert.That(rule.Place(2, 2), Is.True);
            Assert.That(rule.Place(2, 2), Is.False);
            Assert.That(rule.Count, Is.EqualTo(1));
            Assert.That(rule.Complete, Is.False);
            foreach (var slot in new[] { 4, 0, 3, 1 })
                Assert.That(rule.Place(slot, slot), Is.True);
            Assert.That(rule.Complete, Is.True);
        }
    }
}

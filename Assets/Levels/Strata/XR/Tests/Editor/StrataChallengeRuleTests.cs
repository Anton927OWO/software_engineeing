using System;
using System.Linq;
using NUnit.Framework;
namespace XunJiYiDa.Levels.Strata.XR.Tests
{
    public sealed class StrataChallengeRuleTests
    {
        static StrataChallengeRule Patterns(int seed = 1)
        {
            var rule = new StrataChallengeRule(60, seed); rule.Begin();
            for (int i = 0; i < 3; i++) rule.Place(i, i + 1);
            rule.Observe(true); return rule;
        }
        [Test] public void UnplacedDropUsesOriginalMistakeRuleOnlyDuringActivePlacement()
        {
            var r = new StrataChallengeRule();
            Assert.That(r.DropOutside(), Is.EqualTo(StrataAnswer.Ignored));
            r.Begin(); Assert.That(r.DropOutside(), Is.EqualTo(StrataAnswer.Wrong));
            Assert.That(r.LayerMistakes, Is.EqualTo(1));
            for (int i = 0; i < 3; i++) r.Place(i, i + 1);
            Assert.That(r.DropOutside(), Is.EqualTo(StrataAnswer.Ignored));
            r.Observe(true); Assert.That(r.DropOutside(), Is.EqualTo(StrataAnswer.Wrong));
            Assert.That(r.PatternMistakes, Is.EqualTo(1));
        }
        [TestCase(0)] [TestCase(-1)] [TestCase(double.NaN)] [TestCase(double.PositiveInfinity)]
        public void RejectsInvalidDuration(double seconds) => Assert.Throws<ArgumentOutOfRangeException>(() => new StrataChallengeRule(seconds));
        [Test] public void IntroductionDoesNotCountDownAndStartsOnce()
        { var r = new StrataChallengeRule(); r.Step(20); Assert.That(r.RemainingTime, Is.EqualTo(60)); Assert.IsTrue(r.Begin()); Assert.IsFalse(r.Begin()); }
        [Test] public void AllThreeLayersAreIndependentAndRequireObservation()
        {
            var r = new StrataChallengeRule(); r.Begin();
            Assert.That(r.Place(2,3), Is.EqualTo(StrataAnswer.Correct));
            Assert.That(r.Place(2,3), Is.EqualTo(StrataAnswer.Ignored));
            Assert.That(r.LayerCount, Is.EqualTo(1)); r.Place(0,1); Assert.That(r.Phase, Is.EqualTo(StrataPhase.Layers));
            r.Place(1,2); Assert.That(r.Phase, Is.EqualTo(StrataPhase.Observation)); Assert.That(r.Match(0), Is.EqualTo(StrataAnswer.Ignored));
            Assert.That(r.Observe(true), Is.EqualTo(StrataAnswer.Correct)); Assert.That(r.Phase, Is.EqualTo(StrataPhase.Patterns));
        }
        [TestCase(1)] [TestCase(2)] [TestCase(4)]
        public void WrongLayerIncludingSterileSoilCountsOneMistake(int layer)
        { var r = new StrataChallengeRule(); r.Begin(); Assert.That(r.Place(2,layer), Is.EqualTo(StrataAnswer.Wrong)); Assert.That(r.Mistakes, Is.EqualTo(1)); Assert.That(r.LayerCount, Is.Zero); }
        [Test] public void InvalidAndCompletedInputsAreIgnored()
        {
            var r = new StrataChallengeRule(); Assert.That(r.Place(0,1), Is.EqualTo(StrataAnswer.Ignored)); r.Begin();
            r.Place(-1,1); r.Place(0,0); r.Place(0,5); r.Match(0); r.Observe(false); Assert.That(r.Mistakes, Is.Zero);
            r.Place(0,1); r.Place(0,2); Assert.That(r.Mistakes, Is.Zero);
        }
        [Test] public void WrongObservationCanRetryWithoutAnExtraFailureCondition()
        { var r = new StrataChallengeRule(); r.Begin(); for(int i=0;i<3;i++)r.Place(i,i+1); for(int i=0;i<10;i++)r.Observe(false); Assert.That(r.Mistakes, Is.EqualTo(10)); Assert.IsFalse(r.HasEnded); r.Observe(true); Assert.That(r.Phase, Is.EqualTo(StrataPhase.Patterns)); }
        [Test] public void SharedTimeDoesNotResetAtEitherTransition()
        { var r = new StrataChallengeRule(); r.Begin(); r.Step(10); for(int i=0;i<3;i++)r.Place(i,i+1); r.Step(5); r.Observe(true); Assert.That(r.RemainingTime, Is.EqualTo(45)); r.Step(5); Assert.That(r.RemainingTime, Is.EqualTo(40)); }
        [Test] public void PatternMistakesDoNotAdvanceOrFail()
        { var r=Patterns(); for(int i=0;i<20;i++)Assert.That(r.Match((r.Question+1)%3),Is.EqualTo(StrataAnswer.Wrong)); Assert.That(r.PatternCount,Is.Zero); Assert.That(r.PatternMistakes,Is.EqualTo(20)); Assert.That(r.Phase,Is.EqualTo(StrataPhase.Patterns)); }
        [Test] public void CorrectPatternLocksInputAndShowsAllThreeExactlyOnce()
        {
            var r=Patterns(); var seen=new System.Collections.Generic.HashSet<int>();
            for(int i=0;i<3;i++)
            {
                int correct=r.Question; Assert.IsTrue(seen.Add(correct)); r.Match(correct); Assert.That(r.LastPattern,Is.EqualTo(correct));
                Assert.That(r.Match(correct),Is.EqualTo(StrataAnswer.Ignored));
                if(i<2) { Assert.That(r.Phase,Is.EqualTo(StrataPhase.PatternReveal)); r.Step(.91); }
            }
            Assert.That(r.Phase,Is.EqualTo(StrataPhase.Succeeded)); Assert.That(r.PatternCount,Is.EqualTo(3));
            double time=r.RemainingTime; r.Step(100); Assert.That(r.RemainingTime,Is.EqualTo(time));
        }
        [Test] public void QuestionAndOptionOrdersArePermutationsAndVaryBySeed()
        {
            var starts=new System.Collections.Generic.HashSet<int>(); var options=new System.Collections.Generic.HashSet<string>();
            for(int seed=0;seed<25;seed++) { var r=Patterns(seed); starts.Add(r.Question); var row=Enumerable.Range(0,3).Select(r.OptionAt).ToArray(); Assert.That(row.OrderBy(x=>x),Is.EqualTo(new[]{0,1,2})); options.Add(string.Join("",row)); }
            Assert.That(starts.Count,Is.EqualTo(3)); Assert.That(options.Count,Is.GreaterThan(1));
        }
        [Test] public void PauseFreezesTimeAndEveryInputAndResumesReveal()
        {
            var r=Patterns(); r.Match(r.Question); double time=r.RemainingTime; r.SetPaused(true); r.Step(100);
            Assert.That(r.RemainingTime,Is.EqualTo(time)); Assert.That(r.Match(0),Is.EqualTo(StrataAnswer.Ignored));
            Assert.That(r.Observe(false),Is.EqualTo(StrataAnswer.Ignored)); Assert.That(r.Place(0,4),Is.EqualTo(StrataAnswer.Ignored));
            r.SetPaused(false); Assert.That(r.Phase,Is.EqualTo(StrataPhase.PatternReveal)); r.Step(.91); Assert.That(r.Phase,Is.EqualTo(StrataPhase.Patterns));
        }
        [Test] public void DeadlineWinsBeforeAnyLaterInput()
        { var r=Patterns(); r.Step(60); Assert.That(r.Phase,Is.EqualTo(StrataPhase.TimedOut)); Assert.That(r.Match(r.Question),Is.EqualTo(StrataAnswer.Ignored)); Assert.That(r.RemainingTime,Is.Zero); }
        [Test] public void TimeoutAlsoRunsDuringCorrectAnswerReveal()
        { var r=Patterns(); r.Step(59.5); r.Match(r.Question); r.Step(.6); Assert.That(r.Phase,Is.EqualTo(StrataPhase.TimedOut)); Assert.That(r.PatternCount,Is.EqualTo(1)); }
        [Test] public void ResetRestoresEveryCounterAndIntroduction()
        { var r=Patterns(); r.Match((r.Question+1)%3); r.Match(r.Question); r.Step(70); r.Reset(); Assert.That(r.Phase,Is.EqualTo(StrataPhase.Ready)); Assert.That(r.RemainingTime,Is.EqualTo(60)); Assert.That(r.Mistakes+r.LayerCount+r.PatternCount,Is.Zero); Assert.IsFalse(r.IsPlaced(0)); }
        [Test] public void AbandonIsTerminalAndPreservesStatistics()
        { var r=Patterns(); r.Step(2); r.SetPaused(true); Assert.IsTrue(r.Abandon()); Assert.IsFalse(r.Abandon()); r.Step(100); Assert.That(r.RemainingTime,Is.EqualTo(58)); Assert.That(r.Phase,Is.EqualTo(StrataPhase.Abandoned)); }
        [TestCase(-1)] [TestCase(double.NaN)] [TestCase(double.PositiveInfinity)]
        public void RejectsInvalidStep(double seconds) => Assert.Throws<ArgumentOutOfRangeException>(()=>new StrataChallengeRule().Step(seconds));
        [Test] public void KnowledgePaginationPreservesAllCharactersAndFourLineBudget()
        {
            string original=new string('文',150)+"\nhttps://example.com/source"; var pages=StrataXRText.Pages(original);
            Assert.That(string.Join("",pages).Replace("\n",""),Is.EqualTo(original.Replace("\n","")));
            foreach(var page in pages)Assert.That(page.Split('\n').Length,Is.LessThanOrEqualTo(4));
        }
    }
}

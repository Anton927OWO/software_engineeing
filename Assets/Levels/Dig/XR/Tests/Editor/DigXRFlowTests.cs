using System;
using System.Linq;
using NUnit.Framework;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR.Tests
{
    public sealed class DigXRFlowTests
    {
        GameObject root;
        DigXRController controller;
        DigXRFlow flow;
        DigXRKnowledgeCatalog content;
        int exits;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Dig 整合測試");
            content = ScriptableObject.CreateInstance<DigXRKnowledgeCatalog>();
            content.Configure(new DigXRKnowledgeEntry("gold", "金箔片", "知識甲", "來源甲"),
                new DigXRKnowledgeEntry("agate", "瑪瑙珠", "知識乙", "來源乙"),
                new DigXRKnowledgeEntry("pottery", "陶片", "知識丙", "來源丙"));
            exits = 0;
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(content);
            if (LevelSession.IsActive)
            {
                if (!LevelSession.HasReported) LevelSession.Report(new LevelResult { Cleared = false });
                LevelSession.Exit();
            }
        }

        void Build(LevelSession.ExitHandler onExit = null, bool standalone = true)
        {
            LevelSession.Begin(new LevelContext(LevelCatalog.Get(LevelId.Dig), isTestRun: standalone),
                (result, score) => { exits++; onExit?.Invoke(result, score); });
            controller = root.AddComponent<DigXRController>();
            var surfaces = new DigXRBrushSurface[3];
            for (int i = 0; i < 3; i++)
            {
                var zone = new GameObject("土區 " + i); zone.transform.SetParent(root.transform);
                surfaces[i] = zone.AddComponent<DigXRBrushSurface>();
                surfaces[i].ConfigureGrid(10, 1, 1, .1f, DigSoilGridTests.All(10));
            }
            controller.Initialize(surfaces, new DigBrushSettings(removalPerSecond: .01, fastSpeed: .1,
                warningAfter: .1, damageAfter: .2, firstSeenProtection: 0, damageCooldown: 0,
                speedWindow: .1, firstVisibleOpacity: .5, firstVisibleSamples: 1, artifactHitScale: 1));
            var brushObject = new GameObject("刷子"); brushObject.transform.SetParent(root.transform);
            var brush = brushObject.AddComponent<XRGrabbable>();
            flow = root.AddComponent<DigXRFlow>();
            flow.Initialize(controller, brush, content);
        }

        void Complete()
        {
            for (int i = 0; i < 3; i++) controller.Rule.GetGrid(i).Brush(-.46, 0, .16, 0, .02, 1);
            controller.AdvancePhysics(.1);
        }

        void Brush(int step)
        {
            controller.RecordContact(0, new DigBrushSample(step % 2 == 0 ? -.46 : -.44, 0, .01, 0), null);
            controller.AdvancePhysics(.1);
        }

        [Test]
        public void SuccessUsesSharedScore_AndFreezesDetailsUntilContinue()
        {
            Build();
            Assert.IsFalse(flow.CanContinue);
            Assert.IsFalse(flow.CanRetry);
            Assert.IsTrue(flow.BeginPlay());
            Assert.IsFalse(flow.BeginPlay());
            Complete();
            Assert.IsTrue(flow.Result.Cleared);
            Assert.That(flow.Result.Score.ClearBonus, Is.EqualTo(1000));
            Assert.That(flow.Result.Score.TimeBonus, Is.GreaterThan(0));
            Assert.That(flow.Result.Score.Total, Is.EqualTo(LevelSession.Score.Total));
            Assert.That(flow.Result.Reward, Is.EqualTo(ArtifactId.GoldFoil));
            Assert.IsTrue(flow.CanContinue);
            Assert.IsTrue(flow.CanRetry);
            int score = flow.Result.Score.Total;
            controller.AdvancePhysics(10);
            Assert.That(flow.Result.Score.Total, Is.EqualTo(score));
            Assert.That(exits, Is.Zero);
            Assert.IsTrue(flow.Continue());
            Assert.IsFalse(flow.Continue());
            Assert.IsFalse(flow.Retry());
            Assert.That(exits, Is.EqualTo(1));
            Assert.That(flow.Result.Score.Total, Is.EqualTo(score));
        }

        [Test]
        public void DamageFailure_ReportsPenaltyWithoutAwardingClearOrTimeBonus()
        {
            Build(); flow.BeginPlay();
            controller.Rule.GetGrid(0).Brush(-.46, 0, -.44, 0, .01, .5);
            controller.AdvancePhysics(.01);
            for (int i = 0; i < 30 && !controller.Rule.HasEnded; i++) Brush(i);
            Assert.That(flow.Result.State, Is.EqualTo(DigChallengeState.DamagedOut));
            Assert.That(flow.Result.DamageCount, Is.EqualTo(3));
            Assert.That(flow.Result.Score.ClearBonus, Is.Zero);
            Assert.That(flow.Result.Score.TimeBonus, Is.Zero);
            Assert.That(flow.Result.Score.MistakePenalty, Is.EqualTo(150));
            Assert.That(flow.Result.Score.Total, Is.Zero);
            Assert.IsTrue(flow.Continue());
            Assert.That(exits, Is.EqualTo(1));
        }

        [Test]
        public void TimeoutAndPausedLeave_UseFailureResultAndPreserveRewardContract()
        {
            Build(); flow.BeginPlay();
            Assert.IsTrue(flow.SetPaused(true));
            double remaining = controller.Rule.RemainingTime;
            controller.AdvancePhysics(50);
            Assert.That(controller.Rule.RemainingTime, Is.EqualTo(remaining));
            Assert.IsFalse(flow.Continue());
            Assert.IsTrue(flow.CanRetry);
            Assert.IsTrue(flow.SetPaused(false));
            controller.AdvancePhysics(60);
            Assert.That(flow.Result.State, Is.EqualTo(DigChallengeState.TimedOut));
            Assert.That(flow.Result.Score.Total, Is.Zero);
            Assert.That(flow.Result.Reward, Is.EqualTo(ArtifactId.GoldFoil));
        }

        [Test]
        public void PausedLeave_ReportsFailureBeforeExitExactlyOnce()
        {
            Build((result, score) => Assert.IsFalse(result.Cleared));
            Assert.IsFalse(flow.AbandonAndContinue());
            flow.BeginPlay(); controller.AdvancePhysics(.2); flow.SetPaused(true);
            double remaining = controller.Rule.RemainingTime;
            Assert.IsTrue(flow.AbandonAndContinue());
            Assert.That(flow.Result.State, Is.EqualTo(DigChallengeState.Abandoned));
            Assert.That(flow.Result.RemainingTime, Is.EqualTo(remaining));
            Assert.IsFalse(flow.AbandonAndContinue());
            Assert.That(exits, Is.EqualTo(1));
        }

        [Test]
        public void BootStyleCallback_RecordsOnlyOnContinue_AndCollectsOneReward()
        {
            var run = new GameRun(false, new System.Random(1), id => id == LevelId.Prologue || id == LevelId.Dig);
            LevelSession.Begin(new LevelContext(LevelCatalog.Get(LevelId.Prologue)), (result, score) => run.Complete(result, score));
            LevelSession.Report(new LevelResult { Cleared = true });
            LevelSession.Exit();
            Build((result, score) => run.Complete(result, score), standalone: false);
            flow.BeginPlay(); Complete();
            Assert.IsNull(run.FindRecord(LevelId.Dig));
            Assert.IsFalse(flow.Result.IsTestRun);
            flow.Continue();
            Assert.IsNotNull(run.FindRecord(LevelId.Dig));
            Assert.That(run.TotalScore, Is.EqualTo(flow.Result.Score.Total));
            Assert.That(run.CollectedArtifacts.Count, Is.EqualTo(1));
            Assert.That(run.CollectedArtifacts[0], Is.EqualTo(ArtifactId.GoldFoil));
        }

        [Test]
        public void OldControllerCannotReportIntoANewerSession()
        {
            Build();
            LevelSession.Report(new LevelResult { Cleared = false }); LevelSession.Exit();
            LevelSession.Begin(new LevelContext(LevelCatalog.Get(LevelId.Dig)), null);
            Assert.IsFalse(flow.BeginPlay());
            controller.BeginChallenge(); Complete();
            Assert.IsFalse(LevelSession.HasReported);
        }

        [Test]
        public void KnowledgeAndScorePages_KeepContentAndFourLineBudget()
        {
            string body = "一\r\n二\r\n三\r\n四\r\n五\n六";
            var pages = DigXRText.Pages(body);
            Assert.That(pages.Length, Is.EqualTo(2));
            foreach (var page in pages) Assert.That(page.Split('\n').Length, Is.LessThanOrEqualTo(4));
            Assert.That(string.Join("\n", pages), Is.EqualTo(body.Replace("\r\n", "\n")));
            string longBody = new string('文', 90);
            var wrapped = DigXRText.Pages(longBody);
            Assert.That(string.Concat(wrapped).Replace("\n", ""), Is.EqualTo(longBody));
            foreach (string page in wrapped)
            {
                Assert.That(page.Split('\n').Length, Is.LessThanOrEqualTo(4));
                Assert.IsTrue(page.Split('\n').All(line => line.Length <= 20));
            }
            var details = DigXRText.ScoreDetails(new ScoreBreakdown(true, 1000, 0, 200, 50));
            Assert.That(details, Does.Contain("1000").And.Contain("200").And.Contain("−50").And.Contain("1150"));
            Assert.That(details.Split('\n').Length, Is.EqualTo(4));
            Assert.Throws<ArgumentException>(() => content.Configure(new DigXRKnowledgeEntry("same", "甲", "甲", ""),
                new DigXRKnowledgeEntry("same", "乙", "乙", ""), new DigXRKnowledgeEntry("third", "丙", "丙", "")));
        }
    }
}

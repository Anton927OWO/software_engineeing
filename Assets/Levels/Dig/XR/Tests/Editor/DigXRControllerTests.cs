using System;
using NUnit.Framework;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR.Tests
{
    public sealed class DigXRControllerTests
    {
        GameObject root;
        DigXRController controller;
        DigXRBrushSurface[] surfaces;
        BrushTool brush;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Dig 規則測試");
            controller = root.AddComponent<DigXRController>();
            surfaces = new DigXRBrushSurface[3];
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject("土區 " + i);
                go.transform.SetParent(root.transform);
                surfaces[i] = go.AddComponent<DigXRBrushSurface>();
                surfaces[i].ConfigureGrid(10, 1, 1, 0.1f, DigSoilGridTests.All(10));
            }
            var brushObject = new GameObject("刷子");
            brushObject.transform.SetParent(root.transform);
            brush = brushObject.AddComponent<BrushTool>();
        }

        [TearDown]
        public void TearDown()
        {
            if (LevelSession.IsActive)
            {
                if (!LevelSession.HasReported) LevelSession.Report(new LevelResult { Cleared = false });
                LevelSession.Exit();
            }
            UnityEngine.Object.DestroyImmediate(root);
        }

        void Contact(float x)
        {
            brush.transform.position = new Vector3(x, 0, 0);
            var contact = new BrushContact(brush.transform.position, Vector3.zero, 0, null, brush);
            surfaces[0].OnBrush(in contact);
        }

        void Tick() => controller.AdvancePhysics(Time.fixedDeltaTime);

        [Test]
        public void SurfaceConsumesCommonBrushContact_OnlyOncePerPhysicsStep()
        {
            controller.Initialize(surfaces);
            controller.BeginChallenge();
            Contact(-0.45f); Tick();
            Contact(-0.44f);
            Contact(-0.35f); // 同步驟的第二份接觸不得再清一次或另算時間。
            Tick();
            Assert.That(controller.Rule.GetGrid(0).GetSoil(0), Is.LessThan(1));
            Assert.That(controller.Rule.GetGrid(0).GetSoil(1), Is.EqualTo(1));
            Assert.That(controller.Rule.GetGrid(1).GetSoil(0), Is.EqualTo(1));
            double soil = controller.Rule.GetGrid(0).GetSoil(0);
            Tick(); // 沒收到新接觸，不能重複使用上一個樣本。
            Assert.That(controller.Rule.GetGrid(0).GetSoil(0), Is.EqualTo(soil));
        }

        [Test]
        public void PausingAndDisabling_ClearQueuedContact()
        {
            controller.Initialize(surfaces); controller.BeginChallenge();
            Contact(-0.45f); Tick();
            Contact(-0.44f);
            controller.SetPaused(true); Tick();
            Assert.That(controller.Rule.GetGrid(0).GetSoil(0), Is.EqualTo(1));
            controller.SetPaused(false); Contact(-0.35f); Tick();
            Assert.That(controller.Rule.GetGrid(0).GetSoil(0), Is.EqualTo(1));
            controller.enabled = false;
            // EditMode 不自動派送一般 MonoBehaviour 的生命週期，直接驗證相同入口。
            controller.OnDisable();
            Assert.That(controller.Rule.State, Is.EqualTo(DigChallengeState.Paused));
            controller.enabled = true;
            Assert.That(controller.Rule.State, Is.EqualTo(DigChallengeState.Paused));
            controller.ResetChallenge();
            Assert.That(controller.Rule.State, Is.EqualTo(DigChallengeState.Ready));
        }

        [Test]
        public void TimeoutReportsSessionOnce_UsingSessionDurationAndMistakes()
        {
            LevelSession.Begin(new LevelContext(LevelCatalog.Get(LevelId.Dig), timeLimitOverride: 0.01f), null);
            controller.Initialize(surfaces); controller.BeginChallenge();
            int finishes = 0;
            controller.Finished += _ => finishes++;
            Tick(); Tick();
            Assert.That(finishes, Is.EqualTo(1));
            Assert.IsTrue(LevelSession.HasReported);
            Assert.IsFalse(LevelSession.Result.Cleared);
            Assert.That(LevelSession.Result.RemainingTime, Is.Zero);
            Assert.That(LevelSession.Result.Mistakes, Is.Zero);
            Assert.Throws<InvalidOperationException>(() => controller.ResetChallenge());
        }

        [Test]
        public void WrongSessionOrDuplicateZone_IsRejected()
        {
            Assert.Throws<ArgumentException>(() => controller.Initialize(new[] { surfaces[0], surfaces[0], surfaces[2] }));
            LevelSession.Begin(new LevelContext(LevelCatalog.Get(LevelId.Strata)), null);
            Assert.Throws<InvalidOperationException>(() => controller.Initialize(surfaces));
        }

        [Test]
        public void SharedSurfaceCannotPartiallyInitializeAnotherController()
        {
            controller.Initialize(surfaces);
            var other = root.AddComponent<DigXRController>();
            Assert.Throws<InvalidOperationException>(() => other.Initialize(surfaces));
            Assert.IsNull(other.Rule);
            Assert.AreSame(controller.Rule.GetGrid(0), surfaces[0].Grid);
        }

        [Test]
        public void SuccessReportsSessionOnce_AfterAllThreeArtifactsComplete()
        {
            LevelSession.Begin(new LevelContext(LevelCatalog.Get(LevelId.Dig)), null);
            controller.Initialize(surfaces); controller.BeginChallenge();
            int finishes = 0;
            controller.Finished += _ => finishes++;
            for (int i = 0; i < 3; i++) controller.Rule.GetGrid(i).Brush(-0.46, 0, 0.16, 0, 0.02, 1);
            Tick(); Tick();
            Assert.IsTrue(LevelSession.HasReported);
            Assert.IsTrue(LevelSession.Result.Cleared);
            Assert.That(LevelSession.Result.RemainingTime, Is.GreaterThan(0));
            Assert.That(finishes, Is.EqualTo(1));
        }
    }
}

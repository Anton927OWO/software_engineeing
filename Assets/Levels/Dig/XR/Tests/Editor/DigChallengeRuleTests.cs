using System;
using NUnit.Framework;

namespace XunJiYiDa.Levels.Dig.XR.Tests
{
    public sealed class DigChallengeRuleTests
    {
        static DigChallengeRule Create(DigBrushSettings settings = null, double duration = 60)
        {
            return new DigChallengeRule(new[] { Grid(), Grid(), Grid() }, duration, settings);
        }

        static DigSoilGrid Grid() => new DigSoilGrid(10, 1, 1, 0.1, DigSoilGridTests.All(10));

        static void Stroke(DigChallengeRule rule, int zone, double x, double dt = 0.1, double depth = 0, int toolId = 1, double radius = 0.01)
        {
            var samples = new DigBrushSample[3];
            samples[zone] = new DigBrushSample(x, 0, radius, depth, toolId);
            rule.Step(dt, samples);
        }

        static void PrimeVisible(DigChallengeRule rule, int zone = 0)
        {
            // 只露出一格，讓後續持續刷動不會提早達成 70%。
            rule.GetGrid(zone).Brush(-0.46, 0, -0.44, 0, 0.01, 0.5);
            rule.Step(0.01);
            Assert.IsTrue(rule.IsFirstSeen(zone));
        }

        static void Fast(DigChallengeRule rule, int count, int zone = 0, double depth = 0, int start = 0)
        {
            for (int i = 0; i < count; i++) Stroke(rule, zone, (i + start) % 2 == 0 ? -0.46 : -0.44, 0.1, depth);
        }

        static DigBrushSettings DangerSettings(double protection = 0, double cooldown = 0.5) =>
            new DigBrushSettings(removalPerSecond: 0.01, fastSpeed: 0.1,
                warningAfter: 0.15, damageAfter: 0.4, firstSeenProtection: protection, damageCooldown: cooldown,
                speedWindow: .1, firstVisibleOpacity: .5, firstVisibleSamples: 1, artifactHitScale: 1);

        [Test]
        public void ReadyPauseAndTerminalStates_DoNotAdvanceOrClean()
        {
            var rule = Create();
            Stroke(rule, 0, 0);
            Assert.That(rule.RemainingTime, Is.EqualTo(60));
            rule.Begin();
            rule.SetPaused(true);
            Stroke(rule, 0, 0.1, 10);
            Assert.That(rule.RemainingTime, Is.EqualTo(60));
            Assert.That(rule.GetGrid(0).GetSoil(5), Is.EqualTo(1));
            rule.SetPaused(false);
            rule.Step(60);
            Assert.That(rule.State, Is.EqualTo(DigChallengeState.TimedOut));
            rule.Step(1);
            rule.Begin();
            Assert.That(rule.State, Is.EqualTo(DigChallengeState.TimedOut));
            Assert.That(rule.RemainingTime, Is.Zero);
        }

        [Test]
        public void EachArtifactNeedsSeventyPercent_ThenPreservesRemainingCoverLikeOriginal()
        {
            var rule = Create(new DigBrushSettings(removalPerSecond: 20, maxStrokeDistance: 2));
            rule.Begin();
            for (int zone = 0; zone < 3; zone++)
            {
                Stroke(rule, zone, -0.45);
                Stroke(rule, zone, 0.05, 1, radius: 0.02); // 六格 = 60%。
                Assert.That(rule.GetGrid(zone).RevealedRatio, Is.EqualTo(0.6));
                Assert.IsFalse(rule.IsCompleted(zone));
                Stroke(rule, zone, 0.15, 1, radius: 0.02); // 七格 = 70%。
                Assert.IsTrue(rule.IsCompleted(zone));
                Assert.That(rule.GetGrid(zone).RevealedRatio, Is.EqualTo(.7));
                Assert.That(rule.FoundCount, Is.EqualTo(zone + 1));
                Assert.That(rule.GetFeedback(zone) & DigBrushFeedback.Completed, Is.Not.Zero);
                if (zone < 2) Assert.That(rule.State, Is.EqualTo(DigChallengeState.Playing));
            }
            Assert.That(rule.State, Is.EqualTo(DigChallengeState.Succeeded));
            double time = rule.RemainingTime;
            rule.Step(5);
            Assert.That(rule.RemainingTime, Is.EqualTo(time));
        }

        [Test]
        public void StationaryContact_DoesNotCleanOrDamage()
        {
            var rule = Create(DangerSettings()); rule.Begin(); PrimeVisible(rule);
            for (int i = 0; i < 20; i++) Stroke(rule, 0, -0.45);
            Assert.That(rule.GetGrid(0).GetSoil(0), Is.EqualTo(0.5));
            Assert.That(rule.DamageCount, Is.Zero);
        }

        [Test]
        public void BrushLoopSignal_RequiresContinuousSurfaceMotion_AndStopsOnPause()
        {
            var rule = Create(); rule.Begin();
            Stroke(rule, 0, -.45);
            Assert.IsFalse(rule.IsBrushing(0));
            Stroke(rule, 0, -.44);
            Assert.IsTrue(rule.IsBrushing(0));
            Stroke(rule, 0, -.44);
            Assert.IsFalse(rule.IsBrushing(0));
            Stroke(rule, 0, -.43);
            rule.SetPaused(true);
            Assert.IsFalse(rule.IsBrushing(0));
            rule.SetPaused(false);
            Stroke(rule, 0, 2);
            Stroke(rule, 0, 2.01);
            Assert.IsFalse(rule.IsBrushing(0));
        }

        [Test]
        public void RecontactToolChangeTeleportAndPause_DoNotSweepAcrossSoil()
        {
            var rule = Create(); rule.Begin();
            Stroke(rule, 0, -0.45);
            rule.Step(0.1);
            Stroke(rule, 0, 0.45);
            Stroke(rule, 0, -0.45, toolId: 2);
            Stroke(rule, 0, 0.45, toolId: 2); // 超出連續筆劃距離。
            rule.SetPaused(true); rule.SetPaused(false);
            Stroke(rule, 0, 0.35, toolId: 2);
            for (int i = 0; i < 10; i++) Assert.That(rule.GetGrid(0).GetSoil(i), Is.EqualTo(1));
        }

        [Test]
        public void FirstSeenProtection_ExcludesProtectedPartOfStep()
        {
            var rule = Create(DangerSettings(protection: 0.35)); rule.Begin(); PrimeVisible(rule);
            Fast(rule, 4);
            Assert.That(rule.GetDanger(0), Is.EqualTo(0.05).Within(1e-8));
            Assert.IsFalse(rule.IsWarning(0));
            Assert.That(rule.DamageCount, Is.Zero);
        }

        [Test]
        public void FastBrushing_WarnsBeforeDamage_AndCooldownPreventsRepeatedDamage()
        {
            var rule = Create(DangerSettings()); rule.Begin(); PrimeVisible(rule);
            Fast(rule, 3);
            Assert.IsTrue(rule.IsWarning(0));
            Assert.That(rule.GetFeedback(0) & DigBrushFeedback.Warning, Is.Not.Zero);
            Assert.That(rule.DamageCount, Is.Zero);
            Fast(rule, 2, start: 3);
            Assert.That(rule.DamageCount, Is.EqualTo(1));
            Assert.That(rule.GetDanger(0), Is.Zero);
            Fast(rule, 4, start: 5);
            Assert.That(rule.DamageCount, Is.EqualTo(1));
        }

        [Test]
        public void LargeStep_Matches2DThresholdWithoutAnExtraWarningFrame()
        {
            // 降低快刷門檻，讓較長步驟仍是高速。
            var slowThreshold = new DigBrushSettings(removalPerSecond: 0.01, fastSpeed: 0.001,
                warningAfter: 0.1, damageAfter: 0.2, firstSeenProtection: 0, firstVisibleOpacity: .5, firstVisibleSamples: 1, artifactHitScale: 1);
            var rule = Create(slowThreshold); rule.Begin(); PrimeVisible(rule);
            Stroke(rule, 0, -0.46);
            Stroke(rule, 0, -0.44, 1);
            Assert.That(rule.DamageCount, Is.EqualTo(1));
            Assert.That(rule.GetFeedback(0) & DigBrushFeedback.Warning, Is.Not.Zero);
            Assert.That(rule.GetFeedback(0) & DigBrushFeedback.Damage, Is.Not.Zero);
            Assert.That(rule.GetDanger(0), Is.Zero);
        }

        [Test]
        public void LeavingOrSlowing_DecaysDanger_AndZonesDoNotInheritIt()
        {
            var rule = Create(DangerSettings()); rule.Begin(); PrimeVisible(rule);
            Fast(rule, 3);
            double before = rule.GetDanger(0);
            Stroke(rule, 0, -0.46); // 停留原位。
            Assert.That(rule.GetDanger(0), Is.LessThan(before));
            rule.Step(0.2);
            Assert.That(rule.GetDanger(0), Is.EqualTo(.05).Within(1e-8), "原場景危險值每秒衰退 0.5。");
            rule.Step(.11);
            Assert.That(rule.GetDanger(0), Is.Zero);
            Stroke(rule, 1, -0.45);
            Assert.That(rule.GetDanger(1), Is.Zero);
        }

        [Test]
        public void FastBrushingBeforeDiscovery_AndOutsideArtifactMask_IsSafe()
        {
            var rule = Create(DangerSettings()); rule.Begin();
            Fast(rule, 15);
            Assert.IsFalse(rule.IsFirstSeen(0));
            Assert.That(rule.DamageCount, Is.Zero);
            var mask = new bool[10]; mask[0] = true;
            rule = new DigChallengeRule(new[] { new DigSoilGrid(10, 1, 1, 0.1, mask), Grid(), Grid() }, settings: DangerSettings());
            rule.Begin(); PrimeVisible(rule);
            for (int i = 0; i < 15; i++) Stroke(rule, 0, i % 2 == 0 ? 0.44 : 0.46);
            Assert.That(rule.GetDanger(0), Is.Zero);
        }

        [Test]
        public void DeepContact_RemindsOnEntry_ButDoesNotDamageByItself()
        {
            var rule = Create(DangerSettings()); rule.Begin(); PrimeVisible(rule);
            Stroke(rule, 0, -0.45, depth: 0.1);
            Assert.That(rule.GetFeedback(0) & DigBrushFeedback.Deep, Is.Not.Zero);
            Stroke(rule, 0, -0.45, depth: 0.1);
            Assert.That(rule.GetFeedback(0) & DigBrushFeedback.Deep, Is.EqualTo(DigBrushFeedback.None));
            Assert.IsTrue(rule.IsDeep(0));
            for (int i = 0; i < 20; i++) Stroke(rule, 0, -0.45, depth: 0.1);
            Assert.That(rule.DamageCount, Is.Zero);
            rule.Step(0.1);
            Assert.IsFalse(rule.IsDeep(0));
        }

        [Test]
        public void ThreeDamageEvents_FailAndResetRestoresEverything()
        {
            var rule = Create(DangerSettings()); rule.Begin(); PrimeVisible(rule);
            for (int i = 0; i < 200 && !rule.HasEnded; i++)
                Stroke(rule, 0, i % 2 == 0 ? -0.46 : -0.44);
            Assert.That(rule.State, Is.EqualTo(DigChallengeState.DamagedOut));
            Assert.That(rule.DamageCount, Is.EqualTo(3));
            double time = rule.RemainingTime;
            Fast(rule, 5);
            Assert.That(rule.DamageCount, Is.EqualTo(3));
            Assert.That(rule.RemainingTime, Is.EqualTo(time));
            rule.Reset();
            Assert.That(rule.State, Is.EqualTo(DigChallengeState.Ready));
            Assert.That(rule.RemainingTime, Is.EqualTo(60));
            Assert.That(rule.DamageCount, Is.Zero);
            Assert.That(rule.FoundCount, Is.Zero);
            Assert.IsFalse(rule.IsFirstSeen(0));
            Assert.IsFalse(rule.IsCompleted(0));
            Assert.IsFalse(rule.IsDeep(0));
            Assert.That(rule.GetDanger(0), Is.Zero);
            Assert.That(rule.GetGrid(0).GetSoil(0), Is.EqualTo(1));
            rule.Begin(); Assert.That(rule.State, Is.EqualTo(DigChallengeState.Playing));
        }

        [Test]
        public void Pause_FreezesProtectionAndTime()
        {
            var rule = Create(DangerSettings(protection: 0.5)); rule.Begin(); PrimeVisible(rule);
            Fast(rule, 2);
            double time = rule.RemainingTime, danger = rule.GetDanger(0);
            rule.SetPaused(true);
            Fast(rule, 20);
            Assert.That(rule.RemainingTime, Is.EqualTo(time));
            Assert.That(rule.GetDanger(0), Is.EqualTo(danger));
            rule.SetPaused(false);
            Fast(rule, 2);
            Assert.That(rule.GetDanger(0), Is.Zero);
        }

        [Test]
        public void Pause_FreezesNonzeroDangerAndDamageCooldown()
        {
            var rule = Create(DangerSettings()); rule.Begin(); PrimeVisible(rule);
            Fast(rule, 3);
            double danger = rule.GetDanger(0), time = rule.RemainingTime;
            Assert.That(danger, Is.GreaterThan(0));
            rule.SetPaused(true); rule.Step(30); rule.SetPaused(false);
            Assert.That(rule.GetDanger(0), Is.EqualTo(danger));
            Assert.That(rule.RemainingTime, Is.EqualTo(time));
            // 恢復後先重新起筆，再持續刷到一次損傷。
            int step = 0;
            while (rule.DamageCount == 0 && step < 20)
            {
                Stroke(rule, 0, step++ % 2 == 0 ? -0.46 : -0.44);
            }
            Assert.That(rule.DamageCount, Is.EqualTo(1));
            rule.SetPaused(true); rule.Step(30); rule.SetPaused(false);
            Fast(rule, 4); // 0.4秒仍在冷卻內。
            Assert.That(rule.DamageCount, Is.EqualTo(1));
            Assert.That(rule.GetDanger(0), Is.EqualTo(0).Within(1e-8));
            Fast(rule, 1, start: 4); // 2D的 < cooldown 判定：到0.5秒當步恢復累積。
            Assert.That(rule.DamageCount, Is.EqualTo(1));
            Assert.That(rule.GetDanger(0), Is.EqualTo(.1).Within(1e-8));
        }

        [Test]
        public void CompletedArtifact_CannotAccumulateDangerOrDeepReminder()
        {
            var rule = Create(DangerSettings()); rule.Begin();
            rule.GetGrid(0).Brush(-0.46, 0, 0.16, 0, 0.02, 1);
            rule.Step(0.1);
            Assert.IsTrue(rule.IsCompleted(0));
            Fast(rule, 20, depth: 0.1);
            Assert.That(rule.DamageCount, Is.Zero);
            Assert.That(rule.GetDanger(0), Is.Zero);
            Assert.IsFalse(rule.IsDeep(0));
            Assert.That(rule.FoundCount, Is.EqualTo(1));
        }

        [Test]
        public void DeadlineWinsOverFinalStroke()
        {
            var rule = Create(new DigBrushSettings(removalPerSecond: 100), duration: 0.2);
            rule.Begin();
            Stroke(rule, 0, -0.45);
            Stroke(rule, 0, -0.44);
            Assert.That(rule.State, Is.EqualTo(DigChallengeState.TimedOut));
            Assert.That(rule.GetGrid(0).GetSoil(0), Is.EqualTo(1));
        }

        [Test]
        public void InvalidConfigurationAndNonFiniteInput_AreRejected()
        {
            Assert.Throws<ArgumentException>(() => new DigBrushSettings(warningAfter: 1, damageAfter: 0.5));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DigBrushSettings(fastSpeed: double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DigBrushSample(0, 0, 0.01, double.NaN));
            var grid = Grid();
            Assert.Throws<ArgumentException>(() => new DigChallengeRule(new[] { grid, grid, grid }));
            Assert.Throws<ArgumentException>(() => new DigChallengeRule(new[] { grid }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Create().Step(double.PositiveInfinity));
            Assert.Throws<ArgumentException>(() => Create().Step(0.1, new DigBrushSample[2]));
        }
    }
}

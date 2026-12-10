using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR.Tests
{
    public sealed class DigMRParityTests
    {
        [Test]
        public void ProductionDefaults_MatchOriginalSceneInsteadOfScriptInitializers()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Levels/Dig/L_Dig.unity");
            try
            {
                var behaviours = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
                var manager = new SerializedObject(behaviours.Single(item => item.GetType().Name == "DigManager"));
                var brush = new SerializedObject(behaviours.Single(item => item.GetType().Name == "SoilBrush"));
                var settings = new DigBrushSettings();
                Assert.That(settings.RemovalPerSecond, Is.EqualTo(brush.FindProperty("soilRemovalPerSecond").floatValue));
                Assert.That(settings.FastRemovalEfficiency, Is.EqualTo(brush.FindProperty("fastArtifactRemovalEfficiency").floatValue).Within(1e-7));
                Assert.That(settings.SpeedWindow, Is.EqualTo(brush.FindProperty("speedWindow").floatValue));
                Assert.That(settings.FirstSeenProtection, Is.EqualTo(manager.FindProperty("firstSightProtectionDuration").floatValue).Within(1e-7));
                Assert.That(settings.FirstVisibleOpacity, Is.EqualTo(manager.FindProperty("firstVisibleOpacity").floatValue).Within(1e-7));
                Assert.That(settings.FirstVisibleSamples, Is.EqualTo(manager.FindProperty("firstVisibleSamples").intValue));
                Assert.That(settings.DamageCooldown, Is.EqualTo(manager.FindProperty("damageCooldown").floatValue));
                Assert.That(settings.DamageAfter, Is.EqualTo(manager.FindProperty("damageThreshold").floatValue).Within(1e-7));
                Assert.That(settings.WarningAfter, Is.EqualTo(manager.FindProperty("warningThreshold").floatValue).Within(1e-7));
                Assert.That(settings.DangerDecay, Is.EqualTo(manager.FindProperty("dangerDecay").floatValue));
                Assert.That(settings.FastSpeed, Is.EqualTo(manager.FindProperty("highSpeedThreshold").floatValue * .9 / 1300));
                Assert.That(settings.LowSpeed, Is.EqualTo(manager.FindProperty("lowSpeedThreshold").floatValue * .9 / 1300).Within(1e-9));
                Assert.That(settings.SafeSpeed, Is.EqualTo(manager.FindProperty("safeInstantSpeed").floatValue * .9 / 1300).Within(1e-9));
                Assert.That(settings.ArtifactHitScale, Is.EqualTo(manager.FindProperty("artifactHitScale").floatValue).Within(1e-7));
                Assert.That(settings.BrushMotionTimeout, Is.EqualTo(manager.FindProperty("brushMotionTimeout").floatValue).Within(1e-7));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void SpeedHysteresis_KeepsExitBand_AndImmediatelyStopsAtSafeInstantSpeed()
        {
            var settings = new DigBrushSettings();
            var motion = new DigBrushMotion();
            double time = 0;
            for (int i = 0; i < 30; i++) motion.Step(time += .01, .01, .01, true, settings);
            Assert.IsTrue(motion.Fast);
            for (int i = 0; i < 30; i++) motion.Step(time += .01, .01, .0055, true, settings);
            Assert.That(motion.AverageSpeed, Is.EqualTo(.55).Within(1e-8));
            Assert.IsTrue(motion.Fast, "平均速度在低／高門檻間應保留快刷狀態。");
            motion.Step(time += .01, .01, .001, true, settings);
            Assert.IsFalse(motion.Fast, "瞬間放慢必須立即安全，不能等待平均窗清空。");
        }

        [Test]
        public void DamageEndsFastState_AndRequiresHighThresholdToReenter()
        {
            var settings = new DigBrushSettings(); var motion = new DigBrushMotion(); double t = 0;
            for (int i = 0; i < 30; i++) motion.Step(t += .01, .01, .01, true, settings);
            for (int i = 0; i < 30; i++) motion.Step(t += .01, .01, .0055, true, settings);
            Assert.IsTrue(motion.Fast);
            motion.EndFastStroke();
            motion.Step(t += .01, .01, .0055, true, settings);
            Assert.IsFalse(motion.Fast);
        }

        [Test]
        public void Notices_PrioritizeDamageAndWarning_PauseTimersAndQueueCompletedArtifacts()
        {
            var notices = new DigXRNotice();
            notices.Show("金箔片", DigBrushFeedback.Completed | DigBrushFeedback.FirstSeen);
            notices.Show("瑪瑙珠", DigBrushFeedback.Completed);
            notices.Show("陶片", DigBrushFeedback.Damage);
            Assert.That(notices.Message(true, true, ""), Does.Contain("受損"));
            notices.Tick(30, false, false, false);
            Assert.That(notices.Message(false, false, ""), Does.Contain("受損"));
            notices.Tick(0, true, false, false); // 與2D一致，提示出現當步不消耗顯示秒數。
            notices.Tick(2.5, true, false, false);
            Assert.That(notices.Message(true, true, ""), Does.Contain("太快"));
            notices.Tick(10, true, true, false);
            Assert.That(notices.Message(false, false, ""), Does.Contain("金箔片"));
            notices.Tick(0, true, false, false);
            notices.Tick(1.5, true, false, false);
            Assert.That(notices.Message(false, false, ""), Does.Contain("瑪瑙珠"));
            notices.Tick(0, true, false, false);
            notices.Tick(1.5, true, false, false);
            Assert.That(notices.Message(false, false, "繼續發掘"), Is.EqualTo("繼續發掘"), "完成後不再補播同件文物的首次發現提示。");
        }

        [Test]
        public void SpeedWindow_KeepsSampleExactlyAtThe2DBoundary()
        {
            var motion = new DigBrushMotion();
            var settings = new DigBrushSettings();
            // 二進位可精確表示的取樣時間，核對原SoilBrush的 > speedWindow，而非 >=。
            for (int i = 1; i <= 5; i++) motion.Step(i * .0625, .0625, .0625, true, settings);
            Assert.That(motion.AverageSpeed, Is.EqualTo(1.25).Within(1e-9));
        }

        [Test]
        public void ShortGap_Preserves2DMotionTimeoutAndSpeedHistory()
        {
            var motion = new DigBrushMotion();
            var settings = new DigBrushSettings();
            for (int i = 1; i <= 12; i++) motion.Step(i * .02, .02, .02, true, settings);
            Assert.IsTrue(motion.Fast);
            motion.Step(.26, .02, 0, false, settings);
            Assert.IsTrue(motion.Fast, "2D沒有拖曳事件時保留快刷狀態至0.05秒逾時。");
            motion.Step(.30, .04, 0, false, settings);
            Assert.IsFalse(motion.Fast);
            motion.Step(.32, .02, .02, true, settings);
            Assert.That(motion.AverageSpeed, Is.GreaterThan(settings.FastSpeed), "短暫斷訊不能抹掉整個0.25秒移動歷史。");
            Assert.That(motion.InstantSpeed, Is.EqualTo(.4).Within(1e-9), "沿用2D拖曳間隔0.001～0.05秒夾限。");
        }

        [TestCase(.01)]
        [TestCase(.02)]
        public void CleaningDependsOnMovingContactTime_NotTravelDistance(double dt)
        {
            double SoilAt(double speed)
            {
                var grids = new[] { Grid(), Grid(), Grid() };
                var rule = new DigChallengeRule(grids);
                rule.Begin();
                rule.Step(dt, Samples(-.01, 0));
                int steps = (int)System.Math.Round(.08 / dt);
                for (int i = 1; i <= steps; i++) rule.Step(dt, Samples(-.01 + speed * i * dt, 0));
                return grids[0].GetSoil(32 * 16 + 16);
            }
            Assert.That(SoilAt(.05), Is.EqualTo(1 - .08 * 8).Within(1e-8));
            Assert.That(SoilAt(.2), Is.EqualTo(SoilAt(.05)).Within(1e-8));
        }

        [Test]
        public void FastEfficiencyIsThirtyPercentOnlyOnArtifact_AndNormalMotionRecoversImmediately()
        {
            var settings = new DigBrushSettings();
            var grids = new[] { Grid(), Grid(), Grid() };
            var rule = new DigChallengeRule(grids); rule.Begin();
            // 在文物外暖起平均速度窗，不預先更動文物覆土。
            for (int i = 0; i < 40; i++) rule.Step(.01, Samples(i % 2 == 0 ? -.005 : .005, -.09));
            rule.Step(.01, Samples(-.005, 0));
            double before = grids[0].GetSoil(16 * 32 + 16);
            rule.Step(.01, Samples(.005, 0));
            Assert.IsTrue(rule.IsFast(0));
            Assert.That(before - grids[0].GetSoil(16 * 32 + 16), Is.EqualTo(.01 * 8 * .3).Within(1e-9));
            before = grids[0].GetSoil(16 * 32 + 16);
            rule.Step(.01, Samples(.006, 0));
            Assert.IsFalse(rule.IsFast(0));
            Assert.That(before - grids[0].GetSoil(16 * 32 + 16), Is.EqualTo(.01 * 8).Within(1e-9));
        }

        [Test]
        public void HoveringAndBelowTray_DoNotContact_WorkingBandSurvivesSoilDrop()
        {
            var grid = Grid();
            Assert.IsFalse(grid.TryContactHeight(0, 0, .026, .07, out _));
            Assert.IsFalse(grid.TryContactHeight(0, 0, .026, -.03, out _));
            Assert.IsTrue(grid.TryContactHeight(0, 0, .026, .048, out double full));
            Assert.That(full, Is.EqualTo(.048).Within(1e-8));
            grid.Brush(-.01, 0, .01, 0, .04, 1);
            Assert.IsTrue(grid.TryContactHeight(0, 0, .026, .048, out _), "清土資格不要求逐格追低；遠離原土面仍算懸空。");
            Assert.IsTrue(grid.TryContactHeight(0, 0, .026, .021, out double cleared));
            Assert.That(cleared, Is.EqualTo(DigSoilProfile.ArtifactTop));
        }

        [Test]
        public void SweptFootprint_CleansLowerCellsInWorkingBand_ButRejectsTrueHover()
        {
            var grid = Grid();
            grid.Brush(-.01, 0, .01, 0, .02, .5);
            double before = grid.GetSoil(16 * 32 + 16);
            grid.Brush(-.02, 0, .02, 0, .026, .2, fromHeight: .048, toHeight: .048);
            Assert.That(grid.GetSoil(16 * 32 + 16), Is.EqualTo(before - .2).Within(1e-8));
            Assert.That(grid.GetSoil(16 * 32 + 19), Is.LessThan(1), "同一刷頭下仍接觸高土格。");
            var snapshot = Enumerable.Range(0, grid.CellCount).Select(grid.GetSoil).ToArray();
            grid.Brush(-.02, 0, .02, 0, .026, .2, fromHeight: .075, toHeight: .075);
            CollectionAssert.AreEqual(snapshot, Enumerable.Range(0, grid.CellCount).Select(grid.GetSoil));
        }

        [Test]
        public void FirstSeenRequiresMultipleClearedMaskCells_NotAverageThickness()
        {
            var grid = Grid();
            grid.Brush(-.002, 0, .002, 0, .005, .5);
            Assert.IsFalse(grid.HasVisibleArtifactPixels(.2, 12));
            grid.Brush(-.002, 0, .002, 0, .005, .5);
            Assert.IsFalse(grid.HasVisibleArtifactPixels(.2, 12));
            grid.Brush(-.01, 0, .01, 0, .026, 1);
            Assert.IsTrue(grid.HasVisibleArtifactPixels(.2, 12));
            Assert.That(grid.RevealedRatio, Is.LessThan(.7));
        }

        static DigBrushSample[] Samples(double x, double z) => new[] { new DigBrushSample(x, z, .026, 0), default, default };
        static DigSoilGrid Grid()
        {
            var mask = new bool[1024];
            for (int row = 0; row < 32; row++)
            for (int col = 0; col < 32; col++)
                mask[row * 32 + col] = System.Math.Abs((col + .5) * .24 / 32 - .12) <= .07 &&
                    System.Math.Abs((row + .5) * .23 / 32 - .115) <= .06;
            return new DigSoilGrid(32, 32, .24, .23, mask);
        }
    }
}

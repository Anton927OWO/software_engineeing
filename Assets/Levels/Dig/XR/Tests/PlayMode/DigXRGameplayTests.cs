using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace XunJiYiDa.Levels.Dig.XR.PlayMode.Tests
{
#if UNITY_EDITOR
    public sealed class DigXRGameplayTests
    {
        const string Path = "Assets/Levels/Dig/XR/L_Dig_XR.unity";
        DigXRController controller;
        DigXRFlow flow;
        DigXRGrayboxUI ui;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            CloseSession();
            Time.timeScale = 1;
            if (MRCore.Instance != null) Object.Destroy(MRCore.Instance.gameObject);
            yield return null;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(Path,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            Bind();
        }

        void Bind()
        {
            var roots = SceneManager.GetActiveScene().GetRootGameObjects();
            controller = roots.SelectMany(root => root.GetComponentsInChildren<DigXRController>()).Single();
            flow = roots.SelectMany(root => root.GetComponentsInChildren<DigXRFlow>()).Single();
            ui = roots.SelectMany(root => root.GetComponentsInChildren<DigXRGrayboxUI>()).Single();
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (flow != null && flow.CanContinue) flow.Continue();
            CloseSession();
            if (flow != null) flow.enabled = false;
            Time.timeScale = 1;
            if (MRCore.Instance != null) Object.Destroy(MRCore.Instance.gameObject);
            yield return null;
        }

        static void CloseSession()
        {
            if (!LevelSession.IsActive) return;
            if (!LevelSession.HasReported) LevelSession.Report(new LevelResult { Cleared = false });
            LevelSession.Exit();
        }

        void Click(string label)
        {
            ui.Panel.GetComponentsInChildren<Button>().Single(button => button.GetComponentInChildren<TMP_Text>().text == label).onClick.Invoke();
        }

        string Text() => string.Join("\n", ui.Panel.GetComponentsInChildren<TMP_Text>().Select(text => text.text));

        AudioSource Source(string name) => controller.GetComponentsInChildren<AudioSource>().Single(source => source.name == name);

        void Complete()
        {
            for (int i = 0; i < 3; i++) controller.Rule.GetGrid(i).Brush(-.1, 0, .1, 0, 1, 1);
            controller.AdvancePhysics(.02);
        }

        [UnityTest]
        public IEnumerator IntroPauseAndResume_GateClockBrushAndMusic()
        {
            Assert.That(flow.Rule.State, Is.EqualTo(DigChallengeState.Ready));
            Assert.IsTrue(LevelSession.Current.IsTestRun);
            Assert.IsFalse(Source("Music").isPlaying);
            double initial = flow.Rule.RemainingTime;
            yield return new WaitForSecondsRealtime(.08f);
            Assert.That(flow.Rule.RemainingTime, Is.EqualTo(initial));
            Click("開始清理"); yield return null;
            Assert.IsTrue(Source("Music").isPlaying);
            Click("暫停"); yield return null;
            Assert.That(Time.timeScale, Is.Zero);
            double remaining = flow.Rule.RemainingTime;
            float gameTime = Time.time;
            yield return new WaitForSecondsRealtime(.1f);
            Assert.That(flow.Rule.RemainingTime, Is.EqualTo(remaining));
            Assert.That(Time.time, Is.EqualTo(gameTime));
            Assert.IsFalse(Source("Music").isPlaying);
            Assert.IsFalse(Source("BrushLoop").isPlaying);
            Click("繼續清理"); yield return null;
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(flow.Rule.State, Is.EqualTo(DigChallengeState.Playing));
            Assert.IsTrue(Source("Music").isPlaying);
        }

        [UnityTest]
        public IEnumerator Success_ShowsSharedScoreAndCompleteKnowledge_ThenContinuesOnce()
        {
            Click("開始清理"); Complete(); yield return null;
            Assert.IsTrue(LevelSession.Result.Cleared);
            Assert.That(flow.Result.FoundCount, Is.EqualTo(3));
            Assert.IsFalse(Source("Music").isPlaying);
            var frozen = flow.Result;
            Click("得分明細"); yield return null;
            Assert.That(Text(), Does.Contain(DigXRText.ScoreDetails(LevelSession.Score)));
            Click("返回結算"); yield return null;
            for (int i = 0; i < 3; i++)
            {
                ui.ShowKnowledge(i); yield return null;
                var pages = DigXRText.Pages(flow.Knowledge.Get(i).Body);
                Assert.That(Text(), Does.Contain(pages[0]));
                for (int page = 1; page < pages.Length; page++)
                {
                    Click("下一頁"); yield return null;
                    Assert.That(Text(), Does.Contain(pages[page]));
                }
                Click("資料來源"); yield return null;
                Assert.That(Text(), Does.Contain(DigXRText.Pages(flow.Knowledge.Get(i).Source)[0]));
                Click("返回知識卡"); yield return null;
                Click("返回結算"); yield return null;
            }
            Click("繼續"); yield return null;
            Assert.IsFalse(LevelSession.IsActive);
            Assert.IsTrue(flow.HasExited);
            Assert.AreSame(frozen, flow.Result);
            Assert.IsFalse(flow.Continue());
        }

        [UnityTest]
        public IEnumerator DamageFailureAndRetry_ResetSessionAndAllThreeZones()
        {
            Click("開始清理");
            controller.Rule.GetGrid(0).Brush(-.05, -.014375, -.04, -.014375, .01, .5);
            controller.AdvancePhysics(.02);
            for (int step = 0; step < 1000 && !controller.Rule.HasEnded; step++)
            {
                controller.RecordContact(0, new DigBrushSample(step % 2 == 0 ? -.05 : -.04, -.014375, .01, 0), null);
                controller.AdvancePhysics(.01);
            }
            Assert.That(flow.Result.State, Is.EqualTo(DigChallengeState.DamagedOut));
            Assert.That(flow.Result.Score.MistakePenalty, Is.EqualTo(150));
            yield return null;
            Click("再試一次");
            yield return null; yield return null; yield return null;
            Bind();
            Assert.That(flow.Rule.State, Is.EqualTo(DigChallengeState.Ready));
            Assert.That(flow.Rule.RemainingTime, Is.EqualTo(60));
            Assert.That(flow.Rule.DamageCount, Is.Zero);
            Assert.IsNull(flow.Result);
            Assert.IsFalse(LevelSession.HasReported);
            for (int i = 0; i < 3; i++) Assert.That(flow.Rule.GetGrid(i).RevealedRatio, Is.Zero);
            // 共用模擬器重載後的 HMD 高度問題另列外部待辦，不在關卡測試中改動 MRCore。
        }

        [UnityTest]
        public IEnumerator Timeout_ProvidesFailureScoreAndContinue()
        {
            Click("開始清理"); controller.AdvancePhysics(60); yield return null;
            Assert.That(flow.Result.State, Is.EqualTo(DigChallengeState.TimedOut));
            Assert.That(flow.Result.Score.ClearBonus, Is.Zero);
            Assert.That(flow.Result.Score.TimeBonus, Is.Zero);
            Assert.That(flow.Result.RemainingTime, Is.Zero);
            Assert.That(Text(), Does.Contain("時間到"));
            Click("繼續"); yield return null;
            Assert.IsFalse(LevelSession.IsActive);
        }

        [UnityTest]
        public IEnumerator PausedLeave_RestoresGlobalTimeAndReportsBeforeExit()
        {
            Click("開始清理"); yield return null;
            Click("暫停"); yield return null;
            Click("離開本關"); yield return null;
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.IsFalse(LevelSession.IsActive);
            Assert.That(flow.Result.State, Is.EqualTo(DigChallengeState.Abandoned));
            Assert.IsFalse(flow.Result.Cleared);
            Assert.That(flow.Result.Score.Total, Is.Zero);
        }

        [UnityTest]
        public IEnumerator FormalPanelCanReplaceGraybox_WithoutChangingRuleOrSession()
        {
            ui.gameObject.SetActive(false);
            Assert.IsTrue(flow.BeginPlay());
            Complete(); yield return null;
            Assert.IsTrue(flow.Result.Cleared);
            Assert.IsTrue(flow.CanContinue);
            Assert.IsTrue(flow.Continue());
            Assert.IsFalse(LevelSession.IsActive);
        }
    }
#endif
}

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
            for (int frame = 0; frame < 90 && (ui.Panel == null || !ui.Panel.gameObject.activeInHierarchy); frame++) yield return null;
            Assert.IsTrue(ui.Panel != null && ui.Panel.gameObject.activeInHierarchy, "眼前介紹須等XR頭部追蹤就緒後可見。");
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

        [UnityTest, Category("DigMouseHud")]
        public IEnumerator PlayingHud_StaysBeyondPitWhenLookingAround_AndPauseReturnsToEyeLevel()
        {
            Click("開始清理");
            yield return null;
            var camera = MRCore.Instance.Head.GetComponent<Camera>();
            var corners = new Vector3[4];
            ((RectTransform)ui.Panel.transform).GetWorldCorners(corners);
            foreach (var corner in corners)
            {
                Assert.That(ui.transform.InverseTransformPoint(corner).z, Is.GreaterThan(.28f),
                    "整張HUD須位於土層後緣之外，不能遮住清刷區。");
            }
            var hudPosition = ui.Panel.transform.position;
            var hudRotation = ui.Panel.transform.rotation;
            var simulator = UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRInteractionSimulator.instance;
            var originalReader = simulator.keyboardRotationDeltaInput;
            var rotation = new UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputValueReader<Vector2>(
                "測試轉頭時HUD保持固定", UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputValueReader.InputSourceMode.ManualValue);
#pragma warning disable CS0618
            var originalTarget = simulator.targetedDeviceInput;
            try
            {
                simulator.targetedDeviceInput = UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.TargetedDevices.HMD;
                simulator.keyboardRotationDeltaInput = rotation;
                var before = MRCore.Instance.Head.rotation;
                // 裝置選取請求、模擬器取樣與追蹤套用分階段執行，不能只送一個渲染幀就清掉。
                rotation.manualValue = new Vector2(2 / simulator.rotateXSensitivity, 0);
                float deadline = Time.realtimeSinceStartup + 2;
                while (Quaternion.Angle(before, MRCore.Instance.Head.rotation) <= 5 && Time.realtimeSinceStartup < deadline)
                    yield return null;
                rotation.manualValue = Vector2.zero;
                for (int frame = 0; frame < 4; frame++) yield return null;
                Assert.That(Quaternion.Angle(before, MRCore.Instance.Head.rotation), Is.GreaterThan(5));
                Assert.That(Vector3.Distance(hudPosition, ui.Panel.transform.position), Is.LessThan(.0001f));
                Assert.That(Quaternion.Angle(hudRotation, ui.Panel.transform.rotation), Is.LessThan(.01f));
            }
            finally
            {
                simulator.keyboardRotationDeltaInput = originalReader;
                simulator.targetedDeviceInput = originalTarget;
            }
#pragma warning restore CS0618
            Click("暫停");
            yield return null;
            var center = ((RectTransform)ui.Panel.transform).TransformPoint(((RectTransform)ui.Panel.transform).rect.center);
            var point = camera.WorldToViewportPoint(center);
            Assert.That(point.y, Is.InRange(.35f, .65f), "暫停面板應回到眼前。");
        }

        [UnityTest]
        public IEnumerator IntroPauseAndResume_GateClockBrushAndMusic()
        {
            Assert.That(flow.Rule.State, Is.EqualTo(DigChallengeState.Ready));
            Assert.IsTrue(LevelSession.Current.IsTestRun);
            Assert.IsTrue(Source("Music").isPlaying, "原版Dig介紹開始就播放BGM，開始清理不重新起曲。");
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
        public IEnumerator Success_ShowsThreeCompleteKnowledgeCards_ThenContinuesOnce()
        {
            Click("開始清理"); Complete(); yield return null;
            Assert.IsTrue(LevelSession.Result.Cleared);
            Assert.That(flow.Result.FoundCount, Is.EqualTo(3));
            Assert.IsTrue(Source("Music").isPlaying, "過關後看文物時音樂繼續。");
            var frozen = flow.Result;
            Assert.IsFalse(ui.Panel.GetComponentsInChildren<Button>().Any(button => button.GetComponentInChildren<TMP_Text>().text == "文物知識"),
                "成功後保留0.5秒過渡。");
            yield return new WaitForSecondsRealtime(.55f);
            Assert.IsFalse(ui.Panel.GetComponentsInChildren<Button>().Any(button => button.GetComponentInChildren<TMP_Text>().text == "繼續"),
                "沿用2D知識卡完成後才繼續的UI入口。");
            Assert.That(Text(), Does.Contain("考古成功"));
            var exhibit = ui.GetComponentInChildren<ArtifactExhibit>(true);
            Assert.IsTrue(exhibit.IsLevelHidden, "宣布成功時就要收起土層與刷子。");
            Assert.IsFalse(controller.transform.root.GetComponentInChildren<DigSoilMeshView>().GetComponent<Renderer>().enabled);
            Assert.That(exhibit.Index, Is.EqualTo(-1));
            Click("查看文物"); yield return null;
            var panelPosition = ui.Panel.transform.position;
            for (int i = 0; i < 3; i++)
            {
                Assert.That(exhibit.Index, Is.EqualTo(i));
                Assert.IsTrue(exhibit.CurrentModel.GetComponentInChildren<Renderer>().enabled);
                AssertExhibitAndTextInView(exhibit);
                Assert.That(Vector3.Distance(panelPosition, ui.Panel.transform.position), Is.LessThan(.0001f), "展示面板不可跟著頭移動。");
                Assert.That(Text(), Does.Contain(flow.Knowledge.Get(i).Body));
                Assert.That(Text(), Does.Contain($"{i + 1}/3"));
                Assert.IsFalse(ui.Panel.GetComponentsInChildren<Button>().Any(button =>
                    new[] { "資料來源", "得分明細", "返回結算" }.Contains(button.GetComponentInChildren<TMP_Text>().text)));
                if (i < 2) { Click("下一頁"); yield return null; }
            }
            Assert.That(Text(), Does.Not.Contain("本關得分"));
            Click("看分數"); yield return null;
            Assert.That(Text(), Does.Contain($"本關得分 {flow.Result.Score.Total} 分"));
            Assert.That(exhibit.Index, Is.EqualTo(-1), "看分數時文物收起來");
            Click("再看文物"); yield return null;
            Assert.That(exhibit.Index, Is.EqualTo(0));
            for (int i = 0; i < 2; i++) { Click("下一頁"); yield return null; }
            Click("看分數"); yield return null;
            Click("繼續"); yield return null;
            Assert.IsFalse(LevelSession.IsActive);
            Assert.IsTrue(flow.HasExited);
            Assert.AreSame(frozen, flow.Result);
            Assert.IsFalse(flow.Continue());
        }

        void AssertExhibitAndTextInView(ArtifactExhibit exhibit)
        {
            var head = MRCore.Instance.Head;
            var panel = (RectTransform)ui.Panel.transform;
            foreach (var point in new[] { exhibit.CurrentModel.transform.position, panel.TransformPoint(panel.rect.center) })
                Assert.That(Vector3.Angle(head.forward, point - head.position), Is.LessThan(35f), "文物與說明要同時落在視野內。");
        }

        [UnityTest]
        public IEnumerator DamageFailureAndRetry_ResetSessionAndAllThreeZones()
        {
            Click("開始清理");
            controller.Rule.GetGrid(0).ArtifactBounds(out double cx, out double cz, out _, out _);
            controller.Rule.GetGrid(0).Brush(cx - .005, cz, cx + .005, cz, .016, 1);
            controller.AdvancePhysics(.02);
            for (int step = 0; step < 1000 && !controller.Rule.HasEnded; step++)
            {
                controller.RecordContact(0, new DigBrushSample(cx + (step % 2 == 0 ? -.005 : .005), cz, .01, 0), null);
                controller.AdvancePhysics(.01);
            }
            Assert.That(flow.Result.State, Is.EqualTo(DigChallengeState.DamagedOut));
            Assert.That(flow.Result.Score.MistakePenalty, Is.EqualTo(150));
            yield return null;
            Click("再玩一次");
            yield return null; yield return null; yield return null;
            Bind();
            Assert.That(flow.Rule.State, Is.EqualTo(DigChallengeState.Ready));
            Assert.That(flow.Rule.RemainingTime, Is.EqualTo(60));
            Assert.That(flow.Rule.DamageCount, Is.Zero);
            Assert.IsNull(flow.Result);
            Assert.IsFalse(LevelSession.HasReported);
            for (int i = 0; i < 3; i++) Assert.That(flow.Rule.GetGrid(i).RevealedRatio, Is.Zero);
            // 重試追蹤空間由Dig的Editor轉接恢復，不修改MRCore資產。
        }

        [UnityTest]
        public IEnumerator TimeoutRetry_RestoresSimulatorHeightAndCleanAttemptTwice()
        {
            for (int frame = 0; frame < 60 && !MRCore.Instance.IsSimulated; frame++) yield return null;
            for (int frame = 0; frame < 12; frame++) yield return null;
            var headPosition = MRCore.Instance.Head.position;
            Assert.That(headPosition.y, Is.GreaterThan(.5f));
            for (int attempt = 0; attempt < 2; attempt++)
            {
                Click("開始清理");
                controller.AdvancePhysics(60);
                yield return null;
                Assert.IsTrue(flow.CanRetry);
                Click("再玩一次");
                // 場景重載與模擬器初始化跨多幀，等實際完成而非假定匯入後0.4秒已有八個更新幀。
                for (int frame = 0; frame < 8; frame++) yield return null;
                float deadline = Time.realtimeSinceStartup + 3;
                while (Vector3.Distance(MRCore.Instance.Head.position, headPosition) >= .002f && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Bind();
                Assert.That(flow.Rule.State, Is.EqualTo(DigChallengeState.Ready));
                Assert.That(flow.Rule.RemainingTime, Is.EqualTo(60));
                Assert.That(flow.Rule.DamageCount, Is.Zero);
                Assert.IsFalse(LevelSession.HasReported);
                Assert.That(Vector3.Distance(MRCore.Instance.Head.position, headPosition), Is.LessThan(.002f),
                    "重試確實重載，但模擬器追蹤空間不可歸零到桌下。");
                for (int i = 0; i < 3; i++) Assert.That(flow.Rule.GetGrid(i).RevealedRatio, Is.Zero);
            }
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

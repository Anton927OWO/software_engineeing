#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using XunJiYiDa.Levels.Finale;
using XunJiYiDa.Levels.Finale.XR;
using XunJiYiDa.Levels.Junting;
using XunJiYiDa.Levels.Junting.XR;
using XunJiYiDa.Levels.Prologue.XR;
using XunJiYiDa.Levels.Shared.XR;
using XunJiYiDa.Levels.Timeline.XR;
using XunJiYiDa.Levels.Train;
using XunJiYiDa.Levels.Train.XR;
using Object = UnityEngine.Object;
using TeamSession = TrackingNIU.LevelSession;
using TeamResult = TrackingNIU.LevelResult;
using LocalSession = XunJiYiDa.Levels.Shared.LevelSession;

namespace XunJiYiDa.Levels.Integration.XR.PlayMode.Tests
{
    public sealed class XRLevelFlowTests
    {
        private TeamResult exited;
        private GameObject hand;

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (TeamSession.IsActive)
            {
                if (!TeamSession.HasReported)
                    TeamSession.Report(new TeamResult());
                TeamSession.Exit();
            }
            if (hand != null)
                Object.Destroy(hand);
            if (MRCore.Instance != null)
                Object.Destroy(MRCore.Instance.gameObject);
            var empty = SceneManager.CreateScene("XRTestCleanup");
            var active = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(empty);
            yield return SceneManager.UnloadSceneAsync(active);
        }

        [UnityTest]
        public IEnumerator TimelinePauseRetryAndReportAfterCorrectAndWrongSockets()
        {
            yield return Open(LevelId.Timeline, 30f);
            var controller = XRLevelRoot.Current.GetComponent<TimelineXRController>();
            var attempt = Attempt(controller);
            var beforeIntro = attempt.RemainingTime;
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(attempt.RemainingTime, Is.EqualTo(beforeIntro), "介紹不消耗倒數");

            Click("開始");
            yield return null;
            Click("暫停");
            var paused = attempt.RemainingTime;
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(attempt.RemainingTime, Is.EqualTo(paused), "暫停停止倒數");
            Click("繼續遊戲");
            yield return null;
            Click("暫停");
            Click("重試");
            yield return WaitFor(() => XRLevelRoot.Current != null &&
                XRLevelRoot.Current.GetComponent<TimelineXRController>() != controller && FindButton("開始") != null, 8f);

            controller = XRLevelRoot.Current.GetComponent<TimelineXRController>();
            var cards = Field<XRGrabbable[]>(controller, "cards");
            var slots = Field<XRSnapSocket[]>(controller, "slots");
            Click("開始");
            yield return WaitFor(() => slots[1].Socket.socketActive && cards[0].Interactable.enabled,
                message: "重試後插槽與卡片應啟用。");
            yield return new WaitForFixedUpdate();
            yield return null;
            Drop(slots[1], cards[0], -0.06f);
            yield return new WaitForFixedUpdate();
            yield return null;
            yield return WaitFor(() => Attempt(controller).MistakeCount == 1, message: "錯誤插槽應記錄一次失誤。");
            Assert.That(cards[0].IsLocked, Is.False, "卡片中心落在錯誤槽，不能被相鄰的正確槽吸附");
            yield return new WaitForSecondsRealtime(1.1f);
            Assert.That(Attempt(controller).MistakeCount, Is.EqualTo(1), "飛回原位經過別的槽，不能再扣一次");
            for (var index = 0; index < cards.Length; index++)
            {
                var card = cards[index];
                Drop(slots[index], card);
                yield return new WaitForFixedUpdate();
                yield return WaitFor(() => card.IsLocked, message: $"正確插槽應鎖住第 {index + 1} 張卡片。");
                yield return null;
            }

            Assert.That(TeamSession.HasReported, Is.False, "最後一張要先停在說明");
            yield return WaitFor(() => FindButton("查看文物") != null);
            yield return null; // 舊按鈕在這一幀結束才真的移除
            Assert.That(FindButton("暫停"), Is.Null, "完成後不再顯示暫停");
            Click("查看文物");
            yield return WaitFor(() => TeamSession.HasReported);
            yield return ViewRewardTwiceThenScore(controller, "木質圓形雕板");
            Assert.That(TeamSession.Result.Cleared, Is.True);
            Assert.That(TeamSession.Result.Mistakes, Is.EqualTo(1));
            Assert.That(exited, Is.Null, "結算後要等玩家選繼續");
            Click("繼續");
            Assert.That(exited.Cleared, Is.True);
        }

        [UnityTest]
        public IEnumerator FinaleShowsExhibitAndReportsCompletedPairOnTimeout()
        {
            yield return Open(LevelId.Finale, 4f);
            var controller = XRLevelRoot.Current.GetComponent<FinaleXRController>();
            var board = Field<FinaleMemoryBoard>(controller, "board");
            var cards = Field<FinaleXRCard[]>(controller, "cards");
            var exhibits = Field<GameObject[]>(controller, "exhibits");
            hand = new GameObject("Test poke");
            hand.transform.position = Vector3.one * 100f;
            var interactor = hand.AddComponent<XRPokeInteractor>();
            interactor.requirePokeFilter = true;

            Click("開始");
            yield return null;
            yield return new WaitForFixedUpdate();
            yield return null;
            foreach (var index in Enumerable.Range(0, cards.Length).Where(index => board.ArtifactAt(index) == 0))
            {
                var surface = cards[index].transform.position;
                for (var step = 0; step <= 30; step++)
                {
                    hand.transform.position = Vector3.Lerp(surface + Vector3.up * 0.12f, surface, step / 30f);
                    yield return new WaitForFixedUpdate();
                    yield return null;
                }
                Assert.That(board.IsFaceUp(index), Is.True, "手把往下接觸桌上卡牌應翻牌");
            }

            Assert.That(exhibits[0].activeSelf, Is.True);
            yield return WaitFor(() => TeamSession.HasReported, 5f);
            Assert.That(TeamSession.Result.Cleared, Is.False);
            Assert.That(TeamSession.Result.MatchedPairs, Is.EqualTo(1));
            Assert.That(TeamSession.Score.MatchBonus, Is.EqualTo(100));
            Assert.That(FindButton("再玩一次"), Is.Not.Null, "失敗要能再玩一次");
            Click("繼續");
            Assert.That(exited.MatchedPairs, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator FinaleLastPairIsReadBeforeTheScoreAndEveryArtifactHasALevel()
        {
            yield return Open(LevelId.Finale, 30f);
            var controller = XRLevelRoot.Current.GetComponent<FinaleXRController>();
            var board = Field<FinaleMemoryBoard>(controller, "board");
            var cards = Field<FinaleXRCard[]>(controller, "cards");
            Assert.That(cards, Has.Length.EqualTo(board.Cards));
            foreach (var name in Enumerable.Range(0, FinaleXRController.PairCount).Select(FinaleXRController.ArtifactName))
                Assert.That(LevelCatalog.All.Any(level => level.Enabled && LevelCatalog.GetArtifactName(level.Artifact) == name), Is.True,
                    name + "要有關卡可以拿到");
            Click("開始");
            yield return null;

            var flip = typeof(FinaleXRController).GetMethod("Flip", BindingFlags.NonPublic | BindingFlags.Instance);
            for (var artifact = 0; artifact < board.Pairs; artifact++)
                foreach (var index in Enumerable.Range(0, board.Cards).Where(index => board.ArtifactAt(index) == artifact))
                    flip.Invoke(controller, new object[] { index, null });
            yield return new WaitForSecondsRealtime(0.5f);
            foreach (var text in cards.SelectMany(card => card.GetComponentsInChildren<TMPro.TMP_Text>()))
            {
                text.ForceMeshUpdate();
                Assert.That(text.isTextOverflowing || text.isTextTruncated, Is.False, text.text);
            }
            Assert.That(TeamSession.HasReported, Is.False, "最後一對先看介紹");
            Assert.That(PanelText(), Does.Contain(FinaleXRController.ArtifactName(board.Pairs - 1)));
            var clock = Attempt(controller).RemainingTime;
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(Attempt(controller).RemainingTime, Is.EqualTo(clock), "看介紹時不倒數");
            Assert.That(FindButton("暫停"), Is.Null, "完成後不再顯示暫停");
            Click("看分數");
            yield return null;
            Assert.That(TeamSession.Result.Cleared, Is.True);
            Assert.That(FindButton("再玩一次"), Is.Null, "過關後不需要重玩");
            Assert.That(TeamSession.Score.MatchBonus, Is.EqualTo(board.Pairs * 100));
            Assert.That(PanelText(), Does.Contain("本關得分").And.Not.Contain("配對"));
            Click("繼續");
            Assert.That(exited.Cleared, Is.True);
        }

        [UnityTest]
        public IEnumerator TrainArrivesBeforeAnsweringAndFiveCorrectAnswersReachResults()
        {
            yield return Open(LevelId.Train, 25f);
            var controller = XRLevelRoot.Current.GetComponent<TrainXRController>();
            var choices = Field<XRGrabbable[]>(controller, "choices");
            var socket = Field<XRSnapSocket>(controller, "coupling");
            var order = Field<int[]>(controller, "order");
            var round = Field<TrainRound>(controller, "round");
            var train = Field<Transform>(controller, "trainDisplay");
            var stop = train.localPosition;

            foreach (var option in Field<TrainQuestionBank>(controller, "questionBank").questions.SelectMany(q => q.options))
                Assert.That(TrainXRText.Label(option).Split('\n').Max(line => line.Length),
                    Is.LessThanOrEqualTo(TrainXRText.MaxLabelColumns), $"選項「{option}」要在 TrainXRText 指定斷行");
            Assert.That(train.gameObject.activeSelf, Is.False, "介紹時先顯示空軌道");
            Click("開始");
            yield return WaitFor(() => train.gameObject.activeSelf);
            Assert.That(train.localPosition.x, Is.GreaterThan(stop.x), "車頭應從停靠位置右側進站");
            Assert.That(socket.Socket.socketActive, Is.False, "列車停靠前不能掛接車廂");
            Click("暫停");
            var pausedPosition = train.localPosition;
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(train.localPosition, Is.EqualTo(pausedPosition), "暫停時車頭應停在原地");
            Click("繼續遊戲");
            yield return WaitFor(() => socket.Socket.socketActive && choices[0].Interactable.enabled, 8f);
            Assert.That(train.localPosition, Is.EqualTo(stop), "停靠後才開放答題");
            Select(socket, choices[Array.FindIndex(order, index => index != round.Current.correctIndex)]);
            Assert.That(Attempt(controller).MistakeCount, Is.EqualTo(1));
            yield return null;
            var explaining = round.Current;
            var clock = Attempt(controller).RemainingTime;
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(round.Current, Is.SameAs(explaining), "玩家按下一題之前要停在解說");
            Assert.That(Attempt(controller).RemainingTime, Is.EqualTo(clock), "看解說不消耗倒數");
            Click("暫停");
            Click("繼續遊戲");
            yield return null;
            Click("下一題");
            yield return WaitFor(() => round.Phase == TrainPhase.Asking && socket.Socket.socketActive);
            Assert.That(round.Current, Is.Not.SameAs(explaining));
            for (var index = 1; index <= TrainRound.TargetCarriages; index++)
            {
                Select(socket, choices[Array.IndexOf(order, round.Current.correctIndex)]);
                Assert.That(round.Carriages, Is.EqualTo(index));
                yield return new WaitForSecondsRealtime(0.3f); // 等車廂鎖進掛接槽，和玩家按按鈕的節奏相同
                Click(index < TrainRound.TargetCarriages ? "下一題" : "發車");
                Assert.That(round.AnsweredCount, Is.EqualTo(index + 1), "上一題的車廂不能自動回答新題目");
                if (index < TrainRound.TargetCarriages)
                    yield return WaitFor(() => round.Phase == TrainPhase.Asking && socket.Socket.socketActive);
            }

            yield return null;
            Assert.That(FindButton("暫停"), Is.Null, "集滿車廂後不再顯示暫停");
            yield return WaitFor(() => TeamSession.HasReported, 12f);
            yield return ViewRewardTwiceThenScore(controller, "瑪瑙珠");
            Assert.That(PanelText(), Does.Not.Contain(round.Current.explanation.Substring(0, 5)), "結算不混入最後一題的解說");
            Assert.That(PanelText(), Does.Contain("本關得分").And.Not.Contain("＝"), "結算只顯示總分");
            Assert.That(TeamSession.Result.Cleared, Is.True);
            Assert.That(TeamSession.Result.Mistakes, Is.EqualTo(1));
            Click("繼續");
            Assert.That(exited.Cleared, Is.True);
        }

        [UnityTest]
        public IEnumerator DeerStandUpReachMarshWithoutSpendingTimeAndRewardIsShown()
        {
            yield return Open(LevelId.Deer, 30f);
            var controller = XRLevelRoot.Current.GetComponent<DeerXRController>();
            var board = Field<DeerBoard>(controller, "board");
            var sandbox = Field<DeerXRSandbox>(controller, "sandbox");
            var fences = Field<XRGrabbable[]>(sandbox, "fences");
            var herd = Field<Transform[]>(sandbox, "deer");
            Click("開始");
            yield return null;
            yield return null;

            foreach (var item in herd.Concat(fences.Select(fence => fence.transform)))
            {
                var size = item.GetComponentsInChildren<Renderer>().Select(part => part.bounds)
                    .Aggregate((all, part) => { all.Encapsulate(part); return all; }).size;
                Assert.That(size.y, Is.GreaterThan(0.03f), item.name + "要站著，不能躺平");
            }
            Assert.That(herd.Select(item => item.localPosition.x), Is.Ordered.Descending, "三隻鹿依序在起點排隊");

            var answer = new[] { new[] { 29, 45 }, new[] { 20, 30, 43 }, new[] { 30, 40, 53 } }[Array.IndexOf(DeerMap.Challenges, board.map)];
            for (var i = 0; i < answer.Length; i++)
            {
                fences[i].transform.position = controller.transform.TransformPoint(
                    new Vector3((answer[i] % 12 - 5.5f) * 0.06f, 0.04f, 0.015f + (2 - answer[i] / 12) * 0.06f));
                typeof(DeerXRController).GetMethod("PlaceFence", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(controller, new object[] { i, fences[i] });
            }
            Assert.That(board.barriers, Is.EquivalentTo(answer));

            var visual = fences[0].transform.GetChild(0);
            fences[0].Interactable.activated.Invoke(new UnityEngine.XR.Interaction.Toolkit.ActivateEventArgs());
            yield return WaitFor(() => Mathf.Approximately(Mathf.DeltaAngle(visual.localEulerAngles.y, 90f), 0f), 2f);
            Assert.That(Mathf.DeltaAngle(visual.localEulerAngles.y, 90f), Is.EqualTo(0f).Within(0.1f), "按扳機鍵要轉 90 度");
            Assert.That(board.barriers, Is.EquivalentTo(answer), "轉向只改外觀，不影響路線");

            Click("讓鹿出發");
            yield return null;
            var clock = Attempt(controller).RemainingTime;
            yield return WaitFor(() => FindButton("查看文物") != null, 25f);
            yield return null; // 舊按鈕在這一幀結束才真的移除
            Assert.That(board.arrived, Is.EqualTo(3));
            Assert.That(Attempt(controller).RemainingTime, Is.EqualTo(clock), "鹿走路時不消耗倒數");
            Assert.That(FindButton("暫停"), Is.Null, "完成後不再顯示暫停");
            Click("查看文物");
            yield return ViewRewardTwiceThenScore(controller, "金鯉魚");
            Click("繼續");
            Assert.That(exited.Cleared, Is.True);
        }

        [UnityTest]
        public IEnumerator PrologueBooksOpenRevealTextAndFlyIntoTheBox()
        {
            yield return Open(LevelId.Prologue, 0f, "下一步");
            var controller = XRLevelRoot.Current.GetComponentInChildren<PrologueXRController>();
            var landmarks = Field<CampusLandmark[]>(controller, "landmarks");
            var slots = Field<Transform[]>(controller, "boxSlots");
            Click("下一步");
            Click("開始");
            yield return new WaitForSecondsRealtime(1.2f);

            var open = typeof(PrologueXRController).GetMethod("OpenBook", BindingFlags.NonPublic | BindingFlags.Instance);
            for (var i = 0; i < landmarks.Length; i++)
            {
                var book = landmarks[i].Book;
                open.Invoke(controller, new object[] { landmarks[i] });
                open.Invoke(controller, new object[] { landmarks[i] }); // 連碰兩次只能打開一本
                yield return WaitFor(() => FindButton("全部顯示") != null);
                Assert.That(FindButton("收進知識之林"), Is.Null, "內容還沒出現完不能收書");
                Click("全部顯示");
                yield return WaitFor(() => FindButton("收進知識之林") != null);
                Assert.That(book.IsRevealed, Is.True);
                foreach (var line in Field<TMPro.TMP_Text[]>(book, "lines"))
                {
                    line.ForceMeshUpdate();
                    Assert.That(line.alpha, Is.EqualTo(1f));
                    Assert.That(line.preferredWidth * 0.01f, Is.LessThan(0.222f), line.text + " 超出書頁");
                }
                Click("收進知識之林");
                var slot = slots[i];
                yield return WaitFor(() => book.transform.parent == slot);
                Assert.That(Vector3.Distance(book.transform.position, slot.position), Is.LessThan(0.001f));
                Assert.That(book.transform.lossyScale.x, Is.EqualTo(1f).Within(0.02f), "放進書箱時要縮回小書");
                yield return new WaitForSecondsRealtime(0.6f);
            }
            Assert.That(TeamSession.Result.Cleared, Is.True);
            Click("繼續");
            Assert.That(exited.Cleared, Is.True);
        }

        [UnityTest]
        public IEnumerator FinalResultsCountUpThenShowTitleArtifactsAndButtons()
        {
            EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/Map_XR.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return WaitFor(() => FindButton("開始遊戲") != null, 8f);
            var manager = GameManager.Instance;
            var show = XRLevelRoot.Current.GetComponentInChildren<FinalResultsShow>(true);
            Assert.That(Field<FinalResultsShow.Rank[]>(show, "ranks"), Has.Length.EqualTo(ScoreCalculator.TitleCount), "每種稱號都要有外觀");

            manager.StartPreviewResults();
            yield return null;
            var total = manager.Run.TotalScore.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            Assert.That(PanelText(), Does.Not.Contain("總分 <mspace=.62em>" + total), "分數要從 0 往上跳");
            Assert.That(FindButton("再玩一次"), Is.Null);
            yield return WaitFor(() => show.IsFinished, 12f);
            Assert.That(PanelText(), Does.Contain(total));
            var plaque = Field<Transform>(show, "plaque");
            Assert.That(plaque.gameObject.activeSelf, Is.True);
            Assert.That(plaque.GetComponentInChildren<TMPro.TMP_Text>().text, Is.EqualTo(manager.Run.Title));
            Assert.That(show.GetComponentsInChildren<Transform>().Count(item => item.name == "Mount"), Is.EqualTo(manager.Run.CollectedArtifacts.Count));
            Assert.That(FindButton("再玩一次"), Is.Not.Null);

            manager.StartPreviewResults();
            yield return null;
            Click("跳過動畫");
            Assert.That(show.IsFinished, Is.True);
            Assert.That(PanelText(), Does.Contain(manager.Run.TotalScore.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)));
            Object.Destroy(manager.gameObject);
        }

        /// <summary>按「開始遊戲」到序章載入完成之間，不能閃出地圖面板。</summary>
        [UnityTest]
        public IEnumerator StartingTheGameGoesStraightToThePrologueWithMusic()
        {
            EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/Map_XR.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return WaitFor(() => FindButton("開始遊戲") != null, 8f);
            Assert.That(MusicPlayer.IsPlaying, Is.True, "標題要有音樂");
            var title = MusicPlayer.Current;
            var panel = XRLevelRoot.Current.GetComponentInChildren<WorldPanel>();
            Click("開始遊戲");
            while (panel != null)
            {
                Assert.That(panel.gameObject.activeInHierarchy, Is.False, "載入序章時不能再出現地圖面板");
                yield return null;
            }
            yield return WaitFor(() => FindButton("下一步") != null, 8f);
            Assert.That(MusicPlayer.IsPlaying, Is.True, "序章要有音樂");
            Assert.That(MusicPlayer.Current, Is.Not.EqualTo(title));
            Object.Destroy(GameManager.Instance.gameObject);
        }

        [UnityTest]
        public IEnumerator EverySharedLevelPlaysItsOwnMusicFromTheIntroduction()
        {
            foreach (var level in new[] { LevelId.Prologue, LevelId.Deer, LevelId.Timeline, LevelId.Train, LevelId.Finale })
            {
                yield return Open(level, 30f, level == LevelId.Prologue ? "下一步" : "開始");
                var music = Object.FindAnyObjectByType<SceneMusic>();
                Assert.That(music, Is.Not.Null, level + " 沒有指定背景音樂");
                Assert.That(MusicPlayer.Current, Is.EqualTo(music.Clip).And.Not.Null, level.ToString());
                Assert.That(MusicPlayer.IsPlaying, Is.True, level + " 的音樂沒有在播");
                TeamSession.Report(new TeamResult());
                TeamSession.Exit();
            }
        }

        /// <summary>不管玩家面向哪裡，光都要從玩家這一側照到桌上，面前的書頁才不會背光。</summary>
        [UnityTest]
        public IEnumerator LightFollowsTheTableSoReadingPagesAreNeverBacklit()
        {
            yield return Open(LevelId.Prologue, 0f, "下一步");
            yield return null;
            var light = MRCore.Instance.GetComponentsInChildren<Light>().Single(item => item.type == LightType.Directional);
            foreach (var yaw in new[] { 0f, 90f, 180f, 270f })
            {
                var table = TableAnchor.Current;
                table.SetPose(table.transform.position, Quaternion.Euler(0f, yaw, 0f));
                yield return null;
                var page = -table.transform.forward; // 書頁正面朝向玩家
                Assert.That(Vector3.Dot(page, -light.transform.forward), Is.GreaterThan(0.3f), $"桌面轉 {yaw} 度時書頁背光");
            }
        }

        /// <summary>
        /// 頭盔上的文字是在內容藏起來之後才產生的（編輯器比較早），粗體字的子物件會跟著關閉。
        /// 這裡在隱藏期間重新產生一次文字，重現頭盔的順序；按開始後每個字都要看得到。
        /// </summary>
        [UnityTest]
        public IEnumerator TextBuiltWhileTheLevelIsHiddenStillAppearsAfterStart()
        {
            foreach (var level in new[] { LevelId.Strata, LevelId.Deer, LevelId.Timeline, LevelId.Train })
            {
                yield return Open(level, 30f);
                yield return null;
                Assert.That(XRLevelRoot.Current.IsContentHidden, Is.True);
                var texts = XRLevelRoot.Current.GetComponentsInChildren<TMPro.TextMeshPro>();
                Assert.That(texts, Is.Not.Empty, level.ToString());
                foreach (var text in texts)
                    text.ForceMeshUpdate();
                Click("開始");
                yield return null;
                foreach (var text in texts.Where(text => text.GetComponent<Renderer>().enabled))
                foreach (var part in text.GetComponentsInChildren<TMPro.TMP_SubMesh>())
                    Assert.That(part.renderer.enabled, Is.True, $"{level}「{text.text}」看不到");
                TeamSession.Report(new TeamResult());
                TeamSession.Exit();
            }
        }

        /// <summary>文物 → 分數 → 再看文物 → 分數。</summary>
        private static IEnumerator ViewRewardTwiceThenScore(XRLevelController controller, string artifact)
        {
            var exhibit = Field<ArtifactExhibit>(controller, "exhibit");
            for (var round = 0; round < 2; round++)
            {
                yield return null;
                Assert.That(exhibit.IsLevelHidden, Is.True, "展示文物時要收起關卡內容");
                Assert.That(exhibit.Index, Is.EqualTo(0));
                Assert.That(exhibit.CurrentModel, Is.Not.Null);
                Assert.That(PanelText(), Does.Contain(artifact).And.Not.Contain("本關得分"), "先看文物，再看分數");
                Click("看分數");
                yield return null;
                Assert.That(PanelText(), Does.Contain("本關得分"));
                Assert.That(exhibit.Index, Is.EqualTo(-1), "看分數時文物收起來");
                Assert.That(FindButton("暫停"), Is.Null);
                Assert.That(FindButton("再玩一次"), Is.Null, "過關後是回去看文物，不是重玩");
                if (round == 0)
                    Click("再看文物");
            }
        }

        private IEnumerator Open(LevelId level, float time, string firstButton = "開始")
        {
            exited = null;
            TeamSession.Begin(new LevelContext(LevelCatalog.Get(level), isTestRun: true, timeLimitOverride: time),
                (result, _) => exited = result);
            var folder = level == LevelId.Deer ? "Junting" : level.ToString();
            var path = $"Assets/Levels/{folder}/XR/L_{level}_XR.unity";
            EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
            yield return WaitFor(() => FindButton(firstButton) != null, 8f);
        }

        private static void Drop(XRSnapSocket socket, XRGrabbable card, float x = 0f)
        {
            var position = socket.transform.TransformPoint(new Vector3(x, 0f, 0f));
            card.transform.position = position;
            card.GetComponent<Rigidbody>().position = position;
            Physics.SyncTransforms();
        }

        private static void Select(XRSnapSocket socket, XRGrabbable card)
        {
            card.transform.position = socket.transform.position;
            socket.Socket.interactionManager.SelectEnter(socket.Socket, (IXRSelectInteractable)card.Interactable);
        }

        private static IEnumerator WaitFor(Func<bool> ready, float seconds = 4f, string message = "等候 MR 關卡狀態逾時。")
        {
            var deadline = Time.realtimeSinceStartup + seconds;
            while (!ready() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(ready(), Is.True, message);
        }

        private static string PanelText()
            => string.Join("\n", XRLevelRoot.Current.GetComponentInChildren<WorldPanel>()
                .GetComponentsInChildren<TMPro.TMP_Text>().Select(text => text.text));

        private static Button FindButton(string label)
            => XRLevelRoot.Current == null ? null : XRLevelRoot.Current.GetComponentsInChildren<Button>()
                .LastOrDefault(button => button.name == "Button_" + label);

        private static void Click(string label)
        {
            var button = FindButton(label);
            Assert.That(button, Is.Not.Null, $"缺少「{label}」按鈕");
            button.onClick.Invoke();
        }

        private static T Field<T>(object instance, string name)
        {
            // 共用欄位放在基底類別，要往上找。
            for (var type = instance.GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
                if (field != null)
                    return (T)field.GetValue(instance);
            }
            throw new MissingFieldException(instance.GetType().Name, name);
        }

        private static LocalSession Attempt(XRLevelController controller)
            => (LocalSession)typeof(XRLevelController).GetProperty("Attempt", BindingFlags.NonPublic | BindingFlags.Instance)
                .GetValue(controller);
    }
}
#endif

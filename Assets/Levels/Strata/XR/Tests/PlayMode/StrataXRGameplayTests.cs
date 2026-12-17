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
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
namespace XunJiYiDa.Levels.Strata.XR.PlayMode.Tests
{
#if UNITY_EDITOR
    public sealed class StrataXRGameplayTests
    {
        const string ScenePath="Assets/Levels/Strata/XR/L_Strata_XR.unity";
        StrataXRController c;
        StrataXRGrayboxUI ui;
        [UnitySetUp] public IEnumerator Load()
        {
            CloseSession(); Time.timeScale=1;
            if(MRCore.Instance!=null)Object.Destroy(MRCore.Instance.gameObject);
            yield return null;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null; Bind();
        }
        void Bind()
        {
            var roots=SceneManager.GetActiveScene().GetRootGameObjects();
            c=roots.SelectMany(r=>r.GetComponentsInChildren<StrataXRController>(true)).Single();
            ui=roots.SelectMany(r=>r.GetComponentsInChildren<StrataXRGrayboxUI>(true)).Single();
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if(c!=null&&c.CanContinue)c.Continue(); CloseSession(); if(c!=null)c.enabled=false; Time.timeScale=1;
            if(MRCore.Instance!=null)Object.Destroy(MRCore.Instance.gameObject); yield return null;
        }
        static void CloseSession()
        { if(!LevelSession.IsActive)return; if(!LevelSession.HasReported)LevelSession.Report(new LevelResult{Cleared=false}); LevelSession.Exit(); }
        void Click(string label) => ui.Panel.GetComponentsInChildren<Button>().Single(b=>b.GetComponentInChildren<TMP_Text>().text==label).onClick.Invoke();
        string Text()=>string.Join("\n",ui.Panel.GetComponentsInChildren<TMP_Text>().Select(t=>t.text));
        AudioSource Music()=>c.GetComponentsInChildren<AudioSource>().Single(s=>s.name=="Music");
        IEnumerator Snap(XRSnapSocket socket, XRGrabbable item)
        {
            item.transform.SetPositionAndRotation(socket.Socket.attachTransform.position,socket.Socket.attachTransform.rotation);
            socket.Socket.interactionManager.SelectEnter((IXRSelectInteractor)socket.Socket,(IXRSelectInteractable)item.Interactable);
            yield return new WaitForSecondsRealtime(.45f);
        }
        IEnumerator Layers()
        {
            for(int i=0;i<3;i++) { yield return Snap(c.Layers[i],c.Artifacts[i]); Assert.IsTrue(c.Artifacts[i].IsLocked); }
            c.AdvanceForTests(StrataChallengeRule.LayerRevealSeconds); yield return null;
            Assert.That(c.Rule.Phase,Is.EqualTo(StrataPhase.Observation));
        }
        IEnumerator Observe() { c.AnswerObservation(true); Assert.IsTrue(c.Next()); yield return null; yield return null; }
        IEnumerator Complete()
        {
            yield return Layers(); yield return Observe();
            for(int i=0;i<3;i++)
            {
                int answer=c.Rule.Question; yield return Snap(c.PatternSocket,c.Patterns[answer]);
                Assert.That(c.Rule.PatternCount,Is.EqualTo(i+1));
                Assert.IsTrue(c.Next(),c.Rule.Phase.ToString()); yield return null; yield return null;
                Assert.That(c.Rule.PatternCount,Is.EqualTo(i+1),"上一塊不能自動回答下一題");
            }
            Assert.That(c.Rule.Phase,Is.EqualTo(StrataPhase.Succeeded));
        }
        void Fits()
        { Canvas.ForceUpdateCanvases(); foreach(var t in ui.Panel.GetComponentsInChildren<TMP_Text>()) { t.ForceMeshUpdate(); Assert.IsFalse(t.isTextOverflowing,t.text); } }
        [UnityTest] public IEnumerator IntroductionPauseAndResumeGateClockInputAndMusic()
        {
            Assert.That(c.Rule.Phase,Is.EqualTo(StrataPhase.Ready)); Assert.IsTrue(LevelSession.Current.IsTestRun); Assert.IsTrue(MRCore.Instance.IsSimulated);
            Assert.IsTrue(c.Artifacts.All(a=>!a.Interactable.enabled)); Assert.IsTrue(Music().isPlaying); Fits();
            Click("開始"); yield return null; Assert.IsTrue(Music().isPlaying);
            Click("暫停"); yield return null; double time=c.Rule.RemainingTime; float scaled=Time.time;
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(c.Rule.RemainingTime,Is.EqualTo(time)); Assert.That(Time.time,Is.EqualTo(scaled)); Assert.That(Time.timeScale,Is.Zero);
            Assert.IsFalse(Music().isPlaying); Assert.IsTrue(c.Layers.All(s=>!s.Socket.enabled)); Fits();
            Click("繼續遊戲"); yield return null; Assert.That(Time.timeScale,Is.EqualTo(1)); Assert.IsTrue(Music().isPlaying); Assert.IsTrue(c.Artifacts.All(a=>a.Interactable.enabled));
        }
        [UnityTest] public IEnumerator SuccessUsesRealCommonSocketsKnowledgeAndSharedScoreThenContinuesOnce()
        {
            Click("開始"); yield return null; yield return Complete();
            Assert.IsTrue(LevelSession.HasReported); Assert.That(c.Result.Score.Total,Is.EqualTo(LevelSession.Score.Total));
            Assert.That(c.Result.Score.ClearBonus,Is.EqualTo(1000)); Assert.That(c.Result.Reward,Is.EqualTo(ArtifactId.PotteryJar)); Fits();
            for(int card=0;card<3;card++)
            {
                Assert.That(Text(), Does.Not.Contain("本關得分"),"先看文物，再看分數"); if(card==0) Click("查看文物"); else Click("下一頁");
                yield return null;
                Assert.That(Text(), Does.Contain(c.Content.Card(card).Title));
                var exhibit=ui.GetComponentInChildren<ArtifactExhibit>(true);
                Assert.IsTrue(exhibit.IsLevelHidden); Assert.That(exhibit.Index,Is.EqualTo(card)); Fits();
            }
            Click("看分數"); yield return null;
            Assert.That(Text(), Does.Contain("本關得分 "+c.Result.Score.Total)); Assert.That(ui.GetComponentInChildren<ArtifactExhibit>(true).Index,Is.EqualTo(-1)); Fits();
            Assert.IsTrue(Music().isPlaying,"過關後看文物時音樂繼續");
            Click("再看文物"); yield return null; Assert.That(ui.GetComponentInChildren<ArtifactExhibit>(true).Index,Is.EqualTo(0));
            Assert.IsTrue(c.Continue()); Assert.IsFalse(c.Continue()); Assert.IsFalse(LevelSession.IsActive); yield return null;
        }
        [UnityTest] public IEnumerator WrongLayerSterileLayerAndPatternEjectCountOnlyOneEach()
        {
            c.BeginPlay(); yield return null;
            var item=c.Artifacts[0]; var home=item.transform.position;
            yield return Snap(c.Layers[3],item); Assert.That(c.Rule.Mistakes,Is.EqualTo(1)); Assert.IsFalse(item.IsLocked);
            yield return new WaitForSecondsRealtime(.4f); Assert.That(Vector3.Distance(home,item.transform.position),Is.LessThan(.005f));
            yield return Layers();
            Assert.IsFalse(c.Layers[0].gameObject.activeInHierarchy,"觀察題時要收起探坑，面板才不會被擋住"); c.AnswerObservation(false); Assert.That(c.Rule.Mistakes,Is.EqualTo(2)); Assert.That(c.Rule.Phase,Is.EqualTo(StrataPhase.Observation)); Fits();
            yield return Observe(); var wrong=c.Patterns[(c.Rule.Question+1)%3];
            yield return Snap(c.PatternSocket,wrong); Assert.That(c.Rule.Mistakes,Is.EqualTo(3)); Assert.That(c.Rule.PatternCount,Is.Zero); Assert.IsFalse(wrong.IsLocked);
        }
        [UnityTest] public IEnumerator ArtifactsRestingOnTheTrayAreNeverJudged()
        {
            c.BeginPlay(); yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(c.Rule.Phase,Is.EqualTo(StrataPhase.Layers)); Assert.That(c.Rule.Mistakes,Is.Zero,"沒有碰過的文物不能算失誤");
            foreach(var item in c.Artifacts)Assert.IsNull(StrataLayerZone.Nearest(item.transform.position),item.name);
        }
        [UnityTest] public IEnumerator DroppingNearAStepUsesTheClosestSoilSurface()
        {
            c.BeginPlay(); yield return null; yield return null;
            // 每一階平面中央的正上方，以及懸在前一階上方但貼近後一階前坡的位置。
            for(int i=0;i<4;i++)
            {
                var hollow=c.Layers[i].transform.position;
                Assert.That(StrataLayerZone.Nearest(hollow+Vector3.up*.03f)?.gameObject,Is.SameAs(c.Layers[i].gameObject));
            }
            for(int i=0;i<3;i++)
            {
                var front=c.Layers[i].transform.position-c.transform.root.forward*.075f;
                Assert.That(StrataLayerZone.Nearest(front)?.gameObject,Is.SameAs(c.Layers[i].gameObject),"貼近前坡時算後面那一層");
            }
            Assert.IsNull(StrataLayerZone.Nearest(c.Layers[0].transform.position+Vector3.up*.3f));
        }
        [UnityTest] public IEnumerator ReleasingInTheAirReturnsToTheTrayWithoutAMistake()
        {
            c.BeginPlay(); yield return null;
            var item=c.Artifacts[0]; var home=item.transform.position; var hand=new GameObject("TestHand").AddComponent<XRDirectInteractor>();
            hand.gameObject.AddComponent<SphereCollider>().isTrigger=true;
            hand.transform.position=home; hand.interactionManager.SelectEnter((IXRSelectInteractor)hand,(IXRSelectInteractable)item.Interactable);
            yield return null; Assert.IsTrue(item.IsHeld);
            hand.transform.position=home+Vector3.up*.6f; yield return new WaitForSecondsRealtime(.15f);
            hand.interactionManager.SelectExit((IXRSelectInteractor)hand,(IXRSelectInteractable)item.Interactable); hand.enabled=false;
            yield return new WaitForSecondsRealtime(.8f);
            Assert.That(c.Rule.Mistakes,Is.Zero); Assert.That(Vector3.Distance(home,item.transform.position),Is.LessThan(.005f));
            Object.Destroy(hand.gameObject);
        }
        [UnityTest] public IEnumerator TimeoutAndRetryReloadAllStateAndTheSameSession()
        {
            var context=LevelSession.Current; c.BeginPlay(); c.AdvanceForTests(90); yield return null;
            Assert.That(c.Rule.Phase,Is.EqualTo(StrataPhase.TimedOut)); Assert.That(c.Result.Score.Total,Is.Zero); Assert.IsFalse(Music().isPlaying);
            Click("再玩一次"); yield return null; yield return null; yield return null; Bind();
            Assert.That(LevelSession.Current,Is.SameAs(context)); Assert.IsFalse(LevelSession.HasReported);
            Assert.That(c.Rule.Phase,Is.EqualTo(StrataPhase.Ready)); Assert.That(c.Rule.RemainingTime,Is.EqualTo(90));
            Assert.That(c.Rule.Mistakes+c.Rule.LayerCount+c.Rule.PatternCount,Is.Zero); Assert.IsTrue(c.Artifacts.All(a=>!a.IsLocked)); Fits();
        }
        [UnityTest] public IEnumerator PausedLeaveReportsFailureAndRestoresGlobalTime()
        {
            c.BeginPlay(); c.SetPaused(true); yield return null; Assert.IsTrue(c.AbandonAndContinue());
            Assert.That(c.Result.Phase,Is.EqualTo(StrataPhase.Abandoned)); Assert.That(c.Result.Score.Total,Is.Zero);
            Assert.IsFalse(LevelSession.IsActive); Assert.That(Time.timeScale,Is.EqualTo(1)); Assert.IsFalse(c.AbandonAndContinue()); yield return null;
        }
        [UnityTest] public IEnumerator PauseDuringRevealKeepsLockAndNextQuestionCanReuseEveryPiece()
        {
            c.BeginPlay(); yield return null; yield return Layers(); yield return Observe();
            int answer=c.Rule.Question; yield return Snap(c.PatternSocket,c.Patterns[answer]); c.SetPaused(true); yield return null;
            double time=c.Rule.RemainingTime; c.AdvanceForTests(5); Assert.That(c.Rule.RemainingTime,Is.EqualTo(time));
            Assert.IsTrue(c.Patterns[answer].IsLocked); c.SetPaused(false); c.AdvanceForTests(5); Assert.That(c.Rule.Phase,Is.EqualTo(StrataPhase.PatternReveal)); Assert.IsTrue(c.Next(),c.Rule.Phase.ToString()); yield return null; yield return null;
            Assert.That(c.Rule.Phase,Is.EqualTo(StrataPhase.Patterns)); Assert.IsTrue(c.Patterns.All(p=>!p.IsLocked&&p.Interactable.enabled));
        }
        [UnityTest] public IEnumerator FormalPanelCanReplaceGrayboxWithoutChangingGameplay()
        {
            ui.gameObject.SetActive(false); Assert.IsTrue(c.BeginPlay()); yield return null; yield return Complete();
            Assert.IsTrue(c.CanContinue); Assert.IsTrue(c.Continue()); yield return null;
        }
        [UnityTest] public IEnumerator FormalSessionPreservesOverridesAndCallbackAcrossRetry()
        {
            CloseSession(); int exits=0; LevelResult received=null;
            var context=new LevelContext(LevelCatalog.Get(LevelId.Strata),isTestRun:false,timeLimitOverride:42);
            LevelSession.Begin(context,(result,score)=>{ exits++; received=result; });
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null; Bind();
            Assert.That(LevelSession.Current,Is.SameAs(context)); Assert.That(c.Rule.RemainingTime,Is.EqualTo(42));
            c.BeginPlay(); c.AdvanceForTests(42); Assert.IsTrue(c.Retry());
            yield return null; yield return null; yield return null; Bind();
            Assert.That(LevelSession.Current,Is.SameAs(context)); Assert.That(c.Rule.RemainingTime,Is.EqualTo(42));
            c.BeginPlay(); yield return null; yield return Complete();
            Assert.IsFalse(c.Result.IsTestRun); Assert.That(exits,Is.Zero);
            Assert.IsTrue(c.Continue()); Assert.IsFalse(c.Continue()); Assert.That(exits,Is.EqualTo(1));
            Assert.IsTrue(received.Cleared); Assert.That(received.Mistakes,Is.Zero); yield return null;
        }
        [UnityTest] public IEnumerator PhysicsTriggerAutomaticallySnapsArtifactsAndFlatPatterns()
        {
            c.BeginPlay(); yield return null;
            var item=c.Artifacts[0];
            item.GetComponent<Rigidbody>().position=c.Layers[0].Socket.attachTransform.position;
            Physics.SyncTransforms(); yield return new WaitForSecondsRealtime(.7f);
            Assert.IsTrue(item.IsLocked); Assert.IsTrue(c.Rule.IsPlaced(0));
            for(int i=1;i<3;i++)yield return Snap(c.Layers[i],c.Artifacts[i]);
            c.AdvanceForTests(StrataChallengeRule.LayerRevealSeconds); yield return null; yield return Observe();
            int answer=c.Rule.Question; var pattern=c.Patterns[answer];
            // 碎片剛用 Transform 換過位置，先等物理同步，否則 SyncTransforms 會把它蓋回托盤。
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
            pattern.GetComponent<Rigidbody>().position=c.PatternSocket.Socket.attachTransform.position;
            Physics.SyncTransforms(); yield return new WaitForSecondsRealtime(.7f);
            Assert.That(c.Rule.PatternCount,Is.EqualTo(1),c.Rule.Phase.ToString()); Assert.IsTrue(pattern.IsLocked);
        }
        [UnityTest] public IEnumerator StaleControllerCannotReportIntoNewSession()
        {
            var old=c; LevelSession.Report(new LevelResult{Cleared=false}); LevelSession.Exit();
            LevelSession.Begin(new LevelContext(LevelCatalog.Get(LevelId.Strata)),null);
            Assert.IsFalse(old.BeginPlay()); Assert.IsFalse(old.SetPaused(true)); Assert.IsFalse(LevelSession.HasReported); yield return null;
        }
    }
#endif
}

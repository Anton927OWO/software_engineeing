using System.Linq;
using NUnit.Framework;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace XunJiYiDa.Levels.Strata.XR.Tests
{
    public sealed class StrataXRSceneTests
    {
        const string Path = "Assets/Levels/Strata/XR/L_Strata_XR.unity";
        [Test] public void SceneHasOnlyLevelContentAndCommonInteractionComponents()
        {
            var scene=EditorSceneManager.OpenPreviewScene(Path);
            try
            {
                var roots=scene.GetRootGameObjects();
                Assert.That(roots.Count(r=>r.GetComponent<XRLevelRoot>()!=null),Is.EqualTo(1));
                Assert.That(roots.SelectMany(r=>r.GetComponentsInChildren<Camera>(true)),Is.Empty);
                Assert.That(roots.SelectMany(r=>r.GetComponentsInChildren<AudioListener>(true)),Is.Empty);
                Assert.That(roots.SelectMany(r=>r.GetComponentsInChildren<XRGrabbable>(true)).Count(),Is.EqualTo(6));
                Assert.That(roots.SelectMany(r=>r.GetComponentsInChildren<XRSnapSocket>(true)).Count(),Is.EqualTo(5));
                Assert.That(roots.SelectMany(r=>r.GetComponentsInChildren<LevelTestLauncher>(true)).Count(),Is.EqualTo(1));
                Assert.That(roots.SelectMany(r=>r.GetComponentsInChildren<ArtifactExhibit>(true)).Count(),Is.EqualTo(1));
                foreach(var socket in roots.SelectMany(r=>r.GetComponentsInChildren<XRSnapSocket>(true)))
                { var so=new SerializedObject(socket); Assert.IsFalse(so.FindProperty("lockOnAccept").boolValue); Assert.IsFalse(so.FindProperty("singleUse").boolValue); Assert.IsNotNull(socket.GetComponent<BoxCollider>()); }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        [Test] public void EachStepOfTheTerraceBelongsToOneLayerOnly()
        {
            var scene=EditorSceneManager.OpenPreviewScene(Path);
            try
            {
                var sockets=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<XRSnapSocket>(true)).Where(s=>s.name.StartsWith("LayerSocket_")).OrderBy(s=>s.name).ToArray();
                Assert.That(sockets.Length,Is.EqualTo(4));
                for(int i=1;i<4;i++)
                {
                    Assert.That(sockets[i].transform.position.y,Is.LessThan(sockets[i-1].transform.position.y),"越下層越低");
                    Assert.That(sockets[i].transform.position.z,Is.LessThan(sockets[i-1].transform.position.z),"越下層越靠近玩家");
                    Assert.IsNotNull(sockets[i].GetComponent<StrataLayerZone>());
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        [Test] public void ExhibitTextsStayWithinThreeShortLines()
        {
            var data=AssetDatabase.LoadAssetAtPath<StrataXRContent>("Assets/Levels/Strata/XR/Data/StrataXRContent.asset");
            for(int i=0;i<3;i++)
            {
                Assert.That(data.ExhibitText(i),Is.Not.Empty); Assert.That(data.LayerClue(i),Is.Not.Empty);
                foreach(var line in data.ExhibitText(i).Split('\n'))Assert.That(System.Text.RegularExpressions.Regex.Replace(line,"<[^>]+>","").Length,Is.LessThanOrEqualTo(21),line);
            }
        }
        [Test] public void KnowledgeAndPatternSourcesMatchOriginalContentExactly()
        {
            var data=AssetDatabase.LoadAssetAtPath<StrataXRContent>("Assets/Levels/Strata/XR/Data/StrataXRContent.asset");
            var original=new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Levels/Strata/Resources/StrataKnowledgeCatalog.asset"));
            for(int i=0;i<3;i++)
            {
                var e=original.FindProperty("entries").GetArrayElementAtIndex(i); var card=data.Card(i);
                Assert.That(card.Id,Is.EqualTo(e.FindPropertyRelative("id").stringValue));
                Assert.That(card.Title,Is.EqualTo(e.FindPropertyRelative("title").stringValue));
                Assert.That(card.Body,Is.EqualTo(e.FindPropertyRelative("body").stringValue));
                Assert.That(card.Source,Is.EqualTo(e.FindPropertyRelative("source").stringValue));
                Assert.That(card.Image,Is.EqualTo(e.FindPropertyRelative("image").objectReferenceValue));
            }
            var questions=new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Levels/Strata/StrataPatternQuestionSet.asset"));
            Assert.That(data.PatternNotice,Is.EqualTo(questions.FindProperty("contentNotice").stringValue));
            Assert.That(data.PatternSource,Is.EqualTo(questions.FindProperty("source").stringValue));
            for(int i=0;i<3;i++)
            { var q=questions.FindProperty("questions").GetArrayElementAtIndex(i); Assert.That(data.Pattern(i),Is.EqualTo(q.FindPropertyRelative("artifactImage").objectReferenceValue)); Assert.That(data.Region(i),Is.EqualTo(q.FindPropertyRelative("focusRegion").rectValue)); }
        }
        [Test] public void BootSceneNameAndAudioReferencesAreReadyWithoutChangingBuildSettings()
        {
            Assert.That(LevelCatalog.Get(LevelId.Strata).XRSceneName,Is.EqualTo("L_Strata_XR"));
            Assert.IsTrue(SceneLoader.Exists("L_Strata_XR"));
            var scene=EditorSceneManager.OpenPreviewScene(Path);
            try
            {
                var audio=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<StrataXRAudio>(true)).Single();
                var so=new SerializedObject(audio);
                foreach(string name in new[]{"buttonClick","correct","incorrect","failure","stageSwitch","levelBgm"})Assert.IsNotNull(so.FindProperty(name).objectReferenceValue,name);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}

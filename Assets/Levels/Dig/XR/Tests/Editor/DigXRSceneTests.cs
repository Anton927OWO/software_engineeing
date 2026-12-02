using System.Linq;
using NUnit.Framework;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace XunJiYiDa.Levels.Dig.XR.Tests
{
    public sealed class DigXRSceneTests
    {
        const string ScenePath = "Assets/Levels/Dig/XR/L_Dig_XR.unity";
        Scene scene;

        [SetUp]
        public void OpenGraybox()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath));
            scene = EditorSceneManager.OpenPreviewScene(ScenePath);
        }

        [TearDown]
        public void CloseGraybox()
        {
            if (!scene.IsValid() || !scene.isLoaded) return;
            foreach (var filter in All<MeshFilter>())
                if (filter.sharedMesh != null && !AssetDatabase.Contains(filter.sharedMesh))
                    Object.DestroyImmediate(filter.sharedMesh);
            EditorSceneManager.ClosePreviewScene(scene);
        }

        T[] All<T>() where T : Component => scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        [Test]
        public void SceneContainsIndependentLauncherAndSharedBrush_WithoutPlayerObjects()
        {
            Assert.That(scene.GetRootGameObjects().Length, Is.EqualTo(1));
            Assert.That(All<XRLevelRoot>().Length, Is.EqualTo(1));
            Assert.That(All<LevelTestLauncher>().Length, Is.EqualTo(1));
            Assert.That(All<DigXRController>().Length, Is.EqualTo(1));
            Assert.That(All<DigXRFlow>().Length, Is.EqualTo(1));
            Assert.That(All<DigXRAudio>().Length, Is.EqualTo(1));
            Assert.That(All<DigArtifactView>().Length, Is.EqualTo(3));
            Assert.That(All<DigXRGrayboxUI>().Length, Is.EqualTo(1));
            Assert.That(All<DigXRBrushSurface>().Length, Is.EqualTo(3));
            Assert.That(All<DigSoilMeshView>().Length, Is.EqualTo(3));
            Assert.That(All<BrushTool>().Length, Is.EqualTo(1));
            Assert.That(All<XRGrabbable>().Length, Is.EqualTo(1));
            Assert.IsEmpty(All<Camera>());
            Assert.IsEmpty(All<AudioListener>());
            Assert.IsEmpty(All<MRCore>());
            Assert.IsFalse(All<MonoBehaviour>().Any(component => component != null && component.GetType().Name == "EventSystem"));
            var launcher = new SerializedObject(All<LevelTestLauncher>().Single());
            Assert.That(launcher.FindProperty("levelId").enumValueIndex, Is.EqualTo((int)LevelId.Dig));
            Assert.IsFalse(All<MonoBehaviour>().Any(component => component == null), "場景不能有遺失腳本。");
        }

        [Test]
        public void BootNamesKnowledgeSourcesAndAudioReferences_AreReadyWithoutRegistration()
        {
            Assert.That(LevelCatalog.Get(LevelId.Dig).XRSceneName, Is.EqualTo("L_Dig_XR"));
            Assert.IsTrue(SceneLoader.Exists("L_Dig_XR"));
            var content = new SerializedObject(All<DigXRFlow>().Single()).FindProperty("knowledge").objectReferenceValue as DigXRKnowledgeCatalog;
            Assert.IsNotNull(content);
            Assert.That(content.Count, Is.EqualTo(3));
            var original = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Levels/Dig/DigArtifactCatalog.asset"));
            var sourceEntries = original.FindProperty("entries");
            for (int i = 0; i < 3; i++)
            {
                var item = sourceEntries.GetArrayElementAtIndex(i);
                Assert.That(content.Get(i).Body, Is.EqualTo(item.FindPropertyRelative("introduction").stringValue));
                Assert.That(content.Get(i).Source, Is.EqualTo(item.FindPropertyRelative("source").stringValue));
                Assert.IsNotNull(content.Get(i).Illustration);
            }
            var audio = new SerializedObject(All<DigXRAudio>().Single());
            foreach (string name in new[] { "buttonClick", "brushLoop", "artifactDiscovery", "artifactDamage", "challengeSuccess", "challengeFailure", "levelBgm" })
                Assert.IsNotNull(audio.FindProperty(name).objectReferenceValue, name);
        }

        [Test]
        public void LocalCleaningChangesOnlyItsMesh_AndResetRestoresCover()
        {
            var controller = All<DigXRController>().Single();
            var surfaces = All<DigXRBrushSurface>();
            controller.Initialize(surfaces);
            var views = All<DigSoilMeshView>();
            var previews = views.Select(view => view.GetComponent<MeshFilter>().sharedMesh).ToArray();
            var previewVertices = previews[0].vertices;
            foreach (var view in views) view.Refresh();
            var original = views.Select(view => view.GetComponent<MeshFilter>().sharedMesh.vertices).ToArray();
            controller.BeginChallenge();
            controller.Rule.GetGrid(0).Brush(-.10, -.014375, .10, -.014375, .026, 1);
            views[0].Refresh();
            var changed = views[0].GetComponent<MeshFilter>().sharedMesh.vertices;
            Assert.IsTrue(changed.Where((vertex, index) => vertex.y < original[0][index].y).Any());
            Assert.IsTrue(changed.Where((vertex, index) => vertex == original[0][index]).Any(), "未刷到的格子需保留。");
            CollectionAssert.AreEqual(original[1], views[1].GetComponent<MeshFilter>().sharedMesh.vertices);
            CollectionAssert.AreEqual(original[2], views[2].GetComponent<MeshFilter>().sharedMesh.vertices);
            CollectionAssert.AreEqual(previewVertices, previews[0].vertices, "不得修改磁碟上的共用預覽網格。");
            controller.ResetChallenge();
            views[0].Refresh();
            CollectionAssert.AreEqual(original[0], views[0].GetComponent<MeshFilter>().sharedMesh.vertices);
        }

        [Test]
        public void SoilUsesThreeStableTriggers_AndNoPerCellOrArtifactColliders()
        {
            foreach (var surface in All<DigXRBrushSurface>())
            {
                var colliders = surface.GetComponentsInChildren<Collider>();
                Assert.That(colliders.Length, Is.EqualTo(1));
                Assert.IsTrue(colliders[0].isTrigger);
                Assert.That(surface.transform.lossyScale, Is.EqualTo(Vector3.one));
            }
            Assert.IsEmpty(All<MeshCollider>());
            Assert.That(All<DigSoilMeshView>().Sum(view => view.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3), Is.LessThan(100000));
        }
    }
}

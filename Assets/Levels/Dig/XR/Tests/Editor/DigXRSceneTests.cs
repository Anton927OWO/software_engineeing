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
        public void FloorConstraint_ProtectsHandleAsWellAsHead_WhenTilted()
        {
            var tool = All<BrushTool>().Single();
            var grab = tool.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            var floor = All<DigXRBrushSurface>().Single().GetComponentsInChildren<BoxCollider>().Single(c => !c.isTrigger);
            var constraint = tool.GetComponent<DigBrushFloorConstraint>();
            foreach (float angle in new[] { -90f, -60f, 0f, 60f, 90f })
            {
                var pose = new Pose(floor.bounds.center + Vector3.up * .025f, Quaternion.Euler(angle, 0, 0));
                var scale = Vector3.one;
                constraint.Process(grab, UnityEngine.XR.Interaction.Toolkit.XRInteractionUpdateOrder.UpdatePhase.Dynamic, ref pose, ref scale);
                foreach (var collider in tool.GetComponentsInChildren<BoxCollider>().Where(c => !c.isTrigger && c.enabled))
                for (int corner = 0; corner < 8; corner++)
                {
                    var sign = new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1);
                    var local = tool.transform.InverseTransformPoint(collider.transform.TransformPoint(collider.center + Vector3.Scale(collider.size * .5f, sign)));
                    float y = (pose.position + pose.rotation * local).y;
                    Assert.That(y, Is.GreaterThanOrEqualTo(floor.bounds.max.y - .0001f), $"傾角{angle}，{collider.name}穿底");
                }
            }
        }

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
            Assert.That(All<DigXRBrushSurface>().Length, Is.EqualTo(1));
            Assert.That(All<DigSoilMeshView>().Length, Is.EqualTo(1));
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
                // MR 版說明是 2D 版的精簡版：最多兩行，每行不超過面板寬度，避免自動斷行留下孤字。
                var lines = content.Get(i).Body.Split('\n');
                Assert.That(lines.Length, Is.LessThanOrEqualTo(2));
                Assert.That(lines.Max(line => line.Length), Is.LessThanOrEqualTo(21), content.Get(i).Title);
                Assert.That(content.Get(i).Title + content.Get(i).Body, Does.Not.Contain("人臉"), "插圖上沒有人臉紋飾，說明不能提到。");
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


            CollectionAssert.AreEqual(previewVertices, previews[0].vertices, "不得修改磁碟上的共用預覽網格。");
            controller.ResetChallenge();
            views[0].Refresh();
            CollectionAssert.AreEqual(original[0], views[0].GetComponent<MeshFilter>().sharedMesh.vertices);
        }

        [Test]
        public void SoilUsesOneContinuousStableTrigger_AndNoPerCellOrArtifactColliders()
        {
            foreach (var surface in All<DigXRBrushSurface>())
            {
                var colliders = surface.GetComponentsInChildren<Collider>();
                Assert.That(colliders.Count(collider => collider.isTrigger), Is.EqualTo(1));
                Assert.That(colliders.Count(collider => !collider.isTrigger), Is.EqualTo(1), "固定盤底是明確核准的第二個碰撞體，不能產生逐格或文物碰撞體。");
                Assert.That(colliders.OfType<BoxCollider>().Single(collider => !collider.isTrigger).size.y, Is.EqualTo(.018f));
                Assert.That(surface.transform.lossyScale, Is.EqualTo(Vector3.one));
            }
            Assert.IsEmpty(All<MeshCollider>());
            Assert.That(All<DigSoilMeshView>().Sum(view => view.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3), Is.LessThan(100000));
        }
    }
}

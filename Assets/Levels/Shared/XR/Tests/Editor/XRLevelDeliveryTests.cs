using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace XunJiYiDa.Levels.Shared.XR.Tests
{
    public sealed class XRLevelDeliveryTests
    {
        [TestCase("Timeline")]
        [TestCase("Finale")]
        [TestCase("Train")]
        public void SceneIsAvailableForStandaloneAndIntegration(string level)
        {
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>($"Assets/Levels/{level}/XR/L_{level}_XR.unity");
            Assert.That(scene, Is.Not.Null, $"{level} 必須有獨立的 MR 場景");
        }

        [Test]
        public void SharedPanelIsInstallableAsPrefab()
        {
            var panel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Levels/Shared/XR/Prefabs/XRLevelUI.prefab");
            Assert.That(panel, Is.Not.Null, "關卡應可直接拖入共用面板");
        }
    }
}

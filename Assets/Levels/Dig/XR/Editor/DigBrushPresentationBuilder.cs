using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace XunJiYiDa.Levels.Dig.XR.Editor
{
    /// <summary>使用者核准的清刷範圍／效率調整；其餘玩法值維持原設定。</summary>
    public static class DigBrushPresentationBuilder
    {
        [MenuItem("尋跡宜大/MR 原型/關卡/考古小隊－套用細緻清刷呈現")]
        public static void Build()
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(EditorApplication.isPlaying||scene.path!="Assets/Levels/Dig/XR/L_Dig_XR.unity")throw new InvalidOperationException("請停止Play並開啟Dig場景。");
            Apply(scene);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        public static void Apply(UnityEngine.SceneManagement.Scene scene)
        {
            var root=scene.GetRootGameObjects().Single(r=>r.GetComponent<TrackingNIU.XR.XRLevelRoot>()!=null);
            var controller=new SerializedObject(root.GetComponentInChildren<DigXRController>(true));
            controller.FindProperty("removalPerSecond").floatValue=8;controller.ApplyModifiedPropertiesWithoutUndo();
            var brush=new SerializedObject(root.GetComponentInChildren<TrackingNIU.XR.BrushTool>(true));
            brush.FindProperty("radius").floatValue=15f / 1023f * .9f;brush.ApplyModifiedPropertiesWithoutUndo();
            const string folder="Assets/Levels/Dig/XR/GeneratedModels/";
            string imagePath=folder+"CompactedEarthDetail.png";
            if(!System.IO.File.Exists(imagePath))
            {
                var texture=new Texture2D(128,128,TextureFormat.RGB24,false);
                for(int y=0;y<128;y++)for(int x=0;x<128;x++)
                {
                    float grain=(Mathf.PerlinNoise(x*.14f,y*.14f)-.5f)*.065f;
                    texture.SetPixel(x,y,new Color(.48f+grain,.39f+grain,.28f+grain));
                }
                texture.Apply();System.IO.File.WriteAllBytes(imagePath,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(imagePath);
                var importer=(TextureImporter)AssetImporter.GetAtPath(imagePath);importer.wrapMode=TextureWrapMode.Repeat;importer.mipmapEnabled=true;importer.SaveAndReimport();
            }
            var floor=AssetDatabase.LoadAssetAtPath<Material>(folder+"CompactedEarth.mat");
            floor.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(imagePath));floor.SetColor("_BaseColor",Color.white);
            floor.SetTextureScale("_BaseMap",new Vector2(5,3));floor.SetFloat("_Smoothness",0);EditorUtility.SetDirty(floor);
            string wallPath=folder+"SoilCutFace.mat";var wall=AssetDatabase.LoadAssetAtPath<Material>(wallPath);
            if(wall==null){wall=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(wall,wallPath);}
            wall.SetColor("_BaseColor",new Color(.36f,.245f,.15f));wall.SetFloat("_Smoothness",0);EditorUtility.SetDirty(wall);
            var ground=root.GetComponentInChildren<DigClearedGroundView>(true);
            ground.GetComponent<MeshRenderer>().sharedMaterials=new[]{floor,wall};
            ConfigureDust(root, folder);
            AssetDatabase.SaveAssets();
        }
        static void ConfigureDust(GameObject root, string folder)
        {
            string path = folder + "BrushDust.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }
            string texturePath = folder + "BrushDustSoft.png";
            if (!System.IO.File.Exists(texturePath))
            {
                var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                {
                    float distance = new Vector2((x - 15.5f) / 15.5f, (y - 15.5f) / 15.5f).magnitude;
                    texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1 - distance) * 2)));
                }
                texture.Apply(); System.IO.File.WriteAllBytes(texturePath, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture); AssetDatabase.ImportAsset(texturePath);
                var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
                importer.alphaIsTransparency = true; importer.wrapMode = TextureWrapMode.Clamp; importer.SaveAndReimport();
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            material.SetFloat("_Surface", 1);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = 3000;
            EditorUtility.SetDirty(material);
            var child = root.transform.Find("BrushDustVisual");
            if (child == null)
            {
                var go = new GameObject("BrushDustVisual");
                go.transform.SetParent(root.transform, false);
                child = go.transform;
            }
            var particles = child.GetComponent<ParticleSystem>();
            if (particles == null) particles = child.gameObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particles.useAutoRandomSeed = false; particles.randomSeed = 719;
            var main = particles.main;
            main.playOnAwake = false; main.loop = false; main.maxParticles = 48;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = .045f; main.startSpeed = 0;
            var emission = particles.emission; emission.enabled = false;
            var shape = particles.shape; shape.enabled = false;
            var size = particles.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
            var color = particles.colorOverLifetime; color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            color.color = gradient;
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var view = child.GetComponent<DigBrushDustView>();
            if (view == null) view = child.gameObject.AddComponent<DigBrushDustView>();
            view.Configure(root.GetComponentInChildren<DigXRController>(true), root.GetComponentInChildren<DigXRBrushSurface>(true),
                root.GetComponentInChildren<TrackingNIU.XR.BrushTool>(true), particles);
        }
    }
}

using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace XunJiYiDa.Levels.Strata.XR.Editor
{
    /// <summary>陶片視覺尺寸與吸附落點適配；不改插槽範圍或配對規則。</summary>
    public static class StrataPatternSolidBuilder
    {
        [MenuItem("尋跡宜大/MR 原型/關卡/地層解碼－修正紋飾陶片厚度")]
        public static void Build()
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(EditorApplication.isPlaying || scene.path!="Assets/Levels/Strata/XR/L_Strata_XR.unity")throw new InvalidOperationException("請停止Play並開啟Strata場景。");
            const string materialPath="Assets/Levels/Strata/XR/Materials/PatternClayBody.mat";
            var clay=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(clay==null){clay=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(clay,materialPath);}
            clay.SetColor("_BaseColor",new Color(.48f,.29f,.17f));clay.SetFloat("_Smoothness",.1f);EditorUtility.SetDirty(clay);
            for(int i=0;i<3;i++)
            {
                string path="Assets/Levels/Strata/XR/Prefabs/StrataPatternArt_"+i+".prefab";
                var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var body=root.transform.Find("Card");
                    body.localPosition=Vector3.zero;body.localRotation=Quaternion.identity;body.localScale=Vector3.one;
                    var bounds=new Bounds();bool any=false;
                    foreach(var filter in body.GetComponentsInChildren<MeshFilter>(true))foreach(var vertex in filter.sharedMesh.vertices)
                    {
                        var p=root.transform.InverseTransformPoint(filter.transform.TransformPoint(vertex));
                        if(!any){bounds=new Bounds(p,Vector3.zero);any=true;}else bounds.Encapsulate(p);
                    }
                    if(!any)throw new InvalidOperationException("卡片底板沒有網格。");
                    var scale=new Vector3(.17f/bounds.size.x,.022f/bounds.size.y,.085f/bounds.size.z);
                    body.localScale=scale;body.localPosition=-Vector3.Scale(bounds.center,scale);
                    foreach(var renderer in body.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        renderer.sharedMaterials=Enumerable.Repeat(clay,renderer.sharedMaterials.Length).ToArray();
                        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                    var image=root.transform.Find("OriginalPatternImage");image.localPosition=new Vector3(0,.013f,0);
                    PrefabUtility.SaveAsPrefabAsset(root,path);
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            var controller=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<StrataXRController>(true)).Single();
            var config=new SerializedObject(controller);var stage=((GameObject)config.FindProperty("patternRoot").objectReferenceValue).transform;
            var display=stage.Find("PotteryDisplay");var collider=display.GetComponent<BoxCollider>();
            var top=display.TransformPoint(collider.center+Vector3.up*collider.size.y*.5f);
            var socket=controller.PatternSocket.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor>();
            // 外層抓取碰撞體高2.5cm；底面在座面上保留2mm間隙，圖面高於陶片頂面。
            socket.attachTransform.position=top+stage.up*.0145f;
            EditorUtility.SetDirty(clay);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
    }
}

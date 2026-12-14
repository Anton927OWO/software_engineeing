using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace XunJiYiDa.Levels.Strata.XR.Editor
{
    /// <summary>只調整外觀對齊與標示，不更動任何遊戲判定區。</summary>
    public static class StrataReadabilityBuilder
    {
        const string Folder="Assets/Levels/Strata/XR/Materials/";
        [MenuItem("尋跡宜大/MR 原型/關卡/地層解碼－修正模型標示")]
        public static void Build()
        {
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlaying || scene.path!="Assets/Levels/Strata/XR/L_Strata_XR.unity")throw new InvalidOperationException("請停止Play並開啟Strata場景。");
            Apply(scene);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        static Material Mat(string name,string hex)
        {
            string path=Folder+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,path);}
            ColorUtility.TryParseHtmlString(hex,out var color);material.SetColor("_BaseColor",color);material.SetFloat("_Smoothness",0);EditorUtility.SetDirty(material);return material;
        }
        static GameObject Box(Transform parent,string name,Vector3 pos,Vector3 size,Material material)
        {
            var existing=parent.Find(name);GameObject go;
            if(existing!=null)go=existing.gameObject;
            else{go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());}
            go.transform.localPosition=pos;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;go.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;return go;
        }
        public static void Apply(Scene scene)
        {
            var controller=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<StrataXRController>(true)).Single();
            var config=new SerializedObject(controller);var stage=((GameObject)config.FindProperty("layerRoot").objectReferenceValue).transform;
            var section=stage.GetComponentsInChildren<StrataModelSlot>(true).Single(s=>s.name=="LayerSectionModelSlot");
            if(section.ModelPrefab!=null)
            {
                var model=UnityEngine.Object.Instantiate(section.ModelPrefab);try
                {
                    model.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);model.transform.localScale=Vector3.one;
                    bool any=false;var bounds=new Bounds();
                    foreach(var filter in model.GetComponentsInChildren<MeshFilter>(true))foreach(var vertex in filter.sharedMesh.vertices)
                    {
                        var point=model.transform.InverseTransformPoint(filter.transform.TransformPoint(vertex));
                        if(!any){bounds=new Bounds(point,Vector3.zero);any=true;}else bounds.Encapsulate(point);
                    }
                    if(!any)throw new InvalidOperationException("地層模型沒有網格。");
                    var scale=new Vector3(.42f/bounds.size.x,.39f/bounds.size.y,.09f/bounds.size.z);
                    var settings=new SerializedObject(section);settings.FindProperty("autoFit").boolValue=false;
                    settings.FindProperty("modelScale").vector3Value=scale;
                    settings.FindProperty("modelOffset").vector3Value=-Vector3.Scale(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z),scale);
                    settings.ApplyModifiedPropertiesWithoutUndo();
                }
                finally{UnityEngine.Object.DestroyImmediate(model);}
            }
            for(int i=0;i<4;i++)
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Layer"+i+".mat");
                Box(stage,"ReadableLayerBand_"+i,new Vector3(-.23f,.35f-i*.1f,.121f),new Vector3(.42f,.09f,.002f),material);
            }
            var dark=Mat("ReadableCaption","#443426");
            for(int i=0;i<3;i++)
            {
                var item=controller.Artifacts[i];var feedback=item.GetComponent<StrataXRGrabFeedback>();var fields=new SerializedObject(feedback);
                var anchor=item.transform.Find("ArtifactCaptionAnchor");
                if(anchor==null){anchor=new GameObject("ArtifactCaptionAnchor").transform;anchor.SetParent(item.transform,false);}
                anchor.localPosition=new Vector3(0,.025f,.13f);
                Box(anchor,"CaptionBacking",new Vector3(0,0,.004f),new Vector3(.18f,.050f,.003f),dark);
                foreach(string field in new[]{"nameIndicator","completedIndicator"})
                {
                    var label=(GameObject)fields.FindProperty(field).objectReferenceValue;if(label==null)continue;
                    label.transform.SetParent(anchor,false);label.transform.localPosition=Vector3.zero;label.transform.localRotation=Quaternion.identity;
                    var text=label.GetComponent<TextMeshPro>();text.color=new Color(1,.96f,.86f);text.rectTransform.sizeDelta=new Vector2(.172f,.045f);
                    text.fontSizeMax=.32f;text.enableAutoSizing=true;text.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                fields.FindProperty("captionAnchor").objectReferenceValue=anchor;fields.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}

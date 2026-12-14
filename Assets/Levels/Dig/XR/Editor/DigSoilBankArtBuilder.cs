using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace XunJiYiDa.Levels.Dig.XR.Editor
{
    /// <summary>原比例小土堆組合；純渲染，完全位於清刷範圍外。</summary>
    public static class DigSoilBankArtBuilder
    {
        [MenuItem("尋跡宜大/MR 原型/關卡/考古小隊－整理外圍土堆")]
        public static void Build()
        {
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlaying || scene.path!="Assets/Levels/Dig/XR/L_Dig_XR.unity")throw new InvalidOperationException("請停止Play並開啟Dig場景。");
            Apply(scene);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        public static void Apply(Scene scene)
        {
            const string folder="Assets/Levels/Dig/XR/GeneratedModels/";
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(folder+"SoilMound_Visual.prefab");
            if(source==null)throw new InvalidOperationException("請先套用共用土堆素材。");
            var root=scene.GetRootGameObjects().Single(g=>g.GetComponent<TrackingNIU.XR.XRLevelRoot>()!=null);
            foreach(int side in new[]{-1,1})
            {
                string name=side<0?"SoilBankCluster_Left":"SoilBankCluster_Right";
                var cluster=new GameObject(name);
                try
                {
                    for(int i=0;i<3;i++)
                    {
                        var holder=new GameObject("Mound_"+i).transform;holder.SetParent(cluster.transform,false);
                        holder.localPosition=new Vector3((i==1?.012f:i==2?-.005f:0)*side,0,(i-1)*.15f);
                        holder.localRotation=Quaternion.Euler(0,new[]{22f,-34f,56f}[i]*side,0);
                        var model=(GameObject)PrefabUtility.InstantiatePrefab(source,holder);
                        model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.identity;model.transform.localScale=Vector3.one;
                        bool any=false;var bounds=new Bounds();
                        foreach(var filter in model.GetComponentsInChildren<MeshFilter>(true))foreach(var vertex in filter.sharedMesh.vertices)
                        {
                            var p=model.transform.InverseTransformPoint(filter.transform.TransformPoint(vertex));
                            if(!any){bounds=new Bounds(p,Vector3.zero);any=true;}else bounds.Encapsulate(p);
                        }
                        float size=new[]{.11f,.125f,.105f}[i];float scale=size/Mathf.Max(bounds.size.x,bounds.size.z);
                        model.transform.localScale=Vector3.one*scale;
                        model.transform.localPosition=-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale;
                        foreach(var collider in model.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(collider);
                    }
                    var prefab=PrefabUtility.SaveAsPrefabAsset(cluster,folder+name+".prefab");
                    var bank=root.transform.Find(side<0?"ImportedSoilBank_Left":"ImportedSoilBank_Right");
                    bank.localPosition=new Vector3(side*.56f,.014f,0);
                    var fields=new SerializedObject(bank.GetComponent<DigModelSlot>());
                    fields.FindProperty("modelPrefab").objectReferenceValue=prefab;
                    fields.FindProperty("autoFit").boolValue=false;
                    fields.FindProperty("modelScale").vector3Value=Vector3.one;
                    fields.FindProperty("modelRotation").vector3Value=Vector3.zero;
                    fields.FindProperty("modelOffset").vector3Value=Vector3.zero;
                    fields.ApplyModifiedPropertiesWithoutUndo();
                }
                finally{UnityEngine.Object.DestroyImmediate(cluster);}
            }
        }
    }
}

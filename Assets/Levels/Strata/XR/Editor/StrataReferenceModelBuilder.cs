using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace XunJiYiDa.Levels.Strata.XR.Editor
{
public static class StrataReferenceModelBuilder
{
 [MenuItem("尋跡宜大/MR 原型/關卡/地層解碼－依原圖重建文物外觀")]
 public static void Build(){System.IO.Directory.CreateDirectory("Logs/ModelUpgrade");Strata();}
 static string folder;
 static Shader shader;
 static void Init(string level){folder="Assets/Levels/"+level+"/XR/GeneratedModels";System.IO.Directory.CreateDirectory(folder);AssetDatabase.Refresh();shader=Shader.Find("Universal Render Pipeline/Lit");if(shader==null)throw new Exception("缺少URP Lit");}
 static Material Material(string name,Color color,Texture texture=null){string p=folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(m==null){m=new Material(shader);AssetDatabase.CreateAsset(m,p);}m.SetColor("_BaseColor",color);m.SetTexture("_BaseMap",texture);m.SetFloat("_Smoothness",.16f);EditorUtility.SetDirty(m);return m;}
 static Mesh SaveMesh(string name,List<Vector3> v,List<Vector2> uv,List<int> face,List<int> side){var m=new Mesh{name=name};m.SetVertices(v);m.SetUVs(0,uv);m.subMeshCount=2;m.SetTriangles(face,0);m.SetTriangles(side,1);m.RecalculateNormals();m.RecalculateBounds();if(m.triangles.Length/3>5000)throw new Exception(name+"超過5000面");string p=folder+"/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(p);if(old==null)AssetDatabase.CreateAsset(m,p);else{old.Clear();old.vertices=m.vertices;old.uv=m.uv;old.subMeshCount=2;old.SetTriangles(m.GetTriangles(0),0);old.SetTriangles(m.GetTriangles(1),1);old.RecalculateNormals();old.RecalculateBounds();old.UploadMeshData(false);EditorUtility.SetDirty(old);UnityEngine.Object.DestroyImmediate(m);m=old;}return m;}
 static GameObject Prefab(string name,Mesh mesh,Material front,Material edge){var go=new GameObject(name);try{go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterials=new[]{front,edge};renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;return PrefabUtility.SaveAsPrefabAsset(go,folder+"/"+name+".prefab");}finally{UnityEngine.Object.DestroyImmediate(go);}}
 public static GameObject Fragment(string name,string image,float width,float thickness,Color edge,bool brick=false){var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(image);if(sprite==null)throw new Exception(image);var sv=sprite.vertices;var st=sprite.triangles;var su=sprite.uv;
 // 原圖透明邊緣含許多孤立小島；只將最大面積的連通主體建成立體外觀。
 // 此處不修改原圖或規則遮罩。
 var parents=Enumerable.Range(0,sv.Length).ToArray();Func<int,int> find=null;find=i=>parents[i]==i?i:(parents[i]=find(parents[i]));
 for(int t=0;t<st.Length;t+=3){parents[find(st[t+1])]=find(st[t]);parents[find(st[t+2])]=find(st[t]);}
 var areas=new Dictionary<int,float>();
 for(int t=0;t<st.Length;t+=3){int root=find(st[t]);var a=sv[st[t+1]]-sv[st[t]];var b=sv[st[t+2]]-sv[st[t]];float area=Mathf.Abs(a.x*b.y-a.y*b.x)*.5f;areas[root]=(areas.TryGetValue(root,out float oldArea)?oldArea:0)+area;}
 int main=areas.OrderByDescending(pair=>pair.Value).First().Key;
 var kept=st.Where(index=>find(index)==main).Distinct().ToArray();var remap=kept.Select((index,i)=>new{index,i}).ToDictionary(p=>p.index,p=>p.i);
 st=st.Where(index=>find(index)==main).Select(index=>(ushort)remap[index]).ToArray();sv=kept.Select(index=>sv[index]).ToArray();su=kept.Select(index=>su[index]).ToArray();
float minx=sv.Min(p=>p.x),maxx=sv.Max(p=>p.x),miny=sv.Min(p=>p.y),maxy=sv.Max(p=>p.y);float scale=width/(maxx-minx);var v=new List<Vector3>();var uv=new List<Vector2>();var front=new List<int>();var sides=new List<int>();int n=sv.Length;
 Func<int,float> h=i=>{float x=(sv[i].x-minx)/(maxx-minx)-.5f;return thickness+(brick?Mathf.Exp(-Mathf.Pow((x+.18f)*8,2))*.009f:x*x*.012f);};
 for(int layer=0;layer<2;layer++)for(int i=0;i<n;i++){v.Add(new Vector3((sv[i].x-(minx+maxx)*.5f)*scale,layer==0?h(i):0,-(sv[i].y-(miny+maxy)*.5f)*scale));uv.Add(su[i]);}
 var edges=new Dictionary<long,int[]>();var counts=new Dictionary<long,int>();
 for(int t=0;t<st.Length;t+=3){int a=st[t],b=st[t+1],c=st[t+2];if(Vector3.Cross(v[b]-v[a],v[c]-v[a]).y<0){int k=b;b=c;c=k;}front.AddRange(new[]{a,b,c});sides.AddRange(new[]{a+n,c+n,b+n});foreach(var e in new[]{new[]{a,b},new[]{b,c},new[]{c,a}}){long key=((long)Math.Min(e[0],e[1])<<32)|(uint)Math.Max(e[0],e[1]);edges[key]=e;counts[key]=counts.TryGetValue(key,out int count)?count+1:1;}}
 foreach(var pair in edges)if(counts[pair.Key]==1){int a=pair.Value[0],b=pair.Value[1],start=v.Count;v.AddRange(new[]{v[a],v[a+n],v[b+n],v[b]});uv.AddRange(new[]{new Vector2(0,1),new Vector2(0,0),new Vector2(1,0),new Vector2(1,1)});sides.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});}
 var mesh=SaveMesh(name,v,uv,front,sides);return Prefab(name,mesh,Material(name+"_OriginalSurface",Color.white,sprite.texture),Material(name+"_Fracture",edge));}
 static GameObject Beads(){var v=new List<Vector3>();var uv=new List<Vector2>();var teal=new List<int>();var amber=new List<int>();for(int bead=0;bead<2;bead++){int offset=v.Count;float size=bead==0?.031f:.022f;var center=bead==0?new Vector3(-.020f,.025f,.008f):new Vector3(.024f,.019f,-.012f);var rot=Quaternion.Euler(45,bead==0?-25:25,0);for(int a=0;a<=24;a++)for(int b=0;b<=16;b++){float u=a/24f*Mathf.PI*2,w=b/16f*Mathf.PI*2,r=.60f+.40f*Mathf.Cos(w);var p=new Vector3(r*Mathf.Cos(u),.70f*Mathf.Sin(w),r*Mathf.Sin(u));v.Add(center+rot*p*size);float cx=bead==0?.44f:.76f,cy=bead==0?.53f:.33f;uv.Add(new Vector2(cx+Mathf.Cos(u)*.055f,cy+Mathf.Sin(w)*.055f));}var triangles=bead==0?teal:amber;for(int a=0;a<24;a++)for(int b=0;b<16;b++){int k=offset+a*17+b;triangles.AddRange(new[]{k,k+1,k+17,k+1,k+18,k+17});}}var image=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Levels/Strata/Art/GlassBead.png");return Prefab("GlassBeadPair",SaveMesh("GlassBeadPair",v,uv,teal,amber),Material("GlassTeal",Color.white,image.texture),Material("GlassAmber",Color.white,image.texture));}
 static void SetModel(Component slot,GameObject prefab){var s=new SerializedObject(slot);s.FindProperty("modelPrefab").objectReferenceValue=prefab;s.ApplyModifiedPropertiesWithoutUndo();}
 public static object Strata(){if(EditorApplication.isPlaying)throw new Exception("先停止Play");Init("Strata");var scene=EditorSceneManager.OpenScene("Assets/Levels/Strata/XR/L_Strata_XR.unity");System.IO.File.Copy(scene.path,"Logs/ModelUpgrade/Strata-before.unity",true);var c=UnityEngine.Object.FindFirstObjectByType<XunJiYiDa.Levels.Strata.XR.StrataXRController>();var models=new[]{Fragment("BrickFragment3D","Assets/Levels/Strata/Art/BrickFragment.png",.11f,.012f,new Color(.49f,.23f,.12f),true),Beads(),Fragment("PotteryFragment3D","Assets/Levels/Strata/Art/PotteryFragment.png",.11f,.009f,new Color(.46f,.25f,.13f))};for(int i=0;i<3;i++)SetModel(c.Artifacts[i].GetComponentInChildren<XunJiYiDa.Levels.Strata.XR.StrataModelSlot>(true),models[i]);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();return models.Select(m=>new{name=m.name,triangles=m.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3}).ToArray();}
}

}

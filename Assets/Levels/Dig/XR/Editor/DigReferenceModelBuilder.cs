using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace XunJiYiDa.Levels.Dig.XR.Editor
{
public static class DigReferenceModelBuilder
{
 [MenuItem("尋跡宜大/MR 原型/關卡/考古小隊－套用3D文物外觀")]
 public static void Build(){System.IO.Directory.CreateDirectory("Logs/ModelUpgrade");Dig();}
 static string folder;
 static Shader shader;
 static void Init(string level){folder="Assets/Levels/"+level+"/XR/GeneratedModels";System.IO.Directory.CreateDirectory(folder);AssetDatabase.Refresh();shader=Shader.Find("Universal Render Pipeline/Lit");if(shader==null)throw new Exception("缺少URP Lit");}
 static Material Material(string name,Color color,Texture texture=null){string p=folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(m==null){m=new Material(shader);AssetDatabase.CreateAsset(m,p);}m.SetColor("_BaseColor",color);m.SetTexture("_BaseMap",texture);m.SetFloat("_Smoothness",.16f);EditorUtility.SetDirty(m);return m;}
 static Mesh SaveMesh(string name,List<Vector3> v,List<Vector2> uv,List<int> face,List<int> side){var m=new Mesh{name=name};m.SetVertices(v);m.SetUVs(0,uv);m.subMeshCount=2;m.SetTriangles(face,0);m.SetTriangles(side,1);m.RecalculateNormals();m.RecalculateBounds();if(m.triangles.Length/3>5000)throw new Exception(name+"超過5000面");string p=folder+"/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(p);if(old==null)AssetDatabase.CreateAsset(m,p);else{old.Clear();old.vertices=m.vertices;old.uv=m.uv;old.subMeshCount=2;old.SetTriangles(m.GetTriangles(0),0);old.SetTriangles(m.GetTriangles(1),1);old.RecalculateNormals();old.RecalculateBounds();old.UploadMeshData(false);EditorUtility.SetDirty(old);UnityEngine.Object.DestroyImmediate(m);m=old;}return m;}
 static GameObject Prefab(string name,Mesh mesh,Material front,Material edge){var go=new GameObject(name);try{go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=new[]{front,edge};return PrefabUtility.SaveAsPrefabAsset(go,folder+"/"+name+".prefab");}finally{UnityEngine.Object.DestroyImmediate(go);}}
 /// <summary>surface 是已把邊緣顏色外推的插圖，避免斷面與輪廓取到透明像素的雜色。width 對應整張插圖的寬度。</summary>
 public static GameObject Fragment(string name,string image,float width,float thickness,Texture2D surface,bool brick=false){Init("Dig");folder=TrackingNIU.XR.Editor.GeneratedModelUtility.ArtifactFolder.TrimEnd('/');var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(image);if(sprite==null)throw new Exception(image);var sv=sprite.vertices;var st=sprite.triangles;var su=sprite.uv;
 // 原圖透明邊緣含許多孤立小島；只將最大面積的連通主體建成立體外觀。
 // 此處不修改原圖或規則遮罩。
 var parents=Enumerable.Range(0,sv.Length).ToArray();Func<int,int> find=null;find=i=>parents[i]==i?i:(parents[i]=find(parents[i]));
 for(int t=0;t<st.Length;t+=3){parents[find(st[t+1])]=find(st[t]);parents[find(st[t+2])]=find(st[t]);}
 var areas=new Dictionary<int,float>();
 for(int t=0;t<st.Length;t+=3){int root=find(st[t]);var a=sv[st[t+1]]-sv[st[t]];var b=sv[st[t+2]]-sv[st[t]];float area=Mathf.Abs(a.x*b.y-a.y*b.x)*.5f;areas[root]=(areas.TryGetValue(root,out float oldArea)?oldArea:0)+area;}
 int main=areas.OrderByDescending(pair=>pair.Value).First().Key;
 var kept=st.Where(index=>find(index)==main).Distinct().ToArray();var remap=kept.Select((index,i)=>new{index,i}).ToDictionary(p=>p.index,p=>p.i);
 st=st.Where(index=>find(index)==main).Select(index=>(ushort)remap[index]).ToArray();sv=kept.Select(index=>sv[index]).ToArray();su=kept.Select(index=>su[index]).ToArray();
float minx=sv.Min(p=>p.x),maxx=sv.Max(p=>p.x),miny=sv.Min(p=>p.y),maxy=sv.Max(p=>p.y);float scale=width/sprite.bounds.size.x;var middle=(Vector2)sprite.bounds.center;var v=new List<Vector3>();var uv=new List<Vector2>();var front=new List<int>();var sides=new List<int>();int n=sv.Length;
 Func<int,float> h=i=>{float x=(sv[i].x-minx)/(maxx-minx)-.5f;return thickness+(brick?Mathf.Exp(-Mathf.Pow((x+.18f)*8,2))*.009f:x*x*.012f);};
 for(int layer=0;layer<2;layer++)for(int i=0;i<n;i++){v.Add(new Vector3((sv[i].x-middle.x)*scale,layer==0?h(i):0,(sv[i].y-middle.y)*scale));uv.Add(su[i]);}
 // 斷面從輪廓往內取色，得到有變化的陶土，而不是把邊緣一個像素拉成直條。
 Func<int,Vector2> inner=i=>Vector2.Lerp(su[i],new Vector2(.5f,.5f),.10f);
 var edges=new Dictionary<long,int[]>();var counts=new Dictionary<long,int>();
 for(int t=0;t<st.Length;t+=3){int a=st[t],b=st[t+1],c=st[t+2];if(Vector3.Cross(v[b]-v[a],v[c]-v[a]).y<0){int k=b;b=c;c=k;}front.AddRange(new[]{a,b,c});sides.AddRange(new[]{a+n,c+n,b+n});foreach(var e in new[]{new[]{a,b},new[]{b,c},new[]{c,a}}){long key=((long)Math.Min(e[0],e[1])<<32)|(uint)Math.Max(e[0],e[1]);edges[key]=e;counts[key]=counts.TryGetValue(key,out int count)?count+1:1;}}
 foreach(var pair in edges)if(counts[pair.Key]==1){int a=pair.Value[0],b=pair.Value[1],start=v.Count;v.AddRange(new[]{v[a],v[a+n],v[b+n],v[b]});uv.AddRange(new[]{su[a],inner(a),inner(b),su[b]});sides.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});}
 var mesh=SaveMesh(name,v,uv,front,sides);
 // 範圍固定為整張插圖，插槽縮放後與判定輪廓對齊。
 mesh.bounds=new Bounds(new Vector3(0,mesh.bounds.center.y,0),new Vector3(width,mesh.bounds.size.y,width));EditorUtility.SetDirty(mesh);return Prefab(name,mesh,Material(name+"_OriginalSurface",Color.white,surface),Material(name+"_Fracture",new Color(.78f,.70f,.64f),surface));}
 // 將FBX匯入的旋轉／單位留在子物件，讓插槽的XYZ適配作用於關卡座標。
 static GameObject WithImportedAxes(GameObject source)
 {
  var wrapper=new GameObject(source.name+"_Visual");
  try{
   var child=(GameObject)PrefabUtility.InstantiatePrefab(source,wrapper.transform);
   child.transform.localPosition=source.transform.localPosition;
   child.transform.localRotation=source.transform.localRotation;
   child.transform.localScale=source.transform.localScale;
   return PrefabUtility.SaveAsPrefabAsset(wrapper,folder+"/"+source.name+"_Visual.prefab");
  }finally{UnityEngine.Object.DestroyImmediate(wrapper);}
 }
 public static object Dig(){
 if(EditorApplication.isPlaying)throw new Exception("先停止Play");Init("Dig");
 var scene=EditorSceneManager.OpenScene("Assets/Levels/Dig/XR/L_Dig_XR.unity");System.IO.File.Copy(scene.path,"Logs/ModelUpgrade/Dig-before.unity",true);
 var root=scene.GetRootGameObjects().Single(r=>r.GetComponent<TrackingNIU.XR.XRLevelRoot>()!=null);
 var slots=root.GetComponentsInChildren<XunJiYiDa.Levels.Dig.XR.DigModelSlot>(true);
 var artifacts=DigArtifactArtBuilder.BuildAll();Init("Dig");
 for(int i=0;i<3;i++){
  var slot=slots.Single(v=>v.name=="ArtifactModelSlot_"+i);var model=artifacts[i];if(model==null)throw new Exception("缺少文物模型");
  var config=new SerializedObject(slot);config.FindProperty("modelPrefab").objectReferenceValue=model;config.FindProperty("modelRotation").vector3Value=Vector3.zero;config.FindProperty("placeholder").objectReferenceValue=slot.transform.Find("Graybox").gameObject;config.ApplyModifiedPropertiesWithoutUndo();
 }
 var tool=root.GetComponentInChildren<TrackingNIU.XR.BrushTool>(true);var brush=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art3D/Props/Brush.fbx");
 var markers=brush.GetComponentsInChildren<Transform>(true);Func<string,Vector3> point=name=>brush.transform.InverseTransformPoint(markers.Single(t=>t.name==name).position);
 var contact=point("BristleContact");var up=point("FaceUp")-contact;var length=Vector3.ProjectOnPlane(contact-point("HandleEnd"),up).magnitude;
 var rotation=Quaternion.Inverse(Quaternion.LookRotation(Vector3.ProjectOnPlane(contact-point("HandleEnd"),up),up));float scale=.195f/length;
 var brushSlot=tool.GetComponentInChildren<XunJiYiDa.Levels.Dig.XR.DigModelSlot>(true);var b=new SerializedObject(brushSlot);
 b.FindProperty("modelPrefab").objectReferenceValue=brush;b.FindProperty("placeholder").objectReferenceValue=brushSlot.transform.Find("Graybox").gameObject;b.FindProperty("autoFit").boolValue=false;b.FindProperty("modelScale").vector3Value=Vector3.one*scale;b.FindProperty("modelRotation").vector3Value=rotation.eulerAngles;
 b.FindProperty("modelOffset").vector3Value=brushSlot.transform.InverseTransformPoint(tool.Tip.position)-rotation*(contact*scale);b.ApplyModifiedPropertiesWithoutUndo();
 foreach(int side in new[]{-1,1}){
  string name=side<0?"ImportedSoilBank_Left":"ImportedSoilBank_Right";
  var bank=root.transform.Find(name);if(bank==null){bank=new GameObject(name).transform;bank.SetParent(root.transform,false);}
  bank.localPosition=new Vector3(side*.58f,-.025f,0);
  var slot=bank.GetComponent<XunJiYiDa.Levels.Dig.XR.DigModelSlot>();if(slot==null)slot=bank.gameObject.AddComponent<XunJiYiDa.Levels.Dig.XR.DigModelSlot>();
  var c=new SerializedObject(slot);c.FindProperty("modelPrefab").objectReferenceValue=WithImportedAxes(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art3D/Props/SoilMound.fbx"));c.FindProperty("modelRotation").vector3Value=Vector3.zero;c.FindProperty("fitSize").vector3Value=new Vector3(.14f,.05f,.50f);c.ApplyModifiedPropertiesWithoutUndo();
 }
 // 純外觀底板：不能高於文物底部，亦不可與舊灰盒重疊；不動碰撞底板。
 var tray=root.transform.Find("TrayModelSlot");var replacement=tray.Find("ExcavationPlaceholder");
 if(replacement!=null){var legacy=tray.Find("Graybox");if(legacy!=null){if(legacy.GetComponentsInChildren<Collider>(true).Length>0)throw new Exception("舊土盤含碰撞，停止隱藏");legacy.gameObject.SetActive(false);}var baseVisual=replacement.Find("PitSoilBase");if(baseVisual!=null){var layoutSettings=new SerializedObject(root.GetComponentInChildren<DigContinuousLayout>(true));baseVisual.localScale=new Vector3(layoutSettings.FindProperty("width").floatValue,.002f,layoutSettings.FindProperty("depth").floatValue);var position=baseVisual.localPosition;position.y=baseVisual.parent.InverseTransformPoint(root.GetComponentInChildren<XunJiYiDa.Levels.Dig.XR.DigXRBrushSurface>(true).transform.TransformPoint(Vector3.up*(float)XunJiYiDa.Levels.Dig.XR.DigSoilProfile.Bottom)).y-.001f-baseVisual.localScale.y*.5f;baseVisual.localPosition=position;baseVisual.GetComponent<MeshRenderer>().sharedMaterial=Material("CompactedEarth",new Color(.44f,.36f,.26f));}}
 foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true))if(new[]{"ToolCloth","ShallowTray","BackRim","LeftRim","RightRim","SurroundingGround","TrenchSection","SurveyStake","SurveyCord"}.Contains(renderer.name))renderer.enabled=false;
 var groundSurface=root.GetComponentInChildren<DigXRBrushSurface>(true);
 var groundObject=groundSurface.transform.Find("ClearedGround");
 if(groundObject==null){groundObject=new GameObject("ClearedGround").transform;groundObject.SetParent(groundSurface.transform,false);}
 var groundView=groundObject.GetComponent<DigClearedGroundView>();if(groundView==null)groundView=groundObject.gameObject.AddComponent<DigClearedGroundView>();
 groundView.Configure(root.GetComponentInChildren<DigXRController>(true),groundSurface);
 groundObject.GetComponent<MeshRenderer>().sharedMaterial=Material("CompactedEarth",new Color(.44f,.36f,.26f));
 groundObject.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
 if(replacement!=null&&replacement.Find("PitSoilBase")!=null)replacement.Find("PitSoilBase").GetComponent<MeshRenderer>().enabled=false;
 DigSoilBankArtBuilder.Apply(scene);
 DigBrushPresentationBuilder.Apply(scene);
 DigExhibitBuilder.Apply(scene);
 EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
 return new{potteryTriangles=artifacts[2].GetComponent<MeshFilter>().sharedMesh.triangles.Length/3,brushContactError=Vector3.Distance(brushSlot.transform.TransformPoint(rotation*(contact*scale)+b.FindProperty("modelOffset").vector3Value),tool.Tip.position)};
 }
}

}

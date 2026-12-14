using System.Collections.Generic;
using UnityEngine;
namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>依既有土量顯示底土及清刷切面；不寫入土量、覆蓋率或其他規則。</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class DigClearedGroundView : MonoBehaviour
    {
        [SerializeField] private DigXRController controller;
        [SerializeField] private DigXRBrushSurface surface;
        Mesh mesh;
        DigSoilGrid boundGrid;
        bool[] visible;
        double[] lastSoil;
        Vector3[] baseVertices,baseNormals;
        Vector2[] baseUvs;
        readonly List<Vector3> vertices=new List<Vector3>(),normals=new List<Vector3>();
        readonly List<Vector2> uvs=new List<Vector2>();
        readonly List<int> floorTriangles=new List<int>(),wallTriangles=new List<int>();
        public void Configure(DigXRController value,DigXRBrushSurface area){controller=value;surface=area;}
        void OnEnable(){if(controller!=null)controller.Updated+=Refresh;}
        void OnDisable(){if(controller!=null)controller.Updated-=Refresh;}
        void Start()=>Refresh();
        void OnDestroy(){if(mesh!=null)Destroy(mesh);}
        void Refresh()
        {
            var grid=surface!=null?surface.Grid:null;if(grid==null)return;
            if(mesh==null||!ReferenceEquals(boundGrid,grid))Initialize(grid);
            bool changed=false;
            for(int i=0;i<visible.Length;i++)
            {
                double soil=grid.GetSoil(i);
                if(lastSoil[i]!=soil){lastSoil[i]=soil;changed=true;}
                // 與既有DigSoilMeshView收合條件一致。
                visible[i]=(float)soil<=.2f+1e-6f;
            }
            if(!changed)return;
            vertices.Clear();normals.Clear();uvs.Clear();floorTriangles.Clear();wallTriangles.Clear();
            vertices.AddRange(baseVertices);normals.AddRange(baseNormals);uvs.AddRange(baseUvs);
            for(int i=0;i<visible.Length;i++)
            {
                int v=i*4;
                if(visible[i]){floorTriangles.Add(v);floorTriangles.Add(v+1);floorTriangles.Add(v+2);floorTriangles.Add(v);floorTriangles.Add(v+2);floorTriangles.Add(v+3);continue;}
                int x=i%grid.Columns,z=i/grid.Columns;
                // 只畫內部高低差，外圍不加整片長條側板。
                if(x>0)Edge(grid,i-1,baseVertices[v],baseVertices[v+1],DigSoilMeshView.CornerHeight(grid,i,0),DigSoilMeshView.CornerHeight(grid,i,1));
                if(z<grid.Rows-1)Edge(grid,i+grid.Columns,baseVertices[v+1],baseVertices[v+2],DigSoilMeshView.CornerHeight(grid,i,1),DigSoilMeshView.CornerHeight(grid,i,2));
                if(x<grid.Columns-1)Edge(grid,i+1,baseVertices[v+2],baseVertices[v+3],DigSoilMeshView.CornerHeight(grid,i,2),DigSoilMeshView.CornerHeight(grid,i,3));
                if(z>0)Edge(grid,i-grid.Columns,baseVertices[v+3],baseVertices[v],DigSoilMeshView.CornerHeight(grid,i,3),DigSoilMeshView.CornerHeight(grid,i,0));
            }
            mesh.Clear();mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uvs);mesh.subMeshCount=2;
            mesh.SetTriangles(floorTriangles,0);mesh.SetTriangles(wallTriangles,1);mesh.RecalculateBounds();
        }
        void Initialize(DigSoilGrid grid)
        {
            if(mesh!=null)Destroy(mesh);boundGrid=grid;visible=new bool[grid.CellCount];lastSoil=new double[grid.CellCount];
            mesh=new Mesh{name="ClearedGroundVisual",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.MarkDynamic();
            baseVertices=new Vector3[grid.CellCount*4];baseNormals=new Vector3[baseVertices.Length];baseUvs=new Vector2[baseVertices.Length];
            float width=(float)grid.Width/grid.Columns,depth=(float)grid.Depth/grid.Rows;
            for(int i=0;i<grid.CellCount;i++)
            {
                lastSoil[i]=double.NaN;
                float x=(i%grid.Columns)*width-(float)grid.Width*.5f,z=(i/grid.Columns)*depth-(float)grid.Depth*.5f;
                int v=i*4;float y=(float)DigSoilProfile.Bottom-.001f;
                baseVertices[v]=new Vector3(x,y,z);baseVertices[v+1]=new Vector3(x,y,z+depth);
                baseVertices[v+2]=new Vector3(x+width,y,z+depth);baseVertices[v+3]=new Vector3(x+width,y,z);
                for(int k=0;k<4;k++){baseNormals[v+k]=Vector3.up;baseUvs[v+k]=new Vector2(baseVertices[v+k].x/(float)grid.Width+.5f,baseVertices[v+k].z/(float)grid.Depth+.5f);}
            }
            GetComponent<MeshFilter>().sharedMesh=mesh;
        }
        void Edge(DigSoilGrid grid,int neighbor,Vector3 a,Vector3 b,float highA,float highB)
        {
            float low=visible[neighbor]?(float)DigSoilProfile.Bottom-.001f:(float)grid.SurfaceHeight(neighbor);
            if(Mathf.Max(highA,highB)-low<.0001f)return;
            int start=vertices.Count;var normal=Vector3.Cross(b-a,Vector3.up).normalized;
            vertices.Add(new Vector3(a.x,low,a.z));vertices.Add(new Vector3(b.x,low,b.z));
            vertices.Add(new Vector3(b.x,Mathf.Max(low,highB),b.z));vertices.Add(new Vector3(a.x,Mathf.Max(low,highA),a.z));
            for(int k=0;k<4;k++)normals.Add(normal);
            uvs.Add(Vector2.zero);uvs.Add(Vector2.right);uvs.Add(Vector2.one);uvs.Add(Vector2.up);
            wallTriangles.Add(start);wallTriangles.Add(start+1);wallTriangles.Add(start+2);
            wallTriangles.Add(start);wallTriangles.Add(start+2);wallTriangles.Add(start+3);
        }
    }
}

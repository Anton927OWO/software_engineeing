using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>每區共用一張不透明網格，依格子土量降低高度；不建立逐格碰撞體。</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class DigSoilMeshView : MonoBehaviour
    {
        [SerializeField] private DigXRController controller;
        [SerializeField] private DigXRBrushSurface surface;

        Mesh mesh;
        Vector3[] vertices;
        double[] lastSoil;

        static readonly Vector3[] Top = { new Vector3(-.5f,1,-.5f), new Vector3(-.5f,1,.5f), new Vector3(.5f,1,.5f), new Vector3(.5f,1,-.5f) };

        void OnEnable()
        {
            if (controller != null) controller.Updated += Refresh;
        }

        void Start() => Refresh();

        void OnDisable()
        {
            if (controller != null) controller.Updated -= Refresh;
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        public void Refresh()
        {
            var grid = surface != null ? surface.Grid : null;
            if (grid == null) return;
            if (mesh == null)
            {
                mesh = CreateMesh(grid);
                mesh.MarkDynamic();
                GetComponent<MeshFilter>().sharedMesh = mesh;
                vertices = mesh.vertices;
                lastSoil = new double[grid.CellCount];
                for (int i = 0; i < lastSoil.Length; i++) lastSoil[i] = -1;
            }
            bool changed = false;
            for (int i = 0; i < grid.CellCount; i++)
            {
                double soil = grid.GetSoil(i);
                if (soil == lastSoil[i]) continue;
                lastSoil[i] = soil;
                changed = true;
            }
            if (!changed) return;
            // 鄰格的土量變動也會改變邊緣斜面；只更新渲染網格。
            for (int i = 0; i < grid.CellCount; i++) WriteCell(vertices, grid, i, (float)grid.GetSoil(i));
            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        /// <summary>供 Editor 建置灰盒預覽；執行時另建獨立網格，不修改共用資產。</summary>
        public static Mesh CreateMesh(DigSoilGrid grid)
        {
            var points = new Vector3[grid.CellCount * 4];
            var triangles = new int[grid.CellCount * 6];
            var normals = new Vector3[points.Length];
            var uvs = new Vector2[points.Length];

            for (int cell = 0; cell < grid.CellCount; cell++)
            {
                WriteCell(points, grid, cell, (float)grid.GetSoil(cell));
                for (int corner = 0; corner < 4; corner++)
                    uvs[cell * 4 + corner] = new Vector2(points[cell * 4 + corner].x / (float)grid.Width + .5f,
                        points[cell * 4 + corner].z / (float)grid.Depth + .5f);
                for (int face = 0; face < 1; face++)
                {
                    int v = cell * 4, t = cell * 6;
                    triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                    triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
                    for (int i = 0; i < 4; i++) normals[v + i] = Vector3.up;
                }
            }
            var result = new Mesh { name = "DigSoilGrid" };
            if (points.Length > 65535) result.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            result.vertices = points;
            result.triangles = triangles;
            result.normals = normals;
            result.uv = uvs;
            result.RecalculateBounds();
            return result;
        }

        /// <summary>僅柔化土面落差，文物輪廓上方維持原覆土高度與露出閘。</summary>
        public static float CornerHeight(DigSoilGrid grid, int index, int corner)
        {
            float top = (float)grid.SurfaceHeight(index);
            if (grid.CoversArtifact(index)) return top;
            int x = index % grid.Columns, z = index / grid.Columns;
            int nx = x + (corner < 2 ? -1 : 1);
            int nz = z + (corner == 0 || corner == 3 ? -1 : 1);
            float low = top;
            if (nx >= 0 && nx < grid.Columns) low = Mathf.Min(low, (float)grid.SurfaceHeight(z * grid.Columns + nx));
            if (nz >= 0 && nz < grid.Rows) low = Mathf.Min(low, (float)grid.SurfaceHeight(nz * grid.Columns + x));
            return top - Mathf.Min(.004f, (top - low) * .35f);
        }

        static void WriteCell(Vector3[] points, DigSoilGrid grid, int index, float soil)
        {
            float width = (float)grid.Width / grid.Columns, depth = (float)grid.Depth / grid.Rows;
            float x = (index % grid.Columns + .5f) * width - (float)grid.Width * .5f;
            float z = (index / grid.Columns + .5f) * depth - (float)grid.Depth * .5f;
            for (int i = 0; i < 4; i++)
            {
                // 清空格子收合成零面積，留下真正可見的缺口。
                // 與 2D 的 20% 露出閘一致；避免視覺已看見、規則卻仍算覆土。
                var unit = soil <= .2f + 1e-6f ? Vector3.zero : Top[i];
                float top = CornerHeight(grid, index, i);
                points[index * 4 + i] = new Vector3(x + unit.x * width,
                    (float)DigSoilProfile.Bottom + unit.y * (top - (float)DigSoilProfile.Bottom), z + unit.z * depth);
            }
        }
    }
}

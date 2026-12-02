using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>每區共用一張不透明網格，依格子土量降低高度；不建立逐格碰撞體。</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class DigSoilMeshView : MonoBehaviour
    {
        [SerializeField] private DigXRController controller;
        [SerializeField] private DigXRBrushSurface surface;
        [SerializeField, Min(0.001f)] private float fullHeight = 0.045f;
        [SerializeField] private float bottom = 0.003f;

        Mesh mesh;
        Vector3[] vertices;
        double[] lastSoil;

        static readonly Vector3[] Cube =
        {
            new Vector3(-.5f,0,-.5f), new Vector3(-.5f,1,-.5f), new Vector3(.5f,1,-.5f), new Vector3(.5f,0,-.5f),
            new Vector3(.5f,0,.5f), new Vector3(.5f,1,.5f), new Vector3(-.5f,1,.5f), new Vector3(-.5f,0,.5f),
            new Vector3(-.5f,0,.5f), new Vector3(-.5f,1,.5f), new Vector3(-.5f,1,-.5f), new Vector3(-.5f,0,-.5f),
            new Vector3(.5f,0,-.5f), new Vector3(.5f,1,-.5f), new Vector3(.5f,1,.5f), new Vector3(.5f,0,.5f),
            new Vector3(-.5f,1,-.5f), new Vector3(-.5f,1,.5f), new Vector3(.5f,1,.5f), new Vector3(.5f,1,-.5f),
            new Vector3(-.5f,0,.5f), new Vector3(-.5f,0,-.5f), new Vector3(.5f,0,-.5f), new Vector3(.5f,0,.5f)
        };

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
                mesh = CreateMesh(grid, fullHeight, bottom);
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
                WriteCell(vertices, grid, i, (float)soil, fullHeight, bottom);
                changed = true;
            }
            if (!changed) return;
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
        }

        /// <summary>供 Editor 建置灰盒預覽；執行時另建獨立網格，不修改共用資產。</summary>
        public static Mesh CreateMesh(DigSoilGrid grid, float height = 0.045f, float baseHeight = 0.003f)
        {
            var points = new Vector3[grid.CellCount * 24];
            var triangles = new int[grid.CellCount * 36];
            var normals = new Vector3[points.Length];
            var directions = new[] { Vector3.back, Vector3.forward, Vector3.left, Vector3.right, Vector3.up, Vector3.down };
            for (int cell = 0; cell < grid.CellCount; cell++)
            {
                WriteCell(points, grid, cell, (float)grid.GetSoil(cell), height, baseHeight);
                for (int face = 0; face < 6; face++)
                {
                    int v = cell * 24 + face * 4, t = cell * 36 + face * 6;
                    triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                    triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
                    for (int i = 0; i < 4; i++) normals[v + i] = directions[face];
                }
            }
            var result = new Mesh { name = "DigSoilGrid" };
            if (points.Length > 65535) result.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            result.vertices = points;
            result.triangles = triangles;
            result.normals = normals;
            result.RecalculateBounds();
            return result;
        }

        static void WriteCell(Vector3[] points, DigSoilGrid grid, int index, float soil, float height, float baseHeight)
        {
            float width = (float)grid.Width / grid.Columns, depth = (float)grid.Depth / grid.Rows;
            float x = (index % grid.Columns + .5f) * width - (float)grid.Width * .5f;
            float z = (index / grid.Columns + .5f) * depth - (float)grid.Depth * .5f;
            for (int i = 0; i < 24; i++)
            {
                // 清空格子收合成零面積，留下真正可見的缺口。
                var unit = soil <= 0 ? Vector3.zero : Cube[i];
                points[index * 24 + i] = new Vector3(x + unit.x * width, baseHeight + unit.y * height * soil, z + unit.z * depth);
            }
        }
    }
}

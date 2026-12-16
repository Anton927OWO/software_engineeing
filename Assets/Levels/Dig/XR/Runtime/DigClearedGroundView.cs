using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>
    /// 土層下方的底土。整面固定不動，刷開的地方由 DigSoilMeshView 沉到它下面而露出來，
    /// 不必隨刷土重建；不寫入土量、覆蓋率或其他規則。
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class DigClearedGroundView : MonoBehaviour
    {
        [SerializeField] private DigXRController controller;
        [SerializeField] private DigXRBrushSurface surface;
        Mesh mesh;

        public void Configure(DigXRController value, DigXRBrushSurface area) { controller = value; surface = area; }

        void Start()
        {
            var grid = surface != null ? surface.Grid : null;
            if (grid == null) return;
            float x = (float)grid.Width * .5f, z = (float)grid.Depth * .5f, y = (float)DigSoilProfile.Bottom - .001f;
            mesh = new Mesh { name = "ClearedGroundVisual" };
            mesh.vertices = new[] { new Vector3(-x, y, -z), new Vector3(-x, y, z), new Vector3(x, y, z), new Vector3(x, y, -z) };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace XunJiYiDa.Levels.Prologue.XR.Editor
{
    /// <summary>依材質分組累積低面數幾何，最後合併成一個多子網格的 Mesh，減少 Quest 上的 Draw Call。</summary>
    sealed class LowPolyMesh
    {
        readonly List<Vector3> _vertices = new List<Vector3>();
        readonly List<Vector3> _normals = new List<Vector3>();
        readonly List<Material> _materials = new List<Material>();
        readonly List<List<int>> _triangles = new List<List<int>>();

        public Material[] Materials => _materials.ToArray();

        /// <summary>四個點要依順時針（從外側看）排列。</summary>
        public void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Triangle(m, a, b, c);
            Triangle(m, a, c, d);
        }

        public void Triangle(Material m, Vector3 a, Vector3 b, Vector3 c)
        {
            var normal = Vector3.Cross(b - a, c - a).normalized;
            var list = Group(m);
            foreach (var v in new[] { a, b, c })
            {
                list.Add(_vertices.Count);
                _vertices.Add(v);
                _normals.Add(normal);
            }
        }

        /// <summary>方塊，省略看不到的底面。</summary>
        public void Box(Material m, Vector3 min, Vector3 max, bool bottom = false)
        {
            Prism(m, new[]
            {
                new Vector2(min.x, min.z), new Vector2(min.x, max.z), new Vector2(max.x, max.z), new Vector2(max.x, min.z),
            }, min.y, max.y);
            if (bottom)
                Quad(m, new Vector3(min.x, min.y, min.z), new Vector3(max.x, min.y, min.z),
                    new Vector3(max.x, min.y, max.z), new Vector3(min.x, min.y, max.z));
        }

        /// <summary>凸多邊形柱體，外框從上方看順時針。topInset 可以把頂面往中心縮，做出斜邊。</summary>
        public void Prism(Material m, Vector2[] outline, float y0, float y1, float topScale = 1f)
        {
            var center = Vector2.zero;
            foreach (var p in outline)
                center += p / outline.Length;
            Vector3 Low(int i) => new Vector3(outline[i % outline.Length].x, y0, outline[i % outline.Length].y);
            Vector3 High(int i)
            {
                var p = center + (outline[i % outline.Length] - center) * topScale;
                return new Vector3(p.x, y1, p.y);
            }
            for (var i = 0; i < outline.Length; i++)
            {
                if (y1 > y0)
                    Quad(m, Low(i + 1), High(i + 1), High(i), Low(i));
                if (i > 0 && i < outline.Length - 1 && topScale > 0f)
                    Triangle(m, High(0), High(i), High(i + 1));
            }
        }

        public void Ellipse(Material m, Vector2 center, Vector2 radius, float y0, float y1, int sides = 32, float topScale = 1f)
            => Prism(m, EllipseOutline(center, radius, sides), y0, y1, topScale);

        static Vector2[] EllipseOutline(Vector2 center, Vector2 radius, int sides)
        {
            var points = new Vector2[sides];
            for (var i = 0; i < sides; i++)
            {
                var a = -i * Mathf.PI * 2f / sides;
                points[i] = center + new Vector2(Mathf.Cos(a) * radius.x, Mathf.Sin(a) * radius.y);
            }
            return points;
        }

        /// <summary>低面數球（八面體細分一次），squash 可以壓扁。</summary>
        public void Blob(Material m, Vector3 center, Vector3 radius)
        {
            var x = Vector3.right;
            var y = Vector3.up;
            var z = Vector3.forward;
            foreach (var sx in new[] { x, -x })
            foreach (var sy in new[] { y, -y })
            foreach (var sz in new[] { z, -z })
            {
                Vector3 ab = (sx + sy).normalized, bc = (sy + sz).normalized, ca = (sz + sx).normalized;
                Facet(sx, ab, ca);
                Facet(ab, sy, bc);
                Facet(ca, bc, sz);
                Facet(ab, bc, ca);
            }

            void Facet(Vector3 a, Vector3 b, Vector3 c)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f)
                    (b, c) = (c, b);
                Triangle(m, center + Vector3.Scale(a, radius), center + Vector3.Scale(b, radius), center + Vector3.Scale(c, radius));
            }
        }

        public void Fill(Mesh mesh, string name)
        {
            // 明確清空再寫入；直接複製序列化資料時，頂點數改變會畫出舊的 GPU 緩衝區。
            mesh.Clear();
            mesh.name = name;
            mesh.indexFormat = _vertices.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.subMeshCount = _triangles.Count;
            for (var i = 0; i < _triangles.Count; i++)
                mesh.SetTriangles(_triangles[i], i);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
        }

        List<int> Group(Material m)
        {
            var index = _materials.IndexOf(m);
            if (index < 0)
            {
                index = _materials.Count;
                _materials.Add(m);
                _triangles.Add(new List<int>());
            }
            return _triangles[index];
        }
    }
}

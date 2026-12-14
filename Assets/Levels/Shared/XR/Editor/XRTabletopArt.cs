using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static TrackingNIU.XR.Editor.XRSceneBuildUtility;

namespace XunJiYiDa.Levels.Shared.XR.Editor
{
    /// <summary>桌面模型共用的低面數網格與材質。渲染物件不附加碰撞體。</summary>
    public static class XRTabletopArt
    {
        public const string ArtFolder = "Assets/Levels/Shared/XR/Art";
        public const string Walnut = "SmokedWalnut";
        public const string Bookcloth = "MidnightBookcloth";

        private static readonly Vector3[] FaceNormals =
        {
            Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back
        };

        private static readonly float[] BevelSteps = { -.5f, -.475f, -.43f, .43f, .475f, .5f };
        private static Mesh bevel;
        private static Mesh rim;

        public static Material Finish(string folder, string name, string tint, float metal = 0f,
            float smoothness = 0.3f, string texture = null, Vector2? tiling = null)
        {
            var material = GetOrCreateMaterial($"{folder}/Materials/{name}.mat", Hex(tint));
            material.SetFloat("_Metallic", metal);
            material.SetFloat("_Smoothness", smoothness);
            material.SetTexture("_BaseMap", texture == null ? null : LoadTexture(texture));
            material.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
            material.SetTextureOffset("_BaseMap", Vector2.zero);
            EditorUtility.SetDirty(material);
            return material;
        }

        public static Texture2D LoadTexture(string name)
        {
            var path = $"{ArtFolder}/{name}.png";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
                throw new System.IO.FileNotFoundException("找不到 MR 桌面貼圖。", path);
            return texture;
        }

        public static void PlaceSharedModel(string assetPath, Transform parent, Vector3 baseCenter,
            Vector3 maximumSize, Quaternion rotation)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (asset == null)
                throw new System.IO.FileNotFoundException("找不到共用展品模型。", assetPath);

            var modelSlot = XRLevelPrefabBuilder.Group("展品模型", parent, Vector3.zero);
            modelSlot.localRotation = rotation;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, modelSlot);
            var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            foreach (var renderer in renderers)
            {
                var local = renderer.localBounds;
                var space = parent.worldToLocalMatrix * renderer.localToWorldMatrix;
                for (var corner = 0; corner < 8; corner++)
                {
                    var point = new Vector3(
                        (corner & 1) == 0 ? local.min.x : local.max.x,
                        (corner & 2) == 0 ? local.min.y : local.max.y,
                        (corner & 4) == 0 ? local.min.z : local.max.z);
                    bounds.Encapsulate(space.MultiplyPoint3x4(point));
                }
            }

            var size = bounds.size;
            if (size.x <= 0f || size.y <= 0f || size.z <= 0f)
                throw new System.InvalidOperationException($"共用展品模型缺少有效的網格：{assetPath}");

            var scale = Mathf.Min(maximumSize.x / size.x, maximumSize.y / size.y, maximumSize.z / size.z);
            var basePoint = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            modelSlot.localScale = Vector3.one * scale;
            modelSlot.localPosition = baseCenter - basePoint * scale;
        }

        public static GameObject Rounded(string name, Transform parent, Vector3 position, Vector3 size, Material finish)
            => RenderMesh(name, parent, position, size, GetBevel(), finish);

        public static GameObject Frame(string name, Transform parent, Vector3 position, Vector3 size, Material finish)
            => RenderMesh(name, parent, position, size, GetRim(), finish);

        public static GameObject Cylinder(string name, Transform parent, Vector3 position, float diameter,
            float length, Quaternion rotation, Material finish)
        {
            var cylinder = CreatePrimitive(PrimitiveType.Cylinder, name, parent, position,
                new Vector3(diameter, length * 0.5f, diameter), finish, keepCollider: false);
            cylinder.transform.localRotation = rotation;
            return cylinder;
        }

        public static void Table(Transform root, Material walnut, Material edge)
        {
            Rounded("桌面襯板", root, new Vector3(0f, 0.0017f, 0f), new Vector3(.986f, .0034f, .584f), walnut);
            Frame("桌面嵌線", root, new Vector3(0f, .0035f, 0f), new Vector3(.965f, .001f, .565f), edge);
        }

        private static GameObject RenderMesh(string name, Transform parent, Vector3 position, Vector3 size,
            Mesh mesh, Material finish)
        {
            var group = XRLevelPrefabBuilder.Group(name, parent, position);
            group.localScale = size;
            group.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            group.gameObject.AddComponent<MeshRenderer>().sharedMaterial = finish;
            return group.gameObject;
        }

        private static Mesh GetBevel()
        {
            if (bevel != null)
                return bevel;
            const string path = ArtFolder + "/RoundedEdge.asset";
            bevel = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (bevel != null)
                return bevel;

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            var count = BevelSteps.Length;
            foreach (var faceNormal in FaceNormals)
            {
                var tangent = faceNormal.y == 0f ? Vector3.Cross(Vector3.up, faceNormal) : Vector3.right;
                var bitangent = Vector3.Cross(faceNormal, tangent);
                var start = vertices.Count;
                foreach (var t in BevelSteps)
                foreach (var s in BevelSteps)
                {
                    var point = faceNormal * .5f + tangent * s + bitangent * t;
                    var core = new Vector3(Mathf.Clamp(point.x, -.43f, .43f),
                        Mathf.Clamp(point.y, -.43f, .43f), Mathf.Clamp(point.z, -.43f, .43f));
                    var normal = (point - core).normalized;
                    vertices.Add(core + normal * .07f);
                    normals.Add(normal);
                    uvs.Add(new Vector2(s + .5f, (faceNormal == Vector3.up ? -t : t) + .5f));
                }

                for (var y = 0; y < count - 1; y++)
                for (var x = 0; x < count - 1; x++)
                {
                    var i = start + y * count + x;
                    triangles.AddRange(new[] { i, i + 1, i + count, i + 1, i + count + 1, i + count });
                }
            }

            bevel = new Mesh { name = "RoundedEdge" };
            bevel.SetVertices(vertices);
            bevel.SetNormals(normals);
            bevel.SetUVs(0, uvs);
            bevel.SetTriangles(triangles, 0);
            bevel.RecalculateBounds();
            AssetDatabase.CreateAsset(bevel, path);
            return bevel;
        }

        private static Mesh GetRim()
        {
            if (rim != null)
                return rim;
            const string path = ArtFolder + "/InsetRim.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            const float width = .017f;
            var mesh = GetBevel();
            var bars = new CombineInstance[4];
            for (var i = 0; i < bars.Length; i++)
            {
                var alongX = i < 2;
                var end = (.5f - width * .5f) * (i % 2 == 0 ? 1f : -1f);
                bars[i] = new CombineInstance
                {
                    mesh = mesh,
                    transform = Matrix4x4.TRS(alongX ? new Vector3(0f, 0f, end) : new Vector3(end, 0f, 0f),
                        Quaternion.identity, alongX ? new Vector3(1f, 1f, width) : new Vector3(width, 1f, 1f - 2f * width))
                };
            }

            rim = new Mesh { name = "InsetRim" };
            rim.CombineMeshes(bars);
            if (existing == null)
                AssetDatabase.CreateAsset(rim, path);
            else
            {
                EditorUtility.CopySerialized(rim, existing);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(rim);
                rim = existing;
            }
            return rim;
        }
    }
}

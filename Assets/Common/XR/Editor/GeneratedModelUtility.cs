using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TrackingNIU.XR.Editor
{
    /// <summary>
    /// 用程式產生模型時共用的存檔工具。path 是不含副檔名的資產路徑；
    /// 重複執行會更新同一份資產，不會換 GUID。
    /// </summary>
    public static class GeneratedModelUtility
    {
        /// <summary>多個關卡都會展示的文物放這裡，關卡之間才不用互相引用。</summary>
        public const string ArtifactFolder = "Assets/Common/XR/Artifacts/";

        public static Mesh SaveMesh(string path, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles, List<Vector3> normals = null)
        {
            string name = Path.GetFileName(path); path += ".asset"; EnsureFolder(path);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            // 明確清空再寫入；直接複製序列化資料時，頂點數改變會畫出舊的 GPU 緩衝區。
            mesh.Clear();
            mesh.name = name;
            mesh.indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(vertices); mesh.SetUVs(0, uvs); mesh.SetTriangles(triangles, 0);
            if (normals != null) mesh.SetNormals(normals); else mesh.RecalculateNormals();
            mesh.RecalculateTangents(); mesh.RecalculateBounds(); mesh.UploadMeshData(false);
            if (isNew) AssetDatabase.CreateAsset(mesh, path); else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        public static GameObject SavePrefab(string path, Mesh mesh, Material material)
        {
            var go = new GameObject(Path.GetFileName(path));
            try
            {
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
                return PrefabUtility.SaveAsPrefabAsset(go, path + ".prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        public static Texture2D SaveTexture(string path, Color[] pixels, int width, int height, bool normal,
            TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            path += ".png"; EnsureFolder(path);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.SetPixels(pixels); texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normal;
            importer.mipmapEnabled = true;
            importer.wrapMode = wrap;
            importer.maxTextureSize = 2048;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>由高度（公尺）算出切線空間法線貼圖。</summary>
        public static Texture2D SaveNormals(string path, float[] heights, int width, int height, float metresX, float metresY,
            TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            var pixels = new Color[heights.Length];
            float dx = metresX / width, dy = metresY / height;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int x0 = Mathf.Max(0, x - 1), x1 = Mathf.Min(width - 1, x + 1), y0 = Mathf.Max(0, y - 1), y1 = Mathf.Min(height - 1, y + 1);
                float sx = (heights[y * width + x1] - heights[y * width + x0]) / ((x1 - x0) * dx);
                float sy = (heights[y1 * width + x] - heights[y0 * width + x]) / ((y1 - y0) * dy);
                var n = new Vector3(-sx, -sy, 1).normalized;
                pixels[y * width + x] = new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f);
            }
            return SaveTexture(path, pixels, width, height, true, wrap);
        }

        public static Material SaveMaterial(string path, Texture2D surface, Texture2D normals, float smoothness, Color tint, float metallic = 0)
        {
            path += ".mat"; EnsureFolder(path);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", tint);
            material.SetTexture("_BaseMap", surface);
            material.SetTexture("_BumpMap", normals);
            if (normals != null) material.EnableKeyword("_NORMALMAP"); else material.DisableKeyword("_NORMALMAP");
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void EnsureFolder(string path) => XRSceneBuildUtility.EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
    }
}

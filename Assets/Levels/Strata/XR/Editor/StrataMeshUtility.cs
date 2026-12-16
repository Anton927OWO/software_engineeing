using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace XunJiYiDa.Levels.Strata.XR.Editor
{
    /// <summary>產生模型時共用的網格、貼圖與材質存檔。重複執行會更新同一份資產，不會換 GUID。</summary>
    static class StrataMeshUtility
    {
        public const string Folder = "Assets/Levels/Strata/XR/GeneratedModels/";

        public static Mesh SaveMesh(string name, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles, List<Vector3> normals = null)
        {
            string path = Folder + name + ".asset";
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

        public static GameObject SavePrefab(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            try
            {
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
                return PrefabUtility.SaveAsPrefabAsset(go, Folder + name + ".prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        public static Texture2D SaveTexture(string name, Color[] pixels, int width, int height, bool normal)
        {
            string path = Folder + name + ".png";
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.SetPixels(pixels); texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normal;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>由高度（公尺）算出切線空間法線貼圖。</summary>
        public static Texture2D SaveNormals(string name, float[] heights, int width, int height, float metresX, float metresY)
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
            return SaveTexture(name, pixels, width, height, true);
        }

        public static Material SaveMaterial(string name, Texture2D surface, Texture2D normals, float smoothness, Color tint)
        {
            string path = Folder + name + ".mat";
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
            material.SetFloat("_Metallic", 0);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>讀取原圖並縮放；不更動原圖的匯入設定。</summary>
        public static Color[] LoadPixels(string path, int width, int height, float bottom = 0, float top = 1)
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!source.LoadImage(File.ReadAllBytes(path))) throw new InvalidOperationException("找不到插圖 " + path);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = source.GetPixelBilinear((x + .5f) / width, Mathf.Lerp(bottom, top, (y + .5f) / height));
            UnityEngine.Object.DestroyImmediate(source);
            return pixels;
        }

        /// <summary>明暗減去周圍平均，只留下細節，正負大約在 0.2 以內。</summary>
        public static float[] Detail(Color[] pixels, int width, int height, int radius)
        {
            int stride = width + 1;
            var sum = new double[stride * (height + 1)];
            for (int y = 0; y < height; y++)
            {
                double row = 0;
                for (int x = 0; x < width; x++)
                {
                    row += pixels[y * width + x].grayscale;
                    sum[(y + 1) * stride + x + 1] = sum[y * stride + x + 1] + row;
                }
            }
            var detail = new float[pixels.Length];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int x0 = Mathf.Max(0, x - radius), x1 = Mathf.Min(width, x + radius + 1);
                int y0 = Mathf.Max(0, y - radius), y1 = Mathf.Min(height, y + radius + 1);
                double total = sum[y1 * stride + x1] - sum[y0 * stride + x1] - sum[y1 * stride + x0] + sum[y0 * stride + x0];
                detail[y * width + x] = pixels[y * width + x].grayscale - (float)(total / ((x1 - x0) * (y1 - y0)));
            }
            return detail;
        }

        public static float Sample(float[] values, int width, int height, float u, float v)
        {
            float x = Mathf.Clamp(u * width - .5f, 0, width - 1.001f), y = Mathf.Clamp(v * height - .5f, 0, height - 1.001f);
            int i = (int)y * width + (int)x; x -= (int)x; y -= (int)y;
            return Mathf.Lerp(Mathf.Lerp(values[i], values[i + 1], x), Mathf.Lerp(values[i + width], values[i + width + 1], x), y);
        }

        /// <summary>以 0 為中心的平滑雜訊，範圍約 ±1。</summary>
        public static float Noise(float x, float y) => Mathf.PerlinNoise(x + 131.7f, y + 71.3f) * 2 - 1;

        public static void Quad(List<int> triangles, int a, int b, int c, int d)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
            triangles.Add(a); triangles.Add(c); triangles.Add(d);
        }
    }
}

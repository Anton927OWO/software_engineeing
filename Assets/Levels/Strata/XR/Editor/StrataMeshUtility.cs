using System;
using System.Collections.Generic;
using System.IO;
using TrackingNIU.XR.Editor;
using UnityEngine;

namespace XunJiYiDa.Levels.Strata.XR.Editor
{
    /// <summary>這關產生模型時共用的取色與雜訊工具；存檔交給 GeneratedModelUtility。</summary>
    static class StrataMeshUtility
    {
        public const string Folder = "Assets/Levels/Strata/XR/GeneratedModels/";

        public static Mesh SaveMesh(string name, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles, List<Vector3> normals = null)
            => GeneratedModelUtility.SaveMesh(Folder + name, vertices, uvs, triangles, normals);
        public static GameObject SavePrefab(string name, Mesh mesh, Material material)
            => GeneratedModelUtility.SavePrefab(Folder + name, mesh, material);
        public static Texture2D SaveTexture(string name, Color[] pixels, int width, int height, bool normal)
            => GeneratedModelUtility.SaveTexture(Folder + name, pixels, width, height, normal);
        public static Texture2D SaveNormals(string name, float[] heights, int width, int height, float metresX, float metresY)
            => GeneratedModelUtility.SaveNormals(Folder + name, heights, width, height, metresX, metresY);
        public static Material SaveMaterial(string name, Texture2D surface, Texture2D normals, float smoothness, Color tint)
            => GeneratedModelUtility.SaveMaterial(Folder + name, surface, normals, smoothness, tint);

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

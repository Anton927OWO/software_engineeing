using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR.Editor
{
    /// <summary>
    /// 以期中版 2D 插圖（Dig/Art/*.png）產生三件文物的立體模型，讓外觀、刷土判定輪廓與 2D 版一致。
    /// 正面直接使用插圖，起伏由插圖的輪廓與明暗推算；背面沒有圖可以參考，是推定外觀。
    /// 模型範圍固定等於整張插圖，圖的上方朝 +Z，和 DigContinuousLayout 的輪廓完全對齊。
    /// </summary>
    public static class DigArtifactArtBuilder
    {
        const string ArtFolder = "Assets/Levels/Dig/Art/";
        const string Folder = TrackingNIU.XR.Editor.GeneratedModelUtility.ArtifactFolder;
        /// <summary>插圖邊長對應的公尺數，等於 DigContinuousLayout 的文物占地。</summary>
        const float Size = 160 * DigContinuousLayout.MetresPerUIUnit;
        const int TextureSize = 1024;
        const int Grid = 72;

        /// <summary>依序為金箔片、瑪瑙珠、陶片。</summary>
        public static GameObject[] BuildAll() => new[] { BuildGold(), BuildAgate(), BuildPottery() };

        sealed class Picture
        {
            public Texture2D Texture;
            public float[] Alpha, Light;   // (Grid + 1)²，由左下往右上
            Color[] _pixels;

            public float AlphaAt(float u, float v)
            {
                int x = Mathf.Clamp((int)(u * TextureSize), 0, TextureSize - 1), y = Mathf.Clamp((int)(v * TextureSize), 0, TextureSize - 1);
                return _pixels[y * TextureSize + x].a;
            }

            /// <param name="outline">插圖描邊的寬度（像素）。實心模型要略過描邊，側面才不會出現深色條紋。</param>
            public static Picture Load(string name, int outline)
            {
                var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!source.LoadImage(File.ReadAllBytes(ArtFolder + name + ".png"))) throw new InvalidOperationException("找不到插圖 " + name);
                var pixels = new Color[TextureSize * TextureSize];
                for (int y = 0; y < TextureSize; y++)
                for (int x = 0; x < TextureSize; x++)
                    pixels[y * TextureSize + x] = source.GetPixelBilinear((x + .5f) / TextureSize, (y + .5f) / TextureSize);
                UnityEngine.Object.DestroyImmediate(source);

                var picture = new Picture { Alpha = new float[(Grid + 1) * (Grid + 1)], Light = new float[(Grid + 1) * (Grid + 1)] };
                const int half = TextureSize / Grid / 2 + 1;
                for (int gy = 0; gy <= Grid; gy++)
                for (int gx = 0; gx <= Grid; gx++)
                {
                    float alpha = 0, light = 0; int count = 0;
                    for (int y = gy * TextureSize / Grid - half; y <= gy * TextureSize / Grid + half; y++)
                    for (int x = gx * TextureSize / Grid - half; x <= gx * TextureSize / Grid + half; x++)
                    {
                        count++;
                        if (x < 0 || y < 0 || x >= TextureSize || y >= TextureSize) continue;
                        var c = pixels[y * TextureSize + x];
                        alpha += c.a; light += c.grayscale * c.a;
                    }
                    int i = gy * (Grid + 1) + gx;
                    picture.Alpha[i] = alpha / count;
                    picture.Light[i] = alpha > .001f ? light / alpha : 0;
                }
                picture._pixels = (Color[])pixels.Clone();
                picture.Texture = SaveBled(name, pixels, outline);
                return picture;
            }

            /// <summary>把邊緣顏色往透明區延伸，模型邊緣才不會取到透明像素的雜色。透明度保留給裁切使用。</summary>
            static Texture2D SaveBled(string name, Color[] pixels, int outline)
            {
                bool Inside(int x, int y) => x >= 0 && y >= 0 && x < TextureSize && y < TextureSize && pixels[y * TextureSize + x].a > .9f;
                var queue = new Queue<int>();
                var filled = new bool[pixels.Length];
                for (int y = 0; y < TextureSize; y++)
                for (int x = 0; x < TextureSize; x++)
                    if (Inside(x, y) && Inside(x - outline, y) && Inside(x + outline, y) && Inside(x, y - outline) && Inside(x, y + outline))
                    { filled[y * TextureSize + x] = true; queue.Enqueue(y * TextureSize + x); }
                while (queue.Count > 0)
                {
                    int i = queue.Dequeue(), x = i % TextureSize, y = i / TextureSize;
                    Spread(i, x - 1, y); Spread(i, x + 1, y); Spread(i, x, y - 1); Spread(i, x, y + 1);
                }
                void Spread(int from, int x, int y)
                {
                    if (x < 0 || y < 0 || x >= TextureSize || y >= TextureSize) return;
                    int to = y * TextureSize + x;
                    if (filled[to]) return;
                    filled[to] = true;
                    var c = pixels[from]; c.a = pixels[to].a; pixels[to] = c;
                    queue.Enqueue(to);
                }

                string path = Folder + "Artifact_" + name + ".png";
                var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
                texture.SetPixels(pixels); texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = false;
                importer.mipmapEnabled = true;
                importer.mipMapsPreserveCoverage = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = TextureSize;
                importer.anisoLevel = 4;
                importer.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
        }

        static GameObject BuildGold()
        {
            var picture = Picture.Load("Gold", 0);
            var fine = Blur(picture.Light, 1); var smooth = Blur(picture.Light, 7);
            var front = new float[picture.Alpha.Length]; var back = new float[front.Length];
            for (int i = 0; i < front.Length; i++)
            {
                float x = i % (Grid + 1) / (float)Grid - .5f, z = i / (Grid + 1) / (float)Grid - .5f;
                // 亮處是摺起的稜線；邊角再微微翹起，看得出是一張薄箔。
                float crease = (fine[i] - smooth[i]) * .007f;
                float curl = (x * x + z * z) * .022f + Mathf.Sin(x * 9f + z * 5f) * .0010f;
                front[i] = crease + curl + .0003f;
                back[i] = crease + curl - .0003f;
            }
            return Save("DigGoldFoil3D", picture, front, back, .42f);
        }

        /// <summary>以輪廓為邊界的放射狀網格：越靠近邊緣越密，正反兩面在輪廓上密合，側面看也是完整的珠子。</summary>
        static GameObject BuildAgate()
        {
            const int sides = 72, rings = 18;
            const float radius = .031f;
            var picture = Picture.Load("Agate", 6);
            var inflated = Inflate(picture.Alpha);
            float cu = 0, cv = 0, total = 0;
            for (int i = 0; i < picture.Alpha.Length; i++)
            { float a = picture.Alpha[i]; total += a; cu += a * (i % (Grid + 1)) / Grid; cv += a * (i / (Grid + 1)) / Grid; }
            cu /= total; cv /= total;

            var vertices = new List<Vector3>(); var uvs = new List<Vector2>(); var triangles = new List<int>();
            for (int face = 0; face < 2; face++)
            {
                float sign = face == 0 ? 1 : -1;
                int start = vertices.Count;
                for (int ring = 0; ring <= rings; ring++)
                for (int side = 0; side <= sides; side++)
                {
                    float angle = side % sides * Mathf.PI * 2 / sides, du = Mathf.Cos(angle), dv = Mathf.Sin(angle);
                    float edge = .5f;
                    while (edge > 0 && picture.AlphaAt(cu + du * edge, cv + dv * edge) < .5f) edge -= .0005f;
                    float t = Mathf.Sin(ring / (float)rings * Mathf.PI * .5f), u = cu + du * edge * t, v = cv + dv * edge * t;
                    // 貼圖往側面多分一些，避免垂直投影把側面的紋路拉成直條。
                    float spread = Mathf.Lerp(t, ring / (float)rings, .4f);
                    float height = ring == rings ? 0 : Mathf.Sqrt(Sample(inflated, u, v)) * radius * sign;
                    // 插圖左端的穿孔往內凹，不只是畫上去的深色。
                    float tu = cu + du * edge * spread, tv = cv + dv * edge * spread;
                    float dx = (tu - .135f) / .060f, dy = (tv - .417f) / .098f, hole = 1 - (dx * dx + dy * dy);
                    if (face == 0 && hole > 0) height -= .012f * Mathf.SmoothStep(0, 1, hole * 1.6f);
                    vertices.Add(new Vector3((u - .5f) * Size, height + radius, (v - .5f) * Size));
                    uvs.Add(new Vector2(tu, tv));
                }
                for (int ring = 0; ring < rings; ring++)
                for (int side = 0; side < sides; side++)
                {
                    int a = start + ring * (sides + 1) + side, b = a + 1, c = a + sides + 2, d = a + sides + 1;
                    foreach (int i in face == 0 ? new[] { a, b, c, a, c, d } : new[] { a, c, b, a, d, c }) triangles.Add(i);
                }
            }
            return SaveModel("DigAgateBead3D", vertices.ToArray(), uvs.ToArray(), triangles, radius * 2, picture.Texture, .8f, false);
        }

        static float Sample(float[] values, float u, float v)
        {
            float x = Mathf.Clamp(u * Grid, 0, Grid - .001f), y = Mathf.Clamp(v * Grid, 0, Grid - .001f);
            int i = (int)y * (Grid + 1) + (int)x; x -= (int)x; y -= (int)y;
            return Mathf.Lerp(Mathf.Lerp(values[i], values[i + 1], x), Mathf.Lerp(values[i + Grid + 1], values[i + Grid + 2], x), y);
        }

        static GameObject BuildPottery()
        {
            var picture = Picture.Load("Pottery", 7);
            return DigReferenceModelBuilder.Fragment("DigPotteryFragment3D", ArtFolder + "Pottery.png", Size, .009f, picture.Texture);
        }

        /// <summary>解 Poisson 方程式把輪廓充氣成圓潤的立體，正規化到 0～1；開根號後就是高度。</summary>
        static float[] Inflate(float[] alpha)
        {
            const int n = Grid + 1;
            var u = new float[alpha.Length];
            for (int step = 0; step < 4000; step++)
            for (int y = 1; y < Grid; y++)
            for (int x = 1 + ((y + step) & 1); x < Grid; x += 2)
            {
                int i = y * n + x;
                if (alpha[i] < .5f) continue;
                float next = (u[i - 1] + u[i + 1] + u[i - n] + u[i + n] + 1) * .25f;
                u[i] += (next - u[i]) * 1.85f;
            }
            float max = 0;
            foreach (float value in u) max = Mathf.Max(max, value);
            for (int i = 0; i < u.Length; i++) u[i] = Mathf.Max(0, u[i]) / max;
            return u;
        }

        static float Blurred(float[] source, int index)
        {
            int x = index % (Grid + 1), y = index / (Grid + 1); float sum = 0; int count = 0;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            {
                if (x + dx < 0 || y + dy < 0 || x + dx > Grid || y + dy > Grid) continue;
                float value = source[(y + dy) * (Grid + 1) + x + dx];
                if (value <= 0) continue;
                sum += value; count++;
            }
            return count == 0 ? 0 : sum / count;
        }

        static float[] Blur(float[] source, int passes)
        {
            var current = (float[])source.Clone();
            for (int pass = 0; pass < passes; pass++)
            {
                var next = new float[current.Length];
                for (int i = 0; i < next.Length; i++) next[i] = Blurred(current, i);
                current = next;
            }
            return current;
        }

        /// <summary>正反兩面各一張格網，共用裁切貼圖；輪廓由貼圖透明度決定，和判定輪廓一致。</summary>
        static GameObject Save(string name, Picture picture, float[] front, float[] back, float smoothness)
        {
            const int n = Grid + 1;
            var vertices = new Vector3[front.Length * 2]; var uvs = new Vector2[vertices.Length];
            var triangles = new List<int>();
            for (int i = 0; i < front.Length; i++)
            {
                float u = i % n / (float)Grid, v = i / n / (float)Grid;
                vertices[i] = new Vector3((u - .5f) * Size, front[i], (v - .5f) * Size);
                vertices[i + front.Length] = new Vector3((u - .5f) * Size, back[i], (v - .5f) * Size);
                uvs[i] = uvs[i + front.Length] = new Vector2(u, v);
            }
            float low = float.MaxValue, high = float.MinValue;
            for (int y = 0; y < Grid; y++)
            for (int x = 0; x < Grid; x++)
            {
                int a = y * n + x, b = a + n, c = b + 1, d = a + 1;
                if (picture.Alpha[a] + picture.Alpha[b] + picture.Alpha[c] + picture.Alpha[d] < .02f) continue;
                foreach (int i in new[] { a, b, c, a, c, d }) triangles.Add(i);
                foreach (int i in new[] { a, c, b, a, d, c }) triangles.Add(i + front.Length);
                foreach (int i in new[] { a, b, c, d })
                { low = Mathf.Min(low, back[i]); high = Mathf.Max(high, front[i]); }
            }
            for (int i = 0; i < vertices.Length; i++) vertices[i].y = Mathf.Clamp(vertices[i].y, low, high) - low;
            return SaveModel(name, vertices, uvs, triangles, high - low, picture.Texture, smoothness, true);
        }

        static GameObject SaveModel(string name, Vector3[] vertices, Vector2[] uvs, List<int> triangles, float height,
            Texture2D texture, float smoothness, bool cutout)
        {
            var mesh = new Mesh { name = name };
            mesh.vertices = vertices; mesh.uv = uvs; mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents();
            // 範圍固定為整張插圖，模型插槽縮放後仍和判定輪廓對齊。
            mesh.bounds = new Bounds(new Vector3(0, height * .5f, 0), new Vector3(Size, height, Size));
            string path = Folder + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null) AssetDatabase.CreateAsset(mesh, path);
            else
            {
                // 明確寫入而不用 CopySerialized，否則頂點數改變時仍會畫出舊的 GPU 緩衝區。
                existing.Clear();
                existing.vertices = mesh.vertices; existing.normals = mesh.normals; existing.tangents = mesh.tangents;
                existing.uv = mesh.uv; existing.triangles = mesh.triangles; existing.bounds = mesh.bounds;
                existing.UploadMeshData(false);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                mesh = existing;
            }

            var go = new GameObject(name);
            try
            {
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = SurfaceMaterial(name + "_Surface", texture, smoothness, cutout);
                return PrefabUtility.SaveAsPrefabAsset(go, Folder + name + ".prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        static Material SurfaceMaterial(string name, Texture2D texture, float smoothness, bool cutout)
        {
            string path = Folder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            // 插圖本身已經畫了亮部，略為壓暗，場景燈光加上去才不會過曝。
            material.SetColor("_BaseColor", cutout ? new Color(.80f, .78f, .74f) : new Color(.92f, .90f, .90f));
            material.SetTexture("_BaseMap", texture);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0);
            material.SetFloat("_AlphaClip", cutout ? 1 : 0);
            material.SetFloat("_Cutoff", .5f);
            if (cutout) material.EnableKeyword("_ALPHATEST_ON"); else material.DisableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)(cutout ? UnityEngine.Rendering.RenderQueue.AlphaTest : UnityEngine.Rendering.RenderQueue.Geometry);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}

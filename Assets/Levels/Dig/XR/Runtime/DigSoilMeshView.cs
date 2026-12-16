using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>
    /// 整片土層共用一張平滑網格：相鄰格子共用頂點，刷開的邊緣是連續的坡面，不會看到方格。
    /// 只影響外觀；土量、露出比例與接觸高度仍由 DigSoilGrid 逐格計算。
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class DigSoilMeshView : MonoBehaviour
    {
        /// <summary>清空的格子沉到底土以下，由 DigClearedGroundView 的底土蓋住。</summary>
        const float ClearedHeight = (float)DigSoilProfile.Bottom - .006f;
        /// <summary>還沒清掉的土至少比底土高這麼多，坡腳再薄也看得出還有土。</summary>
        const float MinimumCover = (float)DigSoilProfile.Bottom + .004f;
        /// <summary>刷痕邊坡的陡度（高／寬），接近鬆土自然堆積的角度。</summary>
        const float Slope = 1.5f;
        const float GrainHeight = .0011f;

        [SerializeField] private DigXRController controller;
        [SerializeField] private DigXRBrushSurface surface;

        Mesh mesh;
        double[] lastSoil;
        Field field;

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
            bool changed = false;
            if (mesh == null)
            {
                field = new Field(grid);
                mesh = field.CreateMesh(grid);
                mesh.MarkDynamic();
                GetComponent<MeshFilter>().sharedMesh = mesh;
                lastSoil = new double[grid.CellCount];
                changed = true;
            }
            for (int i = 0; i < lastSoil.Length; i++)
            {
                double soil = grid.GetSoil(i);
                if (soil == lastSoil[i]) continue;
                lastSoil[i] = soil;
                changed = true;
            }
            if (!changed) return;
            field.Update(grid);
            field.Upload(mesh);
        }

        /// <summary>供 Editor 建置預覽；執行時另建獨立網格，不修改共用資產。</summary>
        public static Mesh CreateMesh(DigSoilGrid grid)
        {
            var field = new Field(grid);
            return field.CreateMesh(grid);
        }

        /// <summary>
        /// 每格一個中心頂點，格子之間共用角落頂點。中心保留該格自己的高度，
        /// 所以單獨剩下的一格土仍看得見；角落取四周平均，讓坡面連續。
        /// </summary>
        sealed class Field
        {
            readonly int columns, rows, cells;
            readonly float cellWidth, cellDepth;
            readonly float[] height, cover, grain;
            readonly Vector3[] vertices, normals;
            // 土層四周的側面：沿外框走一圈，每點一上一下。
            readonly int[] border;
            readonly int skirt;

            public Field(DigSoilGrid grid)
            {
                columns = grid.Columns; rows = grid.Rows; cells = grid.CellCount;
                cellWidth = (float)grid.Width / columns; cellDepth = (float)grid.Depth / rows;
                height = new float[cells]; cover = new float[cells]; grain = new float[cells];
                skirt = cells + (columns + 1) * (rows + 1);
                border = new int[2 * (columns + rows) + 1];
                int Corner(int col, int row) => cells + row * (columns + 1) + col;
                int next = 0;
                for (int col = 0; col < columns; col++) border[next++] = Corner(col, 0);
                for (int row = 0; row < rows; row++) border[next++] = Corner(columns, row);
                for (int col = columns; col > 0; col--) border[next++] = Corner(col, rows);
                for (int row = rows; row > 0; row--) border[next++] = Corner(0, row);
                border[next] = border[0];
                vertices = new Vector3[skirt + border.Length * 2];
                normals = new Vector3[vertices.Length];
                var random = new System.Random(719);
                for (int i = 0; i < cells; i++) grain[i] = (float)random.NextDouble() * GrainHeight;
                for (int row = 0; row < rows; row++)
                for (int col = 0; col < columns; col++)
                    vertices[row * columns + col] = new Vector3((col + .5f) * cellWidth - columns * cellWidth * .5f, 0,
                        (row + .5f) * cellDepth - rows * cellDepth * .5f);
                for (int row = 0; row <= rows; row++)
                for (int col = 0; col <= columns; col++)
                {
                    // 內部角落稍微錯開，坡面的稜線不會排成整齊的格線。
                    bool border = row == 0 || col == 0 || row == rows || col == columns;
                    float jitterX = border ? 0 : ((float)random.NextDouble() - .5f) * cellWidth * .45f;
                    float jitterZ = border ? 0 : ((float)random.NextDouble() - .5f) * cellDepth * .45f;
                    vertices[cells + row * (columns + 1) + col] = new Vector3(col * cellWidth - columns * cellWidth * .5f + jitterX, 0,
                        row * cellDepth - rows * cellDepth * .5f + jitterZ);
                }
                for (int i = 0; i < border.Length; i++)
                {
                    var corner = vertices[border[i]];
                    vertices[skirt + i * 2] = corner;
                    vertices[skirt + i * 2 + 1] = new Vector3(corner.x, ClearedHeight, corner.z);
                    var outward = new Vector3(corner.x / (float)grid.Width, 0, corner.z / (float)grid.Depth);
                    outward = Mathf.Abs(outward.x) > Mathf.Abs(outward.z) ? new Vector3(Mathf.Sign(outward.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(outward.z));
                    normals[skirt + i * 2] = normals[skirt + i * 2 + 1] = outward;
                }
                Update(grid);
            }

            public void Update(DigSoilGrid grid)
            {
                for (int i = 0; i < cells; i++)
                {
                    double soil = grid.GetSoil(i);
                    if (soil <= .2 + 1e-6)
                    {
                        // 與規則的 20% 露出閘一致，避免看起來已清乾淨、判定卻還算覆土。
                        height[i] = ClearedHeight; cover[i] = ClearedHeight;
                        continue;
                    }
                    float top = (float)grid.SurfaceHeight(i);
                    height[i] = top + grain[i];
                    // 文物上方的土至少蓋過文物，不因邊坡提早露出。
                    cover[i] = grid.CoversArtifact(i) ? Mathf.Min(top, (float)grid.CoverHeight(i)) : MinimumCover;
                }
                RelaxSlopes();
                WriteVertices();
            }

            /// <summary>把刷痕旁的陡壁削成坡：任何一格最多比鄰格高出固定坡度。來回各掃一次。</summary>
            void RelaxSlopes()
            {
                float stepX = cellWidth * Slope, stepZ = cellDepth * Slope, diagonal = Mathf.Sqrt(stepX * stepX + stepZ * stepZ);
                for (int row = 0; row < rows; row++)
                for (int col = 0; col < columns; col++)
                {
                    int i = row * columns + col;
                    float value = height[i];
                    if (col > 0) value = Min(value, height[i - 1] + stepX);
                    if (row > 0)
                    {
                        value = Min(value, height[i - columns] + stepZ);
                        if (col > 0) value = Min(value, height[i - columns - 1] + diagonal);
                        if (col < columns - 1) value = Min(value, height[i - columns + 1] + diagonal);
                    }
                    height[i] = value < cover[i] ? cover[i] : value;
                }
                for (int row = rows - 1; row >= 0; row--)
                for (int col = columns - 1; col >= 0; col--)
                {
                    int i = row * columns + col;
                    float value = height[i];
                    if (col < columns - 1) value = Min(value, height[i + 1] + stepX);
                    if (row < rows - 1)
                    {
                        value = Min(value, height[i + columns] + stepZ);
                        if (col < columns - 1) value = Min(value, height[i + columns + 1] + diagonal);
                        if (col > 0) value = Min(value, height[i + columns - 1] + diagonal);
                    }
                    height[i] = value < cover[i] ? cover[i] : value;
                }
            }

            static float Min(float a, float b) => a < b ? a : b;

            void WriteVertices()
            {
                for (int row = 0; row <= rows; row++)
                {
                    int south = (row > 0 ? row - 1 : 0) * columns, north = (row < rows ? row : rows - 1) * columns;
                    for (int col = 0; col <= columns; col++)
                    {
                        int west = col > 0 ? col - 1 : 0, east = col < columns ? col : columns - 1;
                        float sw = height[south + west], se = height[south + east], nw = height[north + west], ne = height[north + east];
                        int v = cells + row * (columns + 1) + col;
                        vertices[v].y = (sw + se + nw + ne) * .25f;
                        normals[v] = Normal((se + ne - sw - nw) * .5f / cellWidth, (nw + ne - sw - se) * .5f / cellDepth);
                    }
                }
                for (int row = 0; row < rows; row++)
                for (int col = 0; col < columns; col++)
                {
                    int i = row * columns + col, corner = cells + row * (columns + 1) + col;
                    vertices[i].y = height[i];
                    float sw = vertices[corner].y, se = vertices[corner + 1].y;
                    float nw = vertices[corner + columns + 1].y, ne = vertices[corner + columns + 2].y;
                    normals[i] = Normal((se + ne - sw - nw) * .5f / cellWidth, (nw + ne - sw - se) * .5f / cellDepth);
                }
                for (int i = 0; i < border.Length; i++) vertices[skirt + i * 2].y = vertices[border[i]].y;
            }

            static Vector3 Normal(float slopeX, float slopeZ)
            {
                float scale = 1f / Mathf.Sqrt(slopeX * slopeX + slopeZ * slopeZ + 1f);
                return new Vector3(-slopeX * scale, scale, -slopeZ * scale);
            }

            public Mesh CreateMesh(DigSoilGrid grid)
            {
                var triangles = new int[cells * 12 + (border.Length - 1) * 6];
                int t = 0;
                for (int row = 0; row < rows; row++)
                for (int col = 0; col < columns; col++)
                {
                    int center = row * columns + col;
                    int sw = cells + row * (columns + 1) + col, se = sw + 1, nw = sw + columns + 1, ne = nw + 1;
                    foreach (int index in new[] { center, sw, nw, center, nw, ne, center, ne, se, center, se, sw })
                        triangles[t++] = index;
                }
                for (int i = 0; i < border.Length - 1; i++)
                {
                    int top = skirt + i * 2;
                    foreach (int index in new[] { top, top + 2, top + 1, top + 1, top + 2, top + 3 }) triangles[t++] = index;
                }
                var uvs = new Vector2[vertices.Length];
                for (int i = 0; i < uvs.Length; i++)
                    uvs[i] = new Vector2(vertices[i].x / (float)grid.Width + .5f, vertices[i].z / (float)grid.Depth + .5f);
                // 側面往土層內側取同一張貼圖，避免拉成直條。
                for (int i = 0; i < border.Length; i++)
                    uvs[skirt + i * 2 + 1] = Vector2.Scale(uvs[skirt + i * 2] - Vector2.one * .5f, Vector2.one * .9f) + Vector2.one * .5f;
                var result = new Mesh { name = "DigSoilGrid" };
                if (vertices.Length > 65535) result.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                result.vertices = vertices;
                result.normals = normals;
                result.uv = uvs;
                result.triangles = triangles;
                // 固定範圍涵蓋所有可能高度，更新時不必重算。
                float highest = (float)(DigSoilProfile.Bottom + DigSoilProfile.FullHeight) + GrainHeight;
                result.bounds = new Bounds(new Vector3(0, (highest + ClearedHeight) * .5f, 0),
                    new Vector3((float)grid.Width, highest - ClearedHeight, (float)grid.Depth));
                return result;
            }

            public void Upload(Mesh target)
            {
                const UnityEngine.Rendering.MeshUpdateFlags flags = UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds |
                    UnityEngine.Rendering.MeshUpdateFlags.DontValidateIndices;
                target.SetVertices(vertices, 0, vertices.Length, flags);
                target.SetNormals(normals, 0, normals.Length, flags);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>原版 1300×750 土圖、六個安全位置、三件 160×160 文物的等比例 MR 映射。</summary>
    public sealed class DigContinuousLayout : MonoBehaviour
    {
        public const float MetresPerUIUnit = .9f / 1300;
        [SerializeField] private int columns = 128;
        [SerializeField] private int rows = 74;
        [SerializeField] private float width = .9f;
        [SerializeField] private float depth = 750 * MetresPerUIUnit;
        [SerializeField, Tooltip("0 每次重載重新抽籤；其他值供重現測試。")] private int seed;
        [SerializeField] private Sprite[] outlines = new Sprite[3];
        [SerializeField] private Transform[] artifacts = new Transform[3];
        [SerializeField] private Vector2[] sizes = { Vector2.one * (160 * MetresPerUIUnit), Vector2.one * (160 * MetresPerUIUnit), Vector2.one * (160 * MetresPerUIUnit) };
        [SerializeField] private float[] rotations = new float[3];
        [SerializeField, Tooltip("模型在淺盤內的高度，須低於4cm；與俯視占地分開設定。")] private float[] heights = { .016f, .016f, .016f };
        [SerializeField, Tooltip("正式模型俯視輪廓；未指定時用期中插圖 Alpha，不依賴模型名稱或階層。")] private Texture2D[] outlineMasks = new Texture2D[3];
        readonly Vector2[] positions = new Vector2[3];
        public int Columns => columns;
        public int Rows => rows;
        public float Width => width;
        public float Depth => depth;
        public Vector2 Position(int index) => positions[index];
        public Vector2 Size(int index) => sizes[index];
        public void SetSeed(int value) => seed = value;

        public DigSoilGrid[] CreateGrids()
        {
            if(columns<=0||rows<=0||(long)columns*rows>65536||width<=0||depth<=0)
                throw new InvalidOperationException("土盤尺寸與格數無效。");
            if (outlines.Length != 3 || artifacts.Length != 3 || sizes.Length != 3 || rotations.Length != 3 || outlineMasks.Length != 3)
                throw new InvalidOperationException("連續土盤需要三件文物的完整設定。");
            var random = new System.Random(seed == 0 ? Guid.NewGuid().GetHashCode() : seed);
            var safe = new[] { new Vector2(-420,220), new Vector2(0,220), new Vector2(420,220), new Vector2(-420,-220), new Vector2(0,-220), new Vector2(420,-220) };
            for (int i = safe.Length - 1; i > 0; i--) { int j = random.Next(i + 1); var p = safe[i]; safe[i] = safe[j]; safe[j] = p; }
            var result = new DigSoilGrid[3];
            double[] soil = new double[columns * rows];
            for (int a = 0; a < 3; a++)
            {
                positions[a] = (safe[a] + new Vector2((float)(random.NextDouble() * 70 - 35), (float)(random.NextDouble() * 60 - 30))) * MetresPerUIUnit;
                if (sizes[a].x <= 0 || sizes[a].y <= 0 || heights.Length != 3 || heights[a] <= 0 || heights[a] > .04f) throw new InvalidOperationException("文物占地需為正數，高度需可埋入4cm淺盤。");
                var rotation = Quaternion.Euler(0, rotations[a], 0);
                float angle=rotations[a]*Mathf.Deg2Rad;
                float extentX=(Mathf.Abs(Mathf.Cos(angle))*sizes[a].x+Mathf.Abs(Mathf.Sin(angle))*sizes[a].y)/2;
                float extentZ=(Mathf.Abs(Mathf.Sin(angle))*sizes[a].x+Mathf.Abs(Mathf.Cos(angle))*sizes[a].y)/2;
                if (Mathf.Abs(positions[a].x) + extentX > width / 2 || Mathf.Abs(positions[a].y) + extentZ > depth / 2)
                    throw new InvalidOperationException("文物尺寸或旋轉超出安全土盤；請調整文物尺寸，不能偷偷裁切清理輪廓。");
                var mask = new bool[soil.Length];
                BakeAreaWeights(a, rotation, mask, result, soil);
                if (artifacts[a] != null)
                {
                    artifacts[a].localPosition = new Vector3(positions[a].x, .003f, positions[a].y);
                    artifacts[a].localRotation = rotation;
                    var slot = artifacts[a].GetComponent<DigModelSlot>();
                    if (slot != null) slot.SetFitSize(new Vector3(sizes[a].x, heights[a], sizes[a].y));
                }
            }
            var union = new bool[soil.Length];
            var tops = new double[soil.Length];
            for (int cell = 0; cell < union.Length; cell++) for (int a = 0; a < 3; a++) union[cell] |= result[a].IsArtifactCell(cell);
            for (int cell = 0; cell < union.Length; cell++) for (int a = 0; a < 3; a++)
                if (result[a].IsArtifactCell(cell)) tops[cell] = Math.Max(tops[cell], DigSoilProfile.Bottom + heights[a] + .002);
            foreach (var grid in result) { grid.SetCoverMask(union); grid.SetArtifactTops(tops); }
            return result;
        }

        void BakeAreaWeights(int artifact, Quaternion rotation, bool[] mask, DigSoilGrid[] grids, double[] soil)
        {
            var sprite = outlines[artifact];
            if (outlineMasks[artifact] == null && sprite == null) throw new InvalidOperationException("文物需要插圖或俯視Alpha遮罩。");
            var texture = outlineMasks[artifact] != null ? outlineMasks[artifact] : sprite.texture;
            var rect = outlineMasks[artifact] != null ? new Rect(0,0,texture.width,texture.height) : sprite.rect;
            if (!texture.isReadable || (outlineMasks[artifact] == null && sprite.packed))
                throw new InvalidOperationException("輪廓需使用未打包且可讀取的 Alpha 遮罩；不修改共用模型匯入設定。");
            var pixels = texture.GetPixels32();
            var weights = new int[soil.Length]; var samples = new int[soil.Length];
            var hits = new bool[soil.Length];
            var distinct = new HashSet<int>();
            for (int sy = (int)rect.yMin; sy < rect.yMax; sy++) for (int sx = (int)rect.xMin; sx < rect.xMax; sx++)
            {
                if (pixels[sy * texture.width + sx].a == 0) continue;
                var p = rotation * new Vector3(((sx + .5f - rect.xMin) / rect.width - .5f) * sizes[artifact].x, 0,
                    ((sy + .5f - rect.yMin) / rect.height - .5f) * sizes[artifact].y);
                float u = (p.x + positions[artifact].x) / width + .5f, v = (p.z + positions[artifact].y) / depth + .5f;
                int c = Mathf.Clamp((int)(u * columns), 0, columns - 1), r = Mathf.Clamp((int)(v * rows), 0, rows - 1);
                int index = r * columns + c; weights[index]++;
                float su = (sx + .5f - rect.xMin) / rect.width, sv = (sy + .5f - rect.yMin) / rect.height;
                hits[index] |= su >= .05f && su <= .95f && sv >= .05f && sv <= .95f;
                int originalPixel = Mathf.RoundToInt(u * 1023) + Mathf.RoundToInt(v * 575) * 1024;
                if (distinct.Add(originalPixel)) samples[index]++;
            }
            for (int cell = 0; cell < mask.Length; cell++) mask[cell] = weights[cell] > 0;
            grids[artifact] = new DigSoilGrid(columns, rows, width, depth, mask, soil);
            grids[artifact].SetAreaWeights(weights, samples);
            grids[artifact].SetHitMask(hits);
        }
    }
}

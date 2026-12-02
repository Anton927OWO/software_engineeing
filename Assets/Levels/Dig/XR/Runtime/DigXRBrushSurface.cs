using System;
using TrackingNIU.XR;
using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>把共用刷子的接觸轉成土區的 XZ 平面座標；此元件不建立場景或視覺物件。</summary>
    public sealed class DigXRBrushSurface : MonoBehaviour, IBrushSurface
    {
        [SerializeField, Min(1)] private int columns = 8;
        [SerializeField, Min(1)] private int rows = 8;
        [SerializeField, Min(0.01f)] private float width = 0.24f;
        [SerializeField, Min(0.01f)] private float depth = 0.2f;
        [SerializeField, Tooltip("依 row * columns + column 排列；留空時使用灰盒橢圓輪廓。")]
        private bool[] artifactMask = Array.Empty<bool>();

        DigXRController controller;
        int zone;
        BrushTool lastTool;
        object lastHolder;
        int contactVersion;

        public DigSoilGrid Grid => controller != null && controller.Rule != null ? controller.Rule.GetGrid(zone) : null;

        /// <summary>供之後的場景建置腳本設定輪廓；初始化後不可更換，避免視覺與規則不一致。</summary>
        public void ConfigureGrid(int columns, int rows, float width, float depth, bool[] mask)
        {
            if (controller != null) throw new InvalidOperationException("已連接關卡的土區不可更換定義。");
            var validated = new DigSoilGrid(columns, rows, width, depth, mask);
            this.columns = validated.Columns; this.rows = validated.Rows;
            this.width = width; this.depth = depth;
            artifactMask = (bool[])mask.Clone();
        }

        internal DigSoilGrid CreateGrid()
        {
            bool[] mask = artifactMask;
            if (mask == null || mask.Length == 0)
            {
                if (columns <= 0 || rows <= 0 || (long)columns * rows > 65536)
                    throw new InvalidOperationException("土區格數無效。");
                mask = new bool[columns * rows];
                for (int row = 0; row < rows; row++)
                for (int col = 0; col < columns; col++)
                {
                    double x = (col + 0.5) / columns * 2 - 1;
                    double z = (row + 0.5) / rows * 2 - 1;
                    mask[row * columns + col] = x * x + z * z <= 1;
                }
            }
            return new DigSoilGrid(columns, rows, width, depth, mask);
        }

        internal void Bind(DigXRController owner, int index)
        {
            ValidateOwner(owner);
            controller = owner; zone = index;
        }

        internal void ValidateOwner(DigXRController owner)
        {
            if (controller != null && controller != owner)
                throw new InvalidOperationException("土區已連接另一個關卡控制器。");
        }

        public void OnBrush(in BrushContact contact)
        {
            if (!isActiveAndEnabled || controller == null || contact.Tool == null || !contact.Tool.IsHeld) return;
            // 使用刷頭位置，避免 ClosestPoint 把盤外的位置夾到邊界，誤清土盤。
            // 土區和 XRLevelRoot 均需維持單位縮放，尺寸使用 width／depth 設定。
            if ((transform.lossyScale - Vector3.one).sqrMagnitude > 0.0001f) return;
            Vector3 point = transform.InverseTransformPoint(contact.Tool.Tip.position);
            if (lastTool != contact.Tool || !ReferenceEquals(lastHolder, contact.Tool.Holder))
            {
                lastTool = contact.Tool;
                lastHolder = contact.Tool.Holder;
                contactVersion++;
            }
            controller.RecordContact(zone, new DigBrushSample(point.x, point.z,
                contact.Tool.Radius, Mathf.Max(0, contact.Depth), contactVersion), contact.Tool);
        }
    }
}

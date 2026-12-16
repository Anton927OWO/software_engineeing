namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>一個物理步驟的一區刷頭位置。無接觸時使用 default；工具 ID 防止換手／換工具造成跨區掃線。</summary>
    public readonly struct DigBrushSample
    {
        public bool HasContact { get; }
        public double X { get; }
        public double Z { get; }
        public double Radius { get; }
        public double Depth { get; }
        public int ToolId { get; }
        public double? Height { get; }

        public DigBrushSample(double x, double z, double radius, double depth, int toolId = 1, double? height = null)
        {
            DigBrushSettings.RequireNonNegative(System.Math.Abs(x), nameof(x));
            DigBrushSettings.RequireNonNegative(System.Math.Abs(z), nameof(z));
            DigBrushSettings.RequirePositive(radius, nameof(radius));
            DigBrushSettings.RequireNonNegative(depth, nameof(depth));
            if (height.HasValue) DigBrushSettings.RequireNonNegative(System.Math.Abs(height.Value), nameof(height));
            HasContact = true; X = x; Z = z; Radius = radius; Depth = depth; ToolId = toolId;
            Height = height;
        }
    }
}

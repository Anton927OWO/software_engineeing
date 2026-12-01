using TrackingNIU;

namespace XunJiYiDa.Levels.Shared.XR
{
    internal static class XRIntroPanel
    {
        internal static string Body(LevelContext context, string instructions)
            => string.IsNullOrEmpty(context.Location) ? instructions : $"{context.Location}\n{instructions}";
    }
}

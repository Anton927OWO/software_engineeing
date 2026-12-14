using TrackingNIU.XR;
using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>只在共用接觸鏈確實清除土量時發出少量土屑，不介入規則或輸入。</summary>
    public sealed class DigBrushDustView : MonoBehaviour
    {
        [SerializeField] private DigXRController controller;
        [SerializeField] private DigXRBrushSurface surface;
        [SerializeField] private BrushTool brush;
        [SerializeField] private ParticleSystem particles;
        int lastChanged, lastContacts;
        DigSoilGrid lastGrid;
        Vector3 lastTip;
        bool tracking;
        float nextEmission;
        readonly System.Random random = new System.Random(719);

        public void Configure(DigXRController owner, DigXRBrushSurface area, BrushTool tool, ParticleSystem effect)
        { controller = owner; surface = area; brush = tool; particles = effect; }

        void LateUpdate()
        {
            if (surface == null || brush == null || particles == null) return;
            var grid = surface.Grid;
            if (grid == null) return;
            Vector3 tip = brush.Tip.position;
            bool changed = ReferenceEquals(lastGrid, grid) && grid.ChangedCells > lastChanged;
            bool contact = surface.AcceptedContacts > lastContacts;
            Vector3 motion = tip - lastTip;
            bool emit = tracking && changed && contact && brush.IsHeld && controller != null &&
                controller.Rule != null && controller.Rule.State == DigChallengeState.Playing;
            if (!emit)
            {
                if (controller == null || controller.Rule == null || controller.Rule.State != DigChallengeState.Playing)
                    particles.Clear();
            }
            else if (Time.time >= nextEmission && motion.sqrMagnitude > .00000001f)
            {
                if (!particles.isPlaying) particles.Play();
                Vector3 point = surface.transform.InverseTransformPoint(tip);
                int col = Mathf.Clamp(Mathf.FloorToInt((point.x / (float)grid.Width + .5f) * grid.Columns), 0, grid.Columns - 1);
                int row = Mathf.Clamp(Mathf.FloorToInt((point.z / (float)grid.Depth + .5f) * grid.Rows), 0, grid.Rows - 1);
                point.y = (float)grid.SurfaceHeight(row * grid.Columns + col) + .002f;
                Vector3 origin = surface.transform.TransformPoint(point);
                Vector3 direction = Vector3.ProjectOnPlane(motion, surface.transform.up).normalized;
                // 文物上方不揚塵，讓露出與損傷紅閃清楚可見；不修改覆土。
                int count = grid.CoversArtifact(row * grid.Columns + col) ? 0 : 2;
                for (int i = 0; i < count; i++)
                {
                    float r = (float)random.NextDouble();
                    var particle = new ParticleSystem.EmitParams
                    {
                        position = origin + surface.transform.right * ((r - .5f) * brush.Radius),
                        velocity = direction * (.018f + r * .025f) + surface.transform.up * (.035f + r * .035f),
                        startLifetime = .22f + r * .15f,
                        startSize = .0012f + r * .0018f,
                        startColor = Color.Lerp(new Color(.35f, .23f, .12f, .7f), new Color(.63f, .48f, .29f, .55f), r)
                    };
                    particles.Emit(particle, 1);
                }
                nextEmission = Time.time + .035f;
            }
            lastGrid = grid; lastChanged = grid.ChangedCells; lastContacts = surface.AcceptedContacts;
            lastTip = tip; tracking = true;
        }
        void OnDisable()
        {
            tracking = false;
            if (particles != null) particles.Clear();
        }
    }
}

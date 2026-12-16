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
        const int GrainsPerBurst = 8;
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
                if (!grid.CoversArtifact(row * grid.Columns + col))
                {
                    // 細沙粒沿刷動方向散開，另外帶一點很淡的塵霧，讓沙粒之間不會顯得空。
                    for (int i = 0; i < GrainsPerBurst; i++) EmitGrain(origin, direction);
                    EmitHaze(origin, direction);
                }
                nextEmission = Time.time + .03f;
            }
            lastGrid = grid; lastChanged = grid.ChangedCells; lastContacts = surface.AcceptedContacts;
            lastTip = tip; tracking = true;
        }
        void EmitGrain(Vector3 origin, Vector3 direction)
        {
            float spread = Next(), size = Next(), shade = Next();
            var up = surface.transform.up;
            var side = Vector3.Cross(up, direction);
            particles.Emit(new ParticleSystem.EmitParams
            {
                position = origin + side * ((spread - .5f) * 1.6f * brush.Radius) + direction * ((Next() - .5f) * brush.Radius),
                velocity = direction * (.02f + Next() * .05f) + side * ((spread - .5f) * .05f) + up * (.04f + Next() * .085f),
                startLifetime = .2f + Next() * .22f,
                // 平方分布：大多是細粉，少數是看得清楚的沙粒。
                startSize = .0014f + size * size * .0026f,
                startColor = Color.Lerp(new Color(.46f, .30f, .17f, 1f), new Color(1f, .90f, .70f, 1f), shade)
            }, 1);
        }

        void EmitHaze(Vector3 origin, Vector3 direction)
        {
            particles.Emit(new ParticleSystem.EmitParams
            {
                position = origin + surface.transform.up * .003f,
                velocity = direction * .02f + surface.transform.up * (.012f + Next() * .012f),
                startLifetime = .35f + Next() * .2f,
                startSize = .014f + Next() * .014f,
                startColor = new Color(1f, .80f, .56f, .22f)
            }, 1);
        }

        float Next() => (float)random.NextDouble();

        void OnDisable()
        {
            tracking = false;
            if (particles != null) particles.Clear();
        }
    }
}

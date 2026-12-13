using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>在XRI套用抓取姿態前限制刷頭及刷柄穿過固定盤底，不改刷土接觸或遊戲規則。</summary>
    [RequireComponent(typeof(XRGeneralGrabTransformer))]
    public sealed class DigBrushFloorConstraint : XRBaseGrabTransformer
    {
        [SerializeField] private BoxCollider trayBottom;
        [SerializeField] private BoxCollider brushHead;
        [SerializeField, Min(0)] private float clearance = .001f;

        // 場景生成器明確排在General之後，不能取代原本的抓取姿態計算。
        protected override RegistrationMode registrationMode => RegistrationMode.None;

        public void Configure(BoxCollider bottom, BoxCollider head)
        {
            trayBottom = bottom;
            brushHead = head;
        }

        public override void Process(XRGrabInteractable grabInteractable,
            XRInteractionUpdateOrder.UpdatePhase updatePhase, ref Pose targetPose, ref Vector3 localScale)
        {
            if (trayBottom == null || brushHead == null || !trayBottom.enabled || !trayBottom.gameObject.activeInHierarchy)
                return;

            // 刷柄朝下時最低點不在刷毛；只限制刷頭會讓整段刷柄穿底。
            // 兩個邏輯碰撞盒獨立於美術，不能用Sprite的透明邊框當碰撞尺寸。
            var handle = grabInteractable.GetComponent<BoxCollider>();
            if (handle != null && handle.enabled) ConstrainBox(grabInteractable, handle, ref targetPose, localScale);
            ConstrainBox(grabInteractable, brushHead, ref targetPose, localScale);
        }

        void ConstrainBox(XRGrabInteractable grabInteractable, BoxCollider body, ref Pose targetPose, Vector3 localScale)
        {
            var floor = trayBottom.transform;
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            // 用獨立碰撞盒的八角計算斜拿刷子時的最低點，不依賴替代模型的Mesh或名稱。
            for (int corner = 0; corner < 8; corner++)
            {
                var sign = new Vector3((corner & 1) == 0 ? -1 : 1,
                    (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1);
                var localCorner = body.center + Vector3.Scale(body.size * .5f, sign);
                var brushLocal = grabInteractable.transform.InverseTransformPoint(body.transform.TransformPoint(localCorner));
                var world = targetPose.position + targetPose.rotation * Vector3.Scale(brushLocal, localScale);
                var point = floor.InverseTransformPoint(world);
                min = Vector3.Min(min, point);
                max = Vector3.Max(max, point);
            }

            var half = trayBottom.size * .5f;
            var center = trayBottom.center;
            if (max.x < center.x - half.x || min.x > center.x + half.x ||
                max.z < center.z - half.z || min.z > center.z + half.z) return;

            float top = center.y + half.y + clearance / Mathf.Max(.0001f, floor.lossyScale.y);
            if (min.y < top)
                targetPose.position += floor.TransformVector(Vector3.up * (top - min.y));
        }
    }
}

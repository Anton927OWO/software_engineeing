using TrackingNIU.XR;
using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>不參與清土；即使 BrushTool 沒有回呼也能辨別位置、抓取或候選碰撞體問題。</summary>
    [DefaultExecutionOrder(200)]
    public sealed class DigBrushDiagnostics : MonoBehaviour
    {
        [SerializeField] private BrushTool tool;
        [SerializeField] private DigXRBrushSurface surface;
        [SerializeField] private Vector3 localTip;
        [SerializeField] private string reason;
        [SerializeField] private int missingCallbacks;
        [SerializeField] private int heldSteps;
        int lastReceived;
        public string Reason => reason;
        public int MissingCallbacks => missingCallbacks;
        public int HeldSteps => heldSteps;
        public Vector3 LocalTip => localTip;
        void FixedUpdate()
        {
            if (tool == null || surface == null || surface.Grid == null) return;
            localTip = surface.transform.InverseTransformPoint(tool.Tip.position);
            int received = surface.ReceivedContacts;
            if (!tool.IsHeld) reason = "未抓取／已放開";
            else
            {
                heldSteps++;
                if (Mathf.Abs(localTip.x) > surface.Grid.Width / 2 || Mathf.Abs(localTip.z) > surface.Grid.Depth / 2) reason = "刷毛中心在盤外";
                else if (!DigSoilProfile.AcceptsTipHeight(localTip.y)) reason = "刷毛高度超出作業區間";
                else if (received == lastReceived) { missingCallbacks++; reason = "範圍內但無 BrushTool 回呼：檢查碰撞層／候選上限／腳本啟用"; }
                else reason = tool.TipVelocity.sqrMagnitude < .00000001f ? "接觸正常，靜止不清土" : "收到接觸，請對照控制器速度與土量";
            }
            lastReceived = received;
        }
        [ContextMenu("輸出刷土診斷快照")]
        void Print() => Debug.Log($"Dig 刷毛世界={tool?.Tip.position}，盤內={localTip:F4}，{reason}，持握步={heldSteps}，範圍內無回呼={missingCallbacks}，收到={surface?.ReceivedContacts}，接受={surface?.AcceptedContacts}，高度拒絕={surface?.HeightRejectedContacts}，範圍拒絕={surface?.FootprintRejectedContacts}", this);
    }
}

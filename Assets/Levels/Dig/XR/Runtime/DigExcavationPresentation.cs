using System.Collections.Generic;
using TrackingNIU.XR;
using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>本關暫時隱藏共用虛擬木桌外觀；只借用執行期顯示狀態，離開時還原。</summary>
    public sealed class DigExcavationPresentation : MonoBehaviour
    {
        readonly Dictionary<Renderer, bool> renderStates = new Dictionary<Renderer, bool>();
        TableAnchor table;
        bool handleWasActive;
        bool initialized;

        void LateUpdate()
        {
            if (!initialized)
            {
                table = MRCore.Instance != null ? MRCore.Instance.Table : null;
                if (table == null) return;
                foreach (var renderer in table.GetComponentsInChildren<Renderer>(true)) renderStates[renderer] = renderer.enabled;
                var handle = table.GetComponentInChildren<TableMoveHandle>(true);
                handleWasActive = handle != null && handle.gameObject.activeSelf;
                initialized = true;
            }
            if (table == null) return;
            foreach (var pair in renderStates) if (pair.Key != null) pair.Key.enabled = false;
            table.SetHandleVisible(false);
        }

        void OnDisable()
        {
            foreach (var pair in renderStates)
                if (pair.Key != null && (table == null || !table.IsRealTable ||
                    pair.Key.GetComponentInParent<TableMoveHandle>(true) != null)) pair.Key.enabled = pair.Value;
            if (table != null) table.SetHandleVisible(handleWasActive);
            renderStates.Clear(); initialized = false; table = null;
        }
    }
}

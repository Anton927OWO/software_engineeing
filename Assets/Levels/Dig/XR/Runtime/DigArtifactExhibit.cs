using System.Collections.Generic;
using TrackingNIU.XR;
using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>
    /// 過關後的文物展示：收起探坑、土層與刷子，把剛挖出的文物放大擺在說明面板下方。
    /// 位置在開始展示時決定一次，不跟著頭轉，玩家可以同時看到文物與文字。
    /// </summary>
    public sealed class DigArtifactExhibit : MonoBehaviour
    {
        [SerializeField, Tooltip("依知識卡順序排列，和土裡使用同一個模型")]
        private GameObject[] models = new GameObject[3];
        [SerializeField, Tooltip("展示內容的根物件，平時關閉")]
        private GameObject stage;
        [SerializeField, Tooltip("文物的支點；模型掛在底下")]
        private Transform mount;
        [SerializeField, Min(.5f)] private float modelScale = 1.75f;
        [SerializeField, Range(0, 45), Tooltip("左右擺動的角度。背面沒有原圖可以參考，所以不整圈旋轉")]
        private float swingAngle = 26f;
        [SerializeField, Min(.1f)] private float swingSeconds = 5f;

        readonly List<Renderer> hiddenPit = new List<Renderer>();
        GameObject current;
        Quaternion facing;
        float startedAt;

        /// <summary>目前展示第幾件；沒有展示時為 -1。</summary>
        public int Index { get; private set; } = -1;
        public bool IsPitHidden { get; private set; }
        public GameObject CurrentModel => current;

        /// <summary>收起關卡內容，只留下面板與展示台。</summary>
        public void HidePit()
        {
            if (IsPitHidden || XRLevelRoot.Current == null) return;
            IsPitHidden = true;
            foreach (var item in XRLevelRoot.Current.GetComponentsInChildren<Renderer>())
            {
                if (!item.enabled || item.transform.IsChildOf(transform) || item.GetComponentInParent<WorldPanel>() != null) continue;
                item.enabled = false;
                hiddenPit.Add(item);
            }
        }

        /// <summary>在 position 展示文物，正面朝向 viewer。</summary>
        public void Show(int index, Vector3 position, Vector3 viewer)
        {
            if (index < 0 || index >= models.Length || models[index] == null) { Hide(); return; }
            stage.SetActive(true);
            stage.transform.position = position;
            var toViewer = viewer - position;
            var flat = Vector3.ProjectOnPlane(toViewer, Vector3.up);
            if (flat.sqrMagnitude < .0001f) flat = -transform.forward;
            stage.transform.rotation = Quaternion.LookRotation(-flat, Vector3.up);
            // 模型的 +Y 是插圖正面、+Z 是插圖上方：讓正面朝向玩家的眼睛。
            var up = Vector3.ProjectOnPlane(Vector3.up, toViewer.normalized);
            facing = Quaternion.LookRotation(up, toViewer);
            if (Index == index && current != null) return;

            Index = index;
            startedAt = Time.unscaledTime;
            if (current != null) Destroy(current);
            current = Instantiate(models[index], mount);
            current.transform.localScale = Vector3.one * modelScale;
            current.transform.localRotation = Quaternion.identity;
            // 以模型厚度的中央為支點擺動。
            float thickness = 0;
            foreach (var item in current.GetComponentsInChildren<Renderer>()) thickness = Mathf.Max(thickness, item.localBounds.size.y);
            current.transform.localPosition = Vector3.down * (thickness * .5f * modelScale);
            Animate();
        }

        public void Hide()
        {
            Index = -1;
            if (current != null) Destroy(current);
            current = null;
            if (stage != null) stage.SetActive(false);
        }

        void LateUpdate()
        {
            if (current != null) Animate();
        }

        void Animate()
        {
            float time = Time.unscaledTime - startedAt, phase = time * Mathf.PI * 2f / swingSeconds;
            mount.rotation = Quaternion.AngleAxis(Mathf.Sin(phase) * swingAngle, facing * Vector3.forward) * facing;
            mount.localScale = Vector3.one * Mathf.SmoothStep(.6f, 1f, Mathf.Clamp01(time / .35f));
        }
    }
}

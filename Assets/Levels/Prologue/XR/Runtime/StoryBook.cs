using System.Collections;
using TMPro;
using UnityEngine;

namespace XunJiYiDa.Levels.Prologue.XR
{
    /// <summary>
    /// 會翻開的故事書。從地點跳出來、飛到玩家面前翻開，左頁立起小模型、右頁逐行浮現說明；
    /// 讀完後闔上、縮小，沿弧線飛進書箱。只負責演出，流程由 PrologueXRController 管理。
    /// 模型以闔上時的小書為原尺寸，書背在 -X、封面朝 -Z。
    /// </summary>
    public sealed class StoryBook : MonoBehaviour
    {
        [SerializeField] string bookId;

        [Header("可動部位（支點都在書背）")]
        [SerializeField] Transform cover;
        [SerializeField, Tooltip("翻頁用的紙，依翻開順序排列；最後一張的背面就是左頁")] Transform[] sheets;

        [Header("頁面內容")]
        [SerializeField, Tooltip("右頁文字，第一個是標題，其餘一行一個")] TMP_Text[] lines;
        [SerializeField, Tooltip("左頁的地點名稱")] TMP_Text caption;
        [SerializeField, Tooltip("左頁立起來的模型，依出現順序；沿 Z 軸從紙面長出來")] Transform[] popups;

        [Header("尺寸與時間")]
        [SerializeField, Min(1f), Tooltip("閱讀時放大的倍數")] float readingScale = 5.65f;
        [SerializeField, Tooltip("書背到書中心的距離（原尺寸），翻開後書背要在正中央")] float spineOffset = 0.023f;
        [SerializeField, Range(120f, 180f)] float coverAngle = 172f;
        [SerializeField, Min(.1f)] float riseSeconds = 1.1f;
        [SerializeField, Min(.1f)] float flipSeconds = .55f;
        [SerializeField, Min(.05f)] float lineSeconds = .42f;
        [SerializeField, Min(.1f)] float flySeconds = 1.3f;

        Vector3 _linesShift;
        Vector3[] _lineHomes;
        bool _skip;

        public string BookId => bookId;
        /// <summary>內容是否已經全部出現。</summary>
        public bool IsRevealed { get; private set; }

        void Awake()
        {
            _lineHomes = new Vector3[lines.Length];
            for (var i = 0; i < lines.Length; i++)
                _lineHomes[i] = lines[i].rectTransform.anchoredPosition3D;
            _linesShift = new Vector3(0f, -.012f, 0f);
            HideContent();
        }

        /// <summary>不等動畫，直接顯示整頁內容。</summary>
        public void RevealAll() => _skip = true;

        /// <summary>從 start 跳出來，飛到 reading（書背位置）並翻開、顯示內容。</summary>
        public IEnumerator OpenAt(Vector3 start, Pose reading)
        {
            gameObject.SetActive(true);
            HideContent();
            IsRevealed = _skip = false;
            SetOpen(0f, 0f);

            // 闔著的書先轉一圈飛到面前。
            var closed = reading.position;
            for (var t = 0f; t < 1f; t += Time.deltaTime / riseSeconds)
            {
                var k = Mathf.SmoothStep(0f, 1f, t);
                var position = Vector3.Lerp(start, closed, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * .06f);
                transform.SetPositionAndRotation(position, reading.rotation * Quaternion.Euler(0f, (1f - k) * -360f, (1f - k) * 18f));
                transform.localScale = Vector3.one * Mathf.Lerp(.25f, readingScale, k * k);
                yield return null;
            }
            transform.localScale = Vector3.one * readingScale;

            // 封面翻開時整本往右讓，書背停在正中央；紙張一張接一張跟著翻。
            var total = OpenLength;
            for (var t = 0f; t < total; t += Time.deltaTime / flipSeconds)
            {
                Place(reading, Mathf.SmoothStep(0f, 1f, t));
                SetOpen(Mathf.Clamp01(t), t);
                yield return null;
            }
            Place(reading, 1f);
            SetOpen(1f, total);

            yield return Reveal();
            IsRevealed = true;
        }

        /// <summary>闔上書，沿弧線飛到 target 並縮回原尺寸。</summary>
        public IEnumerator FlyTo(Transform target)
        {
            HideContent();
            for (var t = OpenLength; t > 0f; t -= Time.deltaTime / (flipSeconds * .7f))
            {
                SetOpen(Mathf.Clamp01(t), t);
                yield return null;
            }
            SetOpen(0f, 0f);

            var from = new Pose(transform.position, transform.rotation);
            var above = target.position + Vector3.up * .12f;
            for (var t = 0f; t < 1f; t += Time.deltaTime / flySeconds)
            {
                var k = Mathf.SmoothStep(0f, 1f, t);
                var arc = Vector3.Lerp(from.position, above, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * .12f);
                transform.SetPositionAndRotation(arc, Quaternion.Slerp(from.rotation, target.rotation, k) * Quaternion.Euler(0f, 0f, Mathf.Sin(k * Mathf.PI) * 14f));
                transform.localScale = Vector3.one * Mathf.Lerp(readingScale, 1f, Mathf.SmoothStep(0f, 1f, t * 1.15f));
                yield return null;
            }
            for (var t = 0f; t < 1f; t += Time.deltaTime / .28f)
            {
                transform.SetPositionAndRotation(Vector3.Lerp(above, target.position, t * t), target.rotation);
                yield return null;
            }
            transform.SetPositionAndRotation(target.position, target.rotation);
            transform.localScale = Vector3.one;
            transform.SetParent(target, true);
        }

        IEnumerator Reveal()
        {
            // 左頁的模型先從紙面立起來，文字稍後一行行浮現。
            var last = Mathf.Max(popups.Length * .22f + .5f, .35f + lines.Length * lineSeconds + .3f);
            for (var t = 0f; t < last && !_skip; t += Time.deltaTime)
            {
                DrawContent(t);
                yield return null;
            }
            DrawContent(float.MaxValue);
        }

        void DrawContent(float time)
        {
            caption.alpha = Mathf.Clamp01(time / .4f);
            for (var i = 0; i < popups.Length; i++)
            {
                var t = Mathf.Clamp01((time - i * .22f) / .5f);
                popups[i].gameObject.SetActive(t > 0f);
                // 略微超過再回來，像立體書彈起來。
                var size = t < .7f ? Mathf.SmoothStep(.02f, 1.12f, t / .7f) : Mathf.SmoothStep(1.12f, 1f, (t - .7f) / .3f);
                popups[i].localScale = new Vector3(1f, Mathf.Lerp(.85f, 1f, t), size);
            }
            for (var i = 0; i < lines.Length; i++)
            {
                var t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((time - .35f - i * lineSeconds) / lineSeconds));
                lines[i].alpha = t;
                lines[i].rectTransform.anchoredPosition3D = _lineHomes[i] + _linesShift * (1f - t);
            }
        }

        void HideContent() => DrawContent(-1f);

        void Place(Pose reading, float open)
        {
            var offset = reading.rotation * Vector3.right * (spineOffset * readingScale * open);
            transform.SetPositionAndRotation(reading.position + offset, reading.rotation);
        }

        static float SheetDelay(int sheet) => (sheet + .35f) * .45f;
        /// <summary>從封面開始翻到最後一張紙停下來的長度，單位是 flipSeconds。</summary>
        float OpenLength => 1f + SheetDelay(sheets.Length - 1);

        void SetOpen(float coverOpen, float time)
        {
            cover.localRotation = Quaternion.Euler(0f, Mathf.SmoothStep(0f, coverAngle, coverOpen), 0f);
            for (var i = 0; i < sheets.Length; i++)
            {
                var t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time - SheetDelay(i)));
                // 每張紙停的角度差一點點，看得出是一疊。
                sheets[i].localRotation = Quaternion.Euler(0f, t * (coverAngle - 1.2f - i * .6f), 0f);
            }
        }
    }
}

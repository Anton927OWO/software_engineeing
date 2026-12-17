using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TrackingNIU.XR
{
    /// <summary>
    /// 放在每個 MR 關卡場景的根物件上，所有桌上內容都放在它底下。
    /// 載入時自動建立 MRCore（單獨打開場景測試也可以），並把自己對齊到桌面錨點；桌面移動時跟著移動。
    /// 關卡場景裡不要放 Camera、AudioListener、EventSystem。
    /// </summary>
    [DefaultExecutionOrder(-1400)]
    public sealed class XRLevelRoot : MonoBehaviour
    {
        [SerializeField, Tooltip("這一關需要的桌面範圍（公尺），X 為寬、Y 為深")]
        Vector2 requiredSize = new Vector2(1.0f, 0.6f);

        [SerializeField, Tooltip("桌面移動時跟著移動")]
        bool followTable = true;

        [SerializeField, Tooltip("關卡內容與檯面先隱藏，只顯示介紹面板；關卡按「開始」時呼叫 ShowContent() 才出現")]
        bool hideUntilStarted = true;

        TableAnchor _table;
        bool _contentHidden;
        readonly Dictionary<Renderer, bool> _hiddenRenderers = new Dictionary<Renderer, bool>();
        readonly Dictionary<Collider, bool> _hiddenColliders = new Dictionary<Collider, bool>();

        public static XRLevelRoot Current { get; private set; }
        public Vector2 RequiredSize => requiredSize;

        /// <summary>關卡內容是否還在等「開始」。</summary>
        public bool IsContentHidden => _contentHidden;

        void Awake()
        {
            if (transform.parent != null)
                Debug.LogWarning("[XRLevelRoot] 應該放在場景的最上層物件。", this);

            Current = this;
            MRCore.EnsureExists();
        }

        void Start()
        {
            // 在 Start 判斷：單獨打開關卡測試時，LevelTestLauncher 在 Awake 才開始關卡。
            // 只有正在進行的關卡場景要先隱藏；地圖等其他場景照常顯示。
            var isLevel = IsActiveLevelScene();
            _contentHidden = hideUntilStarted && isLevel;
            if (TableAnchor.Current != null)
            {
                TableAnchor.Current.SetLevelActive(isLevel);
                TableAnchor.Current.SetHiddenByLevel(_contentHidden);
            }
            if (_contentHidden)
                HideContent();
        }

        void LateUpdate()
        {
            // 關卡可能在 Start 之後才產生物件，等待期間每幀把新出現的也藏起來。
            if (_contentHidden)
                HideContent();
        }

        /// <summary>顯示目前關卡的內容與檯面。各關在介紹面板按「開始」時呼叫。</summary>
        public static void ShowCurrentContent()
        {
            if (Current != null)
                Current.ShowContent();
        }

        /// <summary>顯示關卡內容與檯面，恢復隱藏前的狀態。</summary>
        public void ShowContent()
        {
            if (!_contentHidden)
                return;
            _contentHidden = false;
            foreach (var pair in _hiddenRenderers)
            {
                if (pair.Key == null)
                    continue;
                pair.Key.enabled = pair.Value;
                ShowSubText(pair.Key);
            }
            foreach (var pair in _hiddenColliders)
            {
                if (pair.Key != null)
                    pair.Key.enabled = pair.Value;
            }
            _hiddenRenderers.Clear();
            _hiddenColliders.Clear();
            if (TableAnchor.Current != null)
                TableAnchor.Current.SetHiddenByLevel(false);
        }

        /// <summary>
        /// 粗體與備用字型的字，是由 TextMeshPro 另外產生的子物件來畫，而且產生時會跟著主文字的顯示狀態。
        /// 在頭盔上，文字是藏起來之後才產生的，子物件一開始就是關閉的，HideContent 不會記到它，所以要另外打開。
        /// </summary>
        static void ShowSubText(Renderer text)
        {
            if (!text.enabled || !text.TryGetComponent<TextMeshPro>(out _))
                return;
            foreach (var part in text.GetComponentsInChildren<TMP_SubMesh>(true))
                part.renderer.enabled = true;
        }

        void HideContent()
        {
            // 介紹、HUD 等 WorldPanel 不隱藏。碰撞體一起關掉，避免抓到看不見的物件。
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled || _hiddenRenderers.ContainsKey(r) || r.GetComponentInParent<WorldPanel>(true) != null)
                    continue;
                _hiddenRenderers[r] = true;
                r.enabled = false;
            }
            foreach (var c in GetComponentsInChildren<Collider>(true))
            {
                if (!c.enabled || _hiddenColliders.ContainsKey(c) || c.GetComponentInParent<WorldPanel>(true) != null)
                    continue;
                _hiddenColliders[c] = true;
                c.enabled = false;
            }
        }

        bool IsActiveLevelScene()
        {
            if (!LevelSession.IsActive)
                return false;
            return gameObject.scene.name == LevelCatalog.Get(LevelSession.Current.LevelId).XRSceneName;
        }

        void OnEnable()
        {
            _table = TableAnchor.Current;
            if (_table == null)
                return;
            if (followTable)
                _table.Moved += Place;
            Place();

            if (requiredSize.x > _table.Size.x + 0.01f || requiredSize.y > _table.Size.y + 0.01f)
                Debug.LogWarning($"[XRLevelRoot] 這一關需要 {requiredSize}，超過桌面範圍 {_table.Size}。", this);
        }

        void OnDisable()
        {
            if (_table != null)
                _table.Moved -= Place;
        }

        void OnDestroy()
        {
            if (Current != this)
                return;
            Current = null;
            if (TableAnchor.Current == null)
                return;
            TableAnchor.Current.SetLevelActive(false);
            // 還沒按開始就離開（重試、離開關卡）時，檯面要恢復顯示。
            if (_contentHidden)
                TableAnchor.Current.SetHiddenByLevel(false);
        }

        /// <summary>對齊到桌面錨點。</summary>
        public void Place()
        {
            if (_table == null)
                return;
            transform.SetPositionAndRotation(_table.transform.position, _table.transform.rotation);
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.2f, 0.8f, 0.4f, 0.8f);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(requiredSize.x, 0.001f, requiredSize.y));
            Gizmos.DrawLine(new Vector3(0f, 0f, -requiredSize.y / 2f), new Vector3(0f, 0f, -requiredSize.y / 2f - 0.15f));
        }
#endif
    }
}

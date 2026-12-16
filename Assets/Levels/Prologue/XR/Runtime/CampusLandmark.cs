using System;
using System.Collections;
using TMPro;
using TrackingNIU.XR;
using UnityEngine;

namespace XunJiYiDa.Levels.Prologue.XR
{
    /// <summary>
    /// 立體校園地圖上的一個地點。碰一下圖釘（或用射線瞄準按握把鍵）打開知識卡，
    /// 讀完後書本出現在這個地點上方。
    /// </summary>
    public sealed class CampusLandmark : MonoBehaviour
    {
        [SerializeField] string displayName;
        [SerializeField] string cardTitle;
        [SerializeField, TextArea(3, 8)] string cardBody;

        [SerializeField, Tooltip("藏在這裡的書")]
        XRGrabbable book;
        [SerializeField, Tooltip("面板上的書名，例如「紅色」")]
        string bookName;
        [SerializeField] string bookColorHex;

        [Header("外觀")]
        [SerializeField] XRPokeTarget pokeTarget;
        [SerializeField, Tooltip("圖釘：還沒探索時輕微跳動")]
        Transform pin;
        [SerializeField, Tooltip("名牌底板與文字：書收進書箱後變色")]
        Renderer signPlate;
        [SerializeField] TMP_Text signText;
        [SerializeField] Material collectedMaterial;
        [SerializeField, Min(0f)] float bobHeight = 0.006f;
        [SerializeField, Min(0.05f)] float bookRevealSeconds = 0.45f;

        Vector3 _pinHome;
        bool _waiting = true;

        public string DisplayName => displayName;
        public string CardTitle => cardTitle;
        public string CardBody => cardBody;
        public XRGrabbable Book => book;
        public string ColoredBookName => $"<color={bookColorHex}>{bookName}</color>";

        public event Action<CampusLandmark> Selected;

        void Awake() => _pinHome = pin.localPosition;

        void OnEnable() => pokeTarget.Poked += OnPoked;
        void OnDisable() => pokeTarget.Poked -= OnPoked;

        void Update()
        {
            if (_waiting)
                pin.localPosition = _pinHome + Vector3.up * (bobHeight * (0.5f + 0.5f * Mathf.Sin(Time.time * 4f)));
        }

        /// <summary>能不能選這個地點。已經找到書的地點不會再開放。</summary>
        public void SetSelectable(bool value) => pokeTarget.SetInteractable(value && _waiting);

        /// <summary>知識卡讀完：收起圖釘，書本從地點升起。</summary>
        public void RevealBook()
        {
            _waiting = false;
            SetSelectable(false);
            pin.gameObject.SetActive(false);
            book.gameObject.SetActive(true);
            StartCoroutine(GrowBook());
        }

        /// <summary>書已經收進書箱：名牌換成完成的顏色。</summary>
        public void MarkCollected()
        {
            signPlate.sharedMaterial = collectedMaterial;
            signText.color = Color.white;
        }

        void OnPoked(XRPokeTarget target, UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor interactor)
            => Selected?.Invoke(this);

        IEnumerator GrowBook()
        {
            book.SetGrabEnabled(false);
            for (var t = 0f; t < 1f; t += Time.deltaTime / bookRevealSeconds)
            {
                book.transform.localScale = Vector3.one * Mathf.SmoothStep(0.05f, 1f, t);
                yield return null;
            }
            book.transform.localScale = Vector3.one;
            book.SetGrabEnabled(true);
        }
    }
}

using System;
using TMPro;
using TrackingNIU.XR;
using UnityEngine;

namespace XunJiYiDa.Levels.Prologue.XR
{
    /// <summary>
    /// 立體校園地圖上的一個地點。碰一下圖釘（或用射線瞄準按握把鍵），
    /// 故事書就從這個地點跳出來。
    /// </summary>
    public sealed class CampusLandmark : MonoBehaviour
    {
        [SerializeField] string displayName;
        [SerializeField, Tooltip("藏在這裡的書")]
        StoryBook book;

        [Header("外觀")]
        [SerializeField] XRPokeTarget pokeTarget;
        [SerializeField, Tooltip("圖釘：還沒探索時輕微跳動")]
        Transform pin;
        [SerializeField, Tooltip("名牌底板與文字：書收進書箱後變色")]
        Renderer signPlate;
        [SerializeField] TMP_Text signText;
        [SerializeField] Material collectedMaterial;
        [SerializeField, Min(0f)] float bobHeight = 0.006f;

        Vector3 _pinHome;
        bool _waiting = true;

        public string DisplayName => displayName;
        public StoryBook Book => book;
        /// <summary>書跳出來的位置。</summary>
        public Vector3 BookStart => pin.position;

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

        /// <summary>找到書了：收起圖釘，之後不再開放。</summary>
        public void HidePin()
        {
            _waiting = false;
            SetSelectable(false);
            pin.gameObject.SetActive(false);
        }

        /// <summary>書已經收進書箱：名牌換成完成的顏色。</summary>
        public void MarkCollected()
        {
            signPlate.sharedMaterial = collectedMaterial;
            signText.color = Color.white;
        }

        void OnPoked(XRPokeTarget target, UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor interactor)
            => Selected?.Invoke(this);
    }
}

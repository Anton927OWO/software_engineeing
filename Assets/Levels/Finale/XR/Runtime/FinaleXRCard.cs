using System;
using TMPro;
using TrackingNIU.XR;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace XunJiYiDa.Levels.Finale.XR
{
    public sealed class FinaleXRCard : MonoBehaviour
    {
        [SerializeField] private XRPokeTarget target;
        [SerializeField] private Transform pivot;
        [SerializeField] private GameObject cover;
        [SerializeField] private GameObject front;
        [SerializeField] private SpriteRenderer picture;
        [SerializeField] private TMP_Text clue;
        [SerializeField] private GameObject matchedMarker;

        private bool faceUp;
        private bool pendingFace;
        private float flipProgress = 1f;

        public void Bind(Sprite sprite, string hint, Action<IXRSelectInteractor> onPoke)
        {
            picture.sprite = sprite;
            picture.gameObject.SetActive(sprite != null);
            if (sprite != null)
            {
                var size = sprite.bounds.size;
                picture.transform.localScale = Vector3.one * Mathf.Min(0.096f / size.x, 0.083f / size.y);
            }
            clue.text = hint;
            clue.gameObject.SetActive(!string.IsNullOrEmpty(hint));
            target.Poked += (_, hand) => onPoke(hand);
        }

        public void SetInteractable(bool active) => target.SetInteractable(active);

        public void Present(bool showFace, bool matched)
        {
            matchedMarker.SetActive(matched);
            if (pendingFace == showFace)
                return;
            if (flipProgress < 1f)
                SetFace(pendingFace);
            pendingFace = showFace;
            flipProgress = 0f;
        }

        public void Advance(float seconds)
        {
            if (flipProgress >= 1f)
                return;

            flipProgress = Mathf.Min(1f, flipProgress + seconds / FinaleLevelController.FlipSeconds);
            if (flipProgress >= 0.5f && faceUp != pendingFace)
                SetFace(pendingFace);

            var angle = 90f * (1f - Mathf.Abs(2f * flipProgress - 1f));
            pivot.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void SetFace(bool showFace)
        {
            faceUp = showFace;
            cover.SetActive(!showFace);
            front.SetActive(showFace);
        }
    }
}

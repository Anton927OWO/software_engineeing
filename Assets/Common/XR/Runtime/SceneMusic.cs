using UnityEngine;

namespace TrackingNIU.XR
{
    /// <summary>放在關卡場景裡，指定這一關的背景音樂。從介紹開始播，離開場景時淡出。</summary>
    public sealed class SceneMusic : MonoBehaviour
    {
        [SerializeField] AudioClip clip;
        [SerializeField, Range(0f, 1f)] float volume = 0.3f;

        public AudioClip Clip => clip;

        void OnEnable() => MusicPlayer.Play(clip, volume);
        void OnDisable() => MusicPlayer.Stop();
    }
}

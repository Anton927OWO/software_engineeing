using UnityEngine;

namespace TrackingNIU.XR
{
    /// <summary>
    /// MR 版共用的背景音樂。跨場景保留，換場景時淡入淡出；同一首曲子會接著播，不會從頭開始。
    /// 場景用 SceneMusic 指定曲子，這裡只負責播放。
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        const float FadeSeconds = 0.6f;

        static MusicPlayer s_instance;

        AudioSource _source;
        float _volume;
        bool _stopping;

        /// <summary>目前的曲子；沒有在播（或正在淡出）時為 null。</summary>
        public static AudioClip Current => s_instance != null && !s_instance._stopping ? s_instance._source.clip : null;
        public static bool IsPlaying => Current != null && s_instance._source.isPlaying;

        public static void Play(AudioClip clip, float volume)
        {
            if (clip == null)
            {
                Stop();
                return;
            }
            if (s_instance == null)
            {
                var go = new GameObject("MusicPlayer（MR）");
                DontDestroyOnLoad(go);
                s_instance = go.AddComponent<MusicPlayer>();
                s_instance._source = go.AddComponent<AudioSource>();
                s_instance._source.playOnAwake = false;
                s_instance._source.loop = true;
                s_instance._source.spatialBlend = 0f;
                s_instance._source.ignoreListenerPause = true;
            }
            s_instance.Begin(clip, volume);
        }

        /// <summary>淡出後停止。接著呼叫 Play 同一首時會取消淡出。</summary>
        public static void Stop()
        {
            if (s_instance != null)
                s_instance._stopping = true;
        }

        public static void SetPaused(bool paused)
        {
            if (s_instance == null || s_instance._stopping)
                return;
            if (paused)
                s_instance._source.Pause();
            else
                s_instance._source.UnPause();
        }

        void Begin(AudioClip clip, float volume)
        {
            _volume = volume;
            _stopping = false;
            if (_source.clip == clip)
            {
                _source.UnPause();
                if (_source.isPlaying)
                    return;
            }
            _source.clip = clip;
            _source.volume = 0f;
            _source.Play();
        }

        void Update()
        {
            var target = _stopping ? 0f : _volume;
            _source.volume = Mathf.MoveTowards(_source.volume, target, _volume * Time.unscaledDeltaTime / FadeSeconds);
            if (!_stopping || _source.volume > 0f || _source.clip == null)
                return;
            _source.Stop();
            _source.clip = null;
        }
    }
}

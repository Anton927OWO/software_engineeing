using TrackingNIU.XR;
using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>沿用已授權音檔，音效位於文物／刷子位置；與正式面板無相依。</summary>
    public sealed class DigXRAudio : MonoBehaviour
    {
        [SerializeField] private DigXRController controller;
        [SerializeField] private DigXRFlow flow;
        [SerializeField] private BrushTool tool;
        [SerializeField] private DigXRBrushSurface[] surfaces;
        [SerializeField] private AudioClip buttonClick;
        [SerializeField] private AudioClip brushLoop;
        [SerializeField] private AudioClip artifactDiscovery;
        [SerializeField] private AudioClip artifactDamage;
        [SerializeField] private AudioClip challengeSuccess;
        [SerializeField] private AudioClip challengeFailure;
        [SerializeField] private AudioClip levelBgm;

        AudioSource effects, brush, music;
        DigChallengeState? lastState;
        XRGrabbable grabbable;
        float lastBrushMotion = -999;

        void Awake()
        {
            effects = Source("Effects", false, 1, .7f);
            brush = Source("BrushLoop", true, 1, 1);
            music = Source("Music", true, .32f, 0);
            brush.clip = brushLoop; music.clip = levelBgm;
            grabbable = tool != null ? tool.GetComponent<XRGrabbable>() : null;
        }

        AudioSource Source(string name, bool loop, float volume, float spatial)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false; source.loop = loop;
            source.volume = volume; source.spatialBlend = spatial;
            source.minDistance = .3f; source.maxDistance = 3;
            return source;
        }

        void OnEnable()
        {
            controller.Updated += Sync;
            controller.Feedback += OnFeedback;
            flow.ActionInvoked += Click;
            if (grabbable != null) grabbable.Released += StopBrush;
        }
        void Start() => Sync();

        void OnDisable()
        {
            controller.Updated -= Sync;
            controller.Feedback -= OnFeedback;
            flow.ActionInvoked -= Click;
            if (grabbable != null) grabbable.Released -= StopBrush;
            if (brush != null) brush.Stop();
            if (music != null) music.Stop();
            if (effects != null) effects.Stop();
            lastState = null;
        }

        void Click() => Play(buttonClick, .5f);
        void StopBrush(XRGrabbable _) { lastBrushMotion = -999; if (brush != null) brush.Stop(); }
        public void ToolClick(Vector3 position)
        {
            effects.transform.position = position;
            Play(buttonClick, .5f);
        }
        void Play(AudioClip clip, float volume)
        {
            if (clip != null && effects != null) effects.PlayOneShot(clip, volume);
        }

        void OnFeedback(int zone, DigBrushFeedback flags)
        {
            if (surfaces != null && zone < surfaces.Length && surfaces[zone] != null)
            {
                effects.transform.position = surfaces[zone].transform.position;
                if (surfaces[zone].Layout != null)
                {
                    var position = surfaces[zone].Layout.Position(zone);
                    effects.transform.position = surfaces[zone].transform.TransformPoint(new Vector3(position.x, .02f, position.y));
                }
            }
            if ((flags & DigBrushFeedback.Damage) != 0) Play(artifactDamage, .7f);
            else if ((flags & DigBrushFeedback.FirstSeen) != 0) Play(artifactDiscovery, .6f);
        }

        void Sync()
        {
            var rule = controller.Rule;
            if (rule == null || music == null) return;
            if (rule.State != lastState)
            {
                if ((rule.State == DigChallengeState.Ready || rule.State == DigChallengeState.Playing) && levelBgm != null)
                {
                    if (lastState == DigChallengeState.Paused) music.UnPause();
                    else if (!music.isPlaying) music.Play();
                }
                else if (rule.State == DigChallengeState.Paused) music.Pause();
                else if (rule.State != DigChallengeState.Succeeded) music.Stop(); // 過關後看文物時音樂繼續
                if (rule.HasEnded) Play(rule.State == DigChallengeState.Succeeded ? challengeSuccess : challengeFailure,
                    rule.State == DigChallengeState.Succeeded ? .7f : .6f);
                lastState = rule.State;
            }
            bool moving = false;
            for (int i = 0; i < 3; i++) moving |= rule.IsBrushing(i);
            if (moving) lastBrushMotion = Time.unscaledTime;
            else if (rule.State != DigChallengeState.Playing) lastBrushMotion = -999;
            moving |= Time.unscaledTime - lastBrushMotion <= .12f;
            moving &= rule.State == DigChallengeState.Playing;
            if (tool != null) brush.transform.position = tool.Tip.position;
            if (moving && brushLoop != null) { if (!brush.isPlaying) brush.Play(); }
            else brush.Stop();
        }
    }
}

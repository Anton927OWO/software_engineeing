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

        void Awake()
        {
            effects = Source("Effects", false, 1, .7f);
            brush = Source("BrushLoop", true, 1, 1);
            music = Source("Music", true, .32f, 0);
            brush.clip = brushLoop; music.clip = levelBgm;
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
        }

        void OnDisable()
        {
            controller.Updated -= Sync;
            controller.Feedback -= OnFeedback;
            flow.ActionInvoked -= Click;
            if (brush != null) brush.Stop();
            if (music != null) music.Stop();
            if (effects != null) effects.Stop();
            lastState = null;
        }

        void Click() => Play(buttonClick, .5f);
        void Play(AudioClip clip, float volume)
        {
            if (clip != null && effects != null) effects.PlayOneShot(clip, volume);
        }

        void OnFeedback(int zone, DigBrushFeedback flags)
        {
            if (surfaces != null && zone < surfaces.Length && surfaces[zone] != null)
                effects.transform.position = surfaces[zone].transform.position;
            if ((flags & DigBrushFeedback.Damage) != 0) Play(artifactDamage, .7f);
            else if ((flags & DigBrushFeedback.Completed) != 0) Play(artifactDiscovery, .6f);
            else if ((flags & DigBrushFeedback.FirstSeen) != 0) Play(buttonClick, .4f);
            else if ((flags & (DigBrushFeedback.Warning | DigBrushFeedback.Deep)) != 0) Play(buttonClick, .3f);
        }

        void Sync()
        {
            var rule = controller.Rule;
            if (rule == null || music == null) return;
            if (rule.State != lastState)
            {
                if (rule.State == DigChallengeState.Playing && levelBgm != null)
                {
                    if (lastState == DigChallengeState.Paused) music.UnPause();
                    else music.Play();
                }
                else if (rule.State == DigChallengeState.Paused) music.Pause();
                else music.Stop();
                if (rule.HasEnded) Play(rule.State == DigChallengeState.Succeeded ? challengeSuccess : challengeFailure, .7f);
                lastState = rule.State;
            }
            bool moving = false;
            for (int i = 0; i < 3; i++) moving |= rule.IsBrushing(i);
            moving &= rule.State == DigChallengeState.Playing;
            if (tool != null) brush.transform.position = tool.Tip.position;
            if (moving && brushLoop != null) { if (!brush.isPlaying) brush.Play(); }
            else brush.Stop();
        }
    }
}

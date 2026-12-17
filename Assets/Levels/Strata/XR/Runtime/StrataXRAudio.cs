using TrackingNIU.XR;
using UnityEngine;
namespace XunJiYiDa.Levels.Strata.XR
{
    public sealed class StrataXRAudio : MonoBehaviour
    {
        [SerializeField] private StrataXRController controller;
        [SerializeField] private AudioClip buttonClick, correct, incorrect, failure, stageSwitch, levelBgm;
        AudioSource effects, music;
        StrataPhase? previous;
        bool enteredPatterns;
        void Awake()
        {
            effects = Source("Feedback", false, .7f); music = Source("Music", true, 0); music.clip = levelBgm; music.volume = .5f;
        }
        AudioSource Source(string name, bool loop, float spatial)
        {
            var child = new GameObject(name); child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>(); source.playOnAwake = false; source.loop = loop;
            source.spatialBlend = spatial; source.dopplerLevel = 0; source.minDistance = .3f; source.maxDistance = 3; return source;
        }
        void OnEnable() { controller.Updated += Sync; controller.Feedback += Feedback; controller.ActionInvoked += Click; }
        void OnDisable()
        { controller.Updated -= Sync; controller.Feedback -= Feedback; controller.ActionInvoked -= Click; if (music != null) music.Stop(); if (effects != null) effects.Stop(); }
        void Play(AudioClip clip, float volume = .6f) { if (clip != null) effects.PlayOneShot(clip, volume); }
        void Click() => Play(buttonClick, .5f);
        void Feedback(StrataAnswer answer, Vector3 position)
        {
            effects.transform.position = position;
            // 最後一題由結算播放一次成功音效，避免與一般答對音效重疊。
            if (controller.Rule.HasEnded && answer == StrataAnswer.Correct) return;
            Play(answer == StrataAnswer.Correct ? correct : incorrect);
        }
        void Sync()
        {
            var rule = controller.Rule; if (rule == null || rule.Phase == previous) return;
            if (rule.Phase == StrataPhase.Ready)
            { if (levelBgm != null && !music.isPlaying) music.Play(); }
            else if (rule.Phase == StrataPhase.Paused) { music.Pause(); effects.Stop(); }
            else if (rule.IsRunning)
            {
                if (previous == StrataPhase.Paused) music.UnPause();
                else if (previous == StrataPhase.Ready && levelBgm != null && !music.isPlaying) music.Play();
                if (!enteredPatterns && rule.Phase == StrataPhase.Patterns) { enteredPatterns = true; Play(stageSwitch, .5f); }
            }
            else if (rule.Phase != StrataPhase.Succeeded) music.Stop(); // 過關後看文物時音樂繼續
            if (rule.HasEnded) Play(rule.Phase == StrataPhase.Succeeded ? correct : failure);
            previous = rule.Phase;
        }
    }
}

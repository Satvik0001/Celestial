using System;
using UnityEngine;

namespace Celestial
{
    public enum Signal { Button, Selection, Blocked, Release, Transform, Hint, Complete, Unlock }

    [DisallowMultipleComponent]
    public sealed class Feedback : MonoBehaviour
    {
        static readonly float[] Notes = { 1f, 1.122462f, 1.33484f, 1f, .890899f };
        [Header("Loops")]
        [SerializeField] AudioSource music, ambience;
        [SerializeField,Range(0,1)] float musicGain=.75f, ambienceGain=.54f;
        [Header("Effects")]
        [SerializeField] AudioClip button, selection, blocked, release, transformCue, hint, complete, unlock;
        [SerializeField,Range(0,1)] float effectsGain=.58f;
        [SerializeField] AudioSource[] voices = new AudioSource[3];
        readonly float[] last = new float[8];
        AudioClip[] clips;
#if UNITY_EDITOR
        Preferences currentMix;
        bool refreshMix;
        void OnValidate() => refreshMix=true;
#endif
        int note, cursor;
        [Header("Vibration")]
        [SerializeField] HapticSettings haptics=new();
        readonly TouchQueue touches=new();
        readonly TouchMotor motor=new();
        bool vibration, detailed, audible;

        AudioSource Source(string resource = null)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.volume = 0;
            if (resource != null)
            {
                source.loop = true;
                source.clip = Resources.Load<AudioClip>("Audio/" + resource);
            }
            return source;
        }

        void Awake() => Initialize();

        public void Initialize()
        {
            if (clips!=null) return;
            bool standalone=!music && !ambience;
            if (!music) music = Source("Drift");
            if (!ambience) ambience = Source("Halo");
            if (voices.Length==0) voices=new AudioSource[3];
            for (int i = 0; i < voices.Length; ++i) if (!voices[i]) voices[i] = Source();
            clips=new[]{button,selection,blocked,release,transformCue,hint,complete,unlock};
            for (int i = 0; i < clips.Length; ++i)
            {
                if (standalone && !clips[i]) clips[i] = Resources.Load<AudioClip>("Audio/" + (Signal)i);
                last[i] = float.NegativeInfinity;
            }
        }

        static void MixLoop(AudioSource source, float volume)
        {
            source.volume = volume;
            if (volume <= 0) source.Pause();
            else if (!source.isPlaying && source.clip)
            {
                source.UnPause();
                if (!source.isPlaying) source.Play();
            }
        }

        public void Apply(Preferences prefs)
        {
#if UNITY_EDITOR
            currentMix=prefs;
            refreshMix=false;
#endif
            float gain = prefs.sound ? Mathf.Clamp01(prefs.master) : 0;
            MixLoop(music, gain * Mathf.Clamp01(prefs.music) * musicGain);
            // Both loops follow the player's Music slider, with independent production trims.
            MixLoop(ambience, gain * Mathf.Clamp01(prefs.music) * Mathf.Clamp01(prefs.ambience) * ambienceGain);
            float effects = gain * Mathf.Clamp01(prefs.effects) * effectsGain;
            audible = effects > 0;
            foreach (var voice in voices)
            {
                voice.volume = effects;
                if (!audible) voice.Stop();
            }
            bool wasDetailed=detailed;
            vibration = prefs.vibration && !(prefs.bedtime && prefs.quietBedtime);
            detailed = prefs.haptics;
            if (!vibration || (wasDetailed && !detailed)) StopTouches();
        }

        public void Play(Signal signal)
        {
            float now = Time.realtimeSinceStartup;
            int index = (int)signal;
            if ((uint)index >= clips.Length) return;
            // Release and Transform are sound layers of the same arrow gesture.
            // Their timing depends on the flight path and must never add extra impacts.
            if (AllowsImpact(signal))
                touches.Request(signal switch
                {
                    Signal.Selection => TouchCue.Move,
                    Signal.Blocked => TouchCue.Blocked,
                    Signal.Hint => TouchCue.Hint,
                    Signal.Complete => TouchCue.Complete,
                    Signal.Unlock => TouchCue.Unlock,
                    _ => TouchCue.Tap
                });
            if (now - last[index] < .085f) return;
            last[index] = now;
            if (audible && clips[index])
            {
                var voice = voices[cursor++ % voices.Length];
                voice.clip = clips[index];
                voice.pitch = signal == Signal.Release ? Notes[note++ % Notes.Length] : 1f;
                voice.Play();
            }
        }

        public void Pulse(TouchCue cue)
        {
            if (!vibration || (!detailed && cue!=TouchCue.Complete && cue!=TouchCue.Unlock)) return;
            touches.Request(cue);
        }

        void LateUpdate()
        {
#if UNITY_EDITOR
            if (refreshMix && currentMix!=null)
            {
                clips=null;
                Initialize();
                Apply(currentMix);
            }
#endif
            if (touches.Take(Time.unscaledTimeAsDouble,haptics,out var pattern)) motor.Play(pattern);
        }

        void StopTouches()
        {
            touches.Clear();
            motor.Stop();
        }

        void OnDisable() => StopTouches();
        void OnApplicationPause(bool paused) { if (paused) StopTouches(); }
        void OnApplicationFocus(bool focused) { if (!focused) StopTouches(); }

        public bool AllowsImpact(Signal signal) =>
            vibration && (signal==Signal.Complete || signal==Signal.Unlock ||
                (detailed && signal is Signal.Button or Signal.Selection or Signal.Blocked or Signal.Hint));
    }
}

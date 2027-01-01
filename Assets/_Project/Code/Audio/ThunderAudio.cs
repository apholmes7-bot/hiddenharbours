using System;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Audio
{
    /// <summary>
    /// How thunder is heard (rule 6), on the clip set (block <c>Thunder</c>). It follows the lightning Core reports
    /// by the distance, is duller and softer the farther off, duller again under a roof, and stands down for the
    /// rising-wind warning: under it the thunder is held low and dark, below the warning's own voice, and none
    /// starts while the warning is just coming up. With no takes it is silent.
    /// </summary>
    [Serializable]
    public sealed class ThunderAudioTuning
    {
        [Tooltip("Takes for a strike close by, some way off, and far away. Empty = silent.")]
        public AudioClip[] Near = new AudioClip[0], Middle = new AudioClip[0], Far = new AudioClip[0];
        [Tooltip("Metres up to which a strike is close by, and from which it is far away.")]
        [Min(0f)] public float NearWithinMetres = 1400f;
        [Min(0f)] public float FarFromMetres = 3200f;
        [Tooltip("Level on the ambience bus at the nearest and at the farthest.")]
        [Range(0f, 1f)] public float NearGain = 0.55f;
        [Range(0f, 1f)] public float FarGain = 0.22f;
        [Tooltip("The metres those two levels stand for.")]
        [Min(0f)] public float NearestMetres = 700f;
        [Min(1f)] public float FarthestMetres = 5200f;
        [Tooltip("Low-pass (Hz) at the nearest and at the farthest, outdoors.")]
        [Min(20f)] public float NearCutoffHz = 5000f;
        [Min(20f)] public float FarCutoffHz = 420f;
        [Header("Under a roof")]
        [Range(0f, 1f)] public float IndoorsGain = 0.55f;
        [Min(20f)] public float IndoorsCutoffHz = 260f;
        [Header("The rising-wind warning is never covered")]
        [Tooltip("What the thunder keeps of its level once the warning is up, and how dark it is then. The warning's voice lies from 200 to 500 Hz.")]
        [Range(0f, 1f)] public float UnderTellGain = 0.5f;
        [Min(20f)] public float UnderTellCutoffHz = 170f;
        [Tooltip("How far up the warning (0 .. 1) all of that holds.")]
        [Range(0.01f, 1f)] public float UnderTellKnee = 0.15f;
        [Tooltip("Seconds after the warning starts in which no thunder starts.")]
        [Min(0f)] public float TellAloneSeconds = 4f;
    }

    /// <summary>The thunder's decisions, pure.</summary>
    public static class ThunderAudioLogic
    {
        public static float Far01(float metres, ThunderAudioTuning t) => Mathf.InverseLerp(t.NearestMetres, t.FarthestMetres, metres);

        public static AudioClip[] TakesFor(float metres, ThunderAudioTuning t)
        {
            AudioClip[] wanted = metres <= t.NearWithinMetres ? t.Near : metres >= t.FarFromMetres ? t.Far : t.Middle;
            return wanted != null && wanted.Length > 0 ? wanted : null;
        }

        private static float Tell(float tell01, ThunderAudioTuning t) => Mathf.Clamp01(tell01 / Mathf.Max(0.01f, t.UnderTellKnee));

        public static float Gain(float metres, float roof01, float tell01, ThunderAudioTuning t)
            => Mathf.Lerp(t.NearGain, t.FarGain, Far01(metres, t)) * Mathf.Lerp(1f, t.IndoorsGain, Mathf.Clamp01(roof01))
             * Mathf.Lerp(1f, t.UnderTellGain, Tell(tell01, t));

        /// <summary>The darkest of what the distance, the roof and the warning ask for.</summary>
        public static float CutoffHz(float metres, float roof01, float tell01, ThunderAudioTuning t)
        {
            float air = Slide(t.NearCutoffHz, t.FarCutoffHz, Far01(metres, t));
            float roof = Slide(t.NearCutoffHz, t.IndoorsCutoffHz, Mathf.Clamp01(roof01));
            float tell = Slide(t.NearCutoffHz, t.UnderTellCutoffHz, Tell(tell01, t));
            return Mathf.Min(air, Mathf.Min(roof, tell));
        }

        private static float Slide(float from, float to, float x)
            => Mathf.Exp(Mathf.Lerp(Mathf.Log(Mathf.Max(20f, from)), Mathf.Log(Mathf.Max(20f, to)), x));
    }

    /// <summary>Thunder on its way and thunder rolling: a few voices made once, nothing made while it plays.</summary>
    public sealed class ThunderPlayer
    {
        public const int Voices = 3;
        private struct Coming { public float In, Metres; public int Seed; public bool Set; }

        private readonly ThunderAudioTuning _t;
        private readonly AudioSource[] _voices;
        private readonly AudioLowPassFilter[] _filters;
        private readonly float[] _metres = new float[Voices];
        private readonly Coming[] _coming = new Coming[4];
        private float _tellUpFor;

        /// <summary>How many rolls have started (tests and captures).</summary>
        public int Rolled { get; private set; }

        public ThunderPlayer(ThunderAudioTuning tuning, AudioSource[] voices, AudioLowPassFilter[] filters)
        {
            _t = tuning ?? new ThunderAudioTuning();
            _voices = voices; _filters = filters;
        }

        /// <summary>A strike was seen: its thunder is on the way.</summary>
        public void Hear(in LightningSeen seen)
        {
            for (int i = 0; i < _coming.Length; i++)
            {
                if (_coming[i].Set) continue;
                _coming[i] = new Coming { In = seen.ThunderAfterSeconds, Metres = seen.Strike.DistanceMetres, Seed = seen.Strike.Seed, Set = true };
                return;
            }
        }

        /// <summary>Forget what is on the way (a sleep, a load).</summary>
        public void Drop() => Array.Clear(_coming, 0, _coming.Length);

        /// <summary>One frame. A pause holds what is on the way.</summary>
        public void Tick(float seconds, bool held, float bus, float roof01, float tell01)
        {
            _tellUpFor = tell01 > 0f ? _tellUpFor + seconds : 0f;
            if (!held)
                for (int i = 0; i < _coming.Length; i++)
                {
                    if (!_coming[i].Set) continue;
                    _coming[i].In -= seconds;
                    if (_coming[i].In > 0f) continue;
                    _coming[i].Set = false;
                    if (tell01 > 0f && _tellUpFor < _t.TellAloneSeconds) continue;
                    Roll(_coming[i]);
                }
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i] == null || !_voices[i].isPlaying) continue;
                _voices[i].volume = Mathf.Clamp01(bus * ThunderAudioLogic.Gain(_metres[i], roof01, tell01, _t));
                if (_filters[i] != null) _filters[i].cutoffFrequency = ThunderAudioLogic.CutoffHz(_metres[i], roof01, tell01, _t);
            }
        }

        private void Roll(in Coming c)
        {
            AudioClip[] takes = ThunderAudioLogic.TakesFor(c.Metres, _t);
            AudioClip clip = takes != null ? takes[c.Seed % takes.Length] : null;
            if (clip == null) return;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i] == null || _voices[i].isPlaying) continue;
                _metres[i] = c.Metres;
                _voices[i].clip = clip;
                _voices[i].volume = 0f;   // the mix sets it this same frame
                _voices[i].Play();
                Rolled++;
                return;
            }
        }
    }
}

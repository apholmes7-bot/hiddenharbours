using System;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Audio
{
    /// <summary>
    /// How the rain is heard (rule 6), owner-editable on the clip set (block <c>Rain</c>). Two seamless beds,
    /// rain on the ground and rain on water, follow the rain the player SEES (Core's <see cref="VisibleRain"/>,
    /// which the falling rain reports as it draws), blended by how much water is around the listener, muffled
    /// under a roof, and giving way as the rising-wind tell rises so the tell is never masked.
    ///
    /// <para>Nothing here is simulation: these numbers only shape what is heard.</para>
    /// </summary>
    [Serializable]
    public sealed class RainAudioTuning
    {
        [Header("Level (on the ambience bus; the cue duck applies, as to the sea beds)")]
        [Tooltip("Rain on the ground at a full downpour. The bed is cut to -32 LUFS, under the calm sea bed.")]
        [Range(0f, 1f)] public float GroundGain = 0.5f;

        [Tooltip("Rain on water at a full downpour. The bed is cut to -30 LUFS.")]
        [Range(0f, 1f)] public float WaterGain = 0.45f;

        [Tooltip("How the drawn rain's intensity becomes level: level = intensity ^ this. Above 1 keeps a " +
                 "drizzle quiet and lets a downpour come up.")]
        [Range(0.25f, 3f)] public float IntensityExponent = 1.3f;

        [Tooltip("Seconds for the beds to follow the drawn rain from nothing to a full downpour (and back): " +
                 "the ease in and out.")]
        [Min(0.01f)] public float FollowSeconds = 4f;

        [Header("Ground or water")]
        [Tooltip("Metres from the listener at which the ground is sampled for open water (a ring of points).")]
        [Min(0f)] public float ShoreRingMetres = 8f;

        [Tooltip("Points on that ring (and the listener's own point): the share of them under water is the share " +
                 "of rain heard on water.")]
        [Range(1, 16)] public int ShoreSamples = 8;

        [Tooltip("On the boat, the share of rain heard on water (the rest on the deck, as rain on the ground).")]
        [Range(0f, 1f)] public float AtSeaWaterShare = 0.85f;

        [Tooltip("Seconds for the ground/water blend to follow the listener (walking onto a wharf is no jump).")]
        [Min(0.01f)] public float BlendSeconds = 2f;

        [Header("Under a roof")]
        [Tooltip("The beds' level indoors (on the roof, through the walls), as a share of outdoors.")]
        [Range(0f, 1f)] public float IndoorsGain = 0.4f;

        [Tooltip("The beds' low-pass cutoff indoors (Hz); open outdoors.")]
        [Min(10f)] public float IndoorsCutoffHz = 900f;

        [Tooltip("The beds' low-pass cutoff outdoors (Hz): above hearing, so the filter is off.")]
        [Min(10f)] public float OutdoorsCutoffHz = 22000f;

        [Tooltip("Seconds for the rain to move under a roof (and back out): its own, slower and eased, so " +
                 "stepping indoors muffles the rain rather than switching a layer off. The other beds keep the " +
                 "clip set's IndoorsAmbienceBlendSeconds.")]
        [Min(0.01f)] public float RoofSeconds = 2.5f;

        [Header("The rising-wind tell is never masked")]
        [Tooltip("The rain's level once the rising-wind tell is up, as a share of its level without it.")]
        [Range(0f, 1f)] public float UnderTellFloor = 0.15f;

        [Tooltip("How far up the tell (0..1) the rain has given way all the way to the floor: early, so the " +
                 "warning's first breath is already clear of the rain.")]
        [Range(0.01f, 1f)] public float UnderTellKnee = 0.15f;

        public static RainAudioTuning Default => new RainAudioTuning();
    }

    /// <summary>The rain beds' decisions, pure so they are tested headless. <see cref="RainBedPlayer"/> plays them.</summary>
    public static class RainAudioLogic
    {
        /// <summary>The level the drawn rain asks for: 0 dry .. 1 a downpour, shaped by the exponent.</summary>
        public static float Wanted(float intensity01, float exponent)
        {
            float i = Mathf.Clamp01(intensity01);
            return i <= 0f ? 0f : Mathf.Pow(i, Mathf.Max(0.01f, exponent));
        }

        /// <summary>One step of the follow toward <paramref name="target"/>: the whole range in
        /// <paramref name="seconds"/>.</summary>
        public static float Follow(float level, float target, float deltaSeconds, float seconds)
        {
            float rate = seconds > 0f ? deltaSeconds / seconds : 1f;
            return Mathf.MoveTowards(level, Mathf.Clamp01(target), Mathf.Max(0f, rate));
        }

        /// <summary>The share of rain heard on water: <paramref name="atSea"/>'s share aboard; else the share of
        /// the listener's point and the ring's points that lie under water.</summary>
        public static float WaterShare(bool aboard, float atSea, int wetPoints, int points)
            => aboard ? Mathf.Clamp01(atSea) : points > 0 ? Mathf.Clamp01((float)wetPoints / points) : 0f;

        /// <summary>A ring point: <paramref name="k"/> of <paramref name="count"/> around <paramref name="centre"/>.</summary>
        public static Vector2 RingPoint(Vector2 centre, float radius, int k, int count)
        {
            float a = count > 0 ? k * (Mathf.PI * 2f / count) : 0f;
            return centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
        }

        /// <summary>The level both beds are multiplied by: the ambience bus (ducked), the roof and the tell.</summary>
        public static float Bus(float ambDucked, float indoors01, float tell01, RainAudioTuning t)
            => ambDucked * AudioDirectorLogic.UnderRoofGain(indoors01, t.IndoorsGain) * UnderTell(tell01, t);

        /// <summary>How far under the roof the rain is heard, 0 out .. 1 in, from the linear roof follower
        /// <paramref name="roofLinear01"/>: eased at both ends (smoothstep), so the muffle starts and settles softly.</summary>
        public static float RoofEase(float roofLinear01)
        {
            float x = Mathf.Clamp01(roofLinear01);
            return x * x * (3f - 2f * x);
        }

        /// <summary>The rain's give-way to the rising-wind tell: 1 with no tell, down to the floor by the knee.</summary>
        public static float UnderTell(float tell01, RainAudioTuning t)
            => Mathf.Lerp(1f, Mathf.Clamp01(t.UnderTellFloor), Mathf.Clamp01(tell01 / Mathf.Max(0.01f, t.UnderTellKnee)));
    }

    /// <summary>
    /// <b>The rain beds.</b> Two looping sources made once by the <see cref="AudioDirector"/>, each with a
    /// low-pass for the roof. Started when the rain first comes and stopped when it has faded away, so a dry
    /// day runs no rain at all.
    /// </summary>
    public sealed class RainBedPlayer
    {
        private readonly RainAudioTuning _t;
        private readonly AudioSource _ground, _water;
        private readonly AudioLowPassFilter _groundFilter, _waterFilter;
        private float _level01;
        private float _water01;

        /// <summary>The followed rain level, 0..1 (tests and captures).</summary>
        public float Level => _level01;

        /// <summary>The followed share heard on water, 0..1.</summary>
        public float WaterShare => _water01;

        public RainBedPlayer(RainAudioTuning tuning, AudioSource ground, AudioSource water,
                             AudioLowPassFilter groundFilter, AudioLowPassFilter waterFilter)
        {
            _t = tuning ?? new RainAudioTuning();
            _ground = ground; _water = water;
            _groundFilter = groundFilter; _waterFilter = waterFilter;
        }

        private float _roofLinear01;

        /// <summary>How far under the roof the rain is heard now, 0..1, eased (tests and captures).</summary>
        public float Roof01 => RainAudioLogic.RoofEase(_roofLinear01);

        /// <summary>Move the rain toward under-the-roof (or out) by one frame; returns <see cref="Roof01"/>.</summary>
        public float StepRoof(bool indoors, float deltaSeconds)
        {
            _roofLinear01 = RainAudioLogic.Follow(_roofLinear01, indoors ? 1f : 0f, deltaSeconds, _t.RoofSeconds);
            return Roof01;
        }

        /// <summary>The water share sampled now (the director samples at its 4 Hz).</summary>
        public float SampledWaterShare { get; set; }

        /// <summary>One frame: <paramref name="bus"/> is <see cref="RainAudioLogic.Bus"/>.</summary>
        public void Tick(float intensity01, float deltaSeconds, float bus, float indoors01)
        {
            _level01 = RainAudioLogic.Follow(_level01, RainAudioLogic.Wanted(intensity01, _t.IntensityExponent),
                                             deltaSeconds, _t.FollowSeconds);
            _water01 = RainAudioLogic.Follow(_water01, SampledWaterShare, deltaSeconds, _t.BlendSeconds);
            float cutoff = VenueMusicLogic.CutoffHz(indoors01, _t.OutdoorsCutoffHz, _t.IndoorsCutoffHz);
            bool filter = indoors01 > 0f;
            Drive(_ground, _groundFilter, bus * _level01 * (1f - _water01) * _t.GroundGain, cutoff, filter);
            Drive(_water, _waterFilter, bus * _level01 * _water01 * _t.WaterGain, cutoff, filter);
        }

        private static void Drive(AudioSource src, AudioLowPassFilter lp, float volume, float cutoff, bool filter)
        {
            if (src == null || src.clip == null) return;
            src.volume = Mathf.Clamp01(volume);
            if (lp != null)
            {
                lp.cutoffFrequency = cutoff;
                lp.enabled = filter;
            }
            if (volume > 0f && !src.isPlaying) src.Play();
            else if (volume <= 0f && src.isPlaying) src.Stop();
        }
    }
}

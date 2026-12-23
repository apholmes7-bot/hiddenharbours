using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    // The driver publishes the carrier wave alongside the final (including storm
    // and heel) angle. Never estimate a derivative from the previous frame.
    public interface IDeckRollSource
    {
        float RollPhaseDegrees { get; set; }
        float RollPeakDegrees { get; set; }
    }

    [Serializable]
    public sealed class DeckStanceSettings
    {
        [Min(0)] public float SwayDegrees = 1.5f;
        [Min(0)] public float StrongDegrees = 6f;
        [Min(0)] public float BraceDegrees = 11f;
        [Range(0, 1)] public float CrewFooting = 1f;
    }

    public readonly struct DeckStancePose
    {
        public readonly string State;
        public readonly float Phase;
        public readonly float Lean;
        readonly float _wave;

        // The four peak angles are facts of the keyed poses. Choose the stance
        // by amplitude so a level crossing never changes the stance twice.
        public DeckStancePose(DeckStanceSettings bands, float roll, float peak, float phaseDegrees,
                          float bearing, float footing)
        {
            peak = Mathf.Max(Mathf.Abs(roll), Mathf.Abs(peak));
            float authored;
            if (peak >= bands.BraceDegrees) { State = "deckBrace"; authored = 14f; }
            else if (peak >= bands.StrongDegrees) { State = "deckSwayStrong"; authored = 10f; }
            else if (peak >= bands.SwayDegrees) { State = "deckSway"; authored = 5f; }
            else { State = "deckCalm"; authored = 1.5f; }

            // Negative hull roll is port down. Looking astern reverses left and
            // right. Broadside, the slope is fore/aft and needs no lateral lean.
            float across = Mathf.Cos(bearing * Mathf.Deg2Rad);
            float sign = across < 0f ? 1f : -1f;
            _wave = peak > 0f ? sign * roll / peak : 0f;
            float branch = Mathf.Cos(phaseDegrees * Mathf.Deg2Rad) * sign;
            float arc = Mathf.Asin(Mathf.Clamp(_wave, -1f, 1f)) / (2f * Mathf.PI);
            Phase = peak == 0 ? 0 : Mathf.Repeat(branch < 0 ? 0.5f - arc : arc, 1);
            Lean = Mathf.Abs(roll * across) * Mathf.Clamp01(footing) / authored;
        }

        public int Frame(int count) => Mathf.RoundToInt(Phase * count) % count;

        // Compensate for the sampled sine so even halfway between two keys
        // there is no over-correction on the way through upright.
        public float Weight(int frame, int count)
        {
            float wave = Mathf.Sin(2f * Mathf.PI * frame / count);
            return Mathf.Abs(wave) < 0.0001f || wave * _wave <= 0f ? 0f : Mathf.Clamp01(Lean / Mathf.Abs(wave));
        }
    }
}

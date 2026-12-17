using System;
using UnityEngine;

namespace HiddenHarbours.Audio
{
    /// <summary>
    /// How talk is heard as the bubble fills (rule 6), owner-editable on the clip set
    /// (<c>Assets/_Project/Audio/Resources/AudioClipSet.asset</c>, block <c>TalkTicks</c>). One soft tick
    /// (the <c>TalkTick</c> slot) about every third letter, at a pitch that is each villager's own and the
    /// same every session. No voices.
    ///
    /// <para>Nothing here is simulation: these numbers only shape what the player hears.</para>
    /// </summary>
    [Serializable]
    public sealed class TalkTickTuning
    {
        [Header("Level (on the SFX fader)")]
        [Tooltip("A tick's level in the conversation the player is in. The clip peaks at -3 dBFS, so 0.62 " +
                 "plays it at about 0.44 of full scale, the middle of what was auditioned.")]
        [Range(0f, 1f)] public float Gain = 0.62f;

        [Tooltip("Each tick's level, +/- this share, so a line does not sound like a metronome.")]
        [Range(0f, 0.5f)] public float GainJitter = 0.13f;

        [Tooltip("A line overheard (villagers talking near the player, not to him), as a share of Gain.")]
        [Range(0f, 1f)] public float OverheardGain = 0.35f;

        [Tooltip("The player's own thoughts, as a share of Gain. 0 = silent: a thought is his head, not a villager.")]
        [Range(0f, 1f)] public float InnerVoiceGain = 0f;

        [Header("Pitch (each villager's own, from a stable hash of their id)")]
        [Tooltip("The lowest a villager's ticks are pitched.")]
        [Range(0.25f, 3f)] public float PitchLow = 1.0f;

        [Tooltip("The highest a villager's ticks are pitched. Someone with no id sits halfway.")]
        [Range(0.25f, 3f)] public float PitchHigh = 1.5f;

        [Tooltip("Each tick's pitch, +/- this share around the villager's own.")]
        [Range(0f, 0.25f)] public float PitchJitter = 0.05f;

        [Header("How often")]
        [Tooltip("One tick per this many characters of the line (spaces and punctuation count, so 4 is " +
                 "about every third letter). Punctuation itself never ticks.")]
        [Min(1f)] public float CharactersPerTick = 4f;

        [Tooltip("Never two ticks from one bubble closer than this, seconds: a long frame that reveals many " +
                 "letters at once gives one tick, not a burst.")]
        [Min(0f)] public float MinSpacingSeconds = 0.05f;

        [Tooltip("Never two overheard ticks closer than this, seconds, however many bubbles fill at once: a " +
                 "crowd talking is no busier than one villager (whose ticks come 0.067 s apart at the closest).")]
        [Min(0f)] public float OverheardMinSpacingSeconds = 0.065f;

        [Tooltip("Overheard lines stay quiet this long after a tick of the conversation the player is in.")]
        [Min(0f)] public float ConversationHoldsSeconds = 0.3f;

        [Tooltip("A bubble not heard from for this long starts afresh (its first tick plays at once).")]
        [Min(0f)] public float FreshLineSeconds = 0.5f;

        [Tooltip("Ticks that may sound at once (the voices are made once, at boot).")]
        [Range(1, 8)] public int Voices = 4;

        [Tooltip("Seeds the per-tick variation. Audio is not simulation, but there is no global randomness either.")]
        public int Seed = 41;

        /// <summary>The shipped defaults (a fresh instance: the caller may change it).</summary>
        public static TalkTickTuning Default => new TalkTickTuning();
    }
}

using System;
using UnityEngine;

namespace HiddenHarbours.Audio
{
    /// <summary>
    /// Where the music sits in the mix (rule 6): the songs outdoors and under a roof, a venue's own band, and
    /// how far all of it eases back while a conversation is open on screen. These scale what the director
    /// hands the players as their music bus; the player's music slider is not touched. An overheard line is
    /// not a conversation (it opens none), so it never dips the music.
    /// </summary>
    [Serializable]
    public sealed class MusicMixTuning
    {
        [Tooltip("The songs and place tunes outdoors, as a share of the music bus (the title tune is not scaled).")]
        [Range(0f, 1f)] public float SongOutdoorsGain = 0.891f;   // -1 dB

        [Tooltip("The songs and place tunes under a roof, as a share of the music bus. Blended with the " +
                 "outdoor share as the player steps in and out (the indoor beds' own blend).")]
        [Range(0f, 1f)] public float SongIndoorsGain = 0.794f;    // -2 dB

        [Tooltip("A venue's own music (the tavern's band), as a share of the music bus.")]
        [Range(0f, 1f)] public float VenueGain = 0.631f;          // -4 dB

        [Tooltip("Decibels all the music eases back while a conversation is open on screen, on top of a " +
                 "venue's own dip (0 = none).")]
        [Range(-24f, 0f)] public float TalkDipDb = -2f;

        [Tooltip("Seconds for the music to ease back as a conversation opens.")]
        [Min(0.01f)] public float TalkDipAttackSeconds = 0.3f;

        [Tooltip("Seconds for it to come back once the conversation closes.")]
        [Min(0.01f)] public float TalkDipReleaseSeconds = 1.2f;
    }

    /// <summary>The music mix's arithmetic, pure so it is tested without the engine.</summary>
    public static class MusicMixLogic
    {
        /// <summary>The songs' share of the bus: the outdoor share, blended to the indoor one by
        /// <paramref name="indoors01"/>.</summary>
        public static float SongGain(MusicMixTuning t, float indoors01)
            => t == null ? 1f : Mathf.Lerp(Mathf.Clamp01(t.SongOutdoorsGain), Mathf.Clamp01(t.SongIndoorsGain), Mathf.Clamp01(indoors01));

        /// <summary>A venue's music's share of the bus.</summary>
        public static float VenueGain(MusicMixTuning t) => t == null ? 1f : Mathf.Clamp01(t.VenueGain);

        /// <summary>One step of the talk dip toward 1 while <paramref name="talking"/>, back toward 0 after.</summary>
        public static float StepTalk(float dip01, bool talking, float deltaSeconds, MusicMixTuning t)
            => t == null ? 0f
                         : VenueMusicLogic.StepTalk(dip01, talking, deltaSeconds, t.TalkDipAttackSeconds, t.TalkDipReleaseSeconds);

        /// <summary>The talk dip's level multiplier: 1 with none, the dip at full; the decibels move evenly
        /// through the ease.</summary>
        public static float TalkGain(float dip01, MusicMixTuning t)
            => t == null ? 1f : Mathf.Pow(10f, Mathf.Min(0f, t.TalkDipDb) * Mathf.Clamp01(dip01) / 20f);
    }
}

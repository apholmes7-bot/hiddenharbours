using UnityEngine;

namespace HiddenHarbours.Audio
{
    /// <summary>
    /// <b>A venue's own music, as data</b> (rule 2): one looping recording that plays in one place while that
    /// place wants it (the St Peters tavern's evening waltz, heard in the barroom and muffled through its
    /// walls). One asset per piece, keyed by a stable, append-only <see cref="Id"/> (<c>music.snake_case</c>),
    /// living under <c>Assets/_Project/Audio/Resources/VenueMusic/</c>, where the audio director finds every
    /// one at boot.
    ///
    /// <para><b>The clip is replaceable.</b> Everything the beat clock needs (tempo, beats per bar, beats in
    /// the loop) is here beside the clip, never in code, so a new recording of the same piece is one
    /// inspector edit: drop the new loop on <see cref="Loop"/> and, only if its tempo or length differs,
    /// change the three numbers. A content test holds the clip's length to
    /// <see cref="LoopBeats"/> at <see cref="Bpm"/>.</para>
    ///
    /// <para><b>The whole clip loops</b>, gaplessly, from its first sample: the recording must already carry
    /// its own wrapped tails. No crossfade is applied.</para>
    /// </summary>
    [CreateAssetMenu(fileName = "VenueMusic", menuName = "Hidden Harbours/Audio/Venue Music")]
    public sealed class VenueMusicDef : ScriptableObject
    {
        [Tooltip("Stable, append-only id, music.snake_case.")]
        public string Id = "music.example";

        [Tooltip("The id of the venue this plays in (its own Def's id, for example tavern.st_peters). The venue " +
                 "says when the music is wanted and whether the player is inside.")]
        public string VenueId = "";

        [Header("The loop")]
        [Tooltip("The seamless loop, played whole and repeated with no gap. Import it Streaming, Vorbis, " +
                 "preserving its sample rate.")]
        public AudioClip Loop;

        [Tooltip("Beats per minute of the loop.")]
        [Min(1f)] public float Bpm = 66f;

        [Tooltip("Beats in one bar (3 for a waltz).")]
        [Min(1)] public int BeatsPerBar = 3;

        [Tooltip("Beats in one pass of the loop. The clip's length must equal this many beats at Bpm.")]
        [Min(1)] public int LoopBeats = 48;

        [Header("When it plays")]
        [Tooltip("On: the loop plays only between PlaysFromHour and PlaysUntilHour (while the venue also wants " +
                 "music), for a recording of musicians who are only there for part of the evening. Off: whenever " +
                 "the venue wants music.")]
        public bool PlaysOnlyInHours;

        [Tooltip("The clock hour the loop starts (0..24): the tavern band strikes up at 21:30 (the band's routine " +
                 "blocks; a content test holds the two equal).")]
        [Range(0f, 24f)] public float PlaysFromHour = 21.5f;

        [Tooltip("The clock hour the loop stops (0..24; earlier than PlaysFromHour runs over midnight): the band " +
                 "stops at 23:00.")]
        [Range(0f, 24f)] public float PlaysUntilHour = 23f;

        [Header("Level")]
        [Tooltip("The loop's level, as a fraction of the music bus (the player's music fader). Inside the room it " +
                 "is trimmed by InsideTrimDb; outside it is scaled by OutsideGain.")]
        [Range(0f, 1f)] public float Volume = 0.8f;

        [Tooltip("Decibels added to Volume inside the room (0 = Volume itself; negative is quieter), so the room " +
                 "can be turned down to leave space for its own sounds without moving the level heard outside.")]
        [Range(-24f, 0f)] public float InsideTrimDb = 0f;

        [Tooltip("The loop's level just outside the walls, as a fraction of Volume (not of the trimmed room level).")]
        [Range(0f, 1f)] public float OutsideGain = 0.45f;

        [Tooltip("Outside, the loop holds OutsideGain out to this many metres from the venue's centre...")]
        [Min(0f)] public float OutsideFullMetres = 7f;

        [Tooltip("...and falls to silence at this many metres. Inside the room the distance does not matter.")]
        [Min(0f)] public float AudibleRadiusMetres = 26f;

        [Header("Through the walls")]
        [Tooltip("Low-pass cutoff heard from outside (or from upstairs), Hz: the walls take the top off.")]
        [Range(10f, 22000f)] public float OutsideCutoffHz = 900f;

        [Tooltip("Low-pass cutoff heard inside the room, Hz. At the top of the range the filter is open.")]
        [Range(10f, 22000f)] public float InsideCutoffHz = 22000f;

        [Tooltip("Seconds for the walls to open up as the player steps in (and close as he steps out). The " +
                 "playback itself never restarts: only its level and filter move.")]
        [Min(0.01f)] public float InsideBlendSeconds = 0.6f;

        [Header("Placed at the building (outside)")]
        [Tooltip("How far the loop is panned toward the venue when heard from outside, 0 (centred) .. 1 (fully to " +
                 "one side when the venue is straight left or right of the listener). In the room the pan is 0.")]
        [Range(0f, 1f)] public float OutsidePanWidth = 0.6f;

        [Tooltip("Closer than this many metres to the venue's centre the pan narrows toward centre, so walking past " +
                 "the door does not swing the band from ear to ear.")]
        [Min(0.01f)] public float PanNearMetres = 4f;

        [Header("Under a conversation")]
        [Tooltip("Decibels the loop dips while a conversation is open on screen (0 = no dip).")]
        [Range(-24f, 0f)] public float TalkDuckDb = -6f;

        [Tooltip("Seconds for the loop to dip when a conversation opens.")]
        [Min(0.01f)] public float TalkDuckAttackSeconds = 0.3f;

        [Tooltip("Seconds for the loop to come back when the conversation closes.")]
        [Min(0.01f)] public float TalkDuckReleaseSeconds = 1f;

        [Header("Start and stop")]
        [Tooltip("Seconds to fade in from silence when the venue starts wanting music. Never a hard start.")]
        [Min(0.01f)] public float FadeInSeconds = 4f;

        [Tooltip("Seconds to fade out to silence when the venue stops wanting music; the loop stops after.")]
        [Min(0.01f)] public float FadeOutSeconds = 5f;

        [Header("The song bus")]
        [Tooltip("How far the music bus's song cycle yields while this is heard: 1 = the songs fall silent at the " +
                 "venue's full presence, 0 = they play on under it. Scales with how present the venue is.")]
        [Range(0f, 1f)] public float SongBusYield = 1f;
    }
}

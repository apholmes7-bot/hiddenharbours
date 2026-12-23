using System;
using UnityEngine;

namespace HiddenHarbours.Audio
{
    /// <summary>
    /// How the gulls are heard (rule 6), owner-editable on the <see cref="AudioDirector"/>. The calls
    /// follow the birds the flock has near the view (<c>GameServices.BirdPresence</c>): they come in small
    /// groups well apart, each call panned to its bird, a group fuller with a bigger and busier flock,
    /// and silent when no bird is near. Nothing here is simulation: these numbers only shape what the
    /// player hears.
    /// </summary>
    [Serializable]
    public sealed class GullCallTuning
    {
        [Tooltip("The bird these calls are, by its bird. id. Only its birds are voiced.")]
        public string SpeciesId = "bird.herring_gull";

        [Header("Hearing")]
        [Tooltip("Full volume inside the view, fading to silence this many metres beyond its edge. Keep it " +
                 "at the flock's ShowMarginMetres, so every bird heard is one the flock follows.")]
        [Min(0f)] public float HearingMarginMetres = 15f;

        [Tooltip("The widest pan (0..1): a bird at the edge of the view is never hard left or right.")]
        [Range(0f, 1f)] public float PanWidth = 0.8f;

        [Header("How many calls")]
        [Tooltip("The most calls at once (the voices are made once, at boot).")]
        [Range(1, GullCallLogic.MaxVoiceCap)] public int MaxVoices = 6;

        [Tooltip("The chorus's rate never passes this, however many birds there are. The rate sets how full a " +
                 "group is, not how often groups come.")]
        [Min(0f)] public float MaxCallsPerSecond = 3f;

        [Tooltip("Calls per second from one bird sitting or roosting.")]
        [Min(0f)] public float RestingCallsPerSecond = 0.03f;

        [Tooltip("Calls per second from one bird in the air.")]
        [Min(0f)] public float AloftCallsPerSecond = 0.08f;

        [Tooltip("Calls per second from one bird working food: a school, or the plant or the wharf in its hours.")]
        [Min(0f)] public float FeedingCallsPerSecond = 0.15f;

        [Header("Groups")]
        [Tooltip("The shortest wait from one group's last call to the next group, seconds.")]
        [Min(0f)] public float GroupGapMinSeconds = 12f;

        [Tooltip("The longest such wait, seconds. Each wait is drawn evenly between the two.")]
        [Min(0f)] public float GroupGapMaxSeconds = 40f;

        [Tooltip("Gulls come into earshot: the first group within this many seconds.")]
        [Min(0f)] public float FirstGroupWithinSeconds = 4f;

        [Tooltip("The most calls in one group.")]
        [Range(1, GullCallLogic.MaxVoiceCap)] public int GroupCallsMax = 3;

        [Tooltip("How full a group may be: the chorus's calls per second times this many seconds, rounded up, " +
                 "from one to GroupCallsMax. A few resting birds call one at a time; a feeding crowd in threes.")]
        [Min(0f)] public float GroupWindowSeconds = 2f;

        [Tooltip("The shortest wait between two calls of a group, start to start, seconds.")]
        [Min(0f)] public float CallSpacingMinSeconds = 0.6f;

        [Tooltip("The longest such wait, seconds.")]
        [Min(0f)] public float CallSpacingMaxSeconds = 2f;

        [Header("Each call")]
        [Tooltip("Each call's pitch, +/- this share, so repeats do not show.")]
        [Range(0f, 0.5f)] public float PitchJitter = 0.06f;

        [Tooltip("The gulls' level on the ambience bus.")]
        [Range(0f, 1f)] public float CallGain = 0.44f;   // was 0.7: -4 dB

        [Tooltip("Seconds of fade in and out on every call.")]
        [Min(0f)] public float FadeSeconds = 0.06f;

        [Header("A recording in the slot")]
        [Tooltip("The shortest excerpt played from a recording, seconds.")]
        [Min(0.1f)] public float ExcerptSecondsMin = 1.5f;

        [Tooltip("The longest excerpt played from a recording, seconds.")]
        [Min(0.1f)] public float ExcerptSecondsMax = 3f;

        [Tooltip("Seeds when the calls come, which bird makes them and which call it is. Audio is not simulation, but there " +
                 "is no global randomness either.")]
        public int Seed = 11;

        /// <summary>The shipped defaults (a fresh instance: the caller may change it).</summary>
        public static GullCallTuning Default => new GullCallTuning();
    }
}

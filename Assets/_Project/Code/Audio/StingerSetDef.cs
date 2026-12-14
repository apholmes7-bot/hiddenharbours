using UnityEngine;

namespace HiddenHarbours.Audio
{
    /// <summary>The moments the score marks with a stinger.</summary>
    public enum StingerMoment
    {
        NewDay = 0,
        Sleep = 1,
        Home = 2,
        BigCatch = 3,
        WeatherTurns = 4,
        Done = 5,
    }

    /// <summary>
    /// <b>The score's stingers, as data</b> (rule 2): six short cues played once, from their first frame, over
    /// whatever music is playing, on the music bus. One asset (<c>music.snake_case</c> id) under
    /// <c>Assets/_Project/Audio/Resources/ScoreMusic/</c>. Every rule (how long a trip must be, how big a fish,
    /// how long between two weather turns) is here, never in code.
    /// </summary>
    [CreateAssetMenu(fileName = "Stingers", menuName = "Hidden Harbours/Audio/Stinger Set")]
    public sealed class StingerSetDef : ScriptableObject
    {
        [Tooltip("Stable, append-only id, music.snake_case.")]
        public string Id = "music.stingers";

        [Header("The cues (one-shots, imported compressed in memory and preloaded)")]
        [Tooltip("The player wakes to a new morning (a kept sleep that crossed the morning).")]
        public AudioClip NewDay;
        [Tooltip("The player falls asleep.")]
        public AudioClip Sleep;
        [Tooltip("Back ashore in the home region after a real trip on the water, once per trip.")]
        public AudioClip Home;
        [Tooltip("A fish near the top of its species' weight range is landed (it replaces the ordinary catch sting).")]
        public AudioClip BigCatch;
        [Tooltip("The sea state worsens a step (calm to breeze, breeze to rough), once per turn.")]
        public AudioClip WeatherTurns;
        [Tooltip("A task or Notebook entry is completed.")]
        public AudioClip Done;

        [Header("Level")]
        [Tooltip("The stingers' level, as a fraction of the music bus. One level for all six: the delivered " +
                 "relative loudness is kept.")]
        [Range(0f, 1f)] public float Volume = 0.7f;

        [Tooltip("Never two at once: a stinger asked for within this many real seconds of the last one is " +
                 "dropped (its tail is still ringing).")]
        [Min(0f)] public float MinGapSeconds = 3f;

        [Header("Home")]
        [Tooltip("The region whose shore is home (its RegionDef id).")]
        public string HomeRegionId = "region.st_peters";

        [Tooltip("A trip must last at least this many game minutes, aboard, to earn the home stinger.")]
        [Min(0f)] public float HomeMinTripGameMinutes = 30f;

        [Tooltip("...and must have taken the player at least this many metres from where he stepped aboard.")]
        [Min(0f)] public float HomeMinDistanceMetres = 40f;

        [Header("Big catch")]
        [Tooltip("A fish is big when its weight is at least this far up its species' weight range (0 the " +
                 "smallest, 1 the largest).")]
        [Range(0f, 1f)] public float BigCatchFromWeightFraction = 0.85f;

        [Header("Weather turns")]
        [Tooltip("After a weather-turn stinger, the next one waits at least this many real seconds.")]
        [Min(0f)] public float WeatherCooldownSeconds = 300f;

        /// <summary>The cue for <paramref name="moment"/>, or null.</summary>
        public AudioClip ClipFor(StingerMoment moment) => moment switch
        {
            StingerMoment.NewDay => NewDay,
            StingerMoment.Sleep => Sleep,
            StingerMoment.Home => Home,
            StingerMoment.BigCatch => BigCatch,
            StingerMoment.WeatherTurns => WeatherTurns,
            StingerMoment.Done => Done,
            _ => null,
        };
    }
}

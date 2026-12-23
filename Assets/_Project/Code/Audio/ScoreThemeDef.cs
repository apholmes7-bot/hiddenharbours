using UnityEngine;

namespace HiddenHarbours.Audio
{
    /// <summary>What a piece of the score is for, which decides where it plays.</summary>
    public enum ScoreRole
    {
        /// <summary>The title screen's loop (one mix).</summary>
        Title = 0,
        /// <summary>A place's own tune (the player's home, the light station, the general store): heard while
        /// the player is ashore inside the place's areas, instead of the village theme.</summary>
        Place = 1,
        /// <summary>The sea: heard on the water (under way, or in an open-water region). Three mixes (calm,
        /// breeze, rough) played together on one clock, their gains following the sea state.</summary>
        Sea = 2,
    }

    /// <summary>Which of a place tune's two mixes plays when.</summary>
    public enum PlaceMixRule
    {
        /// <summary>Only the main mix.</summary>
        MainOnly = 0,
        /// <summary>The alternate mix late at night (from the sunset offset to the sunrise offset), the main
        /// mix the rest of the day.</summary>
        AlternateAtNight = 1,
        /// <summary>The alternate (quiet) mix while a conversation is up on screen, the main mix otherwise. It
        /// changes on the next bar line with the def's <see cref="ScoreThemeDef.CrossfadeSeconds"/>, the same
        /// as a night change.</summary>
        AlternateWhileTalking = 2,
    }

    /// <summary>
    /// <b>One piece of the score, as data</b> (rule 2): the title loop, a place tune or the sea theme. Mixes of
    /// one piece on one shared timeline, like the village theme (<see cref="RegionThemeDef"/>): one playhead from
    /// the audio clock, the bar lines from the composer's cue sheet, nothing saved. One asset per piece, keyed by
    /// a stable, append-only <see cref="Id"/> (<c>music.snake_case</c>), under
    /// <c>Assets/_Project/Audio/Resources/ScoreMusic/</c>, where the audio director finds every one at boot.
    ///
    /// <para><b>Levels are the masters'.</b> One <see cref="Volume"/> for all the mixes, so the delivered
    /// relative loudness (a quiet indoor piece stays quiet) is kept; nothing is normalised.</para>
    /// </summary>
    [CreateAssetMenu(fileName = "ScoreTheme", menuName = "Hidden Harbours/Audio/Score Theme")]
    public sealed class ScoreThemeDef : ScriptableObject, IThemeMusic
    {
        [Tooltip("Stable, append-only id, music.snake_case.")]
        public string Id = "music.example";

        [Tooltip("What the piece is for: the title screen, a place, or the sea.")]
        public ScoreRole Role = ScoreRole.Place;

        [Header("The mixes (same length, same timeline)")]
        [Tooltip("Title: [the loop]. Place: [the main mix, the alternate (or empty)]. Sea: [calm, breeze, rough]. " +
                 "Import Streaming, Vorbis, preserving the sample rate; each is a seamless loop of LoopFrames frames.")]
        public AudioClip[] Mixes = new AudioClip[0];

        [Header("The timeline (from the cue sheet)")]
        [Tooltip("The mixes' sample rate, frames per second.")]
        [Min(1)] public int SampleRate = 48000;

        [Tooltip("Frames in one pass of the loop (the exclusive end frame). Every mix must be exactly this long.")]
        [Min(1)] public int LoopFrames = 1;

        [Tooltip("The bar's pulse a minute (documentation and the content test; the switch uses the bar frames).")]
        [Min(1f)] public float Bpm = 76f;

        [Tooltip("The meter's top number (4 for 4/4, 6 for 6/8).")]
        [Min(1)] public int BeatsPerBar = 4;

        [Tooltip("The absolute start frame of every bar line in the loop, ascending, first 0.")]
        public int[] BarStartFrames = new int[0];

        [Header("Level")]
        [Tooltip("The piece's level, as a fraction of the music bus. One level for all its mixes.")]
        [Range(0f, 1f)] public float Volume = 0.7f;

        [Header("Start and stop")]
        [Tooltip("Seconds to fade in from silence on an ordinary start (not a hand-over at a bar line).")]
        [Min(0.01f)] public float FadeInSeconds = 4f;

        [Tooltip("Seconds to fade out to silence on an ordinary stop.")]
        [Min(0.01f)] public float FadeOutSeconds = 5f;

        [Tooltip("Equal-power crossfade at the bar line when a place tune changes mix, seconds. 0 is a cut.")]
        [Range(0f, 0.2f)] public float CrossfadeSeconds = 0.04f;

        [Tooltip("A start or change is scheduled at least this far ahead, seconds.")]
        [Range(0.02f, 2f)] public float ScheduleLeadSeconds = 0.25f;

        [Header("Hand-over (place tunes)")]
        [Tooltip("When a place tune takes over from another tune, or gives way to one, the incoming tune starts " +
                 "on its own next bar line at full level and the outgoing one releases over this many seconds " +
                 "from that bar line.")]
        [Range(0.01f, 2f)] public float HandOverReleaseSeconds = 0.15f;

        [Header("Place (Role = Place)")]
        [Tooltip("The region the place is in (its RegionDef id).")]
        public string RegionId = "";

        [Tooltip("Where the place is, in the region's own metres (the player's feet): one rectangle per building " +
                 "or ground. A two-storey building's rectangle reaches up the screen over its upper storey.")]
        public Rect[] Areas = new Rect[0];

        [Tooltip("Heard only under a roof inside the areas (a house, a shop). Off: anywhere ashore inside them.")]
        public bool IndoorsOnly = true;

        [Tooltip("Which mix when.")]
        public PlaceMixRule MixRule = PlaceMixRule.MainOnly;

        [Tooltip("AlternateAtNight: the alternate mix starts this many minutes after the sky's sunset hour.")]
        public float AlternateFromSunsetMinutes = 30f;

        [Tooltip("AlternateAtNight: the alternate mix ends this many minutes after the sky's sunrise hour.")]
        public float AlternateUntilSunriseMinutes = 0f;

        [Header("Sea (Role = Sea)")]
        [Tooltip("Regions that are open water: the sea theme plays there whatever the distance from the wharf.")]
        public string[] OpenWaterRegionIds = new string[0];

        [Tooltip("Aboard anywhere else, the sea theme takes over once the player is this many metres from where " +
                 "he stepped aboard (the village theme's own under-way distance).")]
        [Min(0f)] public float UnderWayMetres = 40f;

        [Tooltip("Calm to breeze when the sea state rises to this (0..1).")]
        [Range(0f, 1f)] public float BreezeFromSeaState = 0.30f;

        [Tooltip("Breeze back to calm when the sea state falls below this (hysteresis: below BreezeFromSeaState).")]
        [Range(0f, 1f)] public float CalmBelowSeaState = 0.22f;

        [Tooltip("Breeze to rough when the sea state rises to this.")]
        [Range(0f, 1f)] public float RoughFromSeaState = 0.62f;

        [Tooltip("Rough back to breeze when the sea state falls below this (hysteresis: below RoughFromSeaState).")]
        [Range(0f, 1f)] public float BreezeBelowSeaState = 0.52f;

        [Tooltip("Seconds for the mixes' gains to cross from one sea state to the next (they always sum to 1).")]
        [Range(0.1f, 10f)] public float BlendSeconds = 3f;

        /// <summary>The mix for <paramref name="state"/>, or null.</summary>
        public AudioClip ClipFor(int state) => Mixes != null && state >= 0 && state < Mixes.Length ? Mixes[state] : null;

        // ---- IThemeMusic ---------------------------------------------------------------------------------
        string IThemeMusic.Id => Id;
        int IThemeMusic.SampleRate => SampleRate;
        int IThemeMusic.LoopFrames => LoopFrames;
        int[] IThemeMusic.BarStartFrames => BarStartFrames;
        float IThemeMusic.FadeInSeconds => FadeInSeconds;
        float IThemeMusic.FadeOutSeconds => FadeOutSeconds;
        float IThemeMusic.CrossfadeSeconds => CrossfadeSeconds;
        float IThemeMusic.ScheduleLeadSeconds => ScheduleLeadSeconds;
    }
}

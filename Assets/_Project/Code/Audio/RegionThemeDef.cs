using UnityEngine;

namespace HiddenHarbours.Audio
{
    /// <summary>The four times of day a region theme has a mix for, in the order the day runs.</summary>
    public enum ThemeState { Dawn = 0, Day = 1, Dusk = 2, Night = 3 }

    /// <summary>
    /// <b>A region's outdoor theme, as data</b> (rule 2): four mixes of one piece (dawn, day, dusk, night) on
    /// one shared timeline, played outdoors in one region in the mix that fits the hour. One asset per piece,
    /// keyed by a stable, append-only <see cref="Id"/> (<c>music.snake_case</c>), living under
    /// <c>Assets/_Project/Audio/Resources/RegionMusic/</c>, where the audio director finds every one at boot.
    ///
    /// <para><b>One playhead.</b> The four mixes are the same length and the same timeline, so the theme keeps
    /// ONE position (a function of the audio clock, see <see cref="RegionThemeLogic"/>) and a change of hour
    /// moves to the same position in the new mix at the next bar line in <see cref="BarStartFrames"/>. The bar
    /// frames are the composer's absolute list (the cue sheet), never a tempo multiplied out, so there is no
    /// drift. Nothing is saved: the position is recomputed.</para>
    ///
    /// <para><b>Levels are the masters'.</b> One <see cref="Volume"/> for all four mixes, so the delivered
    /// relative loudness (night quieter) is kept; nothing is normalised.</para>
    /// </summary>
    [CreateAssetMenu(fileName = "RegionTheme", menuName = "Hidden Harbours/Audio/Region Theme")]
    public sealed class RegionThemeDef : ScriptableObject, IThemeMusic
    {
        [Tooltip("Stable, append-only id, music.snake_case.")]
        public string Id = "music.example";

        [Tooltip("The id of the region this plays in (its RegionDef id, for example region.st_peters).")]
        public string RegionId = "";

        [Header("The four mixes (same length, same timeline)")]
        [Tooltip("Import Streaming, Vorbis, preserving the sample rate. Each is a seamless loop of LoopFrames frames.")]
        public AudioClip Dawn;
        public AudioClip Day;
        public AudioClip Dusk;
        public AudioClip Night;

        [Header("The timeline (from the cue sheet)")]
        [Tooltip("The mixes' sample rate, frames per second. The playhead counts frames at this rate.")]
        [Min(1)] public int SampleRate = 48000;

        [Tooltip("Frames in one pass of the loop (the exclusive end frame). Every mix must be exactly this long.")]
        [Min(1)] public int LoopFrames = 1;

        [Tooltip("Beats per minute (documentation and the content test; the switch uses the bar frames below).")]
        [Min(1f)] public float Bpm = 120f;

        [Tooltip("Beats in one bar.")]
        [Min(1)] public int BeatsPerBar = 4;

        [Tooltip("The absolute start frame of every bar line in the loop, ascending, first 0. A change of mix " +
                 "lands on one of these.")]
        public int[] BarStartFrames = new int[0];

        [Header("Which mix when (minutes from the sky's sunrise and sunset hours)")]
        [Tooltip("Dawn starts this many minutes after the sunrise hour (first light). Negative is before.")]
        public float DawnFromSunriseMinutes = 0f;

        [Tooltip("Day starts this many minutes after the sunrise hour.")]
        public float DayFromSunriseMinutes = 120f;

        [Tooltip("Dusk starts this many minutes after the sunset hour. Negative is before.")]
        public float DuskFromSunsetMinutes = -90f;

        [Tooltip("Night starts this many minutes after the sunset hour; it runs until dawn.")]
        public float NightFromSunsetMinutes = 30f;

        [Header("Level")]
        [Tooltip("The theme's level outdoors, as a fraction of the music bus (the player's music fader). " +
                 "One level for all four mixes: their own relative loudness is kept.")]
        [Range(0f, 1f)] public float Volume = 0.7f;

        [Tooltip("The theme's level under a roof (any building), as a fraction of its level outdoors.")]
        [Range(0f, 1f)] public float IndoorsGain = 0.35f;

        [Tooltip("Seconds for the theme to settle to its indoor (or outdoor) level after a doorway.")]
        [Min(0.01f)] public float IndoorsBlendSeconds = 1f;

        [Header("Start and stop")]
        [Tooltip("Seconds to fade in from silence when the theme is wanted again. Never a hard start.")]
        [Min(0.01f)] public float FadeInSeconds = 4f;

        [Tooltip("Seconds to fade out to silence (leaving the region, or under way on the water).")]
        [Min(0.01f)] public float FadeOutSeconds = 5f;

        [Header("Changing mix")]
        [Tooltip("Equal-power crossfade at the bar line, seconds. 0 is a sample-accurate cut at the bar line.")]
        [Range(0f, 0.2f)] public float CrossfadeSeconds = 0.04f;

        [Tooltip("The next mix is scheduled at least this far ahead (seconds) so the stream is open and " +
                 "seeked before its bar line. A bar line closer than this waits for the one after.")]
        [Range(0.02f, 2f)] public float ScheduleLeadSeconds = 0.25f;

        [Header("On the water")]
        [Tooltip("Aboard, the theme fades out once the player is this many metres from where he stepped " +
                 "aboard (under way, away from the wharf). It comes back when he steps ashore in the region.")]
        [Min(0f)] public float UnderWayMetres = 40f;

        [Header("The song bus")]
        [Tooltip("How far the music bus's song cycle yields while the theme is heard (1 = silent at full theme).")]
        [Range(0f, 1f)] public float SongBusYield = 1f;

        /// <summary>The mix for <paramref name="state"/>.</summary>
        public AudioClip ClipFor(ThemeState state) => state switch
        {
            ThemeState.Dawn => Dawn,
            ThemeState.Day => Day,
            ThemeState.Dusk => Dusk,
            _ => Night,
        };

        // ---- IThemeMusic: the same fields, read by the shared player ----------------------------------
        string IThemeMusic.Id => Id;
        int IThemeMusic.SampleRate => SampleRate;
        int IThemeMusic.LoopFrames => LoopFrames;
        int[] IThemeMusic.BarStartFrames => BarStartFrames;
        float IThemeMusic.FadeInSeconds => FadeInSeconds;
        float IThemeMusic.FadeOutSeconds => FadeOutSeconds;
        float IThemeMusic.CrossfadeSeconds => CrossfadeSeconds;
        float IThemeMusic.ScheduleLeadSeconds => ScheduleLeadSeconds;
        AudioClip IThemeMusic.ClipFor(int state) => state >= 0 && state <= (int)ThemeState.Night ? ClipFor((ThemeState)state) : null;
    }
}

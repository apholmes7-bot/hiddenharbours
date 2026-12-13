namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Where the playing music loop is, in beats</b>, for presentation that must move with it (a band's
    /// bowing, a foot tapping): read the beat here and pick the animation frame from it, never from a frame
    /// counter of its own, so the picture cannot drift from what is heard.
    ///
    /// <para>Published on <see cref="MusicClocks.Current"/> by the Audio module while a venue's loop is
    /// set up (the St Peters tavern's waltz). The position comes from the audio source's own sample position,
    /// so it is what the listener hears. Under a fixed-rate capture (<c>Time.captureFramerate</c>) it is
    /// advanced by the captured frame step instead, so a recording's animations stay in step with its
    /// frames and the loop's WAV can be laid under the video afterwards (see <see cref="Captured"/>).</para>
    ///
    /// <para><b>PRESENTATION ONLY.</b> The simulation is deterministic from (worldSeed, gameTime); nothing
    /// in a simulation system may read this. It is the speaker's clock, not the world's.</para>
    ///
    /// <para><b>Reading the phase of an animation cycle.</b> For a loop of <c>n</c> beats (the band's six),
    /// <c>clock.PhaseOver(n)</c> is 0..1 through the cycle; frame = <c>(int)(phase * frameCount)</c>.
    /// Check <see cref="Playing"/> first: while it is false the beat holds at its last value (0 before the
    /// first start).</para>
    /// </summary>
    public interface IMusicClock
    {
        /// <summary>The stable id of the music Def whose loop this is (<c>music.snake_case</c>).</summary>
        string MusicId { get; }

        /// <summary>The venue the loop plays in (its Def id, for example <c>tavern.st_peters</c>).</summary>
        string VenueId { get; }

        /// <summary>True while the loop's source is playing (at any level, including a fade).</summary>
        bool Playing { get; }

        /// <summary>Beats per minute, from the music Def.</summary>
        float Bpm { get; }

        /// <summary>Beats in one bar (3 for a waltz), from the music Def.</summary>
        int BeatsPerBar { get; }

        /// <summary>Beats in one pass of the loop, from the music Def.</summary>
        int LoopBeats { get; }

        /// <summary>Continuous beats since the start of the current pass: 0 up to (not reaching)
        /// <see cref="LoopBeats"/>. 0.5 is halfway through the first beat.</summary>
        double Beat { get; }

        /// <summary>Continuous beats since the loop was last started from its top, counting every pass:
        /// <see cref="Beat"/> plus <see cref="LoopBeats"/> per completed pass. Use it for cycles that do not
        /// divide the loop.</summary>
        double BeatsSinceStart { get; }

        /// <summary>The beat within its bar, 0-based (0, 1, 2 in a waltz; 0 is the downbeat).</summary>
        int BeatInBar { get; }

        /// <summary>The bar within the pass, 0-based.</summary>
        int Bar { get; }

        /// <summary>Completed passes since the loop was last started from its top.</summary>
        long Passes { get; }

        /// <summary>True while the position is being advanced by a fixed-rate capture's frame step rather
        /// than read from the audio source.</summary>
        bool Captured { get; }

        /// <summary>0..1 through a cycle of <paramref name="cycleBeats"/> beats, counted from the loop's
        /// top (beat 0 is phase 0). 0 for a cycle of zero or fewer beats.</summary>
        double PhaseOver(double cycleBeats);
    }

    /// <summary>
    /// The locator for the venue loop's <see cref="IMusicClock"/>. Deliberately NOT a <c>GameServices</c>
    /// member, for the reason <see cref="HullMeshPresentation"/> gives: <c>GameServices.Reset()</c> clears
    /// game-STATE services between tests and scenes, and this is presentation owned by the persistent audio
    /// director, which must survive those resets. Null until the director has read a venue music Def;
    /// consumers null-check and treat null as "no music to follow".
    /// FLAG lead-architect: new Core contract (the music clock seam).
    /// </summary>
    public static class MusicClocks
    {
        /// <summary>The venue loop's clock (the St Peters tavern's waltz), or null.</summary>
        public static IMusicClock Current { get; set; }
    }
}

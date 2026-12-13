using System;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// The arithmetic behind <see cref="IMusicClock"/>, pure so it is tested headless. Presentation only:
    /// no simulation system reads a music position.
    ///
    /// <para><b>Beats are counted against the loop's own length</b>, not against the tempo alone: a pass
    /// of <c>loopSamples</c> samples is exactly <c>loopBeats</c> beats. A rendered loop is a whole number of
    /// samples, so its length at the stated tempo is off by a fraction of a sample (the tavern waltz by
    /// under 10 microseconds); counting against the file keeps every pass's downbeat at beat 0 and an
    /// animation cycle that divides the loop never creeps across passes.</para>
    /// </summary>
    public static class MusicClockMath
    {
        /// <summary>Seconds in one beat at <paramref name="bpm"/>; 0 for a tempo of zero or less.</summary>
        public static double SecondsPerBeat(double bpm) => bpm > 0.0 ? 60.0 / bpm : 0.0;

        /// <summary>The loop's length in samples at its tempo (not rounded).</summary>
        public static double LoopSamplesAtTempo(int loopBeats, double bpm, int sampleRate)
            => loopBeats * SecondsPerBeat(bpm) * sampleRate;

        /// <summary>Beats into the pass at <paramref name="samplePosition"/> of a loop of
        /// <paramref name="loopSamples"/> samples holding <paramref name="loopBeats"/> beats, wrapped into
        /// 0..loopBeats.</summary>
        public static double BeatInLoop(double samplePosition, long loopSamples, int loopBeats)
        {
            if (loopSamples <= 0 || loopBeats <= 0) return 0.0;
            double pos = samplePosition % loopSamples;
            if (pos < 0.0) pos += loopSamples;
            double beat = pos / loopSamples * loopBeats;
            return beat >= loopBeats ? 0.0 : beat;   // guard the floating edge: the pass never reaches its end
        }

        /// <summary>The beat within its bar, 0-based.</summary>
        public static int BeatInBar(double beat, int beatsPerBar)
        {
            if (beatsPerBar <= 0) return 0;
            long whole = (long)Math.Floor(beat);
            long m = whole % beatsPerBar;
            return (int)(m < 0 ? m + beatsPerBar : m);
        }

        /// <summary>The bar the beat falls in, 0-based.</summary>
        public static int Bar(double beat, int beatsPerBar)
            => beatsPerBar <= 0 ? 0 : (int)Math.Floor(beat / beatsPerBar);

        /// <summary>0..1 through a cycle of <paramref name="cycleBeats"/> beats; 0 for a cycle of zero or
        /// fewer beats.</summary>
        public static double Phase(double beats, double cycleBeats)
        {
            if (cycleBeats <= 0.0) return 0.0;
            double p = beats / cycleBeats;
            p -= Math.Floor(p);
            return p >= 1.0 ? 0.0 : p;
        }

        /// <summary>True when a looping source's sample position has wrapped since the last reading: it
        /// went back by more than half the loop. A small step back (a seek, a resync) is not a wrap.</summary>
        public static bool Wrapped(long previousSample, long sample, long loopSamples)
            => loopSamples > 0 && previousSample - sample > loopSamples / 2;
    }
}

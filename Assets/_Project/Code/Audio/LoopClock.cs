using HiddenHarbours.Core;

namespace HiddenHarbours.Audio
{
    /// <summary>
    /// The <see cref="IMusicClock"/> of one looping source, kept by <see cref="VenueMusicPlayer"/> and pure so
    /// its arithmetic is tested headless (no AudioSource in it).
    ///
    /// <para><b>Live:</b> each frame it is handed the source's sample position (<c>AudioSource.timeSamples</c>,
    /// the sample the mixer is playing) and counts a pass every time that position wraps back to the top.
    /// The beat is that position over the clip's own length, so it is what is heard. The mixer reports its
    /// position once per DSP buffer, so a reading can trail the speaker by up to one buffer (about 20 ms at
    /// 48 kHz and 1024 samples): a few hundredths of a beat at 66 bpm.</para>
    ///
    /// <para><b>Under a fixed-rate capture</b> (<c>Time.captureFramerate</c>) the audio mixer keeps real time
    /// while each captured frame takes as long as it takes, so the source's position races ahead of the
    /// captured picture. There the clock is advanced by the captured frame step instead, from wherever it
    /// stood when the capture began, so the animations follow the frames and the loop's WAV can be laid
    /// under the video afterwards from that starting beat. When the capture ends it reads the source again.</para>
    ///
    /// <para>Presentation only (rule 5): nothing in the simulation reads it.</para>
    /// </summary>
    public sealed class LoopClock : IMusicClock
    {
        private readonly string _musicId;
        private readonly string _venueId;
        private readonly float _bpm;
        private readonly int _beatsPerBar;
        private readonly int _loopBeats;

        private long _loopSamples;
        private int _sampleRate;
        private long _lastSample;      // last live reading, for wrap detection
        private double _position;      // samples into the current pass (fractional under a capture)
        private long _passes;
        private bool _playing;
        private bool _captured;

        public LoopClock(string musicId, string venueId, float bpm, int beatsPerBar, int loopBeats)
        {
            _musicId = musicId ?? "";
            _venueId = venueId ?? "";
            _bpm = bpm;
            _beatsPerBar = beatsPerBar;
            _loopBeats = loopBeats;
        }

        /// <summary>The clock of <paramref name="def"/>'s loop.</summary>
        public static LoopClock For(VenueMusicDef def) => def == null
            ? new LoopClock("", "", 0f, 1, 1)
            : new LoopClock(def.Id, def.VenueId, def.Bpm, def.BeatsPerBar, def.LoopBeats);

        // ---- IMusicClock ---------------------------------------------------------------------------

        public string MusicId => _musicId;
        public string VenueId => _venueId;
        public bool Playing => _playing;
        public float Bpm => _bpm;
        public int BeatsPerBar => _beatsPerBar;
        public int LoopBeats => _loopBeats;
        public double Beat => MusicClockMath.BeatInLoop(_position, _loopSamples, _loopBeats);
        public double BeatsSinceStart => _passes * (double)_loopBeats + Beat;
        public int BeatInBar => MusicClockMath.BeatInBar(Beat, _beatsPerBar);
        public int Bar => MusicClockMath.Bar(Beat, _beatsPerBar);
        public long Passes => _passes;
        public bool Captured => _captured;
        public double PhaseOver(double cycleBeats) => MusicClockMath.Phase(BeatsSinceStart, cycleBeats);

        /// <summary>Samples into the current pass (for tests and diagnostics).</summary>
        public double SamplePosition => _position;

        // ---- driven by the player ------------------------------------------------------------------

        /// <summary>The loop was started from its top: pass 0, beat 0. <paramref name="loopSamples"/> and
        /// <paramref name="sampleRate"/> are the clip's own.</summary>
        public void Restart(long loopSamples, int sampleRate)
        {
            _loopSamples = loopSamples > 0 ? loopSamples : 0;
            _sampleRate = sampleRate > 0 ? sampleRate : 0;
            _lastSample = 0;
            _position = 0.0;
            _passes = 0;
            _playing = true;
            _captured = false;
        }

        /// <summary>The loop stopped; the beat holds where it was.</summary>
        public void Stop() => _playing = false;

        /// <summary>A live frame: the source's sample position now.</summary>
        public void Read(long sample)
        {
            if (!_playing || _loopSamples <= 0) return;
            sample %= _loopSamples;
            if (sample < 0) sample = 0;
            if (_captured)
            {
                // Back from a capture: take the source's word again. Its passes since the capture began
                // are not known, so the count carries on from the captured one.
                _captured = false;
                _lastSample = sample;
                _position = sample;
                return;
            }
            if (MusicClockMath.Wrapped(_lastSample, sample, _loopSamples)) _passes++;
            _lastSample = sample;
            _position = sample;
        }

        /// <summary>A captured frame: advance by the capture's frame step, not the source.</summary>
        public void Advance(float captureSeconds)
        {
            if (!_playing || _loopSamples <= 0 || _sampleRate <= 0) return;
            _captured = true;
            _position += captureSeconds * (double)_sampleRate;
            while (_position >= _loopSamples)
            {
                _position -= _loopSamples;
                _passes++;
            }
        }
    }
}

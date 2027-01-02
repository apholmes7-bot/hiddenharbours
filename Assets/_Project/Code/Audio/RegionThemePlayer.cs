using UnityEngine;

namespace HiddenHarbours.Audio
{
    /// <summary>How a voice's last scheduled start went.</summary>
    public enum VoiceStart
    {
        /// <summary>Its time has not come, or it cannot be told yet.</summary>
        Waiting,
        /// <summary>It sounds where the audio clock says it should.</summary>
        OnTime,
        /// <summary>It was missed: it began after its time (or has not begun), so it runs behind the clock.</summary>
        Late,
    }

    /// <summary>One looping voice the theme plays through: an <see cref="AudioSource"/> in the game, a fake in
    /// the EditMode tests (there is no sound device on CI).</summary>
    public interface IThemeVoice
    {
        AudioClip Clip { get; set; }
        /// <summary>The frame the voice starts from (set before scheduling).</summary>
        int TimeSamples { get; set; }
        float Volume { get; set; }
        /// <summary>Start at audio-clock time <paramref name="dspTime"/>, sample-accurately.</summary>
        void PlayScheduled(double dspTime);
        /// <summary>End at audio-clock time <paramref name="dspTime"/>, sample-accurately.</summary>
        void SetScheduledEndTime(double dspTime);
        void Stop();
        /// <summary>How the last scheduled start went, asked at audio-clock time <paramref name="dspNow"/>. A start
        /// reaches the sound device only when its frame ends, so a frame longer than the lead misses it.</summary>
        VoiceStart StartedOnTime(double dspNow);
    }

    /// <summary>An <see cref="AudioSource"/> as a theme voice: looping, 2D, not playing on awake.</summary>
    public sealed class AudioSourceThemeVoice : IThemeVoice
    {
        // The audio clock and a source's position both move a device buffer at a time, so they can read up to one
        // buffer apart when they agree. A numeric tolerance, not a tunable.
        private const double BuffersApart = 1.5;

        private readonly AudioSource _source;
        private int _startSample;
        private double _startDsp;

        public AudioSourceThemeVoice(AudioSource source)
        {
            _source = source;
            if (_source == null) return;
            _source.loop = true;   // the whole clip, gaplessly: the mixes are seamless loops
            _source.playOnAwake = false;
            _source.volume = 0f;
        }

        public AudioClip Clip { get => _source.clip; set => _source.clip = value; }
        public int TimeSamples { get => _source.timeSamples; set => _source.timeSamples = _startSample = value; }
        public float Volume { get => _source.volume; set => _source.volume = value; }
        public void PlayScheduled(double dspTime)
        {
            _startDsp = dspTime;
            _source.PlayScheduled(dspTime);
        }

        public VoiceStart StartedOnTime(double dspNow)
        {
            AudioClip clip = _source.clip;
            double due = dspNow - _startDsp;
            if (clip == null || clip.samples <= 0 || due <= 0d) return VoiceStart.Waiting;
            AudioSettings.GetDSPBufferSize(out int buffer, out _);
            double slack = BuffersApart * buffer / AudioSettings.outputSampleRate;
            if (!_source.isPlaying) return due > slack ? VoiceStart.Late : VoiceStart.Waiting;

            // Behind (+) or ahead (-) of where it should be, the short way round the loop.
            int at = _source.timeSamples;
            double loop = clip.samples / (double)clip.frequency;
            double behind = due - (at - _startSample) / (double)clip.frequency;
            behind -= loop * System.Math.Round(behind / loop);
            if (behind > slack) return VoiceStart.Late;
            return at != _startSample && behind >= -slack ? VoiceStart.OnTime : VoiceStart.Waiting;
        }

        public void SetScheduledEndTime(double dspTime) => _source.SetScheduledEndTime(dspTime);
        public void Stop() => _source.Stop();
    }

    /// <summary>What the director hands the village theme each frame.</summary>
    public struct RegionThemeFrame
    {
        /// <summary>The player is in the theme's region and not under way on the water.</summary>
        public bool Wanted;
        /// <summary>The player is under a roof.</summary>
        public bool Indoors;
        /// <summary>0..1, how far a venue's own music has taken over (1 = the theme is not heard).</summary>
        public float VenueYield;
        /// <summary>The game clock's hour, 0..24, and the sky's sunrise and sunset hours.</summary>
        public float Hour, SunriseHour, SunsetHour;
        /// <summary>The audio clock now (<c>AudioSettings.dspTime</c>).</summary>
        public double DspNow;
        /// <summary>The frame's wall step, seconds.</summary>
        public float DeltaSeconds;
        /// <summary>The music bus (fader times master, after the cue duck).</summary>
        public float MusicBus;
        /// <summary>The hand-over from or to another tune (all default: none). See <see cref="ThemeHandOver"/>.</summary>
        public ThemeHandOver HandOver;
    }

    /// <summary>What the director hands any other theme (the title, a place tune) each frame: the state is
    /// decided by the caller.</summary>
    public struct ThemeFrame
    {
        /// <summary>The theme should be playing.</summary>
        public bool Wanted;
        /// <summary>Which mix (0-based, <see cref="IThemeMusic.ClipFor"/>).</summary>
        public int State;
        /// <summary>The audio clock now (<c>AudioSettings.dspTime</c>).</summary>
        public double DspNow;
        /// <summary>The frame's wall step, seconds.</summary>
        public float DeltaSeconds;
        /// <summary>The music bus (fader times master, after the cue duck).</summary>
        public float MusicBus;
        /// <summary>The def's level, a fraction of the music bus.</summary>
        public float Volume;
        /// <summary>The hand-over from or to another tune (all default: none).</summary>
        public ThemeHandOver HandOver;
    }

    /// <summary>
    /// <b>How one tune hands over to another</b> (one tune at a time). All default is no hand-over: a theme
    /// starts at its running position a lead ahead and fades in, and stops by fading out over its own time.
    /// </summary>
    public struct ThemeHandOver
    {
        /// <summary>Taking over: start on the next bar line of the theme's own cue list (at least the lead
        /// ahead) rather than a lead ahead.</summary>
        public bool EnterAtBar;
        /// <summary>Taking over: heard at full level from that first sample (no fade in).</summary>
        public bool EnterAtFull;
        /// <summary>Giving way: hold the level until this audio-clock time (the incoming tune's bar line),
        /// then release.</summary>
        public double HoldUntilDsp;
        /// <summary>Giving way: release over this many seconds (0 = the theme's own fade-out).</summary>
        public float ReleaseSeconds;
    }

    /// <summary>
    /// <b>Plays one theme</b> (<see cref="IThemeMusic"/>: the village theme, the title, a place tune) through
    /// two voices, driven once a frame by <see cref="AudioDirector"/>. The decisions are
    /// <see cref="RegionThemeLogic"/>'s.
    ///
    /// <list type="bullet">
    ///   <item>Starting: the voice is scheduled a moment ahead (the def's lead) at the playhead's frame for that
    ///   moment, so it enters at the running position, and fades in. Never a start from the top. Taking over
    ///   from another tune (<see cref="ThemeHandOver.EnterAtBar"/>) it starts on its own next bar line instead.</item>
    ///   <item>A change of state: the other voice is loaded with the new mix, seeked to the next bar line's
    ///   frame and scheduled to start exactly when the playhead reaches that bar line. Both voices then play
    ///   the same position; an equal-power crossfade of the def's length moves from one to the other (or, with
    ///   no crossfade, the old voice is scheduled to end on the same sample). Then the old voice stops.</item>
    ///   <item>Stopping: once faded out (or wholly given way to a venue) both voices stop. The playhead runs on
    ///   with the audio clock, so a restart lands where the music would have been. Giving way to another tune
    ///   (<see cref="ThemeHandOver.HoldUntilDsp"/>) it holds to the incoming tune's bar line, then releases.</item>
    ///   <item>A start or change whose moment was missed (a frame longer than the lead, or a clip slow to load) would
    ///   run behind the clock and skip at the next change. It is scheduled again at once, further ahead by the
    ///   length of that frame: a start fades in from there, a hand-over waits for the next bar line (the tune
    ///   giving way holds on, <see cref="EntryDsp"/> having moved), and a change leaves the old mix playing.</item>
    /// </list>
    /// At most two streams decode at once, and both only for the lead and crossfade around a bar line.
    /// </summary>
    public sealed class RegionThemePlayer
    {
        private readonly IThemeMusic _music;
        private readonly RegionThemeDef _def;
        private readonly IThemeVoice[] _voices;

        private int _active;
        private bool _playing;
        private int _state;
        private bool _switching;
        private ThemeHandOver _entered;      // how the last start came in, to do it again the same way
        private bool _checkStart, _checkSwitch;   // scheduled, and not yet known to have sounded on time
        private int _pending;
        private double _switchDsp;
        private double _entryDsp;
        private float _fade01;
        private float _indoors01;
        private float _audible01;

        public RegionThemePlayer(RegionThemeDef def, IThemeVoice a, IThemeVoice b) : this((IThemeMusic)def, a, b) { }

        public RegionThemePlayer(IThemeMusic music, IThemeVoice a, IThemeVoice b)
        {
            _music = music;
            _def = music as RegionThemeDef;
            _voices = new[] { a, b };
        }

        /// <summary>The village theme's def (null for any other theme).</summary>
        public RegionThemeDef Def => _def;
        /// <summary>The theme this plays.</summary>
        public IThemeMusic Music => _music;
        /// <summary>True from the frame the voices are started until they are stopped.</summary>
        public bool Playing => _playing;
        /// <summary>The mix being heard (the outgoing one during a change).</summary>
        public ThemeState State => (ThemeState)_state;
        /// <summary>The mix being heard, as a 0-based state.</summary>
        public int StateIndex => _state;
        /// <summary>True between scheduling a change and finishing its crossfade.</summary>
        public bool Switching => _switching;
        /// <summary>The mix a change is moving to.</summary>
        public ThemeState PendingState => (ThemeState)_pending;
        /// <summary>The mix a change is moving to, as a 0-based state.</summary>
        public int PendingIndex => _pending;
        /// <summary>The audio-clock time the scheduled change lands (a bar line).</summary>
        public double SwitchDsp => _switchDsp;
        /// <summary>The audio-clock time the last start was scheduled to sound from.</summary>
        public double EntryDsp => _entryDsp;
        /// <summary>The voice that carries the current mix (0 or 1).</summary>
        public int ActiveVoice => _active;
        /// <summary>The start/stop fade, 0..1.</summary>
        public float Fade => _fade01;
        /// <summary>How much of the theme is heard now, 0..1 (before the bus and the def's level).</summary>
        public float Audible => _audible01;

        /// <summary>One frame of the village theme: the state follows the hour, the level the roof.</summary>
        public void Tick(in RegionThemeFrame frame)
        {
            if (_def == null) return;
            int wantedState = (int)RegionThemeLogic.StateAt(frame.Hour, frame.SunriseHour, frame.SunsetHour, _def);
            _indoors01 = VenueMusicLogic.StepInside(_indoors01, frame.Indoors, frame.DeltaSeconds, _def.IndoorsBlendSeconds);
            float placement = RegionThemeLogic.Placement(_indoors01, _def.IndoorsGain);
            Step(frame.Wanted, wantedState, placement, frame.VenueYield, frame.DspNow, frame.DeltaSeconds,
                 frame.MusicBus, _def.Volume, frame.HandOver);
        }

        /// <summary>One frame of any other theme: the caller picks the state and the level.</summary>
        public void Tick(in ThemeFrame frame)
        {
            if (_music == null) return;
            Step(frame.Wanted, frame.State, 1f, 0f, frame.DspNow, frame.DeltaSeconds, frame.MusicBus, frame.Volume,
                 frame.HandOver);
        }

        private void Step(bool wanted, int state, float placement, float venueYield, double dspNow, float dt,
                          float musicBus, float volume, in ThemeHandOver handOver)
        {
            if (_music == null || _voices[0] == null || _voices[1] == null) return;

            if (_playing && MendLateStart(wanted, dspNow, dt)) dt = 0f;   // the fade begins with the new start

            if (RegionThemeLogic.ShouldStart(wanted, _playing, venueYield) && _music.ClipFor(state) != null)
                Start(state, dspNow, handOver, _music.ScheduleLeadSeconds);

            if (_playing && !_switching && state != _state && _music.ClipFor(state) != null)
                ScheduleSwitch(state, dspNow, _music.ScheduleLeadSeconds);

            // Giving way to another tune: held at its level until that tune's bar line, then released.
            bool held = RegionThemeLogic.Held(wanted, dspNow, handOver.HoldUntilDsp);
            float fadeOut = handOver.ReleaseSeconds > 0f ? handOver.ReleaseSeconds : _music.FadeOutSeconds;
            _fade01 = VenueMusicLogic.StepFade(_fade01, wanted || held, dt, _music.FadeInSeconds, fadeOut);
            _audible01 = _playing ? RegionThemeLogic.Audible(_fade01, placement, venueYield) : 0f;

            ApplyVolumes(dspNow, musicBus, volume);

            if (RegionThemeLogic.ShouldStop(wanted || held, _playing, _fade01, venueYield))
                StopAll();
        }

        /// <summary>Schedules a missed start or change again, the lead and the last frame's length ahead. True when
        /// the theme itself was started again.</summary>
        private bool MendLateStart(bool wanted, double dspNow, float dt)
        {
            float lead = _music.ScheduleLeadSeconds + Mathf.Max(0f, dt);
            if (_checkStart)
            {
                VoiceStart start = _voices[_active].StartedOnTime(dspNow);
                if (start == VoiceStart.Late)
                {
                    float fade = _fade01;
                    if (_switching) _voices[1 - _active].Stop();
                    Start(_state, dspNow, _entered, lead);
                    if (!wanted) _fade01 = Mathf.Min(_fade01, fade);   // on its way out: no louder than it was
                    return true;
                }
                _checkStart = start == VoiceStart.Waiting;
            }
            if (_switching && _checkSwitch)
            {
                VoiceStart change = _voices[1 - _active].StartedOnTime(dspNow);
                if (change == VoiceStart.Late)
                {
                    if (_music.CrossfadeSeconds > 0f) { ScheduleSwitch(_pending, dspNow, lead); return false; }
                    // A cut has already ended the old mix: the new one comes in as soon as it can.
                    _voices[_active].Stop();
                    _voices[_active].Volume = 0f;
                    _active = 1 - _active;
                    Start(_pending, dspNow, new ThemeHandOver { EnterAtFull = true }, lead);
                    return true;
                }
                _checkSwitch = change == VoiceStart.Waiting;
            }
            return false;
        }

        private void Start(int state, double dspNow, in ThemeHandOver handOver, float leadSeconds)
        {
            long leadFrames = RegionThemeLogic.AbsoluteFrame(leadSeconds, _music.SampleRate);
            long startAbs = handOver.EnterAtBar
                ? RegionThemeLogic.NextBarAbsolute(RegionThemeLogic.AbsoluteFrame(dspNow, _music.SampleRate),
                                                   _music.BarStartFrames, _music.LoopFrames, leadFrames, out _)
                : RegionThemeLogic.AbsoluteFrame(dspNow + leadSeconds, _music.SampleRate);
            var voice = _voices[_active];
            voice.Stop();
            voice.Clip = _music.ClipFor(state);
            voice.TimeSamples = (int)RegionThemeLogic.LoopFrame(startAbs, _music.LoopFrames);
            voice.Volume = 0f;
            _entryDsp = RegionThemeLogic.DspAtFrame(startAbs, _music.SampleRate);
            voice.PlayScheduled(_entryDsp);
            _entered = handOver;
            _checkStart = true;
            _state = state;
            _playing = true;
            _switching = false;
            _fade01 = handOver.EnterAtFull ? 1f : 0f;   // an ordinary start fades in; a hand-over enters at full
        }

        private void ScheduleSwitch(int next, double dspNow, float leadSeconds)
        {
            long nowAbs = RegionThemeLogic.AbsoluteFrame(dspNow, _music.SampleRate);
            long leadFrames = RegionThemeLogic.AbsoluteFrame(leadSeconds, _music.SampleRate);
            long barAbs = RegionThemeLogic.NextBarAbsolute(nowAbs, _music.BarStartFrames, _music.LoopFrames, leadFrames, out _);
            double at = RegionThemeLogic.DspAtFrame(barAbs, _music.SampleRate);

            var incoming = _voices[1 - _active];
            incoming.Stop();
            incoming.Clip = _music.ClipFor(next);
            incoming.TimeSamples = (int)RegionThemeLogic.LoopFrame(barAbs, _music.LoopFrames);
            incoming.Volume = 0f;
            incoming.PlayScheduled(at);
            // A cut: the old voice ends on the very sample the new one starts.
            if (_music.CrossfadeSeconds <= 0f) _voices[_active].SetScheduledEndTime(at);

            _pending = next;
            _switchDsp = at;
            _checkSwitch = true;
            _switching = true;
        }

        private void ApplyVolumes(double dspNow, float musicBus, float volume)
        {
            float level = RegionThemeLogic.VoiceVolume(musicBus, volume, _audible01, 1f);
            if (!_switching)
            {
                _voices[_active].Volume = level;
                _voices[1 - _active].Volume = 0f;
                return;
            }
            float x = RegionThemeLogic.SwitchProgress(dspNow, _switchDsp, _music.CrossfadeSeconds);
            bool cut = _music.CrossfadeSeconds <= 0f;
            // Before its bar line the incoming voice is scheduled but silent; a cut sets its level ahead so it
            // is heard from its first sample.
            _voices[1 - _active].Volume = cut ? level : level * RegionThemeLogic.EqualPowerIn(x);
            _voices[_active].Volume = cut ? level : level * RegionThemeLogic.EqualPowerOut(x);
            if (x >= 1f && !_checkSwitch)   // the old mix is kept until the new one is known to sound on time
            {
                _voices[_active].Stop();
                _voices[_active].Volume = 0f;
                _active = 1 - _active;
                _state = _pending;
                _switching = false;
                _checkStart = false;
            }
        }

        private void StopAll()
        {
            _voices[0].Stop();
            _voices[1].Stop();
            _voices[0].Volume = 0f;
            _voices[1].Volume = 0f;
            _playing = false;
            _switching = false;
            _fade01 = 0f;
            _audible01 = 0f;
        }
    }
}

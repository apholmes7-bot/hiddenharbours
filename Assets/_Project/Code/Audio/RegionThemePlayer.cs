using UnityEngine;

namespace HiddenHarbours.Audio
{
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
    }

    /// <summary>An <see cref="AudioSource"/> as a theme voice: looping, 2D, not playing on awake.</summary>
    public sealed class AudioSourceThemeVoice : IThemeVoice
    {
        private readonly AudioSource _source;

        public AudioSourceThemeVoice(AudioSource source)
        {
            _source = source;
            if (_source == null) return;
            _source.loop = true;   // the whole clip, gaplessly: the mixes are seamless loops
            _source.playOnAwake = false;
            _source.volume = 0f;
        }

        public AudioClip Clip { get => _source.clip; set => _source.clip = value; }
        public int TimeSamples { get => _source.timeSamples; set => _source.timeSamples = value; }
        public float Volume { get => _source.volume; set => _source.volume = value; }
        public void PlayScheduled(double dspTime) => _source.PlayScheduled(dspTime);
        public void SetScheduledEndTime(double dspTime) => _source.SetScheduledEndTime(dspTime);
        public void Stop() => _source.Stop();
    }

    /// <summary>What the director hands the theme each frame.</summary>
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
    }

    /// <summary>
    /// <b>Plays one region theme</b> (<see cref="RegionThemeDef"/>) through two voices, driven once a frame by
    /// <see cref="AudioDirector"/>. The decisions are <see cref="RegionThemeLogic"/>'s.
    ///
    /// <list type="bullet">
    ///   <item>Starting: the voice is scheduled a moment ahead (the def's lead) at the playhead's frame for that
    ///   moment, so it enters at the running position, and fades in. Never a start from the top.</item>
    ///   <item>A change of hour: the other voice is loaded with the new mix, seeked to the next bar line's
    ///   frame and scheduled to start exactly when the playhead reaches that bar line. Both voices then play
    ///   the same position; an equal-power crossfade of the def's length moves from one to the other (or, with
    ///   no crossfade, the old voice is scheduled to end on the same sample). Then the old voice stops.</item>
    ///   <item>Stopping: once faded out (or wholly given way to a venue) both voices stop. The playhead runs on
    ///   with the audio clock, so a restart lands where the music would have been.</item>
    /// </list>
    /// At most two streams decode at once, and both only for the lead and crossfade around a bar line.
    /// </summary>
    public sealed class RegionThemePlayer
    {
        private readonly RegionThemeDef _def;
        private readonly IThemeVoice[] _voices;

        private int _active;
        private bool _playing;
        private ThemeState _state;
        private bool _switching;
        private ThemeState _pending;
        private double _switchDsp;
        private float _fade01;
        private float _indoors01;
        private float _audible01;

        public RegionThemePlayer(RegionThemeDef def, IThemeVoice a, IThemeVoice b)
        {
            _def = def;
            _voices = new[] { a, b };
        }

        public RegionThemeDef Def => _def;
        /// <summary>True from the frame the voices are started until they are stopped.</summary>
        public bool Playing => _playing;
        /// <summary>The mix being heard (the outgoing one during a change).</summary>
        public ThemeState State => _state;
        /// <summary>True between scheduling a change and finishing its crossfade.</summary>
        public bool Switching => _switching;
        /// <summary>The mix a change is moving to.</summary>
        public ThemeState PendingState => _pending;
        /// <summary>The audio-clock time the scheduled change lands (a bar line).</summary>
        public double SwitchDsp => _switchDsp;
        /// <summary>The voice that carries the current mix (0 or 1).</summary>
        public int ActiveVoice => _active;
        /// <summary>The start/stop fade, 0..1.</summary>
        public float Fade => _fade01;
        /// <summary>How much of the theme is heard now, 0..1 (before the bus and the def's level).</summary>
        public float Audible => _audible01;

        /// <summary>One frame.</summary>
        public void Tick(in RegionThemeFrame frame)
        {
            if (_def == null || _voices[0] == null || _voices[1] == null) return;
            ThemeState wantedState = RegionThemeLogic.StateAt(frame.Hour, frame.SunriseHour, frame.SunsetHour, _def);

            if (RegionThemeLogic.ShouldStart(frame.Wanted, _playing, frame.VenueYield) && _def.ClipFor(wantedState) != null)
                Start(wantedState, frame.DspNow);

            if (_playing && !_switching && wantedState != _state && _def.ClipFor(wantedState) != null)
                ScheduleSwitch(wantedState, frame.DspNow);

            _fade01 = VenueMusicLogic.StepFade(_fade01, frame.Wanted, frame.DeltaSeconds, _def.FadeInSeconds, _def.FadeOutSeconds);
            _indoors01 = VenueMusicLogic.StepInside(_indoors01, frame.Indoors, frame.DeltaSeconds, _def.IndoorsBlendSeconds);
            float placement = RegionThemeLogic.Placement(_indoors01, _def.IndoorsGain);
            _audible01 = _playing ? RegionThemeLogic.Audible(_fade01, placement, frame.VenueYield) : 0f;

            ApplyVolumes(frame);

            if (RegionThemeLogic.ShouldStop(frame.Wanted, _playing, _fade01, frame.VenueYield))
                StopAll();
        }

        private void Start(ThemeState state, double dspNow)
        {
            long startAbs = RegionThemeLogic.AbsoluteFrame(dspNow + _def.ScheduleLeadSeconds, _def.SampleRate);
            var voice = _voices[_active];
            voice.Stop();
            voice.Clip = _def.ClipFor(state);
            voice.TimeSamples = (int)RegionThemeLogic.LoopFrame(startAbs, _def.LoopFrames);
            voice.Volume = 0f;
            voice.PlayScheduled(RegionThemeLogic.DspAtFrame(startAbs, _def.SampleRate));
            _state = state;
            _playing = true;
            _switching = false;
            _fade01 = 0f;   // every start fades in
        }

        private void ScheduleSwitch(ThemeState next, double dspNow)
        {
            long nowAbs = RegionThemeLogic.AbsoluteFrame(dspNow, _def.SampleRate);
            long leadFrames = RegionThemeLogic.AbsoluteFrame(_def.ScheduleLeadSeconds, _def.SampleRate);
            long barAbs = RegionThemeLogic.NextBarAbsolute(nowAbs, _def.BarStartFrames, _def.LoopFrames, leadFrames, out _);
            double at = RegionThemeLogic.DspAtFrame(barAbs, _def.SampleRate);

            var incoming = _voices[1 - _active];
            incoming.Stop();
            incoming.Clip = _def.ClipFor(next);
            incoming.TimeSamples = (int)RegionThemeLogic.LoopFrame(barAbs, _def.LoopFrames);
            incoming.Volume = 0f;
            incoming.PlayScheduled(at);
            // A cut: the old voice ends on the very sample the new one starts.
            if (_def.CrossfadeSeconds <= 0f) _voices[_active].SetScheduledEndTime(at);

            _pending = next;
            _switchDsp = at;
            _switching = true;
        }

        private void ApplyVolumes(in RegionThemeFrame frame)
        {
            float level = RegionThemeLogic.VoiceVolume(frame.MusicBus, _def.Volume, _audible01, 1f);
            if (!_switching)
            {
                _voices[_active].Volume = level;
                _voices[1 - _active].Volume = 0f;
                return;
            }
            float x = RegionThemeLogic.SwitchProgress(frame.DspNow, _switchDsp, _def.CrossfadeSeconds);
            bool cut = _def.CrossfadeSeconds <= 0f;
            // Before its bar line the incoming voice is scheduled but silent; a cut sets its level ahead so it
            // is heard from its first sample.
            _voices[1 - _active].Volume = cut ? level : level * RegionThemeLogic.EqualPowerIn(x);
            _voices[_active].Volume = cut ? level : level * RegionThemeLogic.EqualPowerOut(x);
            if (x >= 1f)
            {
                _voices[_active].Stop();
                _voices[_active].Volume = 0f;
                _active = 1 - _active;
                _state = _pending;
                _switching = false;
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

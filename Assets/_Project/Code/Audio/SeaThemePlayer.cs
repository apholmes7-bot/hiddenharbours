using UnityEngine;

namespace HiddenHarbours.Audio
{
    /// <summary>What the director hands the sea theme each frame.</summary>
    public struct SeaThemeFrame
    {
        /// <summary>The sea theme should lead (on the water).</summary>
        public bool Wanted;
        /// <summary>The sea state, 0..1 (the environment sample's, as the sea beds read it).</summary>
        public float SeaState01;
        /// <summary>The audio clock now (<c>AudioSettings.dspTime</c>).</summary>
        public double DspNow;
        /// <summary>The frame's wall step, seconds.</summary>
        public float DeltaSeconds;
        /// <summary>The music bus (fader times master, after the cue duck).</summary>
        public float MusicBus;
        /// <summary>The hand-over from or to another tune (all default: none).</summary>
        public ThemeHandOver HandOver;
    }

    /// <summary>
    /// <b>Plays the sea theme</b> (<see cref="ScoreThemeDef"/>, <see cref="ScoreRole.Sea"/>): calm, breeze and
    /// rough are three mixes of one piece on one clock, each on its own voice, all at the same position of the
    /// one playhead. The sea state picks a band (with hysteresis, <see cref="ScoreThemeLogic.SeaBand(float,int,ScoreThemeDef)"/>)
    /// and the gains cross to it over the def's blend time, always summing to 1, so the material the mixes share
    /// stays at one level. A mix whose gain has fallen to nothing is stopped, and started again (at the running
    /// position, a lead ahead) when the sea calls for it, so in a steady sea only one stream decodes.
    /// A start whose moment was missed (a frame longer than the lead) is scheduled again at once, as in
    /// <see cref="RegionThemePlayer"/>; a mix coming in waits, unheard, and the old one plays on.
    /// </summary>
    public sealed class SeaThemePlayer
    {
        private readonly ScoreThemeDef _def;
        private readonly IThemeVoice[] _voices;
        private readonly float[] _gains;
        private readonly bool[] _on;
        private readonly double[] _onDsp;
        private readonly bool[] _check;      // started, and not yet known to have sounded on time

        private int _band = -1;
        private bool _playing;
        private float _fade01;
        private float _audible01;
        private double _entryDsp;
        private ThemeHandOver _entered;      // how the last start came in, to do it again the same way

        public SeaThemePlayer(ScoreThemeDef def, IThemeVoice[] voices)
        {
            _def = def;
            _voices = voices ?? new IThemeVoice[0];
            _gains = new float[_voices.Length];
            _on = new bool[_voices.Length];
            _onDsp = new double[_voices.Length];
            _check = new bool[_voices.Length];
        }

        public ScoreThemeDef Def => _def;
        /// <summary>The sea state's band now (calm 0, breeze 1, rough 2; -1 before the first frame).</summary>
        public int Band => _band;
        /// <summary>True from the frame the theme is started until it is stopped.</summary>
        public bool Playing => _playing;
        /// <summary>The start/stop fade, 0..1.</summary>
        public float Fade => _fade01;
        /// <summary>How much of the theme is heard now, 0..1 (before the bus and the def's level).</summary>
        public float Audible => _audible01;
        /// <summary>The audio-clock time the last start was scheduled to sound from.</summary>
        public double EntryDsp => _entryDsp;
        /// <summary>Mix <paramref name="i"/>'s share, 0..1 (they sum to 1 while playing).</summary>
        public float Gain(int i) => i >= 0 && i < _gains.Length ? _gains[i] : 0f;
        /// <summary>True while mix <paramref name="i"/>'s voice is started.</summary>
        public bool VoiceOn(int i) => i >= 0 && i < _on.Length && _on[i];

        /// <summary>One frame.</summary>
        public void Tick(in SeaThemeFrame frame)
        {
            if (_def == null || _voices.Length == 0) return;
            _band = ScoreThemeLogic.SeaBand(frame.SeaState01, _band, _def);
            int target = Mathf.Clamp(_band, 0, _voices.Length - 1);
            float dt = frame.DeltaSeconds;
            if (_playing && MendLateStarts(frame.Wanted, frame.DspNow, dt)) dt = 0f;   // the fade begins with the new start

            if (RegionThemeLogic.ShouldStart(frame.Wanted, _playing, 0f) && _def.ClipFor(target) != null)
                Start(target, frame.DspNow, frame.HandOver, _def.ScheduleLeadSeconds);

            if (_playing)
            {
                if (!_on[target] && _def.ClipFor(target) != null)
                    StartVoice(target, RegionThemeLogic.AbsoluteFrame(frame.DspNow + _def.ScheduleLeadSeconds, _def.SampleRate));
                // The gains move only once the incoming mix is sounding, so they always sum to 1 in the air.
                if (_on[target] && frame.DspNow >= _onDsp[target])
                    ScoreThemeLogic.StepGains(_gains, target, dt, _def.BlendSeconds);
                for (int i = 0; i < _voices.Length; i++)
                    if (i != target && _on[i] && _gains[i] <= 0f) StopVoice(i);
            }

            bool held = RegionThemeLogic.Held(frame.Wanted, frame.DspNow, frame.HandOver.HoldUntilDsp);
            float fadeOut = frame.HandOver.ReleaseSeconds > 0f ? frame.HandOver.ReleaseSeconds : _def.FadeOutSeconds;
            _fade01 = VenueMusicLogic.StepFade(_fade01, frame.Wanted || held, dt, _def.FadeInSeconds, fadeOut);
            _audible01 = _playing ? Mathf.Clamp01(_fade01) : 0f;

            for (int i = 0; i < _voices.Length; i++)
                _voices[i].Volume = _on[i]
                    ? RegionThemeLogic.VoiceVolume(frame.MusicBus, _def.Volume, _audible01, _gains[i])
                    : 0f;

            if (RegionThemeLogic.ShouldStop(frame.Wanted || held, _playing, _fade01, 0f))
                StopAll();
        }

        /// <summary>Schedules every missed start again, the lead and the last frame's length ahead. True when the
        /// theme itself was started again.</summary>
        private bool MendLateStarts(bool wanted, double dspNow, float dt)
        {
            float lead = _def.ScheduleLeadSeconds + Mathf.Max(0f, dt);
            bool again = false;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (!_on[i] || !_check[i]) continue;
                VoiceStart start = _voices[i].StartedOnTime(dspNow);
                _check[i] = start != VoiceStart.OnTime;
                if (start != VoiceStart.Late) continue;
                if (_onDsp[i] != _entryDsp)
                {
                    StartVoice(i, RegionThemeLogic.AbsoluteFrame(dspNow + lead, _def.SampleRate));
                    continue;
                }
                float fade = _fade01;
                for (int j = 0; j < _voices.Length; j++) if (j != i && _on[j]) StopVoice(j);
                Start(i, dspNow, _entered, lead);
                if (!wanted) _fade01 = Mathf.Min(_fade01, fade);   // on its way out: no louder than it was
                again = true;
            }
            return again;
        }

        private void Start(int target, double dspNow, in ThemeHandOver handOver, float leadSeconds)
        {
            long leadFrames = RegionThemeLogic.AbsoluteFrame(leadSeconds, _def.SampleRate);
            long startAbs = handOver.EnterAtBar
                ? RegionThemeLogic.NextBarAbsolute(RegionThemeLogic.AbsoluteFrame(dspNow, _def.SampleRate),
                                                   _def.BarStartFrames, _def.LoopFrames, leadFrames, out _)
                : RegionThemeLogic.AbsoluteFrame(dspNow + leadSeconds, _def.SampleRate);
            ScoreThemeLogic.SetGains(_gains, target);
            StartVoice(target, startAbs);
            _entryDsp = _onDsp[target];
            _entered = handOver;
            _playing = true;
            _fade01 = handOver.EnterAtFull ? 1f : 0f;
        }

        private void StartVoice(int i, long startAbs)
        {
            var voice = _voices[i];
            voice.Stop();
            voice.Clip = _def.ClipFor(i);
            voice.TimeSamples = (int)RegionThemeLogic.LoopFrame(startAbs, _def.LoopFrames);
            voice.Volume = 0f;
            _onDsp[i] = RegionThemeLogic.DspAtFrame(startAbs, _def.SampleRate);
            voice.PlayScheduled(_onDsp[i]);
            _on[i] = true;
            _check[i] = true;
        }

        private void StopVoice(int i)
        {
            _voices[i].Stop();
            _voices[i].Volume = 0f;
            _on[i] = false;
            _gains[i] = 0f;
        }

        private void StopAll()
        {
            for (int i = 0; i < _voices.Length; i++) StopVoice(i);
            _playing = false;
            _fade01 = 0f;
            _audible01 = 0f;
        }
    }
}

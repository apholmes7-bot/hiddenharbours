using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Audio
{
    /// <summary>
    /// <b>Plays one venue's music</b> (<see cref="VenueMusicDef"/>): one looping, streamed source with a
    /// low-pass filter for the walls, driven once a frame by <see cref="AudioDirector"/>. The decisions are
    /// <see cref="VenueMusicLogic"/>'s; the beat is kept by its <see cref="LoopClock"/>.
    ///
    /// <list type="bullet">
    ///   <item>While the venue wants music (<see cref="IMusicVenue.MusicWanted"/>) the loop runs from its top
    ///   and fades in; when it stops wanting it, the loop fades out and stops. Never a hard start or stop.</item>
    ///   <item>Inside the room it is at full presence with the filter open, at the def's level less its room
    ///   trim (<see cref="VenueMusicDef.InsideTrimDb"/>); outside (or upstairs) it is at the
    ///   def's outside level, falling with distance, and low-passed. The walls open and close over the def's
    ///   blend time as the player crosses the threshold.</item>
    ///   <item>Outside it is panned toward the building (<see cref="VenueMusicDef.OutsidePanWidth"/>), centred in
    ///   the room; it dips under an open conversation (<see cref="VenueMusicDef.TalkDuckDb"/>).</item>
    ///   <item>While the loop is wanted it keeps playing out of earshot, silent, so the band does not start
    ///   over every time the player walks back into range.</item>
    /// </list>
    ///
    /// <para>Fades step by <see cref="WallFrame.DeltaSeconds"/>: real time in play, the captured frame step
    /// in a fixed-rate recording, so a fade in a recording lasts as long on the video as it does in play.</para>
    /// </summary>
    public sealed class VenueMusicPlayer
    {
        /// <summary>A cutoff at or above this fraction of the output sample rate (just under its Nyquist
        /// limit) passes everything audible, so the filter is switched off rather than run. A property of the
        /// filter, not a tunable.</summary>
        private const float OpenFilterFractionOfOutputRate = 0.45f;

        private readonly VenueMusicDef _def;
        private readonly AudioSource _source;
        private readonly AudioLowPassFilter _filter;
        private readonly LoopClock _clock;

        private bool _started;
        private float _fade01;
        private float _inside01;
        private float _presence01;
        private float _talk01;

        /// <summary>The conversation dip, 0 (none) .. 1 (fully dipped).</summary>
        public float Talk => _talk01;

        public VenueMusicPlayer(VenueMusicDef def, AudioSource source, AudioLowPassFilter filter)
        {
            _def = def;
            _source = source;
            _filter = filter;
            _clock = LoopClock.For(def);
            if (_source != null)
            {
                _source.clip = def != null ? def.Loop : null;
                _source.loop = true;          // the whole clip, gaplessly: its tails are already wrapped
                _source.playOnAwake = false;
                _source.volume = 0f;
            }
            if (_filter != null && def != null) _filter.cutoffFrequency = def.OutsideCutoffHz;
        }

        public VenueMusicDef Def => _def;

        /// <summary>The loop's beat clock.</summary>
        public LoopClock Clock => _clock;

        /// <summary>How present the venue's music is where the listener stands, 0..1 (fade times placement).</summary>
        public float Presence => _presence01;

        /// <summary>The start/stop fade, 0..1.</summary>
        public float Fade => _fade01;

        /// <summary>The inside blend, 0 outside .. 1 in the room.</summary>
        public float Inside => _inside01;

        /// <summary>True from the frame the loop is started until it has faded out and stopped.</summary>
        public bool Started => _started;

        /// <summary>
        /// One frame. <paramref name="venue"/> may be null (its region is not loaded): then the music is not
        /// wanted. <paramref name="listener"/> is where the player hears from, world metres.
        /// <paramref name="deltaSeconds"/> is the frame's wall step (<see cref="WallFrame.DeltaSeconds"/>);
        /// <paramref name="captureSeconds"/> is the capture step while a fixed-rate capture runs, else 0.
        /// <paramref name="musicBus"/> is the music fader times master, after the cue duck.
        /// </summary>
        public void Tick(IMusicVenue venue, Vector2 listener, float deltaSeconds, float captureSeconds, float musicBus)
            => Tick(venue, listener, deltaSeconds, captureSeconds, musicBus, float.NaN);

        /// <summary>One frame, at clock hour <paramref name="hour"/> (NaN: no clock), which a def with hours
        /// (<see cref="VenueMusicDef.PlaysOnlyInHours"/>) plays only inside.</summary>
        public void Tick(IMusicVenue venue, Vector2 listener, float deltaSeconds, float captureSeconds, float musicBus,
                         float hour)
            => Tick(venue, listener, deltaSeconds, captureSeconds, musicBus, hour, false);

        /// <summary>One frame, with <paramref name="talking"/> true while a conversation is open on screen: the
        /// loop dips by the def's <see cref="VenueMusicDef.TalkDuckDb"/> under it.</summary>
        public void Tick(IMusicVenue venue, Vector2 listener, float deltaSeconds, float captureSeconds, float musicBus,
                         float hour, bool talking)
        {
            if (_def == null || _source == null) return;
            bool wanted = venue != null && venue.MusicWanted && _def.Loop != null && VenueMusicLogic.PlaysAt(_def, hour);
            bool inside = venue != null && venue.ListenerInside;
            float distance = venue != null ? Vector2.Distance(listener, venue.Position) : float.PositiveInfinity;

            if (VenueMusicLogic.ShouldStart(wanted, _started))
            {
                _source.timeSamples = 0;
                _source.Play();
                _started = true;
                _clock.Restart(_def.Loop.samples, _def.Loop.frequency);
            }

            _fade01 = VenueMusicLogic.StepFade(_fade01, wanted, deltaSeconds, _def.FadeInSeconds, _def.FadeOutSeconds);
            _inside01 = VenueMusicLogic.StepInside(_inside01, inside, deltaSeconds, _def.InsideBlendSeconds);
            float placement = VenueMusicLogic.Placement(_inside01, distance, _def);
            _presence01 = _started ? VenueMusicLogic.Presence(_fade01, placement) : 0f;
            _talk01 = VenueMusicLogic.StepTalk(_talk01, talking, deltaSeconds, _def.TalkDuckAttackSeconds, _def.TalkDuckReleaseSeconds);
            _source.volume = VenueMusicLogic.SourceVolume(musicBus, _presence01, _def.Volume)
                             * VenueMusicLogic.RoomTrim(_inside01, _def)
                             * VenueMusicLogic.TalkGain(_talk01, _def.TalkDuckDb);
            // Outside, the band is placed at the building; in the room it is all around (centred).
            _source.panStereo = venue != null
                ? VenueMusicLogic.Pan(listener, venue.Position, _inside01, _def.OutsidePanWidth, _def.PanNearMetres)
                : 0f;

            if (_filter != null)
            {
                _filter.cutoffFrequency = VenueMusicLogic.CutoffHz(_inside01, _def.OutsideCutoffHz, _def.InsideCutoffHz);
                // Wide open in the room: no filter to run at all (one less DSP pass on a phone).
                _filter.enabled = _inside01 < 1f || _def.InsideCutoffHz < AudioSettings.outputSampleRate * OpenFilterFractionOfOutputRate;
            }

            if (_started)
            {
                if (captureSeconds > 0f) _clock.Advance(captureSeconds);
                else _clock.Read(_source.timeSamples);
            }

            if (VenueMusicLogic.ShouldStop(wanted, _started, _fade01))
            {
                _source.Stop();
                _started = false;
                _presence01 = 0f;
                _clock.Stop();
            }
        }
    }
}

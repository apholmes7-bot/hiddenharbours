using System;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Audio
{
    /// <summary>
    /// <b>Plays a step on the frame a foot comes down.</b> Hears every <see cref="FootPlanted"/> the drawn
    /// walkers publish, reads the ground under the foot from the Core registries (a deck, the water's depth,
    /// the building the player is in, the painted zone), lets <see cref="FootstepVoicing"/> decide, and starts
    /// the step on one of a few pooled 2D voices made once by the <see cref="AudioDirector"/>: the player's own
    /// pool, and a smaller one for villagers that never takes the player's. Nothing allocates per step.
    /// </summary>
    public sealed class FootstepPlayer
    {
        public const string PlayerVoicePrefix = "Footstep ";
        public const string VillagerVoicePrefix = "FootstepVillager ";

        private readonly FootstepTuning _tuning;
        private readonly AudioSource[] _player;
        private readonly AudioSource[] _villager;
        private readonly FootstepVoicing _voicing = new FootstepVoicing();
        private int _nextPlayer;

        /// <summary>The sfx bus, ducked under a cue (set by the director's mix).</summary>
        public float BusGain { get; set; }

        /// <summary>Steps started so far (tests and captures).</summary>
        public int Started { get; private set; }

        /// <summary>The ground name the last voiced step was heard on (tests and captures).</summary>
        public string LastSurface { get; private set; }

        public FootstepTuning Tuning => _tuning;

        public static string VoiceName(bool player, int index) => (player ? PlayerVoicePrefix : VillagerVoicePrefix) + index;

        public FootstepPlayer(FootstepTuning tuning, AudioSource[] playerVoices, AudioSource[] villagerVoices)
        {
            _tuning = tuning ?? new FootstepTuning();
            _player = playerVoices ?? Array.Empty<AudioSource>();
            _villager = villagerVoices ?? Array.Empty<AudioSource>();
        }

        /// <summary>The ground under a planted foot, read off the live Core registries.</summary>
        public static FootGround GroundUnder(in FootPlanted e)
        {
            var g = new FootGround
            {
                Aboard = e.Aboard,
                Indoors = PlayerStorey.Indoors,
                OnWalkway = StandableSurfaces.TryGetDeckElevationNow(e.Position, out _),
                WaterDepth = StandableSurfaces.OnFootDepthNow(e.Position),
            };
            if (GroundZoneSources.TryGetZoneNow(e.Position, out string zone)) g.Zone = zone;
            return g;
        }

        /// <summary>One footfall, heard at <paramref name="now"/> with the listener at <paramref name="listener"/>
        /// and the view <paramref name="cam"/>. True when a step was started.</summary>
        public bool Hear(in FootPlanted e, double now, Vector2 listener, Camera cam)
        {
            bool onScreen = e.Source == FootfallSource.Player || FootstepVoicing.OnScreen(cam, e.Position, _tuning.OnScreenMargin);
            if (e.Source != FootfallSource.Player && !onScreen) return false;   // read no ground for a walker unseen
            FootGround ground = GroundUnder(in e);
            if (!_voicing.TryVoice(in e, in ground, onScreen, now, listener, _tuning, out FootstepVoice v)) return false;

            AudioClip clip = _tuning.Surfaces[v.Surface].Steps[v.Take];
            if (clip == null) return false;
            AudioSource voice = v.Player ? NextPlayerVoice() : FreeVillagerVoice();
            if (voice == null) return false;
            voice.Stop();
            voice.clip = clip;
            voice.loop = false;
            voice.pitch = v.Pitch;
            voice.panStereo = v.Pan;
            voice.volume = BusGain * v.Gain;
            if (v.Delay > 0f) voice.PlayDelayed(v.Delay);
            else voice.Play();
            Started++;
            LastSurface = _tuning.Surfaces[v.Surface].Surface;
            return true;
        }

        // The player's: round robin; a step cuts his own oldest tail, which is how a foot sounds.
        private AudioSource NextPlayerVoice()
        {
            if (_player.Length == 0) return null;
            for (int k = 0; k < _player.Length; k++)
            {
                int i = (_nextPlayer + k) % _player.Length;
                if (_player[i] != null && !_player[i].isPlaying) { _nextPlayer = (i + 1) % _player.Length; return _player[i]; }
            }
            AudioSource taken = _player[_nextPlayer];
            _nextPlayer = (_nextPlayer + 1) % _player.Length;
            return taken;
        }

        // A villager's: a free voice or none (the cap).
        private AudioSource FreeVillagerVoice()
        {
            for (int i = 0; i < _villager.Length; i++)
                if (_villager[i] != null && !_villager[i].isPlaying) return _villager[i];
            return null;
        }
    }
}

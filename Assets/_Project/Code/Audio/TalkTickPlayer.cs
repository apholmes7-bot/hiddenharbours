using System;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Audio
{
    /// <summary>
    /// <b>Plays talk as the bubble fills.</b> Hears every <see cref="DialogueTypewriterTick"/> the bubbles
    /// publish, lets <see cref="TalkTickVoicing"/> decide, and starts the soft tick (the clip set's
    /// <c>TalkTick</c> slot) on a free one of a few pooled 2D voices made once by the
    /// <see cref="AudioDirector"/>, at the speaker's pitch. Each voice is silenced when its tick has run out,
    /// so a finished or skipped line leaves nothing sounding. A null slot is silent (no placeholder).
    /// Nothing allocates per tick.
    /// </summary>
    public sealed class TalkTickPlayer
    {
        /// <summary>Every voice's GameObject name starts so: <c>TalkTick 0</c>, <c>TalkTick 1</c>...</summary>
        public const string VoicePrefix = "TalkTick ";

        private readonly TalkTickTuning _tuning;
        private readonly AudioSource[] _voices;
        private readonly AudioClip _clip;
        private readonly float _clipSeconds;
        private readonly double[] _endAt;
        private readonly bool[] _conversation;
        private readonly TalkTickVoicing _voicing = new TalkTickVoicing();
        private int _next;

        /// <summary>A voice's GameObject name. Boot only: it makes a string.</summary>
        public static string VoiceName(int index) => VoicePrefix + index;

        /// <summary>The SFX fader with the cue duck, set by the director's mix.</summary>
        public float BusGain { get; set; }

        /// <summary>Ticks started so far.</summary>
        public int Started { get; private set; }

        /// <summary>The decisions behind the ticks (read-only use: tests and debugging).</summary>
        public TalkTickVoicing Voicing => _voicing;

        public TalkTickPlayer(TalkTickTuning tuning, AudioSource[] voices, AudioClip clip)
        {
            _tuning = tuning ?? new TalkTickTuning();
            _voices = voices ?? Array.Empty<AudioSource>();
            _clip = clip;
            _clipSeconds = clip != null ? clip.length : 0f;
            _endAt = new double[_voices.Length];
            _conversation = new bool[_voices.Length];
        }

        /// <summary>One tick heard at <paramref name="now"/>. True when a sound was started.</summary>
        public bool Hear(in DialogueTypewriterTick e, double now, float distanceGain = 1f)
        {
            if (_clip == null || _voices.Length == 0) return false;
            if (!_voicing.TryVoice(in e, now, _tuning, out TalkTickVoice v)) return false;

            int i = FreeVoice(now);
            AudioSource voice = _voices[i];
            if (voice == null) return false;
            voice.Stop();
            voice.clip = _clip;
            voice.loop = false;
            voice.pitch = v.Pitch;
            voice.volume = BusGain * v.Gain * distanceGain;
            voice.Play();
            _endAt[i] = now + _clipSeconds / Mathf.Max(0.01f, v.Pitch);
            _conversation[i] = v.Source == DialogueTickSource.Conversation;
            Started++;
            return true;
        }

        /// <summary>Silences every voice whose tick has run out (every frame).</summary>
        public void Tick(double now)
        {
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_endAt[i] <= 0d || now < _endAt[i]) continue;
                Silence(i);
            }
        }

        /// <summary>The conversation closed: its ticks stop now and its next line starts afresh.</summary>
        public void StopConversation()
        {
            for (int i = 0; i < _voices.Length; i++)
                if (_conversation[i]) Silence(i);
            _voicing.ForgetConversation();
        }

        private void Silence(int i)
        {
            AudioSource voice = _voices[i];
            if (voice != null) { voice.Stop(); voice.volume = 0f; }
            _endAt[i] = 0d;
            _conversation[i] = false;
        }

        private int FreeVoice(double now)
        {
            for (int k = 0; k < _voices.Length; k++)
            {
                int i = (_next + k) % _voices.Length;
                if (_endAt[i] <= 0d || now >= _endAt[i]) { _next = (i + 1) % _voices.Length; return i; }
            }
            // All busy: take the next in turn (the oldest-started, round robin).
            int taken = _next;
            _next = (_next + 1) % _voices.Length;
            return taken;
        }
    }
}

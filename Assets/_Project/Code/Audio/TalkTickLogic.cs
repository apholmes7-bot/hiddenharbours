using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Audio
{
    /// <summary>One talk tick to start now: how loud and at what pitch.</summary>
    public struct TalkTickVoice
    {
        /// <summary>The voice's gain before the bus (0..1).</summary>
        public float Gain;
        public float Pitch;
        public DialogueTickSource Source;
    }

    /// <summary>
    /// <b>Decides which typewriter ticks are heard</b>, and how. The bubbles publish one
    /// <see cref="DialogueTypewriterTick"/> per voice stride (every second visible character by default);
    /// this thins them to about one per <see cref="TalkTickTuning.CharactersPerTick"/> characters per
    /// bubble, never on punctuation, never closer than the minimum spacing, and gives each a pitch that is
    /// the speaker's own (a stable hash of the speaker id) with a small per-character jitter. Overheard lines
    /// are quieter and share one spacing between them all; the player's own thoughts are quieter still.
    ///
    /// <para>Pure and allocation-free: a fixed table of the bubbles heard recently, reused oldest-first. The
    /// same ticks at the same times always give the same voices (no global randomness). EditMode-tested;
    /// <see cref="TalkTickPlayer"/> voices what it decides.</para>
    /// </summary>
    public sealed class TalkTickVoicing
    {
        /// <summary>Bubbles remembered at once: the conversation, a few overheard ones and a thought.</summary>
        public const int StreamCapacity = 8;

        private readonly DialogueTickSource[] _source = new DialogueTickSource[StreamCapacity];
        private readonly string[] _speaker = new string[StreamCapacity];
        private readonly bool[] _used = new bool[StreamCapacity];
        private readonly int[] _lastIndex = new int[StreamCapacity];
        private readonly float[] _credit = new float[StreamCapacity];
        private readonly double[] _lastHeard = new double[StreamCapacity];
        private readonly double[] _lastPlayed = new double[StreamCapacity];
        private double _lastOverheard = double.NegativeInfinity;
        private double _lastConversation = double.NegativeInfinity;

        /// <summary>Forget every bubble.</summary>
        public void Reset()
        {
            for (int i = 0; i < StreamCapacity; i++) { _used[i] = false; _speaker[i] = null; }
            _lastOverheard = double.NegativeInfinity;
            _lastConversation = double.NegativeInfinity;
        }

        /// <summary>Forget the conversation's bubble (it closed), so its next line starts afresh.</summary>
        public void ForgetConversation()
        {
            for (int i = 0; i < StreamCapacity; i++)
                if (_used[i] && _source[i] == DialogueTickSource.Conversation) { _used[i] = false; _speaker[i] = null; }
        }

        /// <summary>
        /// Hear one tick at <paramref name="now"/> (seconds, any steady clock). True with the voice to start
        /// when it is heard; false when it is thinned out, is punctuation, or its kind is silenced.
        /// </summary>
        public bool TryVoice(in DialogueTypewriterTick e, double now, TalkTickTuning t, out TalkTickVoice voice)
        {
            voice = default;
            if (t == null) return false;

            float share = SourceGain(e.Source, t);
            int slot = SlotFor(e.Source, e.SpeakerId, e.CharIndex, now, t);
            float every = Mathf.Max(1f, t.CharactersPerTick);
            _lastHeard[slot] = now;

            // A conversation tick quiets the overheard ones even when it is not voiced itself.
            if (e.Source == DialogueTickSource.Conversation) _lastConversation = now;

            if (share <= 0f) return false;
            if (!char.IsLetterOrDigit(e.Character)) return false;         // punctuation counts, never ticks
            if (_credit[slot] < every) return false;
            if (now - _lastPlayed[slot] < Mathf.Max(0f, t.MinSpacingSeconds))
            {
                _credit[slot] = every;                                    // no backlog: a hitch is one tick
                return false;
            }
            if (e.Source != DialogueTickSource.Conversation)
            {
                if (now - _lastConversation < Mathf.Max(0f, t.ConversationHoldsSeconds)) return false;
                if (now - _lastOverheard < Mathf.Max(0f, t.OverheardMinSpacingSeconds)) return false;
                _lastOverheard = now;
            }

            _credit[slot] = Mathf.Min(_credit[slot] - every, every);
            _lastPlayed[slot] = now;

            uint speaker = SpeakerHash(e.SpeakerId);
            voice = new TalkTickVoice
            {
                Source = e.Source,
                Pitch = SpeakerPitch(e.SpeakerId, t) *
                        (1f + Signed(t.Seed, speaker, e.CharIndex, 1) * Mathf.Max(0f, t.PitchJitter)),
                Gain = Mathf.Clamp01(t.Gain * share *
                                     (1f + Signed(t.Seed, speaker, e.CharIndex, 2) * Mathf.Max(0f, t.GainJitter))),
            };
            return true;
        }

        /// <summary>The share of <see cref="TalkTickTuning.Gain"/> a kind of bubble plays at.</summary>
        public static float SourceGain(DialogueTickSource source, TalkTickTuning t)
        {
            switch (source)
            {
                case DialogueTickSource.Overheard: return Mathf.Clamp01(t.OverheardGain);
                case DialogueTickSource.InnerVoice: return Mathf.Clamp01(t.InnerVoiceGain);
                default: return 1f;
            }
        }

        /// <summary>The speaker's own pitch: <see cref="TalkTickTuning.PitchLow"/> ..
        /// <see cref="TalkTickTuning.PitchHigh"/> by a stable hash of the id, halfway for no id.</summary>
        public static float SpeakerPitch(string speakerId, TalkTickTuning t)
        {
            float u = string.IsNullOrEmpty(speakerId) ? 0.5f : Unit(SpeakerHash(speakerId));
            return Mathf.Lerp(t.PitchLow, t.PitchHigh, u);
        }

        /// <summary>A stable 32-bit hash of the id (FNV-1a over its UTF-16 code units, then a finaliser):
        /// the same on every run and every machine, unlike <c>string.GetHashCode</c>. 0 for no id.</summary>
        public static uint SpeakerHash(string speakerId)
        {
            if (string.IsNullOrEmpty(speakerId)) return 0u;
            uint h = 2166136261u;
            for (int i = 0; i < speakerId.Length; i++)
            {
                h ^= speakerId[i];
                h *= 16777619u;
            }
            return Mix(h);
        }

        /// <summary>A hash's top bits as a value in [0, 1].</summary>
        public static float Unit(uint h) => (h >> 8) / (float)0xFFFFFF;

        /// <summary>A deterministic value in [-1, 1] for one character of one speaker, channel
        /// <paramref name="salt"/>, under <paramref name="seed"/>.</summary>
        public static float Signed(int seed, uint speaker, int charIndex, int salt)
        {
            uint h = Mix((uint)seed * 0x9E3779B9u ^ Mix(speaker + (uint)charIndex * 0x85EBCA6Bu + (uint)salt * 0xC2B2AE35u));
            return Unit(h) * 2f - 1f;
        }

        private static uint Mix(uint x)
        {
            x ^= x >> 16; x *= 0x7FEB352Du;
            x ^= x >> 15; x *= 0x846CA68Bu;
            x ^= x >> 16;
            return x;
        }

        /// <summary>The bubble this tick belongs to, its credit brought up to date. A bubble new, idle for
        /// <see cref="TalkTickTuning.FreshLineSeconds"/>, or back at an earlier character (a new line) starts
        /// with a full credit, so its first letter ticks.</summary>
        private int SlotFor(DialogueTickSource source, string speakerId, int charIndex, double now, TalkTickTuning t)
        {
            float every = Mathf.Max(1f, t.CharactersPerTick);
            int free = -1, oldest = -1;
            for (int i = 0; i < StreamCapacity; i++)
            {
                if (_used[i] && _source[i] == source && string.Equals(_speaker[i], speakerId, System.StringComparison.Ordinal))
                {
                    bool fresh = charIndex <= _lastIndex[i] || now - _lastHeard[i] > Mathf.Max(0f, t.FreshLineSeconds);
                    _credit[i] = fresh ? every : _credit[i] + (charIndex - _lastIndex[i]);
                    _lastIndex[i] = charIndex;
                    if (fresh) _lastPlayed[i] = double.NegativeInfinity;
                    return i;
                }
                if (!_used[i]) { if (free < 0) free = i; }
                else if (oldest < 0 || _lastHeard[i] < _lastHeard[oldest]) oldest = i;
            }
            int s = free >= 0 ? free : oldest;
            _used[s] = true;
            _source[s] = source;
            _speaker[s] = speakerId;
            _lastIndex[s] = charIndex;
            _credit[s] = every;
            _lastHeard[s] = now;
            _lastPlayed[s] = double.NegativeInfinity;
            return s;
        }
    }
}

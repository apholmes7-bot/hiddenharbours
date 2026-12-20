using System;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Audio
{
    /// <summary>
    /// The moments a one-shot cue can answer. Each is an existing Core signal (or, for the notebook and a drawn
    /// clip's contact frame, a small presentation signal added beside them); the cue's <see cref="OneShotCue.Keys"/>
    /// narrow it to the door, fixture, clip, station, place or speaker meant. <b>Append-only</b>: the value is
    /// serialized in the clip set.
    /// </summary>
    public enum OneShotMoment
    {
        None = 0,
        /// <summary><see cref="DoorLeafSwung"/> coming to rest shut. Keys: building ids (empty = any door).</summary>
        DoorShut = 1,
        /// <summary><see cref="InteractPerformed"/>: the player acted on a thing. Keys: interactable ids.</summary>
        Interacted = 2,
        /// <summary>The player walked into a place tune's area (<see cref="ScoreThemeDef"/>). Keys: the place ids.</summary>
        PlaceEntered = 3,
        /// <summary><see cref="CatchSold"/> while the player stands in the place. Keys: the place ids.</summary>
        SaleInPlace = 4,
        /// <summary><see cref="FigureClipContact"/>: a drawn clip reached <see cref="OneShotCue.ContactFrame"/>.
        /// Keys: the clips' state keys.</summary>
        ClipContact = 5,
        /// <summary><see cref="FoodCookStarted"/>. Keys: cooking station def ids.</summary>
        CookStarted = 6,
        /// <summary><see cref="CabinLightSwitchThrown"/>: a light switch the player threw.</summary>
        LightSwitch = 7,
        /// <summary><see cref="WardrobeRequested"/>: the clothes cupboard opened.</summary>
        WardrobeOpened = 8,
        /// <summary><see cref="NotebookShown"/>, opened.</summary>
        NotebookOpened = 9,
        /// <summary><see cref="NotebookShown"/>, put away.</summary>
        NotebookClosed = 10,
        /// <summary><see cref="NotebookPageTurned"/>.</summary>
        NotebookPage = 11,
        /// <summary><see cref="DialogueOpened"/>. Keys: speaker ids (a letter is read as one).</summary>
        DialogueOpened = 12,
        /// <summary><see cref="QuestStepCompleted"/>: a task line in the notebook done and the next written.</summary>
        TaskWritten = 13,
        /// <summary><see cref="PhotoTaken"/>.</summary>
        PhotoTaken = 14,
    }

    /// <summary>
    /// <b>One one-shot cue</b> (rule 6): which moment fires it, its takes, and how it is heard. World cues fade with
    /// distance from where the moment happened, are heard only inside their room when they name one, and share a
    /// small capped pool; flat cues (the notebook, a letter, the camera) are the player's own and play as they are.
    /// </summary>
    [Serializable]
    public sealed class OneShotCue
    {
        [Tooltip("Stable name for tests, captures and the manifest (cue.snake_case).")]
        public string Id = "";

        [Tooltip("The moment that fires it.")]
        public OneShotMoment Moment = OneShotMoment.None;

        [Tooltip("Narrows the moment to these doors, fixtures, clips, stations, places or speakers. Empty = any.")]
        public string[] Keys = new string[0];

        [Tooltip("ClipContact only: the clip frame it lands on (the frame the mug meets the table, the glasses meet).")]
        [Min(0)] public int ContactFrame;

        [Tooltip("ClipContact only: sound on the first contact of a run of the clip only, however many times a looped " +
                 "clip comes round (the keeper's jug tips twice in one pour: one pour is heard).")]
        public bool FirstContactOnly;

        [Tooltip("The recordings; a take is never played twice running when there are several.")]
        public AudioClip[] Takes = new AudioClip[0];

        [Header("Level (on the SFX bus)")]
        [Tooltip("Level at full presence. Each cue sits clearly under talk, the catch sting and the sale chime.")]
        [Range(0f, 1f)] public float Gain = 0.3f;

        [Tooltip("Pitch spread each way, as a share (0.04 = +-4 %), seeded.")]
        [Range(0f, 0.3f)] public float PitchJitter = 0.04f;

        [Tooltip("Level spread each way, as a share, seeded.")]
        [Range(0f, 0.5f)] public float GainJitter = 0.1f;

        [Tooltip("Seconds after the moment it starts (lets a cue follow another without piling on it).")]
        [Min(0f)] public float DelaySeconds;

        [Tooltip("Never again within this many seconds of its last start.")]
        [Min(0f)] public float MinSpacingSeconds = 0.25f;

        [Tooltip("Cues naming the same group share one gap across the whole room (every mug set down in the tavern): " +
                 "after any of them starts, none of them starts again for GroupGapSeconds plus a seeded share of " +
                 "GroupGapJitterSeconds, so a room of drinkers is heard now and then, unevenly. Empty = no group.")]
        public string GapGroup = "";

        [Tooltip("The shortest gap between two starts in the group.")]
        [Min(0f)] public float GroupGapSeconds;

        [Tooltip("Up to this much more, seeded per start, so the gaps are uneven.")]
        [Min(0f)] public float GroupGapJitterSeconds;

        [Header("Where it is heard")]
        [Tooltip("The player's own (the notebook, a letter, the camera): flat, no distance, no room.")]
        public bool Flat;

        [Tooltip("Full level out to this many metres from where it happened...")]
        [Min(0f)] public float FullMetres = 2f;

        [Tooltip("...fading to silence here.")]
        [Min(0f)] public float EarshotMetres = 10f;

        [Tooltip("Silent nearer than this (a far variant of a near cue). 0 = heard from the source out.")]
        [Min(0f)] public float FromMetres;

        [Tooltip("Heard only while the listener is inside this venue's room (an IMusicVenue id): a sound in the tavern " +
                 "stops at its walls as the band's room does. Empty = heard wherever it is in earshot.")]
        public string InsideVenueId = "";

        /// <summary>True when <paramref name="key"/> is one this cue answers (any, with no keys).</summary>
        public bool Answers(string key)
        {
            if (Keys == null || Keys.Length == 0) return true;
            for (int i = 0; i < Keys.Length; i++)
                if (string.Equals(Keys[i], key, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>The number of takes that hold a clip.</summary>
        public int TakeCount => Takes != null ? Takes.Length : 0;
    }

    /// <summary>
    /// How the one-shot cues are heard, owner-editable on the clip set (block <c>OneShots</c>): the cues, the seed
    /// their variation comes from, and the voice caps. The public set's block is the one played.
    /// </summary>
    [Serializable]
    public sealed class OneShotTuning
    {
        [Tooltip("Seed for the takes, pitch and level spread (deterministic, no global randomness).")]
        public int Seed = 61;

        [Tooltip("World cues sounding at once, at most. A busy room drops what does not fit; it never stacks.")]
        [Range(1, 8)] public int WorldVoices = 3;

        [Tooltip("Flat cues sounding at once (the notebook's cover and pages, a letter, the camera).")]
        [Range(1, 4)] public int FlatVoices = 2;

        [Tooltip("The widest pan (0..1) of a world cue toward its side.")]
        [Range(0f, 1f)] public float PanWidth = 0.5f;

        [Tooltip("The cues.")]
        public OneShotCue[] Cues = new OneShotCue[0];

        public static OneShotTuning Default => new OneShotTuning();
    }

    /// <summary>One cue to start now.</summary>
    public struct OneShotVoice
    {
        public int Cue;
        public int Take;
        public float Gain;
        public float Pitch;
        public float Pan;
        public float Delay;
        public bool Flat;
    }

    /// <summary>
    /// <b>Whether a fired cue is heard, and how.</b> Pure and allocation-free after construction; EditMode-tested.
    /// <see cref="OneShotPlayer"/> plays what it decides.
    /// </summary>
    public sealed class OneShotVoicing
    {
        private readonly int[] _lastTake;
        private readonly double[] _lastStart;
        private readonly System.Collections.Generic.Dictionary<string, double> _groupOpensAt =
            new System.Collections.Generic.Dictionary<string, double>(StringComparer.Ordinal);
        private int _fired;

        /// <summary>When the group's next start may come (tests).</summary>
        public double GroupOpensAt(string group)
            => !string.IsNullOrEmpty(group) && _groupOpensAt.TryGetValue(group, out double t) ? t : double.NegativeInfinity;

        public OneShotVoicing(int cues)
        {
            int n = Mathf.Max(0, cues);
            _lastTake = new int[n];
            _lastStart = new double[n];
            Reset();
        }

        public void Reset()
        {
            for (int i = 0; i < _lastTake.Length; i++) { _lastTake[i] = -1; _lastStart[i] = double.NegativeInfinity; }
            _groupOpensAt.Clear();
            _fired = 0;
        }

        /// <summary>True when a clip contact that is the figure's <paramref name="repeat"/>-th in this run of the clip
        /// (0 = the first) sounds this cue: always, unless the cue sounds on the first contact only.</summary>
        public static bool AnswersRepeat(OneShotCue c, int repeat) => c == null || !c.FirstContactOnly || repeat <= 0;

        /// <summary>How present a world cue is at <paramref name="distance"/> metres: 0 nearer than its From, full
        /// to its Full, smoothly to nothing at its Earshot.</summary>
        public static float Reach(OneShotCue c, float distance)
        {
            if (c == null || !(distance >= 0f)) return 0f;
            if (distance < c.FromMetres) return 0f;
            float full = Mathf.Max(c.FromMetres, c.FullMetres);
            return VenueMusicLogic.DistanceFalloff(distance, full, Mathf.Max(full, c.EarshotMetres));
        }

        /// <summary>
        /// Hear cue <paramref name="index"/> of <paramref name="t"/> at <paramref name="now"/> (seconds, any steady
        /// clock). <paramref name="source"/> is where it happened and <paramref name="listener"/> where it is heard;
        /// <paramref name="inRoom"/> is whether the listener is in the cue's venue room (true for a cue that names
        /// none). True with the voice to start.
        /// </summary>
        /// <summary>True when cue <paramref name="index"/> would sound now (in reach, in its room, past its spacing and
        /// its group's gap), without taking its turn.</summary>
        public bool Wanted(OneShotTuning t, int index, Vector2 source, Vector2 listener, bool inRoom, double now)
            => Check(t, index, source, listener, inRoom, now, out _, out _);

        private bool Check(OneShotTuning t, int index, Vector2 source, Vector2 listener, bool inRoom, double now,
                           out float reach, out float pan)
        {
            reach = 1f; pan = 0f;
            if (t == null || t.Cues == null || index < 0 || index >= t.Cues.Length || index >= _lastTake.Length) return false;
            OneShotCue c = t.Cues[index];
            if (c == null || c.TakeCount == 0) return false;
            if (!c.Flat)
            {
                if (!inRoom) return false;
                float d = Vector2.Distance(source, listener);
                reach = Reach(c, d);
                if (reach <= 0f) return false;
                pan = OarStrokeVoicing.Pan(source.x - listener.x, Mathf.Max(1f, c.EarshotMetres), t.PanWidth);
            }
            if (now - _lastStart[index] < Mathf.Max(0f, c.MinSpacingSeconds)) return false;
            return string.IsNullOrEmpty(c.GapGroup) || now >= GroupOpensAt(c.GapGroup);
        }

        public bool TryVoice(OneShotTuning t, int index, Vector2 source, Vector2 listener, bool inRoom, double now,
                             out OneShotVoice voice)
        {
            voice = default;
            if (!Check(t, index, source, listener, inRoom, now, out float reach, out float pan)) return false;
            OneShotCue c = t.Cues[index];
            bool grouped = !string.IsNullOrEmpty(c.GapGroup);

            _fired++;
            int take = FootstepVoicing.PickTake(t.Seed + index * 7919, _fired, c.TakeCount, _lastTake[index]);
            if (c.Takes[take] == null) return false;
            _lastTake[index] = take;
            _lastStart[index] = now;
            if (grouped)
            {
                float share = 0.5f + 0.5f * OarStrokeVoicing.Signed(t.Seed, _fired, 13);   // 0..1, seeded
                _groupOpensAt[c.GapGroup] = now + Mathf.Max(0f, c.GroupGapSeconds) + share * Mathf.Max(0f, c.GroupGapJitterSeconds);
            }
            voice = new OneShotVoice
            {
                Cue = index,
                Take = take,
                Flat = c.Flat,
                Pan = pan,
                Delay = c.DelaySeconds,
                Pitch = 1f + OarStrokeVoicing.Signed(t.Seed, _fired, 11) * Mathf.Max(0f, c.PitchJitter),
                Gain = Mathf.Clamp01(c.Gain * reach * (1f + OarStrokeVoicing.Signed(t.Seed, _fired, 12) * Mathf.Max(0f, c.GainJitter))),
            };
            return true;
        }
    }

    /// <summary>
    /// <b>Plays the one-shot cues</b> on two small pools of 2D voices made once by the <see cref="AudioDirector"/>:
    /// world cues take a free voice or are dropped (the cap), flat cues take a free voice or the oldest. Nothing
    /// allocates per cue.
    /// </summary>
    public sealed class OneShotPlayer
    {
        public const string WorldVoicePrefix = "OneShot ";
        public const string FlatVoicePrefix = "OneShotFlat ";

        private readonly OneShotTuning _t;
        private readonly AudioSource[] _world;
        private readonly AudioSource[] _flat;
        private readonly OneShotVoicing _voicing;
        private readonly int[] _started;
        private int _nextFlat;

        /// <summary>The SFX bus (fader x master), set by the director's mix.</summary>
        public float BusGain { get; set; }

        /// <summary>Cues started so far (tests and captures).</summary>
        public int Started { get; private set; }

        /// <summary>Cues fired but dropped because every world voice was busy (the cap).</summary>
        public int Dropped { get; private set; }

        /// <summary>The id of the last cue started.</summary>
        public string LastCue { get; private set; } = "";

        public OneShotTuning Tuning => _t;

        public static string VoiceName(bool flat, int index) => (flat ? FlatVoicePrefix : WorldVoicePrefix) + index;

        public OneShotPlayer(OneShotTuning tuning, AudioSource[] world, AudioSource[] flat)
        {
            _t = tuning ?? new OneShotTuning();
            _world = world ?? Array.Empty<AudioSource>();
            _flat = flat ?? Array.Empty<AudioSource>();
            int n = _t.Cues != null ? _t.Cues.Length : 0;
            _voicing = new OneShotVoicing(n);
            _started = new int[n];
        }

        /// <summary>How many times the cue with this id has started (tests).</summary>
        public int StartedOf(string cueId)
        {
            if (_t.Cues == null) return 0;
            int total = 0;
            for (int i = 0; i < _t.Cues.Length; i++)
                if (_t.Cues[i] != null && string.Equals(_t.Cues[i].Id, cueId, StringComparison.Ordinal)) total += _started[i];
            return total;
        }

        /// <summary>When a gap group's next start may come, on the director's one-shot clock (tests).</summary>
        public double GroupOpensAt(string group) => _voicing.GroupOpensAt(group);

        /// <summary>World voices sounding now (tests: the cap).</summary>
        public int WorldPlaying
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _world.Length; i++) if (_world[i] != null && _world[i].isPlaying) n++;
                return n;
            }
        }

        /// <summary>Fire cue <paramref name="index"/>. True when it started.</summary>
        public bool Fire(int index, Vector2 source, Vector2 listener, bool inRoom, double now)
        {
            // A world cue with no free voice is dropped before it is voiced, so a dropped cue takes no turn: its
            // spacing, its gap group and its take order are left for the next one that can sound.
            bool flat = index >= 0 && _t.Cues != null && index < _t.Cues.Length && _t.Cues[index] != null && _t.Cues[index].Flat;
            AudioSource voice = flat ? null : FreeWorld();
            if (!flat && voice == null)
            {
                if (_voicing.Wanted(_t, index, source, listener, inRoom, now)) Dropped++;
                return false;
            }
            if (!_voicing.TryVoice(_t, index, source, listener, inRoom, now, out OneShotVoice v)) return false;
            if (flat) voice = NextFlat();
            if (voice == null) { Dropped++; return false; }
            OneShotCue c = _t.Cues[index];
            voice.Stop();
            voice.clip = c.Takes[v.Take];
            voice.loop = false;
            voice.pitch = v.Pitch;
            voice.panStereo = v.Pan;
            voice.volume = BusGain * v.Gain;
            if (v.Delay > 0f) voice.PlayDelayed(v.Delay);
            else voice.Play();
            Started++;
            _started[index]++;
            LastCue = c.Id;
            return true;
        }

        private AudioSource FreeWorld()
        {
            for (int i = 0; i < _world.Length; i++)
                if (_world[i] != null && !_world[i].isPlaying) return _world[i];
            return null;
        }

        private AudioSource NextFlat()
        {
            if (_flat.Length == 0) return null;
            for (int k = 0; k < _flat.Length; k++)
            {
                int i = (_nextFlat + k) % _flat.Length;
                if (_flat[i] != null && !_flat[i].isPlaying) { _nextFlat = (i + 1) % _flat.Length; return _flat[i]; }
            }
            AudioSource taken = _flat[_nextFlat];
            _nextFlat = (_nextFlat + 1) % _flat.Length;
            return taken;
        }
    }
}

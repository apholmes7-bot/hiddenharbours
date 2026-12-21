using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    // A single pooled slot shared by every pair. Longer authored conversations
    // retain priority. No routine holds, timers, random state or saved history.
    [DefaultExecutionOrder(-2)] // LateUpdate before NpcFigureStand (-1) and IsoCharacterSprite (0)
    public sealed class ChatterDirector : MonoBehaviour
    {
        public string Speaker { get; private set; }

        ChatterSettings _settings;
        ChatterDef[] _topics;
        Texture2D _strip;
        ChatterBubble _bubble;
        VillagerRoutine _a, _b;
        ChatterDef _topic;
        int _window = int.MinValue, _turn = -1;
        // Each actor releases only the conversation they opened, even at a shared NPC.
        readonly HashSet<(string player, string speaker)> _dialogues = new();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        ChatterDef _pinned;
        double _start;

        // Camera fixtures choose a take, but proximity, pose and dialogue gates still apply.
        public void Pin(VillagerRoutine a, VillagerRoutine b, string topicId, double start)
        {
            Unpin();
            foreach (var topic in _topics)
                if (topic.Id == topicId) { _pinned = topic; break; }
            if (_pinned == null) throw new ArgumentException(topicId, nameof(topicId));
            _a = a;
            _b = b;
            _topic = _pinned;
            _start = start;
        }

        public void Unpin()
        {
            _pinned = null;
            _window = int.MinValue;
            Cancel();
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            var host = new GameObject(nameof(ChatterDirector)) { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<ChatterDirector>();
        }

        void Awake()
        {
            _settings = Resources.Load<ChatterSettings>("ChatterSettings");
            _topics = Resources.LoadAll<ChatterDef>("Chatter");
            Array.Sort(_topics, (x, y) => string.CompareOrdinal(x.Id, y.Id));
            var art = Resources.Load<ChatterArt>("ChatterArt");
            _strip = art.MakeStrip();
            _bubble = new ChatterBubble(transform, art, _strip, 0);
        }

        void OnEnable()
        {
            EventBus.Subscribe<DialogueOpened>(Opened);
            EventBus.Subscribe<DialogueClosed>(Closed);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<DialogueOpened>(Opened);
            EventBus.Unsubscribe<DialogueClosed>(Closed);
            Cancel();
            _dialogues.Clear();
        }

        void OnDestroy()
        {
            if (_strip != null) Destroy(_strip);
        }

        void Opened(DialogueOpened e)
        {
            if (e.SpeakerId == null) return;
            _dialogues.Add((e.PlayerKey, e.SpeakerId));
            if (_a != null && _b != null && !ChatterSchedule.CanShow(Id(_a), Id(_b), e.SpeakerId, 0))
                Cancel();
        }

        void Closed(DialogueClosed e) => _dialogues.Remove((e.PlayerKey, e.SpeakerId));

        bool CanShow(string a, string b, int count)
        {
            if (!ChatterSchedule.CanShow(a, b, null, count)) return false;
            foreach (var dialogue in _dialogues)
                if (dialogue.speaker == a || dialogue.speaker == b) return false;
            return true;
        }

        static string Id(VillagerRoutine v) => v.Routine.Npc.Id;

        void Hide()
        {
            if (_turn >= 0) _bubble.Hide();
            _turn = -1;
            Speaker = null;
        }

        void Cancel()
        {
            Hide();
            _topic = null;
            _a = _b = null;
        }

        void LateUpdate()
        {
            if (!GameServices.Ready || _settings == null || WalkerRoster.Count < 2)
            { Cancel(); return; }

            var clock = GameServices.Clock;
            double now = clock.TotalSeconds;
            int window = (int)Math.Floor(now / _settings.Period);
            float phase = (float)(now - (double)window * _settings.Period);
            bool pinned = false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            pinned = _pinned != null;
            if (pinned) phase = (float)(now - _start);
#endif
            if (phase < 0 || phase >= _settings.Duration || (!pinned && _settings.Density <= 0))
            {
                Hide();
                if (!pinned) _window = int.MinValue;
                return;
            }

            Camera camera = Camera.main;
            var ambient = AmbientSpeechPresenter.Instance;
            int count = ambient != null ? ambient.ActiveCount : 0;
            if (camera == null || camera.pixelHeight <= 0 ||
                (NpcConversationDirector.Instance != null && NpcConversationDirector.Instance.Running != null))
            { Cancel(); return; }

            // One draw per window. Losing sight of somebody or pressing Talk aborts
            // the exchange, never handing the answer to another passing villager.
            if (!pinned && window != _window)
            {
                Cancel();
                _window = window;
                Choose(camera, clock, window, phase);
            }
            if (_topic == null) return;
            if (!Available(_a, camera, out _, out _) || !Available(_b, camera, out _, out _) ||
                !Near(_a, _b) || !CanShow(Id(_a), Id(_b), count))
            { Cancel(); return; }

            _a.LookAtNeighbour(_b.transform.position);
            _b.LookAtNeighbour(_a.transform.position);
            int turn = ChatterSchedule.Turn(_settings, phase, out float elapsed);
            if (turn < 0) { Hide(); return; }
            var body = turn == 0 ? _a : _b;
            if (_turn != turn)
            {
                _turn = turn;
                Speaker = Id(body);
                var line = turn == 0 ? _topic.Opening : _topic.Answer;
                _bubble.Show(line.Words, line.Icon);
                // A picture gets the same single, voiced onset as a word.
                char onset = line.Icon == ChatterIcon.None ? line.Words[0] : 'o';
                EventBus.Publish(new DialogueTypewriterTick(Speaker, null, 0, onset,
                    DialogueTickSource.Overheard, body.transform.position));
            }
            _bubble.Place(camera, body.ChatterHead(_settings), elapsed, _settings.LineSeconds);
        }

        bool Available(VillagerRoutine v, Camera camera, out ChatterPlace place, out ChatterActivity activity)
        {
            if (!ChatterSchedule.Context(v, out place, out activity)) return false;
            Vector3 point = camera.WorldToViewportPoint(v.ChatterHead(_settings));
            return point.z > 0 && point.x > 0 && point.x < 1 && point.y > 0 && point.y < 1;
        }

        bool Near(VillagerRoutine a, VillagerRoutine b) =>
            a.Pose.Storey == b.Pose.Storey && a.ChatterInterior == b.ChatterInterior &&
            (a.transform.position - b.transform.position).sqrMagnitude <= _settings.RangeMetres * _settings.RangeMetres;

        bool Staying(VillagerRoutine v, float hour, float phase)
        {
            float scale = GameServices.SecondsPerDay / RoutineSchedule.HoursPerDay;
            v.Today.StationWindowAt(hour, scale, out _, out float since, out float left);
            return since * scale >= phase && left * scale >= _settings.Duration - phase;
        }

        void Choose(Camera camera, IGameClock clock, int window, float phase)
        {
            var env = GameServices.Environment;
            int n = WalkerRoster.Count;
            uint best = 0;
            for (int i = 0; i < n; i++)
            {
                var a = WalkerRoster.Get(i);
                if (!Available(a, camera, out var place, out _) || !Staying(a, clock.HourOfDay, phase)) continue;
                for (int j = i + 1; j < n; j++)
                {
                    var b = WalkerRoster.Get(j);
                    if (!Available(b, camera, out var other, out _) || other != place || !Near(a, b)
                        || !Staying(b, clock.HourOfDay, phase) || Id(a) == Id(b)) continue;
                    uint key = ChatterSchedule.PairKey(env.WorldSeed, window, Id(a), Id(b));
                    if (_a != null && key <= best) continue;
                    best = key;
                    bool first = (string.CompareOrdinal(Id(a), Id(b)) < 0) == ((key & 1) == 0);
                    _a = first ? a : b;
                    _b = first ? b : a;
                }
            }
            if (_a == null || !_settings.Allows(best)) return;
            ChatterSchedule.Context(_a, out var here, out var activity);
            _topic = ChatterSchedule.Pick(_topics, best, Id(_a), here, activity,
                clock.HourOfDay, clock.Season, env.Sample().SeaState);
        }
    }
}

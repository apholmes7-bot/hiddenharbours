using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The head of the flats and the letter's mailbox, in play.</b> An evidence run only, asked for on the command
    /// line with <c>-flatsHeadPlates &lt;dir&gt;</c> (and <c>-flatsHeadTag &lt;before|after&gt;</c> for the file names);
    /// skipped everywhere else (CI has no graphics device). St Peters at the game lens, the same framings before and
    /// after the scene step: the bar head with Junior at work (one frame holding his old and new spots, the old
    /// seawater square's and the barrel's), the spawn with the letter's box, the letter's bubble open, and the
    /// tavern where the letter used to lie. Nothing on disk changes but the pictures and the report.
    /// </summary>
    public class ZzFlatsHeadPlates
    {
        const string Region = "StPeters";
        const string JuniorId = "routine.junior_poirier";
        const string LetterName = "NedsLetter";
        const float GameLensHalfHeight = 7.03125f;
        const int Day = 1;
        static readonly Vector2 BarHead = new Vector2(-57f, -1.5f);
        static readonly Vector2 Spawn = new Vector2(5f, 0f);
        static readonly Vector2 StartLook = new Vector2(3.5f, 2f);
        static readonly Vector2 OldLetter = new Vector2(-2f, 10.5f);
        static readonly Vector2 PlayerAway = new Vector2(30f, -12f);

        WharfNightStage _stage;
        ISaveService _previousSave;
        IMusicClock _previousMusic;
        bool _capturing;
        Behaviour _lens;
        int _refX, _refY;
        bool _lensEnabled;
        readonly List<(Canvas canvas, RenderMode mode, Camera cam, int layer, int order)> _restored =
            new List<(Canvas, RenderMode, Camera, int, int)>();

        static readonly IMusicClock Elsewhere = new ElsewhereClock();

        sealed class ElsewhereClock : IMusicClock
        {
            public string MusicId => "music.plate_elsewhere";
            public string VenueId => "venue.plate_elsewhere";
            public bool Playing => true;
            public float Bpm => 0f;
            public int BeatsPerBar => 0;
            public int LoopBeats => 0;
            public double Beat => 0d;
            public double BeatsSinceStart => 0d;
            public int BeatInBar => 0;
            public int Bar => 0;
            public long Passes => 0;
            public bool Captured => false;
            public double PhaseOver(double cycleBeats) => 0d;
        }

        sealed class PlateSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            readonly HashSet<string> _set = new HashSet<string> { ArrivalOpening.ArrivedFlagKey };
            public bool GetFlag(string key) => _set.Contains(key);
            public void SetFlag(string key, bool value) { if (value) _set.Add(key); else _set.Remove(key); }
            public void Save() { }
        }

        static string Arg(string name)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator TheBarHead_TheMailbox_ItsBubble_AndTheTavern()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-flatsHeadPlates");
            if (output == null) Assert.Ignore("Flats-head plates are an explicitly requested GPU evidence run.");
            string tag = Arg("-flatsHeadTag") ?? "plate";
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            Directory.CreateDirectory(output);
            _capturing = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();

            _stage = new WharfNightStage(Region, "FlatsHeadPlates");
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None))
                opening.enabled = false;
            var clock = GameServices.Clock as HiddenHarbours.Environment.GameClock;
            if (clock == null) clock = Object.FindFirstObjectByType<HiddenHarbours.Environment.GameClock>();
            Assert.IsNotNull(clock);
            GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            clock.IsPaused = true;
            clock.IsHeld = false;
            _previousMusic = MusicClocks.Current;
            MusicClocks.Current = Elsewhere;

            Time.timeScale = 1f;
            yield return _stage.FrameOn(BarHead);
            var follow = Object.FindAnyObjectByType<CameraFollow>();
            Assert.IsNotNull(follow);
            follow.enabled = false;
            _lens = _stage.Camera.GetComponent("PixelPerfectCamera") as Behaviour;
            Assert.IsNotNull(_lens);
            _refX = Read<int>("refResolutionX");
            _refY = Read<int>("refResolutionY");
            _lensEnabled = _lens.enabled;
            yield return Lens(1f);

            Transform player = GameServices.PlayerTransform;
            Assert.IsNotNull(player, "no player");
            Put(player, PlayerAway);

            double perDay = clock.Config.SecondsPerDay;
            IEnvironmentService env = GameServices.Environment;
            ITidalTerrain terrain = GameServices.TidalTerrain;
            var report = new StringBuilder();
            report.Append("tag ").Append(tag).Append(", day ").Append(Day).Append(", plate ")
                  .Append(_stage.Width).Append('x').Append(_stage.Height).Append('\n');

            // ---- the bar head with Junior at work: one frame holding the old spots and the new ---------------
            VillagerRoutine junior = Find(JuniorId);
            Assert.IsNotNull(junior, "Junior is not in the village");
            GameObject barrel = GameObject.Find("WetBucketSpot");
            Assert.IsNotNull(barrel, "no seawater spot");
            foreach (float hour in new[] { 10f, 15.5f, 18.25f })
            {
                double flow = (Day + hour / 24.0) * perDay;
                yield return Still(clock, output, $"barhead-{Stamp(hour)}-{tag}", BarHead, flow, report);
                Where(report, junior);
                Mark(report, "barrel", barrel.transform.position, terrain);
                Mark(report, "junior", junior.transform.position, terrain);
                Mark(report, "old square (-59, 0)", new Vector2(-59f, 0f), terrain);
                Mark(report, "old junior (-55, 2.5)", new Vector2(-55f, 2.5f), terrain);
                if (env != null)
                    report.Append(string.Format(CultureInfo.InvariantCulture, "  water {0:F3} m\n", env.WaterLevelAt(clock.TotalSeconds)));
            }

            // ---- the spawn, with the player on it, and the letter's box ---------------------------------------
            GameObject letter = GameObject.Find(LetterName);
            Assert.IsNotNull(letter, "no letter");
            var it = letter.GetComponent<Interactable>();
            Assert.IsNotNull(it);
            Put(player, Spawn);
            double morning = (Day + 7.0 / 24.0) * perDay;
            yield return Still(clock, output, $"start-0700-{tag}", StartLook, morning, report);
            Mark(report, "letter", letter.transform.position, terrain);
            Mark(report, "spawn", Spawn, terrain);
            report.Append($"  letter sprite {SpriteOf(letter)}, bubble anchor at {Fmt(it.BubbleAnchorWorld)}\n");
            report.Append($"  paper in the box drawn {PaperDrawn(letter)}\n");

            // ---- the letter's bubble, open, with the player at the box ----------------------------------------
            Vector2 at = letter.transform.position;
            Put(player, at + new Vector2(1.2f, -0.4f));
            clock.SeekTo(morning);
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(1f);
            var interactor = Object.FindAnyObjectByType<WorldInteractor>();
            Assert.IsNotNull(interactor, "no world interactor");
            typeof(WorldInteractor).GetMethod("Begin", BindingFlags.NonPublic | BindingFlags.Instance, null,
                                              new[] { typeof(Interactable) }, null).Invoke(interactor, new object[] { it });
            var presenter = Object.FindAnyObjectByType<DialoguePresenter>();
            Assert.IsNotNull(presenter, "no dialogue presenter");
            for (int i = 0; i < 30; i++) yield return null;
            report.Append($"  bubble showing {presenter.IsShowing}, at {Fmt(presenter.BubblePosition)}\n");
            OnPlate(presenter.transform);
            yield return Still(clock, output, $"letter-bubble-0700-{tag}", at + new Vector2(0f, 1.5f), morning, report);
            Unplate();

            // ---- the tavern, where the letter used to lie ------------------------------------------------------
            for (int i = 0; i < 40 && presenter.IsShowing; i++) { presenter.Advance(); yield return null; }
            for (int i = 0; i < 10; i++) yield return null;
            report.Append($"  after reading: bubble showing {presenter.IsShowing}, read_logbook {GameServices.Save.GetFlag(OnboardingFlags.ReadLogbookKey)}, paper drawn {PaperDrawn(letter)}\n");
            yield return Still(clock, output, $"mailbox-read-0700-{tag}", at + new Vector2(0f, 1.5f), morning, report);
            Put(player, Spawn);
            yield return Still(clock, output, $"start-1930-{tag}", StartLook, (Day + 19.5 / 24.0) * perDay, report);
            Put(player, PlayerAway);
            yield return Still(clock, output, $"tavern-old-letter-1000-{tag}", OldLetter, (Day + 10.0 / 24.0) * perDay, report);
            Mark(report, "old letter (-2, 10.5)", OldLetter, terrain);

            File.WriteAllText(Path.Combine(output, $"flats-head-{tag}.txt"), report.ToString());
        }

        void OnPlate(Transform bubbleRoot)
        {
            int topLayer = SortingLayer.layers[SortingLayer.layers.Length - 1].id;
            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                if (!c.transform.IsChildOf(bubbleRoot)) continue;
                _restored.Add((c, c.renderMode, c.worldCamera, c.sortingLayerID, c.sortingOrder));
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = _stage.Camera;
                c.planeDistance = 1f;
                c.sortingLayerID = topLayer;
                c.sortingOrder = 30000 + c.sortingOrder;
            }
        }

        void Unplate()
        {
            foreach (var r in _restored)
            {
                if (r.canvas == null) continue;
                r.canvas.renderMode = r.mode;
                r.canvas.worldCamera = r.cam;
                r.canvas.sortingLayerID = r.layer;
                r.canvas.sortingOrder = r.order;
            }
            _restored.Clear();
        }

        static string PaperDrawn(GameObject letter)
        {
            Transform paper = letter.transform.Find("Letter");
            var sr = paper != null ? paper.GetComponent<SpriteRenderer>() : null;
            return sr == null ? "-" : $"{sr.enabled} ({(sr.sprite != null ? sr.sprite.name : "-")}, order {sr.sortingOrder})";
        }

        static string SpriteOf(GameObject go)
        {
            var sr = go.GetComponent<SpriteRenderer>();
            return sr == null || sr.sprite == null ? "-" : $"{sr.sprite.name} order {sr.sortingOrder} tint {sr.color}";
        }

        void Mark(StringBuilder report, string what, Vector2 at, ITidalTerrain terrain)
        {
            Vector3 s = _stage.Camera.WorldToScreenPoint(at);
            report.Append(string.Format(CultureInfo.InvariantCulture, "  {0} at {1}: ground {2}, on the plate ({3:F1}, {4:F1})\n",
                what, Fmt(at), terrain != null ? terrain.ElevationAt(at).ToString("F3", CultureInfo.InvariantCulture) : "-",
                s.x, _stage.Height - s.y));
        }

        static string Stamp(float hour)
        {
            int minutes = Mathf.RoundToInt(hour * 60f);
            return $"{minutes / 60:00}{minutes % 60:00}";
        }

        static void Put(Transform player, Vector2 at)
        {
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) body.position = at;
            player.position = at;
        }

        static string Fmt(Vector2 v) => string.Format(CultureInfo.InvariantCulture, "({0:F2}, {1:F2})", v.x, v.y);

        static void Where(StringBuilder report, VillagerRoutine v)
        {
            var figure = v.GetComponentInChildren<IsoCharacterFigureRenderer>();
            RoutinePlan plan = v.Today;
            NpcActivityDef doing = plan != null ? plan.DoingAt(v.Pose.BlockIndex) : null;
            report.Append(string.Format(CultureInfo.InvariantCulture,
                "  {0}: at {1}, block {2} {3} walking {4}, doing {5}, drawn {6}\n", v.Routine.Id, Fmt(v.transform.position),
                v.Pose.BlockIndex, v.Pose.Activity, v.Pose.Walking, doing != null ? doing.Id : "-",
                figure != null ? figure.DrawnStateKey : "-"));
        }

        static VillagerRoutine Find(string routineId) =>
            Array.Find(Object.FindObjectsByType<VillagerRoutine>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                       x => x.Routine != null && x.Routine.Id == routineId);

        IEnumerator Still(HiddenHarbours.Environment.GameClock clock, string output, string name, Vector2 at, double flow,
                          StringBuilder report)
        {
            clock.SeekTo(flow);
            Time.timeScale = 1f;
            _stage.Camera.transform.position = new Vector3(at.x, at.y, _stage.Camera.transform.position.z);
            yield return new WaitForSecondsRealtime(2f);
            MusicClocks.Current = Elsewhere;
            Time.timeScale = 0f;
            TickLight();
            for (int i = 0; i < 4; i++) yield return null;
            var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(_stage.Capture());
            texture.Apply();
            File.WriteAllBytes(Path.Combine(output, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            report.Append(name).Append(": hour ").Append(clock.HourOfDay.ToString("F3", CultureInfo.InvariantCulture))
                  .Append(" camera ").Append(Fmt(at)).Append('\n');
            Time.timeScale = 1f;
        }

        static void TickLight()
        {
            foreach (var cycle in Object.FindObjectsByType<DayNightController>(FindObjectsSortMode.None))
                typeof(DayNightController).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(cycle, null);
            if (MoodGradeDirector.Instance != null) MoodGradeDirector.Instance.Tick();
        }

        IEnumerator Lens(float widen)
        {
            int referenceHeight = Mathf.RoundToInt(GameLensHalfHeight * 2f * widen * Read<int>("assetsPPU"));
            Write("refResolutionY", referenceHeight);
            Write("refResolutionX", Mathf.RoundToInt(referenceHeight * _stage.Camera.aspect));
            _lens.enabled = true;
            Time.timeScale = 1f;
            yield return null;
            yield return null;
        }

        T Read<T>(string property) => (T)_lens.GetType().GetProperty(property).GetValue(_lens);
        void Write(string property, object value) => _lens.GetType().GetProperty(property).SetValue(_lens, value);

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (!_capturing) yield break;
            Unplate();
            MusicClocks.Current = _previousMusic;
            _previousMusic = null;
            if (_lens != null)
            {
                Write("refResolutionX", _refX);
                Write("refResolutionY", _refY);
                _lens.enabled = _lensEnabled;
                _lens = null;
            }
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            Time.timeScale = 1f;
            LogAssert.ignoreFailingMessages = false;
            ShellRestart.DestroyPersistentCore();
            ShellFlow.Reset();
            GameServices.Save = _previousSave;
            _capturing = false;
            yield return null;
        }
    }
}

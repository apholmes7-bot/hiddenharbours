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
    /// <b>The store's sandwich board, in play.</b> An evidence run only, asked for on the command line with
    /// <c>-storeBoardPlates &lt;dir&gt;</c> and skipped everywhere else (CI has no graphics device). St Peters with the
    /// player outside: the store front at the game lens just before and just after its closing hour (read from the
    /// front's own data), with every front piece's place on the picture written down so the board can be cropped,
    /// and where the storekeeper is standing at each. Nothing on disk changes but the pictures and the report.
    /// </summary>
    public class ZzStoreBoardPlates
    {
        const string Region = "StPeters";
        const string StoreName = "generalStore";
        const string KeeperId = "routine.marguerite_leblanc";
        const float GameLensHalfHeight = 7.03125f;
        const int Day = 1;
        static readonly Vector2 StoreLook = new Vector2(0f, -2.6f);
        static readonly Vector2 PlayerAway = new Vector2(0f, -17f);

        WharfNightStage _stage;
        ISaveService _previousSave;
        IMusicClock _previousMusic;
        bool _capturing;
        Behaviour _lens;
        int _refX, _refY;
        bool _lensEnabled;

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
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        static string Arg(string name)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator TheSandwichBoard_EitherSideOfClosing()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-storeBoardPlates");
            if (output == null) Assert.Ignore("Store board plates are an explicitly requested GPU evidence run.");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            Directory.CreateDirectory(output);
            _capturing = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();

            _stage = new WharfNightStage(Region, "StoreBoardPlates");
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

            GameObject store = GameObject.Find(StoreName);
            Assert.IsNotNull(store, "the store is not standing in the scene");
            Vector2 ground = store.transform.position;
            Time.timeScale = 1f;
            yield return _stage.FrameOn(ground + StoreLook);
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
            Put(player, ground + PlayerAway);

            double perDay = clock.Config.SecondsPerDay;
            IEnvironmentService env = GameServices.Environment;
            var report = new StringBuilder();
            report.Append("store ground point ").Append(Fmt(ground)).Append(", day ").Append(Day)
                  .Append(", world seed ").Append(env != null ? env.WorldSeed.ToString(CultureInfo.InvariantCulture) : "-")
                  .Append(", plate ").Append(_stage.Width).Append('x').Append(_stage.Height).Append('\n');

            // ---- the store front, a few minutes either side of its own closing hour -------------------------
            StoreFront front = store.GetComponentInChildren<StoreFront>(true);
            Assert.IsNotNull(front, "the store has no front");
            float closes = front.Def.ClosesHour;
            report.Append($"front opens {front.Def.OpensHour:F3} closes {closes:F3}\n");
            foreach (float minutes in new[] { -5f, 5f })
            {
                float hour = closes + minutes / 60f;
                string stamp = Stamp(hour);
                yield return Still(clock, output, $"store-front-{stamp}-game-lens", ground + StoreLook,
                                   (Day + hour / 24.0) * perDay, report);
                report.Append($"  displays out {front.DisplaysOut}, shows closed {front.ShowsClosed}, wall shown {front.WallPiecesShown}\n");
                foreach (Transform piece in front.transform)
                {
                    var sr = piece.GetComponent<SpriteRenderer>();
                    Vector3 s = _stage.Camera.WorldToScreenPoint(piece.position);
                    Vector2 size = sr != null && sr.sprite != null ? (Vector2)sr.sprite.bounds.size : Vector2.zero;
                    Vector3 top = _stage.Camera.WorldToScreenPoint(piece.position + new Vector3(0f, size.y, 0f));
                    report.Append(string.Format(CultureInfo.InvariantCulture,
                        "    {0}: active {1}, at {2}, foot on the plate ({3:F1}, {4:F1}) top y {5:F1}, sprite {6}, order {7}\n",
                        piece.name, piece.gameObject.activeInHierarchy, Fmt(piece.position), s.x, _stage.Height - s.y,
                        _stage.Height - top.y, sr != null && sr.sprite != null ? sr.sprite.name : "-",
                        sr != null ? sr.sortingOrder : 0));
                }
                Where(report, stamp, Find(KeeperId), ground);
            }
            File.WriteAllText(Path.Combine(output, "store-board.txt"), report.ToString());
        }

        static string Stamp(float hour)
        {
            int minutes = Mathf.RoundToInt(hour * 60f);
            return $"{minutes / 60}{minutes % 60:00}";
        }

        static void Put(Transform player, Vector2 at)
        {
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) body.position = at;
            player.position = at;
        }

        static string Fmt(Vector2 v) => string.Format(CultureInfo.InvariantCulture, "({0:F2}, {1:F2})", v.x, v.y);

        static void Where(StringBuilder report, string stamp, VillagerRoutine v, Vector2 from)
        {
            if (v == null) return;
            var figure = v.GetComponentInChildren<IsoCharacterFigureRenderer>();
            var sprite = v.GetComponent<SpriteRenderer>();
            RoutinePlan plan = v.Today;
            NpcActivityDef doing = plan != null ? plan.DoingAt(v.Pose.BlockIndex) : null;
            report.Append(string.Format(CultureInfo.InvariantCulture,
                "  {0} {1}: at {2} (from the look {3}), block {4} {5} walking {6}, doing {7}, drawn {8} f{9}, renderer {10}\n",
                stamp, v.Routine.Id, Fmt(v.transform.position), Fmt((Vector2)v.transform.position - from),
                v.Pose.BlockIndex, v.Pose.Activity, v.Pose.Walking, doing != null ? doing.Id : "-",
                figure != null ? figure.DrawnStateKey : "-", figure != null ? figure.DrawnFrame : -1,
                sprite != null && sprite.enabled ? "on" : "off"));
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

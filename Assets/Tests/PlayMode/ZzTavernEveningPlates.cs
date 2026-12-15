using System;
using System.Collections;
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
    /// <b>The tavern's evening people, in play.</b> An evidence run only, asked for on the command line with
    /// <c>-tavernEveningPlates &lt;dir&gt;</c> and skipped everywhere else (CI has no graphics device). St Peters on day
    /// 1 with the player inside the tavern by the street door; the room and the front at 20:40, 21:00 and 21:10, each at
    /// a fixed framing (an offset from the tavern's ground point) at the game lens, so a run before a change and one
    /// after it give pairs. Every evening person's place, block and drawn clip is written down at each hour. Nothing
    /// on disk changes but the pictures and the report.
    /// </summary>
    public class ZzTavernEveningPlates
    {
        const string Region = "StPeters";
        const string BuildingName = "tavern";
        const float GameLensHalfHeight = 7.03125f;

        static readonly float[] Hours = { 20f + 40f / 60f, 21f, 21f + 10f / 60f };
        static readonly Vector2 PlayerStands = new Vector2(2.2f, -2.3f);
        static readonly Vector2 RoomLook = new Vector2(-1.4f, 0.1f);
        static readonly Vector2 FrontLook = new Vector2(-5.0f, -5.5f);

        static readonly string[] People =
        {
            "routine.marguerite_leblanc", "routine.eileen_doiron", "routine.junior_poirier", "routine.basil_samson",
            "routine.aunt_ginny", "routine.rose_macisaac", "routine.bernadette_pitre", "routine.lionel_cormier",
        };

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

        [UnityTest, Timeout(900000)]
        public IEnumerator TheRoomAndTheFront_At2040_2100_2110()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-tavernEveningPlates");
            if (output == null) Assert.Ignore("Tavern evening plates are an explicitly requested GPU evidence run.");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            Directory.CreateDirectory(output);
            _capturing = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();

            _stage = new WharfNightStage(Region, "TavernEveningPlates");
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

            GameObject tavern = GameObject.Find(BuildingName);
            Assert.IsNotNull(tavern, "the tavern is not standing in the scene");
            Vector2 ground = tavern.transform.position;
            Time.timeScale = 1f;
            yield return _stage.FrameOn(ground);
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
            Assert.IsNotNull(player, "no player to stand inside");
            var body = player.GetComponent<Rigidbody2D>();
            Vector2 inside = ground + PlayerStands;
            if (body != null) body.position = inside;
            player.transform.position = inside;

            double perDay = clock.Config.SecondsPerDay;
            var report = new StringBuilder();
            report.Append("tavern ground point ").Append(Fmt(ground)).Append(", day 1, world seed ")
                  .Append(GameServices.Environment != null ? GameServices.Environment.WorldSeed.ToString(CultureInfo.InvariantCulture) : "-")
                  .Append('\n');
            foreach (float hour in Hours)
            {
                double flow = (1.0 + hour / 24.0) * perDay;
                string stamp = Mathf.RoundToInt(hour * 60f) / 60 + "" + (Mathf.RoundToInt(hour * 60f) % 60).ToString("00");
                yield return Still(clock, output, $"room-{stamp}-game-lens", ground + RoomLook, flow, report);
                yield return Still(clock, output, $"front-{stamp}-game-lens", ground + FrontLook, flow, report);
                foreach (string id in People) Where(report, stamp, Find(id), ground);
            }
            File.WriteAllText(Path.Combine(output, "tavern-evening.txt"), report.ToString());
        }

        static string Fmt(Vector2 v) => string.Format(CultureInfo.InvariantCulture, "({0:F2}, {1:F2})", v.x, v.y);

        static void Where(StringBuilder report, string stamp, VillagerRoutine v, Vector2 ground)
        {
            if (v == null) return;
            var figure = v.GetComponentInChildren<IsoCharacterFigureRenderer>();
            var sprite = v.GetComponent<SpriteRenderer>();
            report.Append(string.Format(CultureInfo.InvariantCulture,
                "  {0} {1}: at {2} (from the tavern {3}), drawn {4} f{5}, renderer {6}\n",
                stamp, v.Routine.Id, Fmt(v.transform.position), Fmt((Vector2)v.transform.position - ground),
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

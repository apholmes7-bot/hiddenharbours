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
    /// Evidence plates for the storekeeper's acted closing and opening: the clock runs at game speed and a frame is
    /// taken every half real second across the work, at the game's zoom and closer. GPU and explicit request only
    /// (<c>-storeGoodsPlates &lt;folder&gt;</c>); ignored otherwise. Also writes, per frame, where each good is (on its
    /// place, in her hands, gone) and her clip.
    /// </summary>
    public class StoreGoodsPlatePlayTests
    {
        const string Region = "StPeters";
        const string KeeperId = "routine.marguerite_leblanc";
        const string BuildingName = "generalStore";
        const float GameLensHalfHeight = 7.03125f;
        const float Interval = 0.5f;
        static readonly Vector2 Look = new Vector2(-0.6f, -4.6f);
        static readonly string[] Goods = { "front.buoy_rack", "front.potato_crate", "front.bucket_stand" };

        WharfNightStage _stage;
        ISaveService _previousSave;
        IMusicClock _previousMusic;
        bool _loaded;
        Behaviour _lens;
        int _refX, _refY;
        bool _lensEnabled;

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

        static HiddenHarbours.Environment.GameClock Clock()
        {
            var clock = GameServices.Clock as HiddenHarbours.Environment.GameClock;
            if (clock == null) clock = Object.FindAnyObjectByType<HiddenHarbours.Environment.GameClock>();
            Assert.IsNotNull(clock, "no game clock in the region");
            return clock;
        }

        static StoreFront FrontOf(GameObject store)
        {
            // St Peters also dresses the tavern with a StoreFront. Only the general store owns these goods.
            var front = store.GetComponentInChildren<StoreFront>(true);
            Assert.IsNotNull(front, "the general store has no front");
            return front;
        }

        static VillagerRoutine Keeper()
        {
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsInactive.Include))
                if (v.Routine != null && v.Routine.Id == KeeperId && !v.IsVisitor) return v;
            return null;
        }

        /// <summary>No graphics needed: in the loaded region, each good is on its place while she tidies, in her hands
        /// (beside her) while she carries it, and gone once she has set it inside the door.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator InTheRegion_EachGoodIsOnItsPlace_ThenInHerHands_ThenGone()
        {
            _loaded = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();
            _stage = new WharfNightStage(Region, "StoreGoodsInRegion");
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>()) opening.enabled = false;
            var clock = Clock();
            GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            clock.IsPaused = true;
            clock.IsHeld = false;
            _previousMusic = MusicClocks.Current;
            GameObject store = GameObject.Find(BuildingName);
            Assert.IsNotNull(store);
            Transform player = GameServices.PlayerTransform;
            if (player != null) player.position = (Vector2)store.transform.position + Look + new Vector2(6f, -4f);

            VillagerRoutine keeper = Keeper();
            Assert.IsNotNull(keeper);
            yield return Seek(2, 12f);
            RoutinePlan plan = keeper.Today;
            float perHour = clock.Config.SecondsPerDay / 24f;
            int close = -1;
            for (int b = 0; b < plan.BlockCount; b++)
                if (plan.DoingAt(b) is NpcChoreographyActivityDef c && !c.TurnsToOpen) close = b;
            Assert.That(close, Is.GreaterThanOrEqualTo(0));
            var acted = (NpcChoreographyActivityDef)plan.DoingAt(close);
            NpcChoreographyActivityDef.Window(plan, close, 0f, perHour, out _, out double window);
            float arrive = plan.ArrivalHour(close, perHour);
            StoreFront front = FrontOf(store);
            foreach (string g in Goods)
            {
                double inHands = -1d, gone = -1d;
                for (double t = 0d; t < window; t += 0.05d)
                {
                    ChoreoPieceWhere w = acted.PieceAt(g, t, window, plan.WalkSpeedMetresPerSecond, out _);
                    if (w == ChoreoPieceWhere.InHands && inHands < 0d) inHands = t;
                    if (w == ChoreoPieceWhere.Gone) { gone = t; break; }
                }
                Assert.That(inHands, Is.GreaterThan(0d), g);
                Transform piece = front.transform.Find(g);
                Assert.IsNotNull(piece, g);
                Vector3 home = piece.localPosition;

                yield return Seek(2, arrive + (float)((inHands - 2d) / perHour));
                Assert.That(piece.gameObject.activeSelf, Is.True, g + " is out before she lifts it");
                Assert.That(Vector3.Distance(piece.localPosition, home), Is.LessThan(0.01f), g + " is on its place");

                yield return Seek(2, arrive + (float)((inHands + 0.6d) / perHour));
                Assert.That(piece.gameObject.activeSelf, Is.True, g + " is in her hands, drawn");
                float apart = Vector2.Distance(piece.position, keeper.transform.position);
                Assert.That(apart, Is.LessThan(1f), $"{g} is with her ({apart:0.00} m)");

                yield return Seek(2, arrive + (float)((gone + 0.3d) / perHour));
                Assert.That(piece.gameObject.activeSelf, Is.False, g + " is gone in through the door");
            }
            yield return Seek(2, plan.DepartureHours[close + 1] + 0.3f);
            foreach (string g in Goods)
                Assert.That(front.transform.Find(g).gameObject.activeSelf, Is.False, g + " stays in for the night");
            yield return Seek(3, 12f);
            foreach (string g in Goods)
                Assert.That(front.transform.Find(g).gameObject.activeSelf, Is.True, g + " is out again by noon");
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator Plates_TheStoreClosesAndOpens_AtGameSpeed()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-storeGoodsPlates");
            if (output == null) Assert.Ignore("The store goods plates are an explicitly requested GPU evidence run.");
            Directory.CreateDirectory(output);

            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            _loaded = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();
            _stage = new WharfNightStage(Region, "StoreGoodsPlates");
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>()) opening.enabled = false;
            var clock = Clock();
            GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            clock.IsPaused = true;
            clock.IsHeld = false;
            _previousMusic = MusicClocks.Current;

            GameObject store = GameObject.Find(BuildingName);
            Assert.IsNotNull(store, "the store is not standing in the scene");
            StoreFront front = FrontOf(store);
            Vector2 at = (Vector2)store.transform.position + Look;
            Transform player = GameServices.PlayerTransform;
            if (player != null)
            {
                var body = player.GetComponent<Rigidbody2D>();
                Vector2 stand = at + new Vector2(6f, -4f);
                if (body != null) body.position = stand;
                player.position = stand;
            }
            Time.timeScale = 1f;
            yield return _stage.FrameOn(at);
            var follow = Object.FindAnyObjectByType<CameraFollow>();
            if (follow != null) follow.enabled = false;
            _lens = _stage.Camera.GetComponent("PixelPerfectCamera") as Behaviour;
            Assert.IsNotNull(_lens);
            _refX = Read<int>("refResolutionX");
            _refY = Read<int>("refResolutionY");
            _lensEnabled = _lens.enabled;

            VillagerRoutine keeper = Keeper();
            Assert.IsNotNull(keeper, "Marguerite has no figure in St Peters");
            var report = new StringBuilder();

            // Seek to a day first so her plan is today's, then read the hours from it.
            yield return Seek(2, 12f);
            RoutinePlan plan = keeper.Today;
            float perHour = clock.Config.SecondsPerDay / 24f;
            int close = -1, open = -1;
            for (int b = 0; b < plan.BlockCount; b++)
                if (plan.DoingAt(b) is NpcChoreographyActivityDef c && c.StoreFrontId == "storefront.st_peters_general")
                {
                    if (c.TurnsToOpen) open = b; else close = b;
                }
            Assert.That(close, Is.GreaterThanOrEqualTo(0));
            Assert.That(open, Is.GreaterThanOrEqualTo(0));
            float closeTurn = TurnHour(plan, close, perHour);
            float leave = plan.DepartureHours[close + 1];
            float openArrive = plan.ArrivalHour(open, perHour);
            float openLeave = plan.DepartureHours[open + 1];
            report.AppendFormat(CultureInfo.InvariantCulture,
                "close block {0}: arrive {1:F3}, board CLOSED {2:F3}, leaves {3:F3}; open block {4}: arrive {5:F3}, board OPEN {6:F3}, leaves {7:F3}\n",
                close, plan.ArrivalHour(close, perHour), closeTurn, leave, open, openArrive, TurnHour(plan, open, perHour), openLeave);

            // Evening: from 10 real seconds before the board (she is tidying) to 4 after she leaves.
            float from = closeTurn - 10f / perHour, until = leave + 4f / perHour;
            yield return Lens(1f);
            yield return Run(output, "close-game", 2, from, until, at, keeper, front, report);
            yield return Lens(0.5f);
            yield return Run(output, "close-near", 3, from, until, at, keeper, front, report);
            // Morning: from her arrival to her leaving for the counter.
            yield return Lens(1f);
            yield return Run(output, "open-game", 4, openArrive - 2f / perHour, openLeave + 2f / perHour, at, keeper, front, report);
            yield return Lens(0.5f);
            yield return Run(output, "open-near", 5, openArrive - 2f / perHour, openLeave + 2f / perHour, at, keeper, front, report);
            // Before the board: the old dead standing at 14:30-17:30 is the counter now.
            yield return Lens(1f);
            yield return Run(output, "counter-1600", 6, 16f, 16f + 12f / perHour, at, keeper, front, report);
            File.WriteAllText(Path.Combine(output, "store-goods-frames.txt"), report.ToString());
        }

        static float TurnHour(RoutinePlan plan, int block, float perHour)
        {
            var c = (NpcChoreographyActivityDef)plan.DoingAt(block);
            NpcChoreographyActivityDef.Window(plan, block, 0f, perHour, out _, out double window);
            double after = c.TurnSecondsAfterArrival(window, plan.WalkSpeedMetresPerSecond);
            return plan.ArrivalHour(block, perHour) + (float)(after / perHour);
        }

        IEnumerator Seek(int day, float hour)
        {
            var clock = Clock();
            clock.IsPaused = true;
            clock.SeekTo((day + hour / 24.0) * clock.Config.SecondsPerDay);
            Time.timeScale = 1f;
            for (int i = 0; i < 12; i++) yield return null;
            yield return new WaitForSecondsRealtime(0.6f);
        }

        IEnumerator Run(string output, string name, int day, float from, float until, Vector2 at, VillagerRoutine keeper,
                        StoreFront front, StringBuilder report)
        {
            _stage.Camera.transform.position = new Vector3(at.x, at.y, _stage.Camera.transform.position.z);
            string folder = Path.Combine(output, name);
            Directory.CreateDirectory(folder);
            yield return Seek(day, from);
            var clock = Clock();
            double start = (day + from / 24.0) * clock.Config.SecondsPerDay;
            double end = (day + until / 24.0) * clock.Config.SecondsPerDay;
            clock.IsPaused = false;
            int frame = 0;
            report.Append("== ").Append(name).Append('\n');
            for (double t = start; t <= end; t += Interval)
            {
                // Game speed: the clock runs on its own; each frame waits for its moment, and the clock is never
                // pushed (a slow capture only delays the next one).
                while (clock.TotalSeconds < t) yield return null;
                TickLight();
                yield return null;
                var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
                texture.LoadRawTextureData(_stage.Capture());
                texture.Apply();
                File.WriteAllBytes(Path.Combine(folder, $"{frame:000}.png"), texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                report.AppendFormat(CultureInfo.InvariantCulture, "{0} {1:000} {2:F4} pos ({3:F2},{4:F2}) walk {5} block {6} goods",
                                    name, frame, clock.HourOfDay, keeper.transform.position.x, keeper.transform.position.y,
                                    keeper.Pose.Walking, keeper.Pose.BlockIndex);
                if (front != null)
                    foreach (string g in Goods)
                    {
                        Transform piece = front.transform.Find(g);
                        report.Append(' ').Append(g.Substring(6)).Append('=')
                              .Append(piece == null ? "-" : piece.gameObject.activeSelf ? (front.IsActed(g) ? "acted" : "on") : "off");
                        if (piece != null && piece.gameObject.activeSelf)
                            report.AppendFormat(CultureInfo.InvariantCulture, "@({0:F2},{1:F2})", piece.position.x, piece.position.y);
                    }
                report.Append('\n');
                frame++;
            }
            clock.IsPaused = true;
        }

        static void TickLight()
        {
            foreach (var cycle in Object.FindObjectsByType<DayNightController>())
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
            if (!_loaded) yield break;
            MusicClocks.Current = _previousMusic;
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
            _loaded = false;
            yield return null;
        }
    }
}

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
    /// <b>Nine Mile Creek comes over for the music.</b> St Peters is loaded on its own (the creek's scene is not):
    /// Bernadette Pitre and Lionel Cormier must still be drawn in the tavern at 22:00, from their own routines and
    /// builds, by the visitor director; at noon they are at their counters at home, so St Peters has them pooled and
    /// hidden. One figure each, joined to the region's interactor so they can be talked to.
    ///
    /// <para>The plates are an evidence run only, asked for with <c>-visitorPlates &lt;dir&gt;</c> (they need a GPU):
    /// the room at the game lens at 22:00 with the band and the visitors, the visitors close, and the creek's two
    /// warehouses at noon and at 22:00 from inside, the counters kept and then empty.</para>
    /// </summary>
    public class VillagersVisitPlayTests
    {
        const string Region = "StPeters";
        const string Creek = "NineMileCreek";
        const string BuildingName = "tavern";
        const float GameLensHalfHeight = 7.03125f;
        const float CloseLens = 0.5f;
        const float CloseLookLift = 0.55f;
        const float MusicHour = 22f, NoonHour = 12f;
        static readonly Vector2 TaproomLook = new Vector2(-1.4f, 0.1f);
        /// <summary>Inside by the street door, out of the floor's way (the band plates' own spot).</summary>
        static readonly Vector2 PlayerStands = new Vector2(2.2f, -2.3f);
        /// <summary>How near a visitor must stand to the tavern station their block names, metres (a stool or a
        /// bar place is measured from it).</summary>
        const float AtTheirPlace = 1.5f;
        static readonly (string routine, string npc)[] Visitors =
        {
            ("routine.bernadette_pitre", "npc.bernadette_pitre"),
            ("routine.lionel_cormier", "npc.lionel_cormier"),
        };

        WharfNightStage _stage;
        ISaveService _previousSave;
        IMusicClock _previousMusic;
        bool _loaded;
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

        // ---- the region, the clock, the player -------------------------------------------------------------

        IEnumerator LoadRegion(string scene, string tag)
        {
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            _loaded = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();
            _stage = new WharfNightStage(scene, tag);
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>())
                opening.enabled = false;
            var clock = Clock();
            GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            clock.IsPaused = true;
            clock.IsHeld = false;
            _previousMusic = MusicClocks.Current;
            MusicClocks.Current = Elsewhere;
        }

        static HiddenHarbours.Environment.GameClock Clock()
        {
            var clock = GameServices.Clock as HiddenHarbours.Environment.GameClock;
            if (clock == null) clock = Object.FindAnyObjectByType<HiddenHarbours.Environment.GameClock>();
            Assert.IsNotNull(clock, "no game clock in the region");
            return clock;
        }

        static void StandPlayer(Vector2 at)
        {
            Transform player = GameServices.PlayerTransform;
            Assert.IsNotNull(player, "no player to stand inside");
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) body.position = at;
            player.transform.position = at;
        }

        static IEnumerator At(float hour, bool still = false)
        {
            var clock = Clock();
            clock.SeekTo((1.0 + hour / 24.0) * clock.Config.SecondsPerDay);
            Time.timeScale = 1f;
            for (int i = 0; i < 12; i++) yield return null;
            yield return new WaitForSecondsRealtime(0.6f);   // past the quarter-second shelter read, twice
            if (still) Time.timeScale = 0f;
        }

        static VillagerRoutine VisitorOf(string routineId)
        {
            VillagerRoutine found = null;
            int copies = 0;
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsInactive.Include))
            {
                if (v.Routine == null || v.Routine.Id != routineId) continue;
                copies++;
                found = v;
            }
            Assert.That(copies, Is.EqualTo(1), $"{routineId}: one figure in the loaded world, never two");
            return found;
        }

        static bool Drawn(VillagerRoutine v)
        {
            var sr = v.GetComponent<SpriteRenderer>();
            var talk = v.GetComponent<Interactable>();
            return v.isActiveAndEnabled && sr != null && sr.enabled && talk != null && talk.enabled;
        }

        static Vector2 StationPosition(string stationId, NpcActivityDef doing = null)
        {
            foreach (RoutineStations t in Object.FindObjectsByType<RoutineStations>())
                if (t.TryFind(stationId, out RoutineStationEntry s))
                    // A spot measured from the station (a dance spot on the floor) is the place she stands.
                    return doing != null && doing.TryPlaceAt(in s, out Vector2 spot, out _) ? spot : s.Position;
            Assert.Fail("no loaded table declares " + stationId);
            return default;
        }

        /// <summary>What the villager's routine has her doing at <paramref name="hour"/> (its base day).</summary>
        static NpcActivityDef DoingAt(VillagerRoutine v, float hour)
        {
            RoutineEntry[] e = v.Routine.Entries;
            var hours = new float[e.Length];
            for (int i = 0; i < e.Length; i++) hours[i] = e[i].StartHour;
            return e[RoutineSchedule.BlockIndexAt(hour, hours)].Doing;
        }

        // ---- the presence test (no graphics needed) --------------------------------------------------------

        [UnityTest, Timeout(600000)]
        public IEnumerator TheCreeksVisitors_AreInTheTavernAt2200_AndNotAt1200()
        {
            yield return LoadRegion(Region, "VillagersVisit");
            GameObject tavern = GameObject.Find(BuildingName);
            Assert.IsNotNull(tavern, "the tavern is not standing in the scene");
            Vector2 ground = tavern.transform.position;
            StandPlayer(ground + PlayerStands);

            yield return At(NoonHour);
            foreach ((string routine, string npc) in Visitors)
            {
                VillagerRoutine v = VisitorOf(routine);
                Assert.That(v.IsVisitor, Is.True, routine + " is drawn in St Peters by the visitor director");
                Assert.That(v.RegionHere, Is.EqualTo("region.st_peters"));
                Assert.That(v.gameObject.name, Is.EqualTo(RegionVisitorsDirector.VisitorPrefix + npc));
                Assert.That(Drawn(v), Is.False, routine + " is drawn in St Peters at noon, while at work at home");
                Assert.That(v.Whereabouts.RegionId, Is.EqualTo("region.nine_mile_creek"), routine + " at noon");
            }
            WorldInteractor interactor = Object.FindAnyObjectByType<WorldInteractor>();
            Assert.IsNotNull(interactor);
            Assert.That(interactor.VisitorCount, Is.EqualTo(Visitors.Length), "the visitors can be talked to");

            yield return At(MusicHour);
            foreach ((string routine, _) in Visitors)
            {
                VillagerRoutine v = VisitorOf(routine);
                Assert.That(v.Whereabouts.RegionId, Is.EqualTo("region.st_peters"), routine + " at 22:00");
                Assert.That(v.Whereabouts.InTransit, Is.False);
                Assert.That(Drawn(v), Is.True, routine + " is not drawn in the tavern at 22:00");
                NpcActivityDef doing = DoingAt(v, MusicHour);
                Vector2 place = StationPosition(v.Whereabouts.StationId, doing);
                // A dancer travels round the floor while the band plays: her place is the circuit's, at this hour.
                if (doing is NpcDanceActivityDef dance && GameServices.Clock != null &&
                    dance.TryTravelAt(GameServices.Clock.HourOfDay, GameServices.SecondsPerDay / RoutineSchedule.HoursPerDay,
                                      1f, 1f, IsoGround.GroundDepthScale, out Vector2 travelled, out _))
                    place += travelled - dance.OffsetFromStation;
                float off = Vector2.Distance(v.transform.position, place);
                Assert.That(off, Is.LessThan(AtTheirPlace),
                            $"{routine} stands {off:0.00} m from {v.Whereabouts.StationId}");
                Assert.That(v.Pose.Walking, Is.False, routine + " is still walking in at 22:00");
            }

            // And the same day can be asked again: back at noon they are gone from the room.
            yield return At(NoonHour);
            foreach ((string routine, _) in Visitors)
                Assert.That(Drawn(VisitorOf(routine)), Is.False, routine + " at noon again");
        }

        // ---- the plates (a GPU and an explicit request) ----------------------------------------------------

        [UnityTest, Timeout(900000)]
        public IEnumerator Plates_TheTavernAt2200_WithTheBandAndTheVisitors()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-visitorPlates");
            if (output == null) Assert.Ignore("Visitor plates are an explicitly requested GPU evidence run.");
            Directory.CreateDirectory(output);

            yield return LoadRegion(Region, "VillagersVisitPlates");
            GameObject tavern = GameObject.Find(BuildingName);
            Assert.IsNotNull(tavern);
            Vector2 ground = tavern.transform.position;
            Time.timeScale = 1f;
            yield return _stage.FrameOn(ground);
            yield return TakeTheLens();
            StandPlayer(ground + PlayerStands);

            var report = new StringBuilder();
            yield return Lens(1f);
            yield return Still(output, "1-tavern-whole-room-2200-with-visitors", ground + TaproomLook, MusicHour, report);
            Report(report);
            yield return Still(output, "1b-tavern-whole-room-1200-no-visitors", ground + TaproomLook, NoonHour, report);
            Report(report);

            yield return At(MusicHour);
            Vector2 between = ((Vector2)VisitorOf(Visitors[0].routine).transform.position +
                               (Vector2)VisitorOf(Visitors[1].routine).transform.position) * 0.5f;
            yield return Lens(CloseLens);
            yield return Still(output, "2-visitors-close-2200", between + Vector2.up * CloseLookLift, MusicHour, report);
            Report(report);
            File.WriteAllText(Path.Combine(output, "visitors.txt"), report.ToString());
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Plates_NineMileCreekAt2200_TheirCountersAreEmpty()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-visitorPlates");
            if (output == null) Assert.Ignore("Visitor plates are an explicitly requested GPU evidence run.");
            Directory.CreateDirectory(output);

            yield return LoadRegion(Creek, "VillagersVisitCreekPlates");
            var report = new StringBuilder();
            int n = 0;
            foreach ((string routine, string npc) in Visitors)
            {
                n++;
                yield return At(NoonHour);
                VillagerRoutine v = VisitorOf(routine);
                Assert.That(v.IsVisitor, Is.False, routine + " is the creek's own figure here");
                Vector2 counter = v.transform.position;
                if (n == 1)
                {
                    Time.timeScale = 1f;
                    yield return _stage.FrameOn(counter);
                    yield return TakeTheLens();
                    yield return Lens(1f);
                }
                // In front of the counter, inside the warehouse, so its people are drawn (a creek loaded on its own
                // may have no player: then the shelter reads as if he were outdoors).
                if (GameServices.PlayerTransform != null) StandPlayer(counter + new Vector2(0f, -1.4f));
                string who = npc.Substring("npc.".Length);
                yield return Still(output, $"3-{who}-counter-1200", counter + Vector2.up * CloseLookLift, NoonHour, report);
                Assert.That(v.Whereabouts.RegionId, Is.EqualTo("region.nine_mile_creek"), routine + " at noon");
                report.Append(Line(v));   // drawn or not at noon depends on the warehouse roof and where he stands
                yield return Still(output, $"3-{who}-counter-2200-away", counter + Vector2.up * CloseLookLift, MusicHour, report);
                Assert.That(Drawn(v), Is.False, routine + " is drawn at home at 22:00 while at the tavern");
                Assert.That(v.Whereabouts.RegionId, Is.EqualTo("region.st_peters"), routine);
                report.Append(Line(v));
            }
            File.WriteAllText(Path.Combine(output, "creek.txt"), report.ToString());
        }

        static string Line(VillagerRoutine v) => string.Format(CultureInfo.InvariantCulture,
            "  {0} visitor {1} drawn {2} at ({3:F2}, {4:F2}) region {5} kind {6} station {7} walking {8}\n",
            v.Routine.Id, v.IsVisitor, Drawn(v), v.transform.position.x, v.transform.position.y,
            v.Whereabouts.RegionId, v.Whereabouts.Kind, v.Whereabouts.StationId, v.Pose.Walking);

        static void Report(StringBuilder report)
        {
            foreach ((string routine, _) in Visitors) report.Append(Line(VisitorOf(routine)));
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>())
            {
                if (v.Routine == null || v.IsVisitor || !Drawn(v)) continue;
                if (Array.Exists(v.Routine.Entries, e => e.StationId != null && e.StationId.Contains("tavern")))
                    report.Append("  (islander) ").Append(Line(v).TrimStart());
            }
        }

        IEnumerator TakeTheLens()
        {
            var follow = Object.FindAnyObjectByType<CameraFollow>();
            if (follow != null) follow.enabled = false;
            _lens = _stage.Camera.GetComponent("PixelPerfectCamera") as Behaviour;
            Assert.IsNotNull(_lens);
            _refX = Read<int>("refResolutionX");
            _refY = Read<int>("refResolutionY");
            _lensEnabled = _lens.enabled;
            yield return null;
        }

        IEnumerator Still(string output, string name, Vector2 at, float hour, StringBuilder report)
        {
            _stage.Camera.transform.position = new Vector3(at.x, at.y, _stage.Camera.transform.position.z);
            yield return At(hour);
            yield return new WaitForSecondsRealtime(1.4f);   // the lamps look at the clock once a real second
            MusicClocks.Current = Elsewhere;
            Time.timeScale = 0f;
            TickLight();
            for (int i = 0; i < 4; i++) yield return null;
            var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(_stage.Capture());
            texture.Apply();
            File.WriteAllBytes(Path.Combine(output, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            report.Append(name).Append(": hour ").Append(Clock().HourOfDay.ToString("F3", CultureInfo.InvariantCulture)).Append('\n');
            Time.timeScale = 1f;
        }

        static void TickLight()
        {
            foreach (var cycle in Object.FindObjectsByType<DayNightController>())
                typeof(DayNightController).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(cycle, null);
            if (MoodGradeDirector.Instance != null) MoodGradeDirector.Instance.Tick();
        }

        IEnumerator Lens(float widen)
        {
            // Only the reference resolution: the crop stays None, as the game camera ships.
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
            _loaded = false;
            yield return null;
        }
    }
}

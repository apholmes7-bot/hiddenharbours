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
    /// <b>Junior Poirier's Wednesday, in the real St Peters.</b> On his creek day (Wednesday, day 2 of the clock) he is
    /// away over the bar in the late morning, so St Peters does not draw him then; at 22:00 he is on the tavern stage on
    /// his own guitar spot, standing still, exactly as on an ordinary night (Tuesday, day 1).
    ///
    /// <para>The plates are an evidence run only, asked for with <c>-juniorPlates &lt;dir&gt;</c> (they need a GPU):
    /// the tavern at 22:00 on Wednesday and on Tuesday, the head of the flats at 10:45 on both days, and Nine Mile
    /// Creek's fuel stop at 10:45 on Wednesday.</para>
    /// </summary>
    public class JuniorCreekDaysPlayTests
    {
        const string Region = "StPeters";
        const string Creek = "NineMileCreek";
        const string BuildingName = "tavern";
        const string JuniorId = "routine.junior_poirier";
        const string FlatsHead = "station.st_peters.flats_head";
        const string FuelStop = "station.nine_mile_creek.fuel_stop";
        const string StPetersId = "region.st_peters";
        const string NmcId = "region.nine_mile_creek";
        const float GameLensHalfHeight = 7.03125f;
        const float BandEveningHour = 22f, CreekMorningHour = 10.75f;
        const int Tuesday = (int)Weekday.Tuesday, Wednesday = (int)Weekday.Wednesday;
        static readonly Vector2 TaproomLook = new Vector2(-1.4f, 0.1f);
        static readonly Vector2 PlayerStands = new Vector2(2.2f, -2.3f);
        /// <summary>How near he must stand to his guitar spot, metres: the figure's own arrival snap.</summary>
        const float OnHisSpot = 0.15f;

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
            if (player == null) return;
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) body.position = at;
            player.transform.position = at;
        }

        static IEnumerator At(int day, float hour)
        {
            var clock = Clock();
            clock.SeekTo((day + hour / 24.0) * clock.Config.SecondsPerDay);
            Time.timeScale = 1f;
            for (int i = 0; i < 12; i++) yield return null;
            yield return new WaitForSecondsRealtime(0.6f);   // past the quarter-second shelter read, twice
        }

        /// <summary>His own figure in the loaded scene (never a visitor copy).</summary>
        static VillagerRoutine Junior()
        {
            VillagerRoutine found = null;
            int copies = 0;
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsInactive.Include))
            {
                if (v.Routine == null || v.Routine.Id != JuniorId) continue;
                copies++;
                found = v;
            }
            Assert.That(copies, Is.LessThanOrEqualTo(1), "two figures of Junior in the loaded world");
            return found;
        }

        static bool Drawn(VillagerRoutine v)
        {
            if (v == null) return false;
            var sr = v.GetComponent<SpriteRenderer>();
            var talk = v.GetComponent<Interactable>();
            return v.isActiveAndEnabled && sr != null && sr.enabled && talk != null && talk.enabled;
        }

        static bool TryStation(string stationId, out RoutineStationEntry station)
        {
            foreach (RoutineStations t in Object.FindObjectsByType<RoutineStations>(FindObjectsInactive.Include))
                if (t.TryFind(stationId, out station)) return true;
            station = default;
            return false;
        }

        /// <summary>The band's guitar spot: the band's station plus the guitar part's offset.</summary>
        static Vector2 GuitarSpot(VillagerRoutine v, int day)
        {
            RoutineEntry[] e = RoutineLegs.EntriesFor(v.Routine, day, 7, out _);
            foreach (RoutineEntry x in e)
                if (x.Doing is NpcBandActivityDef part)
                {
                    Assert.That(TryStation(x.StationId, out RoutineStationEntry s), Is.True, x.StationId);
                    Assert.That(part.TryPlaceAt(in s, out Vector2 spot, out _), Is.True);
                    return spot;
                }
            Assert.Fail("no band block on day " + day);
            return default;
        }

        // ---- the presence test (no graphics needed) --------------------------------------------------------

        [UnityTest, Timeout(600000)]
        public IEnumerator OnHisCreekDay_HeIsAwayInTheMorning_AndOnHisGuitarSpotAt2200()
        {
            yield return LoadRegion(Region, "JuniorCreekDays");
            GameObject tavern = GameObject.Find(BuildingName);
            Assert.IsNotNull(tavern, "the tavern is not standing in the scene");
            StandPlayer((Vector2)tavern.transform.position + PlayerStands);

            yield return At(Wednesday, CreekMorningHour);
            VillagerRoutine v = Junior();
            Assert.IsNotNull(v, "Junior has no figure in St Peters");
            Assert.That(v.IsVisitor, Is.False);
            Assert.That(v.Whereabouts.RegionId, Is.EqualTo(NmcId), "Wednesday 10:45: not at the creek");
            Assert.That(Drawn(v), Is.False, "Wednesday 10:45: drawn in St Peters while at the creek");

            foreach (int day in new[] { Tuesday, Wednesday })
            {
                yield return At(day, BandEveningHour);
                string who = $"{(Weekday)day} 22:00";
                Assert.That(v.Whereabouts.RegionId, Is.EqualTo(StPetersId), who);
                Assert.That(Drawn(v), Is.True, who + ": the guitarist is not drawn");
                Assert.That(v.Pose.Walking, Is.False, who + ": still walking");
                float off = Vector2.Distance(v.transform.position, GuitarSpot(v, day));
                Assert.That(off, Is.LessThan(OnHisSpot), $"{who}: {off:0.00} m off his guitar spot");
            }
        }

        // ---- the plates (a GPU and an explicit request) ----------------------------------------------------

        [UnityTest, Timeout(900000)]
        public IEnumerator Plates_TheTavernAt2200_AndTheFlatsAt1045_TuesdayAndWednesday()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-juniorPlates");
            if (output == null) Assert.Ignore("Junior's plates are an explicitly requested GPU evidence run.");
            Directory.CreateDirectory(output);

            yield return LoadRegion(Region, "JuniorCreekDaysPlates");
            GameObject tavern = GameObject.Find(BuildingName);
            Assert.IsNotNull(tavern);
            Vector2 ground = tavern.transform.position;
            Time.timeScale = 1f;
            yield return _stage.FrameOn(ground);
            yield return TakeTheLens();
            yield return Lens(1f);
            var report = new StringBuilder();

            StandPlayer(ground + PlayerStands);
            yield return Still(output, "1-tavern-wednesday-2200-band", ground + TaproomLook, Wednesday, BandEveningHour, report);
            yield return Still(output, "1b-tavern-tuesday-2200-band", ground + TaproomLook, Tuesday, BandEveningHour, report);

            Assert.That(TryStation(FlatsHead, out RoutineStationEntry flats), Is.True, FlatsHead);
            StandPlayer(flats.Position + new Vector2(3f, -3f));
            yield return Still(output, "2-flats-head-wednesday-1045-away", flats.Position, Wednesday, CreekMorningHour, report);
            yield return Still(output, "2b-flats-head-tuesday-1045-digging", flats.Position, Tuesday, CreekMorningHour, report);
            File.WriteAllText(Path.Combine(output, "junior-stpeters.txt"), report.ToString());
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Plates_NineMileCreekFuelStopAt1045_Wednesday()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-juniorPlates");
            if (output == null) Assert.Ignore("Junior's plates are an explicitly requested GPU evidence run.");
            Directory.CreateDirectory(output);

            yield return LoadRegion(Creek, "JuniorCreekDaysCreekPlates");
            Assert.That(TryStation(FuelStop, out RoutineStationEntry fuel), Is.True, FuelStop);
            Time.timeScale = 1f;
            yield return _stage.FrameOn(fuel.Position);
            yield return TakeTheLens();
            yield return Lens(1f);
            var report = new StringBuilder();
            StandPlayer(fuel.Position + new Vector2(3f, -3f));
            yield return Still(output, "3-creek-fuel-stop-wednesday-1045", fuel.Position, Wednesday, CreekMorningHour, report);
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsInactive.Include))
                report.Append("  ").Append(v.name).Append(" routine ").Append(v.Routine != null ? v.Routine.Id : "-")
                      .Append(" visitor ").Append(v.IsVisitor).Append(" drawn ").Append(Drawn(v)).Append('\n');
            File.WriteAllText(Path.Combine(output, "junior-creek.txt"), report.ToString());
        }

        static string Line(VillagerRoutine v) => v == null
            ? "  junior: no figure in this scene\n"
            : string.Format(CultureInfo.InvariantCulture,
                "  junior drawn {0} at ({1:F2}, {2:F2}) region {3} kind {4} station {5} walking {6}\n",
                Drawn(v), v.transform.position.x, v.transform.position.y, v.Whereabouts.RegionId, v.Whereabouts.Kind,
                v.Whereabouts.StationId, v.Pose.Walking);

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

        IEnumerator Still(string output, string name, Vector2 at, int day, float hour, StringBuilder report)
        {
            _stage.Camera.transform.position = new Vector3(at.x, at.y, _stage.Camera.transform.position.z);
            yield return At(day, hour);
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
            report.Append(name).Append(": day ").Append(Clock().DayIndex).Append(" hour ")
                  .Append(Clock().HourOfDay.ToString("F3", CultureInfo.InvariantCulture)).Append('\n')
                  .Append(Line(Junior()));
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

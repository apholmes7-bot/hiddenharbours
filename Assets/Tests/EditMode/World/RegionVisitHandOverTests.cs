using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.World.EditMode
{
    /// <summary>
    /// <b>Both regions at once: the two figures of one visitor, as DRAWN.</b> <see cref="RegionVisitTests"/> holds the
    /// pure presence answer; this holds what the two real <see cref="VillagerRoutine"/> figures of the same person
    /// (the creek's own, and the St Peters visitor) do with it when both are live together, frame by frame across
    /// the evening and both hand-overs (creek to island at the visit, island to creek at the boat home): never both
    /// drawn, neither drawn only while in transit, and each drawn exactly while the resolver puts the person in its
    /// region. Also: a region toggled off and on again (the game's own travel) re-plans to the same answer; the
    /// director seats one figure per person per scene however often it is asked, and never one in the home region;
    /// and the places the visitors take in the tavern are named by nobody else.
    ///
    /// <para>Headless: the shipped routine and passage assets, station tables with the stations they name, and a
    /// clock that is just a number. Each figure's <c>Update</c> is called directly, with its quarter-second shelter
    /// read already due (as it is on any frame a quarter second after the last).</para>
    /// </summary>
    public class RegionVisitHandOverTests
    {
        const string BernadettePath = "Assets/_Project/Data/Routines/BernadettePitreRoutine.asset";
        const string LionelPath = "Assets/_Project/Data/Routines/LionelCormierRoutine.asset";
        const string StPeters = "region.st_peters";
        const string Nmc = "region.nine_mile_creek";
        const int DaysPerWeek = 7;
        static readonly int[] Seeds = { 1, 20261213, 987654321 };
        /// <summary>A quarter of a game minute, in hours: the step the evening is walked at.</summary>
        const double Step = 0.25 / 60d;

        static float SecondsPerGameHour => GameConfig.DefaultSecondsPerDay / RoutineSchedule.HoursPerDay;

        sealed class DrivenClock : IGameClock
        {
            public double Hours;
            public double TotalSeconds => Hours * SecondsPerGameHour;
            public GameTime Now => new GameTime(TotalSeconds);
            public Season Season => Season.EarlySpring;
            public int Year => 1;
            public int DayIndex => (int)System.Math.Floor(Hours / 24d);
            public int DayOfSeason => DayIndex + 1;
            public Weekday Weekday => (Weekday)RoutineLegs.WeekdayIndex(DayIndex, DaysPerWeek);
            public bool IsMarketDay => false;
            public float HourOfDay => (float)(Hours - DayIndex * 24d);
            public float DayFraction => HourOfDay / 24f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
        }

        sealed class FakeEnvironment : IEnvironmentService
        {
            public int WorldSeed { get; set; }
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double totalSeconds) => 0f;
        }

        static readonly MethodInfo UpdateMethod =
            typeof(VillagerRoutine).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly MethodInfo EnableMethod =
            typeof(VillagerRoutine).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly MethodInfo DisableMethod =
            typeof(VillagerRoutine).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly FieldInfo ShelterDue =
            typeof(VillagerRoutine).GetField("_nextShelterCheck", BindingFlags.Instance | BindingFlags.NonPublic);

        readonly List<Object> _made = new List<Object>();
        readonly List<Camera> _quietCameras = new List<Camera>();
        DrivenClock _clock;
        FakeEnvironment _env;

        [SetUp]
        public void SetUp()
        {
            Assert.IsNotNull(UpdateMethod);
            Assert.IsNotNull(EnableMethod);
            Assert.IsNotNull(DisableMethod);
            Assert.IsNotNull(ShelterDue);
            GameServices.Reset();
            _clock = new DrivenClock();
            _env = new FakeEnvironment { WorldSeed = Seeds[0] };
            GameServices.Clock = _clock;
            GameServices.Environment = _env;
            // A main camera some other suite left in the edit scene would decide who is "in view" here: these
            // tests set their own or none. Switched back on in TearDown.
            _quietCameras.Clear();
            foreach (Camera c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (c.enabled && c.CompareTag("MainCamera")) { c.enabled = false; _quietCameras.Add(c); }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            Scene scene = SceneManager.GetActiveScene();
            foreach (GameObject r in scene.GetRootGameObjects())
                if (r.name == RegionVisitorsDirector.RootName) Object.DestroyImmediate(r);
            foreach (Camera c in _quietCameras) if (c != null) c.enabled = true;
            _quietCameras.Clear();
            GameServices.Reset();
        }

        static T Load<T>(string path) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(a, Is.Not.Null, path);
            return a;
        }

        static IEnumerable<RoutineDef> Visitors() => new[] { Load<RoutineDef>(BernadettePath), Load<RoutineDef>(LionelPath) };

        GameObject Make(string name)
        {
            var go = new GameObject(name);
            _made.Add(go);
            return go;
        }

        /// <summary>A region's station table holding <paramref name="ids"/>, with a lane tree beside it on the same
        /// object (every station on its own spoke off one hub).</summary>
        RoutineStations Region(string name, IList<string> ids)
        {
            GameObject host = Make(name);
            var table = host.AddComponent<RoutineStations>();
            table.Configure(ids.Select((id, i) => new RoutineStationEntry
            {
                Id = id, Position = new Vector2(8f + i * 10f, 0f), LaneNodeName = "n" + (i + 1),
            }).ToArray());
            int n = ids.Count + 1;
            var lanes = host.AddComponent<RoutineLanes>();
            lanes.Configure(Enumerable.Range(0, n).Select(i => i == 0 ? Vector2.zero : new Vector2(8f + (i - 1) * 10f, 0f)).ToArray(),
                            Enumerable.Range(0, n).Select(i => i == 0 ? RoutineLaneTree.NoParent : 0).ToArray(),
                            Enumerable.Range(0, n).Select(i => "n" + i).ToArray(), new int[n], new int[n], new Vector2[0]);
            return table;
        }

        static List<string> StationsIn(RoutineDef r, string region)
        {
            var into = new List<string>();
            RoutineVisits.StationsIn(r, region, into);
            return into;
        }

        (VillagerRoutine home, VillagerRoutine visitor, SpriteRenderer homeSprite, SpriteRenderer visitorSprite)
            Figures(RoutineDef r)
        {
            RoutineStations creek = Region("creek " + r.Id, StationsIn(r, Nmc));
            RoutineStations island = Region("island " + r.Id, StationsIn(r, StPeters));

            GameObject h = Make("home " + r.Id);
            var hs = h.AddComponent<SpriteRenderer>();
            var home = h.AddComponent<VillagerRoutine>();
            home.Configure(r, creek, creek.GetComponent<RoutineLanes>(), hs);

            GameObject v = Make("visitor " + r.Id);
            var vs = v.AddComponent<SpriteRenderer>();
            var visitor = v.AddComponent<VillagerRoutine>();
            visitor.ConfigureVisitor(r, island, island.GetComponent<RoutineLanes>(), vs, StPeters);
            Assert.That(visitor.IsVisitor, Is.True);
            Assert.That(home.IsVisitor, Is.False);
            return (home, visitor, hs, vs);
        }

        static void Tick(VillagerRoutine v)
        {
            if (!v.gameObject.activeInHierarchy) return;   // a region toggled off ticks nothing
            ShelterDue.SetValue(v, float.MinValue);
            UpdateMethod.Invoke(v, null);
        }

        static bool Drawn(SpriteRenderer s) => s.gameObject.activeInHierarchy && s.enabled;

        static RoutineLegContext Ctx(int seed) => new RoutineLegContext
        {
            WorldSeed = seed, SecondsPerGameHour = SecondsPerGameHour, DaysPerWeek = DaysPerWeek,
        };

        // ---- both regions live together ----------------------------------------------------------------------

        [Test]
        public void BothRegionsLive_TheTwoFiguresOfOnePerson_AreNeverBothDrawn_AndEachIsDrawnExactlyWhileTheResolverPutsThemThere()
        {
            foreach (RoutineDef r in Visitors())
            {
                var f = Figures(r);
                foreach (int seed in Seeds)
                {
                    _env.WorldSeed = seed;
                    for (int day = 1; day <= DaysPerWeek; day++)
                    {
                        int neither = 0, transit = 0, overs = 0, backs = 0;
                        bool wasHome = true, wasVisitor = false;
                        for (double h = day * 24d + 19.5d; h < day * 24d + 24.5d; h += Step)
                        {
                            _clock.Hours = h;
                            Tick(f.home);
                            Tick(f.visitor);
                            RoutineWhereabouts w = RoutineLegs.Resolve(r, h, Ctx(seed));
                            bool home = Drawn(f.homeSprite), visitor = Drawn(f.visitorSprite);
                            string at = $"{r.Id} seed {seed} day {day} {h - day * 24d:0.0000} h ({w.Kind} {w.RegionId} {w.StationId})";

                            Assert.That(home && visitor, Is.False, at + ": drawn in both regions");
                            Assert.That(home, Is.EqualTo(VillagerRoutine.IsPresentIn(w, Nmc)), at + ": the creek figure");
                            Assert.That(visitor, Is.EqualTo(VillagerRoutine.IsPresentIn(w, StPeters)), at + ": the visitor");
                            if (!home && !visitor) neither++;
                            if (w.InTransit) transit++;
                            if (wasHome && !home && h > day * 24d + 19.6d) overs++;
                            if (wasVisitor && !visitor) backs++;
                            wasHome = home;
                            wasVisitor = visitor;
                        }
                        Assert.That(neither, Is.EqualTo(transit), $"{r.Id} seed {seed} day {day}: drawn nowhere outside a passage");
                        Assert.That(transit, Is.GreaterThan(0), $"{r.Id} seed {seed} day {day}: no passage walked");
                        Assert.That(overs, Is.EqualTo(1), $"{r.Id} seed {seed} day {day}: the creek figure leaves once");
                        Assert.That(backs, Is.EqualTo(1), $"{r.Id} seed {seed} day {day}: the visitor leaves once");
                    }
                }
            }
        }

        [Test]
        public void TheHandOvers_BothWays_LeaveAGapOfExactlyThePassage_AndNoOverlap()
        {
            foreach (RoutineDef r in Visitors())
            {
                var f = Figures(r);
                RegionPassageDef passage = r.Passages[0];
                foreach (int seed in Seeds)
                {
                    _env.WorldSeed = seed;
                    for (int day = 1; day <= DaysPerWeek; day++)
                    {
                        double homeOff = double.NaN, visitorOn = double.NaN, visitorOff = double.NaN, homeOn = double.NaN;
                        bool wasHome = false, wasVisitor = false, first = true;
                        for (double h = day * 24d + 19.5d; h < day * 24d + 24.5d; h += Step)
                        {
                            _clock.Hours = h;
                            Tick(f.home);
                            Tick(f.visitor);
                            bool home = Drawn(f.homeSprite), visitor = Drawn(f.visitorSprite);
                            if (!first)
                            {
                                if (wasHome && !home && double.IsNaN(homeOff)) homeOff = h;
                                if (!wasVisitor && visitor && double.IsNaN(visitorOn)) visitorOn = h;
                                if (wasVisitor && !visitor && double.IsNaN(visitorOff)) visitorOff = h;
                                if (!wasHome && home && !double.IsNaN(visitorOff) && double.IsNaN(homeOn)) homeOn = h;
                            }
                            first = false;
                            wasHome = home;
                            wasVisitor = visitor;
                        }
                        string who = $"{r.Id} seed {seed} day {day}";
                        Assert.That(new[] { homeOff, visitorOn, visitorOff, homeOn }.Any(double.IsNaN), Is.False,
                                    $"{who}: a hand-over did not happen ({homeOff}, {visitorOn}, {visitorOff}, {homeOn})");
                        // Over: the creek lets go, then the island takes them one passage later. Back: the reverse.
                        Assert.That(visitorOn - homeOff, Is.EqualTo(passage.TravelHours).Within(Step * 1.01),
                                    who + ": creek to island");
                        Assert.That(homeOn - visitorOff, Is.EqualTo(passage.TravelHours).Within(Step * 1.01),
                                    who + ": island to creek");
                        Assert.That(visitorOn, Is.GreaterThan(homeOff), who);
                        Assert.That(homeOn, Is.GreaterThan(visitorOff), who);
                    }
                }
            }
        }

        // ---- the game's own toggle: one region live, the other parked ----------------------------------------

        [Test]
        public void ARegionToggledOffAndOnAgain_ReplansToTheSameAnswer()
        {
            foreach (RoutineDef r in Visitors())
            {
                var f = Figures(r);
                _env.WorldSeed = Seeds[1];
                int day = 3;
                RoutineLegContext ctx = Ctx(Seeds[1]);

                void Travel(VillagerRoutine from, VillagerRoutine to)
                {
                    DisableMethod.Invoke(from, null);
                    from.gameObject.SetActive(false);
                    to.gameObject.SetActive(true);
                    EnableMethod.Invoke(to, null);
                }

                // In the creek at 19:00 (the island parked), over to the island at 22:00, back to the creek at
                // 23:00, back to the island at 23:59, each time a few frames.
                f.visitor.gameObject.SetActive(false);
                (double hour, VillagerRoutine live, VillagerRoutine parked)[] legs =
                {
                    (19.0, f.home, f.visitor), (22.0, f.visitor, f.home), (23.0, f.home, f.visitor),
                    (23.99, f.visitor, f.home),
                };
                VillagerRoutine was = f.home;
                foreach ((double hour, VillagerRoutine live, VillagerRoutine parked) in legs)
                {
                    if (was != live) Travel(was, live);
                    was = live;
                    for (int k = 0; k < 4; k++)
                    {
                        _clock.Hours = day * 24d + hour + k * Step;
                        Tick(live);
                    }
                    RoutineWhereabouts w = RoutineLegs.Resolve(r, _clock.Hours, ctx);
                    string region = live == f.home ? Nmc : StPeters;
                    SpriteRenderer sprite = live == f.home ? f.homeSprite : f.visitorSprite;
                    Assert.That(Drawn(sprite), Is.EqualTo(VillagerRoutine.IsPresentIn(w, region)),
                                $"{r.Id} at {hour:0.00} h, live in {region} ({w.Kind} {w.RegionId})");
                    Assert.That(parked.gameObject.activeInHierarchy, Is.False);
                }
            }
        }

        // ---- the director: one figure per person per scene ----------------------------------------------------

        [Test]
        public void TheDirector_SeatsOneFigurePerVisitor_HoweverOftenAsked_AndNoneWhereOnlyTheHomeTableIsLoaded()
        {
            RoutineDef[] visitors = Visitors().ToArray();
            var creekIds = new List<string>();
            var islandIds = new List<string>();
            foreach (RoutineDef r in visitors)
            {
                creekIds.AddRange(StationsIn(r, Nmc).Where(s => !creekIds.Contains(s)));
                islandIds.AddRange(StationsIn(r, StPeters).Where(s => !islandIds.Contains(s)));
            }
            GameObject directorHost = Make("director");
            var director = directorHost.AddComponent<RegionVisitorsDirector>();
            var interactor = Make("interactor").AddComponent<WorldInteractor>();
            Scene scene = SceneManager.GetActiveScene();

            Region("creek only", creekIds);
            Assert.That(director.SeatIn(scene), Is.EqualTo(0), "a visitor was seated over the home region's table");
            Assert.That(scene.GetRootGameObjects().Any(g => g.name == RegionVisitorsDirector.RootName), Is.False);

            Region("island", islandIds);
            int first = director.SeatIn(scene), second = director.SeatIn(scene);
            Assert.That(first, Is.EqualTo(visitors.Length));
            Assert.That(second, Is.EqualTo(visitors.Length), "asked again, the same figures are found");
            GameObject root = scene.GetRootGameObjects().Single(g => g.name == RegionVisitorsDirector.RootName);
            Assert.That(root.transform.childCount, Is.EqualTo(visitors.Length), "one figure per visitor, never two");
            foreach (RoutineDef r in visitors)
            {
                Transform t = root.transform.Find(RegionVisitorsDirector.VisitorPrefix + r.Npc.Id);
                Assert.IsNotNull(t, r.Id);
                var v = t.GetComponent<VillagerRoutine>();
                Assert.That(v.IsVisitor, Is.True);
                Assert.That(v.RegionHere, Is.EqualTo(StPeters));
            }
            Assert.That(interactor.VisitorCount, Is.EqualTo(visitors.Length), "each joins the interactor once");
        }

        // ---- stepping ashore where the camera is looking ---------------------------------------------------

        Camera MainCameraAt(Vector2 at, float halfHeight)
        {
            GameObject go = Make("main camera");
            go.tag = "MainCamera";
            go.transform.position = new Vector3(at.x, at.y, -10f);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = halfHeight;
            cam.aspect = 1f;
            Assert.That(Camera.main, Is.SameAs(cam), "the test's camera is not the main one");
            return cam;
        }

        /// <summary>Walk the visitor from a minute before landing to half an hour after, two game seconds a frame.
        /// Returns where they were first drawn (NaN when never) and whether they were ever drawn while
        /// <paramref name="seen"/> said the camera could see them.</summary>
        (Vector2 firstDrawn, double firstDrawnAt, bool drawnInView) WalkAshore(RoutineDef r, VillagerRoutine visitor,
            SpriteRenderer sprite, int day, System.Func<Vector2, bool> seen)
        {
            var window = new List<RoutineSegment>();
            RoutineLegs.BuildWindow(r, day, Ctx(_env.WorldSeed), window);
            double lands = window.First(s => s.Day == day && s.Kind == RoutineLegKind.Passage && s.RegionId == StPeters).End;
            var first = new Vector2(float.NaN, float.NaN);
            double firstAt = double.NaN;
            bool inView = false;
            for (double h = lands - 1d / 60d; h < lands + 0.5d; h += 2d / 3600d)
            {
                _clock.Hours = h;
                Tick(visitor);
                if (!Drawn(sprite)) continue;
                Vector2 p = visitor.transform.position;
                if (seen(p)) inView = true;
                if (double.IsNaN(firstAt)) { first = p; firstAt = h - lands; }
            }
            return (first, firstAt, inView);
        }

        [Test]
        public void SteppingAshoreInView_IsNotDrawnUntilTheWalkLeavesTheView()
        {
            RoutineDef r = Load<RoutineDef>(BernadettePath);
            RegionPassageDef passage = r.Passages[0];
            Assert.That(passage.ArriveOutOfSight, Is.True, "the evening passage steps ashore out of sight");
            var f = Figures(r);
            Vector2 landing = Landing(passage);
            const float half = 3f;
            Camera cam = MainCameraAt(landing, half);
            float margin = passage.OutOfSightMarginMetres;
            Rect view = new Rect(landing.x - half, landing.y - half, 2f * half, 2f * half);

            var walk = WalkAshore(r, f.visitor, f.visitorSprite, 2, p => ArrivalSight.Sees(view, p, margin));
            Assert.That(double.IsNaN(walk.firstDrawnAt), Is.False, "never drawn after stepping ashore");
            Assert.That(walk.drawnInView, Is.False,
                        $"drawn in view (first at {walk.firstDrawn} {walk.firstDrawnAt * 3600d:0} s after landing)");
            Assert.That(walk.firstDrawnAt, Is.GreaterThan(0d), "drawn before landing");
            Assert.That(ArrivalSight.Sees(view, walk.firstDrawn, margin), Is.False);
            Assert.That(Vector2.Distance(walk.firstDrawn, landing), Is.GreaterThan(half + margin - 0.5f),
                        "first drawn out of the view, not at the landing");

            // The same landing with the camera looking elsewhere: drawn the moment they land, as before.
            cam.transform.position = new Vector3(landing.x + 500f, landing.y + 500f, -10f);
            var away = WalkAshore(r, f.visitor, f.visitorSprite, 3, p => false);
            Assert.That(away.firstDrawnAt, Is.InRange(-1e-6, 4d / 3600d), "not drawn on landing out of view");
            Assert.That(Vector2.Distance(away.firstDrawn, landing), Is.LessThan(0.5f), "out of view, drawn at the landing");
        }

        [Test]
        public void APassageThatDoesNotAskForIt_StepsAshoreInView_AsBefore()
        {
            RoutineDef copy = Object.Instantiate(Load<RoutineDef>(BernadettePath));
            RegionPassageDef passage = Object.Instantiate(copy.Passages[0]);
            _made.Add(copy);
            _made.Add(passage);
            passage.ArriveOutOfSight = false;
            copy.Passages = new[] { passage };
            var f = Figures(copy);
            Vector2 landing = Landing(passage);
            MainCameraAt(landing, 3f);
            var walk = WalkAshore(copy, f.visitor, f.visitorSprite, 2, p => true);
            Assert.That(walk.firstDrawnAt, Is.InRange(-1e-6, 4d / 3600d));
            Assert.That(Vector2.Distance(walk.firstDrawn, landing), Is.LessThan(0.5f));
        }

        [Test]
        public void ArrivalSight_SeesInsideTheViewAndItsMargin_AndNothingWithoutACamera()
        {
            var view = new Rect(-5f, -3f, 10f, 6f);
            Assert.That(ArrivalSight.Sees(view, Vector2.zero, 0f), Is.True);
            Assert.That(ArrivalSight.Sees(view, new Vector2(5f, 3f), 0f), Is.True, "the edge is in view");
            Assert.That(ArrivalSight.Sees(view, new Vector2(6.5f, 0f), 0f), Is.False);
            Assert.That(ArrivalSight.Sees(view, new Vector2(6.5f, 0f), 2f), Is.True, "inside the margin");
            Assert.That(ArrivalSight.Sees(view, new Vector2(0f, -5.5f), 2f), Is.False);
            Assert.That(ArrivalSight.Sees(view, new Vector2(0f, -5.5f), -4f), Is.False, "a negative margin is none");
            Assert.That(ArrivalSight.TryViewOf(null, out _), Is.False);
            if (Camera.main == null) Assert.That(ArrivalSight.SeenNow(Vector2.zero, 100f), Is.False);
        }

        static Vector2 Landing(RegionPassageDef passage)
        {
            RoutineStations table = null;
            foreach (RoutineStations t in Object.FindObjectsByType<RoutineStations>(FindObjectsSortMode.None))
                if (t.TryFind(passage.LandingIn(StPeters), out _)) { table = t; break; }
            Assert.IsNotNull(table, "no table holds the landing");
            table.TryFind(passage.LandingIn(StPeters), out RoutineStationEntry s);
            return s.Position;
        }

        // ---- nobody else's place --------------------------------------------------------------------------

        [Test]
        public void TheVisitorsPlacesInTheVisitedRegion_AreNamedByNoOtherRoutine()
        {
            RoutineDef[] all = AssetDatabase.FindAssets("t:RoutineDef", new[] { "Assets/_Project/Data" })
                .Select(g => AssetDatabase.LoadAssetAtPath<RoutineDef>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(r => r != null).ToArray();
            foreach (RoutineDef v in Visitors())
            {
                var landings = new HashSet<string>(v.Passages.Where(p => p != null).Select(p => p.LandingIn(StPeters)));
                foreach (string place in StationsIn(v, StPeters).Where(s => !landings.Contains(s)))
                {
                    // On the stage's station everybody stands at the spot of their own beat-loop activity (a band part,
                    // a dancer's place on the floor), measured from the station: there the place is that spot, and no
                    // other routine may name the same spot. Anywhere else the place is the station itself.
                    NpcBeatLoopActivityDef[] spots = Days(v)
                        .Where(e => e.StationId == place && v.RegionOf(e) == StPeters)
                        .Select(e => e.Doing as NpcBeatLoopActivityDef).ToArray();
                    bool bySpot = spots.Length > 0 && spots.All(s => s != null);
                    string[] others = all.Where(r => r != v && Days(r).Any(e => e.StationId == place &&
                                                         (!bySpot || spots.Contains(e.Doing as NpcBeatLoopActivityDef))))
                                         .Select(r => r.Id).ToArray();
                    Assert.That(others, Is.Empty, $"{v.Id}'s place {place}{(bySpot ? " (" + string.Join(", ", spots.Select(s => s.Id)) + ")" : "")} " +
                                                  $"is also named by {string.Join(", ", others)}");
                }
            }
        }

        static IEnumerable<RoutineEntry> Days(RoutineDef r)
        {
            foreach (RoutineEntry e in r.Entries ?? new RoutineEntry[0]) yield return e;
            if (r.WeeklyDays == null) yield break;
            foreach (RoutineWeeklyDay d in r.WeeklyDays)
                foreach (RoutineEntry e in d.Entries ?? new RoutineEntry[0]) yield return e;
        }
    }
}

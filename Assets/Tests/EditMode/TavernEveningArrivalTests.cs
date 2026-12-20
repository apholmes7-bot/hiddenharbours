using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Environment;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>THE TAVERN'S EVENING PEOPLE ARE IN ON THEIR HOUR, BY THE SHORT WAY.</b> Every St Peters villager whose day
    /// has an arrive-by block at the tavern, planned as the game plans them (the authored day, or the beach's varied
    /// day when the beach takes one of their blocks), over the first week and 24 world seeds, against the villagers,
    /// stations, lanes and ground the St Peters scene ships (opened read-only and closed without saving), the shipped
    /// beach library and the tide and weather laws.
    ///
    /// <para>Held: each walk into the tavern for an arrive-by block reaches the door by the block's own hour (the
    /// authored hour with this person's jitter), and on the way in nobody walks on past the door and back: once
    /// within a few metres of it they never turn away from it by more than a stride.</para>
    /// </summary>
    public class TavernEveningArrivalTests
    {
        const string ScenePath = "Assets/_Project/Scenes/StPeters.unity";
        const string LibraryPath = "Assets/_Project/Resources/BeachLifeLibrary.asset";
        const string Region = "region.st_peters";
        const int Days = 7;

        /// <summary>The seeds: the beach tests' own, the plates' 0, and 22 more spread over the int range.</summary>
        static readonly int[] Seeds =
        {
            4242, 0, 1, 7, 42, 99, 1234, 2026, 31337, 65535, 100003, 271828, 314159, 500000, 777777, 1000003,
            -1, -4242, -99991, 8675309, 123456789, 987654321, int.MaxValue - 7, int.MinValue + 11,
        };

        /// <summary>Late by more than this (game minutes) at the door is late.</summary>
        const float LateMinutes = 0.5f;

        /// <summary>Within this of the door (metres), a walker is coming in ...</summary>
        const float NearDoorMetres = 6f;

        /// <summary>... and from then on never turns away from it by more than this (metres).</summary>
        const float TurnAwayMetres = 1f;

        sealed class Sky : IBeachSky
        {
            public GameConfig Cfg;
            public int Seed;
            public TideProfile Tide;
            public WindProfile Wind = WindProfile.CoddleCove;

            public float WaterLevelAt(double t) => TideModel.Height(t, Tide, Cfg);
            public float WindStrengthAt(double t) =>
                WeatherModel.SampleWind(t, Seed, Cfg.SecondsPerDay / 24.0, Wind).magnitude;
            public float SeaState01At(double t) => WeatherModel.SeaState01(WindStrengthAt(t));
            public float Visibility01At(double t)
            {
                WeatherModel.Sample(t, Seed, Cfg, Wind, out _, out _, out float visibility);
                return visibility;
            }
        }

        /// <summary>One walk into the tavern for an arrive-by block, as planned.</summary>
        struct Walk
        {
            public int Seed, Day;
            public string Who, Station, Outing;
            public float Hour, AtDoor, TurnedAway;
        }

        byte[] _sceneBytes;
        Scene _scene;
        bool _openedHere;
        GameConfig _cfg;
        float _perHour;
        ITidalTerrain _terrain;
        RoutineLanes _lanes;
        RoutineStations _stations;
        BeachLifeLibrary _library;
        RoutineDef[] _routines;
        readonly List<Walk> _walks = new List<Walk>();
        readonly List<(int seed, int day, string who, float arrive, float leave, bool tavern)> _gathered =
            new List<(int, int, string, float, float, bool)>();
        int _outingDays, _crossingDays;

        /// <summary>Every walk in through the tavern door, arrive-by or not: who, and the hour they reach it.</summary>
        readonly List<(int seed, int day, string who, float atDoor)> _doorings =
            new List<(int, int, string, float)>();

        /// <summary>Two people reaching the door closer together than this (real seconds) would have to queue at it or
        /// walk through each other in the doorway: about the time a walker takes to cross the step.</summary>
        const float DoorGapSeconds = 2f;

        [OneTimeSetUp]
        public void PlanTheEvenings()
        {
            _sceneBytes = System.IO.File.ReadAllBytes(ScenePath);
            _scene = SceneManager.GetSceneByPath(ScenePath);
            _openedHere = !_scene.isLoaded;
            if (_openedHere) _scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            var villagers = new List<VillagerRoutine>();
            foreach (GameObject root in _scene.GetRootGameObjects())
            {
                villagers.AddRange(root.GetComponentsInChildren<VillagerRoutine>(true));
                if (_terrain == null)
                {
                    var painted = root.GetComponentInChildren<PaintedTidalTerrain>(true);
                    if (painted != null && painted.enabled) _terrain = painted;
                    else
                    {
                        var analytic = root.GetComponentInChildren<TidalTerrain>(true);
                        if (analytic != null && analytic.enabled) _terrain = analytic;
                    }
                }
                if (_lanes == null) _lanes = root.GetComponentInChildren<RoutineLanes>(true);
                if (_stations == null) _stations = root.GetComponentInChildren<RoutineStations>(true);
            }
            Assert.That(_terrain, Is.Not.Null, "the scene has no enabled terrain");
            Assert.That(_lanes, Is.Not.Null, "the scene has no RoutineLanes");
            Assert.That(_stations, Is.Not.Null, "the scene has no RoutineStations");

            _routines = villagers.Select(v => v.Routine)
                                 .Where(r => r != null && r.RegionId == Region)
                                 .GroupBy(r => r.Id).Select(g => g.First())
                                 .OrderBy(r => r.Id, System.StringComparer.Ordinal).ToArray();
            _library = AssetDatabase.LoadAssetAtPath<BeachLifeLibrary>(LibraryPath);
            Assert.That(_library, Is.Not.Null, LibraryPath);

            _cfg = ScriptableObject.CreateInstance<GameConfig>();
            _perHour = _cfg.SecondsPerDay / RoutineSchedule.HoursPerDay;

            foreach (int seed in Seeds)
            {
                var sky = new Sky
                {
                    Cfg = _cfg, Seed = seed,
                    Tide = new TideProfile
                    {
                        MeanLevel = StPetersBuilder.TideMean,
                        Amplitude = StPetersBuilder.TideAmplitude,
                        PhaseHours = StPetersBuilder.TidePhaseHours,
                    },
                };
                for (int day = 0; day < Days; day++)
                {
                    Season season = GameCalendar.AtDay(day, _cfg.DaysPerSeason, _cfg.StartDayOfYear).Season;
                    var beachDay = new BeachDay(seed, day, season, _perHour);
                    int rank = -1;
                    foreach (RoutineDef routine in _routines)
                    {
                        if (BeachPlanning.CouldEverGo(routine, _library.Activities, Region)) rank++;
                        bool tavern = HasTavernArriveBy(routine.Entries);

                        string problem;
                        RoutineEntry[] entries = RoutineLegs.EntriesFor(routine, day, _cfg.DaysPerWeek, out int weekly);
                        if (routine.SpansRegionsIn(entries))
                        {
                            if (!tavern) continue;
                            // A day that crosses to another region (Junior's Wednesday at Nine Mile Creek): its blocks
                            // here, planned as VillagerRoutine plans them, with no beach.
                            var deps = new float[entries.Length];
                            RoutineLegs.DepartureHours(routine, entries, weekly, day, seed, deps);
                            RoutineStop[] own = RoutinePlanner.OwnRegionStops(routine, entries, deps, _stations, out problem);
                            Assert.That(own, Is.Not.Null, problem);
                            RoutinePlan crossing = RoutinePlanner.BuildFromStops(
                                routine.Id, own, _lanes, routine.WalkSpeedMetresPerSecond,
                                routine.CatchUpSpeedMetresPerSecond, out _, out problem, _perHour);
                            Assert.That(crossing, Is.Not.Null, problem);
                            _crossingDays++;
                            Measure(seed, day, routine, own, own, crossing, "(crossing day)");
                            continue;
                        }

                        RoutineStop[] authored = RoutinePlanner.ResolveStops(routine, _stations, _lanes, seed,
                                                                            out problem);
                        Assert.That(authored, Is.Not.Null, problem);

                        RoutineStop[] stops = authored;
                        string outing = "(authored day)";
                        if (BeachPlanning.TryPlanDay(routine.Id, authored, _lanes, routine.WalkSpeedMetresPerSecond,
                                                     _library.Activities, Region, System.Math.Max(0, rank), _terrain,
                                                     sky, beachDay, out RoutineStop[] varied, out BeachOuting went))
                        {
                            stops = varied;
                            outing = went.Activity.Id;
                            if (tavern) _outingDays++;
                            if (went.Activity.Kind == BeachActivityKind.Gather)
                                _gathered.Add((seed, day, routine.Id, went.ArrivalHour, went.LeaveHour, tavern));
                        }
                        if (!tavern) continue;

                        RoutinePlan plan = RoutinePlanner.BuildFromStops(
                            routine.Id, stops, _lanes, routine.WalkSpeedMetresPerSecond,
                            routine.CatchUpSpeedMetresPerSecond, out _, out problem, _perHour);
                        Assert.That(plan, Is.Not.Null, problem);
                        Measure(seed, day, routine, authored, stops, plan, outing);
                    }
                }
            }
            Debug.Log("[TavernEveningArrival] " + Summary());
        }

        [OneTimeTearDown]
        public void CloseTheVillageUnsaved()
        {
            if (_openedHere && _scene.IsValid()) EditorSceneManager.CloseScene(_scene, true);
            if (_cfg != null) Object.DestroyImmediate(_cfg);
            CollectionAssert.AreEqual(_sceneBytes, System.IO.File.ReadAllBytes(ScenePath),
                                      "reading the village must never write the scene");
        }

        static bool IsTavern(string stationId) =>
            System.Array.IndexOf(StPetersRoutines.TavernStationIds, stationId) >= 0;

        static bool HasTavernArriveBy(RoutineEntry[] entries) =>
            entries != null && entries.Any(e => e.ArriveByStartHour && IsTavern(e.StationId));

        /// <summary>Every walk INTO the tavern (from outside it) for a block the authored day makes arrive-by.</summary>
        void Measure(int seed, int day, RoutineDef routine, RoutineStop[] authored, RoutineStop[] stops,
                     RoutinePlan plan, string outing)
        {
            for (int j = 0; j < stops.Length; j++)
            {
                RoutineStop stop = stops[j];
                if (!IsTavern(stop.Station.Id) || stop.Station.Interior == null) continue;
                // The same block of the authored day: its station and its (jittered) hour, which a varied day keeps.
                int a = System.Array.FindIndex(authored, s => s.Station.Id == stop.Station.Id &&
                                                              Mathf.Abs(s.DepartureHour - stop.DepartureHour) < 1e-5f);
                float enter = plan.EnterAtMetres[j];
                if (float.IsInfinity(enter) || enter <= 0f) continue;   // a move inside the house, not a walk in

                float atDoor = plan.DepartureHours[j] +
                               RoutineSchedule.TravelHours(enter, plan.WalkSpeedMetresPerSecond, _perHour);
                _doorings.Add((seed, day, routine.Id, atDoor));
                if (a < 0 || !authored[a].ArriveBy) continue;
                _walks.Add(new Walk
                {
                    Seed = seed, Day = day, Who = routine.Id, Station = stop.Station.Id, Outing = outing,
                    Hour = authored[a].DepartureHour, AtDoor = atDoor,
                    TurnedAway = TurnAway(plan, j, enter, stop.Station.Interior.DoorWorld),
                });
            }
        }

        /// <summary>The most a walk turns away from the door (metres) after first coming within
        /// <see cref="NearDoorMetres"/> of it, up to where it goes in.</summary>
        static float TurnAway(RoutinePlan plan, int block, float enterAt, Vector2 door)
        {
            const float Step = 0.1f;
            int start = plan.RouteStart[block], count = plan.RouteCount[block];
            float nearest = float.PositiveInfinity, worst = 0f, along = 0f;
            for (int k = 1; k < count && along <= enterAt; k++)
            {
                Vector2 p0 = plan.Waypoints[start + k - 1], p1 = plan.Waypoints[start + k];
                float seg = Vector2.Distance(p0, p1);
                for (float s = 0f; s <= seg && along + s <= enterAt; s += Step)
                {
                    float d = Vector2.Distance(Vector2.Lerp(p0, p1, seg > 0f ? s / seg : 0f), door);
                    if (nearest <= NearDoorMetres) worst = Mathf.Max(worst, d - nearest);
                    nearest = Mathf.Min(nearest, d);
                }
                along += seg;
            }
            return worst;
        }

        static string Clock(float hour)
        {
            hour = RoutineSchedule.Wrap24(hour);
            int minutes = Mathf.RoundToInt(hour * 60f);
            return $"{minutes / 60:00}:{minutes % 60:00}";
        }

        static string Line(Walk w) => string.Format(CultureInfo.InvariantCulture,
            "seed {0} day {1} {2} -> {3} ({4}): hour {5}, at the door {6} ({7:+0.0;-0.0} min), turned away {8:0.00} m",
            w.Seed, w.Day, w.Who, w.Station, w.Outing, Clock(w.Hour), Clock(w.AtDoor), (w.AtDoor - w.Hour) * 60f,
            w.TurnedAway);

        string Summary()
        {
            var sb = new StringBuilder();
            sb.Append($"{_walks.Count} walks in, {_outingDays} beach days, {_crossingDays} crossing days, {_routines.Length} routines read\n");
            foreach (var g in _walks.GroupBy(w => w.Who + " -> " + w.Station))
            {
                float worstLate = g.Max(w => (w.AtDoor - w.Hour) * 60f);
                float worstTurn = g.Max(w => w.TurnedAway);
                sb.Append(string.Format(CultureInfo.InvariantCulture,
                    "  {0}: {1} walks, latest {2:+0.0;-0.0} min, worst turn-away {3:0.00} m, beach days {4}\n",
                    g.Key, g.Count(), worstLate, worstTurn, g.Count(w => w.Outing != "(authored day)" && w.Outing != "(crossing day)")));
            }
            // Every gathering (a fire, a supper) in the sample: who is there, from when to when; '*' marks somebody
            // who leaves early for the tavern.
            foreach (var g in _gathered.GroupBy(x => (x.seed, x.day)).OrderByDescending(g => g.Count()).Take(12))
            {
                sb.Append($"  gathering seed {g.Key.seed} day {g.Key.day}: {g.Count()} there:");
                foreach (var x in g.OrderBy(x => x.arrive))
                    sb.Append($" {x.who.Replace("routine.", "")}{(x.tavern ? "*" : "")} {Clock(x.arrive)}-{Clock(x.leave)}");
                sb.Append('\n');
            }
            sb.Append($"  gatherings in the sample: {_gathered.GroupBy(x => (x.seed, x.day)).Count()}, biggest " +
                      $"{(_gathered.Count == 0 ? 0 : _gathered.GroupBy(x => (x.seed, x.day)).Max(g => g.Count()))}\n");
            foreach (Walk w in _walks.Where(w => (w.AtDoor - w.Hour) * 60f > LateMinutes || w.TurnedAway > TurnAwayMetres)
                                     .Take(40))
                sb.Append("  BAD ").Append(Line(w)).Append('\n');
            return sb.ToString();
        }

        [Test]
        public void TheEveningPeople_AreFound_AndWalkIn()
        {
            string[] people = _walks.Select(w => w.Who).Distinct().OrderBy(x => x).ToArray();
            Assert.That(people, Does.Contain("routine.marguerite_leblanc"));
            Assert.That(people, Does.Contain("routine.junior_poirier"));
            Assert.That(_walks.Count, Is.GreaterThanOrEqualTo(Seeds.Length * Days * 2),
                        "this has to measure walks or it passes vacuously:\n" + Summary());
            Assert.That(_outingDays, Is.GreaterThan(0),
                        "no beach day in the sample, so the varied days are never checked:\n" + Summary());
            Assert.That(_walks.Any(w => w.Who == "routine.junior_poirier" && w.Outing == "(crossing day)"), Is.True,
                        "Junior's Wednesday (his crossing day) is never walked into the tavern:\n" + Summary());
            foreach (string who in new[] { "routine.marguerite_leblanc", "routine.eileen_doiron",
                                           "routine.junior_poirier", "routine.basil_samson" })
                Assert.That(_walks.Any(w => w.Who == who && w.Outing != "(authored day)" && w.Outing != "(crossing day)"),
                            Is.True, $"{who} never goes to the beach before the tavern in the sample:\n" + Summary());
        }

        [Test]
        public void EveryArriveByWalkIn_ReachesTheDoorByItsHour()
        {
            Walk[] late = _walks.Where(w => (w.AtDoor - w.Hour) * 60f > LateMinutes).ToArray();
            Assert.That(late, Is.Empty,
                        $"{late.Length} of {_walks.Count} walks into the tavern reach the door after their hour:\n" +
                        string.Join("\n", late.Take(25).Select(Line)));
        }

        /// <summary>A weekly day's tavern block keeps the ordinary day's arrive-by: Junior's Wednesday (his run to Nine
        /// Mile Creek) had his bar block without it, so on a Wednesday he set off from the green at his hour.</summary>
        [Test]
        public void AWeeklyDaysTavernBlock_KeepsTheOrdinaryDaysArriveBy()
        {
            var checkedBlocks = new List<string>();
            foreach (RoutineDef r in _routines)
            {
                if (r.WeeklyDays == null) continue;
                foreach (RoutineWeeklyDay day in r.WeeklyDays)
                {
                    if (day.Entries == null) continue;
                    foreach (RoutineEntry e in day.Entries)
                    {
                        if (!IsTavern(e.StationId)) continue;
                        int at = System.Array.FindIndex(r.Entries, o => o.StationId == e.StationId &&
                                                                        Mathf.Approximately(o.StartHour, e.StartHour));
                        if (at < 0) continue;
                        RoutineEntry ordinary = r.Entries[at];
                        checkedBlocks.Add($"{r.Id} {day.Weekday} {e.StationId}");
                        Assert.That(e.ArriveByStartHour, Is.EqualTo(ordinary.ArriveByStartHour),
                                    $"'{r.Id}' on {day.Weekday}: {e.StationId} at {e.StartHour} is arrive-by " +
                                    $"{e.ArriveByStartHour} where the ordinary day's same block is {ordinary.ArriveByStartHour}");
                    }
                }
            }
            Assert.That(checkedBlocks, Is.Not.Empty, "no weekly tavern block was checked");
        }

        /// <summary>Owner 2026-12-15: Marguerite shuts the store at 17:30 (it was 18:30), so she has an evening before
        /// the tavern. Her day, the store's front (its displays come in) and its shelves (the islanders' buying ends)
        /// all say the same hour. Since 2026-12-19 she turns the board to CLOSED herself, and since 2026-12-20 her closing
        /// is acted out: her last block at the store starts before 17:30 (she is busy along the front), turns the board
        /// (StoreClosingActedOutTests holds the turn at 17:30 on every day), and the block after it takes her away.</summary>
        [Test]
        public void TheStoreShutsAtHalfPastFive_InHerDay_ItsFront_AndItsShelves()
        {
            const float Shuts = 17.5f;
            RoutineDef marguerite = _routines.Single(r => r.Id == "routine.marguerite_leblanc");
            int last = System.Array.FindLastIndex(marguerite.Entries,
                                                  e => e.StationId == StPetersRoutines.StationStoreCounter);
            Assert.That(last, Is.GreaterThanOrEqualTo(0).And.LessThan(marguerite.Entries.Length - 1),
                        "her day has a last block at the store, and a block after it");
            RoutineEntry shut = marguerite.Entries[last];
            Assert.That(shut.StartHour, Is.LessThan(Shuts), "she is out at the front before 17:30");
            Assert.That(shut.ArriveByStartHour, Is.True, "she is at the front by the block's hour, not setting off");
            Assert.That(shut.Doing, Is.InstanceOf<NpcChoreographyActivityDef>(), "that block turns the board");
            Assert.That(((NpcChoreographyActivityDef)shut.Doing).TurnsToOpen, Is.False, "to CLOSED");
            Assert.That(marguerite.Entries[last + 1].StationId, Is.Not.EqualTo(StPetersRoutines.StationStoreCounter),
                        "and after it she leaves the store");
            Assert.That(marguerite.Entries[last + 1].StartHour, Is.GreaterThan(Shuts),
                        "not before the board is turned and the goods are in");

            var front = AssetDatabase.LoadAssetAtPath<StoreFrontDef>(
                "Assets/_Project/Data/Resources/StoreFronts/StPetersGeneralStoreFront.asset");
            var shelves = AssetDatabase.LoadAssetAtPath<IslandStoreShelvesDef>(
                "Assets/_Project/Data/Resources/IslandSupply/Shelves/StPetersStoreShelves.asset");
            Assert.That(front, Is.Not.Null);
            Assert.That(shelves, Is.Not.Null);
            Assert.That(front.ClosesHour, Is.EqualTo(Shuts), "the displays come in when she shuts up");
            Assert.That(shelves.ClosesHour, Is.EqualTo(Shuts), "the islanders' buying ends when she shuts up");
        }

        /// <summary>Owner 2026-12-15: the store shuts earlier, and Eileen's and Junior's evenings start earlier, so that the tavern's
        /// people can have a fire on the sand AND be at the tavern door on their hour. Eileen, whose evening this
        /// moved, is at a fire some evening of the sample, and on every fire evening each tavern person at the fire
        /// is at the tavern door on their hour.</summary>
        [Test]
        public void OnAFireEvening_TheTavernPeopleAreAtTheFire_AndInOnTheirHour()
        {
            var fires = _gathered.GroupBy(x => (x.seed, x.day)).Where(g => g.Any(x => x.tavern)).ToArray();
            Assert.That(fires.Any(g => g.Any(x => x.who == "routine.eileen_doiron")), Is.True,
                        "Eileen is never at a fire in the sample:\n" + Summary());
            int checkedWalks = 0;
            foreach (var fire in fires)
                foreach (var x in fire.Where(x => x.tavern))
                    foreach (Walk w in _walks.Where(w => w.Seed == fire.Key.seed && w.Day == fire.Key.day && w.Who == x.who))
                    {
                        checkedWalks++;
                        Assert.That((w.AtDoor - w.Hour) * 60f, Is.LessThanOrEqualTo(LateMinutes), Line(w));
                    }
            Assert.That(checkedWalks, Is.GreaterThan(0), "no walk in from a fire was measured");
        }

        /// <summary>The fire is a gathering, not people taking turns at it: on at least one sampled evening three or
        /// more are standing at it at the same time (counted at each arrival: everybody already there and not yet
        /// gone), and every tavern person among them is at the tavern door on their hour.</summary>
        [Test]
        public void SomeFireEvening_HasThreeStandingAtTheFireTogether()
        {
            int best = 0;
            (int seed, int day) where = default;
            foreach (var fire in _gathered.GroupBy(x => (x.seed, x.day)))
            {
                var there = fire.ToList();
                int together = there.Max(s => there.Count(o => o.arrive <= s.arrive && o.leave > s.arrive));
                if (together <= best) continue;
                best = together;
                where = fire.Key;
            }
            Assert.That(best, Is.GreaterThanOrEqualTo(3),
                        "no sampled evening has three people at the fire at the same time:\n" + Summary());
            var people = _gathered.Where(x => x.seed == where.seed && x.day == where.day).ToArray();
            foreach (var x in people.Where(x => x.tavern))
                foreach (Walk w in _walks.Where(w => w.Seed == where.seed && w.Day == where.day && w.Who == x.who))
                    Assert.That((w.AtDoor - w.Hour) * 60f, Is.LessThanOrEqualTo(LateMinutes), Line(w));
            TestContext.WriteLine($"{best} together at the fire on seed {where.seed} day {where.day}: " +
                                  string.Join(", ", people.Select(x => $"{x.who} {Clock(x.arrive)}-{Clock(x.leave)}")));
        }

        /// <summary>Nobody stands at the tavern door waiting a turn, and nobody walks through anybody in the doorway:
        /// on every sampled evening, any two walk-ins reach the door at least <see cref="DoorGapSeconds"/> apart, so
        /// each reaches it, opens it and steps in as one movement. (The door itself never holds a walker: DoorSwing
        /// opens ahead of whoever is coming.)</summary>
        [Test]
        public void NoTwoWalkIns_ReachTheDoorTogether()
        {
            Assert.That(_doorings.Count, Is.GreaterThanOrEqualTo(_walks.Count), "the door times were not gathered");
            var close = new List<string>();
            float closest = float.PositiveInfinity;
            foreach (var evening in _doorings.GroupBy(x => (x.seed, x.day)))
            {
                var inOrder = evening.OrderBy(x => x.atDoor).ToArray();
                for (int k = 1; k < inOrder.Length; k++)
                {
                    if (inOrder[k].who == inOrder[k - 1].who) continue;
                    float gap = (inOrder[k].atDoor - inOrder[k - 1].atDoor) * _perHour;
                    closest = Mathf.Min(closest, gap);
                    if (gap < DoorGapSeconds)
                        close.Add(string.Format(CultureInfo.InvariantCulture, "seed {0} day {1}: {2} {3} then {4} {5}, {6:0.00} s apart",
                            evening.Key.seed, evening.Key.day, inOrder[k - 1].who, Clock(inOrder[k - 1].atDoor),
                            inOrder[k].who, Clock(inOrder[k].atDoor), gap));
                }
            }
            TestContext.WriteLine(string.Format(CultureInfo.InvariantCulture,
                "{0} walk-ins through the door; the closest two on one evening are {1:0.0} s apart", _doorings.Count, closest));
            Assert.That(close, Is.Empty, $"{close.Count} pairs reach the tavern door together:\n" +
                                         string.Join("\n", close.Take(25)));
        }

        /// <summary>EarlyMinutes brings an arrive-by hour forward, and only that: never onto the block before, never
        /// for a block that is not arrive-by.</summary>
        [Test]
        public void EarlyMinutes_BringsOnlyAnArriveByHourForward_NeverOntoTheBlockBefore()
        {
            var early = new RoutineEntry { ArriveByStartHour = true, EarlyMinutes = 12f };
            Assert.That(RoutinePlanner.EarlyHour(21.5f, 20f, early), Is.EqualTo(21.3f).Within(1e-4f));
            Assert.That(RoutinePlanner.EarlyHour(21.5f, 21.4f, early), Is.EqualTo(21.5f), "would land on the block before");
            Assert.That(RoutinePlanner.EarlyHour(21.5f, 20f, new RoutineEntry { EarlyMinutes = 12f }), Is.EqualTo(21.5f),
                        "not arrive-by");
            Assert.That(RoutinePlanner.EarlyHour(21.5f, 20f, new RoutineEntry { ArriveByStartHour = true }), Is.EqualTo(21.5f));
        }

        [Test]
        public void NoWalkIn_GoesOnPastTheDoorAndBack()
        {
            Walk[] past = _walks.Where(w => w.TurnedAway > TurnAwayMetres).ToArray();
            Assert.That(past, Is.Empty,
                        $"{past.Length} of {_walks.Count} walks into the tavern turn away from the door after coming " +
                        $"within {NearDoorMetres} m of it:\n" + string.Join("\n", past.Take(25).Select(Line)));
        }
    }
}

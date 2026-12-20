using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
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
    /// <b>JUNIOR DIGS AT WORK</b> (owner 2026-12-15). His flats blocks name the clam digger's work: the beach clam
    /// dig's own clip and tool, turn after turn while he stands at the head of the flats, and nothing once his hour
    /// takes him off them. Planned as the game plans him (the authored day, the beach's varied day, his Wednesday
    /// crossing) over the first week and a spread of world seeds, against the stations, lanes and ground the St
    /// Peters scene ships (opened read-only and closed without saving).
    ///
    /// <para>Also written to the log, not held: how often the flats head is under the tide law's water while he is
    /// at work there, and how many evenings a beach clam dig follows his day on the flats. No tide rule is made
    /// here.</para>
    /// </summary>
    public class JuniorFlatsDigTests
    {
        const string ScenePath = "Assets/_Project/Scenes/StPeters.unity";
        const string LibraryPath = "Assets/_Project/Resources/BeachLifeLibrary.asset";
        const string RoutinePath = "Assets/_Project/Data/Routines/JuniorPoirierRoutine.asset";
        const string DigPath = "Assets/_Project/Data/NPCs/Activities/FlatsDigActivity.asset";
        const string BucketPath = "Assets/_Project/Data/NPCs/Activities/FlatsDigBucketActivity.asset";
        const string ClamDigPath = "Assets/_Project/Data/Beaches/BeachClamDig.asset";
        const string SkinPath = "Assets/_Project/Data/Characters/Skin/junior_poirier.asset";
        const string Region = "region.st_peters";
        const string Junior = "routine.junior_poirier";
        const int Days = 7;

        static readonly int[] Seeds = { 4242, 0, 1, 7, 42, 99, 1234, 2026, 31337, 65535, -1, 8675309 };

        /// <summary>A sample every this many game minutes.</summary>
        const float StepMinutes = 1f;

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

        /// <summary>One planned day of his.</summary>
        struct Day
        {
            public int Seed, Index;
            public string Outing;
            public BeachActivityKind OutingKind;
            public RoutinePlan Plan;
            public RoutineStop[] Stops;
            public Sky Sky;
        }

        byte[] _sceneBytes;
        Scene _scene;
        bool _openedHere;
        GameConfig _cfg;
        float _perHour;
        ITidalTerrain _terrain;
        RoutineLanes _lanes;
        RoutineStations _stations;
        RoutineDef _junior;
        NpcStandingActivityDef _dig;
        NpcChoreographyActivityDef _bucket;
        BeachActivityDef _clamDig;
        readonly List<Day> _days = new List<Day>();

        [OneTimeSetUp]
        public void PlanHisWeeks()
        {
            _junior = AssetDatabase.LoadAssetAtPath<RoutineDef>(RoutinePath);
            _dig = AssetDatabase.LoadAssetAtPath<NpcStandingActivityDef>(DigPath);
            _bucket = AssetDatabase.LoadAssetAtPath<NpcChoreographyActivityDef>(BucketPath);
            Assert.That(_bucket, Is.Not.Null, BucketPath);
            _clamDig = AssetDatabase.LoadAssetAtPath<BeachActivityDef>(ClamDigPath);
            Assert.That(_junior, Is.Not.Null, RoutinePath);
            Assert.That(_dig, Is.Not.Null, DigPath);
            Assert.That(_clamDig, Is.Not.Null, ClamDigPath);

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

            RoutineDef[] routines = villagers.Select(v => v.Routine)
                                             .Where(r => r != null && r.RegionId == Region)
                                             .GroupBy(r => r.Id).Select(g => g.First())
                                             .OrderBy(r => r.Id, System.StringComparer.Ordinal).ToArray();
            Assert.That(routines.Any(r => r.Id == Junior), Is.True, "Junior lives in the scene");
            var library = AssetDatabase.LoadAssetAtPath<BeachLifeLibrary>(LibraryPath);
            Assert.That(library, Is.Not.Null, LibraryPath);

            // His place among those whose day can reach the sand, as the director ranks them.
            int rank = -1;
            foreach (RoutineDef r in routines)
            {
                if (BeachPlanning.CouldEverGo(r, library.Activities, Region)) rank++;
                if (r.Id == Junior) break;
            }

            _cfg = ScriptableObject.CreateInstance<GameConfig>();
            _perHour = _cfg.SecondsPerDay / RoutineSchedule.HoursPerDay;
            RoutineDef junior = routines.First(r => r.Id == Junior);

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
                    string problem;
                    RoutineEntry[] entries = RoutineLegs.EntriesFor(junior, day, _cfg.DaysPerWeek, out int weekly);
                    RoutineStop[] stops;
                    string outing = "(authored day)";
                    BeachActivityKind kind = default;
                    if (junior.SpansRegionsIn(entries))
                    {
                        var deps = new float[entries.Length];
                        RoutineLegs.DepartureHours(junior, entries, weekly, day, seed, deps);
                        stops = RoutinePlanner.OwnRegionStops(junior, entries, deps, _stations, out problem);
                        Assert.That(stops, Is.Not.Null, problem);
                        outing = "(crossing day)";
                    }
                    else
                    {
                        RoutineStop[] authored = RoutinePlanner.ResolveStops(junior, _stations, _lanes, seed, out problem);
                        Assert.That(authored, Is.Not.Null, problem);
                        stops = authored;
                        Season season = GameCalendar.AtDay(day, _cfg.DaysPerSeason, _cfg.StartDayOfYear).Season;
                        var beachDay = new BeachDay(seed, day, season, _perHour);
                        if (BeachPlanning.TryPlanDay(junior.Id, authored, _lanes, junior.WalkSpeedMetresPerSecond,
                                                     library.Activities, Region, System.Math.Max(0, rank), _terrain,
                                                     sky, beachDay, out RoutineStop[] varied, out BeachOuting went))
                        {
                            stops = varied;
                            outing = went.Activity.Id;
                            kind = went.Activity.Kind;
                        }
                    }
                    RoutinePlan plan = RoutinePlanner.BuildFromStops(junior.Id, stops, _lanes,
                                                                     junior.WalkSpeedMetresPerSecond,
                                                                     junior.CatchUpSpeedMetresPerSecond, out _,
                                                                     out problem, _perHour);
                    Assert.That(plan, Is.Not.Null, problem);
                    _days.Add(new Day
                    {
                        Seed = seed, Index = day, Outing = outing, OutingKind = kind, Plan = plan, Stops = stops,
                        Sky = sky,
                    });
                }
            }
            Debug.Log("[JuniorFlatsDig] " + Report());
        }

        [OneTimeTearDown]
        public void CloseTheVillageUnsaved()
        {
            if (_openedHere && _scene.IsValid()) EditorSceneManager.CloseScene(_scene, true);
            if (_cfg != null) Object.DestroyImmediate(_cfg);
            CollectionAssert.AreEqual(_sceneBytes, System.IO.File.ReadAllBytes(ScenePath),
                                      "reading the village must never write the scene");
        }

        static bool IsFlatsWork(RoutineEntry e) =>
            e.StationId == StPetersRoutines.StationFlatsDig && e.Activity == RoutineActivity.Work;

        [Test]
        public void EveryFlatsWorkBlock_NamesTheDig_AndNoOtherBlockDoes()
        {
            var all = new List<RoutineEntry>(_junior.Entries);
            if (_junior.WeeklyDays != null)
                foreach (var weekly in _junior.WeeklyDays) all.AddRange(weekly.Entries);
            Assert.That(all.Count(IsFlatsWork), Is.GreaterThanOrEqualTo(3), "his two flats blocks and Wednesday's afternoon");
            foreach (RoutineEntry e in all)
            {
                string at = $"{e.StationId} at {e.StartHour.ToString(CultureInfo.InvariantCulture)}";
                // Since 2026-12-20 the dig fills a bucket (JuniorClamBucketTests): the same clip and tool, in loops.
                if (IsFlatsWork(e)) Assert.That(e.Doing, Is.SameAs(_bucket), "digs at work: " + at);
                else Assert.That(e.Doing, Is.Not.SameAs(_bucket), "digs only at work on the flats: " + at);
                Assert.That(e.Doing, Is.Not.SameAs(_dig), "the bare dig is the bucket work's now: " + at);
            }
        }

        [Test]
        public void TheDig_IsTheBeachClamDigsOwnClipAndTool_AndHisSkinDrawsIt()
        {
            Assert.That(_dig.Id, Is.EqualTo("npc_activity.flats_dig"));
            Assert.That(_dig.Rotation.Clips, Is.Not.Empty);
            foreach (NpcClipChoice choice in _dig.Rotation.Clips)
            {
                Assert.That(choice.StateKey, Is.EqualTo(_clamDig.WorkState), "the beach dig's clip");
                Assert.That(choice.HeldProp, Is.SameAs(_clamDig.HeldProp), "the beach dig's tool");
                Assert.That(choice.Weight, Is.GreaterThan(0f));
            }
            var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(SkinPath);
            Assert.That(skin, Is.Not.Null, SkinPath);
            var lengths = new TavernClipSchedule.SkinClipLengths(skin);
            Assert.That(lengths.TryClip(_clamDig.WorkState, out float seconds, out bool loop), Is.True,
                        "his skin draws the dig");
            Assert.That(loop, Is.True, "the dig is a loop, played whole cycles through the turn");
            Assert.That(_dig.Rotation.TurnSeconds, Is.GreaterThanOrEqualTo(seconds * 4f), "several digs a turn");
            Assert.That(_dig.TurnDegrees, Is.EqualTo(0f), "he faces as the flats head says");
            Assert.That(_dig.StepMetres, Is.EqualTo(0f), "drawn on his station");
            ChoreoStep digging = _bucket.Loop.Single(s => s.State == _clamDig.WorkState);
            Assert.That(digging.HeldProp, Is.SameAs(_clamDig.HeldProp), "the bucket work digs with the beach dig's tool");
            Assert.That(digging.At, Is.EqualTo(Vector2.zero), "on his station");
        }

        /// <summary>Every minute he is drawn digging he is standing at the flats head inside a flats block; every
        /// day he is digging there a quarter of an hour before his hour; and from his hour on he never digs again
        /// that day (a beach outing's own dig is the beach's, not this one).</summary>
        [Test]
        public void HeDigsAtTheFlatsHead_UpToHisHour_AndNeverAfterIt()
        {
            Assert.That(_stations.TryFind(StPetersRoutines.StationFlatsDig, out RoutineStationEntry flats), Is.True);
            var problems = new StringBuilder();
            foreach (Day d in _days)
            {
                int lastFlats = -1;
                for (int j = 0; j < d.Stops.Length; j++)
                    if (d.Stops[j].Station.Id == StPetersRoutines.StationFlatsDig &&
                        d.Stops[j].Activity == RoutineActivity.Work) lastFlats = j;
                Assert.That(lastFlats, Is.GreaterThanOrEqualTo(0), $"seed {d.Seed} day {d.Index}: a flats block");
                Assert.That(lastFlats + 1, Is.LessThan(d.Stops.Length));
                float hisHour = d.Stops[lastFlats + 1].DepartureHour;

                RoutinePose before = d.Plan.SampleAt(hisHour - 0.25f, _perHour);
                if (before.Walking || !ReferenceEquals(d.Plan.DoingAt(before.BlockIndex), _bucket))
                    problems.AppendLine($"seed {d.Seed} day {d.Index} ({d.Outing}): not digging a quarter hour before {hisHour:F3}");

                for (float h = 0f; h < 24f; h += StepMinutes / 60f)
                {
                    RoutinePose pose = d.Plan.SampleAt(h, _perHour);
                    bool digs = !pose.Walking && ReferenceEquals(d.Plan.DoingAt(pose.BlockIndex), _bucket);
                    if (!digs) continue;
                    if (h >= hisHour)
                        problems.AppendLine($"seed {d.Seed} day {d.Index}: digging at {h:F3}, after his hour {hisHour:F3}");
                    else if (Vector2.Distance(pose.Position - _bucket.StartAt, flats.Position) > 0.5f)
                        problems.AppendLine($"seed {d.Seed} day {d.Index}: digging at {h:F3} {pose.Position} off the flats head");
                }
            }
            Assert.That(problems.Length, Is.EqualTo(0), problems.ToString());
        }

        /// <summary>The report: per sampled day, the minutes the flats head's ground is under the tide law's water
        /// while he is at work there, the highest water over the ground then, and the evening's beach outing.</summary>
        string Report()
        {
            _stations.TryFind(StPetersRoutines.StationFlatsDig, out RoutineStationEntry flats);
            float ground = _terrain.ElevationAt(flats.Position);
            var sb = new StringBuilder();
            sb.Append(string.Format(CultureInfo.InvariantCulture,
                "flats head {0} ground {1:F3} m; tide mean {2:F2} amplitude {3:F2}. ", flats.Position, ground,
                StPetersBuilder.TideMean, StPetersBuilder.TideAmplitude));
            int days = 0, wetDays = 0, clamEvenings = 0;
            float wetMinutes = 0f, workMinutes = 0f, worst = float.NegativeInfinity;
            foreach (Day d in _days)
            {
                days++;
                if (d.OutingKind == BeachActivityKind.Dig) clamEvenings++;
                float dayWet = 0f;
                for (float h = 0f; h < 24f; h += StepMinutes / 60f)
                {
                    RoutinePose pose = d.Plan.SampleAt(h, _perHour);
                    if (pose.Walking || !ReferenceEquals(d.Plan.DoingAt(pose.BlockIndex), _bucket)) continue;
                    workMinutes += StepMinutes;
                    double t = (d.Index + h / 24.0) * _cfg.SecondsPerDay;
                    float over = d.Sky.WaterLevelAt(t) - ground;
                    worst = Mathf.Max(worst, over);
                    if (over > 0f) { wetMinutes += StepMinutes; dayWet += StepMinutes; }
                }
                if (dayWet > 0f) wetDays++;
            }
            sb.Append(string.Format(CultureInfo.InvariantCulture,
                "{0} days: digging {1:F0} min, of it under water {2:F0} min ({3:P0}) on {4} days; most water over " +
                "his feet {5:F2} m; beach clam-dig evenings after the flats {6}. Outings: {7}",
                days, workMinutes, wetMinutes, workMinutes > 0f ? wetMinutes / workMinutes : 0f, wetDays, worst,
                clamEvenings,
                string.Join(", ", _days.GroupBy(x => x.Outing).OrderBy(g => g.Key)
                                       .Select(g => g.Key + " " + g.Count()))));
            return sb.ToString();
        }
    }
}

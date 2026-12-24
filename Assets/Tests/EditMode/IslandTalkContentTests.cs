using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// What St Peters' neighbours say, held against St Peters itself: the shipped scene's stations and lanes, each
    /// person's own day, its tide, fog and wind. What each line CLAIMS is read from the writer's sheet
    /// (<c>Fixtures/neighbour-talk-claims.json</c>) and checked with this class's own sums, not the chooser's.
    /// </summary>
    public class IslandTalkContentTests
    {
        const string ScenePath = "Assets/_Project/Scenes/StPeters.unity";
        const string WindPath = "Assets/_Project/Data/Wind/Wind_StPeters.asset";
        const string ClaimsPath = "Assets/Tests/EditMode/Fixtures/neighbour-talk-claims.json";
        const string Here = "region.st_peters";
        const float Step = 0.25f, Tiny = 1e-3f;
        static readonly string[] DayNames = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };

        [Serializable] class Claims { public Claim[] Rows; }
        [Serializable] class Claim
        {
            public string Id, Place, Deed;
            public int Day;
            public float From, To;
            public string[] Must, Also;
        }

        struct Stand { public string Station; public Vector2 At; public bool Present; }

        class Person
        {
            public RoutineDef Routine;
            public KeeperRound Keeper;
            public string Region;
            public readonly Dictionary<int, RoutinePlan> Days = new Dictionary<int, RoutinePlan>();
        }

        static readonly FieldInfo StationIds = typeof(RoutinePlan).GetField("StationIds", BindingFlags.Instance | BindingFlags.NonPublic);

        Scene _scene;
        bool _openedHere;
        RoutineStations _stations;
        RoutineLanes _lanes;
        EnvironmentService _env;
        SerializedObject _envData;
        Object _windBefore;
        GameConfig _config;
        float _perDay, _perHour;
        readonly Dictionary<string, Person> _people = new Dictionary<string, Person>();
        Dictionary<string, Claim> _claims;
        NeighbourTalkDef[] _talks;
        NeighbourTalkSettings _set;
        NeighbourTalkFakes.Clock _clock;
        readonly List<Object> _made = new List<Object>();

        [OneTimeSetUp]
        public void Load()
        {
            _scene = SceneManager.GetSceneByPath(ScenePath);
            _openedHere = !_scene.isLoaded;
            if (_openedHere) _scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            foreach (GameObject root in _scene.GetRootGameObjects())
            {
                if (_lanes == null) _lanes = root.GetComponentInChildren<RoutineLanes>(true);
                if (_stations == null) _stations = root.GetComponentInChildren<RoutineStations>(true);
                if (_env == null) _env = root.GetComponentInChildren<EnvironmentService>(true);
                foreach (VillagerRoutine v in root.GetComponentsInChildren<VillagerRoutine>(true))
                {
                    var routine = new SerializedObject(v).FindProperty("_routine").objectReferenceValue as RoutineDef;
                    if (routine != null && routine.Npc != null) _people[routine.Npc.Id] = new Person { Routine = routine, Region = v.RegionHere };
                }
                foreach (KeeperRound k in root.GetComponentsInChildren<KeeperRound>(true))
                    if (k.Routine != null && k.Routine.Npc != null) _people[k.Routine.Npc.Id] = new Person { Routine = k.Routine, Keeper = k };
            }
            // the visitors are stood up when the scene is entered, from this catalog
            foreach (RoutineDef r in Resources.Load<RegionVisitorCatalog>(RegionVisitorCatalog.ResourcePath).Routines)
            {
                var regions = new List<string>();
                RoutineVisits.VisitedRegions(r, regions);
                if (r.Npc != null && regions.Contains(Here)) _people[r.Npc.Id] = new Person { Routine = r, Region = Here };
            }
            Assert.IsNotNull(_lanes, "the scene has no RoutineLanes");
            Assert.IsNotNull(_stations, "the scene has no RoutineStations");
            Assert.IsNotNull(_env, "the scene has no EnvironmentService");
            _envData = new SerializedObject(_env);
            _config = (GameConfig)_envData.FindProperty("_config").objectReferenceValue;
            _windBefore = _envData.FindProperty("_windProfileAsset").objectReferenceValue;
            _perDay = _config.SecondsPerDay;
            _perHour = _perDay / RoutineSchedule.HoursPerDay;
            _claims = JsonUtility.FromJson<Claims>(File.ReadAllText(ClaimsPath)).Rows.ToDictionary(r => r.Id);
        }

        [OneTimeTearDown]
        public void Close()
        {
            if (_env != null) WindOf(_windBefore);
            if (_openedHere && _scene.IsValid()) EditorSceneManager.CloseScene(_scene, true);
        }

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            NeighbourTalk.Use(null, null);
            _talks = NeighbourTalk.People.ToArray();
            _set = NeighbourTalk.Settings;
            _clock = new NeighbourTalkFakes.Clock { Config = _config };
            WindOf(_windBefore);
        }

        [TearDown]
        public void TearDown()
        {
            WindOf(_windBefore);
            NeighbourTalk.Use(null, null);
            GameServices.Reset();
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        /// <summary>Swap the wind in memory; the scene is never saved.</summary>
        void WindOf(Object profile)
        {
            _envData.Update();
            _envData.FindProperty("_windProfileAsset").objectReferenceValue = profile;
            _envData.ApplyModifiedPropertiesWithoutUndo();
        }

        void MeantWind()
        {
            var wind = AssetDatabase.LoadAssetAtPath<WindProfileDef>(WindPath);
            Assert.IsNotNull(wind, WindPath);
            WindOf(wind);
        }

        // ---- where people are ------------------------------------------------------------------------

        Stand Where(string npcId, int day, float hour)
        {
            var nowhere = new Stand();
            if (!_people.TryGetValue(npcId, out Person p)) return nowhere;
            if (p.Keeper != null)
            {
                RoutineEntry[] e = p.Routine.Entries;
                if (!KeeperDay.TryPose(e, p.Keeper.Stops, hour, _perHour, p.Routine.WalkSpeedMetresPerSecond, out KeeperDay.Pose k)) return nowhere;
                return new Stand { Present = true, At = k.At, Station = k.Walking ? null : e[KeeperDay.BlockAt(e, hour)].StationId };
            }
            if (!p.Days.TryGetValue(day, out RoutinePlan plan)) p.Days[day] = plan = PlanOf(p, day);
            if (plan == null) return nowhere;
            RoutineEntry[] today = RoutineLegs.EntriesFor(p.Routine, day, 7, out _);
            if (p.Region != p.Routine.RegionId || p.Routine.SpansRegionsIn(today))
            {
                var ctx = new RoutineLegContext { WorldSeed = _env.WorldSeed, SecondsPerGameHour = _perHour, DaysPerWeek = 7 };
                RoutineWhereabouts w = RoutineLegs.Resolve(p.Routine, day * 24.0 + hour, ctx);
                if (w.InTransit || w.RegionId != p.Region || w.Crossing != null) return nowhere;
            }
            RoutinePose pose = plan.SampleAt(hour, _perHour);
            pose = NpcChoreographyActivityDef.Choreograph(plan, in pose, hour, _perHour, out _);
            var ids = (string[])StationIds.GetValue(plan);
            return new Stand { Present = true, At = pose.Position,
                Station = pose.Walking || pose.BlockIndex < 0 || pose.BlockIndex >= ids.Length ? null : ids[pose.BlockIndex] };
        }

        /// <summary>The day as <see cref="VillagerRoutine"/> plans it: here, over a crossing, or as a visitor.</summary>
        RoutinePlan PlanOf(Person p, int day)
        {
            RoutineDef r = p.Routine;
            RoutineEntry[] entries = RoutineLegs.EntriesFor(r, day, 7, out int weekly);
            bool visitor = p.Region != r.RegionId;
            string problem;
            RoutineStop[] stops;
            if (!visitor && !r.SpansRegionsIn(entries))
            {
                RoutinePlan plain = RoutinePlanner.Build(r, _stations, _lanes, _env.WorldSeed, out _, out problem, _perHour);
                Assert.IsNotNull(plain, r.Id + ": " + problem);
                return plain;
            }
            if (visitor || RoutineVisits.DayUsesPassage(r, entries))
            {
                var ctx = new RoutineLegContext { WorldSeed = _env.WorldSeed, SecondsPerGameHour = _perHour, DaysPerWeek = 7 };
                var window = new List<RoutineSegment>();
                RoutineLegs.BuildWindow(r, day, ctx, window);
                stops = RoutineVisits.StopsIn(r, p.Region, day, 7, window, _stations, out problem);
            }
            else
            {
                var deps = new float[entries.Length];
                RoutineLegs.DepartureHours(r, entries, weekly, day, _env.WorldSeed, deps);
                stops = RoutinePlanner.OwnRegionStops(r, entries, deps, _stations, out problem);
            }
            if (stops == null || stops.Length < 2) return null;
            return RoutinePlanner.BuildFromStops(r.Id, stops, _lanes, r.WalkSpeedMetresPerSecond, r.CatchUpSpeedMetresPerSecond,
                                                 out _, out problem, _perHour);
        }

        // ---- what is so, by this class's own sums ------------------------------------------------------

        double T(int day, double hour) => Math.Max(0, day * 24.0 + hour) * _perHour;
        float Sea(int day, double hour) => _env.TideHeightAt(T(day, hour));
        float View(int day, double hour) => _env.VisibilityAt(T(day, hour));
        float Blow(int day, double hour) => _env.WaveWindAt(T(day, hour)).Wind.magnitude;

        float LowOf(int day) => Enumerable.Range(0, 24 * 12).Min(i => Sea(day, i / 12.0));

        bool LowWithin(int day, double hour, double hours)
        {
            for (double h = hour - hours; h <= hour + hours; h += 0.05)
                if (Sea(day, h) <= Sea(day, h - 0.1) && Sea(day, h) <= Sea(day, h + 0.1)) return true;
            return false;
        }

        bool AnyIn(int day, double from, double to, Func<double, bool> so)
        {
            for (double h = from; h <= to + 1e-6; h += 0.1) if (so(h)) return true;
            return false;
        }

        bool IsSo(string must, int day, float hour, NeighbourTalkFakes.Save save)
        {
            int monday = day - day % 7;
            switch (must)
            {
                case "fog": return View(day, hour) < 0.65f;
                case "no fog": return View(day, hour) >= 0.65f;
                case "clear": return View(day, hour) >= 0.85f;
                case "lifts by 14:30": return hour < 14.5f && View(day, 14.5) >= 0.65f;
                case "was fog 10:30-12:00": return hour >= 12f && AnyIn(day, 10.5, 12, h => View(day, h) < 0.65f);
                case "was fog 11:30-13:30": return hour >= 13.5f && AnyIn(day, 11.5, 13.5, h => View(day, h) < 0.65f);
                case "making": return Sea(day, hour + 0.1) > Sea(day, hour);
                case "going": return Sea(day, hour + 0.1) < Sea(day, hour);
                case "low": return LowWithin(day, hour, 0.85);
                case "low at 09:08": return LowWithin(day, 9.0 + 8.0 / 60.0, 0.25);
                case "covered": return Sea(day, hour) > 0f;
                case "bare": return Sea(day, hour) <= 0f;
                case "lowest of the week": return Enumerable.Range(monday, 7).All(d => LowOf(d) >= LowOf(day) - 1e-4f);
                case "tides shrink all week": return Enumerable.Range(monday + 1, 6).All(d => LowOf(d) > LowOf(d - 1));
                case "smaller than Monday": return LowOf(day) > LowOf(monday);
                case "wind easy": return Blow(day, hour) < 3.6f;
                case "blowing": return AnyIn(day, hour - 1, hour + 1, h => Blow(day, h) >= 8f);
                case "blow coming": return AnyIn(day, hour, hour + 5, h => Blow(day, h) >= 8f);
                case "blew last night": return AnyIn(day - 1, 20, 30, h => Blow(day - 1, h) >= 11f);
                case "dory on the slip": return SlipDoryStory.IsOnTheSlip(save);
                case "names a day": return day < 7;
                default: throw new ArgumentException("the sheet claims '" + must + "' and no sum here can tell");
            }
        }

        // ---- the sweep ---------------------------------------------------------------------------------

        /// <summary>A save in which everything this line needs has been done today, and nothing else.</summary>
        NeighbourTalkFakes.Save SaveFor(in NeighbourLine line, string npcId, int day)
        {
            var save = new NeighbourTalkFakes.Save();
            foreach (NeighbourDeedDef d in line.Needs ?? Array.Empty<NeighbourDeedDef>())
                NeighbourTalkFakes.Do(d, save, npcId, day, _perDay);
            return save;
        }

        /// <summary>Every quarter of an hour from <paramref name="days"/> at which the line may be said.</summary>
        IEnumerable<(int day, float hour, NeighbourTalkFakes.Save save)> Moments(NeighbourTalkDef who, int index, int days)
        {
            NeighbourLine line = who.Lines[index];
            string id = who.Npc.Id;
            for (int day = 0; day < days; day++)
            {
                NeighbourTalkFakes.Save save = SaveFor(line, id, day);
                var him = new NeighbourTalk.Listener("p1", save, save, _perDay);
                for (float hour = 0f; hour < 24f; hour += Step)
                {
                    Stand at = Where(id, day, hour);
                    if (!at.Present) continue;
                    (_clock.Day, _clock.Hour) = (day, hour);
                    if (NeighbourTalk.Fits(who, line, new TalkMoment(_clock, _env, _perDay, _set), at.Station, him, _set))
                        yield return (day, hour, save);
                }
            }
        }

        List<string> Untruths(NeighbourTalkDef who, int days)
        {
            var wrong = new List<string>();
            for (int i = 0; i < who.Lines.Length; i++)
            {
                NeighbourLine line = who.Lines[i];
                if (!_claims.TryGetValue(line.Id, out Claim c)) { wrong.Add(line.Id + " is not on the sheet"); continue; }
                if (c.Deed != "" && !(line.Needs ?? Array.Empty<NeighbourDeedDef>()).Any(d => d.Id == c.Deed))
                    wrong.Add(line.Id + " speaks of " + c.Deed + " and does not ask for it");
                if (c.Day == 0) continue;
                foreach ((int day, float hour, NeighbourTalkFakes.Save save) in Moments(who, i, days))
                {
                    string at = $"{line.Id} on {DayNames[day % 7]} of week {day / 7 + 1} at {hour:0.00}";
                    if (day % 7 + 1 != c.Day) wrong.Add(at + " is on the wrong day");
                    if (hour < c.From - Tiny || hour > c.To + Tiny) wrong.Add(at + $" is outside {c.From:0.00} to {c.To:0.00}");
                    string place = Where(who.Npc.Id, day, hour).Station;
                    if (place != c.Place) wrong.Add(at + " is said at " + (place ?? "no place") + ", not " + c.Place);
                    foreach (string must in c.Must)
                        if (!IsSo(must, day, hour, save)) wrong.Add(at + " claims '" + must + "'");
                    foreach (string also in c.Also)
                    {
                        string[] other = also.Split('@');
                        string there = Where(other[0], day, hour).Station;
                        if (there != other[1]) wrong.Add(at + " speaks of " + other[0] + " at " + other[1] + ", who is at " + (there ?? "no place"));
                    }
                }
            }
            return wrong;
        }

        NeighbourTalkDef Copy(NeighbourTalkDef def, Func<NeighbourLine, NeighbourLine> spoil)
        {
            NeighbourTalkDef copy = Object.Instantiate(def);
            _made.Add(copy);
            copy.Lines = def.Lines.Select(spoil).ToArray();
            return copy;
        }

        static string First(IEnumerable<string> all) => string.Join("\n", all.Take(25));

        // ---- the tests ---------------------------------------------------------------------------------

        [Test]
        public void TheTwentyPeople_AreAllHere_EachWithTheirOwnLines()
        {
            Assert.AreEqual(20, _talks.Length);
            Assert.AreEqual(20, _talks.Select(t => t.Npc.Id).Distinct().Count());
            CollectionAssert.IsEmpty(_talks.Where(t => !_people.ContainsKey(t.Npc.Id)).Select(t => t.Npc.Id), "nobody walks the island by that name");
            string[] ids = _talks.SelectMany(t => t.Lines).Select(l => l.Id).ToArray();
            CollectionAssert.AllItemsAreUnique(ids);
            CollectionAssert.AllItemsAreUnique(_talks.SelectMany(t => t.Lines).Select(l => l.Text));
            CollectionAssert.AreEquivalent(_claims.Keys, ids);
            Assert.IsTrue(_talks.All(t => t.Lines.Select(l => l.Id.Split('.')[0]).Distinct().Count() == 1), "each person's lines go by one name");
            Assert.AreEqual(20, _talks.Select(t => t.Lines[0].Id.Split('.')[0]).Distinct().Count(), "and no two people share it");
        }

        [Test]
        public void EveryLine_CanBeHeardInTheFirstWeek_ThoseOfAStrongWindOnlyWhenTheWindIsStPetersOwn()
        {
            HashSet<string> Heard(StringBuilder table)
            {
                var heard = new HashSet<string>();
                foreach (NeighbourTalkDef who in _talks.OrderBy(t => t.Id))
                {
                    var perDay = new int[7];
                    for (int i = 0; i < who.Lines.Length; i++)
                    {
                        int[] days = Moments(who, i, 7).Select(m => m.day).Distinct().ToArray();
                        foreach (int d in days) perDay[d]++;
                        if (days.Length > 0) heard.Add(who.Lines[i].Id);
                    }
                    table.AppendLine($"{who.Id.Split('.').Last(),-20}{string.Concat(perDay.Select(n => $"{n,5}"))}   of {who.Lines.Length}");
                }
                return heard;
            }
            string head = $"{"",-20}{string.Concat(DayNames.Select(d => $"{d,5}"))}\n";
            var now = new StringBuilder("LINES THAT CAN BE SAID, by person and day of the first week, the wind as the scene has it\n" + head);
            var meant = new StringBuilder("THE SAME with St Peters' own wind\n" + head);
            HashSet<string> withNow = Heard(now);
            MeantWind();
            HashSet<string> withMeant = Heard(meant);
            NeighbourLine[] all = _talks.SelectMany(t => t.Lines).ToArray();
            string[] silent = all.Where(l => !withNow.Contains(l.Id)).Select(l => l.Id).ToArray();
            TestContext.WriteLine(now + "\n" + meant + $"\n{silent.Length} silent in the scene's wind: {string.Join(", ", silent)}");
            CollectionAssert.IsEmpty(all.Where(l => !withMeant.Contains(l.Id)).Select(l => l.Id), "never to be heard in the first week");
            CollectionAssert.IsEmpty(all.Where(l => !withNow.Contains(l.Id) && !l.When.AsksStrongWind).Select(l => l.Id),
                "silent in the wind the scene has, and not for want of a strong wind");
        }

        [Test]
        public void NoLineIsSaid_WhenWhatItClaimsIsNotSo([Values(false, true)] bool meantWind)
        {
            if (meantWind) MeantWind();
            List<string> wrong = _talks.SelectMany(t => Untruths(t, 21)).ToList();
            Assert.AreEqual(0, wrong.Count, wrong.Count + " untrue moments in three weeks\n" + First(wrong));
        }

        [Test]
        public void TakeAnAskAway_AndTheSheetFindsTheLineOut(
            [Values("days", "week one", "hours", "place", "tide", "sky", "wind", "deed", "fog earlier")] string ask)
        {
            MeantWind();
            NeighbourLine Spoil(NeighbourLine l)
            {
                switch (ask)
                {
                    case "days": l.When.Days = 0; break;
                    case "week one": l.When.LastDay = 0; break;
                    case "hours": l.When.FromHour = l.When.ToHour = 0f; break;
                    case "place": l.Stations = null; l.When.FromHour = l.When.ToHour = 0f; break;
                    case "tide": l.When.Tide = 0; break;
                    case "sky": l.When.Sky = 0; break;
                    case "wind": l.When.Wind = 0; break;
                    case "deed": l.Needs = null; break;
                    case "fog earlier": l.When.FogEarlierFrom = l.When.FogEarlierTo = 0f; break;
                }
                return l;
            }
            bool Asks(NeighbourLine l) => ask switch
            {
                "week one" => l.When.LastDay > 0,
                "tide" => l.When.Tide != 0,
                "sky" => l.When.Sky != 0,
                "wind" => l.When.Wind != 0,
                "deed" => l.Needs != null && l.Needs.Length > 0,
                "fog earlier" => l.When.AsksFogEarlier,
                _ => true,
            };
            int found = 0;
            foreach (NeighbourTalkDef t in _talks.Where(t => t.Lines.Any(Asks)))
            {
                NeighbourTalkDef copy = Copy(t, Spoil);
                copy.Lines = copy.Lines.Where((_, i) => Asks(t.Lines[i])).ToArray();
                found += Untruths(copy, 21).Count;
                if (found > 0) break;
            }
            Assert.Greater(found, 0, "no line needs its '" + ask + "' ask, or nothing here would notice");
        }

        [Test]
        public void OfOneDeed_AtMostThreeSpeakInADay_AndEveryoneHasATurnInAWeek()
        {
            var speakers = new Dictionary<NeighbourDeedDef, List<string>>();
            foreach (NeighbourTalkDef t in _talks)
                foreach (NeighbourDeedDef d in t.Lines.SelectMany(l => l.Needs ?? Array.Empty<NeighbourDeedDef>()).Distinct())
                {
                    if (!speakers.TryGetValue(d, out List<string> list)) speakers[d] = list = new List<string>();
                    list.Add(t.Npc.Id);
                }
            Assert.Greater(speakers.Count(s => s.Value.Count > 3), 5, "many speak of the same deeds, or this proves nothing");
            foreach (KeyValuePair<NeighbourDeedDef, List<string>> s in speakers)
            {
                if (s.Key.Kind == NeighbourDeedKind.GaveThemToday) continue;   // each of them says it only of what THEY were given
                Assert.IsTrue(s.Value.Count <= 3 || (s.Key.SpeakersPerDay >= 1 && s.Key.SpeakersPerDay <= 3), s.Key.Id + " may be spoken of by all at once");
                foreach (int seed in new[] { _env.WorldSeed, 1, 42, 2026 })
                {
                    var spoke = new HashSet<string>();
                    for (int day = 0; day < 7; day++)
                    {
                        string[] today = s.Value.Where(n => NeighbourTalk.IsTheirTurn(s.Key, n, seed, day)).ToArray();
                        Assert.LessOrEqual(today.Length, 3, $"{s.Key.Id}, seed {seed}, day {day}");
                        spoke.UnionWith(today);
                    }
                    Assert.AreEqual(s.Value.Count, spoke.Count, $"{s.Key.Id}, seed {seed}: somebody never has a turn");
                }
            }
        }

        [Test]
        public void EveryTalkOverheard_FindsBothPeopleStandingThere_OnSomeDayOfTheWeek()
        {
            MeantWind();
            var library = Resources.Load<ConversationLibrary>("ConversationLibrary");
            ConversationDef[] talks = library.Conversations.Where(c => c != null && c.RegionId == Here).ToArray();
            Assert.Greater(talks.Length, 22);
            bool PlaysOn(ConversationDef c, int day)
            {
                (_clock.Day, _clock.Hour) = (day, ConversationSchedule.StartHourFor(_env.WorldSeed, day, c.Id, c.EarliestHour, c.LatestHour));
                for (; _clock.Hour <= c.LatestHour + Tiny; _clock.Hour += 1f / 60f)
                {
                    if (!new TalkMoment(_clock, _env, _perDay, _set).Fits(c.When)) continue;
                    if (!_stations.TryFind(c.StationId, out RoutineStationEntry s)) return false;
                    if (c.Participants.All(p => { Stand at = Where(p.Id, day, _clock.Hour); return at.Present && Vector2.Distance(at.At, s.Position) <= c.RadiusMetres; }))
                        return true;
                }
                return false;
            }
            var table = new StringBuilder("OVERHEARD, days of the first week it can play\n");
            var never = new List<string>();
            foreach (ConversationDef c in talks.OrderBy(c => c.Id))
            {
                string days = string.Join(" ", Enumerable.Range(0, 7).Where(d => PlaysOn(c, d)).Select(d => DayNames[d]));
                table.AppendLine($"{c.Id,-60}{(days == "" ? "NEVER" : days)}");
                if (days == "") never.Add(c.Id);
            }
            TestContext.WriteLine(table);
            CollectionAssert.IsEmpty(never);

            ConversationDef moved = Object.Instantiate(talks.First(c => c.When.Count > 0));
            _made.Add(moved);
            moved.EarliestHour = 3f; moved.LatestHour = 3.2f;
            Assert.IsFalse(Enumerable.Range(0, 7).Any(d => PlaysOn(moved, d)), "at three in the morning they are in bed, and this must see it");
        }

        [Test]
        public void JuniorAndEileen_SpeakOfTheTide_OnlyWhenItIsTrue()
        {
            ConversationDef talk = Resources.Load<ConversationLibrary>("ConversationLibrary").Conversations.Single(c => c.Id == "conversation.st_peters.flats_tide");
            int said = 0;
            for (int day = 0; day < 28; day++)
                for (float h = talk.EarliestHour; h <= talk.LatestHour; h += 0.05f)
                {
                    (_clock.Day, _clock.Hour) = (day, h);
                    if (!new TalkMoment(_clock, _env, _perDay, _set).Fits(talk.When)) continue;
                    said++;
                    Assert.Greater(LowOf(day), LowOf(day - 1), $"day {day}: 'she's not going out as far as she was', and she is");
                }
            Assert.Greater(said, 0);
            bool falseSomewhere = Enumerable.Range(1, 27).Any(d => LowOf(d) <= LowOf(d - 1));
            Assert.IsTrue(falseSomewhere, "in four weeks the tide grows too, so the ask is needed");
        }

        [Test]
        public void EveryWord_FitsTheBubble_AlsoHalfAsLargeAgainOnAPhone()
        {
            const float Larger = 1.5f, Wide = 1280f, High = 720f;
            string[] words = _talks.SelectMany(t => t.Lines).Select(l => l.Text)
                .Concat(Resources.Load<ConversationLibrary>("ConversationLibrary").Conversations.Where(c => c != null).SelectMany(c => c.Lines).Select(l => l.Text)).ToArray();
            int Rows(string text)
            {
                int rows = 1, col = 0;
                foreach (string w in text.Split(' '))
                {
                    if (w.Length > DialogueBubbleKit.MaxCols) return int.MaxValue;
                    if (col > 0 && col + 1 + w.Length > DialogueBubbleKit.MaxCols) { rows++; col = w.Length; }
                    else col += (col > 0 ? 1 : 0) + w.Length;
                }
                return rows;
            }
            CollectionAssert.IsEmpty(words.Where(w => Rows(w) > DialogueBubbleKit.MaxLines));
            Assert.AreEqual(5, Rows(string.Join(" ", Enumerable.Repeat("abcdefghijklmnopqrst", 5))), "a line too long is seen");
            float px = DialogueBubbleKit.ArtScale * Larger;
            Assert.Less(DialogueBubbleKit.PanelWidthFor(DialogueBubbleKit.MaxCols) * px, Wide * 0.9f);
            Assert.Less((DialogueBubbleKit.PanelHeightFor(words.Max(Rows)) + DialogueBubbleKit.SpeakerClear) * px, High * 0.5f,
                "above a speaker in the middle of a phone held sideways");
        }

        [Test]
        public void TheSaveIsReadAndNeverWritten()
        {
            GameServices.Clock = _clock;
            GameServices.Environment = _env;
            GameServices.Config = _config;
            var save = new NeighbourTalkFakes.Save();
            NeighbourTalkDef[] metOnce = _talks;
            string before = JsonUtility.ToJson(save.Data);
            int said = 0;
            foreach (NeighbourTalkDef t in metOnce)
            {
                var go = new GameObject(t.Npc.Id);
                _made.Add(go);
                var it = go.AddComponent<Interactable>();
                it.Configure(t.Npc);
                for (int day = 0; day < 3; day++)
                {
                    (_clock.Day, _clock.Hour) = (day, 11f);
                    string[] greeting = it.DialogueLines(true, save);
                    string[] all = NeighbourTalk.WithLine(it, true, greeting, greeting, "p1", save, save, out Action heard);
                    if (heard != null && !ReferenceEquals(all, greeting)) said++;
                    heard?.Invoke();
                }
            }
            TestContext.WriteLine(said + " lines said with no place given");
            Assert.AreEqual(before, JsonUtility.ToJson(save.Data));
            Assert.AreEqual(0, save.Writes);
        }
    }
}

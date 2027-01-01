using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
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
        const string BesidePath = "Assets/Tests/EditMode/Fixtures/neighbour-talk-beside-tasks.txt";
        const float Step = 0.25f, Tiny = 1e-3f;
        const int Year = 4 * GameConfig.DefaultDaysPerSeason;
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
        /// <summary>Drawn numbers spread evenly. A sample that walks by <see cref="WorldSeeds.After"/> meets the seeds
        /// that walk ends at a second time, and counts those games twice.</summary>
        const int BetweenDraws = 19_937;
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
            InteractionGate.Reset();
            InteractActorProbe.Reset();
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
            StoryGates.Load(null);
            DemoBuild.Override = null;
            InteractionGate.Reset();
            InteractActionClaim.Reset();
            InteractOffer.Reset();
            InteractActorProbe.Reset();
            GameServices.Reset();
            ForgetTheDays();
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        /// <summary>Another game: its seed is in its save, as it is in play. What was worked out for the last one goes.</summary>
        void InTheGameOf(int seed)
        {
            var save = new NeighbourTalkFakes.Save();
            save.Data.WorldSeed = seed;
            GameServices.Save = save;
            Assert.AreEqual(seed != 0 ? seed : WorldSeeds.Authored, _env.WorldSeed);
            ForgetTheDays();
        }

        void ForgetTheDays()
        {
            _stood.Clear();
            foreach (Person p in _people.Values) p.Days.Clear();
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

        readonly Dictionary<(string, int, float), Stand> _stood = new Dictionary<(string, int, float), Stand>();

        Stand Where(string npcId, int day, float hour)
        {
            var asked = (npcId, day, hour);
            if (!_stood.TryGetValue(asked, out Stand at)) _stood[asked] = at = WorkOut(npcId, day, hour);
            return at;
        }

        Stand WorkOut(string npcId, int day, float hour)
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
        float Air(int day, double hour) => _env.AirClarityAt(T(day, hour));
        float Blow(int day, double hour) => _env.WaveWindAt(T(day, hour)).Wind.magnitude;

        float Rain(int day, double hour) => Mathf.InverseLerp(_set.RainSeaFrom, _set.RainSeaFull, _env.SeaState01At(T(day, hour)))
                                            * Mathf.InverseLerp(_set.RainViewNone, _set.RainViewFull, Air(day, hour));

        readonly Dictionary<int, float> _lows = new Dictionary<int, float>();
        float LowOf(int day)
        {
            if (!_lows.TryGetValue(day, out float low)) _lows[day] = low = Enumerable.Range(0, 24 * 12).Min(i => Sea(day, i / 12.0));
            return low;
        }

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
                case "clear": return Mathf.Min(View(day, hour), Air(day, hour)) >= 0.85f;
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
                case "lower next week": return LowOf(day + 7) < LowOf(day);
                case "wind easy": return Blow(day, hour) < 3.6f;
                case "blowing": return AnyIn(day, hour - 1, hour + 1, h => Blow(day, h) >= 8f);
                case "blow coming": return AnyIn(day, hour, hour + 5, h => Blow(day, h) >= 8f);
                case "blew last night": return AnyIn(day - 1, 20, 30, h => Blow(day - 1, h) >= 11f);
                case "dory on the slip": return SlipDoryStory.IsOnTheSlip(save);
                case "names a day": return day < 7;
                case "summer": return GameCalendar.AtSeconds(T(day, hour), _config).Season == Season.HighSummer;
                case "not winter": return GameCalendar.AtSeconds(T(day, hour), _config).Season != Season.HardWinter;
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

        /// <summary>Words said of a fog. The first week's one fog is off by twenty past eight on its Friday, and these were
        /// written for a Tuesday's and a Thursday's: they wait for a later week's fog.</summary>
        static bool WaitsForFog(in NeighbourLine line) =>
            (line.When.Sky & TalkSky.Fog) != 0 || line.When.AsksFogEarlier || line.When.FogGoneBy > 0f;

        /// <summary>Every quarter of an hour from <paramref name="days"/> at which the line may be said.</summary>
        IEnumerable<(int day, float hour, NeighbourTalkFakes.Save save)> Moments(NeighbourTalkDef who, int index, int days,
            Func<int, NeighbourTalkFakes.Save> saveOn = null, float step = Step)
        {
            NeighbourLine line = who.Lines[index];
            string id = who.Npc.Id;
            for (int day = 0; day < days; day++)
            {
                if (line.When.Days != 0 && ((int)line.When.Days & (1 << (day % 7))) == 0) continue;
                NeighbourTalkFakes.Save save = saveOn != null ? saveOn(day) : SaveFor(line, id, day);
                var him = new NeighbourTalk.Listener("p1", save, save, _perDay);
                for (float hour = 0f; hour < 24f; hour += step)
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
                wrong.AddRange(WordsAgainstDeeds(who.Lines[i]));
                foreach ((int day, float hour, NeighbourTalkFakes.Save save) in Moments(who, i, days))
                    wrong.AddRange(UntrueAt(who, who.Lines[i], day, hour, save));
            }
            return wrong;
        }

        static readonly Regex OneDay = new Regex(@"\b(today|tonight|this (morning|noon|afternoon|evening)|yesterday)\b", RegexOptions.IgnoreCase),
            Digging = new Regex(@"\b(clams?|digs?|digging|dug)\b", RegexOptions.IgnoreCase),
            Witness = new Regex(@"\bI (saw|watched) you\b|\bI had you in the glass\b", RegexOptions.IgnoreCase);

        /// <summary>What a line's words say of the deed itself, whatever the hour.</summary>
        IEnumerable<string> WordsAgainstDeeds(NeighbourLine line)
        {
            if (!_claims.TryGetValue(line.Id, out Claim c)) { yield return line.Id + " is not on the sheet"; yield break; }
            NeighbourDeedDef[] needs = line.Needs ?? Array.Empty<NeighbourDeedDef>();
            if (c.Deed != "" && !needs.Any(d => d.Id == c.Deed)) yield return line.Id + " speaks of " + c.Deed + " and does not ask for it";
            if (c.Day != 0) yield break;
            bool daily = needs.Any(d => d.Kind == NeighbourDeedKind.GaveThemToday || d.Kind == NeighbourDeedKind.Muddy || d.Kind == NeighbourDeedKind.SleptLastNight);
            if (!daily && OneDay.IsMatch(line.Text)) yield return line.Id + " names a day for a deed of any day";
            if (needs.Any(d => d.Id == "neighbour_deed.shellfish_sold") && Digging.IsMatch(line.Text.Replace("tidy digger", "")))
                yield return line.Id + " says clams or digging, and he may have sold mussels";
            if (Witness.IsMatch(line.Text)) yield return line.Id + " was not there to see it";
        }

        /// <summary>Everything the sheet says this line claims, at one moment it may be said.</summary>
        IEnumerable<string> UntrueAt(NeighbourTalkDef who, NeighbourLine line, int day, float hour, NeighbourTalkFakes.Save save)
        {
            if (!_claims.TryGetValue(line.Id, out Claim c)) yield break;
            string at = $"{line.Id} on {DayNames[day % 7]} of week {day / 7 + 1} at {hour:0.00}";
            if (c.Day != 0 && day % 7 + 1 != c.Day) yield return at + " is on the wrong day";
            if (c.To > 0f && (hour < c.From - Tiny || hour > c.To + Tiny)) yield return at + $" is outside {c.From:0.00} to {c.To:0.00}";
            string place = Where(who.Npc.Id, day, hour).Station;
            if (c.Place != "" && (place == null || !c.Place.Split(' ').Contains(place))) yield return at + " is said at " + (place ?? "no place") + ", not " + c.Place;
            foreach (string must in c.Must)
                if (!IsSo(must, day, hour, save)) yield return at + " claims '" + must + "'";
            foreach (string also in c.Also)
            {
                string[] other = also.Split('@');
                string there = Where(other[0], day, hour).Station;
                if (there != other[1]) yield return at + " speaks of " + other[0] + " at " + other[1] + ", who is at " + (there ?? "no place");
            }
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
            CollectionAssert.IsEmpty(all.Where(l => !withMeant.Contains(l.Id) && !WaitsForFog(l)).Select(l => l.Id), "never to be heard in the first week");
            CollectionAssert.IsEmpty(all.Where(l => !withNow.Contains(l.Id) && !l.When.AsksStrongWind && !WaitsForFog(l)).Select(l => l.Id),
                "silent in the wind the scene has, and not for want of a strong wind");
        }

        [Test]
        public void NoLineIsSaid_WhenWhatItClaimsIsNotSo_AllTheYearRound([Values(false, true)] bool meantWind)
        {
            if (meantWind) MeantWind();
            Assert.GreaterOrEqual(Year, 56);
            List<string> wrong = _talks.SelectMany(t => Untruths(t, Year)).ToList();
            Assert.AreEqual(0, wrong.Count, wrong.Count + " untrue moments in a year\n" + First(wrong));
        }

        [Test]
        public void NoLineIsUntrue_AllTheYearRound_InOtherGames([Values(1, 42, 2026, 900001, 7654321)] int drawn)
        {
            _env.StandIn(Here);
            InTheGameOf(_env.FairSeed(drawn));
            Assert.AreNotEqual(WorldSeeds.Authored, _env.WorldSeed);
            List<string> wrong = _talks.SelectMany(t => Untruths(t, Year)).ToList();
            Assert.AreEqual(0, wrong.Count, $"seed {_env.WorldSeed}: {wrong.Count} untrue moments in a year\n" + First(wrong));
        }

        [Test]
        public void EveryLineOfTheFirstWeek_CanBeHeard_InOtherGames([Values(1, 42, 2026, 900001, 7654321)] int drawn)
        {
            _env.StandIn(Here);
            InTheGameOf(_env.FairSeed(drawn));
            string[] silent = _talks.SelectMany(t => Enumerable.Range(0, t.Lines.Length)
                .Where(i => !WaitsForFog(t.Lines[i]) && !Moments(t, i, 7, step: 0.05f).Any()).Select(i => t.Lines[i].Id)).ToArray();
            CollectionAssert.IsEmpty(silent, $"seed {_env.WorldSeed}: never to be heard in the first week");
        }

        /// <summary>The words of a fog, in the year after: each of them has its foggy day in one game or another. One
        /// has none, and is owed new words: it may only be said in the first week, whose fog comes on another day.</summary>
        [Test]
        public void TheWordsOfAFog_AreHeardInALaterWeeksFog()
        {
            _env.StandIn(Here);
            var silent = new HashSet<string>(_talks.SelectMany(t => t.Lines).Where(l => WaitsForFog(l)).Select(l => l.Id));
            Assert.AreEqual(18, silent.Count, "the lines that wait for fog");
            int drawn = 1000;
            for (int game = 0; game < 40 && silent.Count > 1; game++)
            {
                InTheGameOf(_env.FairSeed(drawn += BetweenDraws));
                foreach (NeighbourTalkDef t in _talks)
                    for (int i = 0; i < t.Lines.Length; i++)
                        if (silent.Contains(t.Lines[i].Id) && Moments(t, i, Year).Any()) silent.Remove(t.Lines[i].Id);
            }
            CollectionAssert.AreEquivalent(new[] { "angus.thursday" }, silent);
        }

        [Test]
        public void EveryLineOfTheFirstWeek_CanBeHeard_InFortyGames()
        {
            _env.StandIn(Here);
            var silent = new Dictionary<string, List<int>>();
            int drawn = 1000;
            for (int game = 0; game < 40; game++)
            {
                InTheGameOf(_env.FairSeed(drawn += BetweenDraws));
                foreach (NeighbourTalkDef t in _talks)
                    for (int i = 0; i < t.Lines.Length; i++)
                    {
                        if (WaitsForFog(t.Lines[i]) || Moments(t, i, 7, step: 0.05f).Any()) continue;
                        if (!silent.TryGetValue(t.Lines[i].Id, out List<int> games)) silent[t.Lines[i].Id] = games = new List<int>();
                        games.Add(_env.WorldSeed);
                    }
            }
            CollectionAssert.IsEmpty(silent.Select(n => $"{n.Key}: not in {n.Value.Count} of 40 games, as seed {n.Value[0]}"));
        }

        /// <summary>A seed sets when a neighbour leaves, never where he goes: in 500 games everyone has his day, with
        /// the same stops in the same order as in the authored one.</summary>
        [Test]
        public void NoVillagerIsLost_InFiveHundredGames()
        {
            string Stops(RoutinePlan plan) => plan == null ? "none" : string.Join(" > ", (string[])StationIds.GetValue(plan));
            Person[] walkers = _people.Values.Where(p => p.Keeper == null).ToArray();
            Assert.Greater(walkers.Length, 15);
            var authored = walkers.Select(p => Enumerable.Range(0, 7).Select(d => Stops(PlanOf(p, d))).ToArray()).ToArray();
            int drawn = 1000;
            for (int game = 0; game < 500; game++)
            {
                InTheGameOf(_env.FairSeed(drawn += BetweenDraws));
                int day = game % 7;
                for (int i = 0; i < walkers.Length; i++)
                    Assert.AreEqual(authored[i][day], Stops(PlanOf(walkers[i], day)), $"seed {_env.WorldSeed}, day {day + 1}: {walkers[i].Routine.Id}");
            }
        }

        [Test]
        public void ALineThatRemembers_IsNeverSaidToAManWhoHasNotDoneIt()
        {
            var wrong = new List<string>();
            int asked = 0;
            foreach (NeighbourTalkDef t in _talks)
                for (int i = 0; i < t.Lines.Length; i++)
                {
                    NeighbourLine line = t.Lines[i];
                    if (_claims[line.Id].Day != 0) continue;
                    asked++;
                    if (Moments(t, i, 14, _ => new NeighbourTalkFakes.Save()).Any()) wrong.Add(line.Id + " is said to a man who has done nothing");
                    if (!Moments(t, i, 14).Any()) wrong.Add(line.Id + " is not said to a man who has done it");
                }
            Assert.Greater(asked, 150);
            CollectionAssert.IsEmpty(wrong);
        }

        /// <summary>
        /// Every line, one ask at a time. An ask taken away that lets the line be said at more moments must bring
        /// out something untrue; else the ask does nothing for the words, or nothing here would notice.
        /// </summary>
        [Test]
        public void TakeAnyAskAway_FromAnyLine_AndTheSheetFindsItOut(
            [Values("days", "week one", "hours", "place", "hours and place", "tide", "sky", "wind", "deed", "fog earlier", "fog gone", "season")] string ask)
        {
            MeantWind();
            NeighbourLine Spoil(NeighbourLine l)
            {
                switch (ask)
                {
                    case "days": l.When.Days = 0; break;
                    case "week one": l.When.LastDay = 0; break;
                    case "hours": l.When.FromHour = l.When.ToHour = 0f; break;
                    case "place": l.Stations = null; break;
                    case "hours and place": l.Stations = null; l.When.FromHour = l.When.ToHour = 0f; break;
                    case "tide": l.When.Tide = 0; break;
                    case "sky": l.When.Sky = 0; break;
                    case "wind": l.When.Wind = 0; break;
                    case "deed": l.Needs = null; break;
                    case "fog earlier": l.When.FogEarlierFrom = l.When.FogEarlierTo = 0f; break;
                    case "fog gone": l.When.FogGoneBy = 0f; break;
                    case "season": l.When.Seasons = 0; break;
                }
                return l;
            }
            bool Asks(NeighbourLine l) => ask switch
            {
                "days" => l.When.Days != 0,
                "week one" => l.When.LastDay > 0,
                "hours" => l.When.AsksHours,
                "place" => l.Stations != null && l.Stations.Length > 0,
                "hours and place" => l.When.AsksHours && l.Stations != null && l.Stations.Length > 0,
                "tide" => l.When.Tide != 0,
                "sky" => l.When.Sky != 0,
                "wind" => l.When.Wind != 0,
                "deed" => l.Needs != null && l.Needs.Length > 0,
                "fog earlier" => l.When.AsksFogEarlier,
                "fog gone" => l.When.FogGoneBy > 0f,
                _ => l.When.Seasons != 0,
            };
            int found = 0;
            var idle = new List<string>();
            var unseen = new List<string>();
            foreach (NeighbourTalkDef t in _talks)
                for (int i = 0; i < t.Lines.Length; i++)
                {
                    NeighbourLine line = t.Lines[i];
                    if (!Asks(line)) continue;
                    NeighbourTalkDef copy = Copy(t, Spoil);
                    if (WordsAgainstDeeds(copy.Lines[i]).Any()) { found++; continue; }
                    // A year has few fogs, so the words of one are tried in other games' years as well.
                    bool more = false, caught = false;
                    for (int game = 0, drawn = 1000; game == 0 || (WaitsForFog(line) && !caught && game <= 20); game++)
                    {
                        if (game > 0) InTheGameOf(_env.FairSeed(drawn += BetweenDraws));
                        var before = new HashSet<(int, float)>(Moments(t, i, Year).Select(m => (m.day, m.hour)));
                        foreach ((int day, float hour, NeighbourTalkFakes.Save save) in Moments(copy, i, Year))
                        {
                            if (before.Contains((day, hour))) continue;
                            more = true;
                            if (!UntrueAt(copy, copy.Lines[i], day, hour, save).Any()) continue;
                            caught = true;
                            break;
                        }
                    }
                    if (WaitsForFog(line)) InTheGameOf(WorldSeeds.Authored);
                    if (!more) idle.Add(line.Id);
                    else if (caught) found++;
                    else unseen.Add(line.Id + "  \"" + line.Text + "\"");
                }
            TestContext.WriteLine($"{ask}: {found} lines found out; {idle.Count} may be said no oftener without it: {string.Join(", ", idle)}");
            Assert.Greater(found, 0, "no line needs its '" + ask + "' ask, or nothing here would notice");
            CollectionAssert.IsEmpty(unseen, "said at more moments without '" + ask + "', and nothing noticed");
        }

        // ---- through a real talk -----------------------------------------------------------------------

        static void Wake(Component c) => c.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(c, null);

        /// <summary>As a player's first week stands: the week has begun and he has met this person.</summary>
        static NeighbourTalkFakes.Save InTheWeek(NeighbourTalkFakes.Save save, NpcDef npc)
        {
            NeighbourTalkFakes.Flag(save, "st_peters.first_week");
            if (!string.IsNullOrEmpty(npc.CompletionFlag)) NeighbourTalkFakes.Flag(save, npc.CompletionFlag);
            return save;
        }

        void TheWeekIsOn()
        {
            GameServices.Clock = _clock;
            GameServices.Environment = _env;
            GameServices.Config = _config;
            GameServices.IslandWeek = new IslandWeekProgress(Resources.Load<IslandWeekRulesDef>(CatchRecords.IslandWeekResourcesPath));
            StoryGates.Load(null);
            DemoBuild.Override = true;
        }

        /// <summary>Press, and read every bubble to its end as he would, leaving by the last row.</summary>
        static List<string> HearOut(WorldInteractor interactor, DialoguePresenter bubble)
        {
            var said = new List<string>();
            Assert.IsTrue(interactor.BeginInteract(), "would not talk");
            for (int page = 0; page < 60 && bubble.IsShowing; page++)
            {
                if (bubble.IsFilling) bubble.Advance();
                if (bubble.IsChoosing)
                {
                    for (int n = 0; n < 20 && bubble.SelectedOption < bubble.Options.Count - 1; n++) { bubble.MoveSelection(-1f); bubble.MoveSelection(0f); }
                    Assert.AreEqual(bubble.Options.Count - 1, bubble.SelectedOption, "the row to say goodbye");
                }
                else said.Add(bubble.VisibleText);
                bubble.Advance();
            }
            Assert.IsFalse(bubble.IsShowing, "the talk never ended");
            return said;
        }

        [Test]
        public void EveryLine_IsHeardInTheFirstWeek_InARealTalk()
        {
            MeantWind();
            TheWeekIsOn();
            var never = new List<string>();
            var beside = new Dictionary<string, int>();
            foreach (NeighbourTalkDef who in _talks)
            {
                var player = new GameObject("player");
                var speaker = new GameObject(who.Npc.Id);
                var host = new GameObject("talk");
                _made.Add(player); _made.Add(speaker); _made.Add(host);
                speaker.transform.position = new Vector3(0.5f, 0f, 0f);
                var it = speaker.AddComponent<Interactable>();
                it.Configure(who.Npc);
                var bubble = host.AddComponent<DialoguePresenter>();
                Wake(bubble);
                var interactor = host.AddComponent<WorldInteractor>();
                Wake(interactor);
                interactor.Configure(player.transform, bubble, new[] { it }, 1.8f);
                var stand = speaker.AddComponent<KeeperRound>();
                var here = ScriptableObject.CreateInstance<RoutineDef>();
                _made.Add(here);
                here.Entries = Array.Empty<RoutineEntry>();
                var asset = new SerializedObject(stand);
                asset.FindProperty("_routine").objectReferenceValue = here;
                asset.ApplyModifiedPropertiesWithoutUndo();

                for (int i = 0; i < who.Lines.Length; i++)
                {
                    NeighbourLine line = who.Lines[i];
                    var m = Moments(who, i, 7, day => InTheWeek(SaveFor(line, who.Npc.Id, day), who.Npc)).FirstOrDefault();
                    if (m.save == null && WaitsForFog(line)) continue;   // its moments: TheWordsOfAFog_AreHeardInALaterWeeksFog
                    if (m.save == null) { never.Add(line.Id + ": no moment"); continue; }
                    NeighbourTalk.Use(null, null);
                    GameServices.Save = m.save;
                    (_clock.Day, _clock.Hour) = (m.day, m.hour);
                    string station = Where(who.Npc.Id, m.day, m.hour).Station;
                    here.Entries = station == null ? Array.Empty<RoutineEntry>() : new[] { new RoutineEntry { StationId = station } };
                    Assert.AreEqual(station, NeighbourTalk.StationOf(it), "where he finds them");
                    bool heard = false;
                    int talks = 0;
                    for (; talks < who.Lines.Length + 4 && !heard; talks++)
                    {
                        List<string> said = HearOut(interactor, bubble);
                        heard = said.Contains(line.Text);
                        string read = who.Npc.Dialogue.WeatherRead != null ? WeatherRead.TodayLine(who.Npc.Dialogue.WeatherRead) : null;
                        if (!string.IsNullOrEmpty(read) && said[said.Count - 1] == read) said.RemoveAt(said.Count - 1);
                        if (heard) Assert.AreEqual(line.Text, said[said.Count - 1], "after every other word but the read of the weather");
                    }
                    beside[line.Id] = talks;
                    if (!heard) never.Add($"{line.Id}: {talks} talks on {DayNames[m.day]} at {m.hour:0.00} and not a word of it");
                }
            }
            TestContext.WriteLine("talks until it is heard, most first: " + string.Join(", ", beside.OrderByDescending(b => b.Value).Take(20).Select(b => b.Key + " " + b.Value)));
            CollectionAssert.IsEmpty(never);
        }

        [Test]
        public void Ginny_SaysHerLine_AfterTheGatesWord_ButNotInTheWordItself_NorTheNightBeforeTheWeatherTurns()
        {
            TheWeekIsOn();
            DemoBuild.Override = false;
            NeighbourTalkDef ginny = _talks.Single(t => t.Npc.Id == "npc.aunt_ginny");
            StoryGateDef gate = StoryGates.All.Single(g => g.NpcId == ginny.Npc.Id);
            var player = new GameObject("player");
            var host = new GameObject("talk");
            _made.Add(player); _made.Add(host);
            var it = host.AddComponent<Interactable>();
            it.Configure(ginny.Npc);
            var bubble = host.AddComponent<DialoguePresenter>();
            Wake(bubble);
            var interactor = host.AddComponent<WorldInteractor>();
            Wake(interactor);
            interactor.Configure(player.transform, bubble, new[] { it }, 1.8f);
            string[] hers = ginny.Lines.Select(l => l.Text).ToArray();

            NeighbourTalkFakes.Save save = InTheWeek(new NeighbourTalkFakes.Save(), ginny.Npc);
            GameServices.Save = save;
            save.Data.OwnedLicenses.Add("license.cod");
            (_clock.Day, _clock.Hour) = (2, 19f);
            List<string> said = HearOut(interactor, bubble);
            Assert.IsTrue(gate.TryNote("tasks.st_peters.mend_dory", out StoryGateNote note));
            int hint = said.IndexOf(note.SpokenHint);
            Assert.GreaterOrEqual(hint, 0, "the first thing still to do");
            Assert.AreEqual(hint + 1, said.Count - 1, "and one line after it");
            CollectionAssert.Contains(hers, said[said.Count - 1]);
            Assert.AreEqual(hint + 1, HearOut(interactor, bubble).Count, "heard to its end, it is not said again: only her greeting and the hint");

            save.Data.OwnedBoats.Add("boat.dory");
            save.Data.RepairedBoats.Add("boat.dory");
            NeighbourTalkFakes.Flag(save, IslandWeekFactRecorder.FishFromDoryKey);
            NeighbourTalkFakes.Flag(save, IslandWeekFactRecorder.ShellfishSoldKey);
            (_clock.Day, _clock.Hour) = (7, 19f);
            Assert.AreEqual(StoryGateTalkKind.Word, StoryGates.TalkWith(ginny.Npc.Id, save).Kind);
            CollectionAssert.AreEqual(gate.Word.FirstLines, HearOut(interactor, bubble), "the word is alone in her bubble");

            Assert.IsTrue(save.GetFlag(gate.SetsFlag), "and given");
            said = HearOut(interactor, bubble);
            Assert.AreEqual(gate.PendingDialogue.FirstLines.Last(), said[said.Count - 1], "nothing after it that night");
            CollectionAssert.IsEmpty(said.Intersect(hers));
        }

        // ---- beside a task's words -----------------------------------------------------------------------

        /// <summary>What a task says in this talk, or null in a talk that gives or closes one (nobody adds a line there).</summary>
        static string TaskWords(string npcId, NeighbourTalkFakes.Save save)
        {
            GameServices.Save = save;
            StoryGateTalk gate = StoryGates.TalkWith(npcId, save);
            if (gate.Kind == StoryGateTalkKind.Word || gate.IsPendingMorning) return null;
            if (gate.Kind == StoryGateTalkKind.Hint) return string.Join(" ", gate.Lines);
            string[] words = SupplyRunTalk.WithTellerLines(npcId, Array.Empty<string>(), save, save, out string given);
            words = PhotoRequestTalk.WithLines(npcId, words, save, save, out Action heard);
            return given != null || heard != null ? null : string.Join(" ", words);
        }

        /// <summary>
        /// No sum can tell whether two sentences quarrel, so somebody reads them: every line that can follow a
        /// task's words in one talk is on a list (<c>Fixtures/neighbour-talk-beside-tasks.txt</c>) of pairs that
        /// have been read together. A new or changed line, or a changed task, brings a pair that is not on it.
        /// </summary>
        [Test]
        public void EveryLineBesideATasksWords_HasBeenReadWithThem()
        {
            TheWeekIsOn();
            MeantWind();
            NeighbourDeedDef[] deeds = _talks.SelectMany(t => t.Lines).SelectMany(l => (l.Needs ?? Array.Empty<NeighbourDeedDef>()).Concat(l.Unless ?? Array.Empty<NeighbourDeedDef>())).Distinct().ToArray();
            NeighbourDeedDef Deed(string name) => deeds.Single(d => d.Id == "neighbour_deed." + name);
            var stories = new Dictionary<string, string[]>
            {
                ["npc.aunt_ginny"] = new[] { "dory_mended", "cod_licence", "fish_from_dory", "shellfish_sold" },
                ["npc.basil_samson"] = new[] { "dory_bought", "dory_needs_named", "plank_hung", "seam_caulked", "dory_painted" },
                ["npc.odile_marchand"] = new[] { "seals_asked", "seals_done" },
            };
            string[] carriers = StoryGates.All.Select(g => g.NpcId)
                .Concat(Resources.LoadAll<SupplyRunDef>(SupplyRunDef.ResourcesFolder).Select(r => r.TellerNpcId))
                .Concat(PhotoRequestTalk.Requests().Select(r => r.GiverNpcId)).Where(n => _talks.Any(t => t.Npc.Id == n)).Distinct().ToArray();
            CollectionAssert.AreEquivalent(stories.Keys, carriers, "somebody else carries a task's words now");
            var pairs = new SortedSet<string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string[]> story in stories)
            {
                NeighbourTalkDef who = _talks.Single(t => t.Npc.Id == story.Key);
                for (int held = 0; held < 1 << story.Value.Length; held++)
                    for (int i = 0; i < who.Lines.Length; i++)
                    {
                        NeighbourLine line = who.Lines[i];
                        NeighbourTalkFakes.Save SaveOn(int day)
                        {
                            NeighbourTalkFakes.Save save = InTheWeek(SaveFor(line, who.Npc.Id, day), who.Npc);
                            for (int b = 0; b < story.Value.Length; b++)
                                if ((held & (1 << b)) != 0) NeighbourTalkFakes.Do(Deed(story.Value[b]), save, who.Npc.Id, day, _perDay);
                            return save;
                        }
                        foreach ((int _, float hour, NeighbourTalkFakes.Save save) in Moments(who, i, 9, SaveOn))
                        {
                            if (hour != Mathf.Floor(hour) && line.When.Days == 0) continue;   // by the hour is enough for these
                            string words = TaskWords(who.Npc.Id, save);
                            if (!string.IsNullOrEmpty(words)) pairs.Add(line.Id + " | " + words + " | " + line.Text);
                        }
                    }
            }
            Assert.Greater(pairs.Count, 60);
            string now = string.Join("\n", pairs);
            TestContext.WriteLine("SAID TOGETHER\n" + now);
            var read = new HashSet<string>(File.Exists(BesidePath) ? File.ReadAllLines(BesidePath).Where(l => l.Trim() != "") : Array.Empty<string>(), StringComparer.Ordinal);
            CollectionAssert.IsEmpty(pairs.Where(p => !read.Contains(p)), "read these together, and put them on the list when they agree");
            CollectionAssert.IsEmpty(read.Where(p => !pairs.Contains(p)), "no longer said together: take them off the list");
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

        /// <summary>A game sets the minute a talk may begin and the minutes its two people come and go. In none may the
        /// first week pass without it.</summary>
        [Test]
        public void EveryTalkOverheard_CanBeHeardInTheFirstWeek_OfFiveHundredGames()
        {
            _env.StandIn(Here);
            ConversationDef[] talks = Resources.Load<ConversationLibrary>("ConversationLibrary").Conversations.Where(c => c != null && c.RegionId == Here).ToArray();
            Assert.Greater(talks.Length, 22);
            var never = new Dictionary<string, List<int>>();
            int drawn = 1000;
            for (int game = 0; game < 500; game++)
            {
                InTheGameOf(_env.FairSeed(drawn += BetweenDraws));
                foreach (ConversationDef c in talks)
                    if (!Enumerable.Range(0, 7).Any(d => PlaysOn(c, d)))
                    {
                        if (!never.TryGetValue(c.Id, out List<int> games)) never[c.Id] = games = new List<int>();
                        games.Add(_env.WorldSeed);
                    }
            }
            CollectionAssert.IsEmpty(never.Select(n => $"{n.Key}: not in {n.Value.Count} of 500 games, as seed {n.Value[0]}"));
        }

        [Test]
        public void EveryTalkOverheard_FindsBothPeopleStandingThere_OnSomeDayOfTheWeek(
            [Values(WorldSeeds.Authored, 1, 42, 2026, 900001, 7654321)] int drawn)
        {
            MeantWind();
            _env.StandIn(Here);
            InTheGameOf(drawn == WorldSeeds.Authored ? drawn : _env.FairSeed(drawn));
            var library = Resources.Load<ConversationLibrary>("ConversationLibrary");
            ConversationDef[] talks = library.Conversations.Where(c => c != null && c.RegionId == Here).ToArray();
            Assert.Greater(talks.Length, 22);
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

        /// <summary>The overheard talks that speak of the sky or the wind, at every tenth of an hour of a year at which
        /// one may begin.</summary>
        [Test]
        public void EveryTalkOverheard_SpeaksOfWeatherThatIsThere_AllTheYearRound(
            [Values(WorldSeeds.Authored, 1, 42, 2026, 900001, 7654321)] int drawn)
        {
            _env.StandIn(Here);
            InTheGameOf(drawn == WorldSeeds.Authored ? drawn : _env.FairSeed(drawn));
            int said = 0;
            var save = new NeighbourTalkFakes.Save();
            foreach (ConversationDef c in Resources.Load<ConversationLibrary>("ConversationLibrary").Conversations
                         .Where(c => c != null && c.RegionId == Here && (c.When.Wind != 0 || c.When.Sky != 0)))
            {
                Assert.That(c.When.Wind, Is.EqualTo((TalkWind)0).Or.EqualTo(TalkWind.Blowing), c.Id + " asks for a wind no sum here checks");
                Assert.That(c.When.Sky, Is.EqualTo((TalkSky)0).Or.EqualTo(TalkSky.DryToday), c.Id + " asks for a sky no sum here checks");
                for (int day = 0; day < Year; day++)
                    for (float h = c.EarliestHour; h <= c.LatestHour; h += 0.1f)
                    {
                        (_clock.Day, _clock.Hour) = (day, h);
                        if (!new TalkMoment(_clock, _env, _perDay, _set).Fits(c.When)) continue;
                        said++;
                        string at = $"{c.Id}, seed {_env.WorldSeed}, day {day + 1} at {h:0.0}: ";
                        if (c.When.Wind != 0) Assert.IsTrue(IsSo("blowing", day, h, save), at + "it is not blowing");
                        if (c.When.Sky != 0) Assert.IsFalse(AnyIn(day, 0, h, x => Rain(day, x) >= _set.RainFrom), at + "it has rained since midnight");
                    }
            }
            Assert.Greater(said, 0, "and the written Saturday at the least has one");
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

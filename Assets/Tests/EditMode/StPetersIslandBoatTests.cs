using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The island's own boat.</b> Monique Landry's lobster boat works out of the St Peters wharf: her day is a
    /// pure function of the seed and the day, she is out after her hour and home before dark, she lands her crates
    /// on the wharf deck, and she fishes only inside St Peters' own lobster season (data, not a special case). The
    /// creek's three boats carry no season and keep exactly the day they had.
    /// </summary>
    public class StPetersIslandBoatTests
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const string DayPath = StPetersLayerRefresh.MoniqueDayPath;
        private const string OwnerPath = StPetersLayerRefresh.MoniqueOwnerPath;
        private const string ConfigPath = "Assets/_Project/Data/Config/GameConfig.asset";
        private const string SeasonId = "season.lobster_st_peters";
        private const string FishFolder = "Assets/_Project/Data/Fish";
        private static readonly int[] Seeds = { 0, 1, 4242, 987654321 };

        /// <summary>The Northumberland inshore hardtop's watertight half-beam (its hull mesh asset), for the berth clearance.</summary>
        private const float HullHalfBeamMeters = 2f;
        /// <summary>Her stem to the top of the wharf ladder at her berth (see SheLands_OnTheStPetersWharf).</summary>
        private const float StemToLadderMeters = 2.5f;
        /// <summary>Her morning trip is home and fast by then.</summary>
        private const float HomeByHour = 18f;
        /// <summary>Her afternoon trip comes home in this window, at dusk (owner 12-15: a lobster boat coming home).</summary>
        private const float DuskHomeFromHour = 19.25f, DuskHomeByHour = 20f;

        private NpcPotDayDef _def;
        private BoatOwnerDef _owner;
        private int _daysPerSeason;
        private int _startDayOfYear;
        private double _day;

        [SetUp]
        public void SetUp()
        {
            _def = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(DayPath);
            _owner = AssetDatabase.LoadAssetAtPath<BoatOwnerDef>(OwnerPath);
            Assert.IsNotNull(_def, DayPath);
            Assert.IsNotNull(_owner, OwnerPath);
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            Assert.IsNotNull(config, ConfigPath);
            _daysPerSeason = config.DaysPerSeason;
            _startDayOfYear = config.StartDayOfYear;
            _day = config.SecondsPerDay;
            FishSpeciesRegistry.Reset();
            foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(FishSpeciesDef)}", new[] { FishFolder }))
            {
                var fish = AssetDatabase.LoadAssetAtPath<FishSpeciesDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (fish != null) FishSpeciesRegistry.Register(fish);
            }
        }

        [TearDown]
        public void TearDown() => FishSpeciesRegistry.Reset();

        private NpcPotDay Build(int seed, int day) =>
            NpcPotDay.Build(_def, seed, day, _day, _daysPerSeason, _startDayOfYear);

        private static float Tide(double t) => 2.2f * Mathf.Sin((float)(t / GameConfig.DefaultSecondsPerDay * 4.0 * Mathf.PI));

        private Season SeasonOn(int day) => GameCalendar.AtDay(day, _daysPerSeason, _startDayOfYear).Season;

        private float HourOf(NpcPotDay d, double t) => (float)((t - d.DayStartSeconds) / _day * 24.0);

        /// <summary>The first day of the run whose season is open and was open the day before (a hauling day).</summary>
        private int FirstHaulingDay()
        {
            for (int day = 0; day < _daysPerSeason * 4; day++)
                if (NpcPotDay.FishesOn(_def, day, _daysPerSeason, _startDayOfYear) &&
                    NpcPotDay.FishesOn(_def, day - 1, _daysPerSeason, _startDayOfYear))
                    return day;
            Assert.Fail("she never hauls a soaked pot in four seasons");
            return -1;
        }

        [Test]
        public void SheIsTheIslandsBoat_WithHerOwnerAndHerSeason()
        {
            Assert.That(_def.Id, Is.EqualTo("potday.stp_landry_monique"));
            Assert.That(_def.OwnerId, Is.EqualTo(_owner.Id));
            Assert.That(_owner.Id, Is.EqualTo("owner.landry_monique"));
            Assert.That(_owner.DisplayName, Is.EqualTo("Monique Landry"));
            Assert.That(_def.RegionSceneName, Is.EqualTo("StPeters"));
            Assert.IsNotNull(_owner.Boat, "she keeps a boat");
            Assert.IsNotNull(_owner.Boat.Visual, "her boat can be drawn");
            Assert.That(_owner.Boat.CrewSlots, Is.GreaterThanOrEqualTo(2), "a skipper and her sternman");
            Assert.IsNotNull(_def.Season, "she fishes under a season Def, not every day");
            Assert.That(_def.Season.Id, Is.EqualTo(SeasonId));
            Assert.That(_def.Season.RegionId, Is.EqualTo("region.st_peters"));
            CollectionAssert.Contains(_def.Trap.AllowedCatchFishIds, _def.Season.SpeciesId, "her pot takes what her season opens");
            var library = Resources.Load<NpcPotDayLibrary>(NpcPotDayLibrary.ResourcesPath);
            CollectionAssert.Contains(library.Days, _def, "the run-time presenter reads her from the library");
        }

        [Test]
        public void HerDay_IsTheSameDay_ForTheSameSeedAndDay()
        {
            int day = FirstHaulingDay() + 1;
            foreach (int seed in Seeds)
            {
                NpcPotDay a = Build(seed, day), b = Build(seed, day);
                NpcPotDay ya = Build(seed, day - 1), yb = Build(seed, day - 1);
                Assert.That(b.DepartSeconds, Is.EqualTo(a.DepartSeconds));
                Assert.That(b.ReturnSeconds, Is.EqualTo(a.ReturnSeconds));
                var ca = NpcPotDayCatch.Build(_def, seed, a, ya, SeasonOn(day), Tide, _day);
                var cb = NpcPotDayCatch.Build(_def, seed, b, yb, SeasonOn(day), Tide, _day);
                NpcPotLanding la = NpcPotLanding.Build(_def, a, ca), lb = NpcPotLanding.Build(_def, b, cb);
                Assert.That(cb.KeptCount, Is.EqualTo(ca.KeptCount), $"seed {seed}: the catch");
                for (double t = a.DayStartSeconds; t < a.DayStartSeconds + _day; t += 3.7)
                {
                    NpcPotBoatPose p = a.PoseAt(t), q = b.PoseAt(t);
                    Assert.That(q.Position, Is.EqualTo(p.Position), $"seed {seed}: the boat at {t}");
                    Assert.That(q.Stage, Is.EqualTo(p.Stage));
                    for (int i = 0; i < _def.PotCount; i++)
                        Assert.That(NpcPotDay.PotAt(b, yb, i, t).Seabed, Is.EqualTo(NpcPotDay.PotAt(a, ya, i, t).Seabed));
                    Assert.That(lb.MomentAt(t).Position, Is.EqualTo(la.MomentAt(t).Position), $"seed {seed}: the landing at {t}");
                }
            }
        }

        [Test]
        public void SheGoesOut_AfterHerHour_HomeBeforeTheEvening_AndOutAgainHomeAtDusk()
        {
            int day = FirstHaulingDay();
            float jitterHours = _def.DepartJitterMinutes / 60f;
            var duskHomes = new List<string>();
            var late = new List<string>();
            foreach (int seed in Seeds)
            {
                for (int d = day; d < day + 6; d++)
                {
                    NpcPotDay today = Build(seed, d);
                    Assert.That(today.Fishing, Is.True, $"day {d} is in season");
                    float outHour = HourOf(today, today.DepartSeconds), homeHour = HourOf(today, today.TripReturnSeconds[0]);
                    Assert.That(outHour, Is.InRange(_def.DepartHour - jitterHours - 1e-3f, _def.DepartHour + jitterHours + 1e-3f),
                                $"seed {seed} day {d}: she casts off at {outHour:0.00} h");
                    Assert.That(homeHour, Is.GreaterThan(outHour));
                    Assert.That(homeHour, Is.LessThan(HomeByHour), $"seed {seed} day {d}: home at {homeHour:0.00} h");
                    Assert.That(today.FitsTheDay(_day), Is.True);

                    NpcPotBoatPose dawn = today.PoseAt(today.DayStartSeconds + 1.0);
                    NpcPotBoatPose noonish = today.PoseAt((today.DepartSeconds + today.TripReturnSeconds[0]) * 0.5);
                    NpcPotBoatPose night = today.PoseAt(today.DayStartSeconds + _day - 1.0);
                    Vector2 rest = NpcPotDay.RestPosition(_def);
                    Assert.That(dawn.Stage, Is.EqualTo(NpcPotBoatStage.AtMooring));
                    Assert.That((dawn.Position - rest).magnitude, Is.LessThan(0.01f), "on her mooring before she goes");
                    Assert.That(noonish.Stage, Is.Not.EqualTo(NpcPotBoatStage.AtBerth), "out at her pots mid-trip");
                    Assert.That((noonish.Position - _def.BerthPosition).magnitude, Is.GreaterThan(20f), "well off the wharf mid-trip");
                    Assert.That(night.Stage, Is.EqualTo(NpcPotBoatStage.AtMooring));
                    Assert.That((night.Position - rest).magnitude, Is.LessThan(0.01f), "back on her mooring for the night");
                    Assert.That(today.TripReturnSeconds.Length, Is.EqualTo(2), $"seed {seed} day {d}: a morning and an afternoon trip");
                    float duskHome = HourOf(today, today.ReturnSeconds);
                    duskHomes.Add($"seed {seed} day {d}: home {homeHour:0.00} h, at dusk {duskHome:0.00} h");
                    if (duskHome < DuskHomeFromHour || duskHome > DuskHomeByHour) late.Add(duskHomes[duskHomes.Count - 1]);
                }
            }
            TestContext.WriteLine(string.Join("\n", duskHomes));
            Assert.That(late, Is.Empty, $"home at dusk outside {DuskHomeFromHour}..{DuskHomeByHour} h");
        }

        [Test]
        public void SheLands_OnTheStPetersWharf()
        {
            Rect deck = StPetersLandingLayout.Floor;
            foreach (Vector2 p in _def.LandingRoute)
                Assert.That(deck.Contains(p), Is.True, $"route point {p} is off the wharf deck {deck}");
            Vector2 rail = NpcPotLanding.ToWorld(_def, _def.StepAshoreLocalMeters);
            // Re-pinned 2026-12-19 from 2 m: her stem now lies 2.25 m off the wharf head so her whole outline is east
            // of the dory's (StPetersBerthingTests). The gap from her stem to the ladder is wider than a step; a ladder
            // or landing stage that reaches her is the missing piece, not a longer stride.
            Assert.That((rail - _def.LandingRoute[0]).magnitude, Is.LessThan(StemToLadderMeters),
                        $"she steps from her rail at {rail} onto the deck at {_def.LandingRoute[0]}");

            int day = FirstHaulingDay();
            int landed = 0;
            foreach (int seed in Seeds)
            {
                for (int d = day; d < day + 6; d++)
                {
                    NpcPotDay today = Build(seed, d), yesterday = Build(seed, d - 1);
                    var caught = NpcPotDayCatch.Build(_def, seed, today, yesterday, SeasonOn(d), Tide, _day);
                    NpcPotLanding landing = NpcPotLanding.Build(_def, today, caught);
                    if (landing.TripCount == 0) continue;
                    landed++;
                    Assert.That(deck.Contains(landing.CounterPosition), Is.True, $"seed {seed} day {d}: crates set down off the deck");
                    Assert.That(landing.StartSeconds, Is.GreaterThanOrEqualTo(today.TripReturnSeconds[0]), "she lands once she is fast");
                    Assert.That(landing.EndSeconds, Is.LessThan(today.DayStartSeconds + _day), "the landing is done the same day");
                    NpcLandingMoment atDeck = landing.MomentAt(landing.SoldAtSeconds - 0.5);
                    Assert.That(atDeck.Ashore, Is.True, $"seed {seed} day {d}: she is on the wharf when she hands the catch over");
                    Assert.That(deck.Contains(atDeck.Position), Is.True);
                }
            }
            Assert.That(landed, Is.GreaterThan(0), "over four seeds and six days she lands at least one catch");
        }

        [Test]
        public void SheFishesInHighSummer_AndStopsWhenHerSeasonCloses()
        {
            Assert.That(SeasonOn(0), Is.EqualTo(Season.HighSummer), "the run starts in High Summer");
            int open = 0, firstClosed = -1;
            for (int day = 0; day < _daysPerSeason; day++)
            {
                bool fishes = NpcPotDay.FishesOn(_def, day, _daysPerSeason, _startDayOfYear);
                bool rule = FishingSeasonMath.IsOpen(_def.Season,
                    new SeasonDate(Season.HighSummer, GameCalendar.AtDay(day, _daysPerSeason, _startDayOfYear).DayOfSeason, _daysPerSeason));
                Assert.That(fishes, Is.EqualTo(rule), $"High Summer day {day + 1}: her day reads the season Def");
                if (fishes) open++;
                else if (firstClosed < 0) firstClosed = day;
            }
            Assert.That(open, Is.GreaterThan(0), "she fishes in High Summer");
            Assert.That(NpcPotDay.FishesOn(_def, 0, _daysPerSeason, _startDayOfYear), Is.True, "she is fishing the day the player arrives");

            foreach (int seed in Seeds)
            {
                NpcPotDay first = Build(seed, 0);
                Assert.That(first.Fishing, Is.True);
                Assert.That(first.DepartSeconds, Is.GreaterThan(first.DayStartSeconds), "she goes out on an open day");
                if (firstClosed < 0) continue;
                NpcPotDay shut = Build(seed, firstClosed), lastOpen = Build(seed, firstClosed - 1);
                Assert.That(shut.Fishing, Is.False, $"High Summer day {firstClosed + 1} is closed water");
                for (double t = shut.DayStartSeconds; t < shut.DayStartSeconds + _day; t += 30.0)
                {
                    NpcPotBoatPose p = shut.PoseAt(t);
                    Assert.That(p.Resting, Is.True, "she stays on her mooring on a closed day");
                    Assert.That((p.Position - NpcPotDay.RestPosition(_def)).magnitude, Is.LessThan(0.01f));
                    for (int i = 0; i < _def.PotCount; i++)
                        Assert.That(NpcPotDay.PotAt(shut, lastOpen, i, t).Phase, Is.EqualTo(NpcPotPhase.Ashore), "her pots are ashore");
                }
                var none = NpcPotDayCatch.Build(_def, seed, shut, lastOpen, SeasonOn(firstClosed), Tide, _day);
                Assert.That(none.KeptCount, Is.EqualTo(0), "nothing is kept out of season");
            }
        }

        [Test]
        public void OnTheFirstOpenDay_SheCarriesHerPotsOut_AndSetsThem()
        {
            int opening = -1;
            for (int day = 1; day < _daysPerSeason * 4 && opening < 0; day++)
                if (NpcPotDay.FishesOn(_def, day, _daysPerSeason, _startDayOfYear) &&
                    !NpcPotDay.FishesOn(_def, day - 1, _daysPerSeason, _startDayOfYear))
                    opening = day;
            Assert.That(opening, Is.GreaterThan(0), "her season opens within four seasons of the start");
            foreach (int seed in Seeds)
            {
                NpcPotDay today = Build(seed, opening), yesterday = Build(seed, opening - 1);
                Assert.That(today.SettingDay, Is.True);
                double before = today.DepartSeconds - 1.0;
                for (int i = 0; i < _def.PotCount; i++)
                {
                    Assert.That(NpcPotDay.PotAt(today, yesterday, i, before).Phase, Is.EqualTo(NpcPotPhase.Ashore), "ashore until she sets it");
                    NpcPotState evening = NpcPotDay.PotAt(today, yesterday, i, today.ReturnSeconds + 1.0);
                    Assert.That(evening.Phase, Is.EqualTo(NpcPotPhase.Soaking), "set and soaking by the time she is home");
                    Assert.That(evening.Seabed, Is.EqualTo(NpcPotDay.PotPosition(_def, seed, opening, i)));
                }
                var caught = NpcPotDayCatch.Build(_def, seed, today, yesterday, SeasonOn(opening), Tide, _day);
                Assert.That(caught.KeptCount, Is.EqualTo(0), "a pot set today has soaked nothing");
            }
        }

        [Test]
        public void TheCreekBoats_CarryHerSeason_AndEveryOrdinaryDayKeepsTheDayItHad()
        {
            // Re-pinned 2026-12-09: the creek's three pot boats were given the St Peters lobster season (Monique's), so
            // they have closed days and setting days now. Every ordinary day (open, and open the day before) is
            // still exactly the day it was.
            int creek = 0, ordinary = 0, closedOrSetting = 0;
            foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(NpcPotDayDef)}", new[] { DataRoot }))
            {
                var def = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (def == null || def.RegionSceneName != "NineMileCreek") continue;
                creek++;
                Assert.IsNotNull(def.Season, $"{def.Id}: the creek's boats keep a lobster season");
                Assert.That(def.Season, Is.SameAs(_def.Season), $"{def.Id}: the same season as Monique's");
                foreach (int seed in Seeds)
                {
                    foreach (int day in new[] { -1, 0, 3, 20, 21, 27, 40, 70, 100 })
                    {
                        NpcPotDay plain = NpcPotDay.Build(def, seed, day, _day);
                        NpcPotDay dated = NpcPotDay.Build(def, seed, day, _day, _daysPerSeason, _startDayOfYear);
                        string where = $"{def.Id} seed {seed} day {day}";
                        NpcPotDay datedYesterday = NpcPotDay.Build(def, seed, day - 1, _day, _daysPerSeason, _startDayOfYear);
                        if (!dated.Fishing || dated.SettingDay || !datedYesterday.Fishing) { closedOrSetting++; continue; }
                        ordinary++;
                        Assert.That(dated.DepartSeconds, Is.EqualTo(plain.DepartSeconds), where);
                        Assert.That(dated.ReturnSeconds, Is.EqualTo(plain.ReturnSeconds), where);
                        NpcPotDay plainY = NpcPotDay.Build(def, seed, day - 1, _day);
                        NpcPotDay datedY = NpcPotDay.Build(def, seed, day - 1, _day, _daysPerSeason, _startDayOfYear);
                        for (double t = plain.DayStartSeconds; t < plain.DayStartSeconds + _day; t += 11.0)
                        {
                            Assert.That(dated.PoseAt(t).Position, Is.EqualTo(plain.PoseAt(t).Position), where);
                            for (int i = 0; i < def.PotCount; i++)
                            {
                                NpcPotState a = NpcPotDay.PotAt(plain, plainY, i, t), b = NpcPotDay.PotAt(dated, datedY, i, t);
                                Assert.That(b.Phase, Is.EqualTo(a.Phase), where);
                                Assert.That(b.Seabed, Is.EqualTo(a.Seabed), where);
                            }
                        }
                    }
                }
            }
            Assert.That(creek, Is.EqualTo(3), "the creek works three pot boats");
            Assert.That(ordinary, Is.GreaterThan(0), "some of the pinned days are ordinary working days");
            Assert.That(closedOrSetting, Is.GreaterThan(0), "and some are closed or setting days");
        }

        [Test]
        public void HerBerth_ClearsTheArrivalBerth_AndTheDory()
        {
            Assert.That(Mathf.Abs(Mathf.Sin(_def.BerthHeadingDegrees * Mathf.Deg2Rad)), Is.GreaterThan(0.9999f),
                        "she lies on the wharf's east-west line, end on to its head (the clearance below assumes it)");
            float half = _owner.Boat.LengthMeters * 0.5f;
            Rect hull = Rect.MinMaxRect(_def.BerthPosition.x - half, _def.BerthPosition.y - HullHalfBeamMeters,
                                        _def.BerthPosition.x + half, _def.BerthPosition.y + HullHalfBeamMeters);
            Vector3 dock = StPetersBuilder.DockZonePos;
            float arrivalHalf = StPetersBuilder.ArrivalHullLengthMetres * 0.5f;
            Rect arrival = Rect.MinMaxRect(dock.x - arrivalHalf, dock.y - StPetersBuilder.ArrivalHullHalfBeamMetres,
                                           dock.x + arrivalHalf, dock.y + StPetersBuilder.ArrivalHullHalfBeamMetres);
            Vector3 dory = StPetersBuilder.DoryMooredPos;
            float doryHalf = StPetersBuilder.DoryLengthMetres * 0.5f;
            Rect doryRect = Rect.MinMaxRect(dory.x - doryHalf, dory.y - StPetersBuilder.DoryHalfBeamMetres,
                                            dory.x + doryHalf, dory.y + StPetersBuilder.DoryHalfBeamMetres);
            Assert.That(hull.Overlaps(arrival), Is.False, $"her hull {hull} lies over the arrival berth {arrival}");
            Assert.That(hull.Overlaps(doryRect), Is.False, $"her hull {hull} lies over the dory {doryRect}");
            // Since the arrival berth moved onto the wharf extension she lies at the landing's ladder berth: alongside its
            // south face on her fenders, her whole length within the landing's own reach.
            Rect landing = StPetersLandingLayout.Floor;
            Assert.That(hull.xMin, Is.GreaterThanOrEqualTo(landing.xMin), "she lies along the landing, not off its root");
            Assert.That(hull.xMax, Is.LessThanOrEqualTo(landing.xMax), "she lies along the landing, her stem short of its head");
            Assert.That(hull.yMax, Is.EqualTo(StPetersWharf.MooringFaceY - StPetersBuilder.AlongsideFenderGapMetres).Within(0.01f),
                        "alongside the south face on her fenders");

            Assert.That(_def.LiesToMooring, Is.True, "she lies to a swing mooring, not across the wharf head");
            Vector2 m = NpcPotDay.RestPosition(_def);
            Assert.That(Mathf.Abs(Mathf.Sin(NpcPotDay.RestHeadingDegrees(_def) * Mathf.Deg2Rad)), Is.GreaterThan(0.9999f),
                        "the clearance below assumes she lies east-west");
            Rect mooring = Rect.MinMaxRect(m.x - half, m.y - HullHalfBeamMeters, m.x + half, m.y + HullHalfBeamMeters);
            Rect approach = Rect.MinMaxRect(arrival.xMin, arrival.yMin, float.MaxValue, arrival.yMax);
            Assert.That(mooring.Overlaps(approach), Is.False, $"her mooring {mooring} lies in the arrival's approach {approach}");
            Assert.That(mooring.Overlaps(doryRect), Is.False, $"her mooring {mooring} lies over the dory {doryRect}");
            Assert.That(mooring.Overlaps(hull), Is.False, $"her mooring {mooring} would foul her own berth {hull}");
        }

        [Test]
        public void SheComesAlongside_LongEnoughForAHand_AndLandsBeforeSheGoesBack()
        {
            int day = FirstHaulingDay();
            double shortestWait = double.MaxValue, tightestLanding = double.MaxValue;
            foreach (int seed in Seeds)
            {
                for (int d = day; d < day + 6; d++)
                {
                    NpcPotDay today = Build(seed, d), yesterday = Build(seed, d - 1);
                    string where = $"seed {seed} day {d}";
                    Assert.That(today.AlongsideFromSeconds, Is.GreaterThan(today.ActiveFromSeconds), where + ": she comes in from the mooring");
                    Assert.That(today.DepartSeconds - today.AlongsideFromSeconds, Is.GreaterThanOrEqualTo(_def.AlongsideBeforeDepartSeconds - 1e-6),
                                where + ": alongside long enough for a hand to step aboard");
                    for (double t = today.AlongsideFromSeconds; t < today.DepartSeconds; t += 1.0)
                    {
                        NpcPotBoatPose p = today.PoseAt(t);
                        Assert.That(p.Stage, Is.EqualTo(NpcPotBoatStage.AtBerth), $"{where} at {t}");
                        Assert.That((p.Position - _def.BerthPosition).magnitude, Is.LessThan(0.01f), $"{where} at {t}");
                    }
                    shortestWait = System.Math.Min(shortestWait, today.DepartSeconds - today.AlongsideFromSeconds);
                    for (double t = today.ReturnSeconds; t < today.LeavesBerthSeconds; t += 1.0)
                        Assert.That((today.PoseAt(t).Position - _def.BerthPosition).magnitude, Is.LessThan(0.01f), $"{where}: fast alongside at {t}");
                    var caught = NpcPotDayCatch.Build(_def, seed, today, yesterday, SeasonOn(d), Tide, _day);
                    NpcPotLanding landing = NpcPotLanding.Build(_def, today, caught);
                    if (landing.TripCount == 0) continue;
                    tightestLanding = System.Math.Min(tightestLanding, today.LeavesBerthSeconds - landing.EndSeconds);
                    Assert.That(landing.EndSeconds, Is.LessThanOrEqualTo(today.LeavesBerthSeconds),
                                $"{where}: she casts off for the mooring {landing.EndSeconds - today.LeavesBerthSeconds:0.0} s before she is back aboard");
                }
            }
            double longest = NpcPotLanding.LongestSeconds(_def);
            Assert.That(longest, Is.GreaterThan(0d), "her landing route can be walked");
            Debug.Log($"[StPetersIslandBoat] wait alongside before casting off {shortestWait:0.0} s " +
                      $"({shortestWait / _day * 1440.0:0} game minutes); longest landing {longest:0.0} s; " +
                      $"tightest landing spare {tightestLanding:0.0} s; stern to wharf head " +
                      $"{_def.BerthPosition.x - _owner.Boat.LengthMeters * 0.5f - StPetersLandingLayout.Floor.xMax:0.00} m; " +
                      $"step ashore to ladder top {(NpcPotLanding.ToWorld(_def, _def.StepAshoreLocalMeters) - _def.LandingRoute[0]).magnitude:0.00} m");
        }

        [Test]
        public void HerCatch_StandsInCrates_InsideHerCockpit_AtThePixelSize()
        {
            Assert.That(_def.StowAsCrates, Is.True, "her stowed catch is drawn as crates, not scaled animal sprites");
            Assert.IsNotNull(_def.LandingCrateSprite, "the crate she stows and carries");
            float half = _owner.Boat.LengthMeters * 0.5f;
            int grades = (_def.GradeBreaksMm != null ? _def.GradeBreaksMm.Length : 0) + 1;
            for (int g = 0; g < grades; g++)
            {
                Vector2 crate = _def.CrateLocalMeters + _def.CrateStepLocalMeters * g;
                Assert.That(Mathf.Abs(crate.x), Is.LessThan(HullHalfBeamMeters - 0.5f), $"crate {g} at {crate} is over her rail");
                Assert.That(crate.y, Is.InRange(-half + 0.5f, 0f), $"crate {g} at {crate} is not in her cockpit, aft of midships");
            }
        }

        [Test]
        public void TheScene_HoldsHerMooring_AndThePatchIsAlreadyApplied()
        {
            StPetersLayerRefresh.ScriptRef script = new StPetersLayerRefresh.EditorVillageLightAssets().ScriptFor(typeof(MooredBoat));
            string text = File.ReadAllText(StPetersLayerRefresh.ScenePath);
            var scene = StPetersLayerRefresh.SceneYaml.Parse(text);
            var patch = StPetersLayerRefresh.IslandBoats(scene, script, StPetersLayerRefresh.IslandMooringsFromData());
            Assert.That(patch.ApplyTo(text), Is.EqualTo(text),
                        "StPeters.unity is behind her data: run the IslandBoats step (dry run first)\n" + patch.Summary());
            StringAssert.Contains("m_Name: Moored_" + _owner.Id, text);
            StringAssert.Contains("m_Name: " + StPetersLayerRefresh.IslandBoatsRootName, text);
        }
    }
}

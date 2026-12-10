using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The NPC setting day made visible: how many of her pots stand on her deck and on the wharf at any second
    /// (read off her day, never saved), that her string fits her deck in one trip and her day still ends before
    /// midnight, where her wharf stack stands, what she publishes as her deck load, and that her catch is kept
    /// under her own licence, not the player's.
    /// </summary>
    public sealed class NpcPotStackTests
    {
        private const string Traps = "Assets/_Project/Data/Traps/";
        private const double SecondsPerDay = GameConfig.DefaultSecondsPerDay;
        private const int Seed = 1234;

        // Each pot day and the deck of the boat that works it.
        private static readonly object[] Boats =
        {
            new object[] { "StpLandryMoniquePotDay", "LobsterInshoreHardtopNorthumberlandIso" },
            new object[] { "NmcArsenaultLeoPotDay", "LobsterStandardHardtopNorthumberlandIso" },
            new object[] { "NmcDoironYvettePotDay", "LobsterStandardOpenFundyIso" },
            new object[] { "NmcGallantMariePotDay", "CapeIslanderIso" },
        };

        [TearDown]
        public void TearDown()
        {
            UnlicensedCatch.ResetCatalog();
            GameServices.Reset();
        }

        // ---- the counts -----------------------------------------------------------------------------------

        [Test]
        public void OnSettingDayHerStringGoesOutTripByTrip_AndEachStackLosesItsPotsAsTheyGo()
        {
            NpcPotDayDef def = Day("StpLandryMoniquePotDay");
            Assert.IsNotNull(def.Season, "her water has a season, so she has a setting day");
            NpcPotDay day = SettingDay(def, out int dayIndex);
            int total = day.StringPots;
            Assert.AreEqual(NpcPotDay.StringPotsOf(def), total);
            Assert.Greater(total, def.PotsPerTrip, "her string is bigger than her deck: more than one trip");
            Assert.AreEqual((total + def.PotsPerTrip - 1) / def.PotsPerTrip, day.TripDepartSeconds.Length);
            Assert.AreEqual(total, day.TripLoad.Sum(), "every pot of her string goes out");
            Assert.IsTrue(day.TripLoad.All(l => l > 0 && l <= def.PotsPerTrip), "no trip carries more than her deck holds");
            Assert.AreEqual(day.DepartSeconds, day.TripDepartSeconds[0]);

            double before = day.DepartSeconds - 1.0;
            Assert.AreEqual(total, NpcPotStackCounts.Ashore(day, before), "the whole string on the wharf until she casts off");
            Assert.AreEqual(0, NpcPotStackCounts.Aboard(day, before));
            int left = total, first = 0;
            for (int k = 0; k < day.TripDepartSeconds.Length; k++)
            {
                double go = day.TripDepartSeconds[k];
                int load = day.TripLoad[k];
                left -= load;
                Assert.AreEqual(left, NpcPotStackCounts.Ashore(day, go), $"trip {k}: the wharf stack gives up her load");
                Assert.AreEqual(load, NpcPotStackCounts.Aboard(day, go), $"trip {k}: loaded");
                for (int j = first; j < first + load; j++)
                {
                    Assert.Greater(day.StringSetStart[j], go, $"pot {j} goes over after its trip leaves");
                    int stillAboard = Enumerable.Range(first, load).Count(q => day.StringSetStart[q] > day.StringSetStart[j]);
                    Assert.AreEqual(stillAboard, NpcPotStackCounts.Aboard(day, day.StringSetStart[j]), $"pot {j} goes over: the deck stack loses it");
                    Assert.AreEqual(left, NpcPotStackCounts.Ashore(day, day.StringSetStart[j]));
                }
                double last = Enumerable.Range(first, load).Max(q => day.StringSetStart[q]) + def.SetSeconds;
                if (k + 1 < day.TripDepartSeconds.Length)
                {
                    Assert.Greater(day.TripDepartSeconds[k + 1], last, "back for the next load after the last pot is over");
                    Assert.AreEqual(0, NpcPotStackCounts.Aboard(day, 0.5 * (last + day.TripDepartSeconds[k + 1])), "an empty deck between trips");
                }
                first += load;
            }
            Assert.AreEqual(0, NpcPotStackCounts.Ashore(day, day.ReturnSeconds));
            Assert.AreEqual(0, NpcPotStackCounts.Aboard(day, day.ReturnSeconds), "home with an empty deck");
            for (int i = 0; i < day.PotCount; i++)
                Assert.AreEqual(day.StringSetStart[i], day.SetStart[i], $"today's pot {i} is string pot {i}, set on the first trip");
            Assert.IsTrue(day.FitsTheDay(SecondsPerDay), "all her trips end before midnight");

            NpcPotDay closed = ClosedDay(def, dayIndex);
            Assert.AreEqual(total, NpcPotStackCounts.Ashore(closed, closed.DayStartSeconds + 0.5 * SecondsPerDay), "closed: the whole string ashore");
            Assert.AreEqual(0, NpcPotStackCounts.Aboard(closed, closed.DayStartSeconds + 0.5 * SecondsPerDay));

            NpcPotDay hauling = NpcPotDay.Build(def, Seed, dayIndex + 1, SecondsPerDay, GameConfig.DefaultDaysPerSeason,
                                                GameConfig.DefaultDaysPerSeason);
            Assert.IsTrue(hauling.Fishing && !hauling.SettingDay, "the day after setting day she hauls");
            for (double t = hauling.DayStartSeconds; t < hauling.DayStartSeconds + SecondsPerDay; t += 60.0)
            {
                Assert.AreEqual(0, NpcPotStackCounts.Aboard(hauling, t), "her pots are on the bottom");
                Assert.AreEqual(0, NpcPotStackCounts.Ashore(hauling, t));
            }
        }

        // ---- her string ---------------------------------------------------------------------------------

        [TestCaseSource(nameof(Boats))]
        public void HerStringIsWorkedASectionADay_OnTheTimingsHerDayAlwaysHad(string dayName, string deckName)
        {
            NpcPotDayDef def = Day(dayName);
            NpcPotDayDef one = Object.Instantiate(def);
            try
            {
                one.StringPots = 0;   // the string as one section: the day as it was
                for (int d = -3; d <= 60; d++)
                {
                    NpcPotDay a = NpcPotDay.Build(def, Seed, d, SecondsPerDay), b = NpcPotDay.Build(one, Seed, d, SecondsPerDay);
                    Assert.AreEqual(b.DepartSeconds, a.DepartSeconds, $"day {d}");
                    Assert.AreEqual(b.ReturnSeconds, a.ReturnSeconds, $"day {d}");
                    Assert.AreEqual(b.ActiveFromSeconds, a.ActiveFromSeconds, $"day {d}");
                    Assert.AreEqual(b.ActiveUntilSeconds, a.ActiveUntilSeconds, $"day {d}");
                    Assert.AreEqual(b.PotCount, a.PotCount, $"day {d}");
                    for (int i = 0; i < a.PotCount; i++)
                    {
                        Assert.AreEqual(b.SetPositions[i], a.SetPositions[i], $"day {d} pot {i}");
                        Assert.AreEqual(b.HaulStart[i], a.HaulStart[i], $"day {d} pot {i}");
                        Assert.AreEqual(b.SetStart[i], a.SetStart[i], $"day {d} pot {i}");
                    }
                    for (double t = a.DayStartSeconds; t < a.DayStartSeconds + SecondsPerDay; t += 37.0)
                        Assert.AreEqual(b.PoseAt(t).Position, a.PoseAt(t).Position, $"day {d} at {t}");
                }
            }
            finally { Object.DestroyImmediate(one); }

            int sections = (NpcPotDay.StringPotsOf(def) + def.PotCount - 1) / def.PotCount;
            var visited = new HashSet<int>();
            for (int d = 100; d < 100 + sections; d++)
            {
                NpcPotDay day = NpcPotDay.Build(def, Seed, d, SecondsPerDay);
                Assert.AreEqual(sections, day.Sections);
                Assert.AreEqual(NpcPotDay.SectionOn(def, d), day.Section);
                for (int i = 0; i < day.PotCount; i++) visited.Add(day.StringIndexOf(i));
            }
            Assert.AreEqual(NpcPotDay.StringPotsOf(def), visited.Count, $"{def.Id}: her whole string is visited in {sections} days");
            Debug.Log($"[pot-stacks] {def.Id}: string {NpcPotDay.StringPotsOf(def)}, section {def.PotCount}, every pot visited in {sections} days");
        }

        [TestCaseSource(nameof(Boats))]
        public void EachTripFitsHerDeck_AndEveryDayEndsBeforeMidnight(string dayName, string deckName)
        {
            NpcPotDayDef def = Day(dayName);
            PotStackDef pot = Stack();
            BoatDeckDef deck = AssetDatabase.FindAssets("t:BoatDeckDef " + deckName)
                .Select(g => AssetDatabase.LoadAssetAtPath<BoatDeckDef>(AssetDatabase.GUIDToAssetPath(g)))
                .First(d => d != null && d.name == deckName);
            DeckPotStowageDef stowage = pot.StowageFor(deck);
            Assert.IsNotNull(stowage, $"{deckName}: no stowage on the pot stack def (re-run the deck gear bake)");
            int capacity = DeckPotPacker.Capacity(DeckPotPacker.Pack(deck, stowage, pot));

            int fits = 0;
            for (int n = 1; n <= 24; n++)
            {
                NpcPotDayDef copy = Object.Instantiate(def);
                copy.PotCount = n;
                copy.StringPots = 0;
                bool ok = NpcPotDay.Build(copy, Seed, 40, SecondsPerDay).FitsTheDay(SecondsPerDay);
                Object.DestroyImmediate(copy);
                if (!ok) break;
                fits = n;
            }
            int perTrip = def.PotsPerTrip > 0 ? def.PotsPerTrip : NpcPotDay.StringPotsOf(def);
            Debug.Log($"[pot-stacks] {def.Id} on {deckName}: section {def.PotCount} (a hauling day fits up to {fits}), " +
                      $"string {NpcPotDay.StringPotsOf(def)}, {perTrip} a trip, deck holds {capacity}");
            Assert.LessOrEqual(perTrip, capacity, "a trip carries no more than her deck holds");
            Assert.LessOrEqual(def.PotCount, fits, "her hauling day ends before midnight");
            int year = 4 * GameConfig.DefaultDaysPerSeason;
            for (int d = 1; d <= year; d++)
            {
                NpcPotDay day = NpcPotDay.Build(def, Seed, d, SecondsPerDay, GameConfig.DefaultDaysPerSeason, GameConfig.DefaultDaysPerSeason);
                Assert.IsTrue(day.FitsTheDay(SecondsPerDay), $"{def.Id}: day {d} ({(day.SettingDay ? "setting" : day.Fishing ? "hauling" : "closed")}) runs past midnight");
            }
            // Her setting day for her whole string, season or not (the creek boats have no season yet).
            NpcPotDay setting = SettingDayOf(def, 40);
            Assert.IsTrue(setting.FitsTheDay(SecondsPerDay), $"{def.Id}: setting her whole string runs past midnight");
            Debug.Log($"[pot-stacks] {def.Id}: setting day in {setting.TripDepartSeconds.Length} trips, home at " +
                      $"{24.0 * (setting.ActiveUntilSeconds - setting.DayStartSeconds) / SecondsPerDay:0.00} h");
        }

        [TestCaseSource(nameof(Boats))]
        public void BetweenSettingTrips_SheLiesFastAtHerBerth_WhereAHandMayStepAboardOrAshore(string dayName, string deckName)
        {
            NpcPotDayDef def = Day(dayName);
            Assert.IsNotNull(def.Season, $"{def.Id}: a lobster season, so a setting day");
            NpcPotDay day = SettingDay(def, out _);
            int trips = (day.StringPots + def.PotsPerTrip - 1) / Mathf.Max(1, def.PotsPerTrip);
            Assert.AreEqual(trips, day.TripDepartSeconds.Length, $"{def.Id}: her string goes out in as many trips as her deck needs");
            int first = 0;
            for (int k = 0; k + 1 < day.TripDepartSeconds.Length; k++)
            {
                first += day.TripLoad[k];
                double lastSet = Enumerable.Range(first - day.TripLoad[k], day.TripLoad[k]).Max(j => day.StringSetStart[j]);
                double reload = day.TripLoad[k + 1] * def.ReloadSecondsPerPot;
                double stopFrom = day.TripDepartSeconds[k + 1] - reload, stopTo = day.TripDepartSeconds[k + 1];
                Assert.Greater(stopFrom, lastSet, "home before she reloads");
                for (double t = stopFrom + 0.5; t < stopTo; t += Mathf.Max(0.5f, (float)(reload / 6.0)))
                {
                    NpcPotBoatPose pose = day.PoseAt(t);
                    Assert.AreEqual(NpcPotBoatStage.AtBerth, pose.Stage, $"{def.Id} trip {k} reload at {t}");
                    Assert.Less((pose.Position - def.BerthPosition).magnitude, 0.01f, "fast at her berth, not her mooring");
                    Assert.IsTrue(NpcPotCrewRules.MayBoard(pose.Stage) && NpcPotCrewRules.MayStepAshore(pose.Stage),
                                  "alongside: a hand may come and go");
                    Assert.IsFalse(pose.UnderWay);
                    Assert.AreEqual(0, NpcPotStackCounts.Aboard(day, t), "loading: the next trip goes aboard as she casts off");
                }
                NpcPotBoatPose leaving = day.PoseAt(stopTo + 1.0);
                Assert.IsTrue(leaving.UnderWay, $"{def.Id}: away again after the reload");
                Assert.IsFalse(NpcPotCrewRules.MayStepAshore(leaving.Stage), "no stepping ashore once she is under way");
            }
            Assert.IsTrue(day.FitsTheDay(SecondsPerDay), $"{def.Id}: fast again before midnight; the next morning starts at her berth");
            NpcPotDay next = NpcPotDay.Build(def, Seed, day.DayIndex + 1, SecondsPerDay, GameConfig.DefaultDaysPerSeason, GameConfig.DefaultDaysPerSeason);
            Assert.AreEqual(NpcPotDay.RestPosition(def), next.PoseAt(next.DayStartSeconds).Position, "the next morning starts where she rests");
            Assert.AreEqual(NpcPotDay.RestPosition(def), day.PoseAt(day.DayStartSeconds + SecondsPerDay - 1.0).Position, "at rest before midnight");
            Debug.Log($"[pot-stacks] {def.Id}: setting day {day.DayIndex}, trips {string.Join("/", day.TripLoad)}, home " +
                      $"{24.0 * (day.ActiveUntilSeconds - day.DayStartSeconds) / SecondsPerDay:0.00} h");
        }
        // ---- the wharf stack ------------------------------------------------------------------------------

        // Where the player stands when St Peters loads (PlayerWalkController's position in the scene).
        private static readonly Vector2 StPetersArrival = new Vector2(211.0f, 3.63f);

        [TestCaseSource(nameof(Boats))]
        public void HerWharfStackStandsBesideTheTopOfHerLadder(string dayName, string deckName)
        {
            NpcPotDayDef def = Day(dayName);
            PotStackDef pot = Stack();
            int all = NpcPotDay.StringPotsOf(def);
            if (def.ShoreStack.NoStack)
            {
                Assert.IsFalse(NpcPotStacks.TryShorePlan(def, pot, all, out _, out _, out _), $"{def.Id}: no wharf stack until a place is chosen");
                return;
            }
            Assert.IsTrue(NpcPotStacks.TryShorePlan(def, pot, all, out List<PotColumn> cols, out int[] tiers, out Vector2 at),
                          $"{def.Id}: her berth gives no place for a wharf stack");
            Assert.AreEqual(all, tiers.Sum(), "every pot is in the stack");
            Assert.AreEqual((all + pot.ShoreTiers - 1) / pot.ShoreTiers, cols.Count);
            Assert.IsTrue(tiers.All(t => t >= 1 && t <= pot.ShoreTiers));
            Assert.IsTrue(cols.All(c => c.AlongHull), "round ends to the camera");
            Vector2 ladder = def.LandingRoute[0];
            Assert.Greater(Vector2.Dot(at - ladder, def.LandingRoute[1] - ladder), 0f, "on the side her first step goes, onto the wharf");
            Assert.Less((at - ladder).magnitude, 5f, "near it");
            for (int i = 0; i < cols.Count; i++)
                for (int j = i + 1; j < cols.Count; j++)
                    Assert.IsFalse(cols[i].PlanRect.Overlaps(cols[j].PlanRect), $"{def.Id}: stacks {i} and {j} overlap");
            if (def.RegionSceneName == "StPeters")
                foreach (PotColumn c in cols)
                {
                    Rect r = c.PlanRect;
                    var world = new Rect(r.position + at, r.size);
                    float dx = Mathf.Max(world.xMin - StPetersArrival.x, 0f, StPetersArrival.x - world.xMax);
                    float dy = Mathf.Max(world.yMin - StPetersArrival.y, 0f, StPetersArrival.y - world.yMax);
                    Assert.Greater(Mathf.Sqrt(dx * dx + dy * dy), 0.8f, $"{def.Id}: a stack stands where the player comes ashore");
                }
        }
        // ---- the load she publishes -----------------------------------------------------------------------

        [Test]
        public void HerDeckLoadIsHerPotsTimesTheirMass()
        {
            var go = new GameObject("load");
            try
            {
                NpcDeckLoad load = go.AddComponent<NpcDeckLoad>();
                // A pot weighs what its trap does: the stack names its trap, and the trap owns the mass.
                TrapDef trap = AssetDatabase.LoadAssetAtPath<TrapDef>("Assets/_Project/Data/Traps/LobsterTrap.asset");
                Assert.AreEqual(Stack().TrapDefId, trap.Id);
                load.MassPerPotKg = trap.MassKg;
                load.MassIsAssumption = trap.MassIsAssumption;
                load.PotsAboard = 25;
                IDeckLoad read = go.GetComponent<IDeckLoad>();
                Assert.IsNotNull(read, "read through Core");
                Assert.AreEqual(25 * 32f, read.DeckLoadKg, 1e-3f);
                Assert.IsTrue(read.MassIsAssumption);
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---- whose licence --------------------------------------------------------------------------------

        [Test]
        public void HerHaulIsKeptUnderHerLicence_NotThePlayers()
        {
            GameServices.Reset();
            UnlicensedCatch.UseCatalog(CatalogSource.Licenses());
            GameServices.Licenses = null;   // the player holds nothing
            var items = new[] { new CatchItem("fish.lobster", "fish.lobster", FishCategory.Shellfish, 1f, 28, 0.2f) };
            var players = new DeckPot(null, null, "pot#player", 0d, 7, items, null, default);
            Assert.IsTrue(players.Animals[0].Unlicensed, "the player's own pot: his wallet gates it");
            var hers = new DeckPot(null, null, "pot#npc", 0d, 7, items, null, default, playerLicences: false);
            Assert.IsFalse(hers.Animals[0].Unlicensed, "her pot: her licence, her catch");
            Assert.IsTrue(hers.Animals[0].Keeper);
        }

        // ---- helpers --------------------------------------------------------------------------------------

        private static NpcPotDayDef Day(string name)
        {
            var def = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(Traps + name + ".asset");
            Assert.IsNotNull(def, name);
            return def;
        }

        private static PotStackDef Stack()
        {
            var def = AssetDatabase.LoadAssetAtPath<PotStackDef>("Assets/_Project/Data/Resources/Catalog/Boats/LobsterPotStack.asset");
            Assert.IsNotNull(def, "bake the deck gear: no pot stack def");
            return def;
        }

        private static NpcPotDay SettingDay(NpcPotDayDef def, out int dayIndex)
        {
            int span = 8 * GameConfig.DefaultDaysPerSeason;
            for (dayIndex = 1; dayIndex < span; dayIndex++)
            {
                NpcPotDay d = NpcPotDay.Build(def, Seed, dayIndex, SecondsPerDay, GameConfig.DefaultDaysPerSeason,
                                              GameConfig.DefaultDaysPerSeason);
                if (d.SettingDay) return d;
            }
            Assert.Fail($"{def.Id}: no setting day in {span} days");
            return null;
        }

        /// <summary>Her setting day for her whole string: her season's when she has one, else day <paramref name="d"/> built as one.</summary>
        private static NpcPotDay SettingDayOf(NpcPotDayDef def, int d)
            => def.Season != null ? SettingDay(def, out _) : NpcPotDay.BuildSettingDay(def, Seed, d, SecondsPerDay);

        private static NpcPotDay ClosedDay(NpcPotDayDef def, int from)
        {
            for (int d = from - 1; d > from - 8 * GameConfig.DefaultDaysPerSeason; d--)
            {
                NpcPotDay day = NpcPotDay.Build(def, Seed, d, SecondsPerDay, GameConfig.DefaultDaysPerSeason,
                                                GameConfig.DefaultDaysPerSeason);
                if (!day.Fishing) return day;
            }
            Assert.Fail($"{def.Id}: no closed day before setting day");
            return null;
        }
    }
}

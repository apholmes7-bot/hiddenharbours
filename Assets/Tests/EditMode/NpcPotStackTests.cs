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
        public void OnSettingDayHerPotsGoAboardAtCastOff_AndTheDeckStackLosesOneAsEachGoesOver()
        {
            NpcPotDayDef def = Day("StpLandryMoniquePotDay");
            Assert.IsNotNull(def.Season, "her water has a season, so she has a setting day");
            NpcPotDay day = SettingDay(def, out int dayIndex);
            int n = day.PotCount;
            Assert.Greater(n, 0);

            Assert.AreEqual(n, NpcPotStackCounts.Ashore(day, day.DepartSeconds - 1.0), "on the wharf until she casts off");
            Assert.AreEqual(0, NpcPotStackCounts.Aboard(day, day.DepartSeconds - 1.0));
            Assert.AreEqual(0, NpcPotStackCounts.Ashore(day, day.DepartSeconds), "all loaded as she casts off");
            Assert.AreEqual(n, NpcPotStackCounts.Aboard(day, day.DepartSeconds));
            for (int i = 0; i < n; i++)
            {
                Assert.AreEqual(n - i - 1, NpcPotStackCounts.Aboard(day, day.SetStart[i]), $"pot {i} goes over: the stack loses it");
                Assert.AreEqual(0, NpcPotStackCounts.Ashore(day, day.SetStart[i]));
            }
            Assert.AreEqual(0, NpcPotStackCounts.Aboard(day, day.ReturnSeconds), "home with an empty deck");

            NpcPotDay closed = ClosedDay(def, dayIndex);
            Assert.AreEqual(n, NpcPotStackCounts.Ashore(closed, closed.DayStartSeconds + 0.5 * SecondsPerDay), "closed: all ashore");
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
        public void HerStringGoesOutInOneTrip_AndHerDayStillEndsBeforeMidnight(string dayName, string deckName)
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
            for (int n = 1; n <= 60; n++)
            {
                NpcPotDayDef copy = Object.Instantiate(def);
                copy.PotCount = n;
                bool ok = NpcPotDay.Build(copy, Seed, 40, SecondsPerDay).FitsTheDay(SecondsPerDay);
                Object.DestroyImmediate(copy);
                if (!ok) break;
                fits = n;
            }
            Debug.Log($"[pot-stacks] {def.Id} on {deckName}: PotCount {def.PotCount}, deck holds {capacity}, " +
                      $"a hauling day fits up to {fits}");
            Assert.LessOrEqual(def.PotCount, capacity, "her whole string goes out in one trip");
            Assert.LessOrEqual(def.PotCount, fits, "her hauling day ends before midnight");
            // Every day of a year, hauling or setting, with each day's own cast-off jitter and pot shifts.
            int year = 4 * GameConfig.DefaultDaysPerSeason;
            for (int d = 1; d <= year; d++)
            {
                NpcPotDay day = NpcPotDay.Build(def, Seed, d, SecondsPerDay, GameConfig.DefaultDaysPerSeason, GameConfig.DefaultDaysPerSeason);
                Assert.IsTrue(day.FitsTheDay(SecondsPerDay), $"{def.Id}: day {d} ({(day.SettingDay ? "setting" : day.Fishing ? "hauling" : "closed")}) runs past midnight");
            }
        }

        // ---- the wharf stack ------------------------------------------------------------------------------

        [TestCaseSource(nameof(Boats))]
        public void HerWharfStackStandsBesideTheTopOfHerLadder(string dayName, string deckName)
        {
            NpcPotDayDef def = Day(dayName);
            PotStackDef pot = Stack();
            Assert.IsTrue(NpcPotStacks.TryShorePlan(def, pot, def.PotCount, out List<PotColumn> cols, out int[] tiers, out Vector2 at),
                          $"{def.Id}: her berth gives no place for a wharf stack");
            Assert.AreEqual(def.PotCount, tiers.Sum(), "every pot is in the stack");
            Assert.AreEqual((def.PotCount + pot.ShoreTiers - 1) / pot.ShoreTiers, cols.Count);
            Assert.IsTrue(tiers.All(t => t >= 1 && t <= pot.ShoreTiers));
            Assert.IsTrue(cols.All(c => c.AlongHull), "round ends to the camera");
            Vector2 ladder = def.LandingRoute[0];
            Assert.Greater(Vector2.Dot(at - ladder, def.LandingRoute[1] - ladder), 0f, "on the side her first step goes, onto the wharf");
            Assert.Less((at - ladder).magnitude, 3f, "beside it");
            for (int i = 0; i < cols.Count; i++)
                for (int j = i + 1; j < cols.Count; j++)
                    Assert.IsFalse(cols[i].PlanRect.Overlaps(cols[j].PlanRect), $"{def.Id}: stacks {i} and {j} overlap");
        }

        // ---- the load she publishes -----------------------------------------------------------------------

        [Test]
        public void HerDeckLoadIsHerPotsTimesTheirMass()
        {
            var go = new GameObject("load");
            try
            {
                NpcDeckLoad load = go.AddComponent<NpcDeckLoad>();
                load.MassPerPotKg = Stack().PotMassKg;
                load.MassIsAssumption = Stack().PotMassIsAssumption;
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

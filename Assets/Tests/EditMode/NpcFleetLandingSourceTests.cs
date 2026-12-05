using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Plan slice S7, the Fishing side: the NPC pot boats' landings as the market reads them, on the committed
    /// Defs. The rows are exactly the keepers the boats carry up the ladder, they are a pure function of
    /// (seed, day), and only earlier work is ever needed to answer a day.
    /// </summary>
    public class NpcFleetLandingSourceTests
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const string FishFolder = "Assets/_Project/Data/Fish";
        private const double Day = GameConfig.DefaultSecondsPerDay;
        private static readonly int[] Seeds = { 0, 1, 4242, 987654321 };
        /// <summary>Days probed: a full year at the default calendar, so every season's fishing is read.</summary>
        private const int DaysProbed = 4 * GameConfig.DefaultDaysPerSeason;

        private List<NpcPotDayDef> _defs;

        private static float Tide(double t) => 1.1f * Mathf.Sin((float)(t / Day * 4.0 * Mathf.PI));

        private static Season SeasonOf(int day, double secondsPerDay)
            => NpcFleetLandingSource.SeasonOfDay(day, secondsPerDay, null);

        private NpcFleetLandingSource Source(int seed)
            => new NpcFleetLandingSource(_defs, () => seed, Tide, () => Day, SeasonOf);

        [SetUp]
        public void SetUp()
        {
            FishSpeciesRegistry.Reset();
            _defs = new List<NpcPotDayDef>();
            foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(NpcPotDayDef)}", new[] { DataRoot }))
            {
                var def = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (def != null) _defs.Add(def);
            }
            _defs.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(FishSpeciesDef)}", new[] { FishFolder }))
            {
                var fish = AssetDatabase.LoadAssetAtPath<FishSpeciesDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (fish != null) FishSpeciesRegistry.Register(fish);
            }
        }

        [TearDown]
        public void TearDown() => FishSpeciesRegistry.Reset();

        [Test]
        public void Landings_AreDeterministic_FromSeedAndDay_InAnyOrderAsked()
        {
            Assert.That(_defs.Count, Is.GreaterThan(0), "the creek's pot boats are committed Defs");
            foreach (int seed in Seeds)
            {
                var forward = Source(seed);
                var backward = Source(seed);
                var a = new List<NpcFleetLanding>();
                var b = new List<NpcFleetLanding>();
                var answers = new Dictionary<int, List<NpcFleetLanding>>();
                for (int d = 0; d < DaysProbed; d++)
                {
                    a.Clear();
                    forward.LandingsOn(d, a);
                    answers[d] = new List<NpcFleetLanding>(a);
                }
                for (int d = DaysProbed - 1; d >= 0; d--)
                {
                    b.Clear();
                    backward.LandingsOn(d, b);
                    CollectionAssert.AreEqual(answers[d], b, $"seed {seed} day {d}: asked in another order, a different answer");
                }
            }
        }

        [Test]
        public void Landings_AreExactlyTheBoatsKeepers_AtTheirPort()
        {
            foreach (int seed in Seeds)
            {
                var source = Source(seed);
                var rows = new List<NpcFleetLanding>();
                for (int d = 0; d < DaysProbed; d++)
                {
                    int kept = 0;
                    float keptKg = 0f;
                    foreach (NpcPotDayDef def in _defs)
                    {
                        if (NpcPotDay.Problem(def) != null) continue;
                        NpcPotDay today = NpcPotDay.Build(def, seed, d, Day);
                        NpcPotDay yesterday = NpcPotDay.Build(def, seed, d - 1, Day);
                        NpcPotDayCatch caught = NpcPotDayCatch.Build(def, seed, today, yesterday, SeasonOf(d, Day), Tide, Day);
                        kept += caught.KeptCount;
                        keptKg += caught.KeptKg;
                    }

                    rows.Clear();
                    source.LandingsOn(d, rows);
                    int count = 0;
                    float kg = 0f;
                    foreach (NpcFleetLanding row in rows)
                    {
                        Assert.That(row.Count, Is.GreaterThan(0));
                        Assert.That(string.IsNullOrEmpty(row.SpeciesId), Is.False);
                        Assert.That(_defs.Exists(x => x.RegionSceneName == row.Port), $"{row.Port} is a boat's port");
                        count += row.Count;
                        kg += row.Kg;
                    }
                    Assert.AreEqual(kept, count, $"seed {seed} day {d}: the market counts what the skippers land");
                    Assert.AreEqual(keptKg, kg, 1e-3f, $"seed {seed} day {d}");
                }
            }
        }

        [Test]
        public void ADayItCannotComputeYet_AddsNothing_AndIsNotRemembered()
        {
            bool ready = false;
            var source = new NpcFleetLandingSource(_defs, () => 1, Tide, () => Day, SeasonOf, () => ready);
            var rows = new List<NpcFleetLanding>();
            for (int d = 0; d < DaysProbed; d++) source.LandingsOn(d, rows);
            Assert.That(rows, Is.Empty, "no environment yet: no landings, no guesses");

            ready = true;
            var expected = new List<NpcFleetLanding>();
            var fresh = Source(1);
            for (int d = 0; d < DaysProbed; d++) { source.LandingsOn(d, rows); fresh.LandingsOn(d, expected); }
            CollectionAssert.AreEqual(expected, rows, "once ready it answers as if it had never been asked");
        }

        [Test]
        public void SeasonOfDay_FollowsTheOneCalendar()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            try
            {
                for (int d = 0; d < DaysProbed; d += 7)
                    Assert.AreEqual(GameCalendar.AtDay(d, config.DaysPerSeason, config.StartDayOfYear).Season,
                                    NpcFleetLandingSource.SeasonOfDay(d, config.SecondsPerDay, config), $"day {d}");
            }
            finally { Object.DestroyImmediate(config); }
        }
    }
}

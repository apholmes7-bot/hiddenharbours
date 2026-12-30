using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.World;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Every authored NPC pot day is workable on the real ground: she floats the whole way at the lowest tide,
    /// her pots lie in fishable water, and each rope reaches the surface at the highest.
    /// </summary>
    public class NpcPotDayContentTests
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const double TrackStepClockSeconds = 0.5;
        private static readonly int[] Seeds = { 0, 1, 4242, 987654321 };
        private const int DaysProbed = 6;

        private static List<NpcPotDayDef> LoadAll()
        {
            var list = new List<NpcPotDayDef>();
            foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(NpcPotDayDef)}", new[] { DataRoot }))
            {
                var def = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (def != null) list.Add(def);
            }
            return list;
        }

        private static BoatOwnerDef OwnerOf(NpcPotDayDef def)
        {
            foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(BoatOwnerDef)}", new[] { DataRoot }))
            {
                var owner = AssetDatabase.LoadAssetAtPath<BoatOwnerDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (owner != null && owner.Id == def.OwnerId) return owner;
            }
            return null;
        }

        /// <summary>The ground and the tide a Def's region is tested on: the live ground's elevation, the
        /// spring low and spring high water, and (for a painted region) the deepest bed its map can hold.</summary>
        private readonly struct RegionWater
        {
            public readonly ITidalTerrain Ground;
            public readonly float SpringLow;
            public readonly float SpringHigh;
            /// <summary>The painted map's lowest elevation, or NaN where the ground is not clamped by a map.</summary>
            public readonly float Floor;

            public RegionWater(ITidalTerrain ground, float springLow, float springHigh, float floor)
            {
                Ground = ground; SpringLow = springLow; SpringHigh = springHigh; Floor = floor;
            }
        }

        /// <summary>The painted field as a ground, without a scene object (the live terrain samples the same field).</summary>
        private sealed class PaintedGround : ITidalTerrain
        {
            private readonly PaintedHeightField _field;
            public PaintedGround(PaintedHeightField field) { _field = field; }
            public float ElevationAt(Vector2 worldPos) => _field.ElevationAt(worldPos);
        }

        private const string StPetersSeabedPath = "Assets/_Project/Data/Terrain/StPetersSeabed.asset";

        /// <summary>The water a Def's region is tested on. A new region adds its ground here.</summary>
        private static RegionWater WaterOf(NpcPotDayDef def)
        {
            switch (def.RegionSceneName)
            {
                case "NineMileCreek":
                    return new RegionWater(NineMileCreekLiveGround.Plan,
                        NineMileCreekMainland.SpringLowWater, NineMileCreekMainland.SpringHighWater, float.NaN);
                case "StPeters":
                {
                    var map = AssetDatabase.LoadAssetAtPath<PaintedHeightMap>(StPetersSeabedPath);
                    Assert.IsNotNull(map, $"{StPetersSeabedPath} is the island's live seabed");
                    Assert.IsNotNull(map.Field, $"{StPetersSeabedPath} does not decode");
                    return new RegionWater(new PaintedGround(map.Field),
                        StPetersBuilder.TideMean - StPetersBuilder.TideAmplitude,
                        StPetersBuilder.TideMean + StPetersBuilder.TideAmplitude, map.MinElevation);
                }
                default:
                    Assert.Fail($"{def.Id}: no test ground is wired for region '{def.RegionSceneName}' yet");
                    return default;
            }
        }

        /// <summary>The least water her pot must have at spring low. The trap's own minimum, except in a region
        /// whose painted seabed cannot hold that much anywhere (St Peters floors at -4 m, so 1.8 m at spring
        /// low): there the pot must lie on the deepest bed the map has, and the shortfall is the map's.</summary>
        private static float LeastSoakAtSpringLow(NpcPotDayDef def, RegionWater water)
        {
            float wanted = def.Trap.MinSoakDepthMeters;
            if (float.IsNaN(water.Floor)) return wanted;
            return Mathf.Min(wanted, water.SpringLow - water.Floor - FloorToleranceMeters);
        }

        private const float FloorToleranceMeters = 0.05f;

        [Test]
        public void Days_Exist_WithStableIds_AnOwner_AndAPot()
        {
            var defs = LoadAll();
            Assert.IsNotEmpty(defs, "the working coast ships at least one NpcPotDayDef in Data/");

            var ids = new HashSet<string>();
            var owners = new HashSet<string>();
            foreach (var def in defs)
            {
                string path = AssetDatabase.GetAssetPath(def);
                StringAssert.StartsWith("potday.", def.Id, $"{path}: def ids are type.snake_case");
                Assert.That(def.Id, Does.Match("^potday\\.[a-z0-9_]+$"), path);
                Assert.IsTrue(ids.Add(def.Id), $"{path}: duplicate id '{def.Id}'");
                Assert.IsTrue(owners.Add(def.OwnerId), $"{path}: owner '{def.OwnerId}' already works another day");
                Assert.IsNotNull(OwnerOf(def), $"{path}: no BoatOwnerDef has id '{def.OwnerId}'");
                Assert.IsNotNull(def.Trap, $"{path}: no Trap");
                Assert.IsNotNull(def.Trap.BuoySprite, $"{path}: her pot has no buoy sprite");
                Assert.IsNull(NpcPotDay.Problem(def), $"{path}: {NpcPotDay.Problem(def)}");
                Assert.That(def.BuoyColour.a, Is.EqualTo(1f), $"{path}: a float is opaque");
            }
        }

        [Test]
        public void TheLibrary_ListsEveryDay_AndNothingElse()
        {
            var library = Resources.Load<NpcPotDayLibrary>(NpcPotDayLibrary.ResourcesPath);
            Assert.IsNotNull(library, "Resources/NpcPotDayLibrary.asset is what the run-time presenter reads");
            CollectionAssert.AllItemsAreNotNull(library.Days);
            CollectionAssert.AreEquivalent(LoadAll(), library.Days);
        }

        [Test]
        public void EveryDay_FitsTheClock_AtTheDefaultDayLength()
        {
            foreach (var def in LoadAll())
            {
                foreach (int seed in Seeds)
                {
                    for (int day = 0; day < DaysProbed; day++)
                    {
                        NpcPotDay d = NpcPotDay.Build(def, seed, day, GameConfig.DefaultSecondsPerDay);
                        Assert.That(d.FitsTheDay(GameConfig.DefaultSecondsPerDay), Is.True,
                                    $"{def.Id} seed {seed} day {day}: out {d.DepartSeconds - d.DayStartSeconds:0} s, " +
                                    $"home {d.ReturnSeconds - d.DayStartSeconds:0} s of {GameConfig.DefaultSecondsPerDay} s");
                    }
                }
            }
            // The longest day she can have: the latest she ever casts off, on a plain day and on the day the whole string goes out.
            foreach (var def in LoadAll())
            {
                NpcPotDayDef latest = AtHerLatest(def);
                foreach (int seed in Seeds)
                {
                    for (int day = 0; day < DaysProbed; day++)
                    {
                        AssertHomeBeforeMidnight(latest, NpcPotDay.Build(latest, seed, day, GameConfig.DefaultSecondsPerDay), "a plain day", seed, day);
                        AssertHomeBeforeMidnight(latest, NpcPotDay.BuildSettingDay(latest, seed, day, GameConfig.DefaultSecondsPerDay), "setting day", seed, day);
                    }
                }
                Object.DestroyImmediate(latest);
            }
        }

        /// <summary>Marie sets her whole string in one day, in two trips, and is home by about nine at the latest.</summary>
        [Test]
        public void MarieGallant_IsHomeByNine_OnTheDaySheSetsHerString()
        {
            const double homeBy = 21.5;   // "about nine", with her latest morning allowed for
            NpcPotDayDef latest = AtHerLatest(LoadAll().Single(d => d.Id == "potday.nmc_gallant_marie"));
            foreach (int seed in Seeds)
            {
                NpcPotDay day = NpcPotDay.BuildSettingDay(latest, seed, 98, GameConfig.DefaultSecondsPerDay);
                Assert.AreEqual(NpcPotDay.StringPotsOf(latest), day.TripLoad.Sum(), "every pot goes out");
                Assert.LessOrEqual(HomeHour(day), homeBy, $"seed {seed}");
            }
            Object.DestroyImmediate(latest);
        }

        /// <summary>The same day, always at the latest end of her departure's spread.</summary>
        private static NpcPotDayDef AtHerLatest(NpcPotDayDef def)
        {
            NpcPotDayDef d = Object.Instantiate(def);
            d.DepartHour += d.DepartJitterMinutes / 60f;
            if (d.SecondTripDepartHour > 0f) d.SecondTripDepartHour += d.DepartJitterMinutes / 60f;
            d.DepartJitterMinutes = 0f;
            return d;
        }

        private static double HomeHour(NpcPotDay d) => 24.0 * (d.ActiveUntilSeconds - d.DayStartSeconds) / GameConfig.DefaultSecondsPerDay;

        private static void AssertHomeBeforeMidnight(NpcPotDayDef def, NpcPotDay d, string what, int seed, int day)
            => Assert.That(d.FitsTheDay(GameConfig.DefaultSecondsPerDay), Is.True,
                           $"{def.Id} seed {seed} day {day}, {what}, cast off at her latest: done at {HomeHour(d):F2} h");

        [Test]
        public void SheFloats_TheWholeDay_AtSpringLow()
        {
            foreach (var def in LoadAll())
            {
                RegionWater water = WaterOf(def);
                ITidalTerrain ground = water.Ground;
                BoatOwnerDef owner = OwnerOf(def);
                Assert.IsNotNull(owner, def.Id);
                Assert.IsNotNull(owner.Boat, $"{def.Id}: her owner has no hull");
                Assert.That(def.DraughtMeters, Is.GreaterThanOrEqualTo(owner.Boat.DraughtMeters),
                            $"{def.Id}: the day's draught is shallower than her hull Def's");

                float least = float.MaxValue;
                float deepestKeelAllowed = water.SpringLow - def.DraughtMeters - def.KeelClearanceMeters;
                foreach (int seed in Seeds)
                {
                    for (int day = 0; day < DaysProbed; day++)
                    {
                        NpcPotDay d = NpcPotDay.Build(def, seed, day, GameConfig.DefaultSecondsPerDay);
                        for (double t = d.ActiveFromSeconds; t <= d.ActiveUntilSeconds; t += TrackStepClockSeconds)
                        {
                            NpcPotBoatPose pose = d.PoseAt(t);
                            float bed = ground.ElevationAt(pose.Position);
                            least = Mathf.Min(least, water.SpringLow - bed);
                            Assert.That(bed, Is.LessThanOrEqualTo(deepestKeelAllowed),
                                        $"{def.Id} seed {seed} day {day}: at {pose.Position} ({pose.Stage}) the bed is {bed:0.00} m; " +
                                        $"she draws {def.DraughtMeters} m and spring low is {water.SpringLow:0.00} m");
                        }
                    }
                }
                TestContext.WriteLine($"{def.Id}: least water under her track at spring low {least:0.00} m");
            }
        }

        [Test]
        public void HerPots_LieInFishableWater_AndEveryRopeReachesTheSurfaceAtSpringHigh()
        {
            foreach (var def in LoadAll())
            {
                RegionWater water = WaterOf(def);
                ITidalTerrain ground = water.Ground;
                foreach (int seed in Seeds)
                {
                    for (int day = -1; day < DaysProbed; day++)
                    {
                        for (int i = 0; i < def.PotCount; i++)
                        {
                            Vector2 pot = NpcPotDay.PotPosition(def, seed, day, i);
                            float bed = ground.ElevationAt(pot);
                            float low = water.SpringLow - bed;
                            float high = water.SpringHigh - bed;
                            string where = $"{def.Id} seed {seed} day {day} pot {i} at {pot} (bed {bed:0.00} m)";
                            Assert.That(low, Is.GreaterThanOrEqualTo(LeastSoakAtSpringLow(def, water)), $"{where}: too shoal at spring low");
                            Assert.That(high, Is.LessThanOrEqualTo(def.Trap.MaxSoakDepthMeters), $"{where}: too deep at spring high");
                            Assert.That(PotRopeMath.IsDrowned(def.RopeLengthMeters, high), Is.False,
                                        $"{where}: {high:0.00} m of water drowns a {def.RopeLengthMeters} m rope");
                        }
                    }
                }
            }
        }
    }
}

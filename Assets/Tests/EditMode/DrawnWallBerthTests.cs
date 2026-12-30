using System.Collections.Generic;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>At a quay face drawn below its lip a hull lies with her drawn side at the wall's drawn foot, whatever
    /// her beam and whatever the tide: no strip of water on the wall, and no hull drawn over the planks.</summary>
    public class DrawnWallBerthTests
    {
        const string Creek = "region.nine_mile_creek", RicePoint = "region.rice_point";
        const string BerthFolder = "Assets/_Project/Data/Resources/PlayerBerths/";
        const string FacePath = "Assets/_Project/Data/Regions/Fenders/FenderRun_RicePointFace.asset";
        const string EndPath = "Assets/_Project/Data/Regions/Fenders/FenderRun_RicePointEnd.asset";
        /// <summary>The water asked for between his boat and the trawler when both are home.</summary>
        const float ClearOfTheTrawlerMetres = 2f;

        /// <summary>Two art pixels at 32 px/m.</summary>
        const float DrawnTolerance = 2f / 32f;
        static readonly float[] Waters = { -2.2f, 0f, 2.2f };

        static IEnumerable<BoatHullDef> Hulls()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:BoatHullDef", new[] { "Assets/_Project/Data/Boats" }))
                yield return AssetDatabase.LoadAssetAtPath<BoatHullDef>(AssetDatabase.GUIDToAssetPath(guid));
        }

        static PlayerBerth Slot(string name) => AssetDatabase.LoadAssetAtPath<PlayerBerth>(BerthFolder + name + ".asset");

        static Vector2 Drawn(Vector2 centre, Vector2 at, float water) => new Vector2(at.x,
            centre.y + (at.y - centre.y) * IsoGround.GroundDepthScale + water * IsoGround.HeightScale);

        static HullFootprint Laid(PlayerBerth slot, BoatHullDef hull) => HullFootprint.FromHeading(slot.Centre(hull),
            slot.Heading, hull.LengthMeters, HullPresence.HalfBeamOf(hull));

        [Test]
        public void AtNineMileCreek_EveryHullTheBerthTakes_LiesAtTheDrawnFootOfTheWall_AtEveryTide()
        {
            var slot = Slot("NineMileCreekApron");
            int laid = 0;
            var faults = new List<string>();
            foreach (var hull in Hulls())
            {
                if (!slot.Fits(hull)) continue;
                laid++;
                var her = Laid(slot, hull);
                foreach (float water in Waters)
                {
                    float wall = TidalFaceWaterline.WaterlineWorldY(NineMileCreekGroundPlan.NorthFaceY,
                        NineMileCreekGroundPlan.DeckElevation, water);
                    float side = Drawn(her.Center, her.Center + Vector2.up * her.HalfBeam, water).y;
                    if (Mathf.Abs(side - wall) > DrawnTolerance)
                        faults.Add($"{hull.Id} at {water:0.0}: her side is drawn {side - wall:0.00} m above the wall's foot");
                }
            }
            Assert.GreaterOrEqual(laid, 20);
            Assert.IsEmpty(faults, string.Join("\n", faults));
        }

        /// <summary>The neighbours' wall berths, their working days and his own berth are one rule.</summary>
        [Test]
        public void TheNeighboursAtTheCreeksWall_LieByTheSameRuleAsHisOwnBoat()
        {
            var slot = Slot("NineMileCreekApron");
            int laid = 0;
            var faults = new List<string>();
            foreach (var owner in NineMileCreekMooredFleet.LoadOwners())
            {
                if (owner.LiesAtTheFloat) continue;
                laid++;
                Vector2 berth = NineMileCreekGroundSteps.WallBerth(owner.BerthIndex, NineMileCreekMooredFleet.HalfBeamOf(owner));
                if (Mathf.Abs(berth.y - slot.Centre(owner.Boat).y) > 1e-3f)
                    faults.Add($"{owner.Id} lies at {berth.y:0.000}, his own boat of that beam at {slot.Centre(owner.Boat).y:0.000}");
                foreach (var day in PotDays())
                    if (day.OwnerId == owner.Id && Vector2.Distance(day.BerthPosition, berth) > 0.005f)
                        faults.Add($"{day.Id} comes home to {day.BerthPosition}, her berth is {berth}");
                var her = HullFootprint.FromHeading(berth, slot.Heading, owner.Boat.LengthMeters, HullPresence.HalfBeamOf(owner.Boat));
                float outside = her.Center.y - her.HalfBeam;
                if (outside < slot.Working.yMin) faults.Add($"{owner.Id}'s outer side {outside:0.00} is outside the water kept for the fleet");
            }
            Assert.AreEqual(5, laid);
            Assert.IsEmpty(faults, string.Join("\n", faults));
        }

        static IEnumerable<HiddenHarbours.Fishing.NpcPotDayDef> PotDays()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:NpcPotDayDef", new[] { "Assets/_Project/Data/Traps" }))
                yield return AssetDatabase.LoadAssetAtPath<HiddenHarbours.Fishing.NpcPotDayDef>(AssetDatabase.GUIDToAssetPath(guid));
        }

        [Test]
        public void TheIslandBoatAtStPeters_LiesOffThePierAsHisOwnDoes()
        {
            var slot = Slot("StPetersLadder");
            foreach (var guid in AssetDatabase.FindAssets("t:BoatOwnerDef", new[] { "Assets/_Project/Data/Boats" }))
            {
                var owner = AssetDatabase.LoadAssetAtPath<BoatOwnerDef>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (var day in PotDays())
                    if (day.OwnerId == owner.Id && day.RegionSceneName == "StPeters")
                    {
                        Assert.That(day.BerthPosition.y, Is.EqualTo(slot.Centre(owner.Boat).y).Within(0.02f), owner.Id);
                        return;
                    }
            }
            Assert.Fail("no island boat");
        }

        [Test]
        public void TheTrawlerAtRicePoint_LiesByTheSameRuleAsHisOwnBoat()
        {
            var slot = Slot("RicePointFace");
            var fleet = Resources.Load<NpcTrawlFleet>(NpcTrawlFleet.ResourcesPath);
            foreach (var trawler in fleet.Trawlers)
            {
                var day = trawler.Day;
                var her = HullFootprint.FromHeading(day.BerthPosition, day.BerthHeadingDegrees, trawler.Hull.LengthMeters,
                    HullPresence.HalfBeamOf(trawler.Hull));
                Assert.That(day.BerthHeadingDegrees, Is.EqualTo(slot.Heading).Within(0.05f), "drawn along the drawn wall");
                Assert.That(slot.DrawnClearance(her), Is.EqualTo(0f).Within(DrawnTolerance), "her side at the wall's drawn foot");
            }
        }

        /// <summary>A background boat whose art is one picture rides the tide too, as the ones with a full compass do.</summary>
        [Test]
        public void EveryBackgroundBoat_IsBuiltToRideTheTide([Values(true, false)] bool compass)
        {
            var shipped = AssetDatabase.LoadAssetAtPath<AmbientFleetDef>("Assets/_Project/Data/Boats/StPetersAmbientFleet.asset");
            var def = Object.Instantiate(shipped);
            if (!compass) { def.HullVisual = null; def.HullFacings = System.Array.Empty<Sprite>(); }
            var go = new GameObject("fleet");
            var sea = new Sea();
            try
            {
                GameServices.Reset();
                GameServices.Environment = sea;
                Assert.AreEqual(compass, def.HasFullHullCompass());
                var build = typeof(AmbientFleetPresenter).GetMethod("BuildFleet",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                build.Invoke(go.AddComponent<AmbientFleetPresenter>(), new object[] { def });
                int boats = 0;
                foreach (var wave in go.GetComponentsInChildren<BoatWaveMotion>(true))
                {
                    boats++;
                    var ride = wave.GetComponent<HullTideRide>();
                    Assert.IsNotNull(ride, wave.name + " does not ride the tide");
                    foreach (float water in Waters)
                    {
                        sea.Level = water;
                        Assert.That(ride.ScreenRiseNow(), Is.EqualTo(TidalRide.ScreenRise(water, 0f)).Within(1e-4f), wave.name);
                    }
                }
                Assert.AreEqual(def.BoatCount, boats);
            }
            finally
            {
                GameServices.Reset();
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(def);
            }
        }

        [TestCase("Dory")]
        [TestCase("LobsterBoat")]
        [TestCase("CapeIslander")]
        public void AtRicePoint_SheLiesAlongTheWharfsEnd_ClearOfThePlanks(string asset)
        {
            var run = AssetDatabase.LoadAssetAtPath<WharfFenderRunDef>(EndPath);
            var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/" + asset + ".asset");
            var arrival = AssetDatabase.LoadAssetAtPath<LandScenePlanDef>(RicePointBuilder.PlanPath).BoatStart;
            var go = new GameObject();
            try
            {
                // Where a passage sets her down: on the region's arrival, on whatever heading she had.
                go.transform.SetPositionAndRotation(arrival, Quaternion.Euler(0f, 0f, -90f));
                Assert.IsTrue(new BerthChart().FitAtMark(go.transform, hull, false, RicePoint));
                var her = HullFootprint.FromBowDirection(go.transform.position, go.transform.up, hull.LengthMeters,
                    HullPresence.HalfBeamOf(hull));
                float nearest = float.PositiveInfinity;
                foreach (float water in Waters)
                    for (int i = 0; i < 4; i++)
                    {
                        Vector2 at = Drawn(her.Center, her.Corner(i), water);
                        float foot = run.LipYAt(at.x) - (run.DeckElevationMetres - water) * IsoGround.HeightScale;
                        nearest = Mathf.Min(nearest, (foot - at.y) / Mathf.Sqrt(1f + run.LipSlope * run.LipSlope));
                    }
                Assert.That(nearest, Is.EqualTo(0f).Within(DrawnTolerance),
                    $"{asset} lies {nearest:0.00} m off the drawn foot of the wall");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void AtRicePoint_HisBoatAndTheTrawler_LieClearOfEachOther()
        {
            var chart = new BerthChart();
            var end = Slot("RicePointEnd");
            var day = Resources.Load<NpcTrawlFleet>(NpcTrawlFleet.ResourcesPath).Trawlers[0];
            var hers = HullFootprint.FromHeading(day.Day.BerthPosition, day.Day.BerthHeadingDegrees, day.Hull.LengthMeters,
                HullPresence.HalfBeamOf(day.Hull));
            var field = RicePointBuilder.LoadPlan().Ground.Field;
            var go = new GameObject();
            int laid = 0, atTheRoads = 0;
            float closest = float.PositiveInfinity;
            var faults = new List<string>();
            try
            {
                foreach (var hull in Hulls())
                {
                    // The pool is seven metres deep: a coaster or a tanker has no business in this harbour at all.
                    if (hull.LengthMeters > day.Hull.LengthMeters) continue;
                    // However she comes to be along the trawler's face, a load or an arrival takes her off it.
                    go.transform.SetPositionAndRotation(day.Day.BerthPosition, Quaternion.Euler(0f, 0f, -day.Day.BerthHeadingDegrees));
                    bool fits = chart.FitAtMark(go.transform, hull, false, RicePoint);
                    Assert.AreEqual(end.Fits(hull), fits, hull.Id);
                    if (fits) laid++; else atTheRoads++;
                    var his = HullFootprint.FromBowDirection(go.transform.position, go.transform.up, hull.LengthMeters,
                        HullPresence.HalfBeamOf(hull));
                    float gap = his.SignedGapTo(hers);
                    TestContext.WriteLine($"{hull.Id} at {his.Center}, {gap:0.00} m");
                    closest = Mathf.Min(closest, gap);
                    if (gap < ClearOfTheTrawlerMetres) faults.Add($"{hull.Id} lies {gap:0.00} m from the trawler");
                    if (chart.IntersectsDeck(RicePoint, go.transform, hull)) faults.Add($"{hull.Id} is laid where the chart refuses her");
                    if (!fits && -2.2f - field.ElevationAt(his.Center) < hull.DraughtMeters) faults.Add($"{hull.Id} is aground at the roads");
                }
            }
            finally { Object.DestroyImmediate(go); }
            TestContext.WriteLine($"{laid} hulls at the wharf's end, {atTheRoads} at the roads, nearest {closest:0.00} m from the trawler");
            Assert.GreaterOrEqual(laid, 20);
            Assert.Greater(atTheRoads, 0);
            Assert.IsEmpty(faults, string.Join("\n", faults));
        }

        [Test]
        public void AtRicePoint_TheRoadsLieOffTheTrawlersTrack()
        {
            var end = Slot("RicePointEnd");
            var trawler = Resources.Load<NpcTrawlFleet>(NpcTrawlFleet.ResourcesPath).Trawlers[0];
            float beam = HullPresence.HalfBeamOf(trawler.Hull);
            Vector2 mark = RicePointLayer.RoadsMarkAt(end);
            foreach (var track in new[] { trawler.Day.HarbourHome, trawler.Day.HarbourOut })
                for (int i = 1; i < track.Length; i++)
                    foreach (Vector2 at in new[] { end.Roads, mark })
                    {
                        Vector2 along = track[i] - track[i - 1];
                        float t = Mathf.Clamp01(Vector2.Dot(at - track[i - 1], along) / along.sqrMagnitude);
                        Assert.That(Vector2.Distance(at, track[i - 1] + along * t), Is.GreaterThan(beam + ClearOfTheTrawlerMetres),
                            $"{at} on the leg {track[i - 1]} to {track[i]}");
                    }
        }

        [Test]
        public void ABoatSavedOnTheOldBerthLine_IsLaidAtTheFootOfTheWall()
        {
            var chart = new BerthChart();
            var slot = Slot("NineMileCreekApron");
            var go = new GameObject();
            try
            {
                foreach (var hull in Hulls())
                {
                    if (!slot.Fits(hull)) continue;
                    float beam = HullPresence.HalfBeamOf(hull);
                    go.transform.SetPositionAndRotation(new Vector2(NineMileCreekGroundPlan.BerthX,
                        NineMileCreekGroundPlan.FenderLineY - beam), Quaternion.Euler(0f, 0f, -90f));
                    Assert.IsTrue(chart.FitAtMark(go.transform, hull, false, Creek), hull.Id);
                    float wall = TidalFaceWaterline.WaterlineWorldY(NineMileCreekGroundPlan.NorthFaceY,
                        NineMileCreekGroundPlan.DeckElevation, 0f);
                    Assert.That(go.transform.position.y + beam * IsoGround.GroundDepthScale,
                        Is.EqualTo(wall).Within(DrawnTolerance), hull.Id);
                    Assert.IsFalse(chart.IntersectsDeck(Creek, go.transform, hull), hull.Id + " lies clear of the neighbours");
                    Vector3 at = go.transform.position;
                    chart.FitAtMark(go.transform, hull, false, Creek);
                    Assert.AreEqual(at, go.transform.position, hull.Id + " stays where she was laid");
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void EveryReachToTheWharf_IsMeasuredFromTheOldBerthLine()
        {
            var chart = new BerthChart();
            var slot = Slot("NineMileCreekApron");
            var go = new GameObject();
            try
            {
                foreach (var hull in Hulls())
                {
                    if (!slot.Fits(hull)) continue;
                    slot.Place(go.transform, hull, false);
                    Vector2 side = (Vector2)go.transform.position + chart.PlanSide(Creek, go.transform, hull)
                                   + Vector2.up * HullPresence.HalfBeamOf(hull);
                    Assert.That(side.x, Is.EqualTo(NineMileCreekGroundPlan.BerthX).Within(1e-3f), hull.Id);
                    Assert.That(side.y, Is.EqualTo(NineMileCreekGroundPlan.FenderLineY).Within(1e-3f), hull.Id);
                    // An untied boat eases off in the wind; what he could reach by plan must not run off faster.
                    Vector2 shift = chart.PlanSide(Creek, go.transform, hull);
                    go.transform.position += Vector3.down;
                    Assert.That(Vector2.Distance(shift, chart.PlanSide(Creek, go.transform, hull)), Is.LessThan(1e-3f),
                        hull.Id + " a metre off");
                    go.transform.position += Vector3.down * 3f;
                    Assert.AreEqual(Vector2.zero, chart.PlanSide(Creek, go.transform, hull), hull.Id + " off the wall");
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheBerthsKnowTheWallsAsTheyAreDrawn()
        {
            var creek = Slot("NineMileCreekApron");
            Assert.That(creek.LipElevation, Is.EqualTo(NineMileCreekGroundPlan.DeckElevation).Within(0.05f));
            Assert.That(creek.Face.y, Is.EqualTo(NineMileCreekGroundPlan.NorthFaceY));
            var rice = Slot("RicePointFace");
            var run = AssetDatabase.LoadAssetAtPath<WharfFenderRunDef>(FacePath);
            Assert.That(rice.LipElevation, Is.EqualTo(run.DeckElevationMetres));
            Assert.That(rice.Face.y, Is.EqualTo(run.LipYAt(rice.Face.x)).Within(0.02f), "the berth's mark is on the lip");
            Assert.That(Mathf.Tan((90f - rice.WallBearing) * Mathf.Deg2Rad), Is.EqualTo(run.LipSlope).Within(0.01f));
            var end = Slot("RicePointEnd");
            run = AssetDatabase.LoadAssetAtPath<WharfFenderRunDef>(EndPath);
            Assert.AreSame(end, rice.LaidAt, "the trawler has the face; he is laid at the end");
            Assert.That(end.LipElevation, Is.EqualTo(run.DeckElevationMetres));
            Assert.That(end.Face.y, Is.EqualTo(run.LipYAt(end.Face.x)).Within(0.02f), "the berth's mark is on the lip");
            Assert.That(Mathf.Tan((90f - end.WallBearing) * Mathf.Deg2Rad), Is.EqualTo(run.LipSlope).Within(0.01f));
            foreach (string timber in new[] { "StPetersHead", "StPetersLadder" })
                Assert.IsFalse(Slot(timber).HasDrawnWall, timber + " is a timber pier, drawn at its plan");
        }

        sealed class Sea : IEnvironmentService
        {
            public float Level;
            public int WorldSeed => 1;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => new EnvironmentSample(Vector2.zero, Vector2.zero, Level, default, 1f, 0f);
            public float TideHeightAt(double seconds) => Level;
            public float WaterLevelAt(double seconds) => Level;
        }

        [Test]
        public void AFloatsPicture_RisesWithTheTide_AsTheHullsDo_AndHerPlaceDoesNot()
        {
            var sea = new Sea();
            var root = new GameObject("float");
            try
            {
                GameServices.Reset();
                GameServices.Environment = sea;
                var picture = new GameObject("Visual");
                picture.transform.SetParent(root.transform, false);
                root.transform.position = new Vector3(3f, 7f, 0f);
                var wave = root.AddComponent<BuoyWaveVisual>();
                wave.Configure(picture.AddComponent<SpriteRenderer>(), picture.transform);
                foreach (float water in Waters)
                {
                    sea.Level = water;
                    Assert.That(wave.TideRiseNow(), Is.EqualTo(TidalRide.ScreenRise(water, 0f)).Within(1e-4f));
                    Assert.AreEqual(new Vector3(3f, 7f, 0f), root.transform.position);
                }
            }
            finally
            {
                GameServices.Reset();
                Object.DestroyImmediate(root);
            }
        }
    }
}
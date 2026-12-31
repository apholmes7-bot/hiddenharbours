using System.Collections.Generic;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.UI;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class PlaytestEdgeTests
    {
        static IEnumerable<BoatHullDef> Hulls()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:BoatHullDef", new[] {"Assets/_Project/Data/Boats"}))
                yield return AssetDatabase.LoadAssetAtPath<BoatHullDef>(AssetDatabase.GUIDToAssetPath(guid));
        }

        [Test]
        public void MusselBoatFitsTheCreekAndClearsTheWorkingWater()
        {
            var slot = Resources.Load<PlayerBerth>("PlayerBerths/NineMileCreekApron");
            var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/MusselBoat.asset");
            Assert.IsTrue(slot.Fits(hull), "The purchased hull must be included in both tide sweeps");
            var outline = HullFootprint.FromHeading(slot.Centre(hull), slot.Heading,
                hull.LengthMeters, HullPresence.HalfBeamOf(hull));
            var working = HullFootprint.FromHeading(slot.Working.center, 90, slot.Working.width, slot.Working.height / 2);
            Assert.GreaterOrEqual(outline.SignedGapTo(working), slot.Gap);
            TestContext.WriteLine($"Centre {slot.Centre(hull):F3}, working gap {outline.SignedGapTo(working):F3}");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EveryHullAtEveryPlayerBerth(bool high)
        {
            var island = new GameObject();
            var town = new GameObject();
            try
            {
                var st = island.AddComponent<TidalTerrain>();
                var creek = town.AddComponent<PaintedTidalTerrain>();
                StPetersBuilder.ConfigureTidalTerrain(st);
                creek.Map = NineMileCreekBuilder.LoadGround();
                var painted = StPetersNorthPocketTests.PaintedBed();
                var slots = Resources.LoadAll<PlayerBerth>("PlayerBerths");
                Assert.AreEqual(5, slots.Length);
                var ricePoint = RicePointBuilder.LoadPlan().Ground.Field;
                var chart = new BerthChart();
                int total = 0;
                var faults = new List<string>();
                foreach (var slot in slots)
                {
                    bool home = slot.RegionId == "region.st_peters", rice = slot.RegionId == "region.rice_point";
                    Rect planks = home ? StPetersWharf.WholeFootprint() : slot.Deck;
                    var deck = HullFootprint.FromHeading(planks.center, 90, planks.width, planks.height * .5f);
                    float water = home ? StPetersBuilder.TideMean + (high ? 1 : -1) * StPetersBuilder.TideAmplitude
                        : high ? NineMileCreekMainland.SpringHighWater : NineMileCreekMainland.SpringLowWater;
                    foreach (var hull in Hulls())
                    {
                        total++;
                        if (slot.LaidAt != null)    // a neighbour's wall: she is laid at the berth beside it, checked in its turn
                        {
                            Assert.AreEqual(slot.LaidAt.Fits(hull), slot.Fits(hull), hull.Id);
                            continue;
                        }
                        float beam = HullPresence.HalfBeamOf(hull);
                        if (!slot.Fits(hull))
                        {
                            Assert.IsTrue(hull.LengthMeters > slot.Length || hull.DraughtMeters > slot.Draught ||
                                          beam > slot.HalfBeam, hull.Id);
                            continue;
                        }
                        var centre = slot.Centre(hull);
                        Assert.AreSame(slot, chart.At(slot.RegionId, centre));
                        var outline = HullFootprint.FromHeading(centre, slot.Heading, hull.LengthMeters, beam);
                        // A slanted wall has no deck rectangle: there the gap is to its own drawn foot.
                        Assert.GreaterOrEqual(rice ? slot.DrawnClearance(outline) : outline.SignedGapTo(deck), slot.Gap - .001f, hull.Id);
                        float depth = float.PositiveInfinity;
                        for (int i = 0; i <= 32; i++)
                        for (int j = 0; j <= 8; j++)
                        {
                            var p = Vector2.Lerp(outline.SternPoint, outline.BowPoint, i / 32f)
                                    + outline.StarboardDirection * (beam * (j / 4f - 1));
                            depth = Mathf.Min(depth, water - (home ? Mathf.Max(st.ElevationAt(p), painted.ElevationAt(p)) : rice ? ricePoint.ElevationAt(p) : creek.ElevationAt(p)));
                        }
                        if (slot.Working.width > 0)
                            TestContext.WriteLine($"{slot.Id} {hull.Id} centre {centre:F3} depth {depth:F4} spare {depth-hull.DraughtMeters:F4}");
                        if (depth < hull.DraughtMeters - .001f)
                            faults.Add($"{slot.Id} {hull.Id} depth {depth:F2} needs {hull.DraughtMeters}");
                    }
                }
                Assert.GreaterOrEqual(total, 5 * 29);
                Assert.IsEmpty(faults, string.Join("\n", faults));
            }
            finally
            {
                Object.DestroyImmediate(island);
                Object.DestroyImmediate(town);
            }
        }

        /// <summary>The ladder berth at St Peters takes the 12 m lobster boats: they lie clear of the dory at the pier
        /// head and of the island boat, each at her own place.</summary>
        [Test]
        public void TheLadderBerthAtStPeters_TakesTheLobsterBoat_ClearOfEveryNeighbour()
        {
            var slot = Resources.Load<PlayerBerth>("PlayerBerths/StPetersLadder");
            var head = Resources.Load<PlayerBerth>("PlayerBerths/StPetersHead");
            BoatHullDef Named(string file) => AssetDatabase.LoadAssetAtPath<BoatHullDef>($"Assets/_Project/Data/Boats/{file}.asset");
            HullFootprint Lying(PlayerBerth at, BoatHullDef hull) =>
                HullFootprint.FromHeading(at.Centre(hull), at.Heading, hull.LengthMeters, HullPresence.HalfBeamOf(hull));
            Assert.IsTrue(slot.Fits(Named("LobsterBoat")), "the lobster boat");
            Assert.IsTrue(slot.Fits(Named("CapeIslander")), "the cape islander");

            var neighbours = new List<(string Name, HullFootprint Lies)> { ("the dory at the head", Lying(head, Named("Dory"))) };
            foreach (var guid in AssetDatabase.FindAssets("t:NpcPotDayDef", new[] { "Assets/_Project/Data/Traps" }))
            {
                var day = AssetDatabase.LoadAssetAtPath<HiddenHarbours.Fishing.NpcPotDayDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (day.RegionSceneName != "StPeters") continue;
                foreach (var g in AssetDatabase.FindAssets("t:BoatOwnerDef", new[] { "Assets/_Project/Data/Boats" }))
                {
                    var owner = AssetDatabase.LoadAssetAtPath<BoatOwnerDef>(AssetDatabase.GUIDToAssetPath(g));
                    if (owner.Id == day.OwnerId)
                        neighbours.Add((owner.Id, HullFootprint.FromHeading(day.BerthPosition, day.BerthHeadingDegrees,
                            owner.Boat.LengthMeters, HullPresence.HalfBeamOf(owner.Boat))));
                }
            }
            Assert.AreEqual(2, neighbours.Count, "premise: the dory and one island boat");
            foreach (var hull in Hulls())
            {
                if (!slot.Fits(hull)) continue;
                var her = Lying(slot, hull);
                foreach (var next in neighbours)
                {
                    float gap = her.SignedGapTo(next.Lies);
                    TestContext.WriteLine($"{hull.Id}: {gap:0.00} m to {next.Name}");
                    Assert.GreaterOrEqual(gap, slot.Gap, $"{hull.Id} and {next.Name}");
                }
            }
        }

        [Test]
        public void WorkingBerthsStayReservedForTheLocalFleet()
        {
            var chart = new BerthChart();
            var boat = new GameObject();
            try
            {
                boat.transform.rotation = Quaternion.Euler(0, 0, -90);
                var wall = NineMileCreekWharfWaterSide.WallCentres();
                foreach (var hull in Hulls())
                {
                    boat.transform.position = StPetersWharf.LandingBerth().position;
                    Assert.IsTrue(chart.IntersectsDeck("region.st_peters", boat.transform, hull), hull.Id);
                    for (int i = 1; i < wall.Length; i++)
                    {
                        boat.transform.position = new Vector2(wall[i], NineMileCreekGroundPlan.ArrivalPos.y);
                        Assert.IsTrue(chart.IntersectsDeck("region.nine_mile_creek", boat.transform, hull), hull.Id);
                    }
                }
            }
            finally { Object.DestroyImmediate(boat); }
        }

        [TestCase(800, 450)]
        [TestCase(1280, 720)]
        [TestCase(1920, 1080)]
        public void CardClearsHullEvenWithLittleWaterBelow(int w, int h)
        {
            foreach (float y in new[] { 0f, .2f, .5f })
            {
                var hull = new Rect(.35f * w, y * h, .30f * w, .15f * h);
                var card = new Rect(.45f * w, 0, .1f * w, .32f * h);
                var clear = HelmOverlayLayout.ClearHull(card, hull, w);
                Assert.IsFalse(clear.Overlaps(hull));
                Assert.Greater(clear.width, 0);
                Assert.GreaterOrEqual(clear.xMin, 0);
                Assert.LessOrEqual(clear.xMax, w);
            }
        }
    }
}

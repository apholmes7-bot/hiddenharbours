using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The walkers keep to the drawn road.</b> The flats edge (the visitors, Junior, every bar-head beach day) and
    /// the tavern's walk in from the green (Basil, Rose, Junior) follow the bar-head road as the terrain plan draws it,
    /// read from its asset; every walked point of them is on the road's 1.5 m; every roadside piece on that road and
    /// every piece in front of the tavern stands clear of the walked line by a walker's foot radius and skin; and every
    /// lane is dry at spring high water (media clip 3: the pair walked the grass north of the road, through the notice
    /// board, and Basil's last stretch brushed the keg stack).
    /// </summary>
    public class StPetersLanesFollowTheRoadTests
    {
        const string WharfDecorCatalogue = "docs/art/rigs/iso-rig-pack/wharf-decor-iso/wharfDecorRig.catalogue.json";
        const string YardIsoGeometry = "docs/art/rigs/gameplay/props/yardIsoRig.gameplay.json";
        const string VillagePlan = "Assets/_Project/Data/Regions/StPetersVillage/village_plan.st_peters.asset";
        const string RoadName = "bar_head_road";
        const float Step = 0.25f;

        static float Clear => StPetersTavernKit.WalkerFootRadiusMetres + StPetersTavernKit.WalkerSkinMetres;

        static Vector2[] Edge(StPetersRoutines.LaneTable t, string node)
        {
            int i = t.IndexOf(node);
            Assert.That(i, Is.GreaterThanOrEqualTo(0), $"no lane node '{node}'");
            return new[] { t.Positions[i] }
                .Concat(Enumerable.Range(t.ViaStart[i], t.ViaCount[i]).Select(k => t.Via[k]))
                .Concat(new[] { t.Positions[t.Parents[i]] }).ToArray();
        }

        static IEnumerable<Vector2> Samples(Vector2[] line, int fromSeg, int toSegExclusive)
        {
            for (int s = fromSeg; s < toSegExclusive; s++)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(line[s], line[s + 1]) / Step));
                for (int k = 0; k <= n; k++) yield return Vector2.Lerp(line[s], line[s + 1], k / (float)n);
            }
        }

        static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        static float LineDistance(Vector2 p, Vector2[] line)
        {
            float best = float.MaxValue;
            for (int s = 0; s + 1 < line.Length; s++) best = Mathf.Min(best, SegmentDistance(p, line[s], line[s + 1]));
            return best;
        }

        // ---- the road is read, not retyped -------------------------------------------------------------------------

        [Test]
        public void TheRoadIsThePlansOwn_TheBuildersLineRunOnIntoItsJoinPoints()
        {
            PathDef road = StPetersRoutines.LoadBarHeadRoad();
            Assert.That(road.Id, Is.EqualTo("path.stp_bar_head_road"));
            Assert.That(road.LineSource, Is.EqualTo("StPetersStarterSplat.VillageToBarHeadPath"));
            Vector2[] centre = StPetersRoutines.BarHeadRoadCentre(road);
            Vector2[] painter = StPetersStarterSplat.VillageToBarHeadPath();
            Assert.That(Vector2.Distance(centre[0], painter[0]), Is.LessThan(1e-3f), "the road starts at the green");
            foreach (Vector2 j in road.JoinPoints)
                Assert.That(centre.Any(c => Vector2.Distance(c, j) < 1e-3f), Is.True, $"join point {j} is not on the derived road");
        }

        [Test]
        public void TheFlatsEdge_CarriesEveryRoadBendBetweenTheFlatsAndTheDoor_InChildToParentOrder()
        {
            StPetersRoutines.LaneTable t = StPetersRoutines.BuildLaneTable();
            Vector2[] walk = StPetersRoutines.BarHeadRoadWalk(StPetersRoutines.LoadBarHeadRoad());
            Vector2[] edge = Edge(t, StPetersRoutines.LaneFlatsHead);
            Vector2 flats = edge[0];
            Polyline.NearestPoint(walk, 0, walk.Length, flats, out float flatsAlong);
            float doorAlong = StPetersRoutines.TavernDoorAlong(walk);
            var expected = new List<Vector2>();
            float along = 0f;
            for (int k = 0; k < walk.Length; k++)
            {
                if (k > 0) along += Vector2.Distance(walk[k - 1], walk[k]);
                if (along > doorAlong + 0.05f && along < flatsAlong - 0.05f) expected.Add(walk[k]);
            }
            expected.Reverse();
            // [the bar head (on the road: no foot of its own), ...road bends..., the road in front of the door, door yard]
            Vector2[] interior = edge.Skip(1).Take(edge.Length - 3).ToArray();
            Assert.That(interior.Length, Is.EqualTo(expected.Count), "the flats edge should carry every road bend between its two feet");
            for (int k = 0; k < expected.Count; k++)
                Assert.That(Vector2.Distance(interior[k], expected[k]), Is.LessThan(1e-3f), $"bend {k}");
            Assert.That(expected.Count, Is.GreaterThanOrEqualTo(5), "the road west of the door has the painter's bends and the plan's join points");
        }

        [Test]
        public void FromTheGreenToTheFlats_TheWalkPassesTheDoorOnTheRoad_NotUpToTheDoorYardAndBack()
        {
            StPetersRoutines.LaneTable t = StPetersRoutines.BuildLaneTable();
            int green = t.IndexOf(StPetersRoutines.LaneGreen), flats = t.IndexOf(StPetersRoutines.LaneFlatsHead);
            var nodePath = new int[t.Count * 2 + 2];
            int count = RoutineLaneTree.WriteNodePath(t.Parents, green, flats, nodePath);
            var poly = new Vector2[t.Via.Length + t.Count * 2 + 2];
            int n = RoutineLaneTree.WritePolyline(t.Parents, t.Positions, t.ViaStart, t.ViaCount, t.Via, nodePath, count, poly);
            Vector2 doorYard = t.Positions[t.IndexOf(StPetersRoutines.LaneTavern)];
            Assert.That(poly.Take(n).Any(p => Vector2.Distance(p, doorYard) < 1e-3f), Is.False,
                        "a walker passing the tavern for the flats steps up to its door yard and back");
        }

        // ---- on the dirt -------------------------------------------------------------------------------------------

        [Test]
        public void EveryWalkedPointOfTheFlatsAndTavernEdges_IsOnTheRoad_ButTheSpursToTheirEnds()
        {
            PathDef road = StPetersRoutines.LoadBarHeadRoad();
            Vector2[] centre = StPetersRoutines.BarHeadRoadCentre(road);
            float half = road.Width * 0.5f;
            StPetersRoutines.LaneTable t = StPetersRoutines.BuildLaneTable();

            // flats: [the bar head, on the road, ...road..., the road in front of the door, door yard]
            Vector2[] flats = Edge(t, StPetersRoutines.LaneFlatsHead);
            // tavern: [door yard, the road in front of the door, ...front pass..., green]
            Vector2[] tavern = Edge(t, StPetersRoutines.LaneTavern);
            float worst = 0f;
            foreach (var (name, line, from, to) in new[] { ("flats", flats, 0, flats.Length - 2), ("tavern", tavern, 1, tavern.Length - 1) })
                foreach (Vector2 p in Samples(line, from, to))
                {
                    float off = LineDistance(p, centre);
                    worst = Mathf.Max(worst, off);
                    Assert.That(off, Is.LessThanOrEqualTo(half + 1e-3f),
                                $"the {name} edge walks {off:0.00} m off the road's centre at {p}: off its {road.Width} m");
                }
            TestContext.Out.WriteLine($"worst walked point off the road's centre: {worst:0.00} m (half width {half})");

            // and the two spurs are short and straight: the door yard is straight in front of the door, a road away
            Assert.That(Vector2.Distance(flats[flats.Length - 2], flats[flats.Length - 1]), Is.LessThan(road.Width));
            Assert.That(Vector2.Distance(tavern[0], tavern[1]), Is.LessThan(road.Width));
        }

        /// <summary>The bar head is the flats lane's node and stands on the road: the creek visitors and the quad cross
        /// from it, so their way never walks down to Junior's digging and back (the full check caught the pair missing
        /// their boat when the node moved with him, 2026-12-15). His spot and the lookout are the only stations that
        /// step off it, each a short walk; the bar crossing starts where the bar head stands.</summary>
        [Test]
        public void TheBarHead_IsTheFlatsNodeOnTheRoad_AndOnlyTheDigAndTheLookoutStepOffIt()
        {
            PathDef road = StPetersRoutines.LoadBarHeadRoad();
            Vector2[] centre = StPetersRoutines.BarHeadRoadCentre(road);
            StPetersRoutines.LaneTable t = StPetersRoutines.BuildLaneTable();
            Vector2 node = t.Positions[t.IndexOf(StPetersRoutines.LaneFlatsHead)];
            Assert.That(Vector2.Distance(node, StPetersRoutines.BarHead), Is.LessThan(1e-3f), "the flats node is the bar head");
            Assert.That(LineDistance(node, centre), Is.LessThanOrEqualTo(road.Width * 0.5f + 1e-3f), "the bar head is on the road");
            float dig = Vector2.Distance(node, StPetersRoutines.JuniorSpot), look = Vector2.Distance(node, StPetersRoutines.FlatsLookout);
            TestContext.Out.WriteLine($"bar head {node}; Junior's spot {dig:0.00} m off it, the lookout {look:0.00} m");
            Assert.That(dig, Is.LessThan(StPetersRoutines.BesideStationMetres + StPetersRoutines.BarHeadShortOfDigMetres),
                        "Junior's last walk down to the sand is a few strides");
            Assert.That(look, Is.LessThan(StPetersRoutines.BesideStationMetres + StPetersRoutines.BarHeadShortOfDigMetres));

            var bar = AssetDatabase.LoadAssetAtPath<RegionCrossingDef>(BarCrossing);
            Assert.That(bar, Is.Not.Null, BarCrossing);
            Assert.That(bar.FromStationId, Is.EqualTo(StPetersRoutines.StationFlatsHead));
            Assert.That(Vector2.Distance(bar.FromPath[0], node), Is.LessThan(1e-3f), "the bar crossing starts at the bar head");
        }

        const string BarCrossing = "Assets/_Project/Data/Regions/Crossings/StPetersNineMileCreekBar.asset";

        // ---- clear of the pieces -----------------------------------------------------------------------------------

        static Dictionary<string, Vector2> DecorFootprints()
        {
            string root = Directory.GetParent(Application.dataPath).FullName;
            var o = new Dictionary<string, Vector2>(StringComparer.Ordinal);
            string decor = File.ReadAllText(Path.Combine(root, WharfDecorCatalogue));
            foreach (Match m in Regex.Matches(decor, "\"key\":\\s*\"(\\w+)\"[^{}]*?\"footprint_m\":\\s*\\[\\s*([0-9.]+),\\s*([0-9.]+)"))
                o[m.Groups[1].Value] = new Vector2(float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture),
                                                   float.Parse(m.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture));
            string yard = File.ReadAllText(Path.Combine(root, YardIsoGeometry));
            foreach (Match m in Regex.Matches(yard, "\\n  \"(\\w+)\": \\{[\\s\\S]*?\"size\":\\s*\\[\\s*\\{[^}]*?\"w\":\\s*([0-9.]+),\\s*\"d\":\\s*([0-9.]+)"))
                if (!o.ContainsKey(m.Groups[1].Value))
                    o[m.Groups[1].Value] = new Vector2(float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture),
                                                       float.Parse(m.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture));
            return o;
        }

        static float GapToBox(Vector2 p, Vector2 centre, Vector2 size)
        {
            Vector2 d = new Vector2(Mathf.Max(Mathf.Abs(p.x - centre.x) - size.x * 0.5f, 0f), Mathf.Max(Mathf.Abs(p.y - centre.y) - size.y * 0.5f, 0f));
            return d.magnitude;
        }

        [Test]
        public void EveryRoadsidePieceAndEveryPieceInFrontOfTheTavern_StandsClearOfTheWalkedLine()
        {
            StPetersRoutines.LaneTable t = StPetersRoutines.BuildLaneTable();
            var lines = new[] { Edge(t, StPetersRoutines.LaneFlatsHead), Edge(t, StPetersRoutines.LaneTavern) };
            var samples = lines.SelectMany(l => Samples(l, 0, l.Length - 1)).ToArray();

            var plan = AssetDatabase.LoadAssetAtPath<VillagePlanDef>(VillagePlan);
            Assert.That(plan, Is.Not.Null);
            Dictionary<string, Vector2> foot = DecorFootprints();
            var checks = new List<(string what, Func<Vector2, float> gap)>();
            int roadside = 0;
            foreach (VillagePlacement r in plan.Roadside)
            {
                if (r.Road != RoadName) continue;
                roadside++;
                Assert.That(foot.TryGetValue(r.Kind, out Vector2 size), Is.True, $"no catalogue footprint for '{r.Kind}'");
                float reach = size.magnitude * 0.5f;      // any facing: the footprint's half diagonal
                Vector2 at = r.Position;
                checks.Add(($"{r.PieceId} ({r.Kind})", p => Vector2.Distance(p, at) - reach));
            }
            Assert.That(roadside, Is.GreaterThanOrEqualTo(6), "the bar-head road's roadside pieces");
            Assert.That(checks.Any(c => c.what.StartsWith("prop.stp_vl_road_chalk_sign_01")), Is.True, "the notice board is checked");

            Vector2 site = StPetersTavern.Site;
            void Box(string what, Vector2 offset, Vector2 size) => checks.Add((what, p => GapToBox(p, site + offset, size)));
            Box("keg by the delivery door", StPetersTavern.YardKegOffset, new Vector2(StPetersTavern.Keg.FootW, StPetersTavern.Keg.FootD));
            Box("second keg by the delivery door", StPetersTavern.YardKeg2Offset, new Vector2(StPetersTavern.Keg.FootW, StPetersTavern.Keg.FootD));
            Box("crate by the delivery door", StPetersTavern.YardCrateOffset, new Vector2(StPetersTavern.Crate.FootW, StPetersTavern.Crate.FootD));
            // the bench: its sprite cell's width (60 px at the tavern's 32 a metre) by a seat's depth
            Box("front bench", StPetersTavern.BenchOffset, new Vector2(60f / StPetersTavern.PixelsPerUnit, 0.5f));
            Vector2 lantern = site + StPetersTavern.PostLanternOffset, barrel = site + StPetersTavern.RainBarrelOffset;
            checks.Add(("post lantern by the step", p => Vector2.Distance(p, lantern) - StPetersTavern.PostLanternFootRadiusMetres));
            checks.Add(("rain barrel at the east corner", p => Vector2.Distance(p, barrel) - StPetersTavern.RainBarrelFootRadiusMetres));

            foreach (var (what, gap) in checks)
            {
                float nearest = samples.Min(gap);
                TestContext.Out.WriteLine($"{what}: {nearest:0.00} m clear of the walked line");
                Assert.That(nearest, Is.GreaterThanOrEqualTo(Clear - 1e-3f),
                            $"the walked line comes {nearest:0.00} m from {what}; a walker's foot and skin need {Clear:0.00}");
            }
        }

        // ---- dry at spring high water ----------------------------------------------------------------------------

        [Test]
        public void EveryLane_IsDryAtSpringHighWater_OrOnTheWharfDeck()
        {
            var go = new GameObject("TidalTerrain_LaneDryTest");
            try
            {
                var terrain = go.AddComponent<TidalTerrain>();
                StPetersBuilder.ConfigureTidalTerrain(terrain);
                float springHigh = StPetersBuilder.TideMean + StPetersBuilder.TideAmplitude;
                Rect deck = StPetersWharf.DeckFootprint();
                StPetersRoutines.LaneTable t = StPetersRoutines.BuildLaneTable();
                var wet = new List<string>();
                float lowestFlats = float.MaxValue;
                for (int i = 0; i < t.Count; i++)
                {
                    if (t.Parents[i] == RoutineLaneTree.NoParent) continue;
                    Vector2[] line = Edge(t, t.Names[i]);
                    foreach (Vector2 p in Samples(line, 0, line.Length - 1))
                    {
                        if (deck.Contains(p)) continue;
                        float ground = terrain.ElevationAt(p);
                        if (t.Names[i] == StPetersRoutines.LaneFlatsHead) lowestFlats = Mathf.Min(lowestFlats, ground);
                        if (ground <= springHigh) wet.Add($"{t.Names[i]} at {p}: {ground:0.00} m");
                    }
                }
                TestContext.Out.WriteLine($"lowest ground on the flats edge {lowestFlats:0.00} m; spring high {springHigh:0.00} m");
                Assert.That(wet, Is.Empty, "lanes at or below spring high water:\n" + string.Join("\n", wet.Take(20)));
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}

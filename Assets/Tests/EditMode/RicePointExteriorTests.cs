using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class RicePointExteriorTests
    {
        // The harbour opened here stays open for every class after this one otherwise, its sea with it.
        [OneTimeTearDown]
        public void CloseTheHarbour() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        [Test]
        public void RunsAreWholeAndOnlyOpenBuildingsHaveNightGlass()
        {
            var scene = EditorSceneManager.OpenScene(RicePointBuilder.LoadPlan().ScenePath);
            var layer = scene.GetRootGameObjects().Single(g => g.name == "LandRegion").transform.Find(RicePointLayer.Root);
            var wharf = layer.Find("keyscene.rpt_wharf");
            var dock = layer.Find("keyscene.rpt_fish_landing/structure.rpt_truck_dock");
            Assert.That(dock.GetComponent<SpriteShadow>(), Is.Null, "The loading platform is excluded truck art.");
            Assert.That(wharf.Find("structure.rpt_ice_house").GetComponent<SpriteShadow>(), Is.Not.Null);
            var posts = wharf.Cast<Transform>().Where(t => t.name.StartsWith("prop.rpt_wharf_lamp_")).ToArray();
            Assert.That(posts.Length, Is.EqualTo(5));
            foreach (var post in posts)
            {
                float reach = post.GetComponent<PreconfiguredLight>().ReachOverrideMetres;
                Assert.That(reach, Is.Positive);
                foreach (var other in posts.Where(t => t != post))
                    Assert.That(Vector2.Distance(post.position, other.position), Is.GreaterThan(reach), post.name);
            }
            Assert.That(layer.GetComponentsInChildren<NightGlass>(true).Length, Is.EqualTo(11));
            var shore = layer.Find("keyscene.rpt_beached_trawler");
            foreach (string part in new[] { "ladder", "mast", "plates" })
            {
                var debris = shore.Find("prop.rpt_wreck_" + part + "_1");
                var cut = debris.GetComponent<TidalFaceWaterline>();
                Assert.That(cut && cut.IsConfigured, Is.True, part);
                Assert.That(cut.LipWorldY, Is.EqualTo(debris.position.y).Within(.001f), part);
            }
            var boarded = layer.Find("keyscene.rpt_road_in/structure.rpt_wharf_house");
            Assert.That(boarded.GetComponentInChildren<NightGlass>(true), Is.Null);
            Assert.That(boarded.GetComponent<SpriteRenderer>().sprite.texture.name, Is.EqualTo("RptRoad_wharfHouse"));
            foreach (var (id, count) in new[] { ("crib.rpt_face", 17), ("crib.rpt_end", 5),
                         ("crib.rpt_approach_side", 17), ("fender.rpt_face", 8), ("fender.rpt_end", 2) })
            {
                var run = wharf.Find(id);
                Assert.That(run.childCount, Is.EqualTo(count), id);
                Assert.That(run.GetComponentsInChildren<TidalFaceWaterline>().Count(t => t.IsConfigured), Is.EqualTo(count), id);
            }
            foreach (string side in new[] { "face", "end" })
            {
                var wall = wharf.Find("crib.rpt_" + side);
                Vector2 start = wall.GetChild(0).position, end = wall.GetChild(wall.childCount - 1).position;
                foreach (Transform hanger in wharf.Find("fender.rpt_" + side))
                {
                    Vector2 at = hanger.position;
                    float t = Vector2.Dot(at - start, end - start) / (end - start).sqrMagnitude;
                    Assert.That(Vector2.Distance(at, Vector2.Lerp(start, end, t)), Is.LessThan(.01f), hanger.name);
                    Assert.That(hanger.GetComponent<TidalFaceWaterline>().HangsFromItsLip, Is.True, hanger.name);
                    Assert.That(hanger.GetComponent<Collider2D>(), Is.Null, hanger.name);
                }
            }
        }

        [Test]
        public void TheRoadsAreMarkedByAMooringBuoyBesideTheHullLyingThere()
        {
            var plan = RicePointBuilder.LoadPlan();
            var scene = EditorSceneManager.OpenScene(plan.ScenePath);
            var land = scene.GetRootGameObjects().Single(g => g.name == "LandRegion").transform;
            var berth = AssetDatabase.LoadAssetAtPath<PlayerBerth>("Assets/_Project/Data/Resources/PlayerBerths/RicePointEnd.asset");
            var buoy = land.Find(RicePointLayer.RoadsRoot).GetComponentsInChildren<NavBuoyVisual>().Single();
            Vector2 at = buoy.transform.position;
            Assert.That(Vector2.Distance(at, RicePointLayer.RoadsMarkAt(berth)), Is.LessThan(.01f));
            Assert.That(plan.Region.TideMeanLevel - plan.Region.TideAmplitude - plan.Ground.Field.ElevationAt(at), Is.GreaterThan(2f), "afloat");
            foreach (string id in AssetDatabase.FindAssets("t:BoatHullDef", new[] { "Assets/_Project/Data/Boats" }))
            {
                var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>(AssetDatabase.GUIDToAssetPath(id));
                if (berth.Fits(hull) || hull.LengthMeters > 45f) continue;
                var her = HullFootprint.FromHeading(berth.Roads, berth.Heading, hull.LengthMeters, HullPresence.HalfBeamOf(hull));
                Assert.That(her.SignedGapTo(HullFootprint.FromHeading(at, 0f, 2f, 1f)), Is.GreaterThan(1f), hull.Id);
            }
        }

        // Separating axes, including both sets of edge normals. A vertex-only check
        // misses a narrow lane crossing right through the middle of a building.
        static bool Separated(Vector2[] a, Vector2[] b, float gap = 0)
        {
            foreach (var poly in new[] { a, b })
                for (int i = 0; i < poly.Length; i++)
                {
                    Vector2 n = Vector2.Perpendicular(poly[(i + 1) % poly.Length] - poly[i]).normalized;
                    if (n == Vector2.zero) continue;
                    float Project(Vector2 v) => Vector2.Dot(n, v);
                    if (a.Max(Project) + gap <= b.Min(Project) || b.Max(Project) + gap <= a.Min(Project))
                        return true;
                }
            return false;
        }

        static Vector2[] Box(Vector2 p, Vector2 size)
        {
            var a = p - size / 2;
            var b = p + size / 2;
            return new[] { a, new Vector2(a.x, b.y), b, new Vector2(b.x, a.y) };
        }

        static Vector2[] Strip(Vector2 a, Vector2 b, float width)
        {
            Vector2 across = Vector2.Perpendicular((b - a).normalized) * (width / 2);
            return new[] { a - across, a + across, b + across, b - across };
        }

        [Test]
        public void ExteriorsLeaveBerthsDoorsCrossingAndWorkLanesClear()
        {
            var plan = RicePointBuilder.LoadPlan();
            var scene = EditorSceneManager.OpenScene(plan.ScenePath);
            var land = scene.GetRootGameObjects().Single(g => g.name == "LandRegion");
            var layer = land.transform.Find(RicePointLayer.Root);
            Assert.That(layer, Is.Not.Null);
            var reserved = new List<(string id, Vector2[] area)>();
            foreach (var door in plan.Doors)
            {
                reserved.Add((door.Id, Box(door.Centre, door.Size)));
                reserved.Add((door.Id, Strip(door.Arrival, door.Centre, Mathf.Min(door.Size.x, door.Size.y))));
                reserved.Add((door.Id, Box(door.Disembark, Vector2.one)));
            }
            foreach (string site in new[] { "Face", "Outside" })
            {
                var b = AssetDatabase.LoadAssetAtPath<BerthDef>("Assets/_Project/Data/Berths/RicePointTrawler" + site + ".asset");
                reserved.Add((b.Id, Strip(b.Stern, b.Bow, b.BeamMeters)));
                for (int i = 1; i < b.Approach.Length; i++)
                    reserved.Add((b.Id, Strip(b.Approach[i - 1], b.Approach[i], b.ApproachHalfWidthMeters * 2)));
            }

            // Independent bounds from docs/design/rpt-key-scenes/clear.cjs and the landing plan.
            Vector2 Wharf(float u, float v) => new(-80.5f + .8838f * u + .4679f * v, -87.5f - .4679f * u + .8838f * v);
            reserved.Add(("approach forklift", Strip(Wharf(-18, 0), Wharf(29, 0), 2.7f)));
            reserved.Add(("head forklift", Strip(Wharf(30.1f, -13), Wharf(30.1f, 3), 2.3f)));
            reserved.Add(("landing forklift", Strip(new(-97, -76), new(-110, -79.5f), 3)));
            reserved.Add(("truck reversing", Strip(new(-118.251f, -68), new(-118.251f, -78.4f), 2.2f)));
            var ladders = layer.GetComponentsInChildren<WharfLadder>();
            Assert.That(ladders.Length, Is.EqualTo(5));
            foreach (var ladder in ladders) reserved.Add((ladder.Id, Box(ladder.WorldPosition, Vector2.one * 1.6f)));

            Vector2[] Path(PolygonCollider2D shape, int i) =>
                shape.GetPath(i).Select(v => (Vector2)shape.transform.TransformPoint(v + shape.offset)).ToArray();
            var wreck = land.GetComponentInChildren<BeachedWreck>().GetComponent<PolygonCollider2D>();
            var outline = Path(wreck, 0);
            var solids = layer.GetComponentsInChildren<Collider2D>();
            Assert.That(solids.Length, Is.GreaterThan(40));
            foreach (var wall in solids.Append(wreck))
            {
                Assert.That(wall, Is.TypeOf<PolygonCollider2D>());
                var polygon = (PolygonCollider2D)wall;
                for (int i = 0; i < polygon.pathCount; i++)
                {
                    var foot = Path(polygon, i);
                    foreach (var (id, area) in reserved)
                        Assert.That(Separated(foot, area), Is.True, wall.name + " cuts " + id);
                    if (wall != wreck)
                        Assert.That(Separated(outline, foot, 1.4f), Is.True, wall.name + " blocks the walk around the wreck");
                }
            }
            var decks = layer.GetComponentsInChildren<NmcWharfWalkSurface>();
            Assert.That(decks.Length, Is.EqualTo(2));
            foreach (var deck in decks)
            {
                Assert.That(deck.transform.childCount, Is.EqualTo(17));
                Assert.That(deck.TryGetDeckElevation(deck.transform.position, out var z) && z > plan.Region.TideAmplitude);
            }
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.Tests.EditMode
{
    public class LandAnimalContentTests
    {
        static LandAnimalLibrary Library => Resources.Load<LandAnimalLibrary>("LandAnimals");

        [Test]
        public void LibraryReservesTwoSlotsPerHomeAndNamesEachAssetOnce()
        {
            var lib = Library;
            CollectionAssert.AreEqual(new[] { "den.stp_barren_fox", "den.stp_north_wood_hare",
                "den.stp_east_wood_hare", "den.stp_south_wood_hare" }, lib.Places.Select(p => p.Id));
            CollectionAssert.AreEqual(new[] { "wildlife.red_fox", "wildlife.snowshoe_hare" },
                lib.Places.Select(p => p.Species).Distinct().Select(s => s.Id));
            Assert.AreEqual(4, AssetDatabase.FindAssets("t:LandDenDef").Length);
            Assert.AreEqual(2, AssetDatabase.FindAssets("t:LandSpeciesDef").Length);
            foreach (var p in lib.Places)
            {
                Assert.AreEqual("region.st_peters", p.RegionId);
                CollectionAssert.AreEqual(new[] { "a", "b" }, p.Range.slots);
                Assert.AreEqual(p.Range.nodes.Length, p.Range.nodes.Select(n => n.key).Distinct().Count());
                var routes = new LandRoutes(p.Range);
                foreach (string key in p.Range.cover) routes.Route(p.Range.den, key);
                Assert.AreEqual(p.Species.Habits.winterCoat ? 0 : 2, p.Mouths.Length);
            }
        }

        static Vector2 Point(LandPoint p) => new((float)p.x, (float)p.y);

        [Test]
        public void IslandWaysClearThePondWallsDoorsAndClamsAndEndAtRealCover()
        {
            var map = AssetDatabase.LoadAssetAtPath<PaintedHeightMap>(StPetersTerrainPlan.SeabedPath);
            var region = AssetDatabase.LoadAssetAtPath<RegionDef>("Assets/_Project/Data/Regions/StPeters.asset");
            var bounds = new Rect(region.WorldCenter - region.WorldSizeMeters / 2, region.WorldSizeMeters);
            Assert.IsTrue(map.StillWater.IsBound);
            string path = "Assets/_Project/Scenes/" + Library.SceneName + ".unity";
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                Physics2D.SyncTransforms();
                var roots = scene.GetRootGameObjects();
                var doors = roots.SelectMany(r => r.GetComponentsInChildren<IRoomDoorway>(true)).ToArray();
                var clams = roots.SelectMany(r => r.GetComponentsInChildren<ClamSpot>(true)).ToArray();
                var props = roots.SelectMany(r => r.GetComponentsInChildren<Transform>()).ToArray();
                Assert.IsNotEmpty(doors);
                Assert.IsNotEmpty(clams);
                var cover = new Dictionary<string, string>
                {
                    ["rock"] = "FieldRock_bm", ["birch"] = "WhiteBirch_0", ["shed"] = "woodshed",
                    ["pine"] = "WhitePine_2", ["spruce"] = "RedSpruce_0",
                    ["bush"] = "RedOak_2", ["bush2"] = "RedMaple_1"
                };
                var faults = new HashSet<string>();
                void Check(bool good, string label) { if (!good) faults.Add(label); }
                foreach (var place in Library.Places)
                {
                    var p = place.Range;
                    if (place.Id == "den.stp_east_wood_hare")
                    {
                        cover["bush"] = "BlackSpruce_0";
                        cover["bush2"] = "FieldRock_bs";
                    }
                    if (place.Id == "den.stp_south_wood_hare")
                    {
                        cover["bush"] = "RedOak_3";
                        cover["bush2"] = "BeakedHazelnut_1";
                    }
                    foreach (var node in p.nodes)
                    {
                        var at = Point(node);
                        string label = place.Id + " " + node.key;
                        Check(bounds.Contains(at), label);
                        float h = map.Field.ElevationAt(at);
                        Check(h > region.TideMeanLevel + region.TideAmplitude, label + " tide");
                        Check(!(map.StillWater.StillLevelAt(at) > h), label + " pond");
                        Check(clams.Min(c => Vector2.Distance(c.Position, at)) >= 20, label + " clams");
                        if (!p.cover.Contains(node.key))
                        {
                            Check(doors.Min(d => Vector2.Distance(d.DoorWorld, at)) >= 12, label + " door");
                            continue;
                        }

                        if (node.key == "form") continue; // the hare's own unmarked hollow
                        if (node.key == "den" || node.key == "hole")
                            Check(place.Mouths.Any(m => Vector2.Distance(m, at) <= .51f), label);
                        else
                            Check(props.Any(t => t.name == cover[node.key] &&
                                Vector2.Distance(t.position, at) <= (node.key == "shed" ? 4 : 2)), label);
                    }
                    foreach (var leg in p.legs)
                    {
                        var a = Point(p.nodes[p.Index(leg.a)]);
                        var b = Point(p.nodes[p.Index(leg.b)]);
                        string label = place.Id + " " + leg.a + "-" + leg.b;
                        foreach (var hit in Physics2D.LinecastAll(a, b, Physics2D.AllLayers))
                            if (hit.collider.gameObject.scene == scene && !hit.collider.isTrigger)
                                Check(false, label + " hits " + hit.collider.name);
                        int steps = Mathf.CeilToInt(Vector2.Distance(a, b) / .05f);
                        for (int i = 0; i <= steps; i++)
                        {
                            var at = Vector2.Lerp(a, b, (float)i / steps);
                            float h = map.Field.ElevationAt(at);
                            Check(h > region.TideMeanLevel + region.TideAmplitude, label + " tide");
                            Check(!(map.StillWater.StillLevelAt(at) > h + .2f), label + " pond");
                        }
                    }
                }
                Assert.IsEmpty(faults, string.Join("\n", faults));
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}

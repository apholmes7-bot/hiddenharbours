using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using W = HiddenHarbours.App.Editor.NineMileCreekWharfLandSide;
using Trips = HiddenHarbours.App.Editor.NineMileCreekTrips;
using HiddenHarbours.App.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class NmcOutskirtsTests
    {
        [Test]
        public void AppliedPlanIsStableAndNewWallsLeaveTheWorkingLanesOpen()
        {
            string text = File.ReadAllText(NineMileCreekLayerRefresh.ScenePath);
            var scene = SceneYaml.Parse(text);
            var lot = NineMileCreekRoadNetwork.Load().Forecourt;
            var routes = new List<(string name, Vector2[] line, float width)>();
            void Lane(string name, Vector2[] path, float width) => routes.Add((name, path, width));
            Lane("buyer", Trips.OutboundRoute(), 2.2f);
            Lane("buyer home", Trips.ReturnRoute(), 2.2f);
            Lane("chandler", Trips.ToTheForecourt(Trips.ThroughRoad, Trips.ChandleryPost()), 2.2f);
            Lane("chandler home", Trips.FromTheForecourt(Trips.ThroughRoad, Trips.ChandleryPost()), 2.2f);
            Lane("outboard", Trips.ToTheForecourt(Trips.WharfRoad, Trips.DoryYardPost()), 2.2f);
            Lane("outboard home", Trips.FromTheForecourt(Trips.WharfRoad, Trips.DoryYardPost()), 2.2f);
            foreach (var a in lot.Arrows.Where(a => a.Dir == Vector2.up))
                Lane(a.Id, new[] { new Vector2(a.At.x, 95), new Vector2(a.At.x, 121.3f) }, 3.2f);
            Lane("fuel aisle", new[] { new Vector2(-167,121.3f), new Vector2(-127,121.3f) }, 3.2f);
            Lane("semi exit", new[] { new Vector2(-127,121.3f), new Vector2(-126,129),
                new Vector2(-123,133.5f), new Vector2(-119,135.5f), new Vector2(-117,136.2f) }, 3.2f);
            Lane("store walk", new[] { new Vector2(-166.8f,132.15f), new Vector2(-143.6f,132.15f) }, 2.1f);
            Lane("Water Street walk", new[] { new Vector2(-155,231.9f), new Vector2(-139,230.5f) }, 1.6f);
            Lane("dock approach", new[] { new Vector2(-241,-40), new Vector2(-215,-40) }, 4);
            Lane("forklift", new[] { new Vector2(-258,-53.2f), new Vector2(-245,-53.2f),
                new Vector2(-230,-53.2f), new Vector2(-230,-40) }, 2.2f);
            Lane("pool entrance", new[] { new Vector2(-27.3f,-79.25f), new Vector2(-23.52f,-79.25f) }, 1.4f);
            foreach (var s in new[] { NmcBuildingShells.FishPlant, NmcBuildingShells.CommunityHall,
                         NmcBuildingShells.BoatGearWholesaler, NmcBuildingShells.FishingGearWholesaler })
            {
                var door = NmcBuildingShells.DoorWorld(s);
                Lane(s.Name, new[] { door, door + (s == NmcBuildingShells.CommunityHall ?
                    Vector2.left * 10 : Vector2.down * 3) }, 1.2f);
            }
            foreach (float x in new[] { -284f, -274f })
                Lane("plant service and staff", new[] { new Vector2(x,-49), new Vector2(x,-53) }, 1.2f);
            Vector2 store = W.FuelStopRowAnchor("station.nmc_store", "door");
            Lane("store", new[] { store, store + Vector2.down * 3 }, 1.2f);
            var stands = W.FuelPumps.Select(p => (Vector2)W.FuelStopRowAnchor(p.Row, p.Anchor + ".stand")).ToArray();
            var all = scene.Docs.Where(d => d.ClassId == 1 && !d.Stripped).ToDictionary(d => d.FileId);
            var pieces = all.Values.Select(d => d.Field("m_Name")).Where(n =>
                n.StartsWith("GroundPatch.") || n.StartsWith("Group.") || n.StartsWith("Heap.") ||
                n == "NmcTownFurniture" || n == "NmcOutskirts").ToArray();
            CollectionAssert.AllItemsAreUnique(pieces);
            foreach (var ridge in all.Values.Where(d => d.Field("m_Name").StartsWith("GroundPatch.station.snowEdgeW.")))
            {
                float y = ParseVec3(scene.TransformOf(ridge).Field("m_LocalPosition")).y;
                Assert.GreaterOrEqual(Mathf.Abs(y - 121.3f), 2.25f + 1.6f, "Keep the fuel aisle clear of snow");
            }
            var walls = new List<(string name, Rect rect)>();
            foreach (var c in scene.Docs.Where(d => d.ClassId == 60 && !d.Stripped))
            {
                var go = all[c.FieldRef("m_GameObject")];
                string name = go.Field("m_Name");
                if (!name.StartsWith("Group.") && !name.StartsWith("Heap.") && !name.StartsWith("prop.nmc_outskirts_parade_")
                    && !new[] { "ice", "propane", "air", "firewood", "bench", "bin", "vacuum", "picnic", "light_w", "light_mid" }
                        .Any(id => name == "station.nmc_" + id)) continue;
                Vector2 at = ParseVec3(scene.TransformOf(go).Field("m_LocalPosition"));
                float Read(Group g) => float.Parse(g.Value, CultureInfo.InvariantCulture);
                var points = Regex.Matches(c.Text.Split(new[] { "m_Paths:" }, System.StringSplitOptions.None)[1], @"\{x: ([-.\d]+), y: ([-.\d]+)\}")
                    .Cast<Match>().Select(m => at + new Vector2(Read(m.Groups[1]),Read(m.Groups[2]))).ToArray();
                var rect = Rect.MinMaxRect(points.Min(p => p.x), points.Min(p => p.y), points.Max(p => p.x), points.Max(p => p.y));
                walls.Add((name, rect));
            }
            Assert.GreaterOrEqual(walls.Count, 50);
            var errors = new List<string>();
            foreach (var (name, rect) in walls)
            {
                foreach (var bay in lot.Bays)
                    for (int i = 0; i < bay.Count; i++)
                        if (rect.Overlaps(bay.Bay(i))) errors.Add(name + " overlaps " + bay.Id);
                foreach (var stand in stands)
                    if (rect.Contains(stand)) errors.Add(name + " covers " + stand);
                foreach (var route in routes)
                {
                    var box = new Bounds(rect.center, new Vector3(rect.width + route.width, rect.height + route.width, 1));
                    for (int i = 1; i < route.line.Length; i++)
                    {
                        var delta = route.line[i] - route.line[i-1];
                        if (box.IntersectRay(new Ray(route.line[i-1], delta), out float distance) && distance <= delta.magnitude)
                            errors.Add(name + " cuts " + route.name);
                    }
                }
            }
            Assert.IsEmpty(errors, string.Join("\n", errors));
            Assert.IsTrue(text == NmcOutskirtsLayer.Build(text), "Reapply the named outskirts step.");
        }

        [Test]
        public void EachCutRetainsItsOwnPivotEvenOutsideTheInk()
        {
            var pictures = NmcOutskirtsLayer.Pictures().ToArray();
            Assert.AreEqual(175, pictures.Select(p => p.name).Distinct().Count());
            foreach (var (name, size, pivot) in pictures)
            {
                var s = NmcOutskirtsLayer.Load(name);
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(s));
                Assert.AreEqual(FilterMode.Point, importer.filterMode, name);
                Assert.IsFalse(importer.mipmapEnabled, name);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, name);
                Assert.AreEqual(32, s.pixelsPerUnit, name);
                Assert.AreEqual(size, s.rect.size, name);
                Assert.Less(Vector2.Distance(s.pivot, pivot), .01f, name);
            }
        }

        [Test]
        public void FeetRunNorthFromTheFrontEdge()
        {
            var feet = NmcOutskirtsLayer.Feet().ToArray();
            Assert.AreEqual(31, feet.Length);
            foreach (var (name, foot) in feet)
            {
                Assert.AreEqual(0, foot.yMin, name);
                Assert.Greater(foot.width, 0, name);
                Assert.Greater(foot.height, 0, name);
            }
            var buildings = NmcOutskirtsLayer.Buildings().ToArray();
            Assert.AreEqual(12, buildings.Length);
            foreach (var (name, front, day) in buildings)
                Assert.That(front, Is.InRange(0f, (day.pivot.y + 1f) / 32), name);
        }

        [Test]
        public void FittingOffsetsLandOnTheDrawnLenses()
        {
            var lamps = NmcOutskirtsLayer.Lamps().ToArray();
            Assert.AreEqual(13, lamps.Select(l => l.id).Distinct().Count());
            foreach (var (id, drawn, offset, height) in lamps)
            {
                Assert.Less(Vector2.Distance(drawn, offset), .001f, id);
                Assert.Greater(height, 0, id);
            }
        }
    }
}

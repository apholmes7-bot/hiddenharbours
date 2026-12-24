using System;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    public class StPetersPlantClearanceTests
    {
        [Test]
        public void EveryStandingBuildingHasAClearFloorInTheCommittedMask()
        {
            var d = StPetersGrassFieldTests.Definition();
            var mask = d.Clearance.Decode(d.Width * d.Height);
            var scene = StPetersLayerRefresh.SceneYaml.Parse(File.ReadAllText(StPetersLayerRefresh.ScenePath));
            var roots = StPetersLayerRefresh.CommittedPlantSites(scene);
            var rooms = StPetersBuildingClearance.ReadZones(scene);
            Assert.IsNotEmpty(rooms);
            foreach (var room in rooms)
            {
                Assert.IsFalse(roots.Any(p => room.DistanceTo(p) == 0), room.Path);
                foreach (var corner in room.Corners) AssertClear(corner, room.Path);
                AssertClear(room.Corners.Aggregate(Vector2.zero, (sum, p) => sum + p) / room.Corners.Length, room.Path);
            }

            var assets = new StPetersLayerRefresh.EditorKeySceneAssets();
            foreach (var ks in StPetersLayerRefresh.LoadStPetersKeyScenes())
            foreach (var piece in ks.Pieces.Where(p => p.Kind == KeySceneDef.KindBuilding && StPetersLayerRefresh.Places(ks, p)))
            {
                Assert.IsTrue(assets.TryBuilding(piece, out _, out var size), piece.Id);
                Assert.Zero(StPetersLayerRefresh.GrassInsideBuilding(roots, piece.At, size, piece.Dir), piece.Id);
                AssertClear(piece.At, piece.Id);
            }

            void AssertClear(Vector2 p, string name)
            {
                var cell = (p - d.Origin) / d.CellSize;
                int index = Mathf.FloorToInt(cell.y) * d.Width + Mathf.FloorToInt(cell.x);
                Assert.AreNotEqual(0, mask[index] & (byte)PlantZone.Clear, $"{name} floor at {p}");
            }
        }

        [Test]
        public void FieldProtectsEveryPathDoorAndRouteAcrossSeasons()
        {
            var d = StPetersGrassFieldTests.Definition();
            var mask = StPetersPlantClearancePatch.Build(d);
            // Closing the preview scene can unload the field. Check the persisted asset.
            d = StPetersGrassFieldTests.Definition();
            Assert.IsTrue(d != null);
            Assert.AreEqual(PlantClearance.Encode(mask), d.Clearance.Mask, "Refresh the St Peters plant clearance layer");
            Assert.GreaterOrEqual(d.Clearance.Verge,1);
            var host = new GameObject("Plant census");
            try
            {
                var ground = host.AddComponent<StPetersPlantGround>();
                ground.Data = AssetDatabase.LoadAssetAtPath<PlantFieldGroundData>(StPetersGrassFieldTests.GroundPath);
                var field = host.AddComponent<PlantField>();
                field.Definition = d;
                field.GroundSource = ground;
                field.Rebuild(false);
                var sites = field.Placements().ToArray();
                var plane = field.EncodeCurrentField();
                field.Rebuild(false);
                Assert.AreEqual(plane, field.EncodeCurrentField());
                Assert.IsTrue(sites.SequenceEqual(field.Placements()), "draw sites changed on rebuild");
                Assert.AreEqual(28, d.Groups.Length);
                var counts = sites.Where(s => s.group).GroupBy(s => s.group.Key).ToDictionary(g => g.Key,g => g.Count());
                TestContext.WriteLine(string.Join(", ",counts.Select(k => k.Key+"="+k.Value)));
                foreach (var group in d.Groups)
                {
                    Assert.That(group.WindScale, Is.GreaterThan(0f).And.LessThan(1f), group.Key);
                    Assert.AreEqual(16, group.Cells.Length,group.Key);
                    Assert.IsTrue(group.Cells.All(cell => cell.Stage == 0 && cell.Page < group.Pages.Length), group.Key);
                    if (group.Role != PlantRole.Patch) Assert.IsTrue(counts.ContainsKey(group.Key), group.Key);
                }
                foreach (int code in new[] { 51, 52, 53 })
                {
                    var plants = sites.Where(s => s.species.Code == code).ToArray();
                    Assert.IsNotEmpty(plants,"Missing new plant " + code);
                    TestContext.WriteLine("Code " + code + " sites " + plants.Length);
                    foreach (var plant in plants)
                    {
                        var root = (plant.root - d.Origin) / d.CellSize;
                        var zone = (PlantZone)mask[Mathf.FloorToInt(root.y)*d.Width+Mathf.FloorToInt(root.x)];
                        if (code == 52) Assert.IsTrue((zone & PlantZone.Wood) != 0);
                        if (code == 51) Assert.IsTrue((zone & (PlantZone.Wood | PlantZone.Edge)) != 0);
                        if (code == 53) Assert.AreEqual(TerrainPlanZones.IndexOf("sedge"), ground.Sample(plant.root.x,plant.root.y).Material);
                    }
                }
                foreach (var site in sites)
                {
                    var cells = site.group ? site.group.Cells : site.species.Cells;
                    var root = site.root - d.Origin;
                    foreach (var cell in cells)
                    {
                        if (cell.Stage != site.stage || cell.Variant != site.variant || cell.Dormant) continue;
                        var flags = PlantZone.Clear;
                        if (cell.HeightM > .5f) flags |= PlantZone.Verge;
                        if (site.group && site.group.Role != PlantRole.Patch)
                        {
                            flags |= PlantZone.Wood | PlantZone.Yard;
                            Assert.LessOrEqual(cell.HeightM,1f);
                        }
                        int left = Mathf.FloorToInt((root.x-cell.Pivot.x/32)/d.CellSize);
                        int right = Mathf.FloorToInt((root.x+(cell.Rect.width-cell.Pivot.x)/32)/d.CellSize);
                        int top = Mathf.FloorToInt((root.y+(cell.Rect.height-cell.Pivot.y)/32)/d.CellSize);
                        for (int y = Mathf.FloorToInt(root.y/d.CellSize); y <= top; y++)
                        for (int x = left; x <= right; x++)
                            if (x >= 0 && y >= 0 && x < d.Width && y < d.Height &&
                                ((PlantZone)mask[y*d.Width+x] & flags) != 0)
                                Assert.Fail($"{site.species.Id} at {site.root} overlaps protected ground {x},{y}");
                    }
                }
                Assert.IsEmpty(host.GetComponentsInChildren<Collider2D>());
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}

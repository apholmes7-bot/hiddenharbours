using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The tavern street, stage 1: the woodshed, privy and net loft west of the tavern, the white cedar at its west
    /// corner and the yard props. The scene step is settled on the committed scene and a second apply is
    /// byte-identical; the plant clearance is settled; every piece stands where its site says, sorts by its foot, casts
    /// the same shadow as its neighbours (none for a building or a prop, the tree's own for the cedar), and the sheds
    /// are solid with nothing to press. Nothing stands on a villager's lane, the painted road, a door, a station, the
    /// start, the mailbox, the strip kept north of the tavern or the ground kept for the later white gable house.
    /// </summary>
    public class StPetersTavernStreetTests
    {
        /// <summary>The strip north of the tavern kept empty for a later widening (owner 2026-12-14).</summary>
        static readonly Rect NorthStrip = Rect.MinMaxRect(-13.27f, 11.53f, -1.23f, 14.1f);

        /// <summary>The ground kept for the later white gable house: 6.84 x 5.44 m centred on (-24, 8.6).</summary>
        static readonly Rect HouseReserve = new Rect(-24f - 3.42f, 8.6f - 2.72f, 6.84f, 5.44f);

        /// <summary>The tavern's front door, at the middle of its south wall.</summary>
        static readonly Vector2 TavernDoor = new Vector2(-7.25f, 5.83f);

        /// <summary>A walker's half-width plus a step: how far a footprint keeps from a lane's centre line, m.</summary>
        const float LaneClearance = 0.75f;

        static List<StPetersTavernStreetClearance.Zone> Footprints() =>
            StPetersTavernStreetClearance.Zones().Select(z => new StPetersTavernStreetClearance.Zone
                { Name = z.Name, Corners = z.Corners, Margin = 0f }).ToList();

        static bool Overlaps(StPetersTavernStreetClearance.Zone z, Rect r)
        {
            if (z.Corners.Length == 1) return r.Contains(z.Corners[0]);
            float x0 = z.Corners.Min(c => c.x), x1 = z.Corners.Max(c => c.x), y0 = z.Corners.Min(c => c.y), y1 = z.Corners.Max(c => c.y);
            return x0 < r.xMax && x1 > r.xMin && y0 < r.yMax && y1 > r.yMin;
        }

        [Test]
        public void TheStep_IsSettledOnTheCommittedScene_AndASecondApplyIsByteIdentical()
        {
            string text = File.ReadAllText(StPetersLayerRefresh.ScenePath);
            var patch = StPetersLayerRefresh.PlanTavernStreet(text);
            Assert.IsTrue(patch.IsEmpty, "the scene is not what the tavern street step plans: apply it (Hidden Harbours > World > St Peters Layer Refresh)");
            Assert.AreEqual(text, patch.ApplyTo(text), "a second apply of the tavern street step changes the scene");
            StringAssert.Contains("  m_Name: " + StPetersLayerRefresh.TavernStreetRootName + "\n", text.Replace("\r\n", "\n"));
        }

        [Test]
        public void EverySiteIsAPiece_AtItsSpot_WithItsPrefab_AndAStableId()
        {
            List<IslandYardSiteDef> sites = StPetersLayerRefresh.PlacedTavernStreetSites();
            Assert.AreEqual(StPetersTavernStreetBuilder.Pieces.Length, sites.Count, "one site per piece");
            foreach (StPetersTavernStreetBuilder.Piece p in StPetersTavernStreetBuilder.Pieces)
            {
                IslandYardSiteDef site = sites.SingleOrDefault(s => s.Id == p.SiteId);
                Assert.IsNotNull(site, p.SiteId);
                Assert.AreEqual(p.Name, site.ObjectName, p.SiteId);
                Assert.AreEqual(p.At, site.Position, p.SiteId);
                Assert.AreEqual(p.PrefabPath, AssetDatabase.GetAssetPath(site.Prefab), p.SiteId);
                Assert.AreEqual(StPetersTavernStreetBuilder.RegionId, site.RegionId, p.SiteId);
                StringAssert.StartsWith("yardsite.st_peters_tavern_", site.Id);
            }
        }

        [Test]
        public void TheOutbuildingsAreSolid_SortByTheirFoot_AndOfferNothingToPress()
        {
            foreach (StPetersTavernStreetBuilder.Piece p in StPetersTavernStreetBuilder.Pieces.Where(x => x.Kind == StPetersTavernStreetBuilder.PieceKind.Outbuilding))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p.PrefabPath);
                var poly = prefab.GetComponent<PolygonCollider2D>();
                Assert.IsNotNull(poly, p.Name + " has no footprint collider");
                Assert.IsFalse(poly.isTrigger, p.Name + "'s footprint is a trigger: the player would walk through the walls");
                CollectionAssert.AreEqual(StPetersTavernStreetBuilder.FootprintScreen(p.Key, p.Cell), poly.GetPath(0), p.Name + "'s footprint");
                Assert.AreEqual(StPetersTavernStreetBuilder.VillageFacing(p.Key, p.Cell), prefab.GetComponent<SpriteRenderer>().sprite, p.Name);
                Assert.IsEmpty(prefab.GetComponentsInChildren<MonoBehaviour>(true).OfType<IInteractable>().ToArray(), p.Name + " offers a prompt but has no inside");
                Assert.IsNull(prefab.GetComponentInChildren<BuildingInterior>(true), p.Name + " claims an inside");
            }
        }

        [Test]
        public void ThePrivyIsTheWorkingOuthouse_ItsSeatAToilet()
        {
            StPetersTavernStreetBuilder.Piece p = StPetersTavernStreetBuilder.Find("privy");
            Assert.AreEqual(StPetersTavernStreetBuilder.OuthousePrefab, p.PrefabPath);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p.PrefabPath);
            var seat = prefab.GetComponentInChildren<SitPoint>(true);
            Assert.IsNotNull(seat, "the outhouse has no seat");
            Assert.AreEqual("washstation.toilet", seat.StationId);
            Assert.IsNotNull(prefab.GetComponent<Collider2D>(), "the outhouse is not solid");
        }

        [Test]
        public void EveryDrawnPieceSortsByItsFoot_AndCastsTheShadowItsNeighboursDo()
        {
            foreach (StPetersTavernStreetBuilder.Piece p in StPetersTavernStreetBuilder.Pieces)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p.PrefabPath);
                if (p.Kind == StPetersTavernStreetBuilder.PieceKind.Privy)
                    Assert.IsNotNull(prefab.GetComponent<OuthouseArt>(), "the outhouse's art orders itself by its seat's foot");
                else foreach (SpriteRenderer sr in prefab.GetComponentsInChildren<SpriteRenderer>(true))
                    Assert.IsNotNull(sr.GetComponentInParent<YSortSprite>(true), $"{p.Name}/{sr.name} does not sort by its foot");
                bool shadow = prefab.GetComponentInChildren<SpriteShadow>(true) != null;
                switch (p.Kind)
                {
                    case StPetersTavernStreetBuilder.PieceKind.Tree:
                        Assert.IsTrue(shadow, "the cedar casts no shadow; every St Peters tree does");
                        Assert.IsNotNull(prefab.GetComponent<TreeTrunkAnchor>(), "the cedar was not planted the trees' way");
                        break;
                    case StPetersTavernStreetBuilder.PieceKind.Privy:
                        break; // the washroom kit's own prefab, unchanged
                    default:
                        Assert.IsFalse(shadow, $"{p.Name} casts a shadow its neighbours (the tavern, the houses, the fuel shed, the roadside props) do not");
                        break;
                }
            }
        }

        [Test]
        public void ThePlantClearanceIsSettled_NothingGrowsThroughAFloor()
        {
            var definition = AssetDatabase.LoadAssetAtPath<PlantFieldDefinition>(StPetersBuildingClearance.DefinitionPath);
            var ground = AssetDatabase.LoadAssetAtPath<PlantFieldGroundData>(StPetersBuildingClearance.GroundPath);
            var plan = StPetersTavernStreetClearance.Work(definition, ground, StPetersTavernStreetClearance.Zones());
            Assert.AreEqual(0, plan.CellsToClose.Count, plan.Describe());
            Assert.AreEqual(0, plan.AuthoredToRemove.Count, plan.Describe());
            Assert.Greater(plan.CellsInZones, 0);
            byte[] map = ground.Decode();
            foreach (var z in Footprints())
                foreach (Vector2 c in z.Corners.Append(z.Corners.Aggregate(Vector2.zero, (a, b) => a + b) / z.Corners.Length))
                {
                    Vector2 inside = Vector2.Lerp(c, z.Corners.Aggregate(Vector2.zero, (a, b) => a + b) / z.Corners.Length, 0.1f);
                    int x = Mathf.FloorToInt((inside.x - ground.Origin.x) / ground.CellSize), y = Mathf.FloorToInt((inside.y - ground.Origin.y) / ground.CellSize);
                    Assert.AreEqual(255, map[y * ground.Width + x], $"{z.Name}: ground open under its floor at {inside}");
                }
        }

        [Test]
        public void NothingStandsOnALane_TheRoad_ADoor_AStation_TheStart_OrTheMailbox()
        {
            List<StPetersTavernStreetClearance.Zone> feet = Footprints();
            StPetersRoutines.LaneTable t = StPetersRoutines.BuildLaneTable();
            for (int i = 0; i < t.Count; i++)
            {
                if (t.Parents[i] < 0) continue;
                var line = new List<Vector2> { t.Positions[i] };
                for (int k = 0; k < t.ViaCount[i]; k++) line.Add(t.Via[t.ViaStart[i] + k]);
                line.Add(t.Positions[t.Parents[i]]);
                Vector2[] l = line.ToArray();
                foreach (var z in feet)
                    for (int s = 0; s + 1 < l.Length; s++)
                        for (float f = 0f; f <= 1f; f += 0.02f)
                        {
                            Vector2 p = Vector2.Lerp(l[s], l[s + 1], f);
                            Assert.Greater(z.Distance(p), LaneClearance, $"{z.Name} stands on the lane {t.Names[i]} at {p}");
                        }
            }

            PlantFieldGroundData grid = AssetDatabase.LoadAssetAtPath<PlantFieldGroundData>(StPetersBuildingClearance.GroundPath);
            var splat = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(splat.LoadImage(File.ReadAllBytes("Assets/_Project/Data/Terrain/StPetersSplatF.png")), "the path splat");
                foreach (var z in feet)
                {
                    float x0 = z.Corners.Min(c => c.x), x1 = z.Corners.Max(c => c.x), y0 = z.Corners.Min(c => c.y), y1 = z.Corners.Max(c => c.y);
                    for (float x = x0; x <= x1; x += grid.CellSize)
                    for (float y = y0; y <= y1; y += grid.CellSize)
                    {
                        var p = new Vector2(x, y);
                        if (z.Corners.Length > 1 && z.Distance(p) > 0f) continue;
                        int c = Mathf.FloorToInt((p.x - grid.Origin.x) / grid.CellSize), r = Mathf.FloorToInt((p.y - grid.Origin.y) / grid.CellSize);
                        Assert.IsFalse(splat.GetPixel(c, r).r > 0.5f, $"{z.Name} stands on the painted road at {p}");
                    }
                }
            }
            finally { Object.DestroyImmediate(splat); }

            var scene = StPetersLayerRefresh.SceneYaml.Parse(File.ReadAllText(StPetersLayerRefresh.ScenePath));
            var stations = new List<(string id, Vector2 at)>();
            foreach (var d in scene.Docs.Where(d => !d.Stripped && d.IsScript("HiddenHarbours.World.RoutineStations")))
            {
                // Outdoor stations only: one with an Interior stands inside a building's walls, which keep it apart.
                string id = null;
                Vector2 at = default;
                foreach (string line in d.Lines)
                {
                    if (line.StartsWith("  - Id: ")) id = line.Substring(8);
                    else if (line.StartsWith("    Position: ") && id != null)
                        at = StPetersLayerRefresh.ParseVec3(line.Substring(14).Replace("}", ", z: 0}"));
                    else if (line.StartsWith("    Interior: ") && id != null)
                    {
                        if (line.Contains("{fileID: 0}")) stations.Add((id, at));
                        id = null;
                    }
                }
            }
            Assert.Greater(stations.Count, 0, "no routine stations read");
            foreach (var z in feet)
            {
                foreach (var (id, at) in stations)
                    Assert.Greater(z.Distance(at), 1.5f, $"{z.Name} crowds the station {id}");
                Assert.Greater(z.Distance(StPetersBuilder.StartSpawnPos), 3f, $"{z.Name} crowds the start");
                Assert.Greater(z.Distance(StPetersBuilder.NedsLetterPos), 3f, $"{z.Name} crowds the mailbox");
                Assert.Greater(z.Distance(TavernDoor), 1.2f, $"{z.Name} crowds the tavern's door");
                Assert.IsFalse(Overlaps(z, NorthStrip), $"{z.Name} stands in the strip kept north of the tavern");
                Assert.IsFalse(Overlaps(z, HouseReserve), $"{z.Name} stands on the ground kept for the white gable house");
                foreach (var b in StPetersBuildingClearance.ReadZones(scene))
                {
                    var other = new StPetersTavernStreetClearance.Zone { Name = b.Path, Corners = b.Corners, Margin = 0f };
                    // A shed keeps a walkable metre from a building; the cedar's trunk half a metre; a prop may stand
                    // against a wall (the menu board and the planters on the tavern's front) but never inside it.
                    StPetersTavernStreetBuilder.Piece piece = StPetersTavernStreetBuilder.Find(z.Name);
                    float least = piece.IsBuilding ? 1f : piece.Kind == StPetersTavernStreetBuilder.PieceKind.Tree ? 0.5f : 0f;
                    foreach (Vector2 c in z.Corners)
                        Assert.Greater(other.Distance(c), least, $"{z.Name} crowds the building {b.Path}");
                }
            }
        }

        /// <summary>The loft's door is drawn shut and offers nothing, like the net shed's; nothing of the street
        /// stands on the ground before it, so the door can open on to it when the loft gets a way in.</summary>
        [Test]
        public void NothingStandsBeforeTheLoftsDoor()
        {
            StPetersTavernStreetBuilder.Piece loft = StPetersTavernStreetBuilder.Find("net_loft");
            Assert.AreEqual(4, loft.Cell, "the loft's door faces the road (facing 4)");
            Vector2[] foot = StPetersTavernStreetBuilder.FootprintScreen(loft.Key, loft.Cell);
            Vector2 door = loft.At + new Vector2(0f, foot.Min(c => c.y));
            var before = Rect.MinMaxRect(door.x - 1f, door.y - 2f, door.x + 1f, door.y);
            foreach (var z in Footprints().Where(z => z.Name != "net_loft"))
                Assert.IsFalse(Overlaps(z, before), $"{z.Name} stands before the loft's door");
        }

        /// <summary>The cedar stands in the gap between the woodshed and the tavern, its foot behind both front
        /// lines, so each wall draws over its own edge of the crown and the tree hides neither.</summary>
        [Test]
        public void TheCedarStandsInTheGap_BehindBothFronts()
        {
            Vector2 cedar = StPetersTavernStreetBuilder.Find("white_cedar").At;
            StPetersTavernStreetBuilder.Piece shed = StPetersTavernStreetBuilder.Find("woodshed");
            Vector2[] foot = StPetersTavernStreetBuilder.FootprintScreen(shed.Key, shed.Cell);
            Assert.Greater(cedar.x, shed.At.x + foot.Max(c => c.x), "the cedar is not east of the woodshed");
            Assert.Less(cedar.x, NorthStrip.xMin, "the cedar is not west of the tavern");
            Assert.Greater(cedar.y, shed.At.y, "the cedar's foot is in front of the woodshed's, so it draws over it");
            Assert.Greater(cedar.y, TavernDoor.y, "the cedar's foot is in front of the tavern's, so it draws over it");
        }

        [Test]
        public void TheOutbuildingsLeaveAGapBetweenThem_SoNoOneIsWalledIn()
        {
            var solid = Footprints().Where(z => StPetersTavernStreetBuilder.Find(z.Name).IsBuilding).ToList();
            Assert.AreEqual(3, solid.Count);
            for (int a = 0; a < solid.Count; a++)
            for (int b = a + 1; b < solid.Count; b++)
                foreach (Vector2 c in solid[a].Corners)
                    Assert.Greater(solid[b].Distance(c), 1f, $"{solid[a].Name} and {solid[b].Name} are under a metre apart");
        }
    }
}

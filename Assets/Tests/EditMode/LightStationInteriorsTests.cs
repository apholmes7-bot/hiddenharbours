using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The light station's interiors (the keepers' house and the tower's ground room): their rooms named as data,
    /// their sheets imported at the project's pixel settings, the prefabs built from them, and the light station
    /// step that stands them now that its Def is ticked, with the exterior's side door where the room's doorway is.
    /// </summary>
    public class LightStationInteriorsTests
    {
        static LightStationDef Def()
        {
            var def = AssetDatabase.LoadAssetAtPath<LightStationDef>(StPetersInteriors.LightStationDefPath);
            Assert.IsNotNull(def, StPetersInteriors.LightStationDefPath);
            return def;
        }

        static string[] RoomKeys(LightStationDef d) => new[] { d.ResidenceRoomKey, d.ResidenceUpperRoomKey, d.TowerRoomKey };

        [Test]
        public void TheRoomsAreNamedOnTheDef_AndEveryOneIsInTheCatalogue()
        {
            LightStationDef def = Def();
            Assert.AreEqual("keepersHouse", def.ResidenceRoomKey);
            Assert.AreEqual("keepersHouseUpper", def.ResidenceUpperRoomKey);
            Assert.AreEqual("lightTower", def.TowerRoomKey);
            foreach (string key in RoomKeys(def))
            {
                InteriorCatalog.Placement room = InteriorCatalog.FindRoom(key);
                Assert.IsTrue(room.IsValid, $"room '{key}' is not in the interior catalogue");
                Assert.AreEqual(SourcedInteriorRooms.RigName, room.Entry.rig, $"room '{key}' is not the light station's");
            }
            Assert.AreEqual(def.ResidenceUpperRoomKey, StPetersInteriors.LightKeepersUpperRoomKey(), "the plan's upstairs is the Def's");
        }

        [Test]
        public void TheKeepersDoorIsShut_AndTheRoomsStandInTheScene()
        {
            LightStationDef def = Def();
            Assert.IsTrue(def.ResidenceDoorShut, "the keepers' house is knocked at: its door stays shut until the relationship opens it");
            Assert.IsTrue(def.StandRoomsInScene, "the light station step stands the keepers' house and the tower as their rooms");
        }

        [Test]
        public void TheExteriorDrawsTheSideDoorWhereTheRoomsDoorwayIs_AndTheKnockIsAtIt()
        {
            // The rig draws the house's door on its east side wall (tools/rig-recipes/light-station.mjs,
            // dwellingDoorEast); the contract says where. It must be the doorway the walk-in room cuts.
            StPetersLayerRefresh.LightStationContract contract = StPetersLayerRefresh.LoadLightStationContract();
            StPetersLayerRefresh.LightStationContract.Part house = contract.parts.Single(p => p.name == LightStationInteriors.ResidencePartName);
            Assert.IsTrue(house.HasDoor, "the contract draws no door on the keepers' house");
            Assert.That(house.doorMetres.x, Is.EqualTo(house.footprints[0].halfMetres.x).Within(1e-3f), "the door is on the east side wall");

            GameObject prefab = Prefab(LightStationInteriors.PrefabPath);
            Vector2 roomDoor = prefab.GetComponent<BuildingInterior>().DoorWorld - (Vector2)prefab.transform.position;
            Assert.That(Vector2.Distance(roomDoor, house.doorMetres.V), Is.LessThan(0.05f),
                $"the exterior's door at {house.doorMetres.V} is not the room's doorway at {roomDoor}");

            // The knock, and the keeper's step a doorstep out from it, follow that door (owner ruling: the side wall).
            Vector2 tower = StPetersLayerRefresh.LoadLightStations()[0].TowerAt;
            StPetersLayerRefresh.KeeperPost post = StPetersLayerRefresh.LoadKeeperPosts().Single(p => !string.IsNullOrEmpty(p.HouseDoorDefPath));
            Vector2 houseCentre = tower + house.offsetMetres.V;
            Assert.That(Vector2.Distance(post.HouseDoorAt, houseCentre + house.doorMetres.V), Is.LessThan(1e-3f), "the knock is at the side door");
            Vector2 step = post.Stops.Single(s => s.StationId == StPetersLayerRefresh.LightHouseStepStation).At;
            Assert.Greater(step.x, post.HouseDoorAt.x, "the keeper answers outside the east wall");
            float towerWest = tower.x - contract.parts.Single(p => p.name == LightStationInteriors.TowerPartName).footprints[0].halfMetres.x;
            Assert.Less(step.x, towerWest, "and short of the tower");
        }

        [Test]
        public void TheDoorLampHangsBesideTheSideDoor_WhereTheEaveCannotHideIt()
        {
            // The rig hangs the door lamp on a bracket arm just south of the porch hood (lighthouseRig2.js, dwellingDoorEast);
            // the Def's KeepersLampAt (rig metres from the ground under the tower: x east, y north, z up) puts the night
            // light there. Seen from the south the east wall is edge-on and the main roof's 0.3 m eave hides what hugs it,
            // so the lamp stands out from the wall past the eave, short of the tower, on the near side of the door.
            const float Eave = 0.3f;
            StPetersLayerRefresh.LightStationContract contract = StPetersLayerRefresh.LoadLightStationContract();
            StPetersLayerRefresh.LightStationContract.Part house = contract.parts.Single(p => p.name == LightStationInteriors.ResidencePartName);
            float wallX = house.offsetMetres.x + house.doorMetres.x;
            float doorY = (house.offsetMetres.y + house.doorMetres.y) / HiddenHarbours.Core.IsoGround.GroundDepthScale;
            float towerWest = -contract.parts.Single(p => p.name == LightStationInteriors.TowerPartName).footprints[0].halfMetres.x;
            Vector3 lamp = Def().KeepersLampAt;
            Assert.Greater(lamp.x - wallX, Eave, "the lamp hugs the wall under the eave, where the roof hides it");
            Assert.Less(lamp.x, towerWest, "the lamp is past the tower's wall");
            Assert.Less(lamp.y, doorY, "the lamp is on the near (south) side of the door");
            Assert.Less(doorY - lamp.y, 1.2f, "the lamp is beside the door, not down the wall");
            Assert.That(lamp.z, Is.InRange(1.8f, 3.0f), "the lamp hangs at head height beside the door");
        }

        [Test]
        public void EverySheetInTheManifestIsImportedAtThePixelSettings()
        {
            Assert.AreEqual(InteriorKit.Load().ppu, SourcedInteriorRooms.ManifestPixelsPerMetre, "drawn at the kit's px/m");
            var rows = SourcedInteriorRooms.Rooms().Select(e => (e, InteriorKit.RoomSheetPath(e.key)))
                .Concat(SourcedInteriorRooms.Props().Select(e => (e, InteriorKit.PropSheetPath(e.key)))).ToList();
            Assert.AreEqual(3 + 7, rows.Count, "three rooms and seven props");
            foreach (var (entry, path) in rows)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(importer, $"{entry.key}: no texture at {path}");
                Assert.AreEqual(32f, importer.spritePixelsPerUnit, $"{path} PPU");
                Assert.AreEqual(FilterMode.Point, importer.filterMode, $"{path} filter");
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, $"{path} compression");
                Assert.IsFalse(importer.mipmapEnabled, $"{path} mips");
                Assert.AreEqual(SpriteImportMode.Multiple, importer.spriteImportMode, $"{path} sprite mode");
                int sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count();
                Assert.AreEqual(entry.facings, sprites, $"{path}: one sprite per facing");
            }
        }

        [Test]
        public void TheImportedSheetsAreTheDraftsOwn()
        {
            foreach (var e in SourcedInteriorRooms.Rooms())
                FileAssert.AreEqual(SourcedInteriorRooms.SourceRoot + "Rooms/" + e.sheet, InteriorKit.RoomSheetPath(e.key));
            foreach (var e in SourcedInteriorRooms.Props())
                FileAssert.AreEqual(SourcedInteriorRooms.SourceRoot + "Props/" + e.sheet, InteriorKit.PropSheetPath(e.key));
        }

        [Test]
        public void TheKeepersRoomIsStoodWithItsDoorOnTheEastWall()
        {
            int facing = LightStationInteriors.FacingWithTheDoorEast(Def().ResidenceRoomKey, out Vector2 threshold);
            Assert.GreaterOrEqual(facing, 0, "no facing puts the door on the east wall");
            Assert.Greater(threshold.x, 0f, $"the threshold {threshold} is not on the east side");
            Assert.Greater(Mathf.Abs(threshold.x), Mathf.Abs(threshold.y), $"the threshold {threshold} is not on the side wall");
        }

        /// <summary>
        /// The door the sheet DRAWS at each facing (its door anchor against its floor centre, in screen pixels) and
        /// the door the room's frame PUTS there (where the doorway collider is cut) point the same way, at every
        /// exterior facing. Until 2026-12-06 the drawing script ordered its cells the other way round from the kit:
        /// cells 1-3 and 5-7 were swapped, so at the keepers' door-east facing the picture's door was on the west.
        /// </summary>
        [Test]
        public void TheDrawnDoorIsWhereTheFrameCutsTheDoorway_AtEveryFacing()
        {
            int ppu = InteriorKit.Load().ppu;
            foreach (string key in new[] { Def().ResidenceRoomKey, Def().TowerRoomKey })
            {
                InteriorCatalog.Placement room = InteriorCatalog.FindRoom(key);
                Assume.That(room.IsValid, key);
                for (int ext = 0; ext < room.Entry.facings; ext++)
                {
                    int cell = InteriorCatalog.InteriorFacingFor(ext);
                    var drawn = new Vector2(room.Entry.doorX[cell] - room.Entry.floorX[cell],
                                            -(room.Entry.doorY[cell] - room.Entry.floorY[cell])) / ppu;
                    Vector2 frame = LightStationInteriors.FootprintFor(room, ext, Vector2.zero).DoorWorld;
                    Assert.Greater(Vector2.Dot(drawn.normalized, frame.normalized), 0.9f,
                        $"{key} at exterior facing {ext} (cell {cell}): the sheet draws its door toward {drawn}, the frame cuts it toward {frame}");
                    // (the tower's door is drawn on its round wall, inside the square frame's wall: direction only)
                    if (key == Def().ResidenceRoomKey)
                        Assert.AreEqual(frame.magnitude, drawn.magnitude, 0.25f, $"{key} facing {ext}: the drawn door's distance from the floor centre");
                }
            }
        }

        /// <summary>
        /// Every kitchen and bathroom piece stands on the painted lino or tiles, not on the wood: the room sheet's
        /// pixels under each row (at the facing the house is stood at) share no colour with the hall's and the
        /// sitting room's open wood floor.
        /// </summary>
        [Test]
        public void TheKitchenAndBathroomPiecesStandOnThePaintedLinoAndTiles()
        {
            string key = Def().ResidenceRoomKey;
            InteriorCatalog.Placement room = InteriorCatalog.FindRoom(key);
            Assume.That(room.IsValid, key);
            int ext = LightStationInteriors.FacingWithTheDoorEast(key, out _);
            int cell = InteriorCatalog.InteriorFacingFor(ext);
            InteriorFootprint fp = LightStationInteriors.FootprintFor(room, ext, Vector2.zero);
            var tex = new Texture2D(2, 2);
            Assert.IsTrue(tex.LoadImage(File.ReadAllBytes(InteriorKit.RoomSheetPath(key))), "the room sheet reads");
            try
            {
                int ppu = InteriorKit.Load().ppu;
                InteriorKit.Entry e = room.Entry;
                int cellLeft = cell % e.cols * e.cellW, cellTop = cell / e.cols * e.cellH;
                System.Collections.Generic.HashSet<Color32> Patch(Vector2 plan)
                {
                    Vector2 w = fp.ModelToWorld(plan);
                    int px = cellLeft + Mathf.RoundToInt(e.pivotX + w.x * ppu), py = cellTop + Mathf.RoundToInt(e.pivotY - w.y * ppu);
                    var set = new System.Collections.Generic.HashSet<Color32>();
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            Color32 c = tex.GetPixel(px + dx, tex.height - 1 - (py + dy));
                            if (c.a > 0) set.Add(new Color32(c.r, c.g, c.b, 255));
                        }
                    return set;
                }
                var wood = Patch(new Vector2(0.45f, 1.00f));            // the hall, beside the stair
                wood.UnionWith(Patch(new Vector2(2.00f, -0.60f)));      // the sitting room, clear of the rug and chairs
                Assert.IsNotEmpty(wood, "no wood floor sampled");
                foreach (RoomFixturePlan.Row row in RoomFixturePlan.Rows.Where(r => r.InPrefab == LightStationInteriors.PrefabPath))
                {
                    var under = Patch(row.At);
                    Assert.IsNotEmpty(under, $"{row.Id}: nothing painted under it");
                    Assert.IsFalse(under.Overlaps(wood), $"{row.Id} at {row.At} stands on the painted wood floor, not the kitchen lino or the bathroom tiles");
                }
            }
            finally { Object.DestroyImmediate(tex); }
        }

        static GameObject Prefab(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, path + " is not built (Hidden Harbours/World/Light Station/Build the Keepers' House and Tower Prefabs)");
            return prefab;
        }

        [Test]
        public void TheHousePrefabIsARoomWithItsShutDoor_ItsKitchenAndItsBathroom()
        {
            GameObject house = Prefab(LightStationInteriors.PrefabPath);
            var interior = house.GetComponent<BuildingInterior>();
            Assert.IsNotNull(interior, "no BuildingInterior on the house");
            Assert.IsNotNull(house.GetComponent<SpriteRenderer>()?.sprite, "no shell sprite");
            Assert.IsNotNull(house.transform.Find(LightStationInteriors.OilHouseColliderName), "the oil house is not solid");

            Transform shut = house.transform.Find(LightStationInteriors.DoorShutName);
            Assert.IsNotNull(shut, "the side door is not shut");
            var plug = shut.GetComponent<PolygonCollider2D>();
            Assert.IsNotNull(plug);
            Assert.IsFalse(plug.isTrigger, "a trigger would not keep him out");
            Vector2 door = interior.DoorWorld - (Vector2)house.transform.position;
            Vector2[] path = plug.GetPath(0);
            Vector2 centre = path.Aggregate(Vector2.zero, (a, p) => a + p) / path.Length;
            Assert.Less(Vector2.Distance(centre, door), 0.6f, $"the shut door at {centre} is not in the doorway at {door}");

            int fixtures = RoomFixturePlan.Rows.Count(r => r.InPrefab == LightStationInteriors.PrefabPath);
            Assert.AreEqual(7, fixtures, "the plan's kitchen and bathroom rows for the house");
            var ids = house.GetComponentsInChildren<MonoBehaviour>(true).OfType<HiddenHarbours.Core.IInteractable>().Count();
            Assert.Greater(ids, 0, "nothing in the house can be used");
        }

        [Test]
        public void TheTowerPrefabIsARoundRoom_ItsSpiralSolid()
        {
            GameObject tower = Prefab(LightStationInteriors.TowerPrefabPath);
            Assert.IsNotNull(tower.GetComponent<BuildingInterior>(), "no BuildingInterior on the tower");
            Transform wall = tower.transform.Find(LightStationInteriors.RoundWallName);
            Assert.IsNotNull(wall, "the round wall's corners are not walled");
            Assert.GreaterOrEqual(wall.GetComponents<PolygonCollider2D>().Length, 4, "four corners, the door's split");
            Transform spiral = tower.transform.Find(LightStationInteriors.SpiralStairName);
            Assert.IsNotNull(spiral, "the spiral is not solid");
            Assert.IsFalse(tower.GetComponentsInChildren<InteriorStair>(true).Any(), "the hatch is closed: the spiral is no way up");
        }

        [Test]
        public void TheRoundRoomsCornersLeaveTheDoorwayOpen()
        {
            InteriorCatalog.Placement room = InteriorCatalog.FindRoom(Def().TowerRoomKey);
            Assume.That(room.IsValid);
            int facing = LightStationInteriors.FacingWithTheDoorToward(Def().TowerRoomKey, Vector2.down, out _);
            InteriorFootprint fp = LightStationInteriors.FootprintFor(room, facing, Vector2.zero);
            Vector2 justInside = Vector2.Lerp(fp.DoorWorld, fp.ModelToWorld(Vector2.zero), 0.25f);
            foreach (Vector2[] path in LightStationInteriors.RoundWallPaths(fp, LightStationInteriors.TowerRound))
            {
                var go = new GameObject("probe");
                try
                {
                    var c = go.AddComponent<PolygonCollider2D>();
                    c.SetPath(0, path);
                    Physics2D.SyncTransforms();
                    Assert.IsFalse(c.OverlapPoint(justInside), $"a corner piece stands in the doorway at {justInside}");
                    Assert.IsFalse(c.OverlapPoint(fp.ModelToWorld(Vector2.zero)), "a corner piece stands in the middle of the room");
                }
                finally { Object.DestroyImmediate(go); }
            }
            Vector2[] spiral = LightStationInteriors.SpiralPath(fp, LightStationInteriors.TowerRound);
            Assert.Greater(spiral.Length, 4);
        }

        [Test]
        public void TheTickedStepStandsBothPrefabs_TheRoomsStepStandsBoth()
        {
            var plain = new StPetersLayerRefresh.EditorLightStationAssets();
            Assert.IsNotNull(plain.PrefabFor(LightStationInteriors.ResidencePartName), "ticked, the step stands the house's prefab");
            Assert.IsNotNull(plain.PrefabFor(LightStationInteriors.TowerPartName), "ticked, the step stands the tower's prefab");
            Assert.IsNull(plain.PrefabFor("shed"), "the shed has no room: it stays a solid part");
            var rooms = new StPetersLayerRefresh.EditorLightStationAssets(standRooms: true);
            Assert.IsNotNull(rooms.PrefabFor(LightStationInteriors.ResidencePartName), "the rooms step stands the house's prefab");
            Assert.IsNotNull(rooms.PrefabFor(LightStationInteriors.TowerPartName), "the rooms step stands the tower's prefab");
            Assert.IsNull(rooms.PrefabFor("shed"), "the shed has no room");
        }

        [Test]
        public void TheKeepersUpstairsIsPainted_AndItsPartitionsLeaveEveryDoorAtLeast08m()
        {
            var plan = StPetersInteriors.UpperLevelFor(StPetersInteriors.LightKeepersHousePlanKey);
            Assert.IsTrue(plan.StairPainted, "the sheets paint the stair");
            Assert.IsNotNull(plan.GroundWalls);
            Assert.IsNotNull(plan.Partitions);
            Assert.GreaterOrEqual(StPetersInteriors.KeepersInsideY - StPetersInteriors.KeepersBathDoorY0, 0.8f - 1e-3f, "the bathroom door");
        }
    }
}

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
    /// step that would stand them, which stands nothing new until its Def is ticked.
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
        public void TheKeepersDoorIsShut_AndTheRoomsAreNotStoodInTheSceneYet()
        {
            LightStationDef def = Def();
            Assert.IsTrue(def.ResidenceDoorShut, "the keepers' house is knocked at: its door stays shut until the relationship opens it");
            Assert.IsFalse(def.StandRoomsInScene, "the rooms are placed by applying the step, not by this change");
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
        public void TheDefaultStepStandsNoPrefab_TheRoomsStepStandsBoth()
        {
            var plain = new StPetersLayerRefresh.EditorLightStationAssets();
            Assert.IsNull(plain.PrefabFor(LightStationInteriors.ResidencePartName), "unticked, the house stays a solid part");
            Assert.IsNull(plain.PrefabFor(LightStationInteriors.TowerPartName), "unticked, the tower stays a solid part");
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

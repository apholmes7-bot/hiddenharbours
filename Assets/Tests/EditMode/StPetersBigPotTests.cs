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
    /// <summary>The Big Pot, slice 1: where it stands, its hours, its front, its lamp and its smoke, and the scene step
    /// that lays it in.</summary>
    public partial class StPetersBigPotTests
    {
        static GameObject Prefab() => AssetDatabase.LoadAssetAtPath<GameObject>(StPetersBigPot.PrefabPath);
        static CafeDef Def() => AssetDatabase.LoadAssetAtPath<CafeDef>(StPetersBigPot.DefPath);

        GameObject _stood;

        CafeHouse Stand()
        {
            _stood = Object.Instantiate(Prefab(), StPetersBigPot.Site, Quaternion.identity);
            return _stood.GetComponent<CafeHouse>();
        }

        [TearDown]
        public void TakeDown() { if (_stood != null) Object.DestroyImmediate(_stood); }

        [Test]
        public void TheStep_IsSettledOnTheCommittedScene_AndASecondApplyIsByteIdentical()
        {
            string text = File.ReadAllText(StPetersLayerRefresh.ScenePath);
            var patch = StPetersLayerRefresh.PlanBigPot(text);
            Assert.IsTrue(patch.IsEmpty, "the scene is not what the Big Pot step plans");
            Assert.AreEqual(text, patch.ApplyTo(text));
            StringAssert.Contains("  m_Name: " + StPetersLayerRefresh.BigPotRootName + "\n", text.Replace("\r\n", "\n"));
            IslandYardSiteDef site = StPetersLayerRefresh.PlacedBigPotSites().Single();
            Assert.AreEqual(StPetersBigPot.SiteId, site.Id);
            Assert.AreEqual(StPetersBigPot.Site, site.Position);
            Assert.AreSame(Prefab(), site.Prefab);
        }

        [Test]
        public void ItsGroundIsClearOfPlants_AndNoTreeStandsOnIt()
        {
            var definition = AssetDatabase.LoadAssetAtPath<PlantFieldDefinition>(StPetersBuildingClearance.DefinitionPath);
            var ground = AssetDatabase.LoadAssetAtPath<PlantFieldGroundData>(StPetersBuildingClearance.GroundPath);
            var zones = StPetersBigPot.Zones();
            StPetersTavernStreetClearance.Plan plan = StPetersTavernStreetClearance.Work(definition, ground, zones);
            Assert.AreEqual(0, plan.CellsToClose.Count, plan.Describe());
            Assert.AreEqual(0, plan.AuthoredToRemove.Count, plan.Describe());
            Assert.Greater(plan.CellsInZones, 0);

            var scene = StPetersLayerRefresh.SceneYaml.Parse(File.ReadAllText(StPetersLayerRefresh.ScenePath).Replace("\r\n", "\n"));
            string[] trees = { "Maple", "Spruce", "Fir", "Aspen", "Birch", "Pine", "Cedar", "Apple" };
            int seen = 0;
            foreach (var go in scene.Docs.Where(d => d.ClassId == 1 && !d.Stripped))
            {
                string name = go.Field("m_Name") ?? "";
                if (!trees.Any(name.Contains)) continue;
                var tr = scene.TransformOf(go);
                if (tr == null) continue;
                Vector2 at = InteriorFixturePlacement.WorldOf(scene, tr);
                seen++;
                foreach (var z in zones) Assert.Greater(z.ToFootprint(at), 0f, name + " stands in " + z.Name);
            }
            Assert.Greater(seen, 20, "the trees were not read");
        }

        [Test]
        public void ItsHours_AreShutOnMonday_AndSevenToThreeOnTheOtherDays()
        {
            CafeDef def = Def();
            Assert.IsFalse(def.IsOpenAt(Weekday.Monday, 10f));
            Assert.IsFalse(def.SmokesAt(Weekday.Monday, 6f));
            Assert.IsFalse(def.IsWorkedAt(Weekday.Monday, 6f));
            for (Weekday d = Weekday.Tuesday; d <= Weekday.Sunday; d++)
            {
                Assert.IsFalse(def.IsOpenAt(d, 6.99f), d.ToString());
                Assert.IsTrue(def.IsOpenAt(d, 7f), d.ToString());
                Assert.IsTrue(def.IsOpenAt(d, 14.99f), d.ToString());
                Assert.IsFalse(def.IsOpenAt(d, 15f), d.ToString());
                Assert.IsTrue(def.IsWorkedAt(d, 6f) && def.SmokesAt(d, 6f), d + ": she bakes from half past five");
                Assert.IsTrue(def.IsWorkedAt(d, 16f), d + ": she tidies until half past four");
                Assert.IsFalse(def.IsWorkedAt(d, 17f), d.ToString());
            }
        }

        [Test]
        public void TheFrontTheDoorAndTheSmoke_FollowTheHours()
        {
            CafeHouse house = Stand();
            Transform t = house.transform;
            GameObject window = t.Find(StPetersBigPot.WindowGlowName).gameObject, lamp = t.Find(StPetersBigPot.LampGlowName).gameObject;

            house.ApplyTime(Weekday.Tuesday, 10f, false);
            Assert.AreEqual("bigPotKitchen_open_h0", house.Shell.sprite.name);
            Assert.IsTrue(house.LetsInFromOutside && !house.IsShut && house.Smoke.activeSelf && window.activeSelf);

            house.ApplyTime(Weekday.Tuesday, 6f, false);
            Assert.AreEqual("bigPotKitchen_shut_h0", house.Shell.sprite.name);
            Assert.IsTrue(house.IsShut && house.Smoke.activeSelf, "she bakes behind a shut door");

            house.ApplyTime(Weekday.Monday, 10f, false);
            Assert.AreEqual("bigPotKitchen_shut_h0", house.Shell.sprite.name);
            Assert.IsTrue(house.IsShut && !house.LetsInFromOutside && !house.Smoke.activeSelf && !window.activeSelf);
            Assert.IsTrue(lamp.activeSelf, "the lamp by the door burns every night, open or shut");
        }

        [Test]
        public void TheDoorwayIsAGapInSolidWalls_WhereTheDoorIsDrawn()
        {
            var interior = Stand().GetComponent<BuildingInterior>();
            Vector3 door = StPetersBigPot.Point(StPetersBigPot.ReadManifest(), "door");
            Assert.Less(Vector2.Distance(interior.DoorWorld, StPetersBigPot.Site + StPetersBigPot.At(door.x, door.y)), 0.01f);
            Physics2D.SyncTransforms();
            var walls = interior.transform.Find("Walls").GetComponents<PolygonCollider2D>();
            Assert.IsFalse(walls.Any(w => w.OverlapPoint(interior.DoorWorld + Vector2.up * 0.1f)), "the doorway is walled up");
            Assert.IsTrue(walls.Any(w => w.OverlapPoint(interior.DoorWorld + new Vector2(-2f, 0.1f))), "the front wall is not solid");
        }

        [Test]
        public void TheDoorLampHangsWhereItsGlassIsDrawn_AndTheWalkRunsFromTheStepToTheRoad()
        {
            Transform t = Prefab().transform;
            var light = t.Find(StPetersBigPot.DoorLampName).GetComponent<SceneLight>();
            Vector3 lamp = StPetersBigPot.Point(StPetersBigPot.ReadManifest(), "lamp");
            Vector2 glass = (Vector2)light.transform.localPosition + new Vector2(0f, light.BloomLiftMetres);
            Assert.Less(Vector2.Distance(glass, StPetersBigPot.At(lamp.x, lamp.y, lamp.z)), 0.02f);
            Bounds b = t.Find(StPetersBigPot.LampGlowName).GetComponent<SpriteRenderer>().sprite.bounds;
            Assert.IsTrue(glass.x > b.min.x && glass.x < b.max.x, "the lit glass is not where the light is");

            var walk = t.Find(StPetersBigPot.WalkName).GetComponent<SpriteRenderer>();
            float bottom = StPetersBigPot.Site.y + walk.transform.localPosition.y + walk.sprite.bounds.min.y;
            Assert.Less(bottom, -0.9f, "the walk stops short of the road");
            Assert.AreEqual(SortingBands.DecorFloor, walk.sortingOrder, "a walk lies under everyone's feet");
        }

        [Test]
        public void GoingIn_TheRoofLiftsOff_ThenTheStreetWall()
        {
            CafeHouse house = Stand();
            Assert.IsFalse(house.Roof.enabled || house.Street.enabled, "both are drawn over the shell");
            int nobody = CafeFurnitureSet.OrderAt(StPetersBigPot.Site.y - 3.75f * SpriteLightMath.GroundDepthScale);
            Assert.Greater(house.Street.sortingOrder, nobody, "someone just inside the door is drawn over the wall in front of them");
            Assert.Greater(house.Roof.sortingOrder, house.Street.sortingOrder);
        }
    }
}

using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Economy;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The general store trades over its OWN counter, the one drawn under its awning (2026-12-19: "Counter needs to
    /// be removed as the in store counter should be the store counter"). The detached counter that stood across the
    /// lane is gone; the object that carries the vendors, the market, the buyer and the sell point stands at the porch
    /// counter with no picture of its own, and the storekeeper stands in front of it.
    /// </summary>
    public class StPetersStoreCounterTests
    {
        const string ScenePath = "Assets/_Project/Scenes/StPeters.unity";
        const string LotPath = "Assets/_Project/Data/Regions/StPetersVillage/lot.st_peters.general_store.asset";

        static SceneYaml Scene() => SceneYaml.Parse(File.ReadAllText(ScenePath));

        static LotDef Lot()
        {
            var lot = AssetDatabase.LoadAssetAtPath<LotDef>(LotPath);
            Assert.That(lot, Is.Not.Null, "the general store's lot");
            return lot;
        }

        [Test]
        public void TheDetachedCounterIsGone_NothingInTheSceneDrawsIt()
        {
            var scene = Scene();
            var counter = scene.RootNamed("GeneralStoreCounter");
            var components = scene.ComponentsOf(counter).ToList();
            const int spriteRendererClass = 212;
            Assert.That(components.Any(d => d.ClassId == spriteRendererClass), Is.False,
                        "the counter object still draws a picture: the counter across the lane is still standing");
            Assert.That(components.Any(d => d.IsScript(typeof(YSortSprite).FullName)), Is.False,
                        "a sort with nothing to sort is the counter's leftover");
        }

        [Test]
        public void TheTradeIsKept_EveryVendorTheMarketTheBuyerAndTheSellPoint()
        {
            var scene = Scene();
            var counter = scene.RootNamed("GeneralStoreCounter");
            var components = scene.ComponentsOf(counter).ToList();
            int Count(System.Type t) => components.Count(d => d.IsScript(t.FullName));
            Assert.That(Count(typeof(GearShop)), Is.GreaterThanOrEqualTo(1), "the rod");
            Assert.That(Count(typeof(BaitShop)), Is.GreaterThanOrEqualTo(1), "the bait");
            Assert.That(Count(typeof(SupplyShop)), Is.GreaterThanOrEqualTo(1), "ice and food");
            Assert.That(Count(typeof(LicenseVendor)), Is.GreaterThanOrEqualTo(1), "the licences");
            Assert.That(Count(typeof(Market)), Is.EqualTo(1), "the island store's market");
            Assert.That(Count(typeof(FishBuyer)), Is.EqualTo(1), "the buyer");
            Assert.That(Count(typeof(WharfSellPoint)), Is.EqualTo(1), "the sell point her sell row opens");
        }

        /// <summary>The trade stands at the counter under the awning: on the store's porch, between its front step and
        /// its door, not out in the lane.</summary>
        [Test]
        public void TheTradeStandsAtTheStoresOwnCounter_UnderTheAwning()
        {
            var lot = Lot();
            Vector2 door = lot.Position + lot.DoorOffset;
            Vector2 counter = StPetersBuilder.GeneralStoreCounterPos;
            Assert.That(counter.y, Is.LessThan(door.y), "in front of the store's wall, not inside it");
            Assert.That(counter.y, Is.GreaterThan(lot.Gate.y), "on the porch, not out past the forecourt in the lane");
            Assert.That(Mathf.Abs(counter.x - door.x), Is.LessThan(lot.FrontageMetres * 0.5f), "along the store's own front");

            // And the scene stands it where the data says.
            var scene = Scene();
            Vector2 inScene = ParseVec3(scene.TransformOf(scene.RootNamed("GeneralStoreCounter")).Field("m_LocalPosition"));
            Assert.That(Vector2.Distance(inScene, counter), Is.LessThan(1e-3f), "the scene's counter is where the frame puts it");
        }

        /// <summary>She serves from it: on the porch in front of the counter, within reach of it, turned to the lane the
        /// customers come up from.</summary>
        [Test]
        public void TheStorekeeperStandsAtHerCounter_FacingTheLane()
        {
            var lot = Lot();
            Vector2 keeper = StPetersVillageStations.Current[StPetersRoutines.StationStoreCounter].Position;
            Vector2 counter = StPetersBuilder.GeneralStoreCounterPos;
            Assert.That(keeper.y, Is.LessThan(counter.y), "she stands on the lane side of her counter");
            Assert.That(keeper.y, Is.GreaterThan(lot.Gate.y), "on the porch, under the awning, not in the lane");
            Assert.That(Vector2.Distance(keeper, counter), Is.LessThan(StallGate.DefaultRange * 0.5f),
                        "the counter is at her back, in arm's reach");
            float heading = StPetersRoutines.HeadingTo(keeper, StPetersBuilder.VillageGreen);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(heading, 180f)), Is.LessThan(30f), "she faces out to the lane");
        }

        /// <summary>The village pass's counter step on a counter that still draws: the picture and its sort go, the
        /// trade and its place in the list stay, and a second run finds nothing to do.</summary>
        [Test]
        public void TheCounterStep_DeletesThePictureOnce_AndKeepsTheTrade()
        {
            string ysort = "--- !u!114 &13\nMonoBehaviour:\n  m_GameObject: {fileID: 10}\n  m_Enabled: 1\n" +
                           "  m_EditorClassIdentifier: HiddenHarbours.Art::" + typeof(YSortSprite).FullName + "\n  _baseOrder: 1202";
            string shop = "--- !u!114 &14\nMonoBehaviour:\n  m_GameObject: {fileID: 10}\n  m_Enabled: 1\n" +
                          "  m_EditorClassIdentifier: HiddenHarbours.Economy::" + typeof(GearShop).FullName + "\n  _sellerId: seller.leblancs";
            string text =
                "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
                "--- !u!1 &10\nGameObject:\n  m_Component:\n  - component: {fileID: 11}\n  - component: {fileID: 12}\n" +
                "  - component: {fileID: 13}\n  - component: {fileID: 14}\n  m_Name: GeneralStoreCounter\n  m_IsActive: 1\n" +
                "--- !u!4 &11\nTransform:\n  m_GameObject: {fileID: 10}\n  m_LocalPosition: {x: 1, y: 2, z: 0}\n" +
                "  m_Children: []\n  m_Father: {fileID: 0}\n" +
                "--- !u!212 &12\nSpriteRenderer:\n  m_GameObject: {fileID: 10}\n  m_Enabled: 1\n  m_SortingOrder: 1100\n" +
                ysort + "\n" + shop + "\n" +
                "--- !u!1660057539 &9\nSceneRoots:\n  m_ObjectHideFlags: 0\n  m_Roots:\n  - {fileID: 11}\n";
            var scene = SceneYaml.Parse(text);
            var patch = VillageCounter(scene, new Vector2(3.8f, 31.15f));
            var after = patch.Apply(scene);
            Assert.That(after.Get(12), Is.Null, "the picture is deleted");
            Assert.That(after.Get(13), Is.Null, "its sort is deleted");
            Assert.That(after.Get(14).Text, Is.EqualTo(shop), "the trade is untouched");
            Assert.That(after.Get(10).FieldRefs("m_Component"), Is.EqualTo(new long[] { 11, 14 }));
            Assert.That(ParseVec3(after.Get(11).Field("m_LocalPosition")).y, Is.EqualTo(31.15f).Within(1e-4f));
            Assert.That(VillageCounter(after, new Vector2(3.8f, 31.15f)).IsEmpty, Is.True, "a second run has nothing to do");
            Assert.That(patch.ApplyTo(after.Render()), Is.EqualTo(after.Render()), "applying twice is byte-identical");
        }

        /// <summary>The customers queue in front of her, off the porch, each within the stall reach.</summary>
        [Test]
        public void TheCustomersQueueInFrontOfHer_OffThePorch()
        {
            var lot = Lot();
            Vector2 keeper = StPetersVillageStations.Current[StPetersRoutines.StationStoreCounter].Position;
            foreach (string id in StPetersRoutines.CustomerSlotIds)
            {
                Vector2 at = StPetersVillageStations.Current[id].Position;
                Assert.That(at.y, Is.LessThan(lot.Gate.y), $"{id} stands in the lane, not on the porch");
                Assert.That(Vector2.Distance(at, keeper), Is.LessThan(StallGate.DefaultRange), $"{id} is within reach of her");
            }
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Every boat the player can come to own has somewhere to lie when no place of hers is known.</summary>
    public class BoatHomeTests
    {
        static BoatHomeDef[] Homes => Resources.LoadAll<BoatHomeDef>(BoatHomeDef.ResourcesFolder);

        static Dictionary<string, BoatHullDef> Hulls()
        {
            var found = new Dictionary<string, BoatHullDef>();
            foreach (string guid in AssetDatabase.FindAssets("t:BoatHullDef"))
            {
                var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (hull != null && !string.IsNullOrEmpty(hull.Id)) found[hull.Id] = hull;
            }
            return found;
        }

        // What is sold, and what the player's own fleet in the island scene knows how to be.
        static HashSet<string> CanBeOwned()
        {
            var ids = new HashSet<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:ShipwrightOffer"))
            {
                var offer = AssetDatabase.LoadAssetAtPath<ShipwrightOffer>(AssetDatabase.GUIDToAssetPath(guid));
                if (offer != null && !string.IsNullOrEmpty(offer.BoatId)) ids.Add(offer.BoatId);
            }
            var scene = EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/StPeters.unity");
            try
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (OwnedFleet fleet in root.GetComponentsInChildren<OwnedFleet>(true))
                        foreach (BoatHullDef hull in fleet.KnownHulls) ids.Add(hull.Id);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
            return ids;
        }

        [Test]
        public void EveryBoatThatCanBeOwned_HasAHome()
        {
            HashSet<string> owned = CanBeOwned();
            Assert.That(owned, Does.Contain("boat.dory").And.Contain("boat.punt"), "the guard would pass on nothing");
            var without = owned.Where(id => !Homes.Any(h => h.IsHomeOf(id))).OrderBy(id => id).ToList();
            Assert.IsEmpty(without, "add these boats to a home in Resources/" + BoatHomeDef.ResourcesFolder);
        }

        [Test]
        public void EveryHome_IsWhole_AndEachBoatFloatsInAKnownRegion()
        {
            Dictionary<string, BoatHullDef> hulls = Hulls();
            WorldMap map = WorldMap.LoadShipped();
            foreach (BoatHomeDef home in Homes)
            {
                Assert.IsNull(home.ValidationError(), home.name);
                Assert.IsTrue(map.TryGet(home.RegionId, out _), home.name + " is in no known region");
                foreach (string id in home.AlsoHomeOf) Assert.IsTrue(hulls.ContainsKey(id), home.name + " names no boat: " + id);
                foreach (BoatHullDef hull in hulls.Values.Where(h => home.IsHomeOf(h.Id)))
                {
                    BoatPlaceDto place = home.PlaceFor(hull);
                    Assert.AreEqual(hull.Id, place.BoatId);
                    Assert.AreEqual(home.RegionId, place.RegionId);
                    Assert.AreNotEqual(Vector2.zero, new Vector2(place.X, place.Y), hull.Id + " has no spot of her own");
                }
            }
        }

        [Test]
        public void ABoatNoHomeNames_StillHasAPlace()
        {
            var stranger = ScriptableObject.CreateInstance<BoatHullDef>();
            stranger.Id = "boat.nobody_thought_of";
            var boat = new GameObject("Boat");
            var host = new GameObject("PlayerBoats");
            try
            {
                var boats = host.AddComponent<PlayerBoats>();
                boats.Configure(null, null, boat.transform);
                BoatPlaceDto place = boats.HomeOrAnywhere(stranger);
                Assert.AreEqual(stranger.Id, place.BoatId);
                Assert.AreEqual("region.st_peters", place.RegionId, "by the dory's");
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(boat);
                Object.DestroyImmediate(stranger);
            }
        }
    }
}

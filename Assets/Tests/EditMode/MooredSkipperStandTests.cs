using System.Collections.Generic;
using HiddenHarbours.Boats;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Where a moored boat's skipper stands (the 12-17 fifth review: on the lobster boat alongside St Peters he
    /// read as a thin slice wedged against the aft wall of her house, because the middle of her deck box is where
    /// that wall stands). Every owner with a skipper aboard is checked, so no hull StandTheSkipper puts a figure
    /// on is missed.
    /// </summary>
    public class MooredSkipperStandTests
    {
        const float Share = 0.45f;

        static IEnumerable<BoatOwnerDef> OwnersWithSkippers()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:BoatOwnerDef", new[] { "Assets/_Project/Data" }))
            {
                var owner = AssetDatabase.LoadAssetAtPath<BoatOwnerDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (owner == null || owner.Skipper == null || owner.AboardCount() <= 0) continue;
                if (owner.Boat == null || owner.Boat.Visual == null || owner.Boat.Visual.Deck == null) continue;
                if (!owner.Boat.Visual.Deck.HasWalkableDeck()) continue;
                yield return owner;
            }
        }

        static bool OnDeck(BoatDeckDef deck, Vector2 p)
        {
            int hint = 0;
            return (deck.ClampToWalkable(p, ref hint, out _) - p).sqrMagnitude <= 1e-6f;
        }

        [Test]
        public void EverySkipper_StandsOnHerOpenDeck_AftOfHerHelm()
        {
            int checkedHulls = 0, moved = 0;
            var log = new System.Text.StringBuilder();
            foreach (BoatOwnerDef owner in OwnersWithSkippers())
            {
                BoatDeckDef deck = owner.Boat.Visual.Deck;
                Vector3 plain = MooredBoat.StandPointOf(deck);
                Vector3 stand = MooredBoat.StandPointOf(deck, Share);
                log.AppendLine($"{owner.Id} ({owner.Boat.Visual.Id}) helm {deck.HasHelmStation} {deck.HelmStationLocalMeters}: {plain} -> {stand}");
                checkedHulls++;
                Assert.IsTrue(OnDeck(deck, new Vector2(stand.x, stand.y)), $"{owner.Id}: he stands on her deck");
                if (stand == plain) continue;
                moved++;
                Assert.Less(stand.y, deck.HelmStationLocalMeters.y, $"{owner.Id}: aft of her helm, out of her house");
                // A well in the deck there (the lease scow's engine) puts him beside it; any other hull keeps him on the line.
                if (OnDeck(deck, new Vector2(deck.HelmStationLocalMeters.x, stand.y)))
                    Assert.AreEqual(deck.HelmStationLocalMeters.x, stand.x, 1e-4f, $"{owner.Id}: on her helm's fore-and-aft line");
            }
            Debug.Log("[MooredSkipperStand]\n" + log);
            Assert.Greater(checkedHulls, 0, "at least one moored hull carries a skipper");
            Assert.Greater(moved, 0, "and the hardtop lobster boat's skipper is stood out on her deck");
        }

        [Test]
        public void AShareOfNothing_IsThePlainPoint()
        {
            foreach (BoatOwnerDef owner in OwnersWithSkippers())
            {
                BoatDeckDef deck = owner.Boat.Visual.Deck;
                Assert.AreEqual(MooredBoat.StandPointOf(deck), MooredBoat.StandPointOf(deck, 0f), owner.Id);
            }
            Assert.AreEqual(Vector3.zero, MooredBoat.StandPointOf(null, Share), "no deck: the pivot");
        }
    }
}

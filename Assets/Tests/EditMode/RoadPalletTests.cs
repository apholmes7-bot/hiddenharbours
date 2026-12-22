using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class RoadPalletTests
    {
        const string Root = "Assets/_Project/Data/Vehicles/";
        RoadPalletSlot Slot => AssetDatabase.LoadAssetAtPath<VehicleDef>(Root + "banks_pickup_deck.asset").PalletSlot;
        ForkSpec Forks => AssetDatabase.LoadAssetAtPath<VehicleDef>(Root + "CompactTractor.asset").Forks.Spec;

        [Test]
        public void RatedTipIsInPocketsBelowTractorLimit()
        {
            var p = AssetDatabase.LoadAssetAtPath<PalletDef>(Root + "Pallets/PalletGma.asset");
            Assert.AreEqual("slot.banks_pickup_deck_p0", Slot.SlotId);
            Assert.AreEqual("bay.banks_pickup_deck", Slot.BayId);
            Assert.AreEqual(new Vector3(0, -1.4795f, 1.165f), Slot.Anchor);
            Assert.AreEqual(new Vector3(0, -2.42f, 1.245f), Slot.Tip);
            Assert.IsTrue(ForkMath.InPockets(Forks, Slot.Tip.z - Slot.Anchor.z, p.Shape));
            Assert.Less(Slot.Tip.z, Forks.MaxLiftMeters);
        }

        [Test]
        public void RejectSideFrontShortAndUnrated()
        {
            Assert.True(Slot.Aligned(Slot.Tip, 0, Forks));
            Assert.False(Slot.Aligned(Slot.Tip, 180, Forks));
            Assert.False(Slot.Aligned(Slot.Tip, 90, Forks));
            Assert.False(Slot.Aligned((Vector2)Slot.Tip + Vector2.left, 0, Forks));
            Assert.False(Slot.Aligned((Vector2)Slot.Tip + Vector2.down, 0, Forks));
            Assert.False(new RoadPalletSlot().Aligned(Vector2.zero, 0, Forks));
        }

        [Test]
        public void IdentityGeometryAndTareAreRequired()
        {
            var go = new GameObject();
            try
            {
                go.SetActive(false);
                var p = go.AddComponent<Pallet>();
                var def = AssetDatabase.LoadAssetAtPath<PalletDef>(Root + "Pallets/PalletGma.asset");
                var slot = JsonUtility.FromJson<RoadPalletSlot>(JsonUtility.ToJson(Slot));
                p.Configure(def, "");
                Assert.False(slot.Fits(p));
                p.Configure(def, "fixture");
                Assert.True(slot.Fits(p));
                slot.Width /= 2;
                Assert.False(slot.Fits(p));
                slot.Width = Slot.Width;
                slot.PayloadKg = def.TareKg - 1;
                Assert.False(slot.Fits(p));
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}

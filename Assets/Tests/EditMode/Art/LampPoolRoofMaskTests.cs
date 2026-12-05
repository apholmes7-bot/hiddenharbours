#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Art;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// <b>A lamp pool lights the ground, never a roof standing over it</b>, and a floodlight keeps pale concrete
    /// below white. Measured 2026-12-04 at the creek: trailer roofs glowed under their own porch lamps' pools,
    /// and the wharf floods burned the quay white at the shared gain ceiling. A building material marks a
    /// stencil bit where it draws; the pool skips marked pixels. A material that sets no bit marks nothing, so
    /// St Peters' houses draw and are lit exactly as before.
    /// </summary>
    public class LampPoolRoofMaskTests
    {
        const string PoolMat = "Assets/_Project/Resources/LampPool.mat";
        const string KeySceneBuilding = "Assets/_Project/Art/Materials/LitKeySceneBuilding.mat";
        const string VillageBuilding = "Assets/_Project/Art/Materials/LitVillageBuilding.mat";
        const int NotEqual = 6;

        [Test]
        public void ThePool_SkipsWhatABuildingMarked()
        {
            var pool = AssetDatabase.LoadAssetAtPath<Material>(PoolMat);
            var building = AssetDatabase.LoadAssetAtPath<Material>(KeySceneBuilding);
            Assert.NotNull(pool);
            Assert.NotNull(building);
            int bit = Mathf.RoundToInt(pool.GetFloat("_PoolMaskStencil"));
            Assert.Greater(bit, 0, "the pool reads a bit");
            Assert.AreEqual(0, bit & (bit - 1), "one bit, so no other stencil user is read");
            Assert.AreEqual(0, bit & 3, "not the bits the shadows and the figure use");
            Assert.AreEqual(NotEqual, Mathf.RoundToInt(pool.GetFloat("_PoolMaskComp")));
            Assert.AreEqual(bit, Mathf.RoundToInt(building.GetFloat("_PoolMaskStencil")), "the building marks that bit");
        }

        [Test]
        public void StPetersHouses_MarkNothing()
        {
            var village = AssetDatabase.LoadAssetAtPath<Material>(VillageBuilding);
            Assert.NotNull(village);
            Assert.AreEqual(0, Mathf.RoundToInt(village.GetFloat("_PoolMaskStencil")),
                "the village houses keep their porch light on their walls, as before");
        }

        [Test]
        public void ALampsOwnCeiling_OnlyLowersTheShared()
        {
            Assert.AreEqual(8f, SceneLight.PoolCeiling(8f, 0f), "0 = the profile's");
            Assert.AreEqual(3.5f, SceneLight.PoolCeiling(8f, 3.5f));
            Assert.AreEqual(8f, SceneLight.PoolCeiling(8f, 12f), "never above the shared ceiling");
        }
    }
}
#endif

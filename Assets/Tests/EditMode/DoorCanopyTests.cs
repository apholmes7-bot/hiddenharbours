using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class DoorCanopyTests
    {
        [Test]
        public void TavernOverhangEndsAtTheLintelAndCoversTheDoorway()
        {
            var door = AssetDatabase.LoadAssetAtPath<DoorLeafDef>(StPetersTavernDoor.DoorDefPath);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            var cell = prefab.GetComponent<SpriteRenderer>().sprite;
            RectInt crop = door.CanopyPixels;
            Assert.AreEqual(cell.pivot.x, crop.center.x, 0.01f);
            Assert.AreEqual(cell.pivot.y - cell.pixelsPerUnit, crop.yMin, 0.01f);
            Assert.Greater(crop.yMax, cell.pivot.y);
            Assert.GreaterOrEqual(crop.width / cell.pixelsPerUnit, 2 * door.SweepAcrossMetres);
        }

        [TestCase(5.83f)]
        [TestCase(-6f)]
        public void OverhangCoversEntrantsButLeavesTheStreetInFront(float threshold)
        {
            var door = AssetDatabase.LoadAssetAtPath<DoorLeafDef>(StPetersTavernDoor.DoorDefPath);
            int order = DoorLeaf.CanopyOrder(threshold, door.SweepOutMetres);
            Assert.Greater(order, EffectSorting.BandOrderAt(threshold - door.SweepOutMetres));
            Assert.Greater(order, EffectSorting.BandOrderAt(threshold + door.SweepInMetres));
            Assert.Less(order, EffectSorting.BandOrderAt(threshold - door.ReachOutMetres));
        }
    }
}

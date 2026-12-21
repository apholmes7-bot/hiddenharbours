using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class DoorFixtureTests
    {
        [Test]
        public void AWalkerCanPassOnEitherSideOfTheLampBesideTheSteps()
        {
            var door = AssetDatabase.LoadAssetAtPath<DoorLeafDef>(StPetersTavernDoor.DoorDefPath);
            var shell = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath).GetComponent<SpriteRenderer>();
            var lamp = door.FrontFixturePixels;
            Assert.Greater(lamp.width, 0);
            Assert.Greater(lamp.height, 0);
            Assert.Greater(lamp.xMin, door.CanopyPixels.xMax);
            float origin = shell.transform.position.y;
            int order = DoorLeaf.FixtureOrder(shell, lamp);
            Assert.Greater(order, EffectSorting.BandOrderAt(origin - 4f));
            Assert.Less(order, EffectSorting.BandOrderAt(origin - 5f));
        }
    }
}

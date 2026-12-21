using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class TavernFigurePlacementTests
    {
        const string Activities = "Assets/_Project/Data/NPCs/Activities/";

        [TestCase(0f)]
        [TestCase(90f)]
        [TestCase(180f)]
        [TestCase(270f)]
        public void TurningToLeanKeepsTheGapAndCounterReach(float heading)
        {
            var def = AssetDatabase.LoadAssetAtPath<NpcStandingActivityDef>(Activities + "BarCustomerActivity.asset");
            var step = def.CounterStep(heading);
            var normal = SeatSorting.Ahead(heading);
            Assert.AreEqual(0f, Vector2.Dot(step, Vector2.Perpendicular(normal)), 1e-5f);
            foreach (uint key in new uint[] { 0, 1 })
            {
                Vector2 original = SeatSorting.Ahead(def.FacingDegrees(heading, key)) * def.StepMetres;
                Assert.AreEqual(Vector2.Dot(original, normal), Vector2.Dot(step, normal), 1e-5f);
            }
        }

        [TestCase("BandBodhran", true)]
        [TestCase("BandAccordion", true)]
        [TestCase("BandGuitar", true)]
        [TestCase("BandFiddle", false)]
        [TestCase("BandWhistle", false)]
        public void OnlySeatedPartsPutTheirFeetAheadOfTheSpot(string name, bool seated)
        {
            var part = AssetDatabase.LoadAssetAtPath<NpcBeatLoopActivityDef>(Activities + name + ".asset");
            Vector2 expected = seated ? Vector2.down * SeatSorting.SeatBehindFeetMetres : Vector2.zero;
            Assert.AreEqual(expected, part.FootOffset);
        }
    }
}

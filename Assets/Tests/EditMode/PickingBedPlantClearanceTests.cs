using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// No shore plant is rooted on a placed picking bed: the island's plant field, built from its committed
    /// assets, has no root inside any placed bed's keep-out (its drawn footprint plus its own clearance), and
    /// the clearing step has nothing left to do (it was applied, and applying it again changes nothing).
    /// </summary>
    public class PickingBedPlantClearanceTests
    {
        private static PlantFieldDefinition Definition() =>
            AssetDatabase.LoadAssetAtPath<PlantFieldDefinition>(StPetersBuildingClearance.DefinitionPath);
        private static PlantFieldGroundData Ground() =>
            AssetDatabase.LoadAssetAtPath<PlantFieldGroundData>(StPetersBuildingClearance.GroundPath);

        [Test]
        public void EveryPlacedBed_HasAKeepOutFromItsOwnData()
        {
            var keepOuts = StPetersPickingBedClearance.KeepOuts();
            Assert.AreEqual(StPetersLayerRefresh.PlacedPickingBeds().Count, keepOuts.Count, "every placed bed has a keep-out");
            foreach (var (bed, k) in keepOuts)
            {
                Assert.IsTrue(bed.TryGetDrawnFootprint(out Rect f), bed.Id);
                Assert.GreaterOrEqual(bed.PlantClearanceMetres, 0f, bed.Id);
                Assert.AreEqual(f.xMin - bed.PlantClearanceMetres, k.xMin, 1e-4f, bed.Id);
                Assert.AreEqual(f.yMax + bed.PlantClearanceMetres, k.yMax, 1e-4f, bed.Id);
                Assert.IsTrue(f.Contains(bed.Position + new Vector2(0f, 0.01f)), bed.Id + " stands on its own footprint");
            }
        }

        [Test]
        public void NoShorePlant_IsRootedInsideAPlacedBed()
        {
            var keepOuts = StPetersPickingBedClearance.KeepOuts();
            Assert.IsNotEmpty(keepOuts);
            List<Vector2> roots = StPetersPickingBedClearance.Roots(Definition(), Ground());
            Assert.Greater(roots.Count, 0, "the field built");
            foreach (var (bed, k) in keepOuts)
            {
                var inside = roots.Where(k.Contains).ToList();
                Assert.IsEmpty(inside, $"{bed.Id}: plants rooted at {string.Join(", ", inside.Take(5))}");
            }
        }

        [Test]
        public void TheClearingStep_HasNothingLeftToDo()
        {
            var plan = StPetersPickingBedClearance.Work(Definition(), Ground());
            Assert.IsEmpty(plan.CellsToClose, plan.Describe());
            Assert.IsEmpty(plan.AuthoredToRemove, plan.Describe());
            Assert.IsEmpty(plan.Removed, plan.Describe());
        }
    }
}

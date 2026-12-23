using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HiddenHarbours.App.Editor;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Step 32 (<see cref="NineMileCreekMainStreetGround"/>): the main street's lamps and the two trees moved off its
    /// lots. The scene in the repo is the applied one, so every plan on it is empty, the lamps it planned stand under
    /// their root, and each moved tree stands where the plan sends it, clear of everything the street stands.
    /// </summary>
    public class NmcMainStreetGroundTests
    {
        static string SceneText => File.ReadAllText(NineMileCreekLayerRefresh.ScenePath);

        [Test]
        public void TheStepIsApplied_ASecondPlanIsEmpty()
        {
            var patches = NineMileCreekMainStreetGround.Plan(SceneText, out string after, out _);
            Assert.That(patches.Where(p => !p.IsEmpty).Select(p => p.Summary()), Is.Empty, "step 32 is not applied to the scene");
            Assert.That(after, Is.EqualTo(SceneText));
        }

        [Test]
        public void EveryLampRow_StandsUnderItsOwnId_OrSaysWhyNot()
        {
            var plan = NineMileCreekMainStreetGround.PlanGround(StPetersLayerRefresh.SceneYaml.Parse(SceneText));
            Assert.That(plan.Lamps.Count, Is.EqualTo(15), "the record's fifteen lamp rows");
            Assert.That(plan.Lamps.Count(l => l.Skipped == null), Is.GreaterThanOrEqualTo(12), "most of the street's lamps stand");
            Assert.That(plan.LampPlan.RootName, Is.EqualTo(NineMileCreekMainStreetGround.LampsRootName));
            Assert.That(plan.LampPlan.Placed.Select(p => p.row.Id), Is.EquivalentTo(plan.Lamps.Where(l => l.Skipped == null).Select(l => l.RowId)));
            foreach (var (row, art) in plan.LampPlan.Placed)
            {
                Assert.That(row.Piece, Is.EqualTo(NineMileCreekMainStreetGround.LampRowPiece));
                Assert.That(art.Sprite, Is.Not.Null, row.Id + " has the bridge's lamp picture");
                Assert.That(NineMileCreekGroundMasks.Lots.Any(b => b.Contains(row.At.x, row.At.y, 0)), Is.False, row.Id + " stands on a building lot");
                Assert.That(art.Lights.Count, Is.EqualTo(1), row.Id + " carries the record's one light");
                Assert.That(art.Lights[0].ReachMetres, Is.GreaterThan(0f), row.Id + " carries the record's reach");
                Assert.That(Regex.Matches(SceneText, @"(?m)^  m_Name: " + Regex.Escape(row.Id) + @"\r?$").Count, Is.EqualTo(1), row.Id + " stands once in the scene");
            }
            foreach (var l in plan.Lamps.Where(l => l.Skipped != null))
                Assert.That(Regex.IsMatch(SceneText, @"(?m)^  m_Name: " + Regex.Escape(l.RowId) + @"\r?$"), Is.False, l.RowId + " is skipped: " + l.Skipped);
        }
        [Test]
        public void TheMovedTrees_StandWhereThePlanSendsThem_ClearOfTheLots()
        {
            var plan = NineMileCreekMainStreetGround.PlanGround(StPetersLayerRefresh.SceneYaml.Parse(SceneText));
            Assert.That(plan.Trees.Select(t => t.Name), Is.EquivalentTo(NineMileCreekMainStreetGround.Moves.Select(m => m.name)));
            foreach (var t in plan.Trees)
            {
                Assert.That((t.To - t.From).magnitude, Is.GreaterThan(0.1f), t.Name + " moved");
                Assert.That(NineMileCreekGroundMasks.Lots.Any(b => b.Contains(t.To.x, t.To.y, NineMileCreekMainStreetGround.ClearMetres)), Is.False,
                    t.Name + " is clear of every lot");
                string at = "{x: " + StPetersLayerRefresh.F(t.To.x) + ", y: " + StPetersLayerRefresh.F(t.To.y) + ",";
                Assert.That(SceneText.Contains("m_LocalPosition: " + at), Is.True, t.Name + " stands at " + t.To + " in the scene");
            }
        }
    }
}

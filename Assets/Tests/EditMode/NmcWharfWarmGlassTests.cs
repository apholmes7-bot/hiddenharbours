#if UNITY_EDITOR
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using Step = HiddenHarbours.App.Editor.NineMileCreekWharfWarmGlass;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The wharf's windows lit at night: step <c>29-wharf-warm-glass</c> stands the warm-glass kit's overlay over every
    /// wharf building that has glass, applied to the committed scene. Each pane lands on its day picture (same rect,
    /// pivot, pixels per metre, ground point), shows the day in the scene file, and is switched by a NightGlass.
    /// </summary>
    public class NmcWharfWarmGlassTests
    {
        // The wharf's buildings with glass on main: the eight sheds, the bait shed, the trap store, the cold store, the fish
        // market, the harbour office, the restaurant and the boat yard's shed.
        static readonly string[] Buildings =
        {
            "structure.nmc_bait_shed", "structure.nmc_cold_store", "structure.nmc_fish_market", "structure.nmc_harbourmaster",
            "structure.nmc_restaurant", "structure.nmc_shed_alma", "structure.nmc_shed_celeste", "structure.nmc_shed_dan",
            "structure.nmc_shed_hughie", "structure.nmc_shed_leo", "structure.nmc_shed_marie", "structure.nmc_shed_ross",
            "structure.nmc_shed_yvette", "structure.nmc_trap_store", "structure.nmc_yard_shed",
        };

        static string SceneText => File.ReadAllText(NineMileCreekLayerRefresh.ScenePath);

        [Test]
        public void TheCommittedScene_IsTheStepsPlan()
        {
            LayerPatch patch = Step.Plan(SceneText, out _, out _);
            Assert.That(patch.IsEmpty, Is.True, "the scene is not what the step writes:\n" + patch.Summary());
        }

        [Test]
        public void EveryWharfBuildingWithGlass_TakesItsOverlay_AndOnlyThose()
        {
            Step.GlassPlan plan = Step.PlanGlass(SceneYaml.Parse(SceneText));
            Assert.That(plan.Panes.Select(p => p.Building), Is.EqualTo(Buildings));
            // the kit's two building shells are not on the wharf (their art is not placed yet)
            Assert.That(plan.NotOnTheWharf, Is.EquivalentTo(new[] { "NmcFishPlant_exterior", "NmcCommunityHall_exterior" }));
            foreach (Step.Pane p in plan.Panes)
            {
                Assert.That(p.Glow.rect.size, Is.EqualTo(p.Day.rect.size), p.Building + ": the overlay's size");
                Assert.That((p.Glow.pivot - p.Day.pivot).magnitude, Is.LessThan(0.01f), p.Building + ": the overlay's ground point");
                Assert.That(p.Glow.pixelsPerUnit, Is.EqualTo(p.Day.pixelsPerUnit), p.Building + ": the overlay's pixels per metre");
                Assert.That(p.Glow.texture, Is.Not.SameAs(p.Day.texture), p.Building + ": the overlay is its own picture");
            }
        }

        [Test]
        public void EachPane_StandsOnItsBuilding_ShowsTheDayInTheFile_AndIsSwitchedByNightGlass()
        {
            SceneYaml scene = SceneYaml.Parse(SceneText);
            Doc root = scene.Docs.SingleOrDefault(d => d.ClassId == 1 && !d.Stripped && d.Field("m_Name") == Step.RootName
                && scene.TransformOf(d).FieldRef("m_Father") == 0);
            Assert.That(root, Is.Not.Null, "no " + Step.RootName + " root");
            var under = scene.SubtreeOf(root.FileId);
            foreach (Step.Pane p in Step.PlanGlass(scene).Panes)
            {
                Doc go = scene.Docs.Single(d => d.ClassId == 1 && under.Contains(d.FileId) && d.Field("m_Name") == p.GlassName);
                Doc tr = scene.TransformOf(go);
                Vector3 at = ParseVec3(tr.Field("m_LocalPosition"));
                Doc building = scene.Docs.Single(d => d.ClassId == 1 && !d.Stripped && d.Field("m_Name") == p.Building);
                Vector3 b = Vector3.zero;
                for (Doc t = scene.TransformOf(building); t != null; t = t.FieldRef("m_Father") == 0 ? null : scene.Require(t.FieldRef("m_Father"), "parent"))
                    b += ParseVec3(t.Field("m_LocalPosition"));
                Assert.That(((Vector2)at - (Vector2)b).magnitude, Is.LessThan(1e-4f), p.Building + ": the glass stands on the building");
                Doc sr = scene.Docs.Single(d => d.ClassId == 212 && d.FieldRef("m_GameObject") == go.FileId);
                Assert.That(sr.Field("m_Enabled"), Is.EqualTo("0"), p.Building + ": the scene file shows the day");
                Assert.That(sr.Field("m_SortingOrder"), Is.EqualTo(SceneLight.MaxSortingOrder.ToString()), p.Building + ": over the darkness");
                Assert.That(scene.Docs.Any(d => d.ClassId == 114 && d.FieldRef("m_GameObject") == go.FileId
                    && d.Text.Contains("_glass: {fileID: " + sr.FileId + "}")), Is.True, p.Building + ": no NightGlass drives it");
            }
        }
    }
}
#endif

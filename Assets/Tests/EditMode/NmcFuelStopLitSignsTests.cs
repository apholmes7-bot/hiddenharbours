#if UNITY_EDITOR
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using Step = HiddenHarbours.App.Editor.NineMileCreekFuelStopLitSigns;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The fuel stop's signs lit at night: step <c>30-fuel-stop-lit-signs</c> stands the kit's glow over every lit sign of
    /// the forecourt, applied to the committed scene. Each glow lands on its piece's day picture (same rect, pivot,
    /// pixels per metre, ground point), shows the day in the scene file, and is switched by a NightGlass.
    /// </summary>
    public class NmcFuelStopLitSignsTests
    {
        // The semi lane alone retains the original sheets. The outskirts layer owns the other signs.
        static readonly string[] Signs =
        {
            "canopy.fascia", "canopy.pumps", "iceBox.ice", "pylon.name", "pylon.open", "store.open", "store.sign",
            "truck.fascia", "truck.pumps",
        };

        static string SceneText => File.ReadAllText(NineMileCreekLayerRefresh.ScenePath);

        [Test]
        public void TheCommittedScene_IsTheStepsPlan()
        {
            LayerPatch patch = Step.Plan(SceneText, out _, out _);
            Assert.That(patch.IsEmpty, Is.True, "the scene is not what the step writes:\n" + patch.Summary());
        }

        [Test]
        public void EveryLitSignOfTheForecourt_TakesItsGlow_AndOnlyThose()
        {
            Step.SignPlan plan = Step.PlanSigns(SceneYaml.Parse(SceneText));
            Assert.That(plan.Signs.Select(s => s.Id), Is.EqualTo(Signs));
            Assert.That(plan.NotAtTheStation, Is.EquivalentTo(new[] { "canopy.fascia", "canopy.pumps", "iceBox.ice",
                "pylon.name", "pylon.open", "store.open", "store.sign" }));
            // the wharf's own ice box (a wharf row on the same kit) is not the station's and stays dark here
            Assert.That(plan.DrawnElsewhere, Is.EquivalentTo(new[] { "iceBox (1)" }));
            foreach (Step.Sign s in plan.Signs)
            {
                Assert.That(s.Glow.rect.size, Is.EqualTo(s.Day.rect.size), s.Id + ": the glow's size");
                Assert.That((s.Glow.pivot - s.Day.pivot).magnitude, Is.LessThan(0.01f), s.Id + ": the glow's ground point");
                Assert.That(s.Glow.pixelsPerUnit, Is.EqualTo(s.Day.pixelsPerUnit), s.Id + ": the glow's pixels per metre");
                Assert.That(s.Glow.texture, Is.Not.SameAs(s.Day.texture), s.Id + ": the glow is its own picture");
                Assert.That(s.PieceObject, Does.StartWith("station.nmc_"), s.Id + ": on a forecourt row");
            }
        }

        [Test]
        public void EachGlow_StandsOnItsPiece_ShowsTheDayInTheFile_AndIsSwitchedByNightGlass()
        {
            SceneYaml scene = SceneYaml.Parse(SceneText);
            Doc root = scene.Docs.SingleOrDefault(d => d.ClassId == 1 && !d.Stripped && d.Field("m_Name") == Step.RootName
                && scene.TransformOf(d).FieldRef("m_Father") == 0);
            Assert.That(root, Is.Not.Null, "no " + Step.RootName + " root");
            var under = scene.SubtreeOf(root.FileId);
            Assert.That(under.Count(id => scene.Get(id).ClassId == 1), Is.EqualTo(Signs.Length + 1), "the root and one object per sign");
            foreach (Step.Sign s in Step.PlanSigns(scene).Signs)
            {
                Doc go = scene.Docs.Single(d => d.ClassId == 1 && under.Contains(d.FileId) && d.Field("m_Name") == s.GlowName);
                Assert.That(s.GlowName, Does.Not.StartWith("station."), s.Id + ": a glow is not named for its piece");
                Vector3 at = ParseVec3(scene.TransformOf(go).Field("m_LocalPosition"));
                Doc piece = scene.Docs.Single(d => d.ClassId == 1 && !d.Stripped && d.Field("m_Name") == s.PieceObject);
                Vector3 b = Vector3.zero;
                for (Doc t = scene.TransformOf(piece); t != null; t = t.FieldRef("m_Father") == 0 ? null : scene.Require(t.FieldRef("m_Father"), "parent"))
                    b += ParseVec3(t.Field("m_LocalPosition"));
                Assert.That(((Vector2)at - (Vector2)b).magnitude, Is.LessThan(1e-4f), s.Id + ": the glow stands on its piece");
                Doc sr = scene.Docs.Single(d => d.ClassId == 212 && d.FieldRef("m_GameObject") == go.FileId);
                Assert.That(sr.Field("m_Enabled"), Is.EqualTo("0"), s.Id + ": the scene file shows the day");
                Assert.That(sr.Field("m_SortingOrder"), Is.EqualTo(SceneLight.MaxSortingOrder.ToString()), s.Id + ": over the darkness");
                Assert.That(scene.Docs.Any(d => d.ClassId == 114 && d.FieldRef("m_GameObject") == go.FileId
                    && d.Text.Contains("_glass: {fileID: " + sr.FileId + "}")), Is.True, s.Id + ": no NightGlass drives it");
            }
        }
    }
}
#endif

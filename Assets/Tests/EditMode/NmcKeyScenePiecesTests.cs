#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using NUnit.Framework;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using Step = HiddenHarbours.App.Editor.NineMileCreekKeyScenePieces;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The creek's key-scene pieces step (21): the committed scene is what the records ask for, the plan is the
    /// same twice, and every placed scene names the rows it stands up.</summary>
    public class NmcKeyScenePiecesTests
    {
        static string Text => File.ReadAllText(NineMileCreekLayerRefresh.ScenePath);

        [Test]
        public void TheCommittedScene_IsWhatTheRecordsAsk_ASecondPlanIsEmpty()
        {
            List<LayerPatch> patches = Step.Plan(Text, Step.PlanScenes(), out _);
            foreach (LayerPatch p in patches)
                Assert.That(p.IsEmpty, Is.True, "apply the key scene pieces step: " + p.Summary());
        }

        [Test]
        public void ThePlan_IsTheSameTwice()
        {
            string text = Text;
            string a = string.Join("\n", Step.Plan(text, Step.PlanScenes(), out string afterA).Select(p => p.ToYaml()));
            string b = string.Join("\n", Step.Plan(text, Step.PlanScenes(), out string afterB).Select(p => p.ToYaml()));
            Assert.That(b, Is.EqualTo(a));
            Assert.That(afterB, Is.EqualTo(afterA));
        }

        [Test]
        public void EveryPlacedScene_NamesItsRows_AndHasOneRootHoldingThem()
        {
            SceneYaml scene = SceneYaml.Parse(Text);
            foreach (Step.ScenePlan plan in Step.PlanScenes())
            {
                CollectionAssert.AreEquivalent(plan.Placed.Select(p => p.row.Id), plan.Scene.PlacementIds, plan.Scene.Id);
                Doc[] roots = scene.Docs.Where(d => d.ClassId == 1 && !d.Stripped && d.Field("m_Name") == plan.RootName).ToArray();
                Assert.That(roots.Length, Is.EqualTo(1), plan.RootName);
                HashSet<long> under = scene.SubtreeOf(roots[0].FileId);
                var names = new HashSet<string>(scene.Docs.Where(d => d.ClassId == 1 && under.Contains(d.FileId)).Select(d => d.Field("m_Name")));
                foreach (string id in plan.Scene.PlacementIds) Assert.That(names, Does.Contain(id), plan.Scene.Id);
            }
        }

        [Test]
        public void TheWharfAndTheFuelStop_AreNeverPlacedHere()
        {
            var ids = Step.PlacedScenes().Select(s => s.scene.Id).ToList();
            foreach (string own in Step.PlacedByTheirOwnSteps) Assert.That(ids, Has.No.Member(own));
        }

        [Test]
        public void RootNames_DropTheKeyscenePrefix()
        {
            Assert.That(Step.RootNameFor("keyscene.nmc_landing"), Is.EqualTo("NmcKeyScene_nmc_landing"));
        }
    }
}
#endif

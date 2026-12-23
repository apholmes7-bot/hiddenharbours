#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HiddenHarbours.App.Editor;
using NUnit.Framework;
using UnityEngine;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using K = HiddenHarbours.App.Editor.NineMileCreekKeyScenePieces;
using Step = HiddenHarbours.App.Editor.NineMileCreekMainStreet;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Step 31, the creek's main street: the committed scene and record are what it plans, a second plan is
    /// empty, it stands the rows it says (and none another step owns), and nothing it places is outside the record.</summary>
    public class NmcMainStreetTests
    {
        static string Text => File.ReadAllText(NineMileCreekLayerRefresh.ScenePath);

        [Test]
        public void TheCommittedScene_IsWhatTheStepPlans_ASecondPlanIsEmpty()
        {
            LayerPatch patch = Step.Plan(Text, Step.PlanStreet(), out string after);
            Assert.That(patch.IsEmpty, Is.True, "apply " + Step.Step + ": " + patch.Summary());
            Assert.That(Step.Plan(after, Step.PlanStreet(), out _).IsEmpty, Is.True);
        }

        [Test]
        public void ThePlan_IsTheSameTwice()
        {
            string text = Text;
            LayerPatch a = Step.Plan(text, Step.PlanStreet(), out string afterA);
            LayerPatch b = Step.Plan(text, Step.PlanStreet(), out string afterB);
            Assert.That(b.ToYaml(), Is.EqualTo(a.ToYaml()));
            Assert.That(afterB, Is.EqualTo(afterA));
        }

        [Test]
        public void TheRecord_IsPlaced_AndListsExactlyTheRowsThatStand()
        {
            K.ScenePlan plan = Step.PlanStreet();
            string record = File.ReadAllText(Step.RecordPath);
            Assert.That(Regex.IsMatch(record, @"(?m)^  Placed: 1\r?$"), Is.True, "the record is switched on");
            Assert.That(Step.RecordText(record, plan), Is.EqualTo(record), "the record is what the step writes");
            CollectionAssert.AreEquivalent(plan.Placed.Select(p => p.row.Id), Step.Record().PlacementIds);
        }

        [Test]
        public void ItStands44Rows_43FromTheTownBake_TheRestaurantFromItsDef_15WithLitGlass()
        {
            K.ScenePlan plan = Step.PlanStreet();
            Assert.That(plan.Placed.Count, Is.EqualTo(44));
            Assert.That(plan.Placed.Count(p => p.art.Route.EndsWith("nmcMainStreet.today.json")), Is.EqualTo(43));
            Assert.That(plan.Placed.Single(p => p.art.Route.EndsWith("SetPiece_nmc_restaurantBar.asset")).row.Id,
                Is.EqualTo("structure.nmc_restaurant_bar"));
            Assert.That(plan.Placed.Count(p => p.art.Glow != null), Is.EqualTo(15), "13 blocks, the chargers' sign, the restaurant");
            Assert.That(plan.Placed.Count(p => p.art.Night != null), Is.Zero, "lit glass is an overlay; nothing swaps its day picture out");
            Assert.That(plan.Placed.Select(p => p.row.Id).Intersect(Step.OwnedByOtherSteps), Is.Empty);
            Assert.That(plan.Placed.Where(p => p.row.Kind == "vehicle" || p.row.Id.StartsWith("vehicle.")), Is.Empty, "no vehicle stands as a picture");
            Assert.That(plan.Placed.Count + plan.Waiting.Count, Is.EqualTo(91));
        }

        [Test]
        public void NothingStandsOutsideTheRecord()
        {
            K.ScenePlan plan = Step.PlanStreet();
            Vector2[] all = plan.Scene.Pieces.Select(p => (Vector2)p.At).ToArray();
            Rect record = Rect.MinMaxRect(all.Min(p => p.x), all.Min(p => p.y), all.Max(p => p.x), all.Max(p => p.y));
            // the record's extent, as the placement audit reads it
            Assert.That(record.xMin, Is.EqualTo(-268f).Within(1f));
            Assert.That(record.xMax, Is.EqualTo(-124f).Within(1f));
            Assert.That(record.yMin, Is.EqualTo(229f).Within(1f));
            Assert.That(record.yMax, Is.EqualTo(277f).Within(1f));
            // The record holds ground points (a block's is its front wall's foot), so a block's back runs past the
            // extent: the gallery's back wall stands 2.8 m north of it, the east end's walls 6.4 m east. No wall
            // reaches further than one block's depth (WallReachMetres) past the record.
            const float WallReachMetres = 7f;
            Rect reach = Rect.MinMaxRect(record.xMin - WallReachMetres, record.yMin - WallReachMetres,
                record.xMax + WallReachMetres, record.yMax + WallReachMetres);
            foreach (var (row, art) in plan.Placed)
            {
                Assert.That(Inside(record, row.At), Is.True, row.Id + " stands outside the record");
                foreach (Vector2[] wall in art.Walls)
                    foreach (Vector2 p in wall)
                        Assert.That(Inside(reach, (Vector2)row.At + p), Is.True, row.Id + "'s wall reaches outside the record");
            }
        }

        // edges included, to a millimetre: a Rect keeps its max edges as position + size, which can round just short of
        // the record's own extreme rows
        const float EdgeMetres = 0.001f;
        static bool Inside(Rect r, Vector2 p) => p.x >= r.xMin - EdgeMetres && p.x <= r.xMax + EdgeMetres
                                                 && p.y >= r.yMin - EdgeMetres && p.y <= r.yMax + EdgeMetres;

        [Test]
        public void TheSceneHoldsOneRoot_NamingEveryRow()
        {
            SceneYaml scene = SceneYaml.Parse(Text);
            Doc[] roots = scene.Docs.Where(d => d.ClassId == 1 && !d.Stripped && d.Field("m_Name") == Step.RootName).ToArray();
            Assert.That(roots.Length, Is.EqualTo(1));
            var under = scene.SubtreeOf(roots[0].FileId);
            var names = scene.Docs.Where(d => d.ClassId == 1 && under.Contains(d.FileId)).Select(d => d.Field("m_Name")).ToList();
            foreach (string id in Step.Record().PlacementIds) Assert.That(names, Does.Contain(id));
            Assert.That(K.PlacedScenes().Select(s => s.scene.Id), Has.No.Member(Step.SceneId), "step 21 never writes the street's root");
        }
    }
}
#endif

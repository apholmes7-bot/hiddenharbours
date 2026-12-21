using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The St Peters landing's ladder and fender strings meet the water where its lobster boat does (step
    /// <see cref="StPetersLayerRefresh.FittingsWaterlineStep"/>): no rung or tyre behind her is drawn below her
    /// waterline, so none shows over the water or through her cut hull, at any tide and while she rises on the
    /// harbour's swell; every other hung fitting (the player's ladder and strings) still reaches the water.
    /// Read off the committed scene; no engine needed.
    /// </summary>
    public class StPetersWharfFittingsWaterlineTests
    {
        const string ScenesFolder = "Assets/_Project/Scenes";
        const string WaterlineType = "HiddenHarbours.Art.TidalFaceWaterline";
        /// <summary>A berthed hull's rise on the harbour's swell: half the sheltered band's 0.12 m peak to peak.</summary>
        const float RiseMetres = 0.06f;
        static readonly string[] Names = { "Fitting_ladder", "Fitting_tyre" };

        static SceneYaml Scene(string name) => SceneYaml.Parse(File.ReadAllText($"{ScenesFolder}/{name}.unity"));

        static float WorldX(SceneYaml scene, Doc go)
        {
            float x = 0f;
            for (Doc t = scene.TransformOf(go); t != null; t = scene.Get(t.FieldRef("m_Father")))
                x += ParseVec3(t.Field("m_LocalPosition")).x;
            return x;
        }

        static List<(Doc go, Doc face, float x)> HungFittings(SceneYaml scene)
        {
            var list = new List<(Doc, Doc, float)>();
            Doc root = scene.RootNamed(StPetersWharf.RootName);
            foreach (long id in scene.SubtreeOf(root.FileId))
            {
                Doc go = scene.Get(id);
                if (go == null || go.ClassId != 1 || !Names.Contains(go.Field("m_Name"))) continue;
                Doc face = scene.ComponentsOf(go).SingleOrDefault(c => c.IsScript(WaterlineType));
                if (face != null) list.Add((go, face, WorldX(scene, go)));
            }
            return list;
        }

        [Test]
        public void TheStep_IsApplied_AndTheStepsThatWriteTheFittingsAgree()
        {
            SceneYaml scene = Scene("StPeters");
            LayerPatch patch = PlanFittingsWaterline(scene);
            Assert.IsTrue(patch.IsEmpty, "the committed St Peters scene still needs: " + string.Join(", ", patch.Ops.Select(o => o.Kind + " " + o.Name)));
            Assert.AreEqual(StPetersWharf.RootName, patch.Root, "the step reaches only the St Peters wharf");
            Assert.IsTrue(LandingFenders(scene).IsEmpty, "the fender step writes the same datum");
        }

        [Test]
        public void TheFittingsBehindTheLobsterBoat_AreReadFromHerLine_TheRestFromTheDeck()
        {
            var berth = StPetersWharf.LandingBerth();
            float herDatum = (StPetersWharf.MooringFaceY - berth.position.y) / IsoGround.HeightScale
                             - StPetersWharf.FittingWaterlineHeaveAllowanceMetres;
            var fittings = HungFittings(Scene("StPeters"));
            Assert.That(fittings.Count(f => f.go.Field("m_Name") == "Fitting_ladder"), Is.EqualTo(2), "the landing's and the player's ladder");
            int behind = 0, clear = 0;
            foreach (var (go, face, x) in fittings)
            {
                float deck = ParseFloat(face.Field("_lipElevation"));
                bool behindHer = Mathf.Abs(x - berth.position.x) <= berth.halfLength;
                float expected = behindHer ? herDatum : deck;
                if (behindHer) behind++; else clear++;
                Assert.AreEqual(-expected, ParseVec3(face.Field("_heightDecode")).z, 1e-4f,
                    $"{go.Field("m_Name")}@{x:0.00}: read from {(behindHer ? "her line" : "the deck")}");
                Assert.That(deck, Is.GreaterThan(herDatum), $"{go.Field("m_Name")}@{x:0.00}: its lip keeps the deck's elevation");
            }
            Assert.That(behind, Is.GreaterThanOrEqualTo(3), "the landing ladder and the strings either side of it lie behind her");
            Assert.That(clear, Is.GreaterThanOrEqualTo(6), "the player's ladder and strings keep reaching the water");
        }

        [Test]
        public void NoRungOrTyre_IsDrawnBelowHerWaterline_AtAnyTide_AsSheRises()
        {
            var berth = StPetersWharf.LandingBerth();
            float lip = StPetersWharf.MooringFaceY;
            foreach (var (go, face, x) in HungFittings(Scene("StPeters")))
            {
                if (Mathf.Abs(x - berth.position.x) > berth.halfLength) continue;
                float datum = -ParseVec3(face.Field("_heightDecode")).z;
                for (float sea = -2.4f; sea <= 2.4f; sea += 0.05f)
                {
                    // TidalFace cuts where its height falls below the sea; that row, at the camera's height scale.
                    float cut = lip + (sea - datum) * IsoGround.HeightScale;
                    // Her picture rides the tide on her berth line, one row per metre of rise (HullTideRide); below
                    // that row her hull is under water. The fitting behind her must already be cut there.
                    float waterline = berth.position.y + (sea + RiseMetres) * IsoGround.HeightScale;
                    Assert.That(cut, Is.GreaterThanOrEqualTo(waterline - 1e-4f),
                        $"{go.Field("m_Name")}@{x:0.00} tide {sea:0.00}: drawn below her waterline");
                    Assert.That(cut, Is.LessThanOrEqualTo(lip), $"{go.Field("m_Name")}@{x:0.00} tide {sea:0.00}: cut above its own lip");
                }
            }
        }
    }
}

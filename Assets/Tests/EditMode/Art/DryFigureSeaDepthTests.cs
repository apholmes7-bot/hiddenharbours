using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using HiddenHarbours.Art;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// <b>A dry figure is not cut by the sea's depth</b> (<see cref="GameConfig.FigureDryIgnoresSeaDepth"/>,
    /// <see cref="CharacterFigureWaterline.IgnoresSeaDepth"/>). At a wharf edge at high water the displaced
    /// sea's lifted surface sat in front of a figure's boots in the figures' own depth, so the boots of a
    /// figure standing on the dry deck came and went with every wave. A figure the sea is not on, standing
    /// clear of the water, now draws in a figure pass of its own BEFORE the sea's depth is copied in, and the
    /// copy keeps off the texels it drew. Wading, swimming and treading figures, the hulls' riders, and the
    /// look with the pixel target OFF are exactly as before.
    /// </summary>
    public class DryFigureSeaDepthTests
    {
        private const string FacetShaderName = "HiddenHarbours/IsoFacet";
        private const string TargetShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursFigurePixelTarget.shader";
        private const string TargetPath = "Assets/_Project/Code/Art/IsoFacetFigureTarget.cs";
        private const string FigurePath = "Assets/_Project/Code/Art/IsoCharacterFigureRenderer.cs";
        private const string HullFeaturePath = "Assets/_Project/Code/Art/IsoFacetHullFeature.cs";

        private GameConfig _previous;
        private GameConfig _config;
        private Material _facet;

        [SetUp]
        public void SetUp()
        {
            _previous = GameServices.Config;
            _config = ScriptableObject.CreateInstance<GameConfig>();
            GameServices.Config = _config;
            Shader facet = Shader.Find(FacetShaderName);
            Assert.IsNotNull(facet, $"'{FacetShaderName}' is missing");
            _facet = new Material(facet) { hideFlags = HideFlags.HideAndDontSave };
            IsoFacetFigureTarget.ResetLive();
        }

        [TearDown]
        public void TearDown()
        {
            IsoFacetFigureTarget.ResetLive();
            GameServices.Config = _previous;
            if (_facet != null) Object.DestroyImmediate(_facet);
            if (_config != null) Object.DestroyImmediate(_config);
        }

        // ==================================================================== the gate (Core)

        [Test]
        public void TheGate_OnlyADryFigureClearOfTheWater_IgnoresTheSeaDepth()
        {
            const float clear = 0.1f;
            Assert.IsTrue(CharacterFigureWaterline.IgnoresSeaDepth(FigureWater.Dry, -1.2f, true, clear), "dry on the deck");
            Assert.IsTrue(CharacterFigureWaterline.IgnoresSeaDepth(FigureWater.Dry, -clear, true, clear), "exactly the clearance");
            Assert.IsFalse(CharacterFigureWaterline.IgnoresSeaDepth(FigureWater.Dry, -0.05f, true, clear),
                           "dry but closer to the water than the clearance: the sea's depth stays");
            Assert.IsFalse(CharacterFigureWaterline.IgnoresSeaDepth(FigureWater.Dry, 0.2f, true, clear), "water over his feet");
            foreach (FigureWater wet in new[] { FigureWater.Wade, FigureWater.Swim, FigureWater.Tread })
                Assert.IsFalse(CharacterFigureWaterline.IgnoresSeaDepth(wet, -1.2f, true, clear),
                               wet + " keeps the sea's depth, whatever the depth reads");
            Assert.IsFalse(CharacterFigureWaterline.IgnoresSeaDepth(FigureWater.Dry, -1.2f, false, clear), "the gate OFF");
            Assert.IsFalse(CharacterFigureWaterline.IgnoresSeaDepth(FigureWater.Dry, float.NaN, true, clear), "an unknown depth");
            Assert.IsTrue(CharacterFigureWaterline.IgnoresSeaDepth(FigureWater.Dry, float.NegativeInfinity, true, clear),
                          "no tide here (the on-foot depth's gate-off contract) is as dry as can be");
            Assert.IsTrue(CharacterFigureWaterline.IgnoresSeaDepth(FigureWater.Dry, -0.01f, true, -3f),
                          "a negative clearance reads as none");
            Assert.IsTrue(CharacterFigureWaterline.IgnoresSeaDepth(FigureWater.Dry, -0.01f, true, float.NaN),
                          "a NaN clearance reads as none");
            Assert.IsFalse(CharacterFigureWaterline.IgnoresSeaDepth(FigureWater.Dry, 0.01f, true, float.NaN),
                           "and still never with water over his feet");
        }

        [Test]
        public void TheGate_ShipsOn_WithItsClearance_InTheConfig()
        {
            var fresh = ScriptableObject.CreateInstance<GameConfig>();
            try
            {
                Assert.IsTrue(fresh.FigureDryIgnoresSeaDepth, "default ON");
                Assert.That(fresh.FigureDeckClearanceMetres, Is.GreaterThan(0f).And.LessThanOrEqualTo(0.5f),
                            "a few centimetres to a hand's breadth: clear of a wet step, never a deck's height");
            }
            finally { Object.DestroyImmediate(fresh); }
        }

        // ==================================================================== the deck height (Core)

        [Test]
        public void TheDeckHeight_IsHerHeightOverTheStillWater_OnlyWhenTheGateWouldPassHer()
        {
            const float clear = 0.1f, cap = 8f;
            Assert.AreEqual(3.28f, CharacterFigureWaterline.DeckStandingHeight(FigureWater.Dry, -3.28f, true, clear, cap), 1e-6f,
                            "dry on the pier head: her height over the still water");
            Assert.AreEqual(clear, CharacterFigureWaterline.DeckStandingHeight(FigureWater.Dry, -clear, true, clear, cap), 1e-6f,
                            "exactly the clearance");
            Assert.AreEqual(0f, CharacterFigureWaterline.DeckStandingHeight(FigureWater.Dry, -0.05f, true, clear, cap),
                            "closer to the water than the clearance: at the still water, as before");
            Assert.AreEqual(0f, CharacterFigureWaterline.DeckStandingHeight(FigureWater.Dry, 0.2f, true, clear, cap), "water over her feet");
            foreach (FigureWater wet in new[] { FigureWater.Wade, FigureWater.Swim, FigureWater.Tread })
                Assert.AreEqual(0f, CharacterFigureWaterline.DeckStandingHeight(wet, -3f, true, clear, cap), wet + " stays at the water");
            Assert.AreEqual(0f, CharacterFigureWaterline.DeckStandingHeight(FigureWater.Dry, -3f, false, clear, cap), "the gate OFF");
            Assert.AreEqual(0f, CharacterFigureWaterline.DeckStandingHeight(FigureWater.Dry, float.NaN, true, clear, cap), "an unknown depth");
            Assert.AreEqual(cap, CharacterFigureWaterline.DeckStandingHeight(FigureWater.Dry, float.NegativeInfinity, true, clear, cap),
                            "no tide here: the cap");
            Assert.AreEqual(cap, CharacterFigureWaterline.DeckStandingHeight(FigureWater.Dry, -40f, true, clear, cap), "the cap clamps");
            Assert.AreEqual(0f, CharacterFigureWaterline.DeckStandingHeight(FigureWater.Dry, -3f, true, clear, float.NaN), "a NaN cap reads as none");
            Assert.AreEqual(0f, CharacterFigureWaterline.DeckStandingHeight(FigureWater.Dry, -3f, true, clear, -1f), "a negative cap reads as none");
            Assert.AreEqual(0f, CharacterFigureWaterline.DeckStandingHeight(FigureWater.Dry, -3f, true, clear, float.PositiveInfinity),
                            "an infinite cap reads as none");
        }

        [Test]
        public void TheDeckHeight_ShipsOn_WithACap_InTheConfig()
        {
            var fresh = ScriptableObject.CreateInstance<GameConfig>();
            try
            {
                Assert.IsTrue(fresh.FigureDryStandsAtDeckHeight, "default ON");
                Assert.That(fresh.FigureDeckStandingMaxMetres, Is.GreaterThan(3.5f),
                            "above the St Peters pier head at low water");
            }
            finally { Object.DestroyImmediate(fresh); }
        }

        [Test]
        public void OnlyTheAshoreFigure_StandsAtItsDeckHeight_TheHullsRidersDoNot()
        {
            string src = File.ReadAllText(FigurePath, Encoding.UTF8).Replace("\r\n", "\n");
            StringAssert.Contains("private float DeckStandingHeight()", src);
            StringAssert.Contains("if (!IsAshore || _waterOn) return 0f;", src, "a rider or a figure with a waterline: at the water");
            StringAssert.Contains("if (config == null || !config.FigureDryStandsAtDeckHeight) return 0f;", src);
            StringAssert.Contains("framePosition.z = DisplacedWaterMath.HullDepthBias(p.y, stand, in frame)", src,
                                  "her heave in the hulls' depth is her deck height");
            StringAssert.Contains("+ DisplacedWaterMath.HullShearCompensation(p.y, 0f, shear.x, in frame);", src,
                                  "and her picture's shear is untouched");
            Assert.AreEqual(1, Regex.Matches(src, @"float stand = DeckStandingHeight\(\);").Count,
                            "one use: the ashore properties alone");
        }

        // ==================================================================== the queues (Art)

        [Test]
        public void TheThreeQueues_SplitTheWholeRange()
        {
            RenderQueueRange all = RenderQueueRange.all;
            Assert.AreEqual(all.lowerBound, IsoFacetFigureTarget.SceneQueue.lowerBound);
            Assert.AreEqual(IsoFacetFigureTarget.SceneQueue.upperBound + 1, IsoFacetFigureTarget.DryFigureQueue.lowerBound,
                            "the dry figures sit just above the scene list");
            Assert.AreEqual(IsoFacetFigureTarget.DryFigureRenderQueue, IsoFacetFigureTarget.DryFigureQueue.lowerBound);
            Assert.AreEqual(IsoFacetFigureTarget.DryFigureRenderQueue, IsoFacetFigureTarget.DryFigureQueue.upperBound);
            Assert.AreEqual(IsoFacetFigureTarget.DryFigureQueue.upperBound + 1, IsoFacetFigureTarget.FigureQueue.lowerBound,
                            "and the figures the sea is on just above them");
            Assert.AreEqual(all.upperBound, IsoFacetFigureTarget.FigureQueue.upperBound);
            Assert.AreEqual(IsoFacetFigureTarget.FigureRenderQueue, all.upperBound, "the figure queue is unchanged");
        }

        [Test]
        public void Sync_PutsADryFigureInTheDryQueue_AndEveryOtherFigureWhereItWas()
        {
            int own = _facet.shader.renderQueue;
            _config.FigurePixelTarget = true;

            IsoFacetFigureTarget.Sync(_facet, true, true);
            Assert.AreEqual(IsoFacetFigureTarget.DryFigureRenderQueue, _facet.renderQueue, "dry: the dry queue");
            Assert.IsTrue(IsoFacetFigureTarget.FiguresLive, "a dry figure lights the passes");
            Assert.IsTrue(IsoFacetFigureTarget.DryFiguresLive, "and the dry pass");

            IsoFacetFigureTarget.ResetLive();
            IsoFacetFigureTarget.Sync(_facet, true, false);
            Assert.AreEqual(IsoFacetFigureTarget.FigureRenderQueue, _facet.renderQueue, "wet: the figure queue, as before");
            Assert.IsTrue(IsoFacetFigureTarget.FiguresLive);
            Assert.IsFalse(IsoFacetFigureTarget.DryFiguresLive, "no dry figure: the dry pass is not recorded");

            IsoFacetFigureTarget.Sync(_facet, true);
            Assert.AreEqual(IsoFacetFigureTarget.FigureRenderQueue, _facet.renderQueue,
                            "the old two-argument hand-in (the held props) is the wet one");

            IsoFacetFigureTarget.ResetLive();
            IsoFacetFigureTarget.Sync(_facet, false, true);
            Assert.AreEqual(IsoFacetFigureTarget.DryFigureRenderQueue, _facet.renderQueue, "hidden: still the dry queue");
            Assert.IsFalse(IsoFacetFigureTarget.DryFiguresLive, "a hidden dry figure lights nothing");

            _config.FigurePixelTarget = false;
            IsoFacetFigureTarget.Sync(_facet, true, true);
            Assert.AreEqual(own, _facet.renderQueue, "OFF: back to the shader's own queue from the dry queue");
            Assert.IsFalse(IsoFacetFigureTarget.DryFiguresLive, "OFF lights nothing");
        }

        // ==================================================================== the passes

        [Test]
        public void TheDepthCopy_KeepsOffTheTexelsADryFigureDrew()
        {
            string src = File.ReadAllText(TargetShaderPath, Encoding.UTF8).Replace("\r\n", "\n");
            Match depth = Regex.Match(src, @"Name ""HHFigureTargetDepth""(.*?)HLSLPROGRAM", RegexOptions.Singleline);
            Assert.IsTrue(depth.Success, "the depth pass");
            string state = Regex.Replace(depth.Groups[1].Value, @"\s+", " ");
            StringAssert.Contains("Stencil { Ref 1 ReadMask 1 Comp NotEqual }", state,
                                  "the copy skips a figure's stencil; with no dry pass the stencil is 0 everywhere and it copies every texel, as before");
            StringAssert.Contains("ZTest Always", state);
            StringAssert.Contains("ZWrite On", state);
        }

        [Test]
        public void TheDryPass_IsRecordedBeforeTheDepthCopy_OnlyWhileADryFigureIsLive()
        {
            string src = File.ReadAllText(TargetPath, Encoding.UTF8).Replace("\r\n", "\n");
            int dry = src.IndexOf("\"HH Figure Target Dry Figures\"", System.StringComparison.Ordinal);
            int depth = src.IndexOf("\"HH Figure Target Depth\"", System.StringComparison.Ordinal);
            int facets = src.IndexOf("\"HH Figure Target Facets\"", System.StringComparison.Ordinal);
            Assert.That(dry > 0 && depth > dry && facets > depth, "dry figures, then the sea's depth, then the rest");
            StringAssert.Contains("bool dryLive = DryFiguresLive;", src);
            StringAssert.Contains("builder.SetRenderAttachmentDepth(lowDepth, dryLive ? AccessFlags.ReadWrite : AccessFlags.Write);", src,
                                  "with no dry figure the depth copy is recorded exactly as before");
            StringAssert.Contains("passData.Figures = StencilledList(graph, renderingData.cullResults, facets, FigureQueue,", src,
                                  "the facets pass still draws the figures the sea is on");
        }

        [Test]
        public void TheFullSizeDryPass_DrawsAheadOfTheSea_OnlyWhenTheTargetWillNotTakeThem()
        {
            string src = File.ReadAllText(HullFeaturePath, Encoding.UTF8).Replace("\r\n", "\n");
            int mrt = src.IndexOf("facet = MakeColorTarget(renderGraph, w, h, \"_HHFacetTex\");", System.StringComparison.Ordinal);
            int dry = src.IndexOf("\"HH Hull Dry Figures\"", System.StringComparison.Ordinal);
            int water = src.IndexOf("\"HH Displaced Water\"", System.StringComparison.Ordinal);
            int target = src.IndexOf("_figureTarget.Record(", System.StringComparison.Ordinal);
            int facets = src.IndexOf("\"HH Hull Facets\"", System.StringComparison.Ordinal);
            Assert.That(mrt > 0 && dry > mrt && water > dry && target > water && facets > target,
                        "the MRT, the full-size dry figures, the sea, the art-pixel target, then the facets");
            StringAssert.Contains("if (drawHulls && DrawWater && IsoFacetFigureTarget.DryFiguresLive &&\n" +
                                  "                    !_figureTarget.WillRecord(cameraData, w, h, ResolveMaterial))", src,
                                  "only with a dry figure live and the target not taking the figures (it draws them itself)");
            StringAssert.Contains("drawing, new FilteringSettings(IsoFacetFigureTarget.DryFigureQueue)));", src,
                                  "the dry figures' queue alone");

            string tgt = File.ReadAllText(TargetPath, Encoding.UTF8).Replace("\r\n", "\n");
            StringAssert.Contains("=> TryGate(cameraData, screenWidth, screenHeight, sharedResolve, out _);", tgt,
                                  "WillRecord is the very gate Record opens with");
            StringAssert.Contains("if (!TryGate(cameraData, screenWidth, screenHeight, sharedResolve, out FigurePixelPlan plan))", tgt);
        }

        [Test]
        public void OnlyAnAshoreFigure_IsEverDry_TheHullsRidersAreNot()
        {
            string src = File.ReadAllText(FigurePath, Encoding.UTF8).Replace("\r\n", "\n");
            StringAssert.Contains("private bool SeaDepthExempt()", src);
            StringAssert.Contains("if (!IsAshore || _waterOn) return false;", src,
                                  "a rider aboard a hull (drawn by the hull, occluded by it) and any figure with a waterline keep the sea's depth");
            Assert.AreEqual(2, Regex.Matches(src, @"IsoFacetFigureTarget\.Sync\(_facetMaterial, Visible, SeaDepthExempt\(\)\)").Count,
                            "both hand-ins (LateUpdate and the Visible setter) carry the gate");
        }
    }
}

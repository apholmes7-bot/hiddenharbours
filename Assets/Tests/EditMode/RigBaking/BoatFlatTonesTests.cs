using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// The owner's ruling of 2026-12-04: boats, buoys and what stands on their decks are drawn in
    /// FLAT STEPPED TONES, never the ordered dither between two ramp steps. The mesh fleet reads it
    /// from <see cref="HullMeshDef.FlatTones"/> / <see cref="HullPropMeshDef.FlatTones"/>; the baked
    /// buoy sheets read it from their rigs' own <c>FLAT_TONES</c>.
    /// </summary>
    public sealed class BoatFlatTonesTests
    {
        static HullMeshDef.Ramp Ramp(float weight) =>
            new HullMeshDef.Ramp { Colors = new[] { new Color32(1, 2, 3, 255), new Color32(4, 5, 6, 255) }, DitherWeight = weight };

        [TestCase(1f)]
        [TestCase(0.28f)]
        public void FlatHull_PacksTheFlatWeight_ForExteriorInteriorAndAnyScheme(float rigWeight)
        {
            var hull = ScriptableObject.CreateInstance<HullMeshDef>();
            var scheme = ScriptableObject.CreateInstance<HullPaintSchemeDef>();
            try
            {
                hull.Ramps = new[] { Ramp(rigWeight) };
                hull.InteriorRamps = new[] { Ramp(rigWeight) };
                hull.FlatTones = true;
                scheme.HullMeshId = hull.Id;
                scheme.Ramps = new[] { Ramp(rigWeight) };

                var plain = IsoFacetHullPresentationService.ToSetup(hull);
                var painted = IsoFacetHullPresentationService.ToSetup(hull, scheme);
                Assert.That(plain.RampDitherWeights, Is.EqualTo(new[] { IsoFacetRampMeta.FlatWeight }));
                Assert.That(plain.InteriorRampDitherWeights, Is.EqualTo(new[] { IsoFacetRampMeta.FlatWeight }));
                Assert.That(painted.RampDitherWeights, Is.EqualTo(new[] { IsoFacetRampMeta.FlatWeight }),
                    "a paint scheme recolours a hull; it must not bring the dither back");

                // The rig-tone setup is the comparison arm only: the rig's own weights, untouched.
                var rig = IsoFacetHullPresentationService.ToRigToneSetup(hull);
                Assert.That(rig.RampDitherWeights, Is.EqualTo(new[] { rigWeight }));
                Assert.That(rig.InteriorRampDitherWeights, Is.EqualTo(new[] { rigWeight }));
                Assert.That(rig.Ramps[0], Is.EqualTo(plain.Ramps[0]), "flat tones change the threshold, never the ramp");
                Assert.That(rig.RampOffsets, Is.EqualTo(plain.RampOffsets));
            }
            finally { Object.DestroyImmediate(hull); Object.DestroyImmediate(scheme); }
        }

        [Test]
        public void FlatFitting_PacksTheFlatWeight()
        {
            var part = ScriptableObject.CreateInstance<HullPropMeshDef>();
            try
            {
                part.Ramps = new[] { Ramp(1f) };
                Assert.That(IsoFacetHullPresentationService.ToPropSetup(part).RampDitherWeights, Is.EqualTo(new[] { 1f }));
                part.FlatTones = true;
                Assert.That(IsoFacetHullPresentationService.ToPropSetup(part).RampDitherWeights,
                            Is.EqualTo(new[] { IsoFacetRampMeta.FlatWeight }));
            }
            finally { Object.DestroyImmediate(part); }
        }

        [Test]
        public void FlatWeight_IsTheNearerStepRule()
        {
            // The shader and the reference rasteriser read weight 0 as the half-step threshold: a
            // pixel takes the nearer step whatever its Bayer cell says.
            foreach (float bay in Enumerable.Range(0, 16).Select(i => (i + 0.5f) / 16f))
                Assert.That(RigMeshReferenceRasterizer.DitherThreshold(bay, IsoFacetRampMeta.FlatWeight), Is.EqualTo(0.5));
        }

        [Test]
        public void EveryCommittedHullAndFitting_DrawsFlat()
        {
            // Boats only: road vehicles and wheels share HullMeshDef but are not under this ruling.
            string[] boats = { "Assets/_Project/Data/Boats" };
            var dithered = AssetDatabase.FindAssets("t:HullMeshDef", boats)
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => !AssetDatabase.LoadAssetAtPath<HullMeshDef>(p).FlatTones)
                .Concat(AssetDatabase.FindAssets("t:HullPropMeshDef", boats)
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => !AssetDatabase.LoadAssetAtPath<HullPropMeshDef>(p).FlatTones))
                .ToArray();
            Assert.That(AssetDatabase.FindAssets("t:HullMeshDef", boats).Length, Is.GreaterThan(0));
            Assert.That(dithered, Is.Empty,
                "every boat and every fitting draws in flat stepped tones (owner ruling 2026-12-04); " +
                "a new hull def must set FlatTones");
        }

        [TestCase("StbdNun", "s18")]
        [TestCase("PortCan", "s24")]
        public void NavBuoyRig_DrawsFlatByDefault_AndKeepsTheDitherAsTheAB(string type, string size)
        {
            using IRigScriptHost host = RigScriptHostFactory.Create();
            RigCatalog.InstallModule(host, RigCatalog.Get(NavBuoyKit.RigKey));
            int w = (int)host.EvaluateNumber($"NavBuoy.cell('{type}','{size}').W");
            int h = (int)host.EvaluateNumber($"NavBuoy.cell('{type}','{size}').H");
            byte[] flat = host.EvaluateBytes($"NavBuoy.render('{type}',1,{{size:'{size}'}})");
            byte[] dither = host.EvaluateBytes($"NavBuoy.render('{type}',1,{{size:'{size}',flat:false}})");
            // Not zero: a two-pixel facet corner can make the same 2×2 shape by geometry. The dither
            // makes it hundreds of times per cell, so the flat render must sit far below that.
            int flatCells = Checkerboards(flat, w, h), ditherCells = Checkerboards(dither, w, h);
            Assert.That(ditherCells, Is.GreaterThan(100), "the A/B arm still dithers");
            Assert.That(flatCells * 20, Is.LessThan(ditherCells),
                $"a flat-toned can or nun carries no dither ({flatCells} checker cells vs {ditherCells} dithered)");
            for (int i = 3; i < flat.Length; i += 4)
                Assert.That(flat[i] > 0, Is.EqualTo(dither[i] > 0), "flat tones never move the silhouette");
        }

        /// <summary>2×2 cells of the form a b / b a with a ≠ b, all opaque: the ordered dither's mark.</summary>
        static int Checkerboards(byte[] rgba, int w, int h)
        {
            int n = 0;
            uint At(int x, int y) { int i = (y * w + x) * 4; return rgba[i + 3] == 0 ? 0u : (uint)(rgba[i] | rgba[i + 1] << 8 | rgba[i + 2] << 16 | 0xFF000000); }
            for (int y = 0; y + 1 < h; y++)
                for (int x = 0; x + 1 < w; x++)
                {
                    uint a = At(x, y), b = At(x + 1, y), c = At(x, y + 1), d = At(x + 1, y + 1);
                    if (a != 0 && b != 0 && a == d && b == c && a != b) n++;
                }
            return n;
        }
    }
}

using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// <b>The flat sea's cut.</b> A laden hull on the flat face is hidden below her sink
    /// (<see cref="IsoFacetHullRenderer.FlatSeaCutPlane"/>), a plane in her own rig frame so the line keeps
    /// a fixed height under her deck. No cut is the zero vector, which the facet pass reads as "draw her
    /// whole", byte for byte.
    /// </summary>
    public class HullFlatSeaCutTests
    {
        [Test]
        public void NoCut_IsTheZeroVector_WhateverHerPose()
        {
            var go = new GameObject("FlatCutHull");
            try
            {
                var hull = go.AddComponent<IsoFacetHullRenderer>();
                hull.RollDegrees = 4f;
                hull.PitchDegrees = 2f;
                Assert.That(hull.FlatSeaCutPlane, Is.EqualTo(Vector4.zero));
                hull.FlatSeaCutMeters = -0.2f;
                Assert.That(hull.FlatSeaCutPlane, Is.EqualTo(Vector4.zero));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void ACut_IsHerSinkUpFromTheKeel_InHerOwnFrame_WhateverHerPose()
        {
            var go = new GameObject("FlatCutHull");
            try
            {
                var hull = go.AddComponent<IsoFacetHullRenderer>();
                hull.FlatSeaCutMeters = 0.3f;
                Assert.That(hull.FlatSeaCutPlane, Is.EqualTo(new Vector4(0f, 0f, 1f, 0.3f)));
                hull.PitchDegrees = 2f;
                hull.RollDegrees = -3f;
                Assert.That(hull.FlatSeaCutPlane, Is.EqualTo(new Vector4(0f, 0f, 1f, 0.3f)),
                            "trim and heel tilt the line with her, so it never climbs her aft sole");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [TestCase(1f)]
        [TestCase(0.4f)]    // under 0.5: an unnormalised normal fell below the shader's live gate
        [TestCase(0.1f)]
        [TestCase(2.5f)]
        public void AFittingsCut_IsAUnitPlane_AndTheSamePlane_WhateverItsScale(float scale)
        {
            var hullCut = new Vector4(0f, 0f, 1f, 0.35f);
            Matrix4x4 childToHull = Matrix4x4.TRS(new Vector3(0.4f, -1.2f, 0.6f),
                                                  Quaternion.Euler(12f, -30f, 70f), Vector3.one * scale);
            Vector4 cut = IsoFacetPropRenderer.CutInFrame(hullCut, childToHull);
            var n = new Vector3(cut.x, cut.y, cut.z);
            Assert.That(n.magnitude, Is.EqualTo(1f).Within(1e-5f), "the shader reads a unit normal as a live cut");

            // Every child point is on the same side of the restated plane as its hull-frame image is of hers.
            var rng = new System.Random(7);
            for (int i = 0; i < 64; i++)
            {
                var v = new Vector3((float)rng.NextDouble() * 4f - 2f, (float)rng.NextDouble() * 4f - 2f,
                                    (float)rng.NextDouble() * 4f - 2f);
                Vector3 p = childToHull.MultiplyPoint3x4(v);
                float hullSide = p.z - hullCut.w;
                float childSide = Vector3.Dot(n, v) - cut.w;
                // Normalised by 1/|Aᵀn| = 1/scale here, so the child's signed distance is the hull's over scale.
                Assert.That(childSide, Is.EqualTo(hullSide / scale).Within(1e-4f * Mathf.Max(1f, 1f / scale)));
            }
        }

        [Test]
        public void NoCut_OrADegenerateFrame_RestatesAsNoCut()
        {
            Assert.That(IsoFacetPropRenderer.CutInFrame(Vector4.zero, Matrix4x4.identity), Is.EqualTo(Vector4.zero));
            Assert.That(IsoFacetPropRenderer.CutInFrame(new Vector4(0f, 0f, 1f, 0.3f), Matrix4x4.Scale(Vector3.zero)),
                        Is.EqualTo(Vector4.zero));
        }

        [Test]
        public void TheCutsVariant_IsOnOnlyWhileACutIs()
        {
            var shader = Shader.Find("HiddenHarbours/IsoFacet");
            Assert.That(shader, Is.Not.Null);
            Assert.That(shader.keywordSpace.FindKeyword(IsoFacetShaderIds.FlatSeaCutKeyword).isValid, Is.True,
                        "the shader declares the flat-sea-cut keyword");
            var mat = new Material(shader);
            try
            {
                Assert.That(mat.IsKeywordEnabled(IsoFacetShaderIds.FlatSeaCutKeyword), Is.False,
                            "a new material runs the program without the cut");
                IsoFacetShaderIds.SetFlatSeaCut(mat, true);
                Assert.That(mat.IsKeywordEnabled(IsoFacetShaderIds.FlatSeaCutKeyword), Is.True);
                IsoFacetShaderIds.SetFlatSeaCut(mat, false);
                Assert.That(mat.IsKeywordEnabled(IsoFacetShaderIds.FlatSeaCutKeyword), Is.False);
                IsoFacetShaderIds.SetFlatSeaCut(null, true);   // null-safe
            }
            finally { Object.DestroyImmediate(mat); }
        }
    }
}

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
    }
}

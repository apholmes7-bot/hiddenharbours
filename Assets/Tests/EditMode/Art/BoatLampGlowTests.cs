using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// <b>A boat's lamps light the boat around them</b> (owner, 2026-12-15). The data half: the shipped glow
    /// look exists in Resources, gives every navigation lamp and the searchlight a short reach and a strength
    /// (and the cabin none: its windows are its own glow), cuts the light into flat bands, and the C# lamp cap
    /// is the shader's array size, so no lamp handed over is one the overlay cannot read.
    /// </summary>
    public class BoatLampGlowTests
    {
        [Test]
        public void TheGlowLook_IsShipped_AndLightsEveryLampThatBurnsOutside()
        {
            var look = Resources.Load<BoatLampGlowLook>(BoatLampGlowLook.ResourcePath);
            Assert.IsNotNull(look, "Resources/BoatLampGlowLook.asset is missing");
            Assert.IsTrue(look.Enabled);
            foreach (HullLampKind k in new[] { HullLampKind.PortSidelight, HullLampKind.StarboardSidelight,
                                               HullLampKind.SternLight, HullLampKind.Masthead, HullLampKind.AnchorLight,
                                               HullLampKind.RangeLight, HullLampKind.Spotlight })
            {
                BoatLampGlowLook.Glow g = look.For(k);
                Assert.Greater(g.ReachMetres, 0f, $"{k} lights nothing around it");
                Assert.LessOrEqual(g.ReachMetres, 4f, $"{k}: a glow on her, not a pool across the harbour");
                Assert.Greater(g.Strength, 0f, $"{k} has no strength");
            }
            Assert.AreEqual(0f, look.For(HullLampKind.CabinGlow).Strength, "the cabin's glow is its windows");
            Assert.GreaterOrEqual(look.Bands, 2, "flat stepped bands, more than one");
            Assert.Greater(look.LensRadiusMetres, 0f, "a lit lens must read as self-lit");
        }

        [Test]
        public void TheLampCap_IsTheOverlayShadersArraySize()
        {
            string path = Path.Combine(Application.dataPath, "_Project/Art/Shaders/HiddenHarboursIsoFacetOverlay.shader");
            Match m = Regex.Match(File.ReadAllText(path), @"#define\s+HH_BOAT_GLOW_MAX\s+(\d+)");
            Assert.IsTrue(m.Success, "the overlay shader no longer declares HH_BOAT_GLOW_MAX");
            Assert.AreEqual(BoatLampGlowSystem.MaxLamps, int.Parse(m.Groups[1].Value));
        }
    }
}

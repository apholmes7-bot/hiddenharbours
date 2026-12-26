using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The two settings for ground burnt out under overlapping lamps: one lamp's pool turned down, and a
    /// limit on what all the pools together may do. Both ship on.</summary>
    public class PoolHoldTests
    {
        const string Pit = "light.st_peters.fire_pit_square";

        [Test]
        public void ShippedProfile_HoldsStackedPools_AndTurnsOnlyTheFirePitDown()
        {
            var p = Resources.Load<LampShadowProfile>("LampShadowProfile");
            Assert.AreEqual(1.3f, p.PoolHoldAt, 1e-6f, "the chosen limit");
            Assert.AreEqual(1f, p.PoolHoldEase, 1e-6f);
            Assert.AreEqual(.25f, p.PoolShareOf(Pit), 1e-6f, "the hall's fire pit, a quarter of what was built");
            Assert.AreEqual(1f, p.PoolShareOf("any other lamp"));
        }

        /// <summary>The trim hangs on the lamp's name: renamed in the scene, the pit would burn at full again.</summary>
        [Test]
        public void TheFirePitTheTrimNames_StandsInStPeters()
        {
            string scene = Path.Combine(Application.dataPath, "_Project/Scenes/StPeters.unity");
            Assert.AreEqual(1, File.ReadLines(scene).Count(l => l.Trim() == "m_Name: " + Pit));
        }

        [Test]
        public void ATrim_TurnsDownOnlyTheLampItNames()
        {
            LampShadowProfile p = Object.Instantiate(Resources.Load<LampShadowProfile>("LampShadowProfile"));
            p.SetPoolShare(Pit, .5f);
            Assert.AreEqual(.5f, p.PoolShareOf(Pit));
            Assert.AreEqual(1f, p.PoolShareOf("light.st_peters.lantern_post_green"));
            Object.DestroyImmediate(p);
        }

        [Test]
        public void TheHold_BringsTheNightBackToFullDayAndNoFurther()
        {
            var night = new Color(.12f, .137f, .178f, 1f);
            Vector4 most = LightMath.PoolHold(night, 1f, linearFrame: true);
            Assert.AreEqual(1f, most.x * night.linear.r, 1e-4f);
            Assert.AreEqual(1f, most.y * night.linear.g, 1e-4f);
            Assert.AreEqual(1f, most.z * night.linear.b, 1e-4f);
            Assert.AreEqual(new Vector4(1f, 1f, 1f, 0f), LightMath.PoolHold(Color.white, .5f, true), "a pool never darkens");
        }

        [Test]
        public void TheShader_ReadsEveryPoolTheSystemHandsOver()
        {
            string text = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Art/Shaders/HiddenHarboursLampPool.shader"));
            StringAssert.Contains("#define HH_POOL_HOLD_MAX " + LampPoolSystem.MaxFaceLamps, text);
            StringAssert.Contains("if (_HHPoolHoldCount > 0.5 && !inRoom)", text, "off, the pool returns what it always did");
        }
    }
}

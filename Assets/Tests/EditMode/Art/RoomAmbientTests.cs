using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// <b>A lit room gets an even light of its own.</b> Between its pools a lit room carried the full outdoor
    /// tint: orange at dusk, near black at midnight. <see cref="LightMath.RoomAmbientFactor"/> is the multiply
    /// <see cref="RoomAmbient"/> lays over the room sheet just above the day/night overlay, so those pixels end
    /// up under the room's ambient instead: a share of the tint's hue taken out toward the room light, and a
    /// floor of brightness on dark nights. These pin the arithmetic and the shipped dials.
    /// </summary>
    public class RoomAmbientTests
    {
        private const float Eps = 1e-4f;
        private const float Share = 1f;
        private const float Floor = 0.22f;
        private const float MaxLift = 64f;

        // The 21:00 village tint (sRGB, as the global holds it), a deep-night tint and the room light.
        private static readonly Color DuskTint = new Color(0.69f, 0.37f, 0.32f, 1f);
        private static readonly Color NightTint = new Color(0.05f, 0.07f, 0.14f, 1f);
        private static readonly Color RoomLight = new Color(1f, 0.97f, 0.9f, 1f);

        private static Vector3 Lin(Color c) =>
            new Vector3(Mathf.GammaToLinearSpace(c.r), Mathf.GammaToLinearSpace(c.g), Mathf.GammaToLinearSpace(c.b));
        private static float Y(Vector3 c) => 0.2126f * c.x + 0.7152f * c.y + 0.0722f * c.z;
        private static Vector3 Mul(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);

        /// <summary>The linear ambient the room's pixels sit under: the tint times the factor.</summary>
        private static Vector3 Ambient(Color tint, float share, float floor, float lit = 1f) =>
            Mul(Lin(tint), LightMath.RoomAmbientFactor(tint, RoomLight, share, floor, MaxLift, lit, true));

        [Test]
        public void LampsOut_IsIdentity()
        {
            Assert.AreEqual(Vector3.one, LightMath.RoomAmbientFactor(DuskTint, RoomLight, Share, Floor, MaxLift, 0f, true),
                "an unlit room follows the outdoor grade exactly");
        }

        [Test]
        public void NoCycleRunning_IsIdentity()
        {
            Assert.AreEqual(Vector3.one, LightMath.RoomAmbientFactor(Color.black, RoomLight, Share, Floor, MaxLift, 1f, true),
                "a black (unset) tint gives nothing to divide by");
        }

        [Test]
        public void FullShare_TheAmbientHasTheRoomLightsHue()
        {
            Vector3 a = Ambient(DuskTint, 1f, 0f);
            Vector3 w = Lin(RoomLight);
            Assert.AreEqual(w.x / w.y, a.x / a.y, Eps, "red/green is the room light's");
            Assert.AreEqual(w.z / w.y, a.z / a.y, Eps, "blue/green is the room light's");
        }

        [Test]
        public void TheShare_TakesTheDuskRedOutInProportion()
        {
            Vector3 t = Lin(DuskTint);
            float outdoor = t.x / t.y;
            float half = Ambient(DuskTint, 0.5f, 0f).x / Ambient(DuskTint, 0.5f, 0f).y;
            float most = Ambient(DuskTint, Share, 0f).x / Ambient(DuskTint, Share, 0f).y;
            Assert.Less(half, outdoor, "a half share is less red than the evening");
            Assert.Less(most, half, "a bigger share is less red still");
        }

        [Test]
        public void ABrightEvening_KeepsItsBrightness()
        {
            var early = new Color(0.8f, 0.5f, 0.42f, 1f);   // an early dusk, brighter than the floor
            Assert.Greater(Y(Lin(early)), Floor, "the fixture tint is above the floor");
            Assert.AreEqual(Y(Lin(early)), Y(Ambient(early, Share, Floor)), Eps,
                "taking the hue out moves no luminance: the room is as bright as the evening, warmer-neutral");
        }

        [Test]
        public void ADarkNight_IsHeldAtTheFloor()
        {
            Assert.Less(Y(Lin(NightTint)), Floor, "the fixture tint is below the floor");
            Assert.AreEqual(Floor, Y(Ambient(NightTint, Share, Floor)), Eps, "the room never drops under its floor");
            Assert.AreEqual(Floor, Y(Ambient(NightTint, 0f, Floor)), Eps, "the floor holds whatever the share");
        }

        [Test]
        public void HalfLit_IsHalfwayInFactor()
        {
            Vector3 full = LightMath.RoomAmbientFactor(NightTint, RoomLight, Share, Floor, MaxLift, 1f, true);
            Vector3 half = LightMath.RoomAmbientFactor(NightTint, RoomLight, Share, Floor, MaxLift, 0.5f, true);
            Assert.AreEqual((1f + full.x) * 0.5f, half.x, Eps);
            Assert.AreEqual((1f + full.y) * 0.5f, half.y, Eps);
            Assert.AreEqual((1f + full.z) * 0.5f, half.z, Eps);
        }

        [Test]
        public void TheLiftIsCapped()
        {
            var red = new Color(0.4f, 0.0005f, 0.0005f, 1f);
            Vector3 f = LightMath.RoomAmbientFactor(red, RoomLight, 1f, Floor, MaxLift, 1f, true);
            Assert.LessOrEqual(f.x, MaxLift + Eps);
            Assert.LessOrEqual(f.y, MaxLift + Eps, "a channel the tint all but zeroes cannot be lifted without bound");
            Assert.LessOrEqual(f.z, MaxLift + Eps);
            Assert.Greater(f.y, 1f, "but it is still lifted");
        }

        [Test]
        public void GammaSpace_IsTheSameArithmeticOnTheRawChannels()
        {
            Vector3 f = LightMath.RoomAmbientFactor(DuskTint, RoomLight, 1f, 0f, MaxLift, 1f, false);
            var a = new Vector3(DuskTint.r * f.x, DuskTint.g * f.y, DuskTint.b * f.z);
            Assert.AreEqual(RoomLight.r / RoomLight.g, a.x / a.y, Eps);
        }

        [Test]
        public void AmbientTint_RoundTripsThroughTheColourSpace()
        {
            Color same = LightMath.RoomAmbientTint(DuskTint, Vector3.one, true);
            Assert.AreEqual(DuskTint.r, same.r, Eps);
            Assert.AreEqual(DuskTint.g, same.g, Eps);
            Assert.AreEqual(DuskTint.b, same.b, Eps);

            Vector3 f = LightMath.RoomAmbientFactor(NightTint, RoomLight, Share, Floor, MaxLift, 1f, true);
            Color room = LightMath.RoomAmbientTint(NightTint, f, true);
            Assert.AreEqual(Floor, Y(Lin(room)), 1e-3f, "the tint a lamp in the room reads is the room's ambient");
        }

        [Test]
        public void LitBy_NoLamps_IsZero()
        {
            var bounds = new Bounds(Vector3.zero, new Vector3(10f, 10f, 1f));
            Assert.AreEqual(0f, RoomAmbient.LitBy(bounds, new List<SceneLight>(), 0.05f, true));
            Assert.AreEqual(0f, RoomAmbient.LitBy(bounds, new List<SceneLight> { null }, 0.05f, true));
        }

        [Test]
        public void TryAmbientAt_NoLitRoom_LeavesTheOutdoorTint()
        {
            Assert.IsFalse(RoomAmbient.TryRoomAt(Vector2.zero, out _), "no room is lit in an empty edit scene");
        }

        [Test]
        public void ItSitsJustOverTheTintAndUnderTheSunShade()
        {
            Assert.AreEqual(SortingBands.WorldTint + 1, RoomAmbient.SortingOrder);
            Assert.Less(RoomAmbient.SortingOrder, SortingBands.SunShade);
        }

        [Test]
        public void Profile_DefaultsAndClamps()
        {
            var p = LampShadowProfile.CreateDefault();
            try
            {
                Assert.IsTrue(p.RoomLightEnabled);
                Assert.AreEqual(Share, p.RoomLightShare, Eps);
                Assert.AreEqual(Floor, p.RoomLightFloorLuminance, Eps);
                Assert.AreEqual(MaxLift, p.RoomLightMaxLift, Eps);
                Assert.AreEqual(RoomLight, p.RoomLightColour);
                p.RoomLightShare = 2f; Assert.AreEqual(1f, p.RoomLightShare);
                p.RoomLightFloorLuminance = -1f; Assert.AreEqual(0f, p.RoomLightFloorLuminance);
                p.RoomLightMaxLift = 0f; Assert.AreEqual(1f, p.RoomLightMaxLift);
                Assert.AreEqual(1f, p.RoomLightPoolMinGain, Eps);
                p.RoomLightMaskCutoff = 0f; Assert.AreEqual(0.01f, p.RoomLightMaskCutoff, Eps);
                p.RoomLightPoolMinGain = -1f; Assert.AreEqual(0f, p.RoomLightPoolMinGain);
            }
            finally { Object.DestroyImmediate(p); }
        }

        [Test]
        public void ShippedAsset_AgreesWithTheCode()
        {
            var shipped = Resources.Load<LampShadowProfile>("LampShadowProfile");
            Assert.IsNotNull(shipped, "Resources/LampShadowProfile.asset");
            var code = LampShadowProfile.CreateDefault();
            try
            {
                Assert.AreEqual(code.RoomLightEnabled, shipped.RoomLightEnabled);
                Assert.AreEqual(code.RoomLightShare, shipped.RoomLightShare, Eps);
                Assert.AreEqual(code.RoomLightFloorLuminance, shipped.RoomLightFloorLuminance, Eps);
                Assert.AreEqual(code.RoomLightMaxLift, shipped.RoomLightMaxLift, Eps);
                Assert.AreEqual(code.RoomLightMaskCutoff, shipped.RoomLightMaskCutoff, Eps);
                Assert.AreEqual(code.RoomLightColour, shipped.RoomLightColour);
                Assert.AreEqual(code.RoomLightPoolMinGain, shipped.RoomLightPoolMinGain, Eps);
            }
            finally { Object.DestroyImmediate(code); }
        }

        [Test]
        public void ARoomPool_NeverBurnsHotterThanItsOldPeak()
        {
            // Old pool: gain 2 on the tint (peak 3x tint). The room is 1.5x the tint: same peak at gain 1.
            Assert.AreEqual(1f, LightMath.RoomPoolGain(4f, 2f, 1.5f, 0.5f), Eps, "held to the old peak");
            Assert.AreEqual(0.5f, LightMath.RoomPoolGain(0.5f, 2f, 1.5f, 0.25f), Eps, "a gentler pool is untouched");
            // Midnight: the old pool was held by the cap (peak 9x tint), the room is 12x the tint, so the old
            // peak is under the room light itself; the patches keep the minimum gain over it.
            Assert.AreEqual(0.5f, LightMath.RoomPoolGain(2.7f, 8f, 12f, 0.5f), Eps, "patches still show");
            Assert.AreEqual(0.3f, LightMath.RoomPoolGain(0.3f, 8f, 12f, 0.5f), Eps, "the minimum never raises a pool");
            Assert.AreEqual(4f, LightMath.RoomPoolGain(4f, 2f, 0f, 0.5f), Eps, "no ratio, no hold");
        }

        [Test]
        public void AmbientRatio_IsTheRoomOverTheTint()
        {
            Assert.AreEqual(1f, LightMath.RoomAmbientRatio(DuskTint, DuskTint, true), Eps);
            Assert.AreEqual(1f, LightMath.RoomAmbientRatio(Color.black, DuskTint, true), Eps, "no tint, no ratio");
            Vector3 f = LightMath.RoomAmbientFactor(NightTint, RoomLight, Share, Floor, MaxLift, 1f, true);
            Color room = LightMath.RoomAmbientTint(NightTint, f, true);
            Assert.AreEqual(Floor / Y(Lin(NightTint)), LightMath.RoomAmbientRatio(NightTint, room, true), 1e-2f);
        }

        /// <summary>A pool that spills past the walls must not change outside them: the pool shader takes
        /// the room's numbers only inside the room's rectangle, and an empty rectangle means none.</summary>
        [Test]
        public void ThePoolUsesTheRoomOnlyInsideItsRectangle()
        {
            string shader = System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath,
                "_Project/Art/Shaders/HiddenHarboursLampPool.shader")).Replace("\r\n", "\n");
            StringAssert.Contains("bool inRoom = _PoolRoom.z > _PoolRoom.x", shader);
            StringAssert.Contains("all(i.worldXY >= _PoolRoom.xy) && all(i.worldXY <= _PoolRoom.zw)", shader);
            StringAssert.Contains("inRoom = SAMPLE_TEXTURE2D_LOD(_PoolRoomTex, sampler_PoolRoomTex, uv, 0).a >= _PoolRoomCutoff;", shader);
            StringAssert.Contains("float4 poolColor = inRoom ? _PoolRoomColor : _PoolColor;", shader);
            StringAssert.Contains("return half4(poolColor.rgb * gain, 0);", shader);
        }

        [Test]
        public void FigureOptionsDefaultToWarmFillAndFollowTheLampGate()
        {
            var profile = Resources.Load<LampShadowProfile>("LampShadowProfile");
            Assert.AreEqual(LampShadowProfile.FigureLook.WarmFill, profile.RoomFigures);
            var trial = Object.Instantiate(profile);
            try
            {
                trial.RoomFigures = LampShadowProfile.FigureLook.Now;
                Assert.AreEqual(Vector4.zero, RoomAmbient.FigureLight(trial, 1f));
                trial.RoomFigures = LampShadowProfile.FigureLook.RoomPools;
                Assert.AreEqual(new Vector4(0, 0, 0, 1), RoomAmbient.FigureLight(trial, 1f));
                trial.RoomFigures = LampShadowProfile.FigureLook.WarmFill;
                Vector4 fill = RoomAmbient.FigureLight(trial, 0.5f);
                Assert.AreEqual(0.5f, fill.w);
                Assert.Greater(fill.x, fill.y);
                Assert.Greater(fill.y, fill.z);
                Assert.Greater(fill.z, 0f);
                trial.RoomFigures = LampShadowProfile.FigureLook.Stage;
                Assert.AreEqual(fill, RoomAmbient.FigureLight(trial, 0.5f));
                Assert.AreEqual(Vector4.zero, RoomAmbient.FigureLight(trial, 0f));
                Assert.Greater(trial.StageLift.x, trial.StageLift.y);
                Assert.Greater(trial.StageLift.y, trial.StageLift.z);
            }
            finally { Object.DestroyImmediate(trial); }
        }

        [Test]
        public void TheShaderAndMaterialShip()
        {
            Assert.IsNotNull(Shader.Find("HiddenHarbours/RoomAmbient"), "the shader compiles and is found");
            var mat = Resources.Load<Material>("RoomAmbient");
            Assert.IsNotNull(mat, "Resources/RoomAmbient.mat keeps the shader in a build");
            Assert.AreEqual("HiddenHarbours/RoomAmbient", mat.shader.name);
        }
    }
}

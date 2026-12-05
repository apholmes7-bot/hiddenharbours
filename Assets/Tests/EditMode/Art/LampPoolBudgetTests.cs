using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// <b>A campground of fifty lamps, lit within the budget.</b> Measured 2026-12-04 in Nine Mile Creek at night:
    /// 233 registered lamps could pool, eight slots existed, the slots chose on SCALED time (so a paused clock never
    /// chose again: all eight were 200 m away at the wharf while the camera stood in the campground), and each pool
    /// divided by the sRGB tint (0.10) while the frame holds the linear one (0.01), so every pool hit the ceiling of 8
    /// and lifted dark grass to dark brown. These pin the fixes: the pool divides by the ambient the frame carries,
    /// the ceiling and the slot count are profile dials, only lamps whose pool reaches the view take a slot, nearest
    /// the camera first, and a pool fades over a hand-over instead of popping.
    /// </summary>
    public class LampPoolBudgetTests
    {
        private const float Eps = 1e-4f;
        private static readonly Color NightTint = new Color(0.087f, 0.102f, 0.151f, 1f);   // the creek at 23:00
        private static readonly int IdPoolColor = Shader.PropertyToID("_PoolColor");
        private static readonly int IdTint = Shader.PropertyToID("_DayNightTint");

        // ---- the maths ------------------------------------------------------------------------------

        [Test]
        public void FrameAmbient_InALinearProject_IsTheLinearisedTint()
        {
            float lin = LightMath.FrameAmbientLuminance(NightTint, true);
            float expected = 0.2126f * Mathf.GammaToLinearSpace(NightTint.r) + 0.7152f * Mathf.GammaToLinearSpace(NightTint.g)
                           + 0.0722f * Mathf.GammaToLinearSpace(NightTint.b);
            Assert.AreEqual(expected, lin, Eps);
            Assert.Less(lin, LightMath.Luminance(NightTint) * 0.15f,
                "at night the frame holds about a tenth of the sRGB number: the pool must divide by that");
        }

        [Test]
        public void FrameAmbient_InAGammaProject_IsTheOldNumber()
        {
            Assert.AreEqual(LightMath.Luminance(NightTint), LightMath.FrameAmbientLuminance(NightTint, false), Eps);
            Assert.AreEqual(0f, LightMath.FrameAmbientLuminance(Color.black, true), Eps);
        }

        [Test]
        public void HandOver_CrossesTheRangeInItsSeconds()
        {
            Assert.AreEqual(0.5f, LightMath.PoolHandOverStep(0f, true, 0.2f, 0.4f), Eps, "half the time, half the way in");
            Assert.AreEqual(1f, LightMath.PoolHandOverStep(0.5f, true, 1f, 0.4f), Eps, "never past full");
            Assert.AreEqual(0.75f, LightMath.PoolHandOverStep(1f, false, 0.1f, 0.4f), Eps, "and out at the same rate");
            Assert.AreEqual(0f, LightMath.PoolHandOverStep(0.1f, false, 1f, 0.4f), Eps, "never under zero");
            Assert.AreEqual(0.3f, LightMath.PoolHandOverStep(0.3f, true, 0f, 0.4f), Eps, "no time, no change");
        }

        [Test]
        public void HandOver_ZeroSecondsOrASnapStep_JumpsToTheTarget()
        {
            Assert.AreEqual(1f, LightMath.PoolHandOverStep(0f, true, 0.01f, 0f), Eps, "no hand-over = the old hard swap");
            Assert.AreEqual(0f, LightMath.PoolHandOverStep(1f, false, 0.01f, 0f), Eps);
            Assert.AreEqual(1f, LightMath.PoolHandOverStep(0f, true, -1f, 0.4f), Eps, "a fixture's snap");
        }

        [Test]
        public void PoolInView_CountsThePoolNotJustTheLamp()
        {
            var eye = new Vector2(0f, 0f);
            var half = new Vector2(8f, 4.5f);
            Assert.IsTrue(LightMath.PoolInView(new Vector2(3f, 2f), 2f, eye, half), "a lamp on screen");
            Assert.IsTrue(LightMath.PoolInView(new Vector2(9.5f, 0f), 2f, eye, half), "off screen, but its pool reaches in");
            Assert.IsFalse(LightMath.PoolInView(new Vector2(10.5f, 0f), 2f, eye, half), "its pool stops short of the view");
            Assert.IsFalse(LightMath.PoolInView(new Vector2(0f, 7f), 2f, eye, half), "the same rule vertically");
        }

        // ---- the dials ------------------------------------------------------------------------------

        [Test]
        public void Profile_CodeDefaults_AreTheOldBehaviour_AndClamp()
        {
            LampShadowProfile p = LampShadowProfile.CreateDefault();
            try
            {
                Assert.AreEqual(LightMath.MaxPoolGain, p.PoolMaxGain, Eps);
                Assert.IsFalse(p.PoolAmbientInFrameSpace);
                Assert.IsFalse(p.PoolsOnlyInView);
                Assert.AreEqual(0f, p.PoolHandOverSeconds, Eps);
                Assert.AreEqual(0f, p.PoolColourWhiteShare, Eps);
                p.PoolMaxGain = 0f; Assert.AreEqual(1f, p.PoolMaxGain, Eps);
                p.PoolHandOverSeconds = -1f; Assert.AreEqual(0f, p.PoolHandOverSeconds, Eps);
                p.PoolColourWhiteShare = 2f; Assert.AreEqual(1f, p.PoolColourWhiteShare, Eps);
            }
            finally { Object.DestroyImmediate(p); }
        }

        [Test]
        public void ShippedProfile_LightsACampgroundAtNight()
        {
            var shipped = Resources.Load<LampShadowProfile>("LampShadowProfile");
            Assert.IsNotNull(shipped);
            Assert.IsTrue(shipped.PoolAmbientInFrameSpace, "the pool divides by the ambient the frame carries");
            Assert.IsTrue(shipped.PoolsOnlyInView, "off-screen lamps take no slot");
            Assert.Greater(shipped.PoolHandOverSeconds, 0f, "a pool fades, it does not pop");
            Assert.GreaterOrEqual(shipped.MaxPools, 24, "the campground has 27 poolable lamps in one frame");
            Assert.LessOrEqual(shipped.MaxPools, LampPoolSystem.MaxFaceLamps, "every pool is one the hull overlay can read");
            Assert.Greater(shipped.PoolMaxGain, LightMath.MaxPoolGain, "at night the old ceiling of 8 lifted grass to brown");
            Assert.Greater(shipped.PoolColourWhiteShare, 0f);
            Assert.Less(shipped.PoolColourWhiteShare, 0.5f, "the ground light stays warm");
        }

        [Test]
        public void ShippedProfile_PoolEdgeFadesOverMostOfTheReach()
        {
            var shipped = Resources.Load<LampShadowProfile>("LampShadowProfile");
            Assert.GreaterOrEqual(shipped.PoolEdgeSoftness, 0.8f,
                "under a ceiling of 48 a short fade read as a hard scalloped rim between pools (the creek wharf, 2026-12-04)");
        }

        // ---- the flood head ---------------------------------------------------------------------------

        [Test]
        public void AFloodsGlow_IsItsHeadsOwnSize_NoCoreWhiten()
        {
            GlassLook look = GlassLook.Current;
            Assert.LessOrEqual(look.FloodBloomShare, 0.5f, "radius half the head width = a glow the head's own size");
            Assert.AreEqual(0f, look.FloodLens.Whiten, Eps, "a near-white flood pulled further to white was the white disc");
            Assert.AreEqual(0f, look.FloodLens.BodyWhiten, Eps);
            Assert.AreEqual(LightPresets.BloomForFitting(0.68f) * look.FloodBloomShare,
                            LightPresets.BloomFor(LightPresets.Kind.Floodlight, 0.68f), Eps);
            Assert.AreEqual(LightPresets.BloomForFitting(0.4f), LightPresets.BloomFor(LightPresets.Kind.Lightpost, 0.4f), Eps,
                "every other lamp keeps its whole bloom");
        }

        [Test]
        public void AStampedFlood_WearsTheHeadSizedGlow()
        {
            var go = new GameObject("floodHead") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var light = go.AddComponent<SceneLight>();
                float head = LightPresets.For(LightPresets.Kind.Floodlight).Range * GlassLook.Current.FloodBloomShare;
                LightPresets.Apply(light, LightPresets.Kind.Floodlight);
                Assert.AreEqual(head, light.Range, Eps, "the archetype head, scaled once");
                LightPresets.Apply(light, LightPresets.Kind.Floodlight);
                Assert.AreEqual(head, light.Range, Eps, "a second stamp does not shrink it again");
                LightPresets.ApplyFitting(light, LightPresets.Kind.Floodlight, 0.68f);
                Assert.AreEqual(LightPresets.BloomFor(LightPresets.Kind.Floodlight, 0.68f), light.Range, Eps);
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---- the slots ------------------------------------------------------------------------------

        private sealed class Rig : System.IDisposable
        {
            public readonly LampPoolSystem System;
            public readonly LampShadowProfile Profile;
            public readonly Camera Camera;
            public readonly List<SceneLight> Lamps = new List<SceneLight>();
            private readonly List<GameObject> _made = new List<GameObject>();
            private readonly Color _tintWas;

            public Rig(int maxPools, bool onlyInView)
            {
                _tintWas = Shader.GetGlobalColor(IdTint);
                Shader.SetGlobalColor(IdTint, NightTint);
                Profile = LampShadowProfile.CreateDefault();
                Profile.MaxPools = maxPools;
                Profile.PoolsOnlyInView = onlyInView;
                Profile.PoolAmbientInFrameSpace = true;
                Profile.PoolMaxGain = 48f;
                var sys = new GameObject("poolBudgetSystem") { hideFlags = HideFlags.HideAndDontSave };
                _made.Add(sys);
                System = sys.AddComponent<LampPoolSystem>();
                System.Profile = Profile;
                var cam = new GameObject("poolBudgetCamera") { hideFlags = HideFlags.HideAndDontSave };
                _made.Add(cam);
                Camera = cam.AddComponent<Camera>();
                Camera.enabled = false;
                Camera.orthographic = true;
                Camera.orthographicSize = 5f;
                Camera.aspect = 16f / 9f;
                cam.transform.position = new Vector3(5000f, 5000f, -10f);
            }

            public SceneLight Lamp(float dx, float dy, float intensity = 1.2f)
            {
                var go = new GameObject("budgetLamp_" + Lamps.Count) { hideFlags = HideFlags.HideAndDontSave };
                _made.Add(go);
                go.transform.position = new Vector3(5000f + dx, 5000f + dy, 0f);
                var l = go.AddComponent<SceneLight>();
                l.Intensity = intensity;
                l.LampHeightMeters = 2.6f;
                l.ReachMetres = 3.6f;
                LampShadowSystem.RegisterLight(l);
                Lamps.Add(l);
                return l;
            }

            public void Dispose()
            {
                foreach (SceneLight l in Lamps) LampShadowSystem.UnregisterLight(l);
                for (int i = _made.Count - 1; i >= 0; i--) if (_made[i] != null) Object.DestroyImmediate(_made[i]);
                Object.DestroyImmediate(Profile);
                Shader.SetGlobalColor(IdTint, _tintWas);
            }
        }

        [Test]
        public void OnlyLampsWhosePoolReachesTheView_TakeASlot_NearestFirst()
        {
            using var rig = new Rig(maxPools: 6, onlyInView: true);
            for (int i = 0; i < 10; i++) rig.Lamp(40f + i, 0f);          // well off screen, all of them
            SceneLight near = rig.Lamp(1f, 0f);
            SceneLight mid = rig.Lamp(-3f, 1f);
            SceneLight edge = rig.Lamp(10f, 0f);                         // off screen, pool reaches in
            rig.System.PublishFrame(rig.Camera, true);

            Assert.AreEqual(3, rig.System.ActivePoolCount, "the ten lamps far off screen took no slot though slots were free");
            Assert.AreSame(near, rig.System.SlotLight(0), "nearest the camera first");
            Assert.AreSame(mid, rig.System.SlotLight(1));
            Assert.AreSame(edge, rig.System.SlotLight(2));
        }

        [Test]
        public void WithoutTheViewRule_TheNearestWinWhereverTheyAre()
        {
            using var rig = new Rig(maxPools: 3, onlyInView: false);
            for (int i = 0; i < 5; i++) rig.Lamp(40f + i, 0f);
            rig.System.PublishFrame(rig.Camera, true);
            Assert.AreEqual(3, rig.System.ActivePoolCount, "the budget is the profile's");
            Assert.AreSame(rig.Lamps[0], rig.System.SlotLight(0));
        }

        [Test]
        public void AFiftyLampCampground_DrawsNoMoreThanTheBudget()
        {
            using var rig = new Rig(maxPools: 24, onlyInView: true);
            for (int i = 0; i < 54; i++) rig.Lamp((i % 9) * 1.6f - 7f, (i / 9) * 1.6f - 4f);
            rig.System.PublishFrame(rig.Camera, true);
            Assert.AreEqual(24, rig.System.ActivePoolCount);
            Assert.AreEqual(24, rig.System.PoolSize, "one quad per slot, built once");
        }

        [Test]
        public void ALampChosenAgain_KeepsItsQuad()
        {
            using var rig = new Rig(maxPools: 4, onlyInView: true);
            SceneLight a = rig.Lamp(1f, 0f);
            rig.Lamp(2f, 0f);
            rig.System.PublishFrame(rig.Camera, true);
            MeshRenderer quad = rig.System.SlotRenderer(0);
            SceneLight b = rig.Lamp(0.5f, 0f);                           // a nearer lamp arrives
            rig.System.PublishFrame(rig.Camera, true);
            Assert.AreSame(b, rig.System.SlotLight(0), "the newcomer is nearest");
            Assert.AreSame(a, rig.System.SlotLight(1));
            Assert.AreSame(quad, rig.System.SlotRenderer(1), "the old lamp's pool did not jump to another quad");
        }

        [Test]
        public void ThePoolDividesByTheFramesAmbient_UpToTheProfilesCeiling()
        {
            using var rig = new Rig(maxPools: 2, onlyInView: true);
            SceneLight lamp = rig.Lamp(0f, 0f, intensity: 1.24f);
            rig.System.PublishFrame(rig.Camera, true);
            var mpb = new MaterialPropertyBlock();
            rig.System.SlotRenderer(0).GetPropertyBlock(mpb);
            Assert.IsTrue(LampPoolSystem.PoolsLight(lamp, LightMath.Luminance(NightTint), true, out float gate));
            float ambient = LightMath.FrameAmbientLuminance(NightTint, QualitySettings.activeColorSpace == ColorSpace.Linear);
            float expected = LightMath.PoolBaseGain(rig.Profile.PoolStrength, 1.24f, gate, ambient, 48f);
            Assert.AreEqual(expected, mpb.GetColor(IdPoolColor).a, 1e-3f);
            Assert.Greater(expected, LightMath.MaxPoolGain, "the old ceiling no longer caps the night");
        }
    }
}

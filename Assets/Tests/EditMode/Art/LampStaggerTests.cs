using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// <b>The village lights up piece by piece</b> (the dusk stagger, <see cref="LightMath.StaggeredNightGate"/>):
    /// each fixed lamp and each room of a lit house takes its own turn inside the shared lamp band instead of every
    /// light coming on together. The turn is a pure hash of a stable key and the world seed: the same every run, on
    /// every machine; every light is off by day, full by the end of the band, and never dims as the evening darkens.
    /// </summary>
    public sealed class LampStaggerTests
    {
        // The two gates the village uses: a fitting's SceneLight defaults and the house glow's material.
        const float LampThreshold = 0.12f, LampSoftness = 0.35f;
        const float WindowThreshold = 0.35f, WindowSoftness = 0.3f;
        const int Keys = 400;

        DayNightProfile _profile;

        [SetUp]
        public void SetUp()
        {
            _profile = Resources.Load<DayNightProfile>("DayNightProfile");
            if (_profile == null) _profile = DayNightProfile.CreateDefault();
            LightMath.SetLampBand(_profile.LampsOffDarkness, _profile.LampsOnDarkness);
            LightMath.SetLampStagger(_profile.LampStaggerShare, _profile.LampStaggerFade, LightMath.StaggerSeedPhase(0));
        }

        [TearDown]
        public void TearDown()
        {
            LightMath.SetLampBand(0f, 0f);
            LightMath.SetLampStagger(0f, 0f, 0f);
        }

        float Tint(float hour) =>
            LightMath.Luminance(DayNightMath.DayNightTint(hour, _profile, 1f, 0f, 0f, 0f));

        float Gate(float hour, float keyPhase, bool window) =>
            LightMath.StaggeredNightGate(Tint(hour), window ? WindowThreshold : LampThreshold,
                                         window ? WindowSoftness : LampSoftness, keyPhase);

        [Test]
        public void TheKeyPhase_IsPinned_SoEveryMachineAgrees()
        {
            // An integer finaliser: these numbers are the same on every machine and every run.
            Assert.AreEqual(0f, LightMath.StaggerKeyPhase(0));
            Assert.AreEqual(5328424f / 16777216f, LightMath.StaggerKeyPhase(1));
            Assert.AreEqual(3950281f / 16777216f, LightMath.StaggerKeyPhase(12345));
            Assert.AreEqual(837663f / 16777216f, LightMath.StaggerKeyPhase(-7));
            for (int k = -50; k < 50; k++)
            {
                float p = LightMath.StaggerKeyPhase(k * 7919);
                Assert.That(p, Is.GreaterThanOrEqualTo(0f).And.LessThan(1f));
            }
        }

        [Test]
        public void SameSeedAndTime_GiveTheSameState()
        {
            for (int k = 0; k < Keys; k++)
            {
                float key = LightMath.StaggerKeyPhase(k * 104729);
                for (float h = 19.5f; h <= 22f; h += 1f / 12f)
                    Assert.AreEqual(Gate(h, key, false), Gate(h, key, false), $"key {k} at {h:0.00}");
            }
            // The window's phases are a pure function of where the building stands.
            var root = new Vector3(123.4375f, -56.25f, 0f);
            SpriteLightBinding.EmitStaggerPhases(root, out Vector4 lo1, out Vector4 hi1);
            SpriteLightBinding.EmitStaggerPhases(root, out Vector4 lo2, out Vector4 hi2);
            Assert.AreEqual(lo1, lo2);
            Assert.AreEqual(hi1, hi2);
            Assert.AreNotEqual(lo1.y, lo1.z, "two rooms of one house take their own turns");
        }

        [Test]
        public void TheWorldSeed_TurnsEveryPhase_Deterministically()
        {
            float a = LightMath.StaggerSeedPhase(1234), b = LightMath.StaggerSeedPhase(1234);
            Assert.AreEqual(a, b);
            Assert.AreNotEqual(a, LightMath.StaggerSeedPhase(1235), "another world lights its village in another order");
            float p = LightMath.StaggerPhase(0.75f, 0.5f);
            Assert.AreEqual(0.25f, p, 1e-6f);
        }

        [Test]
        public void EachLight_FadesUpMonotonically_AsTheEveningDarkens()
        {
            for (int k = 0; k < Keys; k++)
            {
                float key = LightMath.StaggerKeyPhase(k * 31337 + 17);
                foreach (bool window in new[] { false, true })
                {
                    float last = 0f;
                    for (float d = 0f; d <= 1f; d += 0.0025f)
                    {
                        float g = LightMath.StaggeredNightGate(1f - d, window ? WindowThreshold : LampThreshold,
                                                               window ? WindowSoftness : LampSoftness, key);
                        Assert.GreaterOrEqual(g + 1e-6f, last, $"key {k} at darkness {d:0.000}");
                        last = g;
                    }
                }
            }
        }

        [Test]
        public void EveryLight_IsOffBelowTheBand_FullAtItsEnd_AndItsOwnFadeIsShort()
        {
            float off = _profile.LampsOffDarkness, on = _profile.LampsOnDarkness, fade = _profile.LampStaggerFade;
            float minStart = 1f, maxStart = 0f;
            for (int k = 0; k < Keys; k++)
            {
                float key = LightMath.StaggerKeyPhase(k * 2654435 + 3);
                float phase = LightMath.StaggerPhase(key, LightMath.StaggerSeedOffset);
                Vector2 ramp = LightMath.StaggeredRamp(off, on, phase, _profile.LampStaggerShare, fade);
                Assert.That(ramp.x, Is.GreaterThanOrEqualTo(off - 1e-6f), "never on before the band");
                Assert.That(ramp.y, Is.LessThanOrEqualTo(on + 1e-5f), "always full by the band's end");
                Assert.AreEqual(Mathf.Min(fade, on - off), ramp.y - ramp.x, 1e-5f, "its own short fade");
                minStart = Mathf.Min(minStart, ramp.x);
                maxStart = Mathf.Max(maxStart, ramp.x);

                Assert.AreEqual(0f, LightMath.StaggeredNightGate(1f - off, LampThreshold, LampSoftness, key));
                Assert.AreEqual(1f, LightMath.StaggeredNightGate(1f - on, LampThreshold, LampSoftness, key));
            }
            float room = (on - off) - Mathf.Min(fade, on - off);
            Assert.Less(minStart - off, room * 0.05f, "some lights come on at the start of the band");
            Assert.Greater(maxStart - off, room * 0.95f, "and some only at its end: the onsets SPREAD");
        }

        [Test]
        public void AHouseGlowsRamp_EndsWithTheWindow_ALightDarkerThanTheWindowKeepsItsOwn()
        {
            float on = _profile.LampsOnDarkness;
            // The house glow's material ramp (0.35 + 0.3) ends past the window; staggered, it ends at the window.
            Assert.AreEqual(on, LightMath.StaggeredBandEnd(0.40f, 0.65f, on, 1f), 1e-6f);
            Assert.AreEqual(0.65f, LightMath.StaggeredBandEnd(0.40f, 0.65f, on, 0f), 1e-6f, "no stagger: untouched");
            Assert.AreEqual(0.9f, LightMath.StaggeredBandEnd(0.7f, 0.9f, on, 1f), 1e-6f, "a darker light keeps its ramp");
            for (int k = 0; k < Keys; k++)
            {
                float key = LightMath.StaggerKeyPhase(k * 977 + 5);
                Assert.AreEqual(1f, LightMath.StaggeredNightGate(1f - on, WindowThreshold, WindowSoftness, key),
                                $"window {k} full by the end of the window");
            }
        }

        [Test]
        public void NoStagger_IsTheSharedGateExactly()
        {
            LightMath.SetLampStagger(0f, _profile.LampStaggerFade, 0.3f);
            for (int k = 0; k < 50; k++)
            {
                float key = LightMath.StaggerKeyPhase(k);
                for (float d = 0f; d <= 1f; d += 0.01f)
                    Assert.AreEqual(LightMath.NightGate(1f - d, LampThreshold, LampSoftness),
                                    LightMath.StaggeredNightGate(1f - d, LampThreshold, LampSoftness, key), 1e-6f);
            }
        }

        [Test]
        public void WithTheShippedProfile_TheVillageLightsBetween2030And2120_AndIsDarkByDayEvenInAStorm()
        {
            // Clear, moonless (the earliest dark): every light's first glow and its full, by the clock.
            float firstOn = 24f, lastFull = 0f, firstOnLate = 0f;
            const float step = 1f / 120f;   // half a game minute
            for (int k = 0; k < Keys; k++)
            {
                float key = LightMath.StaggerKeyPhase(k * 7 + 1);
                foreach (bool window in new[] { false, true })
                {
                    float on = -1f, full = -1f;
                    for (float h = 18f; h <= 23.5f; h += step)
                    {
                        float g = Gate(h, key, window);
                        if (on < 0f && g > 0.02f) on = h;
                        if (full < 0f && g >= 0.999f) full = h;
                    }
                    Assert.Greater(on, 0f, $"key {k} comes on");
                    Assert.Greater(full, 0f, $"key {k} reaches full");
                    firstOn = Mathf.Min(firstOn, on);
                    firstOnLate = Mathf.Max(firstOnLate, on);
                    lastFull = Mathf.Max(lastFull, full);
                    Assert.AreEqual(0f, Gate(13f, key, window), "dark at 13:00");
                    float stormNoon = LightMath.Luminance(DayNightMath.DayNightTint(13f, _profile, 0f, 1f, 0f, 0f));
                    Assert.AreEqual(0f, LightMath.StaggeredNightGate(stormNoon, window ? WindowThreshold : LampThreshold,
                                                                     window ? WindowSoftness : LampSoftness, key),
                                    "dark at a fog-and-storm 13:00 (owner 11-14: no lamp glows at noon)");
                    Assert.AreEqual(0f, Gate(8f, key, window), "dark at 08:00");
                    Assert.AreEqual(1f, Gate(23.5f, key, window), "full at 23:30");
                    Assert.AreEqual(1f, Gate(2f, key, window), "full at 02:00");
                }
            }
            TestContext.WriteLine($"first glow {Clock(firstOn)}, last first glow {Clock(firstOnLate)}, last full {Clock(lastFull)}");
            for (float h = 20f; h <= 21.51f; h += 1f / 12f)
                TestContext.WriteLine($"{Clock(h)} darkness {1f - Tint(h):0.000}");
            // The first glow cannot come before the band's off point: at 20:20 a clear dusk is still LESS dark
            // than a stormy noon, and no lamp may glow at noon (owner 11-14). So the village starts about 20:35.
            Assert.That(firstOn, Is.InRange(20.5f, 20f + 40f / 60f), "the first lights come on about 20:35");
            Assert.That(firstOnLate, Is.GreaterThan(21f), "the last lights wait well into the dusk");
            Assert.That(lastFull, Is.LessThanOrEqualTo(21f + 20f / 60f), "and every light is full by about 21:18");
        }

        [Test]
        public void TheBuildingThatKeepsItsOwnHours_SaysSo()
        {
            var go = new GameObject("own hours");
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                var block = new MaterialPropertyBlock();
                EmitterSourceGains.Apply(sr, block, Vector4.one, Vector4.one);
                sr.GetPropertyBlock(block);
                Assert.AreEqual(1f, block.GetFloat(EmitterSourceGains.OwnHoursProperty));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void ASceneLight_StaggersOnlyWhenAFittingSaysSo()
        {
            var go = new GameObject("light.test.lamp");
            try
            {
                var light = go.AddComponent<SceneLight>();
                Assert.IsFalse(light.Staggers, "boat lamps, headlamps and signs keep the shared ramp");
                float d = 0.5f;
                Assert.AreEqual(LightMath.NightGateWithFallback(1f - d, light.GateThreshold, light.GateSoftness, true, 1f),
                                light.NightGateNow(1f - d, true));
                light.Staggers = true;
                Assert.AreEqual(LightMath.StaggeredNightGate(1f - d, light.GateThreshold, light.GateSoftness, light.StaggerKeyPhase),
                                light.NightGateNow(1f - d, true));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheShadersCarryTheSameStagger()
        {
            string response = System.IO.File.ReadAllText("Assets/_Project/Art/Shaders/Include/SpriteLightResponse.hlsl");
            string decor = System.IO.File.ReadAllText("Assets/_Project/Art/Shaders/Include/SpriteLitDecor.hlsl");
            string additive = System.IO.File.ReadAllText("Assets/_Project/Art/Shaders/HiddenHarboursAdditiveLight.shader");
            StringAssert.Contains("float fw = lerp(w, min(max(_HHLampStagger.y, 1e-4), w), saturate(_HHLampStagger.x));", response);
            StringAssert.Contains("float fw = lerp(w, min(max(_HHLampStagger.y, 1e-4), w), saturate(_HHLampStagger.x));", additive);
            StringAssert.Contains("float gate = SpriteLitDecorEmitGate(texel, e);", decor);
            foreach (string name in new[] { "HiddenHarbours/LitSprite", "HiddenHarbours/AdditiveLight" })
            {
                Shader shader = Shader.Find(name);
                if (shader == null) continue;
                Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(shader), $"{name} does not compile");
            }
        }

        static string Clock(float h)
        {
            int m = Mathf.RoundToInt(h * 60f);
            return $"{m / 60:00}:{m % 60:00}";
        }
    }
}

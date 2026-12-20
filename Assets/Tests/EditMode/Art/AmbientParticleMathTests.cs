using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// Headless guard for the PURE math behind the living-coast ambient particles (sea mist, chimney smoke,
    /// gulls, dust motes). No Unity scene needed — these are the deterministic spawn/drift/lifecycle/day-night
    /// curves the runtime shells call, so a regression in the feel-math (or a NaN at an edge) is caught in CI
    /// without opening Unity. Mirrors <c>GrassWindBridgeTests</c> / <c>FoamDensityLifecycleTests</c>.
    /// </summary>
    public class AmbientParticleMathTests
    {
        private const float Eps = 1e-4f;

        [Test]
        public void ShippedFlakeBudgetsFitBothPlatforms()
        {
            var s = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset").Snowfall;
            foreach (float density in new[] { s.FlurryDensity, s.SteadyDensity, 1 })
            {
                Assert.That(Mathf.RoundToInt(s.DesktopFlakes * density), Is.InRange(250, 500));
                Assert.That(Mathf.RoundToInt(s.MobileFlakes * density), Is.InRange(100, 200));
            }
            Assert.Less(s.SteadyRain, s.BlizzardRain);
            Assert.Less(s.BlowingWind, s.BlizzardWind);
        }

        [Test]
        public void SnowRequiresColdAndAStormNeedsBothWindAndPrecipitation()
        {
            var s = SnowfallSettings.Default;
            var cold = new DailySnow(1, false);
            var thaw = new DailySnow(0.38f, true);
            Assert.AreEqual(SnowKind.None, AmbientParticleMath.SnowMode(default, 1, 20, s));
            Assert.AreEqual(SnowKind.None, AmbientParticleMath.SnowMode(thaw, 1, 20, s));
            Assert.AreEqual(SnowKind.None, AmbientParticleMath.SnowMode(cold, 0, 0, s));
            Assert.AreEqual(SnowKind.Flurries, AmbientParticleMath.SnowMode(cold, 0.01f, 0, s));
            Assert.AreEqual(SnowKind.Steady, AmbientParticleMath.SnowMode(cold, 1, 0, s));
            Assert.AreEqual(SnowKind.Blowing, AmbientParticleMath.SnowMode(cold, 0, 20, s));
            Assert.AreEqual(SnowKind.Blizzard, AmbientParticleMath.SnowMode(cold, 1, 20, s));
            Assert.AreEqual(0.43f, AmbientParticleMath.LiquidRain(0.43f, default, s));
            Assert.AreEqual(0, AmbientParticleMath.LiquidRain(0.43f, cold, s));
            Assert.AreEqual(s.ThawRain, AmbientParticleMath.LiquidRain(0, thaw, s));
        }

        // ---- Hash01 (deterministic, no RNG — rule 5) -----------------------------------------------------

        [Test]
        public void Hash01_IsDeterministicAndInRange()
        {
            for (int i = 0; i < 64; i++)
            {
                float a = AmbientParticleMath.Hash01((uint)i);
                float b = AmbientParticleMath.Hash01((uint)i);
                Assert.AreEqual(a, b, "Same input must hash to the same value (determinism).");
                Assert.GreaterOrEqual(a, 0f);
                Assert.Less(a, 1f, "Hash must stay in [0,1).");
            }
        }

        [Test]
        public void Hash01_TwoArg_DecorrelatesBySalt()
        {
            // Different salts on the same index should (almost always) give different values.
            float a = AmbientParticleMath.Hash01(7, 11);
            float b = AmbientParticleMath.Hash01(7, 29);
            Assert.AreNotEqual(a, b, "Different salts must decorrelate per-particle dice.");
        }

        // ---- Life01 / LifeEnvelope -----------------------------------------------------------------------

        [Test]
        public void Life01_ClampsAndMapsLinearly()
        {
            Assert.AreEqual(0f, AmbientParticleMath.Life01(0f, 4f), Eps);
            Assert.AreEqual(0.5f, AmbientParticleMath.Life01(2f, 4f), Eps);
            Assert.AreEqual(1f, AmbientParticleMath.Life01(4f, 4f), Eps);
            Assert.AreEqual(1f, AmbientParticleMath.Life01(99f, 4f), Eps, "Past lifetime clamps to 1.");
            Assert.AreEqual(1f, AmbientParticleMath.Life01(1f, 0f), Eps, "Zero lifetime is treated as fully-aged.");
        }

        [Test]
        public void LifeEnvelope_ZeroAtBirthAndDeath_FullInMiddle()
        {
            Assert.AreEqual(0f, AmbientParticleMath.LifeEnvelope(0f, 0.3f, 0.3f), Eps, "Invisible exactly at birth.");
            Assert.AreEqual(0f, AmbientParticleMath.LifeEnvelope(1f, 0.3f, 0.3f), Eps, "Invisible exactly at death.");
            Assert.AreEqual(1f, AmbientParticleMath.LifeEnvelope(0.5f, 0.3f, 0.3f), Eps, "Full opacity mid-life.");
        }

        [Test]
        public void LifeEnvelope_StaysInUnitRange_NoNaN()
        {
            for (int i = 0; i <= 20; i++)
            {
                float t = i / 20f;
                float e = AmbientParticleMath.LifeEnvelope(t, 0.25f, 0.4f);
                Assert.IsFalse(float.IsNaN(e));
                Assert.GreaterOrEqual(e, -Eps);
                Assert.LessOrEqual(e, 1f + Eps);
            }
        }

        [Test]
        public void LifeEnvelope_ZeroFades_IsHardOnExceptEndpoints()
        {
            // No fade-in/out → opacity is 1 everywhere except the clamped endpoints (still 0 there).
            Assert.AreEqual(1f, AmbientParticleMath.LifeEnvelope(0.5f, 0f, 0f), Eps);
            Assert.AreEqual(1f, AmbientParticleMath.LifeEnvelope(0.01f, 0f, 0f), Eps);
        }

        // ---- Drift ---------------------------------------------------------------------------------------

        [Test]
        public void Drift_AddsOwnVelocityAndScaledWind()
        {
            Vector2 pos = new Vector2(1f, 2f);
            Vector2 own = new Vector2(0.1f, 0f);
            Vector2 wind = new Vector2(1f, 0f);     // shared 0..1 wind
            Vector2 p = AmbientParticleMath.Drift(pos, own, wind, windResponse: 2f, dt: 1f);
            // pos += (own + wind*2)*1 = (1,2) + (0.1+2, 0) = (3.1, 2)
            Assert.AreEqual(3.1f, p.x, Eps);
            Assert.AreEqual(2f, p.y, Eps);
        }

        [Test]
        public void Drift_ZeroDt_DoesNotMove()
        {
            Vector2 pos = new Vector2(5f, 5f);
            Vector2 p = AmbientParticleMath.Drift(pos, new Vector2(9f, 9f), new Vector2(9f, 9f), 9f, 0f);
            Assert.AreEqual(pos, p);
        }

        // ---- MistIntensity (fog + sea-state thicken; baseline floor) -------------------------------------
        // MistIntensity now reads the CONTINUOUS sea-state axis (EnvironmentSample.SeaState01); the axis
        // equals (int)state/7 at the enum band edges, so these values (0 = Glass, 1/7 = Calm, 1 = Storm)
        // pin exactly the outputs the old enum path produced — plus the mist now thickens smoothly.

        [Test]
        public void MistIntensity_ClearGlassyDay_IsBaseline()
        {
            float m = AmbientParticleMath.MistIntensity(1f, 0f, baseline: 0.2f, fogWeight: 1f, seaStateWeight: 1f);
            Assert.AreEqual(0.2f, m, Eps, "Clear, glassy → only the baseline shimmer.");
        }

        [Test]
        public void MistIntensity_ThickFog_RaisesMist()
        {
            float clear = AmbientParticleMath.MistIntensity(1f, 0f, 0.2f, 0.6f, 0.6f);
            float foggy = AmbientParticleMath.MistIntensity(0.0f, 0f, 0.2f, 0.6f, 0.6f);
            Assert.Greater(foggy, clear, "Low visibility must thicken the mist.");
            Assert.AreEqual(0.8f, foggy, Eps, "baseline 0.2 + fog(1.0)*0.6 = 0.8.");
        }

        [Test]
        public void MistIntensity_HighSeaState_RaisesMist()
        {
            float calm = AmbientParticleMath.MistIntensity(1f, 0f, 0.1f, 0.5f, 0.7f);
            float storm = AmbientParticleMath.MistIntensity(1f, 1f, 0.1f, 0.5f, 0.7f);
            Assert.Greater(storm, calm, "A rough sea must kick up more spray/mist.");
            Assert.AreEqual(0.8f, storm, Eps, "baseline 0.1 + seastate(1.0)*0.7 = 0.8.");
        }

        [Test]
        public void MistIntensity_ClampsToOne()
        {
            float m = AmbientParticleMath.MistIntensity(0f, 1f, 0.9f, 2f, 2f);
            Assert.AreEqual(1f, m, Eps, "Intensity saturates at 1.");
        }

        [Test]
        public void MistIntensity_MonotonicInFog()
        {
            float prev = -1f;
            for (int i = 0; i <= 10; i++)
            {
                float vis = 1f - i / 10f;   // visibility falls → fog rises
                float m = AmbientParticleMath.MistIntensity(vis, 1f / 7f, 0.1f, 0.8f, 0.4f);
                Assert.GreaterOrEqual(m + Eps, prev, "Mist must not decrease as fog thickens.");
                prev = m;
            }
        }

        [Test]
        public void MistIntensity_MonotonicAndContinuous_InTheSeaStateAxis()
        {
            // The de-quantization guard: mist thickens smoothly along the continuous axis — a fine axis step
            // can only move it a little (no 1/7-band jumps), and it never decreases as the sea builds.
            float prev = -1f;
            float maxJump = 0f;
            const int steps = 200;
            for (int i = 0; i <= steps; i++)
            {
                float sea01 = i / (float)steps;
                float m = AmbientParticleMath.MistIntensity(1f, sea01, 0.1f, 0.5f, 0.7f);
                Assert.GreaterOrEqual(m + Eps, prev, "Mist must not decrease as the sea-state axis rises.");
                if (prev >= 0f) maxJump = Mathf.Max(maxJump, m - prev);
                prev = m;
            }
            Assert.Less(maxJump, 0.05f, "mist thickens smoothly — no band-sized steps (the old 1/7 pop)");
        }

        // ---- DayNightBrightness / DayNightOpacity / MoonlightCatch ----------------------------------------

        [Test]
        public void DayNightBrightness_WhiteIsFull_BlackIsZero()
        {
            Assert.AreEqual(1f, AmbientParticleMath.DayNightBrightness(Color.white), Eps);
            Assert.AreEqual(0f, AmbientParticleMath.DayNightBrightness(Color.black), Eps);
        }

        [Test]
        public void DayNightOpacity_NoNightFade_AlwaysFull()
        {
            Assert.AreEqual(1f, AmbientParticleMath.DayNightOpacity(0f, nightFade: 0f), Eps, "nightFade 0 ignores the dark.");
            Assert.AreEqual(1f, AmbientParticleMath.DayNightOpacity(1f, nightFade: 0f), Eps);
        }

        [Test]
        public void DayNightOpacity_FullNightFade_TracksBrightness()
        {
            Assert.AreEqual(1f, AmbientParticleMath.DayNightOpacity(1f, nightFade: 1f), Eps, "Full day → full opacity.");
            Assert.AreEqual(0f, AmbientParticleMath.DayNightOpacity(0f, nightFade: 1f), Eps, "Full dark → gone (motes).");
            Assert.AreEqual(0.5f, AmbientParticleMath.DayNightOpacity(0.5f, nightFade: 1f), Eps);
        }

        [Test]
        public void MoonlightCatch_StrongestInDark_ZeroByDay()
        {
            Assert.AreEqual(0f, AmbientParticleMath.MoonlightCatch(1f, 0.2f), Eps, "By day there's no moon floor.");
            Assert.AreEqual(0.2f, AmbientParticleMath.MoonlightCatch(0f, 0.2f), Eps, "In full dark the floor is at max.");
            Assert.AreEqual(0.1f, AmbientParticleMath.MoonlightCatch(0.5f, 0.2f), Eps);
        }

        // ---- SmokePosition (rises + bends downwind, growing with age) -------------------------------------

        [Test]
        public void SmokePosition_NoWind_RisesStraight()
        {
            Vector2 origin = new Vector2(3f, 1f);
            Vector2 p = AmbientParticleMath.SmokePosition(origin, age: 2f, riseSpeed: 1.5f,
                wind: Vector2.zero, windResponse: 1f, swayAmp: 0f, swaySeed: 0f);
            Assert.AreEqual(origin.x, p.x, Eps, "No wind, no sway → no lateral drift.");
            Assert.AreEqual(origin.y + 3f, p.y, Eps, "Rises riseSpeed*age = 1.5*2 = 3.");
        }

        [Test]
        public void SmokePosition_BendsDownwind_MoreWithAge()
        {
            Vector2 origin = Vector2.zero;
            Vector2 wind = new Vector2(1f, 0f);     // blowing east
            Vector2 young = AmbientParticleMath.SmokePosition(origin, 1f, 1f, wind, 1f, 0f, 0f);
            Vector2 old = AmbientParticleMath.SmokePosition(origin, 3f, 1f, wind, 1f, 0f, 0f);
            Assert.Greater(young.x, 0f, "Wind bends the plume downwind.");
            Assert.Greater(old.x, young.x, "An older/higher puff has been carried further downwind (the column bends over).");
        }

        [Test]
        public void SmokePosition_BendGrowsQuadratically()
        {
            // bend = wind * windResponse * 0.5 * t^2 → at t=2 it's 4x the t=1 bend (with no sway).
            Vector2 wind = new Vector2(1f, 0f);
            float b1 = AmbientParticleMath.SmokePosition(Vector2.zero, 1f, 0f, wind, 1f, 0f, 0f).x;
            float b2 = AmbientParticleMath.SmokePosition(Vector2.zero, 2f, 0f, wind, 1f, 0f, 0f).x;
            Assert.AreEqual(0.5f, b1, Eps);
            Assert.AreEqual(2.0f, b2, Eps);
        }

        // ---- MoteBob -------------------------------------------------------------------------------------

        [Test]
        public void MoteBob_StaysWithinAmplitude()
        {
            for (int i = 0; i <= 40; i++)
            {
                float t = i * 0.25f;
                float b = AmbientParticleMath.MoteBob(t, bobAmp: 0.3f, seed: 0.4f, bobSpeed: 0.8f);
                Assert.LessOrEqual(Mathf.Abs(b), 0.3f + Eps, "Bob never exceeds its amplitude.");
            }
        }

        [Test]
        public void MoteBob_DifferentSeeds_Decorrelate()
        {
            // Seed 0 → sin(0) = 0; seed 0.25 → sin(π/2) = 1. Clearly different phases (no lockstep).
            float a = AmbientParticleMath.MoteBob(0f, 0.3f, 0.0f, 0.8f);
            float b = AmbientParticleMath.MoteBob(0f, 0.3f, 0.25f, 0.8f);
            Assert.AreEqual(0f, a, Eps, "Seed 0 starts at the bob centre.");
            Assert.AreEqual(0.3f, b, Eps, "Seed 0.25 starts at the bob crest — a clearly different phase.");
        }
    }
}

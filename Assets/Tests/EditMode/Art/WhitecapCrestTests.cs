using System.IO;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The caps on each wave's own crest (the open-sea audit, second pass: no cap could be seen at Moderate or in
    /// a storm). Arithmetic and source text only; whether the caps LOOK right is a plate and an eyeball.
    /// </summary>
    public class WhitecapCrestTests
    {
        const string WaterShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";
        const string WaterMatPath = "Assets/_Project/Art/Materials/Water.mat";
        const float Eps = 1e-6f;
        const float Soft = 0.02f;

        // the shipped dials (Water.mat)
        static readonly Vector4 Crest = new Vector4(1f, 0.7f, 0.38f, 1f);
        const float StormOnset = 0.4f;
        static readonly Vector4 Tear = new Vector4(0.8f, 0.7f, 0.5f, 0.35f);
        const float Span = 0.25f;

        // St Peters' winds over the 12 m/s full-roughness wind
        const float Breeze = 3.04f / 12f, Moderate = 5.7f / 12f, Storm = 11.9f / 12f;

        static float Cover(float hn, float primCos, float field, float roughness)
        {
            WhitecapCrestMath.Cap(hn, primCos, field, Soft, roughness, Crest, StormOnset, Tear, Span, out float c, out _);
            return c;
        }

        [Test]
        public void ABreeze_BreaksNoCap()
        {
            foreach (float field in new[] { 0.5f, 0.8f, 1f })
                Assert.AreEqual(0f, Cover(0.6f, 0f, field, Breeze), Eps, "a light breeze is below the first caps");
        }

        [Test]
        public void PastTheOnset_ACapIsWhole_NotAFractionTheSheetWouldEat()
        {
            // At Moderate the ramp has barely begun, yet a torn crest is drawn at full cover: the wind sets how
            // many caps tear through, never how faint they are.
            Assert.AreEqual(1f, Cover(1f, 0f, 1f, Moderate), 1e-4f);
        }

        [Test]
        public void AStorm_BreaksFarDownItsCrests_AModerateSeaOnlyAtTheTop()
        {
            Assert.AreEqual(0f, Cover(0.66f, 0f, 1f, Moderate), Eps, "Moderate: below the top of the crest");
            Assert.Greater(Cover(0.66f, 0f, 1f, Storm), 0.5f, "the storm: the same point breaks");
        }

        [Test]
        public void TheStorm_TearsMoreOfTheField_ThanModerate()
        {
            // a field value between the two thresholds breaks in the storm only
            float field = 0.75f;
            Assert.AreEqual(0f, Cover(1f, 0f, field, Moderate), Eps);
            Assert.Greater(Cover(1f, 0f, field, Storm), 0.9f);
        }

        [Test]
        public void ABrokenCrest_DropsBelowTheOnset_WhereTheNoiseIsHigh()
        {
            Assert.AreEqual(1f, WhitecapCrestMath.BreakCrest(1f, 0.9f, 0f), 0f, "depth 0: the crest exactly");
            Assert.AreEqual(1f, WhitecapCrestMath.BreakCrest(1f, 0.2f, 0.4f), 0f, "low noise: a run of caps");
            float broken = WhitecapCrestMath.BreakCrest(1f, 0.9f, 0.4f);
            Assert.AreEqual(0.6f, broken, 1e-6f);
            Assert.AreEqual(0f, Cover(broken, 0f, 1f, Moderate), Eps, "a gap at Moderate");
        }

        [Test]
        public void ATrough_CarriesNoFreshCap()
        {
            Assert.AreEqual(0f, Cover(0f, -1f, 1f, Storm), Eps, "at the mean level, on the front face");
        }

        [Test]
        public void TheAge_StaysInsideTheWhiteToBlueReach()
        {
            foreach (float pc in new[] { -1f, 0f, 0.5f, 1f })
            foreach (float hn in new[] { 0.05f, 0.2f, 0.6f })
            {
                WhitecapCrestMath.Cap(hn, pc, 0.95f, Soft, Storm, Crest, StormOnset, Tear, Span, out _, out float age);
                Assert.LessOrEqual(age, Tear.w + Eps, "an older cap walks past blue into the darker-than-water stop");
            }
        }

        [Test]
        public void AnOnsetAtZero_IsAGuardedEdge_NotADivideByZero()
        {
            WhitecapCrestMath.Cap(0f, 1f, 1f, Soft, Storm, Crest, StormOnset, Tear, Span, out float c, out float a);
            Assert.IsFalse(float.IsNaN(c) || float.IsNaN(a));
        }

        // a 40 m swell carrying most of the amplitude under two short steep trains, all fetched to a third
        static readonly float[] Amps = { 0.2f, 0.12f, 0.1f };
        static readonly float[] Fetch = { 0.33f, 0.33f, 0.33f };
        static readonly float[] K = { 2f * Mathf.PI / 40f, 2f * Mathf.PI / 8f, 2f * Mathf.PI / 10f };

        static float SteepCrest(float swellTheta, float shortTheta, out float face, out float local)
        {
            var th = new[] { swellTheta, shortTheta, shortTheta };
            WhitecapCrestMath.SteepCrest(Amps, Fetch, K, th, th, 0f, 3, out float crest, out face, out local);
            return crest;
        }

        [Test]
        public void TheCapsBreak_WhereTheSteepWavesCrest_NotWhereTheSwellDoes()
        {
            const float up = Mathf.PI / 2f, down = -Mathf.PI / 2f;
            float onShort = SteepCrest(down, up, out _, out _);
            float onSwell = SteepCrest(up, down, out _, out _);
            Assert.AreEqual(1f, onShort, 1e-5f, "the steepest train's crest, in the swell's trough");
            Assert.Less(onSwell, 0.5f, "the swell's crest under the short trains' troughs stays below an onset");
            Assert.AreEqual(1f, SteepCrest(up, up, out _, out _), 1e-5f, "every crest together");
        }

        [Test]
        public void TheCrest_IsMeasuredOnTheSeaHere_SoAFetchLimitedCoastStillBreaks()
        {
            SteepCrest(0f, Mathf.PI / 2f, out _, out float local);
            Assert.AreEqual((0.2f + 0.12f + 0.1f) * 0.33f, local, 1e-5f);
            Assert.AreEqual(1f, WhitecapCrestMath.LocalGate(local, 0.5f), 1e-6f, "a third of the storm sea breaks");
            // the fetch scales every weight alike, so the crest itself does not shrink with it
            var th = new[] { 0f, 1.2f, 1.2f };
            WhitecapCrestMath.SteepCrest(Amps, new[] { 1f, 1f, 1f }, K, th, th, 0f, 3, out float open, out _, out _);
            WhitecapCrestMath.SteepCrest(Amps, Fetch, K, th, th, 0f, 3, out float fetched, out _, out _);
            Assert.AreEqual(open, fetched, 1e-5f);
        }

        [Test]
        public void TheFace_IsTheSteepWaves_BehindTheirCrest()
        {
            SteepCrest(0f, 0f, out float behind, out _);
            Assert.AreEqual(1f, behind, 1e-5f, "cos 0 on every train: the back of the crest");
        }

        [Test]
        public void AShelteredCornersSmallWaves_StayUncapped()
        {
            Assert.AreEqual(0f, WhitecapCrestMath.LocalGate(0.04f, 0.5f), 1e-6f, "4 cm of sea under a 0.5 m onset");
            var th = new[] { 0f, 0f, 0f };
            WhitecapCrestMath.SteepCrest(Amps, Fetch, K, th, th, 0f, 0, out float none, out _, out float noSea);
            Assert.AreEqual(-1f, none, 0f, "no live train, no crest");
            Assert.AreEqual(0f, noSea, 0f);
        }

        [Test]
        public void WhereTheWavesTurnToTheShore_TheCapRidesTheTurnedCrest()
        {
            const float up = Mathf.PI / 2f, down = -Mathf.PI / 2f;
            var straight = new[] { down, down, down };
            var turnedTh = new[] { down, up, down };
            WhitecapCrestMath.SteepCrest(Amps, Fetch, K, straight, turnedTh, 1f, 3, out float full, out _, out _);
            Assert.AreEqual(1f, full, 1e-5f, "fully turned: the turned crest");
            WhitecapCrestMath.SteepCrest(Amps, Fetch, K, straight, turnedTh, 0f, 3, out float none, out _, out _);
            Assert.Less(none, 0f, "untouched: the straight trough");
        }

        [Test]
        public void TheShaderMirrorsTheTwin()
        {
            string src = File.ReadAllText(WaterShaderPath);
            StringAssert.Contains("#define CAP_ON_SPAN 0.1", src);
            StringAssert.Contains("#define CAP_LOCAL_LO 0.1", src);
            StringAssert.Contains("#define CAP_LOCAL_HI 0.2", src);
            StringAssert.Contains("#define CAP_BREAK_LO 0.3", src);
            StringAssert.Contains("#define CAP_BREAK_HI 0.7", src);
            StringAssert.Contains("ccCrest -= _CapCrestBreak.x * smoothstep(CAP_BREAK_LO, CAP_BREAK_HI,", src);
            StringAssert.Contains("float amplitude = max(trains[i].w, 0.0) * FetchFactorAt(fetch, i);", src);
            StringAssert.Contains("steepest = max(steepest, amplitude * trains[i].z * fs);", src);
            // the winner also hands out its travel (crestDir) for the crest lips (third pass); crest and face unchanged
            StringAssert.Contains("if (c > crest) { crest = c; faceCos = lerp(cos(theta), cos(thetaS), turned); crestDir = trains[j].xy; }", src);
            StringAssert.Contains("float c = lerp(sin(theta), sin(thetaS), turned) * (amplitude * k / steepest);", src);
            StringAssert.Contains("float thetaS = phis[j] - k * shoreMetres;", src);
            StringAssert.Contains("CapOnCrest(saturate(ccCrest), ccFace,", src);
            StringAssert.Contains("float fresh = torn * up * (1.0 - behind * up) * on;", src);
            StringAssert.Contains("float up = saturate((hn - onset) / max(_CapCrestSpan, 1e-3));", src);
            StringAssert.Contains("float onset = saturate(lerp(_CapCrest.y, _CapCrestStorm, sea));", src);
            StringAssert.Contains("smoothstep(onset * 0.5, max(onset, onset * 0.5 + 1e-3), hn)", src);
            StringAssert.Contains("[branch] if (_CapCrest.x > 0.0)", src, "share 0 skips the caps: bit-exact");
            StringAssert.Contains("lifecyclePart = lerp(lifecyclePart, ccCover, saturate(_CapCrest.x));", src,
                "at full share the crest caps REPLACE the envelope lifecycle");
        }

        // 3 m/s with the game's own gusts: 1.2 m/s and 10 degrees either way, a minute from gust to gust
        sealed class GustyWind : HiddenHarbours.Core.IWaveWindSource
        {
            public HiddenHarbours.Core.WaveWindSample WaveWindAt(double t)
            {
                float g = Mathf.Sin((float)(t / 60.0 % 1.0) * 2f * Mathf.PI), a = (45f + 10f * g) * Mathf.Deg2Rad;
                return new HiddenHarbours.Core.WaveWindSample(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (3f + 1.2f * g), 0.36f);
            }
        }

        static Vector4 LifeDial()
            => UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(WaterMatPath).GetVector("_CapLife");

        [Test]
        public void ACap_StaysBehindItsCrest_AndNeverSteps()
        {
            // the breeze's steepest wave, 8.2 m long: 2.29 s from crest to crest; caps break above 0.4 of it
            const float period = 2.29f, onset = 0.4f;
            float hold = WhitecapCrestMath.CrestHold(Breeze, new Vector4(1f, 0.4f, 0.2f, 0.9f), LifeDial());
            float stays = 0f, bare = 0f, last = 1f, step = 0f;
            for (int i = 1; i <= 2290; i++)
            {
                float a = 2f * Mathf.PI * i / 2290f;            // the phase since the crest
                float v = WhitecapCrestMath.HeldCrest(Mathf.Cos(a), Mathf.Sin(a), hold, out _);
                step = Mathf.Max(step, Mathf.Abs(v - last));
                last = v;
                if (a < Mathf.PI * 1.5f && v > onset) stays = i / 2290f * period;
                if (a < Mathf.PI && Mathf.Cos(a) > onset) bare = i / 2290f * period;
            }
            Assert.Less(bare, 0.45f, "with the crest alone the foam is gone in under half a second");
            Assert.Greater(stays, 1f, "the foam a crest leaves stays at least a second");
            Assert.Less(step, 0.01f, "it falls and meets the next crest without a step");
            Assert.AreEqual(0f, WhitecapCrestMath.CrestHold(1f, new Vector4(1f, 0.4f, 0.2f, 0.9f), LifeDial()), 1e-6f,
                "a full storm keeps its own count");
            Assert.AreEqual(0.3f, WhitecapCrestMath.HeldCrest(0.3f, 0.95f, 0f, out _), 0f, "hold 0 is the crest itself");
        }

        [Test]
        public void ACap_KeepsItsTear_WhenAnotherWaveStandsHigher_AndBreaksUpAsItSinks()
        {
            Vector4 life = LifeDial();
            Assert.AreEqual(1f, life.x, 0f, "every lip torn along one line");
            // the one line is slot 0's travel. The field is laid from the world's origin, about 200 m off, so a tenth
            // of a degree a second already slides every cap a third of a metre a second: gusts may not turn it.
            var field = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.GameConfig>(
                "Assets/_Project/Data/Config/GameConfig.asset").WaveField;
            var gusts = new GustyWind();
            float tearTurns = 0f, shortWaveTurns = 0f;
            for (int s = 0; s < 60; s++)
            {
                var now = HiddenHarbours.Core.WaveMemory.TrainsAt(gusts, 3600.0 + s, in field);
                var next = HiddenHarbours.Core.WaveMemory.TrainsAt(gusts, 3601.0 + s, in field);
                tearTurns = Mathf.Max(tearTurns, Vector2.Angle(now[0].Direction, next[0].Direction));
                shortWaveTurns = Mathf.Max(shortWaveTurns, Vector2.Angle(now[5].Direction, next[5].Direction));
            }
            Assert.Less(tearTurns, 0.1f, "degrees a second: the tear line rides out the gusts");
            Assert.Greater(shortWaveTurns, 0.3f, "the short waves' own line does not");
            // the tear closes in as the lip sinks, so its edge cells go first and its thickest last
            Assert.Greater(WhitecapCrestMath.LifeField(0.8f, 1f, 0f, life), WhitecapCrestMath.LifeField(0.8f, 0.2f, 0f, life) + 0.05f);

            string src = File.ReadAllText(WaterShaderPath);
            StringAssert.Contains("_CapLife               (\"Cap life (x one tear line, y slower fall, z break-up, w growth)\", Vector) = (0, 0, 0, 0)", src);
            StringAssert.Contains("float since = cosHere >= 0.0 ? 1.0 - sinHere : 3.0 + sinHere;", src);
            StringAssert.Contains("float held = (1.0 - (1.0 - hold) * since) * (amplitude * k / steepest);", src);
            StringAssert.Contains("if (held > crest) { crest = held; faceCos = max(cosHere, saturate(since)); crestDir = trains[j].xy; }", src);
            StringAssert.Contains("crestDir = lerp(crestDir, trains[0].xy, saturate(_CapLife.x));", src);
            StringAssert.Contains("f += (_CapLife.w - _CapLife.z * (1.0 - up)) * (1.0 - sea);", src);
        }

        [Test]
        public void TheMaterialCarriesTheDialsTheseTestsRead()
        {
            string mat = File.ReadAllText(WaterMatPath);
            StringAssert.Contains("- _CapCrest: {r: 1, g: 0.4, b: 0.2, a: 0.9}", mat);
            StringAssert.Contains("- _CapCrestStorm: 0.4", mat);
            StringAssert.Contains("- _CapTear: {r: 0.8, g: 0.7, b: 0.5, a: 0.35}", mat);
            StringAssert.Contains("- _CapCrestBreak: {r: 0.4, g: 6, b: 0, a: 0}", mat);
            StringAssert.Contains("- _CapCrestSpan: 0.25", mat);
        }
    }
}

using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// A boat under motor at harbour speed (about 0.5 to 2 m/s) leaves a wake: her V's crest and her stern's
    /// trail are raised there (HullWaveSettings.MotorVSlowCrestMetres, MotorVSlowTrail), rising smoothly into the
    /// wake she always laid at speed, and falling to nothing as she stops. A rowed hull is not touched.
    /// </summary>
    public class SlowBoatWakeTests
    {
        static HullWaveSettings S => HullWaveSettings.Default;

        const float LobsterLength = 12f;
        const float WakeKnee = 3f;   // FoamInjector's shipped _wakeSpeedKnee (linear wake shape)

        static readonly float[] Speeds = { 0f, 0.2f, 0.3f, 0.35f, 0.5f, 0.75f, 1f, 1.25f, 1.5f, 1.75f, 2f, 2.5f, 3f, 4f, 6f, 8f };

        [Test]
        public void HerCrestIsZeroAtRestAndAtTheOnset()
        {
            Assert.AreEqual(0f, HullWaveMath.MotorCrestHeight(0f, LobsterLength, S));
            Assert.AreEqual(0f, HullWaveMath.MotorCrestHeight(S.MinSpeed, LobsterLength, S));
        }

        [TestCase(0.5f)]
        [TestCase(1f)]
        [TestCase(2f)]
        public void AtHarbourSpeedHerCrestReads(float speed)
        {
            float was = HullWaveMath.CrestHeight(speed, LobsterLength, HullWaveMath.ForMotor(S));
            float now = HullWaveMath.MotorCrestHeight(speed, LobsterLength, HullWaveMath.ForMotor(S));
            Assert.Greater(now, 0.01f, $"{speed} m/s: her crest is {now * 1000f:F1} mm, under a centimetre");
            Assert.GreaterOrEqual(now, was, "the slow floor lowered her crest");
        }

        [TestCase(4.5f)]
        [TestCase(12f)]
        [TestCase(20f)]
        public void HerCrestNeverFallsAsSheSpeedsUp(float length)
        {
            HullWaveSettings m = HullWaveMath.ForMotor(S);
            float last = -1f;
            for (float v = 0f; v <= 10f; v += 0.05f)
            {
                float h = HullWaveMath.MotorCrestHeight(v, length, m);
                Assert.GreaterOrEqual(h, last - 1e-6f, $"{length} m hull: crest fell at {v:F2} m/s");
                last = h;
            }
        }

        [TestCase(6f, 12f)]
        [TestCase(8f, 12f)]
        [TestCase(6f, 4.5f)]
        [TestCase(8f, 20f)]
        public void AtSpeedHerCrestIsUnchanged(float speed, float length)
        {
            HullWaveSettings m = HullWaveMath.ForMotor(S);
            Assert.AreEqual(HullWaveMath.CrestHeight(speed, length, m),
                            HullWaveMath.MotorCrestHeight(speed, length, m), 1e-7f);
        }

        [Test]
        public void TheDialAtZeroIsTheOldCrestEverywhere()
        {
            HullWaveSettings m = HullWaveMath.ForMotor(S);
            m.MotorVSlowCrestMetres = 0f;
            foreach (float v in Speeds)
                Assert.AreEqual(HullWaveMath.CrestHeight(v, LobsterLength, m),
                                HullWaveMath.MotorCrestHeight(v, LobsterLength, m), 0f, $"{v} m/s");
        }

        [Test]
        public void HerTrailIsZeroAtRestReadsSlowAndIsUnchangedAtSpeed()
        {
            Assert.AreEqual(0f, HullWaveMath.MotorSlowTrail01(0f, 0f, S));
            float last = -1f;
            foreach (float v in Speeds)
            {
                float shape = Mathf.Clamp01(v / WakeKnee);
                float r = HullWaveMath.MotorSlowTrail01(shape, v, S);
                Assert.GreaterOrEqual(r, shape, $"{v} m/s: the floor lowered her trail");
                Assert.GreaterOrEqual(r, last - 1e-6f, $"her trail fell at {v} m/s");
                if (v >= S.MotorVSlowTrailFullSpeed) Assert.AreEqual(shape, r, 1e-6f, $"{v} m/s: changed at speed");
                last = r;
            }
            Assert.Greater(HullWaveMath.MotorSlowTrail01(0.5f / WakeKnee, 0.5f, S), 0.5f / WakeKnee * 2f,
                "at 0.5 m/s her stern stirs no more than it did");
        }

        [Test]
        public void PropWashWidensWithWayAndLeavesStationaryHeaveAlone()
        {
            const float radius = 2f;
            Assert.AreEqual(radius, HullWaveMath.MotorTrailRadius(radius, 0f, S));
            float slow = HullWaveMath.MotorTrailRadius(radius, 0.5f, S);
            float walking = HullWaveMath.MotorTrailRadius(radius, 1f, S);
            Assert.That(slow, Is.InRange(radius * 0.5f, radius * 0.7f));
            Assert.That(walking, Is.GreaterThan(slow).And.LessThan(radius));
            Assert.AreEqual(radius, HullWaveMath.MotorTrailRadius(radius, S.MotorVSlowTrailFullSpeed, S));
            Assert.AreEqual(radius, HullWaveMath.MotorTrailRadius(radius, 6f, S));
            var off = S;
            off.MotorVSlowTrail = 0f;
            Assert.AreEqual(radius, HullWaveMath.MotorTrailRadius(radius, 0.5f, off));
        }

        [Test]
        public void TheShippedTrailFloorStaysUnderTheWakeAtFullSpeed()
        {
            // Keeps "unchanged at speed" true for the shipped dials: the floor's full value is no higher than
            // the linear wake shape at the speed it is reached.
            Assert.LessOrEqual(S.MotorVSlowTrail, S.MotorVSlowTrailFullSpeed / WakeKnee + 1e-6f);
        }

        /// <summary>The wake strength through the real chain: the strongest wave she lays in ten seconds of
        /// steady way, under motor. Non-zero and rising from slow to fast; nothing at rest.</summary>
        [Test]
        public void TheWaveSheLaysIsNothingAtRestAndRisesFromSlowToFast()
        {
            float last = -1f;
            foreach (float v in Speeds)
            {
                float strongest = StrongestLaid(v, LobsterLength);
                if (v <= S.MinSpeed) Assert.AreEqual(0f, strongest, $"{v} m/s: she laid a wave without way on");
                else Assert.Greater(strongest, v >= 0.5f ? 0.01f : 0f, $"{v} m/s: her strongest wave is {strongest * 1000f:F1} mm");
                Assert.GreaterOrEqual(strongest, last - 1e-6f, $"her wave fell at {v} m/s");
                last = strongest;
            }
        }

        [Test]
        public void ARowedHullIsNotTouched()
        {
            foreach (float v in Speeds)
            {
                var field = new HullWaveField();
                var chain = new HullWaveChain();
                var field2 = new HullWaveField();
                var chain2 = new HullWaveChain();
                HullWaveSettings off = S;
                off.MotorVSlowCrestMetres = 0f;
                for (int i = 0; i <= 300; i++)
                {
                    double t = i / 30.0;
                    var at = new Vector2((float)(v * t), 0f);
                    chain.Step(field, at, t, v, 4.5f, 1f, 64, 3, Vector2.zero, S);
                    chain2.Step(field2, at, t, v, 4.5f, 1f, 64, 3, Vector2.zero, off);
                }
                Assert.AreEqual(field2.Count, field.Count, $"{v} m/s");
                for (int i = 0; i < field.Count; i++)
                    Assert.AreEqual(field2[i].Amplitude, field[i].Amplitude, 0f, $"{v} m/s source {i}");
            }
        }

        static float StrongestLaid(float speed, float length)
        {
            var field = new HullWaveField();
            var chain = new HullWaveChain();
            float strongest = 0f;
            for (int i = 0; i <= 300; i++)
            {
                double t = i / 30.0;
                chain.Step(field, new Vector2((float)(speed * t), 0f), t, speed, length, 1f, 64, 5,
                           Vector2.right, S);
                for (int k = 0; k < field.Count; k++) strongest = Mathf.Max(strongest, field[k].Amplitude);
            }
            return strongest;
        }
    }
}

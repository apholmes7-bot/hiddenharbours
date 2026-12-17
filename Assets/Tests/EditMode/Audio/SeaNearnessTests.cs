using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Audio;

namespace HiddenHarbours.Tests.Audio
{
    /// <summary>The sea beds follow how near the sea is: the curve, its order with distance, aboard and on a wharf
    /// full, through walls with distance, the beach shared with the shore loops, and today's level without an answer.</summary>
    public class SeaNearnessTests
    {
        private static SeaNearnessTuning Shipped()
        {
            var set = Resources.Load<AudioClipSetDef>("AudioClipSet");
            Assert.IsNotNull(set);
            Assert.IsNotNull(set.Outdoor?.Sea, "the clip set carries the sea's nearness tuning");
            return set.Outdoor.Sea;
        }

        [Test]
        public void Curve_FullAtTheWater_HalfAround13m_NearSilentBy45m_InACalm()
        {
            SeaNearnessTuning t = Shipped();
            Assert.AreEqual(1f, OutdoorAudioLogic.SeaNearness(0f, 0f, t));
            Assert.AreEqual(1f, OutdoorAudioLogic.SeaNearness(t.FullMetres, 0f, t));
            float at13 = OutdoorAudioLogic.SeaNearness(13f, 0f, t);
            Assert.That(at13, Is.InRange(0.4f, 0.65f), "about half at 12-15 m");
            Assert.That(OutdoorAudioLogic.SeaNearness(40f, 0f, t), Is.LessThan(0.05f), "near silent by 40 m");
            Assert.That(OutdoorAudioLogic.SeaNearness(50f, 0f, t), Is.LessThan(0.02f));
            Assert.AreEqual(0f, OutdoorAudioLogic.SeaNearness(float.PositiveInfinity, 0f, t), "no open water in reach");
            Debug.Log($"[Sea test] calm: 5 m {OutdoorAudioLogic.SeaNearness(5f, 0f, t):F3}, 13 m {at13:F3}, " +
                      $"25 m {OutdoorAudioLogic.SeaNearness(25f, 0f, t):F3}, 40 m {OutdoorAudioLogic.SeaNearness(40f, 0f, t):F3}; " +
                      $"rough: 13 m {OutdoorAudioLogic.SeaNearness(13f, 1f, t):F3}, 40 m {OutdoorAudioLogic.SeaNearness(40f, 1f, t):F3}");
        }

        [Test]
        public void Curve_FallsWithDistance_AndARougherSeaCarriesFurther()
        {
            SeaNearnessTuning t = Shipped();
            foreach (float sea in new[] { 0f, 0.5f, 1f })
            {
                float last = 1f;
                for (float d = 0f; d <= 80f; d += 0.5f)
                {
                    float n = OutdoorAudioLogic.SeaNearness(d, sea, t);
                    Assert.That(n, Is.LessThanOrEqualTo(last + 1e-6f), $"sea {sea}: rises at {d} m");
                    Assert.That(n, Is.InRange(0f, 1f));
                    last = n;
                }
            }
            for (float d = 5f; d <= 60f; d += 5f)
                Assert.That(OutdoorAudioLogic.SeaNearness(d, 1f, t), Is.GreaterThan(OutdoorAudioLogic.SeaNearness(d, 0f, t)), $"{d} m");
        }

        [Test]
        public void AboardAndOnAWharf_Full_AndWithoutAnAnswer_TodaysLevel()
        {
            SeaNearnessTuning t = Shipped();
            Assert.AreEqual(1f, OutdoorAudioLogic.SeaNearnessTarget(true, true, 500f, 0f, t), "aboard: unchanged");
            Assert.AreEqual(1f, OutdoorAudioLogic.SeaNearnessTarget(false, false, float.PositiveInfinity, 0f, t),
                            "no terrain or tide: today's level, never silence");
            Assert.AreEqual(1f, OutdoorAudioLogic.SeaNearness(float.NaN, 0f, t));
            // On a wharf the deck stands over the sea: the survey reads open water at the listener.
            var deck = new OutdoorAudioTests.StripCoast { DeckFrom = -20f, DeckTo = 0f };
            var tune = OutdoorAudioTuning.Default;
            ShoreReading r = OutdoorAudioLogic.Survey(deck, new Vector2(-5f, 0f), tune.RingMetres, tune.Rays, tune.CreekRingMetres, tune.CreekRays);
            Assert.AreEqual(1f, OutdoorAudioLogic.SeaNearnessTarget(false, true, r.Water, 0f, t), "on the wharf: full");
            // A brook is not the sea: a coast with only a running brook near reads no open water.
            var brook = new OutdoorAudioTests.StripCoast { WaterEdge = -1000f, BrookX = 3f };
            ShoreReading b = OutdoorAudioLogic.Survey(brook, Vector2.zero, tune.RingMetres, tune.Rays, tune.CreekRingMetres, tune.CreekRays);
            Assert.AreEqual(0f, OutdoorAudioLogic.SeaNearnessTarget(false, true, b.Water, 0f, t), "the creek is not the sea");
        }

        [Test]
        public void Indoors_LowerAndMuffled_AndCombinedWithDistance()
        {
            SeaNearnessTuning t = Shipped();
            Assert.That(OutdoorAudioLogic.SeaRoofGain(1f, t), Is.LessThan(0.35f), "lower than the old 0.35");
            Assert.That(OutdoorAudioLogic.SeaRoofCutoff(1f, t), Is.LessThanOrEqualTo(1000f), "and muffled");
            Assert.AreEqual(1f, OutdoorAudioLogic.SeaRoofGain(0f, t));
            Assert.That(t.RoofSeconds, Is.InRange(0.5f, 1.2f), "about 0.8 s");
            float shoreHouse = OutdoorAudioLogic.SeaNearness(3f, 0f, t) * OutdoorAudioLogic.SeaRoofGain(1f, t);
            float inlandHouse = OutdoorAudioLogic.SeaNearness(45f, 0f, t) * OutdoorAudioLogic.SeaRoofGain(1f, t);
            Assert.That(shoreHouse, Is.InRange(0.1f, 0.3f), "a house on the shore: a soft murmur");
            Assert.That(inlandHouse, Is.LessThan(0.005f), "a house away from the shore: practically none");
        }

        [Test]
        public void TheShoreLoopsCarryTheBeach_TheBedGivesWayAtTheWater()
        {
            SeaNearnessTuning t = Shipped();
            Assert.AreEqual(1f, OutdoorAudioLogic.BedUnderShore(0f, t));
            float trimmed = OutdoorAudioLogic.BedUnderShore(1f, t);
            Assert.That(trimmed, Is.InRange(0.8f, 0.97f));
            // The loudest wash at full sits 6.7 dB under the bed: the bed's power gives way by what it adds.
            float washPower = Mathf.Pow(10f, -6.7f / 10f);
            Assert.That(trimmed * trimmed + washPower, Is.EqualTo(1f).Within(0.03f), "the sum sits where the bed alone did");
        }
    }
}

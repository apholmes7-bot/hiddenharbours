using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>A laden boat is a heavier boat</b> — the load maths pinned as pure functions. The claims:
    /// zero load is the empty boat EXACTLY (every factor 1, every offset 0, bit for bit); every effect
    /// moves one way with load and never past its cozy floor or ceiling; a stronger motor shrugs off
    /// the same load better; the sink is Archimedes over the waterplane; and the same inputs give the
    /// same effect every time.
    /// </summary>
    public class BoatLoadMathTests
    {
        private const float TrapKg = 32f;
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        private BoatHullDef Hull(PropulsionType propulsion, float massKg, float enginePower,
                                 float lengthMeters = 12f, float draughtMeters = 1.3f, float oarPower = 300f)
        {
            var hull = ScriptableObject.CreateInstance<BoatHullDef>();
            hull.Propulsion = propulsion;
            hull.MassKg = massKg;
            hull.EnginePower = enginePower;
            hull.OarPower = oarPower;
            hull.LengthMeters = lengthMeters;
            hull.DraughtMeters = draughtMeters;
            _made.Add(hull);
            return hull;
        }

        private static BoatLoadEffect Resolve(BoatHullDef hull, float loadKg, float halfBeam = 2f)
            => BoatLoadMath.Resolve(hull, loadKg, halfBeam, BoatLoadSettings.Default, HullWeightSettings.Default);

        // ---- zero load is today's boat, exactly ---------------------------------------------------

        [Test]
        public void ZeroLoad_IsNeutral_BitForBit_OnEveryPropulsion()
        {
            foreach (BoatHullDef hull in new[]
                     {
                         Hull(PropulsionType.Engine, 6800f, 7300f),
                         Hull(PropulsionType.Oars, 400f, 500f, 4.5f, 0.3f),
                         Hull(PropulsionType.Sail, 4875f, 3325f, 9.4f, 1.9f),
                     })
            {
                BoatLoadEffect e = Resolve(hull, 0f);
                Assert.That(e.IsNeutral, Is.True, hull.Propulsion.ToString());
                Assert.That(e.SpeedFactor, Is.EqualTo(1f));
                Assert.That(e.InertiaFactor, Is.EqualTo(1f));
                Assert.That(e.TurnFactor, Is.EqualTo(1f));
                Assert.That(e.SinkMeters, Is.EqualTo(0f));
                Assert.That(e.TrimDegrees, Is.EqualTo(0f));
            }
        }

        [Test]
        public void NegativeOrNaNLoad_IsNeutral()
        {
            BoatHullDef hull = Hull(PropulsionType.Engine, 6800f, 7300f);
            Assert.That(Resolve(hull, -50f).IsNeutral, Is.True);
            Assert.That(Resolve(hull, float.NaN).IsNeutral, Is.True);
        }

        [Test]
        public void PolicyOff_IsNeutral_UnderAFullDeck()
        {
            BoatHullDef hull = Hull(PropulsionType.Engine, 6800f, 7300f);
            BoatLoadSettings off = BoatLoadSettings.Default;
            off.Enabled = false;
            BoatLoadEffect e = BoatLoadMath.Resolve(hull, 125 * TrapKg, 2f, off, HullWeightSettings.Default);
            Assert.That(e.IsNeutral, Is.True);
        }

        [Test]
        public void NullHull_IsNeutral()
            => Assert.That(Resolve(null, 1000f).IsNeutral, Is.True);

        [Test]
        public void EachFunction_ReturnsItsIdentity_ForZeroLoad()
        {
            Assert.That(BoatLoadMath.SpeedFactor(7300f, 6800f, 0f, 1f, 1f, 0.1f), Is.EqualTo(1f));
            Assert.That(BoatLoadMath.InertiaFactor(6800f, 0f, 5f, 10f), Is.EqualTo(1f));
            Assert.That(BoatLoadMath.TurnFactor(6800f, 0f, 1f, 0.1f), Is.EqualTo(1f));
            Assert.That(BoatLoadMath.SinkMeters(0f, 12f, 2f, 0.85f, 1025f, 5f, 1.3f, 1f), Is.EqualTo(0f));
            Assert.That(BoatLoadMath.TrimDegrees(0f, 100f, 10f), Is.EqualTo(0f));
        }

        // ---- monotonic and bounded --------------------------------------------------------------

        [Test]
        public void EveryEffect_MovesOneWay_AndStaysInsideItsBounds()
        {
            BoatLoadSettings s = BoatLoadSettings.Default;
            foreach (BoatHullDef hull in new[]
                     {
                         Hull(PropulsionType.Engine, 6800f, 7300f),
                         Hull(PropulsionType.Engine, 2500f, 2590f, 8.6f, 1.15f),
                         Hull(PropulsionType.Oars, 400f, 500f, 4.5f, 0.3f),
                         Hull(PropulsionType.Sail, 4875f, 3325f, 9.4f, 1.9f),
                     })
            {
                BoatLoadEffect last = Resolve(hull, 0f);
                for (float kg = 10f; kg <= 20000f; kg *= 1.25f)
                {
                    BoatLoadEffect e = Resolve(hull, kg);
                    string at = $"{hull.Propulsion} {hull.MassKg} kg at {kg:F0} kg";
                    Assert.That(e.SpeedFactor, Is.LessThanOrEqualTo(last.SpeedFactor), at);
                    Assert.That(e.InertiaFactor, Is.GreaterThanOrEqualTo(last.InertiaFactor), at);
                    Assert.That(e.TurnFactor, Is.LessThanOrEqualTo(last.TurnFactor), at);
                    Assert.That(e.SinkMeters, Is.GreaterThanOrEqualTo(last.SinkMeters), at);
                    Assert.That(e.TrimDegrees, Is.GreaterThanOrEqualTo(last.TrimDegrees), at);

                    Assert.That(e.SpeedFactor, Is.InRange(s.MinSpeedFactor, 1f), at);
                    Assert.That(e.InertiaFactor, Is.InRange(1f, s.MaxInertiaFactor), at);
                    Assert.That(e.TurnFactor, Is.InRange(s.MinTurnFactor, 1f), at);
                    Assert.That(e.SinkMeters, Is.InRange(0f, s.MaxSinkFractionOfDraught * hull.DraughtMeters + 1e-6f), at);
                    Assert.That(e.TrimDegrees, Is.InRange(0f, s.MaxSternTrimDegrees), at);
                    last = e;
                }
            }
        }

        [Test]
        public void AnyLoad_IsFelt_SoTheEffectIsNotDecorative()
        {
            BoatLoadEffect e = Resolve(Hull(PropulsionType.Engine, 6800f, 7300f), 100f);
            Assert.That(e.SpeedFactor, Is.LessThan(1f));
            Assert.That(e.InertiaFactor, Is.GreaterThan(1f));
            Assert.That(e.TurnFactor, Is.LessThan(1f));
            Assert.That(e.SinkMeters, Is.GreaterThan(0f));
        }

        // ---- power to weight -------------------------------------------------------------------

        [Test]
        public void AStrongerMotor_ShrugsOffTheSameLoadBetter()
        {
            float load = 125 * TrapKg;
            float stock = BoatLoadMath.SpeedFactor(7300f, 6800f, load, 1f, 1f, 0f);
            float upgraded = BoatLoadMath.SpeedFactor(14600f, 6800f, load, 1f, 1f, 0f);
            Assert.That(upgraded, Is.GreaterThan(stock));
            Assert.That(upgraded, Is.LessThan(1f));
        }

        [Test]
        public void NoPowerFigure_IsThePlainWeightRatio()
        {
            // A sail: raw = m0 / m1, here 1000 / 2000, at full strength and no floor.
            Assert.That(BoatLoadMath.SpeedFactor(0f, 1000f, 1000f, 1f, 1f, 0f), Is.EqualTo(0.5f).Within(1e-6f));
        }

        [Test]
        public void SpeedFactor_MatchesItsStatedLaw()
        {
            // (P + h·m0) / (P + h·m1) = (7300 + 6800) / (7300 + 10800), then strength 0.75.
            float raw = (7300f + 6800f) / (7300f + 10800f);
            float expect = 1f - 0.75f * (1f - raw);
            Assert.That(BoatLoadMath.SpeedFactor(7300f, 6800f, 4000f, 1f, 0.75f, 0.6f),
                        Is.EqualTo(expect).Within(1e-6f));
        }

        [Test]
        public void DriveFor_ChoosesThePowerTheHelmUses()
        {
            BoatLoadSettings s = BoatLoadSettings.Default;
            BoatLoadMath.DriveFor(Hull(PropulsionType.Engine, 800f, 3070f), s, out float p, out float h, out float k);
            Assert.That(p, Is.EqualTo(3070f));
            Assert.That(h, Is.EqualTo(s.EngineReferencePowerPerKg));
            Assert.That(k, Is.EqualTo(s.EngineSpeedStrength));

            BoatLoadMath.DriveFor(Hull(PropulsionType.Oars, 400f, 500f, oarPower: 300f), s, out p, out h, out k);
            Assert.That(p, Is.EqualTo(600f));
            Assert.That(k, Is.EqualTo(s.OarSpeedStrength));

            // A sail hull with no polar is not sailable and falls back the way the controller does.
            BoatLoadMath.DriveFor(Hull(PropulsionType.Sail, 4875f, 3325f), s, out p, out h, out k);
            Assert.That(k, Is.EqualTo(s.OarSpeedStrength));
        }

        // ---- the ruled trap deck (25 to 125 traps at an assumed 32 kg) -------------------------

        [Test]
        public void AFullTrapDeck_IsClearlyFelt_ButNeverUnplayable()
        {
            BoatHullDef standard = Hull(PropulsionType.Engine, 6800f, 7300f);            // lobster boat
            BoatHullDef inshore = Hull(PropulsionType.Engine, 2500f, 2590f, 8.6f, 1.15f); // inshore lobster
            BoatLoadSettings s = BoatLoadSettings.Default;

            BoatLoadEffect light = Resolve(standard, 25 * TrapKg);
            BoatLoadEffect full = Resolve(standard, 125 * TrapKg);
            Assert.That(light.SpeedFactor, Is.GreaterThan(0.93f), "25 traps on a standard boat is a nudge");
            Assert.That(full.SpeedFactor, Is.InRange(0.75f, 0.9f), "125 traps is clearly slower");
            Assert.That(full.InertiaFactor, Is.InRange(1.2f, 1.4f));

            BoatLoadEffect inshoreFull = Resolve(inshore, 125 * TrapKg, 1.5f);
            Assert.That(inshoreFull.SpeedFactor, Is.InRange(s.MinSpeedFactor, 0.75f),
                        "a small hull under the same deck is much slower, and still above the floor");
            Assert.That(inshoreFull.TurnFactor, Is.GreaterThanOrEqualTo(s.MinTurnFactor));

            // Far past any deck (20 t on 2.5 t), she rests on the floors and is still driveable.
            BoatLoadEffect absurd = Resolve(inshore, 20000f, 1.5f);
            Assert.That(absurd.SpeedFactor, Is.EqualTo(s.MinSpeedFactor));
            Assert.That(absurd.TurnFactor, Is.InRange(s.MinTurnFactor, 0.75f));
            Assert.That(absurd.InertiaFactor, Is.EqualTo(s.MaxInertiaFactor));
        }

        // ---- draft -----------------------------------------------------------------------------

        [Test]
        public void Sink_StartsAsArchimedesOverTheWaterplane()
        {
            // 10.25 kg over a 1 m² waterplane (L 1 × B 1 × C_wp 1) in 1025 kg/m³ water sinks 1 cm; far
            // below a 10 m ceiling the curve is still its own tangent, so the drawn figure is that 1 cm.
            float sink = BoatLoadMath.SinkMeters(10.25f, 1f, 0.5f, 1f, 1025f, 1f, 10f, 1f);
            Assert.That(sink, Is.EqualTo(0.01f).Within(1e-5f));
        }

        [Test]
        public void Sink_BendsIntoTheCeiling_SoAHeavyDeckNeverDrownsASmallHull()
        {
            // Raw sink equal to the ceiling lands at (1 − 1/e) of it, and each doubling adds less.
            const float cap = 0.35f * 0.3f;   // the dory's ceiling at the shipped share
            float area = 4.5f * 2f * 0.85f * 0.85f;
            float kgForRawCap = cap * 1025f * area;
            float one = BoatLoadMath.SinkMeters(kgForRawCap, 4.5f, 0.85f, 0.85f, 1025f, 1f, 0.3f, 0.35f);
            Assert.That(one, Is.EqualTo(cap * (1f - Mathf.Exp(-1f))).Within(1e-5f));
            float two = BoatLoadMath.SinkMeters(2f * kgForRawCap, 4.5f, 0.85f, 0.85f, 1025f, 1f, 0.3f, 0.35f);
            float four = BoatLoadMath.SinkMeters(4f * kgForRawCap, 4.5f, 0.85f, 0.85f, 1025f, 1f, 0.3f, 0.35f);
            Assert.That(two, Is.GreaterThan(one));
            Assert.That(four, Is.GreaterThan(two));
            Assert.That(two - one, Is.LessThan(one));
            Assert.That(four - two, Is.LessThan(two - one));
            Assert.That(four, Is.LessThan(cap));
        }

        [Test]
        public void Sink_NeverPassesTheHullsOwnDraughtCeiling()
        {
            float sink = BoatLoadMath.SinkMeters(1e6f, 4.5f, 0.8f, 0.85f, 1025f, 1.5f, 0.3f, 0.35f);
            Assert.That(sink, Is.EqualTo(0.3f * 0.35f).Within(1e-6f));
        }

        [Test]
        public void Sink_IsZero_ForAHullWithNoWaterplane()
            => Assert.That(BoatLoadMath.SinkMeters(500f, 4.5f, 0f, 0.85f, 1025f, 1f, 0.3f, 0.35f), Is.EqualTo(0f));

        // ---- determinism -----------------------------------------------------------------------

        [Test]
        public void SameHullSameLoad_GivesTheSameEffect_EveryTime()
        {
            BoatHullDef hull = Hull(PropulsionType.Engine, 6800f, 7300f);
            for (int traps = 0; traps <= 125; traps += 5)
            {
                BoatLoadEffect a = Resolve(hull, traps * TrapKg);
                BoatLoadEffect b = Resolve(hull, traps * TrapKg);
                Assert.That(b.SpeedFactor, Is.EqualTo(a.SpeedFactor));
                Assert.That(b.InertiaFactor, Is.EqualTo(a.InertiaFactor));
                Assert.That(b.TurnFactor, Is.EqualTo(a.TurnFactor));
                Assert.That(b.SinkMeters, Is.EqualTo(a.SinkMeters));
                Assert.That(b.TrimDegrees, Is.EqualTo(a.TrimDegrees));
            }
        }

        // ---- the ledger ------------------------------------------------------------------------

        [Test]
        public void Ledger_SumsTheHoldsCatch_AndADeckLoad()
        {
            var go = new GameObject("laden");
            _made.Add(go);
            BoatHullDef hull = Hull(PropulsionType.Engine, 6800f, 7300f);
            hull.HoldUnits = 10;
            var hold = go.AddComponent<ShipHold>();
            hold.SetHull(hull);
            hold.ReplaceAll(new[] { Cod(3f), Cod(4.5f) });
            var deck = go.AddComponent<DeckLoadWeight>();
            deck.Set(25, TrapKg);
            var ledger = go.AddComponent<BoatLoadAboard>();
            ledger.SetHull(hull);

            BoatLoadEffect e = ledger.Resolve();
            Assert.That(ledger.LoadKg, Is.EqualTo(7.5f + 25 * TrapKg).Within(1e-4f));
            Assert.That(e.SpeedFactor, Is.LessThan(1f));

            hold.Clear();
            deck.Set(0);
            Assert.That(ledger.Resolve().IsNeutral, Is.True, "unloaded is the empty boat again, exactly");
            Assert.That(ledger.LoadKg, Is.EqualTo(0f));
        }

        [Test]
        public void Ledger_CountsASourceOnce_HoweverItArrives()
        {
            var go = new GameObject("twice");
            _made.Add(go);
            var deck = go.AddComponent<DeckLoadWeight>();
            deck.Set(1, 100f);
            var ledger = go.AddComponent<BoatLoadAboard>();
            ledger.SetHull(Hull(PropulsionType.Engine, 6800f, 7300f));
            ledger.AddSource(deck);
            ledger.AddSource(deck);
            ledger.Resolve();   // discovery finds it a third time
            Assert.That(ledger.LoadKg, Is.EqualTo(100f));
            ledger.RemoveSource(deck);
            ledger.Resolve();
            Assert.That(ledger.LoadKg, Is.EqualTo(0f));
        }

        private static CatchItem Cod(float kg)
            => new CatchItem("fish.atlantic_cod", "Atlantic cod", FishCategory.InshoreGroundfish, kg, 10, 0.5f);
    }
}

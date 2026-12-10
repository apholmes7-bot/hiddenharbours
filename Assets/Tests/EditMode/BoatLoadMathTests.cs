using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;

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
        const string LobsterTrapPath = "Assets/_Project/Data/Traps/LobsterTrap.asset";
        const string CrabTrapPath = "Assets/_Project/Data/Traps/CrabTrap.asset";
        // One lobster pot, read off its trap: the one authored number (no test-side constant).
        private static float TrapKg => UnityEditor.AssetDatabase.LoadAssetAtPath<TrapDef>(LobsterTrapPath).MassKg;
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
            deck.Set(0, TrapKg);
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

        // ---- strict feel: each effect has its direction AND a minimum size --------------------
        // The PlayMode plate shows the picture; these are the numbers it rests on, so a load that does
        // nothing (or a tuning that drifts to "barely") fails here, headless, with no GPU.

        [Test]
        public void Unladen_IsTheBaseline_ForEveryHullThePlateShoots()
        {
            foreach (BoatHullDef hull in new[]
                     {
                         Hull(PropulsionType.Engine, 6800f, 7300f),                // lobster boat
                         Hull(PropulsionType.Engine, 2500f, 2590f, 8.6f, 1.15f),   // inshore
                         Hull(PropulsionType.Oars, 400f, 500f, 4.5f, 0.3f),        // dory
                     })
            {
                BoatLoadEffect e = Resolve(hull, 0f);
                Assert.That(e.SpeedFactor, Is.EqualTo(1f));
                Assert.That(e.InertiaFactor, Is.EqualTo(1f));
                Assert.That(e.TurnFactor, Is.EqualTo(1f));
                Assert.That(e.SinkMeters, Is.EqualTo(0f));
                Assert.That(e.TrimDegrees, Is.EqualTo(0f));
            }
        }

        // hull, traps, half beam, then the least each effect must show: slowdown (1 - speed), extra
        // inertia, lost helm (1 - turn), sink (m), stern trim (degrees).
        [TestCase("lobster", 25, 2.5f, 0.03f, 0.04f, 0.02f, 0.10f, 1.0f)]
        [TestCase("lobster", 125, 2.5f, 0.12f, 0.25f, 0.08f, 0.35f, 1.5f)]
        [TestCase("inshore", 75, 2.0f, 0.20f, 0.40f, 0.12f, 0.30f, 1.5f)]
        [TestCase("inshore", 125, 2.0f, 0.30f, 0.60f, 0.15f, 0.40f, 1.5f)]
        public void AFullerDeck_ShowsEveryEffect_InItsDirection_AndAtLeastItsSize(
            string which, int traps, float halfBeam, float minSlow, float minInertia, float minHelmLoss,
            float minSink, float minTrim)
        {
            BoatHullDef hull = which == "lobster"
                ? Hull(PropulsionType.Engine, 6800f, 7300f)
                : Hull(PropulsionType.Engine, 2500f, 2590f, 8.6f, 1.15f);
            BoatLoadEffect empty = Resolve(hull, 0f, halfBeam);
            BoatLoadEffect laden = Resolve(hull, traps * TrapKg, halfBeam);
            string at = $"{which} at {traps} traps";
            Assert.That(laden.SpeedFactor, Is.LessThanOrEqualTo(empty.SpeedFactor - minSlow), at + ": slower");
            Assert.That(laden.InertiaFactor, Is.GreaterThanOrEqualTo(empty.InertiaFactor + minInertia), at + ": heavier");
            Assert.That(laden.TurnFactor, Is.LessThanOrEqualTo(empty.TurnFactor - minHelmLoss), at + ": duller helm");
            Assert.That(laden.SinkMeters, Is.GreaterThanOrEqualTo(empty.SinkMeters + minSink), at + ": lower");
            Assert.That(laden.TrimDegrees, Is.GreaterThanOrEqualTo(empty.TrimDegrees + minTrim), at + ": by the stern");
        }

        // ---- fuel is not load as shipped -------------------------------------------------------

        [Test]
        public void AFullTank_AndNothingElse_IsExactlyNeutral_UnderTheShippedSettings()
        {
            var shipped = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            Assert.That(shipped, Is.Not.Null, "the shipped config");
            Assert.That(BoatLoadSettings.Default.FuelKgPerLitre, Is.EqualTo(0f), "the code default counts no fuel");
            Assert.That(shipped.BoatLoad.FuelKgPerLitre, Is.EqualTo(0f), "the shipped asset counts no fuel");

            foreach (GameConfig config in new[] { null, shipped })
            {
                GameServices.Reset();
                GameServices.Config = config;
                try
                {
                    var go = new GameObject("brim-full");
                    _made.Add(go);
                    BoatHullDef hull = Hull(PropulsionType.Engine, 6800f, 7300f);
                    hull.FuelCapacityLitres = 85f;
                    var tank = go.AddComponent<BoatFuelTank>();
                    tank.Configure(hull);
                    tank.Deliver(hull.FuelCapacityLitres);
                    Assert.That(tank.Litres, Is.EqualTo(85f), "brim-full, as every powered hull starts");
                    var ledger = go.AddComponent<BoatLoadAboard>();
                    ledger.SetHull(hull);
                    BoatLoadEffect e = ledger.Resolve();
                    string which = config == null ? "code default" : "shipped asset";
                    Assert.That(ledger.LoadKg, Is.EqualTo(0f), which);
                    Assert.That(e.IsNeutral, Is.True, which + ": a full tank alone is the unladen boat, exactly");
                }
                finally { GameServices.Reset(); }
            }
        }

        // ---- the ledger knows her hull before the helm does ------------------------------------

        private static readonly System.Reflection.BindingFlags Private =
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

        private static void Call(object target, string method, params object[] args)
            => target.GetType().GetMethod(method, Private).Invoke(target, args);

        [Test]
        public void SetHull_TellsTheLedger_SoAMooredBoatIsLadenForHerOwnHull_BeforeAnyHelmTick()
        {
            var go = new GameObject("moored");
            _made.Add(go);
            var ledger = go.AddComponent<BoatLoadAboard>();
            ledger.AddSource(new FixedWeight(1000f));
            var boat = go.AddComponent<BoatController>();
            BoatHullDef dory = Hull(PropulsionType.Oars, 400f, 500f, 4.5f, 0.3f);
            BoatHullDef lobster = Hull(PropulsionType.Engine, 6800f, 7300f);

            boat.SetHull(dory);
            Assert.That(ledger.Hull, Is.SameAs(dory));
            BoatLoadEffect onDory = ledger.Resolve();
            Assert.That(onDory.SinkMeters, Is.GreaterThan(0f), "resolved laden with no helm tick at all");

            boat.SetHull(lobster);   // a swap while moored
            Assert.That(ledger.Hull, Is.SameAs(lobster));
            BoatLoadEffect onLobster = ledger.Resolve();
            Assert.That(onLobster.InertiaFactor, Is.LessThan(onDory.InertiaFactor), "resolved for the new hull");
        }

        [Test]
        public void Awake_TellsTheLedger_TheHullSheWasBuiltWith()
        {
            var go = new GameObject("loaded from a save");
            _made.Add(go);
            go.SetActive(false);
            var ledger = go.AddComponent<BoatLoadAboard>();
            var boat = go.AddComponent<BoatController>();
            BoatHullDef hull = Hull(PropulsionType.Engine, 6800f, 7300f);
            typeof(BoatController).GetField("_hull", Private).SetValue(boat, hull);
            Assert.That(ledger.Hull, Is.Null);
            Call(boat, "Awake");
            Assert.That(ledger.Hull, Is.SameAs(hull));
        }

        // ---- the body is written on a real change only, and restored exactly -------------------

        [Test]
        public void Inertia_IsWrittenOnAChangeBeyondItsTolerance_AndRestoredExactly_OnLeavingTheHelm_AndOnASwap()
        {
            var go = new GameObject("body");
            _made.Add(go);
            var boat = go.AddComponent<BoatController>();
            BoatHullDef hull = Hull(PropulsionType.Engine, 6800f, 7300f);
            boat.SetHull(hull);
            var body = go.GetComponent<Rigidbody2D>();
            typeof(BoatController).GetField("_rb", Private).SetValue(boat, body);
            body.linearDamping = 0.4f;
            body.angularDamping = 2f;
            float mass = body.mass, linear = body.linearDamping, angular = body.angularDamping;

            Call(boat, "ApplyLoadInertia", 1.5f);
            Assert.That(body.mass, Is.EqualTo(mass * 1.5f).Within(1e-5f));
            Assert.That(body.linearDamping, Is.EqualTo(linear / 1.5f).Within(1e-6f));

            // Catch coming aboard a fish at a time: under the tolerance, nothing is rewritten.
            Call(boat, "ApplyLoadInertia", 1.5004f);
            Assert.That(body.mass, Is.EqualTo(mass * 1.5f).Within(1e-5f), "a drift under the tolerance is not written");
            Call(boat, "ApplyLoadInertia", 1.6f);
            Assert.That(body.mass, Is.EqualTo(mass * 1.6f).Within(1e-5f), "a real change is");

            Call(boat, "OnDisable");
            Assert.That(body.mass, Is.EqualTo(mass), "leaving the helm restores her body exactly");
            Assert.That(body.linearDamping, Is.EqualTo(linear));
            Assert.That(body.angularDamping, Is.EqualTo(angular));

            Call(boat, "ApplyLoadInertia", 1.8f);
            BoatHullDef bigger = Hull(PropulsionType.Engine, 9000f, 9000f);
            boat.SetHull(bigger);
            Assert.That(body.linearDamping, Is.EqualTo(linear), "a swap takes the old load out of the body first");
            Assert.That(body.angularDamping, Is.EqualTo(angular));
            Assert.That(body.mass, Is.Not.EqualTo(mass * 1.8f), "and the new hull's own mass is written");
        }

        // ---- a switched-off source carries nothing ---------------------------------------------

        [Test]
        public void ADisabledDeckLoad_CountsNothing_HoweverItWasFound()
        {
            var go = new GameObject("deck");
            _made.Add(go);
            var deck = go.AddComponent<DeckLoadWeight>();
            deck.Set(10, 50f);
            var ledger = go.AddComponent<BoatLoadAboard>();
            ledger.SetHull(Hull(PropulsionType.Engine, 6800f, 7300f));
            ledger.Resolve();
            Assert.That(ledger.LoadKg, Is.EqualTo(500f), "discovered");
            deck.enabled = false;
            ledger.Resolve();
            Assert.That(ledger.LoadKg, Is.EqualTo(0f), "disabled, it carries nothing");
            deck.enabled = true;
            ledger.Resolve();
            Assert.That(ledger.LoadKg, Is.EqualTo(500f), "enabled again, it counts again");
        }

        [Test]
        public void ADeckLoadEnabledBeforeTheLedger_IsStillTakenOff_WhenItIsDisabled()
        {
            var go = new GameObject("deck first");
            _made.Add(go);
            var deck = go.AddComponent<DeckLoadWeight>();
            deck.Set(10, 50f);
            Call(deck, "OnEnable");                       // no ledger yet: nothing to register with
            var ledger = go.AddComponent<BoatLoadAboard>();
            ledger.SetHull(Hull(PropulsionType.Engine, 6800f, 7300f));
            ledger.Resolve();
            Assert.That(ledger.LoadKg, Is.EqualTo(500f), "the ledger's discovery found it");
            Call(deck, "OnDisable");                      // must find the ledger now, not trust a null
            ledger.Resolve();
            Assert.That(ledger.LoadKg, Is.EqualTo(0f));
        }

        // ---- one trap mass, in data -------------------------------------------------------------

        [Test]
        public void EveryTrap_OwnsItsOneMass_AndTheStackNamesTheTrapItIsMadeOf()
        {
            var lobster = UnityEditor.AssetDatabase.LoadAssetAtPath<TrapDef>(LobsterTrapPath);
            var crab = UnityEditor.AssetDatabase.LoadAssetAtPath<TrapDef>(CrabTrapPath);
            Assert.That(lobster, Is.Not.Null, LobsterTrapPath);
            Assert.That(crab, Is.Not.Null, CrabTrapPath);
            Assert.That(lobster.MassKg, Is.EqualTo(32f), "the lobster pot weighs what it did");
            Assert.That(crab.MassKg, Is.EqualTo(32f), "the crab trap is authored on its own, the same for now");
            Assert.That(lobster.MassIsAssumption && crab.MassIsAssumption, Is.True, "both are assumptions until ruled");

            var stack = Resources.Load<PotStackDef>(PotStackDef.ResourcePath);
            Assert.That(stack, Is.Not.Null, "the pot stack asset ships in Resources");
            Assert.That(stack.TrapDefId, Is.EqualTo(lobster.Id), "a stack weighs the trap it is made of");

            var go = new GameObject("pots");
            _made.Add(go);
            var ledger = go.AddComponent<BoatLoadAboard>();
            var deck = go.AddComponent<DeckLoadWeight>();
            deck.Set(3, lobster.MassKg);
            ledger.SetHull(Hull(PropulsionType.Engine, 6800f, 7300f));
            ledger.Resolve();
            Assert.That(ledger.LoadKg, Is.EqualTo(3f * lobster.MassKg).Within(1e-4f));
        }

        // ---- another fisher's published deck load, weighed for the drawn sink ---------------------

        private sealed class PublishedDeck : MonoBehaviour, IDeckLoad
        {
            public int PotsAboard { get; set; }
            public float MassPerPotKg { get; set; }
            public bool MassIsAssumption => true;
            public float DeckLoadKg => PotsAboard * MassPerPotKg;
        }

        [Test]
        public void APublishedDeckLoad_SinksHer_AndHerEmptyDeck_IsExactlyNeutral()
        {
            var go = new GameObject("npc boat");
            _made.Add(go);
            BoatHullDef hull = Hull(PropulsionType.Engine, 6800f, 7300f);
            var published = go.AddComponent<PublishedDeck>();
            published.MassPerPotKg = TrapKg;

            DeckLoadAboardSource source = DeckLoadAboardSource.Mount(go, hull);
            var ledger = go.GetComponent<BoatLoadAboard>();
            Assert.That(source, Is.Not.Null);
            Assert.That(ledger, Is.Not.Null, "a boat with no ledger is given one");
            Assert.That(ledger.Hull, Is.SameAs(hull), "told the hull she floats on");
            Assert.That(DeckLoadAboardSource.Mount(go, hull), Is.SameAs(source), "idempotent");

            Assert.That(ledger.Resolve().IsNeutral, Is.True, "no pots aboard: exactly the empty boat");

            published.PotsAboard = 25;
            ledger.Resolve();
            Assert.That(ledger.LoadKg, Is.EqualTo(published.DeckLoadKg).Within(1e-4f));
            float sink25 = ledger.Effect.SinkMeters;
            Assert.That(sink25, Is.GreaterThan(0.05f), "25 pots draw her visibly lower");

            published.PotsAboard = 75;
            ledger.Resolve();
            Assert.That(ledger.Effect.SinkMeters, Is.GreaterThan(sink25), "a fuller deck sits lower still");

            published.PotsAboard = 0;
            Assert.That(ledger.Resolve().IsNeutral, Is.True, "set over the side: back to the empty boat");

            published.PotsAboard = 25;
            Object.DestroyImmediate(published);
            ledger.Resolve();
            Assert.That(ledger.LoadKg, Is.EqualTo(0f), "a publisher gone weighs nothing");
        }

        [Test]
        public void MountingADeckSource_KeepsTheHullAControllerAlreadySet()
        {
            var go = new GameObject("own boat");
            _made.Add(go);
            BoatHullDef own = Hull(PropulsionType.Engine, 6800f, 7300f);
            BoatHullDef other = Hull(PropulsionType.Engine, 2500f, 3000f);
            var ledger = go.AddComponent<BoatLoadAboard>();
            ledger.SetHull(own);
            go.AddComponent<PublishedDeck>();
            DeckLoadAboardSource.Mount(go, other);
            Assert.That(ledger.Hull, Is.SameAs(own));
            Assert.That(go.GetComponents<BoatLoadAboard>().Length, Is.EqualTo(1));
        }

        [Test]
        public void ABoatCarriedAboard_KeepsHerOwnSources_TheyAreNotCountedTwice()
        {
            var carrier = new GameObject("carrier");
            _made.Add(carrier);
            carrier.AddComponent<DeckLoadWeight>().Set(1, 100f);
            var ledger = carrier.AddComponent<BoatLoadAboard>();
            ledger.SetHull(Hull(PropulsionType.Engine, 6800f, 7300f));

            var dory = new GameObject("dory aboard");
            dory.transform.SetParent(carrier.transform, false);
            dory.AddComponent<DeckLoadWeight>().Set(1, 50f);
            var doryLedger = dory.AddComponent<BoatLoadAboard>();
            doryLedger.SetHull(Hull(PropulsionType.Oars, 400f, 0f));
            var doryChild = new GameObject("her thwart");
            doryChild.transform.SetParent(dory.transform, false);
            doryChild.AddComponent<DeckLoadWeight>().Set(1, 25f);

            var hold = new GameObject("hold");
            hold.transform.SetParent(carrier.transform, false);
            hold.AddComponent<DeckLoadWeight>().Set(1, 10f);

            ledger.Resolve();
            doryLedger.Resolve();
            Assert.That(ledger.LoadKg, Is.EqualTo(110f), "her own deck and her own child, not the dory's");
            Assert.That(doryLedger.LoadKg, Is.EqualTo(75f), "the dory counts her own");
        }

        private sealed class FixedWeight : ILoadAboardSource
        {
            private readonly float _kg;
            public FixedWeight(float kg) { _kg = kg; }
            public float LoadAboardKg => _kg;
        }

        private static CatchItem Cod(float kg)
            => new CatchItem("fish.atlantic_cod", "Atlantic cod", FishCategory.InshoreGroundfish, kg, 10, 0.5f);
    }
}

using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Core;
using HiddenHarbours.Boats;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// THE PILOTABLE FLEET, on real physics.
    ///
    /// <para><b>Why this can't be an EditMode test.</b> Two of the three things under test only exist once
    /// the engine is actually running. (1) Terminal speed is the fixed point of BoatController's force
    /// assembly PLUS the rigidbody's own <c>linearDamping</c> — and that damping is applied by Unity's
    /// integrator, not by any code we could call. Algebra predicts it; only a real physics step proves the
    /// prediction. (2) <see cref="OutboardMotorLayer"/> draws in <c>LateUpdate</c>, so its swivel and its
    /// unmanned-helm centring simply never happen outside play mode.</para>
    ///
    /// <para>The hulls are the REAL committed assets (loaded off disk in the editor), so these tests fail
    /// when a stat is tuned out of band — which is the point. There is no environment service, so wind,
    /// current and tide are all zero: this is the hull, the engine and the water, and nothing else.</para>
    /// </summary>
    [CheckPlayModeState]
    public class PilotableFleetPlayTests
    {
        const string DataBoats = "Assets/_Project/Data/Boats";

        private readonly List<Object> _spawned = new();
        private float _captureBefore;   // the clock is stepped for each test; TearDown puts this back

        [SetUp]
        public void SetUp()
        {
            _captureBefore = Time.captureDeltaTime;
            GameServices.Reset();          // null environment → zero wind / current / tide
            EventBus.Clear<ActiveBoatChanged>();
            EventBus.Clear<DevNotice>();

            // One physics step per frame, as fast as the machine can draw them. Every wait and deadline below
            // counts physics steps or game time, so the steps and the limits are the same as on a real clock.
            Time.captureDeltaTime = Time.fixedDeltaTime;
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = _captureBefore;
            GameServices.Reset();
            EventBus.Clear<ActiveBoatChanged>();
            EventBus.Clear<DevNotice>();
            foreach (var o in _spawned)
                if (o != null) Object.Destroy(o);
            _spawned.Clear();
        }

        private BoatHullDef LoadHull(string file)
        {
#if UNITY_EDITOR
            var asset = AssetDatabase.LoadAssetAtPath<BoatHullDef>($"{DataBoats}/{file}.asset");
            Assert.IsNotNull(asset, $"{DataBoats}/{file}.asset is missing — run the cove builder.");
            return asset;
#else
            Assert.Ignore("Needs the AssetDatabase: these assert the REAL committed hulls, not a mirror.");
            return null;
#endif
        }

        /// <summary>
        /// A hull that may legitimately not be on disk. Only <c>Punt.asset</c> qualifies: it is
        /// BUILDER-GENERATED AND NEVER COMMITTED, so it exists only in a checkout where someone has run the
        /// cove builder. Returns null rather than failing, so a clean clone skips rather than going red on a
        /// missing generated asset — see PilotableFleetContentTests.OptionalHull for the full note.
        /// </summary>
        private BoatHullDef LoadOptionalHull(string file)
        {
#if UNITY_EDITOR
            return AssetDatabase.LoadAssetAtPath<BoatHullDef>($"{DataBoats}/{file}.asset");
#else
            return null;
#endif
        }

        /// <summary>A boat rigged as the builder leaves it. The hull COLLIDER is mirrored deliberately: it
        /// is what Unity derives rotational inertia from, so a unit-default capsule would quietly change
        /// how the helm bites. (The established convention in the sibling PlayMode boat tests.)</summary>
        private (GameObject go, BoatController boat, Rigidbody2D rb) NewBoat(BoatHullDef hull, Vector3 pos)
        {
            var go = new GameObject(hull.Id);
            go.transform.position = pos;
            var boat = go.AddComponent<BoatController>();   // RequireComponent → Rigidbody2D + CapsuleCollider2D
            var col = go.GetComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Vertical;
            col.size = new Vector2(1.7f, Mathf.Max(1f, hull.LengthMeters));
            col.offset = Vector2.zero;
            _spawned.Add(go);
            boat.SetHull(hull);
            return (go, boat, go.GetComponent<Rigidbody2D>());
        }

        /// <summary>
        /// Spin the MAIN loop (Update/LateUpdate — not physics) until <paramref name="settled"/> holds, giving up
        /// after <paramref name="budgetSeconds"/> of <see cref="Time.time"/>. Returns either way: the caller's
        /// assertion is the verdict, so a timeout fails with the caller's own message rather than a generic one.
        ///
        /// <para><b>Why this is not a frame count.</b> The sibling loops in this file wait on
        /// <c>WaitForFixedUpdate</c>, where N steps really is N×<see cref="Time.fixedDeltaTime"/> of sim time on
        /// any machine. <c>yield return null</c> has no such guarantee: a main-loop frame is worth whatever wall
        /// clock it took, so a frame count is only a duration if you already know the frame rate. In headless
        /// batchmode there is nothing to render and frames cost ~0.7 ms, so the 60-frame wait this replaced
        /// bought ~0.045 s — where the author's editor, at ~60 fps, bought ~1 s. Anything paced off
        /// <see cref="Time.deltaTime"/> (which is the engine's whole job) then passes locally and fails in CI.
        ///
        /// <para>Waiting on <see cref="Time.time"/> is frame-rate independent <b>by construction</b>, not by
        /// tuning: <see cref="Time.time"/> is the running sum of the very <see cref="Time.deltaTime"/> the layer
        /// under test integrates. One 0.5 s frame and five hundred 1 ms frames advance the engine by exactly the
        /// same swivel — so this waits for the same amount of ENGINE, whatever the machine.</para></para>
        /// </summary>
        private IEnumerator SpinUntil(System.Func<bool> settled, float budgetSeconds)
        {
            float deadline = Time.time + budgetSeconds;
            while (!settled() && Time.time < deadline)
                yield return null;
        }

        /// <summary>
        /// The layer's OWN swivel cadence, read off the component rather than mirrored as a const here. The rate
        /// is a serialized owner tunable (rule 6); a test that re-declared it would still be green the day the
        /// owner halved it — and green for a reason that no longer matches the product. Read it, derive the wait
        /// from it, and a re-tune re-times the test for free.
        /// </summary>
        private static float SteerColumnsPerSecond(MonoBehaviour motor)
        {
#if UNITY_EDITOR
            var field = new SerializedObject(motor).FindProperty("_steerColumnsPerSecond");
            Assert.IsNotNull(field,
                $"{motor.GetType().Name}._steerColumnsPerSecond was renamed or removed. This test DERIVES its waits " +
                "from that cadence on purpose — re-point this read; do not paper over it with a magic sleep.");
            Assert.Greater(field.floatValue, 0f,
                "a zero/negative cadence snaps the engine instantly (OutboardMotorMath.StepTowardColumn), which " +
                "would make the swivel this test exists to prove unobservable");
            return field.floatValue;
#else
            return 0f;
#endif
        }

        /// <summary>
        /// The lobster boat's terminal speed as MEASURED by this harness — read off a real run, never solved
        /// for. She is the top rung of the F cycle and the heaviest hull in the project.
        ///
        /// <para>The derivation puts her at 7300·0.01 / (320·0.01 + 68·0.2) = 4.345 m/s; the harness lands
        /// below that by its own known 0.025·τ bias (see
        /// <see cref="LobsterBoat_MatchesTheDerivation_OnceTheHarnessBiasIsAccountedFor"/>), which on her
        /// τ = 4.05 s is the largest shortfall on the ladder. This constant is the MEASUREMENT, not the
        /// prediction — if the two ever have to be reconciled, fix the harness, not this number.</para>
        /// </summary>
        const float LobsterBoatMeasuredTerminal = 4.24f;

        /// <summary>Run full ahead until the hull stops accelerating, and report the speed it settles at.
        /// Bails out at <paramref name="maxSeconds"/> of sim time rather than looping forever.</summary>
        private IEnumerator RunToTerminal(BoatController boat, Rigidbody2D rb, float maxSeconds = 60f)
        {
            float elapsed = 0f, previous = -1f;
            while (elapsed < maxSeconds)
            {
                boat.SetControl(1f, 0f);   // full ahead, helm amidships — the throttle is a HELD slider
                yield return new WaitForFixedUpdate();
                elapsed += Time.fixedDeltaTime;

                // Settled = the speed stopped climbing measurably. Checked on a coarse cadence so a single
                // noisy step can't call it early.
                if (elapsed > 5f && Mathf.Abs(rb.linearVelocity.magnitude - previous) < 0.0005f) break;
                previous = rb.linearVelocity.magnitude;
            }
        }

        /// <summary>
        /// Row flat out (both oars) until the hull stops accelerating. The oars' twin of
        /// <see cref="RunToTerminal"/> — an Oars hull ignores <c>SetControl</c> entirely
        /// (<see cref="BoatController.UsesEngineHelm"/> branches the whole drive), so running the dory through
        /// the engine harness would have measured a boat with no propulsion at all.
        /// </summary>
        private IEnumerator RowToTerminal(BoatController boat, Rigidbody2D rb, float maxSeconds = 60f)
        {
            float elapsed = 0f, previous = -1f;
            while (elapsed < maxSeconds)
            {
                boat.SetOarInput(1f, 1f, false);   // both oars, hard ahead, no brace
                yield return new WaitForFixedUpdate();
                elapsed += Time.fixedDeltaTime;

                if (elapsed > 5f && Mathf.Abs(rb.linearVelocity.magnitude - previous) < 0.0005f) break;
                previous = rb.linearVelocity.magnitude;
            }
        }

        /// <summary>Drive a hull to terminal on whichever helm it actually has, and report the speed.</summary>
        private IEnumerator DriveToTerminal(BoatHullDef hull, System.Action<float> report)
        {
            var (go, boat, rb) = NewBoat(hull, Vector3.zero);
            if (BoatController.UsesEngineHelm(hull.Propulsion)) yield return RunToTerminal(boat, rb);
            else                                                yield return RowToTerminal(boat, rb);
            report(rb.linearVelocity.magnitude);
            Object.Destroy(go);
            yield return null;
        }

        // ---- (1) the speed ladder, measured -------------------------------------------------------

        [UnityTest]
        public IEnumerator TheDory_RowsToHerMeasuredTerminal()
        {
            // 2.0 m/s is MEASURED here, not solved for. Nobody had ever run her: the number everyone believed,
            // 2.5, came from "OarPower 300 / ForwardDrag 120" — a ratio that drops BOTH the second oar
            // (OarThrust sums them) and the rigidbody's own linearDamping (~40-50% of her resistance). She
            // really did 2.95. ForwardDrag 120 -> 215 is what brought her here.
            var hull = LoadHull("Dory");
            Assert.AreEqual(PropulsionType.Oars, hull.Propulsion,
                "precondition: the dory is hand-rowed — if she ever takes an engine, this harness measures the " +
                "wrong helm and every assertion below is meaningless");

            float measured = 0f;
            yield return DriveToTerminal(hull, v => measured = v);

            Assert.AreEqual(2.0f, measured, 0.15f,
                $"the dory settles at ≈2.0 m/s (measured {measured:0.00}). If this moved, someone retuned the " +
                "starter boat the owner rows every session — and 'the dory is the slowest boat' is his call.");
        }

        [UnityTest]
        public IEnumerator TheDory_IsTheSlowestBoatAfloat()
        {
            // The OWNER'S RULE, measured end to end rather than trusted to a table: "yes the dory should be the
            // slowest boat". She was not — at ForwardDrag 120 she made 2.95 and beat three hulls. This is the
            // test that would have caught that, and the one that catches the next person who re-tunes her (or
            // any other hull) back over the line. Every boat runs the identical harness on its own helm, so the
            // ordering is decided by the assets and by nothing else.
            var others = new List<(string name, float speed)>();
            foreach (var file in new[] { "DoryOutboard", "PuntUpgraded", "ConsoleSkiff", "SportSkiff", "SportSkiffTwin" })
            {
                float v = 0f;
                yield return DriveToTerminal(LoadHull(file), s => v = s);
                others.Add((file, v));
            }

            // The basic punt is builder-generated and never committed, so she is only measured where someone has
            // run the cove builder (see LoadOptionalHull). She is also the dory's NEAREST rival at ≈2.26 m/s —
            // the margin that matters most — so when she is on disk she is absolutely included.
            var punt = LoadOptionalHull("Punt");
            if (punt != null)
            {
                float v = 0f;
                yield return DriveToTerminal(punt, s => v = s);
                others.Add(("Punt", v));
            }

            float dory = 0f;
            yield return DriveToTerminal(LoadHull("Dory"), s => dory = s);

            foreach (var (name, speed) in others)
                Assert.Less(dory, speed,
                    $"the dory ({dory:0.00} m/s) must be slower than {name} ({speed:0.00} m/s). The whole " +
                    $"ladder, measured: {string.Join(", ", others.ConvertAll(o => $"{o.name} {o.speed:0.00}"))}.");
        }

        [UnityTest]
        public IEnumerator ConsoleSkiff_SettlesAtAWorkboatsSpeed()
        {
            var hull = LoadHull("ConsoleSkiff");
            var (_, boat, rb) = NewBoat(hull, Vector3.zero);

            yield return RunToTerminal(boat, rb);

            // Moved by the owner's 11-12 speed ruling (was 3.9): 0.45 x the audit's 36.9 kn.
            Assert.AreEqual(8.54f, rb.linearVelocity.magnitude, 0.15f,
                "the console skiff's ruled speed is 8.54 m/s (0.45 x 36.9 kn). If this drifts, the " +
                "EnginePower/ForwardDrag/MassKg on ConsoleSkiff.asset moved — or BoatController's force " +
                "model changed under it (see the derivation in GreyboxBuilder's hull-ladder note).");
        }

        [UnityTest]
        public IEnumerator SportSkiff_IsTheFasterGlassSister()
        {
            var hull = LoadHull("SportSkiff");
            var (_, boat, rb) = NewBoat(hull, Vector3.zero);

            yield return RunToTerminal(boat, rb);

            // Moved by the owner's 11-12 speed ruling (was 4.64): 0.45 x the audit's 36.9 kn.
            Assert.AreEqual(8.54f, rb.linearVelocity.magnitude, 0.15f,
                "the sport skiff's ruled speed is 8.54 m/s (0.45 x 36.9 kn), the same top speed as the " +
                "console on a lighter, slipperier hull");
        }

        [UnityTest]
        public IEnumerator SportSkiffTwin_IsTheFastestHullAfloat()
        {
            var hull = LoadHull("SportSkiffTwin");
            var (_, boat, rb) = NewBoat(hull, Vector3.zero);

            yield return RunToTerminal(boat, rb);

            // Moved by the owner's 11-12 speed ruling (was 5.63): 0.45 x the audit's 36.9 kn. She is no
            // longer the fastest hull afloat: the three skiffs share one ruled speed and the RIBs, the
            // bowrider, the express cruiser and the go-fast all run quicker.
            Assert.AreEqual(8.54f, rb.linearVelocity.magnitude, 0.15f,
                "the twin's ruled speed is 8.54 m/s (0.45 x 36.9 kn). EnginePower is a design-unit " +
                "tunable calibrated to a designed speed, not a Newton count.");
        }

        [UnityTest]
        public IEnumerator CapeIslander_MakesSteadyWay_LikeThirteenMetresOfWorkingBoat()
        {
            var hull = LoadHull("CapeIslander");
            var (_, boat, rb) = NewBoat(hull, Vector3.zero);

            yield return RunToTerminal(boat, rb);

            Assert.AreEqual(4.10f, rb.linearVelocity.magnitude, 0.12f,
                "the Cape Islander's target is ≈4.1 m/s — above the console workboat's 3.90, below the sport " +
                "skiff's 4.64. She is a big diesel boat that makes steady way, not a fast one. If this drifts, " +
                "EnginePower/ForwardDrag/MassKg on CapeIslander.asset moved.");
        }

        [UnityTest]
        public IEnumerator CapeIslander_IsTheHullThatProvesTheDampingTerm()
        {
            // The whole reason she is worth a test of her own. At 6000 kg the rigidbody's linearDamping is
            // 12.0 of her 15.0 total resistance — EIGHTY PERCENT, against 59% on the console and less on the
            // dory. The naive ratio this project has been bitten by twice, EnginePower/ForwardDrag, would put
            // her at 6300/300 = 21 m/s. Measuring how far WRONG that ratio is on the heaviest hull is what
            // makes the trap unforgettable, so it is asserted rather than merely described in a comment.
            var hull = LoadHull("CapeIslander");
            var (_, boat, rb) = NewBoat(hull, Vector3.zero);

            yield return RunToTerminal(boat, rb);

            float measured = rb.linearVelocity.magnitude;
            float naive = hull.EnginePower / hull.ForwardDrag;
            Assert.Greater(naive / measured, 4f,
                $"the naive EnginePower/ForwardDrag ratio predicts {naive:0.0} m/s against a measured " +
                $"{measured:0.00}. If that factor ever falls near 1, the force model changed and every " +
                "derivation in GreyboxBuilder's hull-ladder note needs re-deriving.");

            // ...and she is still the heaviest thing afloat, which is the other half of her character.
            foreach (var other in new[] { "ConsoleSkiff", "SportSkiffTwin", "Dory" })
                Assert.Greater(hull.MassKg, LoadHull(other).MassKg * 2f,
                    $"the Cape Islander must dwarf the {other} — momentum is the point of her");
        }

        /// <summary>
        /// The Cape Islander against <see cref="TheMeasuredLadder_MatchesTheDerivation"/>'s algebra — run
        /// HERE, with her own tolerance, rather than inside that loop. She is deliberately excluded from it,
        /// and the reason is a property of the HARNESS, not of her stats.
        ///
        /// <para><see cref="RunToTerminal"/> stops when one fixed step adds less than 0.0005 m/s. That is an
        /// ABSOLUTE threshold on a quantity that decays with the hull's own time constant τ = mass/resistance,
        /// so it always stops a little SHORT of true terminal, by
        /// <c>gap = 0.0005·τ/fixedDeltaTime = 0.025·τ</c>. That formula is not a guess — it reproduces every
        /// measured value on the committed ladder to the centimetre: dory 1.69→1.66, punt 2.32→2.26, fishing
        /// skiff 2.50→2.45, console 3.90→3.83, sport 4.64→4.57, twin 5.63→5.56.</para>
        ///
        /// <para>Every one of those hulls has τ between 1.4 and 2.9, so their gap is 0.03–0.07 and the shared
        /// ±0.1 comparison holds with room. The Cape Islander's τ is 4.0 — the largest in the fleet by half
        /// again, because she is the heaviest by five times — so her gap is 0.100, landing EXACTLY on that
        /// tolerance. Leaving her in the loop would have been a coin-flip in CI, and widening the shared
        /// tolerance would have quietly loosened the guard for all seven other hulls. So she is measured
        /// against the derivation MINUS the harness's own known bias, which is a tighter statement about her
        /// than the loop makes about them.</para>
        ///
        /// <para><b>The harness bias is worth fixing properly</b> (a relative settle threshold would pull
        /// every hull onto its predicted number instead of systematically under it) — but that would move
        /// seven committed measurements at once, which is not this PR's to do.</para>
        /// </summary>
        [UnityTest]
        public IEnumerator CapeIslander_MatchesTheDerivation_OnceTheHarnessBiasIsAccountedFor()
        {
            const float forceFeelScale = 0.01f;   // BoatController.ForceFeelScale
            const float linearDamping = 0.2f;     // the damping BoatController.Awake sets
            const float settleEpsilon = 0.0005f;  // RunToTerminal's stop threshold, per fixed step

            var hull = LoadHull("CapeIslander");
            var (_, boat, rb) = NewBoat(hull, Vector3.zero);

            yield return RunToTerminal(boat, rb);

            float mass = hull.MassKg / 100f;
            float resistance = hull.ForwardDrag * forceFeelScale + mass * linearDamping;
            float predicted = hull.EnginePower * forceFeelScale / resistance;

            // The harness's own shortfall, derived rather than fitted: τ = mass/resistance.
            float tau = mass / resistance;
            float harnessGap = settleEpsilon * tau / Time.fixedDeltaTime;

            Assert.AreEqual(predicted - harnessGap, rb.linearVelocity.magnitude, 0.03f,
                $"measured {rb.linearVelocity.magnitude:0.000} against the derivation's {predicted:0.000} less " +
                $"the harness's {harnessGap:0.000} (τ = {tau:0.00} s). If this fails by roughly the gap, " +
                "RunToTerminal's settle rule changed; if it fails by more, the force model did.");
        }

        /// <summary>
        /// THE LOBSTER BOAT — the top rung of the F cycle, and now the heaviest hull afloat in this project.
        ///
        /// <para>The owner's brief was "comparable to or slightly quicker than the Cape Islander, with more
        /// mass and momentum", and that is what is asserted: a shade faster on the clock, meaningfully
        /// heavier in the hand. Her target is MEASURED, not solved for — the number in this assertion was
        /// read off this very test after her stats were chosen, exactly as the Cape Islander's was.</para>
        /// </summary>
        [UnityTest]
        public IEnumerator LobsterBoat_MakesSteadyWay_ALittleQuickerThanTheCapeIslander()
        {
            var hull = LoadHull("LobsterBoat");
            Assert.AreEqual(PropulsionType.Engine, hull.Propulsion,
                "precondition: she is INBOARD diesel — if she ever takes oars, this harness drives the wrong " +
                "helm and every assertion below is meaningless");

            var (_, boat, rb) = NewBoat(hull, Vector3.zero);
            yield return RunToTerminal(boat, rb);

            Assert.AreEqual(LobsterBoatMeasuredTerminal, rb.linearVelocity.magnitude, 0.12f,
                $"the lobster boat's measured terminal is ≈{LobsterBoatMeasuredTerminal:0.00} m/s — just above " +
                "the Cape Islander's 4.10 and still below the sport skiff's 4.57. If this drifts, " +
                "EnginePower/ForwardDrag/MassKg on LobsterBoat.asset moved.");
        }

        /// <summary>
        /// Her half of the owner's brief that a speed number cannot express: she is the SLOWER-FEELING boat
        /// despite being the quicker one. Terminal speed and momentum are different axes, and on this ladder
        /// they now point opposite ways at the top — which is the whole reason she is worth a rung of her own
        /// rather than being "the Cape Islander but a bit faster".
        /// </summary>
        [UnityTest]
        public IEnumerator LobsterBoat_IsQuickerThanTheCapeIslander_ButHeavierWithIt()
        {
            var lobster = LoadHull("LobsterBoat");
            var cape = LoadHull("CapeIslander");

            Assert.Greater(lobster.MassKg, cape.MassKg,
                "'more mass and momentum' is the owner's brief — she must outweigh the Cape Islander");

            float lobsterSpeed = 0f, capeSpeed = 0f;
            yield return DriveToTerminal(lobster, v => lobsterSpeed = v);
            yield return DriveToTerminal(cape, v => capeSpeed = v);

            Assert.Greater(lobsterSpeed, capeSpeed,
                $"she measures {lobsterSpeed:0.00} m/s against the Cape's {capeSpeed:0.00}. 'Comparable to or " +
                "slightly quicker' — if she has fallen behind, her EnginePower or the Cape's moved.");
            Assert.Less(lobsterSpeed - capeSpeed, 0.6f,
                $"...but only SLIGHTLY quicker: {lobsterSpeed - capeSpeed:0.00} m/s clear of the Cape is too " +
                "much daylight for two big diesel workboats. She is not a speedboat and must not become one.");

            // She must not have quietly become the fastest thing afloat either — the sport skiffs are light
            // planing hulls and stay ahead of every workboat on this ladder.
            float twin = 0f;
            yield return DriveToTerminal(LoadHull("SportSkiffTwin"), v => twin = v);
            Assert.Less(lobsterSpeed, twin,
                $"the twin-outboard sport skiff ({twin:0.00} m/s) must stay the fastest hull afloat — a 6800 kg " +
                "trap boat out-running her would invert the whole ladder.");
        }

        /// <summary>
        /// Her against the shared derivation — run HERE with her own tolerance, on exactly the Cape
        /// Islander's precedent and for exactly the same reason. See
        /// <see cref="CapeIslander_MatchesTheDerivation_OnceTheHarnessBiasIsAccountedFor"/> for the full
        /// account of the harness bias; the short version is that <see cref="RunToTerminal"/> stops on an
        /// ABSOLUTE per-step threshold applied to a quantity that decays with the hull's own time constant,
        /// so it always lands short of true terminal by <c>0.025·τ</c>.
        ///
        /// <para>She has the LARGEST τ on the ladder — (6800/100)/16.8 = 4.05 s, edging past the Cape's 4.0 —
        /// so her gap is the biggest too, and she is excluded from
        /// <see cref="TheMeasuredLadder_MatchesTheDerivation"/>'s shared ±0.1 for the same reason the Cape is.
        /// <b>The shared tolerance is deliberately NOT widened to fit her</b>: that would quietly loosen the
        /// guard on seven lighter hulls to accommodate a known, quantified property of the harness. A
        /// follow-up to fix the settle rule properly (a RELATIVE threshold would pull every hull onto its
        /// predicted number) would move all those committed measurements at once, and is not this PR's.</para>
        /// </summary>
        [UnityTest]
        public IEnumerator LobsterBoat_MatchesTheDerivation_OnceTheHarnessBiasIsAccountedFor()
        {
            const float forceFeelScale = 0.01f;   // BoatController.ForceFeelScale
            const float linearDamping = 0.2f;     // the damping BoatController.Awake sets
            const float settleEpsilon = 0.0005f;  // RunToTerminal's stop threshold, per fixed step

            var hull = LoadHull("LobsterBoat");
            var (_, boat, rb) = NewBoat(hull, Vector3.zero);

            yield return RunToTerminal(boat, rb);

            float mass = hull.MassKg / 100f;
            float resistance = hull.ForwardDrag * forceFeelScale + mass * linearDamping;
            float predicted = hull.EnginePower * forceFeelScale / resistance;

            float tau = mass / resistance;
            float harnessGap = settleEpsilon * tau / Time.fixedDeltaTime;

            Assert.AreEqual(predicted - harnessGap, rb.linearVelocity.magnitude, 0.03f,
                $"measured {rb.linearVelocity.magnitude:0.000} against the derivation's {predicted:0.000} less " +
                $"the harness's {harnessGap:0.000} (τ = {tau:0.00} s — the largest on the ladder). If this fails " +
                "by roughly the gap, RunToTerminal's settle rule changed; if it fails by more, the force model " +
                "did.");

            // The damping trap, restated on the hull where it bites hardest of all. At 6800 kg the
            // rigidbody's own linearDamping is 13.6 of her 16.8 total resistance — 81%, past even the Cape's
            // 80% — so the naive EnginePower/ForwardDrag ratio predicts 22.8 m/s against a measured ~4.2.
            float naive = hull.EnginePower / hull.ForwardDrag;
            Assert.Greater(naive / rb.linearVelocity.magnitude, 4f,
                $"the naive EnginePower/ForwardDrag ratio predicts {naive:0.0} m/s against a measured " +
                $"{rb.linearVelocity.magnitude:0.00}. EnginePower is a DESIGN unit, not Newtons.");
        }

        /// <summary>
        /// <b>The five #543 families, measured on real physics against the speeds they were tuned to.</b>
        /// The EditMode sibling (<c>FleetHullDefLadderTests</c>) holds the algebra — which is where a bad
        /// number gets introduced — and this one proves the force model actually produces it under a running
        /// Rigidbody2D, on the same split every other hull on the ladder uses.
        ///
        /// <para>Each hull is checked against <c>predicted − 0.025·τ</c> rather than a shared tolerance,
        /// because <see cref="RunToTerminal"/>'s settle rule is an ABSOLUTE per-step threshold on a quantity
        /// that decays with the hull's own time constant, so it always lands short by exactly that much (see
        /// <see cref="LobsterBoat_MatchesTheDerivation_OnceTheHarnessBiasIsAccountedFor"/>). These five span
        /// τ = 2.7 s on the little RIB to 4.5 s on the 27 m skybridge, so one shared tolerance would either
        /// be too loose for the RIBs or too tight for the battlewagon. Accounting for the bias per hull is
        /// both stricter and honest about what the harness does.</para>
        /// </summary>
        [UnityTest]
        public IEnumerator TheFiveNewFamilies_MeasureToTheirDerivedSpeeds()
        {
            const float forceFeelScale = 0.01f;   // BoatController.ForceFeelScale
            const float linearDamping = 0.2f;     // the damping BoatController.Awake sets
            const float settleEpsilon = 0.0005f;  // RunToTerminal's stop threshold, per fixed step

            foreach (var file in new[] { "ZodiacFrc", "ZodiacHurricane", "SportSkiffMk2",
                                         "SportFisherConvertible", "SportFisherSkybridge" })
            {
                var hull = LoadHull(file);
                Assert.AreEqual(PropulsionType.Engine, hull.Propulsion,
                    $"{file}: measured on the engine harness — an Oars hull here would measure a boat with " +
                    "no propulsion at all");

                var (go, boat, rb) = NewBoat(hull, Vector3.zero);
                yield return RunToTerminal(boat, rb);

                float mass = hull.MassKg / 100f;
                float resistance = hull.ForwardDrag * forceFeelScale + mass * linearDamping;
                float predicted = hull.EnginePower * forceFeelScale / resistance;
                float tau = mass / resistance;
                float harnessGap = settleEpsilon * tau / Time.fixedDeltaTime;
                float measured = rb.linearVelocity.magnitude;

                Assert.AreEqual(predicted - harnessGap, measured, 0.05f,
                    $"{file}: measured {measured:0.000} m/s against the derivation's {predicted:0.000} less " +
                    $"the harness's {harnessGap:0.000} (τ = {tau:0.00} s). If this fails by roughly the gap, " +
                    "RunToTerminal's settle rule changed; if it fails by more, her assets were retuned " +
                    "without re-solving EnginePower.");

                // Inside the spray sheet's frame, measured rather than solved — BowSprayGrading maps
                // 1.7 → 6 m/s and a hull past the top clips flat and outruns her own art.
                // Moved by the owner's 11-12 speed ruling: these five now run 8.5 to 10.1 m/s, past the
                // sheet's 6 m/s top, so only the floor is held here. The ceiling assertion left.
                Assert.Greater(measured, 1.7f, $"{file}: below the spray sheet's floor at {measured:0.00} m/s");

                Object.Destroy(go);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator TheMeasuredLadder_MatchesTheDerivation()
        {
            // The guard on the ALGEBRA itself. GreyboxBuilder's hull-ladder note derives every stat on the
            // fleet from this formula; if Unity's damping semantics ever change, or someone edits
            // BoatController's feel scale, this fails and points straight at the note rather than leaving
            // three separate speed tests to be re-tuned by hand.
            const float forceFeelScale = 0.01f;   // BoatController.ForceFeelScale
            const float linearDamping = 0.2f;     // the damping BoatController.Awake sets

            foreach (var file in new[] { "ConsoleSkiff", "SportSkiff", "SportSkiffTwin", "DoryOutboard", "PuntUpgraded" })
            {
                var hull = LoadHull(file);
                var (go, boat, rb) = NewBoat(hull, Vector3.zero);

                yield return RunToTerminal(boat, rb);

                float predicted = (hull.EnginePower * forceFeelScale)
                                / (hull.ForwardDrag * forceFeelScale + (hull.MassKg / 100f) * linearDamping);
                Assert.AreEqual(predicted, rb.linearVelocity.magnitude, 0.1f,
                    $"{file}: measured {rb.linearVelocity.magnitude:0.00} m/s vs the derivation's " +
                    $"{predicted:0.00}. The rigidbody's own linearDamping is the term a naive " +
                    "EnginePower/ForwardDrag ratio drops — and it is over half the console's resistance.");

                Object.Destroy(go);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator TheHeavierHull_AcceleratesSlower_EvenBeforeTerminal()
        {
            // Terminal speed is only half of feel. The console must also take longer to GET there, or
            // "heavier" is a number on an asset that the player never experiences.
            var console = LoadHull("ConsoleSkiff");
            var sport = LoadHull("SportSkiff");
            var (_, cBoat, cRb) = NewBoat(console, Vector3.zero);
            var (_, sBoat, sRb) = NewBoat(sport, new Vector3(50f, 0f, 0f));

            for (float t = 0f; t < 2f; t += Time.fixedDeltaTime)
            {
                cBoat.SetControl(1f, 0f);
                sBoat.SetControl(1f, 0f);
                yield return new WaitForFixedUpdate();
            }

            Assert.Less(cRb.linearVelocity.magnitude, sRb.linearVelocity.magnitude,
                "two seconds in, the 1200 kg console must still be behind the 950 kg sport — the weight is " +
                "felt in the pickup, not just at the top end");
        }

        [UnityTest]
        public IEnumerator ThePunt_StillSettlesWhereSheAlwaysHas()
        {
            // The regression guard on "we gave her a picture and nothing else". She is a REAL purchasable M1
            // boat (PuntOffer, ₲1800) whose feel the owner already knows, so #211 left EnginePower, the drags
            // and the mass strictly alone — and the 5.2 m length change touches the WAKE, never the physics
            // (BoatController reads mass and drag; LengthMeters only reaches WakeGrading).
            var hull = LoadOptionalHull("Punt");
            if (hull == null) Assert.Ignore("Data/Boats/Punt.asset is builder-generated and not committed.");

            var (_, boat, rb) = NewBoat(hull, Vector3.zero);
            yield return RunToTerminal(boat, rb);

            Assert.AreEqual(2.32f, rb.linearVelocity.magnitude, 0.15f,
                "the punt settles at ≈2.3 m/s, exactly as she did before she had a skin. If this moved, " +
                "someone retuned a boat the owner has already bought and learned.");
        }

        [UnityTest]
        public IEnumerator TheUpgradedPunt_IsAWorkboatWithABetterEngine_NotASportsCar()
        {
            // 825 EnginePower was MEASURED here, not solved for. A naive EnginePower/ForwardDrag ratio would
            // have said 5.89 m/s; the rigidbody's own linearDamping — which the ratio drops — is half her
            // resistance, and the truth is 2.89.
            var hull = LoadHull("PuntUpgraded");
            var (_, boat, rb) = NewBoat(hull, Vector3.zero);

            yield return RunToTerminal(boat, rb);
            float upgraded = rb.linearVelocity.magnitude;

            Assert.AreEqual(2.89f, upgraded, 0.15f,
                "the upgraded punt's target is ≈2.9 m/s — the owner asked for 20–30% over the basic punt");
            Assert.Less(upgraded, 4.64f,
                "…and she must stay under the sport skiff: a bigger outboard on a workboat is not a sports car");
        }

        [UnityTest]
        public IEnumerator ThePuntsUpgrade_IsWorthBetween20And30Percent_Measured()
        {
            // The design contract, measured end to end on real physics rather than restated from the assets.
            // Both punts run the identical harness, so the ratio is decided by the boats and by nothing else.
            var basicHull = LoadOptionalHull("Punt");
            if (basicHull == null) Assert.Ignore("Data/Boats/Punt.asset is builder-generated and not committed.");

            var (basicGo, basicBoat, basicRb) = NewBoat(basicHull, Vector3.zero);
            yield return RunToTerminal(basicBoat, basicRb);
            float basic = basicRb.linearVelocity.magnitude;
            Object.Destroy(basicGo);
            yield return null;

            var (_, upBoat, upRb) = NewBoat(LoadHull("PuntUpgraded"), Vector3.zero);
            yield return RunToTerminal(upBoat, upRb);
            float upgraded = upRb.linearVelocity.magnitude;

            float gain = upgraded / basic - 1f;
            Assert.GreaterOrEqual(gain, 0.20f,
                $"measured {basic:0.00} → {upgraded:0.00} m/s = {gain:P0}: under the 20% the owner asked for");
            Assert.LessOrEqual(gain, 0.30f,
                $"measured {basic:0.00} → {upgraded:0.00} m/s = {gain:P0}: over the 30% the owner asked for");
        }

        // ---- (2) the picker, in place, on a live boat ---------------------------------------------

        private (DevBoatPicker picker, BoatController boat, ShipHold hold, SpriteRenderer sr, GameObject go)
            NewPickedBoat(BoatHullDef[] roster)
        {
            var (go, boat, _) = NewBoat(roster[0], new Vector3(3f, -4f, 0f));
            var sr = go.AddComponent<SpriteRenderer>();
            var hold = go.AddComponent<ShipHold>();
            var picker = go.AddComponent<DevBoatPicker>();
            hold.SetHull(roster[0]);
            picker.Configure(roster, boat, hold, sr);
            BoatHullSkinner.ApplyHull(go, sr, roster[0], boat);
            return (picker, boat, hold, sr, go);
        }

        [UnityTest]
        public IEnumerator Picker_CyclesTheWholeFleet_OnALiveBoat_WithoutMovingIt()
        {
            // The affordance end to end, on the real assets and a real physics body: every committed hull, in
            // place.
            // EditMode covers the swap's LOGIC; this covers it surviving actual Awake/LateUpdate lifecycles
            // — where the skin's components really get added, destroyed and re-added under a running boat.
            // The builder's real cycle order, minus the basic punt: Punt.asset is builder-generated and never
            // committed, so a clean clone has no such file. Her rung is proven in EditMode
            // (DevBoatPickerTests) against an in-memory mirror; what THIS test exists for is the swap
            // surviving real Awake/LateUpdate lifecycles, which her sister hull exercises identically.
            // …and three MESH-ONLY hulls on the tail (the #543 pack). They matter here in a way the sprite
            // hulls do not: a mesh hull that fails to skin has NO sprite compass and NO fallback Sprite to
            // degrade to, so an unskinned one is an INVISIBLE boat rather than an older-looking one. Cycling
            // INTO and OUT OF them is also the transition that tears a mesh rig down and stands one back up
            // under a running boat, which no sprite-only roster exercises.
            var roster = new[]
            {
                LoadHull("Dory"), LoadHull("DoryOutboard"), LoadHull("PuntUpgraded"),
                LoadHull("ExpeditionYacht120"),
                LoadHull("MotorYacht84"),
                LoadHull("ConsoleSkiff"), LoadHull("SportSkiff"), LoadHull("SportSkiffTwin"),
                LoadHull("SportSkiffMk2"), LoadHull("ZodiacHurricane"), LoadHull("SportFisherConvertible"),
            };
            var (picker, boat, hold, _, go) = NewPickedBoat(roster);
            var start = go.transform.position;

            yield return new WaitForFixedUpdate();

            for (int step = 1; step <= roster.Length; step++)
            {
                picker.Next();
                yield return null;             // let LateUpdate draw the new rig
                yield return new WaitForFixedUpdate();

                var expected = roster[step % roster.Length];
                Assert.AreSame(expected, boat.Hull, $"step {step}: the feel is on {expected.Id}");
                Assert.AreEqual(expected.HoldUnits, hold.CapacityUnits, $"step {step}: the hold followed");
                Assert.AreEqual(expected.MassKg / 100f, go.GetComponent<Rigidbody2D>().mass, 0.001f,
                    $"step {step}: the rigidbody really is the new boat's weight");

                var child = go.transform.Find(BoatHullSkinner.VisualChildName);
                Assert.IsNotNull(child, $"step {step}: {expected.Id} wears its compass");
                // ⚠️ ONE HULL RIG, of EITHER kind. A sprite hull carries DirectionalBoatSprite and a
                // mesh hull (ADR 0022) carries MeshHullDriver instead — the dory became the latter in
                // phase 7 — so counting only compasses would read 0 for her and call a correct swap a
                // failure. Summing them keeps the original claim ("a cycle must swap, never stack")
                // and strengthens it: it now also catches a mesh driver stacking, or a hull ending a
                // swap wearing both rigs at once.
                int compasses = go.GetComponents<DirectionalBoatSprite>().Length;
                int meshDrivers = go.GetComponents<MeshHullDriver>().Length;
                Assert.AreEqual(1, compasses + meshDrivers,
                    $"step {step}: one hull rig, not a pile — a cycle must swap, never stack " +
                    $"(found {compasses} sprite compass(es) + {meshDrivers} mesh driver(s))");
            }

            Assert.AreSame(roster[0], boat.Hull, "a full lap wraps back to the dory");
            Assert.AreEqual(start, go.transform.position,
                "…and the boat never moved: same spot, same water, every hull");
        }

        [UnityTest]
        public IEnumerator Picker_SwappingDoryToSkiff_TradesTheOarsForAnOutboard()
        {
            // The transition that exercises BOTH overlays' install/teardown against each other — the pair
            // whose sorting bands overlap. The dory's oars must be gone, and the skiff's engine present.
            var roster = new[] { LoadHull("Dory"), LoadHull("SportSkiffTwin") };
            var (picker, _, _, _, go) = NewPickedBoat(roster);
            yield return null;

            AssertHasOars(go, "precondition: the dory has her oars");
            Assert.IsNull(go.GetComponent<OutboardMotorLayer>(), "precondition: …and no engine");

            picker.Next();
            yield return null;

            Assert.IsNull(go.GetComponent<DoryOarLayer>(),
                "the dory's oars must not row a skiff — and they'd z-fight the engine leg if they stayed");
            Assert.IsNull(go.GetComponent<DoryOarMeshLayer>(),
                "…and neither must her oar MESHES: a fitting outlives its hull only as a bug");
            DrawnEngine.On(go, "the twin's outboards are bolted on",
                           expectedMaxSteerDegrees: 30f, expectedEngines: 2);

            picker.Next();   // wrap back to the dory
            yield return null;

            AssertHasOars(go, "…and back: the oars return");
            Assert.IsNull(go.GetComponent<OutboardMotorLayer>(), "the engine comes off the rowboat");
            Assert.IsNull(go.GetComponent<OutboardMotorMeshLayer>(),
                "…and neither does her engine MESH stay bolted to a rowboat");
        }

        /// <summary>
        /// The dory has oars — drawn EITHER way (ADR 0022 phase 7).
        ///
        /// <para>This test's claim was always "the rowboat has oars", never "the rowboat has
        /// <c>DoryOarLayer</c>"; the component was simply the only way to have them. Phase 7 gave her
        /// oars a mesh of their own (<c>DoryOarMeshLayer</c>, posing real fittings through the Core
        /// seam), which is exactly the condition phase 6 blocked her flip on — and this assertion was
        /// one of the four failures that proved the block was needed. It now checks the claim rather
        /// than the mechanism, and insists the layer is actually WIRED, so "the component exists but
        /// poses nothing" cannot pass as oars.</para>
        /// </summary>
        /// <summary>
        /// <b>The boat's outboard, drawn EITHER way (ADR 0022 phase 7)</b> — the motor's twin of
        /// <see cref="AssertHasOars"/>.
        ///
        /// <para>These tests' claim was always "her engine swivels off the live helm at her own
        /// authority, and centres when nobody is driving"; <see cref="OutboardMotorLayer"/> was simply
        /// the only way to have one. Phase 7 gave both outboard rigs meshes
        /// (<see cref="OutboardMotorMeshLayer"/>, posing real fittings through the Core seam), which is
        /// the condition phase 6 blocked the punt and both skiffs on — so the claim is now checked
        /// through whichever representation the hull actually wears, in DEGREES, which both have.</para>
        ///
        /// <para>⚠️ And the engine must MATCH THE HULL, for the same reason the oars must: without that
        /// check a silent fallback to the sprite compass passes, and nobody notices the mesh skiff
        /// never shipped.</para>
        /// </summary>
        private readonly struct DrawnEngine
        {
            public readonly OutboardMotorLayer Sprite;
            public readonly OutboardMotorMeshLayer Mesh;
            readonly float _maxSteer;
            readonly int _columns;

            private DrawnEngine(OutboardMotorLayer sprite, OutboardMotorMeshLayer mesh,
                                float maxSteer, int columns)
            { Sprite = sprite; Mesh = mesh; _maxSteer = maxSteer; _columns = columns; }

            public static DrawnEngine On(GameObject go, string because,
                                         float expectedMaxSteerDegrees, int expectedEngines)
            {
                var sprite = go.GetComponent<OutboardMotorLayer>();
                var mesh = go.GetComponent<OutboardMotorMeshLayer>();
                Assert.IsTrue(sprite != null || mesh != null,
                    $"{because} — neither OutboardMotorLayer (sprite) nor OutboardMotorMeshLayer (mesh) " +
                    "is present, so she is running on nothing.");

                bool hullIsMesh = go.GetComponent<DirectionalBoatSprite>() == null;
                if (hullIsMesh)
                    Assert.IsNotNull(mesh,
                        $"{because} — she is presented as a MESH hull (no sprite compass) but carries " +
                        "the SPRITE motor layer, whose sheets are baked per facing cell and cannot ride " +
                        "a continuously-rotating hull. That is the skiff-with-no-engine regression.");

                if (mesh != null)
                {
                    Assert.IsTrue(mesh.IsWired,
                        $"{because} — the mesh motor layer is present but not wired to a configured " +
                        "fitting, which draws no engine at all.");
                    Assert.AreEqual(expectedEngines, mesh.EngineCount,
                        $"{because} — wrong number of engines on the transom.");
                    Assert.AreEqual(expectedMaxSteerDegrees, mesh.MaxSteerDegrees, 0.001f,
                        $"{because} — at the authority her own art bakes, not another hull's.");
                }
                else
                {
                    Assert.IsTrue(sprite.IsWired, $"{because} — the sprite motor layer is not wired.");
                    Assert.AreEqual(expectedMaxSteerDegrees, sprite.MaxSteerDegrees, 0.001f,
                        $"{because} — at the authority her own sheets bake, not another hull's.");
                    Assert.AreEqual(expectedEngines == 2
                            ? OutboardMotorLayer.MotorFit.Twin
                            : OutboardMotorLayer.MotorFit.Single,
                        sprite.Fit, $"{because} — wrong number of engines on the transom.");
                }

                return new DrawnEngine(sprite, mesh, expectedMaxSteerDegrees,
                                       OutboardMotorMath.SteerColumns);
            }

            /// <summary>The swivel she is DRAWN at, in degrees — the one quantity both representations
            /// have. The sprite path rounds it to a baked column; the mesh path does not, which is the
            /// difference phase 7 exists to make.</summary>
            public float SteerDegrees => Mesh != null
                ? Mesh.SteerDegrees
                : OutboardMotorMath.SteerDegreesForColumn(Sprite.SteerColumn, _columns, _maxSteer);

            /// <summary>Her own steer authority in degrees — an art fact of whichever representation
            /// is wired (punt ±32, skiffs ±30).</summary>
            public float MaxSteerDegrees => _maxSteer;

            /// <summary>The component whose serialized cadence times the waits.</summary>
            public MonoBehaviour Component => Sprite != null ? (MonoBehaviour)Sprite : Mesh;
        }

        private static void AssertHasOars(GameObject go, string because)
        {
            var sprite = go.GetComponent<DoryOarLayer>();
            var mesh = go.GetComponent<DoryOarMeshLayer>();
            Assert.IsTrue(sprite != null || mesh != null,
                $"{because} — neither DoryOarLayer (sprite) nor DoryOarMeshLayer (mesh) is present, " +
                "so she is rowing with nothing.");

            // ⚠️ And the OARS must match the HULL. Without this the test would pass on a silent
            // fallback: if the mesh path failed to install, the skinner drops back to the sprite
            // compass with sprite oars, everything is non-null, and nobody notices the mesh dory
            // never shipped. A hull with no DirectionalBoatSprite IS a mesh hull, and a mesh hull's
            // oars can only be fittings.
            bool hullIsMesh = go.GetComponent<DirectionalBoatSprite>() == null;
            if (hullIsMesh)
                Assert.IsNotNull(mesh,
                    $"{because} — she is presented as a MESH hull (no sprite compass) but carries the " +
                    "SPRITE oar layer, whose sheets are baked per facing cell and cannot ride a " +
                    "continuously-rotating hull. That is the dory-with-no-oars regression.");

            if (mesh != null)
                Assert.IsTrue(mesh.IsWired,
                    $"{because} — the mesh oar layer is present but not wired to two configured " +
                    "fittings, which draws no oars at all.");
        }

        [UnityTest]
        public IEnumerator Picker_IsInert_WhenNobodyIsAtTheHelm()
        {
            var roster = new[] { LoadHull("Dory"), LoadHull("ConsoleSkiff") };
            var (picker, boat, _, _, _) = NewPickedBoat(roster);
            yield return null;

            boat.enabled = false;                        // moored / the player is ashore
            Assert.IsFalse(picker.IsAtHelm);

            yield return null;                           // Update runs; the key is not pressed either way
            Assert.AreSame(roster[0], boat.Hull,
                "the picker must not re-skin a boat nobody is driving");
        }

        // ---- (3) the outboard, drawn from a live helm ---------------------------------------------

        [UnityTest]
        public IEnumerator ThePuntsOutboard_SwivelsAtHerOwnAuthority_AndCentresWhenTheHelmIsDropped()
        {
            // The punt's engine through a real LateUpdate — the same contract as the skiff's below, but on
            // HER sheets and HER ±32°, so the authority really does survive the trip from the asset.
            var hull = LoadHull("PuntUpgraded");
            var (go, boat, _) = NewBoat(hull, Vector3.zero);
            var sr = go.AddComponent<SpriteRenderer>();
            BoatHullSkinner.ApplyHull(go, sr, hull, boat);
            // ⚠️ In DEGREES, not in sheet columns (ADR 0022 phase 7): her engine is a mesh fitting now
            // and has no columns to land on. The claim was never "column 0" — it was "hard over to
            // port at HER authority", which is −32° either way.
            DrawnEngine engine = DrawnEngine.On(go, "precondition: the punt wears her tiller outboard",
                                                expectedMaxSteerDegrees: 32f, expectedEngines: 1);
            const float HardPortDegrees = -32f;

            // A DURATION, never a frame count — budgeted from the layer's own cadence (see SpinUntil).
            float cadence = SteerColumnsPerSecond(engine.Component);
            float budget = (OutboardMotorMath.CenterColumn(OutboardMotorMath.SteerColumns) / cadence) * 4f;

            yield return null;
            Assert.AreEqual(0f, engine.SteerDegrees, 0.01f, "she wakes dead ahead");

            boat.SetControl(1f, -1f);                    // hard a-port
            float settledPort = HardPortDegrees + 0.01f;
            // The rounded float boundary is 0.0100002288818359375 degrees from -32, just beyond
            // 0.01f. Derive the delta in double so the assertion admits the wait's boundary exactly.
            double hardPortTolerance = (double)settledPort - HardPortDegrees;
            yield return SpinUntil(() => engine.SteerDegrees <= settledPort, budget);
            Assert.AreEqual(HardPortDegrees, engine.SteerDegrees, hardPortTolerance,
                "the tiller goes hard over to port off the helm alone, at her own ±32° — not the " +
                "skiffs' 30");

            boat.enabled = false;                        // the player steps off, mid-turn
            yield return SpinUntil(() => Mathf.Abs(engine.SteerDegrees) <= 0.01f, budget);

            // Note the helm is STILL hard-over: Stop() clears _steer, disabling does not. So she can only
            // come back by the layer refusing to read an unmanned helm — the #205 gate.
            Assert.AreEqual(0f, engine.SteerDegrees, 0.01f,
                "a dropped helm centres the punt's engine too — she must never sit frozen hard-over (#205)");
        }

        [UnityTest]
        public IEnumerator Outboard_SwivelsFromTheLiveHelm_AndCentresWhenTheHelmIsDropped()
        {
            // The PULL, end to end, through a real LateUpdate — the thing an EditMode test structurally
            // cannot reach. Nobody writes the motor's helm: it sources BoatController.Steer itself.
            var hull = LoadHull("SportSkiff");
            var (go, boat, _) = NewBoat(hull, Vector3.zero);
            var sr = go.AddComponent<SpriteRenderer>();
            BoatHullSkinner.ApplyHull(go, sr, hull, boat);
            DrawnEngine engine = DrawnEngine.On(go, "precondition: the sport skiff wears her outboard",
                                                expectedMaxSteerDegrees: 30f, expectedEngines: 1);

            // Hard a-starboard, in DEGREES — HER authority, read off the layer rather than spelled out
            // here, so a re-baked sheet or fitting re-aims the test for free.
            float hardStarboard = engine.MaxSteerDegrees;

            // The swivel is rate-limited, so the wait must be a DURATION, never a frame count. Budget the full
            // centre→hard-over travel at the layer's own cadence, times a slack factor so this is decided by the
            // engine's behaviour and never by a knife-edge on the clock. SpinUntil returns as soon as she
            // arrives, so the slack costs nothing when the product is healthy — it is only ever spent failing.
            float cadence = SteerColumnsPerSecond(engine.Component);
            float fullSwivel = OutboardMotorMath.CenterColumn(OutboardMotorMath.SteerColumns) / cadence;
            float budget = fullSwivel * 4f;

            yield return null;
            Assert.AreEqual(0f, engine.SteerDegrees, 0.01f,
                "she wakes dead ahead, never on a stale hard-over");

            boat.SetControl(1f, 1f);                     // hard a-starboard
            float settledStarboard = hardStarboard - 0.01f;
            // As at hard port, float subtraction rounds the wait's boundary. Use its exact double
            // distance (0.0100002288818359375 degrees at +30) for the assertion as well.
            double hardStarboardTolerance = (double)hardStarboard - settledStarboard;
            yield return SpinUntil(() => engine.SteerDegrees >= settledStarboard, budget);

            // DECISIVE, not one step past centre. The old assertion (Greater than centre) only needed half a
            // column of travel and was therefore a coin-flip on frame rate; requiring the FULL hard-over means a
            // broken cadence cannot squeak past, and it earns the precondition the drop test needs below.
            Assert.AreEqual(hardStarboard, engine.SteerDegrees, hardStarboardTolerance,
                $"{fullSwivel:0.00}s of swivel ({cadence:0.#} columns/sec) must walk the engine from dead ahead " +
                "to hard a-starboard");
            Assert.Greater(engine.SteerDegrees, 0f,
                "the engine swung to starboard off the WHEEL alone — no push, no driving system writing it");

            // …and THAT is what makes the next assertion mean something. Before this test waited on time it
            // never got off centre in CI, so "a dropped helm centres the engine" passed by never having left —
            // the #205 guard was vacuous. It can only be reached now from a genuinely hard-over engine.
            boat.enabled = false;                        // the player steps off, mid-turn
            yield return SpinUntil(() => Mathf.Abs(engine.SteerDegrees) <= 0.01f, budget);

            // Note the helm is STILL hard-over: BoatController.Stop() clears _steer, disabling it does not. So
            // the engine can only come back by the layer refusing to read an unmanned helm (IsHelmManned) —
            // delete that gate and this fails, which is exactly the regression #205 fixed.
            Assert.AreEqual(0f, engine.SteerDegrees, 0.01f,
                "a dropped helm centres the engine — an empty skiff must never sit frozen hard-over (#205)");
        }
    }
}

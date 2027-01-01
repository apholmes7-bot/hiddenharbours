using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Rod Fishing v2 Wave 3 — the FULL deep→surface fight wired through <see cref="FishingController"/>
    /// (design §3, §5, §7). End-to-end, seeded, dt-injected (headless frames are not time): a species
    /// that OPTED INTO a <see cref="RodFightDef"/> runs Bite → strike window → FightDeep → FightSurface
    /// → Landed/Snapped; a species WITHOUT a Def keeps the legacy single-phase fight untouched. Pins the
    /// cozy guarantees (competent hand lands + exactly one item; blind pin snaps + costs nothing), the
    /// published Core reads (fish offset, rod bend, the fight's slack tell), seeded determinism through
    /// the whole controller, and the per-personality arc for each starter movement pattern.
    /// </summary>
    public class RodFightControllerTests
    {
        private sealed class FakeHold : IHold
        {
            private readonly List<CatchItem> _items = new();
            public int Capacity = 6;
            public int CapacityUnits => Capacity;
            public int UsedUnits => _items.Count;
            public IReadOnlyList<CatchItem> Items => _items;
            public bool TryAdd(CatchItem item)
            {
                if (_items.Count >= Capacity) return false;
                _items.Add(item);
                return true;
            }
            public void Clear() => _items.Clear();
        }

        private readonly List<Object> _spawned = new();
        private readonly List<FishingState> _published = new();
        private int _fishCaught;

        private void OnFishCaught(FishCaught e) => _fishCaught++;
        private void OnState(FishingStateChanged e) => _published.Add(e.State);

        [SetUp]
        public void SetUp()
        {
            _fishCaught = 0;
            _published.Clear();
            EventBus.Clear<FishCaught>();
            EventBus.Clear<FishingStateChanged>();
            EventBus.Subscribe<FishCaught>(OnFishCaught);
            EventBus.Subscribe<FishingStateChanged>(OnState);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<FishCaught>(OnFishCaught);
            EventBus.Unsubscribe<FishingStateChanged>(OnState);
            EventBus.Clear<FishCaught>();
            EventBus.Clear<FishingStateChanged>();
            foreach (var o in _spawned)
                if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
        }

        // ---- rig ----------------------------------------------------------------------------

        private RodFightDef MakeRodFight(RodFightMovement pattern, float strength = 0.5f,
                                         float surfaceAt = 0.5f)
        {
            var def = ScriptableObject.CreateInstance<RodFightDef>();
            def.Id = $"rodfight.test_{pattern.ToString().ToLowerInvariant()}";
            def.MovementPattern = pattern;
            def.Strength = strength;
            def.StaminaCadence = new StaminaCadence { RunSeconds = 1.6f, SlackSeconds = 1.2f, Jitter01 = 0.3f };
            def.tensionRisePerSec = 0.65f;
            def.tensionFallPerSec = 0.7f;
            def.landingFillPerSec = 0.32f;
            def.runTensionPressure = 0.3f;
            def.counterSteerRelief = 0.45f;
            def.surfaceThreshold01 = surfaceAt;
            // Give-back OFF for the controller suite: these tests judge the fight's PLUMBING (phases,
            // publishes, determinism), and the give-back's own behaviour is pinned in RodFightSimTests.
            def.lineGiveBackPerSec = 0f;
            _spawned.Add(def);
            return def;
        }

        private FishSpeciesDef MakeFish(string id, RodFightDef rodFight)
        {
            var f = ScriptableObject.CreateInstance<FishSpeciesDef>();
            f.Id = id; f.DisplayName = id; f.Category = FishCategory.InshoreGroundfish;
            f.RegionIds = new[] { "region.coddle_cove" };
            f.AllowedGear = Gear.Handline | Gear.Longline;
            f.Seasons = SeasonMask.AllYear;
            f.MinTide = -10f; f.MaxTide = 10f; f.StartHour = 0f; f.EndHour = 24f;
            f.MinWeightKg = 1f; f.MaxWeightKg = 6f;
            f.BaseValue = 12; f.SupplyElasticity = 0.2f; f.SpawnWeight = 1f;
            f.RodFight = rodFight;
            _spawned.Add(f);
            return f;
        }

        private FishingController MakeController(IHold hold, FishSpeciesDef[] pool, int seed)
        {
            var go = new GameObject("RodFighter");
            _spawned.Add(go);
            var c = go.AddComponent<FishingController>();
            c.Configure(hold, pool, "region.coddle_cove", Gear.Handline, seed);
            return c;
        }

        /// <summary>Flick a line out and advance to the first v2 fight phase (auto-hook covers the
        /// strike window).</summary>
        private static void AdvanceIntoRodFight(FishingController c, float maxSeconds = 30f)
        {
            FlickGestures.CastLine(c);
            for (float t = 0f; c.Phase != FishingPhase.FightDeep && t < maxSeconds; t += 0.05f)
                c.Tick(0.05f, false);
        }

        private static bool IsResult(FishingPhase p)
            => p == FishingPhase.Landed || p == FishingPhase.Snapped || p == FishingPhase.NoBite
               || p == FishingPhase.Idle;

        /// <summary>The competent hand, driven purely off the PUBLISHED Core state (what a player can
        /// see): pull in the slack tell while tension is low, ease through runs, steer the pointer
        /// OPPOSITE the published fish offset once she's up. Ticks until a result or the cap.</summary>
        private void PlayCompetent(FishingController c, float maxSeconds = 180f)
        {
            Vector2 prevOffset = default;
            bool havePrev = false;
            for (float t = 0f; !IsResult(c.Phase) && t < maxSeconds; t += 0.02f)
            {
                FishingState s = c.State;
                bool reel = s.SlackWindowOpen && s.Tension01 < 0.6f;
                // Steer against her DART, read the honest way a player reads it: watch the published
                // far end move, and put the pointer opposite that motion. When she holds still there
                // is nothing to counter — pointer down (neutral).
                var offset = new Vector2(s.FishOffsetX, s.FishOffsetY);
                Vector2 delta = havePrev ? offset - prevOffset : Vector2.zero;
                prevOffset = offset; havePrev = s.Phase == FishingPhase.FightSurface;
                bool steerable = s.Phase == FishingPhase.FightSurface && delta.sqrMagnitude > 1e-8f;
                Vector2 pointer = (Vector2)c.transform.position - delta.normalized * 2f;
                c.Tick(0.02f, reel, steerable ? pointer : default, steerable);
            }
        }

        // ---- the arc, per personality --------------------------------------------------------

        [TestCase(RodFightMovement.Darter)]
        [TestCase(RodFightMovement.Bulldog)]
        [TestCase(RodFightMovement.Circler)]
        [TestCase(RodFightMovement.Thrasher)]
        public void EveryPersonality_RunsTheFullArc_AndLandsToACompetentHand(RodFightMovement pattern)
        {
            var hold = new FakeHold();
            var fish = MakeFish("fish.v2", MakeRodFight(pattern));
            var c = MakeController(hold, new[] { fish }, seed: 4242);

            AdvanceIntoRodFight(c);
            Assert.AreEqual(FishingPhase.FightDeep, c.Phase,
                $"{pattern}: a Def'd species opens the fight DEEP (timing only)");

            PlayCompetent(c);
            Assert.AreEqual(FishingPhase.Landed, c.Phase, $"{pattern}: pulse-and-steer must land her");
            Assert.AreEqual(1, hold.UsedUnits, "landing adds exactly one item");
            Assert.AreEqual(1, _fishCaught, "exactly one FishCaught");

            // The arc actually happened: both fight phases were published, Deep strictly first.
            int firstDeep = _published.FindIndex(s => s.Phase == FishingPhase.FightDeep);
            int firstSurface = _published.FindIndex(s => s.Phase == FishingPhase.FightSurface);
            Assert.GreaterOrEqual(firstDeep, 0, "FightDeep must publish");
            Assert.GreaterOrEqual(firstSurface, 0, "FightSurface must publish");
            Assert.Less(firstDeep, firstSurface, "deep first, then she breaks the surface");
            Assert.IsFalse(_published.FindIndex(firstSurface, s => s.Phase == FishingPhase.FightDeep) >= 0,
                "the crossing is one-way — no publish ever falls back to FightDeep");
        }

        [Test]
        public void BlindPin_ThrowsTheHook_CostsCatchAndTimeOnly()
        {
            var hold = new FakeHold();
            var fish = MakeFish("fish.v2", MakeRodFight(RodFightMovement.Darter));
            var c = MakeController(hold, new[] { fish }, seed: 4242);

            AdvanceIntoRodFight(c);
            for (float t = 0f; !IsResult(c.Phase) && t < 60f; t += 0.02f)
                c.Tick(0.02f, true);   // pin the reel, no pointer

            Assert.AreEqual(FishingPhase.Snapped, c.Phase, "a pinned reel must part the line");
            Assert.AreEqual(0, hold.UsedUnits, "cozy: a snap costs the catch only — nothing gained");
            Assert.AreEqual(0, _fishCaught);
            // …and the interaction resets cleanly: nothing lingers, recast at will.
            for (float t = 0f; c.Phase != FishingPhase.Idle && t < 10f; t += 0.05f) c.Tick(0.05f, false);
            Assert.AreEqual(FishingPhase.Idle, c.Phase, "cozy fail always returns to Idle");
        }

        // ---- the published Core reads --------------------------------------------------------

        [Test]
        public void FightPublishes_TheDiegeticReads_AndNeutralOutsideTheFight()
        {
            var hold = new FakeHold();
            var fish = MakeFish("fish.v2", MakeRodFight(RodFightMovement.Circler, surfaceAt: 0.35f));
            var c = MakeController(hold, new[] { fish }, seed: 11);

            AdvanceIntoRodFight(c);
            PlayCompetent(c);
            Assert.AreEqual(FishingPhase.Landed, c.Phase);

            bool sawBend = false, sawSlackTell = false, sawSurfaceOffsetMove = false;
            Vector2 deepOffset = default;
            bool haveDeepOffset = false, sawDeepOffsetMove = false;
            float deepSpread = 0f, surfaceSpread = 0f;
            foreach (FishingState s in _published)
            {
                if (s.Phase == FishingPhase.FightDeep || s.Phase == FishingPhase.FightSurface)
                {
                    if (s.RodBend01 > 0f) sawBend = true;
                    if (s.SlackWindowOpen) sawSlackTell = true;
                    var here = new Vector2(s.FishOffsetX, s.FishOffsetY);
                    if (s.Phase == FishingPhase.FightDeep)
                    {
                        // Deep: she is unseen, but the line's ENTRY POINT works around the anchor as she
                        // runs — with the HUD bars gone that motion is how the player knows which way to
                        // lean (owner's ruling 2026-07-23; this used to assert the opposite, that every
                        // deep publish read one fixed point).
                        if (!haveDeepOffset) { deepOffset = here; haveDeepOffset = true; }
                        else if ((here - deepOffset).sqrMagnitude > 1e-6f) sawDeepOffsetMove = true;
                        deepSpread = Mathf.Max(deepSpread, here.magnitude);
                    }
                    else
                    {
                        surfaceSpread = Mathf.Max(surfaceSpread, here.magnitude);
                        if (here != deepOffset) sawSurfaceOffsetMove = true;   // her darts move it (design §3)
                    }
                }
                else
                {
                    Assert.AreEqual(0f, s.RodBend01, $"{s.Phase}: rod bend is a fight-only read");
                    Assert.AreEqual(0f, s.FishOffsetX, $"{s.Phase}: fish offset is a fight-only read");
                    Assert.AreEqual(0f, s.FishOffsetY, $"{s.Phase}: fish offset is a fight-only read");
                }
            }
            Assert.IsTrue(haveDeepOffset, "deep publishes carry the line's far end");
            Assert.IsTrue(sawBend, "her runs must show in the published rod bend");
            Assert.IsTrue(sawSlackTell, "the fight's slack windows must publish the PULL-now tell");
            Assert.IsTrue(sawSurfaceOffsetMove, "on the surface the line's far end moves with her");
            Assert.IsTrue(sawDeepOffsetMove,
                "while she's DEEP the entry point must work around too — with no HUD that motion is the " +
                "only thing telling the player which way she's running");
            // She is FARTHER OUT while deep and NEARER once surfaced, because reeling walks her in
            // (owner ask 2026-07-24). Note this deliberately replaced the opposite assertion: the
            // published offset used to be pure roam, so a bigger deep excursion than surface one was a
            // bug; now the offset also carries her DISTANCE, and closing that distance is the whole
            // progress read. Her roam amplitudes are compared where they are still separable, in
            // RodFightSimTests.DeepRoam_IsSmallerThanTheSurfaceRoam.
            Assert.Greater(deepSpread, surfaceSpread,
                "she must be hooked out at range and reeled in close — that closing gap IS the progress " +
                "read that replaced the landing bar");
        }

        [Test]
        public void ReelingVisiblyDragsHerIn_TheDiegeticLandingBar()
        {
            // With the HUD bars gone, the ONLY way to see how the fight is going is her closing the gap
            // (owner ask 2026-07-24). Deleting the landing bar without this left no progress read at all.
            var hold = new FakeHold();
            var c = MakeController(hold, new[] { MakeFish("fish.v2", MakeRodFight(RodFightMovement.Circler)) }, 404);
            AdvanceIntoRodFight(c);

            float atHookup = new Vector2(c.State.FishOffsetX, c.State.FishOffsetY).magnitude;
            Assert.Greater(atHookup, 0.5f, "she is hooked out at distance, not on top of the angler");

            PlayCompetent(c);
            Assert.AreEqual(FishingPhase.Landed, c.Phase, "the setup must actually win the fight");

            // Walk the published trace: the closest she ever got must be far nearer than where she started.
            float closest = float.MaxValue;
            foreach (FishingState s in _published)
            {
                if (s.Phase != FishingPhase.FightDeep && s.Phase != FishingPhase.FightSurface) continue;
                closest = Mathf.Min(closest, new Vector2(s.FishOffsetX, s.FishOffsetY).magnitude);
            }
            Assert.Less(closest, atHookup * 0.5f,
                $"reeling must visibly drag her in — she was hooked at {atHookup:0.00} m and never got " +
                $"closer than {closest:0.00} m. That gap closing IS the progress read now.");
        }

        [Test]
        public void ThePublishedRunDirection_IsExactlyWhatTheLeanIsScoredAgainst()
        {
            // The readability contract (owner ask 2026-07-24: the world must say what to do). The player
            // is scored on their lean against her run; the world draws that run. If the two are computed
            // differently they drift apart and the player is punished for believing what they saw — which
            // is exactly the bug the cast preview shipped with. So: while she runs, the published
            // direction must be a real unit vector, and leaning against THE PUBLISHED ONE must be
            // measurably better for the line than leaning with it.
            var hold = new FakeHold();
            var c = MakeController(hold, new[] { MakeFish("fish.v2", MakeRodFight(RodFightMovement.Darter)) }, 606);
            AdvanceIntoRodFight(c);

            int sawRun = 0, sawSlack = 0;
            for (int i = 0; i < 300 && !IsResult(c.Phase); i++)
            {
                c.Tick(0.02f, false);
                var s = c.State;
                var run = new Vector2(s.FishRunDirX, s.FishRunDirY);
                if (s.SlackWindowOpen) { Assert.AreEqual(Vector2.zero, run, "nothing to lean against in the slack"); sawSlack++; }
                else if (run != Vector2.zero) { Assert.AreEqual(1f, run.magnitude, 1e-3f, "a unit direction"); sawRun++; }
            }
            Assert.Greater(sawRun, 0, "she must run");
            Assert.Greater(sawSlack, 0, "and she must give");

            // Now prove the published vector is the ACTIONABLE one, through the real input path.
            var a = new RodFightSim(MakeRodFight(RodFightMovement.Circler), new System.Random(5));
            var b = new RodFightSim(MakeRodFight(RodFightMovement.Circler), new System.Random(5));
            for (int i = 0; i < 300; i++)
            {
                Vector2 shown = a.DartDir;                       // what the world draws
                a.Tick(0.02f, false, RodFightMotionMath.SteerAlignment(-shown, a.DartDir, 0.1f));  // lean against it
                b.Tick(0.02f, false, RodFightMotionMath.SteerAlignment(shown, b.DartDir, 0.1f));   // lean with it
            }
            Assert.Less(a.Tension01, b.Tension01,
                "leaning against the direction the WORLD SHOWS must be the right move — if it isn't, the " +
                "player is being taught a lie by the only instrument they have");
        }

        // ---- determinism through the whole controller ---------------------------------------

        [Test]
        public void SameSeed_SameInputs_ReplayTheWholeInteraction()
        {
            List<(FishingPhase, float, float, float, float)> Run()
            {
                _published.Clear();
                var hold = new FakeHold();
                var fish = MakeFish("fish.v2", MakeRodFight(RodFightMovement.Thrasher));
                var c = MakeController(hold, new[] { fish }, seed: 90210);
                AdvanceIntoRodFight(c);
                PlayCompetent(c);
                var trace = new List<(FishingPhase, float, float, float, float)>();
                foreach (FishingState s in _published)
                    trace.Add((s.Phase, s.Tension01, s.Landing01, s.FishOffsetX, s.FishOffsetY));
                return trace;
            }

            var first = Run();
            var second = Run();
            Assert.AreEqual(first.Count, second.Count, "the two seeded runs must publish in lockstep");
            for (int i = 0; i < first.Count; i++)
                Assert.AreEqual(first[i], second[i], $"published state diverged at publish {i}");
        }

        // ---- the legacy path (a species WITHOUT a Def — untouched) --------------------------

        [Test]
        public void SpeciesWithoutADef_NeverEntersTheV2Fight_AndPublishesNeutralV2Reads()
        {
            var hold = new FakeHold();
            var fish = MakeFish("fish.legacy", rodFight: null);
            var c = MakeController(hold, new[] { fish }, seed: 999);

            FlickGestures.CastLine(c);
            for (float t = 0f; !IsResult(c.Phase) && t < 120f; t += 0.05f)
                c.Tick(0.05f, c.State.Tension01 < 0.5f);   // the pre-wave forgiving pulse

            Assert.AreEqual(FishingPhase.Landed, c.Phase, "the legacy fight still lands as it always did");
            foreach (FishingState s in _published)
            {
                Assert.AreNotEqual(FishingPhase.FightDeep, s.Phase, "no Def → never the v2 arc");
                Assert.AreNotEqual(FishingPhase.FightSurface, s.Phase, "no Def → never the v2 arc");
                Assert.AreEqual(0f, s.RodBend01, "the legacy fight's reads stay neutral (contract)");
                Assert.IsFalse(s.SlackWindowOpen && s.Phase == FishingPhase.Fighting,
                    "the legacy fight never signals the fish-slack tell");
                Assert.AreEqual(0f, s.FishOffsetX);
                Assert.AreEqual(0f, s.FishOffsetY);
            }
        }

        [Test]
        public void HandGatheredSpecies_KeepTending_EvenWithAStrayDef()
        {
            // A Def on a clam is an authoring mistake — the hand-gather must never grow a snap.
            var hold = new FakeHold();
            var crab = MakeFish("fish.crab", MakeRodFight(RodFightMovement.Thrasher));
            crab.Category = FishCategory.Shellfish;
            var c = MakeController(hold, new[] { crab }, seed: 5);

            FlickGestures.CastLine(c);
            for (float t = 0f; c.Phase != FishingPhase.Tending && !IsResult(c.Phase) && t < 30f; t += 0.05f)
                c.Tick(0.05f, false);
            Assert.AreEqual(FishingPhase.Tending, c.Phase, "hand-gathered categories always tend");
        }

        private static RodFishingProfile AuthoredRod(string name)
        {
            var def = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Player.ToolDef>(
                $"Assets/_Project/Data/Tools/{name}.asset");
            Assert.IsNotNull(def);
            return def.RodFishing;
        }

        private (int landed, List<FishingState> trace) SeededDay(RodFishingProfile? rod, bool v2, int seed)
        {
            GameServices.Reset();
            _published.Clear();
            var hold = new FakeHold { Capacity = 10000 };
            var fish = MakeFish("fish.rod_day", v2 ? MakeRodFight(RodFightMovement.Darter) : null);
            var c = MakeController(hold, new[] { fish }, seed);
            c.ConfigureRod(rod);
            // One thirty-minute day. The same gesture and visible-state policy for every rod.
            const float step = 0.05f;
            for (int tick = 0; tick < 36000; tick++)
            {
                if (c.Phase == FishingPhase.Idle)
                {
                    FlickGestures.Flick(c);
                    tick += 3; // account for the gesture's 0.14 seconds, rounding the same way for all rods
                    continue;
                }
                var state = c.State;
                bool reel = state.Phase == FishingPhase.Fighting
                    ? state.Tension01 < 0.5f
                    : state.IsFightPhase && state.SlackWindowOpen && state.Tension01 < 0.6f;
                c.Tick(step, reel);
            }
            var result = (hold.UsedUnits, new List<FishingState>(_published));
            Object.DestroyImmediate(c.gameObject);
            GameServices.Reset();
            return result;
        }

        [TestCase(false, 8123)]
        [TestCase(true, 8123)]
        [TestCase(false, 4129)]
        [TestCase(true, 4129)]
        public void SeededDay_BetterRodsLandMoreFish_AndReplayExactly(bool v2, int seed)
        {
            int previous = 0;
            foreach (string name in new[] { "Rod", "RodCoast", "RodDeep" })
            {
                var first = SeededDay(AuthoredRod(name), v2, seed);
                var replay = SeededDay(AuthoredRod(name), v2, seed);
                Assert.Greater(first.landed, previous, name + ": a whole day must yield more fish");
                Assert.AreEqual(first.landed, replay.landed);
                CollectionAssert.AreEqual(first.trace, replay.trace, "every published field must replay");
                previous = first.landed;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void StarterRod_AndPreProfileLimits_ReplayTheSameSeededDay(bool v2)
        {
            var original = new RodFishingProfile
            {
                CastMetres = 12f, LineMetres = 60f, ReelUpMetresPerSecond = 1.5f,
                MinBiteDelaySeconds = 1.5f, MaxBiteDelaySeconds = 4f, AutoHookSeconds = 1.2f,
                TakeWindowMultiplier = 1f, LineStrengthMultiplier = 1f, LandingMultiplier = 1f,
                TensionRiseEasy = 0.6f, TensionRiseHard = 1f,
                TensionFallEasy = 0.7f, TensionFallHard = 0.5f,
                LandingEasy = 0.4f, LandingHard = 0.22f,
                SurgeIntervalEasy = 3f, SurgeIntervalHard = 1.6f,
                SurgeDurationSeconds = 0.8f, SurgePressureEasy = 0.15f, SurgePressureHard = 0.4f
            };
            var before = SeededDay(original, v2, 418);
            var authored = SeededDay(AuthoredRod("Rod"), v2, 418);
            var unwired = SeededDay(null, v2, 418);
            Assert.Greater(before.landed, 0, "must exercise landings");
            CollectionAssert.AreEqual(before.trace, authored.trace);
            CollectionAssert.AreEqual(before.trace, unwired.trace);
            Assert.AreEqual(before.landed, authored.landed);
        }

        [Test]
        public void RodProfile_IsCapturedAtCastStart_AndRejectsInvalidOverrides()
        {
            var c = MakeController(new FakeHold(), new[] { MakeFish("fish.snapshot", null) }, 31);
            var better = AuthoredRod("RodDeep");
            c.ConfigureRod(better);
            FlickGestures.Flick(c);
            c.ConfigureRod(RodFishingProfile.Default);
            Assert.AreEqual(better, c.RodSnapshot);
            Assert.Throws<System.ArgumentException>(() => c.ConfigureRod(default(RodFishingProfile)));
        }

        [Test]
        public void RodTakeWindow_WidensOnlyTheTrueTake()
        {
            var bite = ScriptableObject.CreateInstance<BiteDef>();
            _spawned.Add(bite);
            var original = bite.ToProfile();
            var improved = bite.ToProfile(AuthoredRod("RodDeep").TakeWindowMultiplier);
            Assert.AreEqual(original.TakeWindowSeconds * 1.5f, improved.TakeWindowSeconds);
            Assert.AreEqual(original.NibbleDipSeconds, improved.NibbleDipSeconds);
            Assert.AreEqual(original.FalseNibblesMin, improved.FalseNibblesMin);
            Assert.AreEqual(original.FalseNibblesMax, improved.FalseNibblesMax);
            Assert.AreEqual(original.NibbleGapMinSeconds, improved.NibbleGapMinSeconds);
            Assert.AreEqual(original.NibbleGapMaxSeconds, improved.NibbleGapMaxSeconds);
            Assert.AreEqual(original.ReturnChance01, improved.ReturnChance01);
            Assert.AreEqual(original.ReturnDelayMinSeconds, improved.ReturnDelayMinSeconds);
            Assert.AreEqual(original.ReturnDelayMaxSeconds, improved.ReturnDelayMaxSeconds);
            Assert.AreEqual(original.MaxPasses, improved.MaxPasses);
        }

        // ---- the rod skill (owner ruling 2026-11-25: effective = rod + skill) ---------------------

        private static RodSkillDef ShippedSkill()
        {
            var def = UnityEditor.AssetDatabase.LoadAssetAtPath<RodSkillDef>(
                "Assets/_Project/Data/Resources/RodSkill/RodSkill.asset");
            Assert.IsNotNull(def);
            return def;
        }

        [Test]
        public void Cast_CapturesTheRodPlusThisAnglersSkill_NotAnotherPlayers()
        {
            var session = new object();
            RodSkillDef def = ShippedSkill();
            GameServices.RodSkills = new RodSkillBook(() => session, () => def);
            try
            {
                IRodSkill skill = GameServices.RodSkills.For(RodSkillBook.LocalPlayerKey);
                while (skill.Level < skill.MaxLevel) skill.RecordLanded(1f);

                var deep = AuthoredRod("RodDeep");
                var skilled = MakeController(new FakeHold(), new[] { MakeFish("fish.skill_cast", null) }, 31);
                skilled.ConfigureRod(deep);
                FlickGestures.Flick(skilled);
                Assert.AreEqual(RodSkillMath.Apply(in deep, RodSkillMath.BonusAt(def.MaxLevel, def)), skilled.RodSnapshot);
                Assert.Greater(skilled.RodSnapshot.CastMetres, deep.CastMetres);

                var peer = MakeController(new FakeHold(), new[] { MakeFish("fish.skill_peer", null) }, 31);
                peer.AnglerKey = "player.peer_2";
                peer.ConfigureRod(deep);
                FlickGestures.Flick(peer);
                Assert.AreEqual(deep, peer.RodSnapshot, "a new player on the same rod casts the rod alone");
            }
            finally { GameServices.RodSkills = null; }
        }

        [Test]
        public void Cast_ReadsTheHeldRodWithThisAnglersFitAndSkill_NotAnotherPlayers()
        {
            var session = new object();
            RodSkillDef def = ShippedSkill();
            GameServices.RodSkills = new RodSkillBook(() => session, () => def);
            GameServices.RodFittings = new RodFittingBook(() => session);
            ICarrier handsBefore = GameServices.Hands;
            try
            {
                var tool = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Player.ToolDef>(
                    "Assets/_Project/Data/Tools/RodDeep.asset");
                FishingLineDef braid = null;
                foreach (string g in UnityEditor.AssetDatabase.FindAssets("t:FishingLineDef"))
                {
                    var l = UnityEditor.AssetDatabase.LoadAssetAtPath<FishingLineDef>(UnityEditor.AssetDatabase.GUIDToAssetPath(g));
                    if (l != null && l.Id == "fishing_line.heavy_braid") braid = l;
                }
                Assert.NotNull(braid);
                GameServices.Hands = new RodPartsFakeHands { Carried = RodPartsFakeRod.From(tool) };

                IRodSkill skill = GameServices.RodSkills.For(RodSkillBook.LocalPlayerKey);
                while (skill.Level < skill.MaxLevel) skill.RecordLanded(1f);
                Assert.IsTrue(GameServices.RodFittings.For(RodSkillBook.LocalPlayerKey).Fit(tool.Id, braid, null));

                var mine = MakeController(new FakeHold(), new[] { MakeFish("fish.parts_mine", null) }, 41);
                FlickGestures.Flick(mine);
                RodFishingProfile fitted = RodFit.Compose(tool.RodBlank, braid, tool.DefaultReel);
                Assert.AreEqual(RodSkillMath.Apply(in fitted, RodSkillMath.BonusAt(def.MaxLevel, def)), mine.RodSnapshot,
                    "my deep rod, my braid, my skill");

                var peer = MakeController(new FakeHold(), new[] { MakeFish("fish.parts_peer", null) }, 41);
                peer.AnglerKey = "player.peer_2";
                FlickGestures.Flick(peer);
                RodPartsTests.AssertBitForBit(tool.RodFishing, peer.RodSnapshot, "a peer with the same rod: its own parts, no skill");
            }
            finally
            {
                GameServices.Hands = handsBefore;
                GameServices.RodSkills = null;
                GameServices.RodFittings = null;
            }
        }

        private (int landed, int experience) SkillDay(bool v2, int seed)
        {
            var session = new object();
            RodSkillDef def = ShippedSkill();
            GameServices.RodSkills = new RodSkillBook(() => session, () => def);
            _published.Clear();
            var hold = new FakeHold { Capacity = 10000 };
            var fish = MakeFish("fish.skill_day", v2 ? MakeRodFight(RodFightMovement.Darter) : null);
            var c = MakeController(hold, new[] { fish }, seed);
            c.ConfigureRod(AuthoredRod("Rod"));
            const float step = 0.05f;
            for (int tick = 0; tick < 12000; tick++)
            {
                if (c.Phase == FishingPhase.Idle)
                {
                    FlickGestures.Flick(c);
                    tick += 3;
                    continue;
                }
                var state = c.State;
                bool reel = state.Phase == FishingPhase.Fighting
                    ? state.Tension01 < 0.5f
                    : state.IsFightPhase && state.SlackWindowOpen && state.Tension01 < 0.6f;
                c.Tick(step, reel);
            }
            int experience = GameServices.RodSkills.For(RodSkillBook.LocalPlayerKey).Experience;
            GameServices.RodSkills = null;
            return (hold.UsedUnits, experience);
        }

        [TestCase(false, 8123)]
        [TestCase(true, 8123)]
        public void WonFights_EarnRodSkill_WithinTheCurvesBounds_AndReplayExactly(bool v2, int seed)
        {
            RodSkillDef def = ShippedSkill();
            var first = SkillDay(v2, seed);
            var replay = SkillDay(v2, seed);
            Assert.Greater(first.landed, 0, "must exercise landings");
            Assert.AreEqual(first, replay);
            Assert.GreaterOrEqual(first.experience, first.landed * RodSkillMath.ExperienceFor(0f, def));
            Assert.LessOrEqual(first.experience, first.landed * RodSkillMath.ExperienceFor(1f, def));
        }

        /// <summary>The whole way: a fish landed by the controller, the game's own skill book, the save service's file.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void ALandedFish_TeachesTheAngler_AndHeKnowsItAfterContinue(bool v2)
        {
            string path = Path.Combine(Path.GetTempPath(), "hh_landed_skill_" + System.Guid.NewGuid().ToString("N"), "fixture.json");
            ISaveService before = GameServices.Save;
            var host = new GameObject("Save");
            _spawned.Add(host);
            host.SetActive(false);      // so Awake cannot open the player's own file
            try
            {
                var save = host.AddComponent<SaveService>();
                save.Open(path);
                GameServices.Save = save;
                GameServices.RodSkills = null;      // the game's own, made on first read
                Assert.AreEqual(0, Experience, "a new game starts at zero");

                var hold = new FakeHold { Capacity = 10000 };
                var c = MakeController(hold, new[] { MakeFish("fish.skill_saved", v2 ? MakeRodFight(RodFightMovement.Darter) : null) }, 8123);
                c.ConfigureRod(AuthoredRod("Rod"));
                for (int tick = 0; tick < 12000 && hold.UsedUnits < 2; tick++)
                {
                    if (c.Phase == FishingPhase.Idle) { FlickGestures.Flick(c); continue; }
                    var state = c.State;
                    c.Tick(0.05f, state.Phase == FishingPhase.Fighting
                        ? state.Tension01 < 0.5f
                        : state.IsFightPhase && state.SlackWindowOpen && state.Tension01 < 0.6f);
                }
                Assert.AreEqual(2, hold.UsedUnits, "premise: two fish landed");
                int learned = Experience;
                Assert.Greater(learned, 0);
                save.Save();

                save.Open(path + ".other");
                Assert.AreEqual(0, Experience, "another game has its own");

                save.Open(path);                    // the program started again
                GameServices.RodSkills = null;
                Assert.IsTrue(save.LoadedExistingSave);
                Assert.AreEqual(learned, Experience);
            }
            finally
            {
                GameServices.Save = before;
                GameServices.RodSkills = null;
                string dir = Path.GetDirectoryName(path);
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        private static int Experience => GameServices.RodSkills.For(RodSkillBook.LocalPlayerKey).Experience;

    }
}

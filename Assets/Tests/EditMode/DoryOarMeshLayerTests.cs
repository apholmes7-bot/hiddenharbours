using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The one thing the mesh oar path does differently from the sprite one (ADR 0022 phase 7):
    /// it throws the rounding away.</b>
    ///
    /// <para>Both layers run the same state machine — <see cref="DoryOarMath.ColumnForOar"/> decides
    /// working / trailing / shipped from the same accumulators with the same grace. The sprite layer
    /// then draws the column. The mesh layer reads the column only to learn WHICH STATE the oar is in
    /// and poses a working oar from the CONTINUOUS phase instead, exactly as #243 stopped the mesh
    /// hull's wave rock being quantised to frames.</para>
    ///
    /// <para>That is a two-line method, and two-line methods that discard a rounding are precisely how
    /// a "continuous" path ends up quietly stepping. These tests are the guard.</para>
    /// </summary>
    public class DoryOarMeshLayerTests
    {
        [Test]
        public void AWorkingOar_IsPosedFromTheContinuousPhase_NotTheColumn()
        {
            // Two phases INSIDE one sprite column (3.0 and 3.9 both draw column 3). If the mesh layer
            // read the column, these would be the same pose — which is the whole defect this path
            // exists to remove.
            DoryOarMeshPose.Pose a = DoryOarMeshLayer.PoseFor(3, 3.0f);
            DoryOarMeshPose.Pose b = DoryOarMeshLayer.PoseFor(3, 3.9f);

            Assert.Greater(Mathf.Abs(a.SweepDegrees - b.SweepDegrees), 1f,
                "phase 3.0 and 3.9 both draw sprite column 3, and the mesh oar must NOT: it is posed " +
                "from the continuous phase, which is the entire point of the fitting being a mesh. " +
                $"Measured sweep {a.SweepDegrees:F3}° vs {b.SweepDegrees:F3}°.");

            // …and it is the rig's own stroke at that fraction of a turn, not some rescaling of it.
            DoryOarMeshPose.Pose expected = DoryOarMeshPose.Row(3.9f / DoryOarMath.StrokeColumns);
            Assert.AreEqual(expected.SweepDegrees, b.SweepDegrees, 1e-5f);
            Assert.AreEqual(expected.DipDegrees, b.DipDegrees, 1e-5f);
        }

        [Test]
        public void TheStrokeIsContinuous_AcrossTheWrapFromTheLastColumnBackToTheFirst()
        {
            // The seam a per-column path cannot see: the end of column 7 and the start of column 0 are
            // the same instant of the rig's cycle, so the pose either side of the wrap must be within
            // one small step. A layer that reset the phase (or read the column) jumps the full sweep.
            DoryOarMeshPose.Pose before = DoryOarMeshLayer.PoseFor(7, 7.999f);
            DoryOarMeshPose.Pose after = DoryOarMeshLayer.PoseFor(0, 0.0f);

            Assert.AreEqual(after.SweepDegrees, before.SweepDegrees, 0.1f,
                "the stroke must not jump where the cycle wraps — 7.999 and 0.0 are the same catch.");
            Assert.AreEqual(after.DipDegrees, before.DipDegrees, 0.1f);
        }

        [Test]
        public void ShippedAndTrailing_AreTheRigsOwnFixedPoses_SoBothPathsAgreeExactly()
        {
            // These two states are NOT interpolated on either path: the rig defines them as constants
            // (oarPose('resting') / ('trailing')). A mesh oar that drifted off them would ship at a
            // different angle from the sprite oar, and the owner's A/B would show two different boats.
            DoryOarMeshPose.Pose shipped = DoryOarMeshLayer.PoseFor(DoryOarMath.RestingColumn, 4.2f);
            Assert.AreEqual(DoryOarMeshPose.RestingSweepDegrees, shipped.SweepDegrees, 1e-6f);
            Assert.AreEqual(DoryOarMeshPose.RestingDipDegrees, shipped.DipDegrees, 1e-6f);

            DoryOarMeshPose.Pose trailing = DoryOarMeshLayer.PoseFor(DoryOarMath.TrailingColumn, 4.2f);
            Assert.AreEqual(DoryOarMeshPose.TrailingSweepDegrees, trailing.SweepDegrees, 1e-6f);
            Assert.AreEqual(DoryOarMeshPose.TrailingDipDegrees, trailing.DipDegrees, 1e-6f);

            // …and the phase is genuinely ignored in those states, not merely unused by luck.
            DoryOarMeshPose.Pose shippedElsewhere =
                DoryOarMeshLayer.PoseFor(DoryOarMath.RestingColumn, 0.1f);
            Assert.AreEqual(shipped.SweepDegrees, shippedElsewhere.SweepDegrees, 1e-6f);
        }

        [Test]
        public void PortAndStarboard_MirrorEachOther_AboutTheCentreline()
        {
            // The rig signs oarDir's x by `side`, so the two oars are mirror images. Getting this wrong
            // is the failure that looks fine at rest and rows backwards on one side.
            var pose = DoryOarMeshPose.Row(0.3f);
            Vector3 port = DoryOarMeshPose.Direction(DoryOarMeshLayer.PortSide,
                                                     pose.SweepDegrees, pose.DipDegrees);
            Vector3 star = DoryOarMeshPose.Direction(DoryOarMeshLayer.StarboardSide,
                                                     pose.SweepDegrees, pose.DipDegrees);

            Assert.AreEqual(-star.x, port.x, 1e-5f, "the oars point to opposite beams");
            Assert.AreEqual(star.y, port.y, 1e-5f, "…but sweep fore/aft together");
            Assert.AreEqual(star.z, port.z, 1e-5f, "…and dip together");
        }

        // ---- and what the outboard changes (§7.7) ---------------------------------------------

        /// <summary>
        /// <b>Under power the oars come in — at once, whatever the stroke machine was about to
        /// say.</b> A dory keeps her oars aboard, but a boat with a running prop does not trail them
        /// in the water beside it, and she does not wait out the 1.2 s rest grace to decide that.
        /// </summary>
        [Test]
        public void WhileTheMotorRuns_BothOarsAreShipped_WithNoGraceToWaitOut()
        {
            // The most awkward moment for this: BOTH oars mid-pull, phase mid-cycle, idle timer at
            // zero. The rowing machine would draw a stroke frame here.
            int column = DoryOarMeshLayer.ColumnForOar(
                motorRunning: true, thisOarWorking: true, phase: 3.4f, otherOarWorking: true,
                bothIdleSeconds: 0f, restGraceSeconds: DoryOarMath.DefaultRestGraceSeconds,
                strokeColumns: DoryOarMath.StrokeColumns);

            Assert.AreEqual(DoryOarMath.RestingColumn, column,
                "an engine that is running ships the oars — DoryOarMath's OWN shipped state, wired, " +
                "not a fourth pose invented for the occasion.");

            DoryOarMeshPose.Pose pose = DoryOarMeshLayer.PoseFor(column, 3.4f);
            Assert.AreEqual(DoryOarMeshPose.RestingSweepDegrees, pose.SweepDegrees, 1e-6f,
                "…stowed fore along the gunwale: the rig's own oarPose('resting'), the same pose the " +
                "sprite dory's column 8 draws, so the two paths still agree.");
        }

        /// <summary>The other direction, and the acceptance criterion in one line: cut the motor and
        /// the oars come straight back out — into exactly the state the rowing machine would have
        /// chosen, because that is the only thing this rule does when the engine is off.</summary>
        [Test]
        public void CutTheMotor_AndTheOarsComeBackOut_ToTheUnchangedRowingMachine()
        {
            const float grace = DoryOarMath.DefaultRestGraceSeconds;

            foreach ((bool working, bool otherWorking, float idle) c in new[]
            {
                (true, true, 0f),      // pulling
                (false, true, 0f),     // idle while the other side works → trailing
                (false, false, 0.2f),  // both just stopped → still trailing
                (false, false, 5f),    // …and eventually shipped, on the grace
            })
            {
                Assert.AreEqual(
                    DoryOarMath.ColumnForOar(c.working, 3.4f, c.otherWorking, c.idle, grace,
                                             DoryOarMath.StrokeColumns),
                    DoryOarMeshLayer.ColumnForOar(false, c.working, 3.4f, c.otherWorking, c.idle,
                                                  grace, DoryOarMath.StrokeColumns),
                    $"with the motor off the answer must be DoryOarMath's, untouched " +
                    $"(working {c.working}, other {c.otherWorking}, idle {c.idle}s).");
            }
        }

        // ---- easing to rest (the 12-17 water pass) --------------------------------------------

        /// <summary>
        /// <b>Stopping rowing swings the oars in, it does not teleport them.</b> The state machine still
        /// says "trailing" the moment the keys are let go (the columns above are untouched), but the drawn
        /// oar travels from where it was to the trailing pose over the station's settle time: it starts
        /// exactly where it was drawn, ends exactly on the rig's pose, and never moves more than a small
        /// step a frame, where the old path swung 148 degrees between two frames.
        /// </summary>
        [Test]
        public void SettlingToRest_StartsWhereTheOarWas_EndsOnTheRigsPose_AndMovesInSmallSteps()
        {
            DoryOarMeshPose.Pose from = DoryOarMeshLayer.PoseFor(3, 3.4f);
            DoryOarMeshPose.Pose to = DoryOarMeshLayer.PoseFor(DoryOarMath.TrailingColumn, 0f);
            RowingStationConfig station = RowingStationConfig.Default;
            Assert.Greater(station.OarSettleSeconds, 0f, "the shipped station eases");

            DoryOarMeshPose.Pose start = DoryOarMeshLayer.Settled(from, to, 0f, station.OarSettleLiftDegrees);
            Assert.AreEqual(from.SweepDegrees, start.SweepDegrees, 1e-5f);
            Assert.AreEqual(from.DipDegrees, start.DipDegrees, 1e-5f);
            DoryOarMeshPose.Pose end = DoryOarMeshLayer.Settled(from, to, 1f, station.OarSettleLiftDegrees);
            Assert.AreEqual(to.SweepDegrees, end.SweepDegrees, 1e-5f);
            Assert.AreEqual(to.DipDegrees, end.DipDegrees, 1e-5f);

            // At 60 fps, the largest step in sweep over the whole swing.
            float frame = 1f / 60f, worst = 0f;
            DoryOarMeshPose.Pose last = start;
            for (float t = frame; t <= station.OarSettleSeconds + 1e-4f; t += frame)
            {
                DoryOarMeshPose.Pose now = DoryOarMeshLayer.Settled(from, to, t / station.OarSettleSeconds,
                                                                    station.OarSettleLiftDegrees);
                worst = Mathf.Max(worst, Mathf.Abs(now.SweepDegrees - last.SweepDegrees));
                last = now;
            }
            float swing = Mathf.Abs(to.SweepDegrees - from.SweepDegrees);
            Assert.Less(worst, swing * 0.1f,
                $"no frame carries more than a tenth of the {swing:F0} degree swing (worst {worst:F2})");

            // Half way, the blade is lifted clear: less dip than either end's straight blend.
            DoryOarMeshPose.Pose mid = DoryOarMeshLayer.Settled(from, to, 0.5f, station.OarSettleLiftDegrees);
            Assert.AreEqual(Mathf.Lerp(from.DipDegrees, to.DipDegrees, 0.5f) - station.OarSettleLiftDegrees,
                            mid.DipDegrees, 1e-4f);

            // A zero lift is a flat swing; t outside 0..1 is held at the ends.
            Assert.AreEqual(Mathf.Lerp(from.DipDegrees, to.DipDegrees, 0.5f),
                            DoryOarMeshLayer.Settled(from, to, 0.5f, 0f).DipDegrees, 1e-4f);
            Assert.AreEqual(to.SweepDegrees, DoryOarMeshLayer.Settled(from, to, 3f, 10f).SweepDegrees, 1e-5f);
        }

        /// <summary>A resting or trailing blade is held higher than a rowing one, so a breeze sea does not
        /// swallow it; a rowing blade keeps the floor it always had, and an idle floor under the rowing
        /// floor never lowers a blade.</summary>
        [Test]
        public void AnIdleBlade_IsHeldAtTheIdleFloor_ARowingOneAtTheRowingFloor()
        {
            RowingStationConfig station = RowingStationConfig.Default;
            Assert.Greater(station.IdleBladeFloorMeters, station.BladeFloorMeters);
            Assert.AreEqual(station.BladeFloorMeters, DoryOarMeshLayer.BladeFloorFor(true, in station), 1e-6f);
            Assert.AreEqual(station.IdleBladeFloorMeters, DoryOarMeshLayer.BladeFloorFor(false, in station), 1e-6f);
            station.IdleBladeFloorMeters = 0f;
            Assert.AreEqual(station.BladeFloorMeters, DoryOarMeshLayer.BladeFloorFor(false, in station), 1e-6f);
        }

        /// <summary>An oar comes into its rest as it swings: nothing of the idle floor while it rows, all of
        /// it once it trails or rests, the swing's own smoothstep between, and a swing that starts part way in
        /// starts from there (no jump back to the rowing floor).</summary>
        [Test]
        public void AnOar_ComesIntoItsRest_WithTheSwing()
        {
            Assert.AreEqual(0f, DoryOarMeshLayer.IdleWeight(true, true, 0.4f, 0.8f), 1e-6f);
            Assert.AreEqual(1f, DoryOarMeshLayer.IdleWeight(false, false, 0f, 0.8f), 1e-6f);
            Assert.AreEqual(1f, DoryOarMeshLayer.IdleWeight(false, true, 0f, 0f), 1e-6f, "no easing: at rest at once");
            Assert.AreEqual(0f, DoryOarMeshLayer.IdleWeight(false, true, 0f, 0.8f), 1e-6f);
            Assert.AreEqual(0.5f, DoryOarMeshLayer.IdleWeight(false, true, 0.4f, 0.8f), 1e-6f);
            Assert.AreEqual(1f, DoryOarMeshLayer.IdleWeight(false, true, 0.8f, 0.8f), 1e-6f);
            Assert.AreEqual(0.6f, DoryOarMeshLayer.IdleWeight(false, true, 0f, 0.8f, 0.6f), 1e-6f);

            RowingStationConfig station = RowingStationConfig.Default;
            float mid = DoryOarMeshLayer.BladeFloorAt(0.5f, in station);
            Assert.AreEqual(0.5f * (station.BladeFloorMeters + station.IdleBladeFloorMeters), mid, 1e-6f);
            Assert.AreEqual(station.BladeFloorMeters, DoryOarMeshLayer.BladeFloorAt(-1f, in station), 1e-6f);
            Assert.AreEqual(station.IdleBladeFloorMeters, DoryOarMeshLayer.BladeFloorAt(2f, in station), 1e-6f);
        }

        /// <summary>He lets go over the station's let-go time, not in one frame (the 12-17 third review: the
        /// torso straightened at once at 2.0 to 2.1 s): 0 while held, rising to 1 over the time, at once with
        /// no time or under power, and the solver's ease and reach share follow it.</summary>
        [Test]
        public void TheRower_LetsGo_OverTheLetGoTime()
        {
            RowingStationConfig station = RowingStationConfig.Default;
            Assert.Greater(station.LetGoSeconds, 0f, "the shipped station lets go in a movement");
            float s = station.LetGoSeconds;
            Assert.AreEqual(0f, DoryOarMeshLayer.StepLetGo(0.7f, true, false, 0.1f, s), 1e-6f);
            float g = DoryOarMeshLayer.StepLetGo(0f, false, false, 0.5f * s, s);
            Assert.AreEqual(0.5f, g, 1e-5f);
            Assert.AreEqual(1f, DoryOarMeshLayer.StepLetGo(g, false, false, s, s), 1e-6f);
            Assert.AreEqual(1f, DoryOarMeshLayer.StepLetGo(0f, false, false, 0.01f, 0f), 1e-6f, "no time: at once");
            Assert.AreEqual(1f, DoryOarMeshLayer.StepLetGo(0f, false, true, 0.01f, s), 1e-6f, "under power: at once");

            Assert.AreEqual(0f, RowingPoseSolver.LetGoEase(0f), 1e-6f);
            Assert.AreEqual(0.5f, RowingPoseSolver.LetGoEase(0.5f), 1e-6f);
            Assert.AreEqual(1f, RowingPoseSolver.LetGoEase(1f), 1e-6f);
            var t = new RowingPoseSolver.Targets { HasGripLeft = true, HasGripRight = true, LetGoLeft = 0.2f, LetGoRight = 0.6f };
            Assert.AreEqual(0.2f, RowingPoseSolver.HeldLetGo(in t), 1e-6f, "the hand still nearest its grip decides the reach");
            Assert.AreEqual(0f, RowingPoseSolver.HeldLetGo(new RowingPoseSolver.Targets()), 1e-6f);
            var onHull = new RowingTargets { PortGripValid = true, PortLetGo = 0.4f };
            Assert.AreEqual(0.4f, RowingFigureReader.LetGoOf(in onHull), 1e-6f);

            // The 12-17 fourth review: "the far arm sticks straight out for a moment". The hand leaves the handle
            // at once (eased out) while the body still comes up eased at both ends.
            Assert.AreEqual(0f, RowingPoseSolver.LetGoHandEase(0f), 1e-6f);
            Assert.AreEqual(1f, RowingPoseSolver.LetGoHandEase(1f), 1e-6f);
            Assert.Greater(RowingPoseSolver.LetGoHandEase(0.1f), 2f * RowingPoseSolver.LetGoEase(0.1f),
                           "the hand is well on its way while the body has barely begun");
            Assert.Greater(RowingPoseSolver.LetGoHandEase(0.6f), RowingPoseSolver.LetGoHandEase(0.5f), "never goes back");
        }

        /// <summary>A shipped oar lies where the station ships it (the 12-17 fourth review: looms along the
        /// gunwales, each in its own oarlock), the rig's fixed resting angle only as the default; a rowing or
        /// trailing oar is untouched.</summary>
        [Test]
        public void AShippedOar_LiesWhereTheStationShipsIt()
        {
            RowingStationConfig station = RowingStationConfig.Default;
            Assert.AreEqual(DoryOarMeshPose.RestingSweepDegrees, station.ShippedSweepDegrees, 1e-6f);
            Assert.AreEqual(DoryOarMeshPose.RestingDipDegrees, station.ShippedDipDegrees, 1e-6f);
            station.ShippedSweepDegrees = -86f;
            station.ShippedDipDegrees = 0f;
            var any = new DoryOarMeshPose.Pose(10f, 20f);
            DoryOarMeshPose.Pose shipped = DoryOarMeshLayer.ShippedOr(DoryOarMath.RestingColumn, any, in station);
            Assert.AreEqual(-86f, shipped.SweepDegrees, 1e-6f);
            Assert.AreEqual(0f, shipped.DipDegrees, 1e-6f);
            DoryOarMeshPose.Pose trailing = DoryOarMeshLayer.ShippedOr(DoryOarMath.TrailingColumn, any, in station);
            Assert.AreEqual(10f, trailing.SweepDegrees, 1e-6f);
            Assert.AreEqual(20f, trailing.DipDegrees, 1e-6f);
        }

        /// <summary>A SHIPPED oar is seated in its tholes and rocks with her (the 12-17 third review: a levelled
        /// resting blade hung above the forward oarlock): no seat while it rows or trails, all of it once it
        /// lies at rest, the swing's smoothstep between, and the station's weight scales it.</summary>
        [Test]
        public void AShippedOar_IsSeatedInItsTholes_AsItComesToRest()
        {
            RowingStationConfig station = RowingStationConfig.Default;
            Assert.AreEqual(1f, station.RestSeatedWeight, 1e-6f, "the shipped station seats a resting oar");
            Assert.IsTrue(station.IdleOarsAheadOfSea, "the shipped station keeps a resting blade out of the sea's cover");
            Assert.AreEqual(0f, DoryOarMeshLayer.SeatWeight(DoryOarMath.TrailingColumn, false, 0f, in station), 1e-6f);
            Assert.AreEqual(0f, DoryOarMeshLayer.SeatWeight(0, false, 0f, in station), 1e-6f, "a rowing column is never seated");
            Assert.AreEqual(1f, DoryOarMeshLayer.SeatWeight(DoryOarMath.RestingColumn, false, 0f, in station), 1e-6f);
            Assert.AreEqual(0f, DoryOarMeshLayer.SeatWeight(DoryOarMath.RestingColumn, true, 0f, in station), 1e-6f);
            Assert.AreEqual(0.5f, DoryOarMeshLayer.SeatWeight(DoryOarMath.RestingColumn, true,
                                                               0.5f * station.OarSettleSeconds, in station), 1e-6f);
            station.RestSeatedWeight = 0.25f;
            Assert.AreEqual(0.25f, DoryOarMeshLayer.SeatWeight(DoryOarMath.RestingColumn, false, 0f, in station), 1e-6f);

            // Seated, the drawn pose IS the rig's rest pose whatever the roll: it rocks with her.
            DoryOarMeshPose.Pose rest = DoryOarMeshPose.Resting;
            DoryOarMeshPose.Pose seated = DoryOarMeshPose.Levelled(DoryOarMeshLayer.PortSide, rest, new Vector3(-0.7f, 0f, 0.5f),
                                                                   8f, station.RockLevelReachMeters, station.RockLevelling * 0f,
                                                                   0f, station.IdleBladeFloorMeters);
            Assert.AreEqual(rest.SweepDegrees, seated.SweepDegrees, 1e-5f);
            Assert.AreEqual(rest.DipDegrees, seated.DipDegrees, 1e-5f);
        }

        /// <summary>The hands stay on an oar while it rows, trails and swings to rest, and let go once it
        /// lies at rest (the 12-17 review: the handles swung past hands left in his lap).</summary>
        [Test]
        public void TheHands_HoldAnOar_UntilItLiesAtRest()
        {
            for (int c = 0; c < DoryOarMath.StrokeColumns; c++)
                Assert.IsTrue(DoryOarMeshLayer.HandsOn(false, c, false), $"rowing column {c}");
            Assert.IsTrue(DoryOarMeshLayer.HandsOn(false, DoryOarMath.TrailingColumn, false), "trailing");
            Assert.IsTrue(DoryOarMeshLayer.HandsOn(false, DoryOarMath.TrailingColumn, true), "swinging to trail");
            Assert.IsTrue(DoryOarMeshLayer.HandsOn(false, DoryOarMath.RestingColumn, true), "swinging to rest");
            Assert.IsFalse(DoryOarMeshLayer.HandsOn(false, DoryOarMath.RestingColumn, false), "at rest: let go");
            Assert.IsFalse(DoryOarMeshLayer.HandsOn(true, 3, false), "under power the oars are never held");
            Assert.IsFalse(DoryOarMeshLayer.HandsOn(true, DoryOarMath.RestingColumn, true), "nor while stowing");

            // The station hands the solver a grip exactly where the hands are on.
            RowingTargets t = DoryOarMeshLayer.StationTargets(Vector3.left, Vector3.right, RowingStationConfig.Default,
                DoryOarMeshPose.Trailing, true, DoryOarMeshPose.Resting, false);
            Assert.IsTrue(t.PortGripValid);
            Assert.IsFalse(t.StarboardGripValid);
        }

        /// <summary>The 12-17 fifth review: the far arm "seemed to grow out of his forehead", reaching straight for a
        /// handle swinging in to rest out of his reach. He lets go part way into that swing; the plain rule holds
        /// everywhere else.</summary>
        [Test]
        public void TheHands_LetGo_PartWayIntoTheSwingToRest()
        {
            int rest = DoryOarMath.RestingColumn;
            Assert.IsTrue(DoryOarMeshLayer.HandsOn(false, rest, true, 0.3f, 0.8f, 0.5f), "held through the first half");
            Assert.IsFalse(DoryOarMeshLayer.HandsOn(false, rest, true, 0.41f, 0.8f, 0.5f), "laid home on its own after it");
            Assert.IsTrue(DoryOarMeshLayer.HandsOn(false, rest, true, 0.79f, 0.8f, 1f), "a share of 1 holds the whole swing");
            Assert.IsTrue(DoryOarMeshLayer.HandsOn(false, DoryOarMath.TrailingColumn, true, 0.79f, 0.8f, 0f),
                          "the swing to TRAILING is always held");
            Assert.IsFalse(DoryOarMeshLayer.HandsOn(false, rest, false, 0f, 0.8f, 1f), "at rest: let go");
            Assert.IsFalse(DoryOarMeshLayer.HandsOn(true, 3, false, 0f, 0.8f, 1f), "under power: never held");
            Assert.AreEqual(1f, RowingStationConfig.Default.HoldIntoRestShare, 1e-6f, "the default is the plain rule");
        }

        /// <summary>The 12-17 fifth review: the near handle's square end showed through the outside of her hull. A
        /// shipped oar is laid in toward the centreline by the station's distance as it seats, never outboard.</summary>
        [Test]
        public void AShippedOar_IsLaidInFromItsTholes_AsItSeats()
        {
            Vector3 port = DoryOarMeshLayer.ShippedShift(DoryOarMeshLayer.PortSide, 1f, 0.08f);
            Vector3 star = DoryOarMeshLayer.ShippedShift(DoryOarMeshLayer.StarboardSide, 1f, 0.08f);
            Assert.AreEqual(new Vector3(0.08f, 0f, 0f), port, "port (-x) moves toward +x, the centreline");
            Assert.AreEqual(new Vector3(-0.08f, 0f, 0f), star, "starboard (+x) moves toward -x");
            Assert.AreEqual(0.04f, DoryOarMeshLayer.ShippedShift(DoryOarMeshLayer.PortSide, 0.5f, 0.08f).x, 1e-6f, "eased in");
            Assert.AreEqual(Vector3.zero, DoryOarMeshLayer.ShippedShift(DoryOarMeshLayer.PortSide, 0f, 0.08f), "rowing: none");
            Assert.AreEqual(Vector3.zero, DoryOarMeshLayer.ShippedShift(DoryOarMeshLayer.PortSide, 1f, -1f), "never outboard");
        }

        /// <summary>The 12-17 seventh review: with the blade under, the splash sits where the shaft meets the water.</summary>
        [Test]
        public void TheSplash_SitsWhereTheShaftMeetsTheWater_WhenTheBladeIsUnder()
        {
            Assert.AreEqual(1.4f, DoryOarSplashMath.SplashReachOnShaft(0.4f, 0f, 1.4f), 1e-6f, "level: the splash reach");
            Assert.AreEqual(1.4f, DoryOarSplashMath.SplashReachOnShaft(0.4f, -10f, 1.4f), 1e-6f, "raised: the splash reach");
            Assert.AreEqual(0.8f, DoryOarSplashMath.SplashReachOnShaft(0.4f, 30f, 1.4f), 1e-5f, "dipped deep: 0.4 / sin 30");
            Assert.AreEqual(1.4f, DoryOarSplashMath.SplashReachOnShaft(0.4f, 10f, 1.4f), 1e-6f, "dipped shallow: never past the reach");
        }

        /// <summary>The 12-17 seventh review: the far hand may come off first. Exactly one gunwale is the far
        /// one on screen whenever the hull is drawn across the view, and turning her half round swaps them.</summary>
        [Test]
        public void ExactlyOneGunwale_IsTheFarOne()
        {
            float elevation = 30f * Mathf.Deg2Rad;
            foreach (float turn in new[] { 0.3f, 1.2f, 2f, 4f, 5.5f })
            {
                bool port = DoryOarMeshLayer.IsFarSide(DoryOarMeshLayer.PortSide, turn, elevation);
                bool star = DoryOarMeshLayer.IsFarSide(DoryOarMeshLayer.StarboardSide, turn, elevation);
                Assert.AreNotEqual(port, star, $"turn {turn}: one far, one near");
                Assert.AreEqual(port, DoryOarMeshLayer.IsFarSide(DoryOarMeshLayer.StarboardSide, turn + Mathf.PI, elevation),
                                $"turn {turn}: half round swaps them");
            }
            Assert.AreEqual(1f, RowingStationConfig.Default.FarHandHoldIntoRestShare, 1e-6f, "the default: as the near hand");
        }

        /// <summary>The 12-17 sixth review: hands on the grips until the oars land, without a stretched arm. As an
        /// oar seats his hand slides down its loom toward the thole; rowing, it holds the handle.</summary>
        [Test]
        public void TheHand_SlidesDownTheLoom_AsTheOarSeats()
        {
            Assert.AreEqual(0.55f, DoryOarMeshLayer.HeldGripInboard(0.55f, 0.25f, 0f), 1e-6f, "rowing: the handle");
            Assert.AreEqual(0.4f, DoryOarMeshLayer.HeldGripInboard(0.55f, 0.25f, 0.5f), 1e-6f, "half seated: half way");
            Assert.AreEqual(0.25f, DoryOarMeshLayer.HeldGripInboard(0.55f, 0.25f, 1f), 1e-6f, "seated: by the thole");
            Assert.AreEqual(0.55f, DoryOarMeshLayer.HeldGripInboard(0.55f, 0f, 1f), 1e-6f, "0: the handle always");
            Assert.AreEqual(0.55f, DoryOarMeshLayer.HeldGripInboard(0.55f, 0.9f, 1f), 1e-6f, "never past the handle");
            Assert.AreEqual(0f, RowingStationConfig.Default.ShippedGripInboardMeters, 1e-6f, "the default keeps the handle");
        }

    }
}

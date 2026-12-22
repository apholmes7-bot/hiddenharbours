using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// Why a fork move did not happen. Every value but <see cref="None"/> means NOTHING changed: the load
    /// stayed where it was supported, and its contents stayed with it. Append-only: a save or a test may
    /// hold the number.
    /// </summary>
    public enum ForkRefusal
    {
        /// <summary>The move went ahead.</summary>
        None = 0,
        /// <summary>The load weighs more than the forks are rated for at this height and load centre.</summary>
        TooHeavy = 1,
        /// <summary>A load is close, but the forks are not in its pockets (off to one side, not in far
        /// enough, or at an angle to it).</summary>
        NotUnder = 2,
        /// <summary>The forks are under the load in plan but above its pockets: they would hit the deck.</summary>
        ForksTooHigh = 3,
        /// <summary>The machine is moving too fast to take a load.</summary>
        TooFast = 4,
        /// <summary>There is no room to set the load down here: it would land on another load.</summary>
        NoRoom = 5,
        /// <summary>The load is already as high as the forks can safely carry it at this weight.</summary>
        TooHighForLoad = 6,
    }

    /// <summary>What holds a liftable load up. A load has exactly one support at a time. Append-only.</summary>
    public enum LoadSupportKind
    {
        /// <summary>Standing on the ground.</summary>
        Ground = 0,
        /// <summary>On a machine's forks.</summary>
        Forks = 1,
        VehicleBed = 2,
    }

    /// <summary>
    /// The plain words for a <see cref="ForkRefusal"/>, for the on-screen notice. Kept beside the codes so
    /// every refusal has a sentence and a test can say so.
    /// </summary>
    public static class ForkRefusalWords
    {
        public const string TooHeavy = "Too heavy for the forks.";
        public const string NotUnder = "The forks are not under it. Line up square and drive in.";
        public const string ForksTooHigh = "The forks are too high. Lower them to slide under.";
        public const string TooFast = "Stop before you lift.";
        public const string NoRoom = "No room to set it down here.";
        public const string TooHighForLoad = "Too heavy to lift any higher.";

        public static string For(ForkRefusal reason)
        {
            switch (reason)
            {
                case ForkRefusal.TooHeavy: return TooHeavy;
                case ForkRefusal.NotUnder: return NotUnder;
                case ForkRefusal.ForksTooHigh: return ForksTooHigh;
                case ForkRefusal.TooFast: return TooFast;
                case ForkRefusal.NoRoom: return NoRoom;
                case ForkRefusal.TooHighForLoad: return TooHighForLoad;
                default: return "";
            }
        }
    }

    /// <summary>
    /// <b>The shape of a load the forks can take</b>: its footprint and where its fork pockets are, in
    /// metres. The load's own frame has +y as its heading; the forks enter along that axis from either
    /// end (and from the sides too when <see cref="FourWay"/>).
    /// </summary>
    public readonly struct LiftableShape
    {
        /// <summary>Footprint along the load's own y axis (the fork entry direction), m.</summary>
        public readonly float DepthMeters;
        /// <summary>Footprint across, along the load's own x axis, m.</summary>
        public readonly float WidthMeters;
        /// <summary>Height of the bottom of the fork pockets above the ground, m.</summary>
        public readonly float PocketBottomMeters;
        /// <summary>Height of the top of the fork pockets (the underside of the deck), m.</summary>
        public readonly float PocketTopMeters;
        /// <summary>True when the forks may also enter from the two sides.</summary>
        public readonly bool FourWay;

        public LiftableShape(float depth, float width, float pocketBottom, float pocketTop, bool fourWay)
        {
            DepthMeters = depth;
            WidthMeters = width;
            PocketBottomMeters = pocketBottom;
            PocketTopMeters = pocketTop;
            FourWay = fourWay;
        }

        public Vector2 HalfExtents => new Vector2(WidthMeters * 0.5f, DepthMeters * 0.5f);
    }

    /// <summary>
    /// <b>One set of forks, as numbers</b> — what <see cref="ForkMath"/> reads. Built from a fork implement
    /// Def (Vehicles) so the maths never sees an asset. Heights are of the fork TOP surface above the
    /// ground; positions are in the machine's own frame (metres, +y = her nose).
    /// </summary>
    public readonly struct ForkSpec
    {
        public readonly float MinLiftMeters;
        public readonly float MaxLiftMeters;
        public readonly float RaiseMetersPerSecond;
        public readonly float LowerMetersPerSecond;
        public readonly float ForkLengthMeters;
        public readonly float ForkThicknessMeters;
        public readonly float RatedKg;
        public readonly float RatedLoadCentreMeters;
        public readonly float RatedFractionAtMaxLift;
        public readonly float LateralToleranceMeters;
        public readonly float AlignToleranceDegrees;
        public readonly float MinInsertionFraction;
        public readonly float MaxEngageSpeedMetersPerSecond;
        public readonly float SetDownClearanceMeters;
        public readonly float NearbyMeters;

        public ForkSpec(float minLift, float maxLift, float raiseRate, float lowerRate, float forkLength,
                        float forkThickness, float ratedKg, float ratedLoadCentre, float ratedFractionAtMax,
                        float lateralTolerance, float alignToleranceDegrees, float minInsertionFraction,
                        float maxEngageSpeed, float setDownClearance, float nearby)
        {
            MinLiftMeters = minLift;
            MaxLiftMeters = maxLift;
            RaiseMetersPerSecond = raiseRate;
            LowerMetersPerSecond = lowerRate;
            ForkLengthMeters = forkLength;
            ForkThicknessMeters = forkThickness;
            RatedKg = ratedKg;
            RatedLoadCentreMeters = ratedLoadCentre;
            RatedFractionAtMaxLift = ratedFractionAtMax;
            LateralToleranceMeters = lateralTolerance;
            AlignToleranceDegrees = alignToleranceDegrees;
            MinInsertionFraction = minInsertionFraction;
            MaxEngageSpeedMetersPerSecond = maxEngageSpeed;
            SetDownClearanceMeters = setDownClearance;
            NearbyMeters = nearby;
        }
    }

    /// <summary>Where a load sits relative to a set of forks, in the machine's frame.</summary>
    public readonly struct ForkEngagement
    {
        /// <summary>True when the forks are in the load's pockets in plan (square, centred, in far enough).</summary>
        public readonly bool InPlan;
        /// <summary>Off the forks' centre line, m (signed, +x = her right).</summary>
        public readonly float LateralMeters;
        /// <summary>Angle between the forks and the nearest entry axis of the load, degrees (unsigned).</summary>
        public readonly float MisalignDegrees;
        /// <summary>How far the fork tips reach past the load's near edge, m (0 when short of it).</summary>
        public readonly float InsertionMeters;
        /// <summary>The load's depth along the forks for the face being entered, m.</summary>
        public readonly float DepthAlongForksMeters;
        /// <summary>From the fork heel to the load's centre, m: the load centre the rating is read at.</summary>
        public readonly float LoadCentreMeters;
        /// <summary>The load's centre in the machine frame.</summary>
        public readonly Vector2 LocalCentre;
        /// <summary>The load's heading relative to the machine, degrees.</summary>
        public readonly float LocalHeadingDegrees;

        public ForkEngagement(bool inPlan, float lateral, float misalign, float insertion, float depth,
                              float loadCentre, Vector2 localCentre, float localHeading)
        {
            InPlan = inPlan;
            LateralMeters = lateral;
            MisalignDegrees = misalign;
            InsertionMeters = insertion;
            DepthAlongForksMeters = depth;
            LoadCentreMeters = loadCentre;
            LocalCentre = localCentre;
            LocalHeadingDegrees = localHeading;
        }
    }

    /// <summary>
    /// ⭐ <b>The fork rules, as pure arithmetic</b> — lift travel, the rating by height and load centre, the
    /// pick-up geometry and the set-down room check. No component, no clock, no randomness: the same
    /// inputs give the same answer on every run (rule 5), and EditMode tests pin every rule.
    ///
    /// <para><b>Frames.</b> World positions are metres on the ground plane; headings are the transform's z
    /// rotation in degrees (counter-clockwise, 0 = +y), the fleet's one convention. The machine frame has
    /// +y as her nose and +x as her right.</para>
    /// </summary>
    public static class ForkMath
    {
        /// <summary>One tick of lift travel toward the driver's demand (−1 lower … +1 raise), clamped to the
        /// mast's range.</summary>
        public static float StepLift(float current, float demand, in ForkSpec spec, float deltaTime)
        {
            demand = Mathf.Clamp(demand, -1f, 1f);
            float rate = demand >= 0f ? spec.RaiseMetersPerSecond : spec.LowerMetersPerSecond;
            float next = current + demand * rate * deltaTime;
            return Mathf.Clamp(next, spec.MinLiftMeters, spec.MaxLiftMeters);
        }

        /// <summary>
        /// The most the forks may hold at <paramref name="liftMeters"/> with the load's centre
        /// <paramref name="loadCentreMeters"/> from the heel, kg. The maker's rating holds at the rated
        /// load centre; a load whose centre sits further out is derated by the ratio of the two (the moment
        /// about the front axle is what tips a machine), and the rating falls linearly with height to
        /// <see cref="ForkSpec.RatedFractionAtMaxLift"/> at full lift.
        /// </summary>
        public static float RatedKgAt(in ForkSpec spec, float liftMeters, float loadCentreMeters)
        {
            float centreFactor = loadCentreMeters > spec.RatedLoadCentreMeters && loadCentreMeters > 0f
                ? spec.RatedLoadCentreMeters / loadCentreMeters
                : 1f;
            float span = spec.MaxLiftMeters - spec.MinLiftMeters;
            float t = span > 0f ? Mathf.Clamp01((liftMeters - spec.MinLiftMeters) / span) : 0f;
            float heightFactor = Mathf.Lerp(1f, spec.RatedFractionAtMaxLift, t);
            return spec.RatedKg * centreFactor * heightFactor;
        }

        /// <summary>Rotate <paramref name="v"/> by <paramref name="degrees"/> counter-clockwise.</summary>
        public static Vector2 Rotate(Vector2 v, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        /// <summary>A world point in the machine's frame.</summary>
        public static Vector2 ToLocal(Vector2 machinePos, float machineHeading, Vector2 world)
            => Rotate(world - machinePos, -machineHeading);

        /// <summary>A machine-frame point in the world.</summary>
        public static Vector2 ToWorld(Vector2 machinePos, float machineHeading, Vector2 local)
            => machinePos + Rotate(local, machineHeading);

        /// <summary>
        /// Where a point of a machine's rig is DRAWN relative to her root, given its plan offset
        /// <paramref name="planOffset"/> (already turned by her heading, metres) and its height
        /// <paramref name="heightMeters"/> above the ground: her rig camera looks down at
        /// <paramref name="elevationDeg"/>, so ground depth draws at sin(elevation) and height at
        /// cos(elevation), the same projection her baked picture uses.
        /// </summary>
        public static Vector2 ProjectRigOffset(Vector2 planOffset, float heightMeters, float elevationDeg)
        {
            float e = elevationDeg * Mathf.Deg2Rad;
            return new Vector2(planOffset.x, planOffset.y * Mathf.Sin(e) + heightMeters * Mathf.Cos(e));
        }

        /// <summary>
        /// Where a load sits against the forks: in the machine's frame, which face the forks are entering,
        /// how far off centre and off square they are, how far in, and the load centre.
        /// <paramref name="heelLocal"/> is the fork heel (the backrest face, centred between the blades) in
        /// the machine frame; the blades run forward from it along +y.
        /// </summary>
        public static ForkEngagement Engagement(in ForkSpec spec, Vector2 heelLocal, Vector2 machinePos,
                                                float machineHeading, Vector2 loadPos, float loadHeading,
                                                in LiftableShape shape)
        {
            Vector2 local = ToLocal(machinePos, machineHeading, loadPos);
            float relHeading = Mathf.DeltaAngle(0f, loadHeading - machineHeading);

            // Which entry axis the forks are nearest: the load's own y axis (either end), or its x axis
            // (either side) when it is four-way.
            float endsMisalign = AxisMisalign(relHeading, 180f);
            float depth = shape.DepthMeters;
            float misalign = endsMisalign;
            if (shape.FourWay)
            {
                float sidesMisalign = AxisMisalign(relHeading - 90f, 180f);
                if (sidesMisalign < endsMisalign)
                {
                    misalign = sidesMisalign;
                    depth = shape.WidthMeters;
                }
            }

            float lateral = local.x - heelLocal.x;
            float nearEdge = local.y - depth * 0.5f;
            float tip = heelLocal.y + spec.ForkLengthMeters;
            float insertion = Mathf.Clamp(tip - nearEdge, 0f, depth);
            float loadCentre = local.y - heelLocal.y;

            bool inPlan = Mathf.Abs(lateral) <= spec.LateralToleranceMeters
                          && misalign <= spec.AlignToleranceDegrees
                          && insertion >= spec.MinInsertionFraction * depth
                          && nearEdge >= heelLocal.y - spec.LateralToleranceMeters;

            return new ForkEngagement(inPlan, lateral, misalign, insertion, depth, loadCentre, local,
                                      relHeading);
        }

        /// <summary>True when the fork tops at <paramref name="liftMeters"/> sit inside the load's pockets:
        /// the blades clear the bottom boards and are below the deck.</summary>
        public static bool InPockets(in ForkSpec spec, float liftMeters, in LiftableShape shape)
            => liftMeters - spec.ForkThicknessMeters >= shape.PocketBottomMeters - 1e-5f
               && liftMeters <= shape.PocketTopMeters + 1e-5f;

        /// <summary>
        /// May these forks take this load now? The geometry (in plan, in the pockets), the speed and the
        /// rating at the pocket height (where the load first comes onto the forks) are all checked;
        /// anything but <see cref="ForkRefusal.None"/> changes nothing.
        /// </summary>
        public static ForkRefusal CheckPickup(in ForkSpec spec, in ForkEngagement engagement, float liftMeters,
                                              float speedMetersPerSecond, float grossKg, in LiftableShape shape)
        {
            if (!engagement.InPlan) return ForkRefusal.NotUnder;
            if (liftMeters > shape.PocketTopMeters + 1e-5f) return ForkRefusal.ForksTooHigh;
            if (!InPockets(spec, liftMeters, shape)) return ForkRefusal.NotUnder;
            if (Mathf.Abs(speedMetersPerSecond) > spec.MaxEngageSpeedMetersPerSecond) return ForkRefusal.TooFast;
            if (grossKg > RatedKgAt(spec, shape.PocketTopMeters, engagement.LoadCentreMeters))
                return ForkRefusal.TooHeavy;
            return ForkRefusal.None;
        }

        /// <summary>May a carried load go up to <paramref name="liftMeters"/>?</summary>
        public static bool CanHoldAt(in ForkSpec spec, float liftMeters, float loadCentreMeters, float grossKg)
            => grossKg <= RatedKgAt(spec, liftMeters, loadCentreMeters);

        /// <summary>
        /// Is there room to set a load down with this footprint here? It must not land on (or within the
        /// clearance of) any other load already standing on the ground. <paramref name="others"/> is read
        /// in order and never changed; the load itself is skipped by reference.
        /// </summary>
        public static bool HasRoom(in ForkSpec spec, ILiftable self, Vector2 at, float heading,
                                   in LiftableShape shape, IReadOnlyList<ILiftable> others)
        {
            if (others == null) return true;
            for (int i = 0; i < others.Count; i++)
            {
                ILiftable o = others[i];
                if (o == null || ReferenceEquals(o, self) || !o.IsAlive) continue;
                if (o.Support != LoadSupportKind.Ground) continue;
                if (FootprintsOverlap(at, heading, shape.HalfExtents, o.Position, o.HeadingDegrees,
                                      o.Shape.HalfExtents, spec.SetDownClearanceMeters))
                    return false;
            }
            return true;
        }

        /// <summary>Do two rectangles on the ground overlap, with <paramref name="clearance"/> added to the
        /// first? Separating-axis test on the four edge normals.</summary>
        public static bool FootprintsOverlap(Vector2 aPos, float aHeading, Vector2 aHalf, Vector2 bPos,
                                             float bHeading, Vector2 bHalf, float clearance)
        {
            Vector2 ah = new Vector2(aHalf.x + clearance, aHalf.y + clearance);
            Vector2 ax = Rotate(Vector2.right, aHeading), ay = Rotate(Vector2.up, aHeading);
            Vector2 bx = Rotate(Vector2.right, bHeading), by = Rotate(Vector2.up, bHeading);
            Vector2 d = bPos - aPos;
            return !Separated(ax, d, ah, ax, ay, bHalf, bx, by)
                   && !Separated(ay, d, ah, ax, ay, bHalf, bx, by)
                   && !Separated(bx, d, ah, ax, ay, bHalf, bx, by)
                   && !Separated(by, d, ah, ax, ay, bHalf, bx, by);
        }

        /// <summary>True when <paramref name="pointWorld"/> lies inside a rectangle centred at
        /// <paramref name="centre"/> with these half extents and heading.</summary>
        public static bool Contains(Vector2 centre, float heading, Vector2 half, Vector2 pointWorld)
        {
            Vector2 p = Rotate(pointWorld - centre, -heading);
            return Mathf.Abs(p.x) <= half.x && Mathf.Abs(p.y) <= half.y;
        }

        private static bool Separated(Vector2 axis, Vector2 d, Vector2 ah, Vector2 ax, Vector2 ay,
                                      Vector2 bh, Vector2 bx, Vector2 by)
        {
            float ra = ah.x * Mathf.Abs(Vector2.Dot(ax, axis)) + ah.y * Mathf.Abs(Vector2.Dot(ay, axis));
            float rb = bh.x * Mathf.Abs(Vector2.Dot(bx, axis)) + bh.y * Mathf.Abs(Vector2.Dot(by, axis));
            return Mathf.Abs(Vector2.Dot(d, axis)) > ra + rb;
        }

        private static float AxisMisalign(float relHeading, float period)
        {
            float m = Mathf.Repeat(relHeading, period);
            return Mathf.Min(m, period - m);
        }
    }

    /// <summary>
    /// <b>A load a machine's forks can take</b>: a pallet now, a fork-pocket tub or crate later. Implemented
    /// in the Vehicles module; read by anything (a spot that counts what stands on it, a future delivery)
    /// through this Core contract without naming the class (rule 4).
    ///
    /// <para><b>One support at a time.</b> A load is on the ground or on one machine's forks, never both and
    /// never neither. Its contents belong to it and travel with it (<see cref="IGoodsLoad"/>).</para>
    /// FLAG lead-architect: new Core contract (liftable loads).
    /// </summary>
    public interface ILiftable
    {
        /// <summary>This load's key in its scene, unique among the loads present (not a Def id).</summary>
        string LiftableId { get; }

        /// <summary>The Unity-null-aware answer for a destroyed load (see <see cref="IDriveSeat.IsAlive"/>).</summary>
        bool IsAlive { get; }

        /// <summary>Centre of its footprint, world metres.</summary>
        Vector2 Position { get; }

        /// <summary>Its heading, degrees (z rotation, counter-clockwise, 0 = +y).</summary>
        float HeadingDegrees { get; }

        /// <summary>Its footprint and fork pockets.</summary>
        LiftableShape Shape { get; }

        /// <summary>Its own mass plus everything on it, kg.</summary>
        float GrossMassKg { get; }

        /// <summary>What holds it up now.</summary>
        LoadSupportKind Support { get; }

        /// <summary>Move it onto (or off) a support. Called only by the machine whose forks take or set it
        /// down, after every check has passed.</summary>
        void SetSupport(LoadSupportKind support);

        /// <summary>Put it at a pose (the forks carry it, or set it down where it is).
        /// <paramref name="liftMeters"/> is the height of its base above the ground.</summary>
        void SetPose(Vector2 position, float headingDegrees, float liftMeters);
    }

    /// <summary>
    /// <b>Every liftable load present</b>, in the order they came in. Loads register themselves when they
    /// are enabled and leave when disabled; machines read the list to find what their forks are under.
    /// Cleared by <see cref="GameServices.Reset"/>. Nothing here is saved.
    /// </summary>
    public static class Liftables
    {
        private static readonly List<ILiftable> _all = new List<ILiftable>();

        /// <summary>The loads present, read-only. Dead entries are dropped by <see cref="Register"/> and
        /// <see cref="Unregister"/>; readers still test <see cref="ILiftable.IsAlive"/>.</summary>
        public static IReadOnlyList<ILiftable> All => _all;

        public static void Register(ILiftable load)
        {
            if (load == null || _all.Contains(load)) return;
            Prune();
            _all.Add(load);
        }

        public static void Unregister(ILiftable load)
        {
            _all.Remove(load);
            Prune();
        }

        public static void Clear() => _all.Clear();

        private static void Prune()
        {
            for (int i = _all.Count - 1; i >= 0; i--)
                if (_all[i] == null || !_all[i].IsAlive) _all.RemoveAt(i);
        }
    }
}

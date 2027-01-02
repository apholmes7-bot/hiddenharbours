using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Fishing
{
    /// <summary>What the skipper is doing with the day's crates once she is fast at her berth.</summary>
    public enum NpcLandingStep
    {
        /// <summary>Not landing: before she is home, with nothing to land, or once it is all done.</summary>
        Aboard,
        /// <summary>Picking a crate up off the deck.</summary>
        Lifting,
        /// <summary>Carrying it across the deck or along the wharf to the buyer.</summary>
        Carrying,
        /// <summary>Putting it down at the buyer's counter.</summary>
        SettingDown,
        /// <summary>At the counter while the buyer weighs the lot.</summary>
        Selling,
        /// <summary>Walking back empty-handed: to the boat for the next crate, or home aboard at the end.</summary>
        WalkingBack,
        /// <summary>Put the load up before taking the first rung.</summary>
        SettingAtRail,
        /// <summary>Both hands on the ladder, the crate waiting on the wharf.</summary>
        Climbing,
        /// <summary>Pick the same crate back up beside the ladder.</summary>
        LiftingOnWharf,
    }

    /// <summary>The landing at one instant.</summary>
    public readonly struct NpcLandingMoment
    {
        public readonly NpcLandingStep Step;
        /// <summary>Where she is, world metres.</summary>
        public readonly Vector2 Position;
        /// <summary>The way she faces, compass degrees.</summary>
        public readonly float HeadingDegrees;
        /// <summary>The crate (grade) in her hands, or -1.</summary>
        public readonly int Crate;
        /// <summary>The grade standing at the head of the ladder while both hands are free, or -1.</summary>
        public readonly int WharfCrate;
        /// <summary>True once she is off the boat: on the ladder or the wharf.</summary>
        public readonly bool Ashore;
        public readonly float Step01;
        /// <summary>True on the ladder between her rail and the wharf top. <see cref="Step01"/> then runs
        /// from where the leg starts to where it ends, so a presenter can pin the foot of the ladder to
        /// the hull as the tide has it.</summary>
        public readonly bool OnLadder;

        /// <summary>World metres per clock second along this leg; zero during a dwell.</summary>
        public readonly Vector2 Velocity;

        public NpcLandingMoment(NpcLandingStep step, Vector2 position, float headingDegrees, int crate, bool ashore, float step01,
                                bool onLadder = false, Vector2 velocity = default)
        {
            Step = step; Position = position; HeadingDegrees = headingDegrees; Ashore = ashore; Step01 = step01;
            WharfCrate = step == NpcLandingStep.Climbing ? crate : -1;
            Crate = onLadder ? -1 : crate;
            OnLadder = onLadder; Velocity = velocity;
        }
    }

    /// <summary>
    /// <b>Landing the day's catch</b>, as a pure function of the day (rule 5). Once she is fast, every crate
    /// that holds a keeper is picked up off the deck, carried by hand over the rail, up to the wharf and
    /// along the Def's route to the buyer's counter, and put down there; she walks back for the next. When
    /// the last crate is down the buyer weighs the lot, and she walks home aboard.
    ///
    /// <para>Nothing is saved: where she is, which crate is in her hands and what stands at the counter at
    /// any clock second are lookups over the plan. The plan moves no money and touches no market.</para>
    /// </summary>
    public sealed class NpcPotLanding
    {
        private struct Key
        {
            public double T0, T1;
            public Vector2 A, B;
            public NpcLandingStep Step;
            public int Crate;
            public bool Ashore;
            public bool Ladder;
            public float Heading;
        }

        private readonly List<Key> _keys = new List<Key>();
        // One row per landing (a trip home with keepers aboard), one column per grade.
        private readonly List<int[]> _crateCount = new List<int[]>();
        private readonly List<double[]> _liftedAt = new List<double[]>();
        private readonly List<double[]> _downAt = new List<double[]>();
        private readonly List<double> _visitStart = new List<double>();
        private readonly List<double> _visitEnd = new List<double>();
        private readonly List<double> _visitSold = new List<double>();
        private int _grades;

        /// <summary>True when the day has at least one keeper to land.</summary>
        public bool HasLanding => _keys.Count > 0;
        /// <summary>Clock second her first landing of the day starts.</summary>
        public double StartSeconds { get; private set; }
        /// <summary>Clock second the buyer has weighed the day's last lot.</summary>
        public double SoldAtSeconds { get; private set; }
        /// <summary>Clock second she is back aboard after her last landing.</summary>
        public double EndSeconds { get; private set; }
        /// <summary>Crates carried up to the counter over the whole day.</summary>
        public int TripCount { get; private set; }
        public int GradeCount => _grades;
        public int SoldCount { get; private set; }
        public float SoldKg { get; private set; }
        /// <summary>Landings in the day: one per trip home with keepers aboard (two on a split day).</summary>
        public int VisitCount => _visitStart.Count;
        /// <summary>Clock second landing <paramref name="visit"/> starts.</summary>
        public double VisitStartSeconds(int visit) => _visitStart[visit];
        /// <summary>Clock second she is back aboard after landing <paramref name="visit"/>.</summary>
        public double VisitEndSeconds(int visit) => _visitEnd[visit];
        /// <summary>Where the crates are put down, world metres.</summary>
        public Vector2 CounterPosition { get; private set; }

        /// <summary>Where the crate for <paramref name="grade"/> stands on a boat at the Def's berth, world metres.</summary>
        public static Vector2 CrateWorld(NpcPotDayDef def, int grade)
            => ToWorld(def, def.CrateLocalMeters + grade * def.CrateStepLocalMeters);

        /// <summary>Where she stands to put the crate for <paramref name="grade"/> down at the buyer's: level with its
        /// place in the row, so it lands where her hands leave it.</summary>
        public static Vector2 CounterStand(NpcPotDayDef def, int grade)
            => def.LandingRoute[def.LandingRoute.Length - 1]
               + Vector2.right * ((grade - (GradesOf(def) - 1) * 0.5f) * def.CounterCrateSpacingMeters);

        /// <summary>The place of the crate for <paramref name="grade"/> at the buyer's, world metres: the offset is measured
        /// on the ground, and the camera draws the way north shorter, as it draws her own reach.</summary>
        public static Vector2 CounterCrate(NpcPotDayDef def, int grade)
            => CounterStand(def, grade) + Vector2.Scale(def.CounterCrateOffsetMeters, new Vector2(1f, IsoGround.GroundDepthScale));

        /// <summary>Which way she faces as she puts a crate down there.</summary>
        public static float CounterHeading(NpcPotDayDef def) => NpcPotDay.Bearing(Vector2.zero, def.CounterCrateOffsetMeters, 0f);

        /// <summary>A hull-local point (x starboard, y bow) on a boat lying at the Def's berth, world metres.</summary>
        public static Vector2 ToWorld(NpcPotDayDef def, Vector2 localMeters)
            => def.BerthPosition
               + NpcPotDay.Starboard(def.BerthHeadingDegrees) * localMeters.x
               + NpcPotDay.Along(def.BerthHeadingDegrees) * localMeters.y;

        /// <summary>Null when the Def can land a catch; otherwise what is missing.</summary>
        public static string Problem(NpcPotDayDef def)
        {
            if (def == null) return "no Def";
            if (def.LandingRoute == null || def.LandingRoute.Length < 2)
                return "LandingRoute needs the top of the ladder and the buyer's counter at least";
            if (def.LandingWalkSpeed <= 0f) return "LandingWalkSpeed must be above zero";
            return null;
        }

        public static NpcPotLanding Build(NpcPotDayDef def, NpcPotDay today, NpcPotDayCatch caught)
        {
            if (def == null || today == null || caught == null || Problem(def) != null) return new NpcPotLanding();
            // A landing for each trip home, of what that trip stowed: one on most days, two on a split day.
            double[] homes = today.TripReturnSeconds != null && today.TripReturnSeconds.Length > 0
                ? today.TripReturnSeconds : new[] { today.ReturnSeconds };
            var plan = new NpcPotLanding { _grades = GradesOf(def) };
            plan.CounterPosition = def.LandingRoute[def.LandingRoute.Length - 1];
            plan.StartSeconds = plan.SoldAtSeconds = plan.EndSeconds = homes[0] + def.LandingStartDelaySeconds;
            int[] before = new int[plan._grades];
            for (int v = 0; v < homes.Length; v++)
            {
                int[] counts = new int[plan._grades];
                for (int g = 0; g < counts.Length; g++)
                {
                    int stowed = caught.StowedAt(homes[v], g);
                    counts[g] = Mathf.Max(0, stowed - before[g]);
                    before[g] = Mathf.Max(before[g], stowed);
                }
                plan.LayVisit(def, homes[v], counts);
            }
            if (plan.TripCount > 0)
            {
                plan.SoldCount = caught.KeptCount;
                plan.SoldKg = caught.KeptKg;
            }
            return plan;
        }

        /// <summary>
        /// Clock seconds from her making fast to being back aboard on the longest landing her Def allows: a crate
        /// of every grade, including both transfers, the climb, the route and the return. Zero when she cannot land at all. A boat
        /// that goes back to a mooring stays alongside at least this long.
        /// </summary>
        public static double LongestSeconds(NpcPotDayDef def)
        {
            if (def == null || Problem(def) != null) return 0d;
            int[] counts = new int[GradesOf(def)];
            for (int g = 0; g < counts.Length; g++) counts[g] = 1;
            var plan = new NpcPotLanding { _grades = counts.Length };
            double start = def.LandingStartDelaySeconds;
            plan.LayVisit(def, 0d, counts);
            return plan.EndSeconds > start ? plan.EndSeconds : start;
        }

        private static int GradesOf(NpcPotDayDef def) => (def.GradeBreaksMm != null ? def.GradeBreaksMm.Length : 0) + 1;

        /// <summary>Lays one landing: she is fast at <paramref name="returnSeconds"/> with
        /// <paramref name="counts"/> keepers in each grade's crate. A trip home with nothing to land lays nothing.</summary>
        private void LayVisit(NpcPotDayDef def, double returnSeconds, int[] counts)
        {
            int grades = counts.Length;
            int last = -1;
            for (int g = 0; g < grades; g++) if (counts[g] > 0) last = g;
            if (last < 0) return;

            var crateCount = (int[])counts.Clone();
            var liftedAt = new double[grades];
            var downAt = new double[grades];
            for (int g = 0; g < grades; g++) liftedAt[g] = downAt[g] = double.MaxValue;
            Vector2[] route = def.LandingRoute;
            CounterPosition = route[route.Length - 1];
            double start = returnSeconds + def.LandingStartDelaySeconds;
            double sold = start;
            if (_visitStart.Count == 0) StartSeconds = start;

            Vector2 helm = ToWorld(def, def.LandingHelmLocalMeters);
            Vector2 rail = ToWorld(def, def.StepAshoreLocalMeters);
            double t = start;
            Vector2 at = helm;

            for (int g = 0; g < grades; g++)
            {
                if (crateCount[g] <= 0) continue;
                Vector2 crate = CrateWorld(def, g);
                Walk(ref t, ref at, crate, def.DeckWalkSeconds, NpcLandingStep.WalkingBack, -1, false);
                Dwell(ref t, at, def.CrateLiftSeconds, NpcLandingStep.Lifting, g, false);
                liftedAt[g] = t;

                Walk(ref t, ref at, rail, def.DeckWalkSeconds, NpcLandingStep.Carrying, g, false);
                // Use the same timed set-down and lift as the two ends of this trip. The extra
                // dwells count in LongestSeconds too, so the next departure cannot cut them short.
                Dwell(ref t, at, def.CrateSetDownSeconds, NpcLandingStep.SettingAtRail, g, false,
                      NpcPotDay.Bearing(at, route[0], def.BerthHeadingDegrees));
                Walk(ref t, ref at, route[0], def.LadderSeconds, NpcLandingStep.Climbing, g, true, ladder: true);
                Dwell(ref t, at, def.CrateLiftSeconds, NpcLandingStep.LiftingOnWharf, g, true, WharfLiftHeading);
                for (int i = 1; i < route.Length; i++)
                {
                    Vector2 to = i < route.Length - 1 ? route[i] : CounterStand(def, g);
                    Walk(ref t, ref at, to, Seconds(at, to, def.LandingWalkSpeed), NpcLandingStep.Carrying, g, true);
                }
                float came = _keys[_keys.Count - 1].Heading;
                Dwell(ref t, at, def.CrateSetDownSeconds, NpcLandingStep.SettingDown, g, true, CounterHeading(def));
                downAt[g] = t;
                TripCount++;

                if (g == last)
                {
                    Walk(ref t, ref at, CounterPosition, Seconds(at, CounterPosition, def.LandingWalkSpeed), NpcLandingStep.WalkingBack, -1, true);
                    Dwell(ref t, at, def.SaleSeconds, NpcLandingStep.Selling, -1, true, came);
                    sold = t;
                }
                for (int i = route.Length - 2; i >= 0; i--)
                    Walk(ref t, ref at, route[i], Seconds(at, route[i], def.LandingWalkSpeed), NpcLandingStep.WalkingBack, -1, true);
                Walk(ref t, ref at, rail, def.LadderSeconds, NpcLandingStep.WalkingBack, -1, true, ladder: true);
            }
            Walk(ref t, ref at, helm, def.DeckWalkSeconds, NpcLandingStep.WalkingBack, -1, false);

            _crateCount.Add(crateCount);
            _liftedAt.Add(liftedAt);
            _downAt.Add(downAt);
            _visitStart.Add(start);
            _visitEnd.Add(t);
            _visitSold.Add(sold);
            SoldAtSeconds = sold;
            EndSeconds = t;
        }

        /// <summary>The landing under way at <paramref name="totalSeconds"/>, or -1 between landings.</summary>
        private int VisitAt(double totalSeconds)
        {
            for (int v = 0; v < _visitStart.Count; v++)
                if (totalSeconds >= _visitStart[v] && totalSeconds < _visitEnd[v]) return v;
            return -1;
        }

        /// <summary>True while she is landing a catch: from fast alongside to back aboard, on any trip home.</summary>
        public bool IsLandingAt(double totalSeconds) => VisitAt(totalSeconds) >= 0;

        /// <summary>Keepers of <paramref name="grade"/> already carried off her deck by <paramref name="totalSeconds"/>,
        /// over every landing of the day so far.</summary>
        public int LandedAt(double totalSeconds, int grade)
        {
            int count = 0;
            for (int v = 0; v < _crateCount.Count; v++)
                if (grade >= 0 && grade < _grades && totalSeconds >= _liftedAt[v][grade]) count += _crateCount[v][grade];
            return count;
        }

        /// <summary>Where she is and what she holds at <paramref name="totalSeconds"/>.</summary>
        public NpcLandingMoment MomentAt(double totalSeconds)
        {
            if (_keys.Count == 0 || !IsLandingAt(totalSeconds))
            {
                Vector2 rest = _keys.Count > 0 ? _keys[0].A : default;
                float head = _keys.Count > 0 ? _keys[0].Heading : 0f;
                return new NpcLandingMoment(NpcLandingStep.Aboard, rest, head, -1, false, 0f);
            }

            int lo = 0, hi = _keys.Count - 1;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (totalSeconds >= _keys[mid].T1) lo = mid + 1; else hi = mid;
            }
            Key k = _keys[lo];
            double span = k.T1 - k.T0;
            float u = span > 1e-9 ? Mathf.Clamp01((float)((totalSeconds - k.T0) / span)) : 1f;
            Vector2 velocity = span > 0d ? (k.B - k.A) / (float)span : Vector2.zero;
            return new NpcLandingMoment(k.Step, Vector2.LerpUnclamped(k.A, k.B, u), k.Heading, k.Crate, k.Ashore, u, k.Ladder, velocity);
        }

        /// <summary>Animals still in the boat's crate for <paramref name="grade"/> at <paramref name="totalSeconds"/>,
        /// counted for the landing under way then (or the next one, or the last once all are done).</summary>
        public int AboardAt(double totalSeconds, int grade)
        {
            if (grade < 0 || grade >= _grades || _crateCount.Count == 0) return 0;
            int v = 0;
            while (v < _visitEnd.Count - 1 && totalSeconds >= _visitEnd[v]) v++;
            return totalSeconds < _liftedAt[v][grade] ? _crateCount[v][grade] : 0;
        }

        /// <summary>Animals standing at the counter; <paramref name="grade"/> -1 counts every crate. None once sold.</summary>
        public int AtCounterAt(double totalSeconds, int grade = -1)
        {
            int count = 0;
            for (int v = 0; v < _crateCount.Count; v++)
            {
                if (totalSeconds >= _visitSold[v]) continue;
                for (int g = 0; g < _grades; g++)
                    if ((grade < 0 || grade == g) && totalSeconds >= _downAt[v][g]) count += _crateCount[v][g];
            }
            return count;
        }

        /// <summary>True once the buyer has taken the lot.</summary>
        public bool IsSoldAt(double totalSeconds) => HasLanding && totalSeconds >= SoldAtSeconds;

        private static float Seconds(Vector2 a, Vector2 b, float speed) => (b - a).magnitude / Mathf.Max(0.01f, speed);

        private void Walk(ref double t, ref Vector2 at, Vector2 to, float seconds, NpcLandingStep step, int crate, bool ashore,
                          bool ladder = false)
        {
            float heading = NpcPotDay.Bearing(at, to, _keys.Count > 0 ? _keys[_keys.Count - 1].Heading : 0f);
            if (seconds > 1e-6f)
                _keys.Add(new Key { T0 = t, T1 = t + seconds, A = at, B = to, Step = step, Crate = crate, Ashore = ashore, Ladder = ladder, Heading = heading });
            t += Mathf.Max(0f, seconds);
            at = to;
        }

        // The north-facing approaches leave the crate to the east, clear of both rails.
        public const float WharfLiftHeading = 90f;

        private void Dwell(ref double t, Vector2 at, float seconds, NpcLandingStep step, int crate, bool ashore,
                           float? face = null)
        {
            float heading = face ?? (_keys.Count > 0 ? _keys[_keys.Count - 1].Heading : 0f);
            if (seconds > 1e-6f)
                _keys.Add(new Key { T0 = t, T1 = t + seconds, A = at, B = at, Step = step, Crate = crate, Ashore = ashore, Heading = heading });
            t += Mathf.Max(0f, seconds);
        }
    }
}

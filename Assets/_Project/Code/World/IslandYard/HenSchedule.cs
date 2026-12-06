using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>What a hen is doing in one frame of her sheet.</summary>
    public enum HenClip
    {
        Stand = 0,
        Peck = 1,
        Walk = 2,
    }

    /// <summary>Where one hen is and which cell of her sheet she shows. Local to her run.</summary>
    public struct HenPose
    {
        /// <summary>False while she is roosting inside the henhouse.</summary>
        public bool Visible;
        /// <summary>Her feet, in the run's local units (the sprite's pivot is her feet).</summary>
        public Vector2 Local;
        /// <summary>Heading 0..7: 0 north (away from the camera), +45 degrees per step, clockwise. It is the
        /// sheet's row.</summary>
        public int Heading;
        public HenClip Clip;
        /// <summary>The frame within the clip.</summary>
        public int Frame;

        /// <summary>The sheet column: stand 0..1, peck 2..5, walk 6..9 (the hen contract's order).</summary>
        public int Column => Clip == HenClip.Stand ? Frame : Clip == HenClip.Peck ? HenSchedule.PeckFirstColumn + Frame
            : HenSchedule.WalkFirstColumn + Frame;

        /// <summary>The cell index into a sheet read row by row: row * columns + column.</summary>
        public int Cell => Heading * HenSchedule.SheetColumns + Column;
    }

    /// <summary>The tunables a flock is driven by, copied once out of its <see cref="HenFlockDef"/> so the
    /// schedule reads a struct and never the asset.</summary>
    public readonly struct HenTuning
    {
        public readonly float BeatSeconds, IdleStepSeconds, WalkUnitsPerSecond;
        public readonly float StandFrameSeconds, PeckFrameSeconds, WalkFrameSeconds;
        public readonly float MoveChance, PeckChance;
        public readonly int AnchorEveryBeats;
        public readonly Rect Walkable;
        public readonly Vector2 PopHole;
        public readonly float RoostHour, WakeHour, StaggerHours, RoostLeadHours;

        public HenTuning(float beatSeconds, float idleStepSeconds, float walkUnitsPerSecond,
                         float standFrameSeconds, float peckFrameSeconds, float walkFrameSeconds,
                         float moveChance, float peckChance, int anchorEveryBeats, Rect walkable, Vector2 popHole,
                         float roostHour, float wakeHour, float staggerHours, float roostLeadHours)
        {
            BeatSeconds = beatSeconds; IdleStepSeconds = idleStepSeconds; WalkUnitsPerSecond = walkUnitsPerSecond;
            StandFrameSeconds = standFrameSeconds; PeckFrameSeconds = peckFrameSeconds; WalkFrameSeconds = walkFrameSeconds;
            MoveChance = moveChance; PeckChance = peckChance; AnchorEveryBeats = anchorEveryBeats;
            Walkable = walkable; PopHole = popHole;
            RoostHour = roostHour; WakeHour = wakeHour; StaggerHours = staggerHours; RoostLeadHours = roostLeadHours;
        }
    }

    /// <summary>
    /// <b>The hens' day, as a pure function of the clock</b> (rule 5). A hen's pose at any moment comes from
    /// <c>(worldSeed, her id, the world's flow seconds, the hour)</c> and nothing else: no saved state, no
    /// step-by-step simulation, so joining at any moment puts every hen where the clock says.
    ///
    /// <para><b>Beats.</b> Her time is cut into beats of <see cref="HenTuning.BeatSeconds"/>, offset per hen.
    /// Each beat has a target point inside the run's walkable rectangle. At the start of a beat she walks from
    /// the last beat's target to this one, then spends the rest of it standing or pecking in short idle steps.
    /// A beat that does not move keeps the previous target; every <see cref="HenTuning.AnchorEveryBeats"/>-th
    /// beat always moves, so the search back for "the last target" is bounded and exact.</para>
    ///
    /// <para><b>Never outside the run.</b> Every target is a point of the walkable rectangle or the pop hole
    /// (which the flock's validation keeps inside it), and she only ever moves on the straight line between
    /// two targets, so she is always inside that convex rectangle.</para>
    ///
    /// <para><b>Night.</b> From her roost hour to her wake hour (each staggered per hen) she is inside the
    /// henhouse and not drawn. In the lead-in before roosting every target is the pop hole, so she walks to
    /// the ramp foot before she goes in; at waking her first walk starts from the pop hole.</para>
    ///
    /// <para>Seeding is <see cref="RoutineSchedule"/>'s FNV-1a hash: process-stable, with no global generator.</para>
    /// </summary>
    public static class HenSchedule
    {
        /// <summary>The hen contract's sheet layout: 10 columns (stand 2, peck 4, walk 4) by 8 headings. This
        /// is the drawing's grammar, not a balance number.</summary>
        public const int SheetColumns = 10, SheetRows = 8, StandFrames = 2, PeckFrames = 4, WalkFrames = 4;
        public const int PeckFirstColumn = StandFrames, WalkFirstColumn = StandFrames + PeckFrames;
        public const int CellsPerSheet = SheetColumns * SheetRows;

        const int StreamPhase = 1, StreamMove = 2, StreamX = 3, StreamY = 4, StreamPeck = 5, StreamFace = 6,
                  StreamRoost = 7, StreamWake = 8;
        const int IdleStepsPerBeatSlot = 1024;

        /// <summary>A hen's stable identity seed.</summary>
        public static uint SeedFor(int worldSeed, string flockId, string henId) =>
            RoutineSchedule.RoutineSeed(worldSeed, (flockId ?? "") + "/" + (henId ?? ""));

        /// <summary>The hour <paramref name="secondsBefore"/> seconds before <paramref name="hourNow"/>, wrapped to 0..24.</summary>
        static float HourBefore(float hourNow, double secondsBefore, double secondsPerHour)
        {
            double h = hourNow - secondsBefore / System.Math.Max(1e-6, secondsPerHour);
            h %= RoutineSchedule.HoursPerDay;
            if (h < 0) h += RoutineSchedule.HoursPerDay;
            return (float)h;
        }

        static bool InWindow(float hour, float from, float to)
        {
            float day = RoutineSchedule.HoursPerDay;
            from = ((from % day) + day) % day;
            to = ((to % day) + day) % day;
            return from <= to ? hour >= from && hour < to : hour >= from || hour < to;
        }

        public static float RoostHourOf(in HenTuning k, uint seed) =>
            k.RoostHour + RoutineSchedule.Hash01(seed, StreamRoost, 0) * k.StaggerHours;

        public static float WakeHourOf(in HenTuning k, uint seed) =>
            k.WakeHour + RoutineSchedule.Hash01(seed, StreamWake, 0) * k.StaggerHours;

        /// <summary>True while she is inside the henhouse at <paramref name="hour"/>.</summary>
        public static bool IsRoosting(in HenTuning k, uint seed, float hour) =>
            InWindow(hour, RoostHourOf(k, seed), WakeHourOf(k, seed));

        static bool HeadsIn(in HenTuning k, uint seed, float hour)
        {
            float roost = RoostHourOf(k, seed);
            return InWindow(hour, roost - k.RoostLeadHours, roost) || IsRoosting(k, seed, hour);
        }

        static bool Moves(in HenTuning k, uint seed, long beat)
        {
            long a = System.Math.Max(1, k.AnchorEveryBeats);
            if (((beat % a) + a) % a == 0) return true;
            return RoutineSchedule.Hash01(seed, StreamMove, unchecked((int)beat)) < k.MoveChance;
        }

        static Vector2 PointOf(in HenTuning k, uint seed, long beat)
        {
            int i = unchecked((int)beat);
            Rect r = k.Walkable;
            return new Vector2(r.xMin + RoutineSchedule.Hash01(seed, StreamX, i) * r.width,
                               r.yMin + RoutineSchedule.Hash01(seed, StreamY, i) * r.height);
        }

        /// <summary>The point she is headed for in <paramref name="beat"/>.</summary>
        static Vector2 TargetOf(in HenTuning k, uint seed, long beat, double phase, double flow, float hourNow, double secondsPerHour)
        {
            int anchor = System.Math.Max(1, k.AnchorEveryBeats);
            for (long j = beat; j > beat - anchor; j--)
            {
                double start = j * (double)k.BeatSeconds - phase;
                if (HeadsIn(k, seed, HourBefore(hourNow, flow - start, secondsPerHour))) return k.PopHole;
                if (Moves(k, seed, j)) return PointOf(k, seed, j);
            }
            return PointOf(k, seed, beat - anchor + 1); // unreachable: one of any `anchor` beats is an anchor
        }

        /// <summary>The heading (0 north, clockwise) of a move along <paramref name="v"/>.</summary>
        public static int HeadingOf(Vector2 v)
        {
            float degrees = Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg;
            int h = Mathf.RoundToInt(degrees / 45f);
            return ((h % SheetRows) + SheetRows) % SheetRows;
        }

        /// <summary>
        /// Her pose at <paramref name="flowSeconds"/> (the clock's flow seconds) when the hour is
        /// <paramref name="hourNow"/>. Pure: the same arguments give the same pose, forever.
        /// </summary>
        public static HenPose PoseAt(in HenTuning k, uint seed, double flowSeconds, float hourNow, double secondsPerHour)
        {
            var pose = new HenPose();
            if (IsRoosting(k, seed, hourNow)) return pose;
            pose.Visible = true;

            double beatLength = System.Math.Max(1e-3, k.BeatSeconds);
            double phase = RoutineSchedule.Hash01(seed, StreamPhase, 0) * beatLength;
            long beat = (long)System.Math.Floor((flowSeconds + phase) / beatLength);
            double into = flowSeconds - (beat * beatLength - phase);

            Vector2 from = TargetOf(k, seed, beat - 1, phase, flowSeconds, hourNow, secondsPerHour);
            Vector2 to = TargetOf(k, seed, beat, phase, flowSeconds, hourNow, secondsPerHour);
            Vector2 way = to - from;
            float distance = way.magnitude;
            double walkSeconds = distance <= 1e-4f ? 0.0
                : System.Math.Min(distance / System.Math.Max(1e-3f, k.WalkUnitsPerSecond), beatLength);

            if (into < walkSeconds)
            {
                pose.Local = Vector2.Lerp(from, to, (float)(into / walkSeconds));
                pose.Heading = HeadingOf(way);
                pose.Clip = HenClip.Walk;
                pose.Frame = (int)(into / System.Math.Max(1e-3f, k.WalkFrameSeconds)) % WalkFrames;
                return pose;
            }

            pose.Local = to;
            pose.Heading = distance > 1e-4f ? HeadingOf(way)
                : Mathf.Min(SheetRows - 1, (int)(RoutineSchedule.Hash01(seed, StreamFace, unchecked((int)beat)) * SheetRows));
            double idle = into - walkSeconds;
            double stepLength = System.Math.Max(1e-3, k.IdleStepSeconds);
            int step = (int)(idle / stepLength);
            double inStep = idle - step * stepLength;
            int stepKey = unchecked((int)(beat * IdleStepsPerBeatSlot + step));
            bool pecks = RoutineSchedule.Hash01(seed, StreamPeck, stepKey) < k.PeckChance;
            double peckLength = PeckFrames * System.Math.Max(1e-3f, k.PeckFrameSeconds);
            if (pecks && inStep < peckLength)
            {
                pose.Clip = HenClip.Peck;
                pose.Frame = System.Math.Min(PeckFrames - 1, (int)(inStep / System.Math.Max(1e-3f, k.PeckFrameSeconds)));
            }
            else
            {
                pose.Clip = HenClip.Stand;
                pose.Frame = (int)(idle / System.Math.Max(1e-3f, k.StandFrameSeconds)) % StandFrames;
            }
            return pose;
        }
    }
}

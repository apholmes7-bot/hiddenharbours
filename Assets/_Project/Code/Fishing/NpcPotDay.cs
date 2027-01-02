using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Fishing
{
    /// <summary>What an NPC pot boat is doing at an instant of her day.</summary>
    public enum NpcPotBoatStage
    {
        /// <summary>Moored: before she casts off or after she is made fast.</summary>
        AtBerth,
        PassageOut,
        /// <summary>Lying to a pot, drawing its buoy to the rail.</summary>
        Gaffing,
        /// <summary>The pot is coming up the rope.</summary>
        Hauling,
        /// <summary>The pot is aboard and being worked.</summary>
        DeckWork,
        /// <summary>Easing along the string between a haul and a set, or on to the next pot.</summary>
        Shifting,
        /// <summary>The pot is going back over.</summary>
        Setting,
        PassageHome,
        /// <summary>Alongside, swinging to the berth's heading (or picking up her mooring, onto its heading).</summary>
        MakingFast,
        /// <summary>Resting on her swing mooring (a Def that <see cref="NpcPotDayDef.LiesToMooring"/>). Not boardable.</summary>
        AtMooring,
        /// <summary>Inside the harbour between her mooring and her berth, either way.</summary>
        Harbour,
    }

    /// <summary>Where one pot is in its day.</summary>
    public enum NpcPotPhase
    {
        /// <summary>On the bottom, buoy on the surface.</summary>
        Soaking,
        /// <summary>Its buoy is being drawn to the rail; the pot is still on the bottom.</summary>
        Gaffed,
        /// <summary>Coming up the rope.</summary>
        Hauling,
        /// <summary>On deck.</summary>
        Aboard,
        /// <summary>Going down again at today's position.</summary>
        Setting,
        /// <summary>Out of the water: her season is closed, or it is setting day and the pot is still aboard.</summary>
        Ashore,
    }

    /// <summary>The boat at one instant: a lookup on the day's track, never an integration.</summary>
    public readonly struct NpcPotBoatPose
    {
        public readonly Vector2 Position;
        /// <summary>Compass heading of the bow (0 = North, clockwise).</summary>
        public readonly float HeadingDegrees;
        public readonly NpcPotBoatStage Stage;
        /// <summary>The pot being worked, or -1 on passage and at the berth.</summary>
        public readonly int PotIndex;
        /// <summary>Progress through the stage's current step, 0 to 1.</summary>
        public readonly float Stage01;
        /// <summary>Clock seconds in the current segment, for presentation of its timed movement.</summary>
        public readonly double StageSeconds;

        public NpcPotBoatPose(Vector2 position, float headingDegrees, NpcPotBoatStage stage, int potIndex, float stage01,
                             double stageSeconds = 0d)
        {
            Position = position;
            HeadingDegrees = headingDegrees;
            Stage = stage;
            PotIndex = potIndex;
            Stage01 = stage01;
            StageSeconds = stageSeconds;
        }

        /// <summary>True while she is making way through the water (lamps, wake).</summary>
        public bool UnderWay => Stage == NpcPotBoatStage.PassageOut || Stage == NpcPotBoatStage.PassageHome
                                || Stage == NpcPotBoatStage.Shifting || Stage == NpcPotBoatStage.Harbour;

        /// <summary>True while she lies still: fast at her berth or on her mooring.</summary>
        public bool Resting => Stage == NpcPotBoatStage.AtBerth || Stage == NpcPotBoatStage.AtMooring;
    }

    /// <summary>One pot at one instant.</summary>
    public readonly struct NpcPotState
    {
        public readonly NpcPotPhase Phase;
        /// <summary>Progress through <see cref="Phase"/>, 0 to 1 (0 while soaking or aboard).</summary>
        public readonly float Phase01;
        /// <summary>Where the pot lies, or is going down, on the seabed.</summary>
        public readonly Vector2 Seabed;
        /// <summary>The clock second the pot last reached the bottom there: the start of its soak.</summary>
        public readonly double SetAtSeconds;

        public NpcPotState(NpcPotPhase phase, float phase01, Vector2 seabed, double setAtSeconds)
        {
            Phase = phase;
            Phase01 = phase01;
            Seabed = seabed;
            SetAtSeconds = setAtSeconds;
        }
    }

    /// <summary>
    /// <b>One NPC boat's whole day at the pots, as a pure function of <c>(def, worldSeed, dayIndex,
    /// secondsPerDay)</c></b> (rule 5). Built once per day; after that the boat's pose and every pot's state at
    /// any clock second are lookups. Load the game at any hour and boat, pots and buoys are where the clock says.
    ///
    /// <para><b>The day.</b> Cast off, run out, then at each pot in turn: lie to it with the pot to starboard,
    /// gaff the buoy, haul the pot, work it on deck, ease to today's position and set it again; then run home
    /// and make fast.</para>
    ///
    /// <para><b>A swing mooring</b> (<see cref="NpcPotDayDef.LiesToMooring"/>): she rests on it instead of at her
    /// berth, comes in and lies alongside before she casts off (long enough for a hand to step aboard), and once
    /// home stays alongside to land, then goes back out to it. Every time is still the clock's; a Def without a
    /// mooring builds exactly the day it always did.</para>
    ///
    /// <para><b>Two days make a pot.</b> A pot lies where the latest set put it: today's once today's set is
    /// done, yesterday's until today's haul. So <see cref="PotAt"/> takes today's plan and yesterday's and needs
    /// nothing else. The fishery did not start with the player: day 0 hauls what day -1 set.</para>
    ///
    /// <para>Engine-light: Vector2 and Mathf only, no allocation after <see cref="Build"/>.</para>
    /// </summary>
    public sealed class NpcPotDay
    {
        private struct Segment
        {
            public double T0, T1;
            public Vector2 A, B;
            public float HeadFrom, HeadTo, TurnSeconds;
            public NpcPotBoatStage Stage;
            public int Pot;
            /// <summary>A steered piece (<see cref="NpcHelmPath"/>): she runs <see cref="Piece"/> from speed
            /// <see cref="V0"/> at constant acceleration <see cref="Acc"/>, her heading the track's own.</summary>
            public bool Helm;
            /// <summary>She runs the piece stern first: her bow points the other way from her track.</summary>
            public bool Astern;
            /// <summary>Degrees from her track to her bow: 0 ahead, 180 astern, ±90 closing or opening a wharf face
            /// sideways (<see cref="Cursor.Sidle"/>).</summary>
            public float BowOffset;
            public NpcHelmPiece Piece;
            public float V0, Acc;
        }

        private const int StreamDepart = 1;
        private const int StreamShift = 2;
        private const int StreamSecondDepart = 3;

        private Segment[] _segments = Array.Empty<Segment>();
        private Vector2 _rest;
        private float _restHeading;
        private NpcPotBoatStage _restStage = NpcPotBoatStage.AtBerth;

        public int DayIndex { get; private set; }
        /// <summary>False on a day her season is closed: she stays at her berth and her pots are ashore.</summary>
        public bool Fishing { get; private set; } = true;
        /// <summary>True on the first open day after a closed one: she carries the pots out and only sets them.</summary>
        public bool SettingDay { get; private set; }
        /// <summary>Clock second the day begins.</summary>
        public double DayStartSeconds { get; private set; }
        /// <summary>Clock second she casts off.</summary>
        public double DepartSeconds { get; private set; }
        /// <summary>Clock second she is fast at the berth again.</summary>
        public double ReturnSeconds { get; private set; }
        /// <summary>Clock second she leaves where she rests: <see cref="DepartSeconds"/>, or earlier when she slips
        /// her mooring to come alongside first.</summary>
        public double ActiveFromSeconds { get; private set; }
        /// <summary>Clock second she rests again: <see cref="ReturnSeconds"/>, or later when she goes back to her
        /// mooring after landing.</summary>
        public double ActiveUntilSeconds { get; private set; }
        /// <summary>Clock second she is fast alongside her berth before she casts off (a hand may step aboard from
        /// then until <see cref="DepartSeconds"/>). The day's start for a boat that lies at her berth all night.</summary>
        public double AlongsideFromSeconds { get; private set; }
        /// <summary>Clock second she casts off from her berth for her mooring once home; the day's end for a boat
        /// that lies at her berth all night. Her landing must be done by then.</summary>
        public double LeavesBerthSeconds { get; private set; }
        public int PotCount => SetPositions.Length;

        /// <summary>When she next leaves her berth after <paramref name="totalSeconds"/>, for the grounds
        /// (<paramref name="forWork"/>) or for her mooring; <see cref="double.PositiveInfinity"/> when she does not
        /// again today.</summary>
        public double NextLeavesBerth(double totalSeconds, out bool forWork)
        {
            double next = double.PositiveInfinity;
            forWork = false;
            if (_restStage == NpcPotBoatStage.AtMooring && LeavesBerthSeconds > totalSeconds) next = LeavesBerthSeconds;
            for (int i = 0; i < TripDepartSeconds.Length; i++)
                if (TripDepartSeconds[i] > totalSeconds && TripDepartSeconds[i] <= next) { next = TripDepartSeconds[i]; forWork = true; }
            return next;
        }
        /// <summary>Pots on her whole string (<see cref="NpcPotDayDef.StringPots"/>, never under today's section).</summary>
        public int StringPots { get; private set; }
        /// <summary>Sections in her string: the days it takes her to visit all of it.</summary>
        public int Sections { get; private set; } = 1;
        /// <summary>The section she works today (<see cref="SectionOn"/>).</summary>
        public int Section { get; private set; }
        /// <summary>When each trip of the day leaves her berth: one on a working day, several on setting day for a
        /// string her deck cannot carry at once. Empty on a closed day.</summary>
        public double[] TripDepartSeconds { get; private set; } = Array.Empty<double>();
        /// <summary>Pots she carries out on each trip (setting day); 0 on a working day.</summary>
        public int[] TripLoad { get; private set; } = Array.Empty<int>();
        /// <summary>Setting day: when each pot of the whole string goes over the side. Empty on any other day.</summary>
        public double[] StringSetStart { get; private set; } = Array.Empty<double>();
        /// <summary>When she is fast at her berth at the end of each trip of <see cref="TripDepartSeconds"/>: where
        /// each landing starts. The last is <see cref="ReturnSeconds"/>. Empty on a closed day.</summary>
        public double[] TripReturnSeconds { get; private set; } = Array.Empty<double>();

        /// <summary>True when <paramref name="def"/> splits a hauling day into a morning and an afternoon trip.</summary>
        public static bool SplitsTheDay(NpcPotDayDef def)
            => def != null && def.SecondTripPots > 0 && def.SecondTripPots < def.PotCount && def.SecondTripDepartHour > 0f;

        /// <summary>Her whole string's pot count: <see cref="NpcPotDayDef.StringPots"/>, at least one section.</summary>
        public static int StringPotsOf(NpcPotDayDef def)
            => def == null ? 0 : Mathf.Max(def.StringPots, def.PotCount);

        /// <summary>The section of her string she works on day <paramref name="dayIndex"/>: she rotates through
        /// them one a day. Pure; nothing saved.</summary>
        public static int SectionOn(NpcPotDayDef def, int dayIndex)
        {
            if (def == null || def.PotCount < 1) return 0;
            int sections = (StringPotsOf(def) + def.PotCount - 1) / def.PotCount;
            int s = dayIndex % sections;
            return s < 0 ? s + sections : s;
        }

        /// <summary>Which pot of her whole string today's pot <paramref name="potIndex"/> is.</summary>
        public int StringIndexOf(int potIndex)
            => StringPots <= 0 ? potIndex : (Section * PotCount + potIndex) % StringPots;

        /// <summary>Where today's set puts each pot.</summary>
        public Vector2[] SetPositions { get; private set; } = Array.Empty<Vector2>();
        /// <summary>Clock second the gaff reaches for each pot's buoy.</summary>
        public double[] GaffStart { get; private set; } = Array.Empty<double>();
        /// <summary>Clock second the buoy is at the rail and the pot starts up.</summary>
        public double[] HaulStart { get; private set; } = Array.Empty<double>();
        /// <summary>Clock second the pot is on deck.</summary>
        public double[] HaulEnd { get; private set; } = Array.Empty<double>();
        /// <summary>Clock second the pot goes back over.</summary>
        public double[] SetStart { get; private set; } = Array.Empty<double>();
        /// <summary>Clock second the pot is on the bottom and its buoy is streaming: the new soak begins.</summary>
        public double[] SetEnd { get; private set; } = Array.Empty<double>();

        /// <summary>The day a clock second falls in.</summary>
        public static int DayIndexOf(double totalSeconds, double secondsPerDay)
            => secondsPerDay > 0.0 ? (int)Math.Floor(totalSeconds / secondsPerDay) : 0;

        /// <summary>Why <paramref name="def"/> cannot make a day, or null when it can.</summary>
        public static string Problem(NpcPotDayDef def)
        {
            if (def == null) return "no Def";
            if (def.Trap == null) return "no Trap";
            if (def.PotCount < 1) return "PotCount is under 1";
            if (def.StringPots > 0 && def.StringPots < def.PotCount) return "StringPots is under PotCount (today's section)";
            if (def.PassageOut == null || def.PassageOut.Length == 0) return "PassageOut is empty";
            if (def.PassageHome == null || def.PassageHome.Length == 0) return "PassageHome is empty";
            if (def.HarbourSpeed <= 0f || def.CruiseSpeed <= 0f || def.WorkSpeed <= 0f) return "a speed is not positive";
            if (def.DailyShiftMeters >= def.PotSpacingMeters) return "DailyShiftMeters reaches the next pot";
            if (def.HelmsAlongside && (def.TurningRadiusMeters <= 0f || def.GatherWayMeters <= 0f || def.ShedWayMeters <= 0f))
                return "a helm distance is not positive";
            return null;
        }

        /// <summary>The unit vector a compass heading points along (0 = North = +y, clockwise).</summary>
        public static Vector2 Along(float headingDegrees)
        {
            float r = headingDegrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(r), Mathf.Cos(r));
        }

        /// <summary>The unit vector to starboard of a compass heading.</summary>
        public static Vector2 Starboard(float headingDegrees)
        {
            float r = headingDegrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(r), -Mathf.Sin(r));
        }

        /// <summary>The compass bearing from one point to another; <paramref name="fallback"/> when they coincide.</summary>
        public static float Bearing(Vector2 from, Vector2 to, float fallback)
        {
            Vector2 d = to - from;
            if (d.sqrMagnitude < 1e-8f) return fallback;
            float deg = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
            return deg < 0f ? deg + 360f : deg;
        }

        /// <summary>A stable 0..1 draw for this boat, day, pot and stream. No hidden state.</summary>
        public static float Hash01(WeatherSeeds worldSeed, string defId, int dayIndex, int potIndex, int stream)
        {
            uint h = 2166136261u;
            h = StableHash.Fold(h, worldSeed.OnDay(dayIndex));
            h = StableHash.Fold(h, defId);
            h = StableHash.Fold(h, dayIndex);
            h = StableHash.Fold(h, potIndex);
            h = StableHash.Fold(h, stream);
            return (StableHash.Finalize(h) >> 8) / 16777216f;
        }

        /// <summary>Where day <paramref name="dayIndex"/>'s set puts pot <paramref name="potIndex"/> on the seabed.</summary>
        public static Vector2 PotPosition(NpcPotDayDef def, WeatherSeeds worldSeed, int dayIndex, int potIndex)
        {
            float shift = Hash01(worldSeed, def.Id, dayIndex, potIndex, StreamShift) * def.DailyShiftMeters;
            return def.StringStart + Along(def.StringBearingDegrees) * (potIndex * def.PotSpacingMeters + shift);
        }

        /// <summary>Where she lies to work a pot at <paramref name="pot"/>: the pot to starboard, bow along the string.</summary>
        public static Vector2 StationFor(NpcPotDayDef def, Vector2 pot)
            => pot - Starboard(def.StringBearingDegrees) * def.LayAlongsideMeters;

        /// <summary>Where she rests when she is not working: her mooring when she lies to one, else her berth.
        /// The scene's moored boat lies here.</summary>
        public static Vector2 RestPosition(NpcPotDayDef def)
            => def != null && def.LiesToMooring ? def.MooringPosition : def != null ? def.BerthPosition : Vector2.zero;

        /// <summary>Her heading where she rests (<see cref="RestPosition"/>).</summary>
        public static float RestHeadingDegrees(NpcPotDayDef def)
            => def != null && def.LiesToMooring ? def.MooringHeadingDegrees : def != null ? def.BerthHeadingDegrees : 0f;

        /// <summary>The stable instance id of an NPC pot, for the catch maths. Never a player pot's id.</summary>
        public static string PotInstanceId(NpcPotDayDef def, int potIndex) => "npc." + def.Id + "." + potIndex;

        /// <summary>
        /// Whether her season is open on day <paramref name="dayIndex"/>: a pure read of the calendar
        /// (<see cref="GameCalendar.AtDay"/>) against her <see cref="NpcPotDayDef.Season"/>. No season = every day.
        /// </summary>
        public static bool FishesOn(NpcPotDayDef def, int dayIndex, int daysPerSeason, int startDayOfYear)
        {
            if (def == null || def.Season == null) return true;
            CalendarDate date = GameCalendar.AtDay(dayIndex, daysPerSeason, startDayOfYear);
            return FishingSeasonMath.IsOpen(def.Season, new SeasonDate(date.Season, date.DayOfSeason, daysPerSeason));
        }

        /// <summary>Builds the day. Call <see cref="Problem"/> first; a Def with a problem gives a day at the berth.
        /// Reads no season: every day is a working day (see the calendar overload).</summary>
        public static NpcPotDay Build(NpcPotDayDef def, WeatherSeeds worldSeed, int dayIndex, double secondsPerDay,
                                      Func<double, float> windAt = null)
            => ReadsTheWind(def, windAt)
                ? BuildInWind(def, worldSeed, dayIndex, secondsPerDay, windAt, null)
                : Build(def, worldSeed, dayIndex, secondsPerDay, fishing: true, settingDay: false);

        /// <summary>Day <paramref name="dayIndex"/> built as her setting day whatever her season says: what setting her
        /// whole string would take (a def with no season never has one on the calendar).</summary>
        public static NpcPotDay BuildSettingDay(NpcPotDayDef def, WeatherSeeds worldSeed, int dayIndex, double secondsPerDay)
            => Build(def, worldSeed, dayIndex, secondsPerDay, fishing: true, settingDay: true);

        /// <summary>
        /// Builds the day under her season (<see cref="FishesOn"/>): a closed day is a day at the berth with
        /// her pots ashore, and the first open day after a closed one is setting day. A Def with no season
        /// builds exactly the day the plain overload does.
        /// </summary>
        public static NpcPotDay Build(NpcPotDayDef def, WeatherSeeds worldSeed, int dayIndex, double secondsPerDay,
                                      int daysPerSeason, int startDayOfYear, Func<double, float> windAt = null)
        {
            if (ReadsTheWind(def, windAt))
                return BuildInWind(def, worldSeed, dayIndex, secondsPerDay, windAt,
                                   d => FishesOn(def, d, daysPerSeason, startDayOfYear));
            bool open = FishesOn(def, dayIndex, daysPerSeason, startDayOfYear);
            bool openYesterday = FishesOn(def, dayIndex - 1, daysPerSeason, startDayOfYear);
            return Build(def, worldSeed, dayIndex, secondsPerDay, open, open && !openYesterday);
        }

        // ---- the wind: does she sail? ------------------------------------------------------------------

        /// <summary>True on a day her season is open and the wind keeps her in from morning to night.</summary>
        public bool StaysIn { get; private set; }

        /// <summary>Clock seconds she waits past her usual cast-off for the wind to settle. 0 on most days.</summary>
        public double WaitedSeconds { get; private set; }

        /// <summary>True on a split day whose afternoon trip the wind took: those pots soak another night.</summary>
        public bool LeavesTheAfternoon { get; private set; }

        /// <summary>False for a pot nobody lifted today because the wind kept her in: it soaks on where it was
        /// last set, and <see cref="SetEnd"/> still says when that was.</summary>
        public bool WorkedToday(int potIndex)
            => _left == null || potIndex < 0 || potIndex >= _left.Length || !_left[potIndex];

        /// <summary>When the last pot she has worked today by <paramref name="now"/> went over the side; negative
        /// infinity before the first. A pot left soaking is not one of them.</summary>
        public double LastPotSetBy(double now)
        {
            double last = double.NegativeInfinity;
            for (int i = 0; i < PotCount; i++)
                if (WorkedToday(i) && SetEnd[i] <= now && SetEnd[i] > last) last = SetEnd[i];
            return last;
        }

        /// <summary>True while she lies in for the wind: her skipper is ashore, not standing aboard.</summary>
        public bool HeldByWind(double totalSeconds)
            => StaysIn || (WaitedSeconds > 0.0 && totalSeconds < ActiveFromSeconds);

        private bool[] _left;

        /// <summary>How many days back a string is looked for that the wind has kept from being lifted.</summary>
        private const int WindLookBackDays = 28;
        /// <summary>How finely a trip's hours are read for a puff, and how finely she puts off her cast-off.</summary>
        private const double WindReadHours = 0.1, WindWaitStepHours = 1.0 / 6.0;

        /// <summary>What the wind makes of one day: does she sail, how much later, and does she go out again.</summary>
        private readonly struct WindPlan
        {
            public readonly bool Sails, Afternoon;
            public readonly double Wait;
            public WindPlan(bool sails, double wait, bool afternoon) { Sails = sails; Wait = wait; Afternoon = afternoon; }
            public static WindPlan AsUsual => new WindPlan(true, 0.0, true);
        }

        private static bool ReadsTheWind(NpcPotDayDef def, Func<double, float> windAt)
            => def != null && windAt != null && def.StaysInFromWind > 0f && Problem(def) == null;

        /// <summary>The wind speed over a boat's own region at any clock time, or null when nothing in the scene
        /// knows a region's wind (she then sails as she always has).</summary>
        public static Func<double, float> WindOver(NpcPotDayDef def, object environment)
        {
            if (def == null || !(def.StaysInFromWind > 0f) || !(environment is IRegionWindSource source)) return null;
            string region = def.CatchRegionId;
            return t => source.WindIn(region, t).magnitude;
        }

        /// <summary>The day under the wind. Every answer comes from the season, the seed and the wind of the hours
        /// concerned, so any day can be asked for by itself and nothing is saved.</summary>
        private static NpcPotDay BuildInWind(NpcPotDayDef def, WeatherSeeds worldSeed, int dayIndex, double secondsPerDay,
                                             Func<double, float> windAt, Func<int, bool> openOn)
        {
            bool Open(int d) => openOn == null || openOn(d);

            // A setting day is the first open day she can get out on: a blown-out one is put off to the next.
            bool SettingOn(int d, int back)
                => Open(d) && (!Open(d - 1)
                               || (back > 0 && SettingOn(d - 1, back - 1) && !PlanOn(d - 1, true).Sails));

            WindPlan PlanOn(int d, bool setting)
            {
                if (d < 0) return WindPlan.AsUsual;   // before the first day there is no weather anybody met
                NpcPotDay usual = Build(def, worldSeed, d, secondsPerDay, true, setting);
                double perHour = secondsPerDay / 24.0;
                double[] outAt = usual.TripDepartSeconds, home = usual.TripReturnSeconds;
                bool split = !setting && outAt.Length == 2;
                double firstHome = split ? home[0] : usual.ReturnSeconds;
                for (double wait = 0.0; wait <= def.WaitsForWindHours * perHour + 1e-6; wait += WindWaitStepHours * perHour)
                {
                    if (Blows(usual.ActiveFromSeconds + wait, firstHome + wait)) continue;
                    if (usual.ActiveUntilSeconds + (split ? 0.0 : wait) > usual.DayStartSeconds + secondsPerDay) break;
                    double landed = firstHome + wait + NpcPotLanding.LongestSeconds(def) + def.AlongsideAfterLandingSeconds;
                    double late = split ? Math.Max(0.0, landed - outAt[1]) : 0.0;
                    bool again = split && !Blows(outAt[1] + late, home[1] + late)
                                 && usual.ActiveUntilSeconds + late <= usual.DayStartSeconds + secondsPerDay;
                    return new WindPlan(true, wait, again);
                }
                return new WindPlan(false, 0.0, false);

                bool Blows(double from, double to)
                {
                    for (double t = from; t < to; t += WindReadHours * perHour)
                        if (windAt(t) >= def.StaysInFromWind) return true;
                    return windAt(to) >= def.StaysInFromWind;
                }
            }

            // The last day a pot of the morning's (or the afternoon's) share was lifted and set again.
            int LastLiftedBefore(int d, bool afternoonPot)
            {
                for (int j = d - 1; j >= d - WindLookBackDays; j--)
                {
                    if (!Open(j)) return d - 1;
                    bool setting = SettingOn(j, WindLookBackDays);
                    WindPlan p = PlanOn(j, setting);
                    if (p.Sails && (setting || !afternoonPot || p.Afternoon)) return j;
                }
                return d - WindLookBackDays - 1;
            }

            if (!Open(dayIndex)) return Build(def, worldSeed, dayIndex, secondsPerDay, false, false);
            bool settingToday = SettingOn(dayIndex, WindLookBackDays);
            WindPlan plan = PlanOn(dayIndex, settingToday);
            if (settingToday && !plan.Sails)
            {
                NpcPotDay putOff = Build(def, worldSeed, dayIndex, secondsPerDay, false, false);
                putOff.StaysIn = true;
                return putOff;
            }

            int n = def.PotCount;
            int morning = !settingToday && SplitsTheDay(def) ? n - def.SecondTripPots : n;
            int morningLaid = settingToday ? dayIndex - 1 : LastLiftedBefore(dayIndex, false);
            int afternoonLaid = morning < n ? LastLiftedBefore(dayIndex, true) : morningLaid;
            NpcPotDay day = Build(def, worldSeed, dayIndex, secondsPerDay, true, settingToday, plan, morningLaid, afternoonLaid);
            CarryOver(morning, n, !plan.Afternoon, afternoonLaid);
            CarryOver(0, morning, !plan.Sails, morningLaid);
            return day;

            // Pots nobody lifted lie where, and since, they were last set.
            void CarryOver(int from, int to, bool left, int laidOn)
            {
                if (!left || from >= to) return;
                NpcPotDay laid = laidOn < dayIndex - WindLookBackDays
                    ? Build(def, worldSeed, laidOn, secondsPerDay, true, false)
                    : BuildInWind(def, worldSeed, laidOn, secondsPerDay, windAt, openOn);
                day._left ??= new bool[n];
                for (int i = from; i < to; i++)
                {
                    day._left[i] = true;
                    day.SetPositions[i] = laid.SetPositions[i];
                    day.SetEnd[i] = laid.SetEnd[i];
                    day.GaffStart[i] = day.HaulStart[i] = day.HaulEnd[i] = day.SetStart[i] = double.MaxValue;
                }
            }
        }

        private static NpcPotDay Build(NpcPotDayDef def, WeatherSeeds worldSeed, int dayIndex, double secondsPerDay,
                                       bool fishing, bool settingDay)
            => Build(def, worldSeed, dayIndex, secondsPerDay, fishing, settingDay, WindPlan.AsUsual, dayIndex - 1, dayIndex - 1);

        private static NpcPotDay Build(NpcPotDayDef def, WeatherSeeds worldSeed, int dayIndex, double secondsPerDay,
                                       bool fishing, bool settingDay, WindPlan plan, int morningLaid, int afternoonLaid)
        {
            var day = new NpcPotDay
            {
                DayIndex = dayIndex,
                DayStartSeconds = dayIndex * secondsPerDay,
                Fishing = fishing,
                SettingDay = settingDay,
            };
            day.AlongsideFromSeconds = day.DayStartSeconds;
            day.LeavesBerthSeconds = day.DayStartSeconds + secondsPerDay;
            if (Problem(def) != null)
            {
                day.DepartSeconds = day.ReturnSeconds = day.ActiveFromSeconds = day.ActiveUntilSeconds = day.DayStartSeconds;
                return day;
            }

            day._rest = RestPosition(def);
            day._restHeading = RestHeadingDegrees(def);
            day._restStage = def.LiesToMooring ? NpcPotBoatStage.AtMooring : NpcPotBoatStage.AtBerth;
            if (def.LiesToMooring) day.AlongsideFromSeconds = day.LeavesBerthSeconds = day.DayStartSeconds;

            int n = def.PotCount;
            day.StringPots = StringPotsOf(def);
            day.Sections = (day.StringPots + n - 1) / n;
            day.Section = SectionOn(def, dayIndex);
            day.SetPositions = new Vector2[n];
            day.GaffStart = new double[n];
            day.HaulStart = new double[n];
            day.HaulEnd = new double[n];
            day.SetStart = new double[n];
            day.SetEnd = new double[n];

            if (!fishing)
            {
                // Closed: she never casts off. The arrays keep their length so a pot can still be asked about
                // (it answers Ashore), and every time is the day's start.
                for (int i = 0; i < n; i++)
                {
                    day.SetPositions[i] = PotPosition(def, worldSeed, dayIndex, i);
                    day.GaffStart[i] = day.HaulStart[i] = day.HaulEnd[i] = day.SetStart[i] = day.SetEnd[i] = day.DayStartSeconds;
                }
                day.DepartSeconds = day.ReturnSeconds = day.ActiveFromSeconds = day.ActiveUntilSeconds = day.DayStartSeconds;
                return day;
            }

            if (!plan.Sails)
            {
                // In for the wind: she lies where she rests all day, and her pots soak on.
                day.StaysIn = true;
                day.DepartSeconds = day.ReturnSeconds = day.ActiveFromSeconds = day.ActiveUntilSeconds = day.DayStartSeconds;
                return day;
            }

            double gameMinute = secondsPerDay / 1440.0;
            double jitter = (Hash01(worldSeed, def.Id, dayIndex, -1, StreamDepart) * 2.0 - 1.0)
                            * def.DepartJitterMinutes * gameMinute;
            day.DepartSeconds = day.DayStartSeconds + def.DepartHour / 24.0 * secondsPerDay + jitter + plan.Wait;
            day.WaitedSeconds = plan.Wait;

            var segments = new List<Segment>(def.PassageOut.Length + def.PassageHome.Length + n * 6 + 8);
            day.ActiveFromSeconds = day.DepartSeconds;
            if (def.LiesToMooring)
            {
                day.AlongsideFromSeconds = ComeAlongside(def, day.DepartSeconds, segments, out double slipped);
                day.ActiveFromSeconds = slipped;
            }
            var cursor = new Cursor
            {
                T = day.DepartSeconds,
                Position = def.BerthPosition,
                Heading = def.BerthHeadingDegrees,
                Turn = def.TurnSeconds,
            };

            if (settingDay && day.StringPots > n)
            {
                SetInTrips(def, worldSeed, dayIndex, day, segments, ref cursor);
            }
            else
            {
                SailAndWork(def, worldSeed, dayIndex, day, segments, ref cursor, settingDay, secondsPerDay,
                            plan.Afternoon, morningLaid, afternoonLaid);
                if (day.TripDepartSeconds.Length == 0)
                {
                    day.TripDepartSeconds = new[] { day.DepartSeconds };
                    day.TripLoad = new[] { settingDay ? n : 0 };
                    day.TripReturnSeconds = new[] { cursor.T };
                }
                day.StringSetStart = settingDay ? (double[])day.SetStart.Clone() : Array.Empty<double>();
            }

            day.ReturnSeconds = cursor.T;
            day.ActiveUntilSeconds = cursor.T;
            if (def.LiesToMooring)
            {
                // Home: fast alongside while she lands, then back out to her mooring.
                cursor.Dwell(segments, (float)(NpcPotLanding.LongestSeconds(def) + def.AlongsideAfterLandingSeconds), NpcPotBoatStage.AtBerth, -1, def.BerthHeadingDegrees);
                day.LeavesBerthSeconds = cursor.T;
                HarbourRun(def, segments, ref cursor, def.MooringPosition, def.MooringHeadingDegrees);
                cursor.Dwell(segments, def.MakeFastSeconds, NpcPotBoatStage.MakingFast, -1, def.MooringHeadingDegrees);
                day.ActiveUntilSeconds = cursor.T;
            }
            day._segments = segments.ToArray();
            return day;
        }

        /// <summary>Out along her passage, the day's work at each pot of today's section, and home to her berth.
        /// Exactly the day a one-section string has always had. A hauling day of a Def that
        /// <see cref="SplitsTheDay"/> comes home after the morning's pots, lands, lies alongside, and goes out
        /// again for the rest (<see cref="NpcPotDayDef.SecondTripPots"/>).</summary>
        private static void SailAndWork(NpcPotDayDef def, WeatherSeeds worldSeed, int dayIndex, NpcPotDay day, List<Segment> segments,
                                        ref Cursor cursor, bool settingDay, double secondsPerDay,
                                        bool goesOutAgain, int morningLaid, int afternoonLaid)
        {
            int n = def.PotCount;
            int afternoonFrom = !settingDay && SplitsTheDay(def) ? n - def.SecondTripPots : n;
            RunOut(def, segments, ref cursor);

            float bearing = def.StringBearingDegrees;
            for (int i = 0; i < n; i++)
            {
                if (i == afternoonFrom)
                {
                    if (!goesOutAgain)
                    {
                        // Too much wind for the afternoon: home with the morning's pots, and that is her day.
                        day.LeavesTheAfternoon = true;
                        break;
                    }
                    // Home with the morning's pots, landed, alongside until the afternoon's cast-off, and out again.
                    SailHome(def, segments, ref cursor);
                    double firstHome = cursor.T;
                    double gameMinute = secondsPerDay / 1440.0;
                    double jitter = (Hash01(worldSeed, def.Id, dayIndex, -1, StreamSecondDepart) * 2.0 - 1.0)
                                    * def.DepartJitterMinutes * gameMinute;
                    double planned = day.DayStartSeconds + def.SecondTripDepartHour / 24.0 * secondsPerDay + jitter;
                    double landed = firstHome + NpcPotLanding.LongestSeconds(def) + def.AlongsideAfterLandingSeconds;
                    double second = Math.Max(planned, landed);
                    BetweenTrips(def, segments, ref cursor, landed, second);
                    cursor.T = second;   // the dwells are laid in float seconds; the trip leaves on the double
                    day.TripDepartSeconds = new[] { day.DepartSeconds, second };
                    day.TripLoad = new[] { 0, 0 };
                    day.TripReturnSeconds = new[] { firstHome, 0.0 };
                    RunOut(def, segments, ref cursor);
                }

                Vector2 lying = PotPosition(def, worldSeed, i < afternoonFrom ? morningLaid : afternoonLaid, i);   // where yesterday's set left it
                Vector2 today = PotPosition(def, worldSeed, dayIndex, i);
                day.SetPositions[i] = today;

                if (settingDay)
                {
                    // Setting day: the pots came out with her. Run to each mark and put the pot over; nothing to haul.
                    if (i == 0)
                        cursor.Move(segments, StationFor(def, today), def.CruiseSpeed, NpcPotBoatStage.PassageOut, -1, holdHeading: false);
                    else
                        cursor.Move(segments, StationFor(def, today), def.WorkSpeed, NpcPotBoatStage.Shifting, i, holdHeading: true);
                    day.GaffStart[i] = day.HaulStart[i] = day.HaulEnd[i] = day.SetStart[i] = cursor.T;
                    cursor.Dwell(segments, def.SetSeconds, NpcPotBoatStage.Setting, i, bearing);
                    day.SetEnd[i] = cursor.T;
                    continue;
                }

                if (i == 0 || i == afternoonFrom)
                    cursor.Move(segments, StationFor(def, lying), def.CruiseSpeed, NpcPotBoatStage.PassageOut, -1, holdHeading: false);
                else
                    cursor.Move(segments, StationFor(def, lying), def.WorkSpeed, NpcPotBoatStage.Shifting, i, holdHeading: true);

                day.GaffStart[i] = cursor.T;
                cursor.Dwell(segments, def.GaffSeconds, NpcPotBoatStage.Gaffing, i, bearing);
                day.HaulStart[i] = cursor.T;
                cursor.Dwell(segments, def.HaulSeconds, NpcPotBoatStage.Hauling, i, bearing);
                day.HaulEnd[i] = cursor.T;
                cursor.Dwell(segments, def.DeckWorkSeconds, NpcPotBoatStage.DeckWork, i, bearing);
                cursor.Move(segments, StationFor(def, today), def.WorkSpeed, NpcPotBoatStage.Shifting, i, holdHeading: true);
                day.SetStart[i] = cursor.T;
                cursor.Dwell(segments, def.SetSeconds, NpcPotBoatStage.Setting, i, bearing);
                day.SetEnd[i] = cursor.T;
            }

            SailHome(def, segments, ref cursor);
            if (afternoonFrom < n && goesOutAgain) day.TripReturnSeconds[1] = cursor.T;
        }

        /// <summary>
        /// Between a split day's trips: alongside while she lands (until <paramref name="landedSeconds"/>), then, for
        /// a boat that lies to a mooring and has the time, out to it and back alongside before the afternoon's
        /// cast-off exactly as she comes in each morning; otherwise she lies alongside until
        /// <paramref name="departSeconds"/>.
        /// </summary>
        private static void BetweenTrips(NpcPotDayDef def, List<Segment> segments, ref Cursor cursor,
                                         double landedSeconds, double departSeconds)
        {
            if (def.LiesToMooring)
            {
                double outRun, inRun;
                if (def.HelmsAlongside)
                {
                    outRun = HelmedSeconds(def, def.BerthPosition, def.BerthHeadingDegrees, def.MooringPosition,
                                           def.MooringHeadingDegrees) + def.MakeFastSeconds;
                    inRun = HelmedSeconds(def, def.MooringPosition, def.MooringHeadingDegrees, def.BerthPosition,
                                          def.BerthHeadingDegrees) + def.MakeFastSeconds;
                }
                else
                {
                    double run = (def.MooringPosition - def.BerthPosition).magnitude / Mathf.Max(0.01f, def.HarbourSpeed)
                                 + def.MakeFastSeconds;
                    outRun = inRun = run;
                }
                double comeAlongside = inRun + def.AlongsideBeforeDepartSeconds;
                double slips = departSeconds - comeAlongside;
                if (slips >= landedSeconds + outRun)
                {
                    cursor.Dwell(segments, (float)(landedSeconds - cursor.T), NpcPotBoatStage.AtBerth, -1, def.BerthHeadingDegrees);
                    HarbourRun(def, segments, ref cursor, def.MooringPosition, def.MooringHeadingDegrees);
                    cursor.Dwell(segments, def.MakeFastSeconds, NpcPotBoatStage.MakingFast, -1, def.MooringHeadingDegrees);
                    cursor.Dwell(segments, (float)(slips - cursor.T), NpcPotBoatStage.AtMooring, -1, def.MooringHeadingDegrees);
                    HarbourRun(def, segments, ref cursor, def.BerthPosition, def.BerthHeadingDegrees);
                    cursor.Dwell(segments, def.MakeFastSeconds, NpcPotBoatStage.MakingFast, -1, def.BerthHeadingDegrees);
                }
            }
            cursor.Dwell(segments, (float)(departSeconds - cursor.T), NpcPotBoatStage.AtBerth, -1, def.BerthHeadingDegrees);
        }

        /// <summary>Out along her passage from the berth: the harbour legs at harbour speed, the rest at cruise.</summary>
        private static void RunOut(NpcPotDayDef def, List<Segment> segments, ref Cursor cursor)
        {
            for (int k = 0; k < def.PassageOut.Length; k++)
            {
                float speed = k < def.HarbourLegCount ? def.HarbourSpeed : def.CruiseSpeed;
                if (k == 0 && def.HelmsAlongside)
                {
                    // Cast off: she gathers way from the berth and is steered onto the line of her next leg.
                    Vector2 next = def.PassageOut.Length > 1 ? def.PassageOut[1] : def.PassageOut[0];
                    float onto = def.PassageOut.Length > 1
                        ? Bearing(def.PassageOut[0], next, cursor.Heading)
                        : Bearing(cursor.Position, def.PassageOut[0], cursor.Heading);
                    if (def.BackOffMeters > 0f)
                    {
                        // She lies with her stem to the wharf: she backs off clear of it before she turns.
                        Vector2 clear = cursor.Position - Along(cursor.Heading) * def.BackOffMeters;
                        cursor.Astern(segments, def, clear, NpcPotBoatStage.PassageOut);
                    }
                    OpenTheFace(def, segments, ref cursor, NpcPotBoatStage.PassageOut);
                    cursor.Steer(segments, def, def.PassageOut[0], onto, 0f, 0f, speed, NpcPotBoatStage.PassageOut);
                    continue;
                }
                cursor.Move(segments, def.PassageOut[k], speed, NpcPotBoatStage.PassageOut, -1, holdHeading: false);
            }
        }

        private static void SailHome(NpcPotDayDef def, List<Segment> segments, ref Cursor cursor)
        {
            for (int k = 0; k < def.PassageHome.Length; k++)
            {
                float speed = k >= def.PassageHome.Length - def.HarbourLegCount ? def.HarbourSpeed : def.CruiseSpeed;
                cursor.Move(segments, def.PassageHome[k], speed, NpcPotBoatStage.PassageHome, -1, holdHeading: false);
            }
            if (def.HelmsAlongside)
            {
                // Come alongside: off her last leg with her way on, round on her turning circle, a straight run
                // parallel to the wharf face while she sheds her way, stopped at the berth on its heading.
                ComeOntoTheBerth(def, segments, ref cursor, def.PassageHome.Length > 0 ? def.HarbourSpeed : 0f,
                                 NpcPotBoatStage.PassageHome);
            }
            else
            {
                cursor.Move(segments, def.BerthPosition, def.HarbourSpeed, NpcPotBoatStage.PassageHome, -1, holdHeading: false);
            }
            cursor.Dwell(segments, def.MakeFastSeconds, NpcPotBoatStage.MakingFast, -1, def.BerthHeadingDegrees);
        }

        /// <summary>Inside the harbour, from rest to rest: between her berth and her mooring, either way.</summary>
        private static void HarbourRun(NpcPotDayDef def, List<Segment> segments, ref Cursor cursor, Vector2 to, float toHeading)
        {
            if (!def.HelmsAlongside)
            {
                cursor.Move(segments, to, def.HarbourSpeed, NpcPotBoatStage.Harbour, -1, holdHeading: false);
                return;
            }
            // A place dead astern on the heading she already lies on is reached by going astern (dropping back
            // from her berth onto her mooring); anything else is steered ahead.
            Vector2 d = to - cursor.Position;
            Vector2 ahead = Along(cursor.Heading);
            float lateral = Mathf.Abs(Vector2.Dot(d, Starboard(cursor.Heading)));
            bool sameHeading = Mathf.Abs(Mathf.DeltaAngle(cursor.Heading, toHeading)) < AsternHeadingToleranceDegrees;
            if (sameHeading && Vector2.Dot(d, ahead) < 0f && lateral < AsternLineToleranceMeters)
            {
                cursor.Astern(segments, def, to, NpcPotBoatStage.Harbour);
                return;
            }
            // Leaving her berth with her stem to the wharf's shoal end, she backs off clear first, as she does when
            // she casts off for the grounds.
            bool atBerth = (cursor.Position - def.BerthPosition).sqrMagnitude < AsternLineToleranceMeters * AsternLineToleranceMeters
                           && Mathf.Abs(Mathf.DeltaAngle(cursor.Heading, def.BerthHeadingDegrees)) < AsternHeadingToleranceDegrees;
            if (atBerth)
            {
                if (def.BackOffMeters > 0f)
                    cursor.Astern(segments, def, cursor.Position - Along(cursor.Heading) * def.BackOffMeters, NpcPotBoatStage.Harbour);
                OpenTheFace(def, segments, ref cursor, NpcPotBoatStage.Harbour);
            }
            bool toBerth = (to - def.BerthPosition).sqrMagnitude < AsternLineToleranceMeters * AsternLineToleranceMeters
                           && Mathf.Abs(Mathf.DeltaAngle(toHeading, def.BerthHeadingDegrees)) < AsternHeadingToleranceDegrees;
            if (toBerth) ComeOntoTheBerth(def, segments, ref cursor, 0f, NpcPotBoatStage.Harbour);
            else cursor.Steer(segments, def, to, toHeading, def.AlongsideRunMeters, 0f, 0f, NpcPotBoatStage.Harbour);
        }

        /// <summary>
        /// Onto her berth from wherever she is, as she is steered (<see cref="NpcPotDayDef.HelmsAlongside"/>). With an
        /// approach angle (<see cref="NpcPotDayDef.AlongsideApproachDegrees"/>) she comes in under way on a line
        /// angled in toward the face, sheds her way to stop with her stem at the berth's stem, and swings her stern
        /// in about it (<see cref="Cursor.SwingIn"/>). Without one she squares up off the face and closes it
        /// sideways (<see cref="CloseTheFace"/>), as before.
        /// </summary>
        private static void ComeOntoTheBerth(NpcPotDayDef def, List<Segment> segments, ref Cursor cursor, float startSpeed,
                                             NpcPotBoatStage stage)
        {
            if (def.AlongsideApproachDegrees > 0f)
            {
                SwingStart(def, out Vector2 at, out float heading);
                cursor.Steer(segments, def, at, heading, def.AlongsideRunMeters, startSpeed, 0f, stage);
                cursor.SwingIn(segments, def, def.BerthPosition, def.BerthHeadingDegrees, stage);
                return;
            }
            cursor.Steer(segments, def, SquareUp(def), def.BerthHeadingDegrees, def.AlongsideRunMeters, startSpeed, 0f, stage);
            CloseTheFace(def, segments, ref cursor, stage);
        }

        /// <summary>The point she swings her stern in about: <see cref="NpcPotDayDef.AlongsideSwingPivotMeters"/>
        /// ahead of her middle on her centreline, at her berth.</summary>
        public static Vector2 SwingPivot(NpcPotDayDef def)
            => def.BerthPosition + Along(def.BerthHeadingDegrees) * def.AlongsideSwingPivotMeters;

        /// <summary>Where she stops on her angled approach, and her heading there: her bow turned in toward the
        /// face (to starboard of the berth's heading) by <see cref="NpcPotDayDef.AlongsideApproachDegrees"/>, her
        /// stem on the swing pivot, so the swing about it lays her exactly on her berth.</summary>
        public static void SwingStart(NpcPotDayDef def, out Vector2 position, out float headingDegrees)
        {
            headingDegrees = Mathf.Repeat(def.BerthHeadingDegrees + def.AlongsideApproachDegrees, 360f);
            position = SwingPivot(def) - Along(headingDegrees) * def.AlongsideSwingPivotMeters;
        }

        /// <summary>Where she squares up off her berth before closing the face: <see cref="NpcPotDayDef.AlongsideStandoffMeters"/>
        /// to port of it, on its heading. The berth itself when she has no standoff.</summary>
        private static Vector2 SquareUp(NpcPotDayDef def)
            => def.BerthPosition - Starboard(def.BerthHeadingDegrees) * def.AlongsideStandoffMeters;

        /// <summary>From her square-up point sideways onto the berth (nothing without a standoff).</summary>
        private static void CloseTheFace(NpcPotDayDef def, List<Segment> segments, ref Cursor cursor, NpcPotBoatStage stage)
        {
            if (def.AlongsideStandoffMeters > 0f) cursor.Sidle(segments, def, def.BerthPosition, stage);
        }

        /// <summary>Clear of the berth, sideways off the face by her standoff before she turns (nothing without one).</summary>
        private static void OpenTheFace(NpcPotDayDef def, List<Segment> segments, ref Cursor cursor, NpcPotBoatStage stage)
        {
            if (def.AlongsideStandoffMeters > 0f)
                cursor.Sidle(segments, def, cursor.Position - Starboard(cursor.Heading) * def.AlongsideStandoffMeters, stage);
        }

        /// <summary>How far off her line, and how far off her heading, a place may be and still be reached astern.</summary>
        private const float AsternLineToleranceMeters = 0.05f, AsternHeadingToleranceDegrees = 0.5f;

        /// <summary>Clock seconds a helmed harbour run from rest to rest takes (<see cref="HarbourRun"/>).</summary>
        private static double HelmedSeconds(NpcPotDayDef def, Vector2 from, float fromHeading, Vector2 to, float toHeading)
        {
            var scratch = new List<Segment>(8);
            var c = new Cursor { T = 0.0, Position = from, Heading = fromHeading, Turn = def.TurnSeconds };
            HarbourRun(def, scratch, ref c, to, toHeading);
            return c.T;
        }

        /// <summary>
        /// Setting day for a string bigger than today's section: she carries what her deck holds
        /// (<see cref="NpcPotDayDef.PotsPerTrip"/>) and makes as many trips as the string needs, reloading at her
        /// berth from the wharf stack between them. Every section is set on the same ground: string pot j goes
        /// over at mark j mod PotCount, so a trip runs the marks once and puts its share of pots over at each. Pots
        /// 0..PotCount-1 (today's section, the ones drawn as floats) go over on the first trip, at the first pot
        /// of each mark.
        /// </summary>
        private static void SetInTrips(NpcPotDayDef def, WeatherSeeds worldSeed, int dayIndex, NpcPotDay day, List<Segment> segments,
                                       ref Cursor cursor)
        {
            int n = def.PotCount, total = day.StringPots;
            int perTrip = def.PotsPerTrip > 0 ? Mathf.Min(def.PotsPerTrip, total) : total;
            int trips = (total + perTrip - 1) / perTrip;
            day.TripDepartSeconds = new double[trips];
            day.TripLoad = new int[trips];
            day.TripReturnSeconds = new double[trips];
            day.StringSetStart = new double[total];
            float bearing = def.StringBearingDegrees;
            for (int i = 0; i < n; i++) day.SetPositions[i] = PotPosition(def, worldSeed, dayIndex, i);

            int first = 0;
            for (int trip = 0; trip < trips; trip++)
            {
                int load = Mathf.Min(perTrip, total - first);
                day.TripLoad[trip] = load;
                if (trip > 0)
                {
                    // Alongside at her berth, loading the next trip off the wharf stack.
                    cursor.Dwell(segments, load * def.ReloadSecondsPerPot, NpcPotBoatStage.AtBerth, -1, def.BerthHeadingDegrees);
                }
                day.TripDepartSeconds[trip] = cursor.T;
                RunOut(def, segments, ref cursor);
                bool atGround = false;
                for (int m = 0; m < n; m++)
                {
                    // This trip's pots that belong at mark m, in string order.
                    int count = 0;
                    for (int j = first; j < first + load; j++) if (j % n == m) count++;
                    if (count == 0) continue;
                    Vector2 mark = day.SetPositions[m];
                    if (!atGround)
                        cursor.Move(segments, StationFor(def, mark), def.CruiseSpeed, NpcPotBoatStage.PassageOut, -1, holdHeading: false);
                    else
                        cursor.Move(segments, StationFor(def, mark), def.WorkSpeed, NpcPotBoatStage.Shifting, m, holdHeading: true);
                    atGround = true;
                    for (int j = first; j < first + load; j++)
                    {
                        if (j % n != m) continue;
                        day.StringSetStart[j] = cursor.T;
                        if (j < n)
                        {
                            day.GaffStart[j] = day.HaulStart[j] = day.HaulEnd[j] = day.SetStart[j] = cursor.T;
                            day.SetEnd[j] = cursor.T + def.SetSeconds;
                        }
                        cursor.Dwell(segments, def.SetSeconds, NpcPotBoatStage.Setting, m, bearing);
                    }
                }
                SailHome(def, segments, ref cursor);
                day.TripReturnSeconds[trip] = cursor.T;
                first += load;
            }
            day.DepartSeconds = day.TripDepartSeconds[0];
        }

        /// <summary>
        /// The morning of a boat that lies to a swing mooring: she slips it, runs in to her berth at harbour speed,
        /// makes fast, and lies alongside for <see cref="NpcPotDayDef.AlongsideBeforeDepartSeconds"/>, ending exactly
        /// at <paramref name="departSeconds"/>. Appended to <paramref name="into"/>; returns the clock second she
        /// is fast alongside (a hand may step aboard from then); <paramref name="slipsMooring"/> is when she leaves the mooring.
        /// </summary>
        private static double ComeAlongside(NpcPotDayDef def, double departSeconds, List<Segment> into, out double slipsMooring)
        {
            int first = into.Count;
            var come = new Cursor { T = 0.0, Position = def.MooringPosition, Heading = def.MooringHeadingDegrees, Turn = def.TurnSeconds };
            HarbourRun(def, into, ref come, def.BerthPosition, def.BerthHeadingDegrees);
            come.Dwell(into, def.MakeFastSeconds, NpcPotBoatStage.MakingFast, -1, def.BerthHeadingDegrees);
            double fast = come.T;
            come.Dwell(into, def.AlongsideBeforeDepartSeconds, NpcPotBoatStage.AtBerth, -1, def.BerthHeadingDegrees);
            double shift = departSeconds - come.T;   // laid out from zero, then slid so the last ends at departure
            for (int i = first; i < into.Count; i++)
            {
                Segment s = into[i];
                s.T0 += shift;
                s.T1 = i == into.Count - 1 ? departSeconds : s.T1 + shift;
                into[i] = s;
            }
            slipsMooring = shift;
            return fast + shift;
        }

        /// <summary>True when she is resting again before the day ends, which <see cref="PotAt"/> relies on.</summary>
        public bool FitsTheDay(double secondsPerDay)
            => ActiveFromSeconds >= DayStartSeconds && ActiveUntilSeconds <= DayStartSeconds + secondsPerDay;

        /// <summary>The boat at <paramref name="totalSeconds"/>. Outside the working day she is where she rests
        /// (<see cref="RestPosition"/>): at her berth, or on her mooring.</summary>
        public NpcPotBoatPose PoseAt(double totalSeconds)
        {
            if (_segments.Length == 0 || totalSeconds < ActiveFromSeconds || totalSeconds >= ActiveUntilSeconds)
                return new NpcPotBoatPose(_rest, _restHeading, _restStage, -1, 0f);

            int lo = 0, hi = _segments.Length - 1;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (totalSeconds >= _segments[mid].T1) lo = mid + 1; else hi = mid;
            }

            Segment s = _segments[lo];
            double span = s.T1 - s.T0;
            float f = span > 1e-9 ? Mathf.Clamp01((float)((totalSeconds - s.T0) / span)) : 1f;
            if (s.Helm)
            {
                float along = HelmMetres(in s, totalSeconds);
                return new NpcPotBoatPose(s.Piece.PositionAt(along),
                                          Mathf.Repeat(s.Piece.HeadingAt(along) + s.BowOffset, 360f),
                                          s.Stage, s.Pot, f, span);
            }
            float turn = s.TurnSeconds > 1e-4f
                ? Mathf.Clamp01((float)((totalSeconds - s.T0) / s.TurnSeconds))
                : 1f;
            float heading = Mathf.LerpAngle(s.HeadFrom, s.HeadTo, Mathf.SmoothStep(0f, 1f, turn));
            heading = Mathf.Repeat(heading, 360f);
            return new NpcPotBoatPose(Vector2.Lerp(s.A, s.B, f), heading, s.Stage, s.Pot, f, span);
        }

        /// <summary>
        /// Her velocity over the ground at <paramref name="totalSeconds"/>, world metres per clock second: the
        /// leg she is running, read off the plan like her pose (never a difference of frames). Zero while she
        /// lies still, works a pot at rest, or is outside her working day.
        /// </summary>
        public Vector2 VelocityAt(double totalSeconds)
        {
            if (_segments.Length == 0 || totalSeconds < ActiveFromSeconds || totalSeconds >= ActiveUntilSeconds)
                return Vector2.zero;
            int lo = 0, hi = _segments.Length - 1;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (totalSeconds >= _segments[mid].T1) lo = mid + 1; else hi = mid;
            }
            Segment s = _segments[lo];
            double span = s.T1 - s.T0;
            if (span <= 1e-9 || totalSeconds < s.T0) return Vector2.zero;
            if (s.Helm)
            {
                float tau = (float)System.Math.Min(totalSeconds - s.T0, span);
                float speed = Mathf.Max(0f, s.V0 + s.Acc * tau);
                return Along(s.Piece.HeadingAt(HelmMetres(in s, totalSeconds))) * speed;
            }
            return (s.B - s.A) / (float)span;
        }

        /// <summary>Metres she has run along a steered segment's piece at <paramref name="totalSeconds"/>.</summary>
        private static float HelmMetres(in Segment s, double totalSeconds)
        {
            float tau = (float)Math.Max(0.0, Math.Min(totalSeconds - s.T0, s.T1 - s.T0));
            return Mathf.Clamp(s.V0 * tau + 0.5f * s.Acc * tau * tau, 0f, s.Piece.Length);
        }

        /// <summary>
        /// Pot <paramref name="potIndex"/> at <paramref name="totalSeconds"/>, from today's plan and yesterday's.
        /// <paramref name="totalSeconds"/> must fall in <paramref name="today"/>.
        /// </summary>
        public static NpcPotState PotAt(NpcPotDay today, NpcPotDay yesterday, int potIndex, double totalSeconds)
        {
            int i = potIndex;
            if (today == null || yesterday == null || i < 0 || i >= today.PotCount || i >= yesterday.PotCount)
                return default;

            if (!today.Fishing)
                return new NpcPotState(NpcPotPhase.Ashore, 0f, today.SetPositions[i], today.DayStartSeconds);
            if (today.SettingDay || !yesterday.Fishing)
            {
                Vector2 mark = today.SetPositions[i];
                if (totalSeconds < today.SetStart[i])
                    return new NpcPotState(NpcPotPhase.Ashore, 0f, mark, today.SetEnd[i]);
                if (totalSeconds < today.SetEnd[i])
                    return new NpcPotState(NpcPotPhase.Setting, Unit(today.SetStart[i], today.SetEnd[i], totalSeconds), mark, today.SetEnd[i]);
                return new NpcPotState(NpcPotPhase.Soaking, 0f, mark, today.SetEnd[i]);
            }

            Vector2 lying = yesterday.SetPositions[i];
            double lyingSince = yesterday.SetEnd[i];
            if (totalSeconds < today.GaffStart[i])
                return new NpcPotState(NpcPotPhase.Soaking, 0f, lying, lyingSince);
            if (totalSeconds < today.HaulStart[i])
                return new NpcPotState(NpcPotPhase.Gaffed, Unit(today.GaffStart[i], today.HaulStart[i], totalSeconds), lying, lyingSince);
            if (totalSeconds < today.HaulEnd[i])
                return new NpcPotState(NpcPotPhase.Hauling, Unit(today.HaulStart[i], today.HaulEnd[i], totalSeconds), lying, lyingSince);

            Vector2 set = today.SetPositions[i];
            if (totalSeconds < today.SetStart[i])
                return new NpcPotState(NpcPotPhase.Aboard, 0f, set, today.SetEnd[i]);
            if (totalSeconds < today.SetEnd[i])
                return new NpcPotState(NpcPotPhase.Setting, Unit(today.SetStart[i], today.SetEnd[i], totalSeconds), set, today.SetEnd[i]);
            return new NpcPotState(NpcPotPhase.Soaking, 0f, set, today.SetEnd[i]);
        }

        private static float Unit(double from, double to, double t)
        {
            double span = to - from;
            return span > 1e-9 ? Mathf.Clamp01((float)((t - from) / span)) : 1f;
        }

        private struct Cursor
        {
            public double T;
            public Vector2 Position;
            public float Heading;
            public float Turn;

            public void Move(List<Segment> into, Vector2 to, float speed, NpcPotBoatStage stage, int pot, bool holdHeading)
            {
                float length = (to - Position).magnitude;
                if (length < 1e-3f) return;
                float leg = holdHeading ? Heading : Bearing(Position, to, Heading);
                double duration = length / Mathf.Max(0.01f, speed);
                into.Add(new Segment
                {
                    T0 = T, T1 = T + duration, A = Position, B = to,
                    HeadFrom = Heading, HeadTo = leg, TurnSeconds = Mathf.Min(Turn, (float)duration),
                    Stage = stage, Pot = pot,
                });
                T += duration;
                Position = to;
                Heading = leg;
            }

            /// <summary>
            /// Steered from where she is, on her heading, to <paramref name="to"/> on <paramref name="toHeading"/>
            /// (<see cref="NpcHelmPath"/>): round her turning circle onto a lead-in point
            /// <paramref name="runMeters"/> short of it, then straight along <paramref name="toHeading"/>. She starts
            /// at <paramref name="startSpeed"/>, gathers way to harbour speed and sheds it to arrive at
            /// <paramref name="endSpeed"/>; each stretch of constant acceleration on one piece is one segment.
            /// </summary>
            public void Steer(List<Segment> into, NpcPotDayDef def, Vector2 to, float toHeading, float runMeters,
                              float startSpeed, float endSpeed, NpcPotBoatStage stage)
            {
                var pieces = new List<NpcHelmPiece>(4);
                float run = Mathf.Max(0f, runMeters);
                Vector2 leadIn = to - Along(toHeading) * run;
                NpcHelmPath.Plan(Position, Heading, leadIn, toHeading, def.TurningRadiusMeters, pieces);
                if (run > 1e-4f) pieces.Add(new NpcHelmPiece(leadIn, toHeading, run, 0f));
                Lay(into, pieces, def, Mathf.Max(def.HarbourSpeed, endSpeed), startSpeed, endSpeed, stage, astern: false);
                Position = to;
                Heading = Mathf.Repeat(toHeading, 360f);
            }

            /// <summary>Straight astern from rest to rest to <paramref name="to"/>, her heading held: she backs off
            /// her berth, or drops back onto her mooring, at <see cref="NpcPotDayDef.AsternSpeed"/>.</summary>
            public void Astern(List<Segment> into, NpcPotDayDef def, Vector2 to, NpcPotBoatStage stage)
            {
                float length = (to - Position).magnitude;
                if (length < 1e-3f) return;
                var pieces = new List<NpcHelmPiece>(1)
                {
                    new NpcHelmPiece(Position, Bearing(Position, to, Heading + 180f), length, 0f),
                };
                Lay(into, pieces, def, Mathf.Max(0.05f, def.AsternSpeed), 0f, 0f, stage, astern: true);
                Position = to;
            }

            /// <summary>Sideways from rest to rest to <paramref name="to"/>, her heading held: she closes a wharf face
            /// onto her berth, or opens it to clear water, at <see cref="NpcPotDayDef.AsternSpeed"/>.</summary>
            public void Sidle(List<Segment> into, NpcPotDayDef def, Vector2 to, NpcPotBoatStage stage)
            {
                float length = (to - Position).magnitude;
                if (length < 1e-3f) return;
                float track = Bearing(Position, to, Heading);
                var pieces = new List<NpcHelmPiece>(1) { new NpcHelmPiece(Position, track, length, 0f) };
                Lay(into, pieces, def, Mathf.Max(0.05f, def.AsternSpeed), 0f, 0f, stage, astern: false,
                    bowOffset: Mathf.DeltaAngle(track, Heading));
                Position = to;
            }

            /// <summary>
            /// From rest to rest, her bow angled in toward the face, she swings her stern in about her stem (a point
            /// <see cref="NpcPotDayDef.AlongsideSwingPivotMeters"/> ahead of her middle) until she lies on
            /// <paramref name="toHeading"/> at <paramref name="to"/>. Her middle runs an arc about that point, so her
            /// heading turns with it, one degree per <c>pivot * pi / 180</c> metres; the stem holds its place. Her
            /// middle gathers and sheds way at <see cref="NpcPotDayDef.AsternSpeed"/>, as a short burst on the wheel.
            /// </summary>
            public void SwingIn(List<Segment> into, NpcPotDayDef def, Vector2 to, float toHeading, NpcPotBoatStage stage)
            {
                float pivot = Mathf.Max(0.01f, def.AlongsideSwingPivotMeters);
                float turn = Mathf.DeltaAngle(Heading, toHeading);       // negative: her bow comes back to port
                float length = pivot * Mathf.Abs(turn) * Mathf.Deg2Rad;
                if (length < 1e-3f) { Position = to; Heading = Mathf.Repeat(toHeading, 360f); return; }
                // Her middle moves square to her heading, toward the side her stern swings to.
                float side = turn < 0f ? 90f : -90f;
                float perMeter = Mathf.Sign(turn) * Mathf.Rad2Deg / pivot;
                var pieces = new List<NpcHelmPiece>(1) { new NpcHelmPiece(Position, Heading + side, length, perMeter) };
                Lay(into, pieces, def, Mathf.Max(0.05f, def.AsternSpeed), 0f, 0f, stage, astern: false, bowOffset: -side);
                Position = to;
                Heading = Mathf.Repeat(toHeading, 360f);
            }

            /// <summary>Lays a track of pieces as segments of constant acceleration: from
            /// <paramref name="startSpeed"/> she gathers way to <paramref name="cruise"/> and sheds it to arrive at
            /// <paramref name="endSpeed"/>.</summary>
            private void Lay(List<Segment> into, List<NpcHelmPiece> pieces, NpcPotDayDef def, float cruise,
                             float startSpeed, float endSpeed, NpcPotBoatStage stage, bool astern, float? bowOffset = null)
            {
                float bow = bowOffset ?? (astern ? 180f : 0f);
                float total = 0f;
                for (int i = 0; i < pieces.Count; i++) total += pieces[i].Length;
                if (total < 1e-3f) return;

                float gather = cruise * cruise / Mathf.Max(0.01f, def.GatherWayMeters);
                float shed = cruise * cruise / Mathf.Max(0.01f, def.ShedWayMeters);
                NpcHelmPath.Breaks(total, startSpeed, cruise, endSpeed, gather, shed, out float gathered, out float shedding);

                float pieceStart = 0f;
                for (int i = 0; i < pieces.Count; i++)
                {
                    NpcHelmPiece piece = pieces[i];
                    float pieceEnd = pieceStart + piece.Length;
                    float a = pieceStart;
                    while (a < pieceEnd - 1e-5f)
                    {
                        float b = pieceEnd;
                        if (gathered > a + 1e-5f && gathered < b) b = gathered;
                        if (shedding > a + 1e-5f && shedding < b) b = shedding;
                        float length = b - a;
                        float v0 = NpcHelmPath.SpeedAt(a, total, startSpeed, cruise, endSpeed, gather, shed);
                        float v1 = NpcHelmPath.SpeedAt(b, total, startSpeed, cruise, endSpeed, gather, shed);
                        float acc = (v1 * v1 - v0 * v0) / (2f * length);
                        double duration = Mathf.Abs(acc) < 1e-6f
                            ? length / Mathf.Max(0.01f, v0)
                            : (v1 - v0) / acc;
                        NpcHelmPiece part = piece.From(a - pieceStart, length);
                        into.Add(new Segment
                        {
                            T0 = T, T1 = T + duration, A = part.Start, B = part.PositionAt(length),
                            HeadFrom = part.StartHeadingDegrees + bow, HeadTo = part.HeadingAt(length) + bow, TurnSeconds = 0f,
                            Stage = stage, Pot = -1,
                            Helm = true, Astern = astern, BowOffset = bow, Piece = part, V0 = v0, Acc = acc,
                        });
                        T += duration;
                        a = b;
                    }
                    pieceStart = pieceEnd;
                }
            }

            public void Dwell(List<Segment> into, float seconds, NpcPotBoatStage stage, int pot, float headTo)
            {
                if (seconds <= 0f) return;
                into.Add(new Segment
                {
                    T0 = T, T1 = T + seconds, A = Position, B = Position,
                    HeadFrom = Heading, HeadTo = headTo, TurnSeconds = Mathf.Min(Turn, seconds),
                    Stage = stage, Pot = pot,
                });
                T += seconds;
                Heading = headTo;
            }
        }
    }
}

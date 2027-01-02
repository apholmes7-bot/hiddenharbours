using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Core.Placing;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>THE VILLAGER, LIVING</b> — the presentation half of the routine engine (P3, A Living Working
    /// Coast). Drop it on a placed islander and they keep their day: out at dawn, at their post through the
    /// morning, down to the store for their dinner, on the green at dusk, in through their own door at
    /// night.
    ///
    /// <para><b>Where they are is READ, never accumulated (CLAUDE.md rule 5).</b> Every frame this asks
    /// <see cref="RoutinePlan.SampleAt"/> for the pose at the clock's hour and writes it onto the
    /// transform. There is no state machine, no "walking toward" target, no integration and nothing saved —
    /// so a villager cannot drift, cannot get stuck, cannot be resynchronised wrongly by a pause or a
    /// timescale change, and appears mid-stride on the right leg when a region loads at 14:20. A paused
    /// clock stops the whole village, because a paused clock IS the same hour.</para>
    ///
    /// <para><b>Zero coupling to how they are drawn (rule 4).</b> It writes a position and nothing else.
    /// <see cref="IsoCharacterSprite"/> — the SAME component the player uses — reads motion off its own
    /// transform and picks the direction row and the gait itself, so a villager walks with no reference
    /// between the two beyond the one <c>GetComponent</c> here, and a villager with no baked body simply
    /// slides their fallback sprite around. The only thing stated rather than measured is the FACING while
    /// standing still, because a station has a stance ("Basil watches the water") and motion has nothing
    /// to say about it.</para>
    ///
    /// <para><b>What is throttled and what is not.</b> Sampling the plan is an index scan over a handful of
    /// floats plus a polyline walk — cheaper than the bookkeeping it would take to skip it — and it must
    /// run every frame or the walk would visibly step. What IS throttled is the INTERIOR read: whether the
    /// player is inside the building this villager is inside is a component read, it only matters at the
    /// coarse grain of "is she visible", and it is the one thing here that touches another object
    /// (rule 7).</para>
    ///
    /// <para><b>Null-safe throughout.</b> No routine, no station table, no lane network, no clock, or a
    /// routine whose content does not resolve: this component reports once and goes inert, leaving the
    /// villager standing exactly where the builder placed them. An island whose routines are half-authored
    /// looks like the island did before routines existed — which is the only acceptable failure mode for a
    /// layer that moves people around.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VillagerRoutine : MonoBehaviour, IStandsOnGround
    {
        // The ground under her feet. She is not there while she is indoors, and nobody moves her: she walks by herself.
        bool IStandsOnGround.TryOutline(System.Collections.Generic.List<Vector2> corners)
        {
            if (_renderer == null || !_renderer.enabled) return false;
            const float half = 0.2f;
            Vector2 at = transform.position;
            corners.Add(at + new Vector2(-half, -half)); corners.Add(at + new Vector2(half, -half));
            corners.Add(at + new Vector2(half, half)); corners.Add(at + new Vector2(-half, half));
            return true;
        }

        bool IStandsOnGround.StandOutside(Rect ground) => false;

        /// <summary>How often the interior/visibility read happens, in real seconds. Presentation plumbing,
        /// not owner feel — a quarter second is the rate the ambient fleet plans at, and a villager
        /// appearing a fifth of a second after you step through her door is not perceptible.</summary>
        public const float ShelterCheckSeconds = 0.25f;

        [Header("Content")]
        [Tooltip("Whose day this is. Null leaves this component completely inert.")]
        [SerializeField] private RoutineDef _routine;

        [Tooltip("The region's station table — where the named places are. Handed in by the builder, the " +
                 "same way WorldInteractor takes its player, so the World module never searches the scene.")]
        [SerializeField] private RoutineStations _stations;

        [Tooltip("The region's lane network — the paths they keep to.")]
        [SerializeField] private RoutineLanes _lanes;

        [Header("Presentation")]
        [Tooltip("The renderer switched off while this villager is inside a building the player is not in. " +
                 "Left empty it is taken from this object, which is where a placed islander's is.")]
        [SerializeField] private SpriteRenderer _renderer;

        [Tooltip("The region this figure stands in. EMPTY for a villager placed in their own region (every " +
                 "builder-placed islander). Set only on a VISITOR: the same person drawn in a region their day " +
                 "visits, shown exactly while the cross-region resolver puts them here (RegionVisitorsDirector).")]
        [SerializeField] private string _regionHere = "";

        private RoutinePlan _plan;
        private RoutineStop[] _stops = System.Array.Empty<RoutineStop>();

        // ---- today, when today differs from the authored day (see IRoutineDaySource) --------------
        private RoutinePlan _dayPlan;
        private BuildingInterior[] _dayInteriors = System.Array.Empty<BuildingInterior>();
        private IRoutineDaySource _dayAskedOf;
        private int _dayAskedFor;
        private int _dayAskedVersion;
        private float _dayAskedSecondsPerHour;
        private bool _dayAsked;
        private readonly ConversationHold _hold = new ConversationHold();
        private Transform _talkingTo;
        private BuildingInterior[] _blockInteriors = System.Array.Empty<BuildingInterior>();
        private IsoCharacterSprite _iso;
        private Interactable _talkable;
        private int _plannedSeed;
        private bool _planned;
        private bool _reported;
        private float _nextShelterCheck;
        private bool _headingHeld;
        private int _holdStorey;

        // ---- days that leave this region (cross-region routines, owner ask 2026-11-15) -------------
        // Null for every routine that never leaves its region: those villagers run exactly the code
        // they always did, and none of the fields below is ever touched for them.
        private RoutineItinerary _itinerary;
        private RoutinePlan _legPlan;
        private BuildingInterior[] _legInteriors = System.Array.Empty<BuildingInterior>();
        private int _legPlanFor = int.MinValue;
        // Which day the plan above is: the ordinary one, or one of the routine's weekdays (its row).
        private int _weekdayAskedFor = int.MinValue;
        private int _plannedWeekly = -1;
        private bool _legDayLeaves;
        private bool _legsToday;
        private bool _away;
        private bool _onCrossing;
        private bool _legReported;
        // Stepping ashore from an off-stage passage (RegionPassageDef.ArriveOutOfSight): the passage the resolver
        // had them on last frame, and whether they are being kept out of sight until out of the view.
        private RegionPassageDef _transitOver;
        private bool _ashoreUnseen;
        private float _ashoreMargin;
        private readonly System.Collections.Generic.List<RoutineSegment> _dayWindow =
            new System.Collections.Generic.List<RoutineSegment>(16);

        /// <summary>The routine this villager keeps. For tests and tooling.</summary>
        public RoutineDef Routine => _routine;

        /// <summary>The resolved plan, or null while inert. For tests and tooling.</summary>
        public RoutinePlan Plan => _plan;

        /// <summary>
        /// The one source of varied days, or null (every day is the authored one). Set by whoever owns
        /// conditional days; a villager asks it once per game day. Static because it is a question about
        /// the world, not about one villager, and the villagers are baked into scenes that must not be
        /// re-saved to learn a new reference.
        /// </summary>
        public static IRoutineDaySource DaySource { get; set; }

        /// <summary>The plan she is living TODAY: on a day her routine leaves this region, the plan of its
        /// blocks in this region; else the day source's answer when it gave one; otherwise
        /// <see cref="Plan"/>. Null until she has planned.</summary>
        public RoutinePlan Today => _legsToday && _legPlan != null ? _legPlan : (_dayPlan ?? _plan);

        /// <summary>Where the cross-region resolver last put her (meaningful only when
        /// <see cref="LeavesRegion"/>). For tests and tooling.</summary>
        public RoutineWhereabouts Whereabouts { get; private set; }

        /// <summary>True when her routine ever leaves this region (some day of it names another).</summary>
        public bool LeavesRegion => _itinerary != null;

        /// <summary>
        /// True while the resolver puts her in ANOTHER region: she is not drawn and cannot be talked to
        /// here, because she is somewhere else (owner ask 2026-11-15 — someone who has gone over the bar
        /// to Nine Mile Creek is not also standing in St Peters).
        /// </summary>
        public bool IsAway => _away;

        /// <summary>
        /// Whether a person whose whereabouts are <paramref name="w"/> is present in
        /// <paramref name="regionId"/>. The whole presence rule, pure: present exactly where the resolver
        /// says, so one person can never be shown in two regions or vanish from all of them.
        /// </summary>
        public static bool IsPresentIn(in RoutineWhereabouts w, string regionId) =>
            !string.IsNullOrEmpty(regionId) && w.RegionId == regionId && !w.InTransit;

        /// <summary>The region this figure stands in: its own region, or, for a visitor, the region it was
        /// placed in by <see cref="ConfigureVisitor"/>.</summary>
        public string RegionHere => !string.IsNullOrEmpty(_regionHere) ? _regionHere
                                  : _routine != null ? _routine.RegionId : string.Empty;

        /// <summary>True for a visitor: this person drawn in a region that is not their own. A visitor has no
        /// ordinary plan; on a day they come here their plan is the day's stops HERE, and on any other day they
        /// are simply not drawn.</summary>
        public bool IsVisitor => _routine != null && !string.IsNullOrEmpty(_regionHere) &&
                                 _regionHere != _routine.RegionId;

        /// <summary>True on a day the day source changed.</summary>
        public bool IsVariedToday => _dayPlan != null;

        /// <summary>Her authored day as resolved stops (jittered hours, real stations). What a day source
        /// varies. Empty until she has planned. Do not write to it.</summary>
        public RoutineStop[] AuthoredStops => _stops;

        /// <summary>The lane network her walks are routed on.</summary>
        public RoutineLanes Lanes => _lanes;

        /// <summary>The pose last written onto the transform. For tests and tooling.</summary>
        public RoutinePose Pose { get; private set; }
        public RoutineShelter DrawnShelter => _hold.IsActive ? _hold.Shelter : Pose.Shelter;

        /// <summary>True while this villager is actually keeping a routine (as opposed to standing where
        /// the builder left them because something did not resolve).</summary>
        public bool IsLiving => _plan != null || (IsVisitor && _itinerary != null);

        /// <summary>
        /// What the conversation overlay is doing to her right now. <b>Exposed deliberately</b>, in the
        /// shape <c>HomeDoor.PlayerIsAtTheDoor</c> established: headless input cannot deliver a key
        /// press, so the thing a test must be able to see is the DECISION, not the keystroke that
        /// reaches it.
        /// </summary>
        public ConversationHoldPhase HoldPhase => _hold.Phase;

        /// <summary>The station she stands at by the clock, or null while she is walking, away or without a day.</summary>
        public string StationNow
        {
            get
            {
                RoutinePlan plan = Today;
                int block = Pose.BlockIndex;
                return plan != null && !_away && !_onCrossing && !Pose.Walking && block >= 0 && block < plan.StationIds.Length
                    ? plan.StationIds[block] : null;
            }
        }

        /// <summary>True while she is stopped, facing whoever is talking to her.</summary>
        public bool IsTalking => _hold.IsHolding;

        internal bool ChatterVisible => !_away && !_onCrossing && _renderer != null && _renderer.enabled
            && _hold.Phase == ConversationHoldPhase.Idle && Pose.Shelter != RoutineShelter.OutOfSight;
        internal BuildingInterior ChatterInterior => InteriorFor(Pose);
        internal Vector3 ChatterHead(ChatterSettings settings)
        {
            if (_talkable != null && _talkable.BubbleAnchorTransform != transform)
                return _talkable.BubbleAnchorWorld;
            bool sitting = Today.DoingAt(Pose.BlockIndex) is NpcSeatedActivityDef;
            return transform.position + Vector3.up * (sitting ? settings.SeatedHeight : settings.StandingHeight);
        }

        // The routine reapplies its authored stance every Update. Only override a free
        // stance for this frame. Seated and working clips own their own facing.
        internal void LookAtNeighbour(Vector2 position)
        {
            if (_iso != null && Today.DoingAt(Pose.BlockIndex) == null)
                _iso.HoldHeading(IsoGround.BearingDegrees(position - (Vector2)transform.position));
        }

        /// <summary>
        /// Stop her where she stands and turn her to <paramref name="player"/>. Returns FALSE when the
        /// block she is in was authored uninterruptible, or when she has no routine to interrupt — in
        /// which case she simply keeps doing what she was doing, and the conversation happens on the
        /// move.
        ///
        /// <para><b>It changes nothing about her day.</b> No departure moves, nothing is written down,
        /// nothing is saved — <see cref="RoutinePlan.SampleAt"/> is the same pure function of the clock
        /// during a conversation that it was before one (rule 5). See <see cref="ConversationHold"/>.</para>
        /// </summary>
        public bool TryHoldForConversation(Transform player)
        {
            if (Today == null) return false;
            // Away, or out on a crossing: there is nobody here to stop, or they keep going over the bar.
            if (_away || _onCrossing) return false;

            RoutinePose pose = Pose;
            Vector2 here = transform.position;   // where she VISIBLY is, which is the spot she must keep
            if (!_hold.TryBegin(here, player != null ? (Vector2)player.position : here,
                                Today.InterruptibleAt(pose.BlockIndex), pose.Shelter, pose.BlockIndex))
                return false;

            _holdStorey = pose.Storey;
            _talkingTo = player;
            return true;
        }

        /// <summary>The conversation ended: let her hurry back onto the day the clock says she should be
        /// having by now. A no-op if she never stopped.</summary>
        public void ReleaseFromConversation()
        {
            _hold.Release();
            _talkingTo = null;
        }

        /// <summary>Wire this villager up in one call (the region builder).</summary>
        public void Configure(RoutineDef routine, RoutineStations stations, RoutineLanes lanes,
                              SpriteRenderer renderer)
        {
            _routine = routine;
            _stations = stations;
            _lanes = lanes;
            _renderer = renderer;
            _regionHere = "";
            _planned = false;
            _reported = false;
        }

        /// <summary>
        /// Wire a VISITOR in one call: <paramref name="routine"/>'s person, drawn in <paramref name="regionHere"/>
        /// (not their own region) over that region's <paramref name="stations"/> and <paramref name="lanes"/>. The
        /// same component and the same pure resolver as the person at home, so the two can never both be drawn.
        /// </summary>
        public void ConfigureVisitor(RoutineDef routine, RoutineStations stations, RoutineLanes lanes,
                                     SpriteRenderer renderer, string regionHere)
        {
            Configure(routine, stations, lanes, renderer);
            _regionHere = regionHere ?? "";
        }

        void Awake()
        {
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
        }

        private readonly FootPrintTrail _footPrints = new FootPrintTrail();
        // The plan last looked at for props its acted work brings (a clam bucket): the component is added once.
        private RoutinePlan _propsPlanSeen;

        void OnEnable()
        {
            // Re-plan on every enable rather than caching across one: a region that unloads and comes back
            // may come back with a different world seed (a new game), and a stale plan would keep
            // yesterday's jitter. The build is one allocation and happens once per activation.
            _planned = false;
            _reported = false;
            _nextShelterCheck = 0f;
            _headingHeld = false;
            GroundStanders.Join(this);
            WalkerRoster.Join(this);   // so a door she walks up to opens for her (DoorLeaf)
        }

        void OnDisable()
        {
            GroundStanders.Leave(this);
            WalkerRoster.Leave(this);
            // A villager switched off mid-conversation must not come back still standing in it — the
            // overlay is per-conversation state and the conversation is over the moment she is gone.
            _hold.Cancel();
            _talkingTo = null;
            _footPrints.Reset();

            // Hand the facing back, so a villager who is disabled mid-stand does not come back pinned to a
            // stance nobody asked for (IsoCharacterSprite keeps the held direction, which is what we want).
            if (_headingHeld && _iso != null) _iso.ReleaseHeading();
            _headingHeld = false;

            // Never leave them hidden. A villager switched off inside a house would come back invisible in
            // a scene the player is standing outside of, and the only symptom would be a missing person —
            // and an un-talkable one, which is worse because it reads as broken dialogue.
            if (_renderer != null) _renderer.enabled = true;
            if (_talkable != null) _talkable.enabled = true;
        }

        void Update()
        {
            IGameClock clock = GameServices.Clock;
            if (clock == null) return;

            if (!_planned) TryPlan();
            bool visitor = IsVisitor;
            if (!visitor) RefreshWeekday(clock.DayIndex);
            if (_plan == null && !visitor) return;

            float secondsPerGameHour = GameServices.SecondsPerDay / RoutineSchedule.HoursPerDay;

            // A day that leaves this region is planned from its blocks HERE; the day source (the beach on
            // a fine evening) is not asked on it, because the day is already a different day.
            _legsToday = _itinerary != null && RefreshLegDay(clock.DayIndex, secondsPerGameHour);
            if (_legsToday) { _dayPlan = null; _dayInteriors = System.Array.Empty<BuildingInterior>(); _dayAsked = false; }
            else RefreshDay(clock.DayIndex, secondsPerGameHour);

            // A visitor on a day that does not bring them here: nobody to draw (one compare a frame).
            if (visitor && _legPlan == null) { StandAway(); return; }

            RoutinePlan today = Today;
            RoutinePose pose = today.SampleAt(clock.HourOfDay, secondsPerGameHour);
            // A block of acted work (closing up the store, digging into a bucket) moves her about her station by
            // its steps, from the same clock (rule 5): the place and facing are the step's.
            pose = NpcChoreographyActivityDef.Choreograph(today, in pose, clock.HourOfDay, secondsPerGameHour, out _);
            Pose = pose;
            if (!ReferenceEquals(today, _propsPlanSeen))
            {
                _propsPlanSeen = today;
                if (NpcChoreographyProps.PlanHasProps(today) && !TryGetComponent(out NpcChoreographyProps _))
                    gameObject.AddComponent<NpcChoreographyProps>();
            }

            if (_itinerary != null && UpdateLegs(clock, secondsPerGameHour)) return;

            // ⭐ THE OVERLAY, AND WHERE IT SITS. The pose above is the clock's answer and is computed
            // identically whether or not anybody is talking to her — that is rule 5 kept intact. What a
            // conversation changes is only what gets WRITTEN: while she is held she stays put, and after
            // it she walks back onto the clock's answer rather than snapping to it.
            UpdateHold(pose);
            // SCALED delta, deliberately — a paused game stops the whole village, and a villager
            // hurrying back onto her day while the world is frozen would be the one thing on screen
            // still moving. (The BUBBLE fills on UNSCALED time, because reading is not simulation.)
            Vector2 drawn = _hold.Step(pose.Position, Time.deltaTime, today.CatchUpSpeedMetresPerSecond);

            // The position. Z is left alone — the Y-sort owns the draw order and nothing here is 3D.
            // A free travelling couple is placed once, after the venue clock ticks.
            // Writing the hour pose here too would split the hold between Update and LateUpdate.
            bool placedWithPartner = !pose.Walking && !_hold.IsActive &&
                today.DoingAt(pose.BlockIndex) is NpcDanceActivityDef dance && dance.TravelsInHold &&
                dance.Band && dance.Band.Circuit.IsSet && dance.Band.PlaysAt(clock.HourOfDay) &&
                TryGetComponent(out NpcFigureStand stand) && stand.isActiveAndEnabled;
            if (!placedWithPartner)
            {
                Vector3 p = transform.position;
                transform.position = new Vector3(drawn.x, drawn.y, p.z);
            }

            // Boot prints (GroundPrintMade) only while she is OUTDOORS by the clock (or held in a talk
            // outdoors); indoors or away she lays none and her trail restarts at the door.
            RoutineShelter printShelter = DrawnShelter;
            if (printShelter == RoutineShelter.Outdoors) _footPrints.Track(drawn);
            else _footPrints.Reset();

            ApplyFacing(pose);

            if (Time.unscaledTime >= _nextShelterCheck)
            {
                _nextShelterCheck = Time.unscaledTime + ShelterCheckSeconds;
                ApplyShelter(pose);

                // A new game can replace the environment service without this component ever being
                // disabled, and the seed is what her departures are jittered from — so a stale plan would
                // keep yesterday's world's few minutes, permanently and invisibly. One int compare on the
                // throttled tick is the whole cost of not having to think about it again.
                IEnvironmentService env = GameServices.Environment;
                if (env != null && env.WorldSeed != _plannedSeed) _planned = false;
            }
        }

        /// <summary>
        /// Build the plan, once the services it needs are up. The world seed only reaches the plan as this
        /// person's departure jitter, but it has to be the REAL one: planning against a seed of zero
        /// because <c>GameServices.Environment</c> had not registered yet would give the whole village the
        /// wrong few minutes, permanently and invisibly. So the build waits for the seed and is redone if it
        /// ever changes.
        /// </summary>
        void TryPlan()
        {
            IEnvironmentService env = GameServices.Environment;
            if (env == null) return;   // not an error — the composition root has not finished

            _planned = true;
            _plannedSeed = env.WorldSeed;
            _dayPlan = null;
            _dayInteriors = System.Array.Empty<BuildingInterior>();
            _dayAsked = false;
            _plan = null;
            _blockInteriors = System.Array.Empty<BuildingInterior>();

            if (IsVisitor)
            {
                // A visitor has no ordinary day here: only the days that bring them, each planned from the
                // resolver's window (RefreshLegDay). Nothing to report when there is none today.
                _stops = System.Array.Empty<RoutineStop>();
                _itinerary = _stations != null && _lanes != null ? new RoutineItinerary(_routine) : null;
                ResetLegs();
                if (_iso == null) _iso = GetComponent<IsoCharacterSprite>();
                if (_talkable == null) _talkable = GetComponent<Interactable>();
                if (_itinerary == null && !_reported)
                {
                    _reported = true;
                    Debug.LogWarning($"[VillagerRoutine] visitor {name} has no station table or lanes in " +
                                     $"{_regionHere}; they are never drawn here.", this);
                }
                return;
            }

            // Resolve, then build — the two halves of RoutinePlanner.Build, kept apart here so the
            // resolved stops are on hand for a day source to vary (the hours in them are already this
            // person's own, so a varied day keeps every untouched block exactly where it was).
            _weekdayAskedFor = int.MinValue;
            PlanDay(null, -1, 0, out string problem);

            // A routine that ever leaves this region gets the cross-region resolver; one that never does
            // gets nothing new at all.
            _itinerary = _plan != null && _routine.SpansRegions ? new RoutineItinerary(_routine) : null;
            ResetLegs();

            // The skin and the talk point are looked up HERE rather than in Awake: a builder (or a test) may
            // add either after this component, and Awake would have cached the null forever. This is the
            // become-live moment and it happens once, so it is also the only place a GetComponent belongs
            // (rule 7).
            if (_iso == null) _iso = GetComponent<IsoCharacterSprite>();
            if (_talkable == null) _talkable = GetComponent<Interactable>();

            if (_plan == null && !_reported)
            {
                _reported = true;
                Debug.LogWarning(
                    $"[VillagerRoutine] {name} is standing still: {problem}. They keep the spot the " +
                    "builder placed them on, which is what an islander without a routine already does — " +
                    "fix the content rather than the placement.", this);
            }
        }

        /// <summary>Plan the ordinary day (<paramref name="weekly"/> -1) or one of the routine's weekdays, whose own hours
        /// may move from week to week (<see cref="RoutineLegs.DepartureHours"/>).</summary>
        void PlanDay(RoutineEntry[] entries, int weekly, int dayIndex, out string problem)
        {
            _plannedWeekly = weekly;
            _stops = RoutinePlanner.ResolveStops(_routine, entries, _stations, _lanes, _plannedSeed, out problem);
            if (_stops == null)
            {
                _plan = null;
                _stops = System.Array.Empty<RoutineStop>();
                return;
            }
            if (weekly >= 0)
            {
                var hours = new float[entries.Length];
                RoutineLegs.DepartureHours(_routine, entries, weekly, dayIndex, _plannedSeed, hours);
                for (int i = 0; i < hours.Length; i++) _stops[i].DepartureHour = RoutineSchedule.Wrap24(hours[i]);
            }
            _plan = RoutinePlanner.BuildFromStops(_routine.Id, _stops, _lanes,
                                                  _routine.WalkSpeedMetresPerSecond,
                                                  _routine.CatchUpSpeedMetresPerSecond,
                                                  out _blockInteriors, out problem,
                                                  GameServices.SecondsPerDay / RoutineSchedule.HoursPerDay);
        }

        /// <summary>
        /// Once per game day: is today a weekday the routine writes for itself (Ginny's Monday), and lived in this
        /// region? Then the day planned is that one; otherwise the ordinary one. A weekday that leaves the region is
        /// <see cref="RefreshLegDay"/>'s. Every day of a routine ends where its ordinary day does, so the change of plan
        /// at midnight moves nobody (StPetersRoutineContentTests).
        /// </summary>
        void RefreshWeekday(int dayIndex)
        {
            if (_routine == null || dayIndex == _weekdayAskedFor || _routine.WeeklyDays == null || _routine.WeeklyDays.Length == 0) return;
            if (_plan == null && _weekdayAskedFor == int.MinValue) return;   // the ordinary day cannot be walked: said once already
            _weekdayAskedFor = dayIndex;
            RoutineEntry[] entries = RoutineLegs.EntriesFor(_routine, dayIndex, DaysPerWeek(), out int weekly);
            if (weekly >= 0 && _routine.SpansRegionsIn(entries)) weekly = -1;
            bool moves = weekly >= 0 && _routine.WeeklyDays[weekly].DayJitterMinutes > 0f;
            if (weekly == _plannedWeekly && !moves) return;
            PlanDay(weekly >= 0 ? entries : null, weekly, dayIndex, out string problem);
            _dayAsked = false;   // a varied day is made of these stops
            if (_plan == null)
                Debug.LogWarning($"[VillagerRoutine] {name}: day {dayIndex} cannot be walked ({problem}).", this);
        }

        void ResetLegs()
        {
            _legPlan = null;
            _legInteriors = System.Array.Empty<BuildingInterior>();
            _legPlanFor = int.MinValue;
            _legDayLeaves = false;
            _legsToday = false;
            _away = false;
            _onCrossing = false;
            _legReported = false;
            _transitOver = null;
            _ashoreUnseen = false;
        }

        /// <summary>A visitor on a day that does not bring them here: hidden and untalkable, written only when it
        /// changes (no per-frame work beyond the compare).</summary>
        void StandAway()
        {
            if (_away && (_renderer == null || !_renderer.enabled)) return;
            _away = true;
            _onCrossing = false;
            ReleaseFromConversation();
            if (_hold.IsActive) _hold.Cancel();
            if (_renderer != null) _renderer.enabled = false;
            if (_talkable != null) _talkable.enabled = false;
        }

        /// <summary>
        /// Ask the day source for today, once per game day. Four compares on every other frame.
        ///
        /// <para>Asked from <c>Update</c> rather than on an event so the answer is there on the first
        /// frame of the day: the pose at 00:00 is sampled from the new day's plan, never from
        /// yesterday's for a tick. A varied day is expected to END where the authored one does (its last
        /// block is never the one varied), which is what makes the midnight change of plan invisible.</para>
        /// </summary>
        void RefreshDay(int dayIndex, float secondsPerGameHour)
        {
            IRoutineDaySource source = DaySource;
            int version = source != null ? source.Version : 0;
            if (_dayAsked && dayIndex == _dayAskedFor && version == _dayAskedVersion &&
                secondsPerGameHour == _dayAskedSecondsPerHour && ReferenceEquals(source, _dayAskedOf))
                return;

            _dayAsked = true;
            _dayAskedFor = dayIndex;
            _dayAskedVersion = version;
            _dayAskedSecondsPerHour = secondsPerGameHour;
            _dayAskedOf = source;

            _dayPlan = null;
            _dayInteriors = System.Array.Empty<BuildingInterior>();
            if (source == null) return;

            RoutinePlan plan = source.PlanDay(this, dayIndex, secondsPerGameHour,
                                              out BuildingInterior[] interiors);
            if (plan == null) return;
            _dayPlan = plan;
            _dayInteriors = interiors ?? System.Array.Empty<BuildingInterior>();
        }

        /// <summary>The clock's days per week, as <c>GameClock.Weekday</c> counts them.</summary>
        static int DaysPerWeek() =>
            GameServices.Config != null ? GameServices.Config.DaysPerWeek : (int)Weekday.Sunday + 1;

        /// <summary>
        /// Once per game day: does today's day (the ordinary one, or this weekday's) leave this region, and
        /// if so, the plan of its blocks that are HERE. Departures come from
        /// <see cref="RoutineLegs.DepartureHours"/>, the same hours the resolver uses, so the two agree on
        /// when every in-region walk begins. Blocks elsewhere are left out: while she is in another region
        /// she is not drawn, and while she is on a crossing the resolver places her. Because a crossing
        /// leaves from and arrives at a station of this region, the plan without them still reads straight.
        /// </summary>
        bool RefreshLegDay(int dayIndex, float secondsPerGameHour)
        {
            if (dayIndex == _legPlanFor) return _legDayLeaves;
            _legPlanFor = dayIndex;
            _legPlan = null;
            _legInteriors = System.Array.Empty<BuildingInterior>();

            RoutineEntry[] entries = RoutineLegs.EntriesFor(_routine, dayIndex, DaysPerWeek(), out int weekly);
            bool visitor = IsVisitor;
            _legDayLeaves = visitor || _routine.SpansRegionsIn(entries);
            if (!_legDayLeaves) return false;

            // A day over an off-stage passage (or any day of a visitor's) is planned from the resolver's own
            // window, landings included (RoutineVisits). A crossing day keeps the code below, unchanged.
            if (visitor || RoutineVisits.DayUsesPassage(_routine, entries))
            {
                PlanRegionDay(dayIndex, secondsPerGameHour);
                return true;
            }

            var deps = new float[entries.Length];
            RoutineLegs.DepartureHours(_routine, entries, weekly, dayIndex, _plannedSeed, deps);

            RoutineStop[] stops = RoutinePlanner.OwnRegionStops(_routine, entries, deps, _stations, out string problem);
            if (stops != null)
                _legPlan = RoutinePlanner.BuildFromStops(_routine.Id, stops, _lanes,
                                                         _routine.WalkSpeedMetresPerSecond,
                                                         _routine.CatchUpSpeedMetresPerSecond,
                                                         out _legInteriors, out problem, secondsPerGameHour);

            if (_legPlan == null && !_legReported)
            {
                _legReported = true;
                Debug.LogWarning($"[VillagerRoutine] {name}: day {dayIndex} leaves the region but its blocks " +
                                 $"here cannot be walked ({problem}). She keeps her ordinary day's plan here " +
                                 "and is still hidden while the resolver puts her elsewhere.", this);
            }
            return true;
        }

        /// <summary>
        /// Plan <paramref name="dayIndex"/> as lived in <see cref="RegionHere"/>, from the resolver's window, so
        /// every departure here is the resolver's own. Leaves <see cref="_legPlan"/> null on a day that does not
        /// touch this region (a visitor's ordinary day) and reports once when the day here cannot be walked.
        /// </summary>
        void PlanRegionDay(int dayIndex, float secondsPerGameHour)
        {
            var ctx = new RoutineLegContext
            {
                WorldSeed = _plannedSeed,
                SecondsPerGameHour = secondsPerGameHour,
                DaysPerWeek = DaysPerWeek(),
                Gate = GameServices.CrossingGate,
            };
            RoutineLegs.BuildWindow(_routine, dayIndex, ctx, _dayWindow);
            RoutineStop[] stops = RoutineVisits.StopsIn(_routine, RegionHere, dayIndex, ctx.DaysPerWeek, _dayWindow,
                                                       _stations, out string problem);
            if (stops != null && stops.Length >= 2)
                _legPlan = RoutinePlanner.BuildFromStops(_routine.Id, stops, _lanes,
                                                         _routine.WalkSpeedMetresPerSecond,
                                                         _routine.CatchUpSpeedMetresPerSecond,
                                                         out _legInteriors, out problem, secondsPerGameHour);

            if (_legPlan == null && !string.IsNullOrEmpty(problem) && !_legReported)
            {
                _legReported = true;
                Debug.LogWarning($"[VillagerRoutine] {name}: day {dayIndex} in {RegionHere} cannot be walked " +
                                 $"({problem}). {(IsVisitor ? "The visitor is not drawn here." : "She keeps her ordinary day's plan here and is still hidden while the resolver puts her elsewhere.")}",
                                 this);
            }
        }

        /// <summary>
        /// The cross-region half of a frame. Asks the resolver where she is; hides her while that is another
        /// region, and places her itself while she is on a crossing (or waiting at its near end). Returns
        /// true when it has handled the whole frame, false to let the region plan draw her as always.
        /// </summary>
        bool UpdateLegs(IGameClock clock, float secondsPerGameHour)
        {
            var ctx = new RoutineLegContext
            {
                WorldSeed = _plannedSeed,
                SecondsPerGameHour = secondsPerGameHour,
                DaysPerWeek = DaysPerWeek(),
                Gate = GameServices.CrossingGate,
            };
            double now = clock.DayIndex * (double)RoutineSchedule.HoursPerDay + clock.HourOfDay;
            RoutineWhereabouts w = _itinerary.Resolve(now, ctx);
            Whereabouts = w;
            RegionPassageDef cameOver = _transitOver;
            _transitOver = w.InTransit ? w.Passage : null;

            bool away = !IsPresentIn(w, RegionHere);
            bool onCrossing = !away && w.HasPosition;
            if (away != _away || onCrossing != _onCrossing)
            {
                // Stepping ashore here from a passage seen in transit last frame: kept out of sight while the
                // camera is looking at them (ApplyShelter), so nobody is drawn out of nothing at a landing. A
                // region that switches on with them already ashore shows them as they are, as it shows everyone.
                _ashoreUnseen = _away && !away && !onCrossing && cameOver != null && cameOver.ArriveOutOfSight;
                _ashoreMargin = _ashoreUnseen ? cameOver.OutOfSightMarginMetres : 0f;
                _away = away;
                _onCrossing = onCrossing;
                _nextShelterCheck = 0f;          // show or hide on THIS frame, not a quarter second late
                if (away || onCrossing) ReleaseFromConversation();
                if (_hold.IsActive) _hold.Cancel();
            }
            if (!away && !onCrossing) return false;

            if (onCrossing)
            {
                Vector3 p = transform.position;
                transform.position = new Vector3(w.Position.x, w.Position.y, p.z);
                if (_iso != null) { _iso.HoldHeading(w.HeadingDegrees); _headingHeld = true; }
            }

            if (Time.unscaledTime >= _nextShelterCheck)
            {
                _nextShelterCheck = Time.unscaledTime + ShelterCheckSeconds;
                bool visible = !away;
                if (_renderer != null && _renderer.enabled != visible) _renderer.enabled = visible;
                if (_talkable != null && _talkable.enabled != visible) _talkable.enabled = visible;

                IEnvironmentService env = GameServices.Environment;
                if (env != null && env.WorldSeed != _plannedSeed) _planned = false;
            }
            return true;
        }

        /// <summary>
        /// Keep the overlay honest, once a frame, before it is asked where she is standing.
        /// </summary>
        void UpdateHold(in RoutinePose pose)
        {
            switch (_hold.Phase)
            {
                case ConversationHoldPhase.Holding:
                    // She turns to follow whoever is talking to her, so somebody circling her
                    // mid-sentence is looked at rather than talked past. A partner who has been
                    // DESTROYED (the player travelled out of the region mid-conversation) releases her
                    // instead of freezing her there forever — the matching half of the presenter's own
                    // OnDisable gate reset.
                    if (_talkingTo != null) _hold.FaceToward(_talkingTo.position);
                    else ReleaseFromConversation();
                    break;

                case ConversationHoldPhase.CatchingUp:
                    // ⭐ A CATCH-UP MUST NEVER BECOME A WALK THROUGH A WALL. The moment the clock's own
                    // answer puts her on the far side of a threshold from the side she stopped on, the
                    // honest move is to stop overlaying at all and hand her straight back to the pure
                    // function: that crossing is about to hide (or reveal) her anyway, so the jump
                    // happens where nobody can see it rather than through a drawn door.
                    if (pose.Shelter != _hold.Shelter || pose.Storey != _holdStorey) _hold.Cancel();
                    break;
            }
        }

        /// <summary>
        /// While walking, the facing follows the walk — which <see cref="IsoCharacterSprite"/> would do by
        /// itself from motion, except on the FIRST frame of a leg (a mid-leg spawn on region load has no
        /// previous position to difference, and would face North for one frame). While standing, the
        /// station's own stance is stated, because motion has nothing to say about which way somebody
        /// looking out at the water is turned.
        ///
        /// <para><b>Three cases since conversations landed.</b> TALKING: the stated heading is the ground
        /// bearing to the player, so she turns to whoever is speaking to her (and keeps turning if they
        /// walk around her). CATCHING UP: the hold is RELEASED and motion decides — she is walking
        /// somewhere the clock's own heading knows nothing about, and pinning her to it would have her
        /// striding sideways. Otherwise: the clock's answer, as before.</para>
        /// </summary>
        void ApplyFacing(in RoutinePose pose)
        {
            if (_iso == null) return;

            if (_hold.Phase == ConversationHoldPhase.CatchingUp)
            {
                if (_headingHeld) { _iso.ReleaseHeading(); _headingHeld = false; }
                return;
            }

            _iso.HoldHeading(_hold.IsHolding ? _hold.HeadingDegrees : pose.HeadingDegrees);
            _headingHeld = true;
        }

        /// <summary>
        /// The reveal: an occupant of an interior is drawn only while the PLAYER shares that interior.
        /// <see cref="BuildingInterior.IsInside"/> already means exactly that (it tracks the occupant the
        /// builder handed it), so this asks rather than re-deciding — one question, one owner.
        ///
        /// <para><b>⭐ And she stops being TALKABLE too, not just invisible.</b> A home station is about a
        /// metre past a door the player can walk right up to, and <c>WorldInteractor</c> resolves by plain
        /// proximity — so hiding only the sprite would leave an "E: Talk" prompt on an invisible neighbour
        /// through her own wall, and she would answer. The <see cref="Interactable"/> goes with the
        /// renderer, and the interactor skips one that is switched off.</para>
        /// </summary>
        void ApplyShelter(in RoutinePose pose)
        {
            // ⭐ While the overlay is active she is standing where the CONVERSATION left her, not where
            // the clock says — so the clock's shelter answer is about a position she is not at. The
            // answer captured when the talk began is the true one, and it is what stops a villager
            // blinking out of existence mid-sentence because her schedule has meanwhile taken her
            // through a door. UpdateHold ends the overlay rather than letting the two disagree for long.
            BuildingInterior interior = _hold.IsActive
                ? InteriorFor(_hold.Shelter, _hold.ShelterBlockIndex)
                : InteriorFor(pose);
            RoutineShelter shelter = _hold.IsActive ? _hold.Shelter : pose.Shelter;
            // ⭐ AND ON THE PLAYER'S STOREY (tavern round 8). Indoors she is drawn only while the player is on
            // the floor she is on: the bar's people are not drawn in the flat above them, nor the keeper
            // upstairs in the bar. Every station before storeys is on the ground floor, so a house's people are
            // drawn exactly as before while the player is downstairs, and not through the floor while he is up.
            int storey = _hold.IsActive ? _holdStorey : pose.Storey;
            bool visible = interior == null
                ? RoutinePlan.IsVisible(shelter, true)
                : RoutinePlan.IsVisible(shelter, interior.IsInside, storey, interior.Level);

            // ⭐ STEPPED ASHORE UNSEEN (RegionPassageDef.ArriveOutOfSight). Just off an off-stage passage and still
            // where the camera is looking: not drawn yet. Drawn from the first read their walk has taken them out
            // of the view, or in through a door (whose own reveal rule then decides, as for anybody indoors).
            // Where they are is the clock's answer throughout; only the drawing waits.
            if (_ashoreUnseen)
            {
                if (shelter != RoutineShelter.Outdoors || !ArrivalSight.SeenNow(transform.position, _ashoreMargin))
                    _ashoreUnseen = false;
                else
                    visible = false;
            }

            if (_renderer != null && _renderer.enabled != visible) _renderer.enabled = visible;
            if (_talkable != null && _talkable.enabled != visible) _talkable.enabled = visible;
        }

        /// <summary>Which building's threshold this pose is behind, or null out in the world.</summary>
        BuildingInterior InteriorFor(in RoutinePose pose) => InteriorFor(pose.Shelter, pose.BlockIndex);

        /// <summary>The same question asked of a shelter answer that may not be this frame's — see
        /// <see cref="ApplyShelter"/>.</summary>
        BuildingInterior InteriorFor(RoutineShelter shelter, int blockIndex)
        {
            BuildingInterior[] interiors = _legsToday && _legPlan != null ? _legInteriors
                : _dayPlan != null ? _dayInteriors : _blockInteriors;
            int n = interiors.Length;
            if (n == 0 || blockIndex < 0) return null;

            switch (shelter)
            {
                case RoutineShelter.InsideDestination:
                    return interiors[blockIndex % n];
                case RoutineShelter.InsideOrigin:
                    return interiors[(blockIndex - 1 + n) % n];
                default:
                    return null;
            }
        }

#if UNITY_EDITOR
        /// <summary>Draw this villager's whole day in the Scene view — every leg, so the owner can see
        /// where the lanes actually send them without playing a full day to find out.</summary>
        void OnDrawGizmosSelected()
        {
            if (_plan == null) return;
            for (int i = 0; i < _plan.BlockCount; i++)
            {
                Gizmos.color = i % 2 == 0
                    ? new Color(0.40f, 0.85f, 0.95f, 0.9f)
                    : new Color(0.95f, 0.55f, 0.85f, 0.9f);
                int start = _plan.RouteStart[i], count = _plan.RouteCount[i];
                for (int k = start; k + 1 < start + count; k++)
                    Gizmos.DrawLine(_plan.Waypoints[k], _plan.Waypoints[k + 1]);
            }
        }
#endif
    }
}

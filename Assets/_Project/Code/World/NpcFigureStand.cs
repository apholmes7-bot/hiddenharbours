using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>Where a villager's mesh figure stands: on her own feet, on the ground</b> (ADR 0044, amendment
    /// 2026-09-27). The villager's side of the Core seam, as <c>MooredBoat</c> is a skipper's: it says which
    /// sprite she is and who she is, and asks Core's <see cref="CharacterFigurePresentation"/> for a figure.
    /// World never learns what draws it (rule 4).
    ///
    /// <para><b>A publisher, nothing more.</b> <see cref="FigureCharacter"/> is her own
    /// <see cref="IsoCharacterSprite"/>, whose stance, gait and heading her routine already writes, and
    /// <see cref="FigureKey"/> is her <see cref="NpcDef.Id"/>. She stands on no hull, so the hull members
    /// answer null and zero and are never read ashore.</para>
    ///
    /// <para><b>Whether she is seen is not decided here.</b> Her routine's shelter hides her through her
    /// renderer's <c>enabled</c> and makes her untalkable through the <see cref="Interactable"/>'s. The
    /// figure reads the first; this stand reads and writes neither, and its liveness is its own.</para>
    ///
    /// <para><b>An angler, when her block says so</b> (ADR 0053 §11). A block whose
    /// <see cref="RoutineEntry.Doing"/> is an <see cref="NpcAnglingActivityDef"/> makes this stand answer the
    /// Core angler and figure-beat stands: his session is <see cref="AnglerTimeline"/>'s pure function of the
    /// flow clock, a slot begins only when he has been at his station since its start and the routine keeps
    /// him there to its end (<see cref="NpcAnglerWindow"/>), and his catch is asked of
    /// <see cref="GameServices.ShoreCatch"/> once per slot. Nothing is saved; the only memory is a
    /// presentation latch (when he came back from a talk) that a reload simply forgets. The angler drawing is
    /// attached lazily, the first frame a block names angling, so a villager who never fishes gets none.</para>
    ///
    /// <para>Added by <see cref="Interactable"/>'s <c>Awake</c> to a host that names an <see cref="NpcDef"/>
    /// and carries an <see cref="IsoCharacterSprite"/>. It asks for her figure once, in its own
    /// <c>Awake</c>. With no presentation service installed, or no skin on her art def, nothing is attached
    /// and her sprite draws exactly as before.</para>
    ///
    /// <para><b>He turns to show his catch.</b> Through the landing's show-catch beat
    /// (<see cref="AnglerBeat.ShowCatchTurn01"/>) his facing is the timeline's
    /// (<see cref="AnglerBeat.FacingDegrees"/>), held on his sprite after his routine has stated his station's
    /// heading and before the sprite applies it (late, at an order before the sprite's own). His routine takes
    /// the facing back the frame the beat is over.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-1)]   // LateUpdate: after every Update (his routine's heading), before the sprite's (0)
    public sealed class NpcFigureStand : MonoBehaviour, ICharacterFigureWorkStand, ICharacterFigureBeatStand,
                                         ICharacterFigureLiftStand, ICharacterFigureStepStand,
                                         ICharacterFigureClipPropStand, IAnglerStand,
                                         IAnglerApproach, IAnglerShowCatch, IFigureShelter
    {
        private IsoCharacterSprite _character;
        private string _key;
        private uint _keyHash;
        private VillagerRoutine _routine;
        private bool _routineLooked;

        /// <summary>What somebody else than her day has her do while she stands at her station; null as a rule.</summary>
        public IFigureErrand Errand { get; set; }

        /// <summary>Every villager's stand there is.</summary>
        internal static System.Collections.Generic.IReadOnlyList<NpcFigureStand> Active => ActiveStands;

        internal string StationNow { get { EnsureRoutine(); return _routine != null && _routine.IsLiving ? _routine.StationNow : null; } }

        /// <summary>At her station, in sight, and nobody is talking to her.</summary>
        internal bool IsFreeAtStation => TryAtStation(out _, out _, out bool free) && free;

        /// <summary>Sat down and not yet getting up.</summary>
        internal bool IsSettledInSeat =>
            TrySeated(out NpcSeatedActivityDef seat)
            && SeatStepNow(seat, _character.Visual.Skin, out _, out _) == TavernClipSchedule.SeatStep.Seated;

        internal double SecondsAtStation { get { AtStation(out double since, out _); return since; } }

        internal double SecondsLeftAtStation { get { AtStation(out double since, out double window); return window - since; } }

        private void AtStation(out double since, out double window)
        {
            since = window = 0d;
            IGameClock clock = GameServices.Clock;
            EnsureRoutine();
            if (clock == null || _routine == null || _routine.Today == null) return;
            NpcChoreographyActivityDef.Window(_routine.Today, _routine.Pose.BlockIndex, clock.HourOfDay,
                                              GameServices.SecondsPerDay / RoutineSchedule.HoursPerDay, out since, out window);
        }

        // ---- the angler (presentation only; never saved) ------------------------------------------------
        private enum AnglerStatus { None, AtRest, InSession }

        private bool _anglerAttached;
        private int _sampledFrame = int.MinValue;
        private double _sampledFlow = double.NaN, _sampledTotal = double.NaN;
        private AnglerStatus _status;
        private AnglerBeat _beat;
        private NpcAnglingActivityDef _angling, _lastAngling;

        // The run of one block: did a talk or a hurry interrupt him after he got there, and if so when he was
        // free again. A slot begins no earlier than that.
        private int _runBlock = -1;
        private RoutinePlan _runPlan;
        private NpcActivityDef _runActivity;
        private bool _runInterrupted;
        private AnglerRunWindow _window;

        // The catch, asked once per slot.
        private bool _catchKnown;
        private long _catchSlot;
        private int _catchSeed;
        private NpcAnglingActivityDef _catchActivity;
        private IShoreCatchFacts _catchFacts;
        private bool _catchHas;
        private ShoreCatch _catch;
        private ShoreEdge _catchEdge;
        private ITidalTerrain _catchTerrain;
        private AnglerWater _catchWater;
        private AnglerWaterMath.DepthAt _depthProbe;

        /// <inheritdoc/>
        /// <remarks>At work while she stands at a place of today's beach outing whose activity names a work
        /// clip (<see cref="BeachActivityDef.WorkState"/>), with its tool (<see cref="BeachActivityDef.HeldProp"/>).
        /// Read off her routine's pose for the hour every frame; allocation-free.</remarks>
        public bool TryGetFigureWork(out string stateKey, out HeldPropMeshDef heldProp)
        {
            stateKey = null;
            heldProp = null;
            EnsureRoutine();
            BeachLifeDirector beach = BeachLifeDirector.Instance;
            if (_routine == null || beach == null || !beach.TryWorkAt(_routine, out BeachActivityDef activity)
                || string.IsNullOrEmpty(activity.WorkState))
                return false;
            stateKey = activity.WorkState;
            heldProp = activity.HeldProp;
            return true;
        }

        /// <inheritdoc/>
        /// <remarks>His session's beat with his rod while he fishes, and the rod held ("hold") while he rests
        /// at his station between sessions. None otherwise.</remarks>
        public bool TryGetFigureBeat(out string stateKey, out double beatStartSeconds, out float scrub01,
                                     out HeldPropMeshDef heldProp)
        {
            stateKey = null;
            beatStartSeconds = 0d;
            scrub01 = float.NaN;
            heldProp = null;
            AnglerStatus status = Sample();
            if (status == AnglerStatus.None)
                return TryStationClip(out stateKey, out scrub01, out heldProp);
            heldProp = _angling.Rod;
            if (status == AnglerStatus.InSession && !string.IsNullOrEmpty(_beat.StateKey))
            {
                stateKey = _beat.StateKey;
                beatStartSeconds = _beat.BeatStartSeconds;
                scrub01 = _beat.Scrub01;
                return true;
            }
            stateKey = FishingBeatMath.StateKeyFor(FishingPose.Hold);
            return true;
        }

        /// <inheritdoc/>
        public bool TryGetAnglerState(out FishingState state, out float secondsInPhase)
        {
            if (Sample() == AnglerStatus.InSession)
            {
                state = _beat.State;
                secondsInPhase = _beat.SecondsInPhase;
                return true;
            }
            state = FishingState.Idle;
            secondsInPhase = 0f;
            return false;
        }

        /// <inheritdoc/>
        public bool TryGetApproach(out string fishId, out float weightKg, out float secondsToBite)
        {
            if (Sample() == AnglerStatus.InSession && !string.IsNullOrEmpty(_beat.ApproachFishId))
            {
                fishId = _beat.ApproachFishId;
                weightKg = _beat.ApproachKg;
                secondsToBite = _beat.SecondsToBite;
                return true;
            }
            fishId = null;
            weightKg = 0f;
            secondsToBite = float.NaN;
            return false;
        }

        /// <inheritdoc/>
        public float ShowCatchFaceCamera01
            => Sample() == AnglerStatus.InSession ? _beat.ShowCatchFaceCamera01 : 0f;

        /// <inheritdoc/>
        public AnglerLook Look => _angling != null ? _angling.Look
                                : _lastAngling != null ? _lastAngling.Look : default;

        /// <inheritdoc/>
        public IsoCharacterSprite FigureCharacter => _character;

        public bool Indoors
        {
            get
            {
                EnsureRoutine();
                return _routine != null && _routine.IsLiving
                    ? _routine.DrawnShelter != RoutineShelter.Outdoors
                    : ShownRoofedRooms.AnyCovers(transform.position);
            }
        }

        /// <inheritdoc/>
        /// <remarks>Always null: she stands on the ground.</remarks>
        public Transform FigureHull => null;

        /// <inheritdoc/>
        /// <remarks>Zero, and never read ashore.</remarks>
        public Vector3 FigureStandRigMetres => Vector3.zero;

        /// <inheritdoc/>
        /// <remarks>Zero, and never read ashore: her facing is her sprite's heading.</remarks>
        public float FigureDeckBearingDegrees => 0f;

        /// <inheritdoc/>
        public string FigureKey => _key;

        /// <summary>The angling activity this frame's block names, or null. For tests and plates.</summary>
        public NpcAnglingActivityDef Angling { get { Sample(); return _angling; } }

        /// <summary>This frame's session beat (meaningful while <see cref="TryGetAnglerState"/> is true). For
        /// tests and plates.</summary>
        public AnglerBeat Beat { get { Sample(); return _beat; } }

        private void Awake()
        {
            _character = GetComponent<IsoCharacterSprite>();
            Interactable talk = GetComponent<Interactable>();
            NpcDef npc = talk != null ? talk.Npc : null;
            _key = npc != null ? npc.Id : null;
            _keyHash = FigureKeyHash.Of(_key);
            CharacterFigurePresentation.Service?.Attach(gameObject, this);
        }

        /// <summary>The lazy attach: the first frame his block names angling, ask for the angler drawing.
        /// One array read per frame until then, nothing after.</summary>
        private void Update()
        {
            if (_anglerAttached) return;
            EnsureRoutine();
            if (_routine == null || !_routine.IsLiving) return;
            RoutinePlan plan = _routine.Today;
            if (plan == null || !(plan.DoingAt(_routine.Pose.BlockIndex) is NpcAnglingActivityDef)) return;
            IAnglerPresentationService service = AnglerPresentation.Service;
            if (service != null) _anglerAttached = service.Attach(gameObject, this) != null;
        }

        /// <summary>The show-catch turn: while the beat has him turned at all, his facing is the timeline's. Standing
        /// about at a station whose activity turns her (<see cref="NpcStandingActivityDef.TurnDegrees"/>), her facing
        /// is the station's turned by it while she is free.</summary>
        private void LateUpdate()
        {
            _danceActive = false;
            if (_character == null) return;
            if (_anglerAttached && Sample() == AnglerStatus.InSession && _beat.ShowCatchTurn01 > 0f)
            {
                _character.HoldHeading(Mathf.Repeat(_beat.FacingDegrees, 360f));
                return;
            }
            if (!TryAtStation(out NpcActivityDef doing, out float stationHeading, out bool free) || !free) return;
            if (Errand != null && Errand.TryFeet(out Vector2 sentTo, out float facing))
            {
                transform.position = new Vector3(sentTo.x, sentTo.y, transform.position.z);
                _character.HoldHeading(facing);
                return;
            }
            if (doing is NpcStandingActivityDef standing && standing.TurnDegrees > 0f)
                _character.HoldHeading(standing.FacingDegrees(stationHeading, _keyHash));
            else if (doing is NpcBarKeeperActivityDef keeper && keeper.WorkTurnDegrees != 0f)
                _character.HoldHeading(Mathf.Repeat(stationHeading + keeper.WorkTurnDegrees, 360f));
            else if (doing is NpcDanceActivityDef dancer)
                Dance(dancer);
            else if (doing is NpcBeatLoopActivityDef part)
                _character.HoldHeading(Mathf.Repeat(part.FacingDegrees, 360f)); // the band and the floor face the room
        }

        private Vector2 _danceStep;
        private bool _danceActive;
        private float _danceScrub;

        // The two walks to the floor can take different times. Ease both figures over
        // the intersection of their station windows, even when the room loads mid-song.
        private static readonly System.Collections.Generic.List<NpcFigureStand> ActiveStands = new();

        private void OnEnable() => ActiveStands.Add(this);

        private float PartnerEase(NpcDanceActivityDef dancer, float hour, float sph)
        {
            foreach (var stand in ActiveStands)
            {
                if (stand == this || stand.gameObject.scene != gameObject.scene) continue;
                stand.EnsureRoutine();
                var routine = stand._routine;
                if (!routine || !routine.IsLiving || routine.Today == null) continue;
                var plan = routine.Today;
                if (plan.DoingAt(routine.Pose.BlockIndex) is not NpcDanceActivityDef other ||
                    other.Band != dancer.Band || other.CoupleId != dancer.CoupleId || other.Role == dancer.Role)
                    continue;
                if (routine.Pose.Walking || routine.IsAway || routine.HoldPhase != ConversationHoldPhase.Idle)
                    return 0f;
                NpcChoreographyActivityDef.Window(plan, routine.Pose.BlockIndex, hour, sph,
                    out double arrived, out double window);
                float duration = dancer.Band.Circuit.EaseSeconds;
                return DanceCircuitMath.Ease(arrived, duration) * DanceCircuitMath.Ease(window - arrived, duration);
            }
            return 0f;
        }

        private void Dance(NpcDanceActivityDef dancer)
        {
            float facing = _routine.Pose.HeadingDegrees;
            _character.HoldHeading(facing);
            var band = dancer.Band;
            var clock = GameServices.Clock;
            if (!band || !band.Circuit.IsSet || clock == null || !band.PlaysAt(clock.HourOfDay)) return;
            var c = band.Circuit;
            float sph = GameServices.SecondsPerDay / RoutineSchedule.HoursPerDay;
            double lap = DanceCircuitMath.LapSeconds(c, band, sph);
            if (!(lap > 0)) return;
            double since = RoutineSchedule.ElapsedHours(clock.HourOfDay, band.PlaysFromHour) * (double)sph;
            NpcChoreographyActivityDef.Window(_routine.Today, _routine.Pose.BlockIndex, clock.HourOfDay, sph,
                out double arrived, out double window);
            float windowEase = DanceCircuitMath.Ease(arrived, c.EaseSeconds)
                * DanceCircuitMath.Ease(window - arrived, c.EaseSeconds);
            if (dancer.TravelsInHold)
                windowEase = Mathf.Min(windowEase, PartnerEase(dancer, clock.HourOfDay, sph));
            float ease = DanceCircuitMath.Ease(since, c.EaseSeconds)
                * DanceCircuitMath.Ease(DanceCircuitMath.EveningSeconds(band, sph) - since, c.EaseSeconds)
                * windowEase;
            if (dancer.TravelsInHold)
            {
                // The routine keeps its hour-only answer. Place the free dancer for this
                // frame before Y sorting, using the same sample as the figure and hands.
                var plan = _routine.Today;
                int block = _routine.Pose.BlockIndex;
                var spot = plan.Waypoints[plan.RouteStart[block] + plan.RouteCount[block] - 1];
                dancer.WaltzPresentation(MusicClocks.Current, since, ease, IsoGround.GroundDepthScale,
                    out var offset, out _danceStep, out float bearing, out _danceScrub);
                var feet = spot - dancer.OffsetFromStation + offset;
                transform.position = new Vector3(feet.x, feet.y, transform.position.z);
                _danceActive = ease > 0f;
                _character.HoldHeading(bearing);
                return;
            }
            if (!(ease > 0)) return;
            double phase = dancer.LoopPhase(MusicClocks.Current, clock.FlowSeconds);
            DanceCircuitMath.Phrase(c, dancer.LapStart01 + since / lap, lap, band.LoopSeconds,
                phase, dancer.Role, out var step, out float heading);
            _danceStep = step * ease;
            _danceActive = true;
            _character.HoldHeading(Mathf.Repeat(Mathf.LerpAngle(facing, heading, ease), 360f));
        }

        /// <inheritdoc/>
        public Vector2 FigureStepMetres
        {
            get
            {
                if (!TryAtStation(out NpcActivityDef doing, out float heading, out bool free)) return Vector2.zero;
                if (doing is NpcBarKeeperActivityDef keeper)
                    return SeatSorting.Ahead(heading) * keeper.CounterStepMetres;
                if (doing is NpcSeatedActivityDef { FeetAheadMetres: > 0f } && TrySeated(out NpcSeatedActivityDef chair))
                    return SeatSorting.Ahead(heading) * (chair.FeetAheadMetres * SeatedShare(chair));
                if (!free) return Vector2.zero;
                if (doing is NpcDanceActivityDef && _danceActive) return _danceStep;
                if (doing is NpcStandingActivityDef standing)
                    return standing.CounterStep(heading);
                // A band spot names the stool. Table stations already name the feet.
                if (doing is NpcBeatLoopActivityDef part && part.Seated && TryBeatLoop(out _, out _))
                    return part.FootOffset;
                return Vector2.zero;
            }
        }

        /// <inheritdoc/>
        /// <remarks>At her station: a seat's table (<see cref="NpcSeatedActivityDef.Surface"/>) or the keeper's counter
        /// (<see cref="NpcBarKeeperActivityDef.Surface"/>); false anywhere else, and on her way.</remarks>
        public bool TryGetClipPropSurface(out ClipPropSurface surface)
        {
            surface = default;
            if (!TryAtStation(out NpcActivityDef doing, out _, out _)) return false;
            switch (doing)
            {
                case NpcSeatedActivityDef seated when !_routine.IsAway && TrySeated(out _):
                    var skin = _character.Visual.Skin;
                    if (SeatStepNow(seated, skin, out _, out _) != TavernClipSchedule.SeatStep.Seated) return false;
                    surface = seated.Surface;
                    return true;
                case NpcStandingActivityDef customer when !_routine.IsAway &&
                    _routine.HoldPhase == ConversationHoldPhase.Idle && !string.IsNullOrEmpty(customer.DrinkRestState):
                    surface = customer.Surface;
                    return true;
                case NpcBarKeeperActivityDef keeper: surface = keeper.Surface; return true;
                default: return false;
            }
        }

        /// <summary>The activity of the block she is at, once she has got there and is in sight: the block's walk is
        /// over and she is not on her way anywhere. Her station's heading, and whether she is free (not away, not
        /// talking). Read off her routine's pose; allocation-free.</summary>
        private bool TryAtStation(out NpcActivityDef doing, out float stationHeading, out bool free)
        {
            doing = null;
            stationHeading = 0f;
            free = false;
            EnsureRoutine();
            if (_routine == null || !_routine.IsLiving) return false;
            RoutinePlan plan = _routine.Today;
            if (plan == null) return false;
            RoutinePose pose = _routine.Pose;
            if (pose.Walking || pose.Shelter == RoutineShelter.OutOfSight || pose.Shelter == RoutineShelter.InsideOrigin)
                return false;
            doing = plan.DoingAt(pose.BlockIndex);
            if (doing == null) return false;
            stationHeading = pose.BlockIndex >= 0 && plan.StandHeadingDegrees != null
                             && pose.BlockIndex < plan.StandHeadingDegrees.Length
                ? plan.StandHeadingDegrees[pose.BlockIndex] : pose.HeadingDegrees;
            free = !_routine.IsAway && _routine.HoldPhase == ConversationHoldPhase.Idle;
            return true;
        }

        private void OnDisable()
        {
            ActiveStands.Remove(this);
            // Back on: a fresh run, so a villager re-enabled mid-block is judged from the clock again.
            _runBlock = -1;
            _runPlan = null;
            _sampledFrame = int.MinValue;
        }

        private void EnsureRoutine()
        {
            if (_routineLooked) return;
            _routineLooked = true;
            TryGetComponent(out _routine);
        }

        /// <summary>
        /// The seat this frame's block names (<see cref="NpcSeatedActivityDef"/>), when she is at it: the block's
        /// walk is over (not walking, in the block's own place), and she is not on her way anywhere. False, and
        /// she stands, the moment the next block sets her walking. Read off her routine's pose; allocation-free.
        /// </summary>
        public bool TrySeated(out NpcSeatedActivityDef seated)
        {
            seated = null;
            EnsureRoutine();
            if (_routine == null || !_routine.IsLiving) return false;
            RoutinePlan plan = _routine.Today;
            if (plan == null) return false;
            RoutinePose pose = _routine.Pose;
            if (pose.Walking || pose.Shelter == RoutineShelter.OutOfSight || pose.Shelter == RoutineShelter.InsideOrigin)
                return false;
            seated = plan.DoingAt(pose.BlockIndex) as NpcSeatedActivityDef;
            // Only on a skin with the seated clip itself: anywhere else she stands at the seat.
            CharacterVisualDef visual = _character != null ? _character.Visual : null;
            return seated != null && seated.DrawsOn(visual != null ? visual.Skin : null);
        }

        /// <inheritdoc/>
        /// <remarks>Her seat's lift while she sits (<see cref="NpcSeatedActivityDef.SeatLiftPx"/>); 0 otherwise.</remarks>
        public float FigureLiftPx
        {
            get
            {
                if (TrySeated(out NpcSeatedActivityDef seated))
                    // Getting in or out of the seat: the lift comes on as she sinks and goes as she rises, so her feet
                    // are on the ground while she stands and the seated pose lands on the seat.
                    return seated.SeatLiftPx * SeatedShare(seated);
                // A seated band part, while she plays it (talking, she stands at her stool).
                // The balance clip already raises the pelvis. Keep the boots on the floor.
                if (_danceActive) return 0f;
                // Conversation interrupts playing but the platform remains under the speaker.
                if (TryAtStation(out var doing, out _, out _) && doing is NpcBandActivityDef player && player.Band)
                {
                    var skin = _character != null && _character.Visual != null ? _character.Visual.Skin : null;
                    float lift = skin ? player.Band.StageLift * skin.PxPerMetre : 0f;
                    return lift + (player.Seated && TryBeatLoop(out _, out _) ? player.SeatLiftPx : 0f);
                }
                return TryBeatLoop(out NpcBeatLoopActivityDef part, out _) && part.Seated ? part.SeatLiftPx : 0f;
            }
        }

        /// <summary>
        /// The band part or dance spot her block names, when she is at it, free, and her skin draws its clip; and the
        /// skin. Read off her routine's pose; allocation-free.
        /// </summary>
        public bool TryBeatLoop(out NpcBeatLoopActivityDef part, out CharacterSkinDef skin)
        {
            part = null;
            skin = null;
            if (!TryAtStation(out NpcActivityDef doing, out _, out bool free) || !free) return false;
            part = doing as NpcBeatLoopActivityDef;
            CharacterVisualDef visual = _character != null ? _character.Visual : null;
            skin = visual != null ? visual.Skin : null;
            return part != null && part.DrawsOn(skin);
        }

        /// <summary>
        /// What she does at the station her block names, once she has got there and is not on her way anywhere:
        /// seated, the seat's turn of clips between held frames of the seated pose; standing, the station's turn of
        /// clips between plain idles (false: she stands); the keeper, his round behind the bar. While she talks to
        /// the player a seated villager holds the seated pose and anyone else stands. Pure function of her routine's
        /// pose, the clock and her key; allocation-free.
        /// </summary>
        private bool TryStationClip(out string stateKey, out float scrub01, out HeldPropMeshDef heldProp)
        {
            stateKey = null;
            scrub01 = float.NaN;
            heldProp = null;
            EnsureRoutine();
            if (_routine == null || !_routine.IsLiving) return false;
            RoutinePlan plan = _routine.Today;
            if (plan == null) return false;
            RoutinePose pose = _routine.Pose;
            if (pose.Walking)
                return CarryWalkNow(plan, pose, out stateKey);
            if (pose.Shelter == RoutineShelter.OutOfSight || pose.Shelter == RoutineShelter.InsideOrigin)
                return false;
            CharacterVisualDef visual = _character != null ? _character.Visual : null;
            CharacterSkinDef skin = visual != null ? visual.Skin : null;
            if (skin == null) return false;
            NpcActivityDef doing = plan.DoingAt(pose.BlockIndex);
            bool free = !_routine.IsAway && _routine.HoldPhase == ConversationHoldPhase.Idle;
            if (Errand != null && free && IsSettled(doing, skin) && Errand.TryClip(out string sent, out float sentScrub) && skin.DrawsAsMesh(sent))
            {
                stateKey = sent;
                scrub01 = sentScrub;
                return true;
            }
            if (doing is NpcChoreographyActivityDef acted)
                return free && ChoreographyClipNow(acted, plan, pose, out stateKey, out scrub01, out heldProp);
            IGameClock clock = GameServices.Clock;
            double flow = clock != null ? clock.FlowSeconds : double.NaN;
            var lengths = new TavernClipSchedule.SkinClipLengths(skin);

            float hour = clock != null ? clock.HourOfDay : float.NaN;
            switch (doing)
            {
                case NpcSeatedActivityDef seated when seated.DrawsOn(skin):
                    // Into the seat as she arrives, out of it before she leaves (where her skin draws the clips).
                    if (free && SeatStepNow(seated, skin, out stateKey, out scrub01) != TavernClipSchedule.SeatStep.Seated)
                        return true;
                    if (free && seated.Rotation != null
                        && TryRotation(seated.Rotation, flow, hour, in lengths, out stateKey, out scrub01, out heldProp))
                        return true;
                    stateKey = seated.PoseState;
                    scrub01 = seated.PoseScrub01;
                    heldProp = null;
                    return true;
                case NpcStandingActivityDef standing:
                    return free && standing.Rotation != null
                           && TryRotation(standing.Rotation, flow, hour, in lengths, out stateKey, out scrub01, out heldProp);
                case NpcBarKeeperActivityDef keeper:
                    return free && TavernClipSchedule.TryKeeperStep(keeper.Tasks, keeper.RestSeconds, flow, _keyHash,
                                                                    in lengths, out stateKey, out scrub01);
                case NpcDanceActivityDef waltz when waltz.TravelsInHold:
                    if (!free || !_danceActive || !waltz.DrawsOn(skin)) return false;
                    scrub01 = _danceScrub;
                    stateKey = waltz.StateKey;
                    return true;
                case NpcBeatLoopActivityDef part:
                    // The band and the floor: the frame is the music's, the same for every player and dancer.
                    double phase = part.LoopPhase(MusicClocks.Current, flow);
                    if (part is NpcDanceActivityDef dancer && part.Band)
                        phase = DanceCircuitMath.GesturePhase(part.Band.Circuit, dancer.Role, phase, part.Band.BeatsPerLoop);
                    return free && part.TryPoseAt(skin, phase, out stateKey, out scrub01);
                case NpcStoreBoardActivityDef board:
                    // At her store's board: one reach, timed off her arrival, the board turning on its frame
                    // (StoreFront reads the same numbers). Before and after it she stands.
                    return free && BoardReachNow(board, plan, pose, in lengths, out stateKey, out scrub01);
                default:
                    return false;
            }
        }

        // Nobody is sent off half way into a chair.
        private bool IsSettled(NpcActivityDef doing, CharacterSkinDef skin) =>
            doing is not NpcSeatedActivityDef seat || SeatStepNow(seat, skin, out _, out _) == TavernClipSchedule.SeatStep.Seated;

        /// <summary>The clip of the step of acted work she is at now (<see cref="NpcChoreographyActivityDef"/>): none (she
        /// stands or walks plainly) where the step names none. Pure function of the plan and the clock; allocation-free.</summary>
        private static bool ChoreographyClipNow(NpcChoreographyActivityDef acted, RoutinePlan plan, in RoutinePose pose,
                                                out string stateKey, out float scrub01, out HeldPropMeshDef heldProp)
        {
            stateKey = null;
            scrub01 = float.NaN;
            heldProp = null;
            IGameClock clock = GameServices.Clock;
            if (clock == null) return false;
            float secondsPerGameHour = GameServices.SecondsPerDay / RoutineSchedule.HoursPerDay;
            NpcChoreographyActivityDef.Window(plan, pose.BlockIndex, clock.HourOfDay, secondsPerGameHour,
                                              out double since, out double window);
            if (!acted.TrySampleAt(since, window, plan.WalkSpeedMetresPerSecond, clock.FlowSeconds,
                                   out NpcChoreographyActivityDef.Sample sample) || sample.State == null)
                return false;
            stateKey = sample.State;
            scrub01 = sample.Scrub01;
            heldProp = sample.HeldProp;
            return true;
        }

        /// <summary>On her routine's walk to a block of acted work that she arrives at carrying its piece (Junior's
        /// bucket), or away from one she leaves carrying it: that work's carry walk. False otherwise.</summary>
        private static bool CarryWalkNow(RoutinePlan plan, in RoutinePose pose, out string stateKey)
        {
            stateKey = null;
            if (pose.Shelter != RoutineShelter.Outdoors) return false;
            if (NpcChoreographyProps.CarriedOnLeg(plan, pose.BlockIndex, out NpcChoreographyActivityDef acted, out _))
                stateKey = string.IsNullOrEmpty(acted.CarryWalkState) ? null : acted.CarryWalkState;
            return stateKey != null;
        }

        /// <summary>Whether she is reaching for her store's board now, and how far through the reach: real seconds since
        /// she reached the board (her routine's window at the station), only while the pose is that block's and her skin
        /// draws the reach. Pure function of the plan and the clock; allocation-free.</summary>
        private static bool BoardReachNow(NpcStoreBoardActivityDef board, RoutinePlan plan, in RoutinePose pose,
                                          in TavernClipSchedule.SkinClipLengths lengths, out string stateKey,
                                          out float scrub01)
        {
            stateKey = null;
            scrub01 = float.NaN;
            IGameClock clock = GameServices.Clock;
            if (clock == null || !lengths.TryClip(board.ReachState, out _, out _)) return false;
            float secondsPerGameHour = GameServices.SecondsPerDay / RoutineSchedule.HoursPerDay;
            plan.StationWindowAt(clock.HourOfDay, secondsPerGameHour, out int block, out float since, out _);
            if (block != pose.BlockIndex || !board.TryReachAt(since * (double)secondsPerGameHour, out scrub01)) return false;
            stateKey = board.ReachState;
            return true;
        }

        /// <summary>A station's turn of clips now: while its band plays (<see cref="NpcClipRotation.BandPlaysAt"/>) the
        /// beat-locked choices are in the draw, on the band's phase from the venue's music clock (the figure clock while
        /// none is heard), the same seam the players read. Pure function of the clocks and her key; allocation-free.</summary>
        private bool TryRotation(NpcClipRotation rotation, double flow, float hour,
                                 in TavernClipSchedule.SkinClipLengths lengths, out string stateKey, out float scrub01,
                                 out HeldPropMeshDef heldProp)
        {
            bool band = rotation.BandPlaysAt(hour);
            double phase = band ? rotation.Band.LoopPhase(MusicClocks.Current, flow) : 0d;
            return rotation.TryAt(flow, _keyHash, in lengths, band, phase, out stateKey, out scrub01, out heldProp);
        }

        /// <summary>How far down in her seat she is, 0 on her feet to 1 seated.</summary>
        private float SeatedShare(NpcSeatedActivityDef seated)
        {
            CharacterVisualDef visual = _character != null ? _character.Visual : null;
            switch (SeatStepNow(seated, visual != null ? visual.Skin : null, out _, out float scrub))
            {
                case TavernClipSchedule.SeatStep.SittingDown: return scrub;
                case TavernClipSchedule.SeatStep.StandingUp: return 1f - scrub;
                default: return 1f;
            }
        }

        /// <summary>
        /// Whether she is sitting down into <paramref name="seated"/> or standing up out of it now, and the clip and
        /// scrub that show it (<see cref="TavernClipSchedule.SeatStepAt"/>): timed off her routine's window at the
        /// station (when she arrived, when the next block sets her walking), and only while the pose is that block's,
        /// she has stopped walking, and she is free. A clip her skin does not draw is no step. Pure function of the
        /// routine's plan and the clock; allocation-free.
        /// </summary>
        public TavernClipSchedule.SeatStep SeatStepNow(NpcSeatedActivityDef seated, CharacterSkinDef skin,
                                                       out string stateKey, out float scrub01)
        {
            stateKey = null;
            scrub01 = float.NaN;
            EnsureRoutine();
            IGameClock clock = GameServices.Clock;
            if (seated == null || skin == null || clock == null || _routine == null || !_routine.IsLiving
                || _routine.IsAway || _routine.HoldPhase != ConversationHoldPhase.Idle)
                return TavernClipSchedule.SeatStep.Seated;
            RoutinePlan plan = _routine.Today;
            if (plan == null || plan.BlockCount == 0) return TavernClipSchedule.SeatStep.Seated;
            RoutinePose pose = _routine.Pose;
            float secondsPerGameHour = GameServices.SecondsPerDay / RoutineSchedule.HoursPerDay;
            plan.StationWindowAt(clock.HourOfDay, secondsPerGameHour, out int block, out float since, out float until);
            if (pose.Walking || block != pose.BlockIndex) return TavernClipSchedule.SeatStep.Seated;
            var lengths = new TavernClipSchedule.SkinClipLengths(skin);
            float sit = lengths.TryClip(seated.SitDownState, out float sitSeconds, out _) ? sitSeconds : 0f;
            float stand = lengths.TryClip(seated.StandUpState, out float standSeconds, out _) ? standSeconds : 0f;
            int next = (block + 1) % plan.BlockCount;
            bool walkedIn = block < plan.RouteLengthMetres.Length && plan.RouteLengthMetres[block] > 0f;
            bool walksOff = plan.BlockCount > 1 && next < plan.RouteLengthMetres.Length && plan.RouteLengthMetres[next] > 0f;
            TavernClipSchedule.SeatStep step = TavernClipSchedule.SeatStepAt(
                since * (double)secondsPerGameHour, until * (double)secondsPerGameHour, walkedIn, walksOff, sit, stand,
                out scrub01);
            stateKey = step == TavernClipSchedule.SeatStep.SittingDown ? seated.SitDownState
                     : step == TavernClipSchedule.SeatStep.StandingUp ? seated.StandUpState
                     : null;
            return step;
        }

        /// <summary>This frame's angler answer, worked out once per frame and clock reading.</summary>
        private AnglerStatus Sample()
        {
            IGameClock clock = GameServices.Clock;
            double flow = clock != null ? clock.FlowSeconds : double.NaN;
            double total = clock != null ? clock.TotalSeconds : double.NaN;
            int frame = Time.frameCount;
            if (frame == _sampledFrame && flow.Equals(_sampledFlow) && total.Equals(_sampledTotal)) return _status;
            _sampledFrame = frame;
            _sampledFlow = flow;
            _sampledTotal = total;
            _status = Evaluate(clock);
            if (_angling != null) _lastAngling = _angling;
            return _status;
        }

        private AnglerStatus Evaluate(IGameClock clock)
        {
            _angling = null;
            _beat = default;
            EnsureRoutine();
            if (clock == null || _routine == null || !_routine.IsLiving) return AnglerStatus.None;
            RoutinePlan plan = _routine.Today;
            if (plan == null) return AnglerStatus.None;

            float secondsPerGameHour = GameServices.SecondsPerDay / RoutineSchedule.HoursPerDay;
            double flow = clock.FlowSeconds;
            var activity = NpcAnglerWindow.At(plan, clock.HourOfDay, secondsPerGameHour, flow, out int block,
                                              out double arrival, out double departure) as NpcAnglingActivityDef;
            if (activity == null || !activity.IsPlayable(out _))
            {
                _runBlock = -1;
                return AnglerStatus.None;
            }

            if (block != _runBlock || !ReferenceEquals(plan, _runPlan) || !ReferenceEquals(activity, _runActivity))
            {
                _runBlock = block;
                _runPlan = plan;
                _runActivity = activity;
                _runInterrupted = false;
                _window.Unlatch();
            }

            RoutinePose pose = _routine.Pose;
            bool arrived = arrival <= flow && pose.BlockIndex == block && !pose.Walking;
            bool free = !_routine.IsAway && _routine.HoldPhase == ConversationHoldPhase.Idle
                        && pose.Shelter == RoutineShelter.Outdoors;
            if (!arrived) return AnglerStatus.None;   // still walking there: no rod yet
            if (!free)
            {
                _runInterrupted = true;
                _window.Unlatch();
                return AnglerStatus.None;
            }
            _angling = activity;

            // Arrival and departure on the flow clock, latched for the run so the hour clock's float steps cannot
            // nudge either (a slot ending within float jitter of departure would otherwise flip mid-session).
            // After a talk or a hurry he begins no slot that started before he was free again.
            _window.Latch(arrival, departure, flow, _runInterrupted);

            int seed = GameServices.Environment != null ? GameServices.Environment.WorldSeed : 0;
            AnglerScript script = activity.Script;
            long slot = AnglerTimeline.SlotIndex(in script, seed, _keyHash, flow);
            if (!AnglerTimeline.SlotMayBegin(in script, seed, _keyHash, slot, _window.ArrivalFlow, _window.DepartureFlow))
                return AnglerStatus.AtRest;

            // The slot's start in routine time: the weather and the catch are read there, so neither changes
            // while the session plays.
            double slotStart = AnglerTimeline.SlotStartSeconds(in script, seed, _keyHash, slot);
            double slotStartTotal = clock.TotalSeconds - (flow - slotStart);
            IEnvironmentService env = GameServices.Environment;
            if (env != null && env.SeaState01At(slotStartTotal) > activity.MaxSeaState01) return AnglerStatus.AtRest;

            // The facts are part of the key: a Fishing module published (or replaced) mid-slot is read at once.
            // So is the ground the tide is read over.
            IShoreCatchFacts facts = GameServices.ShoreCatch;
            ITidalTerrain terrain = GameServices.TidalTerrain;
            float heading = block < plan.StandHeadingDegrees.Length ? plan.StandHeadingDegrees[block] : pose.HeadingDegrees;
            if (!_catchKnown || slot != _catchSlot || seed != _catchSeed || !ReferenceEquals(activity, _catchActivity)
                || !ReferenceEquals(facts, _catchFacts) || !ReferenceEquals(terrain, _catchTerrain))
            {
                _catchKnown = true;
                _catchSlot = slot;
                _catchSeed = seed;
                _catchActivity = activity;
                _catchFacts = facts;
                _catchTerrain = terrain;
                _catchHas = facts.TryPick(activity.CatchSpotId, seed, _keyHash, slot,
                                                            slotStartTotal, out _catch);
                // The deck edge he fishes over, measured from his stand (the frame the offsets are in).
                _catchEdge = activity.TryGetStand(out ShoreStand stand) ? stand.Edge.RelativeTo(stand.Position) : default;
                // Where his cast may land at the tide: read once for the slot, the re-checks included.
                _catchWater = env != null && terrain != null
                    ? AnglerWaterMath.Plan(in script, transform.position,
                                           AnglerTimeline.CastDirection(in script, seed, _keyHash, slot, heading),
                                           in _catchEdge, slotStartTotal, _depthProbe ??= DepthNow)
                    : default;
            }

            if (_catchWater.IsSet && !_catchWater.Casts)
            {
                // No water in reach: he stands down, rod up, for the slot (which the beat still names).
                _beat.Slot = slot;
                _beat.SlotStartSeconds = slotStart;
                return AnglerStatus.AtRest;
            }
            AnglerTimeline.Evaluate(in script, in _catch, _catchHas, seed, _keyHash, heading, flow, in _catchEdge,
                                    in _catchWater, out _beat);
            return _beat.InSession ? AnglerStatus.InSession : AnglerStatus.AtRest;
        }

        /// <summary>The water depth at a point at a game time: the same truth the player's cast and the water
        /// render read, over the Core seams only (rule 4).</summary>
        private static float DepthNow(Vector2 worldPoint, double totalSeconds)
        {
            IEnvironmentService env = GameServices.Environment;
            ITidalTerrain terrain = GameServices.TidalTerrain;
            if (env == null || terrain == null) return float.PositiveInfinity;
            return TidalExposure.WaterDepth(env.WaterLevelAt(totalSeconds), terrain.ElevationAt(worldPoint));
        }

        /// <summary>This slot's water plan (unset when there is no tidal ground to read). For tests and plates.</summary>
        public AnglerWater Water { get { Sample(); return _catchWater; } }
    }
}

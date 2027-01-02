using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using HiddenHarbours.Core;
using HiddenHarbours.Boats;
using HiddenHarbours.Economy;   // RepairLedger only — the boarding gate's single source of truth (see BoardableNow)

namespace HiddenHarbours.Player
{
    /// <summary>
    /// The control-mode state machine (OnFoot ⇄ OnDeck ⇄ Aboard-at-the-helm, and OnFoot ⇄ Driving) —
    /// trap arc Build 5, the owner's on-deck control state replacing the old binary board-and-drive model:
    ///
    /// <list type="bullet">
    ///   <item><b>Boarding lands you ON THE DECK.</b> INTERACT (dev key E) within reach of the boat puts
    ///   the player standing on the deck as a walkable character (<see cref="DeckWalkController"/>) while
    ///   the boat rocks and drifts under them — NOT instantly driving. The deck is where boat/gear work
    ///   happens (set a pot, haul a trap — those systems gate themselves to <see cref="ControlMode.OnDeck"/>
    ///   via the Core signal).</item>
    ///   <item><b>The helm is a station.</b> Walk to the helm spot (a tunable offset — the tiller on the
    ///   dory) and INTERACT to take the helm → <see cref="ControlMode.Aboard"/>, steering exactly as
    ///   before. INTERACT again steps back onto the deck. Steering input is dead unless at the helm.</item>
    ///   <item><b>Disembark happens from the deck</b> (near a dock or over standable land — the same
    ///   step-off rules as before, just sourced from the deck state).</item>
    ///   <item><b>Boarding and stepping ashore are MOVES, not repositions</b> (owner ask, 2026-08-06:
    ///   "you push E and get teleported; the character should jump/climb/whatever to get onto the boat").
    ///   E sends the fisher walking to the nearest point on THIS hull's rail — her authored deck outline,
    ///   side decks included where her data carries them — and then over it, landing where boarding has
    ///   always seated them. The state machine below is untouched: the move decides WHEN the same
    ///   transition lands, never WHETHER it may. See the boarding-move block for where the sim flips and
    ///   why that end.</item>
    ///   <item><b>A road vehicle is a station too</b> (ADR 0035). Walk to a machine's driver's door and the
    ///   one interact verb puts you behind her wheel (<see cref="ControlMode.Driving"/>); press again and
    ///   you are set down at that same door. It is entered through the Core drive-seat REQUEST rather than
    ///   a key of its own — the dev-key ledger is spent A–Z — and it is a third station beside the helm,
    ///   not a reuse of it, because every consumer that reads <c>Aboard</c> means "piloting a boat". See
    ///   the driving block for the one place it departs from the deck's shape: the driver is seated by
    ///   POSITION rather than parented, because a Unity child dies with its parent and a vehicle, unlike a
    ///   hull, is something a region despawns.</item>
    /// </list>
    ///
    /// The deck-walking player (and the helm spot / deck bounds maths) ride the boat's PHYSICS ROOT —
    /// never the counter-rotated visual child, which is stomped back to identity every LateUpdate.
    ///
    /// Cross-module via Core only: it toggles the Player + Boats controllers it holds and hands the
    /// camera off through the Core <see cref="ControlModeChanged"/> / <see cref="ActiveBoatChanged"/>
    /// signals — it never references the App camera (that would be a circular dependency). Greybox dev
    /// input + a tiny prompt; a real InputService / interaction UI replace them later (ui-ux).
    /// </summary>
    public class ControlSwitcher : MonoBehaviour
    {
        [Header("Player (on foot)")]
        [SerializeField] private PlayerWalkController _playerWalk;

        [Header("Boat (aboard)")]
        [SerializeField] private BoatController _boatController;
        [Tooltip("The boat's input behaviour (DevBoatInput) — enabled only while aboard.")]
        [SerializeField] private Behaviour _boatInput;
        [Tooltip("The boat's rope/mooring (BoatMooring). Optional — auto-resolved off the boat if left empty. " +
                 "On disembark onto land the player HOLDS the rope (boat tethered to the player); the root " +
                 "key drops it to the ground (boat tethered there, player free to roam) and back to hand.")]
        [SerializeField] private BoatMooring _mooring;

        [Header("Dock zone (the tidy dock landing only)")]
        [Tooltip("The dock/mooring point. Disembarking AT the dock lands the player tidily on the planks; " +
                 "otherwise they step off where the boat is. Boarding no longer requires the dock (board " +
                 "from anywhere within reach of the boat).")]
        [SerializeField] private Transform _dockZone;
        [Tooltip("Dock landing radius (m): when the boat is within this of the dock on disembark, the player " +
                 "lands on the dock planks (DisembarkPoint) instead of at the boat. Forgiving (P5 cozy).")]
        [SerializeField] private float _zoneRadius = 3.5f;
        [Tooltip("Where the on-foot player is placed after disembarking AT THE DOCK (on the dock planks). " +
                 "When disembarking away from the dock (onto a shore), the player steps off at the boat's " +
                 "own position instead, so this is only used for the tidy dock landing.")]
        [SerializeField] private Transform _disembarkPoint;

        [Header("Board from anywhere (proximity to the boat's OUTLINE)")]
        [Tooltip("FALLBACK for GameConfig.BoardReachMetres — how close (m) the on-foot player must be to " +
                 "a hull's OUTLINE to board her: from ANYWHERE within this reach, not only at a dock " +
                 "zone. Forgiving (P5 cozy) so you can step aboard a boat you've nudged up to a beach. " +
                 "Read through GameServices.Config when one is wired, so the owner tunes the ASSET.")]
        [SerializeField] private float _boardReach = 3.5f;

        /// <summary>
        /// The reach actually in force — the owner's <see cref="GameConfig"/> value when a config is
        /// wired, else the serialized fallback above. ⚠ Resolved per read rather than cached at
        /// <c>Awake</c> because <c>GameRoot</c> publishes the config into <see cref="GameServices"/> and
        /// this component can wake first; a cached read would pin the fallback forever
        /// (the <c>GameConfig</c>-asset-is-behind-the-code trap).
        /// </summary>
        public float BoardReachMetres =>
            GameServices.Config != null ? GameServices.Config.BoardReachMetres : _boardReach;

        /// <summary>How far a wharf deck may lie off a hull's outline and still be somewhere you can step
        /// ashore onto — the owner's <see cref="GameConfig"/> value, else the fendering gap with room.</summary>
        public float StepAshoreReachMetres =>
            GameServices.Config != null ? GameServices.Config.StepAshoreReachMetres : 1.5f;

        /// <summary>Full width, in degrees, of the arc she must be LOOKING along for a press on deck to
        /// mean "step ashore" (rule 6 — <c>GameConfig.StepAshoreFacingArcDegrees</c>). No config wired
        /// falls back to the shipped 120°, the same way every other tunable here does.</summary>
        public float StepAshoreFacingArcDegrees =>
            GameServices.Config != null ? GameServices.Config.StepAshoreFacingArcDegrees : 120f;

        [Header("Disembark only onto LAND (no stepping off over water)")]
        [Tooltip("Disembarking is allowed only where the step-off point is actual standable LAND — never over " +
                 "open or submerged water. Land is detected two ways (either suffices): the authored tidal " +
                 "terrain is EXPOSED under the boat (the ground is at/above the water line — walkable flat), " +
                 "and/or a physical land/shore collider sits within LandProbeRadius on this mask. Leave the " +
                 "mask empty to rely on the exposed-terrain test alone (St Peters); set it to the layer your " +
                 "shore-edge/island colliders use (the cove's ShoreEdge is on Default) to allow step-off onto " +
                 "a hard shore.")]
        [SerializeField] private LayerMask _landMask = 0;
        [Tooltip("How close (m) a land/shore collider must be for the boat to count as 'over land'. Forgiving " +
                 "so a boat nudged up to the beach reliably lets you step off (P5 cozy).")]
        [SerializeField] private float _landProbeRadius = 2.5f;

        [Header("Rope / mooring (hold · root)")]
        [Tooltip("How close (m) the on-foot player must stand to a moored boat to hold/root its rope. " +
                 "Forgiving (P5 cozy) so you don't have to stand on the exact spot.")]
        [SerializeField] private float _moorReach = 4f;

        [Header("Deck & helm (Build 5 — the on-deck control state; all greybox tunables, rule 6)")]
        [Tooltip("The deck-walk controller on the PLAYER — enabled only while OnDeck. Auto-resolved off " +
                 "the walk controller's object if left empty (so tests/older wiring need no change).")]
        [SerializeField] private DeckWalkController _deckWalk;
        [Tooltip("⛔ THE FALLBACK HELM STATION — used only by a hull whose rig publishes none. Her own " +
                 "station is IMPORTED, per hull, onto BoatDeckDef.HelmStationLocalMeters; this is what " +
                 "answers for the ten hulls whose sidecars carry no station yet.\n\n" +
                 "An offset from the boat's position WITH HER BOW NORTH, in the drawn (screen) metres " +
                 "it was tuned in — the dory's tiller, and its own tooltip used to say so while every " +
                 "one of eleven hulls shared it. A cape islander's wheelhouse, a console skiff's " +
                 "console, an outboard dory's transom tiller and a rowed dory's oar seat are four " +
                 "different places. Walk to the station + E to take the helm.")]
        [SerializeField] private Vector2 _helmLocalOffset = new Vector2(0f, -1.3f);
        [Tooltip("⭐ THE HELM RADIUS (owner, 2026-09-17: \"you should need to be within a small radius of " +
                 "the helm to push e and take control\") — how close (m) the on-deck player must stand to " +
                 "the helm spot for E to take the helm. 0.5 m still reaches every seated helm the fleet " +
                 "publishes from the sole beneath it (the widest gap is the Zodiac Hurricane's, 0.47 m " +
                 "drawn).\n\n" +
                 "Even inside it, a cabin door the player stands NEARER than the helm keeps the press: at " +
                 "a door, E only opens the door.\n\n" +
                 "Renamed from _helmReach (0.9 m) on purpose and with no FormerlySerializedAs: both " +
                 "region scenes still serialize the old 0.9, and the rename is what lets this default " +
                 "reach them without a scene edit.")]
        [SerializeField] private float _helmRadius = 0.5f;
        [Tooltip("Where boarding LANDS you on the deck — an offset from the boat's position WITH HER " +
                 "BOW NORTH, in the drawn (screen) metres this was tuned in, clamped to her walkable " +
                 "deck. It is a place ON THE HULL: amidships and a step FORWARD of the helm, and it " +
                 "stays there whichever way she is lying.")]
        [SerializeField] private Vector2 _boardLocalOffset = new Vector2(0f, 0.4f);

        [Tooltip("The DECK RIDER on the player — what draws the on-deck / pilot figure riding the hull's " +
                 "rock. Auto-resolved off the walk controller's object if left empty. Absent = the old " +
                 "behaviour exactly: the fisher stands square on deck and vanishes at the helm.")]
        [SerializeField] private DeckRiderVisual _deckRider;

        [Tooltip("The DRIVE PRESENTER on the player — what draws the fisher at a machine's wheel. " +
                 "Auto-resolved off the walk controller's object if left empty. Absent = the old " +
                 "behaviour exactly: the driver is hidden in every machine, as ADR 0035 shipped.")]
        [SerializeField] private PlayerDrivePresenter _drivePresenter;

        [Header("The boarding MOVE (owner ask 2026-08-06 — you climb aboard, you are not teleported)")]
        [Tooltip("Legacy option for sea boarding. Hull-to-shore moves always play in real time.")]
        [SerializeField] private bool _boardingMove = true;
        [Tooltip("Pace of the APPROACH leg (m/s) — the fisher walking to the rail. Matched to the on-foot " +
                 "walk (PlayerWalkController's 3 m/s) on purpose: the character's sprite driver picks " +
                 "idle/walk/run from MEASURED speed alone, so travelling at walking pace is what makes the " +
                 "approach draw as a walk. Push it past the skin's run threshold (4.5 m/s on FisherIso) and " +
                 "the fisher sprints at the boat instead.")]
        [SerializeField, Min(0.1f)] private float _boardApproachSpeed = 3f;
        [Tooltip("Hard cap on the approach leg (s), so boarding from the far edge of BoardReach still feels " +
                 "prompt. At 3 m/s this only bites past ~2.4 m; the reach is 3.5 m, so the worst case is a " +
                 "slightly brisk walk rather than a long trudge.")]
        [SerializeField, Min(0f)] private float _boardApproachMaxSeconds = 0.8f;
        [Tooltip("The VAULT leg (s) — up and over the rail, or down onto the wharf. The one duration the " +
                 "move's read really lives on; short enough to stay responsive, long enough to see. Both " +
                 "legs freeze under a pause and resume with it (they run on scaled time).")]
        [SerializeField, Min(0.01f)] private float _boardVaultSeconds = 0.55f;
        [Tooltip("How high the vault arcs above the straight line, in metres of SCREEN (up-screen is up in " +
                 "a ¾ view — the same axis a deck's own height lifts the player along). Keep it modest: the " +
                 "player Y-sorts on world Y, so a big hop would briefly sort the fisher behind things they " +
                 "are in front of. 0 makes the vault a flat slide.")]
        [SerializeField, Min(0f)] private float _boardVaultHopMeters = 0.35f;

        [Header("The one interact VERB (M2-39 — the seam, not a new key)")]
        [Tooltip("Offer the registered-candidate verb at all. Off restores the pre-seam behaviour exactly " +
                 "(E is only board / helm / step ashore), which is both the A/B and the escape hatch. It " +
                 "makes no difference whatever with an empty registry: the verb is consulted LAST, so " +
                 "nothing it does can displace a transition the switcher would have made.")]
        [SerializeField] private bool _interactVerb = true;
        [Tooltip("Full width, in degrees, of the forward arc used for candidates that require facing — " +
                 "180 means the half-plane you are looking at. Only candidates that ask for facing are " +
                 "affected; a fixture you operate by standing at it ignores this entirely.")]
        [SerializeField, Range(0f, 360f)] private float _interactArcDegrees =
            InteractResolver.DefaultFacingArcDegrees;

        [Header("Driving (ADR 0035 — the third station, on land)")]
        [Tooltip("Answer a driver's door at all. Off restores the pre-drive behaviour exactly (the door " +
                 "resolves, publishes, and nothing listens), which is both the A/B and the escape hatch. " +
                 "It cannot affect anything else: driving is entered ONLY through the Core drive-seat " +
                 "request, so with this off the mode is simply unreachable.")]
        [SerializeField] private bool _driveMode = true;

        /// <summary>
        /// ⭐ Where the driver's demand comes from while behind a wheel — <see cref="IDriveInputSource"/>,
        /// the one input seam of the drive mode. Unset means the greybox keyboard
        /// (<see cref="KeyboardDriveInputSource"/>), read exactly as this file read it inline before the
        /// seam existed. A test hands in a <see cref="HeldDriveInput"/> so a demand survives the frame; a
        /// gamepad hands in itself one day. Never serialized: a source is code, not scene data.
        /// </summary>
        private IDriveInputSource _driveInput;

        /// <summary>What the fisher is told when the water under the door is boat-only. A REASON, not a
        /// scolding, and it names the fix — the machine is the way out, so the answer is to drive her in.
        /// A const so tests assert the behaviour without transcribing the string (BoatAnchor's pattern).</summary>
        public const string NoticeTooDeepToStepOut = "Too deep to step out — take her in to the shallows";

        /// <summary>What the player is told when a machine stands with a wall or a fence hard against both
        /// sides of her. Like the one above, it names the way out.</summary>
        public const string NoticeNoRoomToStepOff = "No room to step off here — move her along a little";
        public const string NoticeNoLadder = "No ladder here — follow the wharf to a ladder";

        private ControlMode _mode = ControlMode.OnFoot;

        /// <summary>
        /// 🔴 <b>Somebody else is carrying her.</b> True between <c>CarriedAboardChanged(true)</c> and
        /// its <c>false</c> — today that is <c>ArrivalOpening</c>, which rides the player in on the
        /// skipper's deck; tomorrow a ferry or a tow would say exactly the same thing.
        ///
        /// <para><b>Why this component has to care, when for five weeks it did not.</b> The arrival
        /// carries her by POSITION and never touches <see cref="Mode"/> — so for the whole passage this
        /// switcher believes she is <see cref="ControlMode.OnFoot"/>, standing whever her transform has
        /// been put, with her own moored dory as <c>Boat</c>. And on foot the switcher boards FIRST,
        /// before the interact registry, on nothing but a 3.5 m radius to that dory's root. St Peters
        /// moors her 2.42 m from the ratified disembark point, so the press meant for the cabin door —
        /// or for the step ashore — was answered by BOARDING, mid-passage. The switcher then moved the
        /// player onto the dory while the arrival went on seating her every LateUpdate, and nothing
        /// published <c>CabinLeft</c>, so <c>DeckRiderVisual</c> kept drawing her below decks. That is
        /// the owner's 2026-09-02 report in order: <i>"doesnt always use the door … would telport to the
        /// dory while the sprite stayed locked in the iso cabin"</i>.</para>
        ///
        /// <para><b>The rule this expresses:</b> a passenger's transform is not a place she walked to,
        /// so no proximity question asked of it has a meaningful answer. While it is set,
        /// <see cref="WithinBoardReach"/> and <see cref="CanStepAshore"/> are both false and the arrival
        /// owns every verb that moves her.</para>
        ///
        /// <para>⚠ <b>A refusal, so it fails OPEN.</b> Cleared in <c>OnDisable</c> as well as by the
        /// signal: a latched refusal that outlives its listener would leave the player standing beside
        /// their own boat unable to board it for the rest of the save, which is a worse bug than the one
        /// it fixes. The arrival's own <c>ReleaseThePlayer</c> publishes <c>false</c> from its
        /// <c>OnDisable</c> too, so a mid-passage region unload hands her back rather than stranding her.</para>
        /// </summary>
        private bool _carriedAboard;

        /// <summary>
        /// Which station the player is at. <b>Every write also publishes who holds the helm</b> — the
        /// one place it is declared, so no transition can forget to (there are seven of them, plus the
        /// region-hop re-assert, and a helm left declared after stepping ashore is a wheel drawn for
        /// nobody).
        ///
        /// <para>The backing field is explicit so the initialiser does not publish before
        /// <see cref="Awake"/>: a switcher constructing itself has nothing to say about the helm yet,
        /// and saying "nobody" at that moment could clear a declaration a live one had just made.</para>
        /// </summary>
        public ControlMode Mode
        {
            get => _mode;
            // ⚠ Leaving the deck leaves the RAIL too. _onWashboard is a place on one particular hull's
            // gunwale; carrying it across a mode change would have her step ashore, walk off, board
            // again — and find the next press already meaning "go over the side".
            private set
            {
                _mode = value;
                _onWashboard = false;
                if (_deckWalk != null) _deckWalk.OnWashboard = false;
                PublishBoatOwnership();
            }
        }

        // Was: a screen-space "E: Board" label this component built and parked over the world. Retired by
        // the owner's 2026-08-19 ruling — the answer now goes out as a Core offer (InteractOffer) on the
        // Transit slot and the one interaction popup draws it. See UpdateOffer.
        //
        // The damaged-boat REFUSAL that used to share that label is not an offer and did not move with it:
        // the popup names what a press WILL do, and "nothing, and here is why" is not that. It is now
        // earned by the press instead — see the tail of BeginInteract.

        private Transform Player => _playerWalk != null ? _playerWalk.transform : null;
        private Transform Boat   => _boatController != null ? _boatController.transform : null;

        /// <summary>The boat's rope/mooring — the explicit wired reference, else auto-resolved off the boat
        /// (so the greybox builder and existing Configure() call sites need no change). Null only if the boat
        /// has no <see cref="BoatMooring"/> at all (the mechanic self-disables there).</summary>
        private BoatMooring Mooring
        {
            get
            {
                if (_mooring == null && _boatController != null)
                    _mooring = _boatController.GetComponent<BoatMooring>();
                return _mooring;
            }
        }

        /// <summary>The player's deck-walk controller — the explicit wired reference, else auto-resolved
        /// off the walk controller's object (so the builder and existing Configure() call sites need no
        /// change). Null if the player has no <see cref="DeckWalkController"/> (deck walking self-disables;
        /// the mode machine still works — tests position the player directly).</summary>
        private DeckWalkController DeckWalk
        {
            get
            {
                if (_deckWalk == null && _playerWalk != null)
                    _deckWalk = _playerWalk.GetComponent<DeckWalkController>();
                return _deckWalk;
            }
        }

        /// <summary>The player's deck rider — the explicit wired reference, else auto-resolved off the walk
        /// controller's object (so the builder and existing Configure() call sites need no change). Null on
        /// a rig that has none, where the pre-rider drawing rule stands.</summary>
        private DeckRiderVisual DeckRider
        {
            get
            {
                if (_deckRider == null && _playerWalk != null)
                    _deckRider = _playerWalk.GetComponent<DeckRiderVisual>();
                return _deckRider;
            }
        }

        /// <summary>The player's drive presenter — the explicit wired reference, else auto-resolved off the
        /// walk controller's object, exactly like <see cref="DeckRider"/>. Null on a rig that has none,
        /// where the driver stays hidden in every machine.</summary>
        private PlayerDrivePresenter DrivePresenter
        {
            get
            {
                if (_drivePresenter == null && _playerWalk != null)
                    _drivePresenter = _playerWalk.GetComponent<PlayerDrivePresenter>();
                return _drivePresenter;
            }
        }

        // ---- zone tests (testable via positioned transforms) --------------------------------

        /// <summary>True when the boat is within the dock-landing radius (used only to pick the tidy
        /// dock-plank landing on disembark — boarding no longer depends on it).</summary>
        public bool InDockZone()
            => Boat != null && _dockZone != null
               && Vector2.Distance((Vector2)Boat.position + BerthPlanSide, _dockZone.position) <= _zoneRadius;

        // At a drawn quay wall the hull stands off to the wall's drawn foot. Reaches do not grow with it.
        private Vector2 BerthPlanSide => _boatController != null ? _boatController.BerthPlanSide : Vector2.zero;

        /// <summary>
        /// True when the on-foot player is close enough to the boat to BOARD it — board from anywhere within
        /// reach, not only at a dock zone (the relaxed board gate). Pure proximity to the boat.
        ///
        /// <para>🔴 <b>…unless somebody else is carrying her</b> (2026-09-02). See
        /// <see cref="_carriedAboard"/>: while she is a PASSENGER, her transform is not a place she
        /// walked to, and a proximity test on it answers a question nobody asked.</para>
        /// </summary>
        public bool WithinBoardReach()
            => !_carriedAboard
               && Player != null && Boat != null
               && Boat.gameObject.activeInHierarchy   // a boat kept out of the world cannot be boarded
               && (ReachToHull() <= BoardReachMetres || AtTheTopOfHerLadder());

        // The way up from her at a wall is also the way down, however far the wall as drawn keeps her off.
        private bool AtTheTopOfHerLadder()
            => Mode == ControlMode.OnFoot && LadderAlongside(out Vector3 top)
               && Vector2.Distance(Player.position, InsideTheDrawnEdge(top)) <= StepAshoreReachMetres;

        /// <summary>From him to her side. On a wharf drawn above its plan he stands as far from her as that plan
        /// says, not as far as the drawn wall is high.</summary>
        private float ReachToHull()
        {
            Vector2 at = Player.position, plan = PlanFoot(at);
            float reach = Vector2.Distance(at, NearestPointOnHull(at, BerthPlanSide));
            return plan == at ? reach : Mathf.Min(reach, Vector2.Distance(plan, NearestPointOnHull(plan, BerthPlanSide)));
        }

        // How far he has still to go to her side along the ground, however high the wharf under him is drawn and
        // wherever she can be boarded from. Her helm is made ready by this, so that a run takes as long everywhere.
        private float GroundDistanceToHull()
        {
            Vector2 foot = PlanFoot(Player.position);
            return Vector2.Distance(foot, NearestPointOnHull(foot, BerthPlanSide));
        }

        private static Vector2 PlanFoot(Vector2 ashore) => ashore + Vector2.down * StandableSurfaces.DrawnLiftNow(ashore);

        /// <summary>
        /// ⭐ <b>The nearest point of the boat's OUTLINE to where the player stands</b> — her rail, not
        /// her root (2026-09-03).
        ///
        /// <para><b>Why the root was wrong in both directions.</b> A 12.9 m cape islander measured to her
        /// origin is unboardable from her own stern — you stand on her quarter, touching her, and the
        /// gate says you are 6 m away. A 4.5 m dory measured the same way is boardable from 3.5 m of open
        /// water off her bow, because the circle does not know where she ends. One number, two opposite
        /// wrong answers, and neither is a tuning problem.</para>
        ///
        /// <para><b>This is the RAIL the boarding move already arcs to</b>
        /// (<c>DeckWalkController.TryDeckPointWorldOn</c> — the clamp returns the nearest point on the
        /// outline when asked from outside it). So the gate that decides whether you may set off and the
        /// geometry that decides where you land are now one query rather than two that can disagree:
        /// before this, a press could be refused for a rail the move would happily have reached.
        /// Washboards are included for the same reason the move includes them — the strip you step over
        /// on the way aboard IS the washboard, on the hulls whose data carries one.</para>
        ///
        /// <para>Falls back to the boat's origin when there is no deck walk to ask (a bare rig, an
        /// unbound hull), which is exactly the behaviour that predates this.</para>
        /// </summary>
        private Vector3 NearestPointOnHull(Vector2 from, Vector2 planSide)
        {
            if (Boat == null) return Vector3.zero;
            var deck = DeckWalk;
            if (deck != null && Player != null
                && deck.TryDeckPointWorldOn(Boat, from - (Vector2)Boat.position - planSide,
                                            includeWashboards: true, out Vector3 rail))
                return rail + (Vector3)planSide;
            return Boat.position + (Vector3)planSide;
        }

        // ---- the boarding rule: only ladders, and rails stop you jumping in (2026-11-13) ---------
        //
        // Owner playtest: "boarding the tanker player can easily climb up massive walls which is wrong,
        // should only be ladders, railings should stop players from jumping in, maybe different on the
        // fishing vessels". The RULE is Core's BoardingRuleMath and every input is data on the hull's
        // BoatDeckDef (freeboard, rails, the ladder-only flag, boarding points) or GameConfig (the two limits). This block
        // only asks it the two questions the switcher has: the swimmer's climb, and the rider's exit.
        //
        // ⚠ It is about the WATER side only. A press from a wharf, a beach or a gangway is the boarding
        // move and the step ashore, which are untouched — so a hull with no ladder is still boarded
        // where she is berthed. And a hull with no deck Def has not been measured: she keeps the old
        // climb-anywhere behaviour (absence is data), so nothing strands.

        [Header("Boarding rule (FALLBACKS for GameConfig — ladders and rails)")]
        [Tooltip("FALLBACK for GameConfig.ClimbAnywhereMaxFreeboardMetres, used only where no config is " +
                 "wired (bare test rigs). The owner tunes the ASSET.")]
        [SerializeField] private float _climbAnywhereMaxFreeboard = 1.0f;
        [Tooltip("FALLBACK for GameConfig.BoardingPointReachMetres, used only where no config is wired.")]
        [SerializeField] private float _boardingPointReach = 2.0f;

        private float ClimbAnywhereMaxFreeboardMetres => GameServices.Config != null
            ? GameServices.Config.ClimbAnywhereMaxFreeboardMetres : _climbAnywhereMaxFreeboard;

        private float BoardingPointReachMetres => GameServices.Config != null
            ? GameServices.Config.BoardingPointReachMetres : _boardingPointReach;

        /// <summary>
        /// Hand the boarding rule a different answer to "is she in the water?" — a test, a scripted
        /// journey. Null restores the walker's own published <see cref="OnFootWaterState"/>. The seam
        /// exists for the reason <see cref="ConfigureDeckFacing"/>'s does: the STATE is injectable,
        /// never the decision — <see cref="BoardingRuleMath"/> still rules on it.
        /// </summary>
        public void ConfigureInTheWater(System.Func<bool> inTheWater) => _inTheWater = inTheWater;
        private System.Func<bool> _inTheWater;

        /// <summary>Wading or swimming, by the walker's own water band — the same state the swim
        /// animation and the HUD read, so the rule bites exactly when she is drawn in the water.</summary>
        private bool PlayerIsInTheWater()
            => _inTheWater != null
                ? _inTheWater()
                : _playerWalk != null && _playerWalk.WaterState != OnFootWaterState.Dry;

        /// <summary>The active hull's deck Def, for the rule's data. Null = unmeasured hull.</summary>
        private BoatDeckDef BoardingRuleDeck()
        {
            if (Boat == null) return null;
            BoatDeckDef live = BoatDeckAreas.Resolve(Boat.gameObject);
            if (live != null) return live;
            var walk = DeckWalk;
            return walk != null && ReferenceEquals(walk.BoatRoot, Boat) ? walk.Deck : null;
        }

        /// <summary>
        /// ⭐ May the on-foot player climb the active hull from where she is? <b>Anywhere</b> whenever she
        /// is not in the water (the wharf, the beach) or the hull's climb is unrestricted; otherwise the
        /// rule's verdict for her spot beside the hull, in the hull's own deck frame.
        /// </summary>
        public BoardingAccess ClimbAccessFromHere()
        {
            if (!PlayerIsInTheWater() || Player == null || Boat == null) return BoardingAccess.Anywhere;
            BoatDeckDef deck = BoardingRuleDeck();
            if (deck == null) return BoardingAccess.Anywhere;

            // Height 0: a swimmer is at the waterline, so her place in the hull's frame is the plain
            // un-projection of her offset from the hull's root.
            Vector2 beside = DeckAreaMath.WorldToDeck(
                (Vector2)(Player.position - Boat.position), 0f,
                DeckWalkController.DrawnHeadingDegreesOf(Boat), DeckWalkController.BakeElevationDegreesOf(Boat));
            return deck.ClimbAccessAt(beside, ClimbAnywhereMaxFreeboardMetres, BoardingPointReachMetres);
        }

        /// <summary>⭐ May the rider leave the active hull over the side from where she stands on deck?
        /// Only her rails restrict it; her height does not.</summary>
        public BoardingAccess OverTheSideAccessFromHere()
        {
            var walk = DeckWalk;
            BoatDeckDef deck = BoardingRuleDeck();
            if (walk == null || deck == null) return BoardingAccess.Anywhere;
            return deck.OverTheSideAccessAt(walk.DeckLocalPosition, BoardingPointReachMetres);
        }

        /// <summary>The boarding press from the water is allowed here — the gate the three on-foot
        /// call sites share, so the offer, the press and the instant transition cannot disagree.</summary>
        private bool ClimbAllowedHere() => BoardingRuleMath.Allows(ClimbAccessFromHere());

        /// <summary>The line a refused climb or exit earns: point at the ladder when she has one, and
        /// at the wharf when she has none.</summary>
        private static string BoardingRefusalFor(BoardingAccess access)
            => access == BoardingAccess.NoPoint ? ControlStrings.NoWayUpFromTheWater
                                                : ControlStrings.FindTheLadder;

        /// <summary>
        /// ⭐ <b>The helm station's world position — the tiller, ON the hull, at the heading she is
        /// actually lying on</b> (2026-09-07).
        ///
        /// <para><b>The defect this closes (owner playtest, St Peters).</b> This used to be the boat's
        /// position plus the tunable offset, world-aligned, on the reasoning that the boat picture was
        /// screen-aligned. It stopped being true the moment the pictures learned to turn. The starter
        /// dory lies N–S at her berth, so the "helm spot" sat 1.3 m abeam of her — past her 0.85 m
        /// half-beam, in the water on the pier side — while the tiller was DRAWN at her stern. The
        /// player walked to the drawn tiller, was 2.4 m from the phantom spot, and E fell straight
        /// through the deck ladder to <see cref="CanStepAshore"/>: <i>"when i mount the dory and try to
        /// push e at the helm, i immediately jump ashore with a rope"</i>.</para>
        ///
        /// <para><b>The frame.</b> <see cref="_helmLocalOffset"/> is un-projected back into the HULL's
        /// own frame as if she were pointing north — the heading the number was tuned at, and the only
        /// one anyone ever saw it at — and then projected out again through her LIVE drawn heading. Both
        /// halves are <see cref="DeckAreaMath"/>, the transform the walkable deck under the helm already
        /// goes through, read off the same presenter (<see cref="DeckWalkController.DrawnHeadingDegreesOf"/>).
        /// So the helm and the deck it stands on cannot disagree about which way she is pointing, and a
        /// boat drawn NORTH is bit-identical to the behaviour that shipped: at heading 0 the two halves
        /// are exact inverses, whatever the artwork's bake elevation.</para>
        ///
        /// <para><b>Why not simply store hull metres?</b> Because the tuned number lives in two scenes,
        /// and a field whose MEANING changes under a value that does not is how a berth silently moves.
        /// Un-projecting at north keeps the stored number the one the owner tuned; <see cref="HelmDeckOffset"/>
        /// exposes the hull-metre place it names, for anyone who wants to see it.</para>
        /// </summary>
        public Vector3 HelmWorldPosition
        {
            get
            {
                if (Boat == null) return Vector3.zero;
                Vector2 offset = HelmBoatRelativeOffset();
                return Boat.position + new Vector3(offset.x, offset.y, 0f);
            }
        }

        /// <summary>
        /// ⭐⭐ <b>THE HELM STATION AS A PLACE ON THIS HULL</b> — a DECK-FRAME point, x abeam to
        /// starboard and y along the keel toward the bow, honest hull metres, heading-independent by
        /// construction (it is the frame the deck polygons live in).
        ///
        /// <para><b>Her rig’s own station when she publishes one</b>
        /// (<see cref="BoatDeckDef.HelmStationLocalMeters"/>, imported from her gameplay sidecar), and
        /// <see cref="_helmLocalOffset"/> only when she does not. Before this, ONE serialized field on
        /// the PLAYER answered for every hull in the fleet — tooltipped, in its own words, "the tiller
        /// at the DORY’S stern" — and the owner met the result: <i>"when piloting boats the sprite does
        /// not stay in the accurate helm position."</i> A cape islander steers from a wheelhouse 1.35 m
        /// forward of amidships and a dory from a tiller 2 m aft of it; one number cannot be both.</para>
        ///
        /// <para><b>The fallback is BIT-IDENTICAL, by construction rather than by care.</b> A hull with
        /// no station takes the same un-projection it always did, through the same call, with the same
        /// arguments — the branch is taken before anything is computed. The dory is one of the ten
        /// hulls with no published station, so #789’s tuned number is untouched and stays the oracle.</para>
        /// </summary>
        public Vector2 HelmDeckOffset()
            => TryHullHelmStation(out Vector3 station)
                   ? new Vector2(station.x, station.y)
                   : DeckAreaMath.WorldToDeck(_helmLocalOffset, 0f, 0f, HullBakeElevationDegrees);

        /// <summary>The fallback helm offset exactly as serialized — bow north, drawn metres, read-only.
        /// What <see cref="HelmDeckOffset"/> un-projects for a hull whose rig publishes no station. Exposed
        /// (Phase B, 2026-09-19, C6) so the guard that walks every cabin hull from where the helm leaves
        /// her starts from the number the game uses, not a copy of it; both region scenes serialize the
        /// default (checked 2026-09-19).</summary>
        public Vector2 HelmLocalOffset => _helmLocalOffset;

        /// <summary>
        /// How high above the keel her helm station stands (m) — what lifts the spot up-screen onto a
        /// raised sole, exactly as the deck walk lifts the PLAYER standing there.
        ///
        /// <para>⚠ <b>This is not decoration: without it the reach test compares two different
        /// frames.</b> <c>DeckWalkController</c> places the player through
        /// <c>DeckToWorld(deckLocal, deckHeight, …)</c>, so a player standing AT the wheel is already
        /// lifted by her deck height × cos(elev) — 0.57 m on the cape’s 0.74 m station at a 40° bake,
        /// against a 0.5 m <see cref="_helmRadius"/>. A helm spot pinned at height 0 would sit further
        /// below her feet than the whole radius.</para>
        ///
        /// <para><b>Zero for the fallback</b>, which is what shipped: the tuned offset is a drawn
        /// screen measurement that already has whatever lift it has baked into it, and adding a height
        /// to it would move the dory.</para>
        /// </summary>
        private float HelmStationHeightMeters
            => TryHullHelmStation(out Vector3 station) ? station.z : 0f;

        /// <summary>This hull’s own published helm station, hull-local metres. False when her rig
        /// publishes none — and it says so once, by name, on the way out.</summary>
        private bool TryHullHelmStation(out Vector3 station)
        {
            station = Vector3.zero;
            BoatDeckDef deck = Boat != null ? BoatDeckAreas.Resolve(Boat.gameObject) : null;
            if (deck != null && deck.HasHelmStation)
            {
                station = deck.HelmStationLocalMeters;
                return true;
            }

            NoteTheFallback(deck);
            return false;
        }

        /// <summary>
        /// ⭐ <b>Say, once per hull and BY NAME, that this boat is being steered from the dory's
        /// tiller.</b> Eight shipped hulls publish no station (console, coastal packet, the old
        /// lobster boat and sport skiff, side dragger, stern trawler and Mk2, tanker), and for them
        /// <see cref="_helmLocalOffset"/> is still the answer — a number tuned on the dory and a
        /// guess everywhere else.
        ///
        /// <para>⚠ <b>The dory is no longer one of them, and neither is the cape.</b> The cape
        /// islander was measured in #808 and the dory on 2026-09-09, when the owner ruled she
        /// <i>"sits at the helm with e"</i> and her sidecar gained <c>STATIONS[id=helm]</c> on her
        /// after thwart. So the hull this offset was tuned on now steers from her own imported
        /// point, and what is left below is a legacy default with eight users — every one of them a
        /// boat nobody has measured yet, not a boat this number was ever tuned for.</para>
        ///
        /// <para><b>Why a log and not a warning, and why once.</b> A hull with no measured station is
        /// not broken — it is unmeasured, and absence is data (the deck sidecars' own law). But a
        /// silent fallback is how one number came to steer eleven boats in the first place, so it says
        /// so. Once per hull id, because <see cref="HelmDeckOffset"/> is on the interact popup's
        /// per-frame path and a line per frame is not a diagnostic, it is a flood (rule 7).</para>
        /// </summary>
        private void NoteTheFallback(BoatDeckDef deck)
        {
            string id = deck != null && !string.IsNullOrEmpty(deck.Id)
                            ? deck.Id
                            : Boat != null ? Boat.name : "<no boat>";
            if (!_helmFallbackLogged.Add(id)) return;

            Debug.Log($"[ControlSwitcher] '{id}' publishes no helm station — steering her from the " +
                      $"tuned fallback {_helmLocalOffset} (the dory's tiller). Her rig's station needs " +
                      "importing: docs/art/rigs/gameplay/<rig>.gameplay.json.");
        }

        /// <summary>Hull ids already told about above. Static so the notice is once per SESSION rather
        /// than once per switcher — two players and a dev hull swap would otherwise each say it.</summary>
        private static readonly System.Collections.Generic.HashSet<string> _helmFallbackLogged =
            new System.Collections.Generic.HashSet<string>();

        /// <summary>The helm station as a boat-relative WORLD (screen-axis) offset — what
        /// <see cref="HelmWorldPosition"/> adds to her origin, and what <see cref="SnapPlayerToTheHelm"/>
        /// hands the deck walk, which speaks that frame.</summary>
        private Vector2 HelmBoatRelativeOffset()
            => DeckAreaMath.DeckToWorld(HelmDeckOffset(), HelmStationHeightMeters,
                                        DeckWalkController.DrawnHeadingDegreesOf(Boat),
                                        HullBakeElevationDegrees);

        /// <summary>The artwork's own bake elevation for the boat under the player — per artwork, never
        /// a constant. A hull with no presenter reads the plan view, where the projection is the
        /// identity and this whole file behaves exactly as it did before the stations learned to turn.
        /// Shared by both boat-local stations, the helm and the boarding seat.</summary>
        private float HullBakeElevationDegrees
            => DeckWalkController.BakeElevationDegreesOf(Boat);

        /// <summary>True when the player stands close enough to the helm spot for E to take the helm
        /// (pure proximity; the mode dispatch decides when it applies). Whether a press actually takes
        /// it is <see cref="TakesTheHelmOnThisPress"/>, which also hears the cabin door.</summary>
        public bool WithinHelmReach()
            => Player != null && Boat != null
               && (Vector2.Distance(Player.position, HelmWorldPosition) <= _helmRadius || AbreastOfHerSideDeckSeat());

        /// <summary>A sailing dinghy's helm sits out on the side deck, up off her floor and outside it, so at some
        /// headings nobody standing in the cockpit is within the radius of it as drawn. There the seat is in reach
        /// from the floor abreast of it.</summary>
        private bool AbreastOfHerSideDeckSeat()
            => Mode == ControlMode.OnDeck && DeckWalk != null && _boatController != null && _boatController.Hull != null
               && _boatController.Hull.Visual != null && _boatController.Hull.Visual.SailRig != null
               && TryHullHelmStation(out Vector3 seat)
               && Mathf.Abs(DeckWalk.DeckLocalPosition.y - seat.y) <= _helmRadius;

        /// <summary>
        /// ⭐ <b>Does E take the helm on this press?</b> Inside <see cref="_helmRadius"/>, and not standing
        /// at a cabin door — the owner's 2026-09-17 ruling in full: <i>"only open the door, you should need
        /// to be within a small radius of the helm to push e and take control"</i>.
        ///
        /// <para>Named because the four deck sites — <see cref="CanInteract"/>, <see cref="TryInteract"/>,
        /// <see cref="BeginInteract"/>'s ladder and the popup — must agree on it, for the reason they
        /// agree on <see cref="StepAshoreOnThisPress"/>.</para>
        /// </summary>
        public bool TakesTheHelmOnThisPress()
            // A missing station normally falls back to the tiller. A passive deck has neither.
            => !(_boatController != null && _boatController.Hull != null && _boatController.Hull.Propulsion.IsTowed())
               && WithinHelmReach() && !ACabinDoorStandsNearerThanTheHelm() && !LooksAtALadderAshore();

        /// <summary>
        /// ⭐ <b>Is she on deck LOOKING at a wharf ladder she could climb?</b> Then the press is the climb,
        /// even inside the helm radius (recording fix, 2026-12-13).
        ///
        /// <para><b>Why.</b> On a dory the helm is the rowing thwart and the whole hull is not much wider
        /// than its radius: a fisher who stands up from the oars beside a ladder is still "at the helm",
        /// so E sat her straight back down however plainly she was looking at the rungs. "E answers the way
        /// you are facing" is the deck's rule everywhere else; this extends it to the one step-off that is
        /// unmistakable, a ladder at the landing.</para>
        ///
        /// <para><b>Narrow on purpose.</b> Only on deck, only with a READABLE facing (an unknown facing
        /// keeps the old helm ranking, so every rig without a drawn figure is unchanged), only where
        /// stepping ashore is possible at all, only when a ladder stands within
        /// <see cref="LadderBoardingSettings.LadderReachMetres"/> of the landing, and only inside the
        /// step-ashore arc. A wheel faces the bow; looking abeam at a ladder is not taking the wheel.</para>
        /// </summary>
        public bool LooksAtALadderAshore()
        {
            if (Mode != ControlMode.OnDeck || Player == null) return false;
            if (DeckFacingWorld().sqrMagnitude <= 1e-8f) return false;          // unknown facing ⇒ unchanged
            if (!CanStepAshore() || !TryShoreLanding(out Vector3 ashore)) return false;
            LadderBoardingSettings cfg = GameServices.LadderBoarding;
            if (!BoardingLadders.TryFindNearestNow((Vector2)ashore, cfg.LadderReachMetres, out _)) return false;
            return FacesTheStepAshore();
        }

        /// <summary>
        /// <b>Is the player standing at a cabin door rather than at the helm?</b> True when a registered
        /// <see cref="ICabinThreshold"/> candidate for the player's context has her inside its own reach
        /// AND stands strictly nearer her than the helm spot does.
        ///
        /// <para><b>Why a door, and only a door.</b> A wheelhouse puts its door within a pace of its
        /// wheel — the cape islander's threshold came inside the old 0.9 m reach at every heading — and
        /// the 2026-08-25 deck ladder ranks the helm above the registry, so E at that door took the helm
        /// and the owner never saw a door open. Every other fixture keeps the old ranking: the helm is
        /// still a station, and it still beats a bucket at your feet.</para>
        ///
        /// <para><b>Nearer, not merely in reach.</b> A door's reach (1.2 m and up) is wider than the whole
        /// helm radius, so "in reach of a door" alone would take the helm away from any wheel with a door
        /// beside it. Whichever of the two she stands closer to is the one she meant.</para>
        ///
        /// <para><b>Availability is deliberately NOT read.</b> A door playing its cue answers unavailable,
        /// so the resolver skips it, and a second press during the swing would otherwise fall through to
        /// the helm. She is still standing at the door while it moves.</para>
        ///
        /// <para><b>The <c>_interactVerb</c> read is load-bearing</b>, as it is in
        /// <see cref="AFixtureWouldTakeThePress"/>: with the verb switched off E cannot open a door at
        /// all, so there is nothing to yield to and the pre-M2-39 ladder comes back exactly.</para>
        ///
        /// <para>A registry WALK, never a resolve, so <see cref="Update"/>'s one-resolve-per-frame still
        /// holds and no candidate's <c>IsAvailable</c> is asked. Rule 7: an indexed walk and a type test,
        /// no allocation.</para>
        /// </summary>
        private bool ACabinDoorStandsNearerThanTheHelm()
        {
            Transform p = Player;
            if (!_interactVerb || p == null || Boat == null) return false;

            Vector2 at = p.position;
            float helmSqr = ((Vector2)HelmWorldPosition - at).sqrMagnitude;
            InteractContext context = InteractActor.ContextFor(Mode);
            var registered = Interactables.Active;
            for (int i = 0; i < registered.Count; i++)
            {
                IInteractable candidate = registered[i];
                if (!(candidate is ICabinThreshold)) continue;
                // ICabinThreshold's own liveness rule: a destroyed door still answers through the interface.
                if (candidate is UnityEngine.Object o && o == null) continue;
                if ((candidate.Contexts & context) == 0) continue;

                // The resolver's own reach test, so "in reach" means what the press means by it.
                float sqr = (candidate.WorldPosition - at).sqrMagnitude;
                float reach = Mathf.Max(0f, candidate.ReachMeters);
                if (sqr <= reach * reach && sqr < helmSqr) return true;
            }
            return false;
        }

        /// <summary>
        /// Pure test: is the step-off point over standable LAND by tidal terrain — i.e. the ground is EXPOSED
        /// (at or above the water line, <c>waterDepth ≤ 0</c>)? This is the tightened rule (owner playtest):
        /// merely-shallow but still-submerged water (<c>0 &lt; depth</c>) is NOT land, so you can't step off
        /// onto water. Reads the SAME deterministic depth (water level − authored ground) the boat-cross gate
        /// uses. Open water (no terrain wired) reads <see cref="float.PositiveInfinity"/> → never land. Pure +
        /// static so the disembark-only-on-land rule is EditMode-testable with a fake terrain/environment.
        /// </summary>
        public static bool IsStandableLandByDepth(float waterDepth)
            => waterDepth <= 0f;

        /// <summary>
        /// True when the boat sits over standable land right now, so the player may step off here (the
        /// disembark gate; not only at the dock). Two independent tells, either suffices (P5 forgiving) — but
        /// BOTH require actual land, never open/submerged water:
        ///   • the authored tidal terrain is EXPOSED under the boat (water depth ≤ 0 — a walkable flat/bar,
        ///     via the deterministic <see cref="BoatCrossing.DepthAt"/>; open water = infinite = not land);
        ///   • a physical land/shore collider sits within LandProbeRadius on the land mask (an empty mask
        ///     skips this test). The cove's hard shore-edge is found this way; St Peters' bared flats by depth.
        /// </summary>
        public bool OnLand()
        {
            if (Boat == null) return false;

            // 1) Exposed tidal terrain — the ground is bared (deterministic, the boat-cross gate's depth read).
            float depth = BoatCrossing.DepthAt(GameServices.TidalTerrain, GameServices.Environment,
                                               GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0,
                                               Boat.position);
            if (!float.IsPositiveInfinity(depth) && IsStandableLandByDepth(depth))
                return true;

            // 2) A physical land/shore collider close by (only when a mask is set; 0 = skip).
            if (_landMask.value != 0
                && Physics2D.OverlapCircle(Boat.position, _landProbeRadius, _landMask) != null)
                return true;

            return false;
        }

        /// <summary>
        /// The optional damaged-dory boarding gate (St Peters opening, P5). Disabled by default through
        /// <see cref="GameConfig.RequireBoatRepairsBeforeBoarding"/>. When enabled, a boat bought DAMAGED is owned but
        /// unusable until the player pays the shipwright to repair it. We read the single source of truth —
        /// <see cref="RepairLedger.IsRepaired"/> over the live <see cref="SaveData"/> — so the switcher and
        /// the shipwright can't disagree about "is she ready to sail?". Economy owns that economy-state and
        /// raises <see cref="BoatRepaired"/> when paid; this reads it off the Core save seam (the owner of
        /// the rule, the Economy lane, explicitly delegated this boarding read to gameplay-systems).
        ///
        /// <para><b>Fail-safe defaults.</b> When there's NO save wired (EditMode, pre-bootstrap) or no
        /// active hull id, this returns <c>true</c> — the gate self-disables so it never blocks the
        /// ordinary already-usable boat or breaks tests. A boat only becomes UN-boardable when a save is
        /// present AND that specific hull id is recorded owned-but-not-yet-repaired. (A non-damaged boat is
        /// marked repaired on purchase, so it boards immediately.)</para>
        /// </summary>
        public bool BoardableNow()
        {
            if (GameServices.Config == null || !GameServices.Config.RequireBoatRepairsBeforeBoarding)
                return true;

            var save = GameServices.Save?.Current;
            if (save == null) return true;                       // no save → don't gate (tests / pre-boot)

            string hullId = _boatController != null && _boatController.Hull != null
                ? _boatController.Hull.Id : null;
            if (string.IsNullOrEmpty(hullId)) return true;       // no identifiable hull → don't gate

            // Only gate a hull we actually OWN as damaged: an owned hull that isn't yet repaired is the
            // damaged dory awaiting the shipwright. An un-owned/unknown hull (the greybox start dory before
            // any purchase flow) isn't part of the buy+repair gate, so it stays boardable.
            bool owned = save.OwnedBoats != null && save.OwnedBoats.Contains(hullId);
            if (!owned) return true;

            return RepairLedger.IsRepaired(save, hullId);
        }

        /// <summary>True if INTERACT would transition right now.
        /// <para><b>On foot</b>: you may board (→ the DECK) whenever within reach of the boat (anywhere)
        /// and the boat is boardable (a damaged dory blocks boarding until repaired).</para>
        /// <para><b>On deck</b>: E is contextual — at the helm spot it takes the helm (unless she stands at
        /// a cabin door, <see cref="TakesTheHelmOnThisPress"/>); elsewhere it
        /// disembarks, allowed only onto a standable step-off: at an authored DOCK/wharf (you step onto
        /// the planks) OR where the boat is over standable LAND (<see cref="OnLand"/>) — NEVER over open
        /// or merely-shallow-but-submerged water (owner playtest: you couldn't step off onto water).</para>
        /// <para><b>At the helm</b>: you may always step back onto the deck.</para></summary>
        public bool CanInteract() => Mode switch
        {
            ControlMode.OnFoot => WithinBoardReach() && BoardableNow() && ClimbAllowedHere(),
            ControlMode.OnDeck => TakesTheHelmOnThisPress() || StepAshoreOnThisPress(),
            _ => true,   // at the helm → step back onto the deck, always allowed
        };

        /// <summary>Is there a standable step-off from the deck right now — the authored dock/wharf, or
        /// land under the boat? Named because three places must agree on it: the prompt, the transition,
        /// and the boarding move re-reading the rule at the far end of its arc.
        ///
        /// <para>🔴 <b>Never while she is being carried</b> (2026-09-02) — the arrival owns getting her
        /// off the boat it put her on, and it has its own landing, its own <c>!IsBelowDecks</c> rule and
        /// its own step-ashore move. Two components both entitled to put her ashore is how she ends up
        /// somewhere neither of them meant.</para></summary>
        public bool CanStepAshore() =>
            !_carriedAboard && !BelowDecksOnTheActiveHull()
            && (InDockZone() || LadderAlongside(out _) || PlanksWithinReach(out _) || OnLand());

        /// <summary>
        /// ⭐ <b>Stepping ashore is a FACING, not a fallback</b> (owner playtest 2026-09-07):
        /// <i>"im also close to the dock so i understand why it happens but this will be an everyday
        /// occurance when docking so we need a smooth solution"</i>.
        ///
        /// <para><b>The rule.</b> A press on deck means "step ashore" only when the fisher is LOOKING at
        /// the step-off — inside <see cref="StepAshoreFacingArcDegrees"/> centred on the way she is drawn
        /// to be facing. It is the washboard's own rule (owner, 2026-08-23 / 09-02 — <i>"one press onto
        /// the washboard, the next press goes inboard or outboard by FACING"</i>) applied one rung up the
        /// ladder, and it is what makes the everyday docking press safe: alongside a wharf, E anywhere on
        /// a small boat's deck used to end on the planks with the painter in your hand, whether or not you
        /// meant to leave.</para>
        ///
        /// <para><b>Two ways it says YES without judging anything</b>, both deliberate and both
        /// <see cref="InteractArc"/>'s own documented behaviour rather than a special case here:
        /// <list type="bullet">
        ///   <item><b>No place ashore to face.</b> Over a bared flat the whole hull is over land — there
        ///   is no wharf, no bearing and no wrong way to look — so the rule does not apply. Only the two
        ///   step-offs that name a PLACE (the authored dock landing, the planks the probe found alongside)
        ///   can be faced, which is <see cref="TryShoreLanding"/>.</item>
        ///   <item><b>No drawn facing to read.</b> A rig with no <see cref="DeckRiderVisual"/> — most
        ///   EditMode fixtures, and any hull whose art draws no figure — publishes no bearing, and
        ///   <see cref="InteractArc"/> passes an unknown facing. ⚠ The opposite default to
        ///   <see cref="FacingOutboard"/>, on purpose: an unreadable facing must never STRAND a player on
        ///   a boat, whereas it must never drop one in 4 m of water either. Each default is the safe
        ///   answer for its own verb.</item>
        /// </list></para>
        ///
        /// <para><b>It gates the PRESS, never the geometry.</b> <see cref="CanStepAshore"/> stays the
        /// answer to "is there anywhere to step?", because the boarding move re-reads that rule at the far
        /// end of its arc (<see cref="FinishBoardingMove"/>) — by which time the fisher has walked to the
        /// rail and is facing wherever the walk left her. A move finishes the transition it started.</para>
        /// </summary>
        public bool FacesTheStepAshore()
        {
            if (Player == null) return true;
            if (!TryShoreLanding(out Vector3 ashore)) return true;    // nowhere named ⇒ nothing to face
            return InteractArc.Contains((Vector2)Player.position, DeckFacingWorld(),
                                        (Vector2)ashore, StepAshoreFacingArcDegrees);
        }

        /// <summary>Both halves of the step-ashore press in one read: somewhere to step, and looking at
        /// it. Named because the three press sites and the popup must agree on it, and a fourth spelling
        /// of <c>CanStepAshore() &amp;&amp; FacesTheStepAshore()</c> is where they would start to
        /// drift.</summary>
        public bool StepAshoreOnThisPress() => CanStepAshore() && FacesTheStepAshore();

        /// <summary>
        /// Which way the fisher on this deck is DRAWN to be looking, as a world unit vector — or
        /// <see cref="Vector2.zero"/> for "unknown", which <see cref="InteractArc"/> treats as facing
        /// everything.
        ///
        /// <para>Composed, never measured: the rider's own deck bearing plus the hull's drawn heading, via
        /// <see cref="DeckRiderFacingMath.CompassHeading"/> — the seam that exists precisely because a
        /// facing read off motion in a moving frame spins on the spot. The injected
        /// <see cref="ConfigureDeckFacing"/> source wins where a test has set one, for the reason it
        /// exists: a virtual keypress is undeliverable to headless input, so the only way to ask "and
        /// what if she were facing the wharf?" is to be able to say so.</para>
        /// </summary>
        private Vector2 DeckFacingWorld()
        {
            float deckBearing;
            if (_deckFacing != null) deckBearing = _deckFacing();
            else
            {
                // ⚠ The CACHED rider (DeckRider), not a GetComponent: the popup asks this every frame.
                var rider = DeckRider;
                if (rider == null) return Vector2.zero;               // no drawn facing ⇒ unknown
                deckBearing = rider.DeckBearingDegrees;
            }
            if (float.IsNaN(deckBearing) || float.IsInfinity(deckBearing)) return Vector2.zero;

            float compass = DeckRiderFacingMath.CompassHeading(
                DeckWalkController.DrawnHeadingDegreesOf(Boat), deckBearing) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(compass), Mathf.Cos(compass));
        }

        /// <summary>
        /// ⭐ <b>Are there PLANKS alongside — a built deck close enough to her rail to step onto?</b>
        /// (2026-09-03.)
        ///
        /// <para><b>Why this had to exist.</b> Step-ashore knew exactly two things: the region's ONE
        /// authored dock-zone transform (<see cref="InDockZone"/>), and bared ground under the hull
        /// (<see cref="OnLand"/>). St Peters' single dock zone is the ARRIVAL's berth, so the moment
        /// #707 moored the starter dory alongside the pier's north face, she became a boat you could
        /// board and then never get off: 0.40 m of water between her rail and the planks, ten metres
        /// from the one transform that counted, over a dredged −4 m bed that is not land by any reading.
        /// A wharf is somewhere you can step ashore because it is a wharf, not because a marker happens
        /// to be parked on it.</para>
        ///
        /// <para><b>It asks the registry that already exists.</b> <see cref="StandableSurfaces"/> is the
        /// Core seam wharf decks already register into (<c>StPetersWharf</c> stands a
        /// <c>StandablePlatform</c>), and it already answers the exact question — "is this world point
        /// over a built surface, and how high is its deck?". No second registry: the twin the charter
        /// asked for turned out to be in the repo already.</para>
        ///
        /// <para><b>The probe.</b> Eight bearings round the hull; for each, the point on her OUTLINE that
        /// way, then three steps outward to <see cref="StepAshoreReachMetres"/>. A hit must also be DRY
        /// (deck at or above the water line) — a submerged deck is not somewhere to stand, and the tide
        /// here moves 4.4 m. ⚠ Cached per frame: this is a predicate the interact popup asks every frame
        /// and it must not cost eight polygon clamps each time it is consulted twice in one press.</para>
        /// </summary>
        public bool PlanksWithinReach(out Vector3 landing)
        {
            // ⚠ ONLY in play. Time.frameCount does not advance in the editor's EditMode, so a
            // frame-keyed cache there would answer the first question forever — a fixture that moves the
            // boat and asks again would be handed the stale answer and pass for the wrong reason.
            if (Application.isPlaying && _plankFrame == Time.frameCount)
            {
                landing = _plankLanding;
                return _plankFound;
            }
            _plankFrame = Time.frameCount;
            _plankFound = false;
            _plankLanding = Vector3.zero;

            var walk = DeckWalk;
            if (Boat != null && walk != null && StandableSurfaces.Count > 0
                && walk.TryDeckBox(Boat, out Vector2 centre, out Vector2 half))
            {
                float reach = Mathf.Max(0.01f, StepAshoreReachMetres);
                Vector3 planSide = BerthPlanSide;
                float water = GameServices.Environment != null
                    ? GameServices.Environment.WaterLevelAt(
                          GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0)
                    : float.NegativeInfinity;

                // Her four sides, each walked STATION BY STATION along its length. One point per side
                // is not enough and this berth is why: the dory lies at the pier HEAD with her forward
                // half overhanging the end, so the single nearest point to the planks' bearing landed
                // 0.22 m past the last plank and reported open water — while two metres of her after
                // half lay alongside good timber.
                for (int side = 0; side < 4 && !_plankFound; side++)
                {
                    bool alongKeel = side < 2;                 // 0,1 = port/starboard; 2,3 = stern/bow
                    float sign = (side % 2 == 0) ? -1f : 1f;
                    Vector2 outward = alongKeel ? new Vector2(sign, 0f) : new Vector2(0f, sign);
                    float edge = alongKeel ? half.x : half.y;
                    float span = alongKeel ? half.y : half.x;

                    for (int i = 0; i <= PlankProbeStations && !_plankFound; i++)
                    {
                        float t = Mathf.Lerp(-span, span, i / (float)PlankProbeStations);
                        Vector2 station = alongKeel
                            ? new Vector2(centre.x + sign * edge, centre.y + t)
                            : new Vector2(centre.x + t, centre.y + sign * edge);
                        if (!walk.TryDeckFramePointWorld(Boat, station, out Vector3 from)
                            || !walk.TryDeckFramePointWorld(Boat, station + outward, out Vector3 off)) continue;
                        // Her picture shortens a metre up the screen; the wharf's plan and this reach do not.
                        off -= from;
                        off.y = Mathf.Sign(off.y) * Mathf.Sqrt(Mathf.Max(0f, 1f - off.x * off.x));

                        for (int s = 1; s <= PlankProbeSteps; s++)
                        {
                            Vector3 at = from + off * (reach * s / PlankProbeSteps) + planSide;
                            if (!StandableSurfaces.TryGetDeckElevationNow(at, out float deckY)) continue;
                            if (deckY < water) continue;        // awash — not somewhere to stand
                            _plankFound = true;
                            _plankLanding = new Vector3(at.x, at.y, 0f);
                            break;
                        }
                    }
                }
            }

            landing = _plankLanding;
            return _plankFound;
        }

        /// <summary>Stations walked along each side of her. Six intervals — fine enough that a pier end
        /// falling between two of them cannot hide a whole boat's worth of plank, coarse enough that the
        /// whole probe stays 4 × 7 × 3 cheap rectangle tests.</summary>
        private const int PlankProbeStations = 6;

        /// <summary>Steps outward per station, from her side out to <see cref="StepAshoreReachMetres"/>.</summary>
        private const int PlankProbeSteps = 3;

        private int _plankFrame = -1;
        private bool _plankFound;
        private Vector3 _plankLanding;

        /// <summary>Attempt the contextual INTERACT transition for the current mode (board the deck /
        /// take the helm / step back / disembark). Returns true if a transition happened.</summary>
        public bool TryInteract()
        {
            if (IsBoardingMove) return false;
            switch (Mode)
            {
                case ControlMode.OnFoot:
                    if (!(WithinBoardReach() && BoardableNow() && ClimbAllowedHere())) return false;
                    BoardDeckFromShore();
                    return true;

                case ControlMode.OnDeck:
                    // The helm is a STATION: standing at it, E takes the helm; elsewhere on the deck,
                    // E steps ashore (when a standable step-off is there). ⭐ At a cabin door inside the
                    // helm radius the helm stands down (owner, 2026-09-17): the door keeps the press, and
                    // BeginInteract is what hands it over.
                    if (TakesTheHelmOnThisPress()) { TakeHelm(); return true; }
                    if (StepAshoreOnThisPress())
                    {
                        if (Mooring == null || !Mooring.BerthRefused()) Disembark();
                        return true;
                    }
                    return false;

                case ControlMode.Driving:  // behind the wheel → get out at her door
                    // ⚠️ The press is CONSUMED either way, which is why the result is deliberately not
                    // returned. LeaveDriving can now decline (boat-only water under the door), and a
                    // declined exit has still answered the player — it put the reason on screen. Returning
                    // false here would drop the same press through to the interact registry, so a driver
                    // sitting in open water could reach something on the far side of the hull with the key
                    // that was meant to open the door. Refusing to move is an answer; passing the key on
                    // to whatever else is nearby is not.
                    LeaveDriving();
                    return true;

                // ⚠️ Aboard is NAMED, not left to a default arm. This used to read `default:` and mean
                // "at the helm", which was true while there were three modes and became a live defect the
                // moment there were four: a DRIVER pressing the key would have been handed to LeaveHelm,
                // stepping onto a boat's deck from inside a truck. ControlMode is an append-only Core
                // contract, so every arm here is explicit and the next mode appended fails loudly rather
                // than silently inheriting the helm's behaviour.
                case ControlMode.Aboard:   // at the helm → step back onto the deck, always allowed
                    LeaveHelm();
                    return true;

                default:
                    throw new System.ArgumentOutOfRangeException(
                        nameof(Mode), Mode, "ControlMode has grown a member the switcher cannot dispatch.");
            }
        }

        /// <summary>
        /// <b>The INTERACT key's entry point — E, as the player presses it.</b> Where
        /// <see cref="TryInteract"/> is the transition itself (instant, and still exactly that for every
        /// caller it has ever had), this is the same verb played as a MOVE: boarding and stepping ashore
        /// send the fisher walking to the rail and over it, and make the transition when they land.
        ///
        /// <para><b>It decides nothing the state machine does not.</b> The gates are the very same
        /// predicates the instant path reads, and everything the move cannot present — taking or leaving
        /// the helm (steps WITHIN the boat, not a boarding), a rig with no boat or no player, the move
        /// switched off — falls straight through to <see cref="TryInteract"/> and behaves as it always
        /// did. So there is one set of rules about when you may board, not two.</para>
        ///
        /// <para><b>THE ORDER, and the one rung where it differs by mode.</b> On foot: boarding, then
        /// the registry. On deck: the helm, then <b>the registry</b>, then stepping ashore. That second
        /// ladder is the amended invariant (lead-architect, 2026-08-25) — <i>boarding and the helm win
        /// over the registry; step-ashore yields to a resolving fixture</i> — and it is what makes a
        /// cabin door, or anything else bolted to a deck, pressable while she is tied up. On-foot
        /// boarding is untouched by it. The registry is consulted exactly ONCE per press either way: the
        /// deck's early consult stands the tail one down, and both go through
        /// <see cref="TryInteractCandidate"/>, so the <c>_interactVerb</c> A/B still restores the
        /// pre-seam behaviour exactly.</para>
        ///
        /// <para>⭐ <b>The one exception to "the helm wins" is the owner's</b> (2026-09-17): <i>"only open
        /// the door, you should need to be within a small radius of the helm to push e and take
        /// control"</i>. Inside the helm radius but nearer a cabin door than the helm,
        /// <see cref="TakesTheHelmOnThisPress"/> answers no, and the ladder runs exactly as it runs
        /// anywhere else away from the helm: the registry hears the press first, and the door opens.</para>
        /// </summary>
        /// <returns>True if a move started or a transition happened.</returns>
        public bool BeginInteract()
        {
            if (IsBoardingMove) return false;          // a move in flight owns the verb until it lands

            if (Mode == ControlMode.OnFoot && WithinBoardReach() && BoardableNow() && ClimbAllowedHere())
            {
                if (BeginBoardingMove(BoardingMoveKind.Boarding)) return true;
                if (_moveRefused || HasShoreLanding()) return false;
            }

            // ⭐ ON DECK, AWAY FROM THE HELM, THE REGISTRY IS ASKED BEFORE STEP-ASHORE (the ruling above).
            // Read ONCE and used twice, because the tail must not resolve the same press a second time.
            // It changes nothing where nothing is registered in reach: the consult resolves nothing and
            // the two branches below run exactly as they always did. "Away from the helm" means THIS
            // press does not take it, which includes a cabin door inside the helm radius (2026-09-17).
            bool onDeckAwayFromTheHelm = Mode == ControlMode.OnDeck && !TakesTheHelmOnThisPress();
            // …except when she is LOOKING at a wharf ladder (LooksAtALadderAshore). Deck fixtures are
            // proximity-only (ActorNow reports no deck facing), and in a dory the ice box and the fuel
            // filler are always within reach of the thwart, so the climb could never be reached there.
            // The fixtures still answer every press that is not looking at a ladder.
            if (onDeckAwayFromTheHelm && !LooksAtALadderAshore() && TryInteractCandidate()) return true;

            // ⚠ The consult above covers BOTH routes off the deck: this move branch, and the fall-through
            // to TryInteract below when the move is switched off. Both are gated on the same two
            // predicates it is, so neither can be reached ahead of it.
            // ⭐ Read ONCE and used TWICE, exactly as onDeckAwayFromTheHelm is above — the step-ashore
            // rung and the rail rung below have to mean the same thing by it, and evaluating the
            // predicate twice is how two rungs start to disagree.
            bool stepAshoreWantsThisPress = onDeckAwayFromTheHelm && StepAshoreOnThisPress();
            if (stepAshoreWantsThisPress)
            {
                if (Mooring != null && Mooring.BerthRefused()) return true;
                if (BeginBoardingMove(BoardingMoveKind.Disembarking)) return true;
                if (_moveRefused || HasShoreLanding()) return false;
            }

            // ⭐ …AND THEN THE RAIL (2026-09-02). The 08-25 deck ladder — helm → registry → step ashore —
            // grows one rung on the end: helm → registry → step ashore → WASHBOARD. Last on purpose. At a
            // wharf the press must still put her on the planks; going over the side is what E means only
            // when there is nowhere to step and nothing to work.
            //
            // ⚠ …and it yields to a step ashore that WOULD HAPPEN — not to the mere existence of
            // planks, and not to nothing at all. Both of the other two readings shipped and both were
            // wrong, so the reasoning is written down rather than left to the condition:
            //
            //  • Gated on !CanStepAshore() (the first draft): a fisher alongside a wharf and looking at
            //    the sea had a key that did nothing whatever, and the over-the-side exit was unreachable
            //    at every berth — the one place the owner asked for it (2026-09-02).
            //  • Gated on nothing (the second): the rail took presses out from under an ALLOWED step
            //    ashore whenever the move declined to start — the A/B with the boarding move switched
            //    off — and the fisher stayed aboard at a wharf she was asking to leave.
            //
            // An allowed step ashore beats the rail; a declined one hands the press down. That is the
            // 2026-09-02 ranking's own sentence — "at a wharf the press must still put her on the
            // planks" — read as being about the FISHER, who still gets them whenever she is looking at
            // them. Turned away she has declined them, and the press means what it has meant since that
            // ruling: the rail, and then the water if she presses again still looking at it. One rule
            // for the whole deck — <b>E answers the way you are facing</b>.
            if (onDeckAwayFromTheHelm && !stepAshoreWantsThisPress && TryWashboardPress()) return true;

            if (TryInteract()) return true;

            // ...and only then, the registry (M2-39), for the modes the deck consult above did not
            // already answer. See TryInteractCandidate for why it is LAST on foot and SECOND on deck.
            if (!onDeckAwayFromTheHelm && TryInteractCandidate()) return true;

            // ⭐ THE PRESS FOUND NOTHING — and if the reason is a boat you have not repaired yet, say so
            // rather than answering with silence (P5 cozy). This is the line the screen-space hint used to
            // carry passively, moved to where this codebase already says refusals belong: earned by the
            // press, as CarriableTool's "a refusal is something the press EARNS a sentence for" puts it.
            //
            // ⚠ LAST of everything on purpose. Placed any higher it would take the press away from a clam
            // hole at your feet just because a damaged hull happens to be within board reach — and the
            // whole point of the ladder above is that the most specific answer wins.
            //
            // ⚠ AND IT STILL RETURNS FALSE. This method's return value means "a move started or a
            // transition happened" — nothing else — and SAYING something is neither. An earlier draft
            // returned true here on the reasoning that the press had been answered, which reads well and is
            // wrong: it makes a damaged hull report the verb as consumed, and BoardingMoveTests
            // .AnUnboardableHull_NeverStartsAMove is the assertion that says so. The notice is a side
            // effect of a refused press, not a transition.
            if (Mode == ControlMode.OnFoot && WithinBoardReach() && !BoardableNow())
                EventBus.Publish(new DevNotice(ControlStrings.BoatNeedsRepairs));
            // …and the same courtesy for a wall she cannot climb from the water (2026-11-13): the press
            // earns the sentence that says where to go instead. Same rules as above — last, and false.
            else if (Mode == ControlMode.OnFoot && WithinBoardReach() && !ClimbAllowedHere())
                EventBus.Publish(new DevNotice(BoardingRefusalFor(ClimbAccessFromHere())));

            return false;
        }

        // ---- the one interact VERB (M2-39) --------------------------------------------------

        /// <summary>
        /// Hand the press to the nearest/highest-priority registered <see cref="IInteractable"/>, if there
        /// is one. This is where the M2-39 seam actually meets a key.
        ///
        /// <para><b>Why the verb is consulted LAST on foot — and SECOND on deck.</b> The alternative —
        /// resolve candidates first, everywhere — is more expressive and it is what the seam should
        /// eventually become, but it can silently take the press away from boarding and from taking the
        /// helm, and those two the player cannot afford to lose. Consulting after them keeps the seam
        /// provably non-regressive where it matters: <b>every</b> boarding and every helm the switcher
        /// would have made, it still makes, on the same press, before the registry is even looked at.
        /// What the verb gets on foot is the presses that used to do nothing at all.</para>
        ///
        /// <para><b>Stepping ashore is the one that YIELDS</b> (lead-architect, 2026-08-25). On deck,
        /// away from the helm, <see cref="BeginInteract"/> asks the registry before it steps the fisher
        /// off. Consulting last there did not merely cost the odd press: <see cref="CanStepAshore"/> is
        /// true from the whole deck of a boat that is tied up or lying over bared ground, so every OnDeck
        /// fixture on a docked boat — her cabin door included — was permanently unpressable. The amended
        /// invariant, in one line: <b>boarding and the helm win over the registry; step-ashore yields to
        /// a resolving fixture.</b></para>
        ///
        /// <para><b>The cost of that choice, stated plainly.</b> On foot: standing at a registered
        /// candidate with a boardable boat inside <see cref="_boardReach"/>, E boards rather than working
        /// the candidate — step a metre off the boat and it is yours again. On deck: standing at a
        /// registered candidate while she is alongside, E works the candidate rather than stepping ashore
        /// — step a metre off the fixture and the wharf is yours again. Both are legible, and both are
        /// policy calls rather than arbitration; the correct end state is still that boarding registers as
        /// a candidate too and the resolver arbitrates it against the rest by distance, priority and
        /// FACING, which is what a facing-aware verb is for. Deferred, and still flagged for
        /// lead-architect: <see cref="InteractPriority"/> already carries the ladder that ordering would
        /// need, and the switcher's own reach/priority would be its rung.</para>
        ///
        /// <para><b>At the helm, nothing can resolve.</b> <see cref="TryInteract"/>'s default arm always
        /// returns true (E at the helm steps back onto the deck, unconditionally), so this is unreachable
        /// in <see cref="ControlMode.Aboard"/>. <see cref="InteractContext.AtHelm"/> exists in the contract
        /// so the enum stays append-only when that changes; today a candidate declaring it can never be
        /// reached and should not expect to be.</para>
        /// </summary>
        /// <remarks>
        /// <b>The player's press goes through <see cref="InteractVerb.TryPress"/></b> (owner ask
        /// 2026-11-15): with one thing in reach it is exactly <see cref="InteractVerb.TryPerform"/>; with
        /// two or more pickable actions it opens the interaction chooser, which then owns the key until a
        /// pick or a cancel. Either way the press is spent here, so the precedence above is unchanged.
        /// </remarks>
        private bool TryInteractCandidate()
            => _interactVerb && InteractVerb.TryPress(ActorNow(), _interactArcDegrees);

        /// <summary>
        /// The actor, as Core sees it: where the player is standing, which way they face, and which of the
        /// three places they are in.
        ///
        /// <para><b>Facing is reported ONLY on foot, and that is deliberate.</b> The four-way facing lives
        /// on <see cref="PlayerWalkController"/>, which is disabled while aboard — on deck the fisher is
        /// driven by <see cref="DeckWalkController"/>, which carries no facing at all. Rather than hand
        /// back a stale heading from a disabled component (which would make deck candidates unreachable
        /// from whichever direction the fisher happened to be facing when she boarded), we report
        /// <see cref="Vector2.zero"/> — the contract's "unknown", under which the arc test is skipped and
        /// every direction is forward. Deck candidates therefore behave as proximity-only until the deck
        /// walker grows a facing; that is honest, and it fails open rather than closed.</para>
        /// </summary>
        private InteractActor ActorNow()
        {
            Transform p = Player;
            Vector2 pos = p != null ? (Vector2)p.position : Vector2.zero;
            Vector2 facing = _playerWalk != null && Mode == ControlMode.OnFoot
                ? PlayerWalkController.FacingUnitVector(_playerWalk.CurrentFacing)
                : Vector2.zero;
            return InteractActor.For(pos, facing, Mode);
        }

        private DockLineHands _dockLines;

        private bool WorkTheDockLines(bool pressed)
        {
            if (Player == null) return false;
            if (_dockLines == null && !Player.TryGetComponent(out _dockLines))
                _dockLines = Player.gameObject.AddComponent<DockLineHands>();
            return _dockLines.Tick(IsBoardingMove ? ControlMode.Driving : Mode, _boatController, Mooring, DeckWalk,
                                   pressed, Time.deltaTime);
        }

        // ---- rope: hold / root (the mooring mechanic — the owner's refinement) --------------

        /// <summary>
        /// True when the on-foot player may hold/root the rope right now: on foot, the boat has a mooring,
        /// it's actually moored (held or rooted), and the player stands within <see cref="_moorReach"/> of
        /// it. (Aboard — deck or helm — the rope is stowed; boarding stows it.)
        /// </summary>
        public bool CanToggleMooring()
            => Mode == ControlMode.OnFoot
               && Mooring != null && Mooring.IsMoored
               && Player != null && Boat != null
               && ReachToLine() <= _moorReach;

        // Letting go counts to her nearest side: from the usual landing a wide hull's middle is out of reach.
        // Taking the line up again counts to her middle, which is what the painter's length holds him to.
        private float ReachToLine() => Mooring.IsHeld
            ? ReachToHull()
            : Vector2.Distance(PlanFoot(Player.position), (Vector2)Boat.position + BerthPlanSide);

        /// <summary>
        /// Toggle HOLD ⇄ ROOT the rope (the root key). Held → root the line at the player's feet (the boat
        /// tethers to that fixed spot; the player is free to roam); Rooted → take the line back in hand (the
        /// boat follows the player again). No-op unless <see cref="CanToggleMooring"/>. Returns true if it
        /// toggled.
        /// </summary>
        public bool ToggleMooring()
        {
            if (!CanToggleMooring()) return false;
            Mooring.ToggleRoot(Player.position, Player);   // root at the player's feet, or take back in hand
            return true;
        }

        /// <summary>
        /// <b>Declare which hull the player is piloting</b> — the Player-lane half of the helm-ownership
        /// seam (<see cref="HelmSlot"/>). At the helm it is this switcher's boat; in every other mode it
        /// is nobody, because on foot, on the deck and in a truck the player is not steering a hull.
        ///
        /// <para>This is what replaced last-writer-wins. Relays register themselves against their own
        /// hull as they enable — the arrival skipper's, the ambient fleet's, a boat for sale — and the
        /// slot goes to the one named here, in whatever order they woke up. Nothing named ⇒ no helm
        /// drawn, which is the right picture for a passenger.</para>
        ///
        /// <para>⚠ Called from the <see cref="Mode"/> setter, so it must stay cheap and must not
        /// re-enter the state machine. It is one identity write into Core.</para>
        /// </summary>
        private void PublishBoatOwnership()
        {
            // The HELM: only while she is actually steering.
            //
            // ⚠ THE ROWED HULL IS NO LONGER AN EXCEPTION HERE. The paragraph below this pair used to
            // say "a rowed dory has no helm at all", and on 2026-09-09 the owner overturned exactly that:
            // she sits at the dory's after thwart on E and ROWS ONLY FROM IT. The thwart is published as
            // STATIONS[id=helm] in her sidecar and imported onto BoatDeckDef.HelmStationLocalMeters, so
            // this write is now load-bearing on a rowed boat too — DevBoatInput.RowingStationManned reads
            // the slot to decide whether an oar may move at all, and this method is its ONLY writer.
            GameServices.Helm.SetPilotedHull(_mode == ControlMode.Aboard ? _boatController : null);

            // The BOAT: at the helm or on her deck. Wider on purpose — her anchor still answers to the
            // player from the deck, and stepping back from the wheel gives up the wheel, not the boat.
            GameServices.Helm.SetPlayersBoat(
                _mode == ControlMode.Aboard || _mode == ControlMode.OnDeck ? _boatController : null);
            PublishBoatAtHand();
        }

        // Her helm's pictures take a moment to load, so she is named as soon as he comes near her on foot, and
        // he finds it there at the wheel. One distance a frame, no garbage.
        private void PublishBoatAtHand()
        {
            HelmSlot slot = GameServices.Helm;
            bool already = slot.BoatAtHand != null && ReferenceEquals(slot.BoatAtHand, _boatController);
            slot.SetBoatAtHand(NearHisBoat(already) ? _boatController : null);
        }

        private bool NearHisBoat(bool already)
        {
            GameConfig cfg = GameServices.Config;
            if (cfg == null || _mode != ControlMode.OnFoot || _carriedAboard) return false;
            if (Player == null || Boat == null || _boatController == null || !Boat.gameObject.activeInHierarchy)
                return false;
            float reach = already ? Mathf.Max(cfg.HelmReadyMetres, cfg.HelmLetGoMetres) : cfg.HelmReadyMetres;
            return GroundDistanceToHull() <= reach;
        }

        // ---- transitions --------------------------------------------------------------------

        /// <summary>OnFoot → OnDeck: step aboard onto the DECK (owner's Build-5 model — boarding never
        /// takes the helm). The player stays visible and walks the deck; the boat stays un-driven (its
        /// controller/input off) and rocks/drifts under them; the rope is stowed while anyone's aboard.</summary>
        private void BoardDeck() => BoardDeckAt(null);

        /// <summary>He slept aboard, and a game was loaded: he stands on her deck where she lies, with no walk to
        /// her and no word. False when there is nobody or nothing to stand on, or he is not on foot.</summary>
        public bool WakeAboard()
        {
            if (Player == null || Boat == null || !Boat.gameObject.activeInHierarchy || Mode != ControlMode.OnFoot) return false;
            BoardDeck();
            return true;
        }

        private void BoardDeckFromShore()
        {
            if (Player != null && Boat != null && BoardingLadders.TryFindNearestNow(
                    Player.position, GameServices.LadderBoarding.LadderReachMetres, out IBoardingLadder ladder))
            {
                var deck = DeckWalk;
                if (deck != null) deck.Bind(Boat);
                Vector3 foot = LadderFootWorld(ladder, BoatDeckElevationNow(), IsoGround.CameraElevationDegrees);
                // The deck root excludes the tide ride and mesh heave applied by its presenter.
                BoardDeckAt(foot - Boat.position - HullRideOffsetNow());
                return;
            }
            BoardDeck();
        }

        private void BoardDeckAt(Vector2? ladderLanding, Vector3? sole = null)
        {
            if (Mooring != null) Mooring.Stow();                     // the rope's stowed while you're aboard
            if (_boatController != null) _boatController.enabled = false;   // nobody at the helm yet
            if (_boatInput != null) _boatInput.enabled = false;

            ApplyPlayerFor(ControlMode.OnDeck);
            if (ladderLanding.HasValue)
            {
                var deck = DeckWalk;
                if (Player != null && Boat != null && deck != null)
                {
                    if (!sole.HasValue || !deck.StandOnTheFloorNearest(sole.Value))
                        deck.SnapToFloorAtHeight(ladderLanding.Value, BoardSpotHeightMeters);
                }
                else SnapPlayerToDeck(ladderLanding.Value);
            }
            else SnapPlayerToTheBoardSpot();
            Mode = ControlMode.OnDeck;

            // Camera: retarget stays on the (visible, deck-walking) player at the on-foot framing —
            // the boat framing arrives only when the helm is taken (ActiveBoatChanged there).
            EventBus.Publish(new ControlModeChanged(ControlMode.OnDeck));
        }

        /// <summary>OnDeck → Aboard: take the HELM station. The player is seated exactly ON the helm spot
        /// and DRAWN there in the hull's own piloting stance (the deck rider) rather than hidden; steering
        /// input goes live.</summary>
        private void TakeHelm()
        {
            // Stand ON the helm, not merely within reach of it. E fires anywhere inside _helmRadius, so a
            // figure left where the player happened to be standing would be drawn up to that far off the
            // tiller — visible slop the hidden sprite used to conceal. Seated BEFORE the mode applies, so
            // the rider's first frame already has them in place.
            SnapPlayerToTheHelm();
            ApplyPlayerFor(ControlMode.Aboard);
            if (_boatController != null) _boatController.enabled = true;
            if (_boatInput != null) _boatInput.enabled = true;
            Mode = ControlMode.Aboard;

            // Camera: zoom to the boat's framing (#17 ActiveBoatChanged) + retarget to it (ControlModeChanged).
            BoatHullDef hull = _boatController != null ? _boatController.Hull : null;
            float height = hull != null ? hull.CameraWorldHeightMeters : 14f;
            float hullLength = hull != null ? hull.LengthMeters : 0f;   // the camera floors the framing by it (§9.8)
            string id = hull != null ? hull.Id : null;
            EventBus.Publish(new ActiveBoatChanged(id, height, hullLength));
            EventBus.Publish(new ControlModeChanged(ControlMode.Aboard));
        }

        /// <summary>Aboard → OnDeck: step back from the helm onto the deck. Steering goes dead and the
        /// boat is brought to rest (throttle dropped — nobody's at the tiller); the player reappears at
        /// the helm spot and can walk the deck / work the gear / step ashore. She has not moved, so the
        /// bow she was carrying settles on her own lag rather than snapping level (boats §2.7.3).</summary>
        private void LeaveHelm()
        {
            if (_boatController != null) { _boatController.enabled = false; _boatController.Stop(levelAtOnce: false); }
            if (_boatInput != null) _boatInput.enabled = false;

            ApplyPlayerFor(ControlMode.OnDeck);
            SnapPlayerToTheHelm();                                   // you step back from the tiller
            // A wheel that stands in the wheelhouse leaves her standing in the wheelhouse, and she may
            // have come to it without the door: taken from the cockpit, or a hull swapped on under her
            // while she steered (the fleet audit's R2, 2026-11-13). Her cabin is told, so the house opens
            // around her as it does when she walks in. Only here, on the way OFF the wheel: while she
            // steers, what the house shows is the cutaway's own call (the wheel's room, owner 2026-11-14,
            // or nothing with that switch off) and nobody is counted inside.
            var deck = DeckWalk;
            if (deck != null && Player != null && Boat != null) deck.EnterTheRoomSheStandsIn();
            // The key that was steering is still under her hand: it walks her, and no stair takes her on it.
            if (deck != null) deck.StepBackFromTheWheel();
            Mode = ControlMode.OnDeck;
            EventBus.Publish(new ControlModeChanged(ControlMode.OnDeck));
        }

        /// <summary>OnDeck → OnFoot: step ashore (the same standable-step-off rules as ever, now sourced
        /// from the deck state).</summary>
        private void Disembark()
        {
            // Drop the helm. The player steps off onto land and HOLDS the rope (the boat is tethered to the
            // player's hand and trails them on the leash). Press the root key to drop the line to the ground
            // (the boat tethers there; the player roams free). The boat always drifts on wind+tide on its
            // current tether (held or rooted) via the firm/slack rope physics.
            if (_boatController != null) _boatController.enabled = false;
            if (_boatInput != null) _boatInput.enabled = false;

            // Place the on-foot player: a tidy landing on the dock planks when disembarking at the dock,
            // otherwise step off right where the boat is (onto the nearby land/flats) so disembark-on-land
            // doesn't teleport you back to a far dock. Null-safe (tests / no disembark point wired), and
            // the same rule the boarding move arcs to — one source, so the landing can't pop.
            if (!_finishAtCurrentPosition && Player != null && TryDisembarkLanding(out Vector3 landing))
                Player.position = landing;

            ApplyPlayerFor(ControlMode.OnFoot);
            Mode = ControlMode.OnFoot;

            // HOLD the rope (the owner's refinement): on disembark the player takes the line in hand, so the
            // boat is tethered to the player and follows on the leash. If the boat has no mooring component
            // the mechanic self-disables and we fall back to a bare stop (still parks).
            if (Mooring != null && Player != null) Mooring.Hold(Player);
            else if (_boatController != null) _boatController.Stop();

            // Camera: retarget to the player + reframe to the on-foot view (CameraFollow owns the value).
            EventBus.Publish(new ControlModeChanged(ControlMode.OnFoot));
        }

        /// <summary>Where stepping ashore PUTS you — the tidy landing on the dock planks when the boat is
        /// in the dock zone and a disembark point is wired, otherwise straight off the boat onto the land
        /// she is sitting over. Factored out because the boarding move has to arc the fisher to the very
        /// spot <see cref="Disembark"/> will place them at, and a second copy of this rule would put a pop
        /// at the end of every landing the moment the two drifted.</summary>
        /// <returns>False when there is nowhere to place them (no dock point AND no boat) — the same case
        /// in which <see cref="Disembark"/> leaves the player exactly where they stand.</returns>
        private bool TryDisembarkLanding(out Vector3 world)
        {
            if (TryShoreLanding(out world)) return true;
            if (Boat != null) { world = Boat.position; return true; }
            world = Player != null ? Player.position : Vector3.zero;
            return false;
        }

        /// <summary>
        /// The step-off that names a PLACE ASHORE — the authored dock landing, else the planks the probe
        /// found alongside her. Split out of <see cref="TryDisembarkLanding"/> (2026-09-07) because the
        /// FACING rule needs exactly these two and not the third: <see cref="OnLand"/> puts the whole hull
        /// over bared ground, and the landing it falls back to is the BOAT'S OWN ORIGIN — a bearing that
        /// points inboard, so facing it would mean turning away from the beach to step onto it.
        ///
        /// <para>False therefore means "there is no wharf to look at", which is a true statement about a
        /// boat aground on a flat and not a refusal. <see cref="TryDisembarkLanding"/> keeps its old
        /// answer by calling this first and falling through, so the place she LANDS is unchanged in every
        /// case.</para>
        /// </summary>
        private bool TryShoreLanding(out Vector3 world)
        {
            if (InDockZone() && _disembarkPoint != null) { world = InsideTheDrawnEdge(_disembarkPoint.position); return true; }
            // ⭐ The planks she is lying against, when there is no authored landing for this berth
            // (2026-09-03). Last on purpose: where a region HAS authored a disembark point, that tidy
            // spot stays the answer — a probed point is a fallback for berths nobody hand-placed one at,
            // not a replacement for one somebody did.
            if (LadderAlongside(out Vector3 top)) { world = InsideTheDrawnEdge(top); return true; }
            if (PlanksWithinReach(out Vector3 planks)) { world = InsideTheDrawnEdge(planks); return true; }
            world = Vector3.zero;
            return false;
        }

        // The last answer stands while the step-off it was found for has hardly moved: a boat stirring at her
        // berth neither searches every frame nor shifts his landing under him in the middle of a step.
        private const float LandingKeptMetres = 0.3f;
        private const float LandingStepMetres = 0.1f;

        /// <summary>
        /// The top of the wharf ladder she lies at: the way up from her at a wall, wherever along it she lies, and
        /// before a gangway or a float that passes her side. A wall drawn above its plan keeps her off it by as
        /// much as it is drawn high, so the reach there is that much longer.
        /// </summary>
        private bool LadderAlongside(out Vector3 top)
        {
            top = Vector3.zero;
            if (Boat == null || BoardingLadders.Count == 0) return false;
            Vector2 planSide = BerthPlanSide, near = (Vector2)Boat.position + planSide;
            if (!BoardingLadders.TryFindNearestNow(near, float.MaxValue, out IBoardingLadder ladder)) return false;
            float face = ladder.FaceHeadingDegrees * Mathf.Deg2Rad;
            Vector2 on = ladder.WorldPosition - new Vector2(Mathf.Sin(face), Mathf.Cos(face)) * LandingKeptMetres;
            float reach = StepAshoreReachMetres;
            if (StandableSurfaces.TryGetDeckElevationNow(on, out _)) reach += StandableSurfaces.DrawnLiftNow(on);
            if (Vector2.Distance(ladder.WorldPosition, NearestPointOnHull(ladder.WorldPosition, planSide)) > reach) return false;
            if (GameServices.Environment != null && ladder.TopElevationMeters < GameServices.Environment.WaterLevelAt(
                    GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0)) return false;
            top = on;
            return true;
        }
        private const int LandingBearings = 16, EdgeBearings = 8;
        private Vector2 _landingAsked = new Vector2(float.NaN, float.NaN), _landingFound;

        /// <summary>
        /// The nearest spot to a step-off where he is SEEN on the wharf's top: deck drawn under his boots and for
        /// <see cref="GameConfig.StepAshoreInsideEdgeMetres"/> round them, and nothing solid standing there. A
        /// step-off that is already such a spot, one that is on no deck, and one with no such spot in reach all
        /// stand as they are.
        /// </summary>
        private Vector3 InsideTheDrawnEdge(Vector3 stepOff)
        {
            Vector2 asked = stepOff;
            if (!StandableSurfaces.TryGetDeckElevationNow(asked, out float deck)) return stepOff;
            if ((asked - _landingAsked).sqrMagnitude <= LandingKeptMetres * LandingKeptMetres
                && StandsClearOnTop(_landingFound, deck))
                return new Vector3(_landingFound.x, _landingFound.y, stepOff.z);

            Vector2 found = asked;
            bool any = StandsClearOnTop(asked, deck);
            float farthest = StandableSurfaces.DrawnLiftNow(asked) + StepAshoreReachMetres;
            for (float away = LandingStepMetres; !any && away <= farthest; away += LandingStepMetres)
                for (int i = 0; !any && i < LandingBearings; i++)
                {
                    float bearing = i * 2f * Mathf.PI / LandingBearings;
                    found = asked + new Vector2(Mathf.Sin(bearing), Mathf.Cos(bearing)) * away;
                    any = StandsClearOnTop(found, deck);
                }
            if (!any) return stepOff;
            _landingAsked = asked;
            _landingFound = found;
            return new Vector3(found.x, found.y, stepOff.z);
        }

        private bool StandsClearOnTop(Vector2 at, float deck)
        {
            if (!OnThisFloor(at, deck)) return false;
            float inside = GameServices.Config != null ? GameServices.Config.StepAshoreInsideEdgeMetres : 0.5f;
            for (int i = 0; i < EdgeBearings; i++)
            {
                float bearing = i * 2f * Mathf.PI / EdgeBearings;
                Vector2 beside = at + new Vector2(Mathf.Sin(bearing), Mathf.Cos(bearing)) * inside;
                if (!OnThisFloor(beside, deck) && !GroundMeetsTheDeck(beside, deck)) return false;
            }
            if (_playerWalk == null || !_playerWalk.TryGetComponent(out CircleCollider2D feet)) return true;
            // Neither the circle that stops him walking nor his drawn boots, which stand above it.
            Vector2 stand = FeetAt(feet, at, out float radius);
            return ClearOfSolids(stand, radius) && ClearOfSolids(at, radius);
        }

        private bool ClearOfSolids(Vector2 at, float radius)
        {
            Physics2D.OverlapCircle(at, radius, new ContactFilter2D { useTriggers = false }, _stepOffSolids);
            foreach (var solid in _stepOffSolids)
                if (solid != null && !solid.transform.IsChildOf(_playerWalk.transform)
                    && (Boat == null || !solid.transform.IsChildOf(Boat))) return false;
            return true;
        }

        private static bool OnThisFloor(Vector2 at, float deck)
            => StandableSurfaces.IsDrawnUnderfootNow(at) && StandableSurfaces.TryGetDeckElevationNow(at, out float here)
               && Mathf.Abs(here - deck) <= GroundMeetsDeckMetres;

        // The landward side of a wharf is no edge: the ground runs level into it.
        private const float GroundMeetsDeckMetres = 0.3f;
        private static bool GroundMeetsTheDeck(Vector2 at, float deck)
            => !StandableSurfaces.TryGetDeckElevationNow(at, out _) && GameServices.TidalTerrain != null
               && GameServices.TidalTerrain.ElevationAt(at) >= deck - GroundMeetsDeckMetres;

        // ---- driving a road vehicle (ADR 0035 — the third station, on land) ------------------
        //
        // WHAT IT IS. The land twin of the helm: you walk to a machine's driver's door, work the ONE
        // interact verb, and you are behind her wheel with the camera on her. Getting out puts you down at
        // that same door. It is a third state beside AtHelm rather than a reuse of it, because everything
        // that reads Aboard means "piloting a BOAT" — the water framing, the propulsion audio, the fleet's
        // reframe-on-grant — and a truck answering yes to those would be wrong in every one.
        //
        // HOW IT IS ENTERED, AND WHY NOT BY A KEY. The dev-key ledger is spent A–Z (see InteractVerb), so
        // the door is an IInteractable registration in the Vehicles lane and the press reaches it through
        // the resolver like any other candidate. That door publishes DriveSeatRequested; this subscribes.
        // Neither lane names the other (rule 4) and the whole path is inert with nothing registered.
        //
        // ⚠️ THE DRIVER IS NOT PARENTED TO THE TRUCK, and that is the one place this deliberately differs
        // from the deck. Riding a boat is done by parenting, which is exact and free — but a Unity child is
        // DESTROYED WITH ITS PARENT, and unlike a hull, a vehicle is a thing regions despawn. Parenting
        // would mean a truck deleted under the player took the player with her, and there would be nobody
        // left to hand control back to. So the driver is SEATED at her root each LateUpdate instead. The
        // cost is that the seat is written after physics rather than by the transform hierarchy; the camera
        // absorbs it completely, because it exponentially smooths toward its target and is always trailing
        // it by design.
        //
        // WHAT THE MODE DOES NOT DO. It connects input and camera. It does not re-implement motion: the
        // throttle, the brake and the wheel go straight to VehicleController, the yaw and the drawn wheel
        // angles are solved from that ONE steer number by VehicleSteeringMath (ADR 0035 §5), and staying
        // out of the water is the vehicle's own grounding gate. There is deliberately no second steering
        // path here — the picture and the physics agreeing is the whole design.

        private IDriveSeat _seat;

        /// <summary>The machine being driven, or null. For tests, tooling, and anything that needs to ask
        /// what the player is sitting in.</summary>
        public IDriveSeat DrivenSeat => _seat;

        /// <summary>The source the wheel is read from — the keyboard until something else is configured.
        /// Made lazily, so a switcher that never drives never touches the input system for it.</summary>
        public IDriveInputSource DriveInputSource
        {
            get
            {
                if (_driveInput == null) _driveInput = new DeviceDriveInputSource(SeatSpeed);
                return _driveInput;
            }
        }

        /// <summary>Hand the wheel a different source — a scripted driver, tooling, a future device. Null
        /// restores the keyboard. Takes effect on the next frame's read: nothing already handed to the
        /// seat is recalled, and a source swapped mid-drive simply answers the next frame.</summary>
        public void ConfigureDriveInput(IDriveInputSource source) => _driveInput = source;

        /// <summary>
        /// Is the seat REALLY there? Three tests, because a drive seat can be absent in three different
        /// ways and only one of them is plain null.
        ///
        /// <para><b>The middle one is the trap.</b> <see cref="IDriveSeat"/> is implemented by a
        /// MonoBehaviour, but the reference here is INTERFACE-typed — so <c>==</c> is plain reference
        /// equality and does NOT see Unity's fake-null. A destroyed truck therefore reads as a perfectly
        /// live seat right up until the next dereference throws <c>MissingReferenceException</c>. This is
        /// the same defect <c>GameServices.PlayerTransform</c> exists to close, and the drive mode reaches
        /// it the moment anything despawns a vehicle mid-drive — a region hop, a dev picker, a test.</para>
        /// </summary>
        private bool SeatAlive => _seat != null && _seat.IsAlive && _seat.Root != null;

        /// <summary>
        /// <b>Take the wheel.</b> Returns false — leaving the player exactly as they were — for every "no"
        /// there is, because this is reached from a published request and a request is not a permission.
        ///
        /// <para>The gates: the mode switched off, a player who is not on their feet (you get into a truck
        /// from the ground, not off a boat's deck), a boarding move already in flight, a modal dialogue
        /// holding the interact key, a seat that has died between the press and here, a machine that is
        /// not drivable (scenery, or a def with no usable mesh), and a wheel somebody else already has
        /// (<see cref="DriveSeats"/> — a truck on a scheduled trip is her driver's for the whole of it,
        /// walk to the door included). <see cref="InteractionGate"/> is re-read
        /// even though <see cref="InteractVerb.TryPerform"/> has already refused a blocked press — this is
        /// public and tests drive it directly, and a gate that only holds on one of two paths is not a
        /// gate.</para>
        /// </summary>
        public bool TryEnterDriving(IDriveSeat seat)
        {
            if (!_driveMode) return false;
            if (Mode != ControlMode.OnFoot) return false;
            if (IsBoardingMove) return false;
            if (InteractionGate.IsBlocked) return false;
            if (seat == null || !seat.IsAlive || seat.Root == null) return false;
            if (!seat.IsDrivable) return false;
            // Somebody else's wheel. VehicleDoor already refuses to be OFFERED while a scheduled trip
            // holds her (IsAvailable), but this is public and tests drive it directly — and a gate that
            // only holds on one of two paths is not a gate.
            if (DriveSeats.IsOccupied(seat)) return false;

            _seat = seat;
            seat.TakeControls();

            // Seated BEFORE the mode applies, exactly as TakeHelm seats the pilot before the rider's first
            // frame: the camera retargets on the signal below, and a frame spent at the player's old spot
            // on the gravel would read as the view snapping across the park.
            ApplyPlayerFor(ControlMode.Driving);
            RideVehicle();
            Mode = ControlMode.Driving;

            // Framing first, then the mode — the order TakeHelm publishes in, and for its reason: the
            // camera stores the framing on the first signal and commits it on the second, so a mode that
            // arrived first would commit the previous framing for a frame.
            EventBus.Publish(new ActiveVehicleChanged(seat.VehicleId, seat.CameraWorldHeightMeters, seat));
            EventBus.Publish(new ControlModeChanged(ControlMode.Driving));
            return true;
        }

        /// <summary>
        /// <b>Get out</b>, at her door — the mirror of <see cref="TryEnterDriving"/>, and deliberately
        /// symmetric with it: the same point that decided you could get in is the point you are set down
        /// on, read live off the machine wherever she has been driven to.
        ///
        /// <para>⭐ <b>On a machine you sit ASTRIDE, "her door" is the side you are over</b> — see
        /// <see cref="DriveSeatSides.NearestDoor"/>. A cab has one and gets it back unchanged; a saddle
        /// has two, 1.96–2.38 m apart, and being set down on the far one would put the rider through the
        /// machine she just stepped off.</para>
        ///
        /// <para><b>Where the player lands, and why it is safe.</b> The door reach point is measured art
        /// (<c>VehicleMeshDef.DriveDoorLocal</c>), derived by the art side to stand outside the door leaf's
        /// swept disc — and on the Dually it is 1.75 m off her centreline against a 1.24 m half-width over
        /// the flares and a 1.22 m swept tyre corner at full lock, so it is outside the body AND outside
        /// the turning circle. Stepping out into the ground she is about to drive over would be the one
        /// placement bug that hurts.</para>
        ///
        /// <para><b>Which way they end up looking</b> is the outward bearing from her centre to that door,
        /// taken as a GROUND bearing (ADR 0034) — so the fisher steps out looking away from the truck, and
        /// the facing the interact resolver is handed for the next press is the one they are actually
        /// standing in.</para>
        ///
        /// <para>A seat that has died under the player is handled too: they are put down where they are
        /// rather than at a door that no longer exists. See <see cref="AbandonDriving"/> for the path that
        /// notices.</para>
        /// </summary>
        public bool LeaveDriving()
        {
            if (Mode != ControlMode.Driving) return false;

            IDriveSeat seat = _seat;
            bool alive = SeatAlive;

            // ⭐⭐ THE SIDE SHE IS OVER, on a machine that has two. A cab has one door and
            // DriveSeatSides.NearestDoor hands it straight back, so every truck in the fleet and the Otter
            // land exactly where they always did. A machine you sit ASTRIDE publishes both sides, and
            // stepping off one you never got on from — the enduro's is 1.96 m across her — would put the
            // rider through the machine. The rider's own position is the input, which after a ride is the
            // saddle: ties therefore go to the art's preferred side (the enduro's stand is there).
            Vector2 rider = Player != null ? (Vector2)Player.position
                                           : (alive ? (Vector2)seat.Root.position : Vector2.zero);

            // All read BEFORE the controls are given up and before the seat is forgotten.
            Vector2 door = alive ? DriveSeatSides.NearestDoor(seat, rider) : rider;

            // Beside a wall she steps off the other way. Asked only of a machine with two ways off: a cab
            // has the one door, and refusing it would shut the driver in.
            if (alive && seat.HasAltDoor && !HasRoomToStepOff(seat, door))
            {
                door = DriveSeatSides.OtherDoor(seat, rider);
                if (!HasRoomToStepOff(seat, door))
                {
                    EventBus.Publish(new DevNotice(NoticeNoRoomToStepOff));
                    return false;                 // still riding, and nothing given up
                }
            }

            Vector3 landing = alive ? (Vector3)door
                                    : (Player != null ? Player.position : Vector3.zero);
            Vector2 outward = alive
                ? door - (Vector2)seat.Root.position
                : Vector2.zero;

            // ⭐ THE DOOR OPENS ONTO SOMEWHERE A PERSON CAN BE. Without this, E mid-crossing sets the
            // fisher down on open water: the amphibian swims by design, so her door can be over boat-only
            // depth, and the walk model has no story for a person out there (its own soft wall exists to
            // keep them out of it). The refusal is a DEPTH FACT, not a lock — it names the reason, it
            // clears the moment she is driven into the shallows, and the machine the player is already
            // sitting in is the way out. Wade and the slow-swim band are both admitted: being waist-deep
            // is a bad place to be, and the model answers that with the crawl, not with a closed door.
            //
            // ⚠️ Only on the ALIVE path. A seat that died under the player has no door to read and no
            // machine left to drive off in — refusing there would seal them inside a vehicle that no
            // longer exists, which is the one failure worse than a wet landing. See AbandonDriving.
            if (alive && !TidalExposure.IsOnFootTraversable(ExitBandAt(landing)))
            {
                EventBus.Publish(new DevNotice(NoticeTooDeepToStepOut));
                return false;                     // still Driving — nothing has been given up yet
            }

            if (alive) seat.ReleaseControls();
            _seat = null;

            ApplyPlayerFor(ControlMode.OnFoot);
            if (Player != null)
            {
                landing.z = Player.position.z;   // depth is the rig's, never a door's
                Player.position = landing;
            }
            FacePlayerOutward(outward);
            Mode = ControlMode.OnFoot;

            // No ActiveVehicleChanged on the way out, matching the helm: the camera keeps the last framing
            // it was given and the MODE signal is what moves it back to the on-foot step.
            EventBus.Publish(new ControlModeChanged(ControlMode.OnFoot));
            return true;
        }

        /// <summary>
        /// Can the rider stand at <paramref name="door"/>, and get there from the saddle? The spot must be clear
        /// of every solid a walker cannot walk through, and so must the way to it: a machine left along a yard
        /// fence has open ground on the far side of the pickets, and stepping off must not carry anyone through
        /// them. Measured with the walker's own footprint, which is switched off while she rides but keeps its
        /// size. No footprint, no rule.
        /// </summary>
        private bool HasRoomToStepOff(IDriveSeat seat, Vector2 door)
        {
            if (_playerWalk == null || !_playerWalk.TryGetComponent(out CircleCollider2D feet)) return true;

            Vector2 stand = FeetAt(feet, door, out float radius);
            var solids = new ContactFilter2D { useTriggers = false };

            Physics2D.OverlapCircle(stand, radius, solids, _stepOffSolids);
            if (_stepOffSolids.Exists(c => InTheWay(c, seat))) return false;

            // The way there is a line from the machine's middle, which no wall can reach while she is driven.
            // A solid that line STARTS in was put down on her, and is not between her and the ground.
            Physics2D.Linecast(seat.Root.position, stand, solids, _stepOffHits);
            return !_stepOffHits.Exists(h => h.distance > 0f && InTheWay(h.collider, seat));
        }

        // Where her feet would be, not the middle of her.
        private static Vector2 FeetAt(CircleCollider2D feet, Vector2 at, out float radius)
        {
            Vector3 scale = feet.transform.lossyScale;
            radius = feet.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y))
                     - Physics2D.defaultContactOffset;     // touching a wall is standing beside it
            return at + Vector2.Scale(feet.offset, scale);
        }

        private readonly List<Collider2D> _stepOffSolids = new List<Collider2D>();
        private readonly List<RaycastHit2D> _stepOffHits = new List<RaycastHit2D>();

        private bool InTheWay(Collider2D c, IDriveSeat seat) =>
            c != null && !c.transform.IsChildOf(seat.Root) && !c.transform.IsChildOf(_playerWalk.transform);

        /// <summary>
        /// The on-foot <see cref="DepthBand"/> at a would-be step-out point, read through the very seam
        /// <see cref="PlayerWalkController"/> walks on — <see cref="TidalWalkability.DepthNow"/>, which
        /// resolves a registered deck FIRST (so the wharf you park on is dry at every tide) and otherwise
        /// the authored ground against the deterministic water level. The thresholds come from the walk
        /// controller's own RESOLVED values rather than from a second <c>GameConfig</c> read, so the rule
        /// that decides where you may be SET DOWN and the rule that decides where you may WALK cannot be
        /// tuned apart.
        ///
        /// <para>With no walk controller wired there is nothing to classify against and nothing to be
        /// consistent with, so this reads <see cref="DepthBand.Dry"/> — the gate OFF. That is the same
        /// answer <see cref="TidalWalkability"/> gives a region with no height map or no tide service, and
        /// for the same reason: an unwired gate must never be the thing that traps the player.</para>
        /// </summary>
        private DepthBand ExitBandAt(Vector2 worldPos)
        {
            if (_playerWalk == null) return DepthBand.Dry;
            return TidalExposure.BandForDepth(TidalWalkability.DepthNow(worldPos),
                                              _playerWalk.WadeDepth, _playerWalk.SwimLimit);
        }

        /// <summary>
        /// The truck died under the driver — despawned by a region hop, a dev picker, or a test. Hand
        /// control back on the spot: there is no door left to step out of, so the player simply stands
        /// where the machine last carried them.
        ///
        /// <para>It goes through the same <see cref="ApplyPlayerFor"/> every other transition uses, so the
        /// walk controller, the physics body, the footprint collider and the sprite all come back in one
        /// place — the failure mode being avoided is a player left invisible, un-simulated and unable to
        /// walk, which is indistinguishable from a hung game.</para>
        /// </summary>
        private void AbandonDriving()
        {
            _seat = null;
            ApplyPlayerFor(ControlMode.OnFoot);
            Mode = ControlMode.OnFoot;
            EventBus.Publish(new ControlModeChanged(ControlMode.OnFoot));
        }

        /// <summary>Point the fisher along an outward world direction, as a GROUND bearing (ADR 0034 — the
        /// world XY plane is the SQUASHED ground plane, so the raw angle would be out by up to 12.6° and
        /// would bucket to the wrong cardinal near the boundaries). A zero direction leaves the facing
        /// alone, which is the honest answer when there is no direction to derive one from.</summary>
        private void FacePlayerOutward(Vector2 outward)
        {
            if (_playerWalk == null || outward.sqrMagnitude < 1e-6f) return;
            float bearing = IsoCharacterMath.GroundHeadingFor(outward, minSpeed: 0f, fallbackHeading: 0f);
            _playerWalk.Face(PlayerWalkController.FacingForGroundBearing(bearing));
        }

        /// <summary>
        /// Seat the driver on the machine. Position only — she is hidden in the cab, so this is about where
        /// the CAMERA is looking, not about a figure anyone can see. Her root is the right anchor: it is the
        /// ground-centre of her body footprint, which is what the view should be centred on.
        /// </summary>
        private void RideVehicle()
        {
            if (Player == null || !SeatAlive) return;
            Vector3 seat = _seat.Root.position;
            seat.z = Player.position.z;
            Player.position = seat;
        }

        /// <summary>
        /// Hand the driver's demand to the machine — the whole of what "driving" means here. The move axis
        /// becomes throttle and steer; nothing is interpreted, scaled or smoothed on the way, because the
        /// wheel's own rate and its self-centring live on the vehicle (<c>VehicleController.StepSteer</c>)
        /// and a second opinion here would be a second steering path.
        ///
        /// <para>Public so a fixture can hand the seat ONE frame's demand directly. ⚠️ It does not outlive
        /// that frame: while the mode is Driving, <see cref="ReadDriveInput"/> overwrites it every Update
        /// with whatever <see cref="DriveInputSource"/> answers — a released key IS a zero. Anything that
        /// must hold a throttle across frames is a SOURCE (<see cref="HeldDriveInput"/>, handed in through
        /// <see cref="ConfigureDriveInput"/>), never a caller of this.</para>
        /// </summary>
        public void DriveInput(float throttle, float steer, bool brake)
        {
            if (Mode != ControlMode.Driving || !SeatAlive) return;
            _seat.SetDriveInput(throttle, steer, brake);
        }

        /// <summary>Drop the driver's demand and let her brake to rest — what a pause, a modal dialogue or
        /// a lost seat leaves behind. Idempotent, and safe with no seat at all.</summary>
        private void ReleaseDriveInput()
        {
            if (SeatAlive) _seat.ReleaseControls();
        }

        /// <summary>
        /// The frame's read of the wheel — asked of <see cref="DriveInputSource"/> and handed straight to
        /// the seat. The keyboard mapping that used to live here (W/S throttle, A/D wheel, Space brake,
        /// LEFT is +1) is <see cref="KeyboardDriveInputSource"/> now, byte for byte; what this keeps is
        /// the ONE place per frame the demand crosses from a device to a machine.
        ///
        /// <para>⚠️ It runs every frame the mode is Driving, and a source answering "nothing held" lands
        /// <c>DriveInput(0, 0, false)</c> — so a demand written by a caller of <see cref="DriveInput"/>
        /// lasts exactly until this read. That is the keyboard's honest behaviour (a released key IS a
        /// zero), and it is why anything that must hold a throttle across frames is a SOURCE rather than
        /// a caller. A headless fixture that set full throttle and measured 0.00 m over thirty seconds
        /// of physics was this read doing its job against the wrong kind of caller.</para>
        /// </summary>
        private void ReadDriveInput()
        {
            DriveDemand demand = DriveInputSource.Read();
            DriveInput(demand.Throttle, demand.Steer, demand.Brake);
            // The implement lever (forks), for a seat that has one; every other machine ignores it.
            if (Mode == ControlMode.Driving && SeatAlive && _seat is IImplementSeat implement)
                implement.SetImplementInput(demand.Lift);
        }

        /// <summary>How fast the machine under him rolls, ahead positive: what tells the pad's left trigger
        /// whether it is stopping her or backing her up.</summary>
        private float SeatSpeed() => SeatAlive && _seat is IDriveReadout seat ? seat.Reading.SpeedMetersPerSecond : 0f;

        /// <summary>The door was worked (Core handoff — see <see cref="DriveSeatRequested"/>). A request,
        /// not a permission: every gate is re-read in <see cref="TryEnterDriving"/>.</summary>
        private void OnDriveSeatRequested(DriveSeatRequested e) => TryEnterDriving(e.Seat);
        private void OnDriveSeatLeaveRequested(DriveSeatLeaveRequested e) => LeaveDriving();

        /// <summary>Somebody has taken her aboard, or handed her back — see <see cref="_carriedAboard"/>.
        /// One field, one assignment: the whole of the fix is that this component is now IN the
        /// conversation the arrival was already having with the camera.</summary>
        private void OnCarriedAboardChanged(CarriedAboardChanged e) => _carriedAboard = e.Carried;

        // ---- over the side (the owner's two-press exit, 2026-09-02) ---------------------------

        /// <summary>
        /// ⭐ True while she is out on the RAIL rather than in the boat — a place on the deck, not a
        /// <see cref="ControlMode"/>. She is still <see cref="ControlMode.OnDeck"/>; what has changed is
        /// where she is standing and what the next press means.
        /// </summary>
        public bool OnWashboard => _onWashboard;
        private bool _onWashboard;

        /// <summary>Which way is off the boat where she stands — deck frame, cached from the last
        /// successful <see cref="TryWashboardPress"/> so the popup and the press agree within a frame.</summary>
        private Vector2 _washboardOutward;

        /// <summary>
        /// ⭐ <b>The owner's two-press exit.</b> <i>"one button to get on the washboard and then it
        /// depends which way you face when you place the next button, either in the boat or in the water
        /// if facing each."</i>
        ///
        /// <para><b>Press one</b> puts her out on the rail. <b>Press two</b> reads the way she is
        /// FACING: outboard goes into the water, inboard steps her back into the boat. Ties — facing
        /// along the rail — come back inboard, because the sea here is 4 m deep and nobody should swim by
        /// accident (<see cref="OverTheSideMath"/>).</para>
        ///
        /// <para><b>⚠ On an open boat there is no first press.</b> Only the cape islander and the lobster
        /// family author washboards; the starter dory, the punt and the skiffs have none, and a derived
        /// gunwale band stands in for them (<c>GameConfig.WashboardWidthMetres</c>) so the verb works on
        /// every hull the owner can own. See the PR: whether an open boat should get the same two presses
        /// or step straight over her gunwale is a ruling, not a coin toss, and this ships the two-press
        /// form everywhere because it is the one that cannot drop somebody in the sea by surprise.</para>
        /// </summary>
        private bool TryWashboardPress()
        {
            var walk = DeckWalk;
            if (walk == null || Boat == null) return false;
            if (BelowDecksOnTheActiveHull()) return false;   // you leave a cabin by its door

            // ⭐ RAILS STOP YOU JUMPING IN (owner, 2026-11-13). On a railed or high-sided hull the rail
            // is only yours to climb at a ladder, platform or gate. Away from one the press is refused
            // before the first step — nobody is left balanced on a bulwark six metres up — and it says
            // where to go when she has somewhere to go. A hull with no point at all stays silent: there
            // is no ladder to send her to, and the deck of a tanker should not nag on every press.
            BoardingAccess overTheSide = OverTheSideAccessFromHere();
            bool mayLeaveHere = BoardingRuleMath.Allows(overTheSide);
            if (!_onWashboard && !mayLeaveHere)
            {
                if (overTheSide == BoardingAccess.FindAPoint)
                    EventBus.Publish(new DevNotice(ControlStrings.FindTheLadder));
                return false;
            }

            Vector2 here = walk.DeckLocalPosition;
            if (!walk.TryWashboardStand(Boat, here, WashboardWidthMetres,
                                        out Vector2 stand, out Vector2 outward, out bool _))
                return false;

            if (!_onWashboard)
            {
                // ⚠ Order matters: tell the WALK she is on the rail before putting her there, or the
                // tick between the two clamps her back onto the deck polygons and the press reads as
                // having done nothing.
                walk.WashboardSlowFactor = WashboardSlowFactor;
                walk.OnWashboard = true;
                walk.SnapToDeckLocal(stand);
                _onWashboard = true;
                _washboardOutward = outward;
                return true;
            }

            _washboardOutward = outward;
            // Already out on the rail but walked along it away from the ladder: the sea is refused, and
            // the press does what a tie does — brings her back inboard.
            if (FacingOutboard(outward) && mayLeaveHere) { GoOverTheSide(); return true; }

            // Inboard (and every tie): back into the boat, off the rail.
            walk.OnWashboard = false;
            walk.SnapToDeckLocal(Vector2.zero);
            _onWashboard = false;
            return true;
        }

        /// <summary>Is there a rail to step onto from here, and which way is off her there? The popup's
        /// read of the same geometry <see cref="TryWashboardPress"/> acts on — asked, never acted on.</summary>
        private bool CanReachTheWashboard(out Vector2 outward)
        {
            outward = Vector2.zero;
            var walk = DeckWalk;
            if (walk == null || Boat == null || BelowDecksOnTheActiveHull()) return false;
            return walk.TryWashboardStand(Boat, walk.DeckLocalPosition, WashboardWidthMetres,
                                          out _, out outward, out bool _);
        }

        /// <summary>
        /// Hand the washboard verb a different source for the rider's DECK BEARING — a scripted journey,
        /// a test. Null restores <see cref="DeckRiderVisual"/>'s own published facing.
        ///
        /// <para>⚠ The seam exists for the reason <see cref="ConfigureDriveInput"/>'s does: a virtual
        /// keypress is undeliverable to headless input, so the only way to ask "and what if she were
        /// facing the sea?" is to be able to say so. It is the FACING that is injectable, never the
        /// decision — <see cref="OverTheSideMath"/> still rules on it.</para>
        /// </summary>
        public void ConfigureDeckFacing(System.Func<float> deckBearingDegrees)
            => _deckFacing = deckBearingDegrees;
        private System.Func<float> _deckFacing;

        /// <summary>Is she facing off the boat? Read through the rider's own published deck bearing —
        /// the drawn facing, in the hull's frame, which is the frame the rail is in.</summary>
        private bool FacingOutboard(Vector2 outwardNormal)
        {
            float bearing;
            if (_deckFacing != null) bearing = _deckFacing();
            else
            {
                var rider = _playerWalk != null ? _playerWalk.GetComponent<DeckRiderVisual>() : null;
                if (rider == null) return false;            // no drawn facing ⇒ no decision ⇒ stay aboard
                bearing = rider.DeckBearingDegrees;
            }
            return OverTheSideMath.GoesOverTheSide(
                OverTheSideMath.FacingFromDeckBearing(bearing), outwardNormal);
        }

        /// <summary>
        /// Over she goes. Hands her to the on-foot walker at the rail plus a body's width outboard, and
        /// lets the water model say what that means: <b>no special case for swimming</b>. Over the
        /// dredged pocket she is in 4 m and swims; over a bared flat at low water she wades. One model,
        /// two outcomes, decided by the depth that is actually there.
        /// </summary>
        private void GoOverTheSide()
        {
            var walk = DeckWalk;
            _onWashboard = false;
            if (walk != null) walk.OnWashboard = false;

            if (walk != null && Player != null && Boat != null
                && walk.TryDeckFramePointWorld(
                       Boat, walk.DeckLocalPosition + _washboardOutward * OverTheSideBodyWidthMetres,
                       out Vector3 inTheWater))
                Player.position = inTheWater;

            ApplyPlayerFor(ControlMode.OnFoot);
            Mode = ControlMode.OnFoot;
            if (_boatController != null) _boatController.Stop();
            EventBus.Publish(new ControlModeChanged(ControlMode.OnFoot));
        }

        /// <summary>How far outboard of the rail she lands — one body's width, so she is in the water
        /// beside the hull rather than inside her own boat's footprint. The owner's number, like the two
        /// washboard tunables beside it: a distance you can only settle by watching somebody go in.</summary>
        private float OverTheSideBodyWidthMetres =>
            GameServices.Config != null ? GameServices.Config.OverTheSideBodyWidthMetres : 0.7f;

        /// <summary>The gunwale band's width for a hull with no authored washboards — the owner's number.</summary>
        private float WashboardWidthMetres =>
            GameServices.Config != null ? GameServices.Config.WashboardWidthMetres : 0.45f;

        /// <summary>How much the rail slows her — the owner's number.</summary>
        private float WashboardSlowFactor =>
            GameServices.Config != null ? GameServices.Config.WashboardSlowFactor : 0.5f;

        /// <summary>
        /// 🔴 <b>Is she below decks in the hull this switcher is steering?</b> Deferred from PR 1 of this
        /// arc and landed here, where the step-ashore ladder was being rewritten anyway.
        ///
        /// <para><b>⚠ Read off <c>BoatInterior.IsInside</c>, deliberately NOT off
        /// <c>CabinEntered</c>/<c>CabinLeft</c>.</b> Those signals' own contract forbids this use in as
        /// many words — <i>"Presentation only. Nothing that writes a save, moves the clock or decides
        /// where the player may stand reads this"</i> — and deciding where she may stand is exactly what
        /// the caller does. <c>BoatInterior</c> is the state; the signals are the announcement.</para>
        ///
        /// <para>Resolved lazily and re-resolved while null, because <c>BoatInteriorInstaller</c> grows
        /// the component at runtime and a null cached at wake would be sticky.</para>
        /// </summary>
        private bool BelowDecksOnTheActiveHull()
        {
            if (_boatController == null) return false;
            if (_interior == null || !ReferenceEquals(_interiorOwner, _boatController))
            {
                _interiorOwner = _boatController;
                _interior = _boatController.GetComponent<BoatInterior>();
            }
            return _interior != null && _interior.IsInside;
        }

        private BoatController _interiorOwner;
        private BoatInterior _interior;

        // ---- the boarding MOVE (the owner's ask: climb aboard, don't teleport) ----------------
        //
        // WHAT IT IS. E used to reposition you instantly; now the fisher walks to the boat's rail, steps
        // up and over it, and lands where BoardDeck() has always seated them. Stepping ashore is the same
        // move mirrored: cross the deck to the rail nearest the landing, then down onto the wharf.
        //
        // WHERE THE SIM FLIPS, AND WHY THAT END. ONCE, at the FAR end of the arc — the instant the
        // fisher's feet meet the surface they were moving to. The move never re-implements a transition:
        // it lands by calling the very BoardDeck() / Disembark() the instant path calls, behind the very
        // gates that path reads, so everything downstream of them is byte-identical. The far end is the
        // only honest choice because of what ControlMode.OnDeck MEANS to the things that read it — "the
        // fisher is standing on this deck and may work her gear" (PotDeckWorkController,
        // TrapHaulController, DevTrapInput) and "publish a deck stance" (DeckStance → the rod fight's
        // deck-angle term). Every one of those is false while the fisher is in the air, so flipping at the
        // near end would put the world into a state the picture flatly contradicts for the whole move.
        //
        // TryInteract() is deliberately NOT the thing called at the landing: E is contextual on POSITION,
        // and by the far end the fisher has moved (onto a small hull's deck, they can easily be standing
        // inside the helm's reach), so a re-dispatch would answer a different question than the one the
        // move set out to ask. A move finishes the transition it started, or none at all.
        //
        // THE ONE WINDOW THAT LEAVES, AND HOW IT IS SHUT. Stepping ashore is still OnDeck while the
        // fisher arcs down to the planks, so those three gear gates would stay live for the length of the
        // arc. The move therefore HOLDS InteractionGate for its duration — the Core seam that already
        // means "something else owns the interact key right now", and the very flag all three of them
        // already check (`_onDeck && !InteractionGate.IsBlocked`). DeckStance needs no such help: the deck
        // walk is disabled for the transit, which clears the stance, which is the truth — nobody in mid-air
        // is standing on a deck.
        //
        // PHYSICS. The fisher's real transform travels the arc; there is no separate visual to keep in
        // step, and no teleport hidden under an animation. That is safe because the transit shape parks
        // everything that could fight it (both walk controllers off, Rigidbody2D un-simulated, footprint
        // collider off, un-parented) — see ApplyPlayerFor's `inTransit`. It also earns the animation for
        // free: IsoCharacterSprite picks idle/walk/run from MEASURED transform speed, so a fisher moved at
        // walking pace draws walking, with no new clip and no new selection seam.
        //
        // THE HULL DOES NOT HOLD STILL. Every waypoint on the boat is stored as a boat-relative offset and
        // re-projected through her LIVE drawn heading and position each tick, so a rocking, turning,
        // drifting hull carries the landing spot with her. Nothing here captures a world point off the boat.

        private enum BoardingMoveKind { None = 0, Boarding, Disembarking }

        /// <summary>How this move crosses the last stretch: over the rail in one step, or down a wharf
        /// ladder because the tide has opened a gap a step cannot honestly cross.</summary>
        private enum BoardingRoute { Step = 0, Ladder }

        private BoardingMoveKind _moveKind = BoardingMoveKind.None;
        private float _moveElapsed;
        private float _moveApproachSeconds;
        // The move's one WORLD-anchored end — the shore end, whichever end of the arc that is. Boarding:
        // where the fisher stood when they pressed E (leg 1's start, and where a refused move puts them
        // back). Stepping ashore: where they will land (leg 2's finish). The other two waypoints are on
        // the boat and are stored as boat-relative offsets, because the boat does not hold still.
        private Vector3 _moveShoreWorld;
        private Vector2 _moveDeckRelative;     // where they stood ON the deck (stepping ashore: leg 1's start)
        private Vector2 _moveLadderLandingRelative; // foot held on the deck, excluding the picture's tide ride
        private Vector2 _moveRailRelative;     // the rail, as a boat-relative offset re-clamped every tick
        private bool _moveWashboards;          // does this hull carry side decks to step over?
        private bool _moveHeldGate;            // did WE raise InteractionGate? (only we may lower it)
        private bool _moveClipPlaying;         // is a move clip on the renderer right now?
        private CharacterClip _moveClipAsked;  // which clip THIS leg asked for (ask once per leg)
        private bool _moveClipAttempted;       // has the current leg already asked? (ask once)
        private CharacterClipPlayer _clipPlayer;
        private bool _clipPlayerResolved;

        // ---- the LADDER route's own state (see the ladder-boarding block below) --------------------
        private BoardingRoute _moveRoute = BoardingRoute.Step;
        private bool _moveRefused;
        private bool _finishAtCurrentPosition;
        private bool _moveMesh;
        private float _moveBakeElevation;
        private double _moveEndPhase;
        private float _moveOffSeconds;
        private bool _moveReturning;
        private Vector3 _returnFrom;
        private Vector3 _returnEnd;
        private float _returnSeconds;
        private PlayerWashboardMove _crossing;
        public WashboardCrossing.Stage? WashboardStage => _crossing.Stage;
        private IBoardingLadder _moveLadder;
        private Vector3 _moveLadderSeat;       // screen-space cap waypoint, including the rig's standoff
        private float _moveGapMetres;          // the tide gap this climb crosses (m), measured at the start
        private float _moveClimbSeconds;       // how long the rungs themselves take (gap ÷ stepZ × loop)
        private float _moveTransitionSeconds;  // the unauthored turn-around / step-off cover, each end
        private float _moveLegTwoSeconds;      // leg 2 in total: a vault, or turn + climb + step-off

        /// <summary>True while the fisher is mid-boarding — walking to the rail, over it, or down onto the
        /// wharf. The mode has NOT changed yet; it changes when they land.</summary>
        public bool IsBoardingMove => _moveKind != BoardingMoveKind.None;

        /// <summary>How far through the move, 0→1 (0 when none is running). For tests and tooling.</summary>
        public float BoardingMoveProgress
        {
            get
            {
                if (_moveKind == BoardingMoveKind.None) return 0f;
                float total = _moveApproachSeconds + Mathf.Max(0.01f, _moveLegTwoSeconds);
                return total > 1e-4f ? Mathf.Clamp01(_moveElapsed / total) : 1f;
            }
        }

        /// <summary>
        /// Start the move. Returns false — so the caller falls back to the instant transition — whenever
        /// the move cannot honestly be presented: switched off, no player or boat, or a hull the deck walk
        /// cannot place anyone on. The GATES are the caller's business and have already been read; this
        /// only decides whether the transition is played or made.
        /// </summary>
        private bool BeginBoardingMove(BoardingMoveKind kind)
        {
            _moveRefused = false;
            if (kind == BoardingMoveKind.None) return false;
            if (Player == null || Boat == null) return false;

            bool shore = HasShoreLanding();
            if (!_boardingMove && !shore) return false;

            var deck = DeckWalk;
            if (deck == null && !shore) return false;

            // Bind (inert while disabled) so the deck can be asked where this hull's rail and seat are.
            if (deck != null) deck.Bind(Boat);
            _moveWashboards = deck != null && deck.HullHasWashboards();
            _moveReturning = false;
            var config = GameServices.Config;
            _moveBakeElevation = IsoGround.CameraElevationDegrees;
            _moveMesh = config != null && config.MeshCharacter && config.MeshCharacterAshore
                && Player.GetComponent<DeckRiderMeshPresenter>() != null;

            Vector3 boatPos = Boat.position;
            Vector3 playerPos = Player.position;
            _moveKind = kind;
            _moveElapsed = 0f;
            _moveDeckRelative = (Vector2)(playerPos - boatPos);

            // The RAIL: for boarding, the point on her outline nearest where the fisher stands; for
            // stepping ashore, the point nearest where they are headed. Stored as the raw boat-relative
            // offset and clamped afresh every tick, so the rail stays on the hull as she moves.
            if (kind == BoardingMoveKind.Boarding)
            {
                _moveShoreWorld = playerPos;              // leg 1 starts here (world-anchored: the wharf)
                _moveRailRelative = _moveDeckRelative;
            }
            else
            {
                TryDisembarkLanding(out Vector3 landing);
                _moveShoreWorld = landing;                // leg 2 ends here (world-anchored: the wharf)
                _moveRailRelative = (Vector2)(landing - boatPos);
            }

            // WHICH ROUTE? Read the tide gap and look for a ladder BEFORE the approach is timed, because
            // the ladder head is somewhere else on the wharf and leg 1 has to walk to whichever it is.
            if (!ChooseBoardingRoute())
            {
                _moveKind = BoardingMoveKind.None;
                _moveRefused = true;
                EventBus.Publish(new DevNotice(NoticeNoLadder));
                return false;
            }

            if (_moveRoute == BoardingRoute.Ladder && kind == BoardingMoveKind.Boarding)
                _moveLadderLandingRelative = LadderRungsEndWorld() - Boat.position - HullRideOffsetNow();

            // The approach is a WALK, so its length is a distance at a walking pace — not a fixed
            // duration that would slide a distant fisher and dawdle a close one.
            float approachDistance = Vector3.Distance(ApproachStartWorld(), LegTwoStartWorld());
            _moveApproachSeconds = approachDistance / Mathf.Max(0.1f, _boardApproachSpeed);
            if (!shore)
                _moveApproachSeconds = Mathf.Min(_moveApproachSeconds, Mathf.Max(0f, _boardApproachMaxSeconds));

            // Leg 2's budget. A step is the owner's tuned vault; a climb is two covers for the kit's
            // unauthored ends plus however many rungs the tide has put between the deck and the planks.
            float offDistance = Vector3.Distance(LadderRungsEndWorld(), VaultEndWorld());
            _moveOffSeconds = _moveRoute == BoardingRoute.Ladder && kind == BoardingMoveKind.Disembarking
                ? offDistance / Mathf.Max(0.1f, _boardApproachSpeed)
                : Mathf.Max(_moveTransitionSeconds, LadderBoardingMath.StepSeconds(offDistance, _boardApproachSpeed));
            _moveLegTwoSeconds = _moveRoute == BoardingRoute.Ladder
                ? _moveTransitionSeconds + _moveClimbSeconds + _moveOffSeconds
                : Mathf.Max(.01f, _boardVaultSeconds, LadderBoardingMath.StepSeconds(
                    Vector3.Distance(LegTwoStartWorld(), VaultEndWorld()), _boardApproachSpeed, _boardVaultHopMeters));

            // The fisher is now a free body in the air: nothing drives them but this move.
            if (_crossing.Active) _moveLegTwoSeconds = _crossing.Path.Duration;
            if (_moveRoute == BoardingRoute.Ladder && kind == BoardingMoveKind.Disembarking)
                Player.position = ApproachStartWorld(); // the free root takes over from the ridden picture here
            ApplyPlayerFor(Mode, inTransit: true);
            HoldInteractionGate();
            return true;
        }

        /// <summary>
        /// Advance an in-flight move. The Update pump calls this with <c>Time.deltaTime</c>; tests call it
        /// directly, because a PlayMode frame count is not time and a move measured in seconds must be
        /// driven in seconds. Harmless when no move is running.
        /// </summary>
        public void TickBoardingMove(float deltaTime)
        {
            if (_moveKind == BoardingMoveKind.None) return;
            if (_moveReturning) { TickReturn(deltaTime); return; }

            // The gates are law, mid-arc as much as at the key-press: a hull that stops being boardable
            // (or stops existing) under a fisher in mid-air does not get boarded. Nothing has flipped yet,
            // so calling it off costs nothing but putting them back where they started.
            if (_moveKind == BoardingMoveKind.Boarding && (Boat == null || !BoardableNow()))
            {
                CancelBoardingMove(restorePosition: true);
                return;
            }

            _moveElapsed += Mathf.Max(0f, deltaTime);
            float legTwo = Mathf.Max(0.01f, _moveLegTwoSeconds);

            if (_moveElapsed >= _moveApproachSeconds + legTwo)
            {
                FinishBoardingMove();
                return;
            }

            if (Player == null) { CancelBoardingMove(restorePosition: true); return; }

            Vector3 start = LegTwoStartWorld();
            if (_moveElapsed < _moveApproachSeconds)
            {
                // LEG 1 — the approach: ashore to the rail (or to the LADDER HEAD), or across the deck to
                // it. Linear, because a walk is a walk; easing it would read as a drift.
                float u = _moveApproachSeconds > 1e-4f ? _moveElapsed / _moveApproachSeconds : 1f;
                Player.position = Vector3.Lerp(ApproachStartWorld(), start, u);
                return;
            }

            float legTwoElapsed = _moveElapsed - _moveApproachSeconds;
            if (_moveRoute == BoardingRoute.Ladder) { TickLadderLeg(legTwoElapsed, start); return; }

            // LEG 2 — the vault: over the rail onto the deck, or down off it onto the wharf. Eased out so
            // the fisher plants rather than arrives at speed, and lifted on a parabola that is zero at
            // both ends, so the arc joins the two legs with no step in position.
            float v = Mathf.Clamp01(legTwoElapsed / legTwo);
            Vector3 end = VaultEndWorld();
            Vector3 pos = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, v));
            pos.y += 4f * Mathf.Max(0f, _boardVaultHopMeters) * v * (1f - v);
            Player.position = pos;

            PlayMoveClip(_moveKind == BoardingMoveKind.Boarding ? CharacterClip.Board : CharacterClip.BoardDown,
                         HeadingBetween(start, end), legTwo, holdOnFinish: true);
        }

        // ---- the LADDER route (the tide-gap climb) ------------------------------------------------
        //
        // WHAT IT IS. A wharf deck stands still above chart datum; a boat floats. So the vertical gap
        // between the planks and her deck is TIDE-DRIVEN, and at some state of the ebb it stops being
        // something a fisher can step across. Past that the boarding move goes down the wharf ladder
        // instead: the same E, the same gates, the same landing — a different way across the last stretch.
        // At Nine Mile Creek (+3.0 m deck, 2.2 m amplitude, a dory's 0.55 m sheer) that is a step aboard
        // around high water and a climb for the bottom of the tide, which is P1 made physical.
        //
        // WHERE THE THRESHOLD COMES FROM. GameConfig.LadderBoarding.BoardClampMetres — owner data, not a
        // literal here. The kit states two different numbers for it and they measure different things; the
        // field's own tooltip carries that argument and the one-number way to change sides.
        //
        // NOTHING IS SAVED, AND NOTHING IS CACHED. The gap is read once, at the key-press, from the
        // deterministic water level (recomputed from (worldSeed, gameTime) — rule 5) and the wharf's fixed
        // deck. Read ONCE rather than per tick deliberately: a climb whose length changed under the
        // climber because the tide moved a centimetre mid-descent would be a rung appearing beneath a
        // planted foot. The tide decides whether you climb and how far; it does not get to redecide.
        //
        // ⚠ THE BODY DOES NOT SINK AT A CONSTANT RATE. The descent is a two-step STAIR — a rung eased
        // through each foot swing, flat while both feet are planted — and driving it linearly slides the
        // soles by up to 2.7 px at 32 px = 1 m. LadderBoardingMath.DescendMetresAt is the rig's own curve,
        // pinned frame-by-frame against the shipped sidecar. The clip is played at its BAKED rate and the
        // height is driven off the SAME phase, so picture and position cannot drift apart.
        //
        // ⚠ TWO ENDS THE KIT DOES NOT AUTHOR. There is no clip for the turn-around at the top (swinging
        // off the wharf edge onto the top rung) and none for the step off at the bottom onto a moving
        // gunwale. The kit names board/boardDown or a hard cut as the covers, and says the turn-around is
        // the one players notice — so both get the authored step rather than a cut: boardDown for the end
        // that steps DOWN, board for the end that steps UP, each scaled to TransitionSeconds. And there is
        // no ladderUp at all, so going up reuses this same descent stair sign-flipped — see
        // LadderBoardingMath.TravelMetresAt for why the rung quantization is the half that carries over.

        /// <summary>True while the fisher is on the rungs rather than stepping over a rail. For tests and
        /// tooling; the mode has not changed either way until they land.</summary>
        public bool IsLadderBoarding => _moveKind != BoardingMoveKind.None && _moveRoute == BoardingRoute.Ladder;

        /// <summary>The tide gap (m) the running move is crossing — 0 when it is a plain step.</summary>
        public float LadderGapMetres => _moveRoute == BoardingRoute.Ladder ? _moveGapMetres : 0f;

        /// <summary>
        /// Decide whether this move takes the ladder, and if so measure the climb. Sets
        /// <see cref="_moveRoute"/> and, for a ladder, the seat, the gap and the timings.
        ///
        /// <para>Falls back to the step for every "no" there is — the feature off, no ladder within reach,
        /// no boat, a gap inside the clamp, or a deck that rides ABOVE the planks (which is a step up, and
        /// the <c>board</c> clip's own business). A wharf with no ladder is a valid wharf: the fisher
        /// steps across a gap that is too big for it, exactly as they do on <c>main</c> today.</para>
        /// </summary>
        private bool ChooseBoardingRoute()
        {
            _moveRoute = BoardingRoute.Step;
            _moveLadder = null;
            _moveGapMetres = 0f;
            _moveClimbSeconds = 0f;

            LadderBoardingSettings cfg = GameServices.LadderBoarding;
            _moveTransitionSeconds = Mathf.Max(0f, cfg.TransitionSeconds);
            if (Boat == null) return false;

            // Where the fisher is trying to get across, in plan. _moveShoreWorld is the WHARF end of the
            // arc whichever way the move runs (see its own field doc), and the wharf is the side a ladder
            // is bolted to — so one read serves boarding and stepping ashore alike.
            if (!BoardingLadders.TryFindNearestNow(PlanFoot(_moveShoreWorld), cfg.LadderReachMetres,
                                                   out IBoardingLadder ladder))
            {
                if (StandableSurfaces.TryGetDeckElevationNow(_moveShoreWorld, out float top)
                    && LadderBoardingMath.NeedsLadder(top - BoatDeckElevationNow(), cfg.BoardClampMetres)
                    && !OnlyAuthoredLanding()) return false;
                return true;
            }

            float gap = LadderBoardingMath.VerticalGap(ladder.TopElevationMeters, BoatDeckElevationNow());

            _moveRoute = BoardingRoute.Ladder;
            _moveLadder = ladder;
            _moveGapMetres = Mathf.Max(0f, gap);
            // ClimbLoopSecondsNow(), never the raw field: a config asset that OMITTED the key deserializes
            // it to 0, and a zero loop would make an eight-rung climb instantaneous with nothing failing.
            _moveEndPhase = LadderBoardingMath.PhaseForTravel(_moveGapMetres, ladder.RungMetres, _moveMesh);
            _moveClimbSeconds = (float)_moveEndPhase * ClimbLoopSecondsNow();

            // WHERE THE CLIMBER STANDS. Not on the ladder line — the rig's pose was authored with the body
            // a MEASURED standoff off the plane, so seating the sprite on the stringers puts its hands
            // inside the wall. Never eyeballed (#454's contract states this outright).
            _moveLadderSeat = LadderSeatWorld(ladder, _moveBakeElevation);
            if (_moveWashboards && _boatController != null && _boatController.Hull != null &&
                _crossing.Begin(Player, Boat, _boatController.Hull.Visual, ladder, _moveShoreWorld, _boardApproachSpeed))
            {
                _moveGapMetres = _crossing.Path.Gap;
                _moveEndPhase = _crossing.Path.Loops;
                _moveClimbSeconds = _crossing.Path.ClimbSeconds;
            }
            return true;
        }

        private static Vector3 LadderSeatWorld(IBoardingLadder ladder, float cameraElevation)
        {
            Vector2 seat = ladder.WorldPosition + Vector2.up * ladder.ClimbTopScreenOffset
                         + LadderBoardingMath.ProjectedSeatOffset(ladder.FaceHeadingDegrees,
                             ladder.StandoffMetres, cameraElevation);
            return new Vector3(seat.x, seat.y, 0f);
        }

        private static Vector3 LadderFootWorld(IBoardingLadder ladder, float deckElevation, float cameraElevation)
            => LadderSeatWorld(ladder, cameraElevation) - Vector3.up * LadderBoardingMath.ProjectHeight(
                Mathf.Max(0f, LadderBoardingMath.VerticalGap(ladder.TopElevationMeters, deckElevation)),
                cameraElevation);

        private bool HasShoreLanding()
        {
            if (OnLand()) return true;
            if (Mode == ControlMode.OnFoot && Player != null
                && GameServices.TidalTerrain != null && GameServices.Environment != null)
            {
                // A boat's authored zone does not put a fisher standing over water on shore.
                double at = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0;
                float water = GameServices.Environment.WaterLevelAt(at);
                if (StandableSurfaces.TryGetDeckElevationNow(Player.position, out float top) && top >= water)
                    return true;
                float depth = BoatCrossing.DepthAt(GameServices.TidalTerrain, GameServices.Environment, at,
                                                  Player.position);
                if (!float.IsPositiveInfinity(depth)) return IsStandableLandByDepth(depth);
            }
            return TryShoreLanding(out _);
        }

        // Until a scene has dock fittings, its sole authored exit remains a timed way ashore.
        private bool OnlyAuthoredLanding()
            => InDockZone() && _disembarkPoint != null && BoardingLadders.Count == 0;

        private bool NoLadderAtTheLanding()
        {
            Vector3 shore;
            if (Mode == ControlMode.OnFoot) shore = Player != null ? Player.position : Vector3.zero;
            else if (!TryShoreLanding(out shore)) return false;
            var cfg = GameServices.LadderBoarding;
            return !OnlyAuthoredLanding()
                && !BoardingLadders.TryFindNearestNow(PlanFoot(shore), cfg.LadderReachMetres, out _)
                && StandableSurfaces.TryGetDeckElevationNow(shore, out float top)
                && LadderBoardingMath.NeedsLadder(top - BoatDeckElevationNow(), cfg.BoardClampMetres);
        }

        /// <summary>
        /// How high the boat's deck stands above chart datum right now: her actual waterline plus
        /// freeboard. The hull's tide publisher includes the bed stopping her fall at grounding.
        ///
        /// <para>Composed from <see cref="LadderBoardingMath.BoatDeckElevation"/> — i.e. from the very
        /// <c>MooringLineMath</c> the ropes use — rather than re-derived, so the ladder and the mooring
        /// lines can never disagree about where the same deck is. With no environment service wired
        /// (EditMode, pre-bootstrap) the water reads 0 and the deck sits at its own freeboard above datum:
        /// the established gate-off shape, not a special case.</para>
        /// </summary>
        private float BoatDeckElevationNow()
        {
            var deck = DeckWalk;
            float deckHeight = deck != null ? deck.DeckHeightMeters : 0f;
            // _boatController, not Boat — Boat is the hull's TRANSFORM, and a draught is not a transform's
            // to know.
            float draught = _boatController != null && _boatController.Hull != null
                ? _boatController.Hull.DraughtMeters
                : 0f;

            IEnvironmentService env = GameServices.Environment;
            IGameClock clock = GameServices.Clock;
            float water = env != null ? env.WaterLevelAt(clock != null ? clock.TotalSeconds : 0.0) : 0f;

            var ride = Boat != null ? Boat.GetComponent<IHullTideRide>() : null;
            float waterline = ride != null ? ride.WaterlineNow() : water;
            return LadderBoardingMath.BoatDeckElevation(waterline, deckHeight, draught);
        }

        /// <summary>
        /// Leg 2 on the ladder route: the turn-around, the rungs, and the step off — three sub-legs on one
        /// clock. Position only; the transition itself still happens at
        /// <see cref="FinishBoardingMove"/> behind the same gates as ever.
        /// </summary>
        private void TickLadderLeg(float legTwoElapsed, Vector3 climbStart)
        {
            if (_crossing.Active)
            {
                Player.position = _crossing.At(legTwoElapsed, _moveKind == BoardingMoveKind.Boarding, Player.position.z);
                return;
            }
            Player.GetComponent<DeckRiderMeshPresenter>()?.BeginLadderForeground(Boat);
            bool descending = _moveKind == BoardingMoveKind.Boarding;
            float trans = _moveTransitionSeconds;
            Vector3 climbEnd = LadderRungsEndWorld();
            Vector3 end = VaultEndWorld();
            float climberHeading = LadderBoardingMath.ClimberHeadingFor(FaceHeadingOfMoveLadder());

            // (a) GETTING ONTO THE RUNGS — the kit's first unauthored end, covered with the authored step.
            // IN PLACE: leg 1 has already walked the fisher to the end of the ladder they start from, and
            // what is missing is the turn of the body onto it, not a translation. Descending that is the
            // turn-around at the top (boardDown — swinging off the lip onto the first rung); coming up it
            // is the step from the gunwale onto the bottom rung (board — a step UP).
            if (legTwoElapsed < trans)
            {
                Player.position = climbStart;
                PlayMoveClip(descending ? CharacterClip.BoardDown : CharacterClip.Board,
                             climberHeading, trans, holdOnFinish: true);
                return;
            }

            // (b) THE RUNGS. The clip runs at its BAKED rate and the height comes off the SAME phase, so a
            // frame of picture and a metre of travel can never drift apart. Plan position is fixed: you
            // are on a ladder, you do not travel across while you are on it. Clamped to the gap so the
            // last part-rung cannot carry the fisher past the deck she is climbing to.
            float climbElapsed = legTwoElapsed - trans;
            if (climbElapsed < _moveClimbSeconds)
            {
                double phase = LadderBoardingMath.PhaseAt(climbElapsed, ClimbLoopSecondsNow());
                // Older visuals have only the descent. Scrub that cycle backwards from
                // the last rung, keeping the drawn phase and the vertical travel together.
                bool reverse = !descending && ResolveClipPlayer()?.CanPlay(CharacterClip.LadderUp) != true;
                var ladderClip = descending || reverse ? CharacterClip.LadderDown : CharacterClip.LadderUp;
                double posePhase = reverse ? System.Math.Max(0.0, _moveEndPhase - phase) : phase;
                if (_moveMesh)
                {
                    var visual = ResolveClipPlayer()?.ResolvedVisual();
                    int frames = visual != null ? Mathf.Max(1, visual.ClipFrameCount(ladderClip)) : 10;
                    posePhase = System.Math.Floor(posePhase * frames + 1e-5) / frames;
                    phase = reverse ? _moveEndPhase - posePhase : posePhase;
                }
                float travelled = LadderBoardingMath.TravelForFigure(phase, _moveEndPhase,
                    _moveGapMetres, RungOfMoveLadder(), ascending: !descending, mesh: _moveMesh);

                Player.position = climbStart + new Vector3(0f,
                    LadderBoardingMath.ProjectHeight(travelled, _moveBakeElevation), 0f);

                // It LOOPS — played once, left to run, and Stop()ped when the move ends (StopVaultClip).
                // scaleToSeconds 0: a ladder is not a fixed-length move, so the clip keeps its baked rate
                // and the climb simply takes as many loops as the tide has put rungs between the two decks.
                PlayLadderClip(ladderClip, climberHeading, posePhase);
                return;
            }

            // (c) GETTING OFF THEM — the kit's other unauthored end. Descending, that is the step down onto
            // a gunwale that is NOT holding still, so the destination is re-read every tick; coming up it
            // is the heave over the lip onto the planks.
            float offElapsed = climbElapsed - _moveClimbSeconds;
            float u = _moveOffSeconds > 1e-4f ? Mathf.Clamp01(offElapsed / _moveOffSeconds) : 1f;
            if (!descending)
            {
                // The same plain walk as the approach, over the unchanged quay lip. Her own gait resumes.
                StopVaultClip();
                Player.position = Vector3.Lerp(climbEnd, end, u);
                return;
            }
            Player.position = Vector3.Lerp(climbEnd, end, Mathf.SmoothStep(0f, 1f, u));
            PlayMoveClip(CharacterClip.BoardDown, climberHeading, _moveOffSeconds, holdOnFinish: true);
        }

        private void PlayLadderClip(CharacterClip clip, float heading, double phase)
        {
            var player = ResolveClipPlayer();
            if (player == null) return;
            if (!_moveClipAttempted || _moveClipAsked != clip)
            {
                _moveClipAttempted = true;
                _moveClipAsked = clip;
                if (player.PlayDriven(clip, heading)) _moveClipPlaying = true;
            }
            if (!player.IsDriven || player.Clip != clip) return;
            int frames = player.ResolvedVisual().ClipFrameCount(clip);
            player.SetHeading(heading);
            player.SeekFrame((float)System.Math.Max(0.0, phase) * frames);
        }

        /// <summary>Where the RUNGS end — the bottom of the climb going down, the top of it coming up. The
        /// mirror of <see cref="LegTwoStartWorld"/>'s ladder answer.</summary>
        private Vector3 LadderRungsEndWorld()
            => _moveKind == BoardingMoveKind.Boarding
                ? _moveLadderSeat - new Vector3(0f,
                    LadderBoardingMath.ProjectHeight(_moveGapMetres, _moveBakeElevation), 0f)
                : _moveLadderSeat;

        private float FaceHeadingOfMoveLadder() => _moveLadder != null ? _moveLadder.FaceHeadingDegrees : 180f;

        private float RungOfMoveLadder()
            => _moveLadder != null ? _moveLadder.RungMetres : LadderBoardingMath.RigRungMetres;

        private static float ClimbLoopSecondsNow()
        {
            float loop = GameServices.LadderBoarding.ClimbLoopSeconds;
            return loop > 1e-4f ? loop : LadderBoardingMath.RigLoopSeconds;
        }

        /// <summary>
        /// Where leg 2 begins, and therefore where leg 1 WALKS TO: the rail for a step, and for a climb
        /// the end of the ladder the fisher starts from — the head coming down off the wharf, the FOOT
        /// going up off the boat. (Getting that backwards would walk a fisher standing on a deck up the
        /// wall to the ladder head before she had climbed anything.) This is why the route is chosen
        /// before the approach is timed.
        /// </summary>
        private Vector3 LegTwoStartWorld()
        {
            if (_moveRoute != BoardingRoute.Ladder) return RailWorld();
            if (_crossing.Active) return _moveKind == BoardingMoveKind.Boarding
                ? _moveShoreWorld : (Vector3)_crossing.DeckFeet;
            return _moveKind == BoardingMoveKind.Boarding
                ? _moveLadderSeat
                : _moveLadderSeat - new Vector3(0f,
                    LadderBoardingMath.ProjectHeight(_moveGapMetres, _moveBakeElevation), 0f);
        }

        /// <summary>The compass heading of travel between two world points — the leg's own direction,
        /// taken from TRAVEL rather than from a hop-modified position so a rise never reads as a turn.
        ///
        /// <para>GROUND bearing, not the raw world-XY angle: the endpoints are world positions and world
        /// XY is the squashed ground plane, while the clip rows this feeds depict ground bearings (see
        /// <c>Core.IsoGround</c>). A vault taken on a diagonal would otherwise board her facing the
        /// neighbouring cell.</para></summary>
        private static float HeadingBetween(Vector3 from, Vector3 to)
            => IsoCharacterMath.GroundHeadingFor(new Vector2(to.x - from.x, to.y - from.y),
                                                 minSpeed: 0f, fallbackHeading: 0f);

        // ---- the vault's CLIP (art drop of 2026-08-06 — the rig's board / boardDown) ---------------
        //
        // The arc used to draw WALK frames the whole way over, because IsoCharacterSprite picks its cell
        // from measured transform speed and a fisher moved at walking pace looks like one walking. That
        // was the honest read while no boarding art existed; the pass-6.1 kit added `board` (step up and
        // over a rail) and `boardDown` (stepping ashore), so the vault now plays the clip it always meant.
        //
        // ONLY THE VAULT. Leg 1 is a walk to the rail and stays a walk — measured speed already draws it
        // right, and a boarding clip played while crossing a deck would be a lie about what the body is
        // doing. The clip starts the instant the arc does and stops when the move ends, however it ends.
        //
        // SCALED TO THE ARC, NEVER THE ARC TO THE CLIP. `_boardVaultSeconds` is owner-approved feel
        // (0.55 s by default); the rig's `board` is 10 f × 90 ms = 0.9 s. Stretching the move to suit the
        // art would retune a move the owner already signed off, so the clip is compressed to fit instead
        // — CharacterClipPlayer.Play's scaleToSeconds, which is exactly what it is for.
        //
        // PRESENTATION ONLY. Nothing here reads or writes a gate, a mode or a position: the whole block
        // is skippable, and where the clip is missing (an un-skinned character, a kit baked without it)
        // Play returns false and the arc draws the walk frames it drew before, unchanged.

        /// <summary>Start the vault's clip on the first tick of leg 2, then keep it aimed. Facing comes
        /// from the leg's TRAVEL direction rather than from the hop-modified position, so the parabola's
        /// rise never reads as the fisher turning.</summary>
        private void PlayMoveClip(CharacterClip clip, float heading, float scaleToSeconds, bool holdOnFinish)
        {
            var player = ResolveClipPlayer();
            if (player == null) return;

            if (!_moveClipAttempted || _moveClipAsked != clip)
            {
                // ONCE per LEG, whatever the answer. A character with no boarding art must not re-ask (and
                // re-walk its sheet) on every one of the arc's ~33 frames to be told "no" each time. The
                // clip is part of the key because the ladder route has three legs and each asks for its
                // own — but only when it CHANGES, so the climb's looping clip is started once and left to
                // run rather than restarted every tick (which would freeze it on frame 0).
                _moveClipAttempted = true;
                _moveClipAsked = clip;
                // holdOnFinish: the LEG owns the timing. A one-shot that rounds a hair short would
                // otherwise hand the renderer back for a frame mid-air, which reads as a flicker. The
                // looping ladder clip needs no hold — it never finishes; it is Stop()ped.
                // LATCHED, not assigned. Once a leg has taken the renderer, this move OWNS it until
                // StopVaultClip hands it back — and a LATER leg whose art is missing must not clear the
                // flag, or the previous leg's held pose would be left on the renderer with nothing left
                // to Stop() it. (The ladder route makes this reachable: a kit with board/boardDown baked
                // but no ladderDown plays the cover, then asks for a climb that is not there.)
                if (player.Play(clip, heading, scaleToSeconds, holdOnFinish)) _moveClipPlaying = true;
                return;
            }

            if (_moveClipPlaying) player.SetHeading(heading);
        }

        /// <summary>Take the move's clip off the renderer (idempotent). Called from
        /// <see cref="EndBoardingMove"/>, so it runs on every ending a move has — landed, refused at the
        /// rail, or torn down mid-air. <b>The ladder clip LOOPS</b>, so this is the only thing that ever
        /// ends it: without it a landed fisher would go on climbing while she walks the deck.</summary>
        private void StopVaultClip()
        {
            _moveClipAttempted = false;
            _moveClipAsked = CharacterClip.None;
            if (!_moveClipPlaying) return;
            _moveClipPlaying = false;
            _clipPlayer?.Stop();
        }

        /// <summary>Find the player's clip seam once, lazily — the switcher may be configured before the
        /// fisher has a skin, and a character with no clip player simply never gets one.</summary>
        private CharacterClipPlayer ResolveClipPlayer()
        {
            if (_clipPlayerResolved) return _clipPlayer;
            Transform t = Player;
            if (t == null) return null;              // not resolvable yet — try again next tick
            _clipPlayerResolved = true;
            _clipPlayer = t.GetComponent<CharacterClipPlayer>();
            return _clipPlayer;
        }

        /// <summary>
        /// The move landed: make the transition it set out to make. It calls the SAME
        /// <see cref="BoardDeck"/> / <see cref="Disembark"/> the instant path calls, behind the SAME
        /// gates, re-read here because a short arc is still time passing and the rules are the rules.
        ///
        /// <para>Deliberately NOT a re-dispatch through <see cref="TryInteract"/>. By the far end the
        /// fisher has moved, and E is contextual on POSITION: a fisher who has just arced onto a small
        /// hull's deck can be standing inside <see cref="_helmRadius"/>, so re-dispatching would
        /// answer "take the helm" to a move that set out to step ashore. A move finishes the transition it
        /// started or none at all.</para>
        /// </summary>
        private void FinishBoardingMove()
        {
            BoardingMoveKind kind = _moveKind;
            if ((kind == BoardingMoveKind.Boarding && (Boat == null || !BoardableNow()))
                || (kind == BoardingMoveKind.Disembarking && !CanStepAshore()))
            {
                BeginReturn();
                return;
            }

            bool ladderLanding = _moveRoute == BoardingRoute.Ladder && kind == BoardingMoveKind.Boarding;
            Vector2 landingRelative = _moveLadderLandingRelative;
            Vector3? sole = _crossing.Active ? _crossing.Path.Sole : (Vector3?)null;
            if (Player != null)
                Player.position = VaultEndWorld() - (ladderLanding ? HullRideOffsetNow() : Vector3.zero);
            _finishAtCurrentPosition = true;
            try
            {
                EndBoardingMove();
                if (kind == BoardingMoveKind.Boarding)
                {
                    if (ladderLanding) BoardDeckAt(landingRelative, sole);
                    else BoardDeck();
                }
                else Disembark();
            }
            finally { _finishAtCurrentPosition = false; }
        }

        /// <summary>Call the move off without transitioning. The fisher goes back to the mode they never
        /// left — on the wharf where they started (a boarding that was refused mid-air), or re-seated on
        /// the deck (anything that tore the move down under them).</summary>
        private void CancelBoardingMove(bool restorePosition)
        {
            if (_moveKind == BoardingMoveKind.None) return;
            if (restorePosition && Player != null) { BeginReturn(); return; }
            EndBoardingMove();
        }

        /// <summary>The rig is going away under the move: nobody is watching a return, so it settles at
        /// once, on the wharf where they started or re-seated on the deck.</summary>
        private void SettleBoardingMove()
        {
            if (_moveKind == BoardingMoveKind.None) return;
            bool wasBoarding = _moveKind == BoardingMoveKind.Boarding;
            EndBoardingMove();

            if (Player != null && wasBoarding) Player.position = _moveShoreWorld;
            ApplyPlayerFor(Mode);
            if (Mode == ControlMode.OnDeck) SnapPlayerToTheBoardSpot();
        }

        private void BeginReturn()
        {
            if (_moveReturning) return;
            if (Player == null) { EndBoardingMove(); return; }
            _crossing.End(false);
            _returnFrom = Player.position;
            _returnEnd = _moveKind == BoardingMoveKind.Boarding ? _moveShoreWorld : ApproachStartWorld();
            _returnSeconds = Mathf.Max(.01f, LadderBoardingMath.StepSeconds(
                Vector3.Distance(_returnFrom, _returnEnd), _boardApproachSpeed));
            _moveElapsed = 0f;
            _moveReturning = true;
            StopVaultClip();
        }

        private void TickReturn(float deltaTime)
        {
            if (Player == null) { EndBoardingMove(); return; }
            _moveElapsed += Mathf.Max(0f, deltaTime);
            Vector3 end = _moveKind == BoardingMoveKind.Disembarking && Boat != null
                ? ApproachStartWorld() : _returnEnd;
            float u = Mathf.Clamp01(_moveElapsed / _returnSeconds);
            Player.position = Vector3.Lerp(_returnFrom, end, Mathf.SmoothStep(0f, 1f, u));
            PlayMoveClip(_moveKind == BoardingMoveKind.Boarding ? CharacterClip.BoardDown : CharacterClip.Board,
                HeadingBetween(_returnFrom, end), _returnSeconds, true);
            if (u < 1f) return;
            if (_moveRoute == BoardingRoute.Ladder && _moveKind == BoardingMoveKind.Disembarking)
                Player.position -= HullRideOffsetNow(); // the deck root resumes its unridden frame
            EndBoardingMove();
            ApplyPlayerFor(Mode);
        }

        /// <summary>Clear the move's own state and hand the interact key back. Deliberately separate from
        /// what happens to the PLAYER, because finishing and cancelling disagree about that and agree
        /// about everything else.</summary>
        private void EndBoardingMove()
        {
            if (_crossing.Active) _crossing.End(_finishAtCurrentPosition && _moveKind == BoardingMoveKind.Disembarking);
            else if (_moveRoute == BoardingRoute.Ladder && Player != null)
                Player.GetComponent<DeckRiderMeshPresenter>()?.EndLadderForeground(
                    _finishAtCurrentPosition && _moveKind == BoardingMoveKind.Disembarking);
            _moveKind = BoardingMoveKind.None;
            _moveReturning = false;
            _moveElapsed = 0f;
            _moveRoute = BoardingRoute.Step;
            _moveLadder = null;
            _moveLadderLandingRelative = Vector2.zero;
            _moveGapMetres = 0f;
            _moveClimbSeconds = 0f;
            _moveLegTwoSeconds = 0f;
            StopVaultClip();
            ReleaseInteractionGate();
        }

        /// <summary>The rail this move is going over, in world — a boat-relative offset clamped onto the
        /// hull's walkable outline (side decks included where she has them), re-read every tick.</summary>
        private Vector3 RailWorld() => DeckPointWorld(_moveRailRelative, _moveWashboards);

        /// <summary>Where the approach STARTS: the wharf the fisher is standing on (boarding), or the spot
        /// on the deck they were standing on (stepping ashore) — the latter re-clamped every tick so
        /// crossing the deck of a moving hull crosses the deck rather than the water beside it.</summary>
        private Vector3 ApproachStartWorld()
            => _moveKind == BoardingMoveKind.Boarding ? _moveShoreWorld : DeckPointWorld(_moveDeckRelative)
                + (_moveRoute == BoardingRoute.Ladder ? HullRideOffsetNow() : Vector3.zero);

        private Vector3 HullRideOffsetNow()
        {
            var ride = Boat != null ? Boat.GetComponent<IHullTideRide>() : null;
            float rise = ride != null ? ride.ScreenRiseNow() : 0f;
            // The mesh figure inherits this additional lift from the hull's posed mesh.
            // Read its published Core channel; the level deck query contains neither heave nor tide.
            var mesh = Boat != null ? Boat.GetComponentInChildren<IHullMeshRenderer>() : null;
            var hull = _boatController != null ? _boatController.Hull : null;
            var def = hull != null && hull.Visual != null ? hull.Visual.HullMesh : null;
            if (mesh != null && mesh.IsConfigured && def != null && def.PxPerMetre > 0)
                rise += mesh.HeavePixels / def.PxPerMetre;
            return Vector3.up * rise;
        }

        private Vector3 LadderLandingWorld()
        {
            if (_crossing.Active) return _crossing.DeckFeet;
            var deck = DeckWalk;
            Vector3 world;
            if (deck == null || !deck.TryDeckPointWorldAtHeight(_moveLadderLandingRelative, BoardSpotHeightMeters, out world))
                world = DeckPointWorld(_moveLadderLandingRelative);
            return world + HullRideOffsetNow();
        }

        /// <summary>Where the vault ENDS. Both answers are re-read every tick, and for the same reason: the
        /// arc must finish at the spot the transition is about to place the fisher at, or the landing pops.
        /// Boarding, that is the seat <see cref="BoardDeck"/> will snap them to on THIS hull at THIS
        /// heading; stepping ashore, it is whatever <see cref="Disembark"/> will choose — the dock planks
        /// while she is still in the zone, the boat's own spot the moment she drifts out of it.</summary>
        private Vector3 VaultEndWorld()
        {
            if (_moveKind == BoardingMoveKind.Boarding)
                return _moveRoute == BoardingRoute.Ladder ? LadderLandingWorld() : BoardSeatWorld();
            return TryDisembarkLanding(out Vector3 landing) ? landing : _moveShoreWorld;
        }

        /// <summary>The boarding seat in world — <see cref="DeckPointWorld"/> held to the floor the seat is
        /// authored on (Phase B, 2026-09-19), so the vault ends exactly where
        /// <see cref="SnapPlayerToTheBoardSpot"/> is about to seat her: in the sport fishers' cockpits, not
        /// on the flybridge over them. Asked of the walk the move bound; falls back exactly as
        /// <see cref="DeckPointWorld"/> does.</summary>
        private Vector3 BoardSeatWorld()
        {
            Vector2 relative = BoardBoatRelativeOffset();
            var deck = DeckWalk;
            if (deck != null && deck.TryDeckPointWorldAtHeight(relative, BoardSpotHeightMeters, out Vector3 world))
                return world;
            return DeckPointWorld(relative);
        }

        /// <summary>A boat-relative offset as the world point it lands on for this hull. Falls back to the
        /// raw offset on a rig with no deck walk (tests, greybox), which is what the switcher's own
        /// <see cref="SnapPlayerToDeck"/> does in the same case.</summary>
        private Vector3 DeckPointWorld(Vector2 boatRelative, bool includeWashboards = false)
        {
            var deck = DeckWalk;
            if (deck != null && deck.TryDeckPointWorld(boatRelative, includeWashboards, out Vector3 world))
                return world;
            return Boat != null ? Boat.position + new Vector3(boatRelative.x, boatRelative.y, 0f)
                                : (Player != null ? Player.position : Vector3.zero);
        }

        /// <summary>
        /// Take the interact key for the length of the move — the same Core seam a modal dialogue uses,
        /// and the flag the deck-gear gates already read. Raised only if it was DOWN, and lowered again
        /// only by whoever raised it, so a move started under an open dialogue neither claims that
        /// dialogue's hold nor hands it back.
        ///
        /// <para><b>The known edge, stated rather than hidden.</b> <see cref="InteractionGate"/> is a plain
        /// bool with several owners and no ref-count, so a modal that opens WHILE the move is in flight
        /// would have its hold lowered when the move lands. That is the same trade
        /// <see cref="ShellFlow"/>'s pause menu already makes with the same flag, and it stays narrow here
        /// because the move holds the key for well under a second and is the only thing that could raise a
        /// modal in that window. If the gate ever grows a counter, both this and the pause menu should use
        /// it — not one of them.</para>
        /// </summary>
        private void HoldInteractionGate()
        {
            if (InteractionGate.IsBlocked) return;
            InteractionGate.IsBlocked = true;
            _moveHeldGate = true;
        }

        private void ReleaseInteractionGate()
        {
            if (!_moveHeldGate) return;
            _moveHeldGate = false;
            InteractionGate.IsBlocked = false;
        }

        /// <summary>
        /// Re-assert the controller-enabled state to match the persisted <see cref="Mode"/> — and re-raise
        /// the camera/active-boat signals so the view follows the right target. Called after a region hop
        /// (the App <c>RegionTravelCoordinator</c> on arrival) so boat OR foot control is reliably LIVE
        /// after EVERY scene return: when aboard, the boat controller + its input are re-enabled and the
        /// walk frozen; on foot, the reverse. This is the fix for "helm goes dead after returning to a
        /// scene" — the persistent rig carries the mode across the toggle, but nothing re-enabled the
        /// controllers to match it, so a re-activated region could leave the active boat un-driven.
        /// Idempotent: safe to call on every arrival regardless of mode. Re-publishing the signals is
        /// cheap and keeps the camera framing correct on return (boat framing aboard, on-foot framing
        /// ashore). Null-safe throughout.
        /// </summary>
        public void ReassertControlMode() => ReassertControlMode(keepSeat: false);

        /// <summary>
        /// <see cref="ReassertControlMode()"/>, told whether the hop CARRIED the fisher with his boat.
        ///
        /// <para>⚠ PR 1223 (the rider pop): a world-frame crossing moves the boat by a pure translation and
        /// the fisher, parented under her, rides along on the very spot he was sitting. Re-seating him there
        /// anyway put him on the raw helm SNAP (dory: 0.41 m aft of the thwart the boarding sat him on),
        /// because the station correction only fires when the snap misses its floor. So a crossing that kept
        /// him aboard passes <paramref name="keepSeat"/> and he stays where he sat; a hop that placed player
        /// and boat independently (a door, a legacy arrival) still re-seats him, exactly as before.</para>
        /// </summary>
        public void ReassertControlMode(bool keepSeat)
        {
            bool reseat = ShouldReseatOnReassert(keepSeat, Player != null && Boat != null && Player.IsChildOf(Boat));

            // A region hop repositions player and boat independently, which is exactly the ground an
            // in-flight arc is interpolating over. Call it off first (keeping the mode it had not yet
            // left) and let the re-assert below settle the fisher properly.
            if (IsBoardingMove) CancelBoardingMove(restorePosition: false);

            // A DRIVER across a region hop. The machine is region content and the switcher is persistent,
            // so the ordinary outcome is that she did not come with us: the seat is dead, and the player is
            // handed back to their feet where the coordinator has just put them. If she DID survive (the
            // same region re-activated), the mode stands and the driver is simply re-seated on her.
            if (Mode == ControlMode.Driving)
            {
                if (!SeatAlive) { AbandonDriving(); return; }

                ApplyPlayerFor(ControlMode.Driving);
                RideVehicle();
                EventBus.Publish(new ActiveVehicleChanged(_seat.VehicleId, _seat.CameraWorldHeightMeters, _seat));
                EventBus.Publish(new ControlModeChanged(ControlMode.Driving));
                return;
            }

            if (Mode == ControlMode.Aboard)
            {
                if (Mooring != null) Mooring.Stow();                 // at the helm → rope stowed
                ApplyPlayerFor(ControlMode.Aboard);
                // The hop repositions player and boat independently, so re-seat the pilot ON the helm —
                // the same re-seating the OnDeck branch below has always done, and now load-bearing
                // because the figure at the helm is DRAWN rather than hidden.
                if (reseat) SnapPlayerToTheHelm();
                if (_boatController != null) _boatController.enabled = true;
                if (_boatInput != null) _boatInput.enabled = true;

                // Restate the helm too. Nothing clears it across a hop today (Mode does not change, and
                // GameServices.Reset is a test-and-teardown call), so this is a re-statement of an
                // identity already held — but this method's whole job is to say everything about the
                // control mode again after the world moved underneath it, and a helm left out of that
                // list is the one thing it would be silently wrong about.
                PublishBoatOwnership();

                BoatHullDef hull = _boatController != null ? _boatController.Hull : null;
                float height = hull != null ? hull.CameraWorldHeightMeters : 14f;
            float hullLength = hull != null ? hull.LengthMeters : 0f;   // the camera floors the framing by it (§9.8)
                string id = hull != null ? hull.Id : null;
                EventBus.Publish(new ActiveBoatChanged(id, height, hullLength));
                EventBus.Publish(new ControlModeChanged(ControlMode.Aboard));
            }
            else if (Mode == ControlMode.OnDeck)
            {
                if (Mooring != null) Mooring.Stow();                 // aboard (deck) → rope stowed
                if (_boatController != null) _boatController.enabled = false;   // nobody at the helm
                if (_boatInput != null) _boatInput.enabled = false;
                ApplyPlayerFor(ControlMode.OnDeck);
                // The hop may have teleported the player to the region's disembark spot — re-seat them
                // on the deck (the coordinator repositions player + boat independently).
                if (reseat) SnapPlayerToTheBoardSpot();
                EventBus.Publish(new ControlModeChanged(ControlMode.OnDeck));
            }
            else
            {
                if (_boatController != null) _boatController.enabled = false;
                if (_boatInput != null) _boatInput.enabled = false;
                ApplyPlayerFor(ControlMode.OnFoot);
                EventBus.Publish(new ControlModeChanged(ControlMode.OnFoot));
            }
        }

        /// <summary>
        /// Put the PLAYER OBJECT into the right shape for a mode — the one place the walk/deck controllers,
        /// sprite, physics and parenting are toggled, shared by every transition and the re-assert:
        /// <list type="bullet">
        ///   <item><b>OnFoot</b> — walk controller live, sprite shown, footprint collider + physics on,
        ///   un-parented (free to roam).</item>
        ///   <item><b>OnDeck</b> — deck-walk controller live, sprite shown, physics OFF (the deck is
        ///   transform-driven; the hull collider must never fight the footprint collider), parented to the
        ///   boat's PHYSICS ROOT so its drift carries the player (never the counter-rotated visual child).</item>
        ///   <item><b>Aboard (helm)</b> — both walk controllers dead, physics off, still parented. The
        ///   figure is now DRAWN at the helm by the deck rider (see below); without one wired it is hidden,
        ///   as it always was.</item>
        ///   <item><b>Driving</b> — the helm's frozen, un-simulated shape, but riding no boat and parented
        ///   to nothing. The figure is drawn only on a machine that SHOWS her driver, and the drive
        ///   presenter is asked rather than told — see the star comment in the body.</item>
        ///   <item><b>In transit (the boarding move)</b> — the fisher is between the wharf and the deck and
        ///   belongs to neither: drawn as the ordinary ashore figure (a rider leans with a deck they are
        ///   not standing on), un-parented so the arc is a plain world path, and with both walk
        ///   controllers, the physics body and the footprint collider all parked, because the MOVE drives
        ///   the transform and nothing else may argue with it. <paramref name="mode"/> is still the mode
        ///   they have not left yet — the transit shape overlays it rather than replacing it, so there is
        ///   no fourth <see cref="ControlMode"/> for anyone to have to know about.</item>
        /// </list>
        /// Null-safe throughout: tests build a player without a footprint collider / deck controller.
        /// </summary>
        private void ApplyPlayerFor(ControlMode mode, bool inTransit = false)
        {
            if (_playerWalk == null) return;
            bool onFoot = mode == ControlMode.OnFoot;
            bool onDeck = mode == ControlMode.OnDeck;
            // DRIVING is aboard-like in every respect but one: the driver rides a machine, not a hull, and
            // is seated by position rather than by parenting (see the drive block for why a Unity child of
            // a despawnable vehicle is not survivable). So it takes the frozen, un-simulated shape the helm
            // takes, and rides no boat. Whether she is DRAWN in it is the one question below.
            bool driving = mode == ControlMode.Driving;

            // ⭐ THE DRIVER IS DRAWN ON A MACHINE THAT SHOWS ONE — and hidden in one that does not.
            //
            // ADR 0035 hid her in every machine, which was right for the one it was written against: the
            // Dually's crew cab is a room with a roof panel and glass that is opaque at 32 px/m, so a body
            // left drawing would be a fisher standing ON the truck's roofline. It is wrong for an open
            // machine — the Otter's cockpit is "an open tub with two benches, not a room", and her driver
            // is genuinely on screen sitting in it.
            //
            // ⚠️ THE PRESENTER ANSWERS, NOT THIS, and it is asked rather than told for a reason: the
            // question is not only "does she publish an open seat" (that is the machine's half) but also
            // "is there ART to draw" — clip sheets are all-or-nothing, and this method has no business
            // knowing about them. A yes it could not honour would be a fisher drawn STANDING on a truck.
            // Handing the seat over in the same call is what keeps ONE owner of the renderer's `enabled`
            // flag: the presenter poses her, this decides whether she is visible, and neither can be
            // wrong about the other. Every path through this method re-asks — entry, exit, a truck dying
            // under the driver, a region hop's re-assert — so a null hand-over is also her tear-down.
            var drive = DrivePresenter;
            bool driverDrawn = drive != null && drive.SetSeat(driving && SeatAlive ? _seat : null);

            // The three things the transit shape actually changes, named once so the rest reads as before:
            // it is drawn by the ordinary root rule, it moves under nobody's power but the move's, and it
            // rides no boat. A DRIVER an open machine shows joins the first of those: like a fisher
            // mid-vault she is drawn on her own renderer rather than as a boat's rider, because she is on
            // a machine and there is no hull rock for a rider to lean with.
            bool drawnOnRoot = onFoot || inTransit || driverDrawn;
            bool free = onFoot && !inTransit;
            bool ridesBoat = !onFoot && !driving && !inTransit;

            _playerWalk.enabled = free;

            // WHO DRAWS THE CHARACTER. With a deck rider wired it owns BOTH renderers for every mode — it
            // has to, because riding the hull's rock means drawing the figure on a child transform this
            // one's upright stomp cannot reach, and two owners of one `enabled` flag would fight. Without
            // one (older rigs, tests) the original rule stands untouched: visible ashore and on deck,
            // hidden at the helm.
            var rider = DeckRider;
            if (rider != null && rider.HasRider)
            {
                rider.SetMode(drawnOnRoot ? ControlMode.OnFoot : mode, ridesBoat ? Boat : null);
            }
            else
            {
                var sr = _playerWalk.GetComponent<SpriteRenderer>();
                if (sr != null) sr.enabled = drawnOnRoot || onDeck;
            }

            var rb = _playerWalk.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.simulated = free;                                 // aboard (or airborne), the transform drives
                rb.linearVelocity = Vector2.zero;                    // no residual drift across the switch
            }
            // Drop the player's footprint collider while aboard so the hull collider can't bump the
            // frozen on-foot body. Restored on disembark. Dropped mid-boarding for the same reason: the
            // arc passes straight through the hull she is being boarded from.
            var col = _playerWalk.GetComponent<Collider2D>();
            if (col != null) col.enabled = free;

            // Ride the boat: parent to the PHYSICS ROOT while aboard (deck or helm) so the boat's drift
            // carries the player for free; stand free ashore. worldPositionStays keeps the handoff clean.
            if (Player != null)
            {
                Transform parent = ridesBoat ? Boat : null;
                if (Player.parent != parent) Player.SetParent(parent, worldPositionStays: true);
                if (!ridesBoat) Player.rotation = Quaternion.identity;   // never keep a hull tilt ashore
            }

            var deck = DeckWalk;
            if (deck != null)
            {
                // Bind whenever ABOARD, not only while deck-walking. The deck frame is what seats the
                // player on the hull (SnapPlayerToDeck → SnapTo), and the helm needs that seating too now
                // that the pilot is drawn — an unbound deck would silently no-op the snap and leave the
                // figure wherever a region hop dropped them. Binding a DISABLED controller is inert: it
                // stores two references and nothing else runs — which is also why a boarding move can
                // bind it purely to ASK where this hull's rail and seat are, without waking the walk.
                // Not while DRIVING: a driver is aboard a truck, and binding the deck frame to a boat they
                // are nowhere near would be a statement about the world that is simply untrue.
                if ((!onFoot && !driving) || inTransit) deck.Bind(Boat);
                deck.enabled = onDeck && !inTransit;
            }
        }

        /// <summary>Seat the player on the deck at a boat-relative (world-axis) spot, clamped to the deck
        /// bounds when a <see cref="DeckWalkController"/> is present (raw offset otherwise — tests).</summary>
        private void SnapPlayerToDeck(Vector2 boatRelative)
        {
            if (Player == null || Boat == null) return;
            var deck = DeckWalk;
            if (deck != null) deck.SnapTo(boatRelative);
            else Player.position = Boat.position + new Vector3(boatRelative.x, boatRelative.y, 0f);
        }

        /// <summary>
        /// ⭐ <b>Where boarding seats her, as a DECK-FRAME point</b> — x abeam to starboard, y along the
        /// keel toward the bow, honest hull metres. The same treatment <see cref="HelmDeckOffset"/> gets
        /// and for the same defect, found while measuring the helm's (2026-09-07) and fixed here.
        ///
        /// <para><b>What it was.</b> <see cref="_boardLocalOffset"/> was read as a WORLD-axis offset, so
        /// "0.4 m forward" was only forward on a hull pointing north. On the starter dory at her St
        /// Peters berth — lying bow-WEST — it meant 0.4 m to STARBOARD, which is 0.400 m against a
        /// walkable half-beam of 0.225 m: every boarding clamped hard onto whichever rail happened to be
        /// up-screen, on the seaward side, with the wharf behind her. Lying bow-SOUTH it put her 0.62 m
        /// ASTERN of where it meant to — on the tiller, 1.24 m of keel from the seat it was tuned as.</para>
        ///
        /// <para>Un-projected at north and re-projected through her live drawn heading, it is what its
        /// tooltip always claimed: amidships, on the centreline, a step forward of the helm, at every
        /// heading. Heading 0 is bit-identical, so neither scene's serialized value moves.</para>
        /// </summary>
        public Vector2 BoardDeckOffset()
            => DeckAreaMath.WorldToDeck(_boardLocalOffset, BoardSpotHeightMeters, 0f, HullBakeElevationDegrees);

        /// <summary>The boarding offset exactly as serialized — bow north, drawn metres, read-only. What
        /// <see cref="BoardDeckOffset"/> un-projects. Exposed (Phase B, 2026-09-19, C6) for the same guard
        /// as <see cref="HelmLocalOffset"/>: it starts her where boarding lands her, from the game's own
        /// number; both region scenes serialize the default (checked 2026-09-19).</summary>
        public Vector2 BoardLocalOffset => _boardLocalOffset;

        /// <summary>The height the boarding seat is authored at (m above the keel): none. The tuned
        /// offset is a screen measurement of the deck she steps down onto from the wharf, and 0 is the
        /// height it is un-projected and re-projected at — which is also what tells the deck walk WHICH
        /// floor it names on a hull that stacks several over that spot (Phase B, 2026-09-19): the one
        /// standing nearest this height, the lowest. Public (C6) so the reachability guard names the
        /// same floor.</summary>
        public const float BoardSpotHeightMeters = 0f;

        /// <summary>The boarding seat as a boat-relative WORLD (screen-axis) offset — the frame the deck
        /// walk and the vault's end point both speak.</summary>
        private Vector2 BoardBoatRelativeOffset()
            => DeckAreaMath.DeckToWorld(BoardDeckOffset(), BoardSpotHeightMeters,
                                        DeckWalkController.DrawnHeadingDegreesOf(Boat),
                                        HullBakeElevationDegrees);

        /// <summary>Seat the player where boarding lands her. ⚠ Deliberately not
        /// <c>SnapPlayerToDeck(_boardLocalOffset)</c>, for the reason
        /// <see cref="SnapPlayerToTheHelm"/> is not: the deck walk takes a boat-relative WORLD offset,
        /// and this one is authored with her bow north.
        ///
        /// <para>⭐ <b>On the floor the seat names</b> (Phase B, 2026-09-19): through
        /// <see cref="DeckWalkController.SnapToFloorAtHeight"/>, the same seed the vault's end asks
        /// (<see cref="BoardSeatWorld"/>). The plain snap took the first area under the seat in plan, and
        /// on both sport fishers that stood over the cockpit — she boarded onto the roof.</para></summary>
        private void SnapPlayerToTheBoardSpot()
        {
            var deck = DeckWalk;
            if (Player != null && Boat != null && deck != null)
                deck.SnapToFloorAtHeight(BoardBoatRelativeOffset(), BoardSpotHeightMeters);
            else SnapPlayerToDeck(BoardBoatRelativeOffset());
        }

        /// <summary>Seat the player ON the helm station. ⚠ Deliberately not
        /// <c>SnapPlayerToDeck(_helmLocalOffset)</c>, which is what the three call sites read until
        /// 2026-09-07: <see cref="DeckWalkController.SnapTo"/> takes a boat-relative WORLD offset, and
        /// the helm offset is authored with her bow north. Handing the raw field to it seated the pilot
        /// 1.3 m down-SCREEN of her origin whichever way she was pointing — off the tiller on every
        /// heading but one, and off the boat entirely on a hull lying athwart. The clamp onto the
        /// walkable deck then hid how far off it was.
        ///
        /// <para>⭐ <b>A measured station is stood on in three dimensions where the snap misses its
        /// floor</b> (Phase B, 2026-09-19): the screen offset's snap took the first area under the helm in
        /// plan, which is not the floor the helm stands on for the Convertible's flybridge helm, or the
        /// Skybridge's in the skylounge (R3). Wherever the snap leaves her on a different floor from the one
        /// nearest the station's HEIGHT as well as its plan, a cabin room or another deck area,
        /// <see cref="DeckWalkController.StandOnTheFloorNearest"/> stands her on that floor. Where the snap
        /// already has her on it, the snap stands (<see cref="DeckWalkController.StandsOnTheDeckAreaNearest"/>),
        /// because only the snap draws her ON the spot: the dory's station is her thwart, 0.2164 m above her
        /// sole, and stood on it her pilot was drawn 0.166 m below his seat (<c>DoryAboardPlayTests</c>,
        /// Phase C run). A hull with no station takes the snap it always took, bit for bit.</para></summary>
        /// <summary>Does a control re-assert re-seat the fisher on his boat? Always, unless the hop carried him
        /// aboard her (<paramref name="keepSeat"/>) AND he is in fact riding her (parented under her). PURE.</summary>
        public static bool ShouldReseatOnReassert(bool keepSeat, bool playerRidesBoat) => !(keepSeat && playerRidesBoat);

        private void SnapPlayerToTheHelm()
        {
            SnapPlayerToDeck(HelmBoatRelativeOffset());
            var deck = DeckWalk;
            if (Player != null && Boat != null && deck != null && TryHullHelmStation(out Vector3 station)
                && !deck.StandsOnTheDeckAreaNearest(station))
                deck.StandOnTheFloorNearest(station);
        }

        /// <summary>Wire the switcher in one call (tests / editor) and start on foot.</summary>
        public void Configure(PlayerWalkController playerWalk, BoatController boatController, Behaviour boatInput,
                              Transform dockZone, float zoneRadius, Transform disembarkPoint)
        {
            _playerWalk = playerWalk;
            _boatController = boatController;
            _boatInput = boatInput;
            _dockZone = dockZone;
            _zoneRadius = zoneRadius;
            _disembarkPoint = disembarkPoint;
            // ⭐ LAST, and load-bearing beyond "start on foot": the Mode setter republishes who holds the
            // helm, so re-wiring this switcher onto a different boat cannot leave the arbiter holding the
            // old one. Nothing else re-points _boatController — an in-place hull swap (the dev picker's
            // F-cycle, a purchase) keeps the same controller, which is the very identity registered.
            Mode = ControlMode.OnFoot;
        }

        /// <summary>Tune the helm station in one call (tests / editor): where the helm spot sits on the
        /// boat (the offset from her origin with her bow NORTH — see <see cref="HelmWorldPosition"/> for
        /// the frame) and the radius E must be pressed inside to take it.</summary>
        public void ConfigureHelm(Vector2 helmLocalOffset, float helmRadius)
        {
            _helmLocalOffset = helmLocalOffset;
            _helmRadius = helmRadius;
        }

        /// <summary>Tune the one interact VERB in one call (tests / editor feel sessions). Passing
        /// <paramref name="enabled"/> false restores the pre-M2-39 behaviour exactly — E is board / helm /
        /// step ashore and nothing else, whatever is registered.</summary>
        public void ConfigureInteractVerb(bool enabled, float arcDegrees)
        {
            _interactVerb = enabled;
            _interactArcDegrees = Mathf.Clamp(arcDegrees, 0f, 360f);
        }

        /// <summary>Tune the boarding MOVE in one call (tests / editor feel sessions). Passing
        /// <paramref name="enabled"/> false restores the instant reposition exactly, which is both the
        /// owner's A/B and the shape every pre-move caller of <see cref="TryInteract"/> still gets.</summary>
        public void ConfigureBoardingMove(bool enabled, float approachSpeed, float approachMaxSeconds,
                                          float vaultSeconds, float vaultHopMeters)
        {
            _boardingMove = enabled;
            _boardApproachSpeed = Mathf.Max(0.1f, approachSpeed);
            _boardApproachMaxSeconds = Mathf.Max(0f, approachMaxSeconds);
            _boardVaultSeconds = Mathf.Max(0.01f, vaultSeconds);
            _boardVaultHopMeters = Mathf.Max(0f, vaultHopMeters);
        }

        /// <summary>
        /// Re-point the dock-landing zone to ANOTHER region's mooring on a VS-22 travel — WITHOUT changing
        /// the control mode (you arrive in the new region still aboard / still on foot). The persistent
        /// switcher carries across the hop; the App RegionTravelCoordinator calls this so the tidy dock
        /// landing works at whichever region's wharf you're standing in. Null args are tolerated (a region
        /// simply has no dock landing until wired — you still step off at the boat onto land).
        /// </summary>
        public void SetDock(Transform dockZone, Transform disembarkPoint)
        {
            _dockZone = dockZone;
            _disembarkPoint = disembarkPoint;
        }

        // ---- lifecycle (greybox dev input) --------------------------------------------------

        /// <summary>Listen for a worked driver's door (ADR 0035). The Vehicles lane publishes; this
        /// answers. An EventBus subscription, NOT a Core service registration — the region-travel law about
        /// never relinquishing a service in OnDisable is about <see cref="GameServices"/> slots, and this
        /// is the ordinary subscribe/unsubscribe pair <c>CameraFollow</c> uses on the same bus.
        ///
        /// <para>🔴 …and, since 2026-09-02, for somebody else CARRYING her — see
        /// <see cref="_carriedAboard"/>. Subscribed HERE rather than lazily on the first press because
        /// <c>ArrivalOpening</c> publishes the signal inside its own <c>TryBegin</c>, long before the
        /// player touches a key: a listener that installs itself later never hears the one that
        /// matters. <c>BoardingWhileCarriedPlayTests.TheSwitcherIsAlreadyListening_WhenTheArrivalSeatsHer</c>
        /// asserts that rather than trusting this note.</para></summary>
        private void OnEnable()
        {
            EventBus.Subscribe<DriveSeatRequested>(OnDriveSeatRequested);
            EventBus.Subscribe<DriveSeatLeaveRequested>(OnDriveSeatLeaveRequested);
            EventBus.Subscribe<CarriedAboardChanged>(OnCarriedAboardChanged);
        }

        /// <summary>Torn down mid-move (scene teardown, a disabled rig): call the move off so it can hand
        /// back the interact key. A held <see cref="InteractionGate"/> outliving its holder is the one way
        /// this could wedge interaction off for the whole game. The interact candidate goes with it, for
        /// the same reason — nothing else republishes it, so a highlight would simply stay lit.
        ///
        /// <para>A driver is put back on their feet rather than left in a cab nothing is ticking: with this
        /// component gone there is nobody to read the wheel, nobody to seat them, and nobody to answer the
        /// key that would let them out.</para>
        ///
        /// <para>The <see cref="InteractActorProbe"/> goes too: this is the one publisher, so a stale actor
        /// left standing here would have <c>WorldInteractor</c>'s facing filter measuring from a player who
        /// is no longer anywhere. Clearing it returns the filter to "facing unknown", which passes
        /// everything — the degraded mode fails open, exactly as the contract says it must.</para></summary>
        private void OnDisable()
        {
            EventBus.Unsubscribe<DriveSeatRequested>(OnDriveSeatRequested);
            EventBus.Unsubscribe<DriveSeatLeaveRequested>(OnDriveSeatLeaveRequested);
            EventBus.Unsubscribe<CarriedAboardChanged>(OnCarriedAboardChanged);
            // ⚠ And FORGET that she was being carried. The flag is a refusal, and a refusal that
            // survives its own listener is worse than the bug it fixes: a switcher re-enabled while the
            // arrival has already published `true` would come back deaf AND blocked, leaving the player
            // permanently unable to board her own boat. Cleared here so the only way back into the
            // refusing state is a live subscription hearing a live signal.
            _carriedAboard = false;
            SettleBoardingMove();
            if (Mode == ControlMode.Driving) { ReleaseDriveInput(); AbandonDriving(); }
            InteractVerb.ClearCandidate();
            ClearOffer();
            InteractActorProbe.Clear();
        }

        /// <summary>
        /// Give the helm declaration back when this switcher is really gone — <b>OnDestroy, never
        /// OnDisable</b>. A region hop root-toggles whole scenes, so "disabled" happens constantly and
        /// does not mean "gone"; a Core registration relinquished there is wiped mid-crossing and the
        /// player comes out the other side with no helm. That is the house law for
        /// <see cref="GameServices"/> slots (<c>GameRoot.OnDestroy</c> is the reference), and this is
        /// one — the declaration behind <see cref="GameServices.HelmControl"/>.
        ///
        /// <para>Guarded on still owning it: if something else has since declared a different hull,
        /// clearing would take the helm off whoever is now at it.</para>
        /// </summary>
        private void OnDestroy()
        {
            if (ReferenceEquals(GameServices.Helm.PilotedHull, _boatController))
                GameServices.Helm.SetPilotedHull(null);
            if (ReferenceEquals(GameServices.Helm.PlayersBoat, _boatController))
                GameServices.Helm.SetPlayersBoat(null);
            if (ReferenceEquals(GameServices.Helm.BoatAtHand, _boatController))
                GameServices.Helm.SetBoatAtHand(null);
        }

        /// <summary>
        /// <b>THE PLAYER IS SCREEN-UPRIGHT WHENEVER THEY RIDE A BOAT</b> — in every mode, not only while
        /// deck-walking.
        ///
        /// <para>This is the invariant <see cref="ApplyPlayerFor"/> states for the ashore case
        /// (<c>if (!ridesBoat) Player.rotation = identity</c>) and that the fisher on deck has always had
        /// from <see cref="DeckWalkController"/>'s own LateUpdate stomp. The gap was the HELM: the switcher
        /// disables the deck walk there, so nothing squared the root, and the player object quietly inherited
        /// the rotation of the hull's physics body it is parented to. That cost nothing for as long as the
        /// figure at the helm was HIDDEN — and became the owner's 2026-08-07 defect the moment #445 drew the
        /// pilot, who then lay over further with every degree the boat turned (<i>"slowly lose reference and
        /// spin horizontally"</i>).</para>
        ///
        /// <para>It belongs here rather than in the rider because this is the component that PARENTED them to
        /// a rotating body, it is present in every rig (a rider is optional), and it therefore also covers
        /// anything else ever parked on the player. LateUpdate for the same reason the deck walk uses it: the
        /// hull's rotation is written by physics, so squaring in Update would be a step stale by the time
        /// anything is drawn. Idempotent and free when already square.</para>
        /// </summary>
        private void LateUpdate()
        {
            if (Mode == ControlMode.OnFoot || Player == null) return;

            // The DRIVER rides here rather than by parenting — see the drive block for why a child of a
            // despawnable vehicle is not survivable. LateUpdate because the truck's transform is written by
            // physics, so this is the first point in the frame where her position is final.
            if (Mode == ControlMode.Driving) RideVehicle();

            if (Player.rotation != Quaternion.identity) Player.rotation = Quaternion.identity;
        }

        /// <summary>
        /// LEAVE-THE-HELM DRIFT (boats-and-navigation.md §3 "leave the helm, work the rail"; Rod
        /// Fishing v2 §4.1 — you fish unmanned): while the player is ON DECK nobody is steering, but the
        /// sea keeps working the hull — she sets with the current, is shoved by the wind and slewed by
        /// the seakeeping (the weathervane the deck angler repositions against). The boat controller is
        /// deliberately DISABLED on deck (enabled == "helm is manned" for the presentation layers), so
        /// the mode owner ticks its unmanned force pass explicitly. This is the fix for the deck
        /// suppressing the drift entirely (controller off + mooring stowed = a hull frozen in glass).
        /// OnFoot keeps its mooring-rope drift (BoatMooring); Aboard keeps the manned FixedUpdate.
        /// </summary>
        private void FixedUpdate()
        {
            if (Mode == ControlMode.OnDeck && _boatController != null)
                _boatController.TickUnmannedDrift();
        }

        private void Update()
        {
            PublishBoatAtHand();

            // The SHELL is holding the world — the title page is up, or the pause menu is (M1 §7.8).
            // Stronger than the interaction gate below: time itself is stopped, so the controls are parked
            // rather than merely deaf. A pause you can sail through is not a pause.
            // Every early-out below drops the interact candidate as well as the hint: a diegetic highlight
            // left burning on a thing you can no longer act on teaches the player a lie (M2-39).
            if (ApplyShellInputBlock()) { ClearOffer(); InteractVerb.ClearCandidate(); ReleaseDriveInput(); return; }

            // A truck that has died under the driver (despawned by a region hop, a dev picker, a test).
            // Checked FIRST of everything below, because every branch after this may dereference the seat,
            // and an interface-typed reference does not see Unity's fake-null (see SeatAlive).
            if (Mode == ControlMode.Driving && !SeatAlive) AbandonDriving();

            // A boarding move owns the frame while it runs, and is ticked BEFORE the gate check because
            // it is holding that gate itself (see the boarding-move block above). Scaled time, so a pause
            // freezes the fisher mid-vault and resumes them there rather than teleporting them on.
            if (IsBoardingMove)
            {
                ClearOffer();
                InteractVerb.ClearCandidate();
                TickBoardingMove(Time.deltaTime);
                return;
            }

            // A modal dialogue (VS-21, world-content) owns the shared Interact key while it's up —
            // don't also board/disembark under it. Gate is a Core contract so neither lane references
            // the other (see InteractionGate). Hide our board/dock hint too while blocked.
            if (InteractionGate.IsBlocked)
            {
                ClearOffer();
                InteractVerb.ClearCandidate();
                ReleaseDriveInput();   // a modal owns the key; the truck brakes and waits
                return;
            }

            // The wheel, read before the press — so a frame that both steers and gets out does the
            // steering it was asked for and then stops, rather than driving a truck nobody is in.
            if (Mode == ControlMode.Driving) ReadDriveInput();

            var kb = Keyboard.current;
            if ((kb != null && kb.eKey.wasPressedThisFrame) || PadInput.Pressed(PadAct.Interact)) BeginInteract();
            // Q holds/roots the rope of a moored boat you're standing by (the mooring interaction).
            // Beside a cleat the same button is for the dock line that belongs there (DockLineHands).
            bool rope = (kb != null && kb.qKey.wasPressedThisFrame) || PadInput.Pressed(PadAct.Rope);
            if (!WorkTheDockLines(rope) && rope) ToggleMooring();

            // ⭐ WHO IS REACHING, published for anyone outside this lane who needs it. WorldInteractor's
            // facing filter is the first customer: it lives in HiddenHarbours.World, which may not name a
            // Player type (rule 4), so the actor this component already composes for the verb is relayed
            // through Core rather than reached for. One composition, one mode→context mapping, one facing.
            InteractActor actor = ActorNow();
            if (_playerWalk != null)
            {
                _playerWalk.TryGetComponent(out CarryHands actorHands);
                _playerWalk.TryGetComponent(out ClamBucket belt);
                actor = actor.WithCarriedCatch(actorHands, belt);
            }
            InteractActorProbe.Set(actor);

            // What the verb WOULD act on, republished only when it changes — the signal the diegetic
            // outline rides (M2-39; no screen-space prompt). Resolved after the press so the highlight
            // reflects the world the press left behind, not the one it found.
            //
            // ⚠ AND BEFORE UpdateOffer, WHICH READS THIS ANSWER. On deck the step-ashore offer stands
            // down when a fixture would take the press (AFixtureWouldTakeThePress), so these two run in
            // the order BeginInteract dispatches in — or the popup would be a frame behind the key, and
            // would name the dock on the very frame E opens the cabin door. Re-resolving inside
            // UpdateOffer would answer it too, and would be the second opinion about one press this
            // whole seam exists to prevent. The order is the fix; nothing here resolves twice.
            //
            // NOTHING is offered from inside a cab. The press there means "get out" and is answered by the
            // switcher before the verb is consulted, so a candidate resolved here could never be acted on
            // — and a highlight burning on something the player cannot reach teaches them a lie, which is
            // the one thing this signal must never do.
            // Looking at a wharf ladder from the deck, the press is the climb (BeginInteract), so no
            // fixture is highlighted and the popup offers the step ashore.
            if (_interactVerb && Mode != ControlMode.Driving)
            {
                if (LooksAtALadderAshore()) InteractVerb.ClearCandidate();
                else InteractVerb.PublishCandidate(ActorNow(), _interactArcDegrees);
            }
            else if (Mode == ControlMode.Driving) InteractVerb.ClearCandidate();

            UpdateOffer();
        }

        // ---- the shell's hold on the world (M1 §7.8) ----------------------------------------

        private bool _inputParked;
        private bool _walkWasEnabled;
        private bool _boatInputWasEnabled;

        /// <summary>
        /// Park or restore the player's controls to match <see cref="ShellFlow.WorldInputBlocked"/>.
        /// Edge-triggered — it touches the components only when the answer CHANGES, so a paused game is
        /// not re-disabling three behaviours every frame — and it restores exactly what it found, so a
        /// helm that was dead before the pause (nobody aboard) is not woken by resuming.
        ///
        /// <para>Deliberately parks the INPUT behaviours only, not <c>BoatController</c>: the hull keeps
        /// its drag and settles where the player left it, where a disabled controller would let a moving
        /// boat coast on forever at constant velocity behind the menu.</para>
        /// </summary>
        /// <returns>True while the shell holds the world — the caller does nothing else this frame.</returns>
        private bool ApplyShellInputBlock()
        {
            bool blocked = ShellFlow.WorldInputBlocked;
            if (blocked == _inputParked) return blocked;

            _inputParked = blocked;
            if (blocked)
            {
                _walkWasEnabled = _playerWalk != null && _playerWalk.enabled;
                _boatInputWasEnabled = _boatInput != null && _boatInput.enabled;

                if (_playerWalk != null) _playerWalk.enabled = false;
                if (_boatInput != null) _boatInput.enabled = false;
            }
            else
            {
                if (_playerWalk != null) _playerWalk.enabled = _walkWasEnabled;
                if (_boatInput != null) _boatInput.enabled = _boatInputWasEnabled;
            }
            return blocked;
        }

        // ---- the transit offer (what the interaction popup draws) ----------------------------

        /// <summary>
        /// <b>Would this press reach a registered fixture instead?</b> — the one question
        /// <see cref="UpdateOffer"/>'s deck branch has to ask before it offers the step ashore, now that
        /// <see cref="BeginInteract"/> asks the registry first there.
        ///
        /// <para><b>Read, never recomputed.</b> <see cref="InteractVerb.CurrentCandidateId"/> is the
        /// answer <see cref="InteractVerb.PublishCandidate"/> has already published THIS frame, from the
        /// same actor and the same arc the press uses — and it honours the very stand-downs
        /// (<see cref="InteractionGate"/>, <see cref="InteractActionClaim"/>) that
        /// <see cref="InteractVerb.TryPerform"/> does, which is what makes it exactly "would the press
        /// reach a fixture" rather than a near-enough proxy for it. Resolving again here would be the
        /// second, lagging opinion <see cref="InteractOffer"/>'s remarks forbid; the ORDER of the two
        /// calls in <see cref="Update"/> is what keeps it honest, and <c>InteractVerbPlayTests
        /// .AtAWharf_TheStepAshoreOFFER_StandsDownForTheFixture_AndComesBackWhenItLeavesReach</c> is the
        /// assertion that says so.</para>
        ///
        /// <para><b>The <c>_interactVerb</c> read is load-bearing, not belt-and-braces.</b> With the verb
        /// switched off the driver stops republishing the candidate at all, so the last id resolved
        /// before the switch would otherwise stand for ever and silently suppress the dock offer. Reading
        /// the same flag the press reads (<see cref="TryInteractCandidate"/>) is what makes the A/B
        /// restore the old behaviour exactly, popup included.</para>
        /// </summary>
        private bool AFixtureWouldTakeThePress
            => _interactVerb && !string.IsNullOrEmpty(InteractVerb.CurrentCandidateId);

        /// <summary>
        /// State this component's answer on the Core offer channel — <b>what the interact press would do
        /// with the player's whole body right now</b>, and the replacement for the screen-space
        /// "E: Board" / "E: Dock" label the 2026-08-19 ruling retired.
        ///
        /// <para><b>It decides nothing.</b> Every branch below is the same predicate
        /// <see cref="BeginInteract"/> and <see cref="TryInteract"/> already dispatch on, read in the same
        /// order — so the popup says what the press does, rather than holding a second opinion about it.
        /// That now includes the rung this component does NOT own: on deck the press goes to a resolving
        /// fixture before it steps the fisher ashore, so the step-ashore offer stands down for one
        /// (<see cref="AFixtureWouldTakeThePress"/>) and the verb's own line wins the popup by being the
        /// only offer left standing. No rank moved to arrange that — <see cref="InteractOfferSource"/> is
        /// still the dispatch order written down, and an offer nobody makes cannot outrank anything.
        /// The one thing this method adds is the <see cref="ControlMode.OnDeck"/> split between a wharf
        /// and a beach, which <see cref="CanStepAshore"/> already distinguishes and the old hint already
        /// said.</para>
        ///
        /// <para><b>Nothing is offered at the helm or from a cab.</b> Not because the press does nothing
        /// there — it does, it steps you back — but because the owner's ruling is that the boat's own
        /// instruments rule those two views, and a popup over a dash is the band coming back by the side
        /// door. <see cref="ControlMode.OnDeck"/> is NOT in that exclusion: the deck is a place you work,
        /// its offers are ordinary offers, and there is no dash up.</para>
        ///
        /// <para><b>Rule 7.</b> Every label is an interned literal from <see cref="ControlStrings"/> and
        /// the publish inside <see cref="InteractOffer"/> is edge-triggered, so a settled player costs a
        /// handful of predicate reads a frame and no allocation and no event traffic.</para>
        /// </summary>
        private void UpdateOffer()
        {
            string id = null, label = null;
            Vector2 at = Player != null ? (Vector2)Player.position : Vector2.zero;

            switch (Mode)
            {
                case ControlMode.OnFoot:
                    if (CanInteract())
                    {
                        id = ControlStrings.IdBoard;
                        label = ControlStrings.Board;
                        if (NoLadderAtTheLanding()) label = NoticeNoLadder;
                        at = BoatAnchor(at);
                    }
                    // In the water under a wall she may not climb here (2026-11-13): the popup points at
                    // the way up rather than standing silent beside a hull she is touching. Same
                    // precedent as NoticeNoLadder above — the line names where the press WILL work.
                    else if (WithinBoardReach() && BoardableNow() && !ClimbAllowedHere())
                    {
                        id = ControlStrings.IdFindLadder;
                        label = BoardingRefusalFor(ClimbAccessFromHere());
                        at = BoatAnchor(at);
                    }
                    break;

                case ControlMode.OnDeck:
                    // Helm, then the registry, then the step off — BeginInteract's own deck ladder, read
                    // in its own order. The middle rung is not offered from here: the verb states it
                    // itself on the Fixture slot, so all this branch owes it is to STAND DOWN. That now
                    // includes the helm's own line at a cabin door (2026-09-17): Transit outranks the
                    // Fixture slot, so a TakeHelm offer left standing there would hide the door's.
                    if (TakesTheHelmOnThisPress()) { id = ControlStrings.IdTakeHelm; label = ControlStrings.TakeHelm; }
                    // ⭐ …and the step off is offered only while she is LOOKING at it (2026-09-07). The
                    // offer appearing as you turn toward the wharf is how the facing rule teaches itself:
                    // the player reads the decision before making it, exactly as the washboard's own
                    // offer below does. Standing down when she looks away is not a refusal to say
                    // anything — it is the honest picture of a press that will do nothing.
                    else if (StepAshoreOnThisPress() && !AFixtureWouldTakeThePress)
                    {
                        id = ControlStrings.IdStepAshore;
                        // Planks read as planks whichever route found them — the authored dock zone or
                        // the probe that spots a wharf deck alongside a berth nobody marked (2026-09-03).
                        label = InDockZone() || LadderAlongside(out _) || PlanksWithinReach(out _)
                            ? ControlStrings.Dock : ControlStrings.StepAshore;
                        if (NoLadderAtTheLanding()) label = NoticeNoLadder;
                    }
                    // ⭐ …and the rail, last, exactly as BeginInteract ranks it (2026-09-02). Out on the
                    // washboard the offer names what the FACING will do, so the player reads the decision
                    // before making it rather than discovering it in the water.
                    // ⚠ Reached whenever the step-off above stood down — including when it stood down
                    // on the FACING. That is BeginInteract's own ladder, and the popup says what the
                    // press does or it is holding a second opinion about what E means.
                    else if (!AFixtureWouldTakeThePress && CanReachTheWashboard(out Vector2 outward))
                    {
                        // The rail is only hers to climb where the boarding rule says so (2026-11-13).
                        // At a railed edge "Go over the side" is never offered: with a ladder somewhere
                        // on this hull the popup points at it, and with none it says nothing.
                        BoardingAccess overTheSide = OverTheSideAccessFromHere();
                        bool mayLeaveHere = BoardingRuleMath.Allows(overTheSide);
                        if (!mayLeaveHere && (!_onWashboard || FacingOutboard(outward)))
                        {
                            if (overTheSide == BoardingAccess.FindAPoint)
                            {
                                id = ControlStrings.IdFindLadder; label = ControlStrings.FindTheLadder;
                            }
                        }
                        else if (!_onWashboard)
                        {
                            id = ControlStrings.IdWashboard; label = ControlStrings.StepOntoWashboard;
                        }
                        else if (FacingOutboard(outward))
                        {
                            id = ControlStrings.IdOverTheSide; label = ControlStrings.GoOverTheSide;
                        }
                        else
                        {
                            id = ControlStrings.IdBackOnDeck; label = ControlStrings.BackOnDeck;
                        }
                    }
                    break;

                // At the helm and behind a wheel the press still works — it just is not advertised here.
                // See the remarks: those two views belong to the instruments.
                case ControlMode.Aboard:
                case ControlMode.Driving:
                    break;

                // ⚠ NO default ARM, and unlike TryInteract's this one does not throw. ControlMode is an
                // append-only Core contract, and the two treatments are deliberately different: DISPATCH
                // must never guess what a new mode does, so it fails loudly; a PRESENTATION surface that
                // threw would take the whole frame down over a missing line of copy. A mode nobody has
                // given words to simply offers nothing, which is the honest picture of exactly that.
            }

            if (label == null) { ClearOffer(); return; }

            Vector2 from = Player != null ? (Vector2)Player.position : at;
            InteractOffer.Set(InteractOfferSource.Transit, id, label, at, (at - from).sqrMagnitude);
        }

        /// <summary>Where a transit offer POINTS — the boat you would climb onto, so the affordance lane
        /// has something to draw at, falling back to the player when there is no hull to name. Read live
        /// off the boat's transform, never stored: a moored dory rides her own swell.</summary>
        private Vector2 BoatAnchor(Vector2 fallback)
            => _boatController != null ? (Vector2)_boatController.transform.position : fallback;

        /// <summary>Offer nothing. Said out loud on every path that used to hide the hint — a feeder that
        /// merely went quiet would leave the popup naming a rail the player has walked away from (see
        /// <see cref="InteractOffer.Set"/>).</summary>
        private void ClearOffer() => InteractOffer.Clear(InteractOfferSource.Transit);
    }
}

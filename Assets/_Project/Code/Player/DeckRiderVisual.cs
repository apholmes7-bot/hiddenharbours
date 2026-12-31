using UnityEngine;
using UnityEngine.Rendering;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>THE CHARACTER RIDES THE BOAT</b> — and, at the helm, is actually THERE.
    ///
    /// <para>Two defects, one cause. On deck the fisher stood bolt upright on a hull that visibly rolled
    /// around them; at the helm they vanished altogether, and the dory rowed with disembodied oars. Both
    /// come from the same structural fact: the boat's rock is applied ONLY to its counter-rotated visual
    /// child (<see cref="BoatWaveMotion"/>), while the player is parented to the PHYSICS ROOT and has
    /// their world rotation stomped back to identity every frame by
    /// <see cref="DeckWalkController"/>. So the character can never inherit hull tilt by parenting — that
    /// is by design, not a bug. The boat's own answer is to put its rock on a VISUAL CHILD. This is the
    /// character doing exactly the same thing.</para>
    ///
    /// <para><b>What it draws (and does not).</b> It picks NO sprites. The character's cell is still chosen
    /// by the one authority, <see cref="IsoCharacterSprite"/> on the player root — same heading rule, same
    /// gait ladder, same sheets — and this component only tells it WHICH STANCE to ask for and MIRRORS the
    /// finished picture onto a child renderer it is free to lean and lift. That is why the haul animation,
    /// the rod fight and the fishing cycle ride the deck for free: they write the root renderer, and the
    /// mirror carries whatever is on it. Nothing here re-implements a facing, a frame or a sheet lookup.</para>
    ///
    /// <list type="bullet">
    ///   <item><b>OnDeck</b> → the <see cref="CharacterStance.Balance"/> stance (the rig's deck-balance
    ///   clip) while standing; an ordinary walk while crossing, because the def's ladder falls back to the
    ///   free body for a gait the stance never baked.</item>
    ///   <item><b>Aboard (the helm)</b> → the hull's OWN pilot stance, read off the boat visual asset
    ///   (<see cref="BoatVisualDef.PilotStanceFor"/>): oars for a pulled hull, wheel/tiller for a steered
    ///   one. Never decided here — that would be a content rule in code (rule 2). The facing is pinned to
    ///   the hull's DRAWN heading, because a pilot stands still while the boat turns under them and motion
    ///   alone would leave them staring the wrong way.</item>
    ///   <item><b>OnFoot</b> → completely inert. The child renderer is off, the root renderer is back on
    ///   and the stance is released, so the ashore fisher is byte-identical to before this existed.</item>
    ///   <item><b>Carried</b> (<see cref="Carry"/>, the Core <see cref="ICarriedFigure"/> seam) → a
    ///   PASSENGER on a hull she is not steering: the arrival's cape islander. The carrier states the
    ///   hull, the stand point, the stance, the heading and the speed, and she is drawn exactly as she is
    ///   on her own deck with those in place of this component's own reads: the same slot, the same ride
    ///   and the same figure, mesh or sprite. The switcher's mode is kept but does not unbind her, and
    ///   <see cref="Release"/> hands her back to whatever the switcher last said.</item>
    /// </list>
    ///
    /// <para><b>How the ride is read — TWO channels, because a deck moves in two ways.</b></para>
    /// <list type="number">
    ///   <item><b>The ROCK CYCLE.</b> The hull publishes the wave phase it is DRAWING its rock at
    ///   (<see cref="BoatWaveMotion.RockPhaseDegrees"/> — quantised to the baked frame on a sprite hull,
    ///   continuous on a mesh one), and <see cref="DeckRideMath.Ride"/> turns that into a lean and a
    ///   small lift with this component's own tuned amplitudes. That is the established shape:
    ///   <see cref="DoryOarLayer"/> rides the same rock the same way. A hull still on the LEGACY
    ///   transform rock publishes no phase — there is no cycle to publish — so the rider falls back to
    ///   the exact tilt that hull is applying to its visual
    ///   (<see cref="IBoatHullPresenter.VisualTiltDegrees"/>): a lean with no heave, honest rather than
    ///   invented.</item>
    ///   <item><b>The DISPLACED RIDE</b> (owner, 2026-08-11: the fisher <i>"stays static in space with a
    ///   rock animation but is not fixed to the same point on the bobbing boat deck"</i>). On a
    ///   displaced sea (ADR 0023 — the default) the whole boat is translated bodily by the water's lift
    ///   under her: metres, against the rock cycle's pixel or two, and therefore nearly all of what the
    ///   deck actually does. It was never in the read at all, so the fisher held her physics-root
    ///   altitude while the drawn deck bobbed past her. She now adds the hull's own
    ///   <see cref="IBoatHullPresenter.DrawnRideMeters"/> — <b>read, not recomputed</b>: the number the
    ///   hull reports having APPLIED, past the storm weight-filter (a stateful spring-damper — a second
    ///   instance here would agree only with itself, worst exactly when the sea is worst) and past her
    ///   own waterline settle, whose sink lives inside <see cref="MeshHullDriver"/> where this component
    ///   cannot see it. One sea, one sample, one spring, two riders.</item>
    /// </list>
    ///
    /// <para><b>Why the lean lands on the feet.</b> The child sits at localPosition zero and the character
    /// sheets are baked with the pivot on GROUND CONTACT, so a z-rotation of the child rotates the figure
    /// about the spot where they meet the deck. Lean without slide, for free, because of how the art was
    /// baked.</para>
    ///
    /// <para><b>ORIENTATION IS DERIVED, NEVER INHERITED OR ACCUMULATED</b> (owner playtest 2026-08-07:
    /// <i>"the sprite doesn't follow the orientation of the boat, they slowly lose reference and spin
    /// horizontally"</i>). A rider lives inside a frame that rotates — the boat's physics root — and there
    /// were two ways for that rotation to leak into the picture. Both are now closed by stating the pose
    /// from the authority every frame instead of letting anything compose:</para>
    /// <list type="number">
    ///   <item><b>The figure's screen ROTATION.</b> The lean is written as a WORLD rotation, not a local
    ///   one, so the drawn body is exactly the pose <see cref="DeckRideMath"/> asked for and nothing else.
    ///   Until this it was a local rotation on a child of the player root, and the player root is only
    ///   stomped upright by <see cref="DeckWalkController"/> — which the switcher DISABLES at the helm. So
    ///   the moment #445 made the pilot visible, the pilot inherited the hull's own z rotation and lay over
    ///   further with every degree she turned. (The switcher now keeps the root square in every aboard mode
    ///   as well; this is the belt to that braces, and the reason a future component parked on the player
    ///   cannot re-open it.)</item>
    ///   <item><b>The figure's FACING and GAIT.</b> <see cref="IsoCharacterSprite"/> reads both off its own
    ///   <c>localPosition</c>, which is right for a drifting hull and wrong for a TURNING one: a hull coming
    ///   about moves a motionless fisher in her frame with no step taken, so the measured velocity is an
    ///   artefact of the turn — it sweeps round as she turns and the facing chases it, which is the slow
    ///   horizontal spin. The rider therefore STATES both: the facing is
    ///   <see cref="DeckRiderFacingMath.CompassHeading"/> of (the fisher's own deck bearing) + (the hull's
    ///   drawn heading), and the speed is metres of DECK per second read off
    ///   <see cref="DeckWalkController.DeckLocalPosition"/> — a hull-frame quantity, so the hull's turn is
    ///   not in it at all. A fisher standing still now turns WITH the deck; one walking the deck faces
    ///   their walk.</item>
    /// </list>
    ///
    /// <para><b>Y-sort (ADR 0032).</b> The child copies the root renderer's <c>sortingOrder</c> every
    /// frame, which <c>YSortSprite</c> has just written from the player's world Y. So the rider keeps
    /// exactly the layering the visible on-deck player already had — no second policy, no parked constant,
    /// nothing new inside the decor band.</para>
    ///
    /// <para><b>Rules.</b> Visual-only: it reads the rock the boat already computed and writes nothing back
    /// (rule 5). Every amplitude is a serialized tunable and <see cref="_rideStrength"/> 0 restores the old
    /// bolt-upright read exactly, so the owner can A/B it (rule 6). No allocation on the hot path: the
    /// boat's COMPONENTS are resolved once per binding and survive a re-skin, and only the presenter —
    /// a POCO the skinner replaces outright — is re-read live, at one <c>GetComponent</c> a read
    /// (<see cref="LiveHull"/>, rule 7). Player references Boats already
    /// (<see cref="DeckWalkController"/> does the same presenter read), so no module gains an edge (rule 4).</para>
    /// </summary>
    [DisallowMultipleComponent]
    // A READER of everything: the hull's rock (BoatWaveMotion −120), the hull's drawn facing
    // (DirectionalBoatSprite −110), the character's own cell and the player's Y-sort order (both at the
    // default 0). Running last is what makes the mirror a mirror rather than a frame-late copy.
    [DefaultExecutionOrder(100)]
    public sealed class DeckRiderVisual : MonoBehaviour, ICarriedFigure, ICharacterFigureStand
    {
        [Header("Wiring (the builder sets these)")]
        [Tooltip("The CHILD renderer the on-deck / pilot figure is drawn into — the one thing here that " +
                 "may lean, because the player ROOT's rotation is stomped upright every frame by design. " +
                 "Null = this component is completely inert and the root renderer draws as it always did.")]
        [SerializeField] private SpriteRenderer _riderRenderer;

        [Tooltip("The player's own renderer — what draws them ashore, and the source the rider MIRRORS. " +
                 "Auto-resolved off this object if left empty.")]
        [SerializeField] private SpriteRenderer _bodyRenderer;

        [Tooltip("The character presenter that picks the cell. This component tells it which STANCE to " +
                 "ask for and which way to face; it never picks a sprite itself. Auto-resolved if empty.")]
        [SerializeField] private IsoCharacterSprite _character;

        [Tooltip("The player's deck walk — read ONLY for where the fisher stands in the HULL's own frame, " +
                 "which is what makes their facing and gait immune to the hull's turn. Auto-resolved off " +
                 "this object if left empty. Absent (a rig with no deck walk) = the fisher holds the facing " +
                 "they boarded with and is drawn standing, which is honest: nothing is walking them.")]
        [SerializeField] private DeckWalkController _deckWalk;

        [Header("Ride (how the deck moves its passenger — all tunable, rule 6)")]
        [Tooltip("Master strength of the whole ride. 0 = the character stands bolt upright on a rolling " +
                 "deck exactly as before this component existed (the owner's A/B); 1 = the tuned read.")]
        [SerializeField, Min(0f)] private float _rideStrength = 1f;

        [Tooltip("Peak ROLL of the deck under the character, in degrees — an ART FACT of the hull's baked " +
                 "rock cycle (the iso dory's rig bakes rollA 5.0, the same number DoryOarLayer leans her " +
                 "oars by). Not a feel knob: it says what the DECK does, and Footing below says how much of " +
                 "it the fisher takes.\n\n" +
                 "⚠️ THIS IS PER-HULL IN THE ART AND NOT YET PER-HULL IN THE DATA. Each rig declares its " +
                 "own ROCK block — dory 5.0, punt 4.2, sport skiff 3.8, console 3.4, lobster boat 2.8, " +
                 "Cape Islander 2.6, side dragger 2.0, stern trawler 1.6, coastal packet 1.3, tanker 0.85 " +
                 "— so this one number is exact for the dory (the start boat, and the only hull that draws " +
                 "a ROWING pilot) and increasingly generous on the bigger hulls, where a rider would lean " +
                 "further than the deck under them. Fixing it properly means a HullRock triple on " +
                 "BoatVisualDef that this reads per boat; the existing MotorRock* fields CANNOT be reused " +
                 "for it, because they carry the console's initialiser on 12 of the 14 shipped visuals " +
                 "(see BoatVisualDef.MotorMountLocalMeters' own warning about exactly that).")]
        [SerializeField] private float _deckRollDegrees = 5f;

        [Tooltip("Peak HEAVE of the deck in PIXELS at the sheets' resolution (the dory's rig bakes heaveA " +
                 "1.6) — reproduced exactly, because the character's feet are ON the deck. Gaining this " +
                 "down would sink them through the planking at the crest. Per-hull in the art: see the " +
                 "roll tooltip above.")]
        [SerializeField] private float _deckHeavePixels = 1.6f;

        [Tooltip("Screen-vertical travel at the peak of the deck's PITCH, in metres. Small: a ¾ view reads " +
                 "a bow-up/bow-down tip mostly as vertical movement at this scale. (The dory's rig states " +
                 "pitchA as a 3° ROTATION; what that costs in screen travel at a body standing amidships " +
                 "is the small number here, not the rotation itself.)")]
        [SerializeField] private float _deckPitchLiftMeters = 0.02f;

        [Tooltip("Pixels-per-unit the character/hull sheets import at (32) — converts the baked pixel " +
                 "heave into metres.")]
        [SerializeField, Min(1f)] private float _pixelsPerUnit = 32f;

        [Tooltip("How much of the deck's LEAN the character takes: 1 = bolted to it (a crate), 0 = perfectly " +
                 "upright whatever the sea does (the old bug). A fisher braces, so the tuned default is " +
                 "under half — the deck rolls 5° and they take about 3°. This is the runtime's stand-in " +
                 "for the rig's own counterLean, which needs a re-bake to draw properly.")]
        [SerializeField, Range(0f, 1f)] private float _footing = 0.6f;
        public float DeckFooting => Mathf.Clamp01(_footing * _rideStrength);

        [Tooltip("How much of the hull's DISPLACED RIDE the character takes — the sea lifting the whole " +
                 "boat bodily, which on any real sea is by far the biggest thing the deck does (the rock " +
                 "cycle above is a pixel or two of heave; this is metres).\n\n" +
                 "1 = their feet stay on the same plank, which is what a body standing on a deck does, and " +
                 "the tuned default. 0 = they hold station in space while the boat bobs under them — the " +
                 "owner's 2026-08-11 report, kept as the A/B for this term alone.\n\n" +
                 "It MULTIPLIES with Ride Strength above, so master 0 still restores the exact pre-rider " +
                 "picture. There is no bracing fraction on it: bracing is what a body does about the TILT " +
                 "of a deck, and no amount of it keeps a fisher at one altitude while the planking under " +
                 "their boots rises a metre.\n\n" +
                 "The value itself is never computed here — it is read back off the hull, which reports " +
                 "the ride she actually drew (post storm weight-filter, post waterline settle). " +
                 "Recomputing it would put a second copy of a stateful spring on the deck, and two " +
                 "springs agree only with themselves.")]
        [SerializeField, Min(0f)] private float _hullRideStrength = 1f;

        [Tooltip("How much of the hull's OWN applied attitude a rider on a mesh hull takes. 1 = she " +
                 "rides exactly what the picture is doing, which is the honest default; 0 stands her " +
                 "square on a rolling deck.\n\n" +
                 "It replaces the three amplitude knobs above ON THE MESH PATH ONLY. Those were a feel " +
                 "pass — 5 deg of lean, 1.6 px of heave — on numbers the hull never agreed with: the " +
                 "cape rocks 3.4 deg and 1.3 px, and in a FLAT CALM her transom point missed by 6.1 px " +
                 "and her foredeck by 5.5. A SPRITE hull keeps them, because her rock is the baked " +
                 "frame grid and a cosmetic lean is the only way a rider can share it.")]
        [SerializeField, Min(0f)] private float _hullMirrorStrength = 1f;

        [Header("Facing (which way the figure looks while aboard)")]
        [Tooltip("Deck-frame speed (m/s) below which a step is treated as noise and the fisher's DECK " +
                 "BEARING is held — so someone who stops keeps looking where they were going instead of " +
                 "snapping round. The deck-frame twin of IsoCharacterSprite's own heading floor, and the " +
                 "same small number for the same reason: the gait may read 'idle' while a real turn is " +
                 "still finishing.")]
        [SerializeField, Min(0f)] private float _deckStepMinSpeed = 0.05f;

        [Header("Pilot")]
        [Tooltip("Draw the character while they are AT THE HELM. Off restores the old behaviour (taking " +
                 "the helm hides the figure entirely) — kept as a switch because it is the single most " +
                 "visible change here and the owner may want to compare.")]
        [SerializeField] private bool _drawPilot = true;

        // ---- live state ---------------------------------------------------------------------------

        private ControlMode _mode = ControlMode.OnFoot;
        private Transform _boatRoot;

        // ⭐ CARRIED (see Carry). While set, the hull, the stand point, the stance and both holds are the
        // CARRIER's statement, and the switcher's own binding waits in _switcherRoot for Release.
        private bool _carried;
        private Transform _switcherRoot;
        private Vector3 _carriedStand;
        private CharacterStance _carriedStance;
        private float _carriedHeadingDegrees;
        private float _carriedSpeed;

        // The boat's components, resolved ONCE per binding (rule 7) — re-armed when the BOAT changes.
        // The PRESENTER is the exception: a hull swapped in place does not change the boat, so _hull is
        // only the bind-time fallback and every read goes through LiveHull(). See its remarks.
        private BoatWaveMotion _wave;
        private BoatController _boat;
        private IBoatHullPresenter _hull;
        private IHullTideRide _tide;
        private SortingGroup _hullGroup;   // her root group (ADR 0059): what a carried rider sorts over
        private bool _boatResolved;

        private Vector3 _riderBaseLocalPosition;
        private bool _baseCached;
        private bool _riding;

        // WHERE THE FISHER IS LOOKING, relative to the deck (0 = at the bow). The one piece of facing state
        // there is, and it is deliberately in the HULL's frame: the hull's turn cannot touch it, so composing
        // it with her drawn heading every frame carries the fisher round with the boat and never drifts.
        private float _deckBearingDegrees;
        private bool _facesWork;
        private float _workHeadingDegrees;

        /// <summary>On the deck he faces this compass heading until <see cref="EndFaceWork"/>: his hand is at
        /// something (<see cref="PlayerHandActs"/>).</summary>
        internal void FaceWork(float headingDegrees) { _facesWork = true; _workHeadingDegrees = headingDegrees; }

        /// <summary>He faces the way he walks again; until he walks, the way he was facing.</summary>
        internal void EndFaceWork() => _facesWork = false;

        // Last frame's hull-frame stand point, for the deck-frame velocity the bearing and the gait are read
        // from. Un-seeded (_deckTracked false) on the first riding frame and after any re-bind, so a SNAP
        // onto the deck is never read as one enormous stride.
        private Vector2 _lastDeckLocal;
        private bool _deckTracked;

        // THE OCCLUSION CHANNEL (see ApplyOcclusion). One property block, reused; the id is written
        // only when it CHANGES, which is twice a voyage rather than twice a second.
        private MaterialPropertyBlock _occluderBlock;
        private Material _occluderMaterial;
        private IBoatHullPresenter _occupiedHull;
        private float _occluderIdWritten;
        private float _occluderTopWritten;
        private bool _occluderBlockValid;
        /// <summary>The deck slot this rider holds on <see cref="_occupiedHull"/>, or -1. Claimed
        /// once on boarding and held until they step off — not per frame, so nothing can shuffle
        /// underneath them while they stand there.</summary>
        private int _occupantSlot = -1;

        /// <summary>
        /// The boat ROOT whose cabin the fisher is currently inside, as an entity id, or <c>default</c>
        /// for "on deck". Written ONLY by <see cref="CabinEntered"/> / <see cref="CabinLeft"/>.
        ///
        /// <para>⚠️ <b>Deliberately NOT cleared by <see cref="StandDown"/> or <c>OnDisable</c>.</b> The
        /// cabin's own state survives a root toggle because root-toggling is how a region hop works
        /// (ADR 0038 proposal 4); a rider that forgot she was below at the same moment would put the hull
        /// back to hiding a fisher who is inside it, at every boundary crossed while below. It is a
        /// paired-signal fact, and it is cleared by its pair — or by the boat it names ceasing to be the
        /// one under her feet (see <see cref="BelowDecks"/>).</para>
        /// </summary>
        private EntityId _belowHullId;

        /// <summary>The shader property the occluding hull id is written to, and the shader that
        /// reads it. Named here rather than reached for through Art, which Player may not reference
        /// (rule 4) — a shader name is a string contract, and this is the one place it is spelled on
        /// this side of the seam.</summary>
        private const string OccludedSpriteShader = "HiddenHarbours/DeckOccludedSprite";
        private static readonly int DeckOccluderIdProperty = Shader.PropertyToID("_HHDeckOccluderId");
        /// <summary>The top of the hull's fore-id block. The discard is a RANGE — an occupant is
        /// hidden by every band nearer than their own — so writing the low id without this one
        /// leaves an empty range and hides nobody.</summary>
        private static readonly int DeckOccluderIdTopProperty =
            Shader.PropertyToID("_HHDeckOccluderIdTop");

        /// <summary>The control mode this rider is presenting (set by the <see cref="ControlSwitcher"/>).</summary>
        public ControlMode Mode => _mode;

        /// <summary>True while the RIDER is drawing the character — i.e. aboard with a child renderer
        /// wired. False ashore, and false on any rig that has no rider child (where the root renderer
        /// draws exactly as it always did). The claim the PlayMode tests read.</summary>
        public bool IsDrawing => _riding;

        /// <summary>The stance being asked of the character right now — <see cref="CharacterStance.Free"/>
        /// ashore. For tests / tooling.</summary>
        public CharacterStance RequestedStance { get; private set; } = CharacterStance.Free;

        /// <summary>The ride pose applied to the rider child last tick. For tests / tooling.</summary>
        public DeckRidePose Pose { get; private set; } = DeckRidePose.Level;

        /// <summary>Where the fisher is looking RELATIVE TO THE DECK (degrees; 0 = at the bow, +90 = to
        /// starboard). Only their own walking changes it — the hull's turning cannot. For tests / tooling.</summary>
        public float DeckBearingDegrees => _deckBearingDegrees;

        /// <summary>The compass heading of the hull PICTURE this rider is reading RIGHT NOW — the quantity
        /// a presenter cached across a hull swap silently pins to north. For tests / tooling.</summary>
        public float HullDrawnHeadingDegrees => DrawnHeadingDegrees();

        /// <summary>
        /// <b>Is the fisher below, in the cabin of the hull she is standing on?</b> — ADR 0038's third
        /// consequence, as a state this component owns.
        ///
        /// <para>Both halves are required, and the second is the guard: the cabin that was entered must be
        /// the boat this rider is bound to. More than one boat can carry a cabin, and a dev tool or a
        /// scripted beat may put somebody below on one the player is nowhere near. It also self-heals — a
        /// hull destroyed with the occupant inside publishes no <see cref="CabinLeft"/> (there is nothing
        /// left to publish it), and the live root compare simply stops matching.</para>
        /// </summary>
        public bool BelowDecks =>
            _belowHullId != default && _boatRoot != null &&
            _boatRoot.gameObject.GetEntityId() == _belowHullId;

        /// <summary>The displaced ride the hull under this fisher reports she is DRAWING right now
        /// (world metres) — the term their lift carries on top of the rock cycle. Read off the same
        /// live presenter <see cref="ReadRide"/> uses, so a test comparing the two is comparing the
        /// rider against the hull rather than against a second opinion. For tests / tooling.</summary>
        public float HullDrawnRideMeters
        {
            get
            {
                IBoatHullPresenter hull = LiveHull();
                return hull != null ? hull.DrawnRideMeters : 0f;
            }
        }

        /// <summary>True when a rider child is wired at all. A rig without one is legal and inert.</summary>
        public bool HasRider => _riderRenderer != null;

        /// <summary>True while somebody else is carrying this fisher (<see cref="Carry"/>): a passenger on
        /// a hull she is not steering. For tests / tooling.</summary>
        public bool IsCarried => _carried;

        // ------------------------------------------------------------------ the mesh-figure seam
        //
        // ⭐ ONE PUBLICATION, TWO CONSUMERS. Everything below is already computed for the sprite
        // path and for the hull's twelve-slot deck-occupant protocol; it is exposed, not recomputed.
        // The mesh presenter (ADR 0044 d) reads these and NEVER claims a slot, publishes a stand
        // point or derives a heading of its own — a second authority for where the player is
        // standing is exactly how the two paths would come to disagree, and then only one of them
        // could be right.

        /// <summary>The deck slot this rider holds on the hull she is aboard, or -1.</summary>
        public int DeckOccupantSlot => _occupantSlot;

        /// <summary>The id of hull geometry standing in FRONT of her, as the slot handed it back this
        /// frame. 0 ashore, below decks, or on a hull that cannot answer.</summary>
        public float DeckOccluderId => _occluderIdWritten;

        /// <summary>The top of that id range — the pair is a RANGE test, not a compare.</summary>
        public float DeckOccluderIdTop => _occluderTopWritten;

        /// <summary>Where she is standing, in the hull's rig frame and in metres, exactly as published
        /// to the occupant slot: <c>(deck x, deck y, deck height)</c>. This is the point the mesh
        /// figure is placed at, so the mesh and the occlusion ranking can never part company.</summary>
        public Vector3 DeckStandRigLocal { get; private set; }

        /// <summary>The sprite renderer the ride pose is applied to — the frame a mesh figure hangs
        /// its own transform off, so it inherits the rock, the sway and the lift for free.</summary>
        public Transform RiderTransform => _riderRenderer != null ? _riderRenderer.transform : null;

        /// <summary>The sprite whose stance, gait, facing and frame ARE the figure's inputs.</summary>
        public IsoCharacterSprite Character => _character;

        /// <summary>True while the ABOARD figure is drawing and the rider's sprite is therefore held
        /// disabled. Aboard only: ashore the player's mesh hides her body by
        /// <see cref="Renderer.forceRenderingOff"/> instead, publishes that itself, and this reads
        /// false. False on every frame of the sprite path.</summary>
        public bool SpriteSuppressed { get; private set; }

        /// <summary>
        /// <b>Where her body is DRAWN, against the gameplay root</b>, in world metres, this frame. Aboard,
        /// the root stays on the hull's LEVEL deck (no tide, no rock) while the body she is drawn with
        /// rides the hull's picture: the mesh figure stands under the posed mesh, and the rider sprite
        /// sits at its ride pose plus the tide. Whatever is drawn IN HER HANDS is posed off the root and
        /// adds this (<c>CarryHands</c>, the fight's rod and held fish), so it is drawn where her hands
        /// are drawn. The rod the owner saw floating (2026-11-13) was posed off the root alone.
        ///
        /// <para>Stated every <see cref="Apply"/>, never accumulated, and zero whenever she is not
        /// aboard: ashore her figure, mesh or sprite, stands at the root's own pivot.</para>
        /// </summary>
        public Vector2 DrawnBodyOffset { get; private set; }

        /// <summary>The tide's screen rise the rider sprite was drawn with this frame, in metres
        /// (<see cref="IHullTideRide.ScreenRiseNow"/>): the drop the hull's picture takes at low water,
        /// applied by <see cref="BoatWaveMotion"/>. 0 while not aboard, on a hull that does not ride the
        /// tide, and at the level her picture was struck at.</summary>
        public float TideRiseMeters { get; private set; }

        /// <summary>The root's own sprite: the body she is drawn with whenever the rider is not.
        /// Published for the ashore mesh, which hides it by <see cref="Renderer.forceRenderingOff"/>
        /// while it draws and never touches <c>enabled</c>; that stays <see cref="StandDown"/>'s
        /// alone.</summary>
        public SpriteRenderer BodyRenderer => _bodyRenderer;

        /// <summary>
        /// Is her body drawn on the root while the rider is not drawing her? False INSIDE something:
        /// at a helm (the pilot-hiding rule) and in a cab. The ONE statement of that rule.
        /// <see cref="StandDown"/> writes the body's <c>enabled</c> from it, and the ashore mesh reads
        /// it BEFORE StandDown runs in the same <see cref="Apply"/>. That is why it is a rule and not
        /// a read of <c>enabled</c>: the read would be last frame's answer.
        /// </summary>
        public bool BodyShownOnRoot => _mode != ControlMode.Aboard && _mode != ControlMode.Driving;

        /// <summary>
        /// How many times she has been RE-SEATED: every <see cref="SetMode"/>, every
        /// <see cref="Carry"/> that boards her and every <see cref="Release"/> that sets her down.
        /// Each is a change of place the switcher or a carrier states (a landing, a region's arrival,
        /// the end of a passage), and the ashore mesh counts one as an ARRIVAL: a figure the id pool
        /// refused asks again there, never per frame. It draws nothing.
        /// </summary>
        public int ReseatCount { get; private set; }

        /// <summary>
        /// The hull presenter under her RIGHT NOW — the same answer <see cref="LiveHull"/> gives the
        /// occupant slot, published so a figure can find the drawing renderer without opening a second
        /// search of the scene.
        ///
        /// <para>One resolver, two consumers. If the mesh figure ever hung off its own lookup, a boat
        /// re-skinned under her feet would move the occluder and leave the figure on the old hull, and
        /// the two would be right about different boats.</para>
        /// </summary>
        public IBoatHullPresenter LiveHullPresenter => LiveHull();

        /// <summary>
        /// Hand the rider a figure that draws INSTEAD of the sprite, or null to give the sprite back.
        ///
        /// <para>Null is the shipped state and the default, and with it every write below is the write
        /// that was there before — which is what makes the toggle-0 plate byte-identical rather
        /// than merely similar.</para>
        /// </summary>
        public void SetFigureOverride(ICharacterFigure figure) => _figure = figure;

        private ICharacterFigure _figure;

        // The stand the figure is posed from — every member a READ of what is published above, so the
        // interface adds a spelling, not an authority (ADR 0044's 2026-09-17 amendment moved the seam
        // into Core so the cast can stand on it too). Explicit, so this class's own surface is unchanged.
        IsoCharacterSprite ICharacterFigureStand.FigureCharacter => _character;

        Transform ICharacterFigureStand.FigureHull
        {
            get
            {
                IBoatHullPresenter hull = LiveHull();
                return hull != null ? hull.Visual : null;
            }
        }

        Vector3 ICharacterFigureStand.FigureStandRigMetres => DeckStandRigLocal;

        float ICharacterFigureStand.FigureDeckBearingDegrees => _deckBearingDegrees;

        // ---- wiring -------------------------------------------------------------------------------

        /// <summary>Wire the rider in one call (the editor builder / tests).</summary>
        public void Configure(SpriteRenderer riderRenderer, SpriteRenderer bodyRenderer,
                              IsoCharacterSprite character)
        {
            _riderRenderer = riderRenderer;
            _bodyRenderer = bodyRenderer;
            _character = character;
            _baseCached = false;
            _occluderBlockValid = false;   // a different renderer carries a different property block
            EnsureOccludableMaterial();
        }

        /// <summary>Tune the ride in one call (tests / editor feel sessions). <paramref name="hullRide"/>
        /// is the DISPLACED-RIDE share and defaults to the shipped 1 (feet on the plank); pass 0 for the
        /// A/B that isolates the rock cycle.</summary>
        public void ConfigureRide(float rideStrength, float deckRollDegrees, float deckHeavePixels,
                                  float deckPitchLiftMeters, float pixelsPerUnit, float footing,
                                  float hullRide = 1f)
        {
            _rideStrength = Mathf.Max(0f, rideStrength);
            _deckRollDegrees = deckRollDegrees;
            _deckHeavePixels = deckHeavePixels;
            _deckPitchLiftMeters = deckPitchLiftMeters;
            _pixelsPerUnit = Mathf.Max(1f, pixelsPerUnit);
            _footing = Mathf.Clamp01(footing);
            _hullRideStrength = Mathf.Max(0f, hullRide);
        }

        /// <summary>
        /// The control mode changed — the <see cref="ControlSwitcher"/> hands it here rather than this
        /// component listening on the bus, so the swap is deterministic and ordered with the rest of the
        /// boarding transition (the same way the deck controller is bound and enabled).
        ///
        /// <para><paramref name="boatRoot"/> is the boat's PHYSICS ROOT while aboard and null ashore.</para>
        /// </summary>
        public void SetMode(ControlMode mode, Transform boatRoot)
        {
            _mode = mode;
            _switcherRoot = boatRoot;
            // ⚠ A CARRIED passenger keeps the hull she is standing on. The switcher re-asserts its mode
            // after a region hop whatever else is happening, and its boat is not the one under her, so
            // unbinding here would stand her figure down mid-passage. Release() restores this binding.
            if (!_carried) Rebind(boatRoot);
            // Every transition re-seats the fisher (BoardDeck / TakeHelm / LeaveHelm all snap them), so the
            // deck-frame step measured across one is a TELEPORT, not a stride. Drop the track and let the
            // next tick re-seed both it and the bearing.
            _deckTracked = false;
            ReseatCount++;
            StateContext();   // the presenter must not pick one cell from the OLD mode
            Apply();
        }

        /// <summary>
        /// ⭐ <b>A PASSENGER, STATED BY WHOEVER IS CARRYING HER</b> (<see cref="ICarriedFigure"/>). The
        /// arrival is the carrier: she stands on the skipper's hull, not her own, and walks a cabin and a
        /// deck the switcher knows nothing about.
        ///
        /// <para>The owner's report (2026-09-18: <i>"character was not mesh on intro boat"</i>) was this
        /// method's absence. The opening wrote her stance and holds straight onto the sprite and never
        /// bound this rider, so <see cref="Aboard"/> read false, the mesh presenter was told she was
        /// ashore, and the sheets drew her the whole way in. Carried, she is aboard on the carrier's word:
        /// the same slot, ride and figure as on her own deck, with the carrier's stand point, stance,
        /// heading and speed in place of the deck walk's. That walk is not hers on somebody else's
        /// boat.</para>
        ///
        /// <para>The holds are also written straight through, so a rig with no rider child, or a rider
        /// switched off, still draws her braced and facing the right way on the sheets. That is the path
        /// that shipped. Called from the carrier's <c>Update</c>, before this component's
        /// <see cref="StateContext"/> at order 100 states the same values again.</para>
        /// </summary>
        public void Carry(Transform hullRoot, Vector3 standRigLocalMetres, CharacterStance stance,
                          float headingDegrees, float speedMetresPerSecond)
        {
            // A carrier holds this through the seam, a plain C# reference that outlives the object, so a
            // rig destroyed mid-passage (a scene unload, a fixture's teardown) must answer nothing.
            if (this == null) return;
            bool boarding = !_carried || _boatRoot != hullRoot;
            _carried = true;
            _carriedStand = standRigLocalMetres;
            _carriedStance = stance;
            _carriedHeadingDegrees = headingDegrees;
            _carriedSpeed = Mathf.Max(0f, speedMetresPerSecond);

            if (_character != null)
            {
                _character.Stance = stance;
                _character.HoldHeading(headingDegrees);
                _character.HoldSpeed(_carriedSpeed);
            }

            if (!boarding) return;
            // Carried aboard, or across to another hull: bind her, and draw her on it THIS frame. The
            // arrival's first carry lands inside its own spawn, and one frame of the wrong drawer is one
            // frame too many.
            Rebind(hullRoot);
            _deckTracked = false;
            ReseatCount++;
            StateContext();
            Apply();
        }

        /// <summary>
        /// Set her down (idempotent). The stance goes back to free and both holds to her own motion.
        /// ReleaseHeading KEEPS the last heading held, so she steps off looking where she was looking.
        /// The rider goes back to whatever the switcher last said. Ashore that is OnFoot and no boat, so
        /// this stands the rider down: the mesh figure stops and the body renderer draws again.
        /// </summary>
        public void Release()
        {
            if (!_carried) return;
            _carried = false;
            if (this == null) return;   // destroyed with her rig: nothing left to hand back (see Carry)

            if (_character != null)
            {
                _character.Stance = CharacterStance.Free;
                _character.ReleaseHeading();
                _character.ReleaseSpeed();
            }
            RequestedStance = CharacterStance.Free;

            Rebind(_switcherRoot);
            _deckTracked = false;
            ReseatCount++;
            StateContext();
            Apply();
        }

        /// <summary>Bind the rider to a boat's physics root, or to none.</summary>
        private void Rebind(Transform boatRoot)
        {
            if (_boatRoot == boatRoot) return;
            // The boat we are LEAVING must be told her deck is empty before we forget her — a
            // stranded occupant would keep her splitting her own image, hiding the next thing
            // that ever stands in front of her, with nobody aboard to explain it.
            ClearDeckOccupant();
            _boatRoot = boatRoot;
            _boatResolved = false;    // a different boat — re-find her rock, her helm and her skin
        }

        private void Awake()
        {
            if (_bodyRenderer == null) _bodyRenderer = GetComponent<SpriteRenderer>();
            if (_character == null) _character = GetComponent<IsoCharacterSprite>();
            if (_deckWalk == null) _deckWalk = GetComponent<DeckWalkController>();
            EnsureOccludableMaterial();
        }

        private void OnEnable()
        {
            // ADR 0038's third consequence arrives here. The cabin never writes this rider's properties
            // (Boats may not name Player, rule 4); it says what happened and this answers.
            EventBus.Subscribe<CabinEntered>(OnCabinEntered);
            EventBus.Subscribe<CabinEntryLandingEntered>(OnEntryLandingEntered);
            EventBus.Subscribe<CabinLeft>(OnCabinLeft);

            StateContext();
            Apply();
        }

        /// <summary>Hand the picture back on teardown: the child goes dark and the body renderer resumes
        /// under the pre-rider rule. A rider torn down mid-voyage therefore degrades to exactly the
        /// behaviour that shipped before it existed — never to nobody drawing at all.
        ///
        /// <para>⚠️ The subscriptions come and go with the enable, the house pattern for a bus listener —
        /// but <see cref="_belowHullId"/> deliberately does NOT: see its own remarks. Being below is a
        /// fact about the world, not about whether this renderer happened to be switched on.</para></summary>
        private void OnDisable()
        {
            EventBus.Unsubscribe<CabinEntered>(OnCabinEntered);
            EventBus.Unsubscribe<CabinEntryLandingEntered>(OnEntryLandingEntered);
            EventBus.Unsubscribe<CabinLeft>(OnCabinLeft);
            StandDown();
        }

        /// <summary>She went below on some hull. Held as an id, not acted on here: the answer is read
        /// live in <see cref="ApplyOcclusion"/>, so a cabin entered on a boat this rider is not bound to
        /// changes nothing and needs no filtering at the door.</summary>
        private void OnCabinEntered(CabinEntered e) => _belowHullId = e.HullId;

        private void OnEntryLandingEntered(CabinEntryLandingEntered e) => _belowHullId = e.HullId;

        /// <summary>…and came back out. Guarded on the hull that was entered, so a second boat's door
        /// closing cannot put this fisher back on deck.</summary>
        private void OnCabinLeft(CabinLeft e)
        {
            if (e.HullId == _belowHullId) _belowHullId = default;
        }

        /// <summary>
        /// <b>STATE THE CONTEXT, in Update — before the presenter chooses a cell.</b>
        ///
        /// <para>The stance, the facing and the travelling speed are INPUTS to
        /// <see cref="IsoCharacterSprite"/>, and it consumes them in its own <c>LateUpdate</c> at execution
        /// order 0 — before this component's 100. Written from here they would always be read one frame
        /// late: a hull turning at 6°/frame draws her pilot a whole 45° facing bucket behind herself,
        /// which is exactly what a PlayMode test measuring the turn caught. (That lag has been there since
        /// the pilot was first drawn; it was invisible because nothing had asked the question.)</para>
        ///
        /// <para>Update is the honest place for it: the hull's drawn heading is computed LIVE off her
        /// transform, and physics has already run for the frame, so the number here is the same one
        /// LateUpdate would see. The MIRROR still runs in <see cref="LateUpdate"/> at order 100 — that
        /// half must be last, or it copies a stale cell. Inputs early, picture late.</para>
        /// </summary>
        private void Update() => StateContext();

        private void LateUpdate() => Apply();

        // ---- the one path ------------------------------------------------------------------------

        /// <summary>
        /// Tell the character presenter what it is standing on: which stance to ask for, which way the
        /// figure is looking, and how fast they are really travelling. It still owns every sheet decision.
        ///
        /// <para>Exactly ONCE per frame — <see cref="TrackDeckStep"/> measures a step against last frame's
        /// hull-frame position, and a second call in the same frame would read that step as zero and report
        /// a standing fisher. <see cref="SetMode"/> may call it out of turn, but a transition drops the
        /// track first, so that path takes the seed branch and measures nothing.</para>
        ///
        /// <para>The OCCLUSION is stated here for the same reason the facing is: the hull's own drawer
        /// composes her split in LateUpdate at execution order 0, before this component's 100, so an
        /// occupant written from there would be a frame stale — and at the moment somebody steps aboard
        /// or ashore, a frame stale is a frame of the wrong picture.</para>
        /// </summary>
        private void StateContext()
        {
            if (!Aboard() || _riderRenderer == null || !isActiveAndEnabled) return;

            ResolveBoat();
            ApplyOcclusion();

            if (_character == null) return;
            RequestedStance = StanceForMode();
            _character.Stance = RequestedStance;
            ApplyFacing();
        }

        /// <summary>Is a figure being drawn on a boat right now? Carried always; on deck always; at the
        /// helm only with the pilot switched on.</summary>
        private bool Aboard()
            => _carried || _mode == ControlMode.OnDeck || (_mode == ControlMode.Aboard && _drawPilot);

        /// <summary>Where she is standing, in the hull's rig metres: the carrier's stated point while
        /// carried, an interior helm anchor when the published helm has no reachable deck, otherwise
        /// the deck walk's point at its deck height. The ONE read the occupant slot, the mesh figure's
        /// placement and the ride's lever arm all take.</summary>
        private Vector3 StandPointRigLocal()
        {
            if (_carried) return _carriedStand;
            if (TrySeatedHelm(out _, out Vector3 seatedFloor)) return seatedFloor;
            if (_mode == ControlMode.Aboard && _boat != null && _boat.Hull != null)
            {
                var visual = _boat.Hull.Visual;
                var deck = visual != null ? visual.Deck : null;
                if (deck != null && deck.HasHelmStation)
                {
                    var station = new Vector2(deck.HelmStationLocalMeters.x, deck.HelmStationLocalMeters.y);
                    bool stationOnDeck = false;
                    if (deck.Areas != null)
                    {
                        foreach (DeckArea area in deck.Areas)
                        {
                            if (area != null && area.Kind == DeckAreaKind.Deck && DeckAreaMath.Contains(area, station))
                            {
                                stationOnDeck = true;
                                break;
                            }
                        }
                    }
                    if (!stationOnDeck && visual.Interior != null && visual.Interior.Anchors != null)
                    {
                        foreach (var anchor in visual.Interior.Anchors)
                            if (anchor != null && anchor.Id == "helm") return anchor.ReachPoint;
                    }
                }
            }
            if (_deckWalk == null) return Vector3.zero;
            Vector2 stand = _deckWalk.DeckLocalPosition;
            return new Vector3(stand.x, stand.y, _deckWalk.DeckHeightMeters);
        }

        /// <summary>The same choice drives the floor origin and mesh clip; missing art keeps both
        /// on the standing route rather than putting a standing body on the seated origin.</summary>
        /// <para>A hull steered from a TILLER seat (<see cref="BoatVisualDef.SeatsAtTiller"/>: the dory
        /// with her motor) takes its clip and floor origin from her tiller station instead of her
        /// seated-helm fields; the same art gate applies to both.</para>
        private bool TrySeatedHelm(out string state, out Vector3 floorOrigin)
        {
            state = null;
            floorOrigin = default;
            if (_carried || _mode != ControlMode.Aboard || _boat == null || _boat.Hull == null) return false;
            var visual = _boat.Hull.Visual;
            if (visual == null) return false;
            bool tiller = visual.SeatsAtTiller(_boat.Hull.Propulsion);
            string key = tiller ? visual.Tiller.SeatedState : visual.SeatedHelmState;
            var config = GameServices.Config;
            var presenter = _figure as DeckRiderMeshPresenter;
            var skin = presenter != null ? presenter.EffectiveSkin : _character?.Visual?.Skin;
            if (string.IsNullOrEmpty(key) ||
                config == null || !config.MeshCharacter || skin == null ||
                _character == null || _character.IsSuspended ||
                !skin.DrawsAsMesh(key) || !skin.TryGetClip(key, out _))
                return false;
            // A figure kept off the tiller (a dressed villager the tiller arm would pass through) keeps the
            // standing route, as missing art does.
            if (tiller && skin.KeptOffTheTiller) return false;
            state = key;
            floorOrigin = tiller ? visual.Tiller.FloorOriginLocalMeters : visual.SeatedHelmFloorOrigin;
            if (tiller && MovingSeat(out Vector3 movedFloor, out _)) floorOrigin = movedFloor;
            return true;
        }

        /// <summary>Where the helm sits this frame on a hull whose seat moves with the tack (a dinghy);
        /// false on every other. Looked up when the hull's visual changes, never per frame.</summary>
        private bool MovingSeat(out Vector3 floorOrigin, out float bearing)
        {
            floorOrigin = default;
            bearing = 0f;
            if (_boat == null || _boat.Hull == null || _boat.Hull.Visual == null || _boat.Hull.Visual.SailRig == null)
                return false;
            if (_movingSeat == null || (_movingSeat is Object seat && seat == null))
                _movingSeat = _boat.GetComponent<IMovingHelmSeat>();
            return _movingSeat != null && _movingSeat.TryGetHelmSeat(out floorOrigin, out bearing);
        }

        private IMovingHelmSeat _movingSeat;

        public string SeatedHelmStateKey => TrySeatedHelm(out string state, out _) ? state : null;

        // The rest request names a particular bunk. Leave the walker's feet at the wake
        // point and move only the posed mesh, in the same frame as the rocking mattress.
        internal bool TryBunkPose(out Vector3 local, out float yaw)
        {
            local = default;
            yaw = 0f;
            if (!SleepFlow.HoldsTheWorld || _carried || _mode != ControlMode.OnDeck ||
                _boat == null || _boat.Hull == null) return false;
            var request = SleepFlow.Request;
            var visual = _boat.Hull.Visual;
            if (!request.Aboard || request.BoatHullId != _boat.Hull.Id || visual == null ||
                visual.BunkMounts == null || visual.Interior == null || visual.Interior.Anchors == null ||
                _deckWalk == null || !_deckWalk.InsideCabin) return false;
            foreach (var a in visual.Interior.Anchors)
            {
                if (a == null || !a.HasBunkGeometry || string.IsNullOrEmpty(a.Id) ||
                    !request.BedId.EndsWith(a.Id, System.StringComparison.Ordinal)) continue;
                local = a.MattressCentre - Vector3.forward * visual.BunkMounts.SleepBedZ;
                yaw = Vector2.SignedAngle(Vector2.up, a.PillowEnd - a.MattressCentre);
                return true;
            }
            return false;
        }

        // HullWalkRigExtractor moves the room's faces forward in depth by the diagonal
        // of the shell bounds. On a hull enclosing the whole room, the mesh has those
        // same bounds. Keep this independent of the stand point used for interaction.
        internal float RoomDepth
        {
            get
            {
                if (_carried || _boat == null || _boat.Hull == null) return 0f;
                var visual = _boat.Hull.Visual;
                if (visual == null || visual.HullMesh == null) return 0f;
                bool inside = _mode == ControlMode.OnDeck && visual.WalkUsesRoomDepth &&
                              _deckWalk != null && _deckWalk.InsideCabin;
                if (!inside && !(_mode == ControlMode.Aboard && visual.HelmUsesRoomDepth)) return 0f;
                var mesh = visual.HullMesh.Mesh;
                return mesh != null ? mesh.bounds.size.magnitude : 0f;
            }
        }

        /// <summary>Present the character for the current mode. Idempotent and cheap — safe to call from
        /// the mode switch and from every LateUpdate.</summary>
        private void Apply()
        {
            // ⭐ THE FIGURE IS TICKED HERE, AND ONLY HERE. StateContext() ran in Update() and has
            // already published this frame's stance, deck bearing and stand point; this is LateUpdate.
            // So the figure reads finished values, not last frame's — and it reads them at the same
            // seam the sprite does, which is the whole point of there being one authority.
            //
            // It is told whether she is aboard rather than asked to work it out, because "aboard" is
            // this component's word and a second opinion about it is a second bug.
            EnsureMeshFigure();
            bool aboard = Aboard() && _riderRenderer != null && isActiveAndEnabled;
            if (_figure != null) _figure.PoseFigure(this, aboard);

            if (!aboard)
            {
                StandDown();
                return;
            }

            if (!_baseCached)
            {
                _riderBaseLocalPosition = _riderRenderer.transform.localPosition;
                _baseCached = true;
            }

            ResolveBoat();

            // (1) MIRROR the finished picture. Everything the body renderer carries travels — the cell
            //     (whoever wrote it: the iso skin, the haul animation, the rod fight), the Y-sorted order,
            //     the flip and any tint — so there is exactly one place the character's look is decided.
            if (_bodyRenderer != null)
            {
                _riderRenderer.sprite = _bodyRenderer.sprite;
                _riderRenderer.sortingLayerID = _bodyRenderer.sortingLayerID;
                _riderRenderer.sortingOrder = _bodyRenderer.sortingOrder;
                _riderRenderer.flipX = _bodyRenderer.flipX;
                _riderRenderer.color = _bodyRenderer.color;
                if (_bodyRenderer.enabled) _bodyRenderer.enabled = false;   // one figure, not two
            }
            SortOnCarrierHull();
            // ONE FIGURE, NOT TWO — the same rule the body renderer is disabled under, one level
            // up. A mesh figure that has taken the draw holds the sprite off; with no override the
            // expression collapses to the enable that was always here.
            bool suppress = _figure != null && _figure.DrawsInsteadOfSprite;
            SpriteSuppressed = suppress;
            if (_riderRenderer.enabled == suppress) _riderRenderer.enabled = !suppress;

            // (2) RIDE. The rock the hull is drawing, in the rider's own tuned amplitudes.
            DeckRidePose pose = ReadRide();
            Pose = pose;
            // ⚠ SWAY as well as lift. The pose gained a lateral term because the hull's roll and pitch
            // swing an off-centre deck point SIDEWAYS, and a vertical-only offset cannot follow it —
            // 5.5 px of it at the cape's foredeck in a flat calm. 0 on the sprite path, so that write
            // is byte-identical to what it was.
            //
            // (3) THE TIDE. The hull's picture rides it — BoatWaveMotion applies HullTideRide's screen rise
            //     to her visual, even with the sea's master strength at 0 — and this root does not, so a
            //     rider drawn without it stood on the deck the hull had at the level her picture was
            //     struck at: 1.5 m above it at a spring low. It is not part of the ride POSE: the tide is
            //     where the hull IS drawn, not a cosmetic motion, so no ride strength scales it.
            //     (Read through UnityEngine.Object, so a destroyed boat's ride reads as no tide, not a throw.)
            float tide = (_tide as Object) != null ? _tide.ScreenRiseNow() : 0f;
            TideRiseMeters = tide;
            _riderRenderer.transform.localPosition =
                _riderBaseLocalPosition + new Vector3(pose.SwayMeters, pose.LiftMeters + tide, 0f);
            // WORLD rotation, not local: the drawn figure's screen orientation IS the pose and nothing else.
            // A local write would compose the lean onto whatever the player root happens to be carrying, and
            // aboard that root is a child of the hull's ROTATING physics body — which is how the pilot came
            // to lie over further with every degree she turned. See the class doc's ORIENTATION note.
            _riderRenderer.transform.rotation = Quaternion.Euler(0f, 0f, pose.RollDegrees);
            _riding = true;

            // (4) WHERE SHE IS DRAWN, for whatever is in her hands: the mesh figure's feet while it has the
            //     draw, otherwise the rider sprite's pivot, just written.
            Transform drawnFeet = suppress && _figure.PresentationRoot != null
                ? _figure.PresentationRoot
                : _riderRenderer.transform;
            Vector3 offset = drawnFeet.position - transform.position;
            DrawnBodyOffset = new Vector2(offset.x, offset.y);
        }

        /// <summary>
        /// <b>THE BOAT DRAWS OVER HER OWN CREW</b> — owner playtest 2026-08-07: <i>"rider/player sprites
        /// visible THROUGH closed cabins"</i> on hulls with a cockpit and doors.
        ///
        /// <para><b>Why sorting could never have fixed it.</b> The figure is Y-sorted in the decor band
        /// (ADR 0032) and the hull composes at her own whole-object slot beneath it, so the fisher is drawn
        /// over the WHOLE boat — wheelhouse included. Dropping her under the hull instead would hide her
        /// entirely, which is the pre-#445 behaviour the owner asked to be rid of. Neither order is right,
        /// because sorting is per OBJECT and the question is per PIXEL: a wheelhouse roof is in front of a
        /// figure inside it and the deck under their boots is behind them, in the same picture.</para>
        ///
        /// <para><b>So the hull answers it, where the answer already lives.</b> A mesh hull's facet pass
        /// runs against a private z-buffer; handed the fisher's stand point in her own rig metres, she marks
        /// every fragment nearer the camera than that point with a second id, and this renderer's shader
        /// discards where it reads it. Per pixel, at any heading, on every hull in the fleet, with no
        /// authored cabin footprint and no per-hull tuning — the geometry that is genuinely in front of the
        /// fisher is exactly the geometry that covers them.</para>
        ///
        /// <para><b>The stand point is the FEET</b>, and a single depth is the right model for a billboard
        /// whose base is there: the figure is a vertical plane at that depth, so anything nearer covers it
        /// and anything farther does not. The hull's own planking is at the same depth and stays behind
        /// (the compare is strict). Hull-frame all the way — <c>DeckLocalPosition</c> plus the height of
        /// the deck under them — so a rocking, turning, sailing boat needs no re-projection here at all.</para>
        ///
        /// <para><b>…AND GOES QUIET WHILE SHE IS BELOW</b> (ADR 0038's third consequence). Stepping
        /// through a cabin door changes which geometry is in front of the fisher: she is now INSIDE the
        /// house that was hiding her, and the room is drawn over the hull in her place. So while
        /// <see cref="BelowDecks"/> she is published as an occupant who is aboard but not to be hidden,
        /// and both ids go to 0. The cabin does not reach in and write them — it publishes
        /// <c>CabinEntered</c>/<c>CabinLeft</c> and this component owns the answer, because these two
        /// properties belong to the player's renderer and Boats may not name Player (rule 4).</para>
        ///
        /// <para>Cleared the moment the rider stands down, and 0 on any hull that cannot answer (a sprite
        /// hull, a greybox boat), where the shader is inert and the figure draws exactly as before.</para>
        /// </summary>
        private void ApplyOcclusion()
        {
            // A hull re-skinned under the player's feet (the dev picker does exactly that) hands us a
            // NEW presenter for the same boat — which is why this reads the LIVE host and not the
            // bind-time field. Let the old one go first, or she keeps splitting an image nobody is
            // standing in front of.
            IBoatHullPresenter hull = LiveHull();
            if (_occupiedHull != null && !ReferenceEquals(_occupiedHull, hull)) ClearDeckOccupant();

            float occluderId = 0f, occluderTop = 0f;
            if (hull != null)
            {
                // PUBLISH THEN CONSULT, in that order and every frame. The id handed back depends on
                // this rider's DEPTH RANK among everything else standing on the same deck — gear, a
                // trap stack, a second hand — so it cannot be known until where they stand has been
                // published. The claim itself is held, not retaken: only the first frame aboard pays.
                //
                // The claim is re-asserted every frame, and that is not waste: it is IDEMPOTENT (an
                // owner who already holds a slot gets the same index back, at the cost of a dozen
                // reference compares), and it is what makes the rider survive a hull being disabled
                // and re-enabled under her — that empties every slot and takes a fresh id block, and
                // a rider clinging to the index she was given before would go on writing into a slot
                // that is no longer hers and quietly stop being hidden by anything.
                IDeckOccupantSlots slots = hull.DeckOccupants;
                _occupantSlot = slots.Claim(this);
                if (_occupantSlot >= 0)
                {
                    // ⭐ BELOW DECKS, THE ANSWER INVERTS (ADR 0038's third consequence). The whole
                    // mechanism above says "this much of the boat is in FRONT of the fisher, so hide her
                    // behind it" — and the moment she steps through the cabin door that stops being true
                    // of the house she is now inside. So she is published as an occupant who is aboard
                    // but NOT to be hidden, which is the case the slot contract already names, and both
                    // ids fall to 0: the shader's own early-out, and the same pair StandDown writes.
                    //
                    // The slot itself is KEPT, not released. She is still standing on that deck in the
                    // hull's own frame, releasing and re-claiming across a doorway would churn the depth
                    // ranking of everything else aboard, and holding it means coming back out restores
                    // her exact id with no reclaim to lose.
                    bool below = BelowDecks;

                    // Held as well as published: the mesh figure is PLACED at this point, and
                    // taking it from anywhere but the line that feeds the slot would be the second
                    // authority this seam exists to avoid.
                    DeckStandRigLocal = StandPointRigLocal();
                    slots.Set(_occupantSlot, this, DeckStandRigLocal, !below);
                    if (!below)
                    {
                        occluderId = slots.OccluderId(_occupantSlot);
                        occluderTop = slots.OccluderIdTop;
                    }
                }
                _occupiedHull = hull;
            }
            WriteOccluderId(occluderId, occluderTop);
        }

        /// <summary>
        /// <b>A PASSENGER SORTS WITH THE HULL SHE STANDS ON.</b> On his own boat the switcher parents the
        /// player to her physics root, so his figure is inside her <see cref="SortingGroup"/> and the whole
        /// boat, with him aboard, sorts as one object (ADR 0059). A carrier does not parent him (the hull
        /// may be a region's and he is the persistent core's), so the mirrored Y-sort would rank him
        /// against her group as if he stood beside her, and anywhere forward of her waterline pivot her
        /// whole picture drew over him: the hand who vanished on a skipper's deck.
        ///
        /// <para>So while carried he draws at least one yield rung over her group, the order her own rule
        /// (<see cref="HullSorting"/>) leaves for "what stands on her". What should hide him is still her
        /// geometry, per pixel, through the occupant slot and the occluding shader, exactly as on his own
        /// deck. Never lower than his own Y-sort, so a frame that already drew him over her is unchanged.
        /// A rider already inside her hierarchy, or a hull with no group, is left alone. Ints only.</para>
        /// </summary>
        private void SortOnCarrierHull()
        {
            if (!_carried || _hullGroup == null || _boatRoot == null) return;
            if (_riderRenderer.transform.IsChildOf(_boatRoot)) return;
            int layer = _hullGroup.sortingLayerID;
            int own = _riderRenderer.sortingLayerID == layer ? _riderRenderer.sortingOrder : int.MinValue;
            int order = CarriedSortingOrder(own, _hullGroup.sortingOrder);
            if (_riderRenderer.sortingLayerID != layer) _riderRenderer.sortingLayerID = layer;
            if (_riderRenderer.sortingOrder != order) _riderRenderer.sortingOrder = order;
        }

        /// <summary>The order a carried rider draws at over a hull whose group sorts at
        /// <paramref name="hullGroupOrder"/>, given her own Y-sorted <paramref name="ownOrder"/> on the same
        /// layer: never under the hull she stands on, never lower than her own sort. Pure.</summary>
        public static int CarriedSortingOrder(int ownOrder, int hullGroupOrder)
            => Mathf.Max(ownOrder, hullGroupOrder + SortingBands.HullYieldRungs);

        /// <summary>Name of the child the rider draws into, as the persistent core's builder makes it.</summary>
        public const string RiderChildName = "DeckRider";

        /// <summary>
        /// Give a player rig the deck rider the persistent core's player is built with, if it has none: a
        /// disabled child sprite renderer named <see cref="RiderChildName"/> and this component wired to it,
        /// the body renderer and the character presenter. For a stand-in rig (a region scene's editor-only
        /// dev core) that would otherwise have no way to be drawn on a hull. Idempotent; a rig that already
        /// has a wired rider is returned untouched. Null when there is no body renderer to mirror.
        /// </summary>
        public static DeckRiderVisual EnsureOn(GameObject player)
        {
            if (player == null) return null;
            var wired = player.GetComponentInParent<DeckRiderVisual>();
            if (wired != null && wired.HasRider) return wired;
            var rider = player.GetComponent<DeckRiderVisual>();
            var body = player.GetComponent<SpriteRenderer>();
            if (body == null) return rider;

            var child = new GameObject(RiderChildName);
            child.transform.SetParent(player.transform, false);
            var sr = child.AddComponent<SpriteRenderer>();
            sr.sortingLayerID = body.sortingLayerID;
            sr.sortingOrder = body.sortingOrder;   // re-mirrored every frame off the body
            sr.enabled = false;
            if (rider == null) rider = player.AddComponent<DeckRiderVisual>();
            rider.Configure(sr, body, player.GetComponent<IsoCharacterSprite>());
            return rider;
        }

        /// <summary>Tell whichever hull we last stood on that her deck is empty. Held as its own
        /// reference rather than read off <see cref="_hull"/>, because the two part company exactly
        /// when it matters: a boat swapped under the player's feet, and a rider torn down after the
        /// presenter has already been re-resolved.</summary>
        private void ClearDeckOccupant()
        {
            if (_occupiedHull == null) return;
            // RELEASED, not just set inactive: a slot held by a rider who has gone is one the next
            // thing to stand on that deck cannot have, and twelve boardings would exhaust the hull.
            if (_occupantSlot >= 0) _occupiedHull.DeckOccupants.Release(_occupantSlot, this);
            _occupantSlot = -1;
            _occupiedHull = null;
        }

        /// <summary>Push the occluding id onto the rider's renderer through a property block — per
        /// renderer, no material instancing, no allocation after the first frame (rule 7). Skipped
        /// entirely while the value has not changed, which is every frame but the two either side of
        /// boarding.</summary>
        private void WriteOccluderId(float occluderId, float occluderTop)
        {
            if (_riderRenderer == null) return;
            if (_occluderIdWritten == occluderId && _occluderTopWritten == occluderTop
                && _occluderBlockValid) return;

            _occluderBlock ??= new MaterialPropertyBlock();
            _riderRenderer.GetPropertyBlock(_occluderBlock);
            _occluderBlock.SetFloat(DeckOccluderIdProperty, occluderId);
            _occluderBlock.SetFloat(DeckOccluderIdTopProperty, occluderTop);
            _riderRenderer.SetPropertyBlock(_occluderBlock);
            _occluderIdWritten = occluderId;
            _occluderTopWritten = occluderTop;
            _occluderBlockValid = true;
        }

        /// <summary>
        /// Give the rider child the material that CAN be occluded, once, at wake-up.
        ///
        /// <para><b>Built here rather than wired by the builder</b> so that every rig — the shipped
        /// persistent core, an older scene, a test fixture — gets it without a re-run, and so the
        /// component that owns the id also owns the shader that reads it. Owned and destroyed here,
        /// with <c>HideAndDontSave</c>, the same discipline the hull renderer's own materials keep.</para>
        ///
        /// <para><b>A missing shader is not fatal and must never be.</b> If it cannot be found (a
        /// player build that stripped it, a broken import) the rider keeps whatever material it had
        /// and simply draws un-occluded — the picture that shipped before this existed. A magenta
        /// fisher would be far worse than a fisher visible through a cabin.</para>
        /// </summary>
        private void EnsureOccludableMaterial()
        {
            if (_riderRenderer == null) return;

            if (_occluderMaterial == null)
            {
                Shader shader = Shader.Find(OccludedSpriteShader);
                if (shader == null)
                {
                    Debug.LogWarning($"[DeckRiderVisual] Shader '{OccludedSpriteShader}' not found — " +
                                     "the on-deck figure will draw through the boat's own " +
                                     "superstructure (the pre-fix picture). Nothing else is affected.");
                    return;
                }
                _occluderMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            // Assigned every time this runs, not only when the material was just built: Configure may
            // hand us a DIFFERENT renderer (a re-wired rig, a test fixture), and the material has to
            // follow the renderer rather than the other way round.
            if (_riderRenderer.sharedMaterial != _occluderMaterial)
                _riderRenderer.sharedMaterial = _occluderMaterial;
        }

        private void OnDestroy()
        {
            if (_occluderMaterial == null) return;
            if (Application.isPlaying) Destroy(_occluderMaterial);
            else DestroyImmediate(_occluderMaterial);
            _occluderMaterial = null;
        }

        /// <summary>
        /// State which way the figure looks, and how fast they are really travelling.
        ///
        /// <para><b>On deck</b> the facing is composed: the fisher's own DECK BEARING (moved only by their
        /// own walking, measured in the hull's frame) plus the hull's DRAWN heading. So a fisher standing
        /// still turns with the boat, and one walking the deck faces their walk — and because both terms are
        /// re-read from the authority every frame there is no delta anywhere for drift to accumulate in.</para>
        ///
        /// <para><b>At the helm</b> the bearing is the station's, read off the hull's visual asset
        /// (<see cref="BoatVisualDef.PilotDeckBearingDegrees"/>): the bow at a wheel or tiller, the stern
        /// at the oars (a rower sits facing aft). The deck walk is disabled there, so there is no step to
        /// read anyway.</para>
        ///
        /// <para><b>Ashore</b> nothing is held and the presenter's own motion read stands untouched.</para>
        ///
        /// <para>With no boat at all — which cannot happen while aboard, but a torn-down rig can reach it —
        /// nothing is held and the presenter reads motion as it always did.</para>
        /// </summary>
        private void ApplyFacing()
        {
            if (_carried)
            {
                // ⭐ CARRIED: the carrier's compass heading and floor speed are the truth. The deck
                // bearing is DERIVED from them against the hull picture, not tracked, because the mesh
                // figure is yawed by the bearing and the sheets by the heading, and both must show the
                // same face. The switcher's deck walk is not hers on this boat.
                _deckBearingDegrees = _boatRoot != null
                    ? DeckRiderFacingMath.DeckBearingFor(_carriedHeadingDegrees, DrawnHeadingDegrees())
                    : 0f;
                _deckTracked = false;
                _character.HoldHeading(_carriedHeadingDegrees);
                _character.HoldSpeed(_carriedSpeed);
                return;
            }

            if (_boatRoot == null)
            {
                _character.ReleaseHeading();
                _character.ReleaseSpeed();
                return;
            }

            float hullHeading = DrawnHeadingDegrees();
            float deckSpeed = 0f;

            if (_mode == ControlMode.OnDeck)
            {
                TrackDeckStep(hullHeading, out deckSpeed);
                // Reaching for something he faces that, not the small step he shifts to get to it.
                if (_facesWork) _deckBearingDegrees = DeckRiderFacingMath.DeckBearingFor(_workHeadingDegrees, hullHeading);
            }
            else
            {
                // At the helm: the station's own facing (the hull's answer: the bow at a wheel, the
                // stern at the oars), and a body that is not travelling.
                _deckBearingDegrees = PilotDeckBearingForMode();
                _deckTracked = false;
            }

            _character.HoldHeading(DeckRiderFacingMath.CompassHeading(hullHeading, _deckBearingDegrees));
            _character.HoldSpeed(deckSpeed);
        }

        /// <summary>
        /// The compass heading of the hull PICTURE the fisher is standing on — quantised for a sprite
        /// compass, continuous for a mesh hull, and the physics heading for a boat wearing neither.
        ///
        /// <para>Deliberately the same three-way read as <see cref="DeckWalkController"/>'s own, because the
        /// two must agree: the deck walk clamps the fisher onto the deck of the hull drawn at this heading,
        /// and the facing composed here is what that fisher is drawn looking along. A second, differently
        /// sourced heading would put the figure on one hull and facing along another.</para>
        /// </summary>
        private float DrawnHeadingDegrees()
        {
            IBoatHullPresenter hull = LiveHull();
            if (hull != null) return hull.DrawnHeadingDegrees();
            return _boatRoot != null
                ? DirectionalBoatSprite.HeadingDegreesFromBow(_boatRoot.up)
                : 0f;
        }

        /// <summary>
        /// <b>The presenter for the hull worn RIGHT NOW</b> — the host's when there is one, else the one
        /// resolved at bind. The same live read as <see cref="DeckWalkController"/>'s own <c>LiveHull()</c>,
        /// and it must STAY the same read, for the reason <see cref="DrawnHeadingDegrees"/> gives — the
        /// walk and the rider have to agree about which hull is under the fisher.
        ///
        /// <para>Live, because the dev hull picker re-skins a boat <i>in place</i>: the BOAT ROOT never
        /// changes, so <see cref="ResolveBoat"/> never re-arms and a presenter cached once per binding
        /// would go on answering for a hull that is no longer drawn.</para>
        ///
        /// <para>Silently, which is what made it worth pinning: a dead
        /// <see cref="MeshHullPresenter"/> returns heading 0 (north) by its null-tolerant contract rather
        /// than throwing, so the fisher would simply stop turning with the boat — and would keep marking
        /// her occupant on a hull nobody stands on, leaving the new one unable to draw over her crew.</para>
        ///
        /// <para>One <c>GetComponent</c> per read and no allocation (rule 7) — the cost every other
        /// consumer of this seam already pays (<see cref="BoatCleats"/>, the deck containers).</para>
        /// </summary>
        /// <summary>
        /// Add the mesh presenter the first time the switch is on AND this character actually has a
        /// baked skin — never before.
        ///
        /// <para><b>This is what makes toggle 0 byte-identical rather than nearly so.</b> With
        /// <c>GameConfig.MeshCharacter</c> off the component is not merely inert, it does not exist:
        /// nothing is added, <c>_figure</c> stays null, and every expression that mentions a figure
        /// collapses to the line that was there before this PR. There is no code path in the off state
        /// that the shipped build did not already run.</para>
        ///
        /// <para>It is done here rather than in the editor builder on purpose: adding it to the player
        /// prefab would commit a scene change to ship a switch that defaults to off, and would put the
        /// mesh path in front of everyone the moment the asset loaded.</para>
        /// </summary>
        private void EnsureMeshFigure()
        {
            if (_figure != null) return;
            GameConfig config = GameServices.Config;
            if (config == null || !config.MeshCharacter) return;
            if (_character == null) return;
            CharacterVisualDef visual = _character.Visual;
            if (visual == null || visual.Skin == null) return;
            // The presenter registers itself through SetFigureOverride in OnEnable.
            gameObject.AddComponent<DeckRiderMeshPresenter>();
        }

        private IBoatHullPresenter LiveHull()
        {
            if (_boatRoot == null) return _hull;
            var host = _boatRoot.GetComponent<BoatHullPresenterHost>();
            return (host != null && host.Presenter != null) ? host.Presenter : _hull;
        }

        /// <summary>
        /// Read this tick's step in the HULL's own frame and turn it into the fisher's deck bearing and their
        /// honest travelling speed.
        ///
        /// <para>The hull frame is the whole trick: the walkable polygons live in it, so a heading change
        /// costs a standing fisher exactly zero deck-frame movement — which is precisely the property the
        /// world-frame read lacked. Metres of DECK per second is also the number the gait should be chosen
        /// from: it is what the fisher's legs are doing.</para>
        ///
        /// <para>The first tracked frame (and the first after any re-seating) measures nothing: the fisher
        /// was PUT there, and a snap is not a stride. The bearing is seeded from the facing they arrived
        /// with, so stepping aboard is continuous rather than a spin to face forward.</para>
        /// </summary>
        private void TrackDeckStep(float hullHeading, out float deckSpeed)
        {
            deckSpeed = 0f;
            if (_deckWalk == null) return;

            Vector2 deckLocal = _deckWalk.DeckLocalPosition;
            if (!_deckTracked)
            {
                _deckTracked = true;
                _lastDeckLocal = deckLocal;
                _deckBearingDegrees =
                    DeckRiderFacingMath.DeckBearingFor(_character.HeadingDegrees, hullHeading);
                return;
            }

            float dt = Time.deltaTime;
            Vector2 step = deckLocal - _lastDeckLocal;
            _lastDeckLocal = deckLocal;
            if (dt <= 1e-6f) return;

            Vector2 deckVelocity = step / dt;
            _deckBearingDegrees = DeckBearingAfterStep(deckVelocity, _deckWalk.HeldDeckDirection,
                                                       _deckStepMinSpeed, _deckBearingDegrees);
            deckSpeed = deckVelocity.magnitude;
        }

        /// <summary>
        /// The deck bearing after one tick: the way she WENT when she really moved, else the way she is
        /// HOLDING her key, else the bearing she had.
        ///
        /// <para>⭐ The middle arm is the ladder fix (recording, 2026-12-13). A dory is about a metre and a
        /// half across, so a fisher stood up from the oars who holds her key toward a wharf ladder abeam
        /// is clamped at the side after a step or two and moves nowhere. Read off motion alone, her bearing
        /// stayed on the stern, where the oars had left it, and the step-ashore press, which is a FACING,
        /// never saw her look at the ladder. Pushing at a wall turns you to face it; it does here too. Both
        /// vectors are in the hull frame (x abeam to starboard, y toward the bow).</para>
        /// </summary>
        public static float DeckBearingAfterStep(Vector2 deckVelocity, Vector2 heldDeckDirection,
                                                 float minSpeed, float heldBearing)
        {
            if (deckVelocity.sqrMagnitude >= minSpeed * minSpeed || heldDeckDirection.sqrMagnitude <= 1e-8f)
                return DeckRiderFacingMath.DeckBearing(deckVelocity, minSpeed, heldBearing);
            return DeckRiderFacingMath.DeckBearing(heldDeckDirection, 0f, heldBearing);
        }

        /// <summary>
        /// The rider is NOT drawing — ashore, unwired, disabled, or at a helm with the pilot switched off.
        /// The child goes dark and level, the character is released from its stance and held facing, and
        /// the BODY renderer takes the picture back under the pre-existing rule (visible ashore and on
        /// deck, hidden at the helm).
        ///
        /// <para>Idempotent, and deliberately total: it runs on every tick this component is not riding,
        /// and on <c>OnDisable</c>. That matters because "rider child off AND body renderer off" is the one
        /// unrecoverable state — an invisible player — and it must not be reachable by tearing this
        /// component down mid-voyage.</para>
        /// </summary>
        private void StandDown()
        {
            if (_riderRenderer != null && _riderRenderer.enabled) _riderRenderer.enabled = false;

            // The child's pose is put back ONCE, on the way out — not re-zeroed every ashore frame. Nothing
            // else writes it while the rider is standing down, so a per-frame reset would only dirty a
            // transform for the whole time the player is walking the island (rule 7).
            if (_riding)
            {
                if (_riderRenderer != null)
                {
                    // World, matching the write in Apply: "level" is a statement about the SCREEN, and a
                    // local identity would leave the child carrying whatever the root is carrying.
                    _riderRenderer.transform.rotation = Quaternion.identity;
                    if (_baseCached) _riderRenderer.transform.localPosition = _riderBaseLocalPosition;
                }
                if (_character != null)
                {
                    _character.Stance = CharacterStance.Free;
                    // Both holds go back together: the figure is no longer standing on anything this
                    // component knows the frame of, so the presenter's own motion read is the honest one
                    // again. ReleaseHeading keeps the direction they were last facing, so nobody snaps.
                    _character.ReleaseHeading();
                    _character.ReleaseSpeed();
                }
            }
            // The hull stops hiding anybody, and the figure stops discarding against her. Both must
            // go: a stale occupant would keep splitting a hull nobody is standing on, and a stale id
            // on the renderer would punch a boat-shaped hole in a fisher who is ashore.
            ClearDeckOccupant();
            WriteOccluderId(0f, 0f);

            _riding = false;
            _deckTracked = false;
            Pose = DeckRidePose.Level;
            RequestedStance = CharacterStance.Free;

            // ⚠️ AND THE SWAP FLAG, which is a statement about THIS frame, not a latch. It is
            // written in Apply() DOWNSTREAM of the ashore early-return above, so without this line a
            // figure that took the draw aboard would leave the rider still claiming the sprite is held
            // off long after she walked ashore and the figure stopped drawing — two published readouts
            // disagreeing about one fact. Nothing in production branches on it, which is exactly why it
            // has to be right: it is read by plates and guards, and a wrong readout reads as evidence.
            SpriteSuppressed = false;
            DrawnBodyOffset = Vector2.zero;   // ashore she is drawn at the root's own pivot
            TideRiseMeters = 0f;

            // The body draws again — EXCEPT where the character is INSIDE something. At the helm that is
            // the pre-existing "taking the helm hides you" rule (ControlSwitcher's own drawn-on-root test)
            // restated by its new owner; DRIVING is the same rule on land (ADR 0035), and it is not
            // cosmetic: a hard-cab machine's glass is opaque at 32 px/m, so a body left drawing would be a
            // fisher standing ON the truck's roofline, sorted against a machine she is supposed to be
            // sitting in.
            //
            // ⚠️ A DRIVER AN OPEN MACHINE SHOWS NEVER REACHES THIS BRANCH AS `Driving`. The switcher hands
            // this component OnFoot for her — the same thing it does for a fisher mid-boarding-vault, and
            // for the same reason: she is drawn on her own renderer by her own presenter, not as a rider
            // leaning with a hull she is nowhere near. So the mode seen here is already the answer, and
            // this stays a statement about being inside a CAB rather than a statement about driving.
            // Nothing else writes this flag while a rider is wired, so the two can never disagree.
            if (_bodyRenderer != null)
            {
                bool bodyVisible = BodyShownOnRoot;
                if (_bodyRenderer.enabled != bodyVisible) _bodyRenderer.enabled = bodyVisible;
            }
        }

        /// <summary>Which way the pilot faces at this hull's station, as a deck bearing: the HULL's own
        /// answer, read off her visual asset (the stern for a rower, the bow at a wheel). A boat with
        /// no visual def wired (greybox, tests) faces the bow, as it always did.</summary>
        private float PilotDeckBearingForMode()
        {
            BoatVisualDef visual = _boat != null && _boat.Hull != null ? _boat.Hull.Visual : null;
            if (MovingSeat(out _, out float moved)) return moved;
            return visual != null ? visual.PilotDeckBearingDegrees(_boat.Hull.Propulsion) : BoatVisualDef.HelmPilotDeckBearingDegrees;
        }

        /// <summary>Which stance this mode asks for. On deck it is the deck brace; at the helm it is the
        /// HULL's own answer, read off her visual asset — never a rule here (rule 2). A boat with no
        /// visual def wired (greybox, tests) reads Free and simply stands there.</summary>
        private CharacterStance StanceForMode()
        {
            if (_carried) return _carriedStance;   // the carrier's word, not this mode's
            if (_mode == ControlMode.OnDeck) return CharacterStance.Balance;

            BoatVisualDef visual = _boat != null && _boat.Hull != null ? _boat.Hull.Visual : null;
            CharacterStance stance = visual != null ? visual.PilotStanceFor(_boat.Hull.Propulsion) : CharacterStance.Free;
            // A figure kept off the oars (a dressed villager whose resting arms the seat cannot clear) stands
            // braced in the boat instead of sitting at oars that would go through its clothes.
            if (stance == CharacterStance.Oars)
            {
                var presenter = _figure as DeckRiderMeshPresenter;
                CharacterSkinDef skin = presenter != null ? presenter.EffectiveSkin : _character?.Visual?.Skin;
                if (skin != null && skin.KeptOffTheOars) return CharacterStance.Balance;
            }
            return stance;
        }

        /// <summary>
        /// The deck's motion this tick. Preferred read is the rock PHASE the hull publishes — the frame she
        /// is actually drawing on a sprite hull, the continuous pose on a mesh one. A hull on the legacy
        /// TRANSFORM rock publishes no phase (there is no cycle to publish), so the fallback reads the tilt
        /// she is applying to her own visual and leans the rider by the same braced fraction: honest, and
        /// strictly better than standing square on a hull that visibly leans.
        /// </summary>
        private DeckRidePose ReadRide()
        {
            if (_rideStrength <= 0f) return DeckRidePose.Level;

            // The LIVE hull, for both reads below — the two must be about the same boat, and the
            // presenter is the one thing a re-skin swaps out under the player's feet (see LiveHull).
            IBoatHullPresenter hull = LiveHull();

            // ⭐⭐ (0) A HULL THAT APPLIES A CONTINUOUS ATTITUDE IS MIRRORED, NOT IMITATED.
            //
            // The mesh path knows the roll, pitch and heave it handed the renderer this frame, so the
            // body rides THOSE, at the deck point she is actually standing on, through the same
            // projection that placed her — lever arm included. What this replaces was a private cycle
            // at private amplitudes: a 5° lean and 1.6 px of heave against a cape that rocks 3.4° and
            // 1.3 px, scaled by a storm on one side only. Measured at anchor with no storm at all,
            // that missed her foredeck point by 5.5 px and her transom by 6.1, against a 1 px bar —
            // and the foredeck's error was 5.5 px of pure LATERAL swing, which a lean-plus-lift pose
            // has no term to express at any amplitude (owner playtest 2026-09-09).
            //
            // ⚠⚠ THE RIDE IS SUBTRACTED BEFORE MIRRORING AND ADDED BACK THROUGH ITS OWN KNOB.
            // MeshHullDriver folds the displaced ride INTO the heave channel it reports, so
            // AppliedHeaveMeters carries BOTH the rock heave and the ride. Mirroring that whole
            // number and stopping there rides the sea correctly but silently retires
            // _hullRideStrength — the displaced ride's own A/B knob, whose contract is stated on the
            // seam ("0 with the displaced sea off, so the A/B's off side is untouched"). The first
            // execution of the new fixture caught exactly that: four DeckRiderDisplacedRideTests
            // cases toggle hullRide 0/1 and measure the difference, and they read 0.
            // So: mirror the ROCK half at the mirror strength, and compose the RIDE back through
            // DeckRideMath.RidingHull at its own — the shipped composition, both knobs alive, and
            // no double count, because the ride is taken out before the mirror sees it.
            //
            // ⛔ A SPRITE hull falls through to (1) unchanged. Her rock IS the baked frame grid — no
            // continuous attitude exists to mirror — so the cosmetic lean below is the only way she can
            // share it, and the dory's oar rock is untouched by construction.
            if (hull != null && hull.SupportsContinuousRock)
            {
                float rockHeaveMeters = hull.AppliedHeaveMeters - hull.DrawnRideMeters;
                DeckRidePose mirrored = MountedRockPoseMath.MirrorHull(
                    StandPointRigLocal(), hull.DrawnHeadingDegrees(),
                    hull.AppliedRollDegrees, hull.AppliedPitchDegrees, rockHeaveMeters,
                    hull.BakeElevationDegrees, _rideStrength * _hullMirrorStrength);
                return DeckRideMath.RidingHull(mirrored, hull.DrawnRideMeters,
                                               _hullRideStrength * _rideStrength);
            }

            // (1) THE ROCK CYCLE — the in-place lean and heave the hull's own art draws.
            DeckRidePose pose = DeckRidePose.Level;
            if (_wave != null && _wave.IsRocking)
            {
                pose = DeckRideMath.Ride(_wave.RockPhaseDegrees, _deckRollDegrees, _deckHeavePixels,
                                         _deckPitchLiftMeters, _pixelsPerUnit, _footing, _rideStrength);
            }
            else if (hull != null)
            {
                float tilt = hull.VisualTiltDegrees;
                if (tilt != 0f)
                    pose = new DeckRidePose(tilt * Mathf.Clamp01(_footing) * _rideStrength, 0f);
            }

            // (2) THE DISPLACED RIDE — the whole boat going up and down on the sea, which is the
            // dominant motion of any deck afloat and was missing entirely (owner, 2026-08-11: the
            // fisher "stays static in space with a rock animation but is not fixed to the same point
            // on the bobbing boat deck"). READ, never recomputed: the hull reports the metres she
            // actually drew, past a stateful storm spring and her own waterline settle, and a second
            // spring on this side would agree only with itself. 0 with the displaced sea off, so the
            // A/B's off side is untouched.
            return DeckRideMath.RidingHull(pose,
                                           hull != null ? hull.DrawnRideMeters : 0f,
                                           _hullRideStrength * _rideStrength);
        }

        /// <summary>Find the boat's rock, helm and skin — once per binding, never on the hot path. Plain
        /// <c>!= null</c> against the components throughout (Unity fake-null: a destroyed boat must degrade
        /// to "no ride", not throw).
        ///
        /// <para>The rock and the helm are COMPONENTS on the physics root: a re-skin re-configures them in
        /// place, so caching them per binding is honest. The presenter is not — it is a POCO the skinner
        /// swaps out — so <see cref="_hull"/> is a fallback for a boat with no host, and readers go through
        /// <see cref="LiveHull"/>.</para></summary>
        private void ResolveBoat()
        {
            if (_boatResolved) return;
            _boatResolved = true;

            if (_boatRoot == null)
            {
                _wave = null;
                _boat = null;
                _hull = null;
                _tide = null;
                _hullGroup = null;
                return;
            }
            _hullGroup = _boatRoot.GetComponent<SortingGroup>();
            _tide = _boatRoot.GetComponent<IHullTideRide>();
            _wave = _boatRoot.GetComponent<BoatWaveMotion>();
            _boat = _boatRoot.GetComponent<BoatController>();
            _movingSeat = null;
            _hull = BoatHullPresenterHost.Resolve(_boatRoot.gameObject);
        }
    }
}

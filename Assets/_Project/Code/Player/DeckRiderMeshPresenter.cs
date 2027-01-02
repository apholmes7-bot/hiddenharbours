using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>The player, drawn as one skinned mesh through the iso facet pass</b> (ADR 0044 option d):
    /// ABOARD behind <see cref="GameConfig.MeshCharacter"/>, and ASHORE only while
    /// <see cref="GameConfig.MeshCharacterAshore"/> is on as well.
    ///
    /// <para><b>What this component is.</b> A reader. It computes nothing about the player: stance,
    /// facing, gait, the deck point under her boots and her bearing on that deck are all decided by
    /// <see cref="DeckRiderVisual"/> and consumed here at the same seam the sprite consumes them at.
    /// Its whole job is (state, gait) → clip key → frame → one posed mesh.</para>
    ///
    /// <para><b>Two figures, and at most one of them a frame.</b> ABOARD the figure hangs under the
    /// hull's posed mesh child at the deck point the occupant slot is already fed from, so only a
    /// facet hull can carry her: aboard a SPRITE hull she keeps her sprite. ASHORE a second figure
    /// stands under her own body at her feet and draws through the facet pass under a figure id of
    /// her own (<see cref="IsoCharacterFigureRenderer.EnterAshore"/>, #861). The rider's child sprite
    /// draws her aboard and her body sprite draws her ashore; each figure stands in for exactly one of
    /// them, on the same call that hides it, so on every frame ONE of the four draws her, or none
    /// where she is inside something. It never touches <c>IsoFacetHullFeature</c> or
    /// <c>IsoFacetHullRegistry</c>: the ashore gate is the figure renderer's, and the id budget is
    /// its own charter's.</para>
    ///
    /// <para><b>⚠ <c>aboard == false</c> is NOT "ashore".</b> The rider also says false in a cab and at
    /// a helm that hides its pilot. So the ashore figure draws only while the rider says her body is
    /// shown on the root (<see cref="DeckRiderVisual.BodyShownOnRoot"/>), is dry, and her current
    /// move is drawable. Explicit supported moves take the clip player's frame and heading; its own
    /// sole skin claim is allowed. Unmapped moves, missing skin states and any other claimant hand
    /// back to the sprite. Fishing reads its sprite animator's pose; held props remain sprites.</para>
    ///
    /// <para><b>⚠ Her body is hidden with <see cref="Renderer.forceRenderingOff"/>, never
    /// <c>enabled</c>.</b> <c>enabled</c> is the rider's stand-down's alone, and the sprite shadow and
    /// the see-through-foliage outline key on it, so both keep her sprite's shape while the mesh draws.
    /// It is set only after <c>EnterAshore</c> said yes, on the call that shows the mesh, and given
    /// back on the call that hides it.</para>
    ///
    /// <para><b>The id is asked for at ARRIVALS, never per frame</b> (<see cref="AshoreArrivals"/>).
    /// A refusal (a crowded region: Nine Mile Creek on a cold start) keeps her whole sprite, is
    /// latched, and is asked again only at her next arrival ashore. A granted id is kept for as long as
    /// the switch stays on, aboard and through every clip; it goes back when a switch goes off or this
    /// component is disabled, destroyed or re-configured.</para>
    ///
    /// <para><b>Occlusion aboard is per pixel and costs nothing.</b> The figure wears the hull's own
    /// <c>HHHullFacet</c> pass and shares her private depth buffer with <c>ZWrite On / ZTest
    /// LEqual</c>, exactly as a fitting does (<see cref="IsoFacetPropRenderer"/>). A gunwale in front
    /// of her boots is in front of her boots because it is nearer, not because anybody discarded
    /// anything. The 12-slot <c>DeckOccupants</c> publication is untouched and still fed by
    /// <see cref="DeckRiderVisual"/> alone — this component adds no second occlusion path, it reads the
    /// stand point that publication is already built from
    /// (<see cref="DeckRiderVisual.DeckStandRigLocal"/>).</para>
    ///
    /// <para><b>What rig 9 plays on her</b> (character PR 2a, ADR 0044 §8): the clip's own face and
    /// the rig's blink (<see cref="CharacterFigureLife"/>, keyed by no identity: she is the one player);
    /// the wheel and the oars in the rig's <c>helm</c> and <c>oars</c> clips, and a carried load in its
    /// carry clip, the load's pose read from data (<see cref="CharacterCarryPoseDef"/>) through the
    /// state map; and rig 9's ink in the facet pass (<see cref="GameConfig.MeshFigureKeyline"/>). She
    /// LOOKS at nothing, by design: the cast looks at her.</para>
    ///
    /// <para><b>⚠ What she will NOT look like yet.</b> These debts are stated, not paid:</para>
    /// <list type="bullet">
    ///   <item><b>The counter-lean.</b> Rig 7 never exported the additive bone table its brief
    ///   promised (§2.5) — its only rock surface bakes the lean into frames and the extractor passes
    ///   no options, so every baked clip is the zero-rock pose. Deriving those rotations in C# would
    ///   be authoring look in code. The whole-body rock stays the live hull transform it already is;
    ///   the additive layer is owed upstream to <c>art-director</c>.</item>
    ///   <item><b>Ashore, her shadow and her outline are the sprite's</b> (the owner's ruling of
    ///   2026-09-19, decision 6): a mesh shadow ashore is not this lane.</item>
    /// </list>
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DeckRiderVisual))]
    public sealed class DeckRiderMeshPresenter : MonoBehaviour, ICharacterFigure
    {
        [Tooltip("The baked CharacterSkinDef to draw. Left empty, the presenter asks the character's " +
                 "own CharacterVisualDef for its Skin — one art def, one answer, so the mesh and the " +
                 "sheets can never describe two different people.")]
        [SerializeField] private CharacterSkinDef _skin;

        private const string AshoreSwitchOffReason = "ashore — GameConfig.MeshCharacterAshore is off";

        private const string AshoreRefusedReason =
            "ashore — EnterAshore refused her (the facet-id pool is used up): she keeps her whole sprite " +
            "until her next arrival ashore";

        // ---------------------------------------------------------------- sabotage (tests only)

        /// <summary>
        /// <b>Sabotage: freeze the mesh on frame 0.</b> Arms the determinism/stepping guard — with it
        /// set, "a later game time draws a later pose" must FAIL.
        ///
        /// <para>⚠ It feeds the MESH and nothing else. A knob that also held the sprite would leave
        /// both sides agreeing and the guard would pass while measuring nothing.</para>
        /// </summary>
        [System.NonSerialized] public bool SabotageHoldFrameZero;

        /// <summary>
        /// <b>Sabotage: shift the figure off the published stand point</b>, in rig metres. Arms the
        /// placement guard — with it set, "the figure stands where the occupant slot says she stands"
        /// must FAIL. Mesh-only for the same reason.
        /// </summary>
        [System.NonSerialized] public Vector3 SabotageStandOffsetMetres;

        // ---------------------------------------------------------------- state

        private DeckRiderVisual _rider;
        private IsoCharacterFigureRenderer _figure;
        private Transform _figureRoot;
        private IsoFacetHullRenderer _hull;
        private CharacterSkinDef _configured;
        private string _stateKey;
        private double _stateStartSeconds;

        // The way to the oars under him (Core's IOarStroke, never the Boats layer itself), and the
        // frame they put him on this frame.
        private readonly RowingFigureReader _rowing = new RowingFigureReader();

        // The way to the tiller under him (Core's ITillerStation), read only while he sits at one.
        private readonly TillerFigureReader _tiller = new TillerFigureReader();

        /// <summary>The tiller station last found under him (null when none): tests and the inspector.</summary>
        public ITillerStation TillerSource => _tiller.Source;

        /// <summary>True on a frame he is drawn seated at a tiller, solved onto its grip.</summary>
        public bool AtTiller { get; private set; }

        /// <summary>The solve targets he was posed onto this frame at the tiller (figure frame); default
        /// on any other frame. Tests read it to check his hand against the grip.</summary>
        public RowingPoseSolver.Targets TillerTargets { get; private set; }

        /// <summary>True on a frame he is drawn ROWING: at the oars while they stroke, his clip and
        /// frame taken from the oar's phase rather than from the clock.</summary>
        public bool Rowing { get; private set; }

        // ⭐ Taking and leaving a helm (GameConfig.HelmSitStand). The switcher re-seats him in one
        // frame; the drawn figure moves from where and how he was drawn to the station's pose over a
        // short eased move. What the last drawn pose was, to know a hop when it comes and where it
        // starts from.
        private readonly HelmTransition _helm = new HelmTransition();
        private bool _lastPoseDrew;
        private bool _lastPoseSeated;
        private ControlMode _lastPoseMode = ControlMode.OnFoot;
        private Vector3 _drawnRootLocal;
        private float _drawnRootYaw;

        /// <summary>The helm move being drawn (tests and the inspector). Idle with both weights 1.</summary>
        public HelmTransition HelmMove => _helm;

        /// <summary>Where the aboard figure is DRAWN this frame, in the hull's posed-mesh local metres:
        /// <see cref="FigureLocalMetres"/> except during a helm move, when it is on the way there.</summary>
        public Vector3 DrawnFigureLocalMetres => _drawnRootLocal;

        /// <summary>The yaw the aboard figure is DRAWN with this frame, degrees (see
        /// <see cref="DrawnFigureLocalMetres"/>).</summary>
        public float DrawnFigureYawDegrees => _drawnRootYaw;

        // Character PR 2a: her blink (one schedule, aboard and ashore alike, seeded by her skin alone: she
        // has no key, hash 0) and the carry-pose table, loaded once on first ask (a missing table carries
        // nothing).
        private readonly CharacterFigureLife _life = new CharacterFigureLife();
        private readonly FootPlantTracker _feet = new FootPlantTracker();

        /// <summary>The idle fidget his figure is playing as of the last pose (plates and tests).</summary>
        public IdleFidgetMoment Fidget => _life.Fidget;

        /// <summary>Whether the last pose counted him as standing idle for the fidgets, and the state key it
        /// resolved before any fidget was swapped in (plates and tests).</summary>
        public bool FidgetIdle { get; private set; }
        public string FidgetBaseStateKey { get; private set; }
        private CharacterCarryPoseDef _carryPoses;
        private bool _carryPosesLoaded;

        // One held thing in both hands (a tote, a fish box): the two-hand idle/walk, the lift once and the
        // set-down once, keyed off the hands data (TwoHandCarryClips), the names from the carry table.
        private readonly TwoHandCarryClips _twoHand = new TwoHandCarryClips();

        /// <summary>The two-hand beat as of the last pose (plates and tests).</summary>
        public TwoHandBeat TwoHandBeatNow => _twoHand.Beat;

        // Ashore. A figure of her own under her body, the body it is hiding (and only while it is),
        // and the latch that decides when the id pool may be asked again.
        private IsoCharacterFigureRenderer _ashoreFigure;
        private MeshRenderer _ladderFigureMesh;
        private IsoFacetHullRenderer _ladderHull;
        private int _ladderCompleteFrame = -1;
        private const int LadderAshorePostFrames = 12;
        private CharacterSkinDef _ashoreConfigured;
        private string _ashoreStateKey;
        private double _ashoreStateStartSeconds;
        private SpriteRenderer _hiddenBody;
        private readonly AshoreArrivals _arrivals = new AshoreArrivals();
        private CharacterClipPlayer _clipPlayer;
        private PlayerFishingAnimator _fishingAnimator;
        private PlayerHandActs _handActs;
        private PlayerWorkActs _workActs;
        private readonly System.Collections.Generic.HashSet<(CharacterSkinDef, string)> _missingMoves = new();
        private const string ClipCannotDrawReason = "the running clip cannot draw as mesh; the sprite owns this move";
        private PlayerWalkController _walk;

        /// <summary>The free ladder figure clears only the hull it is climbing beside.</summary>
        public void BeginLadderForeground(Transform boat)
        {
            if (boat == null || _ladderHull == null || !_ladderHull.transform.IsChildOf(boat))
                _ladderHull = boat != null ? boat.GetComponentInChildren<IsoFacetHullRenderer>() : null;
            _ladderCompleteFrame = -1;
        }

        public void EndLadderForeground(bool completedAshore)
        {
            if (completedAshore) _ladderCompleteFrame = Time.frameCount;
            else { _ladderHull = null; _ladderCompleteFrame = -1; }
        }

        private void PlaceLadderForeground(CharacterSkinDef skin)
        {
            if (_ladderFigureMesh == null)
                foreach (var mesh in _ashoreFigure.GetComponentsInChildren<MeshRenderer>(true))
                    if (mesh != _ashoreFigure.AshoreOverlay) { _ladderFigureMesh = mesh; break; }
            if (_ladderFigureMesh == null) return;
            // Reset before every pose so the depth-only move cannot accumulate or outlive the climb.
            _ladderFigureMesh.transform.localPosition = Vector3.zero;
            if (_ladderCompleteFrame >= 0 && Time.frameCount > _ladderCompleteFrame + LadderAshorePostFrames)
                EndLadderForeground(false);
            if (_ladderHull == null || _ladderHull.PosedMesh == null) return;
            var hullMesh = _ladderHull.PosedMesh.GetComponent<MeshRenderer>();
            if (hullMesh == null) return;
            // Move only private view depth: the climb stays visible without moving a screen pixel.
            float shift = hullMesh.bounds.min.z - _ladderFigureMesh.bounds.max.z - 1f / skin.PxPerMetre;
            if (shift < 0f) _ladderFigureMesh.transform.position += Vector3.forward * shift;
        }

        // Character PR 2b: her look (ADR 0051). The body her recipe resolved to and the colours of each
        // of its materials, or both null for the body as baked; the builder's tables, loaded once.
        private CharacterSkinDef _lookSkin;
        private Color32[][] _lookColours;
        private CharacterBuilderDef _builder;
        private bool _builderLoaded;

        // ---------------------------------------------------------------- published

        /// <inheritdoc/>
        /// <remarks>True on a frame either figure draws. The rider reads it only aboard, where it holds
        /// the rider's child sprite off; ashore the body is held off by this component itself.</remarks>
        public bool DrawsInsteadOfSprite { get; private set; }

        /// <summary>The ABOARD figure, once one exists. Null before she has ever drawn aboard.</summary>
        public IsoCharacterFigureRenderer Figure => _figure;

        /// <inheritdoc/>
        public Transform PresentationRoot => _figure != null ? _figure.transform : null;

        /// <summary>The facet hull she is riding, or null.</summary>
        public IsoFacetHullRenderer Hull => _hull;

        /// <summary>The def actually in use aboard — the serialized one, her recipe's, or the character
        /// art def's.</summary>
        public CharacterSkinDef Skin => _configured;

        /// <summary>The ABOARD figure's clip key drawn this frame, or null. Ashore, read
        /// <see cref="AshoreFigure"/>.</summary>
        public string DrawnStateKey => _figure != null ? _figure.DrawnStateKey : null;

        /// <summary>The aboard clip frame drawn this frame (after the poisoned-frame fence), or -1.</summary>
        public int DrawnFrame => _figure != null ? _figure.DrawnFrame : -1;

        /// <summary>The aboard frame ASKED for before the fence, or -1 — the pair a test compares.</summary>
        public int RequestedFrame => _figure != null ? _figure.RequestedFrame : -1;

        /// <summary>True when the clip the state map ASKED the def for was not in it and a shorter one
        /// stood in — i.e. the BAKE came up short.
        ///
        /// <para>Since character PR 2a, Helm and Oars ask for the rig's own clips (<c>idle_helm</c>,
        /// <c>walk_helm</c>, <c>idle_oars</c>, <c>walk_oars</c>) and a carried load for its carry clip, so a
        /// def that lacks one reads true here. A run at the wheel or the oars reads false: no stance bakes
        /// a run, on the rig or the sprite, so the map asks for the free <c>run</c> by design.</para></summary>
        public bool FellBackToGait { get; private set; }

        /// <summary>Where the aboard figure was placed, in the hull's posed-mesh local metres.</summary>
        public Vector3 FigureLocalMetres { get; private set; }

        /// <summary>The yaw applied to the aboard figure about the rig's up axis, in degrees.</summary>
        public float FigureYawDegrees { get; private set; }

        /// <summary>Her ASHORE figure, once one exists: built the first time she is shown ashore with
        /// both switches on, and kept, with its id, until a switch goes off or this component is
        /// disabled, destroyed or re-configured. Null with the ashore switch off.</summary>
        public IsoCharacterFigureRenderer AshoreFigure => _ashoreFigure;

        /// <summary>True on a frame the ASHORE figure draws and her body sprite is held off by
        /// <see cref="Renderer.forceRenderingOff"/>. A statement about THIS frame, written false at the
        /// top of every pose, never a latch.</summary>
        public bool DrawsAshore { get; private set; }

        /// <summary>True from the pose the facet-id pool refused her until her next arrival ashore.</summary>
        public bool AshoreRefused => _arrivals.Refused;

        /// <summary>The yaw given to the ashore figure, in degrees about the rig's up: her sprite's
        /// compass heading through the skin's measured azimuth sign.</summary>
        public float AshoreYawDegrees { get; private set; }

        /// <summary>
        /// <b>Why she is not drawing as a mesh</b>, in words, or null while she is. Published because
        /// every one of the reasons below is a silent, correct-looking no-op — the sprite simply keeps
        /// drawing — and a plate that came back as the sprite would otherwise not say which gate shut.
        /// </summary>
        public string NotDrawingReason { get; private set; } = "not posed yet";

        /// <summary>Point the presenter at a skin explicitly. The test path, and the override for a
        /// character whose art def does not name one.</summary>
        public void Configure(CharacterSkinDef skin)
        {
            _skin = skin;
            Release();
            ReleaseAshore();
        }

        // ---------------------------------------------------------------- lifecycle

        private void Awake()
        {
            _rider = GetComponent<DeckRiderVisual>();
        }

        private void OnEnable()
        {
            if (_rider == null) _rider = GetComponent<DeckRiderVisual>();
            // Register with the rider rather than have the rider find us: the rider owns the sprite
            // and must keep working with no figure at all, so the dependency only ever points this way.
            if (_rider != null) _rider.SetFigureOverride(this);
            EventBus.Subscribe<PlayerAppearanceChanged>(OnAppearanceChanged);
            EventBus.Subscribe<PlayerAppearancePreviewRequested>(OnAppearancePreviewRequested);
            ApplyLook(GameServices.Appearance.Showing);
        }

        private void OnDisable()
        {
            EndLadderForeground(false);
            EventBus.Unsubscribe<PlayerAppearanceChanged>(OnAppearanceChanged);
            EventBus.Unsubscribe<PlayerAppearancePreviewRequested>(OnAppearancePreviewRequested);
            if (_rider != null) _rider.SetFigureOverride(null);
            DrawsInsteadOfSprite = false;
            NotDrawingReason = "presenter disabled";
            Release();
            ReleaseAshore();   // her body is hers again: nobody is left to give it back later
            _castShape.Clear();
            _clipProps?.Hide();
        }

        private void OnDestroy()
        {
            Release();
            ReleaseAshore();
            _castShape.Dispose();
            _clipProps?.Dispose();
        }

        // ---------------------------------------------------------------- the one path

        /// <inheritdoc/>
        /// <remarks>Called ONCE per frame from <see cref="DeckRiderVisual"/>'s own <c>LateUpdate</c>
        /// (and synchronously at each of its re-seats), BEFORE it decides whether to enable the sprite —
        /// never from this component's own <c>Update</c>, because the answer depends on values
        /// <c>DeckRiderVisual</c> publishes and a second opinion about execution order is exactly the
        /// kind of second authority this lane was told not to invent. The stand IS the rider
        /// (<see cref="ICharacterFigureStand"/>, moved into Core by ADR 0044's 2026-09-17 amendment so
        /// the cast can take the same seam).</remarks>
        public void PoseFigure(ICharacterFigureStand stand, bool aboard)
        {
            PoseDrawnFigure(stand, aboard);
            // His shadow and foliage outline take the shape the mesh is drawn in, not the hidden
            // standing sprite's; the frame no figure draws, the body's own sprite casts again.
            _castShape.Sync(_rider != null ? _rider.BodyRenderer : null,
                            DrawsAshore ? _ashoreFigure : DrawsInsteadOfSprite ? _figure : null);
            SettleClipProps();
        }

        // What a clip of his holds of its own (the soup bowl and its ladle), as the villagers' are drawn.
        private FigureClipPropMeshes _clipProps;

        /// <summary>The driver of the clip's own props, once made (tests and plates).</summary>
        public FigureClipPropMeshes ClipProps => _clipProps;

        private void SettleClipProps()
        {
            IsoCharacterFigureRenderer figure = DrawsAshore ? _ashoreFigure : null;
            bool any = figure != null && figure.SkinDef != null && figure.SkinDef.ClipProps != null && figure.SkinDef.ClipProps.Length > 0;
            if (!any) { _clipProps?.Hide(); return; }
            _clipProps ??= new FigureClipPropMeshes(transform, "MeshPlayerClipProp");
            GameConfig config = GameServices.Config;
            _clipProps.TryDraw(config != null && config.MeshHandToolInHand, figure);
        }

        private readonly MeshFigureCastShape _castShape = new MeshFigureCastShape();

        /// <summary>The outline handed to his shadow and silhouette (tests and the look probe).</summary>
        public MeshFigureCastShape CastShape => _castShape;

        private void PoseDrawnFigure(ICharacterFigureStand stand, bool aboard)
        {
            DrawsInsteadOfSprite = false;
            Rowing = false;
            AtTiller = false;
            TillerTargets = default;
            DrawsAshore = false;

            if (stand == null || (stand is Object standObject && standObject == null))
            {
                HideAshore();
                Stop("no rider");
                return;
            }
            StepTwoHand(stand);
            if (!aboard)
            {
                ForgetHelmPose();
                if (!PoseRiding(stand)) PoseAshore(stand);
                return;
            }

            // ⭐ ABOARD, her ashore figure hides and her body is given back BEFORE the rider mirrors
            // that body onto its own child and disables it: one call, one frame, and the id stays
            // hers. With the ashore switch off there is no ashore figure, and one left over from a
            // switch turned off at run time gives her id back here.
            GameConfig config = GameServices.Config;
            if (AshoreSwitchOn(config)) HideAshore(); else ReleaseAshore();

            if (config == null) { Stop("no GameConfig"); return; }
            if (!config.MeshCharacter) { Stop("GameConfig.MeshCharacter is off"); return; }

            CharacterSkinDef skin = ResolveSkin(stand);
            bool meshOnly = MeshOnly(config);
            bool clipPose = TryPerformancePose(skin, stand, out string moveKey, out int moveFrame, out float moveHeading);
            // ADR 0061: with the legacy switch off nothing below hands him back to a sprite sheet; a
            // performance the mesh cannot follow draws his own stance from the clips he does carry.
            if (PerformancePlaying() && !clipPose && !meshOnly) { Stop(ClipCannotDrawReason); return; }
            // A supported performance admits only its own claim; nested claims retain the sprite.
            if (SkinSuspended(stand) && !clipPose && !meshOnly)
            {
                Stop("her skin is suspended (the fight, the haul, a clip), and the sprite shows what it is made to show");
                return;
            }

            if (skin == null) { Stop("no CharacterSkinDef — none set here and none on the art def"); return; }
            if (!skin.IsUsable()) { Stop($"CharacterSkinDef '{skin.Id}' is not usable — re-bake it"); return; }

            IsoFacetHullRenderer hull = ResolveHull(stand);
            if (hull == null) { Stop("the hull under her is not a facet mesh hull"); return; }

            IsoCharacterSprite character = stand.FigureCharacter;
            if (character == null) { Stop("no IsoCharacterSprite to read stance and gait from"); return; }

            // ⚠ Stance is read as REQUESTED, not as DRAWN. DrawnStance is whatever survived the SHEET
            // ladder, so it reports on the SPRITE's art coverage rather than on what she is doing: any
            // def whose stance sheet is short collapses it to Free, and the mesh would then never reach
            // its own baked `balance` clip however well the bake covered it. Reading the request keeps
            // both paths on ONE authority, one step earlier — DeckRiderVisual wrote it itself, this
            // frame, in StateContext.
            string stateKey = moveKey;
            bool fellBack = false;
            int rowFrame = 0;
            Vector3 bunkLocal = default;
            float bunkYaw = 0f;
            bool sleeping = !clipPose && _rider != null && _rider.TryBunkPose(out bunkLocal, out bunkYaw)
                         && skin.TryGetClip("sleep", out _);
            string seatedKey = _rider != null ? _rider.SeatedHelmStateKey : null;
            if (sleeping) stateKey = "sleep";
            else if (!clipPose && !string.IsNullOrEmpty(seatedKey)) stateKey = seatedKey;
            // At the oars and they are stroking: he rows, frame-locked to the blade. Resting oars
            // fall through to the state map, which gives his idle back.
            else if (!clipPose && _rowing.TryPose(skin, stand, character.Stance, out string rowKey, out rowFrame))
            {
                stateKey = rowKey;
                Rowing = true;
            }
            else if (!clipPose && !CharacterSkinStateMap.Resolve(skin, character.Stance, character.Gait, CarryNow(),
                                                          out stateKey, out fellBack))
            {
                Stop($"no clip for stance {character.Stance} / gait {character.Gait}");
                return;
            }
            FellBackToGait = fellBack;
            ApplyTwoHand(skin, character, meshOnly,
                         apply: !sleeping && !clipPose && !Rowing && string.IsNullOrEmpty(seatedKey), ref stateKey);

            var stancePose = new DeckStancePose(config.DeckStances, hull.RollDegrees, hull.RollPeakDegrees,
                hull.RollPhaseDegrees, stand.FigureDeckBearingDegrees, _rider != null ? _rider.DeckFooting : config.DeckStances.CrewFooting);
            bool onRoll = !clipPose && !Rowing && string.IsNullOrEmpty(seatedKey)
                && (stateKey == CharacterSkinStateMap.Balance || stateKey == CharacterSkinStateMap.Idle)
                && skin.DrawsAsMesh(stancePose.State) && skin.TryGetClip(stancePose.State, out _);
            if (onRoll) stateKey = stancePose.State;

            // ADR 0041: the switch is PER STATE. A state not listed still plays its sheet, which is
            // how the sheets retire one at a time at parity instead of all at once on a promise.
            // ADR 0061: for the player, with the legacy switch off, the baked clip itself is the
            // permission, and a state the skin lacks plays the nearest one it carries.
            if (meshOnly)
            {
                if (!PlayerMeshRule.TryResolve(skin, stateKey, config.PlayerMeshFallbacks, out string drawable, out _))
                {
                    Stop($"CharacterSkinDef '{skin.Id}' carries neither '{stateKey}' nor idle — re-bake it");
                    return;
                }
                stateKey = drawable;
            }
            else if (!skin.DrawsAsMesh(stateKey))
            {
                Stop($"state '{stateKey}' is not in CharacterSkinDef.MeshStates (ADR 0041)");
                return;
            }

            if (!EnsureFigure(skin, hull)) { Stop("the figure could not be built"); return; }
            if (!skin.TryGetClip(stateKey, out CharacterSkinDef.SkinClip clip)) { Stop($"clip '{stateKey}' vanished"); return; }

            double now = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0d;
            if (!string.Equals(stateKey, _stateKey, System.StringComparison.Ordinal))
            {
                _stateKey = stateKey;
                _stateStartSeconds = now;
            }

            // ⚠ RULE 5. A LOOPING clip runs from absolute game time, so the pose is a pure function of
            // (worldSeed, gameTime) and replays identically on a reload and on another machine; the
            // seed-derived phase still keeps two figures out of lockstep. A ONE-SHOT clip is a
            // TRANSITION and has a beginning — it runs from the moment its state was entered, and
            // holds its last frame rather than wrapping.
            double clipStart = clip.Loop ? 0d : _stateStartSeconds;
            int seed = GameServices.Environment != null ? GameServices.Environment.WorldSeed : 0;
            int frame = SabotageHoldFrameZero
                        ? 0
                        : clipPose ? moveFrame
                        : Rowing ? rowFrame
                        : CharacterSkinPose.FrameFor(clip, seed, now, clipStart);

            // Placed BEFORE the pose: at the oars the pose is solved onto the oar handles, which the boat
            // answers on her own posed mesh, and the root's place on that mesh is what takes them into
            // the figure's frame.
            if (sleeping && stateKey == "sleep")
            {
                FigureLocalMetres = bunkLocal;
                FigureYawDegrees = bunkYaw;
                _figureRoot.SetLocalPositionAndRotation(bunkLocal, Quaternion.AngleAxis(bunkYaw, Vector3.forward));
            }
            else Place(stand, skin, clipPose, moveHeading);

            // At the oars, rowing or resting on them: sat on the thwart (resting, his hands let go).
            bool atOars = Rowing || (!clipPose && string.IsNullOrEmpty(seatedKey) && character.Stance == CharacterStance.Oars);
            // Idle fidgets only while he stands at the plain idle with no control touched this frame: never in
            // a performance clip, at a helm (seated or standing: he is steering even when the helm clip falls
            // back to the idle) or at the oars.
            bool idle = !clipPose && !atOars && string.IsNullOrEmpty(seatedKey) && !IdleFidgetInput.ActedRecently
                        && character.Stance != CharacterStance.Helm && IdleFidgetSchedule.IsStandingIdle(stateKey);
            IsoCharacterFigureRenderer.Life life = _life.Step(skin, string.Empty, 0u, now, _figure, looks: false, idle: idle);
            if (onRoll)
            {
                frame = stancePose.Frame(clip.FrameCount);
                life.DeckWeight = stancePose.Weight(frame, clip.FrameCount);
            }
            if (idle && _life.TryFidgetClip(skin, out string fidgetKey, out int fidgetFrame)
                && (meshOnly || skin.DrawsAsMesh(fidgetKey)))
            {
                stateKey = fidgetKey;
                frame = fidgetFrame;
            }
            if (atOars && _rowing.TryTargets(stand, FigureLocalMetres, FigureYawDegrees, out RowingPoseSolver.Targets row, now))
            {
                life.Rowing = true;
                life.Row = row;
            }
            // Seated at a tiller (the dory with her motor): the same seated solve, one hand on the grip
            // as the engine turns it, the other on his thigh.
            else if (!clipPose && !string.IsNullOrEmpty(seatedKey)
                     && _tiller.TryTargets(stand, character.Stance, FigureLocalMetres, FigureYawDegrees,
                                           out RowingPoseSolver.Targets tiller, now))
            {
                life.Rowing = true;
                life.Row = tiller;
                AtTiller = true;
                TillerTargets = tiller;
            }
            // Taking or leaving a helm: drawn as a short move from the pose and place he had (above, the
            // targets are solved from where he is GOING, so his hand lands on the grip exactly).
            bool seatedNow = !string.IsNullOrEmpty(seatedKey) || atOars;
            StepHelmMove(config, seatedNow, ref life);
            // Place resets the transform each frame. Apply the cutaway's depth only
            // after the move so neither the blend nor the next pose inherits it.
            if (_rider != null && hull.CutawayShown.Opens)
            {
                float depth = _rider.RoomDepth;
                if (depth > 0f) _figureRoot.position -= Vector3.forward * depth;
            }
            if (!_figure.SetPose(stateKey, frame, life)) { Stop($"could not pose '{stateKey}' frame {frame}"); return; }
            // His footfalls on deck, on the frames this figure plants a foot (his sheet is hidden meanwhile).
            _feet.Step(stateKey, frame, clip.FrameCount, character.transform.position, FootfallSource.Player,
                       aboard: true, character.GetEntityId().GetHashCode());
            _lastPoseDrew = true;
            _lastPoseSeated = seatedNow;

            _figure.Visible = true;
            DrawsInsteadOfSprite = true;
            NotDrawingReason = null;
        }

        private PlayerDrivePresenter _drive;
        private IsoFacetHullRenderer _ridden;

        /// <summary>
        /// Astride a quad, a trike or a dirt bike he is a part of HER picture, as a rider is of his boat's: under her facet
        /// child he takes her heading, her lean, her nose and her height, and her parts cover him pixel by pixel. The clips
        /// are made in her own frame, so he is placed at her origin and nowhere else.
        /// </summary>
        private bool PoseRiding(ICharacterFigureStand stand)
        {
            GameConfig config = GameServices.Config;
            if (config == null || !config.MeshCharacter || _rider == null || !_rider.BodyShownOnRoot) return false;
            if (_drive == null && !TryGetComponent(out _drive)) return false;
            if (!_drive.TryRidePose(out Transform machine, out string key, out int frame)) return false;
            SpriteRenderer body = _rider.BodyRenderer;
            CharacterSkinDef skin = ResolveSkin(stand);
            if (body == null || skin == null || !skin.IsUsable()) return false;
            if (_ridden == null || !_ridden.transform.IsChildOf(machine))
                _ridden = machine.GetComponentInChildren<IsoFacetHullRenderer>();
            if (_ridden == null || _ridden.PosedMesh == null) return false;

            HideAshore();
            if (!EnsureFigure(skin, _ridden)) return false;
            // Stood up, or stepping over her, he reaches past the picture she was given.
            Vector4 reach = skin.ReachPx;
            _ridden.EnsureFittingCell(skin.PivotPx, skin.CellW, skin.CellH, skin.PxPerMetre,
                Mathf.Max(reach.x, reach.y, reach.z, reach.w) / skin.PxPerMetre);
            FigureLocalMetres = Vector3.zero;
            FigureYawDegrees = 0f;
            _figureRoot.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            double now = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0d;
            IsoCharacterFigureRenderer.Life life = _life.Step(skin, string.Empty, 0u, now, _figure, looks: false, idle: false);
            if (!_figure.SetPose(key, frame, life)) { _figure.Visible = false; return false; }

            _figure.Visible = true;
            body.forceRenderingOff = true;
            _hiddenBody = body;
            DrawsInsteadOfSprite = true;
            NotDrawingReason = null;
            return true;
        }

        /// <summary>
        /// <b>Ashore</b> (the rider said <c>aboard == false</c>). With a switch off this is main's
        /// frame exactly: the aboard figure stands down and nothing else is touched. With both on, her
        /// ashore figure draws instead of her body sprite while <see cref="WhyNotShownAshore"/> says
        /// she is shown on her own feet, her state is a mesh state and the id pool has not refused her.
        /// </summary>
        private void PoseAshore(ICharacterFigureStand stand)
        {
            GameConfig config = GameServices.Config;
            if (!AshoreSwitchOn(config))
            {
                // ⭐ SWITCH OFF IS MAIN'S FRAME, byte for byte: no ashore figure, no figure id, and her
                // body exactly as the rider leaves it. A figure left over from a switch turned off at
                // run time gives her id back and goes; the aboard figure stands down as it always did.
                ReleaseAshore();
                Stop(config == null ? "no GameConfig"
                     : !config.MeshCharacter ? "GameConfig.MeshCharacter is off"
                     : AshoreSwitchOffReason);
                return;
            }

            // The aboard figure stands down exactly as it always has ashore (hidden, kept).
            StandDownAboard();

            SpriteRenderer body = _rider != null ? _rider.BodyRenderer : null;
            CharacterSkinDef skin = ResolveSkin(stand);
            bool meshOnly = MeshOnly(config);
            bool clipPose = TryPerformancePose(skin, stand, out string moveKey, out int moveFrame, out float moveHeading);
            OnFootWaterState water = WaterAtFeet();
            string notShown = WhyNotShownAshore(
                riderLive: _rider != null && _rider.isActiveAndEnabled,
                hasRiderChild: _rider != null && _rider.HasRider,
                hasBody: body != null,
                bodyShownOnRoot: _rider != null && _rider.BodyShownOnRoot,
                clipPlaying: PerformancePlaying(),
                water: water,
                skinSuspended: SkinSuspended(stand), clipDrawsAsMesh: clipPose,
                spriteFallback: !meshOnly);
            if (notShown != null) { StopAshore(notShown); return; }

            // Shown ashore on her own feet. An ARRIVAL clears a refusal, so the pool is asked once more.
            _arrivals.Step(true, _rider.ReseatCount);

            // Somebody else hid her body (a cutscene, a future cutaway): not ours to show or to give back.
            if (body.forceRenderingOff && _hiddenBody != body)
            {
                HoldSprite("ashore — her body's forceRenderingOff was set by something other than this figure");
                return;
            }

            if (skin == null) { HoldSprite("no CharacterSkinDef — none set here and none on the art def"); return; }
            if (!skin.IsUsable()) { HoldSprite($"CharacterSkinDef '{skin.Id}' is not usable — re-bake it"); return; }

            IsoCharacterSprite character = stand.FigureCharacter;
            if (character == null) { HoldSprite("no IsoCharacterSprite to read stance and gait from"); return; }

            // Stance as REQUESTED, exactly as aboard (see there).
            string stateKey = moveKey;
            bool fellBack = false;
            if (!clipPose && !CharacterSkinStateMap.Resolve(skin, character.Stance, character.Gait, CarryNow(),
                                                          out stateKey, out fellBack))
            {
                HoldSprite($"no clip for stance {character.Stance} / gait {character.Gait}");
                return;
            }
            FellBackToGait = fellBack;
            ApplyTwoHand(skin, character, meshOnly, apply: !clipPose, ref stateKey);

            if (meshOnly)
            {
                if (!PlayerMeshRule.TryResolve(skin, stateKey, config.PlayerMeshFallbacks, out string drawable, out _))
                {
                    HoldSprite($"CharacterSkinDef '{skin.Id}' carries neither '{stateKey}' nor idle — re-bake it");
                    return;
                }
                stateKey = drawable;
            }
            else if (!skin.DrawsAsMesh(stateKey))
            {
                HoldSprite($"state '{stateKey}' is not in CharacterSkinDef.MeshStates (ADR 0041)");
                return;
            }

            // Refused at this arrival or an earlier one: the whole sprite, and no second ask until the
            // next arrival (the registry has already said so once, for this ask).
            if (_arrivals.Refused) { HoldSprite(AshoreRefusedReason); return; }

            if (!EnsureAshoreFigure(skin, body)) { HoldSprite("the ashore figure could not be built"); return; }
            if (!skin.TryGetClip(stateKey, out CharacterSkinDef.SkinClip clip)) { HoldSprite($"clip '{stateKey}' vanished"); return; }

            // ⭐ THE ID, AND THE SAME-FRAME SORT. Already ashore, this only re-points her overlay at her
            // body and writes this frame's sort and position: YSortSprite wrote the body's order at
            // execution order 0 and this is the rider's LateUpdate at 100, so the copy is this frame's,
            // never last frame's. Not yet ashore, it asks the pool for her id.
            bool granted;
            try
            {
                granted = _ashoreFigure.EnterAshore(body);
            }
            catch (System.Exception e)
            {
                // A throw would skip the rest of the rider's frame (its stand-down writes the rider child
                // and the body AFTER this call), so it is caught, logged for this ask, and held as a
                // refusal: she keeps her sprite until her next arrival.
                Debug.LogException(e, this);
                granted = false;
            }
            if (!granted)
            {
                _arrivals.Refuse();
                HoldSprite(AshoreRefusedReason);
                return;
            }

            double now = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0d;
            if (!string.Equals(stateKey, _ashoreStateKey, System.StringComparison.Ordinal))
            {
                _ashoreStateKey = stateKey;
                _ashoreStateStartSeconds = now;
            }
            // Default clock sample. Ordinary walk frames are replaced by the
            // distance sample below, after we know the figure's ground heading.
            double clipStart = clip.Loop ? 0d : _ashoreStateStartSeconds;
            int seed = GameServices.Environment != null ? GameServices.Environment.WorldSeed : 0;
            int frame = SabotageHoldFrameZero
                        ? 0
                        : clipPose ? moveFrame : CharacterSkinPose.FrameFor(clip, seed, now, clipStart);
            // Idle fidgets only while he stands at the plain idle with no control touched this frame.
            bool idle = !clipPose && !IdleFidgetInput.ActedRecently && IdleFidgetSchedule.IsStandingIdle(stateKey);
            FidgetIdle = idle;
            FidgetBaseStateKey = stateKey;
            IsoCharacterFigureRenderer.Life life = _life.Step(skin, string.Empty, 0u, now, _ashoreFigure, looks: false, idle: idle);
            if (idle && _life.TryFidgetClip(skin, out string fidgetKey, out int fidgetFrame)
                && (meshOnly || skin.DrawsAsMesh(fidgetKey)) && skin.TryGetClip(fidgetKey, out clip))
            {
                stateKey = fidgetKey;
                frame = fidgetFrame;
            }

            // Her facing: the sprite's own compass heading, through the def's MEASURED azimuth sign. The
            // ashore frame is a hull frame at heading 0, where a deck bearing and a compass heading are
            // the same number, so this is the aboard rule with the hull taken out.
            float heading = clipPose ? moveHeading : character.HeadingDegrees;
            heading = FigureHeadingDial.Heading(heading, FigureHeadingDial.LiveSteps);   // the pixel look's dial; 0: as is
            float yaw = skin.AzimuthCounterClockwise ? -heading : heading;
            _ashoreFigure.SetAshoreYaw(yaw);
            bool posed = clipPose || SabotageHoldFrameZero
                ? _ashoreFigure.SetPose(stateKey, frame, life)
                : _ashoreFigure.SetLocomotionPose(stateKey, ref frame, life, GameServices.Clock?.FlowSeconds ?? now);
            if (!posed) { HoldSprite($"could not pose '{stateKey}' frame {frame}"); return; }
            // Footfalls follow the frame chosen by the distance cycle.
            _feet.Step(stateKey, frame, clip.FrameCount, character.transform.position, FootfallSource.Player,
                       aboard: false, character.GetEntityId().GetHashCode());
            ApplyAshoreWaterline(skin, clip, stateKey, water, config, body);
            PlaceLadderForeground(skin);
            AshoreYawDegrees = yaw;

            // ONE FIGURE, NOT TWO: the mesh shows and the body hides on the same call.
            _ashoreFigure.Visible = true;
            body.forceRenderingOff = true;
            _hiddenBody = body;
            DrawsInsteadOfSprite = true;
            DrawsAshore = true;
            NotDrawingReason = null;
        }

        /// <summary>Both switches: <see cref="GameConfig.MeshCharacterAshore"/> is live only with
        /// <see cref="GameConfig.MeshCharacter"/> on too (the owner's ruling of 2026-09-19, decision 1).</summary>
        public static bool AshoreSwitchOn(GameConfig config) =>
            config != null && config.MeshCharacter && config.MeshCharacterAshore;

        /// <summary>ADR 0061: true when the player may never be handed back to a sprite sheet
        /// (<see cref="GameConfig.PlayerLegacySpriteFallback"/> off). No config: the old behaviour.</summary>
        public static bool MeshOnly(GameConfig config) =>
            config != null && !config.PlayerLegacySpriteFallback;

        // Scratch for the waterline's bone read: sized to the skin once, reused every frame (rule 7).
        private Matrix4x4[] _waterWorld;

        /// <summary>
        /// The sea on his ashore figure (ADR 0061): the waterline from his own posed bones while he
        /// wades or swims, none on dry ground. Wading reads the live depth over his feet. Swimming or
        /// treading, his sun shadow stands down too (<see cref="GameConfig.FigureSwimHidesSunShadow"/>):
        /// it is cast from the hidden body sprite, upright, and on open water it read as a ghost.
        /// </summary>
        private void ApplyAshoreWaterline(CharacterSkinDef skin, in CharacterSkinDef.SkinClip clip, string stateKey,
                                          OnFootWaterState water, GameConfig config, SpriteRenderer body)
        {
            FigureWater mode = CharacterFigureWaterline.ModeFor(water, stateKey);
            bool on = false;
            float line = 0f;
            if (mode != FigureWater.Dry && config != null && skin != null)
            {
                int n = skin.BoneCount;
                if (_waterWorld == null || _waterWorld.Length != n) _waterWorld = new Matrix4x4[n];
                float depth = mode == FigureWater.Wade ? StandableSurfaces.OnFootDepthNow(transform.position) : 0f;
                on = CharacterFigureWaterline.TryLine(skin, clip, _ashoreFigure.DrawnFrame, _waterWorld, mode, depth,
                                                      config.FigureSwimWaterAbovePelvisMetres,
                                                      config.FigureTreadWaterBelowShouldersMetres, out line);
            }
            _ashoreFigure.SetWaterline(on, line, FigureWaterLook.FromConfig(config, mode));
            bool afloat = mode == FigureWater.Swim || mode == FigureWater.Tread;
            if (afloat && config != null && config.FigureSwimHidesSunShadow) QuietShadow(body);
            else GiveShadowBack();
        }

        // The sun shadow this component quietened, and only that one (a shadow somebody else quietened
        // is theirs, and is never woken from here). Quiet, not disabled: the sun-caster installer owns
        // the enable switch and turns it back on at its next refresh.
        private SpriteShadow _quietShadow;

        /// <summary>True while his sun shadow is stood down for the swim (the look probe reads it).</summary>
        public bool SunShadowQuiet => _quietShadow != null;

        private void QuietShadow(SpriteRenderer body)
        {
            if (_quietShadow != null || body == null) return;
            SpriteShadow shadow = body.GetComponent<SpriteShadow>();
            if (shadow == null || shadow.Quiet) return;
            shadow.Quiet = true;
            _quietShadow = shadow;
        }

        private void GiveShadowBack()
        {
            if (_quietShadow != null) _quietShadow.Quiet = false;
            _quietShadow = null;
        }

        /// <summary>
        /// <b>The ashore hand-over rule</b>, as a pure function of what the rider, the clip player, her
        /// skin and the walk controller publish: null when she is SHOWN ASHORE on her own feet and her
        /// mesh may stand in for her body sprite, else the reason she is not (the owner's ruling of
        /// 2026-09-19, decision 4, and the NEITHER rule). Static, so EditMode holds it to the rule
        /// without a frame.
        ///
        /// <para><paramref name="skinSuspended"/>: another driver has claimed her skin
        /// (<see cref="IsoCharacterSprite.IsSuspended"/>) and writes her body sprite itself — the fight
        /// on the wharf, the haul. Left out, nothing has claimed it.</para>
        ///
        /// <para><paramref name="spriteFallback"/> (ADR 0061): false when
        /// <see cref="GameConfig.PlayerLegacySpriteFallback"/> is off. Then the clip, the suspended skin
        /// and the water never hand him back: only the wiring fences and "inside something" remain,
        /// and the mesh draws him swimming, wading or mid-move. Left out, the old hand-over holds.</para>
        /// </summary>
        public static string WhyNotShownAshore(bool riderLive, bool hasRiderChild, bool hasBody,
                                               bool bodyShownOnRoot, bool clipPlaying,
                                               OnFootWaterState water, bool skinSuspended = false, bool clipDrawsAsMesh = false,
                                               bool spriteFallback = true)
        {
            if (!riderLive) return "ashore — the rider is disabled, so nothing poses her each frame";
            if (!hasRiderChild) return "ashore — no rider child is wired, so the rider cannot tell a deck from the shore";
            if (!hasBody) return "ashore — there is no body sprite to stand in for";
            if (!bodyShownOnRoot) return "inside something (a cab, or a helm that hides its pilot): she draws neither";
            if (!spriteFallback) return null;
            if (clipPlaying && !clipDrawsAsMesh) return "ashore — the running clip cannot draw as mesh; the sprite owns this move";
            if (skinSuspended && !(clipPlaying && clipDrawsAsMesh))
                return "ashore — her skin is suspended (the fight, the haul), and the sprite shows what it is made to show";
            if (water == OnFootWaterState.Wade) return "ashore — wading, and the sprite draws her in the water";
            if (water != OnFootWaterState.Dry) return "ashore — swimming, and the sprite draws her in the water";
            return null;
        }

        /// <summary>
        /// <b>When her ashore figure may ask the facet-id pool again</b> (the owner's ruling of
        /// 2026-09-19, decision 3, option (i)). A pure state machine, so EditMode holds it to the rule.
        ///
        /// <para>An ARRIVAL is the first pose she is shown ashore after one she was not (a landing, a
        /// clip's end, a wade's end, the switch turned on), or a shown pose on which the rider has
        /// re-seated her since (<see cref="DeckRiderVisual.ReseatCount"/>: a region's arrival re-states
        /// OnFoot while she is already standing ashore). A refusal is latched and only an arrival clears
        /// it, so a pool at its end is asked once per arrival and never per frame.</para>
        /// </summary>
        public sealed class AshoreArrivals
        {
            private bool _wasShown;
            private int _seenReseat;

            /// <summary>True from a refusal until the next arrival.</summary>
            public bool Refused { get; private set; }

            /// <summary>Step one pose. True when it is an ARRIVAL, which clears a refusal.</summary>
            public bool Step(bool shownAshore, int reseatCount)
            {
                bool arrival = shownAshore && (!_wasShown || reseatCount != _seenReseat);
                _wasShown = shownAshore;
                _seenReseat = reseatCount;
                if (arrival) Refused = false;
                return arrival;
            }

            /// <summary>The pool said no: hold the sprite until the next arrival.</summary>
            public void Refuse() => Refused = true;

            /// <summary>Forget everything: the next shown pose is an arrival.</summary>
            public void Reset()
            {
                _wasShown = false;
                _seenReseat = 0;
                Refused = false;
            }
        }

        /// <summary>
        /// Stand the ABOARD figure down and say why. Hides rather than destroys: boarding and
        /// dismounting are frequent enough on a working deck that rebuilding a posed mesh, a material and
        /// two ramp textures each time would be a stutter the player can see (rule 7). The build is only
        /// thrown away when the hull under her actually changes.
        /// </summary>
        private void Stop(string reason)
        {
            NotDrawingReason = reason;
            ForgetHelmPose();
            StandDownAboard();
        }

        /// <summary>
        /// <b>Taking and leaving a helm, drawn as a move</b> (<see cref="HelmTransition"/>,
        /// <see cref="GameConfig.HelmSitStand"/>). A hop between the deck and the helm, seen on a pose
        /// whose previous pose drew on this same figure, keeps the drawn pose as the blend source and the
        /// drawn root as the start; while the move runs, the root is placed part of the way from there to
        /// where <see cref="Place"/> just put it, and the pose is drawn part of the way from the kept one.
        ///
        /// <para>Visual time (<see cref="Time.timeAsDouble"/>), as a tween is: the move is no part of the
        /// sim (rule 5), it holds with the game when time is stopped, and it can never be left hanging by a
        /// game clock that is held or absent. Every number is the config's (rule 6).</para>
        /// </summary>
        private void StepHelmMove(GameConfig config, bool seatedNow, ref IsoCharacterFigureRenderer.Life life)
        {
            ControlMode mode = _rider != null ? _rider.Mode : ControlMode.OnFoot;
            int hop = HelmTransition.HopBetween(_lastPoseMode, mode);
            _lastPoseMode = mode;
            double now = Time.timeAsDouble;
            if (hop != 0)
            {
                bool taking = hop > 0;
                bool seated = taking ? seatedNow : _lastPoseSeated;
                if (!_lastPoseDrew || !_figure.CaptureBlendSource()
                    || !_helm.Begin(taking, now, config.HelmSitStand, seated,
                                    _drawnRootLocal, _drawnRootYaw, FigureLocalMetres))
                    _helm.Cancel();
            }

            Vector3 local = FigureLocalMetres;
            float yaw = FigureYawDegrees;
            if (_helm.Sample(now))
            {
                _helm.Root(FigureLocalMetres, FigureYawDegrees, out local, out yaw);
                _figureRoot.SetLocalPositionAndRotation(local, Quaternion.AngleAxis(yaw, Vector3.forward));
                life.Blend = true;
                life.BlendWeight = _helm.BodyWeight;
            }
            _drawnRootLocal = local;
            _drawnRootYaw = yaw;
        }

        /// <summary>The aboard figure did not draw this pose: no hop can start from it, and a move in
        /// progress ends (the next drawn pose is the live one).</summary>
        private void ForgetHelmPose()
        {
            _lastPoseDrew = false;
            _helm.Cancel();
        }

        private void StandDownAboard()
        {
            if (_hull == null) { Release(); return; }   // Unity-null: the hull was destroyed under her
            if (_figure != null) _figure.Visible = false;
        }

        /// <summary>Not shown ashore this pose (aboard, inside, in a clip, in the water): the ashore
        /// figure hides and KEEPS her id, her body is hers again, and the arrival latch hears she left.</summary>
        private void HideAshore()
        {
            _arrivals.Step(false, _rider != null ? _rider.ReseatCount : 0);
            if (_ashoreFigure != null) _ashoreFigure.Visible = false;
            GiveBodyBack();
        }

        private void StopAshore(string reason)
        {
            HideAshore();
            NotDrawingReason = reason;
        }

        /// <summary>Shown ashore, but the mesh does not draw this pose: the same hand-back, without
        /// telling the arrival latch she left.</summary>
        private void HoldSprite(string reason)
        {
            NotDrawingReason = reason;
            if (_ashoreFigure != null) _ashoreFigure.Visible = false;
            GiveBodyBack();
        }

        /// <summary>The body this component hid, and only that one, drawn again.</summary>
        private void GiveBodyBack()
        {
            if (_hiddenBody != null) _hiddenBody.forceRenderingOff = false;
            _hiddenBody = null;
            GiveShadowBack();
        }

        /// <summary>A missing clip player plays nothing.</summary>
        private bool ClipPlaying()
        {
            // A missing component is retried: a caller may add the seam after the presenter seats.
            if (_clipPlayer == null) TryGetComponent(out _clipPlayer);
            return _clipPlayer != null && _clipPlayer.IsPlaying;
        }

        private bool PerformancePlaying()
        {
            if (_fishingAnimator == null) TryGetComponent(out _fishingAnimator);
            return ClipPlaying() || (_fishingAnimator != null && _fishingAnimator.HasBodyPerformance);
        }

        private bool TryPerformancePose(CharacterSkinDef skin, ICharacterFigureStand stand,
                                        out string key, out int frame, out float heading)
        {
            if (ClipPlaying()) return TryClipPose(skin, stand, out key, out frame, out heading);
            if (_handActs == null) TryGetComponent(out _handActs);
            if (_handActs != null && _handActs.TryMeshPose(skin, out key, out frame, out heading)) return true;
            if (_workActs == null) TryGetComponent(out _workActs);
            if (_workActs != null && _workActs.TryMeshPose(skin, out key, out frame, out heading)) return true;
            key = null; frame = 0; heading = 0f;
            if (_fishingAnimator == null) TryGetComponent(out _fishingAnimator);
            return _fishingAnimator != null && stand.FigureCharacter != null &&
                   stand.FigureCharacter.gameObject == _fishingAnimator.gameObject &&
                   _fishingAnimator.TryMeshPose(skin, out key, out frame, out heading);
        }

        /// <summary>A whole-body move takes the sprite's clock and compass heading verbatim.
        /// A missing move is refused once by name, never silently replaced with gait.</summary>
        private bool TryClipPose(CharacterSkinDef skin, ICharacterFigureStand stand,
                                 out string key, out int frame, out float heading)
        {
            key = null; frame = 0; heading = 0f;
            if (!ClipPlaying() || !_clipPlayer.OwnsOnlySkinClaim ||
                stand.FigureCharacter == null || stand.FigureCharacter.gameObject != _clipPlayer.gameObject) return false;
            GameConfig config = GameServices.Config;
            if (MeshOnly(config))
            {
                // ADR 0061: every clip asks for its own baked state (swim, tread, sleep, drive and the
                // reaches included) and takes the nearest the skin carries. The sprite's clock and
                // heading still lead, the frame folded onto the clip that actually draws.
                if (skin == null) return false;
                string wanted = PlayerMeshRule.WantedKeyFor(_clipPlayer.Clip, CarryNow());
                if (!PlayerMeshRule.TryResolve(skin, wanted, config.PlayerMeshFallbacks, out key, out _) ||
                    !skin.TryGetClip(key, out var drawing))
                {
                    key = null;
                    return false;
                }
                frame = PlayerMeshRule.FrameIn(drawing, _clipPlayer.Frame);
                heading = _clipPlayer.HeadingDegrees;
                return true;
            }
            key = CharacterClipStateMap.StateKeyFor(_clipPlayer.Clip, CarryNow());
            if (key == null) return false; // legacy switch on: water, sleep, drive and reaches keep the sprite
            if (skin == null) return false;
            if (!skin.TryGetClip(key, out var clip) || !skin.DrawsAsMesh(key) ||
                !clip.KeysWellFormed(skin.BoneCount))
            {
                if (_missingMoves.Add((skin, key)))
                    Debug.LogWarning($"[DeckRiderMeshPresenter] Skin '{skin.Id}' cannot draw move '{key}' " +
                                     "as mesh; that move keeps its sprite (ADR 0041).", this);
                return false;
            }
            frame = _clipPlayer.Frame;
            heading = _clipPlayer.HeadingDegrees;
            return true;
        }

        /// <summary>A missing walk controller is dry ground.</summary>
        private OnFootWaterState WaterAtFeet()
        {
            if (_walk == null) TryGetComponent(out _walk);
            return _walk != null ? _walk.WaterState : OnFootWaterState.Dry;
        }

        /// <summary>Claimed (<see cref="IsoCharacterSprite.Suspend"/>): another driver — the fight, the
        /// haul, a clip — is writing her body sprite. A missing skin is claimed by nobody.</summary>
        private static bool SkinSuspended(ICharacterFigureStand stand)
        {
            IsoCharacterSprite character = stand.FigureCharacter;
            return character != null && character.IsSuspended;
        }

        // ---------------------------------------------------------------- resolution

        /// <summary>
        /// The skin: the one set here, else the one named by the character's own
        /// <see cref="CharacterVisualDef"/>. Going through the art def rather than a second serialized
        /// reference means the sheets and the mesh cannot describe two different people, and it is the
        /// same place every other fact about how this character looks already lives (ADR 0003).
        /// </summary>
        private CharacterSkinDef ResolveSkin(ICharacterFigureStand stand)
        {
            if (_skin != null) return _skin;
            if (_lookSkin != null) return _lookSkin;    // her recipe's body (PR 2b): a preset's baked def
            IsoCharacterSprite character = stand.FigureCharacter;
            CharacterVisualDef visual = character != null ? character.Visual : null;
            return visual != null ? visual.Skin : null;
        }

        /// <summary>
        /// One thing in both hands: steps the two-hand beat once a frame, from the top of the pose, so a
        /// change of hands is seen the frame it happens whichever path then draws (or does not draw) him.
        /// </summary>
        private void StepTwoHand(ICharacterFigureStand stand)
        {
            CarryNow(out ICarrier hands);   // loads the table once; the same hands the carry stance reads
            bool held = TwoHandCarryClips.OneThingInBothHands(hands) && !(_handActs != null && _handActs.SetsDownBoth);
            IsoCharacterSprite character = stand.FigureCharacter;
            // The last of the step that brought him to it is not a step away from it.
            bool moving = character != null && character.Gait != CharacterGait.Idle && !(_handActs != null && _handActs.HasBothHandsOnIt);
            CharacterSkinDef skin = ResolveSkin(stand);
            double now = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0d;
            string lift = _carryPoses != null ? _carryPoses.TwoHandLiftState : null;
            string set = _carryPoses != null ? _carryPoses.TwoHandSetState : null;
            _twoHand.Step(held, moving || (_handActs != null && _handActs.KeepsUpright), now, OneShotSeconds(skin, lift), OneShotSeconds(skin, set));
        }

        /// <summary>
        /// When <paramref name="apply"/> and he stands Free, swaps in the two-hand state for this frame's
        /// beat, if the skin carries it; a skin without it keeps the resolved clip. Allocation-free.
        /// </summary>
        private void ApplyTwoHand(CharacterSkinDef skin, IsoCharacterSprite character, bool meshOnly, bool apply,
                                  ref string stateKey)
        {
            if (!apply || character.Stance != CharacterStance.Free) return;
            string key = TwoHandCarryClips.StateFor(_carryPoses, _twoHand.Beat, character.Gait);
            if (key != null && skin.TryGetClip(key, out _) && (meshOnly || skin.DrawsAsMesh(key))) stateKey = key;
        }

        /// <summary>A one-shot clip's length in seconds on this skin; 0 when it is missing.</summary>
        private static double OneShotSeconds(CharacterSkinDef skin, string key)
        {
            if (skin == null || string.IsNullOrEmpty(key) || !skin.TryGetClip(key, out CharacterSkinDef.SkinClip clip))
                return 0d;
            return clip.FramesPerSecond > 0f ? clip.FrameCount / (double)clip.FramesPerSecond : 0d;
        }

        /// <summary>
        /// The carry stance for what her hands hold (character PR 2a): the held thing says what it is,
        /// and the table (<see cref="CharacterCarryPoseDef"/>, one asset under Resources) says which of
        /// the rig's carry poses that asks for — never a literal here. Null for empty hands, for a
        /// thing with no row, or with no table; the state map then plays the free body.
        /// Allocation-free after the one load.
        /// </summary>
        private string CarryNow() => CarryNow(out _);

        /// <summary>The carry stance, and the hands it was read from (the one read of the player's hands
        /// here; the two-hand beat asks the same pair rather than reading them a second time).</summary>
        private string CarryNow(out ICarrier hands)
        {
            if (!_carryPosesLoaded)
            {
                _carryPoses = Resources.Load<CharacterCarryPoseDef>(CharacterCarryPoseDef.ResourcesPath);
                _carryPosesLoaded = true;
            }
            hands = GameServices.Hands;
            return _carryPoses != null && hands != null ? _carryPoses.CarryFor(hands) : null;
        }

        /// <summary>
        /// The facet hull she is standing on — through the rider's OWN hull resolution (the stand's
        /// <see cref="ICharacterFigureStand.FigureHull"/>, which <see cref="DeckRiderVisual"/> answers
        /// from <see cref="DeckRiderVisual.LiveHullPresenter"/>), never a second search of the scene. The
        /// presenter seam answers with the visual transform the skinner installed the renderer on, so
        /// a boat re-skinned under her feet answers with the new one on the very next frame.
        ///
        /// <para>A sprite hull answers null here, and that is correct rather than unfortunate: a
        /// sprite hull records no facet block, so there is no pass to draw a mesh figure through.</para>
        /// </summary>
        private IsoFacetHullRenderer ResolveHull(ICharacterFigureStand stand)
        {
            Transform visual = stand.FigureHull;
            if (visual == null) return null;
            IsoFacetHullRenderer hull = visual.GetComponent<IsoFacetHullRenderer>();
            return hull != null && hull.PosedMesh != null ? hull : null;
        }

        // ---------------------------------------------------------------- the figures

        private bool EnsureFigure(CharacterSkinDef skin, IsoFacetHullRenderer hull)
        {
            if (_figure != null && _hull == hull && _configured == skin) return true;

            Release();
            _hull = hull;
            _configured = skin;

            Transform posed = hull.PosedMesh;
            var go = new GameObject("MeshCharacter") { hideFlags = HideFlags.DontSave };
            go.layer = posed.gameObject.layer;      // the hull's layer, or the facet pass never sees her
            go.transform.SetParent(posed, false);
            _figureRoot = go.transform;

            // Parent FIRST, configure second: IsoCharacterFigureRenderer finds its hull by walking up
            // the parent chain, and a figure configured while unparented would carry no hull id.
            _figure = go.AddComponent<IsoCharacterFigureRenderer>();
            _figure.Wearer = transform;   // drawn under the hull, but his: his headlamp follows this head aboard
            _figure.Configure(skin);
            Paint(_figure, skin);
            _figure.Visible = false;
            _stateKey = null;
            return _figure.IsConfigured;
        }

        /// <summary>
        /// Her ashore figure, built once: under her body at its pivot (her feet), on her body's layer,
        /// because its overlay quad is what sorts against sprites on the camera that draws her body.
        /// Never under a hull, so <see cref="IsoCharacterFigureRenderer.EnterAshore"/>'s parent refusal
        /// cannot trip: aboard, her root hangs off the boat's physics root and the hull renderer sits on
        /// a visual child of that root, a sibling of hers.
        /// </summary>
        private bool EnsureAshoreFigure(CharacterSkinDef skin, SpriteRenderer body)
        {
            if (_ashoreFigure != null && _ashoreConfigured == skin) return _ashoreFigure.IsConfigured;

            ReleaseAshoreFigure();
            var go = new GameObject("MeshCharacterAshore") { hideFlags = HideFlags.DontSave };
            go.layer = body.gameObject.layer;
            go.transform.SetParent(body.transform, false);
            _ashoreFigure = go.AddComponent<IsoCharacterFigureRenderer>();
            _ashoreFigure.Configure(skin);
            Paint(_ashoreFigure, skin);
            _ashoreFigure.Visible = false;
            _ashoreConfigured = skin;
            _ashoreStateKey = null;
            return _ashoreFigure.IsConfigured;
        }

        // ---------------------------------------------------------------- her look (character PR 2b)

        /// <summary>The body her recipe resolved to, or null while she is drawn as baked.</summary>
        public CharacterSkinDef LookSkin => _lookSkin;

        /// <summary>The same skin precedence used by this presenter's pose path.</summary>
        public CharacterSkinDef EffectiveSkin => _skin ?? _lookSkin ?? _rider?.Character?.Visual?.Skin;

        /// <summary>Why her last recipe was not drawn, in the builder's words, or null.</summary>
        public string LookRefusal { get; private set; }

        private void OnAppearanceChanged(PlayerAppearanceChanged e) => ApplyLook(e.Recipe);

        /// <summary>The same path as a kept recipe, on purpose (the <c>PlayerOutfitVisual</c>
        /// reasoning): a preview gets the same resolution and the same refusals as the real thing, and
        /// the cancel arrives by the same route with the committed recipe.</summary>
        private void OnAppearancePreviewRequested(PlayerAppearancePreviewRequested e) => ApplyLook(e.Recipe);

        /// <summary>
        /// <b>Resolve her recipe and paint both figures from it.</b> The builder answers with a preset's
        /// baked body and the colours of its materials; nothing about where she stands, how she is
        /// posed or how tall she is changes here — the next pose resolves the body through
        /// <see cref="ResolveSkin"/> and places it by the same rules as every other def. An empty recipe
        /// is the body as baked. A refused one is drawn as baked and said out loud; the save is never
        /// touched from here.
        /// </summary>
        private void ApplyLook(CharacterRecipe recipe)
        {
            _lookSkin = null;
            _lookColours = null;
            LookRefusal = null;
            if (recipe != null && !recipe.IsEmpty)
            {
                if (!_builderLoaded)
                {
                    _builder = CharacterBuilderDef.LoadShipped();
                    _builderLoaded = true;
                }
                if (CharacterBuilder.TryBuild(_builder, recipe, CharacterAudience.Player,
                                              out CharacterLook look, out string refusal))
                {
                    _lookSkin = look.Skin;
                    _lookColours = look.Colours;
                }
                else
                {
                    LookRefusal = refusal;
                    Debug.LogError($"[DeckRiderMeshPresenter] Refusing the player's recipe ({recipe}): {refusal} " +
                                   "Drawing her as baked; the save is untouched.", this);
                }
            }
            Paint(_figure, _configured);
            Paint(_ashoreFigure, _ashoreConfigured);
        }

        /// <summary>The look's colours on a figure built from the look's body; the def's own on any
        /// other (the next pose rebuilds it from the look's body).</summary>
        private void Paint(IsoCharacterFigureRenderer figure, CharacterSkinDef configured)
        {
            if (figure == null || !figure.IsConfigured) return;
            if (_lookColours != null && configured == _lookSkin) figure.Recolour(_lookColours);
            else figure.ResetColours();
        }

        /// <summary>
        /// <b>Where she stands, and which way she faces — both borrowed, neither computed.</b>
        ///
        /// <para>The position is <see cref="DeckRiderVisual.DeckStandRigLocal"/>: the very point the
        /// deck-occupant slot is fed with, published at the line that feeds it. The hull's posed mesh
        /// child's local space IS the rig frame in metres — <c>IsoFacetHullRenderer.ViewDepthOf</c>
        /// proves it, since it answers a slot's depth by transforming exactly this vector through
        /// exactly this transform. So the figure's foot and her occluder band are, by construction,
        /// the same point.</para>
        ///
        /// <para>The yaw is the deck bearing, about the rig's up axis (+z), through the def's own
        /// MEASURED azimuth sign. This is not a guessed convention: the hull's heading enters the same
        /// frame as <c>Rz(dirUnits·45°)</c> with the identical negation
        /// (<c>HullMeshMath.HeadingToDirUnits</c>), and the bind mesh is baked at rig dir 0, so a
        /// figure at deck bearing 0 faces the bow. This lane has been CCW-mislabelled twice; the sign
        /// is read off the bake, not declared here.</para>
        /// </summary>
        private void Place(ICharacterFigureStand stand, CharacterSkinDef skin, bool clipPose, float clipHeading)
        {
            Vector3 local = stand.FigureStandRigMetres + SabotageStandOffsetMetres;
            float bearing = clipPose
                ? DeckRiderFacingMath.DeckBearingFor(clipHeading,
                    _rider.HullDrawnHeadingDegrees)
                : stand.FigureDeckBearingDegrees;
            float yaw = skin.AzimuthCounterClockwise ? -bearing : bearing;
            yaw = FigureHeadingDial.DeckYaw(yaw, _hull != null ? _hull.HeadingDirUnits * HullMeshMath.DegreesPerDirUnit : 0f,
                                            FigureHeadingDial.LiveSteps);   // the pixel look's dial; 0: as is
            FigureLocalMetres = local;
            FigureYawDegrees = yaw;
            _figureRoot.SetLocalPositionAndRotation(local, Quaternion.AngleAxis(yaw, Vector3.forward));
        }

        /// <summary>The ABOARD figure, thrown away. The ashore one is <see cref="ReleaseAshore"/>'s.</summary>
        private void Release()
        {
            ForgetHelmPose();
            if (_figureRoot != null) DestroySafely(_figureRoot.gameObject);
            _figureRoot = null;
            _figure = null;
            _hull = null;
            _configured = null;
            _stateKey = null;
            FellBackToGait = false;
        }

        /// <summary>Everything ashore undone: her body given back, her id returned, her figure gone,
        /// and the arrival latch forgotten, so the next shown pose is an arrival.</summary>
        private void ReleaseAshore()
        {
            GiveBodyBack();
            ReleaseAshoreFigure();
            _arrivals.Reset();
            DrawsAshore = false;
        }

        private void ReleaseAshoreFigure()
        {
            if (_ashoreFigure != null)
            {
                // The id goes back NOW, not at the end of the frame when the deferred destroy lands.
                _ashoreFigure.LeaveAshore();
                DestroySafely(_ashoreFigure.gameObject);
            }
            _ashoreFigure = null;
            _ladderFigureMesh = null;
            _ashoreConfigured = null;
            _ashoreStateKey = null;
        }

        private static void DestroySafely(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }
    }
}

using UnityEngine;
using HiddenHarbours.Core;   // IHullMeshRenderer / IDeckOccupantSlots / IsoCharacterSprite

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>A BOAT LYING AT HER BERTH</b> — somebody else's hull, moored, breathing on the same sea the
    /// shader draws, with her skipper standing on the deck. The owner's ruling (2026-08-10): the fleet is
    /// <i>rendered into the sea as floating assets at their berths</i>, and the ambient fleet uses the
    /// mesh assets with NPC workers/captains aboard. <b>No motion, no routine, no schedule</b> — those are
    /// a later arc (see <c>docs/design/nine-mile-creek-wharf.md</c> §9).
    ///
    /// <para><b>⭐ WHY THIS IS A RUNTIME COMPONENT AND NOT BUILDER OUTPUT.</b> The whole fleet is mesh
    /// (ADR 0022), and the mesh path is chosen LIVE:
    /// <c>IsoFacetHullPresentationService</c> registers itself at
    /// <c>RuntimeInitializeOnLoadMethod</c> and says so in its own words — <i>"edit-time scene BUILDERS
    /// deliberately do not [register], so a built scene serialises the sprite rig and the mesh path is
    /// chosen live, per run, by the skinner (builder-generated scenes must not bake a renderer whose
    /// setup is runtime-owned)"</i>. A builder that instantiated hulls itself would therefore bake the
    /// SPRITE fallback into the committed scene and the fleet would never be mesh at all — silently, with
    /// the right number of boats in the right places. So the builder places one of these per berth,
    /// carrying its owner's Def, and the hull is skinned here, on wake.</para>
    ///
    /// <para><b>⚠ THE WAVE TRAP, CLOSED BY CONSTRUCTION.</b> A floating hull must ride the PUBLISHED wave
    /// field — a private smoother agrees only with itself, and two boats on two smoothers sit on two
    /// different seas (paid for twice: PR #331's wavelength half, PR #460's phase half). Nothing here
    /// samples the sea. The skinner installs <see cref="BoatWaveMotion"/>, which reads
    /// <c>SharedWaveField</c> — the one instance the bridge publishes beside the shader push — and falls
    /// back to its own animator only when nothing is published at all. Rolling a rider here would be
    /// re-opening that hole; the one line that matters is that <c>SkipWaveMotion</c> stays FALSE.</para>
    ///
    /// <para><b>She settles at her OWN waterline</b> for the same reason: <c>BoatWaveMotion</c> takes the
    /// settle from the hull presenter (#460's law), so a punt and a Cape Islander lie at their own
    /// draughts rather than at a shared guess.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MooredBoat : MonoBehaviour, IVesselWay, ICharacterFigureStand, ICharacterFigureIdentity
    {
        /// <summary>
        /// <b>How she is lying, for her lamps</b> (ADR 0016, the lamp regime) — <see cref="VesselWay.
        /// Moored"/> for every hull a region's builder places at a berth, which is what this component
        /// is for: sidelights, stern light and masthead together say <em>under way</em>, and a boat
        /// made fast to a wall showing them is claiming to be moving.
        ///
        /// <para><b>⚠️ But this component is also a DRAWER, and that is not the same claim.</b>
        /// <c>ArrivalOpening</c> builds the intro's Cape Islander with one — deliberately, and its own
        /// comment says so: <i>"MooredBoat is the drawer — it skins her, stands her skipper on the deck
        /// ... <b>She is not moored yet</b>"</i> — because it is the one place that knows how to put a
        /// hull on the water with somebody aboard her. She is running in before dawn with her
        /// navigation lights burning, which is the whole of the owner's 2026-08-27 ruling, and reading
        /// "she has a MooredBoat" as "she is moored" would have put that demo out. So the way is a
        /// STATE with a berth's default, not a constant, and whoever is driving her says otherwise.
        /// </para>
        /// </summary>
        public VesselWay Way
        {
            get
            {
                // A declared berth or a holding anchor wins. BoatAnchor delegates to this answer,
                // so two IVesselWay components never disagree, even on the arrival's moving hull.
                // (TryGetComponent: a plain miss makes garbage, and this is read every frame.)
                return _way == VesselWay.Moored || (TryGetComponent(out BoatAnchor anchor) && anchor.IsHolding)
                    ? VesselWay.Moored : VesselWay.UnderWay;
            }
        }

        private VesselWay _way = VesselWay.Moored;

        /// <summary>The region of the scene she lies in, given by its anchor; null for one brought in later.</summary>
        public string RegionId { get; set; }

        /// <summary>He is standing aboard her, or stepping over: said by whoever carries him. She then lies still
        /// under him in a gale (<see cref="MooredTug"/>).</summary>
        public bool PlayerAboard { get; set; }

        /// <summary>
        /// <b>Declare how she is lying</b> — under way while somebody is running her, moored once her
        /// lines are fast. Re-throws her lamps immediately, so the change is visible in the frame it
        /// happens rather than at the next rebuild.
        ///
        /// <para>Idempotent, and safe before she has been skinned: the lamps are found on her visual
        /// child, which does not exist yet at configure time, and a hull with none simply has no lamps
        /// to re-throw.</para>
        /// </summary>
        public void SetWay(VesselWay way)
        {
            _way = way;
            foreach (var lamps in GetComponentsInChildren<MonoBehaviour>(true))
            {
                // Spelled through the Core seam rather than by type: Boats may not reference Art
                // (rule 4), and the lamps live there. IVesselWayListener is Core's own hook for
                // exactly this — "the boat you are hanging off has changed her mind".
                if (lamps is IVesselWayListener listener) listener.OnVesselWayChanged(Way);
            }
        }

        [Tooltip("Whose boat this is. Everything drawn here comes off this asset: her hull, her skipper, " +
                 "and (through the region's own plan) the berth she lies in.")]
        [SerializeField] private BoatOwnerDef _owner;

        [Tooltip("The compass heading (0 = North, clockwise) her BOW points while she lies alongside. " +
                 "The region's plan derives this from the mooring face rather than typing it — a boat " +
                 "lies parallel to the wall she is tied to, not across it.")]
        [SerializeField] private float _headingDegrees = 90f;

        [Tooltip("Where her skipper stands while she lies alongside: this share of the way from her helm station " +
                 "back to the aft end of the deck it stands on, on her centreline, out on her open deck where he is " +
                 "seen whole rather than against her house's wall. 0 = the middle of her deck, as before.")]
        [Range(0f, 1f)] [SerializeField] private float _skipperAftOfHelmShare = 0.45f;

        [Tooltip("Name of the child the skipper is drawn under.")]
        public const string SkipperChildName = "Skipper";

        /// <summary>The shader that can be cut through by a hull in front of it, and the two properties
        /// that tell it which hull and how deep. Spelled here rather than reached for through Art, which
        /// Boats may not reference (rule 4) — the same string contract <c>DeckRiderVisual</c> keeps on
        /// the Player side of the same seam.</summary>
        private const string OccludedSpriteShader = "HiddenHarbours/DeckOccludedSprite";
        private static readonly int DeckOccluderIdProperty = Shader.PropertyToID("_HHDeckOccluderId");
        private static readonly int DeckOccluderIdTopProperty = Shader.PropertyToID("_HHDeckOccluderIdTop");

        private BoatHullSkinner.Rig _rig;
        private IsoCharacterSprite _skipper;
        private SpriteRenderer _skipperRenderer;
        private Material _skipperMaterial;
        private MaterialPropertyBlock _skipperBlock;
        private IDeckOccupantSlots _slots;
        private int _slot = -1;
        private Vector3 _standRigMeters;
        private float _idWritten = -1f, _idTopWritten = -1f;

        /// <summary>Whose boat this is. For the region's tests and tooling.
        /// </summary>
        public BoatOwnerDef Owner => _owner;

        /// <summary>The art this boat is drawn from, as authored on her owner's hull Def.</summary>
        public BoatVisualDef Visual =>
            _owner != null && _owner.Boat != null ? _owner.Boat.Visual : null;

        /// <summary>True once the hull has actually been skinned — the claim a PlayMode test reads, and
        /// false on a hull whose art has not imported (warned, never thrown).</summary>
        public bool IsPresented => _rig.Skinned;

        /// <summary>The heading her bow lies at, in compass degrees.</summary>
        public float HeadingDegrees => _headingDegrees;

        /// <summary>Wire her before she wakes. The builder calls this; nothing else needs to.</summary>
        public void Configure(BoatOwnerDef owner, float headingDegrees)
        {
            _owner = owner;
            _headingDegrees = headingDegrees;
        }

        private void OnEnable()
        {
            // Deckhand slice S2: the crew roster can now name her hull by her owner's id.
            BoatVoyageRegistration.RegisterOwner(_owner);
            Present();
        }

        private void OnDisable()
        {
            if (_slots != null && _slot >= 0) _slots.Release(_slot, this);
            _slot = -1;
            _slots = null;
            if (_skipperMaterial != null) Destroy(_skipperMaterial);
            _skipperMaterial = null;
        }

        /// <summary>
        /// Draw her. Null-tolerant throughout, the region-dressing rule: an owner with no boat, a boat
        /// with no art, a pack that has not baked — each warns once and leaves her undrawn rather than
        /// throwing halfway through a scene load. Where she LIES is still correct either way, because the
        /// builder put this object there.
        /// </summary>
        private void Present()
        {
            if (_owner == null)
            {
                Debug.LogWarning($"[MooredBoat] '{name}' has no owner Def, " +
                                 "so there is no boat to draw and no skipper to stand on her. The berth " +
                                 "is still hers on the plan; point this at the asset and she appears.");
                return;
            }

            if (_owner != null && !_owner.IsPresentable())
            {
                Debug.LogWarning(
                    $"[MooredBoat] '{_owner.Id}' keeps " +
                    (_owner.Boat == null ? "no boat at all" : $"'{_owner.Boat.Id}', which has no visual") +
                    " — her berth stays empty. This is an authoring gap in Data/Boats/Owners, not a " +
                    "drawing one.");
                return;
            }

            // ⚠ THE BOW LIES ALONG THE WALL, and the heading is the region's, not a default here. A hull
            // rotated about Z by −heading has her bow (transform.up) on that compass bearing, which is
            // the convention BOTH presentation paths read: DirectionalBoatSprite counter-rotates the
            // child off it, and MeshHullDriver takes HeadingDegreesFromBow(transform.up).
            transform.rotation = Quaternion.Euler(0f, 0f, -_headingDegrees);

            // SkipWaveMotion stays FALSE — see the class note. SkipOars is true because there is no
            // controller to animate them from: an oar overlay with nobody pulling it reads as a fault,
            // and a moored boat has her oars shipped anyway.
            //
            // PaintScheme is where the register's colour reaches the water. It is read off the OWNER,
            // not off the boat def: every lobster boat on this wharf shares one BoatVisualDef and one
            // mesh, so a scheme on the visual would paint the whole fleet the same and there would be
            // nothing to tell them apart by. Null is the shipped look, so an owner with no scheme is
            // not a special case anywhere below.
            _rig = BoatHullSkinner.Apply(gameObject, Visual, boat: null,
                                         new BoatHullSkinner.Options
                                         {
                                             SkipOars = true,
                                             PaintScheme = _owner != null ? _owner.HullPaint : null,
                                         });

            if (!_rig.Skinned)
            {
                Debug.LogWarning(
                    $"[MooredBoat] '{(_owner != null ? _owner.Id : name)}': '{Visual.Id}' could not be " +
                    "skinned — her " +
                    "hull mesh has not baked and she has no full sprite compass to fall back to. The " +
                    "berth is drawn empty. Re-run Hidden Harbours ▸ Dev ▸ 3D Hulls ▸ Bake for this rig.");
                return;
            }

            StripTheTieOffs();
            StandTheSkipper();

            // ⭐ AND SHE IS SOMETHING YOU CAN SWIM UP TO (the owner, 2026-09-02: "a player should be able
            // to swim up to a hull and climb aboard anywhere"). Her outline goes into HullPresences, and
            // the wading model's boat-only wall steps aside within GameConfig.SwimBoardReachMetres of it —
            // which is what lets a swimmer reach the cape lying alongside St Peters over a dredged −4 m
            // berth she is otherwise walled out of. Unlike the tie-offs above this is NOT stripped: a
            // stranger's boat is not something you may make fast to, but she is unquestionably something
            // you can swim up against, and the registry says nothing about whose she is.
            if (_owner != null) HullPresence.Install(gameObject, _owner.Boat, Visual);
        }

        /// <summary>
        /// ⚠ <b>A STRANGER'S BOAT IS NOT SOMETHING YOU MAY TIE TO.</b> The skinner writes the hull's own
        /// <see cref="BoatCleats"/> from her deck sidecar, and those register into <c>MooringCleats</c> —
        /// which is a GLOBAL spatial registry that <c>MooringController</c> searches by position. Left
        /// alone, seven moored NPC hulls would put dozens of tie-off points around the basin and the
        /// player could make a line fast to somebody else's boat: a rope attached to a hull nothing
        /// simulates, on a wharf where the whole point of #451 is that the thing you can see is the thing
        /// you can use.
        ///
        /// <para>So the component comes straight back off. Rafting up — tying to another boat — is a real
        /// thing a working wharf does and the fleet placer's own messages mention it; when it is built it
        /// should be built deliberately, on hulls that know they are being tied to, not inherited by
        /// accident from the skinner.</para>
        /// </summary>
        private void StripTheTieOffs()
        {
            var cleats = GetComponent<BoatCleats>();
            if (cleats != null) Destroy(cleats);
        }

        /// <summary>
        /// Put her skipper on the deck.
        ///
        /// <para><b>They ride the hull because they are parented to the VISUAL child</b>, which is the
        /// transform <see cref="BoatWaveMotion"/> writes roll, pitch and bob onto — so the figure heaves
        /// with the boat she is standing on rather than beside a hull that moves without her. That is the
        /// same attachment the player's own <c>DeckRiderVisual</c> uses, for the same reason.</para>
        ///
        /// <para><b>And the wheelhouse hides them properly</b>, per pixel, at any heading: the figure
        /// claims one of the hull's deck-occupant slots (#481's twelve-slot seam), is told where they
        /// stand in the hull's own rig metres, and draws through the occluded-sprite shader that discards
        /// against the id range the hull publishes. Without the claim the skipper would draw over her own
        /// cabin — which is exactly the defect the seam exists to prevent.</para>
        /// </summary>
        private void StandTheSkipper()
        {
            if (_owner == null) return;
            if (_owner.Skipper == null || _owner.AboardCount() <= 0) return;
            if (_rig.Visual == null) return;

            // Switched off and on again with her region: the one from before still stands there.
            if (_skipper != null) Destroy(_skipper.gameObject);

            var child = new GameObject(SkipperChildName);
            child.transform.SetParent(_rig.Visual, worldPositionStays: false);
            // At the visual's own origin — the hull's pivot, which is her waterline amidships. The ONE
            // deck point this component can place a figure at without re-deriving the hull's iso
            // projection; see the seam note on BoatOwnerDef for why there is only one.
            child.transform.localPosition = Vector3.zero;

            _skipperRenderer = child.AddComponent<SpriteRenderer>();
            // Above the hull picture, so a skipper standing on deck is not drawn inside the planking.
            // The CABIN is what must hide them, and that is the occupant seam's job below — never a
            // sorting order, which cannot express "in front of the deck, behind the wheelhouse".
            _skipperRenderer.sortingOrder = Visual.SortingOrder + 1;

            _skipper = child.AddComponent<IsoCharacterSprite>();
            _skipper.Configure(_owner.Skipper);
            // Standing still, looking the way the boat looks. Held rather than left to the walk logic:
            // nothing moves this figure, so an unheld heading would resolve from a zero velocity.
            _skipper.HoldHeading(_headingDegrees);
            _skipper.HoldSpeed(0f);

            GiveTheOccludedMaterial();
            ClaimTheDeckSlot();

            // ⭐ AND DRAW THEM AS THEIR MESH WHEN THEY HAVE ONE (ADR 0044, amendment 2026-09-17: the cast
            // follows the player onto skinned meshes). Through Core only — Boats never learns what draws
            // the figure (rule 4). Attached LAST, after the sprite is sorted and the slot claimed, because
            // the figure remembers the sprite's staging as it is now and stands where the slot was told.
            // No service, or no skin on the skipper's art def, and NOTHING is added: the sprite above is
            // the whole of it, exactly as before.
            CharacterFigurePresentation.Service?.Attach(child, this);
        }

        /// <summary>
        /// The material that CAN be cut through. Built here rather than wired by the builder so every rig
        /// gets it without a re-run, and owned here so it dies with the boat.
        ///
        /// <para><b>A missing shader is not fatal and must never be</b> (the <c>DeckRiderVisual</c>
        /// discipline): the skipper keeps whatever material she had and simply draws un-occluded, which
        /// is a figure standing in front of a wheelhouse — wrong, and visible, and far better than a
        /// magenta hole where a person should be.</para>
        /// </summary>
        private void GiveTheOccludedMaterial()
        {
            var shader = Shader.Find(OccludedSpriteShader);
            if (shader == null)
            {
                Debug.LogWarning(
                    $"[MooredBoat] '{_owner.Id}': the '{OccludedSpriteShader}' shader is not in this " +
                    "build, so her skipper draws un-occluded and will show through the wheelhouse from " +
                    "some headings. Everything else about her is unaffected.");
                return;
            }
            _skipperMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            _skipperRenderer.sharedMaterial = _skipperMaterial;
        }

        /// <summary>
        /// ⭐⭐ <b>THE FIGURE HAS MOVED — SO TELL THE HULL WHERE HE IS.</b> Republishes the deck
        /// occupant slot at <paramref name="rigLocalMeters"/>, the hull's own rig metres.
        ///
        /// <para><b>The defect it closes (owner playtest 2026-09-09):</b> <i>"the captain still
        /// doesnt appear behind the helm from every angle."</i> <see cref="ClaimTheDeckSlot"/> sets
        /// the slot ONCE, at spawn, to the middle of her measured deck — which was right while
        /// nothing moved the figure. #806 then began holding the arrival's skipper at his WHEEL and
        /// did not carry his occlusion with him, so the hull went on discarding its pixels in front
        /// of a man standing amidships while he was drawn 1.446 m forward, inside the house. On the
        /// cape that is <b>46 px at 32 px/m — the whole depth of the wheelhouse</b>, and it is
        /// heading-DEPENDENT because which geometry lies between the camera and the published point
        /// changes with facing. Hence "from every angle".</para>
        ///
        /// <para><b>⚠ RIG metres, never screen ones.</b> The slot is a place ON THE HULL, so it is
        /// heading-independent by construction; handing it a screen offset would make the occlusion
        /// swing with the boat, which is the same class of bug one level down.</para>
        ///
        /// <para>Same law as <c>IBoatHullPresenter.DrawnRideMeters</c> and the applied-attitude
        /// fields: <b>whoever moved the picture reports it.</b> The drawer owns the slot, so the
        /// mover asks the drawer rather than reaching into the slot table itself.</para>
        ///
        /// <para>Inert on a hull with no slot (a sprite hull has no facet depth to discard against)
        /// when no skipper is present — absence is data, as it is in
        /// <see cref="ClaimTheDeckSlot"/>.</para>
        /// </summary>
        public void StandTheSkipperAt(Vector3 rigLocalMeters)
        {
            if (_slots == null || _slot < 0) return;
            if (_standRigMeters == rigLocalMeters) return;   // per-frame path: no write, no churn

            _standRigMeters = rigLocalMeters;
            _slots.Set(_slot, this, _standRigMeters, active: true);
        }

        /// <summary>Where this hull has been told her occupant is standing, rig metres — what the
        /// occluder is discarding against. For fixtures and for anyone diagnosing a figure that is
        /// drawn in one place and cut in another.</summary>
        public Vector3 OccupantStandRigMeters => _standRigMeters;

        // ---- ICharacterFigureStand: what a mesh figure of the skipper is posed from (ADR 0044, amendment
        // 2026-09-17). Everything is read live, and nothing here exists for the figure alone: the stand point
        // is the slot's, the bearing is the sprite's held heading against the hull's drawn one.

        IsoCharacterSprite ICharacterFigureStand.FigureCharacter => _skipper;

        /// <summary>The skipper's one stable key (character PR 2a): the owner's id, so the same skipper
        /// blinks the same way on every run and the look seam can name them. Empty when no owner is configured,
        /// which has no owner.</summary>
        string ICharacterFigureIdentity.FigureKey => _owner != null ? _owner.Id : string.Empty;

        /// <summary>The hull the skipper stands on — but only while that hull holds their deck slot, because
        /// the stand point is only published, and only kept current by <see cref="StandTheSkipperAt"/>,
        /// while it does. A sprite hull never grants one, so there the answer is null and the sprite stands,
        /// as it always has.</summary>
        Transform ICharacterFigureStand.FigureHull => _slot >= 0 ? LiveHullPresenter()?.Visual : null;

        /// <summary>Where the skipper's feet are: the point the deck-occupant slot was given, so the mesh and
        /// the occluder agree by construction. ⚠ NOT where the SPRITE child sits — that stays at the hull's
        /// pivot (<see cref="StandTheSkipper"/>), the one place a sprite can be put without re-deriving the
        /// hull's projection. A mesh is drawn in the hull's own rig frame, so it can stand on her deck at the
        /// deck's height.</summary>
        Vector3 ICharacterFigureStand.FigureStandRigMetres => _standRigMeters;

        /// <summary>The skipper's facing against the deck: their held compass heading less the heading the
        /// hull is DRAWN at — so a figure turned with the hull's rig looks the way the sprite looks.</summary>
        float ICharacterFigureStand.FigureDeckBearingDegrees
        {
            get
            {
                IBoatHullPresenter hull = LiveHullPresenter();
                return _skipper != null && hull != null
                    ? DeckRiderFacingMath.DeckBearingFor(_skipper.HeadingDegrees, hull.DrawnHeadingDegrees())
                    : 0f;
            }
        }

        /// <summary>The rig's hull presenter, or null once it is gone — a destroyed renderer still answers
        /// the interface, so it is Unity-null-checked here, once, for every reader above.</summary>
        private IBoatHullPresenter LiveHullPresenter()
        {
            IBoatHullPresenter presenter = _rig.Presenter;
            return presenter is Object o && o == null ? null : presenter;
        }

        private void ClaimTheDeckSlot()
        {
            _slots = _rig.Presenter?.DeckOccupants;
            if (_slots == null) return;   // a sprite hull has no facet depth to discard against

            _slot = _slots.Claim(this);
            if (_slot < 0) return;        // refused, and the hull has already said so loudly

            // WHERE THEY STAND, in the hull's own rig metres — derived from the deck SHE publishes, never
            // a typed offset: the middle of the measured walkable deck, at the height that deck actually
            // is there. A hull with no measured deck leaves them at the pivot, which is where they are
            // drawn anyway.
            _standRigMeters = StandPointOf(Visual.Deck, _skipperAftOfHelmShare);
            _slots.Set(_slot, this, _standRigMeters, active: true);
        }

        /// <summary>
        /// The rig-local point the skipper's feet are at, from the hull's own measured deck. Pure, so the
        /// region's tests can assert a hull puts her crew on her deck without standing a scene up.
        /// </summary>
        public static Vector3 StandPointOf(BoatDeckDef deck)
        {
            if (deck == null || !deck.HasWalkableDeck()) return Vector3.zero;

            Vector2 centre = deck.WalkCenter;
            int hint = 0;
            // Washboards deliberately excluded: a skipper stands on the DECK, not up on the rail.
            Vector2 on = deck.ClampToWalkable(centre, ref hint, out float height);
            return new Vector3(on.x, on.y, height);
        }

        /// <summary>
        /// Where a moored boat's skipper stands: out on her open deck, <paramref name="aftOfHelmShare"/> of the way
        /// from her helm station (where she is steered, under her house on a lobster boat) back to the aft end of
        /// the deck area that helm stands on, on her centreline, at that deck's height (the 12-17 fifth review:
        /// he read as a thin slice wedged against the aft wall of her house, because the middle of her deck box is
        /// where that wall stands). A hull with no helm station, a helm on no deck area, or a share of 0 keeps
        /// <see cref="StandPointOf(BoatDeckDef)"/>. Pure, so every hull's answer is provable without a scene.
        /// </summary>
        public static Vector3 StandPointOf(BoatDeckDef deck, float aftOfHelmShare)
        {
            Vector3 plain = StandPointOf(deck);
            if (deck == null || !deck.HasWalkableDeck() || !deck.HasHelmStation || !(aftOfHelmShare > 0f)) return plain;

            Vector3 helm = deck.HelmStationLocalMeters;
            DeckArea under = null;
            for (int i = 0; deck.Areas != null && i < deck.Areas.Length; i++)
            {
                DeckArea a = deck.Areas[i];
                if (a == null || a.Kind != DeckAreaKind.Deck || !a.IsUsable()) continue;
                // Bounds: (min x, min y, max x, max y) in the deck frame.
                if (helm.x < a.Bounds.x || helm.x > a.Bounds.z || helm.y < a.Bounds.y || helm.y > a.Bounds.w) continue;
                under = a;
                break;
            }
            if (under == null) return plain;

            var at = new Vector2(helm.x, Mathf.Lerp(helm.y, under.Bounds.y, Mathf.Clamp01(aftOfHelmShare)));
            int hint = 0;
            Vector2 on = deck.ClampToWalkable(at, ref hint, out float height);
            return new Vector3(on.x, on.y, height);
        }

        private void LateUpdate()
        {
            // The id range the skipper discards against, refreshed each frame because the hull re-ranks
            // its occupants by depth as it turns — cheap and idempotent by contract, and skipped entirely
            // once the written values stop changing.
            if (_skipperRenderer == null || _slots == null || _slot < 0) return;

            float id = _slots.OccluderId(_slot);
            float top = _slots.OccluderIdTop;
            if (Mathf.Approximately(id, _idWritten) && Mathf.Approximately(top, _idTopWritten)) return;

            _skipperBlock ??= new MaterialPropertyBlock();
            _skipperRenderer.GetPropertyBlock(_skipperBlock);
            _skipperBlock.SetFloat(DeckOccluderIdProperty, id);
            _skipperBlock.SetFloat(DeckOccluderIdTopProperty, top);
            _skipperRenderer.SetPropertyBlock(_skipperBlock);
            _idWritten = id;
            _idTopWritten = top;
        }
    }
}

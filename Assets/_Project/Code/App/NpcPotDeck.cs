using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;

namespace HiddenHarbours.App
{
    /// <summary>
    /// <b>The deck of one NPC pot boat while she works</b>: where her hand stands, what is in the hand, and what
    /// lies in the crates. Every frame is a lookup on the clock (<see cref="NpcPotDay"/>,
    /// <see cref="NpcPotDayCatch"/>): the hand walks from the helm to the rail for the gaff, takes each animal
    /// out of the pot, carries a keeper to the bench to band it and on to the crate for its grade, and puts a
    /// short or a berried one back over the side. Nothing moves that is not in the hand.
    ///
    /// <para><b>Where it is drawn.</b> Every point is authored in hull-local metres (x = starboard, y = toward
    /// the bow) and stood on the deck as the hull is DRAWN, once a frame after she has posed herself
    /// (<see cref="Place"/>, from the presenter's <c>LateUpdate</c>): the picture's own origin, her drawn
    /// heading and bake elevation, and the roll, pitch and heave she applied
    /// (<see cref="DrawnDeckPoint"/>, the stern gear's placement). The renderers are children of the hull
    /// only so they go with her; their world position and rotation are written every frame, so the
    /// hull's turning transform never carries them. Nothing is rescaled: crates and the animal in her
    /// hand are drawn at the game's own pixel size. Renderers are made at binding and reused; a frame
    /// allocates nothing.</para>
    /// </summary>
    public sealed class NpcPotDeck
    {
        private const float WalkShare = 0.4f;          // first share of a step spent walking to where it is done
        private const float ToTheRailShare = 0.5f;     // share of the gaff spent coming from the helm
        private const float ToTheHelmShare = 0.3f;     // share of an ease between pots spent going back to it
        private const float StandEpsilonMeters = 0.001f;
        private const float FacingEpsilonDegrees = 0.5f;
        private const float StarboardDegrees = 90f;
        // A crate is drawn in front of her when its foot is this much nearer the camera than hers (world metres).
        private const float CrateInFrontEpsilonMeters = 0.001f;
        // How far a crate behind her is set back along the camera axis so it draws before her at her own order.
        // A drawing-order nudge only: an orthographic camera does not change size with depth.
        private const float CrateBehindDepthMeters = 0.01f;
        private const string OccludedSpriteShader = "HiddenHarbours/DeckOccludedSprite";
        private static readonly int DeckOccluderIdProperty = Shader.PropertyToID("_HHDeckOccluderId");
        private static readonly int DeckOccluderIdTopProperty = Shader.PropertyToID("_HHDeckOccluderIdTop");

        private readonly NpcPotDayDef _def;
        private readonly MooredBoat _hull;
        private readonly IsoCharacterSprite _skipper;
        private readonly bool _requiredExactFigureState, _wasWorkingOnDeck;
        private readonly BoatDeckDef _deck;
        private readonly GameObject _root;
        private readonly SpriteRenderer _inHand;
        private readonly SkipperCrate _load;
        private readonly SpriteRenderer[][] _crates;
        private readonly int[] _shown;
        private readonly Vector2 _helm, _rail, _bench;
        private readonly Vector2 _potStation;
        private Vector3 _potRest;
        private readonly Vector2[] _crateStand;
        private readonly Vector2[][] _slotDeck;        // each stowed animal's deck point, per grade
        private readonly SpriteRenderer[] _crateBoxes; // the crate itself, when the Def stows as crates
        private readonly int[] _crateSlots;            // each crate's deck-occupant slot on her hull, or -1
        private readonly float[] _crateIdWritten;      // the occluder id last written to each crate
        private readonly SpriteRenderer _worn;         // the skipper's renderer: the order everything aboard keys off
        private readonly int _restOrder;               // the order the catch and crates were made at
        private IDeckOccupantSlots _crateSlotHost;     // the slot table the crates hold their claims in
        private Material _crateMaterial;               // the occludable sprite material, owned here
        private MaterialPropertyBlock _block;
        // The deck gear as MESHES on her mesh hull (the crates per grade and the pot at her hauler), bolted to
        // the hull's own facet pass through the Core fitting seam. Null where a picture stands in instead.
        private readonly IHullPropRenderer[] _crateMeshes;
        private IHullPropRenderer _potMesh;
        private GameObject _meshHost;                  // the hull visual the meshes are bolted to
        private bool _potAboard;                       // a pot is at her hauler this frame (NpcPotBoats says)
        private readonly IBoatHullPresenter _resolvedHull;   // found once at binding; the host's live one wins
        private BoatHullPresenterHost _host;
        private Vector3 _inHandDeck;                         // hull-local metres, z above the keel
        private Vector2 _inHandScreenOffset;                 // a carried crate's lift off her hands, world metres
        private bool _inHandIsCrate;                         // the hand holds a crate (sorted by her facing), not an animal
        private float _faces;                                // the compass heading she faces this frame
        // The held sprite last looked up, so the art table is asked only when the animal or her facing changes.
        private string _heldSpecies;
        private float _heldWeightKg;
        private int _heldFacingKey = int.MinValue;
        private Sprite _heldSprite;

        private int _areaHint;
        private Vector2 _stand;
        private bool _stood;
        private float _facing = float.NaN;
        private bool _wasReturning;
        private int _shownDay = int.MinValue;

        /// <summary>Where the hand stands, deck metres (x = starboard, y = toward the bow).</summary>
        public Vector2 StandDeckMeters => _stand;
        /// <summary>The animal in the hand; disabled when the hand is empty.</summary>
        public SpriteRenderer InHand => _inHand;
        /// <summary>Where her hand holds what she carries: hull-local metres, z above the keel.</summary>
        public Vector3 InHandDeckMeters => _inHandDeck;
        /// <summary>The step last drawn.</summary>
        public NpcDeckStep Step { get; private set; }
        /// <summary>Where her feet are DRAWN this frame when she stands at <paramref name="deckPoint"/> (deck metres,
        /// x starboard, y toward the bow): the point clamped onto her walkable deck at its height there, as
        /// <c>StandAt</c> stands her, through her hull's drawn pose. Where the figure ashore takes over from her
        /// at the foot of the ladder (NpcPotLandingWalk).</summary>
        public Vector2 DrawnStandFeet(Vector2 deckPoint)
        {
            float height = 0f;
            Vector2 on = deckPoint;
            if (_deck != null && _deck.HasWalkableDeck())
            {
                int hint = 0;
                on = _deck.ClampToWalkable(deckPoint, ref hint, out height);
            }
            if (_hull == null) return NpcPotLanding.ToWorld(_def, on);
            return DrawnDeckPoint(_hull.transform.position, LiveHull(), new Vector3(on.x, on.y, height),
                                  -_hull.transform.eulerAngles.z);
        }
        public int GradeCount => _crates.Length;
        /// <summary>Animals drawn in the crate for <paramref name="grade"/>.</summary>
        public int ShownInCrate(int grade) => grade >= 0 && grade < _shown.Length ? _shown[grade] : 0;
        public Vector2 HelmDeckMeters => _helm;
        public Vector2 RailDeckMeters => _rail;
        /// <summary>Where the mesh pot is landed while it is worked: hull-local metres, z above the keel.</summary>
        public Vector3 PotRestDeckMeters => _potRest;
        public Vector2 BenchDeckMeters => _bench;
        public Vector2 CrateDeckMeters(int grade) => _crateStand[Mathf.Clamp(grade, 0, _crateStand.Length - 1)];

        public NpcPotDeck(NpcPotDayDef def, MooredBoat hull, IsoCharacterSprite skipper)
        {
            _def = def;
            _hull = hull;
            _skipper = skipper;
            if (_skipper != null)
            {
                _requiredExactFigureState = _skipper.RequireExactFigureState;
                _skipper.RequireExactFigureState = true;
                _wasWorkingOnDeck = _skipper.WorkingOnDeck;
                _skipper.WorkingOnDeck = true;
            }
            _deck = hull.Visual != null ? hull.Visual.Deck : null;
            _resolvedHull = BoatHullPresenterHost.Resolve(hull.gameObject);

            Vector3 helm = MooredBoat.StandPointOf(_deck);
            _helm = new Vector2(helm.x, helm.y);
            _rail = OnDeck(def.HaulerLocalMeters);
            _potStation = def.HaulerLocalMeters + Vector2.down * def.PotRestAftOfHaulerMeters;
            _potRest = PotRestPoint(_deck, _potStation, 0f);
            _bench = OnDeck(def.BenchLocalMeters);

            int grades = (def.GradeBreaksMm != null ? def.GradeBreaksMm.Length : 0) + 1;
            _crateStand = new Vector2[grades];
            _crates = new SpriteRenderer[grades][];
            _slotDeck = new Vector2[grades][];
            _crateBoxes = new SpriteRenderer[grades];
            _crateSlots = new int[grades];
            _crateIdWritten = new float[grades];
            _crateMeshes = new IHullPropRenderer[grades];
            _shown = new int[grades];

            _root = new GameObject("NpcPotDeck_" + def.Id);
            _root.transform.SetParent(hull.transform, worldPositionStays: false);

            SpriteRenderer worn = skipper != null ? skipper.GetComponent<SpriteRenderer>() : null;
            _worn = worn;
            int layer = worn != null ? worn.sortingLayerID : 0;
            // The catch takes its carrier's order: the skipper's when she is there, else the band's Y-sort at
            // the boat's waterline pivot (ADR 0059 step 2; no fixed order in the band's low floor).
            int order = worn != null
                ? worn.sortingOrder
                : EffectSorting.OrderAt(SortedEffect.NpcCatch, hull.transform.position.y);
            _restOrder = order;
            bool crates = def.StowAsCrates && (def.LandingCrateSprite != null || HasDeckCrateArt(def));

            for (int g = 0; g < grades; g++)
            {
                _crateStand[g] = OnDeck(def.CrateLocalMeters + def.CrateStepLocalMeters * g);
                Vector2 crate = _crateStand[g];   // the crate stands on her deck, so what is in it does too
                int capacity = Mathf.Max(1, def.CrateShownCapacity);
                int perRow = Mathf.Max(1, def.CrateRowLength);
                int rows = (capacity + perRow - 1) / perRow;
                _crates[g] = new SpriteRenderer[capacity];
                _slotDeck[g] = new Vector2[capacity];
                _crateSlots[g] = -1;
                _crateIdWritten[g] = -1f;
                if (crates)
                {
                    // Drawn at the game's own pixel size, at the facing of her drawn heading (Place), standing on
                    // her sole: the art's pivot is the ground under the crate. Her hull hides what of it her near
                    // side stands in front of, as it hides her skipper (the deck-occupant seam).
                    _crateBoxes[g] = Make($"CrateBox{g}", crate, layer, order);
                    _crateBoxes[g].sprite = CrateFacing(def, 0f);
                    Material occludable = CrateMaterial();
                    if (occludable != null) _crateBoxes[g].sharedMaterial = occludable;
                }
                for (int j = 0; j < capacity; j++)
                {
                    float across = ((j % perRow) + 0.5f) / perRow - 0.5f;
                    float along = ((j / perRow) + 0.5f) / rows - 0.5f;
                    Vector2 at = crate + new Vector2(across * def.CrateInsideMeters.x, along * def.CrateInsideMeters.y);
                    _slotDeck[g][j] = at;
                    _crates[g][j] = Make($"Crate{g}_{j}", at, layer, order);   // the lay sprite, at its own size
                }
            }
            // Over her and over a crate she is stowing it in (a crate in front of her takes her order plus one).
            _inHand = Make("InHand", _rail, layer, order + 2);
            _load = new SkipperCrate(def, _skipper, _inHand);
            _stand = _helm;
        }

        public void Dispose()
        {
            DetachMeshes();
            ReleaseCrateSlots();
            if (_crateMaterial != null) Object.Destroy(_crateMaterial);
            _crateMaterial = null;
            if (_root != null) Object.Destroy(_root);
            if (_hull != null) StandAt(_helm);
            if (_skipper != null)
            {
                _skipper.HoldSpeed(0f);
                if (_skipper.FigureLoad == _load) _skipper.FigureLoad = null;
                _skipper.RequireExactFigureState = _requiredExactFigureState;
                _skipper.WorkingOnDeck = _wasWorkingOnDeck;
            }
        }

        /// <summary>Draws the deck at <paramref name="now"/>.</summary>
        public void Tick(in NpcPotBoatPose pose, NpcPotDay today, NpcPotDayCatch catchOfTheDay, double now,
                         NpcPotLanding landing = null)
        {
            if (_root == null || _inHand == null) return;   // her drawn deck went with a teardown before she was unbound
            Vector2 stand = _helm;
            Vector2 velocity = Vector2.zero;
            float facing = 0f;            // degrees off the bow the hand faces
            Sprite carried = null;        // a crate in her hands
            NpcPotAnimal? held = null;    // or an animal
            Vector2 carriedAt = default;
            NpcDeckStep step = NpcDeckStep.Idle;
            bool returning = false;
            int pot = pose.PotIndex;

            switch (pose.Stage)
            {
                case NpcPotBoatStage.Gaffing:
                    stand = Vector2.Lerp(_helm, _rail, Mathf.Clamp01(pose.Stage01 / ToTheRailShare));
                    velocity = WalkVelocity(_helm, _rail, pose.Stage01 / ToTheRailShare,
                                            pose.StageSeconds * ToTheRailShare);
                    facing = StarboardDegrees;
                    break;

                case NpcPotBoatStage.Hauling:
                case NpcPotBoatStage.Setting:
                    stand = _rail;
                    facing = StarboardDegrees;
                    break;

                case NpcPotBoatStage.Shifting:
                    if (today != null && pot >= 0 && pot < today.PotCount && now < today.GaffStart[pot])
                    {
                        stand = Vector2.Lerp(_rail, _helm, Mathf.Clamp01(pose.Stage01 / ToTheHelmShare));   // on to the next pot
                        velocity = WalkVelocity(_rail, _helm, pose.Stage01 / ToTheHelmShare,
                                                pose.StageSeconds * ToTheHelmShare);
                    }
                    else { stand = _rail; facing = StarboardDegrees; }                                     // easing to the mark, pot aboard
                    break;

                case NpcPotBoatStage.PassageHome:
                    if (today != null && today.PotCount > 0 && _def.DeckWalkSeconds > 0f)
                    {
                        double since = now - today.SetEnd[today.PotCount - 1];
                        stand = Vector2.Lerp(_rail, _helm, Mathf.Clamp01((float)(since / _def.DeckWalkSeconds)));
                        velocity = WalkVelocity(_rail, _helm, (float)(since / _def.DeckWalkSeconds), _def.DeckWalkSeconds);
                    }
                    break;

                case NpcPotBoatStage.DeckWork:
                {
                    stand = _rail;
                    facing = StarboardDegrees;
                    if (catchOfTheDay == null) break;
                    NpcDeckMoment moment = catchOfTheDay.MomentAt(pot, now);
                    step = moment.Step;
                    var animals = catchOfTheDay.Animals(pot);
                    Vector2 cameFrom = _rail;
                    int before = moment.Animal >= 0 ? moment.Animal - 1 : animals.Count - 1;
                    if (before >= 0 && before < animals.Count && animals[before].Keeper)
                        cameFrom = CrateDeckMeters(animals[before].Grade);

                    switch (moment.Step)
                    {
                        case NpcDeckStep.Picking:
                            stand = Vector2.Lerp(cameFrom, _rail, Mathf.Clamp01(moment.Step01 / WalkShare));
                            velocity = WalkVelocity(cameFrom, _rail, moment.Step01 / WalkShare, _def.PickSeconds * WalkShare);
                            if (moment.Step01 >= WalkShare)
                            {
                                held = animals[moment.Animal];
                                // Out of the pot: the mesh pot lies on her rail beside her, the picture at the hauler.
                                Vector2 potAt = DrawsPotAsMesh ? new Vector2(_potRest.x, _potRest.y) : _def.HaulerLocalMeters;
                                carriedAt = Vector2.Lerp(potAt, stand,
                                                         Mathf.InverseLerp(WalkShare, 1f, moment.Step01));
                            }
                            break;

                        case NpcDeckStep.Banding:
                            stand = Vector2.Lerp(_rail, _bench, Mathf.Clamp01(moment.Step01 / WalkShare));
                            velocity = WalkVelocity(_rail, _bench, moment.Step01 / WalkShare, _def.BandSeconds * WalkShare);
                            held = animals[moment.Animal];
                            carriedAt = stand;
                            break;

                        case NpcDeckStep.Stowing:
                        {
                            Vector2 crate = CrateDeckMeters(animals[moment.Animal].Grade);
                            stand = Vector2.Lerp(_bench, crate, moment.Step01);
                            velocity = WalkVelocity(_bench, crate, moment.Step01, _def.StowSeconds);
                            facing = NpcPotDay.Bearing(_bench, crate, StarboardDegrees);
                            held = animals[moment.Animal];
                            carriedAt = stand;
                            break;
                        }

                        case NpcDeckStep.Returning:
                        {
                            Vector2 overTheSide = _def.HaulerLocalMeters + Vector2.right * _def.ReturnOverTheSideMeters;
                            held = animals[moment.Animal];
                            carriedAt = Vector2.Lerp(_rail, overTheSide, Mathf.SmoothStep(0f, 1f, moment.Step01));
                            returning = true;
                            break;
                        }

                        case NpcDeckStep.Baiting:
                            stand = Vector2.Lerp(cameFrom, _rail, Mathf.Clamp01(moment.Step01 / ToTheHelmShare));
                            velocity = WalkVelocity(cameFrom, _rail, moment.Step01 / ToTheHelmShare, _def.BaitSeconds * ToTheHelmShare);
                            break;
                    }
                    break;
                }
            }

            NpcLandingMoment loadMoment = default;
            // Home and landing: on deck she is where the landing says, a lifted crate in her hands; once she
            // is on the ladder the figure ashore is the one drawn and the deck's hand is empty.
            if (landing != null && landing.HasLanding && landing.IsLandingAt(now))
            {
                NpcLandingMoment at = landing.MomentAt(now);
                velocity = Vector2.zero;
                if (!at.Ashore)
                {
                    stand = ToDeck(at.Position);
                    facing = at.HeadingDegrees - pose.HeadingDegrees;
                    velocity = new Vector2(Vector2.Dot(at.Velocity, NpcPotDay.Starboard(_def.BerthHeadingDegrees)),
                                           Vector2.Dot(at.Velocity, NpcPotDay.Along(_def.BerthHeadingDegrees)));
                    held = null;
                    if (at.Crate >= 0 && (at.Step == NpcLandingStep.Carrying || at.Step == NpcLandingStep.Lifting))
                    {
                        loadMoment = at;
                        carried = _def.LandingCrateSprite;
                        carriedAt = stand;
                    }
                }
            }

            Step = step;
            StandAt(stand);
            if (velocity.sqrMagnitude > 0f) facing = NpcPotDay.Bearing(Vector2.zero, velocity, facing);
            if (_skipper != null) _skipper.HoldSpeed(velocity.magnitude);
            float faces = pose.HeadingDegrees + facing;
            _faces = faces;
            Face(faces);
            if (held.HasValue) Carry(HeldSprite(held.Value.Item, faces), carriedAt, crate: false);
            else Carry(carried, carriedAt, crate: true);
            if (_wasReturning && !returning) Splash();
            _wasReturning = returning;
            _load.Tick(loadMoment, now, carried != null);
            FillCrates(catchOfTheDay, now, landing);
        }

        /// <summary>
        /// Stands the hand's catch and the crates on her deck as she is drawn THIS frame. Called once a frame
        /// after the hull has posed herself (the presenter's <c>LateUpdate</c>), so the picture's origin and
        /// the attitude read are the ones on screen.
        /// </summary>
        public void Place()
        {
            if (_root == null || _hull == null || _inHand == null) return;   // torn down before she was unbound
            IBoatHullPresenter hull = LiveHull();
            Vector2 boat = _hull.transform.position;
            float fallbackHeading = -_hull.transform.eulerAngles.z;
            float heading = hull != null ? hull.DrawnHeadingDegrees() : fallbackHeading;
            Vector2 feet = DrawnDeckPoint(boat, hull, OnTheSole(_stand), fallbackHeading);
            int herOrder = _worn != null ? _worn.sortingOrder : _restOrder;
            if (_inHand.enabled)
            {
                if (_inHandIsCrate)
                {
                    // A crate is held in front of her, at her hands: over her when she faces the camera or side on,
                    // behind her (her back hides it) when she faces away, as ashore (NpcPotLandingWalk).
                    float faces = _faces + (heading - (-_hull.transform.eulerAngles.z));
                    Vector2 at = DrawnDeckPoint(boat, hull, _inHandDeck, fallbackHeading)
                                 + NpcPotLandingWalk.CrateHeldOffset(_def, faces);
                    bool behind = NpcPotLandingWalk.CrateBehind(_def, faces);
                    Transform t = _inHand.transform;
                    t.SetPositionAndRotation(new Vector3(at.x, at.y, _hull.transform.position.z
                                                         + (behind ? CrateBehindDepthMeters : 0f)), Quaternion.identity);
                    int order = behind ? herOrder : herOrder + 2;
                    if (_inHand.sortingOrder != order) _inHand.sortingOrder = order;
                }
                else
                {
                    Vector2 at = DrawnDeckPoint(boat, hull, _inHandDeck, fallbackHeading) + _inHandScreenOffset;
                    SetWorld(_inHand, at);
                    if (_inHand.sortingOrder != herOrder + 2) _inHand.sortingOrder = herOrder + 2;
                }
            }
            EnsureMeshes(hull);
            PlacePotMesh();
            for (int g = 0; g < _crates.Length; g++)
            {
                // The crate boxes are stood even while empty: three transforms, and where a crate is drawn is
                // then always readable (the proofs ask it at any heading).
                if (_crateBoxes[g] != null)
                {
                    PlaceCrate(g, boat, hull, fallbackHeading, heading, feet, herOrder);
                    PlaceCrateMesh(g);
                }
                for (int j = 0; j < _crates[g].Length; j++)
                    if (_crates[g][j].enabled)
                        SetWorld(_crates[g][j], DrawnDeckPoint(boat, hull, OnTheSole(_slotDeck[g][j]), fallbackHeading));
            }
        }

        /// <summary>
        /// Stands one crate on her sole as she is drawn this frame: the facing nearest her drawn heading (it is
        /// stowed square to her hull), its foot on the drawn deck point, in front of her or behind her by where
        /// its foot is against hers, and cut where her own near side stands in front of it (the occupant seam).
        /// </summary>
        private void PlaceCrate(int g, Vector2 boat, IBoatHullPresenter hull, float fallbackHeading, float heading,
                                Vector2 feet, int herOrder)
        {
            SpriteRenderer box = _crateBoxes[g];
            Vector3 sole = OnTheSole(_crateStand[g]);
            Vector2 at = DrawnDeckPoint(boat, hull, sole, fallbackHeading);
            bool inFront = at.y < feet.y - CrateInFrontEpsilonMeters;
            Transform t = box.transform;
            float z = _hull.transform.position.z + (inFront ? 0f : CrateBehindDepthMeters);
            t.SetPositionAndRotation(new Vector3(at.x, at.y, z), Quaternion.identity);
            int order = inFront ? herOrder + 1 : herOrder;
            if (box.sortingOrder != order) box.sortingOrder = order;
            Sprite facing = CrateFacing(_def, heading);
            if (box.sprite != facing) box.sprite = facing;

            IDeckOccupantSlots slots = hull != null ? hull.DeckOccupants : null;
            // A mesh crate stands in for the picture: the hull draws it, so the picture holds no slot.
            if (!box.enabled || slots == null || _crateMeshes[g] != null)
            {
                ReleaseCrateSlot(g);
                return;
            }
            if (_crateSlotHost != null && !ReferenceEquals(_crateSlotHost, slots)) ReleaseCrateSlots();
            _crateSlotHost = slots;
            if (_crateSlots[g] < 0) _crateSlots[g] = slots.Claim(_crateBoxes[g]);
            if (_crateSlots[g] < 0) { WriteCrateOccluder(g, 0f, 0f); return; }   // refused: drawn uncut, never half-hidden
            // The crate's depth is the corner of its footprint nearest the camera, not its middle: the middle
            // let the planking under its near half cut its near side away, leaving only the lid.
            slots.Set(_crateSlots[g], _crateBoxes[g], CrateDepthPoint(sole, _def.DeckCrateFootprintMeters, heading), true);
            WriteCrateOccluder(g, slots.OccluderId(_crateSlots[g]), slots.OccluderIdTop);
        }

        /// <summary>The point a picture crate publishes as its depth on a mesh hull: the corner of its footprint
        /// nearest the camera at her drawn heading (<see cref="DeckFootprintMath.NearestCorner"/>), or the
        /// crate's middle when the Def gives it no footprint.</summary>
        public static Vector3 CrateDepthPoint(Vector3 sole, Vector2 footprintMeters, float drawnHeadingDegrees)
            => DeckFootprintMath.NearestCorner(sole, footprintMeters, drawnHeadingDegrees);

        // ---- the deck gear as meshes ------------------------------------------------------------------

        /// <summary>The fitting slot a grade's mesh crate hangs in on her hull.</summary>
        public static string CrateMeshSlot(int grade) => "NpcDeckCrate" + grade;

        /// <summary>The fitting slot the mesh pot at her hauler hangs in.</summary>
        public const string PotMeshSlot = "NpcDeckPot";

        /// <summary>True while the pot at her hauler is drawn by her hull as a mesh; the presenter then draws no
        /// pot picture there.</summary>
        public bool DrawsPotAsMesh => Live(_potMesh);

        /// <summary>True while the mesh pot is drawn at her hauler this frame.</summary>
        public bool PotMeshShown => Live(_potMesh) && _potMesh.Visible;

        /// <summary>True while grade <paramref name="grade"/>'s crate is drawn by her hull as a mesh.</summary>
        public bool DrawsCrateAsMesh(int grade) =>
            grade >= 0 && grade < _crateMeshes.Length && Live(_crateMeshes[grade]);

        /// <summary>Whether a pot is at her hauler this frame. Written by the presenter after it has drawn her
        /// pots; read by <see cref="Place"/>.</summary>
        public void SetPotAboard(bool aboard) => _potAboard = aboard;

        /// <summary>
        /// Bolt the crates and the pot to her hull as meshes, once per hull visual: only a MESH hull (one that
        /// can hide what stands on her, <see cref="IDeckOccupantSlots.Capacity"/> above 0) takes them, and only
        /// where the Def names a baked mesh. A re-skin that replaces her visual is met by bolting them again.
        /// </summary>
        private void EnsureMeshes(IBoatHullPresenter hull)
        {
            GameObject host = hull != null && hull.Visual != null ? hull.Visual.gameObject : null;
            bool mesh = host != null && hull.DeckOccupants != null && hull.DeckOccupants.Capacity > 0;
            if (!mesh) host = null;
            if (host == _meshHost && !MeshLost()) return;

            DetachMeshes();
            _meshHost = host;
            IHullMeshPresentationService service = HullMeshPresentation.Service;
            if (host == null || service == null) return;

            for (int g = 0; g < _crateMeshes.Length; g++)
            {
                if (_crateBoxes[g] == null || _def.DeckCrateMesh == null) continue;
                _crateMeshes[g] = service.AttachProp(host, _def.DeckCrateMesh, CrateMeshSlot(g));
                if (_crateMeshes[g] != null) _crateMeshes[g].Visible = false;
            }
            HullPropMeshDef pot = _def.Trap != null ? _def.Trap.PotMesh : null;
            if (pot != null)
            {
                _potMesh = service.AttachProp(host, pot, PotMeshSlot);
                if (_potMesh != null)
                {
                    _potMesh.Visible = false;
                    _potMesh.LocalRotation = Quaternion.AngleAxis(_def.PotAboardYawDegrees, Vector3.forward);
                    _potRest = PotRestPoint(_deck, _potStation, HalfAcross(pot.Mesh, _def.PotAboardYawDegrees));
                }
            }
        }

        /// <summary>A bolted mesh whose hull was rebuilt under it (its renderer destroyed with her old visual).</summary>
        private bool MeshLost()
        {
            if (_potMesh != null && !Live(_potMesh)) return true;
            for (int g = 0; g < _crateMeshes.Length; g++)
                if (_crateMeshes[g] != null && !Live(_crateMeshes[g])) return true;
            return false;
        }

        private static bool Live(IHullPropRenderer r) => r != null && !(r is Object o && o == null);

        private void DetachMeshes()
        {
            IHullMeshPresentationService service = HullMeshPresentation.Service;
            bool hostAlive = _meshHost != null;
            for (int g = 0; g < _crateMeshes.Length; g++)
            {
                if (_crateMeshes[g] != null && hostAlive) service?.DetachProp(_meshHost, CrateMeshSlot(g));
                _crateMeshes[g] = null;
                if (_crateBoxes[g] != null) _crateBoxes[g].forceRenderingOff = false;
            }
            if (_potMesh != null && hostAlive) service?.DetachProp(_meshHost, PotMeshSlot);
            _potMesh = null;
            _meshHost = null;
        }

        /// <summary>A grade's mesh crate stands on her sole at its stowing point and is shown while the crate
        /// holds a keeper; the picture crate keeps its place and its enabled state (what is aboard is still
        /// readable) but draws nothing.</summary>
        private void PlaceCrateMesh(int g)
        {
            SpriteRenderer box = _crateBoxes[g];
            IHullPropRenderer mesh = _crateMeshes[g];
            if (!Live(mesh))
            {
                if (box.forceRenderingOff) box.forceRenderingOff = false;
                return;
            }
            if (_load.Grade == g) _load.DeckMesh = mesh as IFigureLoadMesh;
            mesh.FitmentOffsetMeters = OnTheSole(_crateStand[g]);
            if (mesh.Visible != box.enabled) mesh.Visible = box.enabled;
            if (!box.forceRenderingOff) box.forceRenderingOff = true;
        }

        /// <summary>The mesh pot is landed on her rail beside the hauler while a pot is aboard.</summary>
        private void PlacePotMesh()
        {
            if (!Live(_potMesh)) return;
            _potMesh.FitmentOffsetMeters = _potRest;
            if (_potMesh.Visible != _potAboard) _potMesh.Visible = _potAboard;
        }

        /// <summary>
        /// Where a hauled pot is landed at <paramref name="station"/> (hull-local metres): on the WASHBOARD on that
        /// side of her, in the middle of the strip across at that station, at the washboard's own height, all read
        /// off her deck data (the sidecar's washboard polygons and their fitted height planes), so every hull lands
        /// it on its own rail. A hull with no washboard there lands it on the sole under the station.
        /// </summary>
        /// <para>A pot wider across her than the strip (laid across the rail, its D end outboard) stands with its
        /// outer end flush with the rail's outer edge, so it never hangs over the water; its inner end reaches
        /// in over the deck. <paramref name="halfAcrossMeters"/> is half its extent across her hull.</para>
        public static Vector3 PotRestPoint(BoatDeckDef deck, Vector2 station, float halfAcrossMeters)
        {
            if (deck != null && TryWashboardStrip(deck, station, out Vector3 rail, out float outerX))
            {
                float flush = outerX - Mathf.Sign(outerX) * halfAcrossMeters;
                if (Mathf.Abs(flush) < Mathf.Abs(rail.x)) rail.x = flush;
                return rail;
            }
            float height = 0f;
            if (deck != null && deck.HasWalkableDeck())
            {
                int hint = 0;
                deck.ClampToWalkable(station, ref hint, out height);
            }
            return new Vector3(station.x, station.y, height);
        }

        /// <summary>Half the extent across her hull (x) of <paramref name="mesh"/> turned by
        /// <paramref name="yawDegrees"/> about the vertical; 0 with no mesh.</summary>
        public static float HalfAcross(Mesh mesh, float yawDegrees)
        {
            if (mesh == null) return 0f;
            Vector3 e = mesh.bounds.extents;
            float r = yawDegrees * Mathf.Deg2Rad;
            return Mathf.Abs(Mathf.Cos(r)) * e.x + Mathf.Abs(Mathf.Sin(r)) * e.y;
        }

        /// <summary>The middle of the washboard strip on <paramref name="station"/>'s side, across at its station,
        /// with the washboard's height there. False where no washboard on that side spans the station.</summary>
        public static bool TryWashboardMiddle(BoatDeckDef deck, Vector2 station, out Vector3 point)
            => TryWashboardStrip(deck, station, out point, out _);

        /// <summary><see cref="TryWashboardMiddle"/>, with the strip's outer edge (its x farthest from her
        /// centreline) at the station.</summary>
        public static bool TryWashboardStrip(BoatDeckDef deck, Vector2 station, out Vector3 point, out float outerX)
        {
            point = default;
            outerX = 0f;
            if (deck == null || deck.Areas == null) return false;
            for (int i = 0; i < deck.Areas.Length; i++)
            {
                DeckArea a = deck.Areas[i];
                if (a == null || a.Kind != DeckAreaKind.Washboard || !a.IsUsable()) continue;
                if (station.y < a.Bounds.y || station.y > a.Bounds.w) continue;
                if (Mathf.Sign(a.Bounds.x + a.Bounds.z) != Mathf.Sign(station.x)) continue;   // the other side
                float lo = float.PositiveInfinity, hi = float.NegativeInfinity;
                Vector2[] o = a.Outline;
                for (int k = 0; k < o.Length; k++)
                {
                    Vector2 p = o[k], q = o[(k + 1) % o.Length];
                    if ((p.y <= station.y) == (q.y <= station.y)) continue;
                    float x = p.x + (station.y - p.y) * (q.x - p.x) / (q.y - p.y);
                    lo = Mathf.Min(lo, x);
                    hi = Mathf.Max(hi, x);
                }
                if (hi < lo) continue;
                var mid = new Vector2(0.5f * (lo + hi), station.y);
                point = new Vector3(mid.x, mid.y, deck.HeightAt(i, mid));
                outerX = station.x >= 0f ? hi : lo;
                return true;
            }
            return false;
        }

        /// <summary>The crate picture for a drawn hull heading: the deck sheet's facing nearest it, else the
        /// landing crate at every heading.</summary>
        public static Sprite CrateFacing(NpcPotDayDef def, float headingDegrees)
        {
            if (def == null) return null;
            if (!HasDeckCrateArt(def)) return def.LandingCrateSprite;
            int n = def.DeckCrateFacings.Length;
            return def.DeckCrateFacings[IsoFacing.HeadingToFacingIndex(headingDegrees, n, 0f)];
        }

        private static bool HasDeckCrateArt(NpcPotDayDef def)
        {
            Sprite[] f = def.DeckCrateFacings;
            if (f == null || f.Length == 0) return false;
            for (int i = 0; i < f.Length; i++) if (f[i] == null) return false;
            return true;
        }

        /// <summary>A missing shader is never fatal: the crates keep the default sprite material and draw uncut.</summary>
        private Material CrateMaterial()
        {
            if (_crateMaterial != null) return _crateMaterial;
            Shader shader = Shader.Find(OccludedSpriteShader);
            if (shader == null) return null;
            _crateMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            return _crateMaterial;
        }

        private void WriteCrateOccluder(int g, float id, float top)
        {
            SpriteRenderer box = _crateBoxes[g];
            if (box == null || _crateIdWritten[g] == id) return;
            _block ??= new MaterialPropertyBlock();
            box.GetPropertyBlock(_block);
            _block.SetFloat(DeckOccluderIdProperty, id);
            _block.SetFloat(DeckOccluderIdTopProperty, top);
            box.SetPropertyBlock(_block);
            _crateIdWritten[g] = id;
        }

        private void ReleaseCrateSlot(int g)
        {
            if (_crateSlots[g] < 0) return;
            _crateSlotHost?.Release(_crateSlots[g], _crateBoxes[g]);
            _crateSlots[g] = -1;
            WriteCrateOccluder(g, 0f, 0f);
        }

        private void ReleaseCrateSlots()
        {
            for (int g = 0; g < _crateSlots.Length; g++) ReleaseCrateSlot(g);
            _crateSlotHost = null;
        }

        /// <summary>The crate box for <paramref name="grade"/>, or null when the Def does not stow as crates.</summary>
        public SpriteRenderer CrateBox(int grade) => grade >= 0 && grade < _crateBoxes.Length ? _crateBoxes[grade] : null;

        /// <summary>
        /// ⭐ <b>Where a deck point is DRAWN this frame</b>, world metres. A hull with a continuous attitude (a
        /// mesh) is drawn rocked, heaved and bobbed: the point is the picture's own origin plus the point
        /// projected through her drawn heading, bake elevation and APPLIED roll, pitch and heave
        /// (<see cref="MountedRockPoseMath.TryDrawnPoint"/>, the stern gear's placement). A sprite hull's rock
        /// is her baked frame grid, so the point is projected level from her physics root through her drawn
        /// heading and elevation, as the rider and the stern gear do. With no presenter at all, the plan view
        /// through <paramref name="fallbackHeadingDegrees"/>.
        /// </summary>
        public static Vector2 DrawnDeckPoint(Vector2 boatPosition, IBoatHullPresenter hull, Vector3 deckPoint,
                                             float fallbackHeadingDegrees)
        {
            var flat = new Vector2(deckPoint.x, deckPoint.y);
            if (hull == null) return boatPosition + DeckAreaMath.DeckToWorld(flat, deckPoint.z, fallbackHeadingDegrees);
            float heading = hull.DrawnHeadingDegrees();
            float elevation = hull.BakeElevationDegrees;
            if (hull.SupportsContinuousRock && hull.Visual != null &&
                MountedRockPoseMath.TryDrawnPoint(hull.Visual.position, deckPoint, heading, hull.AppliedRollDegrees,
                                                  hull.AppliedPitchDegrees, hull.AppliedHeaveMeters, elevation,
                                                  out Vector2 drawn))
                return drawn;
            return boatPosition + DeckAreaMath.DeckToWorld(flat, deckPoint.z, heading, elevation);
        }

        /// <summary>The hull's presenter this frame: the host's current one, else the one found at binding.
        /// Presenters are plain objects, never components, so they cannot be found by a component search.</summary>
        public IBoatHullPresenter LiveHull()
        {
            if (_host == null && _hull != null) _hull.TryGetComponent(out _host);
            IBoatHullPresenter p = _host != null && _host.Presenter != null ? _host.Presenter : _resolvedHull;
            return p is Object o && o == null ? null : p;
        }

        /// <summary>A deck point on the sole under it: the walkable deck's own height there.</summary>
        private Vector3 OnTheSole(Vector2 deckPoint)
        {
            if (_deck == null || !_deck.HasWalkableDeck()) return new Vector3(deckPoint.x, deckPoint.y, 0f);
            int hint = 0;
            _deck.ClampToWalkable(deckPoint, ref hint, out float height);
            return new Vector3(deckPoint.x, deckPoint.y, height);
        }

        private static void SetWorld(SpriteRenderer r, Vector2 at)
        {
            Transform t = r.transform;
            t.SetPositionAndRotation(new Vector3(at.x, at.y, t.position.z), Quaternion.identity);
        }

        /// <summary>The animal in her hand, from the catch art's held sheet at her facing; null (nothing drawn)
        /// when the species has no held art. Looked up only when the animal or her facing cell changes.</summary>
        private Sprite HeldSprite(in CatchItem item, float facingDegrees)
        {
            int key = Mathf.RoundToInt(Mathf.Repeat(facingDegrees, 360f));
            if (!ReferenceEquals(item.SpeciesId, _heldSpecies) || item.WeightKg != _heldWeightKg || key != _heldFacingKey)
            {
                _heldSpecies = item.SpeciesId;
                _heldWeightKg = item.WeightKg;
                _heldFacingKey = key;
                _heldSprite = FishArtLibrary.HeldCatchSprite(item.SpeciesId, item.WeightKg, facingDegrees);
            }
            return _heldSprite;
        }

        // ---- the hand ---------------------------------------------------------------------------------

        // Derivative of the existing clamped interpolation, in deck metres per clock second. No frame
        // history: loading mid-step and seeking the same instant produce the same gait and facing.
        private static Vector2 WalkVelocity(Vector2 from, Vector2 to, float progress, double seconds)
            => seconds > 0d && progress >= 0f && progress < 1f ? (to - from) / (float)seconds : Vector2.zero;

        /// <summary>A world point as hull-local metres on a boat lying at the Def's berth.</summary>
        private Vector2 ToDeck(Vector2 world)
        {
            Vector2 d = world - _def.BerthPosition;
            return new Vector2(Vector2.Dot(d, NpcPotDay.Starboard(_def.BerthHeadingDegrees)),
                               Vector2.Dot(d, NpcPotDay.Along(_def.BerthHeadingDegrees)));
        }

        private Vector2 OnDeck(Vector2 deckPoint)
        {
            if (_deck == null || !_deck.HasWalkableDeck()) return deckPoint;
            int hint = 0;
            return _deck.ClampToWalkable(deckPoint, ref hint, out _);
        }

        private void StandAt(Vector2 deckPoint)
        {
            if (_stood && (deckPoint - _stand).sqrMagnitude < StandEpsilonMeters * StandEpsilonMeters) return;
            _stood = true;
            _stand = deckPoint;
            float height = 0f;
            Vector2 on = deckPoint;
            if (_deck != null && _deck.HasWalkableDeck()) on = _deck.ClampToWalkable(deckPoint, ref _areaHint, out height);
            _hull.StandTheSkipperAt(new Vector3(on.x, on.y, height));
        }

        private void Face(float headingDegrees)
        {
            if (_skipper == null) return;
            if (!float.IsNaN(_facing) && Mathf.Abs(Mathf.DeltaAngle(_facing, headingDegrees)) < FacingEpsilonDegrees) return;
            _facing = headingDegrees;
            _skipper.HoldHeading(Mathf.Repeat(headingDegrees, 360f));
        }

        /// <summary>What is in her hands this frame, and where on the deck; drawn by <see cref="Place"/>. A crate
        /// is held at her feet and lifted by the Def's carry offset (as she carries it ashore); an animal at her
        /// hands' height. Both at the art's own pixel size.</summary>
        private void Carry(Sprite sprite, Vector2 hullLocal, bool crate)
        {
            float height = 0f;
            if (_deck != null && _deck.HasWalkableDeck())
            {
                int hint = 0;
                _deck.ClampToWalkable(hullLocal, ref hint, out height);
            }
            _inHandDeck = new Vector3(hullLocal.x, hullLocal.y, crate ? height : height + _def.HandHeightMeters);
            _inHandScreenOffset = crate ? _def.CrateCarryOffsetMeters : Vector2.zero;
            _inHandIsCrate = crate;
            if (sprite == null)
            {
                if (_inHand.enabled) _inHand.enabled = false;
                return;
            }
            if (_inHand.sprite != sprite) _inHand.sprite = sprite;
            if (!_inHand.enabled) _inHand.enabled = true;
        }

        private void Splash()
        {
            TrapDef trap = _def.Trap;
            if (trap == null || trap.SplashBurstFrames == null || trap.SplashBurstFrames.Length == 0) return;
            // Where the hand let go, in the world: the over-the-side point on her drawn hull, even when the
            // animal itself had no held art to draw.
            Vector2 at = DrawnDeckPoint(_hull.transform.position, LiveHull(), _inHandDeck, -_hull.transform.eulerAngles.z);
            TrapSplashFx.Play(trap.SplashBurstFrames, trap.SplashBurstFps, at);
        }

        // ---- the crates -------------------------------------------------------------------------------

        private void FillCrates(NpcPotDayCatch catchOfTheDay, double now, NpcPotLanding landing)
        {
            bool newDay = catchOfTheDay != null && catchOfTheDay.DayIndex != _shownDay;
            for (int g = 0; g < _crates.Length; g++)
            {
                int stowed = catchOfTheDay != null ? catchOfTheDay.StowedAt(now, g) : 0;
                if (landing != null) stowed = Mathf.Max(0, stowed - landing.LandedAt(now, g));   // those crates have gone up the ladder
                int show = Mathf.Min(stowed, _crates[g].Length);
                if (_crateBoxes[g] != null)
                {
                    // Stowed as crates: the crate stands on the sole once it holds a keeper; the animals are in it.
                    // ShownInCrate still counts what the crate holds; no animal is drawn loose.
                    bool full = show > 0;
                    if (_crateBoxes[g].enabled != full) _crateBoxes[g].enabled = full;
                    _shown[g] = show;
                    continue;
                }
                if (show == _shown[g] && !newDay) continue;

                int slot = 0;
                for (int p = 0; catchOfTheDay != null && p < catchOfTheDay.PotCount && slot < show; p++)
                {
                    var animals = catchOfTheDay.Animals(p);
                    for (int k = 0; k < animals.Count && slot < show; k++)
                    {
                        if (!animals[k].Keeper || animals[k].Grade != g || now < animals[k].DoneAt) continue;
                        // The catch art's lay sprite at its own size; a species with none is not drawn.
                        SpriteRenderer r = _crates[g][slot];
                        Sprite laid = FishArtLibrary.LaidCatchSprite(animals[k].Item.SpeciesId, animals[k].Item.WeightKg, slot);
                        slot++;
                        if (r.sprite != laid) r.sprite = laid;
                        if (r.enabled != (laid != null)) r.enabled = laid != null;
                    }
                }
                for (int j = slot; j < _crates[g].Length; j++)
                    if (_crates[g][j].enabled) _crates[g][j].enabled = false;
                _shown[g] = slot;
            }
            if (catchOfTheDay != null) _shownDay = catchOfTheDay.DayIndex;
        }

        private SpriteRenderer Make(string name, Vector2 hullLocal, int sortingLayer, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform, worldPositionStays: false);
            go.transform.localPosition = new Vector3(hullLocal.x, hullLocal.y, 0f);
            var r = go.AddComponent<SpriteRenderer>();
            r.sortingLayerID = sortingLayer;
            r.sortingOrder = sortingOrder;
            r.enabled = false;
            return r;
        }
    }
}

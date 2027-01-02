using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>THE THINGS SET DOWN ON THIS DECK</b> — a bucket, a shovel, a rod, a fuel can the player put down
    /// aboard. The Boats half of the deck set-down seam (<see cref="IDeckSetDown"/>): the Player lane decides
    /// WHEN something is set down and lifted; this decides WHERE on the deck it may go and draws it there.
    ///
    /// <para><b>Hull frame, drawn hull.</b> Each thing is kept as a deck spot in the hull's rig metres and
    /// re-placed every frame at the point the hull is DRAWN (her applied roll, pitch and heave, read off her
    /// presenter: <see cref="MountedRockPoseMath.TryDrawnPoint"/>), the same placement the stern deck gear
    /// uses. So it stays at its spot while she sails, turns and rocks, and it never parts from her picture.
    /// A sprite hull, whose rock is her baked frame grid, keeps the level placement, as her gear does.</para>
    ///
    /// <para><b>One deck occupant position per thing, held while it stands here</b>, published then
    /// consulted every frame (<see cref="IDeckOccupantSlots"/>): the wheelhouse in front of a bucket hides
    /// it, pixel for pixel. A set-down that would leave fewer than the configured free positions for people
    /// is REFUSED with a line, never drawn wrongly. If positions are later taken by someone else (a hull
    /// swapped under it), the thing draws un-occluded and the log says so once: the picture that shipped
    /// before occlusion existed, never half-hidden.</para>
    ///
    /// <para><b>Parented to the boat</b>, so it crosses regions with her and is still there when the player
    /// comes back aboard. <b>Saved</b> (save v30, <see cref="SaveData.DeckItems"/>): each thing placed in a
    /// region with an authored id is written under this deck's <see cref="DeckKey"/> with its deck spot, its
    /// bearing and its contents, whenever something is set down or lifted and just before every save. On load
    /// the thing is found by its id (<see cref="SavedCarriables"/>) and stood back on its spot, so it is not
    /// also at its scene spot; one whose region is not loaded yet waits and is stood here once it loads.</para>
    ///
    /// <para>Written on the boat's physics root by <see cref="BoatHullSkinner"/> with the presenter host.
    /// Allocation-free per frame (rule 7); every distance is a <see cref="GameConfig"/> tunable (rule 6).</para>
    /// </summary>
    [DisallowMultipleComponent]
    // After the hull's attitude (-110/-120), like the stern deck gear.
    [DefaultExecutionOrder(90)]
    public sealed class DeckSetDownHost : MonoBehaviour, IDeckSetDown
    {
        /// <summary>The occluding sprite shader and its two ids — named, not reached for through Art (rule 4);
        /// the same string contract the stern deck gear and the deck rider spell.</summary>
        private const string OccludedSpriteShader = "HiddenHarbours/DeckOccludedSprite";
        private static readonly int DeckOccluderIdProperty = Shader.PropertyToID("_HHDeckOccluderId");
        private static readonly int DeckOccluderIdTopProperty = Shader.PropertyToID("_HHDeckOccluderIdTop");

        private sealed class Entry
        {
            public IDeckSetDownItem Item;
            public Transform Transform;
            public SpriteRenderer Renderer;
            public SpriteRenderer With;      // a second picture of the same thing (a lid), hidden like the first
            public Material OriginalMaterial;
            public Transform HomeParent;
            public Vector3 Spot;
            public float Bearing;
            public int Slot = -1;
            public float IdWritten = -1f;
            public float TopWritten = -1f;
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private readonly List<DeckItemDto> _waiting = new List<DeckItemDto>();   // saved, region not loaded yet
        private bool _restored;          // restored from the save since the last load
        private string _configuredKey;   // test seam
        private readonly List<Vector3> _spots = new List<Vector3>();   // reused for the rule's spacing read
        private MaterialPropertyBlock _block;
        private Material _occluderMaterial;
        private IDeckOccupantSlots _heldSlots;
        private BoatHullPresenterHost _presenterHost;
        private IBoatHullPresenter _fallbackPresenter;
        private bool _fallbackResolved;
        private bool _warnedOverflow;

        // Test seam: a presenter and a deck stated directly (EditMode never runs the skinner).
        private IBoatHullPresenter _configuredPresenter;
        private BoatDeckDef _configuredDeck;
        private bool _configured;

        /// <inheritdoc/>
        public int Count => _entries.Count;

        /// <summary>The thing set down on her last, or null on a clear deck. Her own container is not one.</summary>
        public ICarriable LastSetDown => _entries.Count > 0 ? _entries[_entries.Count - 1].Item : null;

        /// <summary>How many things drew un-occluded on the last frame because the hull refused a position.
        /// For tests and tooling.</summary>
        public int RefusedClaims { get; private set; }

        /// <summary>The occupant position a thing holds, or -1. For tests and tooling.</summary>
        public int SlotOf(ICarriable thing)
        {
            int i = IndexOf(thing);
            return i >= 0 ? _entries[i].Slot : -1;
        }

        /// <summary>Give this deck a presenter and deck data directly (tests, editor tooling). Either may be
        /// null: null presenter = level placement and no occlusion; null deck = <see cref="DeckSetDownRefusal.NoDeck"/>.</summary>
        public void Configure(IBoatHullPresenter presenter, BoatDeckDef deck)
        {
            _configuredPresenter = presenter;
            _configuredDeck = deck;
            _configured = true;
        }

        /// <summary>Put a deck host on a boat root if it has none (the skinner, on every skin). Idempotent.</summary>
        public static DeckSetDownHost EnsureOn(GameObject root)
        {
            if (root == null) return null;
            var host = root.GetComponent<DeckSetDownHost>();
            return host != null ? host : root.AddComponent<DeckSetDownHost>();
        }

        // ---- IDeckSetDown ---------------------------------------------------------------------------

        /// <inheritdoc/>
        public bool Holds(ICarriable thing) => IndexOf(thing) >= 0;

        /// <inheritdoc/>
        public DeckSetDownRefusal CanPlace(Vector3 feetRigLocal, out Vector3 spotRigLocal)
            => Decide(feetRigLocal, out spotRigLocal);

        /// <inheritdoc/>
        public DeckSetDownRefusal TryPlace(IDeckSetDownItem item, Vector3 feetRigLocal, float bearingDegrees,
                                           Transform homeParent)
        {
            if (item == null || item.Transform == null) return DeckSetDownRefusal.NoDeck;
            if (Holds(item)) return DeckSetDownRefusal.None;

            DeckSetDownRefusal refusal = Decide(feetRigLocal, out Vector3 spot);
            if (refusal != DeckSetDownRefusal.None) return refusal;

            var e = new Entry
            {
                Item = item,
                Transform = item.Transform,
                Renderer = item.DeckRenderer,
                HomeParent = homeParent,
                Spot = spot,
                Bearing = bearingDegrees,
            };

            // The claim is taken NOW, not on the next draw: a set-down the hull cannot hide is refused here,
            // with nothing moved, rather than drawn through her wheelhouse for a frame.
            IDeckOccupantSlots slots = Slots(Presenter());
            if (slots.Capacity > 0)
            {
                e.Slot = slots.Claim(e);
                if (e.Slot < 0) return DeckSetDownRefusal.DeckFull;
                _heldSlots = slots;
            }

            e.Transform.SetParent(transform, worldPositionStays: true);
            Dress(e);
            _entries.Add(e);
            item.OnSetDownOnDeck(this);
            Draw();   // stood where she is drawn THIS frame
            WriteRows(GameServices.Save?.Current);
            return DeckSetDownRefusal.None;
        }

        /// <inheritdoc/>
        public bool TryTakeBack(ICarriable thing, out Transform homeParent)
        {
            homeParent = null;
            int i = IndexOf(thing);
            if (i < 0) return false;
            Entry e = _entries[i];
            homeParent = e.HomeParent;
            Hand(e);
            _entries.RemoveAt(i);
            WriteRows(GameServices.Save?.Current);
            return true;
        }

        /// <inheritdoc/>
        public bool TryGetSpot(ICarriable thing, out Vector3 spotRigLocal)
        {
            int i = IndexOf(thing);
            spotRigLocal = i >= 0 ? _entries[i].Spot : default;
            return i >= 0;
        }

        /// <inheritdoc/>
        public bool TryGetLevelPoint(ICarriable thing, out Vector2 world)
        {
            int i = IndexOf(thing);
            if (i < 0) { world = default; return false; }
            IBoatHullPresenter hull = Presenter();
            world = LevelPoint(_entries[i].Spot, Heading(hull), Elevation(hull));
            return true;
        }

        // ---- the rule -------------------------------------------------------------------------------

        private DeckSetDownRefusal Decide(Vector3 feet, out Vector3 spot)
        {
            feet = BesideFixture(feet);
            spot = feet;
            BoatDeckDef deck = Deck();
            bool hasDeck = deck != null && deck.HasWalkableDeck();
            Vector2 clamped = new Vector2(feet.x, feet.y);
            float height = feet.z;
            if (hasDeck)
            {
                int hint = -1;
                clamped = deck.ClampToWalkable(clamped, ref hint, out height, includeWashboards: false);
            }

            _spots.Clear();
            for (int i = 0; i < _entries.Count; i++) _spots.Add(_entries[i].Spot);

            IDeckOccupantSlots slots = Slots(Presenter());
            bool hasHelm = hasDeck && deck.HasHelmStation;
            Vector2 helm = hasHelm ? new Vector2(deck.HelmStationLocalMeters.x, deck.HelmStationLocalMeters.y)
                                   : Vector2.zero;
            DeckSetDownRefusal refusal = DeckSetDownRule.Check(hasDeck, feet, clamped, height, hasHelm, helm, _spots,
                                                               slots.Capacity, slots.ActiveCount, Tuning());
            if (refusal == DeckSetDownRefusal.None) spot = new Vector3(clamped.x, clamped.y, height);
            return refusal;
        }

        private static DeckSetDownTuning Tuning() => DeckSetDownTuning.From(GameServices.Config);

        // ---- her own container -----------------------------------------------------------------------

        // The hull's own container: drawn, sorted and hidden like a thing set down, and nothing is set down in it,
        // but it is part of her: not counted, not taken up, not saved.
        private Entry _fixture;

        /// <summary>Stand her own container on her deck at <paramref name="deckMeters"/> (x starboard, y bow).</summary>
        internal void StandFixture(IDeckSetDownItem item, Vector2 deckMeters, float bearingDegrees, Vector2 halfSize = default,
                                   SpriteRenderer with = null)
        {
            RemoveFixture();
            float height = 0f;
            BoatDeckDef deck = Deck();
            int hint = -1;
            if (deck != null && deck.HasWalkableDeck()) deck.ClampToWalkable(deckMeters, ref hint, out height, includeWashboards: false);
            _fixture = new Entry
            {
                Item = item,
                Transform = item.Transform,
                Renderer = item.DeckRenderer,
                With = with,
                Spot = new Vector3(deckMeters.x, deckMeters.y, height),
                Bearing = bearingDegrees,
            };
            bool along = Mathf.Abs(Mathf.Sin(bearingDegrees * Mathf.Deg2Rad)) > 0.7f;
            _fixtureHalf = along ? new Vector2(halfSize.y, halfSize.x) : halfSize;
            Dress(_fixture);
            for (int i = 0; i < _entries.Count; i++) _entries[i].Spot = BesideFixture(_entries[i].Spot);
            Draw();
        }

        /// <summary>Take her own container off the deck again. Its object stays its owner's.</summary>
        internal void RemoveFixture()
        {
            if (_fixture == null) return;
            Hand(_fixture);
            _fixture = null;
        }

        private Vector2 _fixtureHalf;

        // A spot in her own container, or half in it, moved along her to beside it; any other as it is. What an older
        // save has standing there comes out beside it too.
        private Vector3 BesideFixture(Vector3 spot)
        {
            if (_fixture == null || _fixtureHalf == Vector2.zero) return spot;
            float room = Tuning().SpacingMeters * 0.5f;
            Vector2 off = spot - _fixture.Spot;
            if (Mathf.Abs(off.x) >= _fixtureHalf.x + room || Mathf.Abs(off.y) >= _fixtureHalf.y + room) return spot;
            spot.y = _fixture.Spot.y + (off.y < 0f ? -1f : 1f) * (_fixtureHalf.y + room);
            BoatDeckDef deck = Deck();
            if (deck == null || !deck.HasWalkableDeck()) return spot;
            int hint = -1;
            Vector2 on = deck.ClampToWalkable(spot, ref hint, out float height, includeWashboards: false);
            return new Vector3(on.x, on.y, height);
        }

        private void Dress(Entry e)
        {
            if (e.Renderer == null) return;
            e.OriginalMaterial = e.Renderer.sharedMaterial;
            Material occluder = EnsureOccluderMaterial();
            if (occluder != null) e.Renderer.sharedMaterial = occluder;
            if (e.With != null && occluder != null) e.With.sharedMaterial = occluder;
        }

        // ---- drawing --------------------------------------------------------------------------------

        private void LateUpdate()
        {
            if (!_restored && ShellFlow.Phase == ShellPhase.Playing) RestoreFromSave(GameServices.Save?.Current);
            else if (_waiting.Count > 0) KeepWaiting();
            Draw();
        }

        /// <summary>Place, sort and occlude everything on this deck for the frame. Public and input-free so
        /// a test can step it without a play-mode loop.</summary>
        public void Draw()
        {
            RefusedClaims = 0;
            DropDestroyed();
            if (_entries.Count == 0 && _fixture == null) return;

            IBoatHullPresenter hull = Presenter();
            IDeckOccupantSlots slots = Slots(hull);
            if (_heldSlots != null && !ReferenceEquals(_heldSlots, slots)) ReleaseAllSlots();
            _heldSlots = slots;

            float heading = Heading(hull);
            float shown = DrawnHull.HeadingOf(hull);
            Vector2 thrown = DrawnHull.RootOf(transform) - (Vector2)transform.position;
            float elevation = Elevation(hull);
            bool drawn = hull != null && hull.SupportsContinuousRock && hull.Visual != null;
            Vector3 boatPos = transform.position;

            for (int i = _fixture != null ? -1 : 0; i < _entries.Count; i++)
            {
                Entry e = i < 0 ? _fixture : _entries[i];
                Vector2 level = LevelPoint(e.Spot, heading, elevation);
                Vector3 world = new Vector3(level.x + thrown.x, level.y + thrown.y, boatPos.z);
                if (drawn &&
                    MountedRockPoseMath.TryDrawnPoint(hull.Visual.position, e.Spot, shown,
                                                      hull.AppliedRollDegrees, hull.AppliedPitchDegrees,
                                                      hull.AppliedHeaveMeters, elevation, out Vector2 p))
                    world = new Vector3(p.x, p.y, boatPos.z);
                e.Transform.position = world;

                if (e.Renderer != null)
                {
                    // The ORDER is the level point's, as the gear's is: a heave or a trim never re-sorts a
                    // bucket against the figures standing among it.
                    int order = DecorOrderFor(level.y);
                    if (e.Renderer.sortingOrder != order) e.Renderer.sortingOrder = order;
                }
                e.Item.ShowDeckHeading(shown + e.Bearing);

                // PUBLISH THEN CONSULT, every frame; the claim is held and re-asserted (idempotent), which is
                // what survives a hull disabled and re-enabled under it.
                float id = 0f, top = 0f;
                if (slots.Capacity > 0)
                {
                    e.Slot = slots.Claim(e);
                    if (e.Slot >= 0)
                    {
                        slots.Set(e.Slot, e, e.Spot, true);
                        id = slots.OccluderId(e.Slot);
                        top = slots.OccluderIdTop;
                    }
                    else
                    {
                        RefusedClaims++;
                        WarnOnce($"[DeckSetDown] {name}: the hull is out of deck occupant positions " +
                                 $"({slots.ActiveCount}/{slots.Capacity}); a thing set down on her deck draws " +
                                 "un-occluded rather than being hidden wrongly.");
                    }
                }
                WriteOccluder(e, id, top);
            }
        }

        private Vector2 LevelPoint(Vector3 spot, float heading, float elevation)
            => (Vector2)transform.position + DeckAreaMath.DeckToWorld(new Vector2(spot.x, spot.y), spot.z,
                                                                    heading, elevation);

        private static float Heading(IBoatHullPresenter hull) => hull != null ? hull.DrawnHeadingDegrees() : 0f;

        private static float Elevation(IBoatHullPresenter hull)
            => hull != null ? hull.BakeElevationDegrees : DeckAreaMath.PlanViewElevationDegrees;

        /// <summary>The decor band's Y → order rule from the shared band constants (ADR 0032) — the stern deck
        /// gear's own, so a bucket and a bait bin on one deck sort by one rule.</summary>
        private static int DecorOrderFor(float worldY)
            => Mathf.Clamp(Mathf.RoundToInt(SortingBands.DecorBase - worldY * SortingBands.OrdersPerMetre),
                           SortingBands.DecorFloor, SortingBands.DecorCeiling);

        // ---- reads ----------------------------------------------------------------------------------

        /// <summary>The presenter for the hull worn RIGHT NOW (a hull re-skinned in place hands a new one).</summary>
        private IBoatHullPresenter Presenter()
        {
            if (_configured) return _configuredPresenter;
            if (_presenterHost == null) _presenterHost = GetComponent<BoatHullPresenterHost>();
            if (_presenterHost != null && _presenterHost.Presenter != null) return _presenterHost.Presenter;
            // A scene-serialised rig the skinner has not touched: wrap it once, not per frame (rule 7).
            if (!_fallbackResolved)
            {
                _fallbackResolved = true;
                _fallbackPresenter = BoatHullPresenterHost.Resolve(gameObject);
            }
            return _fallbackPresenter;
        }

        private BoatDeckDef Deck() => _configured ? _configuredDeck : BoatDeckAreas.Resolve(gameObject);

        private static IDeckOccupantSlots Slots(IBoatHullPresenter hull)
        {
            IDeckOccupantSlots slots = hull != null ? hull.DeckOccupants : null;
            return slots ?? NoDeckOccupantSlots.Instance;
        }

        private int IndexOf(ICarriable thing)
        {
            if (thing == null) return -1;
            for (int i = 0; i < _entries.Count; i++)
                if (ReferenceEquals(_entries[i].Item, thing)) return i;
            return -1;
        }

        // ---- slots, materials, teardown -------------------------------------------------------------

        private void WriteOccluder(Entry e, float id, float top)
        {
            if (e.Renderer == null) return;
            if (e.IdWritten == id && e.TopWritten == top) return;
            _block ??= new MaterialPropertyBlock();
            e.Renderer.GetPropertyBlock(_block);
            _block.SetFloat(DeckOccluderIdProperty, id);
            _block.SetFloat(DeckOccluderIdTopProperty, top);
            e.Renderer.SetPropertyBlock(_block);
            if (e.With != null) e.With.SetPropertyBlock(_block);
            e.IdWritten = id;
            e.TopWritten = top;
        }

        /// <summary>Hand a thing back: release its position, zero its ids, give its sprite its own material.
        /// The thing itself is not moved; whoever lifts it re-parents it.</summary>
        private void Hand(Entry e)
        {
            ReleaseSlot(e);
            if (e.Renderer != null)
            {
                WriteOccluder(e, 0f, 0f);
                if (e.OriginalMaterial != null) e.Renderer.sharedMaterial = e.OriginalMaterial;
                if (e.With != null && e.OriginalMaterial != null) e.With.sharedMaterial = e.OriginalMaterial;
            }
        }

        private void ReleaseSlot(Entry e)
        {
            if (e.Slot < 0) return;
            _heldSlots?.Release(e.Slot, e);
            e.Slot = -1;
        }

        private void ReleaseAllSlots()
        {
            for (int i = 0; i < _entries.Count; i++) ReleaseSlot(_entries[i]);
            if (_fixture != null) ReleaseSlot(_fixture);
            _heldSlots = null;
            _warnedOverflow = false;
        }

        /// <summary>A thing destroyed while it stood here (a scene teardown) gives its position back.</summary>
        private void DropDestroyed()
        {
            if (_fixture != null && _fixture.Transform == null) { ReleaseSlot(_fixture); _fixture = null; }
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                if (_entries[i].Transform != null) continue;
                ReleaseSlot(_entries[i]);
                _entries.RemoveAt(i);
            }
        }

        private void OnDisable()
        {
            // A boat set inactive (her region slept) must not strand positions on her hull; the next draw
            // after she wakes re-claims them.
            ReleaseAllSlots();
        }

        private Material EnsureOccluderMaterial()
        {
            if (_occluderMaterial != null) return _occluderMaterial;
            Shader shader = Shader.Find(OccludedSpriteShader);
            if (shader == null)
            {
                Debug.LogWarning($"[DeckSetDown] Shader '{OccludedSpriteShader}' not found — things set down " +
                                 "on deck keep their own material and draw through the boat's superstructure.");
                return null;
            }
            _occluderMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            return _occluderMaterial;
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<GameLoaded>(OnGameLoaded);
            EventBus.Unsubscribe<SaveSnapshotting>(OnSaveSnapshotting);
            for (int i = 0; i < _entries.Count; i++) Hand(_entries[i]);
            _entries.Clear();
            RemoveFixture();
            if (_occluderMaterial == null) return;
            if (Application.isPlaying) Destroy(_occluderMaterial);
            else DestroyImmediate(_occluderMaterial);
            _occluderMaterial = null;
        }

        // ---- the save (v30) -------------------------------------------------------------------------

        private void Awake()
        {
            EventBus.Subscribe<GameLoaded>(OnGameLoaded);
            EventBus.Subscribe<SaveSnapshotting>(OnSaveSnapshotting);
        }

        private void OnGameLoaded(GameLoaded _)
        {
            // The fleet answers the same signal and may not have changed the hull yet: hers are the things of the boat
            // in the save, whichever of the two is first.
            SaveData save = GameServices.Save?.Current;
            BoatHullDef next = string.IsNullOrEmpty(_configuredKey) && TryGetComponent(out OwnedFleet fleet) ? fleet.SavedHull(save) : null;
            RestoreFromSave(save, next != null ? next.Id : DeckKey);
        }

        private void OnSaveSnapshotting(SaveSnapshotting _) => WriteRows(GameServices.Save?.Current);

        /// <summary>
        /// <b>Which deck this is, in the save.</b> The player's own boat (the root that wears his fleet's hulls)
        /// is keyed by the hull she wears, the key her fuel and instruments already use; any other boat by her
        /// scene and her place in it, which is stable for a boat placed in a region. Empty = not saveable.
        /// </summary>
        public string DeckKey
        {
            get
            {
                if (!string.IsNullOrEmpty(_configuredKey)) return _configuredKey;
                if (GetComponent<OwnedFleet>() != null)
                {
                    var boat = GetComponent<BoatController>();
                    return boat != null && boat.Hull != null ? boat.Hull.Id ?? "" : "";
                }
                return "scene:" + gameObject.scene.name + ":" + PathOf(transform);
            }
        }

        /// <summary>State the deck key directly (tests, editor tooling).</summary>
        public void ConfigureDeckKey(string key) => _configuredKey = key;

        /// <summary>How many saved things are still waiting for their region to load. For tests.</summary>
        public int WaitingRestores => _waiting.Count;

        /// <summary>
        /// Write what stands on this deck into <paramref name="save"/>, replacing this deck's rows: every thing
        /// with an authored id (<see cref="ISavedCarriable"/>), its spot, bearing and contents, and every saved
        /// thing still waiting for its region. Public so a test drives it without a save service.
        /// </summary>
        public void WriteRows(SaveData save)
        {
            if (save == null || _closed) return;
            string key = DeckKey;
            if (string.IsNullOrEmpty(key)) return;
            var rows = new List<DeckItemDto>(_entries.Count + _waiting.Count);
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry e = _entries[i];
                if (e.Transform == null || e.Item is not ISavedCarriable saved) continue;
                string id = saved.SaveInstanceId;
                if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(saved.DefId)) continue;
                var row = new DeckItemDto
                {
                    KindId = saved.DefId, InstanceId = id,
                    X = e.Spot.x, Y = e.Spot.y, Z = e.Spot.z, Bearing = e.Bearing,
                };
                saved.SaveContents(row.Catch, out row.Litres);
                rows.Add(row);
            }
            // A rod or a shovel on the back of somebody standing here: the save has no other row for it.
            foreach (IHandFigure body in HandActs.Everyone)
            {
                if (body.Hands is not ICarriedAboard aboard ||
                    !aboard.TryBackToolOn(this, out ISavedCarriable tool, out Vector3 spot, out float bearing)) continue;
                var row = new DeckItemDto
                {
                    KindId = tool.DefId, InstanceId = tool.SaveInstanceId, X = spot.x, Y = spot.y, Z = spot.z, Bearing = bearing,
                };
                tool.SaveContents(row.Catch, out row.Litres);
                rows.Add(row);
            }
            for (int i = 0; i < _waiting.Count; i++) rows.Add(Copy(_waiting[i]));
            CarriedItemRows.WriteDeck(save, key, rows);
        }

        /// <summary>
        /// Stand back on this deck what <paramref name="save"/> says stood on it. A thing already here stays; a
        /// thing that is in a hand or on another deck is let go (the load repair already gave a hand the win); a
        /// thing not loaded yet waits. Public so a test drives it without a load.
        /// </summary>
        public void RestoreFromSave(SaveData save) => RestoreFromSave(save, DeckKey);

        private void RestoreFromSave(SaveData save, string key)
        {
            if (_closed) return;
            _restored = true;
            _waiting.Clear();
            if (save == null) return;
            List<DeckItemDto> rows = CarriedItemRows.OnDeck(save, key);
            for (int i = 0; i < rows.Count; i++)
                if (!TryRestoreRow(rows[i])) _waiting.Add(Copy(rows[i]));
        }

        /// <summary>Try the waiting rows again (a region has loaded since). Public so a test settles it without a frame.</summary>
        public void KeepWaiting()
        {
            for (int i = _waiting.Count - 1; i >= 0; i--)
                if (TryRestoreRow(_waiting[i])) _waiting.RemoveAt(i);
        }

        /// <summary>True when the row is settled (stood here, or let go); false when it should wait.</summary>
        private bool TryRestoreRow(DeckItemDto row)
        {
            if (!SavedCarriables.TryGet(row.InstanceId, out ISavedCarriable thing)) return false;
            if (thing is not IDeckSetDownItem item || item.Transform == null) return true;
            if (Holds(item) || thing.AwayFromItsSpot) return true;
            thing.LoadContents(row.Catch, row.Litres);
            Restore(item, OnThisDeck(new Vector3(row.X, row.Y, row.Z)), row.Bearing, item.Transform.parent);
            return true;
        }

        /// <summary>A saved spot as it is, or, if it is off this deck (the row came from a bigger boat), the nearest
        /// free one aboard. With none free the thing still stands aboard: it is never left over the side.</summary>
        private Vector3 OnThisDeck(Vector3 saved)
        {
            BoatDeckDef deck = Deck();
            if (deck == null || !deck.HasWalkableDeck()) return saved;
            int hint = -1;
            Vector2 near = deck.ClampToWalkable(new Vector2(saved.x, saved.y), ref hint, out float height, includeWashboards: true);
            if (Vector2.Distance(near, new Vector2(saved.x, saved.y)) <= OffTheDeckMeters &&
                Mathf.Abs(height - saved.z) <= Tuning().FloorToleranceMeters) return saved;
            const int turns = 12, rings = 24;
            for (int ring = 0; ring <= rings; ring++)
                for (int k = 0; k < (ring == 0 ? 1 : turns); k++)
                {
                    float a = k * Mathf.PI * 2f / turns, r = ring * FreeSpotStepMeters;
                    var feet = new Vector3(near.x + r * Mathf.Cos(a), near.y + r * Mathf.Sin(a), height);
                    if (Decide(feet, out Vector3 free) == DeckSetDownRefusal.None) return free;
                }
            return new Vector3(near.x, near.y, height);
        }

        private const float OffTheDeckMeters = 0.05f, FreeSpotStepMeters = 0.2f;

        /// <summary>
        /// Stand <paramref name="item"/> at a SAVED deck spot: <see cref="TryPlace"/> without the placement rule
        /// (the spot was legal when it was chosen, and a load must not move it). The occupant position is still
        /// claimed; with none left it draws un-occluded and the log says so, the overflow rule
        /// <see cref="Draw"/> already keeps.
        /// </summary>
        public void Restore(IDeckSetDownItem item, Vector3 spotRigLocal, float bearingDegrees, Transform homeParent)
        {
            if (item == null || item.Transform == null || Holds(item)) return;
            var e = new Entry
            {
                Item = item,
                Transform = item.Transform,
                Renderer = item.DeckRenderer,
                HomeParent = homeParent,
                Spot = BesideFixture(spotRigLocal),
                Bearing = bearingDegrees,
            };
            IDeckOccupantSlots slots = Slots(Presenter());
            if (slots.Capacity > 0)
            {
                e.Slot = slots.Claim(e);
                _heldSlots = slots;
            }
            e.Transform.SetParent(transform, worldPositionStays: true);
            Dress(e);
            _entries.Add(e);
            item.OnSetDownOnDeck(this);
            Draw();
        }

        /// <summary>
        /// Everything standing on this deck, and every saved thing still waiting for its region, goes to the same
        /// spots on <paramref name="to"/>, and both decks are written. For two drawings of one boat changing places.
        /// </summary>
        public void HandAllTo(DeckSetDownHost to) => HandAll(to);

        /// <summary>This deck is about to go: what stands on it goes back to where its own scene keeps it, so that
        /// it is not destroyed with her, and this deck answers no save or load any more. Its rows stay as written.</summary>
        public void LetAllGo()
        {
            _closed = true;
            DropDestroyed();
            var leaving = new List<Entry>(_entries);
            _entries.Clear();
            _waiting.Clear();
            for (int i = 0; i < leaving.Count; i++)
            {
                Hand(leaving[i]);
                leaving[i].Transform.SetParent(leaving[i].HomeParent, worldPositionStays: true);
                IntoTheRegion(leaving[i].Transform);
                leaving[i].Item.OnSetDownOnDeck(null);
            }
        }

        // With no parent of its own left it would stay in the scene the boats travel in, which outlives the region:
        // loaded again, the region would bring a second one.
        private static void IntoTheRegion(Transform thing)
        {
            if (!Application.isPlaying || thing.parent != null) return;
            Scene region = SceneManager.GetActiveScene();
            if (region.isLoaded && thing.gameObject.scene != region) SceneManager.MoveGameObjectToScene(thing.gameObject, region);
        }

        private bool _closed;

        private void HandAll(DeckSetDownHost to)
        {
            if (to == null || to == this) return;
            DropDestroyed();
            var leaving = new List<Entry>(_entries);
            _entries.Clear();
            for (int i = 0; i < leaving.Count; i++)
            {
                Entry e = leaving[i];
                Hand(e);
                to.Restore(e.Item, e.Spot, e.Bearing, e.HomeParent);
            }
            to._waiting.AddRange(_waiting);
            _waiting.Clear();
            to._restored = true;
            _restored = true;
            to.WriteRows(GameServices.Save?.Current);
        }

        /// <summary>The bearing a thing on this deck was set down at, off the bow. For tests and tooling.</summary>
        public bool TryGetBearing(ICarriable thing, out float bearingDegrees)
        {
            int i = IndexOf(thing);
            bearingDegrees = i >= 0 ? _entries[i].Bearing : 0f;
            return i >= 0;
        }

        private static string PathOf(Transform t)
        {
            string path = t.name;
            for (Transform p = t.parent; p != null; p = p.parent) path = p.name + "/" + path;
            return path;
        }

        private static DeckItemDto Copy(DeckItemDto r) => new DeckItemDto
        {
            DeckKey = r.DeckKey, KindId = r.KindId, InstanceId = r.InstanceId,
            X = r.X, Y = r.Y, Z = r.Z, Bearing = r.Bearing,
            Catch = r.Catch != null ? new List<HeldCatchDto>(r.Catch) : new List<HeldCatchDto>(),
            Litres = r.Litres,
        };

        private void WarnOnce(string message)
        {
            if (_warnedOverflow) return;
            _warnedOverflow = true;
            Debug.LogWarning(message);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>A pail that visibly fills</b> — the presenter for a container whose fills are BAKED STATES
    /// rather than stacked item sprites.
    ///
    /// <para><b>Why the tote's renderer cannot do this job.</b> <see cref="CatchFillRenderer"/> places
    /// individual catch sprites on the tote rig's measured slot points and clips them to its rim; it needs
    /// <c>CatchStorageAnchors.json</c>, which publishes geometry for the TOTE and for nothing else. The
    /// bucket rig takes the other approach entirely — <c>bucketRig.js</c> bakes the whole picture per
    /// (tier × fill band × catch group × facing), <c>Bucket_pail_&lt;band&gt;_&lt;group&gt;_d&lt;dir&gt;</c>,
    /// which is why a pail can be drawn at 48×52 with a hollow interior and a wire bail and still read at
    /// 32 px/m. So the pail swaps a sprite; it never stacks one.</para>
    ///
    /// <para><b>The bands are the shared rule, not a second one.</b> Which band a fraction reads as comes
    /// from <see cref="CatchFillMath.BandFor"/> — the same pinning the deck tray uses: EMPTY only when
    /// truly empty, BRIM only when truly full, everything between spread across few/half/full. One fish in
    /// a twenty-clam pail therefore shows FEW and not empty, which is the whole diegetic point: you can
    /// see that you have something.</para>
    ///
    /// <para><b>Budget (rule 7).</b> Event-driven: the bridge pushes contents on the Core edges and this
    /// swaps at most one sprite reference. No per-frame work, no allocation, no <c>Find</c> — the sprite
    /// table is a serialized array indexed by arithmetic.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class BucketFillPresenter : MonoBehaviour, ICatchFillTarget
    {
        /// <summary>The four non-empty bands, in the rig's own order — the index base for
        /// <see cref="_fillSprites"/>. THE one table, shared with every other baked-state
        /// container (the clam hod), so the two cannot drift apart on order.</summary>
        public static readonly CatchFillBand[] Bands = CatchFillMath.FilledBands;

        /// <summary>How many facing rows the bucket rig bakes.</summary>
        public const int Facings = 8;

        [SerializeField, Tooltip("The catch art table — the speciesId → kind map the bridge uses. The " +
                                 "SAME asset the tote renderer reads, so a cod is a cod in both.")]
        private CatchItemLibrary _library;

        [SerializeField, Tooltip("Bucket_<tier>_empty_d0..d7 — the eight facings of the empty pail. " +
                                 "This is what an empty container draws, and the fallback whenever a " +
                                 "filled state is missing.")]
        private Sprite[] _emptySprites = new Sprite[Facings];

        [SerializeField, Tooltip("Bucket_<tier>_<band>_<group>_d<dir> flattened as " +
                                 "[(band × 3 + group) × 8 + dir] — band in few/half/full/brim order, " +
                                 "group in the bucket rig's fish/shell/crust order. 96 entries when " +
                                 "fully baked; a missing entry falls back to the empty sprite for that " +
                                 "facing rather than to nothing, so a half-imported kit still draws a pail.")]
        private Sprite[] _fillSprites = new Sprite[Bands.Length * 3 * Facings];

        [SerializeField, Range(0, Facings - 1),
         Tooltip("Facing row of the pail this fill sits in (row d = heading 45°·d, the baked-sheet " +
                 "convention).")]
        private int _direction;

        [SerializeField, Tooltip("The pail's own renderer. Auto-resolved off this object when empty.")]
        private SpriteRenderer _renderer;

        private readonly List<string> _kinds = new List<string>();
        private float _fill01;
        private float _spoil;
        private bool _dirty = true;

        /// <inheritdoc/>
        public CatchItemLibrary Library => _library;

        /// <summary>The band the pail is drawing right now — what a test asserts instead of reading
        /// pixels, and what the owner sees in the inspector while tuning capacities.</summary>
        public CatchFillBand Band { get; private set; } = CatchFillBand.Empty;

        /// <summary>The catch group the pail is drawing (fish / shell / crust), or null while empty.</summary>
        public string Group { get; private set; }

        /// <summary>How many catch units the pail was last told it holds — the count behind the band, so
        /// a test can say "she stored three fish and the pail knows it".</summary>
        public int ItemCount => _kinds.Count;

        /// <inheritdoc/>
        public void SetContents(IReadOnlyList<string> kinds, float fill01)
        {
            _kinds.Clear();
            if (kinds != null)
                for (int i = 0; i < kinds.Count; i++)
                    _kinds.Add(kinds[i]);
            _fill01 = fill01;
            _dirty = true;
        }

        /// <inheritdoc/>
        public void SetDirection(int direction)
        {
            int d = ((direction % Facings) + Facings) % Facings;
            if (d == _direction) return;
            _direction = d;
            _dirty = true;
        }

        /// <inheritdoc/>
        public void SetSpoil(float spoil01)
        {
            float s = Mathf.Clamp01(spoil01);
            if (Mathf.Approximately(s, _spoil)) return;
            _spoil = s;
            _dirty = true;
        }

        private void Awake() => Resolve();
        private void OnEnable() => _dirty = true;
        private void OnValidate() => _dirty = true;      // owner scrubs the inspector dials

        private void LateUpdate()
        {
            if (!_dirty) return;
            RebuildNow();
        }

        /// <summary>
        /// Choose and apply the sprite NOW rather than at the next <c>LateUpdate</c>. Public for the same
        /// reason <see cref="CatchFillRenderer.RebuildNow"/> is: EditMode never runs a frame, so a test
        /// that has just stored a fish has no other way to settle the picture.
        /// </summary>
        public void RebuildNow()
        {
            _dirty = false;
            Resolve();

            if (!_pictureHeld)
            {
                Band = CatchFillMath.BandFor(_fill01, _kinds.Count);
                Group = Band == CatchFillBand.Empty ? null : CatchFillMath.BucketGroupOf(_kinds);
            }

            if (_renderer == null) return;
            Sprite laid = LaidSprite();
            LaidShown = laid != null;
            _renderer.sprite = laid != null ? laid : SpriteFor(Band, Group, _direction);
            _renderer.color = CatchSpoilMath.RendererTint(_spoil);
        }

        private bool _pictureHeld;

        /// <summary>Keep drawing the fill it draws now, whatever it holds: what went in is still in his hand to look at.
        /// It catches up when let go.</summary>
        public void HoldPicture(bool on)
        {
            if (on && _dirty && !_pictureHeld) RebuildNow();
            _pictureHeld = on;
            _dirty = true;
        }

        // ---- lying flat when set down (the tools art draft) ---------------------------------------------

        private string _laidItem;      // the bucket's kind id while it lies flat, null while it stands or is held
        private float _laidHeading;
        private int _laidCell = -1;

        /// <summary>True while the bucket has been set down to lie flat (whether or not a picture was found).</summary>
        public bool IsLaid => _laidItem != null;

        /// <summary>True when the last rebuild drew a laid picture; false when it fell back to the standing bucket
        /// (no picture for these contents, or a missing cell).</summary>
        public bool LaidShown { get; private set; }

        /// <summary>
        /// Lie flat toward <paramref name="compassDegrees"/>: the bucket is drawn on its side with its mouth at the
        /// nearest of the eight bearings, empty or with clams by what it holds (<see cref="LaidToolDef"/>, found
        /// by <paramref name="itemId"/>). Dirties only when the cell or the item changes, so a deck calling it
        /// every frame costs a compare. With no picture for its contents the bucket keeps its standing look.
        /// </summary>
        public void SetLaid(string itemId, float compassDegrees)
        {
            if (string.IsNullOrEmpty(itemId)) { ClearLaid(); return; }
            int cell = LaidFlatMath.Cell(compassDegrees);
            _laidHeading = compassDegrees;
            if (cell == _laidCell && string.Equals(itemId, _laidItem, System.StringComparison.Ordinal)) return;
            _laidItem = itemId;
            _laidCell = cell;
            _dirty = true;
        }

        /// <summary>Stand the bucket back up (lifted): the standing picture at its facing.</summary>
        public void ClearLaid()
        {
            if (_laidItem == null) return;
            _laidItem = null;
            _laidCell = -1;
            _dirty = true;
        }

        private Sprite LaidSprite()
        {
            if (_laidItem == null) return null;
            if (!LaidFlatMath.BucketContents(Band == CatchFillBand.Empty, Group, out LaidToolContents contents))
                return null;
            LaidToolDef def = LaidToolDef.Find(_laidItem, contents);
            return def != null ? def.SpriteAt(LaidFlatMath.Cell(_laidHeading)) : null;
        }

        /// <summary>
        /// The baked sprite for one (band, group, facing), or the empty pail when that state was not
        /// baked. Public + static-shaped so the index arithmetic is testable on its own: a table indexed
        /// wrong draws a plausible pail at the wrong fullness, which is exactly the kind of wrong nobody
        /// notices in play.
        /// </summary>
        public Sprite SpriteFor(CatchFillBand band, string group, int direction)
        {
            int d = ((direction % Facings) + Facings) % Facings;
            Sprite empty = _emptySprites != null && d < _emptySprites.Length ? _emptySprites[d] : null;
            if (band == CatchFillBand.Empty || group == null) return empty;

            int bandIndex = System.Array.IndexOf(Bands, band);
            int groupIndex = System.Array.IndexOf(CatchFillMath.BucketGroups, group);
            if (bandIndex < 0 || groupIndex < 0) return empty;

            int i = (bandIndex * CatchFillMath.BucketGroups.Length + groupIndex) * Facings + d;
            Sprite filled = _fillSprites != null && i < _fillSprites.Length ? _fillSprites[i] : null;
            return filled != null ? filled : empty;
        }

        /// <summary>Wire the art in one call (the region builders / tests) — the Configure seam used
        /// across the lane, because a builder sets serialized fields it cannot see and EditMode never
        /// runs a builder.</summary>
        public void Configure(CatchItemLibrary library, Sprite[] emptyByDir, Sprite[] fillsFlattened)
        {
            if (library != null) _library = library;
            if (emptyByDir != null) _emptySprites = emptyByDir;
            if (fillsFlattened != null) _fillSprites = fillsFlattened;
            _dirty = true;
        }

        /// <summary>
        /// The bucket rig's held MESH for this pail as it is drawn now (ADR 0053): <paramref name="tierId"/>
        /// ('pail') at the band and catch group the sprite shows, from the same catch art table. Settles a
        /// pending change first, so the mesh never shows a fill the sprite has not. Null when the table has
        /// no such state, so the caller keeps the sprite. Allocation-free; the carrier asks every frame, so
        /// the table is scanned only when the tier, band or group changes.
        /// </summary>
        public HiddenHarbours.Core.HeldPropMeshDef HeldMeshFor(string tierId)
        {
            if (_library == null || string.IsNullOrEmpty(tierId)) return null;
            if (_dirty) RebuildNow();
            if (!_meshKnown || !ReferenceEquals(_meshLibrary, _library) || _meshBand != Band
                || !string.Equals(_meshTier, tierId, System.StringComparison.Ordinal)
                || !string.Equals(_meshGroup, Group, System.StringComparison.Ordinal))
            {
                _meshKnown = true;
                _meshLibrary = _library;
                _meshTier = tierId;
                _meshBand = Band;
                _meshGroup = Group;
                _mesh = _library.BucketMesh(tierId, Band, Group);
            }
            return _mesh;
        }

        private bool _meshKnown;
        private CatchItemLibrary _meshLibrary;
        private string _meshTier;
        private CatchFillBand _meshBand;
        private string _meshGroup;
        private HiddenHarbours.Core.HeldPropMeshDef _mesh;

        private void Resolve()
        {
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
        }
    }
}

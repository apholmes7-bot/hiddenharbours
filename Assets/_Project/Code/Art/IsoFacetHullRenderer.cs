using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Art
{
    /// <summary>Everything a mesh hull needs to draw — the payload ADR 0022 phase 2's extraction
    /// produces, in plain runtime types. Phase 4 owns turning this into a baked asset; phase 3
    /// deliberately does not invent that format.</summary>
    public sealed class IsoFacetHullSetup
    {
        /// <summary>The extracted hull mesh (RigMeshBuilder layout: flat per-face normals, UV0 =
        /// (materialId, faceBias b, depthBias db, 0)).</summary>
        public Mesh Mesh;
        public bool ReceivesWaterCaustics;
        /// <summary>How far up her own metres the sea stands when she floats at rest; 0 for what never floats.</summary>
        public float WaterlineMeters;
        public bool SnowOnRoof;
        public bool SnowAtBerth;
        /// <summary>Her door leaf shut and open, in <see cref="Mesh"/>'s layout
        /// (<see cref="HiddenHarbours.Core.HullMeshDef.DoorLeafClosed"/>). Both null on a hull with no
        /// split leaf, and then nothing is drawn beside the hull mesh.</summary>
        public Mesh DoorLeafClosed, DoorLeafOpen;
        public HullMeshDef.DoorLeafPair[] DoorLeaves = Array.Empty<HullMeshDef.DoorLeafPair>();
        /// <summary>Palette ramp per rig material, in rig MATS order.</summary>
        public Color32[][] Ramps;
        /// <summary>Per-material constant ramp-index offset (the rig's <c>off</c>).</summary>
        public int[] RampOffsets;
        public float[] RampDitherWeights;
        /// <summary>The INTERIOR's own palette, in its own index space
        /// (<see cref="HiddenHarbours.Core.HullMeshDef.InteriorRamps"/>). Null or empty on every
        /// hull with no interior geometry — the shipped answer for most of the fleet.</summary>
        public Color32[][] InteriorRamps;
        /// <summary>Per-interior-material ramp-index offset, parallel to
        /// <see cref="InteriorRamps"/>.</summary>
        public int[] InteriorRampOffsets;
        public float[] InteriorRampDitherWeights;
        /// <summary>The rig's LN, normalised, in the rig's own right-handed frame. The component
        /// applies the reflection sign for the shader — hand it over untouched.</summary>
        public Vector3 LightN;
        public float Gain, Bias;
        /// <summary>The rig's 4×4 ordered-dither thresholds, already (v+0.5)/16, row-major
        /// <c>[x*4 + y]</c> — indexed <c>BAYER[x&amp;3][y&amp;3]</c> like the rig.</summary>
        public float[] Bayer16;
        public Color32 Keyline;
        /// <summary>Cell pivot in pixels from the cell's TOP-LEFT — the rig's screen origin, and
        /// the origin the hull-frame dither is phased against (ADR 0022's <c>_DitherPhase</c>).</summary>
        public Vector2 PivotPx;
        public int PxPerMetre;
        public int CellW, CellH;
        /// <summary>The rig's bake elevation (degrees above the horizon; 40 for the boat rigs).</summary>
        public float ElevationDeg;
        /// <summary>The watertight clamp line (metres above the KEEL) — the lowest open interior
        /// surface; the calibrated waterline may never climb past it
        /// (<see cref="HiddenHarbours.Core.HullMeshDef.WatertightDeckHeightMeters"/>).
        /// 0 (the default) = clamp off, the pre-fix render byte-identical.</summary>
        public float WatertightDeckHeightMeters;
        /// <summary>The clamp's half-beam reach (rig ground metres) — the far-rail residual's
        /// exact term (<see cref="HiddenHarbours.Core.HullMeshDef.WatertightHalfBeamMeters"/>).</summary>
        public float WatertightHalfBeamMeters;
        /// <summary>The lamps this hull burns at night, in her own rig metres
        /// (<see cref="HiddenHarbours.Core.HullMeshDef.Lamps"/>). Null or empty = no lamps, which is
        /// the shipped answer for every hull whose rig has not been measured: absence is data.</summary>
        public HiddenHarbours.Core.HullLamp[] Lamps;
        /// <summary>Where each of <see cref="Lamps"/> is drawn: the lens of the fitting it burns in, rig
        /// metres, same order (<see cref="HullLampFittings.LensFor"/>). Null = each lamp's own point.</summary>
        public Vector3[] LampLenses;
        /// <summary>Each lamp's lens normal where its fitting is bolted flush to her (a sidelight on her side,
        /// rail or house), rig metres, same order; zero where the lamp shows all round. Null = none flush.</summary>
        public Vector3[] LampNormals;
        /// <summary>Her work lights (a deck light, a lantern) as the bake measured them; null or empty = none.</summary>
        public HiddenHarbours.Core.BoatLampFittingSet.WorkLight[] WorkLights;
        /// <summary>Each of <see cref="WorkLights"/>' reach from the owner's table, metres, same order; 0 (or
        /// null) = the glow look's own reach for its kind.</summary>
        public float[] WorkLightReach;
        /// <summary>Each of <see cref="WorkLights"/>' strength from the owner's table, same order; 0 (or null) = the
        /// glow look's own strength for its kind.</summary>
        public float[] WorkLightStrength;
        /// <summary>How far above each of <see cref="WorkLights"/> her sail begins, metres, same order; 0 (or null) =
        /// she carries none.</summary>
        public float[] WorkLightCloth;

        /// <summary>Each lamp's own size (glow radius, bright middle, metres), a row per lamp; zero = the lamp look's.</summary>
        public Vector2[] LampSizes;
        /// <summary>The windows of the room her cabin glow lights, in her own rig metres
        /// (<see cref="HiddenHarbours.Core.HullMeshDef.Panes"/>). Null or empty = no lit windows,
        /// which is the shipped answer for every open boat: absence is data.</summary>
        public HiddenHarbours.Core.HullPane[] Panes;
    }

    /// <summary>
    /// Draws one rig-extracted hull mesh through the facet pipeline (ADR 0022 phase 3).
    ///
    /// <para><b>How the image reaches the screen.</b> This component owns two children (three on a
    /// hull whose door leaf was baked apart: "DoorLeaf", under FacetMesh, drawn the same way; see
    /// <see cref="ShowDoorLeaf"/>):</para>
    /// <list type="bullet">
    /// <item><b>"FacetMesh"</b> — a MeshRenderer whose only shader pass is LightMode
    /// <c>HHHullFacet</c>. The 2D renderer's own passes skip it (no Universal2D/SRPDefaultUnlit
    /// pass); it exists so URP culls it and <see cref="IsoFacetHullFeature"/>'s renderer list can
    /// draw it OFF-SCREEN with a private z-buffer. It must not draw in-scene: a mesh writing the
    /// shared depth buffer punches holes in every later sprite that z-tests (the hull's bow sits
    /// at z &lt; 0, closer than every sprite's z = 0 plane).</item>
    /// <item><b>"HullOverlay"</b> — a cell-sized quad with an ordinary Universal2D pass that
    /// re-composes THIS hull's pixels (keyline included) from the feature's resolved screen
    /// texture. The quad is what sorts against SpriteRenderers, whole-object, through the same
    /// SortingGroup workaround mesh renderers already need — so a crew sprite above the boat
    /// covers hull AND keyline, exactly as it covers a baked sprite's inked outline.</item>
    /// </list>
    ///
    /// <para><b>Hull-frame dither with no calibration.</b> The spike phased a screen-space Bayer
    /// lookup per render-target convention (<c>_DitherPhase</c>, probed at runtime). Production
    /// derives the dither index in the FRAGMENT from world position instead:
    /// <c>cell = (worldXY − hullOrigin)·PPU (+pivot, y flipped)</c> — the same number by
    /// construction, immune to render-target y-flip conventions, and locked to the hull's frame
    /// so translation cannot make it crawl (the 13–16% crawl class ADR 0022 measured).</para>
    ///
    /// <para><b>Pose inputs are RIG units</b> (<see cref="HeadingDirUnits"/>: 1 = 45° CCW,
    /// fractional = continuous heading; roll/pitch degrees; heave pixels). Mapping the game's
    /// compass heading (and the per-artwork mirror question) onto rig units is phase 4's seam —
    /// keeping it out of here keeps the golden master a pure statement about rendering.</para>
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class IsoFacetHullRenderer : MonoBehaviour,
        HiddenHarbours.Core.IHullMeshRenderer, HiddenHarbours.Core.IDeckRollSource, HiddenHarbours.Core.IHullCutaway,
        HiddenHarbours.Core.IHullDoorLeaf, HiddenHarbours.Core.IHullDoorLeaves
    {
        [Tooltip("Heading in RIG dir units (1 unit = 45°, CCW, fractional allowed).")]
        [SerializeField] private float _headingDirUnits;
        [SerializeField] private float _rollDegrees;
        [SerializeField] private float _pitchDegrees;
        [SerializeField] private float _heavePixels;
        [SerializeField] private float _ridePixels;

        private IsoFacetHullSetup _setup;
        private IVesselWay _snowVessel;
        private static readonly int SnowSurface = Shader.PropertyToID("_SnowSurface");
        private Material _facetMaterial;
        private Material _overlayMaterial;
        private Texture2D _rampTex;
        private Texture2D _darkRampTex;
        private Texture2D _rampTexInterior;
        private Texture2D _darkRampTexInterior;
        private Mesh _overlayQuad;
        private Transform _meshChild;
        // The overlay quad's transform, cached like _meshChild: ApplyPose moves it every frame
        // (the compositing window follows the ride) and rule 7 forbids a per-frame lookup.
        private Transform _overlayChild;
        private MeshRenderer _meshRenderer;
        private MeshRenderer _overlayRenderer;
        private SortingGroup _sortingGroup;
        private MaterialPropertyBlock _props;
        private Vector3[] _causticVertices;
        private Vector4 _causticPlane, _causticSettings;
        private int _hullId;
        // THE DECK-OCCUPANT SPLIT (owner playtest 2026-08-07: sprites showing through closed
        // cabins). A contiguous BLOCK of registry ids — one per occupancy band — held while ANY deck
        // slot is claimed (ADR 0056: taken on the first claim, given back on the last release), so it
        // is stable for as long as anybody stands on her and costs nothing while nobody does; plus a
        // fixed array of who is standing where in rig metres. Nobody aboard ⇒ no active slot ⇒ the
        // facet shader's loop never runs and every pixel carries _hullId, exactly as before this
        // existed.
        private int _foreHullId;
        // The pool refused her a block at a claim and said so once. Later claims retry QUIETLY (one
        // cheap ask of the pool, no log) until a block frees — the "a hull refused once never asks
        // again" finding of the budget note, fixed by construction. Cleared when a block is granted
        // and when she unregisters.
        private bool _foreBlockRefused;
        private readonly DeckSlot[] _deckSlots = new DeckSlot[DeckOccupantSlots];
        // Reused every frame — a fresh array per LateUpdate would allocate on every hull in the
        // scene (rule 7). Always sent whole, so a released slot's stale depth cannot survive on the
        // GPU behind a w of 0.
        private readonly Vector4[] _deckSlotVectors = new Vector4[DeckOccupantSlots];
        // How many of those were live at the last ApplyPose: the count a deck fitting copies with them.
        private int _publishedDeckOccupants;
        // Scratch for the rank read — packed with the ACTIVE depths and handed to the Core rule.
        // A field, not a local, so consulting a slot allocates nothing (rule 7).
        private readonly float[] _activeDepths = new float[DeckOccupantSlots];
        private DeckOccupantSlotView _deckOccupants;
        // The slot the single-occupant shim holds, or -1. Claimed on the first ACTIVE write and kept
        // for the hull's life, exactly like any other claimant's.
        private int _legacySlot = -1;
        private bool _poseDirty = true;
        // The watertight clamp's footprint scan radius (half the cell width in world metres) —
        // derived once at Configure, cached (rule 7: ApplyPose runs every frame).
        private float _footprintRadiusMeters;
        // Does this hull's baked mesh actually carry the per-face INTERIOR flag (ADR 0023)? Read
        // once at Configure. It is what makes the rollout safe in either order: a hull baked
        // before the classifier existed keeps the shipped whole-hull clamp, a re-baked one is
        // guarded per pixel instead, and a half-re-baked project is never wrong in a NEW way.
        private bool _hasInteriorFaces;

        // THE CUTAWAY (owner ruling 2026-08-26). Read once at Configure, from the MESH — the same
        // shape as _hasInteriorFaces above and for the same reason: a hull whose rig gained level
        // tags but whose mesh has not been re-baked must keep the shipped whole-exterior picture
        // rather than acquire a cut she has no geometry for. A cheap vertex-attribute question, not
        // a scan: TexCoord1 is present only when the builder wrote it.
        private bool _hasLevelTags;

        // ⚠️ DOES THIS HULL'S MESH CONTAIN A ROOM? Read from the mesh for the same reason
        // _hasInteriorFaces is: a positive test about what the geometry actually holds, not a
        // version stamp that could say yes while the mesh says nothing.
        private bool _hasRoomGeometry;
        private HiddenHarbours.Core.HullMeshDef.Cut _cutaway;
        private readonly Vector4[] _roleLiftMasks = new Vector4[31];

        // THE DOOR LEAF (owner playtest 2026-09-17). The "DoorLeaf" child under FacetMesh, present
        // only when the setup carries both poses, and the pose last asked for. The answer outlives a
        // re-Configure; the child does not (it dies with FacetMesh).
        private MeshFilter _leafFilter;
        private MeshRenderer _leafRenderer;
        private readonly List<MeshFilter> _doorLeafFilters = new();
        private readonly List<MeshRenderer> _doorLeafRenderers = new();
        private readonly Dictionary<string, bool> _doorLeafStates = new(StringComparer.Ordinal);
        private bool _doorLeafOpen;

        /// <summary>
        /// True when any face of <paramref name="mesh"/> is flagged as ROOM geometry (TexCoord1.y,
        /// ADR 0038 full mesh) — as distinct from <see cref="MeshCarriesInteriorFaces"/>, which asks
        /// the ADR 0023 water question off UV0.w. Two different meanings of the word "interior" that
        /// happen to live one channel apart, so they are two named methods rather than one.
        /// </summary>
        private static bool MeshCarriesRoomGeometry(Mesh mesh)
        {
            if (mesh == null) return false;
            if (!mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1)) return false;
            var tags = new List<Vector2>(mesh.vertexCount);
            mesh.GetUVs(LevelUvChannel, tags);
            for (int i = 0; i < tags.Count; i++)
                if (tags[i].y > 0.5f) return true;
            return false;
        }

        /// <summary>UV1 — where the bake writes (level id, is-room). Mirrors
        /// <c>RigMeshBuilder.LevelUvChannel</c>, which is editor-only and cannot be referenced here.</summary>
        private const int LevelUvChannel = 1;

        // Each window pane's cutaway tag, read off the mesh the first time she is opened.
        private Vector4[] _paneTags;

        /// <summary>
        /// Is the wall this window pane is in taken away by the cutaway shown now? The same question the shader
        /// asks of every face (HullLevelGate.hlsl), asked of the hull vertex at the pane's corner.
        /// </summary>
        public bool PaneLifted(int pane)
        {
            if (!_cutaway.Opens || _setup == null || _setup.Panes == null || pane < 0 || pane >= _setup.Panes.Length) return false;
            _paneTags ??= PaneTagsOf(_setup.Mesh, _setup.Panes);
            Vector4 tag = _paneTags[pane];
            int level = Mathf.RoundToInt(tag.x), role = Mathf.RoundToInt(tag.z) - 1;
            if (level < 0 || level > 30 || tag.y > 0.5f) return false;
            if ((_cutaway.LiftLevels & (1 << level)) != 0) return true;
            int more = _cutaway.RoleMasks != null && level < _cutaway.RoleMasks.Length ? _cutaway.RoleMasks[level] : 0;
            if (more != 0 && (role < 0 || (more & (1 << role)) != 0)) return true;
            return _cutaway.Level > 0 && level == _cutaway.Level && (role < 0 || (_cutaway.ShownRoles & (1 << role)) != 0);
        }

        private static Vector4[] PaneTagsOf(Mesh mesh, HiddenHarbours.Core.HullPane[] panes)
        {
            var at = new List<Vector3>(mesh.vertexCount);
            var tags = new List<Vector4>(mesh.vertexCount);
            mesh.GetVertices(at);
            mesh.GetUVs(LevelUvChannel, tags);
            var result = new Vector4[panes.Length];
            for (int p = 0; p < panes.Length; p++)
            {
                Vector3 corner = panes[p].Corner(-1f, -1f);
                float best = float.MaxValue;
                for (int i = 0; i < tags.Count; i++)
                {
                    float d = (at[i] - corner).sqrMagnitude;
                    if (d >= best || tags[i].y > 0.5f) continue;   // y: a room's own face, not her wall
                    best = d;
                    result[p] = tags[i];
                }
            }
            return result;
        }

        /// <summary>
        /// True when any face of <paramref name="mesh"/> is flagged interior (UV0.w). Allocates
        /// once per Configure — never per frame (rule 7) — and is deliberately a POSITIVE test:
        /// "this mesh knows about interiors", not "this mesh is new enough", so it cannot be fooled
        /// by a version stamp that says yes while the geometry says nothing.
        /// </summary>
        private static bool MeshCarriesInteriorFaces(Mesh mesh)
        {
            if (mesh == null) return false;
            var uvs = new List<Vector4>(mesh.vertexCount);
            mesh.GetUVs(0, uvs);
            for (int i = 0; i < uvs.Count; i++)
                if (uvs[i].w > 0.5f) return true;
            return false;
        }

        /// <inheritdoc/>
        public bool CarriesLevelTags => _hasLevelTags;

        /// <inheritdoc/>
        public HiddenHarbours.Core.HullMeshDef.Cut CutawayShown => _cutaway;

        /// <summary>
        /// <b>Cut this hull open at <paramref name="levelTag"/></b>, or 0 to close her up — the Core
        /// <see cref="HiddenHarbours.Core.IHullCutaway"/> seam, driven by the Boats lane from
        /// <c>CabinSignals</c> and helm occupancy.
        ///
        /// <para><b>Two writes, and they are deliberately different in kind.</b> The KEYWORD is
        /// per-material state and is toggled here, on this component's OWN instance material
        /// (<c>new Material(...)</c>, <c>HideAndDontSave</c>, built in <c>BuildFacetMaterial</c>) —
        /// never on a <c>sharedMaterial</c> reached off an asset, which would dirty the asset, and
        /// never through <c>Shader.EnableKeyword</c>, which does not reach a <c>_local</c> keyword at
        /// all. The LEVEL is per-draw state and rides the property block out of
        /// <see cref="ApplyPose"/> with <c>_HullId</c> and the deck-occupant slots, so two sister
        /// ships in one creek can hold two different answers.</para>
        ///
        /// <para><b>A hull with no tags stays whole, silently.</b> Most of the fleet has no cutaway
        /// geometry and never will; that is data, not a fault. Refusing loudly here would log once
        /// per boarding, forever, on every boat the kit has not reached.</para>
        ///
        /// <para>Idempotent, and free when nothing changed — which matters because the natural caller
        /// is a transition handler that would rather not remember what it last said.</para>
        /// </summary>
        public void ShowCutaway(HiddenHarbours.Core.HullMeshDef.Cut cut)
        {
            // A hull with no tags cannot be cut, and a cut with no level cannot have a lid: both
            // collapse to None here rather than at four call sites.
            if (!_hasLevelTags || !cut.Opens) cut = HiddenHarbours.Core.HullMeshDef.Cut.None;
            if (cut.Level == _cutaway.Level && cut.LiftLevels == _cutaway.LiftLevels &&
                cut.ShownRoles == _cutaway.ShownRoles && cut.RoleMasks == _cutaway.RoleMasks) return;

            _cutaway = cut;
            for (int i = 0; i < _roleLiftMasks.Length; i++)
            {
                int mask = cut.RoleMasks != null && i < cut.RoleMasks.Length ? cut.RoleMasks[i] : 0;
                _roleLiftMasks[i] = new Vector4(mask & 65535, (mask >> 16) & 32767, 0, 0);
            }
            ApplyCutawayKeyword();
            ApplyPose();          // the level and its lid travel in the property block
        }

        /// <inheritdoc/>
        public bool CarriesDoorLeaf => _leafFilter != null || _doorLeafFilters.Count > 0;

        /// <inheritdoc/>
        public bool DoorLeafShownOpen => _doorLeafOpen;

        /// <summary>
        /// <b>Draw her door leaf open or shut</b>, the Core
        /// <see cref="HiddenHarbours.Core.IHullDoorLeaf"/> seam, driven by <c>BoatCabinDoor</c> from its
        /// own <c>IsOpen</c> (owner playtest 2026-09-17: "i dont see the doors open").
        ///
        /// <para>A mesh swap on the "DoorLeaf" child and nothing else. Both poses keep the shut faces'
        /// vertex layout; a walk hull's open pose may add what it uncovers. The child shares FacetMesh's material and property block, so the
        /// leaf shades, dithers, composites and cuts away with the house exactly as it did while it was
        /// baked into the hull mesh.</para>
        ///
        /// <para>The answer is kept across <see cref="Configure"/>, so a repaint cannot slam a door the
        /// player opened. A hull with no split leaf records the answer and draws nothing.</para>
        /// </summary>
        public void ShowDoorLeaf(bool open)
        {
            if (_setup?.DoorLeaves != null && _setup.DoorLeaves.Length > 0)
            {
                ShowDoorLeaf(_setup.DoorLeaves[0].Id, open);
                _doorLeafOpen = open;
                return;
            }
            if (open == _doorLeafOpen) return;
            _doorLeafOpen = open;
            ApplyDoorLeafMesh();
        }

        public bool HasDoorLeaf(string doorId) => NamedDoorIndex(doorId) >= 0;

        public bool DoorLeafShownOpenFor(string doorId) => doorId != null &&
            _doorLeafStates.TryGetValue(doorId, out bool open) && open;

        public void ShowDoorLeaf(string doorId, bool open)
        {
            int index = NamedDoorIndex(doorId);
            if (index < 0) return;
            _doorLeafStates[doorId] = open;
            if (index == 0) _doorLeafOpen = open;
            var pair = _setup.DoorLeaves[index];
            _doorLeafFilters[index].sharedMesh = open ? pair.Open : pair.Closed;
        }

        private int NamedDoorIndex(string doorId)
        {
            if (doorId == null || _setup?.DoorLeaves == null) return -1;
            for (int i = 0; i < _doorLeafFilters.Count; i++)
                if (string.Equals(_setup.DoorLeaves[i].Id, doorId, StringComparison.Ordinal)) return i;
            return -1;
        }

        private void ApplyDoorLeafMesh()
        {
            if (_leafFilter == null || _setup == null) return;
            Mesh want = _doorLeafOpen ? _setup.DoorLeafOpen : _setup.DoorLeafClosed;
            if (_leafFilter.sharedMesh != want) _leafFilter.sharedMesh = want;
        }

        // ⚠️⚠️ A HULL THAT CARRIES A ROOM MUST KEEP THE KEYWORD ON, EVEN CLOSED UP.
        //
        // The original rule here was "on only while a cut is live", which was right while no mesh
        // contained interior geometry: the gate's only job was to CULL the hull's own faces. Full
        // mesh interiors (ADR 0038) changed the premise — the room's faces now live in the hull
        // mesh, and the only thing that hides them is HHLevelDiscards, which exists only inside this
        // keyword's #ifdef. Turning it off on a hull with a room does not restore the shipped
        // picture; it draws her cabin through her own topsides, in the hull's palette, from every
        // angle. MEASURED when this was wrong: 31-42% of her inked pixels differed from her baked
        // sheet, in single connected clusters of 11k-15k px.
        //
        // So the honest cost statement is per hull, not fleet-wide: a hull with no room pays nothing
        // (her program is byte-identical, 1362/1878), and a CONVERTED hull pays the gate's discard
        // always. That is the price of the room being geometry, and it is the same price whichever
        // palette design had been chosen.
        private void ApplyCutawayKeyword()
        {
            if (_facetMaterial == null) return;
            if (_cutaway.Opens || _hasRoomGeometry)
                _facetMaterial.EnableKeyword(IsoFacetShaderIds.LevelGateKeyword);
            else _facetMaterial.DisableKeyword(IsoFacetShaderIds.LevelGateKeyword);
        }

        /// <summary>Heading in rig dir units (1 = 45° CCW). Continuous — that is the point.</summary>
        public float HeadingDirUnits
        {
            get => _headingDirUnits;
            set { if (!Mathf.Approximately(_headingDirUnits, value)) { _headingDirUnits = value; _poseDirty = true; } }
        }

        public float RollPhaseDegrees { get; set; }
        public float RollPeakDegrees { get; set; }

        public float RollDegrees
        {
            get => _rollDegrees;
            set { if (!Mathf.Approximately(_rollDegrees, value)) { _rollDegrees = value; _poseDirty = true; } }
        }

        public float PitchDegrees
        {
            get => _pitchDegrees;
            set { if (!Mathf.Approximately(_pitchDegrees, value)) { _pitchDegrees = value; _poseDirty = true; } }
        }

        /// <summary>Heave in rig PIXELS (the rig's own unit; world metres = px / PPU). The TOTAL
        /// screen lift — the rig's rock plus <see cref="RidePixels"/>.</summary>
        public float HeavePixels
        {
            get => _heavePixels;
            set { if (!Mathf.Approximately(_heavePixels, value)) { _heavePixels = value; _poseDirty = true; } }
        }

        /// <summary>
        /// How much of <see cref="HeavePixels"/> is the displaced sea's WORLD RIDE rather than the
        /// rig's own rock (the Core seam's <c>RidePixels</c>) — the amount the compositing window
        /// must travel with the hull. See <see cref="ApplyPose"/>. 0 ⇒ the pre-split render.
        /// </summary>
        public float RidePixels
        {
            get => _ridePixels;
            set { if (!Mathf.Approximately(_ridePixels, value)) _ridePixels = value; }
        }

        /// <summary>Clear air under her: moves the compositing window like the ride, and leaves the shadow where it was.</summary>
        public float AirPixels { get; set; }

        /// <summary>The flat sea's cut, metres up from the keel (the Core seam's <c>FlatSeaCutMeters</c>):
        /// the facet pass discards her below it. Pushed with the per-draw block every frame. Above 0 it
        /// also turns on her instance material's <c>HH_FLAT_SEA_CUT</c> variant (the discard lives only
        /// there); 0 turns it off, so an unladen hull runs the program with no cut at all.</summary>
        public float FlatSeaCutMeters
        {
            get => _flatSeaCutMeters;
            set
            {
                _flatSeaCutMeters = value > 0f ? value : 0f;
                bool on = _flatSeaCutMeters > 0f;
                if (on == _flatSeaCutKeywordOn) return;   // set every frame by the driver: write on change only
                _flatSeaCutKeywordOn = on;
                IsoFacetShaderIds.SetFlatSeaCut(_facetMaterial, on);
            }
        }
        private bool _flatSeaCutKeywordOn;

        /// <inheritdoc cref="HiddenHarbours.Core.IHullMeshRenderer.StandsOn"/>
        public Vector2? StandsOn { get; set; }

        /// <inheritdoc cref="HiddenHarbours.Core.IHullMeshRenderer.HeldDepth"/>
        public float? HeldDepth { get; set; }

        // The figure's own rule (GameConfig.FigureDryStandsAtDeckHeight), asked of the spot she stands on.
        private float StandingHeight()
        {
            HiddenHarbours.Core.GameConfig config = HiddenHarbours.Core.GameServices.Config;
            if (StandsOn is not Vector2 spot || config == null || !config.FigureDryStandsAtDeckHeight) return 0f;
            return HiddenHarbours.Core.CharacterFigureWaterline.DeckStandingHeight(
                HiddenHarbours.Core.FigureWater.Dry, HiddenHarbours.Core.StandableSurfaces.OnFootDepthNow(spot), true,
                config.FigureDeckClearanceMetres, config.FigureDeckStandingMaxMetres);
        }

        /// <summary>True while her instance material runs the flat-sea-cut variant (tests).</summary>
        internal bool FlatSeaCutVariantOn => _facetMaterial != null &&
                                             _facetMaterial.IsKeywordEnabled(IsoFacetShaderIds.FlatSeaCutKeyword);
        private float _flatSeaCutMeters;

        /// <summary>
        /// <b>The flat sea's cut as a plane in her rig frame</b>: <c>xyz</c> = her own up (rig +Z),
        /// <c>w</c> = the cut height, so a rig point is under the sea when <c>dot(xyz, p) &lt; w</c>.
        /// Exactly <see cref="Vector4.zero"/> when there is no cut. Read by her fittings, which carry it
        /// into their own frames, so an outboard leg is cut at her line.
        ///
        /// <para>⚠️ <b>Her own up, not the world's.</b> The cut tilts with her trim and heel. A level
        /// plane was tried and measured: under a 2° stern trim it rose up her aft cockpit sole and opened
        /// it to the sea (the lobster boat at 125 traps, the inshore boat at 75), and the mesh's interior
        /// side codes cannot spare the sole, because from this camera her outer bottom reads as interior
        /// too. Cut in her own frame the line stays a fixed height under her deck everywhere, which the
        /// driver keeps clear of the sole.</para>
        /// </summary>
        internal Vector4 FlatSeaCutPlane
            => _flatSeaCutMeters > 0f ? new Vector4(0f, 0f, 1f, _flatSeaCutMeters) : Vector4.zero;

        /// <summary>The id in [1,255] this hull writes into the facet buffer's alpha. 0 = not registered.</summary>
        public int HullId => _hullId;

        internal HullMeshReflection.ILightSource DecorativeLights { get; set; }

        /// <summary>
        /// <b>This hull's y→z shear, as the facet shader wants it</b> (ADR 0033): x = the shear
        /// <c>g = cos(elev)(1−sin(elev))/sin(elev)</c> from her OWN bake elevation, y = the world y
        /// it is referenced to. All-zero while no displaced sea is live — no sea, no shear, exactly
        /// as there is no depth bias.
        ///
        /// <para>Computed on demand rather than cached from the last <see cref="ApplyPose"/> because
        /// a bolted-on fitting reads it from its own <c>LateUpdate</c>, and the two components'
        /// execution order is not fixed: a cached value would leave a fitting drawn through last
        /// frame's gradient on the frame a sea appears. Costs a static struct read (rule 7).</para>
        /// </summary>
        public Vector4 DepthShear
        {
            get
            {
                if (_setup == null ||
                    !DisplacedWaterRegistry.TryGetIsoDepthFrame(out WaterIsoDepthFrame frame))
                    return Vector4.zero;
                return new Vector4(DisplacedWaterMath.HullDepthShear(_setup.ElevationDeg),
                                   frame.ReferenceY, 0f, 0f);
            }
        }

        /// <summary>
        /// <b>The number of deck occupants one hull can hide at once, and it is MEASURED.</b>
        ///
        /// <para>The stern-deck loop's worst beat — the deck-loop kit's own twelve-beat shift table,
        /// with <c>TrapIso.CAPS</c> for what each surface holds — puts TEN things on a lobster boat's
        /// deck at the same time: two hands (skipper at the hauler, sternman at the bench), four
        /// pieces of working furniture (hauler station, banding bench, chopping board, bait bin), two
        /// trap stacks (deck and washboard cap), the pot in play, and the fish tray. Twelve is that
        /// plus two.</para>
        ///
        /// <para><b>What the number costs</b> is the id budget, not the per-pixel loop (which is one
        /// compare per slot behind a single early-out that is false on every hull with nobody
        /// aboard). A hull holds 1 of the 255 ids the facet alpha can carry, and this many more only
        /// while somebody stands on her deck (ADR 0056, lazy fore blocks), so the price is paid per
        /// CREWED hull: 255 / 13 = 19 crewed hulls at once, against any number of empty ones at 1 id
        /// each. Raise it and that headroom shrinks; lower it and the surplus occupants are refused,
        /// loudly, and draw un-occluded. Measured counts per region:
        /// <c>docs/architecture/facet-id-budget.md</c>.</para>
        ///
        /// <para>⚠️ <b>The facet shader holds this same number as a literal</b>
        /// (<c>HH_DECK_OCCUPANT_SLOTS</c>) because HLSL needs a compile-time array bound.
        /// <c>DeckOccupantSlotTests</c> asserts the two agree — change one and that test fails,
        /// which is the only thing standing between a mismatch and a silently truncated deck.</para>
        /// </summary>
        public const int DeckOccupantSlots = 12;

        /// <summary>
        /// The BASE of this hull's contiguous FORE BLOCK — the first of the ids she writes into the
        /// facet alpha for geometry NEARER the camera than somebody standing on her deck. 0 when she
        /// is not registered, or when the id pool could not spare a block.
        ///
        /// <para>Band <i>m</i> (a pixel in front of <i>m</i> occupants) is written as
        /// <c>ForeHullId + m - 1</c>, so the sprite that must be hidden behind her wheelhouse discards
        /// across a RANGE of this block (<c>HiddenHarbours/DeckOccludedSprite</c>). The block is
        /// handed out at her FIRST deck-slot claim and held until her LAST release (ADR 0056), never
        /// per frame: while anybody holds a slot it cannot change under them, and a per-frame id would
        /// make the split a race between two components' execution order. Nobody aboard — nearly
        /// every hull, nearly always — means no block, and 0 here.</para>
        /// </summary>
        public int ForeHullId => _foreHullId;

        /// <summary>The last id of that block — the top of every occupant's discard range, and what
        /// stops one boat's ids cutting holes in another boat's crew. 0 when she holds no block.</summary>
        public int ForeHullIdTop => _foreHullId == 0 ? 0 : _foreHullId + DeckOccupantSlots - 1;

        /// <summary>
        /// <b>Who is standing on this deck</b> — the Core seam (<see cref="IDeckOccupantSlots"/>)
        /// through which a rider, a trap stack or a piece of gear claims its own depth on this hull.
        /// One view object per hull, made on first use and reused (rule 7).
        /// </summary>
        public IDeckOccupantSlots DeckOccupants => _deckOccupants ??= new DeckOccupantSlotView(this);

        /// <summary>How many slots are claimed AND standing — the facet shader's early-out, and the
        /// number a test reads to know the split is armed.</summary>
        public int ActiveDeckOccupants
        {
            get
            {
                int n = 0;
                for (int i = 0; i < DeckOccupantSlots; i++) if (_deckSlots[i].Active) n++;
                return n;
            }
        }

        /// <summary>
        /// <b>The deck-occupant split, for a fitting that STANDS ON this deck</b> (a crate, a pot): the
        /// fore-id block and this frame's published occupant depths, written into the fitting's own
        /// property block, so its pixels nearer the camera than a figure aboard take a fore id exactly as
        /// the hull's planking does and the figure's sprite is cut where the crate stands in front of her.
        ///
        /// <para>Only a fitting that opts in calls this (<c>HullPropMeshDef.StandsOnDeck</c>); the
        /// oars and outboards keep writing the hull's base id, as they always have. The values are the
        /// ones <see cref="ApplyPose"/> published to the hull this frame, so a fitting drawn after the
        /// hull posed (every fitting's LateUpdate runs after the mesh driver's) reads the same split the
        /// hull's own pixels were written with.</para>
        /// </summary>
        internal void WriteDeckSplit(MaterialPropertyBlock props)
        {
            if (props == null) return;
            props.SetFloat(IsoFacetShaderIds.HullIdFore, _foreHullId / 255f);
            props.SetFloat(IsoFacetShaderIds.HullIdForeSpan, DeckOccupantSlots);
            props.SetVectorArray(IsoFacetShaderIds.DeckOccupant, _deckSlotVectors);
            props.SetFloat(IsoFacetShaderIds.DeckOccupantCount, _publishedDeckOccupants);
        }

        /// <summary>
        /// The id (over 255) a figure standing on this deck at <paramref name="viewDepth"/> draws with: the band of
        /// where her FEET are, for all of her, so what stands on the deck behind her is hidden by her and what stands
        /// in front of her, or is in her own hands, never is. The base id when nothing is behind her.
        /// </summary>
        internal float FigureId(float viewDepth)
        {
            int n = 0;
            if (_foreHullId != 0)
                for (int i = 0; i < DeckOccupantSlots; i++)
                    if (_deckSlots[i].Active) _activeDepths[n++] = _deckSlots[i].ViewDepth;
            int band = DeckOccupantPartition.Band(viewDepth + SameSpotMetres, _activeDepths, n);
            return (band > 0 ? _foreHullId + band - 1 : HullId) / 255f;
        }

        // Nearer than this in depth is the same place: her own slot, and what lies at her feet.
        private const float SameSpotMetres = 0.05f;

        /// <summary>
        /// The id an occludable sprite should be told to discard against for the SINGLE-OCCUPANT
        /// shim (<see cref="SetDeckOccupant(Vector3, bool)"/>) — 0 whenever nothing is being split.
        /// Pair it with <see cref="ForeHullIdTop"/>; anything carrying more than one occupant should
        /// be going through <see cref="DeckOccupants"/> instead.
        /// </summary>
        public float DeckOccluderId => OccluderIdForSlot(_legacySlot);

        /// <summary>
        /// The child that carries this hull's heading, rock and heave — what an articulated fitting
        /// parents to (ADR 0022 phase 7).
        ///
        /// <para>⚠️ <b>Handed out directly rather than looked up by NAME, and that is a bug fix, not a
        /// tidy-up.</b> Re-configuring this renderer (which is what a hull SWAP does) destroys the old
        /// child and builds a new one with the same name — and in play mode <c>Destroy</c> is deferred
        /// to end of frame, so for the rest of that frame BOTH exist and <c>transform.Find("FacetMesh")</c>
        /// returns the DOOMED one. Fittings attached to it were destroyed with it at end of frame:
        /// the boat you swapped TO lost her oars or her engine, silently, one frame later. Caught by
        /// <c>PilotableFleetPlayTests.Picker_SwappingDoryToSkiff_TradesTheOarsForAnOutboard</c> the
        /// moment the skiffs' engines became fittings and it had two mesh hulls to swap between.</para>
        /// </summary>
        public Transform PosedMesh => _meshChild;

        /// <summary>Borrowed geometry and read-only presentation state for the sun caster; no depth calibration is exposed as altitude.</summary>
        public HullSunShadowState SunShadowState => _setup == null ? default : new HullSunShadowState(
            _setup, _headingDirUnits, _rollDegrees, _pitchDegrees, _heavePixels, _ridePixels,
            _cutaway.Opens || _hasRoomGeometry, _doorLeafOpen, _cutaway, _roleLiftMasks);

        /// <summary>
        /// The lamps this hull carries, in her own rig metres — the def's table, handed straight
        /// through. Empty until she is set up, and empty forever for a hull whose rig has not been
        /// measured for lamps (absence is data, not a defect). <see cref="BoatLamps"/> reads this
        /// rather than the def, because the renderer is the one thing that knows WHICH hull is
        /// currently skinned onto this root.
        /// </summary>
        public HiddenHarbours.Core.HullLamp[] Lamps =>
            _setup != null && _setup.Lamps != null
                ? _setup.Lamps
                : System.Array.Empty<HiddenHarbours.Core.HullLamp>();

        /// <summary>Lamp row <paramref name="row"/>'s lens: where its glow is drawn, rig metres (its fitting's
        /// lens; the lamp's own point when the setup carries no lens table).</summary>
        public Vector3 LampLens(int row)
        {
            var lamps = Lamps;
            if (row < 0 || row >= lamps.Length) return Vector3.zero;
            Vector3[] lens = _setup != null ? _setup.LampLenses : null;
            return lens != null && lens.Length == lamps.Length ? lens[row] : lamps[row].RigLocalMetres;
        }

        /// <summary>Her work lights, rig metres (empty when she carries none).</summary>
        public HiddenHarbours.Core.BoatLampFittingSet.WorkLight[] WorkLights =>
            _setup != null && _setup.WorkLights != null ? _setup.WorkLights : System.Array.Empty<HiddenHarbours.Core.BoatLampFittingSet.WorkLight>();

        /// <summary>Work light <paramref name="w"/>'s reach from the owner's table, metres; 0 = the look's own.</summary>
        public float WorkLightReach(int w)
        {
            float[] r = _setup != null ? _setup.WorkLightReach : null;
            return r != null && w >= 0 && w < r.Length ? r[w] : 0f;
        }

        /// <summary>Lamp <paramref name="i"/>'s own size (glow radius, bright middle), metres; zero = the look's own.</summary>
        public Vector2 LampSize(int i)
        {
            Vector2[] s = _setup != null ? _setup.LampSizes : null;
            return s != null && i >= 0 && i < s.Length ? s[i] : Vector2.zero;
        }

        /// <summary>Work light <paramref name="w"/>'s strength from the owner's table; 0 = the look's own.</summary>
        public float WorkLightStrength(int w)
        {
            float[] s = _setup != null ? _setup.WorkLightStrength : null;
            return s != null && w >= 0 && w < s.Length ? s[w] : 0f;
        }

        /// <summary>How far above work light <paramref name="w"/> her sail begins, metres; 0 = no sail.</summary>
        public float WorkLightCloth(int w)
        {
            float[] c = _setup != null ? _setup.WorkLightCloth : null;
            return c != null && w >= 0 && w < c.Length ? c[w] : 0f;
        }

        /// <summary>True while someone stands on her deck (a deck slot is in use this frame).</summary>
        public bool DeckOccupied => _publishedDeckOccupants > 0;

        /// <summary>Lamp row <paramref name="row"/>'s flush lens normal, rig metres (zero: it shows all round).</summary>
        public Vector3 LampNormal(int row)
        {
            var lamps = Lamps;
            Vector3[] n = _setup != null ? _setup.LampNormals : null;
            return n != null && n.Length == lamps.Length && row >= 0 && row < n.Length ? n[row] : Vector3.zero;
        }

        /// <summary>
        /// The windows of the room her cabin glow lights, in her own rig metres — the def's table,
        /// handed straight through, and empty for every hull with no room to light (absence is data).
        /// <see cref="BoatWindowGlow"/> reads this rather than the def, for the same reason
        /// <see cref="BoatLamps"/> reads <see cref="Lamps"/> here: the renderer is the one thing that
        /// knows WHICH hull is currently skinned onto this root.
        /// </summary>
        public HiddenHarbours.Core.HullPane[] Panes =>
            _setup != null && _setup.Panes != null
                ? _setup.Panes
                : System.Array.Empty<HiddenHarbours.Core.HullPane>();

        public bool IsConfigured => _setup != null;

        /// <summary>The overlay quad's renderer — set sorting layer/order here (it is the only
        /// child that draws in-scene, and the thing that must sort against sprites).</summary>
        public MeshRenderer OverlayRenderer => _overlayRenderer;

        /// <summary>
        /// Where this hull sorts against sprites (the Core <see cref="HiddenHarbours.Core.IHullMeshRenderer"/>
        /// seam). Writes BOTH the SortingGroup (which is what actually competes with SpriteRenderers —
        /// mesh renderers only sort against sprites through the "sort as 2D" group workaround) and the
        /// overlay renderer itself (its in-group order; also what a group-less configuration would use).
        /// </summary>
        public void SetSorting(int sortingLayerId, int sortingOrder)
        {
            if (_sortingGroup != null)
            {
                _sortingGroup.sortingLayerID = sortingLayerId;
                _sortingGroup.sortingOrder = sortingOrder;
            }
            if (_overlayRenderer != null)
            {
                _overlayRenderer.sortingLayerID = sortingLayerId;
                _overlayRenderer.sortingOrder = sortingOrder;
            }
        }

        /// <summary>
        /// Build all GPU-side state from an extracted hull. Call once (idempotent: re-configuring
        /// releases the previous state). Everything created here is owned and destroyed by this
        /// component.
        /// </summary>
        public void Configure(IsoFacetHullSetup setup)
        {
            if (setup == null) throw new ArgumentNullException(nameof(setup));
            if (setup.Mesh == null) throw new ArgumentException("Setup has no mesh.", nameof(setup));
            if (setup.Ramps == null || setup.Ramps.Length == 0)
                throw new ArgumentException("Setup has no ramps.", nameof(setup));
            if (setup.Ramps.Length > HiddenHarbours.Core.HullMeshDef.HullRampSlots)
                throw new ArgumentException($"{setup.Ramps.Length} materials; the facet shader's _RampMeta holds 16.");
            // The interior's table is checked SEPARATELY and against its own cap, which is the whole
            // point of it being a second table: a room that outgrows 24 must not be able to fail by
            // eating into the hull's 16, and a hull that outgrows 16 must not be rescuable by
            // spending the room's.
            int interiorCount = setup.InteriorRamps?.Length ?? 0;
            if (interiorCount > HiddenHarbours.Core.HullMeshDef.InteriorRampSlots)
                throw new ArgumentException(
                    $"{interiorCount} interior materials; the facet shader's _RampMetaInterior holds " +
                    $"{HiddenHarbours.Core.HullMeshDef.InteriorRampSlots}. Merge ramps in the " +
                    "extraction, or take a widening upstream with a measured cost — do not spend the " +
                    "hull's slots.");
            if (setup.Bayer16 == null || setup.Bayer16.Length != 16)
                throw new ArgumentException("Bayer16 must be exactly 16 thresholds.", nameof(setup));

            ReleaseOwned();
            _setup = setup;
            _paneTags = null;
            _snowVessel = setup.SnowAtBerth ? GetComponentInParent<IVesselWay>(true) : null;   // she may be switched off now
            _causticVertices = setup.ReceivesWaterCaustics ? setup.Mesh.vertices : null;
            _footprintRadiusMeters = DisplacedWaterMath.FootprintRadiusMeters(
                setup.CellW, setup.PxPerMetre);
            _hasInteriorFaces = MeshCarriesInteriorFaces(setup.Mesh);
            _hasLevelTags = setup.Mesh.HasVertexAttribute(
                UnityEngine.Rendering.VertexAttribute.TexCoord1);
            _hasRoomGeometry = MeshCarriesRoomGeometry(setup.Mesh);
            // A re-Configure (a repaint, a hull swap) must not leave a cut standing on geometry that
            // is no longer the same geometry — and must not leave the keyword on a material that has
            // just been rebuilt underneath it.
            _cutaway = HiddenHarbours.Core.HullMeshDef.Cut.None;
            System.Array.Clear(_roleLiftMasks, 0, _roleLiftMasks.Length);

            BuildRampTextures(setup);
            BuildFacetMaterial(setup);
            BuildChildren(setup);
            ApplyCutawayKeyword();
            _poseDirty = true;
            ApplyPose();
        }

        /// <summary>
        /// Re-aim the watertight clamp on a hull that is already configured — the two floats, and
        /// nothing else.
        ///
        /// <para><b>Who needs this.</b> An AMPHIBIOUS vehicle (ADR 0035's follow-up), which is the
        /// first thing in the fleet whose relationship with the water changes while she is alive:
        /// ashore she carries the road vehicle's <c>0/0</c> — the documented "clamp off" — and afloat
        /// she carries her own published waterline. A boat's clamp is a fact about her hull and is set
        /// once at <see cref="Configure"/>; hers is a fact about the medium she is in. Re-configuring
        /// to change it would rebuild every ramp texture, the material and both children to move two
        /// numbers.</para>
        ///
        /// <para>Allocation-free and idempotent, so a caller may write it every frame — though the
        /// vehicle driver dirty-checks and only writes it on the swap. Inert before
        /// <see cref="Configure"/>: there is no setup to hold the values, and the next configure
        /// starts from the def's own ashore state, which is the correct place for a freshly installed
        /// machine to start.</para>
        /// </summary>
        public void SetWatertightClamp(float deckHeightMeters, float halfBeamMeters)
        {
            if (_setup == null) return;
            _setup.WatertightDeckHeightMeters = Mathf.Max(0f, deckHeightMeters);
            _setup.WatertightHalfBeamMeters = Mathf.Max(0f, halfBeamMeters);
            _poseDirty = true;   // the clamp is read inside ApplyPose; a silent change would land late
        }

        private void BuildRampTextures(IsoFacetHullSetup setup)
        {
            int maxLen = 0;
            foreach (var ramp in setup.Ramps) maxLen = Mathf.Max(maxLen, ramp.Length);

            // sRGB textures (linear:false): the ramp bytes are sRGB palette values; the GPU decodes
            // on Load and re-encodes into the sRGB targets, so palette bytes survive the trip.
            _rampTex = MakeRampTexture("HHRampTex", maxLen, setup.Ramps.Length);
            _darkRampTex = MakeRampTexture("HHDarkRampTex", maxLen, setup.Ramps.Length);

            Color32[][] dark = IsoFacetMath.BuildDarkenedRamps(setup.Ramps);
            for (int m = 0; m < setup.Ramps.Length; m++)
            {
                var ramp = setup.Ramps[m];
                for (int i = 0; i < maxLen; i++)
                {
                    int k = Mathf.Min(i, ramp.Length - 1);
                    _rampTex.SetPixel(i, m, ramp[k]);
                    _darkRampTex.SetPixel(i, m, dark[m][k]);
                }
            }
            _rampTex.Apply(false, true);
            _darkRampTex.Apply(false, true);

            BuildInteriorRampTextures(setup);
        }

        /// <summary>
        /// The interior's own pair of ramp textures — built only when the hull actually carries an
        /// interior palette, so a hull without one allocates nothing and binds nothing.
        ///
        /// <para>Separate textures rather than extra ROWS of the hull's, because the two tables are
        /// separate index spaces: interior material 0 and hull material 0 are different materials,
        /// and the shader selects the table from the bake's own per-face interior flag. Sharing one
        /// texture would mean offsetting every interior matId by the hull's count at bake time —
        /// which re-couples exactly the budget this design exists to keep apart.</para>
        /// </summary>
        private void BuildInteriorRampTextures(IsoFacetHullSetup setup)
        {
            var table = setup.InteriorRamps;
            if (table == null || table.Length == 0) return;

            int maxLen = 0;
            foreach (var ramp in table) maxLen = Mathf.Max(maxLen, ramp.Length);
            if (maxLen == 0) return;

            _rampTexInterior = MakeRampTexture("HHRampTexInterior", maxLen, table.Length);
            _darkRampTexInterior = MakeRampTexture("HHDarkRampTexInterior", maxLen, table.Length);

            Color32[][] dark = IsoFacetMath.BuildDarkenedRamps(table);
            for (int m = 0; m < table.Length; m++)
            {
                var ramp = table[m];
                for (int i = 0; i < maxLen; i++)
                {
                    int k = Mathf.Min(i, ramp.Length - 1);
                    _rampTexInterior.SetPixel(i, m, ramp[k]);
                    _darkRampTexInterior.SetPixel(i, m, dark[m][k]);
                }
            }
            _rampTexInterior.Apply(false, true);
            _darkRampTexInterior.Apply(false, true);
        }

        private static Texture2D MakeRampTexture(string name, int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false, false)
            {
                name = name,
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };

        private void BuildFacetMaterial(IsoFacetHullSetup setup)
        {
            var facetShader = Shader.Find("HiddenHarbours/IsoFacet");
            var overlayShader = Shader.Find("HiddenHarbours/IsoFacetOverlay");
            if (facetShader == null || overlayShader == null)
                throw new InvalidOperationException(
                    "IsoFacet shaders not found — HiddenHarbours/IsoFacet and " +
                    "HiddenHarbours/IsoFacetOverlay must both import (see the compile guard test).");

            _facetMaterial = new Material(facetShader) { hideFlags = HideFlags.HideAndDontSave };
            // A rebuilt material starts with no keywords: carry the flat sea's cut over to it.
            if (_flatSeaCutKeywordOn) IsoFacetShaderIds.SetFlatSeaCut(_facetMaterial, true);
            _facetMaterial.SetTexture(IsoFacetShaderIds.RampTex, _rampTex);
            _facetMaterial.SetTexture(IsoFacetShaderIds.DarkRampTex, _darkRampTex);
            _facetMaterial.SetVector(IsoFacetShaderIds.LightN, IsoFacetMath.ShaderLightVector(setup.LightN));
            _facetMaterial.SetFloat(IsoFacetShaderIds.Gain, setup.Gain);
            _facetMaterial.SetFloat(IsoFacetShaderIds.Bias, setup.Bias);
            // The keyline colour crosses the CPU→GPU boundary as a colour PROPERTY, which is raw
            // floats: hand it over pre-linearised so the sRGB render target re-encodes the exact
            // palette byte.
            _facetMaterial.SetColor(IsoFacetShaderIds.KeyColor, ((Color)setup.Keyline).linear);
            _facetMaterial.SetVector(IsoFacetShaderIds.PivotPx, setup.PivotPx);
            _facetMaterial.SetFloat(IsoFacetShaderIds.PixelsPerMetre, setup.PxPerMetre);

            var meta = new Vector4[HiddenHarbours.Core.HullMeshDef.HullRampSlots];
            for (int m = 0; m < setup.Ramps.Length; m++)
                meta[m] = IsoFacetRampMeta.Pack(setup.Ramps[m].Length, setup.RampOffsets[m], setup.RampDitherWeights, m);
            _facetMaterial.SetVectorArray(IsoFacetShaderIds.RampMeta, meta);

            // THE INTERIOR TABLE. Written unconditionally when the hull has one, even though only
            // the HH_LEVEL_GATE variant reads it: the uniform costs nothing in the off variant (the
            // program does not declare it) and writing it at Configure keeps the cut itself a pure
            // two-float per-draw change, with no texture build hiding inside a boarding.
            if (_rampTexInterior != null)
            {
                _facetMaterial.SetTexture(IsoFacetShaderIds.RampTexInterior, _rampTexInterior);
                _facetMaterial.SetTexture(IsoFacetShaderIds.DarkRampTexInterior, _darkRampTexInterior);

                var interiorMeta = new Vector4[HiddenHarbours.Core.HullMeshDef.InteriorRampSlots];
                var table = setup.InteriorRamps;
                for (int m = 0; m < table.Length; m++)
                {
                    int off = setup.InteriorRampOffsets != null && m < setup.InteriorRampOffsets.Length
                              ? setup.InteriorRampOffsets[m] : 0;
                    interiorMeta[m] = IsoFacetRampMeta.Pack(table[m].Length, off, setup.InteriorRampDitherWeights, m);
                }
                _facetMaterial.SetVectorArray(IsoFacetShaderIds.RampMetaInterior, interiorMeta);
            }

            // BAYER[x&3][y&3]: row index is X, exactly as the rig holds it.
            var rows = new Vector4[4];
            for (int x = 0; x < 4; x++)
                rows[x] = new Vector4(setup.Bayer16[x * 4 + 0], setup.Bayer16[x * 4 + 1],
                                      setup.Bayer16[x * 4 + 2], setup.Bayer16[x * 4 + 3]);
            _facetMaterial.SetVectorArray(IsoFacetShaderIds.Bayer, rows);

            _overlayMaterial = new Material(overlayShader) { hideFlags = HideFlags.HideAndDontSave };
        }

        private void BuildChildren(IsoFacetHullSetup setup)
        {
            var meshGo = new GameObject("FacetMesh") { hideFlags = HideFlags.DontSave };
            meshGo.transform.SetParent(transform, false);
            meshGo.AddComponent<MeshFilter>().sharedMesh = setup.Mesh;
            _meshRenderer = meshGo.AddComponent<MeshRenderer>();
            _meshRenderer.sharedMaterial = _facetMaterial;
            _meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _meshRenderer.receiveShadows = false;
            _meshRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            _meshRenderer.allowOcclusionWhenDynamic = false;
            _meshChild = meshGo.transform;

            // Her door leaf, when the bake split it out of setup.Mesh. A child of FacetMesh at
            // identity, so it takes her heading, roll, pitch and heave with no code of its own, and a
            // renderer on the same material, so the facet feature draws it in every pass (facet,
            // deck, guard) the hull mesh is drawn in. Its faces keep their 'house' level tag, so the
            // cutaway takes the leaf with the wall it hangs in.
            if (setup.DoorLeaves != null && setup.DoorLeaves.Length > 0)
            {
                foreach (var pair in setup.DoorLeaves)
                {
                    if (string.IsNullOrEmpty(pair.Id) || pair.Closed == null || pair.Open == null)
                        throw new ArgumentException("A named door requires its id and both leaf poses.");
                    var leafGo = new GameObject(_doorLeafFilters.Count == 0 ? "DoorLeaf" : "DoorLeaf." + pair.Id)
                        { hideFlags = HideFlags.DontSave, layer = meshGo.layer };
                    leafGo.transform.SetParent(_meshChild, false);
                    var filter = leafGo.AddComponent<MeshFilter>();
                    var renderer = leafGo.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = _facetMaterial;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    renderer.allowOcclusionWhenDynamic = false;
                    _doorLeafFilters.Add(filter);
                    _doorLeafRenderers.Add(renderer);
                    ShowDoorLeaf(pair.Id, DoorLeafShownOpenFor(pair.Id));
                }
            }
            else if (setup.DoorLeafClosed != null && setup.DoorLeafOpen != null)
            {
                var leafGo = new GameObject("DoorLeaf") { hideFlags = HideFlags.DontSave, layer = meshGo.layer };
                leafGo.transform.SetParent(_meshChild, false);
                _leafFilter = leafGo.AddComponent<MeshFilter>();
                _leafRenderer = leafGo.AddComponent<MeshRenderer>();
                _leafRenderer.sharedMaterial = _facetMaterial;
                _leafRenderer.shadowCastingMode = ShadowCastingMode.Off;
                _leafRenderer.receiveShadows = false;
                _leafRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                _leafRenderer.allowOcclusionWhenDynamic = false;
                ApplyDoorLeafMesh();
            }

            // The overlay quad (WriteOverlayCorners says what it covers).
            _overlayQuad = new Mesh { name = "HHHullOverlayQuad", hideFlags = HideFlags.HideAndDontSave };
            WriteOverlayCorners(setup);
            _overlayQuad.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);

            var overlayGo = new GameObject("HullOverlay") { hideFlags = HideFlags.DontSave };
            overlayGo.transform.SetParent(transform, false);
            overlayGo.AddComponent<MeshFilter>().sharedMesh = _overlayQuad;
            _overlayRenderer = overlayGo.AddComponent<MeshRenderer>();
            _overlayRenderer.sharedMaterial = _overlayMaterial;
            _overlayRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _overlayRenderer.receiveShadows = false;
            _overlayRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            _overlayChild = overlayGo.transform;

            // Mesh renderers do not sort against sprites on their own (they fall back to world z)
            // — the documented workaround is a SortingGroup ("sort as 2D"), same as the water.
            _sortingGroup = GetComponent<SortingGroup>();
            if (_sortingGroup == null)
                _sortingGroup = gameObject.AddComponent<SortingGroup>();
        }

        // The overlay's held-prop pad (ADR 0053), in metres on every side; grows, never shrinks, so
        // two holders aboard cannot fight over it. Kept corners: a re-write allocates nothing.
        private float _heldReachMetres;
        private readonly Vector3[] _overlayCorners = new Vector3[4];

        /// <summary>The overlay's pad for a prop a deck rider holds (<see cref="EnsureHeldReachMetres"/>).</summary>
        public float HeldReachMetres => _heldReachMetres;

        /// <summary>
        /// <b>Room in the composite window for what a rider holds</b> (ADR 0053). Aboard, a figure is
        /// composited through THIS overlay, the hull's cell; a held rod drawn under her facet child can
        /// reach past the cell and would be clipped there. Pads every side by at least
        /// <paramref name="metres"/>. It only ever grows (a wider window composites the same ids and
        /// costs a few fragments), so riders never undo each other's pad.
        /// </summary>
        public void EnsureHeldReachMetres(float metres)
        {
            if (!(metres > _heldReachMetres) || _setup == null || _overlayQuad == null) return;
            _heldReachMetres = metres;
            WriteOverlayCorners(_setup);
        }

        // The union of every bolted fitting's cell (left, right, top, bottom), in metres from the
        // pivot; grows, never shrinks, for the same reason as the held-prop pad.
        private Vector4 _fittingCell;

        /// <summary>The fittings' cell union the window covers, metres from the pivot (x left, y right,
        /// z top, w bottom). Zero on a hull with nothing bolted on.</summary>
        public Vector4 FittingCellMetres => _fittingCell;

        /// <summary>
        /// <b>Room in the composite window for a fitting's own cell</b> (ADR 0022 phase 7). An outboard
        /// or an oar is drawn into the same off-screen target as this hull and reaches the screen only
        /// through THIS overlay, which was sized from the hull's cell alone. A fitting's cell is often
        /// wider than its hull's (the skiff outboard is 272 px against a 244 px hull) because the
        /// engine hangs off the transom and swings outboard of it, so on east and west headings, where
        /// the boat's length lies across the screen, the cowl was cut off square at the window's edge.
        /// The window now covers the union: the fitting's cell, measured from the same rig origin (a
        /// fitting is baked in its hull's rig space), grown by <paramref name="slackMetres"/> for any
        /// translation the fitting carries on top (a twin's clamp offset, a borrowed fitting's shift).
        /// Grows only; costs a few fragments of window, never a clipped engine.
        /// </summary>
        public void EnsureFittingCell(Vector2 pivotPx, int cellW, int cellH, int pxPerMetre, float slackMetres)
        {
            if (_setup == null || _overlayQuad == null || pxPerMetre <= 0) return;
            float ppu = pxPerMetre, slack = Mathf.Max(0f, slackMetres);
            var want = new Vector4(pivotPx.x / ppu + slack, (cellW - pivotPx.x) / ppu + slack,
                                   pivotPx.y / ppu + slack, (cellH - pivotPx.y) / ppu + slack);
            Vector4 grown = Vector4.Max(_fittingCell, want);
            if (grown == _fittingCell) return;
            _fittingCell = grown;
            WriteOverlayCorners(_setup);
        }

        // The overlay quad: the cell rectangle in world metres around the pivot, grown to cover any
        // bolted fitting's cell, padded 1 px on every side so the keyline (which floods 1 px OUTSIDE
        // the silhouette) is inside it even when the silhouette touches the cell edge, plus any
        // held-prop pad.
        private void WriteOverlayCorners(IsoFacetHullSetup setup)
        {
            float ppu = setup.PxPerMetre;
            float pad = 1f / ppu + _heldReachMetres;
            float left = -Mathf.Max(setup.PivotPx.x / ppu, _fittingCell.x) - pad;
            float right = Mathf.Max((setup.CellW - setup.PivotPx.x) / ppu, _fittingCell.y) + pad;
            float top = Mathf.Max(setup.PivotPx.y / ppu, _fittingCell.z) + pad;
            float bottom = -Mathf.Max((setup.CellH - setup.PivotPx.y) / ppu, _fittingCell.w) - pad;
            _overlayCorners[0] = new Vector3(left, bottom, 0f);
            _overlayCorners[1] = new Vector3(right, bottom, 0f);
            _overlayCorners[2] = new Vector3(right, top, 0f);
            _overlayCorners[3] = new Vector3(left, top, 0f);
            _overlayQuad.SetVertices(_overlayCorners);
            _overlayQuad.RecalculateBounds();
        }

        private void OnEnable()
        {
            HullMeshReflection.Register(this);
            if (_hullId == 0)
            {
                _hullId = IsoFacetHullRegistry.Register(this);
                // Her FORE BLOCK is NOT taken here (ADR 0056): it is taken at her first deck-slot
                // claim, because the block is what costs the id budget and a boat nobody stands on
                // has nobody to hide. The one claim that can predate this line is a holder enabled
                // before her (a moored skipper whose OnEnable ran first): honour it now.
                if (AnyDeckSlotClaimed()) EnsureForeBlock();
            }
            _poseDirty = true;
        }

        private void OnDisable()
        {
            HullMeshReflection.Unregister(this);
            SetLegacyReflection(!HiddenHarbours.Core.GameServices.HullMeshReflections);
            if (_hullId != 0)
            {
                IsoFacetHullRegistry.Unregister(this, _hullId);
                _hullId = 0;
            }
            ReleaseForeBlock();
            // A hull going away carries her occupants with her: nothing may keep discarding against
            // ids that are now free for another boat to be issued.
            ClearDeckSlots();
        }

        /// <summary>
        /// <b>Take her fore block if she has none</b> (ADR 0056). Called on every deck-slot claim —
        /// including the idempotent re-claim a rider makes every frame — so it costs ONE compare while
        /// she holds a block, and, after a refusal, one quiet ask of the pool (no log) until a block
        /// frees. Never takes a block for a hull that is not registered: an unregistered hull would
        /// have nothing to give it back from.
        /// </summary>
        private void EnsureForeBlock()
        {
            if (_foreHullId != 0 || _hullId == 0) return;
            if (_foreBlockRefused && !IsoFacetHullRegistry.CanSpareForeBlock(DeckOccupantSlots)) return;
            _foreHullId = IsoFacetHullRegistry.RegisterForeBlock(DeckOccupantSlots);
            _foreBlockRefused = _foreHullId == 0;
        }

        /// <summary>Give her fore block back, if she holds one: her last deck slot was released, or
        /// she is unregistering.</summary>
        private void ReleaseForeBlock()
        {
            if (_foreHullId != 0)
            {
                IsoFacetHullRegistry.UnregisterForeBlock(_foreHullId, DeckOccupantSlots);
                _foreHullId = 0;
            }
            _foreBlockRefused = false;
        }

        /// <summary>Does anybody hold a deck slot (claimed, standing or not)? Twelve reference
        /// compares; asked only at a release and at registration, never per frame.</summary>
        private bool AnyDeckSlotClaimed()
        {
            for (int i = 0; i < DeckOccupantSlots; i++)
                if (_deckSlots[i].Owner != null) return true;
            return false;
        }

        /// <summary>How many deck slots are claimed, standing or not — the number that decides whether
        /// she holds a fore block. For tests and the budget measurement.</summary>
        internal int ClaimedDeckSlots
        {
            get
            {
                int n = 0;
                for (int i = 0; i < DeckOccupantSlots; i++) if (_deckSlots[i].Owner != null) n++;
                return n;
            }
        }

        private void OnDestroy() => ReleaseOwned();

        internal float ReflectionDepthHeave { get; private set; }
        internal MeshRenderer ReflectionHull => _meshRenderer;
        internal MeshRenderer ReflectionLeaf => _leafRenderer;
        internal Mesh ReflectionMesh => _setup != null ? _setup.Mesh : null;
        internal Mesh ReflectionLeafMesh => _leafFilter != null ? _leafFilter.sharedMesh : null;
        internal int ReflectionDoorLeafCount => _doorLeafFilters.Count;
        internal MeshRenderer ReflectionDoorLeaf(int index) => _doorLeafRenderers[index];
        internal Mesh ReflectionDoorLeafMesh(int index) => _doorLeafFilters[index].sharedMesh;
        internal float WaterlineMeters => _setup != null ? _setup.WaterlineMeters : 0f;
        internal float ReflectionElevation => _setup != null ? _setup.ElevationDeg : 0;
        internal float ReflectionHeave => _setup != null ? _heavePixels / (float)_setup.PxPerMetre : 0;
        internal void SetLegacyReflection(bool enabled)
        {
            if (_overlayMaterial != null) _overlayMaterial.SetShaderPassEnabled("HHReflect", enabled);
        }
        internal ReflectiveObject ReflectionSource => _overlayRenderer != null
            ? _overlayRenderer.GetComponent<ReflectiveObject>() : null;

        private void OnValidate() => _poseDirty = true;

        private void LateUpdate() => ApplyPose();

        /// <summary>
        /// Push the current pose to the transform and the per-draw material properties. Runs in
        /// LateUpdate (after gameplay wrote the pose) and allocates nothing — the property block
        /// and children are cached.
        /// </summary>
        public void ApplyPose()
        {
            if (_setup == null || _meshChild == null) return;

            if (_poseDirty)
            {
                _meshChild.localRotation = IsoFacetMath.HullRotation(
                    _headingDirUnits, _setup.ElevationDeg, _rollDegrees, _pitchDegrees);
                _meshChild.localScale = IsoFacetMath.HullScale;
                _poseDirty = false;
            }

            // Position every push, not only when the pose dirties: the calibrated-frame z below
            // tracks the ROOT's world y, which changes as the boat sails without touching the
            // pose fields.
            Vector3 offset = IsoFacetMath.HeaveOffset(_heavePixels, _setup.PxPerMetre);
            // Read ONCE and used twice below — for the compensation term and for the shader — so
            // the constant this hull's root is placed by and the gradient her vertices are drawn
            // through can never come from two different reads of the registry.
            Vector4 depthShear = DepthShear;
            ReflectionDepthHeave = _heavePixels / (float)_setup.PxPerMetre;
            // ADR 0023 phase 3 (the waterline): while a displaced sea is live, translate the
            // whole hull frame into the shared private z-buffer's calibrated iso-depth convention
            // (z = baseZ + (groundY − refY)·cosElev − heaveMetres·sinElev — the water's own
            // vertex-stage depth, applied to this hull's ground anchor and heave), so planking
            // below the lifted surface truthfully loses the z-test to the water drawn before it.
            // ⚠️ It used to be ONE CONSTANT PER HULL, on the belief that a constant was the only
            // thing that could preserve intra-hull depth relations. ADR 0033 showed the constant
            // was also the defect (a constant cancels a gradient at one line) and that a world-space
            // y→z SHEAR preserves those relations just as completely — two fragments sharing a pixel
            // share a world y under the ortho camera, so they take the identical shift. Facet
            // self-occlusion, the deck-occupant bands and the keyline darkening are all still exact;
            // the last two do not even see the shear (the facet shader keeps the rig's own depth for
            // them). No displaced sea ⇒ no frame ⇒ no bias AND no shear, and the render is
            // byte-identical to before phase 3 (the A/B contract).
            if (DisplacedWaterRegistry.TryGetIsoDepthFrame(out WaterIsoDepthFrame isoFrame))
            {
                Vector3 root = transform.position;
                float heaveMeters = _heavePixels / (float)_setup.PxPerMetre;
                // THE WATERTIGHT CLAMP (owner playtest 2026-07-23): the z-bias heave — and only
                // the z bias; the visual ride above stays the honest shared heave — is raised
                // exactly enough that no water sample on the hull's footprint (the same
                // published field the water shader lifts with, exaggeration included) can win
                // the shared z-test against any hull face above the def's deck line. Water
                // still climbs the exterior planking with every wave; it can never climb past
                // the line where it would board the boat. Deck height 0 (unset def) or a
                // silent field (no bridge) leaves this byte-inert.
                // THE MASK SUPERSEDES THE CLAMP. Once the guard pass is keeping the sea out of this
                // hull's interior per PIXEL, shoving her whole frame toward the camera as well
                // would only rebuild the very defect the mask exists to cure — boats riding high
                // with their props out of the water (owner playtest 2026-07-25). Both conditions
                // are required: the feature must have the mask on, AND this hull's mesh must
                // actually carry interior flags, so an un-rebaked hull keeps her clamp rather than
                // silently losing all protection.
                bool clampSuperseded = IsoFacetHullFeature.InteriorMaskEnabled && _hasInteriorFaces;
                float zHeaveMeters = heaveMeters;
                if (!clampSuperseded && _setup.WatertightDeckHeightMeters > 0f)
                {
                    PackedWaveField field = WaveFieldBridge.ReadPublishedField();
                    zHeaveMeters = DisplacedWaterMath.WatertightZHeaveMeters(
                        heaveMeters, _setup.WatertightDeckHeightMeters,
                        _setup.WatertightHalfBeamMeters,
                        new Vector2(root.x, root.y), _footprintRadiusMeters,
                        in field, in isoFrame);
                }
                // ADR 0033 — ONE DEPTH UNIT. The bias above lands this hull's ROOT LINE exactly in
                // the sea, and a constant can do no more than that: her own vertices carry the
                // rig's depth convention, whose ramp along the fore-aft axis runs 1/sin(elev)
                // = 1.556× steeper than the water's, so every line but the root drifted by
                // Δy·cos·(1−sin) — the stern of a north-sailing lobster boat by 1.64 m, which is
                // more false freeboard than a dory has real freeboard (#491). The shear carries the
                // rest of the hull: the shader takes (worldY − ReferenceY)·g off every vertex, and
                // the compensation here adds back what it will take at THIS hull's drawn root, so
                // the calibration above survives untouched and only the gradient changes.
                ReflectionDepthHeave = zHeaveMeters;
                offset.z = DisplacedWaterMath.HullDepthBias(root.y, zHeaveMeters + StandingHeight(), in isoFrame)
                           + DisplacedWaterMath.HullShearCompensation(
                                 root.y, heaveMeters, depthShear.x, in isoFrame)
                           - root.z;
            }
            if (HeldDepth is float held) offset.z = held - transform.position.z;
            if (_meshChild.localPosition != offset)
                _meshChild.localPosition = offset;

            // THE COMPOSING WINDOW FOLLOWS THE RIDE (owner playtest 2026-07-25: "water shader is
            // leaking onto deck of iso hulls making boats look semi submerged").
            //
            // A mesh hull's only in-scene face is the HullOverlay quad, and its shader is a 1:1
            // screen-space Load() that exists ONLY where that quad rasterises — so a hull pixel
            // outside the quad is never composed, and what shows there is whatever sorts beneath:
            // the WaterOverlay, which covers the whole sea rect under every boat. The quad is the
            // rig CELL rect (+1 px for the keyline), baked once in BuildChildren and parented at
            // the un-heaved root.
            //
            // That was sound while HeavePixels carried only the rig's own rock — 1.0–1.6 px across
            // the fleet, and the cell is authored with margin for exactly that (the rig subtracts
            // its rock from screen y AFTER projecting, so it clips at the cell edge too: matching
            // it is the golden master). ADR 0023 phase 3 step 2 then began pushing the displaced
            // ride through the same channel in metres × PxPerMetre — 20–100× that budget. On a
            // crest the hull's image slid up out of a window that stayed behind, her top band was
            // dropped, and the sea drew through the gap: a hard horizontal cut that reads exactly
            // like a swamped boat. On the dory (cell 156 px, pivot 88 from the top) the headroom is
            // ~21 px ≈ 0.65 m, and the reference sea's crest ride is ~1.4 m.
            //
            // So the window tracks the RIDE and not the rock: the rock keeps clipping at the cell
            // as the rig does, while the boat moving through the world carries her window with her.
            // Y only — never offset.z, which is the private depth buffer's calibrated iso
            // convention (meaningless to an in-scene quad under the ortho camera, and large enough
            // to throw it out of frame). Ride 0 ⇒ localPosition 0 ⇒ byte-identical to before.
            if (_overlayChild != null)
            {
                Vector3 window = IsoFacetMath.HeaveOffset(_ridePixels + AirPixels, _setup.PxPerMetre);
                if (_overlayChild.localPosition != window)
                    _overlayChild.localPosition = window;
            }

            int activeDeckSlots = UpdateDeckSlots();
            _publishedDeckOccupants = activeDeckSlots;
            HullCausticLighting.Prepare(this, _setup.ReceivesWaterCaustics && _hasInteriorFaces,
                _causticVertices, out _causticPlane, out _causticSettings);
            _props ??= new MaterialPropertyBlock();
            Vector3 p = transform.position;
            var origin = new Vector4(p.x, p.y, 0f, 0f);
            PublishDrawProperties(_meshRenderer, origin, depthShear, activeDeckSlots);
            if (_leafRenderer != null)
                PublishDrawProperties(_leafRenderer, origin, depthShear, activeDeckSlots);
            for (int i = 0; i < _doorLeafRenderers.Count; i++)
                PublishDrawProperties(_doorLeafRenderers[i], origin, depthShear, activeDeckSlots);
            PublishDrawProperties(_overlayRenderer, origin, depthShear, activeDeckSlots);
        }

        private void PublishDrawProperties(Renderer target, Vector4 origin, Vector4 depthShear,
                                           int activeDeckSlots)
        {
            // Each renderer owns its other overrides (notably the overlay's reflection pivot and
            // lit flag). Get replaces the scratch block, including clearing it for a bare renderer,
            // so none of those values can leak from the mesh to the leaf or overlay next frame.
            target.GetPropertyBlock(_props);
            HullCausticLighting.Apply(_props, _causticPlane, _causticSettings, _setup.ElevationDeg);
            // The hull ORIGIN the dither grid is phased against is this root — NOT the heaved
            // child: the rig subtracts heave from screen y AFTER projecting, so its dither stays
            // indexed by the final screen pixel, which the world-derived cell coordinate
            // reproduces only when the origin excludes the heave offset.
            _props.SetVector(IsoFacetShaderIds.HullOrigin, origin);
            _props.SetVector(IsoFacetShaderIds.HullShear, depthShear);
            // Written unconditionally, the 0 included, so a re-used block never carries one hull's cut.
            _props.SetVector(IsoFacetShaderIds.HullFlatSeaCut, FlatSeaCutPlane);
            // Use the same local up-face test on a heeled wreck. Turning the
            // snow normal with her heel would paint the exposed hull side.
            bool exposed = _setup.SnowOnRoof || _snowVessel?.Way == VesselWay.Moored ||
                _snowVessel?.Way == VesselWay.Derelict;
            _props.SetFloat(SnowSurface, exposed ? 1f : 0f);
            _props.SetFloat(IsoFacetShaderIds.HullId, _hullId / 255f);
            _props.SetFloat(IsoFacetShaderIds.HullIdFore, _foreHullId / 255f);
            _props.SetFloat(IsoFacetShaderIds.HullIdForeSpan, DeckOccupantSlots);
            // THE CUTAWAY, per draw. Written unconditionally — including the 0 that means "whole
            // exterior" — so a block re-used across hulls can never carry one boat's open house onto
            // her sister. Inert while HH_LEVEL_GATE is off: nothing reads it.
            _props.SetFloat(IsoFacetShaderIds.LevelShown, _cutaway.Level);
            _props.SetInteger(IsoFacetShaderIds.LiftLevels, _cutaway.LiftLevels);
            _props.SetInteger(IsoFacetShaderIds.ShownRoles, _cutaway.ShownRoles);
            _props.SetVectorArray(IsoFacetShaderIds.RoleLiftMasks, _roleLiftMasks);
            _props.SetVectorArray(IsoFacetShaderIds.DeckOccupant, _deckSlotVectors);
            _props.SetFloat(IsoFacetShaderIds.DeckOccupantCount, activeDeckSlots);
            target.SetPropertyBlock(_props);
        }

        /// <summary>
        /// <b>Somebody is standing on this deck HERE</b> — the rig point their feet are at
        /// (+X starboard, +Y bow, +Z up from the keel; the deck data's own frame), or
        /// <paramref name="active"/> false for nobody.
        ///
        /// <para>What it buys: hull geometry nearer the camera than that point is written with this
        /// hull's FORE id, and a sprite told <see cref="DeckOccluderId"/> discards there — so the
        /// wheelhouse covers the figure inside it, per pixel, at any heading, with no sorting-order
        /// hack and no authored cabin footprint. What it costs when nobody is aboard: one bool.</para>
        ///
        /// <para>Cheap and idempotent, safe to write every frame (rule 7): it only stores, and the
        /// depth is computed in <see cref="ApplyPose"/> where the posed transform is already to hand.</para>
        /// </summary>
        public void SetDeckOccupant(Vector3 rigLocalMeters, bool active)
        {
            if (_legacySlot < 0)
            {
                // Saying "nobody is aboard" must not burn a slot — that is the state of nearly every
                // hull, nearly always, and a claim held for it would starve the real occupants.
                if (!active) return;
                _legacySlot = ClaimSlot(s_LegacyOccupant);
                if (_legacySlot < 0) return;    // refused, and ClaimSlot has already said so loudly
            }
            SetSlot(_legacySlot, s_LegacyOccupant, rigLocalMeters, active);
        }

        // ---- the occupant slots -------------------------------------------------------------------

        /// <summary>
        /// WHERE EACH DECK OCCUPANT STANDS, in the depth the facet fragment carries — re-projected
        /// here, in <see cref="ApplyPose"/>, where the posed transform is already to hand and is the
        /// one the vertices will be drawn through this frame.
        ///
        /// <para>The whole array goes every time, deliberately: a shorter write would leave a
        /// released slot's depth live on the GPU behind a stale w, and the one thing worse than a
        /// figure showing through a cabin is a hole cut for somebody who left.</para>
        ///
        /// <para><c>_DeckOccupantCount</c> is the shader's early-out. 0 — every hull with nobody
        /// aboard, which is nearly all of them — and the slot loop never runs at all, leaving the
        /// facet alpha byte-identical to before any of this existed.</para>
        /// </summary>
        private int UpdateDeckSlots()
        {
            int active = 0;
            bool live = _foreHullId != 0 && _meshChild != null;
            for (int i = 0; i < DeckOccupantSlots; i++)
            {
                if (live && _deckSlots[i].Active)
                {
                    float depth = _meshChild.TransformPoint(_deckSlots[i].RigMeters).z;
                    _deckSlots[i].ViewDepth = depth;
                    _deckSlotVectors[i] = new Vector4(depth, 0f, 0f, 1f);
                    active++;
                }
                else
                {
                    _deckSlotVectors[i] = Vector4.zero;
                }
            }
            return active;
        }

        /// <summary>One slot: who holds it, where they stand, and the depth that was published for
        /// them. <see cref="Owner"/> null = free.</summary>
        private struct DeckSlot
        {
            public object Owner;
            public Vector3 RigMeters;
            public bool Active;
            /// <summary>The published view depth, refreshed on every <see cref="SetSlot"/> and again
            /// in <see cref="ApplyPose"/>, so the rank the CPU hands out and the bands the GPU counts
            /// are computed from the same numbers.</summary>
            public float ViewDepth;
        }

        /// <summary>The owner token the single-occupant shim claims with. Static because slots are
        /// per hull — one sentinel cannot collide with itself across two boats.</summary>
        private static readonly object s_LegacyOccupant = new object();

        /// <summary>
        /// Take a slot for <paramref name="owner"/>, or -1 when all are held (logged LOUDLY — a
        /// deck occupant that quietly failed to be occluded is exactly the defect this whole seam
        /// exists to fix, and it would look like a shader bug).
        ///
        /// <para><b>Idempotent.</b> An owner that already holds a slot gets the same index back
        /// rather than a second one, so a consumer that lost its index (a domain reload, a re-wire)
        /// recovers instead of leaking slots one boarding at a time.</para>
        ///
        /// <para><b>The first claim takes her fore block</b> (ADR 0056), and every claim — the
        /// idempotent re-claim included — retries it if the pool refused her earlier. A refusal is a
        /// refused BLOCK, not a refused slot: the claimant keeps its slot, its occluder ids read 0 and
        /// it draws un-occluded, loudly, exactly as a refused slot does.</para>
        /// </summary>
        private int ClaimSlot(object owner)
        {
            if (owner == null) return -1;
            for (int i = 0; i < DeckOccupantSlots; i++)
            {
                if (!ReferenceEquals(_deckSlots[i].Owner, owner)) continue;
                EnsureForeBlock();
                return i;
            }

            for (int i = 0; i < DeckOccupantSlots; i++)
            {
                if (_deckSlots[i].Owner != null) continue;
                _deckSlots[i] = new DeckSlot { Owner = owner };
                EnsureForeBlock();
                return i;
            }

            Debug.LogWarning(
                $"[IsoFacetHullRenderer] '{name}' has all {DeckOccupantSlots} deck-occupant slots " +
                $"claimed; '{owner}' is REFUSED and will draw over this hull's cabins instead of " +
                "behind them. The earlier claims keep their slots (first claim wins). Either release " +
                "a slot or raise IsoFacetHullRenderer.DeckOccupantSlots — and the shader's " +
                "HH_DECK_OCCUPANT_SLOTS with it — at the cost of simultaneous hulls.", this);
            return -1;
        }

        /// <summary>Give a slot back. Ignored unless <paramref name="owner"/> is the token it was
        /// claimed with, so a stale holder cannot evict a live one. <b>The last release gives her
        /// fore block back</b> (ADR 0056): an empty deck costs one id.</summary>
        private void ReleaseSlot(int slot, object owner)
        {
            if (slot < 0 || slot >= DeckOccupantSlots) return;
            if (!ReferenceEquals(_deckSlots[slot].Owner, owner)) return;
            _deckSlots[slot] = default;
            if (slot == _legacySlot && ReferenceEquals(owner, s_LegacyOccupant)) _legacySlot = -1;
            if (!AnyDeckSlotClaimed()) ReleaseForeBlock();
        }

        /// <summary>Publish where this occupant stands. Cheap and idempotent, safe every LateUpdate:
        /// it stores and projects one point (rule 7).</summary>
        private void SetSlot(int slot, object owner, Vector3 rigLocalMeters, bool active)
        {
            if (slot < 0 || slot >= DeckOccupantSlots) return;
            if (!ReferenceEquals(_deckSlots[slot].Owner, owner)) return;
            _deckSlots[slot].RigMeters = rigLocalMeters;
            _deckSlots[slot].Active = active;
            _deckSlots[slot].ViewDepth = ViewDepthOf(rigLocalMeters);
        }

        /// <summary>
        /// The LOW id this slot's sprite must discard from, /255 — 0 when there is nothing to hide
        /// behind (unclaimed, not standing, no fore block, or the hull is not live).
        ///
        /// <para><b>It is a RANK, and that is why publishing has to come first.</b> An occupant is
        /// hidden by every band from their own depth inward, so their low id is
        /// <c>base + rank - 1</c>, where rank counts the occupants standing AT OR DEEPER THAN them —
        /// a number that depends on where everybody else is. Consulting before publishing gets last
        /// frame's ordering, which a consumer that writes both every frame corrects on the next one;
        /// it can only differ at all in the frame two occupants actually cross in depth.</para>
        /// </summary>
        private float OccluderIdForSlot(int slot)
        {
            if (_foreHullId == 0 || slot < 0 || slot >= DeckOccupantSlots) return 0f;
            if (!_deckSlots[slot].Active) return 0f;

            int n = 0;
            for (int i = 0; i < DeckOccupantSlots; i++)
                if (_deckSlots[i].Active) _activeDepths[n++] = _deckSlots[i].ViewDepth;

            // The rank rule lives in Core beside the band rule the SHADER counts, because the two
            // are one theorem and a private copy here is how they would drift apart. It counts this
            // slot itself, so it is never 0.
            int rank = DeckOccupantPartition.RankOf(_deckSlots[slot].ViewDepth, _activeDepths, n);
            return (_foreHullId + rank - 1) / 255f;
        }

        /// <summary>
        /// A rig point in the depth the facet fragment carries. Through the POSED child, not the
        /// root: it holds the rig→world map (rotation × the mirror scale) AND the heave/waterline
        /// offset, which is exactly what the vertices got — so the two numbers are commensurate by
        /// construction rather than by a duplicated copy of the iso projection. (Duplicating that
        /// projection is what the wake plume and the deck clamp both had to be fixed for.)
        /// </summary>
        private float ViewDepthOf(in Vector3 rigLocalMeters)
            => _meshChild != null ? _meshChild.TransformPoint(rigLocalMeters).z : 0f;

        /// <summary>Empty every slot — a hull going away, or being re-configured, carries her
        /// occupants with her. Nothing may keep discarding against ids that are about to be handed
        /// to another boat.</summary>
        private void ClearDeckSlots()
        {
            for (int i = 0; i < DeckOccupantSlots; i++) _deckSlots[i] = default;
            _legacySlot = -1;
        }

        /// <summary>
        /// The hull's <see cref="IDeckOccupantSlots"/> face. A small view rather than the component
        /// implementing the interface itself, so the renderer's own API keeps saying what it means
        /// (<c>Claim</c>/<c>Set</c> on a renderer would read as something about drawing).
        /// </summary>
        private sealed class DeckOccupantSlotView : IDeckOccupantSlots
        {
            private readonly IsoFacetHullRenderer _hull;
            internal DeckOccupantSlotView(IsoFacetHullRenderer hull) => _hull = hull;

            public int Capacity => DeckOccupantSlots;
            public int ActiveCount => _hull.ActiveDeckOccupants;
            public int Claim(object owner) => _hull.ClaimSlot(owner);
            public void Release(int slot, object owner) => _hull.ReleaseSlot(slot, owner);
            public void Set(int slot, object owner, Vector3 rigLocalMeters, bool active)
                => _hull.SetSlot(slot, owner, rigLocalMeters, active);
            public float OccluderId(int slot) => _hull.OccluderIdForSlot(slot);
            public float OccluderIdTop => _hull._foreHullId == 0 ? 0f : _hull.ForeHullIdTop / 255f;
        }

        private void ReleaseOwned()
        {
            static void Kill(UnityEngine.Object o)
            {
                if (o == null) return;
                if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
            }

            if (_meshChild != null) Kill(_meshChild.gameObject);
            if (_overlayRenderer != null) Kill(_overlayRenderer.gameObject);
            Kill(_facetMaterial);
            Kill(_overlayMaterial);
            Kill(_rampTex);
            Kill(_darkRampTex);
            Kill(_rampTexInterior);
            Kill(_darkRampTexInterior);
            Kill(_overlayQuad);
            _meshChild = null;
            _overlayChild = null;
            _meshRenderer = null;
            // The leaf's GameObject is a child of FacetMesh and dies with it above.
            _leafFilter = null;
            _leafRenderer = null;
            _doorLeafFilters.Clear();
            _doorLeafRenderers.Clear();
            _overlayRenderer = null;
            _facetMaterial = null;
            _overlayMaterial = null;
            _rampTex = null;
            _darkRampTex = null;
            _overlayQuad = null;
            _setup = null;
            _heldReachMetres = 0f;   // a rider still holding asks again on her next frame
            _fittingCell = default;  // and a fitting still bolted on asks again on its next frame
        }
    }

    /// <summary>Shared metadata layout for the hull branch. Older setup callers keep full Bayer.</summary>
    public static class IsoFacetRampMeta
    {
        /// <summary>The weight the shader reads as "no dither": the threshold is the half step, so a
        /// pixel takes the NEARER of its two ramp steps (flat stepped tones).</summary>
        public const float FlatWeight = 0f;

        public static Vector4 Pack(int length, int offset, float[] weights, int index)
            => new Vector4(length, offset, weights != null && index < weights.Length ? weights[index] : 1f, 0f);
    }
}

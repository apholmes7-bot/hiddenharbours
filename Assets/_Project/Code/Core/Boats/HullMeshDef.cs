using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>A rig-extracted 3D hull, as a committed asset (ADR 0022 phase 4).</b> Everything the facet
    /// render path needs to draw one hull mesh, in plain engine types: the mesh itself (a sub-asset),
    /// the rig's palette ramps and lighting constants, its dither matrix, its cell geometry — and the
    /// two per-artwork facts gameplay needs to POSE it (the measured azimuth convention and the rig's
    /// own rock amplitudes).
    ///
    /// <para><b>Builder-generated and committed</b>, like the <c>BoatVisualDef</c>s: the owner does
    /// not run anything to get a mesh hull, and re-runs the baker
    /// (Hidden Harbours ▸ Dev ▸ 3D Hulls ▸ Bake…) only when the art director's rig changes. Phase 3
    /// deliberately did not invent this format ("phase 4 owns turning this into a baked asset") —
    /// this is that format.</para>
    ///
    /// <para><b>Why it lives in Core.</b> The Boats module poses the hull (heading, wave rock) and
    /// the Art module draws it (the facet URP pass), and neither may reference the other
    /// (CLAUDE.md rule 4). This asset is the data they share, so it lives in the module both are
    /// allowed to see — the same reasoning as <c>CharacterVisualDef</c>. It deliberately contains no
    /// URP type: Art converts it to its own runtime setup on install.</para>
    ///
    /// <para>⚠️ <b><see cref="AzimuthCounterClockwise"/> is MEASURED, never assumed.</b> The baker
    /// runs <c>RigAzimuthProbe</c> over the rig's own rendered pixels — the declared facing order has
    /// been wrong five times in this project, and every time because someone trusted a declaration
    /// (see <c>iso-art-baked-counter-clockwise</c>). This flag is the mesh path's whole heading
    /// mapping: get it wrong and she sails stern-first at E/W. The end-to-end acceptance test
    /// compares the mesh render against her baked sheet through this very field, so a flip goes red
    /// in pixels, not in a code review.</para>
    /// </summary>
    public class HullMeshDef : ScriptableObject
    {
        /// <summary>One rig material: a palette ramp plus its constant shade-index offset.</summary>
        [Serializable]
        public struct Ramp
        {
            [Tooltip("The palette ramp, dark to light, exactly as the rig's MATS entry holds it.")]
            public Color32[] Colors;
            [Tooltip("The rig material's constant ramp-index offset ('off'; the blk/dark aliases are negative).")]
            public int Offset;

            [SerializeField, HideInInspector] private bool _hasDitherWeight;
            [SerializeField, HideInInspector] private float _ditherWeight;

            /// <summary>The rig's numeric dith. Missing serialized data keeps full Bayer;
            /// explicit zero rounds at a strict half-step. Canonical full weight uses the
            /// absent representation, so re-extracting an unweighted table keeps its values.</summary>
            public float DitherWeight
            {
                get => _hasDitherWeight ? _ditherWeight : 1f;
                set
                {
                    _hasDitherWeight = value != 1f;
                    _ditherWeight = _hasDitherWeight ? value : 0f;
                }
            }
        }

        /// <summary>
        /// <b>One walkable level of this hull, as her rig declared it</b> — the row that lets a cabin
        /// say which faces to cut without anybody re-deriving anything.
        ///
        /// <para><b>⚠️ Three vocabularies name the same room, and mixing them draws the wrong one.</b>
        /// The rig calls it <c>house</c> (<see cref="LevelId"/>); <c>BoatInteriorDef</c> calls it
        /// <c>house_sole</c> (<see cref="DeckId"/>); the interior SHEETS run their own row order,
        /// which is neither. That last mismatch already shipped once — on the tanker, def index 2 is
        /// <c>house_sole</c> and sheet row 2 is <c>below</c>, so walking into the wheelhouse drew the
        /// engine space, and only a test noticed. The cure is the same here as there: the map is
        /// BUILDER-COMPUTED DATA carried from the rig (its <c>geometry().levels[].deck</c> field IS
        /// the def's level id), never a <c>_sole</c>-suffix rule invented at runtime.</para>
        /// </summary>
        [Serializable]
        public struct LevelTag
        {
            [Tooltip("The rig's own level name — 'house', 'cuddy', 'below', 'bridge', 'main_deck'.")]
            public string LevelId;

            [Tooltip("The BoatInteriorDef level id this is the same room as — 'house_sole', " +
                     "'cuddy_sole'. THE JOIN KEY, published by the rig; may be empty when the rig " +
                     "declared a level the interior kit never measured.")]
            public string DeckId;

            [Tooltip("The int this level's faces carry in TexCoord1.x. The gate compares against it.")]
            public int Tag;

            [Tooltip("The rig level this level's ceiling is the underside OF — the one hop a cut of " +
                     "this level also takes (coordinator ruling 2026-08-27). Empty for 'takes " +
                     "nothing with it', which is the ordinary answer: a level that already folds its " +
                     "own lid into its own tag needs no hop.")]
            public string LidLevelId;

            [Tooltip("The lid's TexCoord1.x tag. 0 — 'hull', the level that is never cut — when " +
                     "there is no lid, so 'no lid' and 'gate off' are the same value in the shader " +
                     "as well as in the data.")]
            public int LidTag;

            [Tooltip("True when the rig declared a real ceiling. An OPEN level (a working deck, the " +
                     "lobster's cockpit) is declared open, and cutting one would be cutting the sky — " +
                     "so the gate refuses it. An absent field and an open sky must never look the same.")]
            public bool Enclosed;

            [Tooltip("Sole height above the keel bottom, hull-local metres. A raked sole publishes " +
                     "its honest minimum, exactly as the rig does.")]
            public float SoleZMeters;

            [Tooltip("The overhead's underside, hull-local metres. Only meaningful when Enclosed.")]
            public float CeilingZMeters;
        }

        [Header("Identity")]
        [Tooltip("Stable id, append-only (CLAUDE.md §5): hullmesh.snake_case.")]
        public string Id = "hullmesh.unnamed";

        [Tooltip("The rig source this was extracted from (repo-relative), for provenance and re-bakes.")]
        public string SourceRigPath = "";

        [Tooltip("Empty for the deck-sidecar path; the walk schema for a switched hull.")]
        public string LayoutSchema = "";

        [Serializable]
        public struct LiftSet
        {
            public string Key, DeckId;
            public int Level, LiftLevels, ShownRoles;
            public int[] RoleMasks;
        }

        public LiftSet[] LiftSets = Array.Empty<LiftSet>();

        /// <summary>
        /// The JS expression these faces came from, when the rig generates more than one hull —
        /// e.g. <c>LobsterBoatVariantsIso.variantFaces({size:'offshore',…})</c>.
        ///
        /// <para><b>Empty means the rig's static <c>F</c> array</b>, which is every hull baked before
        /// generators existed. It stays empty on those defs, and reaches YAML only when an asset is
        /// re-written — so adding this field churned nothing.</para>
        ///
        /// <para>Without it, eighteen lobster boats out of one file all claim the same provenance:
        /// same <see cref="SourceRigPath"/>, same global, different boat. Mirrors
        /// <c>HullPropMeshDef.SourceFaceBuilder</c>, which has recorded the same fact for fittings
        /// since ADR 0022 phase 7.</para>
        /// </summary>
        [Tooltip("For a rig that generates several hulls: the variant expression this one came from. " +
                 "Empty = the rig's static F array (every single-hull rig).")]
        public string SourceFaceBuilder = "";

        [Header("Geometry (extracted by RigMeshExtractor, built by RigMeshBuilder)")]
        [Tooltip("The hull mesh, stored as a sub-asset of this def. RigMeshBuilder layout: flat " +
                 "per-face normals, UV0 = (materialId, faceBias b, depthBias db, 0).")]
        public Mesh Mesh;

        /// <summary>One (first vertex, vertex count) range per face tagged as the rig's declared
        /// drive part, in Mesh's vertex space. Editor validation metadata only; no runtime reader.
        /// Empty on hulls without a drive part. No vertex stream or mesh channel is added.</summary>
        public Vector2Int[] DriveFaceVertexRanges = Array.Empty<Vector2Int>();

        /// <summary>
        /// <b>Her cabin door's LEAF, shut</b> (the rig's <c>doorFaces({doorOpen:0})</c>), a sub-asset
        /// beside <see cref="Mesh"/> in the same vertex layout. Null on every hull whose rig draws no
        /// door, and on a door hull baked before the leaf was split out, whose leaf is still inside
        /// <see cref="Mesh"/> at <c>doorOpen 0</c>.
        ///
        /// <para>⚠️ <b>Once this is set the leaf is NOT in <see cref="Mesh"/></b>, and that is the
        /// point: a leaf drawn in the hull mesh AND beside it can never look open. The renderer draws
        /// this or <see cref="DoorLeafOpen"/>, whichever matches the door
        /// (<see cref="IHullDoorLeaf"/>).</para>
        /// </summary>
        [Tooltip("The cabin door's leaf at doorOpen 0, as its own sub-asset. Null = no door, or a mesh " +
                 "baked before the leaf was split out (its leaf is still inside Mesh, drawn shut).")]
        public Mesh DoorLeafClosed;

        /// <summary>The same leaf at <c>doorOpen 1</c>: the same faces in the same order, swung.
        /// Always set together with <see cref="DoorLeafClosed"/>.</summary>
        [Tooltip("The cabin door's leaf at doorOpen 1: the same faces as DoorLeafClosed, swung open.")]
        public Mesh DoorLeafOpen;

        /// <summary>One declared door's own leaf meshes, including both panels of a paired slider.</summary>
        [Serializable]
        public struct DoorLeafPair
        {
            public string Id;
            public Mesh Closed, Open;
        }

        public DoorLeafPair[] DoorLeaves = Array.Empty<DoorLeafPair>();

        /// <summary>True when the bake split her door leaf out in both poses, so a renderer can draw
        /// the door open. See <see cref="DoorLeafClosed"/>.</summary>
        public bool HasDoorLeaf() => DoorLeafClosed != null && DoorLeafOpen != null;

        [Header("Shading (the rig's own pipeline, verbatim)")]
        [Tooltip("Palette ramp + offset per rig material, in the rig's MATS order (max 16 — the facet shader's _RampMeta).")]
        public Ramp[] Ramps = Array.Empty<Ramp>();

        /// <summary>Slots the facet shader's <c>_RampMeta</c> holds for a hull's OWN faces. A fleet
        /// law, guarded in three bake suites and load-bearing for the road fleet's night-lamp
        /// slot-reuse ruling (#668) — do not widen it. Full-mesh interiors deliberately did not:
        /// they took a second, separately-scoped table instead (see <see cref="InteriorRamps"/>).</summary>
        public const int HullRampSlots = 16;

        /// <summary>Slots the facet shader's <c>_RampMetaInterior</c> holds. Sized from measurement:
        /// the worst interior in the fleet paints 21 distinct ramps (lobster; 20 elsewhere), counted
        /// over every level and facing with the per-facing section lip excluded.</summary>
        public const int InteriorRampSlots = 24;

        [Tooltip("The rig's key light LN, normalised, in the rig's own right-handed frame. The Art side " +
                 "applies the reflection sign — this is handed over untouched.")]
        public Vector3 LightN = Vector3.forward;
        public float Gain = 1f;
        public float Bias = 0f;

        [Tooltip("The rig's 4×4 ordered-dither thresholds, already (v+0.5)/16, row-major [x*4+y].")]
        public float[] Bayer16 = Array.Empty<float>();

        [Tooltip("Flat stepped tones (owner ruling 2026-12-04, boats and buoys): every ramp of this hull " +
                 "— exterior, interior and any paint scheme — snaps each pixel to the NEARER ramp step " +
                 "instead of an ordered dither between two steps. Off keeps each ramp's own rig weight. " +
                 "Ramp lengths and offsets are untouched, so the number of tone steps is unchanged.")]
        public bool FlatTones;

        public Color32 Keyline = new Color32(0, 0, 0, 255);

        [Header("Cell (the rig's screen geometry)")]
        [Tooltip("Cell pivot in pixels from the cell's TOP-LEFT — the rig's screen origin.")]
        public Vector2 PivotPx;
        public int PxPerMetre = 32;
        public int CellW, CellH;
        [Tooltip("The rig's bake elevation (degrees above the horizon; 40 for the boat rigs).")]
        public float ElevationDeg = 40f;

        [Header("Cutaway (the rig's own geometry() — read, never derived)")]
        [Tooltip("One row per WALKABLE level the rig published, joining her mesh's TexCoord1.x tag to " +
                 "the BoatInteriorDef level id it is the same room as. EMPTY on every hull baked " +
                 "before the cutaway kit — an empty table means 'this hull cannot be cut', which is " +
                 "the honest answer for a mesh with no tags in it.")]
        public LevelTag[] LevelTags = Array.Empty<LevelTag>();

        [Tooltip("The INTERIOR's own palette — one ramp per interior material, in the interior " +
                 "extraction's own order (max 24 — the facet shader's _RampMetaInterior).\n\n" +
                 "A SECOND TABLE RATHER THAN A WIDER ONE, and the reason is measured: a full-mesh " +
                 "room paints 20–21 ramps of its own and this fleet's hulls already spend 10–13, so " +
                 "one table would have to hold 33 on the tanker. Widening the hull's 16 would have " +
                 "re-opened a cap guarded in three places. These two are separate INDEX SPACES: an " +
                 "interior face's materialId counts from 0 in HERE.\n\n" +
                 "EMPTY on every hull with no interior geometry, which is most of the fleet and is " +
                 "data, not a fault — the shader never reads this table on a hull that has no " +
                 "interior faces to select it with.")]
        public Ramp[] InteriorRamps = Array.Empty<Ramp>();

        /// <summary>
        /// <b>Is this hull's ROOM geometry?</b> (ADR 0041.) True iff the bake appended her interior to
        /// the hull mesh — the baker writes <see cref="InteriorRamps"/> only through
        /// <c>AppendMeshInteriorIfConverted</c>, so this is the bake's own output read back, and it is
        /// the ONE runtime predicate for "converted". <c>BoatInteriorInstaller</c> reads it to decide
        /// whether a hull gets a sprite room at all; the sheet suites read it to decide which hulls may
        /// still ship cells. Never keep a second list of converted hulls anywhere — ask the def.
        /// </summary>
        public bool HasMeshInterior() => InteriorRamps != null && InteriorRamps.Length > 0;

        [Header("Pose facts (per-artwork; measured or read off the rig — never tuned)")]
        [Tooltip("MEASURED azimuth convention (RigAzimuthProbe over rendered pixels): true = the rig's " +
                 "dir argument turns the hull COUNTER-CLOCKWISE (dir d depicts compass heading −45°·d), " +
                 "so the compass→dir mapping negates. True of every boat rig measured so far. " +
                 "⚠️ Load-bearing: flipping it mirrors the hull's heading end to end.")]
        public bool AzimuthCounterClockwise = true;

        [Tooltip("The rig's ROCK.rollA — peak roll (degrees) of its canned rock cycle. 0 = no rock.")]
        public float RockRollDegrees;
        [Tooltip("The rig's ROCK.pitchA — peak pitch (degrees).")]
        public float RockPitchDegrees;
        [Tooltip("The rig's ROCK.heaveA — peak heave (rig PIXELS; world metres = px / PxPerMetre).")]
        public float RockHeavePixels;

        [Header("Flotation (GAME-SIDE — the baker never writes this field, so it survives re-bakes)")]
        [Tooltip("THE DESIGN WATERLINE, in METRES above the rig origin — how far up this hull's " +
                 "planking the sea stands when she is floating at rest. Every boat rig's pivot is " +
                 "the KEEL BOTTOM ('amidships, keel bottom, centreline'), so this doubles as her " +
                 "resting draft, and 0 leaves a resting hull keel-ON-the-surface: troughs open air " +
                 "under the whole boat and only a crest ever wets the planking.\n\n" +
                 "THIS NUMBER IS NOW DRAWN EXACTLY (owner playtest 2026-08-07: 'generally they " +
                 "should level out at the boats water line'). It used to be subtracted from the " +
                 "hull's ride RAW, and the shared z-buffer's iso projection then drew the water " +
                 "climbing a PROJECTION GAIN of planking per metre of sink (0.9056 at the fleet's " +
                 "40 degree bake since ADR 0033 re-derived it; 1.1457 before) — so every hull in " +
                 "the fleet floated at a multiple of what this field claimed, always. " +
                 "HullSettleMath now pre-divides by that gain (derived from ElevationDeg below), " +
                 "so what is typed here " +
                 "is what the sea draws. Raise it to float her deeper, lower it for more freeboard " +
                 "— one number, one hull, no code.\n\n" +
                 "Applied ONLY while the displaced sea is active — with the flat water the render " +
                 "stays byte-identical to before ADR 0023 phase 3 (the A/B contract). Reference: " +
                 "the 3d-water spike framed the lobster boat at 0.5 m (spike/3d-water " +
                 "Spike3dWaterMenu.cs, 'sunk half a metre of draft'). Set BY HAND; the natural " +
                 "long-term home is the rig's gameplay sidecar (a WATERLINE symbol in the export " +
                 "contract) — migrate this field there when the art-director's export grows one, " +
                 "and have the baker write it.")]
        [Min(0f)] public float RestingDraftMeters = 0f;

        [Tooltip("The WATERTIGHT clamp (owner playtest 2026-07-23: 'water enters hull on the mesh " +
                 "models'): height above the KEEL (rig z = 0, metres) of the lowest OPEN interior " +
                 "surface — cockpit sole / hold floor / working deck. While the displaced sea is " +
                 "active the renderer bounds the calibrated waterline so the local water on the " +
                 "hull can never climb past this line: the waterline still rides the EXTERIOR " +
                 "planking, but never boards the boat. 0 = clamp off (the pre-fix render, " +
                 "byte-identical). GAME-SIDE like RestingDraftMeters — the baker never writes it, " +
                 "so it survives re-bakes. The rig source's own deck constant (the rig's DECK); " +
                 "the storm acceptance adjudicates it in pixels. Lower = drier = safer.")]
        [Min(0f)] public float WatertightDeckHeightMeters = 0f;

        [Tooltip("The watertight clamp's HALF-BEAM (rig ground metres): how far the hull's " +
                 "ground lines reach abeam of the root. Load-bearing for the far-rail beam " +
                 "residual — a water sample fights a LOWER height on each farther ground line " +
                 "(r − tan(elev)·ry), so the clamp must protect the worst line within this reach " +
                 "(docs/design/water-rendering.md §24). GAME-SIDE like the deck height (the " +
                 "baker never writes it). Slightly generous is safe (a touch drier); too small " +
                 "re-opens far-rail flooding — the storm acceptance adjudicates.")]
        [Min(0f)] public float WatertightHalfBeamMeters = 0f;

        [Tooltip("METRES FROM THE HULL'S ORIGIN BACK TO HER TRANSOM — where she actually sheds her " +
                 "churn. The foam trail is laid here rather than at the origin; 0 lays it amidships, " +
                 "which is the owner's 2026-09-04 defect (\"the foam seem to come from the cetnre of a " +
                 "boat when turning and not accuratly from the stern\") — on a turn the centre traces a " +
                 "tighter arc than the transom. Half the waterline length is the honest number for a " +
                 "hull whose origin sits amidships. GAME-SIDE like RestingDraftMeters and the watertight " +
                 "pair: the mesh baker never writes it, so it survives a re-bake. 0 = never measured, " +
                 "and that hull keeps today's trail rather than a guessed one (absence is data).")]
        [Min(0f)] public float WakeSternOffsetMeters = 0f;

        [Tooltip("Require sternway over ground for a bow trail. A following tide alone cannot reverse the wake.")]
        public bool WakeRequiresGroundMotion;

        [Tooltip("Half the width of the foam trail she leaves, metres, where her own half-beam lays too narrow a " +
                 "band for the water to draw. 0 = WatertightHalfBeamMeters, as every hull that names none.")]
        [Min(0f)] public float WakeTrailHalfWidthMeters;

        [Tooltip("THE LAMPS THIS HULL CARRIES (ADR 0016) — her navigation lights and her cabin " +
                 "glow, each at a point in her OWN rig metres (+x starboard, +y bow, +z up from " +
                 "the keel: the frame the deck polygons, the fitting pivots and the interior shell " +
                 "already speak). EMPTY = this hull shows no lights, which is the shipped answer " +
                 "for every hull whose rig has not been measured yet: ABSENCE IS DATA, not a " +
                 "defect and not a fallback. GAME-SIDE like RestingDraftMeters and the watertight " +
                 "pair — the mesh baker never writes this, so it survives a re-bake. The natural " +
                 "long-term home is the rig's own export: the boat rigs already publish " +
                 "navMounts(dir) as SCREEN points for the sprite bake, and what a MESH hull needs " +
                 "is the boat-local triple behind them, published beside its projector the way " +
                 "TUBS and DOOR already are. Migrate this when the export contract grows one, and " +
                 "have the baker write it.")]
        public HullLamp[] Lamps = Array.Empty<HullLamp>();

        [Tooltip("THE WINDOWS OF THE ROOM HER CABIN GLOW LIGHTS (owner's ruling, 2026-09-03: a " +
                 "glow is confined to its space, and an interior's reaches the outside only " +
                 "THROUGH THE WINDOWS) — one rectangle per pane of glass, in her OWN rig metres " +
                 "(+x starboard, +y bow, +z up from the keel), read off the rig's own published " +
                 "HOUSE glazing. EMPTY = this hull has no lit windows, which is the right and " +
                 "shipped answer for every open boat in the fleet: ABSENCE IS DATA, not a defect.\n\n" +
                 "GAME-SIDE like Lamps — the mesh baker never writes this, so it survives a " +
                 "re-bake — but UNLIKE Lamps it is not hand-authored. There are 236 panes across " +
                 "the fleet, which is well past what anybody can type correctly, so the probe " +
                 "DERIVES them from each rig and writes them, and the pane tests re-derive every " +
                 "one and go red if a def has drifted from the rig it came from.")]
        public HullPane[] Panes = Array.Empty<HullPane>();

        /// <summary>
        /// True when this def can actually be drawn: a mesh, at least one non-empty ramp (≤ the
        /// shader's 16), a full 4×4 dither matrix and sane cell geometry. The skinner gates the mesh
        /// path on this and falls back to the sprite compass when it fails — an incomplete def must
        /// degrade to the shipped look, never to an invisible boat.
        /// </summary>
        public bool IsUsable()
        {
            if (Mesh == null) return false;
            if (Ramps == null || Ramps.Length == 0 || Ramps.Length > 16) return false;
            for (int i = 0; i < Ramps.Length; i++)
                if (Ramps[i].Colors == null || Ramps[i].Colors.Length == 0) return false;
            if (Bayer16 == null || Bayer16.Length != 16) return false;
            return PxPerMetre > 0 && CellW > 0 && CellH > 0;
        }

        /// <summary>
        /// <b>Can this hull be cut open?</b> True only when her rig published a level vocabulary AND
        /// her mesh was baked since — the two are separate facts and both have to hold, because a def
        /// re-serialised from a newer rig with an older mesh sub-asset is exactly the stale-bake state
        /// this repo keeps meeting.
        /// </summary>
        public bool CarriesLevelTags =>
            LevelTags != null && LevelTags.Length > 0 &&
            Mesh != null && Mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1);

        /// <summary>
        /// <b>What a cut of one level actually removes</b> — the level's own faces and, per the
        /// coordinator's ruling of 2026-08-27, the faces of the level its ceiling record names as its
        /// LID. One hop, and one value, so the two can never be fetched apart.
        /// </summary>
        public readonly struct Cut
        {
            /// <summary>The level being cut into, as a TexCoord1.x tag. <b>0 = no cut</b> — which is
            /// also the gate's "off", so every refusal lands on the shipped picture.</summary>
            public readonly int Level;

            /// <summary>The lid that comes off with it, or 0 for none.</summary>
            public readonly int Lid;

            public readonly int LiftLevels, ShownRoles;
            public readonly int[] RoleMasks;
            public Cut(int level, int lid)
            {
                Level = level; Lid = lid; RoleMasks = null;
                LiftLevels = lid > 0 && lid < 31 ? 1 << lid : 0;
                ShownRoles = level > 0 ? int.MaxValue : 0;
            }
            public Cut(int level, int liftLevels, int shownRoles, int[] roleMasks = null)
            { Level = level; Lid = 0; LiftLevels = liftLevels; ShownRoles = shownRoles; RoleMasks = roleMasks; }

            /// <summary>True when this actually opens something.</summary>
            public bool Opens
            {
                get
                {
                    if (Level > 0 || LiftLevels != 0) return true;
                    if (RoleMasks != null) foreach (int mask in RoleMasks) if (mask != 0) return true;
                    return false;
                }
            }

            /// <summary>Nothing comes off — the whole exterior draws.</summary>
            public static Cut None => default;

            public override string ToString() =>
                Opens ? (Lid > 0 ? $"level {Level} + lid {Lid}" : $"level {Level}") : "none";
        }

        /// <summary>
        /// The cut for the <c>BoatInteriorDef</c> level id <paramref name="deckId"/>, or
        /// <see cref="Cut.None"/> when this hull has no such row, when the row exists but the rig
        /// declared that level OPEN, or when the id is empty.
        ///
        /// <para><b>0 is the refusal, and it is the same value as "gate off".</b> Cutting a level with
        /// no ceiling is cutting the sky; cutting a level this hull never declared is guessing. Both
        /// answer "draw her exterior", which is the shipped picture — a cutaway that does not happen
        /// is a missing feature, and one that happens to the wrong room is a broken boat.</para>
        ///
        /// <para><b>⚠️ The lid is NOT gated on the lid's own <c>Enclosed</c>.</b> An open level may
        /// not be cut INTO — you cannot take the roof off the sky — but it makes a perfectly good
        /// lid, and all three lids in batch 1 are open decks (the lobster's foredeck, both ships'
        /// main_deck). The asymmetry is the ruling, not an oversight.</para>
        ///
        /// <para>One linear scan over 2–4 rows, returning both halves. Called on a cabin transition,
        /// not per frame.</para>
        /// </summary>
        public Cut CutawayForDeck(string deckId)
        {
            if (!string.IsNullOrEmpty(LayoutSchema) && LiftSets != null)
            {
                foreach (LiftSet set in LiftSets)
                    if (!string.IsNullOrEmpty(deckId) && string.Equals(set.DeckId, deckId, StringComparison.Ordinal))
                        return new Cut(set.Level, set.LiftLevels, set.ShownRoles, set.RoleMasks);
                return Cut.None;
            }
            if (string.IsNullOrEmpty(deckId) || LevelTags == null) return Cut.None;
            for (int i = 0; i < LevelTags.Length; i++)
            {
                if (!string.Equals(LevelTags[i].DeckId, deckId, StringComparison.Ordinal)) continue;
                if (!LevelTags[i].Enclosed) return Cut.None;
                return new Cut(LevelTags[i].Tag, LevelTags[i].LidTag);
            }
            return Cut.None;
        }
    }
}

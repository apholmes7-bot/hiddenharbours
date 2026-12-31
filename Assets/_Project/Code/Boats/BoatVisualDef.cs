using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// How a hull says what a character piloting her should LOOK like. Authored per visual asset (rule 2),
    /// with <see cref="Auto"/> — the default — reading the answer off the overlays the asset already
    /// carries, so no shipped asset needed an edit to gain a pilot.
    ///
    /// <para><b>Append-only</b>: these are serialized on every boat visual, so the numbers are stable.</para>
    /// </summary>
    public enum PilotStanceChoice
    {
        /// <summary>Read it off this asset's own overlays: oars wired ⇒ rowed, otherwise steered. The
        /// default, and right for every hull shipped so far.</summary>
        Auto = 0,
        /// <summary>Force the wheel/tiller stance — a hull that carries oars as ship's gear rather than as
        /// her means of propulsion.</summary>
        Helm = 1,
        /// <summary>Force the oars stance — a pulled hull whose oars are not wired as overlays.</summary>
        Oars = 2,
        /// <summary>No piloting stance at all: the figure at the helm stands as they do ashore. For a hull
        /// with no drawn helm position worth pinning a pose to.</summary>
        None = 3,
    }

    /// <summary>
    /// <b>How a hull LOOKS — as data, not as a const (ADR 0003, rule 2).</b> One of these describes a
    /// complete directional boat skin: the compass of pre-drawn hull facings, the optional wave-coupled
    /// rock grid, and the optional per-side oar overlays. A <see cref="BoatHullDef"/> points at one via
    /// <see cref="BoatHullDef.Visual"/>; <see cref="BoatHullSkinner"/> is the ONE place that installs it.
    ///
    /// <para>Before this existed, the player's skin was a <c>const bool</c> plus a fistful of
    /// <c>const string</c> art paths inside an editor-only builder — so a hull could not say what it
    /// looked like, and <see cref="OwnedFleet"/>'s hull swap could not re-skin the boat (it wrote
    /// <c>.sprite</c> onto a renderer the skin had disabled: you bought the Punt and kept the dory's
    /// picture). Adding a hull's look is now authoring an asset, not editing C#.</para>
    ///
    /// <para><b>Conventions this asset must honour</b> (they are load-bearing across the whole boat rig):
    /// bow = <c>transform.up</c>; heading 0 = North, clockwise; <see cref="Facings"/> element 0 is the
    /// NORTH-facing picture; sheet slice index is <c>heading·frameCount + frame</c>, row-major from the
    /// top-left, sprites named <c>&lt;Stem&gt;_&lt;index&gt;</c>. PPU 32 everywhere. Every layer shares
    /// the hull's cell + waterline pivot so an overlay at the same localPosition registers pixel-perfect.</para>
    ///
    /// <para><b>All-or-nothing, by design.</b> Each block gates on being COMPLETE
    /// (<see cref="HasFullCompass"/> / <see cref="HasRockGrid"/> / <see cref="HasOarSheets"/>). A partial
    /// set never half-ships — one missing facing would snap the boat into a stale picture mid-turn — so
    /// anything short of a full block falls back to the block below it, ending at the plain
    /// <see cref="BoatHullDef.Sprite"/> rotating hull.</para>
    ///
    /// <para><b>Extending this (read before adding a layer).</b> A new overlay binds by adding its own
    /// append-only block of fields here and installing it from <see cref="BoatHullSkinner.Apply"/>, which
    /// hands back a <see cref="BoatHullSkinner.Rig"/> carrying the visual child, the hull renderer and the
    /// <see cref="DirectionalBoatSprite"/> to layer onto. Do NOT add art paths to a builder — bind sheets
    /// here. The MOTOR block below is that append, done: upper/lower sheets, 9 steer columns × 8 headings,
    /// two paint builds and a twin-engine fit, and it needed no change to the skinner's shape.</para>
    ///
    /// <para><b>Overlays can collide — check before adding one.</b> The oar and motor blocks are mutually
    /// exclusive (<see cref="HasConflictingOverlays"/>) because their sorting bands overlap. A third overlay
    /// must either take a band above them or declare its own exclusion; it must not quietly share one.</para>
    ///
    /// Create via Assets &gt; Create &gt; Hidden Harbours &gt; Boat Visual, save in Data/Boats/Visuals.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Boat Visual", fileName = "BoatVisual")]
    public class BoatVisualDef : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id, append-only (CLAUDE.md §5): type.snake_case, e.g. visual.dory_iso.")]
        public string Id = "visual.dory_iso";

        [Tooltip("HOW this hull is rendered (ADR 0022). Sprite = the pre-drawn facing compass below. " +
                 "Mesh = a real-time 3D hull extracted from the same rig (phase 4): continuous rotation " +
                 "and rock, drawn by the facet URP pass — requires HullMesh below to be a usable baked " +
                 "def, and falls back to the sprite compass (loudly) when it is not, or when the mesh " +
                 "presentation service is absent (edit-time builders).\n\n" +
                 "DO NOT DELETE THE '= BoatHullVariant.Sprite' INITIALISER. Every asset committed before " +
                 "this field existed relies on it to stay on Sprite when Unity finds no Variant key in " +
                 "their YAML. (Sprite is ALSO the enum's zero value, as a second line of defence — see " +
                 "BoatHullVariant.)")]
        public BoatHullVariant Variant = BoatHullVariant.Sprite;

        [Tooltip("The baked mesh-hull def (ADR 0022 phase 4) this visual draws when Variant = Mesh: the " +
                 "rig-extracted mesh, palette ramps, lighting and the measured pose facts, produced by " +
                 "Hidden Harbours ▸ Dev ▸ 3D Hulls ▸ Bake and committed like every other builder output. " +
                 "Ignored while Variant = Sprite. A hull may carry BOTH a full sprite compass and a mesh " +
                 "def — the lobster boat does, which is what makes the dev A/B comparison possible.")]
        public HiddenHarbours.Core.HullMeshDef HullMesh = null;

        [Tooltip("THE DESIGN WATERLINE of a SPRITE hull — metres above the art's own origin at which " +
                 "the sea stands when she floats at rest (owner playtest 2026-08-07: 'generally they " +
                 "should level out at the boats water line').\n\n" +
                 "⚠️ MESH HULLS DO NOT READ THIS. A visual carrying a usable HullMesh takes its " +
                 "waterline from that def's RestingDraftMeters, which is measured against the rig's " +
                 "KEEL-BOTTOM pivot. Two numbers for one hull would drift; the resolution rule lives in " +
                 "one place (ResolveDesignWaterlineMeters below) and a test pins that every shipped " +
                 "visual answers with exactly one of them.\n\n" +
                 "0 — the default, and the right answer for every sprite compass shipped so far — means " +
                 "'this art is ALREADY drawn at her waterline': a compass that shares the hull's " +
                 "waterline pivot (see the conventions above) floats correctly by riding the sea's lift " +
                 "with no sink at all, and 0 keeps that render byte-identical. " +
                 "Set it only for sprite art whose origin is NOT the waterline.")]
        [Min(0f)] public float DesignWaterlineMeters = 0f;

        [Tooltip("WHERE YOU CAN STAND on this hull — the walkable DECK/WASHBOARD polygons and named " +
                 "CLEATS, IMPORTED from this hull's rig sidecar (docs/art/rigs/gameplay/<rig>.gameplay.json) " +
                 "by Hidden Harbours ▸ Dev ▸ Boats ▸ Import deck sidecars. Never hand-authored: the design " +
                 "ruling this executes is explicit that the polygons must reach the runtime with no human " +
                 "copy step (the baked-anchors JSON went dead exactly that way).\n\n" +
                 "It hangs HERE, beside MotorMountLocalMeters and ArtBakeElevationDegrees, because those " +
                 "are the other hull-local rig facts and this asset is what maps 1:1 to a rig — two paint " +
                 "builds of one hull (punt basic/upgraded, sport skiff single/twin) rightly share one deck, " +
                 "since paint does not move the sole.\n\n" +
                 "Null = this hull has no measured deck and the deck-walk keeps its greybox rectangle. " +
                 "That is the sidecar contract's 'absence is data', not a fault to fix in the inspector.")]
        public BoatDeckDef Deck = null;

        [Header("Hull compass (REQUIRED — element 0 = North, then CLOCKWISE)")]
        [Tooltip("The pre-drawn hull facings in CLOCKWISE order from the zero heading: for the 8-way set " +
                 "N, NE, E, SE, S, SW, W, NW. The snap math is generalised to ANY count, so a 16-way set " +
                 "drops in with no code change. Empty (or any slot unassigned) = this hull has no skin and " +
                 "renders the plain rotating BoatHullDef.Sprite exactly as it did before skins existed.")]
        public Sprite[] Facings = System.Array.Empty<Sprite>();

        [Tooltip("The compass heading (degrees, 0 = North/up, CW) that Facings[0] is drawn for. 0 because " +
                 "element 0 is the North-facing picture — the project's bearing convention. Leave at 0 " +
                 "unless the art is genuinely drawn off-axis.")]
        public float ZeroHeadingDegrees = 0f;

        [Tooltip("Tick ONLY for art whose cells run COUNTER-CLOCKWISE — i.e. cell i depicts heading −45°·i, " +
                 "not +45°·i. The 3D rigs that bake the iso kits (dory, punt, skiffs) rotate the model CCW " +
                 "but LABEL the cells clockwise (N, NE, E...), so their sheets are mirrored: their 'E' cell " +
                 "is really a boat pointing West. This flag is the un-mirror, and it lives here — per " +
                 "artwork — because the two art lineages genuinely disagree: the hand-exported iso sheets " +
                 "are CCW, while the RigBaker outputs (the cape, the lobster) are CW and CORRECT, their " +
                 "handedness having been measured and corrected at bake time. A blanket fix in the code " +
                 "would fix the first and break the second. Default false = the CW " +
                 "convention, so no existing skin silently flips. Only the ART is affected: the boat's true " +
                 "heading, the wake and the spotlight always rode the real heading and were never wrong.")]
        public bool FacingsAreCounterClockwise = false;

        [Tooltip("The ELEVATION, in degrees above the horizon, of the camera this artwork was baked at — an ART " +
                 "FACT of the sheets, not a feel knob. Every iso rig (dory, punt, skiffs) bakes at 40. " +
                 "USE 90 FOR ART THAT IS NOT A RIG BAKE: 90 means a plan view — no foreshortening at all — " +
                 "which is the honest answer for artwork that never had a camera to measure, and leaves " +
                 "its wake where a plan view puts it. Everything anchored to a point " +
                 "ON the drawn hull reads this: the wake plume at the transom, the bow spray at the cutwater, " +
                 "the outboard's rock pose. Those anchors are computed in honest top-down world metres, and " +
                 "this is the ONLY thing that says how the picture squashes them onto the screen — get it wrong " +
                 "and they drift as she turns.")]
        [Range(0f, 90f)] public float ArtBakeElevationDegrees = 90f;

        [Tooltip("The hull picture's order INSIDE the boat's sorting group (ADR 0059): 1 draws it above the " +
                 "hidden base hull renderer at 0 and under everything aboard; overlays take the orders above " +
                 "this. Against other boats and the scenery the whole boat sorts by where she lies.")]
        public int SortingOrder = 1;

        [Header("Rock grid (OPTIONAL — wave-coupled rock, drawn not faked)")]
        [Tooltip("Heading×frame rock sheet, element [heading·RockFrameCount + frame]. When COMPLETE " +
                 "(length == Facings.Length × RockFrameCount), BoatWaveMotion drives the visible rock BY " +
                 "FRAME from the wave phase under the hull (crest → frame 2, trough → 6) and the fake " +
                 "transform rock is retired for this hull. Empty = the static facings + the legacy " +
                 "transform rock, exactly as before.")]
        public Sprite[] RockGrid = System.Array.Empty<Sprite>();

        [Tooltip("Rock frames per heading in the grid (the DoryIsoRock sheet ships 8).")]
        [Min(1)] public int RockFrameCount = 8;

        [Header("Oar overlays (OPTIONAL — the independent baked oars)")]
        [Tooltip("Port-side oar sheet, element [heading·OarColumnCount + column]. Columns 0..7 = the row-" +
                 "stroke cycle, 8 = resting/shipped, 9 = trailing. Animated from the boat's REAL per-oar " +
                 "state (DoryOarLayer), never a free-running loop. Empty = no oars are drawn for this hull.")]
        public Sprite[] OarPort = System.Array.Empty<Sprite>();

        [Tooltip("Starboard-side oar sheet — same layout as OarPort.")]
        public Sprite[] OarStar = System.Array.Empty<Sprite>();

        [Tooltip("Oar columns per heading row (the DoryOar* sheets ship 10).")]
        [Min(1)] public int OarColumnCount = 10;

        [Tooltip("The baked PORT oar as a mesh fitting (ADR 0022 phase 7), for Variant = Mesh. The " +
                 "sprite sheets above are one cell per facing and a mesh hull turns continuously, so " +
                 "a mesh dory needs these or she rows with no oars. Produced by Hidden Harbours ▸ Dev " +
                 "▸ 3D Hulls ▸ Bake ALL hull fittings, which also wires this field. Ignored while " +
                 "Variant = Sprite — a dory may carry both, which is what makes the A/B comparison " +
                 "possible.")]
        public HiddenHarbours.Core.HullPropMeshDef OarPortMesh = null;

        [Tooltip("The baked STARBOARD oar as a mesh fitting — same terms as OarPortMesh. Both or " +
                 "neither: one oar is worse than none.")]
        public HiddenHarbours.Core.HullPropMeshDef OarStarMesh = null;

        [Tooltip("THE OAR SPLASH (owner ruling 2026-11-13): the droplets a rowing blade throws as it " +
                 "enters the water and the foam it leaves where it works. Drawn only on a hull whose " +
                 "oars are mesh fittings, only while they are being rowed. Feel dials — safe to tune; " +
                 "Enabled off rows dry.")]
        public OarSplashConfig OarSplash = OarSplashConfig.Default;

        [Tooltip("THE ROWING STATION: where the rower holds each oar (metres inboard of its oarlock), " +
                 "the thwart he sits on and the boards his feet brace against, in this hull's rig " +
                 "metres. Read only on a hull whose oars are mesh fittings: the mesh rower is solved " +
                 "onto these points every frame, hands on the handles. Enabled off = he plays his clip " +
                 "as authored.")]
        public RowingStationConfig Rowing = RowingStationConfig.Default;

        [Tooltip("THE OARS STOWED (owner ruling 2026-11-22): where a hull whose oars are mesh fittings lays " +
                 "them while her outboard drives her: out of the tholes, fore and aft on the thwarts, blades " +
                 "forward. Rowed, nothing here is read. Enabled off = shipped in the tholes under power, as before.")]
        public OarStowConfig OarStow = OarStowConfig.Default;

        [Header("Outboard motor (OPTIONAL — the hull's engine, drawn)")]
        [Tooltip("Motor LOWER sheet (leg + plate + skeg + prop), element [heading·MotorColumnCount + col]. " +
                 "Col 0 = full port, the middle col = dead ahead, the last = full starboard. When COMPLETE " +
                 "alongside MotorUpper, OutboardMotorLayer swivels the engine from the boat's REAL helm. Empty " +
                 "= this hull has no engine drawn (the dory and the fishing boat).")]
        public Sprite[] MotorLower = System.Array.Empty<Sprite>();

        [Tooltip("Motor UPPER sheet (clamp bracket + cowl) — same layout as MotorLower.")]
        public Sprite[] MotorUpper = System.Array.Empty<Sprite>();

        [Tooltip("Steer columns per heading row (every shipped motor sheet — skiff and punt alike — has 9).")]
        [Min(1)] public int MotorColumnCount = OutboardMotorMath.SteerColumns;

        [Tooltip("Steer authority at the sheet's extremes, in DEGREES either side of dead ahead. An ART FACT " +
                 "of the sheets bound above — NOT a feel knob (it never touches how the boat handles, only " +
                 "how far the drawn engine swings). The skiffs bake ±30 across their 9 columns = 7.5° steps; " +
                 "the punt bakes ±32 = 8° steps. Sensible range 5–45; 0 falls back to the layer's default.")]
        [Min(0f)] public float MotorMaxSteerDegrees = OutboardMotorMath.MaxSteerDegrees;

        [Tooltip("Which paint build of the outboard this hull carries — Work (graphite cowl, the console " +
                 "workboat), Sport (white cowl + teal flash, the sport skiff), or the punt's tiller engine as " +
                 "Basic (weathered grey/black starter) / Upgraded (domed cowl, gloss pan, red wrap stripe). " +
                 "Identity only: the sheets above are what actually get drawn.")]
        public OutboardMotorLayer.MotorVariant MotorVariant = OutboardMotorLayer.MotorVariant.Work;

        [Tooltip("How many engines hang on the transom: Single (one, on the centreline — the console workboat " +
                 "and the punt) or Twin (two at ±0.34 m, steering together off the one wheel — the SAME " +
                 "sheets blitted twice). Twin is the sport skiff's upgrade and needs no extra art; no other " +
                 "kit ships one.")]
        public OutboardMotorLayer.MotorFit MotorFit = OutboardMotorLayer.MotorFit.Single;

        [Tooltip("The baked OUTBOARD as a mesh fitting (ADR 0022 phase 7), for Variant = Mesh. One " +
                 "field whatever the fit: a Twin is this SAME def instantiated once per entry of its " +
                 "LateralMountsMeters (±0.34 m), so there is no second engine asset and no " +
                 "draw-the-far-one-first rule — a fitting parented to a mesh hull writes the same " +
                 "depth buffer. Produced by Hidden Harbours ▸ Dev ▸ 3D Hulls ▸ Bake ALL hull " +
                 "fittings, which also wires this field. Ignored while Variant = Sprite, so a hull " +
                 "may carry both this and the sheets above — which is what keeps the owner's V-key " +
                 "A/B covering the whole boat.")]
        public HiddenHarbours.Core.HullPropMeshDef MotorMesh = null;

        [Tooltip("BORROWED-FITTING SHIFT for MotorMesh, in boat-local metres (x = starboard, y = bow, " +
                 "z = up). ZERO — the default, and the right answer for every hull wearing HER OWN " +
                 "engine — because a fitting is baked in its hull's rig space with that rig's mount " +
                 "already injected, so it lands correctly with no shift at all.\n\n" +
                 "NON-ZERO says: this hull wears SOMEBODY ELSE'S engine, and this is how far to move it " +
                 "to hang it on her transom. The dory does, and only the dory: her purpose-built kicker " +
                 "(docs/art/rigs/doryMotorRig.js) is written but not yet baked, so she borrows the " +
                 "punt's basic outboard meanwhile. The whole fitting moves — pivot included — so the " +
                 "borrowed engine still swivels about its own clamp at every helm angle.\n\n" +
                 "⚠️ This goes back to ZERO the day the dory's own kicker is baked and wired. It is a " +
                 "fallback's fitting, not a nudge knob: it is not the place to correct a mis-baked " +
                 "engine, and it must never be used to fix a fitting on the boat it belongs to.")]
        public Vector3 MotorMeshFitmentOffsetMeters = Vector3.zero;

        [Tooltip("The baked MOTOR FIT as a mesh fitting: what a hull gains with her engine besides the " +
                 "engine itself (the dory's stern bench and transom motor board). Drawn only while the " +
                 "engine is fitted, so the plain hull stays plain. Null for every hull whose body " +
                 "already carries her helm. Produced and wired by the fitting bake.")]
        public HiddenHarbours.Core.HullPropMeshDef MotorFitMesh = null;

        [Tooltip("THE TILLER STATION: where the skipper sits, braces and holds the tiller on a hull " +
                 "steered by a tiller outboard with no helm console. Read only while the engine is " +
                 "fitted (a dory that has bought her motor); the same hull rowed keeps her rowing " +
                 "station. Enabled off = the pilot stance below decides, as before.")]
        public TillerStationConfig Tiller = TillerStationConfig.Default;

        [Tooltip("The baked HELM BAR as a mesh fitting: the part of the helm the rider turns (a " +
                 "jetski's handlebars), left out of the hull body so it can turn with the helm. Null " +
                 "for every hull whose wheel is part of her body mesh. Produced and wired by the " +
                 "fitting bake.")]
        public HiddenHarbours.Core.HullPropMeshDef HelmBarMesh = null;

        [Tooltip("The sail that is DRAWN and moves on this hull (boom, cloth, sheet, tiller extension), and " +
                 "how she heels under it. Null for every hull with no drawn sail. A hull with one is steered " +
                 "from her Tiller seat, which then states the STARBOARD side deck.")]
        public SailRigDef SailRig = null;

        [Header("Motor rock coupling (the motor cells are baked LEVEL — these lean them onto the wave)")]
        [Tooltip("Degrees of lean at the peak of the ROLL (the art rigs' rollA). Console 3.4 (heavier hull, " +
                 "stiffer), Sport 3.8 (light glass hull, livelier), Punt 4.2 (beamier than the dory, so a " +
                 "stiffer roll than her); the dory reference is 5. This poses the LEVEL-baked engine onto the " +
                 "hull's rock — it is NOT the hull's own rock, which is baked into its frames. Do not " +
                 "double-rock.")]
        public float MotorRockRollDegrees = 3.4f;

        [Tooltip("Degrees of bow-up/bow-down tip at the peak of the PITCH — the art rigs' pitchA, read straight " +
                 "off them: console 1.9, sport 2.2, punt 2.4 (the dory reference is 3.0). This is a ROTATION, " +
                 "in degrees, exactly as the rig states it. How much SCREEN travel it causes at the engine is " +
                 "not a number anyone tunes: MountedRockPoseMath works it out from MotorMountLocalMeters and " +
                 "ArtBakeElevationDegrees, because a pitch at a mount 3.5 m aft reads very differently from one " +
                 "amidships, and differently again at each heading. (This field replaced a screen-metres fudge " +
                 "that was a flat rescale of the dory's hand-tuned 0.02 m — it ignored the outboard's lever arm " +
                 "entirely, came out ~8× short AND wrong-signed, and so LIFTED the engine on the wave the hull " +
                 "was dropping it into. That is the 'motor bounces independently' bug.)")]
        public float MotorRockPitchDegrees = 1.9f;

        [Tooltip("Baked HEAVE amplitude in pixels (the rigs' heaveA). Console 1.3, Sport 1.5, Punt 1.5.")]
        public float MotorRockHeavePixels = 1.3f;

        [Tooltip("Where the engine's clamp actually hangs, in boat-local METRES (x = starboard, y = bow, " +
                 "z = up) — the rigs' MOUNT, read at the point that rig's motorMount() projects. Skiffs " +
                 "(0, −3.53, 0.72); punt (0, −2.63, 0.56); DORY (0, −2.35, 0.80), off her own transom " +
                 "MOTOR BOARD (doryIsoRig MOUNT = TR.y − 2·BOARD.t, TR.zTop + BOARD.rise, projected at " +
                 "y − 0.01). NOT a nudge knob: it is the lever arm the whole rock pose turns on. Moving " +
                 "it moves where the pose thinks the engine is, not where the engine is drawn.\n\n" +
                 "⚠️ The skiff triple is this field's INITIALISER, which is why 12 of 14 visuals carry it " +
                 "whether or not they hang an engine there. Before reading it as an authored fact, check " +
                 "that hull's rig — the dory's was the skiffs' until her outboard landed, and hers is " +
                 "1.18 m further forward and 0.08 m higher.")]
        public Vector3 MotorMountLocalMeters = new Vector3(0f, -3.53f, 0.72f);

        [Header("Pilot (which stance the figure at the helm shows)")]
        [Tooltip("How a character PILOTING this hull stands: hands on a wheel/tiller (Helm) or pulling " +
                 "oars (Oars). Leave on Auto — the default — and it is read off this same asset's " +
                 "overlays: a hull that wears oar sheets or oar fittings is ROWED, everything else is " +
                 "steered. Set it explicitly only where Auto reads wrong (a sculled hull, a hull whose " +
                 "oars are decor). Never decided in code — that is rule 2.")]
        public PilotStanceChoice PilotStance = PilotStanceChoice.Auto;

        [Tooltip("Which way a ROWER faces on this hull, as a deck bearing in degrees (0 = the bow, 180 = " +
                 "the stern). Read only when the pilot stance resolves to Oars. A dory is pulled from the " +
                 "after thwart facing aft (her rig: the tholes are abaft the thwart), so the default is " +
                 "180: he reaches toward the stern at the catch and leans back on the drive. A steered " +
                 "helm always faces the bow.")]
        public float OarsPilotDeckBearingDegrees = DefaultOarsPilotDeckBearingDegrees;

        [Tooltip("Calibrated seated skin clip at this helm. Empty keeps the standing pilot. " +
                 "Imported with the seat's floor origin from the hull's source walk.")]
        public string SeatedHelmState = "";

        [Tooltip("Ground/floor origin of the seated figure in unchanged hull rig metres. " +
                 "This is not the cushion point and does not replace the standing helm anchor.")]
        public Vector3 SeatedHelmFloorOrigin;

        [Tooltip("The helm stands in an enclosed room baked forward by the shell diagonal. " +
                 "Draw the pilot in that depth plane only while the cutaway is open.")]
        public bool HelmUsesRoomDepth;

        [Tooltip("Use the cutaway room depth when walking inside this hull.")]
        public bool WalkUsesRoomDepth;

        [Tooltip("Sleep pose calibration for walked cabins with measured mattresses and pillows.")]
        public HiddenHarbours.Core.CharacterOffDeckMountsDef BunkMounts;

        [Header("Interior (ADR 0038 — the cabin, if she has been measured)")]
        [Tooltip("This hull's imported BoatInteriorDef, or none. Wired here for the same reason " +
                 "HullMesh is: the hull poses her and Art draws her, so the LINK belongs on the asset " +
                 "both already share rather than in a lookup somebody has to keep in step.\n\n" +
                 "Absence is DATA. Most of the fleet has never been measured, and a hull with no " +
                 "interior simply has no inside to enter — never an error. A hull the intake ledger " +
                 "REFUSED must also carry none: that IS an error, and it is caught upstream at the " +
                 "builder rather than here.")]
        public HiddenHarbours.Core.BoatInteriorDef Interior = null;

        [Tooltip("Cabin-light switches this boat names for herself. EMPTY (every shipped boat) = the rule: " +
                 "one at her helm, and one by her entry door when the helm is further from it than " +
                 "GameConfig.CabinLightSwitchDoorDistanceMetres. Any entry here replaces the rule " +
                 "outright: list every switch she should have.")]
        public CabinLightSwitchPlacement[] CabinLightSwitches = System.Array.Empty<CabinLightSwitchPlacement>();

        // ⚠ THE PIXELS ARE DELIBERATELY NOT ON THIS ASSET. A hard Sprite[] here would drag every page
        // of a hull's cabin into memory the moment SHE loads — 12.3 MB per lobster-class hull, 281 for
        // the tanker, 340 for the packet — whether or not anyone ever goes below, and today nobody can.
        // They live in a BoatInteriorCellsDef under Resources, keyed off the def id above, loaded at the
        // door's cue start. Unity cannot pull an asset nothing references, so resident-while-shut is
        // structurally zero rather than merely small.

        // ---- the all-or-nothing gates (pure; EditMode-testable without a scene) --------------------

        /// <summary>
        /// <b>True when this hull has an inside at all</b> — a def with at least one usable level.
        ///
        /// <para>Says nothing about the PIXELS, deliberately: they are not referenced from here (see the
        /// Interior header), so asking this must not be what pulls them in. Whether a hull's cells are
        /// whole is <see cref="BoatInteriorCellsDef.IsUsableFor"/>'s question, asked once, at the moment
        /// somebody opens the door.</para>
        /// </summary>
        public bool HasInterior() => Interior != null && Interior.HasInterior();

        /// <summary>
        /// <b>The stance a character piloting this hull shows</b> — the def's own answer to "wheel or
        /// oars?", so no consumer has to know one hull from another (rule 2).
        ///
        /// <para><see cref="PilotStanceChoice.Auto"/> resolves off the overlays THIS asset already
        /// carries: a hull wired with oar sheets (<see cref="HasOarSheets"/>) or oar fittings
        /// (<see cref="HasOarMeshes"/>) is pulled, and everything else is steered. That is a read of
        /// authored data, not a rule in code, and it is why adding a pilot cost no edit to any of the
        /// fourteen shipped visual assets — the oars were already the fact that distinguishes them.</para>
        ///
        /// <para>Pure and total: every asset answers, and <see cref="PilotStanceChoice.None"/> answers
        /// <see cref="HiddenHarbours.Core.CharacterStance.Free"/> — an unfigured helm, drawn as an
        /// ordinary standing body.</para>
        /// </summary>
        /// <summary>The deck bearing of a steered pilot: the bow. A helm station faces forward.</summary>
        public const float HelmPilotDeckBearingDegrees = 0f;

        /// <summary>The default rower's bearing: the stern (see <see cref="OarsPilotDeckBearingDegrees"/>).</summary>
        public const float DefaultOarsPilotDeckBearingDegrees = 180f;

        /// <summary>
        /// <b>Which way the figure piloting this hull faces</b>, as a deck bearing (0 = the bow): the
        /// def's own <see cref="OarsPilotDeckBearingDegrees"/> when its pilot rows, and the bow at a helm.
        /// Like <see cref="PilotStanceFor"/>, the answer is the asset's, never a rule in a consumer.
        /// </summary>
        public float PilotDeckBearingDegrees() =>
            PilotStanceFor() == HiddenHarbours.Core.CharacterStance.Oars
                ? OarsPilotDeckBearingDegrees
                : HelmPilotDeckBearingDegrees;

        /// <summary>
        /// True when the pilot of a hull drawn through this visual with <paramref name="propulsion"/>
        /// sits at a TILLER: the station is enabled and the hull is driven by her engine, or by a drawn sail. The dory and
        /// the dory with her motor share this visual; only the second is steered from the stern bench.
        /// </summary>
        public bool SeatsAtTiller(PropulsionType propulsion) =>
            Tiller.Enabled && (propulsion == PropulsionType.Engine ||
                               (propulsion == PropulsionType.Sail && SailRig != null));

        /// <summary>
        /// The pilot's stance for a hull drawn through this visual with <paramref name="propulsion"/>:
        /// a helm (the tiller) when <see cref="SeatsAtTiller"/>, otherwise <see cref="PilotStanceFor()"/>.
        /// </summary>
        public HiddenHarbours.Core.CharacterStance PilotStanceFor(PropulsionType propulsion) =>
            SeatsAtTiller(propulsion) ? HiddenHarbours.Core.CharacterStance.Helm : PilotStanceFor();

        /// <summary>
        /// The pilot's deck bearing for a hull drawn through this visual with <paramref name="propulsion"/>:
        /// the tiller station's own facing when <see cref="SeatsAtTiller"/>, otherwise
        /// <see cref="PilotDeckBearingDegrees()"/>.
        /// </summary>
        public float PilotDeckBearingDegrees(PropulsionType propulsion) =>
            SeatsAtTiller(propulsion) ? Tiller.FacingDeckBearingDegrees : PilotDeckBearingDegrees();

        public HiddenHarbours.Core.CharacterStance PilotStanceFor() => PilotStance switch
        {
            PilotStanceChoice.Helm => HiddenHarbours.Core.CharacterStance.Helm,
            PilotStanceChoice.Oars => HiddenHarbours.Core.CharacterStance.Oars,
            PilotStanceChoice.None => HiddenHarbours.Core.CharacterStance.Free,
            _ => (HasOarSheets() || HasOarMeshes())
                    ? HiddenHarbours.Core.CharacterStance.Oars
                    : HiddenHarbours.Core.CharacterStance.Helm,
        };

        /// <summary>How many hull headings this skin is drawn for (the compass size). 0 = no compass.</summary>
        public int HeadingCount => Facings != null ? Facings.Length : 0;

        /// <summary>
        /// True when <see cref="Facings"/> is a COMPLETE compass (non-empty, every slot assigned) — the
        /// gate every consumer renders the directional hull behind. False means "this hull has no skin":
        /// the plain rotating <see cref="BoatHullDef.Sprite"/> stands, untouched.
        /// </summary>
        public bool HasFullCompass() => IsComplete(Facings);

        /// <summary>
        /// True when a full heading×frame rock grid is wired (length == compass × <see cref="RockFrameCount"/>).
        /// Requires a full compass — a rock grid without headings to index is meaningless.
        /// </summary>
        public bool HasRockGrid() =>
            HasFullCompass() && RockFrameCount > 0 &&
            IsComplete(RockGrid) && RockGrid.Length == HeadingCount * RockFrameCount;

        /// <summary>
        /// True when this visual carries a USABLE baked mesh-hull def (ADR 0022 phase 4) — the gate
        /// the skinner's mesh branch sits behind, whatever <see cref="Variant"/> says. All-or-nothing
        /// like every other block: an incomplete def never half-ships, the sprite compass (or the
        /// plain hull) stands instead.
        /// </summary>
        public bool HasHullMesh() => HullMesh != null && HullMesh.IsUsable();

        /// <summary>
        /// <b>Where the sea stands on this hull when she floats at rest</b> — metres above the art's
        /// own origin (owner playtest 2026-08-07). The ONE place the mesh/sprite precedence is
        /// decided, so the datum can never disagree with the hull actually drawn.
        ///
        /// <para><b>The rule is the SKINNER's rule, deliberately:</b> a usable
        /// <see cref="HullMesh"/> wins, exactly as <see cref="HasHullMesh"/> gates the skinner's mesh
        /// branch. A visual that carries both a compass and a mesh (the lobster boat does, for the
        /// dev A/B) therefore reports the waterline of the hull the player is looking at, not of the
        /// one she could have been wearing. Resolving it any other way would put the sink on a
        /// different hull from the picture — the class of defect that costs a playtest to find.</para>
        ///
        /// <para>Composed with <see cref="ArtBakeElevationDegrees"/> (or the mesh def's own
        /// <c>ElevationDeg</c>) by <see cref="HullSettleMath"/>: the datum says how high the water
        /// stands, the elevation says how that height projects onto the screen, and neither alone is
        /// enough to place her.</para>
        /// </summary>
        public float ResolveDesignWaterlineMeters() =>
            HasHullMesh() ? Mathf.Max(0f, HullMesh.RestingDraftMeters)
                          : Mathf.Max(0f, DesignWaterlineMeters);

        /// <summary>The bake elevation that goes with <see cref="ResolveDesignWaterlineMeters"/> —
        /// the mesh def's measured <c>ElevationDeg</c> for a mesh hull, this asset's own
        /// <see cref="ArtBakeElevationDegrees"/> for a sprite. Resolved together and beside each
        /// other so the pair can never be taken from two different hulls.</summary>
        public float ResolveWaterlineElevationDegrees() =>
            HasHullMesh() ? HullMesh.ElevationDeg : ArtBakeElevationDegrees;

        /// <summary>
        /// True when BOTH oar sheets give their full heading×column set. Both-or-neither: one oar drawn
        /// and one missing is worse than a rowboat with no oars drawn, and a partial sheet would index a
        /// stale cell.
        /// </summary>
        public bool HasOarSheets()
        {
            if (!HasFullCompass() || OarColumnCount <= 0) return false;
            int expected = HeadingCount * OarColumnCount;
            return IsComplete(OarPort) && OarPort.Length == expected &&
                   IsComplete(OarStar) && OarStar.Length == expected;
        }

        /// <summary>
        /// True when BOTH oars are wired as USABLE mesh fittings (ADR 0022 phase 7) — the gate the
        /// skinner's mesh branch hangs the oars behind. Both-or-neither for the same reason the sheets
        /// are: a rowboat showing one oar reads as a bug, and a rowboat showing none is the regression
        /// that held five hulls on the sprite compass through the whole of phase 6.
        ///
        /// <para>Deliberately independent of <see cref="HasFullCompass"/>: a fitting is posed by
        /// rotation, not indexed by facing, so a mesh-only hull can wear one.</para>
        /// </summary>
        public bool HasOarMeshes() =>
            OarPortMesh != null && OarPortMesh.IsUsable() &&
            OarStarMesh != null && OarStarMesh.IsUsable();

        /// <summary>
        /// True when this visual's OUTBOARD is wired as a usable mesh fitting (ADR 0022 phase 7) —
        /// the gate the skinner's mesh branch bolts the engine behind, and the condition that lifted
        /// the punt's and both skiffs' phase-6 block.
        ///
        /// <para>Deliberately independent of <see cref="HasFullCompass"/> and of
        /// <see cref="MotorFit"/>: a fitting is posed by rotation rather than indexed by facing, and
        /// the twin is the same def instantiated twice
        /// (<see cref="HiddenHarbours.Core.HullPropMeshDef.MountsForFit"/>),
        /// so one usable def is the whole requirement either way.</para>
        /// </summary>
        public bool HasMotorMesh() => MotorMesh != null && MotorMesh.IsUsable();

        /// <summary>True when she wears a usable helm bar fitting (see <see cref="HelmBarMesh"/>).</summary>
        public bool HasHelmBarMesh() => HelmBarMesh != null && HelmBarMesh.IsUsable();

        /// <summary>
        /// True when BOTH motor sheets give their full heading×column grid — the gate
        /// <see cref="BoatHullSkinner"/> hangs the outboard behind. Both-or-neither: a leg with no cowl (or
        /// a cowl with no leg) is a broken engine, and a partial sheet would index a stale cell. Requires a
        /// full compass, since the motor picks the hull's heading row.
        /// </summary>
        public bool HasMotor()
        {
            if (!HasFullCompass() || MotorColumnCount <= 0) return false;
            int expected = HeadingCount * MotorColumnCount;
            return IsComplete(MotorLower) && MotorLower.Length == expected &&
                   IsComplete(MotorUpper) && MotorUpper.Length == expected;
        }

        /// <summary>
        /// <b>Oars and an outboard are mutually exclusive</b>, and this is the assertion that says so out
        /// loud. The two overlays' sorting bands OVERLAP by construction: the oars take hull+1 (port) and
        /// hull+2 (starboard), while the motor's lower layer takes hull+1/+2 whenever it draws OVER the hull
        /// (<see cref="OutboardMotorMath.SortingOrder"/>). A hull wearing both would have its port oar and its
        /// engine leg fighting for the same order — a z-flicker that changes with heading.
        ///
        /// <para>Re-basing a band would be the fix if a hull ever genuinely needed both (an auxiliary
        /// outboard on a rowing hull). Nothing does: rowing hulls row, powered hulls have engines. So this
        /// stays a checked invariant (the content validator asserts it across every authored visual) rather
        /// than a band rebase bought on speculation.</para>
        /// </summary>
        public bool HasConflictingOverlays() => HasOarSheets() && HasMotor();

        private static bool IsComplete(Sprite[] set)
        {
            if (set == null || set.Length == 0) return false;
            for (int i = 0; i < set.Length; i++)
                if (set[i] == null) return false;
            return true;
        }

        /// <summary>
        /// Build a throwaway skin binding in memory from a bare facing compass — the adapter for callers
        /// that already carry their own facings as data and have no asset to point at (the ambient fleet's
        /// <c>AmbientFleetDef.HullFacings</c>). Lets those call sites share the
        /// ONE <see cref="BoatHullSkinner"/> install path instead of re-implementing the rig. No rock grid,
        /// no oars — exactly what those callers rendered before.
        /// </summary>
        public static BoatVisualDef CreateRuntime(Sprite[] facings, int sortingOrder = 1,
                                                  float zeroHeadingDegrees = 0f)
        {
            var def = CreateInstance<BoatVisualDef>();
            def.Id = "visual.runtime";
            def.Facings = facings ?? System.Array.Empty<Sprite>();
            def.SortingOrder = sortingOrder;
            def.ZeroHeadingDegrees = zeroHeadingDegrees;
            def.RockGrid = System.Array.Empty<Sprite>();
            def.OarPort = System.Array.Empty<Sprite>();
            def.OarStar = System.Array.Empty<Sprite>();
            def.MotorLower = System.Array.Empty<Sprite>();
            def.MotorUpper = System.Array.Empty<Sprite>();
            return def;
        }

        /// <summary>
        /// Build a throwaway skin binding from ANOTHER visual's compass — the DECOR-TIER reduction of a
        /// shipped hull asset. Takes the four facts that make a facing compass READ CORRECTLY (the sprites,
        /// the zero heading, the sheet's handedness, the bake elevation) and leaves every overlay block
        /// empty, so a caller that wants a hull's PICTURE does not also inherit her rock grid, her oars and
        /// her outboard.
        ///
        /// <para><b>Why this exists rather than a bare <c>Sprite[]</c>.</b> The two ART FACTS must travel
        /// WITH the sprites or the compass ships mirrored. Every iso kit in this repo is baked
        /// counter-clockwise and labelled clockwise (<c>BoatVisualLibraryBuilder.IsoSheetsAreCounterClockwise</c>),
        /// while the bare-array overload above defaults to clockwise/plan-view — correct for the hand-drawn
        /// compass it was written for, wrong for every sheet that has replaced it. The failure is SILENT at
        /// north and south (drawn-minus-true is −2·heading, zero at N/S) and a full 180° at east and west,
        /// which is exactly how it hid the first time. Copying the facts off the source asset keeps ONE
        /// place where each is authored.</para>
        ///
        /// <para>The copy is deliberately a SPRITE — <see cref="Variant"/> stays at its default and
        /// <see cref="HullMesh"/> stays null. A decor caller has no per-hull paint scheme to hand a mesh,
        /// and the tint it does carry is a sprite-renderer colour (<c>BoatHullSkinner</c> writes
        /// <c>options.Tint</c> onto the SpriteRenderer and nowhere else). See
        /// <c>AmbientFleetDef.HullVisual</c> for the mesh path this defers.</para>
        /// </summary>
        public static BoatVisualDef CreateRuntimeFrom(BoatVisualDef source, int sortingOrder = 1)
        {
            if (source == null) return CreateRuntime(System.Array.Empty<Sprite>(), sortingOrder);

            var def = CreateRuntime(source.Facings, sortingOrder, source.ZeroHeadingDegrees);
            def.Id = "visual.runtime_from." + source.Id;
            def.FacingsAreCounterClockwise = source.FacingsAreCounterClockwise;
            def.ArtBakeElevationDegrees = source.ArtBakeElevationDegrees;
            return def;
        }
    }
}

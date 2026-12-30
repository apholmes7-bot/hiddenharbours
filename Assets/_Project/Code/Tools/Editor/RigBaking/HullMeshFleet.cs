using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// One hull the mesh baker knows how to bake, and what to wire it to afterwards.
    ///
    /// <para>Deliberately thin, for the same reason <see cref="RigEntry"/> is: cell size, pivot,
    /// px/metre, elevation, the azimuth convention and the rock amplitudes are all read FROM THE RIG
    /// at bake time (ADR 0021 §4). Nothing here restates a fact the rig already owns — this table
    /// says only which rigs are hulls, where their output goes, and whether a baked sheet exists to
    /// keep alongside the mesh.</para>
    /// </summary>
    public readonly struct FleetHull
    {
        /// <summary>Stable catalog key, used by menu items, tests and log lines.</summary>
        public readonly string Key;

        /// <summary>Path relative to the repo root, e.g. "docs/art/rigs/doryIsoRig.js".</summary>
        public readonly string ScriptPath;

        /// <summary>The global the rig's IIFE installs, e.g. "DoryIso".</summary>
        public readonly string GlobalName;

        /// <summary>Where the <c>HullMeshDef</c> asset lives.</summary>
        public readonly string MeshAssetPath;

        /// <summary>The def's id — <c>hullmesh.snake_case</c>, append-only and stable (rule 2).</summary>
        public readonly string MeshId;

        /// <summary>
        /// The <c>BoatVisualDef</c> assets this rig's mesh belongs to. Usually one, but a rig can
        /// dress more than one boat: the punt hull serves both her basic and upgraded engine, and the
        /// sport skiff serves both the single and the twin outboard. One mesh, several visuals — the
        /// hull is the same hull.
        /// </summary>
        public readonly string[] VisualAssetPaths;

        /// <summary>
        /// The visual ids, positionally matched to <see cref="VisualAssetPaths"/>. Only consulted
        /// when a visual has to be CREATED (see <see cref="HasBakedSheet"/>); an existing visual
        /// keeps the id it already has, because ids are append-only and stable.
        /// </summary>
        public readonly string[] VisualIds;

        /// <summary>
        /// True when this hull also has baked 32-facing sprite art committed under
        /// <c>Assets/_Project/Art/Boats/</c>.
        ///
        /// <para><b>It decides which of two very different things the bake does.</b> With a sheet,
        /// the visual already exists and the bake only WIRES it — flipping the variant to Mesh while
        /// leaving the sprite compass populated, which is what makes the owner's V-key A/B possible
        /// at the helm. Without one, the mesh IS the whole picture, so the bake CREATES a mesh-only
        /// visual with an empty <c>Facings</c> array; that is what makes
        /// <c>BoatVisualDef.HasFullCompass</c> report false, so the V key says "this hull has only
        /// one look" instead of offering half an A/B that does not exist, and sprite-only overlays
        /// (oars, outboards) refuse to bind rather than draw wrongly.</para>
        /// </summary>
        public readonly bool HasBakedSheet;

        /// <summary>Human-readable, for log lines and the owner-facing report. Never parsed.</summary>
        public readonly string Label;

        /// <summary>
        /// Non-null when this hull's mesh is baked and wired but the visual must STAY on the sprite
        /// variant, with the reason. Null means the bake flips her.
        ///
        /// <para><b>Why a hull can be mesh-ready and not mesh.</b> Some hulls wear sprite overlays —
        /// the dory's oars, the outboards on the punt and the two skiffs — and those are baked PER
        /// FACING CELL. A mesh hull rotates continuously, so there is no cell to look up and
        /// <c>BoatHullSkinner.ApplyMesh</c> drops them (deliberately, with a warning). Flipping these
        /// hulls would therefore mean a dory that cannot row, which is a visible regression and not a
        /// trade worth making for a smoother hull.</para>
        ///
        /// <para>The mesh is still baked and still wired into <c>HullMesh</c>, because the wiring is
        /// inert while the variant is Sprite (<c>ShouldPresentMesh</c> gates on the variant alone) and
        /// it makes the eventual flip a one-field change once the overlays have meshes of their own.
        /// PROVEN, not assumed: <c>PilotableFleetPlayTests</c> caught this the moment the flip went in
        /// — four failures, "the dory has her oars: expected not null, but was null".</para>
        /// </summary>
        public readonly string OverlayBlockedReason;

        /// <summary>
        /// Non-null when this hull is ONE OF SEVERAL out of a generator rig, naming which one. Null
        /// — the case for every hull baked before 2026-08-13 — means the rig's static <c>F</c> array,
        /// and the extractor takes the code path it always has.
        ///
        /// <para>See <see cref="RigHullExtraction"/> for why this is a separate type from the
        /// fitting's <see cref="RigPropExtraction"/> rather than a reuse of it.</para>
        /// </summary>
        public readonly RigHullExtraction Extraction;
        public readonly bool AllowSearchlight;
        /// <summary>The walk gives the actual roof lamp and cabin positions. The rig draws the lamp body.</summary>
        public readonly bool HasRigLamps;

        public bool FlipsToMesh => OverlayBlockedReason == null;

        /// <summary>True when this entry names one variant of a rig that generates several — so
        /// several entries in this table legitimately share one <see cref="ScriptPath"/>.</summary>
        public bool IsVariant => Extraction != null && Extraction.IsVariant;

        public FleetHull(string key, string scriptPath, string globalName, string meshAssetPath,
                         string meshId, string[] visualAssetPaths, string[] visualIds,
                         bool hasBakedSheet, string label, string overlayBlockedReason = null,
                         RigHullExtraction extraction = null, bool allowSearchlight = true, bool hasRigLamps = false)
        {
            Extraction = extraction;
            AllowSearchlight = allowSearchlight;
            HasRigLamps = hasRigLamps;
            Key = key;
            ScriptPath = scriptPath;
            GlobalName = globalName;
            MeshAssetPath = meshAssetPath;
            MeshId = meshId;
            VisualAssetPaths = visualAssetPaths;
            VisualIds = visualIds;
            HasBakedSheet = hasBakedSheet;
            Label = label;
            OverlayBlockedReason = overlayBlockedReason;
        }
    }

    /// <summary>
    /// <b>Every boat hull in the game, as mesh (ADR 0022 phase 6).</b>
    ///
    /// <para>Phases 4 and 5 each hand-wrote a menu item for one hull, which was right while the
    /// question was still "does this work at all". Phase 5 answered it — the side dragger needed
    /// <b>zero</b> changes to the baker, the shader or the seam — and the owner's ruling on the
    /// lobster A/B was "much better as a mesh, all boats will need to be a mesh". Eleven hand-written
    /// menu items is not a fleet; a table is. So the per-hull code became per-hull DATA, and the two
    /// existing menu items now look themselves up in here rather than restating their own paths.</para>
    ///
    /// <para><b>THREE families now, and each is a different kind of entry.</b> Six hulls were already
    /// in the game drawn from baked 32-facing sprite sheets; for them the bake is a conversion and
    /// they keep their compass so the owner can toggle. Five had never been in Unity at all — the
    /// upper fleet the ADR was written for, where a sheet set was never an option (the tanker's would
    /// be measured in gigabytes) — and for them the mesh is the first and only picture. The
    /// eighteenth-of-a-file family arrived with ADR 0022 phase 8: <c>lobsterBoatVariantsIsoRig.js</c>
    /// builds EIGHTEEN boats from one source, so those rows carry a
    /// <see cref="FleetHull.Extraction"/> naming which one they mean. See
    /// <see cref="LobsterVariantFleet"/>, which owns their list and their names.</para>
    ///
    /// <para>⚠️ <b>Importing art is not a licence to wire content</b> (rule 8, and the phrasing
    /// <see cref="RigCatalog"/> already uses). This table bakes ART. The upper fleet's gameplay
    /// numbers — mass, thrust, hold, seakeeping — live in hand-authored <c>BoatHullDef</c> assets
    /// exactly as the side dragger's do, so re-running a bake can never stomp a tuning pass, and
    /// nothing in here makes a boat purchasable.</para>
    /// </summary>
    public static class HullMeshFleet
    {
        const string Rigs = "docs/art/rigs";
        const string Meshes = "Assets/_Project/Data/Boats/HullMeshes";
        const string Visuals = "Assets/_Project/Data/Boats/Visuals";

        /// <summary>
        /// ⚠️ <b>NOTHING IS BLOCKED ANY MORE (ADR 0022 phase 7 complete).</b> This constant is gone,
        /// and the field it fed (<see cref="FleetHull.OverlayBlockedReason"/>) is now null on every
        /// hull in the table.
        ///
        /// <para>The block existed because a hull's sprite overlays are baked one cell per facing and
        /// a mesh hull turns continuously, so <c>BoatHullSkinner.ApplyMesh</c> dropped them — flipping
        /// those hulls would have shipped a dory that cannot row and four skiffs with no engines.
        /// Phase 7 removed the cause rather than the symptom: the dory's oars became
        /// <c>HullPropMeshDef</c>s (#285), and this change did the same for both outboard rigs
        /// (<c>puntIsoRig</c>'s own tiller engine, <c>skiffMotorRig</c>'s remote-steer four-stroke,
        /// two paint builds each). Every one is posed at runtime through <c>IHullPropRenderer</c> from
        /// the SAME state machine its sprite twin used, and adjudicated in pixels against the rig's
        /// own renderer.</para>
        ///
        /// <para>The field stays on <see cref="FleetHull"/> deliberately: it is how the next hull that
        /// arrives wearing something unbaked declares itself, instead of being flipped and losing it
        /// silently. The coverage test still enforces the pairing in both directions.</para>
        /// </summary>
        static FleetHull Sheeted(string key, string rig, string global, string name, string snake,
                                 string label, string overlayBlocked, params string[] visualAssets) =>
            new FleetHull(key, $"{Rigs}/{rig}", global, $"{Meshes}/{name}HullMesh.asset",
                          $"hullmesh.{snake}", visualAssets.Select(v => $"{Visuals}/{v}.asset").ToArray(),
                          Array.Empty<string>(), hasBakedSheet: true, label, overlayBlocked);

        static FleetHull MeshOnly(string key, string rig, string global, string name, string snake,
                                  string label) =>
            new FleetHull(key, $"{Rigs}/{rig}", global, $"{Meshes}/{name}HullMesh.asset",
                          $"hullmesh.{snake}", new[] { $"{Visuals}/{name}.asset" },
                          new[] { $"visual.{snake}" }, hasBakedSheet: false, label);

        /// <summary>
        /// One cell of a GENERATOR rig — mesh-only like the upper fleet, plus the one thing that
        /// makes it a different kind of entry: a <see cref="RigHullExtraction"/> naming WHICH hull
        /// this row means out of the several the file builds.
        ///
        /// <para>Every name comes off <see cref="LobsterVariant"/> rather than being spelled here,
        /// because eighteen rows are exactly the number where one hand-typed mismatch between a mesh
        /// path and a visual id survives review.</para>
        /// </summary>
        static FleetHull Variant(LobsterVariant v) =>
            new FleetHull(v.Key, v.ScriptPath, LobsterVariantFleet.GlobalName,
                          $"{Meshes}/{v.AssetName}HullMesh.asset", v.MeshId,
                          new[] { $"{Visuals}/{v.AssetName}.asset" }, new[] { v.VisualId },
                          hasBakedSheet: false, v.Label, overlayBlockedReason: null,
                          extraction: v.Extraction, hasRigLamps: v.Redrawn);

        /// <summary>One build of the zodiac generator. Same shape as <see cref="Variant"/> — every
        /// name comes off <see cref="ZodiacBuild"/> rather than being spelled here.</summary>
        static FleetHull Variant(ZodiacBuild b) =>
            new FleetHull(b.Key, ZodiacFleet.ScriptPath, ZodiacFleet.GlobalName,
                          $"{Meshes}/{b.AssetName}HullMesh.asset", b.MeshId,
                          new[] { $"{Visuals}/{b.AssetName}.asset" }, new[] { b.VisualId },
                          hasBakedSheet: false, b.Label, overlayBlockedReason: null,
                          extraction: b.Extraction);

        /// <summary>One hull of the sport fisher registry. Her <see cref="SportFisherHull.Extraction"/>
        /// carries a <see cref="RigHullExtraction.HullScope"/> as well, which is the whole difference
        /// between a registry rig and a generator function.</summary>
        static FleetHull Variant(SportFisherHull h) =>
            new FleetHull(h.Key, SportFisherFleet.ScriptPath, SportFisherFleet.GlobalName,
                          $"{Meshes}/{h.AssetName}HullMesh.asset", h.MeshId,
                          new[] { $"{Visuals}/{h.AssetName}.asset" }, new[] { h.VisualId },
                          hasBakedSheet: false, h.Label, overlayBlockedReason: null,
                          extraction: h.Extraction);

        /// <summary>
        /// <b>The hulls whose rig file makes exactly one boat</b> — in size order, which is also
        /// roughly the order the owner meets them and the order the dev picker walks. Size order
        /// matters here for one practical reason: it is the order in which the mesh path gets HARDER
        /// (more faces, longer straight edges, larger flat panels), so a bake that starts failing
        /// tends to fail from the bottom of this list up.
        ///
        /// <para>Kept as a list of its own because it is the CONTROL SET: its first eleven were baked
        /// before generators existed, and <c>RigMeshVariantExtractionTests</c> proves the variant
        /// work left their path bit-for-bit alone by sweeping exactly this list. Three one-hull rigs
        /// have joined since, each in a dated block at the foot rather than interleaved by size — the
        /// reshaped sport skiff (2026-08-16) and the sail rig kit's two sloops (S1) — and that test
        /// names the eleven rather than counting the list, so a newcomer widens the sweep without
        /// joining the control.</para>
        ///
        /// <para>⚠️ Declared BEFORE <see cref="Hulls"/> on purpose — static field initialisers run in
        /// textual order, and <see cref="Hulls"/> reads this one.</para>
        /// </summary>
        public static readonly IReadOnlyList<FleetHull> OneHullPerRig = new[]
        {
            // ---- the six with baked sheets: a CONVERSION, and they keep their compass -----------
            // Each of these already renders in game from a 32-facing sheet. Wiring the mesh does not
            // retire the sheet: the sprite half stays populated on purpose, because that is the
            // owner's A/B (V at the helm) and it is the only way a regression in the mesh path is
            // visible by eye rather than by test.

            // UNBLOCKED by phase 7: her oars became meshes, so she is the first hull whose sprite
            // overlay crossed over rather than being dropped. The boat he starts in rows continuously.
            // Hull layout: her published scope owns her cell and her walk sidecar answers for her
            // deck. She stays a sheeted hull with her one visual, which both dory Defs wear: the
            // oars and the loaned outboard are fittings on that visual, which the layout neither
            // reads nor moves. The scope's default state is the rowing hull, as her mesh always was.
            new FleetHull("dory", $"{Rigs}/doryIsoRig.js", "DoryIso",
                $"{Meshes}/DoryIsoHullMesh.asset", "hullmesh.dory_iso",
                new[] { $"{Visuals}/DoryIso.asset" },
                Array.Empty<string>(), true, "dory (T0, ~4.3 m — the boat he starts in)",
                extraction: new RigHullExtraction { HullScope = "byId('dory_iso')" }),

            // ONE hull, TWO visuals: basic and upgraded differ by engine, not by planking — and the
            // engine is now a fitting per build (hullprop.punt_motor_basic / _upgraded), which is
            // what UNBLOCKED her. Her tiller outboard is her own rig's, not the skiffs' at another
            // size: own cell, own ±32°.
            Sheeted("punt", "puntIsoRig.js", "PuntIso", "PuntIso", "punt_iso",
                    "punt (T1, ~5.2 m — the golden master, and a real purchasable boat)",
                    null, "PuntIsoBasic", "PuntIsoUpgraded"),

            Sheeted("consoleSkiff", "consoleIsoRig.js", "ConsoleIso", "ConsoleIso", "console_iso",
                    "console skiff (~7.0 m, aluminium)", null, "ConsoleSkiff"),

            // Likewise one hull, two visuals: the twin differs by a second outboard — the SAME
            // fitting instantiated at ±0.34 m, so the twin needed no art and no bake of its own.
            // Hull layout (fleet art review, hull 3): her published scope owns her cell and her walk
            // sidecar answers for her deck. She stays a sheeted hull with her two visuals: the
            // outboards are fittings on those visuals, which the layout neither reads nor moves.
            new FleetHull("sportSkiff", $"{Rigs}/sportSkiffIsoRig.js", "SportSkiffIso",
                $"{Meshes}/SportSkiffIsoHullMesh.asset", "hullmesh.sport_skiff_iso",
                new[] { $"{Visuals}/SportSkiffSingle.asset", $"{Visuals}/SportSkiffTwin.asset" },
                Array.Empty<string>(), true, "sport skiff (~7.0 m, glass — single and twin)",
                extraction: new RigHullExtraction { HullScope = "byId('sport_skiff_iso')" }),

            // The biggest hull that wears NO sprite overlay, so she is the one sheeted boat phase 6
            // can actually flip — and therefore the owner's second A/B, after the lobster.
            // Hull layout: her published scope owns her cell and her walk sidecar answers for her deck
            // and rooms. She stays a sheeted hull. Every lamp stands on a fitting her rig draws.
            new FleetHull("capeIslander", $"{Rigs}/capeIslanderIsoRig.js", "CapeIslanderIso",
                $"{Meshes}/CapeIslanderIsoHullMesh.asset", "hullmesh.cape_islander_iso",
                new[] { $"{Visuals}/CapeIslanderIso.asset" },
                Array.Empty<string>(), true, "Cape Islander (T2, ~12.8 m — the hub workboat)",
                extraction: new RigHullExtraction { HullScope = "byId('cape_islander')" }, hasRigLamps: true),

            // Phase 4's hull: the first mesh end-to-end, and the one the owner A/B'd.
            Sheeted("lobsterBoat", "lobsterBoatIsoRig.js", "LobsterBoatIso", "LobsterBoatIso",
                    "lobster_boat_iso", "lobster boat (T3, ~12.0 m — the first mesh hull)",
                    null, "LobsterBoatIso"),

            // ---- mesh-only: no sheet, and none was ever possible ---------------------------------
            // These are the hulls ADR 0022 was written for. Sheet-equivalent sizes are reported by
            // the bake itself rather than asserted here — the ADR's own numbers were measured, and
            // repeating them in a comment is how a comment goes stale.

            // Phase 5's hull, and the one that motivated the ADR.
            // Hull layout (ADR 0048 batch 3, the third of the working ships): like the stern trawlers
            // below, her published scope owns her cell and her walk sidecar answers for her deck and rooms.
            new FleetHull("sideDragger", "docs/art/rigs/sideDraggerIsoRig.js", "SideDraggerIso",
                "Assets/_Project/Data/Boats/HullMeshes/SideDraggerIsoHullMesh.asset", "hullmesh.side_dragger_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/SideDraggerIso.asset" }, new[] { "visual.side_dragger_iso" },
                false, "side dragger (T4, 25 m — the first offshore hull)",
                extraction: new RigHullExtraction { HullScope = "byId('side_dragger')" }),

            // Hull layout (ADR 0048 batch 3, the first of the working ships): her published scope
            // owns her cell, and her walk sidecar answers for her deck and rooms.
            new FleetHull("sternTrawler", "docs/art/rigs/sternTrawlerIsoRig.js", "SternTrawlerIso",
                "Assets/_Project/Data/Boats/HullMeshes/SternTrawlerIsoHullMesh.asset", "hullmesh.stern_trawler_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/SternTrawlerIso.asset" }, new[] { "visual.stern_trawler_iso" },
                false, "stern trawler (T5, ~38 m — stern ramp, gantry, net drum)",
                extraction: new RigHullExtraction { HullScope = "byId('stern_trawler')" }),

            // A genuinely separate rig, not a variant flag on the first: the art director shipped two
            // files. Baked as two hulls because that is what they are on disk.
            // Hull layout (ADR 0048 batch 3, the second of the working ships): like the Mk1 above,
            // her published scope owns her cell and her walk sidecar answers for her deck and rooms.
            new FleetHull("sternTrawlerMk2", "docs/art/rigs/sternTrawlerMk2IsoRig.js", "SternTrawlerMk2Iso",
                "Assets/_Project/Data/Boats/HullMeshes/SternTrawlerMk2IsoHullMesh.asset", "hullmesh.stern_trawler_mk2_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/SternTrawlerMk2Iso.asset" }, new[] { "visual.stern_trawler_mk2_iso" },
                false, "stern trawler Mk2 (T5, ~38 m)",
                extraction: new RigHullExtraction { HullScope = "byId('stern_trawler_mk2')" }),

            MeshOnly("coastalPacket", "coastalPacketIsoRig.js", "CoastalPacketIso", "CoastalPacketIso",
                     "coastal_packet_iso", "coastal packet (T6, ~60 m — the first merchant hull)"),

            // ⚠️ SHE IS THE ODD ONE, AND DELIBERATELY SO: 16 px = 1 m, half the fleet standard,
            // because at 32 she would be ~3,500 px long and no sheet could hold her. The rig exposes
            // PX and the bake reads it into HullMeshDef.PxPerMetre like every other hull — the scale
            // is DATA, not a constant, which is exactly why this hull is the ADR's best argument.
            // If anything downstream assumed 32, she is the hull that finds it.
            MeshOnly("tanker", "tankerIsoRig.js", "TankerIso", "TankerIso", "tanker_iso",
                     "tanker (T7, ~110 m — the final hull, 16 px/m)"),

            // ---- the 2026-08-12 fleet pack's twelfth one-hull rig (baked 2026-08-16) -------------
            // A SECOND 7 m sport skiff, not a replacement: the committed hullmesh.sport_skiff_iso
            // keeps her id, her mesh and her two visuals untouched (owner's ruling, 2026-08-13).
            // Her own sidecar's _supersedes block is the reason there are two — the v2 moved the
            // cockpit sole from 0.28 m to 0.46 m, put a boardable rising foredeck and a bow step in,
            // and replaced the single bow cleat with four deck cleats plus a stem-face eye. That is
            // a different boat to stand on, so it is a different deck Def and a different hull.
            //
            // She wears NO sprite overlay of her own: the twin-outboard visual belongs to the v1
            // hull, and this Mk2 is mesh-only until an outboard is fitted to her in a later phase.
            MeshOnly("sportSkiffMk2", "sportSkiffMk2IsoRig.js", "SportSkiffMk2Iso",
                     "SportSkiffMk2Iso", "sport_skiff_mk2_iso",
                     "sport skiff Mk2 (~7.0 m, glass — the reshaped hull)"),

            // ---- the SAIL RIG KIT (owner drop of 2026-09-06) — the first sails in the fleet -------
            // Both sat on BakeBlocked (below) from the drop until S1 (feat/sloops-on-the-dev-key),
            // which ran RigMeshAssetBaker.BakeSloopsCli, committed the two defs and moved them here.
            // The ledger's measured history came with them, because it is what makes these two rows
            // bakeable at all.
            //
            // ⚠️ THE FIRST RIGS THAT ARE NOT AT THE TOP OF docs/art/rigs/. The kit ships two
            // READMEs, its writer (_sailKit.js) and its stamp script beside the rigs, so it lands
            // as a folder. DeckSidecarReader.ResolveRigPath resolves a sidecar's named rig flat
            // FIRST and only then searches the tree, so no committed hull's resolution moved.
            //
            // ⚠️ WHAT IS BAKED IS HER STATIC BODY, BARE-POLED: hull, decks, cabin and the spars and
            // standing rig that `F` carries. The sails are not in `F` at all — `dynamicFaces(o, pose,
            // view)` builds them per pose — so nothing here draws a sail. That is the SailRigDef
            // charter (the continuous-pose seam ruled on #743), not a bake gap.
            //
            // ✅ THE BAKE STOPPED REFUSING IN S0 (art/sloop-face-levels). Both rigs publish
            // `geometry().ids`, which arms RigMeshExtractor's level-tag contract: "this rig publishes
            // geometry().ids, so every face it hands over must DECLARE its level". Until S0 neither
            // paid for it. MEASURED in the repo's own V8, on the bytes S0 landed, before and after:
            //
            //                        sloop 30                        sloop 88
            //   faces (at S0)        1,852                           3,088
            //   lv not in ids  WAS   1,058 (842 with no `lv` at all) 2,302 (1,312 with none)
            //                  NOW   0                               0
            //   stamped with   WAS   cabin·lid·rig·under             cabin·lid·rig·under
            //                  NOW   hull·cockpit·coachroof·         hull·cockpit·aft_deck·
            //                        foredeck·cabin·rig              coachroof·foredeck·
            //                        (all 6 ids)                     saloon·lower·rig (all 8)
            //   ids never stamped    (none)                          (none)
            //
            // ⚠️ THOSE ARE THE S0 NUMBERS, AND PASS 3 RE-CUT THE GEOMETRY THEY COUNTED (drop
            // 2026-09-13). Re-measured on the pass-3 bytes, in the same standalone V8, by a
            // probe whose control is that it reproduces every S0 number above EXACTLY on main's
            // bytes — faces, vertices and the per-level histogram alike:
            //
            //                        sloop 30                        sloop 88
            //   faces                2,035  (was 1,852)              4,500  (was 3,088)
            //   vertices             8,278  (was 7,514)              18,327 (was 12,530)
            //   lv not in ids        0                               0
            //   distinct materials   14                              14
            //   faces by level       cabin      302  (+0)            aft_deck    256  (+138)
            //                        coachroof  306  (+71)           coachroof   344  (+110)
            //                        cockpit    355  (+112)          cockpit   1,126  (+644)
            //                        foredeck    91  (+0)            foredeck    519  (+202)
            //                        hull       489  (+0)            hull        986  (+284)
            //                        rig        492  (+0)            lower       271  (+34)
            //                                                        rig         786  (+0)
            //                                                        saloon      212  (+0)
            //
            // READ THE SHAPE, not just the totals: `rig` does not move on either hull, and
            // neither does the 88's `saloon` or the 30's `cabin`, `foredeck` and `hull`. Pass 3
            // is a DECK AND COCKPIT pass — the 88 takes two thirds of her +1,412 in the cockpit
            // and on the foredeck (the tender), the 30 takes all +183 of hers in the coachroof
            // and cockpit. Nothing in the standing rig was re-cut, which is why the sidecars'
            // only changed row field is `heel_deg`. SailRigKitTests moves its two face pins with
            // them (1,852 → 2,035, 3,088 → 4,500) and that is the only C# the drop touches.
            //
            // HOW, because the shape matters more than the counts. `lid` and `under` were never
            // levels: they were the RIG's own rasteriser switches, sharing the `lv` field with
            // the level vocabulary. S0 separated the two — each rig carries the pass-3 authoring
            // cursor, and the three switches moved to face PROPERTIES (`inside` / `lid` /
            // `under`). Because a level tag can no longer reach the rasteriser, the change is
            // provably pictureless: 36 renders across both hulls (every heading, the cabin view,
            // the underbody, sailing poses, stored, grinding) came back BYTE-IDENTICAL, and the
            // exported geometry — vertices, material, b, db — did not move at all. The 88's 449
            // faces that said `cabin`, a level she never declared, now say `saloon` or `lower`,
            // the two rooms she does.
            //
            // ⚠️ THE RULE THAT MADE IT A RIG FIX AND NOT A REPO FIX STILL STANDS: never default a
            // missed stamp to `hull`. The extractor's own refusal says why — "the only defensible
            // default is 'hull', which means NEVER CULL, so a missed stamp would ship as a room
            // that quietly stops opening, in one wall, on one heading." And docs/art/rigs/** is
            // the art director's lane; a fix made on this side comes back wrong on the next
            // regeneration. S0 was made in the rigs, and the four sidecars were REGENERATED by
            // the kit's own SAIL_KIT.write() rather than re-stamped by hand.
            //
            // ⚠️ WHY THEY WAITED ON THE LEDGER AFTER S0: only because the bake had not been RUN. A
            // hull belongs here when a committed HullMeshDef stands behind her, and that needs an
            // editor slot; listing first reddens every fixture that sweeps Hulls. S1 is one PR in
            // two halves — these rows and the fixtures' tables first (no editor, its reds named in
            // the PR body), then the two bakes on a granted slot.
            //
            // Everything else downstream of the BODY still holds on the pass-3 bytes:
            // `faces()` is pose-free (same length after renders at opposite poses) and carries no
            // sail, canvas or batten material; 2,035 / 4,500 faces; 8,278 / 18,327 vertices; and
            // the filtered ramp table is still 14 of 16 on both. (The unfiltered 18 and 19 —
            // over the cap, and it fails quietly — is read through the extractor rather than off
            // the rig, so it is NOT re-measured here and stays an S0 reading.) The reconstruction
            // entries in RigMeshExtractor are what make that table, and HullPaintSchemeBaker's two
            // sloop rows filter every scheme to the same fourteen.
            MeshOnly("sloop30", "sail-rig-kit/sloop-30/sloopIsoRig.js", "SloopIso", "SloopIso",
                     "sloop_iso", "sloop 30 (~9.4 m — a St Peters resident's boat, and a dev-key rung)"),

            MeshOnly("sloop88", "sail-rig-kit/sloop-88/sloop88IsoRig.js", "Sloop88Iso", "Sloop88Iso",
                     "sloop88_iso", "sloop 88 (~27 m — the sail workbench hull)"),

            // Recreation intake: one hull and one full mesh per rig; the published scope owns its cell.
            new FleetHull("goFast", "docs/art/rigs/goFastIsoRig.js", "GoFastIso",
                "Assets/_Project/Data/Boats/HullMeshes/GoFastIsoHullMesh.asset", "hullmesh.go_fast_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/GoFastIso.asset" }, new[] { "visual.go_fast_iso" },
                false, "Offshore 39 go-fast", extraction: new RigHullExtraction { HullScope = "byId('go_fast')" }),
            new FleetHull("bowrider", "docs/art/rigs/bowriderIsoRig.js", "BowriderIso",
                "Assets/_Project/Data/Boats/HullMeshes/BowriderIsoHullMesh.asset", "hullmesh.bowrider_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/BowriderIso.asset" }, new[] { "visual.bowrider_iso" },
                false, "Bowrider 18", extraction: new RigHullExtraction { HullScope = "byId('bowrider')" }),
            new FleetHull("jetSki", "docs/art/rigs/jetSkiIsoRig.js", "JetSkiIso",
                "Assets/_Project/Data/Boats/HullMeshes/JetSkiIsoHullMesh.asset", "hullmesh.jet_ski_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/JetSkiIso.asset" }, new[] { "visual.jet_ski_iso" },
                false, "Jetski", extraction: new RigHullExtraction { HullScope = "byId('jet_ski')" }),
            new FleetHull("expressCruiser", "docs/art/rigs/cruiserIsoRig.js", "CruiserIso",
                "Assets/_Project/Data/Boats/HullMeshes/ExpressCruiserIsoHullMesh.asset", "hullmesh.express_cruiser_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/ExpressCruiserIso.asset" }, new[] { "visual.express_cruiser_iso" },
                false, "Express cruiser 31", extraction: new RigHullExtraction { HullScope = "byId('express_cruiser')" }),
            new FleetHull("expeditionYacht120", "docs/art/rigs/expeditionYacht120IsoRig.js", "ExpeditionYacht120Iso",
                "Assets/_Project/Data/Boats/HullMeshes/ExpeditionYacht120IsoHullMesh.asset", "hullmesh.expedition_yacht120_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/ExpeditionYacht120Iso.asset" }, new[] { "visual.expedition_yacht120_iso" },
                false, "Expedition yacht 120", extraction: new RigHullExtraction { HullScope = "byId('expedition_yacht_120')" }),
            new FleetHull("yachtTender", "docs/art/rigs/yachtTenderIsoRig.js", "YachtTenderIso",
                "Assets/_Project/Data/Boats/HullMeshes/YachtTenderIsoHullMesh.asset", "hullmesh.yacht_tender_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/YachtTenderIso.asset" }, new[] { "visual.yacht_tender_iso" },
                false, "Yacht tender", extraction: new RigHullExtraction { HullScope = "byId('yacht_tender')" }),
            new FleetHull("motorYacht84", "docs/art/rigs/motorYacht84IsoRig.js", "MotorYacht84Iso",
                "Assets/_Project/Data/Boats/HullMeshes/MotorYacht84IsoHullMesh.asset", "hullmesh.motor_yacht84_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/MotorYacht84Iso.asset" }, new[] { "visual.motor_yacht84_iso" },
                false, "Motor yacht 84", extraction: new RigHullExtraction { HullScope = "byId('motor_yacht_84')" }),

            // ---- new hulls, bake 1: the lease scow and the sea kayak. The kayak is scoped to her own
            // id on the paddle craft rig. Her floor is under the waterline, so her flotation is on her
            // mesh def, as the dory's is (docs/design/fleet-flotation.md §10).
            new FleetHull("leaseScow", "docs/art/rigs/leaseScowIsoRig.js", "LeaseScowIso",
                "Assets/_Project/Data/Boats/HullMeshes/LeaseScowIsoHullMesh.asset", "hullmesh.lease_scow_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/LeaseScowIso.asset" }, new[] { "visual.lease_scow_iso" },
                false, "Lease scow", extraction: new RigHullExtraction { HullScope = "byId('lease_scow')" }),
            new FleetHull("seaKayak", "docs/art/rigs/paddleCraftIsoRig.js", "PaddleCraftIso",
                "Assets/_Project/Data/Boats/HullMeshes/SeaKayakIsoHullMesh.asset", "hullmesh.sea_kayak_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/SeaKayakIso.asset" }, new[] { "visual.sea_kayak_iso" },
                false, "Sea kayak", extraction: new RigHullExtraction { HullScope = "byId('sea_kayak')" }),
            // Bake 2: the oyster skiff, on her rig's lining fix (the bottom runs to the chine again, the
            // inside planking stops at the bow deck's bulkhead and stands 6 mm off the transom). Open
            // boat: flotation on her mesh def.
            new FleetHull("oysterSkiff", "docs/art/rigs/oysterSkiffIsoRig.js", "OysterSkiffIso",
                "Assets/_Project/Data/Boats/HullMeshes/OysterSkiffIsoHullMesh.asset", "hullmesh.oyster_skiff_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/OysterSkiffIso.asset" }, new[] { "visual.oyster_skiff_iso" },
                false, "Oyster skiff", extraction: new RigHullExtraction { HullScope = "byId('oyster_skiff')" }),
            // Bake 2: the canoe, the paddle craft rig's second hull, on its lining fixes (the inside
            // planking is the outer bottom drawn in and lifted 0.048 m, cut on the outer faces' diagonals,
            // and closed two segments short of each stem). Scoped to her own id; flotation on her mesh
            // def, as the kayak's.
            new FleetHull("canoe", "docs/art/rigs/paddleCraftIsoRig.js", "PaddleCraftIso",
                "Assets/_Project/Data/Boats/HullMeshes/CanoeIsoHullMesh.asset", "hullmesh.canoe_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/CanoeIso.asset" }, new[] { "visual.canoe_iso" },
                false, "Canoe", extraction: new RigHullExtraction { HullScope = "byId('canoe')" }),
            // The sailing dinghy: body, mast and centreboard here; her rudder and tiller and her sail are
            // fittings (HullPropFleet), because both move. Her floor is under the waterline, so her
            // flotation is on her mesh def, as the canoe's is.
            new FleetHull("sailingDinghy", "docs/art/rigs/dinghyIsoRig.js", "DinghyIso",
                "Assets/_Project/Data/Boats/HullMeshes/SailingDinghyIsoHullMesh.asset", "hullmesh.sailing_dinghy_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/SailingDinghyIso.asset" }, new[] { "visual.sailing_dinghy_iso" },
                false, "Sailing dinghy", extraction: new RigHullExtraction
                {
                    HullScope = "byId('sailing_dinghy')",
                    // projVert: at a quarter turn the bow goes to screen -x (SailingDinghyTests reads it off the rig).
                    DeclaredAzimuth = AzimuthConvention.CounterClockwise,
                }),

            // ---- new hulls, bake 3: the fishing and service hulls. Each is one hull per rig, scoped to
            // her own id, with her deckhouse door and rooms from her walk. Flotation is her row in the
            // flotation table (docs/design/fleet-flotation.md §10).
            new FleetHull("purseSeiner", "docs/art/rigs/purseSeinerIsoRig.js", "PurseSeinerIso",
                "Assets/_Project/Data/Boats/HullMeshes/PurseSeinerIsoHullMesh.asset", "hullmesh.purse_seiner_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/PurseSeinerIso.asset" }, new[] { "visual.purse_seiner_iso" },
                false, "Purse seiner", extraction: new RigHullExtraction { HullScope = "byId('purse_seiner')" }),
            new FleetHull("coastGuardLifeboat", "docs/art/rigs/lifeboatIsoRig.js", "LifeboatIso",
                "Assets/_Project/Data/Boats/HullMeshes/CoastGuardLifeboatIsoHullMesh.asset", "hullmesh.coast_guard_lifeboat_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/CoastGuardLifeboatIso.asset" }, new[] { "visual.coast_guard_lifeboat_iso" },
                false, "Rescue lifeboat", extraction: new RigHullExtraction { HullScope = "byId('coast_guard_lifeboat')" }),
            new FleetHull("scallopDragger", "docs/art/rigs/scallopDraggerIsoRig.js", "ScallopDraggerIso",
                "Assets/_Project/Data/Boats/HullMeshes/ScallopDraggerIsoHullMesh.asset", "hullmesh.scallop_dragger_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/ScallopDraggerIso.asset" }, new[] { "visual.scallop_dragger_iso" },
                false, "Scallop dragger", extraction: new RigHullExtraction { HullScope = "byId('scallop_dragger')" }),
            new FleetHull("lobsterCarrier", "docs/art/rigs/lobsterCarrierIsoRig.js", "LobsterCarrierIso",
                "Assets/_Project/Data/Boats/HullMeshes/LobsterCarrierIsoHullMesh.asset", "hullmesh.lobster_carrier_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/LobsterCarrierIso.asset" }, new[] { "visual.lobster_carrier_iso" },
                false, "Lobster carrier", extraction: new RigHullExtraction { HullScope = "byId('lobster_carrier')" },
                hasRigLamps: true),
            new FleetHull("musselBoat", "docs/art/rigs/musselBoatIsoRig.js", "MusselBoatIso",
                "Assets/_Project/Data/Boats/HullMeshes/MusselBoatIsoHullMesh.asset", "hullmesh.mussel_boat_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/MusselBoatIso.asset" }, new[] { "visual.mussel_boat_iso" },
                false, "Mussel boat", extraction: new RigHullExtraction { HullScope = "byId('mussel_boat')" },
                allowSearchlight: false),
            new FleetHull("deckBarge", "docs/art/rigs/deckBargeIsoRig.js", "DeckBargeIso",
                "Assets/_Project/Data/Boats/HullMeshes/DeckBargeIsoHullMesh.asset", "hullmesh.deck_barge_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/DeckBargeIso.asset" }, new[] { "visual.deck_barge_iso" },
                false, "Deck barge", extraction: new RigHullExtraction { HullScope = "byId('deck_barge')" }),

            new FleetHull("harbourTug", "docs/art/rigs/harbourTugIsoRig.js", "HarbourTugIso",
                "Assets/_Project/Data/Boats/HullMeshes/HarbourTugIsoHullMesh.asset", "hullmesh.harbour_tug_iso",
                new[] { "Assets/_Project/Data/Boats/Visuals/HarbourTugIso.asset" }, new[] { "visual.harbour_tug_iso" },
                false, "Harbour tug", extraction: new RigHullExtraction { HullScope = "byId('harbour_tug')" }),

        };

        /// <summary>
        /// <b>Hulls whose rig is landed and registered but whose mesh CANNOT be baked yet, each with
        /// the reason, measured.</b> EMPTY since S1 — and kept, because the next rig that lands ahead
        /// of its bake needs somewhere honest to wait.
        ///
        /// <para>A different claim from <see cref="NotHulls"/>, and worth keeping separate.
        /// <c>NotHulls</c> says "this rig is not a hull". This says "this IS a hull, the table knows
        /// how to bake her, and the bake refuses" — a temporary, upstream-owned block, not a
        /// classification. Keying it by the same repo-relative script path
        /// <see cref="FleetHull.ScriptPath"/> uses means the entry travels with the file.</para>
        ///
        /// <para><b>⚠️ Asserted by <c>SailRigKitTests</c>, and the assertion has MOVED TWICE.</b> It
        /// started two-way — a listed rig must still exist AND must still fail the contract that
        /// blocks it — so that the day the art director fixed a rig the entry went red saying
        /// "delist and bake". That is exactly what happened in S0 (<c>art/sloop-face-levels</c>): both
        /// sloops began stamping every face from their own <c>geometry().ids</c>, and the guard was
        /// turned around to pin the fix. S1 (<c>feat/sloops-on-the-dev-key</c>) delisted both and
        /// moved them to <see cref="OneHullPerRig"/>, with the ledger's measured history on their
        /// rows; the guard is now
        /// <c>SailRigKitTests.BothSloopsAreMeshOnlyFleetHulls_AndTheLedgerNoLongerNamesThem</c>,
        /// which still holds any FUTURE entry to a rig that exists and a reason that is written.</para>
        ///
        /// <para><b>A reason here need not be "the extractor refuses".</b> A hull whose art is fixed
        /// but whose <c>HullMeshDef</c> is not yet committed can wait here too, because listing her in
        /// <see cref="OneHullPerRig"/> reddens every fixture that sweeps <see cref="Hulls"/> expecting
        /// a def behind each row. Say in the reason which of the two it is.</para>
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> BakeBlocked =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                // ---- new hulls intake, batch 1 (2026-12-08). The rigs, walks and flotation rows
                // landed without the editor; each waits here for her first bake, then moves to
                // OneHullPerRig with her HullMeshDef, visual, deck and BoatHullDef in the same change.
                // Each reason names her hull ids and what her bake owes; HullMeshFleetTests pins this
                // list to exactly the rigs still waiting, so a new entry needs that test edited too.
                // Bake 1 (2026-12-09) moved the lease scow and the paddle craft (kayak) out; bake 2
                // moved the oyster skiff out after her rig's lining fix; bake 3 moved the purse seiner,
                // the rescue lifeboat, the scallop dragger and the harbour tug out.
                ["docs/art/rigs/bankSchoonerIsoRig.js"] = Waits +
                    "banks_schooner (#1775), scenery: blocked also on the spars ruling (mesh or strip atlas).",
                ["docs/art/rigs/landingCraftIsoRig.js"] = Waits +
                    "island_landing_craft (#1778): mesh, visual, deck, rooms.",
            };

        /// <summary>The shared opening of every batch-1 reason: the art is accepted, the bake has
        /// not run, and listing her in OneHullPerRig first would redden every fixture that expects a
        /// def behind each row. Each entry then names its own hulls and what its bake owes.</summary>
        const string Waits = "Art accepted; first bake not run (needs the editor). Owes: ";

        /// <summary>
        /// <b>Every hull the baker knows how to bake</b> — the one-hull rigs above (fourteen since the
        /// two sloops joined at S1), then the generator cells: the lobster generator's eighteen, then
        /// the zodiac and sport fisher builds.
        ///
        /// <para>The eighteen are appended as a BLOCK rather than interleaved into the size order,
        /// and the reason is practical: they span 8.6–14.6 m and would scatter through the middle of
        /// the list, hiding the fact that one rig file makes all of them. Within the block the rig's
        /// own axis order is kept, so this list, <c>FleetFlotationTableTests.Authored</c> and
        /// <c>FleetDeckOccupancyTableTests.Authored</c> all read in the same order and a diff of one
        /// lines up against a diff of the others.</para>
        /// </summary>
        public static readonly IReadOnlyList<FleetHull> Hulls = BuildFleet();

        static IReadOnlyList<FleetHull> BuildFleet()
        {
            var fleet = new List<FleetHull>(OneHullPerRig);
            foreach (LobsterVariant v in LobsterVariantFleet.All) fleet.Add(Variant(v));
            foreach (ZodiacBuild b in ZodiacFleet.All) fleet.Add(Variant(b));
            foreach (SportFisherHull h in SportFisherFleet.All) fleet.Add(Variant(h));
            return fleet;
        }

        /// <summary>The hulls that are one cell of a generator rig — the eighteen lobster variants,
        /// then the zodiac and sport fisher builds. Several fixtures need them separately from
        /// <see cref="OneHullPerRig"/>, because the questions
        /// that can be asked of them differ (a variant's extraction is non-null; her sidecar is
        /// named for the hull rather than for the rig).</summary>
        public static IEnumerable<FleetHull> VariantHulls
        {
            get { foreach (FleetHull h in Hulls) if (h.IsVariant) yield return h; }
        }

        /// <summary>
        /// Boat-shaped rigs under <c>docs/art/rigs/</c> that this catalog deliberately does NOT bake,
        /// each with the reason. The coverage test reads this: a new rig file that is neither baked
        /// nor listed here fails, so the next art drop cannot be silently missed — which is the
        /// failure this whole table exists to prevent.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> NotHulls =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["skiffMotorRig.js"] =
                    "An OUTBOARD, not a hull: it mounts on both 7 m skiffs and rides their rock. It " +
                    "has no ROCK block of its own and no hull to present, so it has no place in a " +
                    "hull-mesh table — it is baked as an articulated FITTING instead (ADR 0022 phase " +
                    "7, HullPropFleet: hullprop.skiff_motor_work / _sport).",

                // ⚠️ lobsterBoatVariantsIsoRig.js WAS HERE, and its entry said "delete this when the
                // 18 HullMeshDefs and deck defs land". They landed; it is deleted. Her eighteen are
                // in Hulls above, via LobsterVariantFleet.
                //
                // Two things that entry recorded are worth keeping, because they are still the
                // reasons the bake is shaped the way it is: her faces come from a private
                // facesFor(V) driven by resolve(opts) rather than from a static `F` (hence
                // RigHullExtraction + the `variantFaces` reconstruction, ADR 0022 phase 8), and her
                // 12 paints move no vertex, so ONE mesh per cell serves every scheme. Both are now
                // asserted rather than commented — RigMeshVariantExtractionTests and
                // LobsterVariantRigTests respectively.

                // ⚠️ zodiacIsoRig.js, sportSkiffMk2IsoRig.js AND sportFisherIsoRig2.js WERE HERE,
                // each saying "delete this entry when the bake lands". It landed (ADR 0022 phase 8,
                // the second half): all five hulls are in Hulls above, via ZodiacFleet,
                // SportFisherFleet and the sportSkiffMk2 row in OneHullPerRig.
                //
                // Four things those entries recorded are worth keeping, because they are still the
                // reasons the bake is shaped the way it is:
                //
                //  · The zodiac is TWO builds in ONE cell (272×248), so she needs a variantFaces
                //    reconstruction but no scope — RigMeshSymbols.Reconstructions["zodiacIsoRig.js"].
                //  · The sport fisher is a REGISTRY, and her face list lives inside makeRig()'s own
                //    closure where the exported-literal shim cannot reach it. That is what
                //    RigMeshSymbols.InnerWidenings exists for, and hers is the only entry.
                //  · The sport skiff Mk2 is a SECOND hull, not a replacement — the committed
                //    hullmesh.sport_skiff_iso keeps her id, mesh and visuals (owner, 2026-08-13).
                //  · The sport fisher is NOT the sport skiff's v2, despite arriving in one drop.
                //
                // ⚠️ One thing those entries said is NO LONGER TRUE, and it is corrected rather than
                // carried forward: the Mk2 entry warned that she "installs the SAME global
                // (`SportSkiffIso`) as the committed 366-line rig" and that "the global collision is
                // flagged upstream, not patched". #534 patched it — she installs `SportSkiffMk2Iso`,
                // verified in the repo's own V8 — so two rigs in one host no longer collide. That
                // rename is also why her sidecar needed re-stamping: the drop's file pins the
                // PRE-rename hash. Measured before the re-stamp: the rename changed 4 lines, 2 of
                // them the identifier, and moved no number.
            };

        /// <summary>The rig file a sidecar was read from. A redrawn family keeps its old file's name in
        /// another folder, so a walk's hull says which of the two it is.</summary>
        public static string RigPathOfSidecar(string json, string rigFile, string repoRoot)
        {
            string id = DeckSidecarJson.String(DeckSidecarJson.Member(DeckSidecarJson.Parse(json), "hull"));
            if (!string.IsNullOrEmpty(id))
                foreach (var h in Hulls)
                    if (Path.GetFileName(h.ScriptPath) == rigFile && h.Extraction?.HullScope == $"byId('{id}')")
                        return Path.Combine(repoRoot, h.ScriptPath);
            return DeckSidecarReader.ResolveRigPath(repoRoot, rigFile);
        }

        public static FleetHull Get(string key)
        {
            foreach (var h in Hulls) if (h.Key == key) return h;
            throw new ArgumentException(
                $"No hull '{key}' in the fleet catalog. Known: {string.Join(", ", Hulls.Select(h => h.Key))}.");
        }

        /// <summary>Non-throwing <see cref="Get"/>, for a caller that has something better to say
        /// than "unknown key" — see <c>RigMeshAssetBaker.BlockedReport</c>.</summary>
        public static bool TryGet(string key, out FleetHull hull)
        {
            foreach (var h in Hulls)
                if (h.Key == key) { hull = h; return true; }
            hull = default;
            return false;
        }

        /// <summary>The rig file names this catalog bakes, for the coverage test.</summary>
        public static IEnumerable<string> BakedRigFileNames =>
            Hulls.Select(h => Path.GetFileName(h.ScriptPath));
    }
}

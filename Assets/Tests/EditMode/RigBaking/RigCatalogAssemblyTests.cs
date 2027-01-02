using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// The rig catalog is no longer one dictionary — it is assembled at static init from a
    /// <c>[RigContribution]</c> method in each <c>RigCatalog.&lt;Kit&gt;.cs</c> partial. This fixture
    /// is what makes that split safe.
    ///
    /// <para><b>⭐ WHY IT EXISTS.</b> The old single initializer put every kit's registration in one
    /// block, so two art-kit PRs in flight always conflicted on its tail — and a CONFLICTING PR never
    /// starts CI, so the collision was found by hand every time (three in one day, 2026-08-12,
    /// #494/#495/#496). Splitting the file removes the conflict but introduces two failures that would
    /// otherwise be SILENT, and both are pinned here:</para>
    /// <list type="number">
    ///   <item><b>An entry lost or altered in the move.</b> <see cref="Baseline"/> is the exact
    ///     registration table <c>main</c> declared at 18b67d1c — key, script path, global name,
    ///     declared convention and prerequisites, all 33 of them. Nothing about a rig's identity is
    ///     checked by the C# compiler: a path typo, a dropped prerequisite or a flipped convention
    ///     compiles and bakes the wrong art. This is the "no behaviour change" proof that does not
    ///     need a bake to run.</item>
    ///   <item><b>Two kit files claiming one key.</b> A dictionary initializer given the same key
    ///     twice keeps the LAST one and says nothing — with the entries spread over twelve files that
    ///     would be a merge away. <see cref="NoTwoKitFilesRegisterTheSameKey"/> proves each key has
    ///     exactly one owner, and the assembler itself throws rather than picking.</item>
    /// </list>
    ///
    /// <para>⚠️ <b>ADDING A KIT?</b> Add its file, and add its row to <see cref="Baseline"/> below —
    /// the table is sorted by key, so the row goes at its sorted position, not at the tail. That is
    /// the whole point: two kits landing at once touch different lines of a sorted list instead of
    /// the same last line of a shared block.</para>
    /// </summary>
    public class RigCatalogAssemblyTests
    {
        /// <summary>One registration exactly as <c>main</c> declared it before the split.</summary>
        readonly struct Snapshot
        {
            public readonly string Key;
            public readonly string ScriptPath;
            public readonly string GlobalName;
            public readonly AzimuthConvention Convention;
            public readonly string[] Prerequisites;

            public Snapshot(string key, string scriptPath, string globalName,
                            AzimuthConvention convention, params string[] prerequisites)
            {
                Key = key;
                ScriptPath = scriptPath;
                GlobalName = globalName;
                Convention = convention;
                Prerequisites = prerequisites;
            }
        }

        /// <summary>
        /// The catalog as it stood at 18b67d1c, read out of the single dictionary this fixture's
        /// refactor replaced, PLUS every kit registered since — the table is a running ledger, not a
        /// frozen snapshot, and <see cref="TheCatalogHoldsExactlyTheKeysMainDeclared"/> says so in its
        /// own failure message ("if a NEW kit landed, add its row"). Later rows carry the drop that
        /// brought them.
        ///
        /// <para>Sorted by key; prerequisites are IN ORDER, because the order is the depth-first
        /// install order (<c>shopBuilding</c> → <c>shopInterior</c>, <c>shopfront</c>) and swapping it
        /// changes what a bake produces.</para>
        /// </summary>
        static readonly Snapshot[] Baseline =
        {
            new Snapshot("appliance", "docs/art/rigs/appliance-kit/applianceIsoRig.js",
                         "ApplianceIso", AzimuthConvention.CounterClockwise),
            new Snapshot("bobber", "docs/art/rigs/bobberRig.js",
                         "RodBobber", AzimuthConvention.Clockwise),
            new Snapshot("bucket", "docs/art/rigs/bucketRig.js",
                         "BucketIso", AzimuthConvention.CounterClockwise),
            // Added by the building lifecycle kit (drop 2026-08-19), not present at 18b67d1c. NOT A
            // RIG — a PASS that runs between a host rig's build(b) and paint(), so it draws nothing
            // of its own and the Clockwise convention is the placeholder every non-directional entry
            // carries (dialogueBubble, shellfish, catchKit); nothing probes it. Standalone: it needs
            // only the faces the host hands it. It is named as a PREREQUISITE by house,
            // wharfBuilding and shopfront below, because the hook that reads it NO-OPS when it is
            // absent — a bake without it writes the finished building to a sheet named `collapsing`.
            new Snapshot("buildingLifecycle", "docs/art/rigs/building-lifecycle-kit/buildingLifecycleRig.js",
                         "BuildingLifecycle", AzimuthConvention.Clockwise),
            new Snapshot("buoyIso", "docs/art/rigs/deck-loop-kit/Art/buoyIsoRig.js",
                         "BuoyIso", AzimuthConvention.Clockwise, "deckIsoSolid"),
            // Added by the camper iso kit (drop 2026-08-16, imported #552, baked here), not present
            // at 18b67d1c. Standalone — the kit's README is explicit that the rig carries its own
            // loft and needs no isoSolid.js. Convention MEASURED two ways rather than inherited: the
            // hitch projects 107 px (bantam) / 158 px (clipper) WEST of the pivot at cell 2, which
            // the rig's own order labels 'E', and the ground-plane bearing of +Y steps +45.000°/dir —
            // the same figure to three decimals as utilityIso and houseIso in one host. ⚠️ The DOOR
            // cannot answer that question on this rig: it is on the CURB side, 5.8 px (bantam) /
            // 2.6 px (clipper) off the pivot at a quarter turn, under BuildingRigAzimuthProbe's own
            // MinDoorOffsetPx. That probe would refuse, correctly — hence CamperRigAzimuthProbe.
            new Snapshot("camper", "docs/art/rigs/camper-iso-kit/camperIsoRig.js",
                         "CamperIso", AzimuthConvention.CounterClockwise),
            // Added by the camper room (camper plan C1): the Clipper's interior, which loads the shell
            // first and shares its cell, pivot and handedness.
            new Snapshot("camperInterior", "docs/art/rigs/camper-iso-kit/camperInteriorRig.js",
                         "CamperInterior", AzimuthConvention.CounterClockwise, "camper"),
            // Added by the cape exterior sheet re-bake (full-mesh rollout PR 2b, 2026-09-02). Her
            // mesh had been baked through HullMeshFleet since #666, but the sprite turntable
            // resolves by catalog key, so her 8-cell hand-exported sheet could never be re-baked
            // until she had a row. Convention agrees with her committed HullMeshDef's measured
            // AzimuthCounterClockwise (RigAzimuthConventionTests pins the two together).
            new Snapshot("capeIslander", "docs/art/rigs/capeIslanderIsoRig.js",
                         "CapeIslanderIso", AzimuthConvention.CounterClockwise),
            new Snapshot("catchKit", "docs/art/rigs/catchKit.js",
                         "CatchKit", AzimuthConvention.Clockwise),
            // catch pass 2 (drop of 2026-09-05). THE GLUE: it reaches root.FishIso2, root.Crustacean2
            // and root.Shellfish2, and its fillItems() reads FishIso2.SPECIES[kind].range for every
            // item's scale — a missing fish rig does not throw, it silently rolls [0.85, 1.15].
            new Snapshot("catchKit2", "docs/art/rigs/catch-pass-2-kit/Art/catchKit2.js",
                         "CatchKit2", AzimuthConvention.Clockwise,
                         "fish2", "crustacean2", "shellfish2"),
            new Snapshot("character", "docs/art/rigs/characterIsoRig6.js",
                         "CharacterIso6", AzimuthConvention.Clockwise, "characterHead"),
            // Added by the pass-05/06 face chain (PR #854). Promoted verbatim from the offline
            // workbench, where it rebuilt fisher's BODY as well as its head — which is why fisher is
            // the outlier in the composed mesh's crown drop. Stands alone: it reads no other layer.
            new Snapshot("characterArtStudy", "docs/art/rigs/characterArtStudy.js",
                         "CharacterArtStudy", AzimuthConvention.Clockwise),
            new Snapshot("characterEye", "docs/art/rigs/eyeIsoRig.js",
                         "EyeIso", AzimuthConvention.Clockwise),
            // ---- the pass-05/06 face chain (PR #854) -------------------------------------------
            // The composition itself. ⚠️ It PATCHES NOTHING — installing it is inert, asserted by
            // CharacterFaceCompositionTests. It names all four layers as prerequisites because the
            // bake reads them through a faceLayer parameter, NOT through a patched rig export, so
            // nothing else would drag them in. Order is the depth-first install order.
            new Snapshot("characterFaceComposition", "docs/art/rigs/characterFaceComposition.js",
                         "CharacterFaceComposition", AzimuthConvention.Clockwise,
                         "characterSkin", "characterFaceStudy", "characterFinish", "characterArtStudy"),
            // The pass-06 head. Prerequisite is the head it replaces, whose bone and pivot it reuses.
            // It paints only materials CharacterIso6.makeMats declares (the accepted nose is skin);
            // CharacterFaceCompositionTests.TheStudyHeadPaintsOnlyMaterialsTheRigDeclares guards that.
            new Snapshot("characterFaceStudy", "docs/art/rigs/characterFaceStudy.js",
                         "CharacterHeadStudy", AzimuthConvention.Clockwise, "characterHead"),
            // The body tailoring. Reads its numbers from the config below, so the order is load-bearing.
            new Snapshot("characterFinish", "docs/art/rigs/characterFinish.js",
                         "CharacterFinish", AzimuthConvention.Clockwise, "characterFinishConfig"),
            // Generated from docs/art/character-workbench/character-finish.json; a test fails if the
            // two drift. Pure data, draws nothing, depends on nothing.
            new Snapshot("characterFinishConfig", "docs/art/rigs/characterFinishConfig.js",
                         "CharacterFinishConfig", AzimuthConvention.Clockwise),
            // Added by the rev-6.4 carry drop (2026-08-14), not present at 18b67d1c. The prerequisite
            // is the BODY and the order is load-bearing: this layer reads the body's camera basis and
            // anchors(), and loaded first it does not throw — every pin() silently returns null.
            // Convention is inherited from the body it annotates rather than measured; the table holds
            // no pixels of its own to measure.
            new Snapshot("characterHands", "docs/art/rigs/characterIsoRig6.hands.js",
                         "CharacterHands6", AzimuthConvention.Clockwise, "character"),
            new Snapshot("characterHead", "docs/art/rigs/headIsoRig3.js",
                         "HeadIso3", AzimuthConvention.Clockwise, "characterEye"),
            // Added by the character rig 10 intake (2026-10-02): Claude Design's kit 10.2, landed as
            // delivered beside rig 9. Its own body, so no prerequisite; its poses and checks are
            // sidecars that CharacterSkinExtractor.Load9 runs (CharacterRigKit.Rig10), not entries.
            // Ordinal order puts "characterRig10" before "characterRig9".
            new Snapshot("characterRig10", "docs/art/rigs/character/rig10/Art/characterIsoRig10.js",
                         "CharacterIso10", AzimuthConvention.Clockwise),
            // Added by the next-iteration art pass (2026-11-11): rig 11.0, a proposal beside rig 10.
            // Its own body, so no prerequisite. Ordinal order puts it between rig 10 and rig 9.
            new Snapshot("characterRig11", "docs/art/rigs/character/rig11/Art/characterIsoRig11.js",
                         "CharacterIso11", AzimuthConvention.Clockwise),
            // Added by the character rig 12 intake (2026-12-08): rig 12.4, a proposal beside rig 10.
            // Its own body, so no prerequisite. Ordinal order puts it between rig 11 and rig 9.
            new Snapshot("characterRig12", "docs/art/rigs/character/rig12/Art/characterIsoRig12.js",
                         "CharacterIso12", AzimuthConvention.Clockwise),
            new Snapshot("characterRig13", "docs/art/rigs/character/rig13/Art/characterIsoRig13.js",
                         "CharacterIso13", AzimuthConvention.Clockwise),
            // Added by the character rig intake, PR 1 (2026-09-25): Claude Design's kit v9.2, landed
            // as delivered. Its own body, so no prerequisite; its poses and checks are sidecars that
            // CharacterSkinExtractor.Load9 runs, not entries.
            new Snapshot("characterRig9", "docs/art/rigs/character/rig9/Art/characterIsoRig9.js",
                         "CharacterIso9", AzimuthConvention.Clockwise),
            // Added by the rig-7 skinned-export drop (2026-09-09). Draws nothing: it is the body
            // re-expressed as skeleton + bind mesh + clips. Its API is Object.create(CharacterIso6),
            // so the prerequisite is not politeness — without the body the prototype is missing and
            // every inherited W/H/pivot/ANIMS read is undefined. Convention is inherited, not
            // measured: it owns no pixels of its own.
            new Snapshot("characterSkin", "docs/art/rigs/characterIsoRig7.js",
                         "CharacterIso7", AzimuthConvention.Clockwise, "character"),
            // catch pass 2. The wire roller basket, lathed against the shared turntable.
            new Snapshot("clamHod", "docs/art/rigs/catch-pass-2-kit/Art/clamHodRig.js",
                         "ClamHod", AzimuthConvention.Clockwise, "deckIsoSolid"),
            // The coast species kit: smelt, tomcod and cunner registered INTO FishIso2.SPECIES at
            // load, plus the green crab and the two hard clams drawn by recolouring the pass-2 rigs.
            // No geometry of its own (InstallModule only); Clockwise is the non-directional placeholder.
            new Snapshot("coastSpecies", "docs/art/rigs/coast-species-kit/Art/coastSpeciesRig.js",
                         "CoastSpecies", AzimuthConvention.Clockwise, "fish2"),
            // The coastal-heritage pass (drop 14, the village return; first carried by #853). NOT A
            // RIG — an aesthetic COMPANION that repaints slate, stone, joinery and interior finishes
            // for house, interior, manorIso and manorUnitIso, and the shared light engine. Clockwise
            // is the placeholder every non-directional entry carries (buildingLifecycle,
            // dialogueBubble, catchKit); nothing probes it. It names interiorProp and deliberately NOT
            // house: house will name IT, and InstallPrerequisites has no cycle guard, so a house row
            // here would close house -> coastalPass -> house. CoastalPass.enabled=false reverts the
            // LOOK only — the stair geometry lives in the host rigs and stays.
            new Snapshot("coastalPass", "docs/art/rigs/village-return/houses-kit/Art/coastalPass.js",
                         "CoastalPass", AzimuthConvention.Clockwise, "interiorProp"),
            new Snapshot("crustacean", "docs/art/rigs/crustaceanRig.js",
                         "Crustacean", AzimuthConvention.Clockwise),
            // catch pass 2. ⚠️ render() takes the KIND first and the camera in opts.dir; an
            // unrecognised kind renders a LOBSTER with zero pixels of difference.
            new Snapshot("crustacean2", "docs/art/rigs/catch-pass-2-kit/Art/crustaceanRig2.js",
                         "Crustacean2", AzimuthConvention.Clockwise, "deckIsoSolid"),
            new Snapshot("deckGear", "docs/art/rigs/deck-loop-kit/Art/deckGearRig.js",
                         "DeckGear", AzimuthConvention.Clockwise, "deckIsoSolid"),
            new Snapshot("deckIsoSolid", "docs/art/rigs/deck-loop-kit/Art/isoSolid.js",
                         "IsoSolid", AzimuthConvention.Clockwise),
            // Added by the dialogue bubble kit (#561), not present at 18b67d1c. NOT DIRECTIONAL —
            // flat screen-space stamps on the 32 px/m grid; the Clockwise convention is the
            // placeholder every non-directional entry carries (shellfish, catchKit) and nothing
            // probes it. It DRAWS (fillStyle/fillRect), so BubbleKitBaker installs a real canvas
            // shim before it loads; no prerequisites — a bare host with the shim renders every piece.
            new Snapshot("dialogueBubble", "docs/art/rigs/dialogue-bubble-kit/Art/dialogueBubbleRig.js",
                         "BubbleKit", AzimuthConvention.Clockwise),
            new Snapshot("fish", "docs/art/rigs/fishIsoRig.js",
                         "FishIso", AzimuthConvention.Clockwise),
            // catch pass 2. Seven species on pass 1's cell and pivot — but NOT pass 1's pixels:
            // the four shared species are re-lofted (33,547 px at scale 1). Stands alone.
            new Snapshot("fish2", "docs/art/rigs/catch-pass-2-kit/Art/fishIsoRig2.js",
                         "FishIso2", AzimuthConvention.Clockwise),
            new Snapshot("fishTote", "docs/art/rigs/fishToteRig.js",
                         "FishTote", AzimuthConvention.Clockwise),
            new Snapshot("fishTray2", "docs/art/rigs/deck-loop-kit/Art/trayIsoRig.js",
                         "FishTray2", AzimuthConvention.Clockwise, "deckIsoSolid"),
            new Snapshot("fuel", "docs/art/rigs/fuel-storage-kit/fuelRig.js",
                         "FuelIso", AzimuthConvention.Clockwise, "deckIsoSolid"),
            // Added by the gas station kit (2026-08-20). ⚠️ TWO prerequisites, and the second is the
            // unusual one: the forecourt imports its grade table from FuelIso BY REFERENCE rather
            // than restating it, so a station's pump band and the jerry can standing under it cannot
            // disagree about what red means. The drop shipped its own copy of BOTH prerequisites and
            // both are byte-identical to the registered ones, so both are gitignored — a second copy
            // of a registered global's source is the drift the no-edit rule exists to prevent.
            new Snapshot("gasStation", "docs/art/rigs/gas-station-rig/rig/gasStationRig.js",
                         "StationIso", AzimuthConvention.Clockwise, "deckIsoSolid", "fuel"),
            // The village return (drop 14, #898): the returned house after the lifecycle pass and the
            // companion, and the returned room after the house it opens its doorway from.
            new Snapshot("house", "docs/art/rigs/village-return/houses-kit/Art/houseIsoRig.js",
                         "HouseIso", AzimuthConvention.CounterClockwise, "buildingLifecycle", "coastalPass"),
            new Snapshot("interior", "docs/art/rigs/village-return/houses-kit/Art/interiorIsoRig.js",
                         "InteriorIso", AzimuthConvention.CounterClockwise, "house", "coastalPass"),
            new Snapshot("interiorProp", "docs/art/rigs/interiorPropRig.js",
                         "PropIso", AzimuthConvention.CounterClockwise),
            new Snapshot("lobsterBoat", "docs/art/rigs/lobsterBoatIsoRig.js",
                         "LobsterBoatIso", AzimuthConvention.CounterClockwise),
            // Eighteen hulls off one generator (fleet rig pack). CCW re-measured against
            // lobsterBoat in one host — +45.000° per step at all 8 headings, un-squashed.
            new Snapshot("lobsterBoatVariants", "docs/art/rigs/lobsterBoatVariantsIsoRig.js",
                         "LobsterBoatVariantsIso", AzimuthConvention.CounterClockwise),
            // The coastal-heritage pass (drop 14; first carried by #853). The manor SHELL — the v3
            // return's, so no bake and no placement yet. ⚠️ It MUST be installed before
            // manorUnitIso, which reads ManorIso for its footprint: without it ManorUnitIso.dims
            // answers {Wd:0, Ln:0, topZ:0} and throws nothing, so the failure is silently a manor of
            // zero size.
            new Snapshot("manorIso", "docs/art/rigs/village-return/houses-kit/Art/manorIsoRig.js",
                         "ManorIso", AzimuthConvention.CounterClockwise, "coastalPass"),
            // The manor INTERIOR, floor by floor. Prerequisites are IN INSTALL ORDER and the
            // first is load-bearing (see manorIso above). ⚠️ Its anchors() returns
            // {anchors, openings, dims} and none of the door/floor/Wd/Ln/storeyZ that
            // InteriorRigBaker reads, so it cannot bake through that baker as it stands.
            new Snapshot("manorUnitIso", "docs/art/rigs/village-return/houses-kit/Art/manorUnitIsoRig.js",
                         "ManorUnitIso", AzimuthConvention.CounterClockwise,
                         "manorIso", "interiorProp", "coastalPass"),
            new Snapshot("navBuoy", "docs/art/rigs/nav-buoy-kit/navBuoyRig.js",
                         "NavBuoy", AzimuthConvention.Clockwise, "deckIsoSolid"),
            // The player's notebook — the main UI surface (drop 2026-08-17, imported here).
            // TWO prerequisites, in install order, and both are load-bearing for different reasons:
            // dialogueBubble because this kit ships NO FACE OF ITS OWN (probeType asserts literal
            // object identity with BubbleKit.FONT), and deckIsoSolid because without it the rig
            // still loads and every piece of furniture still draws while NotebookIsoKit — the closed
            // book — silently never registers. A missing global that costs nothing today.
            new Snapshot("notebook", "docs/art/rigs/notebook-kit/Art/notebookRig3.js",
                         "NotebookKit", AzimuthConvention.Clockwise, "dialogueBubble", "deckIsoSolid"),
            new Snapshot("punt", "docs/art/rigs/puntIsoRig.js",
                         "PuntIso", AzimuthConvention.CounterClockwise),
            new Snapshot("rod", "docs/art/rigs/rodIsoRig.js",
                         "RodIso", AzimuthConvention.Clockwise),
            // The fleet's first CREATURE rig (owner drop of 2026-09-10, PR 1 of 4). Standalone —
            // a self-contained IIFE with no isoSolid dependency, so no prerequisites.
            // ⚠️ CLOCKWISE, and MEASURED rather than assumed: the minority convention in this repo
            // (19 of 21 directional rigs are counter-clockwise), shared only with `character` and
            // `rod`. RigCatalog.Seagull.cs carries the bill-pixel probe that settled it. Flipping
            // this handedness mirrors all eight facings of all 48 columns of the sheet.
            new Snapshot("seagull", "docs/art/rigs/seagullIsoRig.js",
                         "SeagullIso", AzimuthConvention.Clockwise),
            new Snapshot("shellfish", "docs/art/rigs/shellfishRig.js",
                         "Shellfish", AzimuthConvention.Clockwise),
            // catch pass 2. NOT directional (IW/IH/ipivot, no camera) — InstallModule only.
            new Snapshot("shellfish2", "docs/art/rigs/catch-pass-2-kit/Art/shellfishRig2.js",
                         "Shellfish2", AzimuthConvention.Clockwise),
            new Snapshot("shipyardIso", "docs/art/rigs/shipyard-iso-kit/shipyardIsoRig.js",
                         "ShipyardIso", AzimuthConvention.CounterClockwise),
            new Snapshot("shopBuilding", "docs/art/rigs/shop-building-kit/shopBuildingRig.js",
                         "ShopBuilding", AzimuthConvention.CounterClockwise, "shopInterior", "shopfront"),
            new Snapshot("shopInterior", "docs/art/rigs/village-return/shop-building-kit/shopInteriorRig.js",
                         "ShopInterior", AzimuthConvention.CounterClockwise),
            new Snapshot("shopfront", "docs/art/rigs/village-return/shop-building-kit/shopfrontRig.js",
                         "Shopfront", AzimuthConvention.CounterClockwise,
                         "buildingLifecycle", "shopInterior", "coastalPass"),
            new Snapshot("shoreFinds", "docs/art/rigs/iso-rig-pack/shoreline-finds-iso/shoreFindsRig.js",
                         "ShoreFinds", AzimuthConvention.CounterClockwise),
            // Added by the CLAM SPADE kit (#805). The rig itself is not new — shovelIsoRig.js has
            // been committed and UNREGISTERED since it landed, which CharacterRigBaker stated in its
            // own words ("shovelIsoRig.js is committed but not yet registered in this catalog") and
            // which is why the hand drew a loose 32 px gear sprite instead of a turntable.
            // Standalone: the spade renders on its own, and the CHARACTER rig is its pose DRIVER
            // rather than a prerequisite — ShovelKitBaker installs and convention-probes both.
            //
            // ⚠⚠ COUNTER-CLOCKWISE, and the rig's own header claims the opposite: it opens "Same
            // fixed 3/4 turntable as the fleet / character / rod", but its camBasis is
            // `th = +dir*PI/4` where BOTH the character's and the rod's are `th = -dir*PI/4` — and
            // the rod's carries the comment "ADR-0006 fix: CW azimuth, kept in sync with
            // characterIsoRig so the mount still aligns". The spade never got that fix.
            //
            // MEASURED four independent ways in the repo's own V8 before this row was written,
            // because the error class hides where you look (drawn − true = −2·heading is exactly
            // ZERO at north and south and 180° out at east and west, so a spot-check that reaches
            // for a cardinal cannot see it):
            //   1. the source sign term above;
            //   2. tip() at the E/W rows: −21.28 / +21.28 px from the grip column, against the ROD's
            //      +16.89 / −17.96 measured in the SAME host — a clean mirror of the CW control;
            //   3. project([0,1,0]).dx per dir: 0, −22.63, −32, −22.63, 0, +22.63, +32, +22.63,
            //      i.e. the rig's own forward swings screen-LEFT at east;
            //   4. the rendered silhouette's far extreme: −22 px at east, +21 px at west.
            // ShovelRigAzimuthProbe re-measures it from pixels at bake time and RefuseOnMismatch
            // cross-checks it against this row, so the day the sign fix lands upstream this reddens
            // and is consumed deliberately rather than the kit quietly mirroring itself.
            new Snapshot("shovel", "docs/art/rigs/shovelIsoRig.js",
                         "ShovelIso", AzimuthConvention.CounterClockwise),
            // Added by the SAIL RIG KIT (drop 2026-09-06) — the first sails in the fleet, and the
            // first hull rigs that do not sit at the top of docs/art/rigs/. Standalone: each is a
            // self-contained IIFE, no isoSolid and no prerequisites.
            //
            // Convention MEASURED two ways rather than inherited from the neighbours, in the repo's
            // own V8: the bearing of each rig's OWN +X, taken between anchors at equal y AND equal z
            // (winchPort/winchStbd on the 30, helmPort/helmStbd on the 88), steps −45.0000° seven
            // times; and bowRoller projects 147.84 px (30) / 448.00 px (88) WEST at cell 2, which
            // their own `order` array labels 'E'. ⚠️ A bearing off the bow roller ALONE is
            // incoherent — it sits 2.044 m up, and un-squashing that height by sin(elev) gives steps
            // summing to 330° over seven instead of 315°. See RigCatalog.SailKit and
            // docs/art/spikes/sail-rig-kit/probe-record.md.
            new Snapshot("sloop30", "docs/art/rigs/sail-rig-kit/sloop-30/sloopIsoRig.js",
                         "SloopIso", AzimuthConvention.CounterClockwise),
            new Snapshot("sloop88", "docs/art/rigs/sail-rig-kit/sloop-88/sloop88IsoRig.js",
                         "Sloop88Iso", AzimuthConvention.CounterClockwise),
            // Added by the gas station kit (2026-08-20). The sales floor inside the storefront. Its
            // ONE prerequisite is the shell, whose own prerequisites bring the grade table and the
            // turntable up in front of it — so installing this key alone stands the whole kit up in
            // the only order that works. Not a peer of the shell and not a cycle: the room asks the
            // shell for shell(size) and paints into cell('store', size), and it throws BY NAME when
            // the shell is absent, which makes it the one dependency in this kit that fails loudly.
            new Snapshot("stationInterior", "docs/art/rigs/gas-station-rig/rig/stationInteriorRig.js",
                         "StationInterior", AzimuthConvention.Clockwise, "gasStation"),
            // Added by the dialogue bubble kit (#561). ⚠️ The prerequisite is the SHIPPING character
            // rig, not the kit's harness copy — the kit's characterIsoRig6/headIsoRig3/eyeIsoRig
            // duplicates are byte-identical today and a test keeps them that way; depending on
            // "character" means the mouth probe adjudicates the rig the game actually runs, and it
            // drags characterHead/characterEye in through character's own declared prerequisites.
            // TalkCue draws its emote markers, so it wants the same canvas shim the bubble rig does.
            new Snapshot("talkCue", "docs/art/rigs/dialogue-bubble-kit/Art/talkCueRig.js",
                         "TalkCue", AzimuthConvention.Clockwise, "character"),
            // Added by the tavern hand props (2026-12-13): the props rig 12's tavern clips hold, painted by rig 12
            // (its prerequisite; the held bake reads its cell, scale and light off CharacterIso12).
            new Snapshot("tavernStageProps", "docs/art/rigs/character/rig12-tavern-stage-clips/Art/tavernStageProps.js",
                         "TavernStageProps", AzimuthConvention.Clockwise, "characterRig13"),
            // Added by the cafe's serving (2026-12-31): what its clips hold, painted by rig 13 as the tavern's are.
            new Snapshot("cafeProps", "docs/art/rigs/character/rig13/Art/cafeProps.js",
                         "CafeProps", AzimuthConvention.Clockwise, "characterRig13"),
            new Snapshot("tavernProps", "docs/art/rigs/character/rig13/Art/tavernProps.js",
                         "TavernProps", AzimuthConvention.Clockwise, "characterRig13"),
            // Added for work out of doors (2026-12-31): rig 13's yard things, and three of its tools as held props.
            new Snapshot("yardProps", "docs/art/rigs/character/rig13/Art/yardProps.js",
                         "YardProps", AzimuthConvention.Clockwise, "characterRig13"),
            new Snapshot("yardTools", "docs/art/rigs/character/rig13-yard-tools/Art/yardTools.js",
                         "YardTools", AzimuthConvention.Clockwise, "characterRig13", "yardProps"),
            new Snapshot("trap", "docs/art/rigs/deck-loop-kit/Art/trapIsoRig.js",
                         "TrapIso", AzimuthConvention.Clockwise, "deckIsoSolid"),
            new Snapshot("trapFauna", "docs/art/rigs/deck-loop-kit/Art/trapFaunaRig.js",
                         "TrapFauna", AzimuthConvention.Clockwise, "deckIsoSolid", "catchKit", "crustacean"),
            new Snapshot("utilityIso", "docs/art/rigs/iso-rig-pack/utility-iso/utilityIsoRig.js",
                         "UtilityIso", AzimuthConvention.CounterClockwise),
            new Snapshot("wharfBuilding", "docs/art/rigs/wharfBuildingRig.js",
                         "WharfBuilding", AzimuthConvention.CounterClockwise, "buildingLifecycle"),
            // Added by the wharf buildings pass 2, drop 13, beside pass 1 (which keeps its row). The
            // prerequisites are the README's load order: coastalPass brings interiorProp first.
            new Snapshot("wharfBuilding2", "docs/art/rigs/wharf-building-kit-v2/wharfBuildingRig2.js",
                         "WharfBuilding2", AzimuthConvention.CounterClockwise,
                         "coastalPass", "buildingLifecycle", "wharfBuilding2Geometry"),
            // Wharf buildings pass 2, drop 13: non-directional geometry library.
            new Snapshot("wharfBuilding2Geometry", "docs/art/rigs/wharf-building-kit-v2/wharfBuildingRig2.geo.js",
                         "WharfBuildingGeo2", AzimuthConvention.Clockwise),
            new Snapshot("wharfDecor", "docs/art/rigs/iso-rig-pack/wharf-decor-iso/wharfDecorRig.js",
                         "WharfDecor", AzimuthConvention.CounterClockwise),
            new Snapshot("wharfIso", "docs/art/rigs/iso-rig-pack/wharf-kit-iso/wharfIsoRig.js",
                         "WharfIso", AzimuthConvention.CounterClockwise),
            // Added by wharf rig kit pass 2, drop 12; raster convention measured from its G-buffer.
            new Snapshot("wharfRig2", "docs/art/rigs/wharf-rig-kit-v2/wharfRig2.js",
                         "WharfRig2", AzimuthConvention.CounterClockwise, "wharfRig2Geometry", "wharfRig2Families", "wharfRig2Verbs"),
            // Wharf rig kit pass 2, drop 12: non-directional family builders; unique completion marker.
            new Snapshot("wharfRig2Families", "docs/art/rigs/wharf-rig-kit-v2/wharfRig2.fam.js",
                         "WharfGeo2.FAMILIES", AzimuthConvention.Clockwise, "wharfRig2Geometry"),
            // Wharf rig kit pass 2, drop 12: non-directional geometry library.
            new Snapshot("wharfRig2Geometry", "docs/art/rigs/wharf-rig-kit-v2/wharfRig2.geo.js",
                         "WharfGeo2", AzimuthConvention.Clockwise),
            // Wharf rig kit pass 2, drop 12: harbour composition uses the measured raster camera.
            new Snapshot("wharfRig2Kit", "docs/art/rigs/wharf-rig-kit-v2/wharfRig2.kit.js",
                         "WharfRig2Kit", AzimuthConvention.CounterClockwise, "wharfRig2"),
            // Wharf rig kit pass 2, drop 12: non-directional character interaction data.
            new Snapshot("wharfRig2Verbs", "docs/art/rigs/wharf-rig-kit-v2/wharfRig2.verbs.js",
                         "WharfVerbs2", AzimuthConvention.Clockwise, "wharfRig2Families"),
            // Added by the dooryard & landscaping kit (drop 2026-08-20, imported #604, baked here).
            // Standalone: its bed pieces WOULD compose with globalThis.Flowers/Shrubs if those were
            // loaded, but nothing this repo bakes from it is a bed and YardKit passes compose:false
            // explicitly, so declaring a prerequisite would only make the sheets depend on load order.
            // ⚠️⚠️ COUNTER-CLOCKWISE HERE CONTRADICTS THE KIT'S OWN SIDECAR, ON PURPOSE. The rig's
            // gameplay sidecar publishes contract.facings = [N,NE,E,SE,S,SW,W,NW] against its own dir
            // index; the MEASURED bearings of the face axis run the other way (N,NW,W,SW,S,SE,E,NE) and
            // the two agree only at dir 0 and dir 4. Flipping this row to Clockwise compiles, bakes and
            // ships eight good cells in reverse order — every fence in both regions facing inward with
            // no error anywhere. YardRegistrationProbe re-measures at every bake and refuses on a
            // disagreement with this line.
            new Snapshot("yardIso", "docs/art/rigs/village-return/yard-landscaping-kit/yardIsoRig.js",
                         "YardIso", AzimuthConvention.CounterClockwise, "coastalPass"),
        };

        // ---- the registration table ------------------------------------------------------------

        [Test]
        public void TheCatalogHoldsExactlyTheKeysMainDeclared()
        {
            var expected = Baseline.Select(s => s.Key).ToArray();
            var actual = RigCatalog.Entries.Keys.ToArray();

            var lost = expected.Except(actual, StringComparer.Ordinal).ToArray();
            Assert.That(lost, Is.Empty,
                $"The split DROPPED {lost.Length} rig(s): {string.Join(", ", lost)}. Every key here " +
                "was registered on main — a kit file was left out of the move, lost its " +
                "[RigContribution] attribute, or never compiled into the assembly.");

            var added = actual.Except(expected, StringComparer.Ordinal).ToArray();
            Assert.That(added, Is.Empty,
                $"The catalog registers {added.Length} key(s) this table does not know: " +
                $"{string.Join(", ", added)}. If a NEW kit landed, add its row to Baseline (sorted by " +
                "key). If it did not, a key was mistyped in the move and the old one is gone.");
        }

        [Test]
        public void EveryEntryCarriesTheValuesMainDeclared()
        {
            foreach (var want in Baseline)
            {
                var got = RigCatalog.Get(want.Key);   // throws on an unknown key

                Assert.That(got.ScriptPath, Is.EqualTo(want.ScriptPath),
                    $"'{want.Key}' points at a different rig source than it did on main. Nothing " +
                    "downstream checks this path against the key — it bakes whatever it loads.");
                Assert.That(got.GlobalName, Is.EqualTo(want.GlobalName),
                    $"'{want.Key}' installs a different global than it did on main.");
                Assert.That(got.DeclaredConvention, Is.EqualTo(want.Convention),
                    $"'{want.Key}' changed handedness. Every one of these was MEASURED from rendered " +
                    "pixels; flipping one mirrors all eight cells of every piece in the kit.");
                CollectionAssert.AreEqual(want.Prerequisites, got.Prerequisites,
                    $"'{want.Key}' declares different prerequisites, or declares them in a different " +
                    "order. Order is the depth-first install order, and a missing prerequisite mostly " +
                    "does not throw — it renders the wrong art.");
            }
        }

        [Test]
        public void EveryPrerequisiteResolvesToARegisteredKey()
        {
            foreach (var pair in RigCatalog.Entries)
            {
                foreach (string prerequisite in pair.Value.Prerequisites)
                {
                    Assert.That(RigCatalog.Entries.ContainsKey(prerequisite), Is.True,
                        $"'{pair.Key}' names '{prerequisite}' as a prerequisite, but no kit file " +
                        "registers that key. Prerequisites cross file boundaries by design (fuel and " +
                        "navBuoy both ride the deck loop's turntable), so a kit file removed or " +
                        "renamed on its own breaks a sibling — at bake time, not here.");
                }
            }
        }

        // ---- the assembly itself ---------------------------------------------------------------

        [Test]
        public void TheCatalogIsAssembledFromSeveralKitFiles()
        {
            var contributions = Contributions();

            Assert.That(contributions, Is.Not.Empty,
                "No [RigContribution] methods were found on RigCatalog at all. Either the reflection " +
                "below stopped matching the attribute, or the catalog was folded back into one file.");
            Assert.That(contributions.Count, Is.GreaterThan(1),
                $"Only {contributions.Count} contribution(s). The catalog is split per kit precisely " +
                "so two kit PRs cannot collide on one block; one file means the collision is back.");
        }

        [Test]
        public void NoTwoKitFilesRegisterTheSameKey()
        {
            var owner = new Dictionary<string, string>(StringComparer.Ordinal);
            int registered = 0;

            foreach (var contribution in Contributions())
            {
                foreach (var pair in contribution.Value)
                {
                    registered++;
                    if (owner.TryGetValue(pair.Key, out string first))
                    {
                        Assert.Fail(
                            $"'{pair.Key}' is registered by BOTH {first}() and " +
                            $"{contribution.Key}(). A dictionary initializer would have kept the last " +
                            "one silently and baked one kit's art for the other.");
                    }

                    owner[pair.Key] = contribution.Key;
                }
            }

            Assert.That(registered, Is.EqualTo(RigCatalog.Entries.Count),
                $"The kit files register {registered} entries but the catalog holds " +
                $"{RigCatalog.Entries.Count}. A registration is being swallowed on the way in.");
        }

        [Test]
        public void TheAssembledCatalogDoesNotDependOnContributionOrder()
        {
            // Fold the same contributions in REVERSE — if any part of the result depended on the
            // order reflection happens to return methods in, this is where it shows.
            var reversed = new Dictionary<string, RigEntry>(StringComparer.Ordinal);
            var contributions = Contributions();
            for (int i = contributions.Count - 1; i >= 0; i--)
            {
                foreach (var pair in contributions[i].Value) reversed[pair.Key] = pair.Value;
            }

            CollectionAssert.AreEquivalent(RigCatalog.Entries.Keys, reversed.Keys,
                "Folding the kit files in the opposite order produced a different key set.");

            foreach (var pair in reversed)
            {
                var live = RigCatalog.Get(pair.Key);
                Assert.That(live.ScriptPath, Is.EqualTo(pair.Value.ScriptPath), pair.Key);
                Assert.That(live.GlobalName, Is.EqualTo(pair.Value.GlobalName), pair.Key);
                Assert.That(live.DeclaredConvention, Is.EqualTo(pair.Value.DeclaredConvention), pair.Key);
            }

            // And the catalog reads back in one fixed order regardless, which is what keeps the
            // "Known: …" list in RigCatalog.Get's exception the same on every machine.
            var keys = RigCatalog.Entries.Keys.ToArray();
            CollectionAssert.AreEqual(keys.OrderBy(k => k, StringComparer.Ordinal).ToArray(), keys,
                "Entries enumerates in an order that depends on how the kit files were folded.");
        }

        // ---- reflection over the kit files -------------------------------------------------------

        /// <summary>
        /// Every <c>[RigContribution]</c> method on <see cref="RigCatalog"/>, invoked, keyed by method
        /// name and sorted by it.
        ///
        /// <para>The methods and the attribute are private — deliberately, since the attribute is
        /// wiring and not API. Reading them by reflection is the only way to see what each FILE
        /// contributed rather than what the assembled catalog ended up with, and "what each file
        /// contributed" is exactly what the duplicate-key test needs. <c>CustomAttributeData</c> reads
        /// the metadata without instantiating the attribute, so a private attribute type is fine.</para>
        /// </summary>
        static List<KeyValuePair<string, IReadOnlyList<KeyValuePair<string, RigEntry>>>> Contributions()
        {
            var found = new List<KeyValuePair<string, IReadOnlyList<KeyValuePair<string, RigEntry>>>>();

            foreach (var method in typeof(RigCatalog).GetMethods(
                         BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic |
                         BindingFlags.DeclaredOnly))
            {
                bool marked = CustomAttributeData.GetCustomAttributes(method)
                    .Any(d => d.AttributeType.Name == "RigContributionAttribute");
                if (!marked) continue;

                var entries = method.Invoke(null, null) as IEnumerable<KeyValuePair<string, RigEntry>>;
                Assert.That(entries, Is.Not.Null,
                    $"RigCatalog.{method.Name}() is marked [RigContribution] but did not return its " +
                    "entries.");

                found.Add(new KeyValuePair<string, IReadOnlyList<KeyValuePair<string, RigEntry>>>(
                    method.Name, entries.ToList()));
            }

            found.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
            return found;
        }
    }
}

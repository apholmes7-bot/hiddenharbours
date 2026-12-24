# Fleet finish 1: intake note

Twenty hulls rebuilt on the hull layout: the Cape boat, the punt, and the eighteen lobster boats from one family rig.
Everything is in `docs/art/rigs/fleet-finish-1/`. Today's rigs, sidecars and tests are untouched. **One boat at a time goes into the game**;
the punt is the easiest, then Monique's boat, then the Cape boat.

Build: `node docs/art/rigs/fleet-finish-1/checks/build.cjs`. Walk files: `checks/hull-walk.mjs --write`. Check: `checks/check.cjs --prove`.
Pictures: `checks/sheets.mjs`.

## What each boat asks of the game

| Boat | Rig in `src/`, hull id | What must change |
|---|---|---|
| Cape boat | `capeIslanderIsoRig.js`, `cape_islander` | Bake from the new file; read `gameplay/capeIslanderIsoRig.cape_islander.walk.json` in place of the old sidecar; door hinged, was sliding; room, cuddy and lamps from the rig. |
| Monique's boat | `lobsterBoatVariantsIsoRig.js`, `lobster_inshore_hardtop_northumberland` | The same, with her walk file. No cuddy room: she sleeps on the bench in the wheelhouse (`bunk`). |
| Other inshore, 5 | same rig, `lobster_inshore_*` | The same as Monique's. The two Fundy boats have a chair on an arm from the counter, since the house is too short for a post. |
| Standard, 6 | same rig, `lobster_standard_*` | The same as Monique's. |
| Offshore, 6 | same rig, `lobster_offshore_*` | The same, and these keep a cuddy with a berth across the bow (`bunk`); the wheelhouse bench is `bunk_bench`. |
| Punt | `puntIsoRig.js`, `punt_iso` | Bake from the new file; an open boat, so no room; `motorFaces` and `oarFaces` give the outboard and the oars as faces, drawn as today. |

For all twenty:

- **Level numbers.** Today: hull 0, cockpit 1, foredeck 2, house 3, cuddy 4, rigging 5. New, as the hull layout asks: hull 0, main_deck 1, house 2, bridge 3, below 4, rigging 5, foredeck 6, top 7. Anything that lifts the roof or hides the skipper by number must read `geometry().cutaway`.
- **Doors.** Today's slide. The new ones hang on the port jamb and swing aft to 96 degrees; `house.door.keepClear` is the swept ground, `clearAt` when a man fits through.
- **Rooms.** The room is `interiorFaces()`, inside the rig. The names the separate room rig reads are gone: Cape `HOUSE`, `loft`; lobster `houseOf`, `loftOf`, `interiorEnv`, `gameplayGeometry`. `LEVEL_IDS` is now `LV`.
- **Lamps.** `geometry().lamps` gives each lamp's point and what holds it. Port, starboard, masthead and stern lamps are at today's points. The deck lamp under the after eave and the cabin lamp were lights with no fitting, and now have one.
- **Wear.** `wear: { grime, finish, paint }`, clean unless told. The steps are the fleet's own.
- **Flat tones.** No dots and no outline. The outline is off by default, as on the newest hulls.
- **New `DerivedFromRigSha256`** in each deck, hull mesh, pot stowage and deck gear asset that names one of these rigs.

## Points that moved

None that the game places things by: helm, chair, hauler, tubs, lamps, door, motor clamp, oars, painter and stern rings are where they are today at all eight headings (the check holds them to 0.6 px).
So pull requests 1820 and 1821 should need no point moved; they were not opened for this kit, only the points compared. Three things a dash or a mounting should know:

- the Cape boat's console is shallower, so that a man can pass in front of it to the cuddy: y 1.70 to 2.06;
- a pot table (**proposal**) stands inboard of the hauler on the lobster boats and the Cape boat, so the man hauling stands about 0.4 m inboard of the hauler;
- the Cape boat's stem now leans aft below the rail, 0.24 m at the foot. Length over all, beam, draught and floating line are the same.

New names, all **proposal**: `pot_table`, `bait`, `stowed_pots`, `washboard_steps`, `chair`, `cooler`, `pantry_locker`, `prep`, `row_seat`.

## Tests that hold the old bytes or numbers

- **Punt**: `PuntGoldenMasterTests`, `PuntSheetSliceTests`, `OutboardPropMeshAcceptanceTests`, `HullLiningSeaGuardTests`, `HullPropFleetWearerTests`, `TillerStationTests`, `RigMeshExtractionTests`, `JsRigInterpreterSpikeTests`, `V8RigInterpreterSpikeTests`.
- **Cape boat**: `CapeIslanderSheetSliceTests`, `CapeIslanderFacingTests`, `IsoFacetCapeEndToEndTests`, `HelmStationImportTests`, `SkipperOcclusionSlotTests`, `BoatCabinDoorLeafTests`, `BoatCabinWalkMathTests`, `BoatCabinEntryLandingTests`, `BoatBunkTests`, `IntroCabinDoorwayReplayTests`, `IntroCabinPassagePlayTests`.
- **Lobster boats**: `LobsterVariantRigTests`, `RigMeshVariantExtractionTests`, `FleetDeckOccupancyTableTests`, `EveryHullOpensTheRoomHerWheelStandsInTests`, `EveryHelmStandKnowsTheRoomItIsInTests`, `EveryInteriorHullReachesItsDoorFromItsStandTests`, `FullMeshInteriorRenderTests`, `ConvertedInteriors`, `BoatCabinJourneyPlayTests`.
- **All**: `RigCatalogAssemblyTests`, `DeckSidecarImportParityTests`, `DeckSidecarReaderTests`, `BoatLampAnchorTests`, `BoatInteriorS0LedgerTests`, `BoatInteriorDefShapeTests`, `HullLevelTagBakeTests`, `HullMeshFleetTests`, `BoatWindowPaneTests`, `BoatWindowGlowPlayTests`, `BoatLampRegimePlayTests`.

This list was made by searching for the rigs' names, not by running the tests. `FleetFlotationTableTests` should hold: the draughts are unchanged.

## Known limits

- Twelve lobster boats (inshore and standard) lose the cuddy room they have today: with the console amidships there is no way past it to a door forward. The space is a store under the fore hatch.
- The washboards beside the lobster boats' houses pinch to about 0.15 m (0.33 to 0.49 m on the Fundy boats). The walk lets a man shuffle past; the figures' shoulders are wider than that.
- The Cape boat's door is today's, 1.62 m high: most figures must stoop, and there is no stooping clip.

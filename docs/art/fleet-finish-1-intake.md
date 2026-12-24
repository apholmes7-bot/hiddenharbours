# Fleet finish 1: intake note

Twenty-four hulls rebuilt on the hull layout: the Cape boat, the punt, the eighteen lobster boats from one family rig, the console skiff, the second sport skiff and the two inflatables.
Everything is in `docs/art/rigs/fleet-finish-1/`. Today's rigs, sidecars and tests are untouched. **One boat at a time goes into the game**;
the punt and the console skiff are the easiest, then Monique's boat, then the Cape boat.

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

| Console skiff | `consoleIsoRig.js`, `console_iso` | Bake from the new file and read her walk file. The wheel and the outboard stay layers of their own (`wheelFaces`, `motorFaces`). She has no row in the flotation table; she needs one, at her own waterline of 0.21 m. |
| Second sport skiff | `sportSkiffMk2IsoRig.js`, `sport_skiff_mk2` | The same, with her walk file; twin outboards. Her aerial now stands upright by the hard top (x -0.56, y -0.70), her bow rail is 0.30 m high, was 0.34, and she carries four rods, was five. |
| Inflatables | `zodiacIsoRig.js`, `zodiac_hurricane` (7.3 m), `zodiac_frc` (6.5 m) | One rig, two walk files. The searchlight stays a layer; it now has a bracket on the arch. The lettering blocks on the collar are gone. |

The four open boats have one level to stand on and no room, door or cutaway roof. Their hard tops, awning and arch are on level 5 (rigging).

For all twenty-four:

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

New names on the open boats, all **proposal**: `console_locker`, `seat_cooler`, `seat_stern_bench` and `bow_line` on the console skiff, `console_locker` and `live_well` on the sport skiff, `ride` and `tow_post` on the inflatables. New names on the first twenty, all **proposal**: `pot_table`, `bait`, `stowed_pots`, `washboard_steps`, `chair`, `cooler`, `pantry_locker`, `prep`, `row_seat`.

## Tests that hold the old bytes or numbers

- **Punt**: `PuntGoldenMasterTests`, `PuntSheetSliceTests`, `OutboardPropMeshAcceptanceTests`, `HullLiningSeaGuardTests`, `HullPropFleetWearerTests`, `TillerStationTests`, `RigMeshExtractionTests`, `JsRigInterpreterSpikeTests`, `V8RigInterpreterSpikeTests`.
- **Cape boat**: `CapeIslanderSheetSliceTests`, `CapeIslanderFacingTests`, `IsoFacetCapeEndToEndTests`, `HelmStationImportTests`, `SkipperOcclusionSlotTests`, `BoatCabinDoorLeafTests`, `BoatCabinWalkMathTests`, `BoatCabinEntryLandingTests`, `BoatBunkTests`, `IntroCabinDoorwayReplayTests`, `IntroCabinPassagePlayTests`.
- **Lobster boats**: `LobsterVariantRigTests`, `RigMeshVariantExtractionTests`, `FleetDeckOccupancyTableTests`, `EveryHullOpensTheRoomHerWheelStandsInTests`, `EveryHelmStandKnowsTheRoomItIsInTests`, `EveryInteriorHullReachesItsDoorFromItsStandTests`, `FullMeshInteriorRenderTests`, `ConvertedInteriors`, `BoatCabinJourneyPlayTests`.
- **Console skiff, sport skiff, inflatables**: `SkiffSheetSliceTests`, `HullLiningSeaGuardTests`, `HullFittingWindowTests`, `BoatFacingDepictedHeadingTests`, `WakeSternOffsetRigTests`, `MountedRockPoseTests`, `FleetFlotationTableTests`, `BoatHullPresenterSeamTests`, `PilotableFleetContentTests`, `NineMileCreekFleetPaintTests`, `HullTrimRuleTests`, `FleetDeckOccupancyTableTests`, `FleetPackHullTests`, `IsoFacetFleetPackAcceptanceTests`, `RigMeshVariantExtractionTests`, `JsRigInterpreterSpikeTests`, `V8RigInterpreterSpikeTests`, `NineMileCreekWharfPaintPlayTests`, `PilotableFleetPlayTests`.
- **All**: `RigCatalogAssemblyTests`, `DeckSidecarImportParityTests`, `DeckSidecarReaderTests`, `BoatLampAnchorTests`, `BoatInteriorS0LedgerTests`, `BoatInteriorDefShapeTests`, `HullLevelTagBakeTests`, `HullMeshFleetTests`, `BoatWindowPaneTests`, `BoatWindowGlowPlayTests`, `BoatLampRegimePlayTests`.

This list was made by searching for the rigs' names, not by running the tests. `FleetFlotationTableTests` should hold: the draughts are unchanged.

## Known limits

- Twelve lobster boats (inshore and standard) lose the cuddy room they have today: with the console amidships there is no way past it to a door forward. The space is a store under the fore hatch.
- The washboards beside the lobster boats' houses pinch to about 0.15 m (0.33 to 0.49 m on the Fundy boats). The walk lets a man shuffle past; the figures' shoulders are wider than that.
- The Cape boat's door is today's, 1.62 m high: most figures must stoop, and there is no stooping clip.
- Console skiff: 0.43 m between the post and the console, so the wheel is taken from behind the post. A man standing up under her awning, or under the sport skiff's hard top, puts his head through it: both heights are today's.
- Inflatables: only the after deck can be walked. The chair is 0.34 m off the wheel's middle, as today, so his hands do not meet the rim.
- Sport skiff: the sole ahead of the console is left out of the walk; it is too narrow beside the hard top's legs.

## Study: the cabin forward kept, with the console to one side

A drawing only: the finished boats are not changed. `checks/study-side-helm.mjs` draws `review/study-inshore-plan.png`, `review/study-standard-plan.png` and the two pictures in `review/4x/`.

| | Inshore, 8.6 m | Standard, 12 m |
|---|---|---|
| Helm stand moves to starboard | 0.40 m | 0.50 m |
| Chair and wheel move to starboard | 0.41 m | 0.50 m |
| Way through, wide by high | 0.52 by 1.45 m | 0.60 by 1.60 m |
| Cabin sole, above the wheelhouse sole | 0.30 m | 0.15 m |
| Headroom in the cabin | 1.15 to 1.21 m | 1.45 to 1.58 m |
| Bench across the bow, at its after edge | 0.21 m | 0.52 m |

What it costs: the wheelhouse bench goes, the cooler goes to port, and the helm is no longer on the middle line.
What it gives: a place to crouch on the inshore boat, a place to stoop on the standard one. **Neither has room for a berth**; the bow is too narrow. A step down, as on the offshore boats, leaves no floor at all, so both need a step up.
A true cabin with a berth would need the front of the wheelhouse moved aft, which changes how the boats look from outside.
Advice: keep the store as finished on both.

What in the game reads the helm point (`BoatDeckDef.HelmStationLocalMeters`, filled from the rig's `helmStand` by `DeckSidecarImporter` and `HullWalkSidecarImporter`):

- `ControlSwitcher`: where the player stands to take the wheel, and where he is put;
- `DeckRiderVisual` and `DeckWalkController`: how the helmsman is drawn, and which floor and room the helm is on;
- `BoatCutaway`: which room opens when he is at the wheel;
- `ArrivalOpening`: where the skipper stands at his wheel in the opening scene;
- `MooredBoat`: where a skipper stands aboard his moored boat, aft of the helm and in line with it;
- `CabinLightSwitchRule`: where the cabin light switch is; `DeckSetDownHost`: no gear may be put down on the helm.

All of these take a point off the middle line without new code. The two deck assets must be imported again, and the opening looked at. `HelmStationImportTests`, `HullWalkImportParityTests`, `MooredSkipperStandTests`, `EveryHelmStandKnowsTheRoomItIsInTests`, `EveryHullOpensTheRoomHerWheelStandsInTests`, `SkipperOcclusionSlotTests`, `IntroCabinDoorwayPlayTests` and `HelmAtTheBankedBerthPlayTests` read it too. Read from the code, not tried in the game.

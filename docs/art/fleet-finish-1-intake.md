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
| Console skiff | `consoleIsoRig.js`, `console_iso` | Bake from the new file and read her walk file. The wheel and the outboard stay layers of their own (`wheelFaces`, `motorFaces`). She has no row in the flotation table; she needs one, at her own waterline of 0.21 m. **Her awning is 0.38 m higher than today**, so that everybody stands under it; legs and lantern go with it. |
| Second sport skiff | `sportSkiffMk2IsoRig.js`, `sport_skiff_mk2` | The same, with her walk file; twin outboards. Her aerial now stands upright by the hard top (x -0.56, y -0.70), her bow rail is 0.30 m high, was 0.34, and she carries four rods, was five. **Her hard top is 0.31 m higher than today**; legs, lantern, deck lamp, aerial, dome and rods go with it. |
| Inflatables | `zodiacIsoRig.js`, `zodiac_hurricane` (7.3 m), `zodiac_frc` (6.5 m) | One rig, two walk files. The searchlight stays a layer; it now has a bracket on the arch. The lettering blocks on the collar are gone. **Seat and wheel are in line**: see below. |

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

On the rigs of the first twenty boats, none: helm, chair, hauler, tubs, lamps, door, motor clamp, oars, painter and stern rings are where they are today at all eight headings (the check holds them to 0.6 px). On the open boats these moved on purpose; the check holds them to the new place (`SHIFT` in `checks/check.cjs`):

| Boat | Point | Today | New |
|---|---|---|---|
| Console skiff | lantern on the awning (`navMounts.mast`) | z 2.435 | z 2.815 |
| Console skiff | `helmSeat`, the chair | y -0.86 | y -0.76; the seat's front edge stays, its back comes forward |
| Second sport skiff | wheel (`wheelHub`) | y -0.36, z 1.10 | y -0.48, z 1.25, on a longer column; the chair stays |
| Second sport skiff | `pilotStand` | y -0.62 | y -0.74 |
| Second sport skiff | lantern on the hard top (`navMounts.mast`) | z 2.606 | z 2.916 |
| Second sport skiff | deck lamp under the after edge | z 2.087 | z 2.422 |
| Inflatable, 7.3 m | wheel | x 0, z 1.02 | x 0.36, z 1.10, in a housing on the console's starboard shoulder |
| Inflatable, 7.3 m | `helmSeat`, `pilotStand`, `jockeySeats` | x 0.34 | x 0.36, where the seats are drawn and where the game has them |
| Inflatable, 6.5 m | wheel | z 1.02 | z 1.14, still on the middle line |
| Inflatable, 6.5 m | `helmSeat` | 0.34, 0.116, 1.093 | 0, -0.064, 0.953: the middle of the bench, where the game already has the helm |
| Inflatable, 6.5 m | `pilotStand` | x 0.34 | x 0 |

The lantern points are held by the lamp rows of `ConsoleIsoHullMesh.asset` and `SportSkiffMk2IsoHullMesh.asset`: bake them again. The wheel of both inflatables is a little larger (0.17 m) and tipped 12 degrees, so that the hands of all thirty figures land on the rim. On the console skiff and the sport skiff the wheel keeps its size and is tipped 12 degrees the same way (14 and 12 the other way today); the console skiff's hub has not moved. The sport skiff's cushions and post are 0.12 m shorter in front, so that there is as much room to stand as before. The wheels are part of what must be baked again.

### The helm point the game stores

**Decided: these boats keep storing the point they store today**; on the Cape boat, the eighteen lobster boats and the console skiff that is the place where the helmsman **stands**, not his chair. The walk files carry it, and the game's importer needs no change:

- `anchors.helm`, which `HullWalkSidecarImporter` stores as `BoatDeckDef.HelmStationLocalMeters`, is today's stored point to the millimetre on all twenty-four boats, so reading the new files moves nothing. The check holds it against the deck assets (`stored`);
- `anchors.helmSeat` is the chair (all but the punt, whose `helm` is her thwart), `anchors.pilot` the standing place on the floor.

The punt, the sport skiff and the inflatables store a seat today and go on doing so. On the inflatables the stored height is today's, 0.075 and 0.035 m under the new cushion.

**One line to carry over at intake**: `checks/hull-walk.mjs` here takes the chair from `helmSeat` when it is there. `tools/rig-recipes/hull-walk.mjs` takes it from `helm`; when these boats are added there it needs the same (`an.helmSeat || an.helm`, twice in `fit`), or it will seat the figures at the standing place. `docs/art/hull-layout-spec.md` calls `anchors.helm` the helm seat; these boats are the exception.

What reads the stored point:

- `ControlSwitcher`: where the player stands to take the wheel, and where he is put;
- `DeckRiderVisual` and `DeckWalkController`: how the helmsman is drawn, and which floor and room the helm is on;
- `BoatCutaway`: which room opens when he is at the wheel;
- `ArrivalOpening`: where the skipper stands at his wheel in the opening scene;
- `MooredBoat`: where a skipper stands aboard his moored boat, aft of the helm and in line with it;
- `CabinLightSwitchRule`: where the cabin light switch is; `DeckSetDownHost`: no gear may be put down on the helm.

Tests that read it: `HelmStationTests`, `HelmStationImportTests`, `HullWalkImportParityTests`, `MooredSkipperStandTests`, `EveryHelmStandKnowsTheRoomItIsInTests`, `EveryHullOpensTheRoomHerWheelStandsInTests`, `SkipperOcclusionSlotTests`, `SeatedHelmContractTests`, `IntroCabinDoorwayPlayTests`, `HelmAtTheBankedBerthPlayTests`. All this is read from the code, not tried in the game.

Pull requests 1820 and 1821 were not opened for this kit; no stored helm point moves for them. Three things a dash or a mounting should know:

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
- Console and sport skiff: the place between seat and wheel is narrow, as today, so the wheel is taken from behind the seat. Standing upright there, 24 of the thirty figures touch nothing on the console skiff (24 today) and 23 on the sport skiff (21 today); the widest is 0.06 and 0.09 m too deep and leans on the cushion.
- Inflatables: only the after deck can be walked. On the larger one the wheel is partly hidden behind the seat backs from most sides.
- Sport skiff: the sole ahead of the console is left out of the walk; it is too narrow beside the hard top's legs.

## Study, decided against: the cabin forward kept, with the console to one side

**The director chose to leave the inshore and standard lobster boats as finished, with a store forward and no cabin.** The study is kept as a record. It is a drawing only: the finished boats were never changed. `checks/study-side-helm.mjs` draws `review/study-inshore-plan.png`, `review/study-standard-plan.png` and the two pictures in `review/4x/`.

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

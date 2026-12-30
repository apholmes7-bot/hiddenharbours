# Cargo fleet 1 intake

For the game side. The art is in `docs/art/rigs/cargo-fleet-1/`. **Nothing here has been run in the game**: no editor, no graphics card and no C# were at hand. The rows below are proposals written against main at `4f6b929e`. `checks/pages.mjs` in the kit writes this file.

## Is she ready?

A ship is ready when she has rooms, a walk, and every line of the layout checker passes.

| Ship | Rooms | Layout checker | Ready |
|---|---|---|---|
| Coastal packet | 18 | 33 of 34; B20 waits for the old file to go | yes, once the old gameplay file is removed |
| Gas tanker | 37 | 33 of 34; B20 waits for the old file to go | yes, once the old gameplay file is removed |
| Cargo ship | 31 | 34 of 34 | yes |
| Oil products ship | 32 | 34 of 34 | yes |
| Island coaster | 13 | 34 of 34 | yes |
| Container coaster | 24 | 34 of 34 | yes |
| Refrigerated ship | 26 | 34 of 34 | yes |
| Fuel coaster | 13 | 34 of 34 | yes |

## Decided by the owner, 2026-12-23

- **The three ships over the weight aim stay as drawn** until they have been seen running in the game. Trim them only if they prove slow.
- **The port changes, not the gas tanker.** Her manifold stays where it is; the big port gets one taller loading arm to reach it, 8.43 m over the resting water.
- **No ship longer than 110 m** until the big ports exist.
- **The flame over a wave stays** on the gas tanker's sides.

## Order to take them in

Each step is whole on its own. Start with the small new ones: they touch no existing ship.

1. Island coaster. 2. Fuel coaster. 3. Refrigerated ship. 4. Container coaster, with the box pieces. 5. Oil products ship. 6. Cargo ship. 7. Coastal packet, in place. 8. Gas tanker, in place: last, because her pixel scale changes.

## Rows for the fleet table (`HullMeshFleet`)

| Key | Rig file | Global | Mesh id | Hull id |
|---|---|---|---|---|
| `coastalPacket` | `coastalPacketIsoRig.js` | `CoastalPacketIso` | `hullmesh.coastal_packet_iso` | `boat.coastal_packet` |
| `tanker` | `tankerIsoRig.js` | `TankerIso` | `hullmesh.tanker_iso` | `boat.tanker` |
| `cargoShip` | `cargoShipIsoRig.js` | `CargoShipIso` | `hullmesh.cargo_ship_iso` | `boat.cargo_ship` |
| `oilProductsShip` | `oilProductsShipIsoRig.js` | `OilProductsShipIso` | `hullmesh.oil_products_ship_iso` | `boat.oil_products_ship` |
| `islandCoaster` | `islandCoasterIsoRig.js` | `IslandCoasterIso` | `hullmesh.island_coaster_iso` | `boat.island_coaster` |
| `containerCoaster` | `containerCoasterIsoRig.js` | `ContainerCoasterIso` | `hullmesh.container_coaster_iso` | `boat.container_coaster` |
| `reeferShip` | `reeferShipIsoRig.js` | `ReeferShipIso` | `hullmesh.reefer_ship_iso` | `boat.reefer_ship` |
| `fuelCoaster` | `fuelCoasterIsoRig.js` | `FuelCoasterIso` | `hullmesh.fuel_coaster_iso` | `boat.fuel_coaster` |

Copy each rig to `docs/art/rigs/` when you take it, and count it in the test that counts that folder. The packet's and tanker's ids are unchanged.

## Flotation rows (`FleetFlotationTableTests`)

Draft is the walk's DWL, deck its cockpitZ, then the half-beam with the usual 1.126 margin rounded up, then the true half-beam.

```
["hullmesh.coastal_packet_iso"] = new Flotation("coastal packet", 1.90f, 5.00f, 5.86f, 5.20f),
["hullmesh.tanker_iso"] = new Flotation("gas tanker", 2.47f, 8.60f, 9.80f, 8.70f),
["hullmesh.cargo_ship_iso"] = new Flotation("cargo ship", 2.40f, 7.20f, 9.24f, 8.20f),
["hullmesh.oil_products_ship_iso"] = new Flotation("oil products ship", 2.24f, 6.20f, 8.11f, 7.20f),
["hullmesh.island_coaster_iso"] = new Flotation("island coaster", 1.10f, 3.05f, 4.28f, 3.80f),
["hullmesh.container_coaster_iso"] = new Flotation("container coaster", 2.13f, 6.00f, 8.00f, 7.10f),
["hullmesh.reefer_ship_iso"] = new Flotation("refrigerated ship", 1.86f, 5.60f, 6.65f, 5.90f),
["hullmesh.fuel_coaster_iso"] = new Flotation("fuel coaster", 1.22f, 2.95f, 4.62f, 4.10f),
```

The packet and tanker have no row there today. Theirs are given for completeness; their waterlines (1.90, 2.47) have not moved.

## Numbers for the hull records

| Ship | Length | Game draught | Ratio | Loaded waterline | Crew | Rated t | m³ | Air draught |
|---|---|---|---|---|---|---|---|---|
| Coastal packet | 60 | 5.0 | 2.63 | 3.03 | 10 | 620 | 811 | 17.10 |
| Gas tanker | 110 | 6.5 | 2.63 | 3.68 | 14 | 2,050 | 5,812 | 27.11 |
| Cargo ship | 108 | 6.3 | 2.63 | 3.80 | 14 | 2,200 | 1,938 | 23.58 |
| Oil products ship | 92 | 5.9 | 2.63 | 3.78 | 13 | 1,800 | 2,424 | 21.64 |
| Island coaster | 36 | 2.9 | 2.64 | 1.61 | 5 | 115 | 122 | 12.10 |
| Container coaster | 90 | 5.6 | 2.63 | 3.80 | 11 | 1,900 | 2,146 | 23.55 |
| Refrigerated ship | 74 | 4.9 | 2.63 | 2.15 | 11 | 200 | 383 | 18.27 |
| Fuel coaster | 42 | 3.2 | 2.62 | 2.11 | 5 | 260 | 328 | 11.51 |

Mass, power, drag, price and hold units for the six new ships are not proposed: they are the economy's and the handling side's to set. The packet and tanker keep theirs.

## Weight and memory

Aim: 16,000 triangles outside and 14,000 for the rooms.

| Ship | Outside | Rooms | Mesh, about | Preview cell |
|---|---|---|---|---|
| Coastal packet | 12,835 | 4,131 | 1.6 MB | 2240 x 2016 |
| Gas tanker | 19,808 (over) | 8,308 | 2.6 MB | 3904 x 3392 |
| Cargo ship | 20,246 (over) | 6,806 | 2.5 MB | 3776 x 3264 |
| Oil products ship | 17,114 (over) | 6,641 | 2.2 MB | 3264 x 2816 |
| Island coaster | 8,820 | 3,721 | 1.2 MB | 1440 x 1376 |
| Container coaster | 16,000 | 5,527 | 2.0 MB | 3200 x 2944 |
| Refrigerated ship | 13,826 | 6,217 | 1.9 MB | 2656 x 2400 |
| Fuel coaster | 9,887 | 3,750 | 1.3 MB | 1600 x 1440 |

The mesh size is worked out, not measured: 44 bytes a corner and 4 an index. The cell is only the preview's frame; do not bake sheets of these ships. For those over the aim I would drop, in this order: deck vents, the second fairleads and chocks, ladder rungs, stair rails, mast-house winches, pipe flanges.

## Old files to remove (this is checker line B20)

- `docs/art/rigs/gameplay/coastalPacketIsoRig.gameplay.json`
- `docs/art/rigs/gameplay/tankerIsoRig.gameplay.json`

Remove each in the same change that brings the new walk in. The older copies in `boat-interiors-kit`, `boat-cutaway-kit`, `boat-cutaway-kit-2` and `boat-cutaway-kit-5` draw rooms for the old hulls and stop fitting; nothing should read them for these two ships any more.

## The letters on the gas tanker

The owner asked for the "LPG" lettering to go. The new rig carries a flame over a wave instead. **The letters are still in the game** until she is taken in: they are in `docs/art/rigs/tankerIsoRig.js` (lines 357 to 359), in the old kit copies, and in the mesh baked from it. If she cannot come in soon, taking out those two `sideText` lines and baking again removes them.

## Anchors that moved

No published anchor name is gone. Metres, in the ship's frame. The old rigs also published their colour ramps (`HULL`, `WHITE` and so on; use `matsFor()`) and `HOUSE` (use `walk().house`). `BoatLampAnchorProbe` looks for `HOUSE` or `houseOf` and finds neither on any of these eight, so point it at the walk's `anchors.lamps`; check `BoatWindowProbe` too.

**Coastal packet**

| Anchor | Old | New |
|---|---|---|
| helm, the seat | (0.3, -20.4, 10.6) | (0.3, -20.94, 10.54) |
| helm, the feet | (0, -21.2, 10.02) | (0.3, -20.5, 10.03) |
| house door (middle, sill) | (-1.25, -17.8, 5) | (-1.25, -17.8, 5) |
| crane foot | (1.2, -16.6, 7.1) | (1.2, -16.2, 9.15) |
| hold middle | (0, 1.5, 6.4) | (0, 0.5, 6.62) |
| light: port | (-5.05, -20.6, 11.1) | (-5.32, -19.8, 10.75) |
| light: star | (5.05, -20.6, 11.1) | (5.32, -19.8, 10.75) |
| light: stern | (0, -29.55, 5.75) | (0, -30.18, 6.34) |
| light: mast | (0, 19.3, 19.15) | (0, 19.55, 14.15) |
| light: mast_aft (new) | - | (0, -22.3, 16.75) |

The tubs have not moved. The ladder to the boat deck is now a stair on the port side. Preview cell 2112 x 1760 to 2240 x 2016.

**Gas tanker**

| Anchor | Old | New |
|---|---|---|
| helm, the seat | (0.35, -34.6, 20.9) | (0.35, -32.52, 20.24) |
| helm, the feet | (0, -35.12, 19.72) | (0.35, -32.08, 19.73) |
| house door (middle, sill) | (0, -48.6, 11.6) | (2.76, -45.6, 11.6) |
| crane foot | (4.8, -22.6, 13.3) | (4.9, -23.1, 14) |
| manifold | (0, -20, 10.9) | (0, -20.2, 10.9) |
| funnel | (0, -47, 26.4) | (0, -44.4, 27) |
| tub 1 | (-7.1, -14, 8.6) | (-7.3, -14, 8.6) |
| tub 2 | (7.1, -14, 8.6) | (7.3, -14, 8.6) |
| tub 3 | (-7.1, 20, 8.6) | (-7.3, 16, 8.6) |
| tub 4 | (7.1, 20, 8.6) | (7.3, 16, 8.6) |
| tub 5 | (0, -52.5, 11.6) | (0, -49, 11.6) |
| light: port | (-8.5, -34.5, 21.15) | (-8.77, -31.4, 20.45) |
| light: star | (8.5, -34.5, 21.15) | (8.77, -31.4, 20.45) |
| light: stern | (0, -54.45, 12.85) | (0, -55.019, 12.98) |
| light: mast | (0, 37, 27.15) | (0, 34.2, 22.9) |
| light: range, now `mast_aft` as well | (0, -37.5, 30.85) | (0, -36.08, 28.63) |

Pixels a metre 16 to 32. Preview cell 1920 x 1600 to 3904 x 3392.

## Tests each change touches

Read from the test files, not run.

**Every new ship:** `FleetFlotationTableTests` (a row and the rig's file name), `FleetHullDefLadderTests` (the draught ratio), `BoardingRuleTests` (add her to the railed ships; each has ladders to the water on both sides), `FleetSpeedTableTests`, `FuelLadderTests`, `EveryItemHasASellerTests`, `BoatHullPresenterSeamTests`, the def identity ledger, and the test that counts rigs.

**Coastal packet:**
- `BoardingRuleTests.TheCoastalPacket_IsClimbedAndLeft_AtHerSternLadder` wants a ladder at the transom. Her ladders are now at her sides, at y -16.75, port and starboard. The test and the deck record have to change together.
- `HullMeshFleetTests` (the deck-line difference it allows her), `HullLevelTagBakeTests` (counts 92 faces under her deck), `BoatCabinEntryLandingTests` (a stored landing point), `BoatInteriorS0LedgerTests`, `BoatInteriorDefShapeTests`, `BoatInteriorKitchenTests`, `WakeSternOffsetRigTests` (reads her `const L` line, which is kept), `HelmBandFramingTests`.

**Gas tanker:** the same, and
- `HullMeshFleetTests.PxPerMetre_IsReadFromEachRigAndTheTankerIsNotTheFleetStandard`, `BoatInteriorDefShapeTests` and `BoatInteriorPlacementTests` all expect 16 pixels a metre. She is now 32.
- `BoardingRuleTests.TheTanker_IsBoardedFromTheWater_AtHerTwoPilotLadders_AndNowhereElse` should still hold: two ladders, a mirrored pair at y -13.00. Keep the ids `pilot_ladder_port` and `pilot_ladder_starboard` in the deck record; the walk calls them `boarding_port` and `boarding_star`.
- `HullLevelTagBakeTests` counts 56 faces under her poop. `DemoBuildTests` and `DemoContentClosureTests` name her old room pictures.

## Things to know before you bake

- **Hold floors are above the resting water** (coastal packet 2.05, cargo ship 2.55, island coaster 1.25, container coaster 2.16, refrigerated ship 2.02), because the sea would otherwise show through an open hold. The sea needs no mask for them at rest. Sink a loaded ship to her loaded waterline and it does.
- **Lift the crane or derrick before the covers move.** The rig poses both but does not force the order.
- **The gas tanker's manifold is 8.43 m over the resting water**; the port study's loading arms expect 5.3 to 6.0 m. The port gets one taller arm for her. The oil products ship's, at 5.66 m, suits them.
- **Cargo places** are at `anchors.cargo` in each walk. The pieces are never part of a hull.
- Side doors show a clear width near nothing in the character fit table. Every ship in the fleet does; the tool measures along one axis.
- Only one ship is called a tanker. The word is not in the oil products ship's row, so a search for "tanker" finds one hull.

## What my own checks do and do not say

The checks are in the kit's `checks/`. Four choices behind them are mine: the water colours used for contrast (day, grey and night), the level band is judged on the hull's own plating only, slivers of walk under 0.12 m² are left out, and a crane may touch its own rest while it starts to lift. No check says how a ship looks in the game's light, how she runs, or whether she is pleasant to steer.

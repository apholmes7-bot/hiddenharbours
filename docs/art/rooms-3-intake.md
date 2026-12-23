# Rooms 3, Cumberland and Rice Point: what the game side needs

Sources: `docs/art/rigs/cumberland-rooms-1/`, `docs/art/rigs/rice-point-rooms-1/`, `docs/art/rigs/resort-and-harbour-fittings-1/`. **None of this has been seen in the game.** It was drawn and
checked with Node: no Unity, no C#, no game test. Collisions, sorting, light and frame rate are all still to be checked there.

## The plan files

`plan/<building>.plan.json`, one a building, in **house metres**: origin the floor's centre, +y toward the building's own front door, +x to your left as you come in. `centreInOutsideMetres` is that
centre in the outside's own frame; `facing` and `onScreen` say how it stands. `faces`, `frame` and `sortsAt` are as seen on the screen.

![Four plan files drawn back over their pictures, one for each facing](rigs/cumberland-rooms-1/review/11-axes.png)

- **furniture:** `kit`, `key`, `picture` (ours) or `colourway` and `frame` (home furniture) or `options` and `faces` (shop fittings), `x`, `y`, `z`, `blocks` (its rectangle), `sortsAt`, `name`.
- **places:** where one sits, sleeps, cooks, washes, serves, browses. **lampsLit:** by name, for `evening` and `night`: what is under `night` stays on.
- **sets:** `closed`, `shut` (winter), `sheets` (house 4 as it stands today), `stripped` (the wharf house today). `takeAway` names the rows to remove, or everything. **festive** comes on top.
- **outsideDoors:** the drawn width and the clear opening. **windows:** those with `drawn: false` are in walls the camera does not see. `chosen: true` was measured nowhere.

## Order of drawing

1. The room picture, its ground point on the building's own ground point, lifted by the floor's height (upstairs also by `floorAboveGroundFloor`). 2. Rugs. 3. What hangs on the walls. 4. All else by `sortsAt`, people among it; a
piece with a `z` comes just after what it stands on. 5. **The strips** (`..._parts.png`), in the same sort: each partition alone, with its pivot and `sortsAt` in the manifest. They are cut for the one facing the building stands at.

## What blocks walking

Outer walls (0.30 m as today), `partitions`, stair `treads`, stairwell `hole`, everything in `fixed`, and `blocks` on each row. Every place was reached with the game's own foot, 0.70 m across on the squashed floor, on a
0.1 m grid. The **hall's stage** is 0.75 m high: its height and steps are in `fixed` and the rows, and the walk check treats it as closed. The **hatch** between hall and kitchen is closed by its counter.

## Cumberland's pictures

<!-- cmb-rooms -->
| picture | record | storey | size, px | ground point, px | strips | KB |
|---|---|---|---|---|---:|---:|
| `CmbRoom_inn_west` | cmb_resort_lodge | ground | 1238 x 566 | 1030, 335 | 18 | 3438 |
| `CmbRoom_inn_east` | cmb_resort_lodge | ground | 822 x 566 | -208, 335 | 17 | 2347 |
| `CmbRoom_inn_upper_west` | cmb_resort_lodge | upper | 1238 x 469 | 1030, 299 | 47 | 3628 |
| `CmbRoom_inn_upper_east` | cmb_resort_lodge | upper | 822 x 469 | -208, 299 | 35 | 2669 |
| `CmbRoom_marina_office` | cmb_marina_office | ground | 456 x 236 | 228, 172 | 6 | 525 |
| `CmbRoom_marina_washrooms` | cmb_marina_washrooms | ground | 200 x 179 | 100, 124 | 1 | 142 |
| `CmbRoom_boat_shed` | cmb_marina_shed | ground | 780 x 391 | 390, 243 | 3 | 1203 |
| `CmbRoom_house_4` | cmb_village_house_4 | ground | 324 x 324 | 162, 165 | 10 | 550 |
| `CmbRoom_house_4_upper` | cmb_village_house_4 | upper | 324 x 257 | 162, 161 | 7 | 465 |
| `CmbRoom_route_house_1` | cmb_route_house_1 | ground | 332 x 288 | 214, 190 | 8 | 473 |
| `CmbRoom_store` | cmb_general_store | ground | 260 x 433 | 98, 265 | 5 | 558 |
| `CmbRoom_store_upper` | cmb_general_store | upper | 260 x 399 | 98, 231 | 1 | 418 |
| `CmbRoom_hall` | cmb_community_hall | ground | 644 x 332 | 322, 189 | 9 | 938 |
| `CmbRoom_church` | cmb_church | ground | 292 x 527 | 146, 347 | 8 | 652 |
| `CmbRoom_house_1` | cmb_village_house_1 | ground | 338 x 354 | 169, 178 | 8 | 568 |
| `CmbRoom_house_1_upper` | cmb_village_house_1 | upper | 338 x 215 | 169, 130 | 6 | 424 |
| `CmbRoom_house_7` | cmb_route_house_2 | ground | 401 x 313 | 271, 203 | 8 | 615 |
| `CmbRoom_house_7_upper` | cmb_route_house_2 | upper | 260 x 325 | 130, 215 | 7 | 481 |
| `CmbRoom_house_2` | cmb_village_house_2 | ground | 414 x 284 | 252, 188 | 10 | 539 |
| `CmbRoom_house_2_upper` | cmb_village_house_2 | upper | 324 x 254 | 162, 158 | 8 | 467 |
| `CmbRoom_house_3` | cmb_village_house_3 | ground | 388 x 244 | 194, 155 | 12 | 481 |
| `CmbRoom_house_5` | cmb_village_house_5 | ground | 356 x 270 | 178, 178 | 10 | 519 |
| `CmbRoom_house_5_upper` | cmb_village_house_5 | upper | 356 x 215 | 178, 130 | 5 | 509 |
| `CmbRoom_south_farmhouse` | cmb_south_farmhouse | ground | 212 x 327 | 130, 211 | 6 | 346 |
| `CmbRoom_south_farmhouse_upper` | cmb_south_farmhouse | upper | 212 x 294 | 130, 178 | 9 | 383 |
| `CmbRoom_north_farmhouse` | cmb_north_farmhouse | ground | 225 x 325 | 130, 209 | 6 | 348 |
| `CmbRoom_north_farmhouse_upper` | cmb_north_farmhouse | upper | 216 x 234 | 130, 118 | 7 | 290 |
| `CmbRoom_cottage_1` | cmb_resort_cottage_1 | ground | 252 x 196 | 126, 159 | 4 | 233 |
| `CmbRoom_cottage_1_upper` | cmb_resort_cottage_1 | upper | 252 x 150 | 126, 113 | 1 | 156 |
| `CmbRoom_cottage_2` | cmb_resort_cottage_2 | ground | 212 x 273 | 106, 203 | 6 | 274 |
| `CmbRoom_cottage_3` | cmb_resort_cottage_3 | ground | 264 x 195 | 132, 133 | 5 | 218 |
| `CmbRoom_cottage_4` | cmb_resort_cottage_4 | ground | 252 x 196 | 126, 159 | 4 | 233 |
| `CmbRoom_cottage_4_upper` | cmb_resort_cottage_4 | upper | 252 x 150 | 126, 113 | 1 | 156 |
| `CmbRoom_beach_canteen` | cmb_beach_canteen | ground | 200 x 156 | 100, 111 | 0 | 122 |
| `CmbRoom_change_hut_1` | cmb_change_hut_1 | ground | 136 x 128 | 68, 93 | 2 | 71 |
| `CmbRoom_change_hut_2` | cmb_change_hut_2 | ground | 136 x 128 | 68, 93 | 2 | 71 |
| `CmbRoom_south_barn` | cmb_south_farm_barn | ground | 836 x 364 | 418, 227 | 2 | 1197 |
| `CmbRoom_north_barn` | cmb_north_farm_barn | ground | 628 x 343 | 386, 217 | 0 | 841 |
| `CmbRoom_cart_shed` | cmb_cart_shed | ground | 204 x 320 | 102, 192 | 0 | 255 |
| `CmbRoom_garage_1` | cmb_village_house_1_garage | ground | 164 x 211 | 82, 136 | 0 | 135 |
| `CmbRoom_garage_2` | cmb_village_house_2_garage | ground | 164 x 211 | 82, 136 | 0 | 135 |
| `CmbRoom_garage_3` | cmb_village_house_3_garage | ground | 164 x 211 | 82, 136 | 0 | 135 |
| `CmbRoom_garage_4` | cmb_village_house_4_garage | ground | 164 x 211 | 82, 136 | 0 | 135 |
| `CmbRoom_garage_5` | cmb_village_house_5_garage | ground | 164 x 211 | 82, 136 | 0 | 135 |
| `CmbRoom_garage_6` | cmb_route_house_1_garage | ground | 228 x 169 | 114, 115 | 0 | 151 |
| `CmbRoom_garage_7` | cmb_route_house_2_garage | ground | 228 x 169 | 114, 115 | 0 | 151 |
| `CmbRoom_clubhouse` | cmb_clubhouse | ground | 844 x 419 | 550, 229 | 17 | 1896 |
<!-- /cmb-rooms -->

The inn is cut at the brick fire wall, e 6.5: `_west` and `_east` share one ground point and stand side by side.

## Rice Point's pictures

<!-- rpt-rooms -->
| picture | record | storey | size, px | ground point, px | strips | KB |
|---|---|---|---|---|---:|---:|
| `RptRoom_harbour_office` | shed.rpt_store | ground | 388 x 267 | 194, 182 | 3 | 459 |
| `RptRoom_harbour_office_upper` | shed.rpt_store | upper | 388 x 211 | 194, 126 | 1 | 332 |
| `RptRoom_ice_house` | rpt_ice_house | ground | 228 x 230 | 114, 155 | 0 | 205 |
| `RptRoom_ice_house_upper` | rpt_ice_house | upper | 228 x 252 | 114, 177 | 0 | 224 |
| `RptRoom_gear_store` | shed.rpt_head_shed | ground | 196 x 221 | 98, 167 | 0 | 169 |
| `RptRoom_weigh_shed` | rpt_weigh_shed | ground | 120 x 172 | 60, 124 | 0 | 81 |
| `RptRoom_time_clock` | rpt_time_clock | ground | 62 x 92 | 31, 74 | 0 | 22 |
| `RptRoom_point_house` | rpt_point_house | ground | 324 x 264 | 162, 179 | 11 | 495 |
| `RptRoom_point_house_upper` | rpt_point_house | upper | 324 x 206 | 162, 129 | 7 | 433 |
| `RptRoom_strand_house` | rpt_strand_house | ground | 388 x 263 | 194, 178 | 12 | 633 |
| `RptRoom_strand_house_upper` | rpt_strand_house | upper | 388 x 170 | 194, 126 | 5 | 414 |
| `RptRoom_cove_house` | rpt_cove_house | ground | 292 x 171 | 146, 137 | 8 | 231 |
| `RptRoom_brook_house` | rpt_brook_house | ground | 148 x 304 | 114, 198 | 4 | 195 |
| `RptRoom_brook_house_upper` | rpt_brook_house | upper | 148 x 296 | 114, 190 | 5 | 249 |
| `RptRoom_marsh_cottage` | rpt_marsh_cottage | ground | 260 x 216 | 130, 151 | 4 | 248 |
| `RptRoom_marsh_cottage_upper` | rpt_marsh_cottage | upper | 260 x 171 | 130, 106 | 2 | 186 |
| `RptRoom_wharf_house` | rpt_wharf_house | ground | 228 x 265 | 114, 180 | 5 | 286 |
| `RptRoom_wharf_house_upper` | rpt_wharf_house | upper | 228 x 231 | 114, 146 | 12 | 349 |
| `RptRoom_net_loft` | rpt_net_loft | ground | 260 x 410 | 130, 263 | 1 | 475 |
| `RptRoom_net_loft_upper` | rpt_net_loft | upper | 260 x 407 | 130, 260 | 1 | 426 |
<!-- /rpt-rooms -->

## Borrowed pieces

What the plans need to know of them (footprint, height, places) is in `cumberland-rooms-1/data/borrowed.json`. **Some colourways and facings we use may not be baked yet in their own kits**: bake those kits again
with these plans' rows before placing. Nothing is copied.

<!-- borrowed -->
- **appliance-kit** (on main): `basin`, `bath`, `fridge`, `shower`, `toilet`
- **cmb-course-kit** (on main): `GolfCart`
- **home-furniture-1** (branch `art/rooms-1`, commit `12b01063`): `armchair`, `barrelRope`, `bedIronDouble`, `bedIronSingle`, `bedWoodDouble`, `bedWoodSingle`, `bench`, `blanketBox`, `bookShelfLow`, `bookcase`, `bootTray`, `breadTable`, `broom`, `bunk`, `bunting`, `buoyString`, `cardTable`, `chairStack`, `chestDrawers`, `childChair`, `clothesHorse`, `coatHooks`, `cot`, `cupTray`, `curtains`, `daybed`, `doorMat`, `dropLeaf`, `festiveTree`, `fishCrates`, `floorLamp`, `flourBin`, `garlandWall`, `globe`, `hallChair`, `hallRunner`, `icebox`, `jarShelf`, `kitchenChair`, `kitchenDresserLow`, `lectern`, `longClock`, `netFrame`, `nightTable`, `noticeBoard`, `oars`, `oilDrum`, `oilLamp`, `organ`, `parlourStove`, `pic_islet`, `plantStand`, `plateDresser`, `potPlant`, `potatoBin`, `pupilDesk`, `radio`, `rockingChair`, `rugBraided`, `rugHooked`, `rugWoven`, `settle`, `sewingMachine`, `sideTable`, `sofaCamel`, `sofaMended`, `stackStove`, `stool`, `tableFarm`, `tableLamp`, `tableRound`, `tableSquare`, `toolBoard`, `toyBox`, `trapHalf`, `trapStack`, `trestle`, `umbrellaCrock`, `urn`, `wallClock`, `wardrobe`, `washTub`, `washstand`, `woolBasket`, `workBench`, `writingDesk`
- **shop-fittings-1** (branch `art/rooms-2-nine-mile-creek`, commit `d390b251`): `ballRack`, `bikeStand`, `chair`, `clothesRail`, `coatPegs`, `copperPans`, `counter`, `deskLamp`, `dishSink`, `doormat`, `dressForm`, `dustCloth`, `easel`, `engine`, `filing`, `floatBin`, `glassCounter`, `leafletRack`, `lockers`, `modelLighthouse`, `mopBucket`, `officeDesk`, `oilskinRail`, `outboards`, `pallet`, `prepTable`, `readingBench`, `rug`, `sacks`, `servery`, `slicer`, `stage`, `stepShelf`, `stockRack`, `stoveRange`, `tableTwo`, `tallRack`, `till`, `trayRack`, `trunk`, `waitChair`, `washStall`
- **tavern-flat-and-bar-kit** (on main): `coatStand`
<!-- /borrowed -->

## Memory, uncompressed

<!-- memory -->
| | MB | allowed |
|---|---:|---:|
| Cumberland, rooms and strips | 29.96 | 30 |
| Cumberland, pieces | 3.01 | 15 |
| Rice Point, rooms, strips and pieces | 6.65 | 12 |
<!-- /memory -->

Borrowed pieces are not counted. **Cumberland's rooms leave almost nothing over.** The inn alone is about a quarter; loading a room only when its door is near would settle it.

## In what order to put them in

Both sister kits first, then this kit's pieces. Then, each whole on its own: 1. the clubhouse and the net loft; 2. the harbour office, gear store, weigh shed, time clock, ice house; 3. the three marina buildings; 4. the inn, both floors
together; 5. the homes for sale; 6. Rice Point's homes; 7. store, hall, church; 8. cottages, canteen, huts; 9. the other homes; 10. barns, cart shed, garages; 11. the floating bar's loose pieces.

## Chimneys with nothing under them

House 1 (centre), house 4 (east), the store (chimney), the hall, cottage 3 and cottage 4 (their pipes), the beach canteen (its pipe). Everything that burns stands within 0.6 m of a flue.

## Settled by the director

1. **The inn's upstairs corridor stays in the middle** of the house, between the guest rooms and the service rooms.
2. **Rooms are loaded when the player comes near their door**, not all at once. Cumberland's fill their whole allowance.
3. **The barns' haylofts stay shut.** The ladders end at a closed hatch.
4. **The canteen and the two change huts: the records are to say facing 4**, as their pictures and rooms are drawn. For the game side, not done here: `Dir: 6` to `Dir: 4` in
   `Assets/_Project/Data/KeyScenes/KeyScene_cmb_north_beach.asset` for `structure.cmb_beach_canteen`, `structure.cmb_change_hut_1` and `structure.cmb_change_hut_2`, and for the row mounted on the
   canteen (over the hatch); and the same rows in `docs/design/cmb-key-scenes/rows.tsv`. The 6 was kept on purpose (`cmb-shore-kit/README.md`: the buildings face the beach, and the camera
   never shows an east wall), so look for anything that reads it: stations, sort lines, pins and tests.

## Still a stand-in, or left out

- **Third floors, attics, haylofts** end at a closed door or hatch. The barns are one picture each, with a ladder.
- **The inn's upstairs corridor** runs between the guest rooms and the service rooms, not along the back wall: the house is 19 m deep.
- **The cart shed's carts** are the course kit's outdoor pictures.
- **The floating bar** has a plan file and no room picture. Where its two pieces stand was read from the bar's builder, not seen in place.
- **Glass is day blue** in every picture: at night the game must darken it.
- **Doors in the outsides:** see the table in `cumberland-rooms-1/SURVEY.md`. No outside was changed.
- **Tests that may object** (read, not run): anything that expects eight facings a room, or counts interiors.

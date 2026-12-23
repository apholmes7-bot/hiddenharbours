# Rice Point, second pass: what the game side needs

The art was baked and checked in Node. The game's EditMode and PlayMode tests passed in CI on it before it was merged, but nobody has seen it in the
running game, and no scene, C# or shader was touched. Every row is still **unplaced**. The kit is `docs/art/rigs/rice-point-kit/` (its README has the look and the tools), the plan
`docs/design/rpt-key-scenes/`, a map per scene in `docs/design/rpt-key-scenes/maps/`, and before-and-after windows the size of the game's
view in `docs/art/rigs/rice-point-kit/review/scenes/`.

## 1. In what order to place the seven scenes

Each is whole on its own; the first two are the first things a player sees.

1. **The trawler wharf** (`KeyScene_rpt_wharf`): the deck runs, the crib faces and fenders, then the buildings, then the second-pass groups.
   The deck and face tiles are the base: place all of a run or none of it.
2. **The beached trawler**: needs the wreck's new mesh (section 5). Until then the drift, plates and mast may go in round the old model.
3. **The harbour works**, then 4. **the fish landing**: they share the yard, so close together.
5. **The road in**: house by house; each house and its yard group are one unit.
6. **The point**. 7. **The cove head** (no new rows).

Second-pass rows carry the option `rpt.pass` = 2 (60 rows). Leave them out and the first pass still stands complete.

## 2. Pictures that changed size

Every picture of the first pass was redrawn under its own file name and GUID, its meta's rect and pivot with it. These changed size; in
each the ground point is the same place on the building, only its pixel moved. All the others kept size and pivot.

| picture | was (px at pivot) | is | pivot px |
|---|---|---|---|
| RptHarbour_gearStore | 210 x 231 at 105, 171 | 268 x 244 (turned) | 134, 167 |
| RptHarbour_iceHouse | 246 x 352 at 123, 264 | 330 x 357 (turned) | 165, 257 |
| RptHarbour_iceChute | 219 x 61 at 2, 10 | 203 x 126 (turned) | 7, 10 |
| RptHarbour_netLoft | 278 x 508 at 139, 361 | 278 x 509 | 139, 362 |
| RptHarbour_weighShed | 137 x 187 at 67, 139 | 137 x 205 | 67, 139 |
| RptLanding_timeClockShed | 72 x 97 at 36, 73 | 72 x 110 | 36, 86 |
| RptPoint_pointHouse | 342 x 295 at 171, 193 | 342 x 296 | 171, 194 |
| RptRoad_brookHouse | 246 x 396 at 123, 280 | 246 x 390 | 123, 274 |
| RptRoad_strandHouse | 406 x 311 at 203, 215 | 406 x 322 | 203, 226 |
| RptRoad_wharfHouse | 246 x 389 at 123, 287 | 246 x 390 | 123, 288 |
| RptRoad_wharfHouse_bunkhouse | 246 x 389 at 123, 287 | 246 x 390 | 123, 288 |

Footprints, doors, facings, colliders and rows did not change (`checks/check-look.cjs`, "place"), but for the two buildings, the derrick and the small pieces below, and the fuel pump.

**The gear store and the ice house are turned with the wharf and moved to its corners** (the director's changes of 12-23, so a truck can get down the wharf and turn). Both keep
their size and turn 27.9 degrees clockwise; the front, door and sign now look southwest and the east wall is seen as well. Rows carry `rpt.rotDeg` = -27.9; the pictures are already
turned, so place them unturned. On the wharf's own grid (metres out along it, metres across) the gear store went from (26, 7.75) to (23.2, 9.2) and the ice house from (25.5, -6.5) to
(23.7, -7.5). Between them lies a clear space of 12 by 10.7 m, and beside the ice house 4.8 m of deck to the edge (4.1 m to the bollards), down to the fuel pump.

*The truck.* The space was worked out from `Dually3500`'s own collider (2.48 x 6.64 m), wheelbase and full lock, a turning radius of about 8.4 m, keeping 0.2 m clear all round. It can drive on,
turn and leave with one spell of backing (about 10 m), or drive to the pump, back about 19 m into the open space and drive off. That is a sum, not a drive: try it in the game. It is slow
driving at full lock, with no trailer. `clear.cjs` keeps the turning space and the lane free of gear. The game must take from the sidecars:

- *Colliders*: turned rectangles, no longer square boxes. The doors and lamps moved with the walls (section 4 for the lamps).
- *Sorting*: **one sort line does not work for a turned building.** Someone standing by the west part of the front would be drawn behind the wall. Each sidecar's `sort.southBoundary`
  gives the true foot line, west to east; cut the picture into upright strips (8 px does it, as `scenes.cjs` draws it) and sort each by that line.
- *The chute* (`prop.rpt_ice_chute`) hangs from the turned wall: its row moved to (27.2, -7.5) on the wharf's grid and it runs straight out over the berth.
- *The derrick* (`prop.rpt_head_derrick`) stands 3.6 m back from its old place, at (26, -17.25), so a vehicle can reach the fuel pump. Its boom is 10 m (it was 8), swung square to
  the face and hung 1.6 m up the mast: it still ends over the berth, and is 2.7 m or more above the lane. Picture 348 x 198, pivot 100, 183. Colliders are the same about its ground point.
- *Moved out of the way*, first pass: a net pile (now by the south end), two tote stacks and the water standpipe (now at the north corner, (31.4, 11.2)); second pass: trawl doors, tubs, hose,
  salt, pallets, bench, hand cart, lifebuoy post and the wet patch under the chute.

## 3. New pictures

Foot in metres about the ground point (west, east, south, north): this is what blocks walking. `south edge` is the sort line.
Layers: `raised` sorts with people; `ground` lies under them; `deckFlat` lies on the deck tiles, under everything standing;
`deck` and `face` are the wharf's own tiles, as before.

| picture | px | pivot px | walking | layer | south edge m |
|---|---|---|---|---|---|
| RptHarbour_cribFace_end_b | 74 x 173 | 38, 13 | none | face | -0.704 |
| RptHarbour_cribFace_end_c | 74 x 173 | 38, 13 | none | face | -0.704 |
| RptHarbour_cribFace_end_d | 74 x 173 | 38, 13 | none | face | -0.704 |
| RptHarbour_cribFace_face_b | 40 x 190 | 18, 22 | none | face | -1.089 |
| RptHarbour_cribFace_face_c | 40 x 190 | 18, 22 | none | face | -1.089 |
| RptHarbour_cribFace_face_d | 40 x 190 | 18, 22 | none | face | -1.089 |
| RptHarbour_cribFace_face_e | 40 x 190 | 18, 22 | none | face | -1.089 |
| RptHarbour_deckScales | 94 x 34 | 46, 17 | none | deckFlat | -0.787 |
| RptHarbour_deckWet | 134 x 55 | 66, 28 | none | deckFlat | -1.282 |
| RptHarbour_deck_approach_b | 186 x 170 | 93, 85 | surface | deck | -4.077 |
| RptHarbour_deck_approach_c | 186 x 170 | 93, 85 | surface | deck | -4.077 |
| RptHarbour_deck_approach_d | 186 x 170 | 93, 85 | surface | deck | -4.077 |
| RptHarbour_deck_head_b | 376 x 160 | 188, 80 | surface | deck | -3.831 |
| RptHarbour_deck_head_c | 376 x 160 | 188, 80 | surface | deck | -3.831 |
| RptHarbour_deck_head_d | 376 x 160 | 188, 80 | surface | deck | -3.831 |
| RptHarbour_gearBench | 79 x 34 | 41, 23 | blocks [-1.1, 1.1, -0.3, 0.3] | raised | -0.3 |
| RptHarbour_gearBobbins | 99 x 25 | 49, 17 | blocks [-1.55, 1.55, -0.35, 0.35] | raised | -0.35 |
| RptHarbour_gearBoxes | 84 x 58 | 43, 45 | blocks [-1.35, 1.35, -0.6, 0.6] | raised | -0.6 |
| RptHarbour_gearCart | 79 x 44 | 34, 34 | blocks [-1.2, 1.2, -0.45, 0.45] | raised | -0.45 |
| RptHarbour_gearDoors | 112 x 63 | 56, 48 | blocks [-1.75, 1.75, -0.7, 0.7] | raised | -0.7 |
| RptHarbour_gearFuel | 71 x 43 | 36, 32 | blocks [-1.1, 1.1, -0.55, 0.55] | raised | -0.55 |
| RptHarbour_gearHose | 61 x 50 | 27, 37 | blocks [-0.95, 0.95, -0.35, 0.45] | raised | -0.35 |
| RptHarbour_gearNets | 110 x 48 | 56, 29 | blocks [-1.6, 1.6, -0.8, 0.8] | raised | -0.8 |
| RptHarbour_gearPallets | 82 x 44 | 41, 31 | blocks [-1.3, 1.3, -0.6, 0.65] | raised | -0.6 |
| RptHarbour_gearRing | 28 x 60 | 13, 54 | blocks [-0.4, 0.4, -0.2, 0.2] | raised | -0.2 |
| RptHarbour_gearSalt | 79 x 64 | 39, 47 | blocks [-1.2, 1.2, -0.55, 0.6] | raised | -0.55 |
| RptHarbour_gearTubs | 87 x 46 | 45, 37 | blocks [-1.35, 1.35, -0.6, 0.6] | raised | -0.6 |
| RptHarbour_gearWarp | 85 x 58 | 40, 44 | blocks [-1.4, 1.4, -0.65, 0.65] | raised | -0.65 |
| RptHarbour_mendRack_1 | 88 x 64 | 44, 53 | blocks [-1.3, 1.3, -0.5, 0.5] | raised | -0.5 |
| RptHarbour_mendRack_2 | 88 x 63 | 44, 53 | blocks [-1.3, 1.3, -0.5, 0.5] | raised | -0.5 |
| RptHarbour_officeBench | 62 x 31 | 31, 26 | blocks [-0.9, 0.9, -0.25, 0.25] | raised | -0.25 |
| RptHarbour_netHeap_1 | 69 x 34 | 34, 20 | blocks [-1.05, 1.05, -0.6, 0.6] | raised | -0.6 |
| RptHarbour_netHeap_2 | 73 x 33 | 38, 19 | blocks [-1.05, 1.05, -0.6, 0.6] | raised | -0.6 |
| RptHarbour_oneDoor_1 | 60 x 42 | 30, 34 | blocks [-0.9, 0.9, -0.12, 0.45] | raised | -0.12 |
| RptHarbour_oneDoor_2 | 60 x 42 | 30, 34 | blocks [-0.9, 0.9, -0.12, 0.45] | raised | -0.12 |
| RptHarbour_toteTower_1 | 29 x 42 | 15, 36 | blocks [-0.42, 0.42, -0.28, 0.28] | raised | -0.28 |
| RptHarbour_toteTower_2 | 28 x 41 | 13, 36 | blocks [-0.42, 0.42, -0.28, 0.28] | raised | -0.28 |
| RptHarbour_toteTower_3 | 29 x 44 | 14, 38 | blocks [-0.42, 0.42, -0.28, 0.28] | raised | -0.28 |
| RptHarbour_toteTower_4 | 28 x 42 | 14, 36 | blocks [-0.42, 0.42, -0.28, 0.28] | raised | -0.28 |
| RptHarbour_windReel | 67 x 54 | 36, 43 | blocks [-1, 1, -0.5, 0.5] | raised | -0.5 |
| RptHarbour_palletPair_1 | 37 x 26 | 19, 17 | blocks [-0.57, 0.57, -0.42, 0.45] | raised | -0.42 |
| RptHarbour_palletPair_2 | 39 x 29 | 19, 18 | blocks [-0.57, 0.57, -0.42, 0.45] | raised | -0.42 |
| RptHarbour_slatCrates | 25 x 33 | 12, 26 | blocks [-0.36, 0.36, -0.27, 0.27] | raised | -0.27 |
| RptHarbour_stakedWood_1 | 72 x 29 | 36, 23 | blocks [-1.1, 1.1, -0.3, 0.3] | raised | -0.3 |
| RptHarbour_stakedWood_2 | 72 x 33 | 36, 27 | blocks [-1.1, 1.1, -0.3, 0.3] | raised | -0.3 |
| RptHarbour_stakedWood_3 | 72 x 34 | 36, 28 | blocks [-1.1, 1.1, -0.3, 0.3] | raised | -0.3 |
| RptHarbour_tripodScale | 40 x 62 | 20, 54 | blocks [-0.55, 0.55, -0.4, 0.4] | raised | -0.4 |
| RptHarbour_wharfLamp_1 | 24 x 206 | 12, 198 | blocks [-0.35, 0.35, -0.35, 0.35] | raised | -0.35 |
| RptHarbour_wharfLamp_2 | 24 x 206 | 12, 198 | blocks [-0.35, 0.35, -0.35, 0.35] | raised | -0.35 |
| RptHarbour_wharfLamp_3 | 24 x 206 | 12, 198 | blocks [-0.35, 0.35, -0.35, 0.35] | raised | -0.35 |
| RptHarbour_wharfLamp_4 | 24 x 206 | 12, 198 | blocks [-0.35, 0.35, -0.35, 0.35] | raised | -0.35 |
| RptHarbour_faceLadder_1 | 26 x 169 | 10, 7 | none | raised | -0.456 |
| RptHarbour_faceLadder_2 | 26 x 169 | 10, 7 | none | raised | -0.456 |
| RptHarbour_faceLadder_3 | 26 x 169 | 16, 7 | none | raised | -0.456 |
| RptHarbour_faceLadder_4 | 25 x 19 | 15, 11 | none | raised | -0.276 |
| RptHarbour_dieselPump | 32 x 45 | 16, 34 | blocks its turned plinth, 0.72 x 0.6 | raised | -0.467 |
| RptHarbour_yardBoat | 175 x 78 | 88, 53 | blocks [-2.8, 2.8, -1, 1] | raised | -1 |
| RptHarbour_yardCribbing | 96 x 66 | 47, 48 | blocks [-1.6, 1.6, -0.85, 0.85] | raised | -0.85 |
| RptHarbour_yardMud | 149 x 56 | 75, 28 | none | ground | -1.34 |
| RptHarbour_yardPuddle | 84 x 31 | 43, 16 | none | ground | -0.695 |
| RptHarbour_yardRack | 168 x 67 | 84, 50 | blocks [-2.5, 2.5, -0.6, 0.6] | raised | -0.6 |
| RptHarbour_yardScrap | 103 x 54 | 51, 34 | blocks [-1.5, 1.5, -0.7, 0.7] | raised | -0.7 |
| RptHarbour_yardTracks | 136 x 45 | 68, 22 | none | ground | -1.067 |
| RptPoint_yardChop | 121 x 47 | 59, 31 | blocks [-1.85, 1.85, -0.6, 0.65] | raised | -0.6 |
| RptPoint_yardPath | 50 x 84 | 25, 42 | none | ground | -2 |
| RptRoad_yardLeft | 144 x 49 | 73, 40 | blocks [-2, 2, -0.6, 0.7] | raised | -0.6 |
| RptRoad_yardPath | 50 x 84 | 25, 42 | none | ground | -2 |
| RptRoad_yardPoles | 161 x 76 | 80, 63 | blocks [-2.6, 2.6, -0.6, 0.5] | raised | -0.6 |
| RptRoad_yardSeed | 154 x 58 | 76, 37 | blocks [-2.4, 2.4, -1.1, 1] | raised | -1.1 |
| RptRoad_yardShingles | 140 x 48 | 71, 30 | blocks [-2.3, 2.3, -0.8, 0.8] | raised | -0.8 |
| RptRoad_yardSkiff | 162 x 60 | 81, 38 | blocks [-2.7, 2.7, -1, 0.95] | raised | -1 |
| RptRoad_yardWood | 108 x 59 | 54, 50 | blocks [-1.5, 1.5, -0.45, 0.55] | raised | -0.45 |
| RptShore_wreckDrift | 1125 x 101 | 659, 47 | none | raised | -2.618 |
| RptShore_wreckLadder | 46 x 141 | 10, 125 | blocks [-0.35, 1.1, -0.75, 0] | raised | -0.75 |
| RptShore_wreckMast | 179 x 56 | 98, 33 | blocks [-2.5, 2.4, -0.25, 0.45] | raised | -0.25 |
| RptShore_wreckPlates | 152 x 52 | 79, 40 | blocks [-2.3, 2.3, -0.5, 0.7] | raised | -0.5 |
| RptShore_wreckScour | 227 x 77 | 116, 40 | none | ground | -1.749 |
| RptShore_wreckWrack | 205 x 23 | 103, 12 | none | ground | -0.5 |

**The wharf's tiles are now variants.** The deck's two runs draw four pictures each and the head's face and end five and four. The places
are as before; the manifest (`rptHarbour.today.json`, each run row's `tiles[].sprite`) says which picture each tile takes. The deck's
`_d` has a short length of plank gone with the dark below: paint only, walk on it as on the rest. The face pictures `_d` / `_e` / the end's `_c`
carry the ladder recesses.

**The shared wharf dressing.** Every Rice Point row that used a picture from the shared wharf dressing, nineteen in all, now has this kit's own at the same place, size and ground
point: `mendRack`, `officeBench`, `netHeap`, `windReel`, `toteTower`, `oneDoor`, `slatCrates`, `palletPair`, `stakedWood` and `tripodScale`. The shared sheets are untouched, because
St Peters and Nine Mile Creek use them too. The scale's dial has no figures on it.

**The lamp poles, ladders and fuel pump.** The nine rows that used the fuel stop's lamp pole, the wharf fender kit's ladder and the fuel storage kit's diesel
pump now have this kit's own pictures, at the same place, size and facing (the pump alone moved a little). The originals are untouched. The game used those three as more than pictures, so
the game side must connect these (nothing was changed there):

- *Lamps* (`wharfLamp_1` to `_4`). The light hangs at (0, -1.4, 7.52), the same as the old pole's, high-pressure sodium, reach 9 m, and it is in each sidecar.
  The code that lights the fuel stop's poles looks for a piece called `lampPole`, so it will not find these: use the sidecar's light. No light is painted.
- *Ladders* (`faceLadder_1` and `_2` face southeast, `_3` southwest, `_4` northwest). Drawn already turned, so place them unturned. The pivot is the deck edge. The old
  ladder has a set-piece Def (`prop.wharf_ladder_nmc`) and a height picture (`SetPiece_wharfLadderNmc_height.png`) for the waterline: these have neither, and need
  a height picture made if the tide is to wet them the same way. `_4` hangs on the far side of the deck, so only its head is drawn; the old picture
  showed the whole ladder lying over the planks.
- *Pump* (`dieselPump`). Moved 0.95 m toward the wharf's face, from (29.5, -21) to (30.4, -20.7) on the wharf's own grid, so the lamp pole no longer hides it.
  Drawn already turned southeast. It has no fuel container Def: `fuelstore.diesel_pump_ssingle` still names the old picture, so fuelling
  needs that Def or a new one pointed at this. The hose starts at the `hose` anchor in the sidecar, (-0.304, -0.304, 1.37); it is not in the picture.

**The sand drift** (`wreckDrift`) is one picture 35 m long. It blocks nothing and sorts in front of the wreck: it covers the edge where her bottom meets the
beach, and she blocks what is behind them.

## 4. Lamps and night

Every building's lamp is warm (incandescent, `#ffd9a0`) and stands where it stood; the four on poles are sodium (section 3); none is painted lit. Metres about the ground point (east, north, up):

| building | lamps | kind | night picture |
|---|---|---|---|
| RptHarbour_gearStore | (-2.086, -2.2, 3.018), (-0.647, -2.962, 3.018) | incandescent, #ffd9a0 | yes |
| RptHarbour_harbourOffice | (0.323, -4.42, 3.368), (2.477, -4.42, 3.368), (0.55, -4.3, 2.15) | incandescent, #ffd9a0 | yes |
| RptHarbour_iceHouse | (-3.248, -2.716, 4.932) | incandescent, #ffd9a0 | yes |
| RptHarbour_netLoft | (-0.649, -7.42, 3.868), (0.649, -7.42, 3.868) | incandescent, #ffd9a0 | yes |
| RptHarbour_weighShed | (0.3, -2.56, 2.968) | incandescent, #ffd9a0 | yes |
| RptPoint_pointHouse | (0.8, -4.2, 2.55) | incandescent, #ffd9a0 | yes |
| RptRoad_brookHouse | (-1.45, -5.2, 2.5) | incandescent, #ffd9a0 | yes |
| RptRoad_coveHouse | (-1.3, -1.7, 2.45) | incandescent, #ffd9a0 | yes |
| RptRoad_marshCottage | (0.85, -3.2, 2.45) | incandescent, #ffd9a0 | yes |
| RptRoad_strandHouse | (0.75, -4.2, 2.5) | incandescent, #ffd9a0 | yes |
| RptRoad_wharfHouse_bunkhouse | (-1.45, -4.2, 2.55) | incandescent, #ffd9a0 | yes |

The night pictures now hold rooms at two or three brightnesses, and some rooms are dark, so a building is no longer all lit. The wharf house has no night
picture while it is boarded up; `RptRoad_wharfHouse_bunkhouse` is the same house reopened.

## 5. The wreck

- **The model.** `docs/art/rigs/rice-point-kit/rptWreck.js` (`RptWreck`) loads after `sternTrawlerIsoRig.js` and exports `faceList(state)` in the
  hull rig's own form (`v, mat, b, db, lv, ro, it`), `MATS`, `GAIN`, `BIAS`, `LN`, `BAYER`. Same frame, origin, length and beam. Bake it with the
  hull mesh baker as a hull of its own (the baker has to load two scripts), then give `RicePointSternTrawler.asset` a hull that uses that mesh. Do not
  set the paint scheme `SternTrawlerIso_Wrecked`: her materials already hold it, and a scheme would repaint them.
- **Cost.** 5621 faces, 11590 triangles, against 3085 faces for the plain hull. One wreck, never moving.
- **Her solid box is in the wrong place today.** The game blocks 32.3 x 7.65 m centred on her keel line. Heeled 65 degrees she lies north of it: under a
  head's height she reaches from about 2.2 m south to 10 m north of that point, so a player can walk into her deck and house from the north. Her true outline is
  `footprint.solid` in `gameplay/RptWreck.gameplay.json`; keep 1.4 m clear all round. She can then be walked right round.
- **The picture to hold it against:** `review/wreck/rpt_wreck_reference.png` (as today, as changed, and from the north).

## 6. Snow

`rice-point-kit/snow/` has one grey mask per building (14 files), in the encoding of `Resources/HouseSnow` (low six bits the cover it first shows at, top two its relief),
the size of the day picture. That folder is outside this kit's reach: copy them there, with the import settings of any mask beside them, for `FoliageSnowBridge` to find.

## 7. Memory

Four bytes a pixel, night pictures counted: 9.64 MB before, 13.03 MB after. Wharf and works 4.51 to 7.00, landing 0.17 to 0.18, shore 0.02 to 0.63, road
3.87 to 4.11, point 1.07 to 1.11. The snow masks, one byte a pixel, add about 1.1 MB when loaded.

## 8. Still a stand-in

- The ground, water, cast shadows and lamp pools in the review scenes are made up for the sheets. The painted ground, coast and plants are other sessions'.
- The forklift and the truck have no picture; their places and lanes are kept clear.
- Snow lies on the buildings only. The deck and gear in the snow sheet wear it for the picture.
- The finish library `lib/rptFinish.js` is this kit's own, because the shared `cmb-finish` did not exist when it was drawn. Same kinds, so it can be swapped.
- The masks, layers `deckFlat` and the variant tiles have been imported only by the test run, never looked at in the game.

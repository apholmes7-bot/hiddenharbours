# Cumberland, second pass: what the game side needs

The marina, the inn, the golf club, the village and the two farms, brought up to the bar of Nine Mile Creek's garden cape. The pictures are baked by
`docs/art/rigs/cmb-*-kit/`; the shared finish is [`cmb-finish/`](rigs/cmb-finish/README.md) and what stands around the buildings is
[`cmb-yard-kit/`](rigs/cmb-yard-kit/README.md). **Nothing is placed.** No scene, no code and no shader is changed. Nothing here has been run in Unity: there
was no editor, no GPU and no C# toolchain where it was drawn. The EditMode tests were edited in one place (below) and have not been compiled or run.

## 1. The branch

`art/cumberland-2` is main with `feat/cmb-village-art` and then `feat/cmb-bar-float-art` merged in. Neither merge had a conflict.

**The clean bake.** On the old branch every picture bakes byte for byte as committed (238 of 238). On main some did not: main has since redrawn a shared file
the kits load (`nmc-shore-kit/lib/shoreLaneLib.js`, #1752: whole boards and courses, no joint lines). Main's file was kept and the pictures were baked again on it.

## 2. What changed

Every building's picture and its `_glow`. File names and GUIDs are the old ones. Footprints, doors, ground points, facings and rows are the old ones
(`check-finish.cjs` holds them to `checks/places.tsv`). Sizes changed where a roof, a chimney or a mast grew; read the pivot from the meta or the sidecar.

| Picture | Row at | Size before (px) | Size now | Ground point before | now | Lamps (kind) | Walks blocked by |
|---|---|---|---|---|---|---|---|
| `CmbHouses_Garage_1` | -110.5, -80 (6) d0 | 186 x 262 | 190 x 232 | 93, 185 | 95, 155 | 1 incandescent | the garage |
| `CmbHouses_Garage_2` | -60.5, -64 (6) d0 | 186 x 262 | 208 x 252 | 93, 185 | 115, 175 | 1 incandescent | the garage |
| `CmbHouses_Garage_3` | -30.5, -16 (6) d4 | 186 x 262 | 208 x 238 | 93, 185 | 93, 161 | 1 incandescent | the garage |
| `CmbHouses_Garage_4` | -0.5, -58 (6) d0 | 186 x 262 | 190 x 312 | 93, 185 | 95, 235 | 1 incandescent | the garage |
| `CmbHouses_Garage_5` | 29.5, -12 (6) d4 | 186 x 262 | 188 x 267 | 93, 185 | 94, 190 | 1 incandescent | the garage |
| `CmbHouses_Garage_6` | -172, -241.5 (6) d2 | 250 x 178 | 252 x 202 | 125, 121 | 126, 145 | 1 incandescent | the garage |
| `CmbHouses_Garage_7` | -222, -207.5 (6) d6 | 250 x 178 | 252 x 176 | 125, 121 | 126, 119 | 1 incandescent | the garage |
| `CmbHouses_House_1` | -120, -80 (6) d0 | 362 x 402 | 362 x 404 | 181, 212 | 181, 214 | 2 incandescent | the body, the ell |
| `CmbHouses_House_2` | -70, -64 (6) d0 | 435 x 378 | same | 261, 225 | same | 1 incandescent | the body, the sunroom |
| `CmbHouses_House_3` | -40, -16 (6) d4 | 466 x 317 | 466 x 342 | 213, 177 | 213, 202 | 2 incandescent | the body |
| `CmbHouses_House_4` | -10, -58 (6) d0 | 356 x 420 | 356 x 441 | 178, 247 | 178, 268 | 2 incandescent | the body, the kitchen |
| `CmbHouses_House_5` | 20, -12 (6) d4 | 380 x 387 | 380 x 389 | 190, 243 | 190, 245 | 2 incandescent | the body, the gable |
| `CmbHouses_House_6` | -172, -232 (6) d2 | 427 x 356 | 427 x 357 | 229, 257 | same | 1 incandescent | the body, the wing |
| `CmbHouses_House_7` | -222, -198 (6) d6 | 435 x 404 | 435 x 403 | 288, 293 | 288, 292 | 2 incandescent | the body, the ell |
| `CmbVillage_Store` | -180, -122 (6) d2 | 358 x 565 | 358 x 564 | 179, 396 | 179, 395 | 4 incandescent | the body |
| `CmbVillage_Hall` | -150, -50 (6) d4 | 672 x 434 | 672 x 437 | 336, 277 | 336, 280 | 4 incandescent | the body, the entry |
| `CmbVillage_Church` | -98, -30 (6) d4 | 314 x 640 | 314 x 639 | 157, 446 | 157, 445 | 3 incandescent | the nave, the tower |
| `CmbVillage_Farmhouse_South` | -262, -150 (6) d6 | 294 x 446 | same | 147, 329 | same | 4 incandescent | the body |
| `CmbVillage_Farmhouse_North` | -240, 122 (6) d6 | 290 x 391 | 290 x 406 | 143, 274 | 143, 289 | 4 incandescent | the body, the gable, the wing |
| `CmbVillage_Barn_South` | -296, -168 (6) d4 | 866 x 435 | 863 x 481 | 433, 297 | 433, 312 | 1 incandescent, 1 high-pressure sodium | the body, the cowhouse |
| `CmbVillage_Barn_North` | -272, 146 (6) d4 | 785 x 484 | 786 x 521 | 401, 356 | 401, 365 | 1 incandescent, 1 high-pressure sodium | the body, the silo |
| `CmbResort_Lodge` | 225, -58 (6) d4 | 2081 x 732 | 2079 x 748 | 1040, 480 | 1039, 496 | 11 LED | the lodge, the dining room and bar, the verandah rail |
| `CmbResort_Cottage_a` | 298, -98 (5.1) d4 | 264 x 248 | same | 132, 188 | same | 1 incandescent | the cottage |
| `CmbResort_Cottage_b` | 318, -84 (5.95) d4 | 232 x 301 | 232 x 332 | 116, 217 | 116, 248 | 1 incandescent | the cottage and its screened porch |
| `CmbResort_Cottage_c` | 300, -68 (6) d4 | 279 x 259 | 279 x 262 | 139, 185 | 139, 188 | 1 incandescent | the cottage, the wing, the deck rail |
| `CmbResort_Cottage_aTurned` | 326, -54 (6) d4 | 264 x 248 | 264 x 261 | 132, 188 | 132, 201 | 1 incandescent | the cottage |
| `CmbMarina_FuelLocker` | 241, -157.9 (0.5) d4 | 106 x 78 | same | 52, 63 | same | 2 LED | its walls |
| `CmbMarina_Office` | 196, -112 (3.4) d4 | 466 x 327 | 466 x 342 | 233, 221 | 233, 236 | 7 LED | its walls |
| `CmbMarina_Washrooms` | 185.8, -120.5 (3.4) d4 | 214 x 219 | same | 107, 148 | same | 3 LED | its walls |
| `CmbMarina_BoatShed` | 248, -112 (3.4) d4 | 798 x 547 | 798 x 551 | 399, 398 | 399, 401 | 4 LED | its walls |
| `CmbCourse_CartShed` | 203, 60 (6) d6 | 216 x 353 | 216 x 355 | 108, 229 | 108, 231 | - | the shed’s back, the shed’s west end, the shed’s east end, a post |
| `CmbCourse_Clubhouse` | 240, 62 (6) d4 | 1108 x 478 | same | 561, 250 | same | 9 LED | the clubhouse, a porch post, the deck rail |
| `CmbShore_Canteen` | 31, -240 (6) d4 | 214 x 195 | 214 x 222 | 107, 133 | 107, 160 | 2 incandescent | the beach canteen |
| `CmbShore_ChangeHut_1` | 32, -251 (6) d4 | 146 x 134 | same | 73, 101 | same | - | a change hut |
| `CmbShore_ChangeHut_2` | 32, -256 (6) d4 | 146 x 152 | same | 73, 101 | same | - | a change hut |

Other pictures of these kits that changed only because they were baked on main's shared file: Houses_StoneWall_d0, Houses_StoneWall_d2, Houses_StoneWall_d4, Resort_Lounger, Resort_Planter, Resort_BankSteps, Resort_GateSign, Course_Footbridge, Course_Footbridge_cart, Course_GateSign, Shore_BeachStairs, Shore_LifeguardChair.

- **The south barn** has two colliders where it had one (`the body`, `the cowhouse`): together they cover exactly the old ground.
- **What hangs over a wall and does not block**: the bays on house 3 and the south farmhouse (0.5 m out, 0.3 m up), roof overhangs, the barns' hoist beams. **What one walks
  over**: the barns' ramps (1.7 m, 0.15 m high), the hall's stage-door steps.
- **The bulkhead** (`CmbWater_bulkhead_8`, `_4`): its sea face has a wet line, patches of growth, weed and a little rust; sizes, heights and pivots are the same. It must
  be drawn at the record's facing, 4 (frame 4): frame 0 is its back. Its pivot is at world z 0, under the middle of a deck 4 m wide (the row's z, 3.4, is the deck's
  height, not the pivot's; the same holds for the fixed pier, and the manifest's note, which said otherwise, is corrected). For the face to stand on the record's line
  (y -126) the picture goes at y -124. The deck is ground: sort it under everything that stands on the apron. The rows themselves are not changed.
- **The boat shed's doors stand open** now. The door station is where it was; the way in is clear between the leaves (4.6 m).

## 3. New pictures

**Yards and docks**, `Sprites/Cumberland/Yard/`, 78 pictures: a standing picture per group, sorted on its south edge, and the worn ground under it (layer floor, walked
over). Each has a sidecar with one collider a thing. Each has a new row `prop.cmb_yard_<group>` in its record, unplaced.

| Scene | Group | At (x, y, z) | Pictures (px) |
|---|---|---|---|
| clubhouse | CartShed | 203.2, 52, 6 | 175 x 60; 206 x 43 ground |
| clubhouse | Clubhouse | 226.5, 51.4, 6 | 176 x 54; 97 x 16 ground |
| fork | Barn_North | -287.6, 142, 6 | 169 x 71; 203 x 52 ground |
| fork | Barn_North_b | -266.3, 139, 6 | 138 x 66; 183 x 44 ground |
| fork | Barn_South | -313.6, -171.8, 6 | 202 x 124; 256 x 64 ground |
| fork | Barn_South_b | -299.5, -175.5, 6 | 56 x 36; 99 x 22 ground |
| fork | Farmhouse_North | -240.7, 113.7, 6 | 269 x 83; 186 x 38 ground |
| fork | Farmhouse_South | -262.4, -158, 6 | 234 x 91; 241 x 41 ground |
| fork | Farmhouse_South_b | -264.6, -162.4, 6 | 239 x 105; 258 x 76 ground |
| fork | Store | -179.4, -131.9, 6 | 239 x 65; 256 x 46 ground |
| marina | Dock_Clean | 247.8, -159, 0.5 | 101 x 46 |
| marina | Dock_East | 252.65, -144.9, 0.5 | 32 x 52 |
| marina | Dock_Head_E | 235, -159, 0.5 | 174 x 47 |
| marina | Dock_Head_W | 206.4, -159, 0.5 | 136 x 37 |
| marina | Dock_Pier | 226, -127.4, 3.4 | 27 x 37 |
| marina_ashore | BoatShed | 233.2, -118.2, 3.4 | 149 x 87 |
| marina_ashore | BoatShed_b | 262.2, -119.7, 3.4 | 125 x 71 |
| marina_ashore | Office | 198.8, -118.6, 3.4 | 155 x 62 |
| marina_ashore | Washrooms | 190.9, -121.6, 3.4 | 53 x 59 |
| north_beach | Canteen | 31.2, -245.7, 6 | 210 x 54; 208 x 48 ground |
| north_beach | CanteenShut | 31, -240, 6 | 214 x 222 |
| north_beach | Huts | 32, -260, 6 | 130 x 90; 156 x 29 ground |
| resort | Cottage_1 | 291, -98.6, 5.1 | 113 x 77; 102 x 21 ground |
| resort | Cottage_2 | 310.9, -86.4, 5.95 | 123 x 85; 148 x 30 ground |
| resort | Cottage_3 | 292.6, -69.4, 6 | 159 x 94; 140 x 60 ground |
| resort | Cottage_4 | 333.6, -56.6, 6 | 120 x 111; 101 x 41 ground |
| resort | Lodge | 214.2, -71.5, 6 | 206 x 56; 159 x 31 ground |
| resort | Lodge_b | 246.8, -71.9, 6 | 200 x 50; 142 x 26 ground |
| route_91 | House_6 | -171.6, -237.75, 6 | 207 x 43; 187 x 28 ground |
| route_91 | House_6b | -162.4, -238.8, 6 | 228 x 142; 268 x 89 ground |
| route_91 | House_7 | -229, -203.3, 6 | 181 x 91; 179 x 47 ground |
| village | Church | -105.4, -39.3, 6 | 181 x 57; 98 x 20 ground |
| village | Garage_3 | -25.7, -17.6, 6 | 133 x 85; 148 x 37 ground |
| village | Garage_4 | -0.4, -62.9, 6 | 215 x 72; 221 x 39 ground |
| village | Garage_5 | 34.3, -13.8, 6 | 70 x 71; 128 x 37 ground |
| village | Hall | -156.6, -58.7, 6 | 220 x 48; 212 x 48 ground |
| village | Hall_b | -145.4, -57.3, 6 | 147 x 59; 157 x 33 ground |
| village | House_1 | -125.9, -87, 6 | 175 x 88; 228 x 62 ground |
| village | House_1b | -114.3, -86.9, 6 | 151 x 61; 96 x 22 ground |
| village | House_2 | -64.9, -71.6, 6 | 236 x 95; 191 x 42 ground |
| village | House_3 | -50, -17.9, 6 | 159 x 69; 93 x 20 ground |
| village | House_4 | -17.9, -65.1, 6 | 162 x 102; 206 x 44 ground |
| village | House_5 | 10.6, -11, 6 | 173 x 88; 186 x 31 ground |
| village | House_5b | 10.4, -15.6, 6 | 166 x 129; 202 x 88 ground |

- `CmbYard_CanteenShut` is the beach canteen shut for the season, on `CmbShore_Canteen`'s ground point. It has no row and no night picture: swap it in on the canteen's row.
- **Snow**, `Sprites/Cumberland/Snow/`: one mask per building in the exact format of `Art/Resources/HouseSnow/` (one byte a pixel; low six bits: how much snow covers it first; top two:
  tone), same size and name as the building's picture. The game loads masks from `Resources/HouseSnow`, which was outside this work: **move the files there** to use them. Move, do not copy: `FoliageSnowBridgeTests` finds a mask's building by its name under `Art/Sprites`, and two files of one name would confuse it.

## 4. Lamps

No lamp is painted into any picture. None was moved or removed, and one was added: an incandescent lamp over the hall's new stage door (9.225, -5.3, 2.32 from the hall's
ground point). Every lamp is in its building's sidecar (`light.lights`: place in metres and in the
picture, kind, colour, reach). The village and the farms are incandescent at the doors with one sodium yard light a barn; the marina, the inn and the club are LED.
The `_glow` pictures are lit window glass only, now by room: amber, pale, low, and some dark. House 4 is shut for the winter and lights its kitchen only.

## 5. The order to place the nine scenes

Each is whole on its own.

1. `cmb_fork` (the store): the first thing a visitor from Nine Mile Creek meets, small, and it holds the street lamps and the board.
2. `cmb_village`. 3. `cmb_route_91`. After these three the road from the seam to Rocky Point is complete.
4. `cmb_marina_ashore`, then 5. `cmb_marina`: the apron before the floats, so the gangways have something to hang from.
6. `cmb_resort`. 7. `cmb_clubhouse`. 8. `cmb_course` (nothing in it changed). 9. `cmb_north_beach`.

The two farms' yards are rows of `cmb_fork`, the nearest record, but the farm buildings themselves still have no row (question 2 below).
**Leave the ledges and bank faces out** (`CmbShore_Ledge_*`, `CmbShore_BankFace_*`): the coast session is drawing new ones.

## 6. Memory

Uncompressed, day and night pictures together.

| Kit | Before (MB) | Now (MB) |
|---|---|---|
| houses | 17.6 | 17.9 |
| village | 10.1 | 10.4 |
| resort | 16.2 | 16.5 |
| marina | 5.4 | 5.5 |
| course | 7.4 | 7.4 |
| shore | 1.7 | 1.7 |
| yard (new) | 0.0 | 3.2 |
| snow masks (new, one byte a pixel) | 0 | 6.1 |
| **all** | 58.3 | 68.7 |

The marina's water side and the bar float are not in the table: their pictures kept their sizes.

The largest single picture is still the inn, about 12 MB with its night picture; it can be cut along its fire wall if it must be streamed.

## 7. The audit: before and after

What the old pictures were, measured, and what these are. As black shapes the old garages 1 to 5 were one shape (0 % apart), as were 6 and 7; the houses were already 17 % apart or more.

| Building | One tone fills (picture) | One tone fills (roof) | Windows with no depth | Tones its windows show at night |
|---|---|---|---|---|
| Barn North | 52 % -> 16 % | 81 % -> 28 % | 3 of 3 -> 0 of 4 | 1 -> 1 |
| Barn South | 38 % -> 14 % | 47 % -> 19 % | 4 of 4 -> 0 of 6 | 1 -> 1 |
| BoatShed | 32 % -> 17 % | 51 % -> 30 % | 8 of 8 -> 0 of 8 | 1 -> 4 |
| Canteen | 43 % -> 17 % | 81 % -> 36 % | 1 of 1 -> 0 of 1 | 1 -> 1 |
| CartShed | 40 % -> 19 % | 49 % -> 25 % | 0 of 0 -> 0 of 0 | 0 -> 0 |
| ChangeHut 1 | 46 % -> 24 % | 82 % -> 44 % | 0 of 0 -> 0 of 0 | 0 -> 0 |
| ChangeHut 2 | 45 % -> 20 % | 82 % -> 38 % | 0 of 0 -> 0 of 0 | 0 -> 0 |
| Church | 26 % -> 13 % | 44 % -> 24 % | 7 of 7 -> 0 of 6 | 1 -> 2 |
| Clubhouse | 49 % -> 31 % | 71 % -> 44 % | 8 of 8 -> 0 of 13 | 1 -> 9 |
| Cottage a | 30 % -> 19 % | 53 % -> 35 % | 4 of 5 -> 0 of 5 | 1 -> 4 |
| Cottage aTurned | 31 % -> 15 % | 54 % -> 28 % | 4 of 5 -> 0 of 5 | 1 -> 5 |
| Cottage b | 28 % -> 13 % | 50 % -> 23 % | 1 of 1 -> 0 of 1 | 1 -> 1 |
| Cottage c | 21 % -> 12 % | 41 % -> 26 % | 5 of 5 -> 0 of 6 | 1 -> 4 |
| Farmhouse North | 21 % -> 10 % | 43 % -> 20 % | 4 of 4 -> 0 of 4 | 1 -> 4 |
| Farmhouse South | 25 % -> 21 % | 45 % -> 37 % | 4 of 4 -> 0 of 5 | 1 -> 3 |
| Garage 1 | 32 % -> 21 % | 50 % -> 29 % | 1 of 1 -> 0 of 1 | 1 -> 1 |
| Garage 2 | 32 % -> 18 % | 50 % -> 23 % | 1 of 1 -> 0 of 1 | 1 -> 1 |
| Garage 3 | 32 % -> 29 % | 50 % -> 41 % | 4 of 4 -> 0 of 4 | 1 -> 1 |
| Garage 4 | 32 % -> 13 % | 50 % -> 20 % | 1 of 1 -> 0 of 2 | 1 -> 2 |
| Garage 5 | 32 % -> 21 % | 50 % -> 31 % | 4 of 4 -> 0 of 1 | 1 -> 1 |
| Garage 6 | 47 % -> 18 % | 74 % -> 32 % | 1 of 1 -> 0 of 2 | 1 -> 2 |
| Garage 7 | 47 % -> 26 % | 74 % -> 42 % | 1 of 2 -> 0 of 2 | 1 -> 2 |
| Hall | 54 % -> 28 % | 81 % -> 42 % | 8 of 8 -> 0 of 8 | 1 -> 7 |
| House 1 | 44 % -> 22 % | 62 % -> 33 % | 4 of 5 -> 0 of 7 | 1 -> 4 |
| House 2 | 38 % -> 21 % | 52 % -> 31 % | 3 of 3 -> 0 of 7 | 1 -> 5 |
| House 3 | 49 % -> 26 % | 70 % -> 39 % | 4 of 5 -> 0 of 7 | 1 -> 6 |
| House 4 | 43 % -> 22 % | 64 % -> 39 % | 6 of 8 -> 0 of 8 | 1 -> 4 |
| House 5 | 48 % -> 21 % | 73 % -> 31 % | 3 of 3 -> 0 of 3 | 1 -> 3 |
| House 6 | 33 % -> 25 % | 50 % -> 38 % | 2 of 2 -> 0 of 3 | 1 -> 2 |
| House 7 | 23 % -> 17 % | 36 % -> 29 % | 4 of 4 -> 0 of 5 | 1 -> 4 |
| Lodge | 40 % -> 13 % | 65 % -> 25 % | 52 of 52 -> 0 of 60 | 1 -> 9 |
| Office | 26 % -> 21 % | 48 % -> 40 % | 6 of 6 -> 0 of 6 | 1 -> 3 |
| Store | 39 % -> 25 % | 59 % -> 40 % | 4 of 4 -> 0 of 4 | 1 -> 2 |
| Washrooms | 27 % -> 23 % | 52 % -> 44 % | 1 of 1 -> 0 of 1 | 1 -> 1 |

## 8. Tests and lines for other files

- **Changed**: the seven `Cumberland*BakeTests` count the rows of their records; each now skips `prop.cmb_yard_*`. No pinned count moved.
- `docs/design/cmb-key-scenes/tools/cmb_key_scenes.py --check` will report the records as different: it does not know the yard rows (`cmb-yard-kit/rows.cjs` writes them).
  `docs/design/cmb-key-scenes/rows.tsv` and its README's row counts do not list them either. Both were outside this work.
- **Lines for `docs/art/rigs/README.md`:**

  > `cmb-finish/`: Cumberland's shared finish (roofs, walls, windows, building details, snow masks) and its check. Called by every `cmb-*-kit`; a change here re-bakes them all.
  >
  > `cmb-yard-kit/`: what stands around Cumberland's buildings and on its docks, one group a building, with its rows in Cumberland's key-scene records.

## 9. Still a stand-in, or not done

- The roads are not laid (as before), and the store's pumps, the picnic tables on the marina apron and the hulls on the hard are the reused pictures the records name.
- The parked cars and the travel lift stay reference only.
- The inn's front door cannot be seen: this camera looks over the porch roof. The steps, the urns and the red runner say where it is.
- Walkers pass behind a building's whole picture, porch roofs included. If someone must be seen on the inn's porch, the porch roof needs a picture of its own.
- A yard group is one picture and sorts as one. The deepest (the widow's garden, the skiff on her trailer) are about 4 m deep: a walker cannot stand inside them.

## 10. Questions, with a recommendation

1. **The south barn's cow house** splits its collider in two over the same ground. Recommend: accept it.
2. **The farm buildings have no rows.** Recommend: a tenth record, `keyscene.cmb_farms`, holding the four buildings and the six farm yard groups now listed under the fork.
3. **The snow masks' home.** Recommend: move them to `Resources/HouseSnow` with the first scene that is placed, not all at once.
4. **House 4 is for sale and shut for the winter.** Recommend: keep it boarded until it is bought, then bake a second picture with its shutters open.

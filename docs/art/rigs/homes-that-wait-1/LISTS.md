# Lists for the game side

Written by `node bake.cjs manifest` from `data/`. All numbers are pixels from the top left of the picture unless they say metres. 32 pixels to the metre.

## Homes

Every step of a house has the same size, pivot, ground line and door. Nine pictures for the warm months: `boarded`, `moving`, `opened`, `lived_a b c`, `grown_a b c`. Four for the winter: `boarded_winter` in the place of `boarded`, and `winter_a b c` in the place of both `lived` and `grown`. From `opened` on there is a night picture beside each step (`_night`), and for the St Peters houses a light mask (`_emit`). Every day picture has a snow mask (`_snow`).

| House | Village | Size | Pivot | Ground line | Door sill | Door seen | Smoke | Lights: opened, a, b, c | Households a, b, c | All steps, packed MB |
|---|---|---|---|---|---|---|---|---|---|---|
| `cmb_farmNorth` | Cumberland | 348 x 433 | 173, 289 | 404 | 265, 307 | no | 122, 138 | 1, 2, 2, 2 | henKeepers, youngFamily, netMender | 5.17 |
| `cmb_farmSouth` | Cumberland | 361 x 478 | 180, 329 | 451 | 259, 316 | no | 154, 72; 103, 174 | 1, 3, 3, 3 | carpenter, potFisher, beeKeepers | 5.92 |
| `cmb_house1` | Cumberland | 413 x 423 | 206, 219 | 403 | 206, 125 | no | 206, 12; 206, 28; 177, 201 | 1, 4, 4, 4 | carpenter, potFisher, beeKeepers | 6 |
| `cmb_house2` | Cumberland | 483 x 397 | 287, 225 | 372 | 287, 121 | no | 415, 48; 415, 65 | 1, 3, 3, 3 | oldGardeners, rowers, youngFamily | 6.58 |
| `cmb_house3` | Cumberland | 519 x 360 | 242, 202 | 337 | 453, 276 | no | 41, 31 | 1, 4, 4, 4 | netMender, henKeepers, potFisher | 6.41 |
| `cmb_house4` | Cumberland | 399 x 455 | 201, 268 | 436 | 201, 164 | no | 89, 36; 89, 52; 313, 36; 313, 52 | 1, 4, 4, 4 | beeKeepers, carpenter, rowers | 6.23 |
| `cmb_house5` | Cumberland | 429 x 405 | 212, 253 | 392 | 212, 322 | no | 340, 11; 103, 39 | 1, 2, 2, 2 | youngFamily, netMender, oldGardeners | 5.97 |
| `cmb_house6` | Cumberland | 483 x 388 | 256, 257 | 360 | 142, 232 | no | 285, 42 | 1, 2, 2, 2 | potFisher, beeKeepers, henKeepers | 6.43 |
| `cmb_house7` | Cumberland | 496 x 430 | 320, 292 | 401 | 447, 279 | no | 320, 133 | 1, 3, 3, 3 | rowers, oldGardeners, carpenter | 7.32 |
| `nmc_centreGable` | NineMileCreek | 429 x 327 | 155, 303 | 322 | 155, 289 | yes | 72, 9; 357, 43 | 1, 6, 6, 6 | henKeepers, youngFamily, netMender | 4.82 |
| `nmc_creek1` | NineMileCreek | 881 x 535 | 415, 243 | 511 | 415, 151 | no | 177, 11 | 1, 6, 6, 6 | henKeepers, youngFamily, netMender | 16.18 |
| `nmc_creek2` | NineMileCreek | 591 x 584 | 231, 241 | 493 | 231, 154 | no | 231, 12 | 1, 3, 3, 3 | carpenter, potFisher, beeKeepers | 11.85 |
| `nmc_creek3` | NineMileCreek | 802 x 521 | 367, 243 | 493 | 367, 146 | no | none | 1, 4, 4, 4 | oldGardeners, rowers, youngFamily | 14.35 |
| `nmc_creek4` | NineMileCreek | 925 x 541 | 472, 248 | 507 | 472, 151 | no | none | 1, 3, 3, 3 | netMender, henKeepers, potFisher | 17.18 |
| `nmc_creek5` | NineMileCreek | 721 x 414 | 479, 258 | 392 | 479, 355 | yes | 292, 12; 666, 12 | 1, 4, 4, 4 | beeKeepers, carpenter, rowers | 10.25 |
| `nmc_creek6` | NineMileCreek | 447 x 367 | 236, 194 | 344 | 236, 286 | no | 47, 13 | 1, 2, 2, 2 | youngFamily, netMender, oldGardeners | 5.63 |
| `nmc_creek7` | NineMileCreek | 633 x 409 | 228, 228 | 382 | 228, 325 | no | 380, 12 | 1, 1, 1, 1 | potFisher, beeKeepers, henKeepers | 8.89 |
| `nmc_estate1` | NineMileCreek | 919 x 540 | 461, 291 | 515 | 440, 199 | no | 765, 214; 331, 71 | 1, 4, 4, 4 | henKeepers, youngFamily, netMender | 17.04 |
| `nmc_estate2` | NineMileCreek | 1024 x 487 | 533, 279 | 462 | 533, 177 | no | 354, 31; 712, 31; 979, 94 | 1, 5, 5, 5 | carpenter, potFisher, beeKeepers | 17.12 |
| `nmc_estate3` | NineMileCreek | 1169 x 749 | 617, 499 | 727 | 617, 397 | no | 401, 219; 833, 219; 183, 275 | 1, 4, 4, 4 | oldGardeners, rowers, youngFamily | 30.06 |
| `nmc_estate4` | NineMileCreek | 1220 x 504 | 515, 270 | 464 | 515, 361 | yes | 368, 55; 662, 55 | 1, 8, 8, 8 | netMender, henKeepers, potFisher | 21.11 |
| `nmc_estate5` | NineMileCreek | 704 x 455 | 262, 286 | 434 | 262, 388 | yes | 110, 12; 414, 12 | 1, 5, 5, 5 | beeKeepers, carpenter, rowers | 11 |
| `nmc_estate6` | NineMileCreek | 736 x 528 | 376, 343 | 505 | 376, 251 | no | none | 1, 1, 1, 1 | youngFamily, netMender, oldGardeners | 13.34 |
| `nmc_gardenCape` | NineMileCreek | 491 x 379 | 190, 211 | 354 | 190, 276 | yes | 190, 11 | 1, 5, 5, 5 | rowers, oldGardeners, carpenter | 6.39 |
| `nmc_hipBungalow` | NineMileCreek | 424 x 341 | 198, 306 | 336 | 195, 296 | yes | 96, 63 | 1, 3, 3, 3 | carpenter, potFisher, beeKeepers | 4.96 |
| `nmc_redSaltbox` | NineMileCreek | 473 x 436 | 218, 279 | 418 | 317, 329 | yes | 163, 11 | 1, 6, 6, 6 | oldGardeners, rowers, youngFamily | 9.05 |
| `nmc_sageCottage` | NineMileCreek | 398 x 345 | 175, 245 | 315 | 304, 232 | no | 103, 11 | 1, 2, 2, 2 | netMender, henKeepers, potFisher | 6.02 |
| `nmc_saleSaltbox` | NineMileCreek | 373 x 493 | 243, 418 | 488 | 232, 406 | yes | 249, 65 | 1, 3, 3, 3 | rowers, oldGardeners, carpenter | 6.31 |
| `nmc_summerCottage` | NineMileCreek | 389 x 557 | 190, 291 | 521 | 317, 264 | no | 270, 91 | 1, 2, 2, 2 | potFisher, beeKeepers, henKeepers | 7.44 |
| `rpt_brookHouse` | RicePoint | 289 x 408 | 147, 274 | 389 | 75, 365 | yes | 107, 24 | 1, 2, 2, 2 | netMender, henKeepers, potFisher | 4.05 |
| `rpt_coveHouse` | RicePoint | 359 x 266 | 180, 155 | 246 | 114, 176 | yes | 263, 11 | 1, 1, 1, 1 | beeKeepers, carpenter, rowers | 3.28 |
| `rpt_marshCottage` | RicePoint | 323 x 259 | 165, 164 | 238 | 165, 215 | yes | 82, 12 | 1, 2, 2, 2 | youngFamily, netMender, oldGardeners | 2.87 |
| `rpt_pointHouse` | RicePoint | 395 x 314 | 199, 200 | 301 | 199, 270 | yes | 306, 11 | 1, 3, 3, 3 | oldGardeners, rowers, youngFamily | 4.26 |
| `rpt_strandHouse` | RicePoint | 452 x 342 | 230, 226 | 321 | 230, 297 | yes | 230, 17 | 1, 3, 3, 3 | potFisher, beeKeepers, henKeepers | 5.31 |
| `rpt_wharfHouse` | RicePoint | 303 x 413 | 149, 288 | 389 | 77, 358 | yes | 149, 28 | 1, 2, 2, 2 | rowers, oldGardeners, carpenter | 4.3 |
| `sp_basilGambrel` | StPeters | 296 x 484 | 149, 336 | 464 | 149, 410 | yes | 213, 114 | 1, 4, 4, 4 | netMender, henKeepers, potFisher | 6.28 |
| `sp_creamSaltbox` | StPeters | 298 x 437 | 149, 289 | 417 | 149, 363 | yes | 149, 11; 149, 30 | 1, 3, 3, 3 | youngFamily, netMender, oldGardeners | 5.71 |
| `sp_ginnyCottage` | StPeters | 428 x 372 | 244, 264 | 340 | 98, 251 | no | 326, 11; 183, 59 | 1, 2, 2, 2 | potFisher, beeKeepers, henKeepers | 6.98 |
| `sp_harbourGable` | StPeters | 340 x 411 | 170, 286 | 386 | 170, 354 | yes | 96, 11 | 1, 2, 2, 2 | henKeepers, youngFamily, netMender | 6.13 |
| `sp_laneCape` | StPeters | 301 x 361 | 151, 226 | 344 | 151, 275 | yes | 88, 12 | 1, 2, 2, 2 | rowers, oldGardeners, carpenter | 4.77 |
| `sp_laneSaltbox` | StPeters | 298 x 361 | 153, 226 | 344 | 153, 275 | yes | 90, 12 | 1, 2, 2, 2 | henKeepers, youngFamily, netMender | 4.72 |
| `sp_nursesEll` | StPeters | 268 x 436 | 136, 265 | 416 | 164, 384 | yes | 136, 10; 136, 27 | 1, 6, 6, 6 | youngFamily, netMender, oldGardeners | 5.13 |
| `sp_redSaltbox` | StPeters | 296 x 446 | 150, 294 | 424 | 150, 370 | yes | 150, 12; 150, 30 | 1, 5, 5, 5 | potFisher, beeKeepers, henKeepers | 5.79 |
| `sp_sageCottage` | StPeters | 285 x 434 | 143, 290 | 414 | 143, 360 | yes | 143, 10; 143, 26 | 1, 4, 4, 4 | rowers, oldGardeners, carpenter | 5.43 |
| `sp_teachersCape` | StPeters | 298 x 371 | 153, 233 | 351 | 153, 282 | yes | 90, 11 | 1, 3, 3, 3 | beeKeepers, carpenter, rowers | 4.85 |
| `sp_whiteFarmhouse` | StPeters | 364 x 493 | 207, 328 | 471 | 207, 417 | yes | 207, 12; 207, 28 | 1, 6, 6, 6 | carpenter, potFisher, beeKeepers | 7.87 |
| `sp_whiteGable` | StPeters | 341 x 440 | 145, 292 | 420 | 145, 366 | yes | 145, 10; 145, 27; 145, 115; 145, 131 | 1, 4, 4, 4 | oldGardeners, rowers, youngFamily | 6.58 |

### What a player can walk into

The whole footprint is solid in every step. `boarded`: the door does not open. From `moving` on it opens. The things on the ground are listed for each step in `data/homes/<key>.json` under `blocks` (drawn into the house picture) and `yard` (pictures of their own). `soft` means a player may walk through it: grass and low flowers.

## Snow

Every day picture in this kit has a grey picture of the same size beside it, `<name>_snow.png`, in the form the game's houses have today in `Assets/_Project/Art/Resources/HouseSnow/`. There it must carry the same name as the picture it belongs to, so `sp_laneCape/boarded_winter_snow.png` goes in under whatever name `boarded_winter.png` is given. The low six bits of a pixel say at what cover it turns white, 1 first and 63 last, 0 never. The top two are the tone: lit, soft, shaded, joint. A snow mask is data, not colour: no colour conversion, no smoothing, no packing that changes the number.

## The shed

| Shed | Size | Pivot | Ground line | Large door | Small door | Lamps | Pictures | Packed MB |
|---|---|---|---|---|---|---|---|---|
| `8m_south` | 306 x 264 | 158, 150 | 215 | 211, 207 | 67, 207 | lamp 94, 166; window 128, 166 | 23 | 3.31 |
| `8m_east` | 255 x 366 | 116, 231 | 316 | 217, 190 (side, not seen) | 172, 309 | lamp 144, 268; window 81, 268 | 23 | 3.83 |
| `12m_south` | 434 x 264 | 222, 150 | 215 | 339, 207 | 67, 207 | lamp 94, 166; window 128, 166; window 203, 166 | 23 | 4.7 |
| `12m_east` | 255 x 448 | 116, 272 | 399 | 217, 190 (side, not seen) | 172, 391 | lamp 144, 350; window 81, 350 | 23 | 4.68 |

No smoke: the shed has no chimney. Inside: 8 x 6 or 12 x 6 whole squares of 1 m, floor 0.3 m above the ground.

| Stage | Go in | Solid | On the ground |
|---|---|---|---|
| `0_lot` | no | the board only | the board’s post |
| `1_stakes` | no | nothing but the heap of stones; a player may step over the string | a heap of stones |
| `2_footing` | no | the whole footprint | a stack of timber, a heap of stones |
| `3_frame` | no | the whole footprint | a stack of timber, sawhorses, the ladder’s foot |
| `4_half` | no | the whole footprint | the pile of boards, sawhorses |
| `5_done` | yes | the whole footprint | nothing |

`5_open` is the finished shed with the large doors standing open, for working hours: solid as `5_done`, but the large doorway is free.

## Lots

| Lot | Metres | Whole picture | Pivot | Way in |
|---|---|---|---|---|
| `shore_small` | 16 x 14 | 540 x 384 | 270, 192 | 2.4 m wide, -3.52 m from the middle |
| `shore_middle` | 28 x 20 | 924 x 507 | 462, 254 | 2.4 m wide, -6.16 m from the middle |
| `shore_large` | 44 x 26 | 1436 x 631 | 718, 316 | 2.4 m wide, -9.68 m from the middle |
| `town_small` | 16 x 14 | 540 x 384 | 270, 192 | 2.4 m wide, -3.52 m from the middle |
| `town_middle` | 28 x 20 | 924 x 507 | 462, 254 | 2.4 m wide, -6.16 m from the middle |
| `town_large` | 44 x 26 | 1436 x 631 | 718, 316 | 2.4 m wide, -9.68 m from the middle |
| `farm_small` | 16 x 14 | 540 x 384 | 270, 192 | 2.4 m wide, -3.52 m from the middle |
| `farm_middle` | 28 x 20 | 924 x 507 | 462, 254 | 2.4 m wide, -6.16 m from the middle |
| `farm_large` | 44 x 26 | 1436 x 631 | 718, 316 | 2.4 m wide, -9.68 m from the middle |

Only the corner posts, the board and the larger stones are solid (`data/lots.json`, `pieces`). A player can walk over everything else.

## Yard things

| Thing | Size | Pivot | Solid, metres |
|---|---|---|---|
| `cart` | 99 x 63 | 67, 50 | -2.05 to 1 east, -0.62 to 0.62 north |
| `cart_blue` | 99 x 63 | 32, 50 | -1 to 2.05 east, -0.62 to 0.62 north |
| `washSmall_begun` | 132 x 54 | 66, 52 | -1.9 to 1.9 east, -0.12 to 0.12 north |
| `washSmall_grown` | 170 x 54 | 85, 52 | -2.5 to 2.5 east, -0.12 to 0.12 north |
| `wash_begun` | 132 x 54 | 66, 52 | -1.9 to 1.9 east, -0.12 to 0.12 north |
| `wash_grown` | 170 x 54 | 85, 52 | -2.5 to 2.5 east, -0.12 to 0.12 north |
| `nets_begun` | 90 x 44 | 45, 37 | -1.3 to 1.3 east, -0.32 to 0.36 north |
| `nets_grown` | 158 x 45 | 78, 38 | -2.4 to 2.4 east, -0.32 to 0.36 north |
| `pots_begun` | 68 x 32 | 29, 26 | -0.95 to 1.25 east, -0.3 to 0.3 north |
| `pots_grown` | 98 x 45 | 45, 37 | -1.45 to 1.75 east, -0.3 to 0.3 north |
| `barrow_begun` | 69 x 51 | 32, 43 | -0.95 to 1.2 east, -0.4 to 0.4 north |
| `barrow_grown` | 69 x 41 | 32, 33 | -0.95 to 1.2 east, -0.4 to 0.4 north |
| `sawhorses_begun` | 78 x 36 | 39, 28 | -1.2 to 1.2 east, -0.42 to 0.42 north |
| `sawhorses_grown` | 120 x 37 | 39, 29 | -1.2 to 2.5 east, -0.42 to 0.42 north |
| `boat_begun` | 114 x 44 | 57, 34 | -1.75 to 1.75 east, -0.58 to 0.58 north |
| `boat_grown` | 114 x 51 | 57, 34 | -1.75 to 1.75 east, -0.7 to 0.58 north |
| `hives_begun` | 50 x 36 | 25, 31 | -0.8 to 0.8 east, -0.3 to 0.3 north |
| `hives_grown` | 78 x 36 | 39, 31 | -1.2 to 1.2 east, -0.32 to 0.32 north |
| `hens_begun` | 86 x 74 | 37, 50 | -0.95 to 1.6 east, -0.75 to 0.75 north |
| `hens_grown` | 118 x 74 | 37, 50 | -0.95 to 2.4 east, -0.85 to 0.75 north |
| `longGrass_a` | 79 x 42 | 40, 31 | no |
| `longGrass_b` | 66 x 40 | 32, 30 | no |
| `longGrass_c` | 106 x 41 | 52, 32 | no |
| `longGrass_a_winter` | 79 x 42 | 40, 31 | no |
| `longGrass_b_winter` | 66 x 40 | 32, 30 | no |
| `longGrass_c_winter` | 106 x 41 | 52, 32 | no |
| `goods_1` | 52 x 24 | 25, 17 | -0.8 to 0.8 east, -0.3 to 0.3 north |
| `goods_2` | 97 x 35 | 49, 29 | -1.6 to 1.6 east, -0.35 to 0.5 north |
| `goods_3` | 160 x 57 | 78, 41 | -2.5 to 2.5 east, -0.75 to 0.6 north |

## Memory

Plain is four bytes for a pixel, packed is one byte for a pixel.

| What | Pictures | Plain MB | Packed MB |
|---|---|---|---|
| Everything in this kit | 2192 | 1730.64 | 432.66 |
| All 47 houses, all steps | 1832 | 1557.37 | 389.34 |
| The shed, all four, three paints | 172 | 66.09 | 16.52 |
| One 8 m shed, one paint, all stages and the inside | 21 | 6.47 | 1.62 |
| Lots | 130 | 106.1 | 26.52 |
| Yard things | 58 | 1.08 | 0.27 |
| Proposed homes at St Peters, one household each | 44 | 18.15 | 4.54 |
| Proposed homes at Nine Mile Creek, one household each | 54 | 47.74 | 11.94 |
| Proposed homes at Cumberland, one household each | 54 | 38.57 | 9.64 |
| Proposed homes at Rice Point, one household each | 36 | 12.3 | 3.08 |
| First version: one house, all its steps and yard things | 72 | 19.46 | 4.86 |
| The same with one household only | 40 | 9.41 | 2.35 |

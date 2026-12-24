# Sea life, second pass: how to take it in

The kit is `docs/art/rigs/sea-life-2/`. `sheets.json` there lists all 387 sheets with cell, rows, columns and pivot. Nothing in the
game has been changed. The golden cod is untouched, and so are all catch rules.

## Swap table

"Same grid" means the same file name, cell, rows, columns and pivot: copy the new file over the old one and change nothing else.

| Old sheet | New sheet (`sheets/`) | Same grid |
|---|---|---|
| `sea-life-shell-1` `Crust2_lobster_*`, `Live_lobster_*` (walk, rear, defend, rest, feed, flip) | same names, the 105 mm lobster | yes |
| `Crust2_crab_*`, `Live_crab_*` (walk, rear, defend, rest, feed, sidle, burrow) | same names, the 130 mm rock crab | yes |
| `Crust2_greencrab_*`, `Live_greencrab_*` | same names, the 80 mm green crab (it was 67) | yes |
| `Crust2Held_lobster`, `_crab`, `_greencrab` | same names | yes |
| `CatchItem2_lobster`, `_crab`, `_greencrab` | same names | yes |
| `LobsterDeck`, `RockCrabDeck`, `GreenCrabDeck` (true size) | same names | yes |
| `DenStone_back`, `DenStone_front` | same names, stone A | yes |
| `MusselBed_*`, `OysterBed_*` (Full, Part, Bare; A, B, C) | same names, the same cover pixel for pixel | yes |
| `ClamSquirt` | same name | yes |
| `ShellPlate_lobster_*`, `ShellPlate_sea_scallop_*`, `ShellPlate_atlantic_surf_clam_*` (small, large) | same names | yes |
| `sea-life-finfish-1/plates/FishPlate_flounder_*` | same names | yes |
| `sea-life-finfish-1/sheets/Fish_herring*`, `Fish_smelt*`: swim, dart, thrash, roll, jump, turn, feed | same names | yes |
| `Fish_tomcod*`, `Fish_cunner*`: thrash, roll, jump, deck, gill, tail, cradle | same names | yes |
| `Fish_bass*`, `Fish_haddock*`: every state but shadow | same names | yes |
| `held/lobster`, `crab`, `greencrab`, `tomcod`, `cunner`, `bass`, `haddock` `.json` | same names, the same form; a hen's file has one more material, `EGGS` | yes |

A fish state that is not in the list has no changed colour: keep the old sheet.

## New sheets

| New | What it is |
|---|---|
| `Crust2_`, `Live_`, `Crust2Held_`, `CatchItem2_` + `lobster62`, `lobster83`, `lobster140` | the other three sizes, on the same grids as `lobster` |
| the same + `lobster62hen`, `lobster83hen`, `lobster105hen`, `lobster140hen` | hens carrying eggs |
| the same + `crab70`, `crab102` | the smaller rock crabs |
| `LobsterDeck_62`, `_62hen` and so on, `RockCrabDeck_70`, `_102` | true size on the deck, on the old deck grid |
| `LobsterDeck2x_62` to `_140hen`, `RockCrabDeck2x_70`, `_102`, `_130`, `GreenCrabDeck2x_80` | **double size, for the deck only.** 48 x 48, eight columns: crawl 0 to 5, rear, defend; pivot (24, 25) |
| `DenStone_B_*`, `DenStone_C_*`, `DenStone_D_*` (back, front) | three more den stones, on the first one's grid |
| `ShellPlate_lobster_hen_small`, `_large` | the hen's plate |
| `held/<animal and size>.json` | the mesh in the hand for each size and each hen |

## What needs code

1. **Pick a sheet by size.** A landed lobster has a measured shell length. Nearest of 62, 83, 105, 140, but never across the gauge:
   under 83 shows 62, 83 and over never shows 62. Rock crab the same with 70, 102, 130. **Proposal:** 62 up to 82, 83 up to 93,
   105 up to 121, 140 above; rock crab 70 up to 101, 102 up to 115, 130 above.
2. **Hens.** The pot already rolls for eggs; show the `hen` sheet, mesh and plate when it says so.
3. **Double size.** The `2x` sheets import at the same 32 pixels to a unit, so they come out twice as large. They must not be used in
   the water, in the hand or in a crate. Another double-size deck set is going in already: use one or the other, not both.
4. **Dens.** Choose one of four by the den's slot, not at random each day. Draw back, lobster, front. At ten pixels behind the pivot
   she is fully hidden, at the pivot her claws show, eight pixels in front she is out; move her straight south between them.
5. **The flash.** Herring and smelt flash only in columns 1 and 4 of `turn`. A shoal must play `turn` when it changes heading, each
   fish a little after the one ahead of it, or there will be no flash at all. `review/shoal_new.gif` shows the timing.
6. **The clam jet** keeps four frames, its foot on the bottom row at column 16 as before. It leans left; turn it over for the other side.
7. **Import**: point filter, no compression, the pivot from `sheets.json`, as for the older sheets.
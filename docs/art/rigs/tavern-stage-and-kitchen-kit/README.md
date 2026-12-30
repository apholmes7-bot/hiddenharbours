# Tavern stage and kitchen kit (St Peters tavern)

Ten set pieces for the St Peters tavern: a low band stage for the barroom's north wall (two widths), its chairs, a
"MUSIC TONIGHT" chalk board, and the back room's kitchen (cast-iron range, a pot, a kettle, a stores shelf and a prep
counter).

It is a sibling of `../tavern-flat-and-bar-kit/` and draws on that kit's builders, light pass, look pass and frame
drawer, all loaded unmodified (`lib/host.cjs`). Same look: 32 px = 1 m at scale 1, the 40 degree 3/4 view, flat stepped
tones, no keyline, no dither, no lone pixels, everything on the pixel grid. Pieces show their south face at dir 4, so a
piece set against the north wall is seen face-on.

## The pieces

Sizes are width x depth x height. Pixels are the measured dir-4 (face-on) picture: width x 32 across; depth x 32 x sin 40 for a top plus
height x 32 x cos 40 for a front, down.

| # | Key | Id | Metres | Dir-4 picture | Notes |
|---|-----|----|--------|---------------|-------|
| 1 | `stage` | `prop.tavern_stage` | 5.3 x 2.0 x 0.30 | 170 x 48 px | boards run left to right, dark front riser, top lighter than the room's floor; walkable top (`standOn` at 0.30 m) |
| 2 | `stageSmall` | `prop.tavern_stage_small` | 3.6 x 2.0 x 0.30 | 116 x 48 px | the same stage, narrower |
| 3 | `stageStep` | `prop.tavern_stage_step` | 1.2 x 0.30 x 0.15 | 38 x 10 px | optional loose half step to set in front of either stage |
| 4 | `stageChair` | `prop.tavern_stage_chair` | 0.42 x 0.42, seat 0.46, back 0.88 | 12 x 29 px | plain oak chair; place two |
| 5 | `musicBoard` | `prop.tavern_music_board` | 1.09 x 0.90 board, hangs at 2.10 | 35 x 24 px (board face 35 x 22) | wall piece; "MUSIC" yellow and underlined, "TONIGHT" white, in the "TODAY" board's 3 x 5 chalk letters |
| 6 | `kitchenRange` | `prop.tavern_kitchen_range` | 1.2 x 0.6, top 0.82, pipe to 2.40 | 38 x 70 px | cast iron, cream oven door, nickel rail; points `pot`, `kettle`, `cook` |
| 7 | `cookPot` | `prop.tavern_cook_pot` | 0.38 x 0.30 x 0.20 | 12 x 11 px | white enamel, chowder inside; separate piece, sits on the range's `pot` point |
| 8 | `kettle` | `prop.tavern_kettle` | 0.32 x 0.24 x 0.27 | 11 x 9 px | pale blue enamel; separate piece, sits on the range's `kettle` point |
| 9 | `storesShelf` | `prop.tavern_stores_shelf` | 1.5 x 0.4 x 1.9 | 50 x 55 px | jars, tins, sacks and a crock, crate and sack on the bottom shelf |
| 10 | `prepCounter` | `prop.tavern_prep_counter` | 1.2 x 0.6 x 0.9 | 38 x 33 px | sage base, pine top, cutting board with a loaf, a bowl |

The exact cell size and per-frame pivot of every picture are in `sheets/TavernStageKitchen.json` and in each piece's
sidecar.

### Choices made where the brief left room

- **"One step up along the whole front edge"** is read as: the platform is itself one 0.30 m step, with one dark riser
  along its whole front. `stageStep` is an optional loose half step for anyone who wants a 0.15 m rise in between.
- **Two widths** are two pieces, not a repeating middle, so the staggered board joints stay unrepeated at both sizes.
- **Lighter kitchen tones.** The new kitchen pieces are pale (white and pale blue enamel, cream door, pine top). The
  flat-and-bar kit's cloth, jug and mug are not edited here. The `pale` check measures the pot and kettle against them
  by day and under the night grade.
- **No fire, no steam.** The range is unlit; light and smoke are the game's to add.

## Run it

Node 18 or newer, built-ins only, from the repository root:

```
node docs/art/rigs/tavern-stage-and-kitchen-kit/bake.cjs                  # sheets, sidecars, manifest, sources.json
node docs/art/rigs/tavern-stage-and-kitchen-kit/checks/check-kit.cjs      # PASS/FAIL per check
node docs/art/rigs/tavern-stage-and-kitchen-kit/review/contact-sheet.cjs  # the review pictures in review/
```

The bake writes byte for byte: a second run writes nothing. **It writes only inside this folder.** It makes no Unity
asset, meta or Def; bringing the pictures into the game and placing them is a separate step in an editor.

## Files

| Path | What |
|------|------|
| `tavernStageKitchen.js` | the rig: ten pieces, their ramps, sizes, mounts and points |
| `lib/host.cjs` | loads the flat-and-bar kit's renderer files and this rig in one context |
| `bake.cjs` | writes `sheets/`, `gameplay/` and `sources.json` |
| `checks/check-kit.cjs` | files, dots, lone pixels, keylines, alpha, scale, view, sizes, letters, raised, pale, contract |
| `sheets/SetPiece_tavern_<key>.png` | one row of 8 facings a piece; frame k shows dir (8 - k) % 8 |
| `sheets/TavernStageKitchen.json` | the manifest: cells, pivots, sizes, points |
| `gameplay/tavern_<key>.gameplay.json` | one sidecar a piece: footprint, walkability, sort rule, points, frames |
| `sources.json` | hashes of the rig and every file it borrows |
| `review/stage-kitchen-contact-sheet.png` | every piece at game scale, by day and night, on grey and green |
| `review/stage-kitchen-contact-sheet-3x.png` | the same at 3x |
| `review/stage-kitchen-facings.png` | all 8 facings of every piece |
| `review/stage-kitchen-mock-rooms.png` | the pieces against a mock north wall and floor, 2x, by day and darkened |

The mock rooms are a review aid only: the wall and floor are flat fills in the room's measured tones, and the night
panel is a darkened copy, not the game's lamp light.

## What reads weakly

- The kettle (11 x 9 px) reads as a kettle by its spout and colour only; at night it is a pale blue shape.
- The chalk "N" in "TONIGHT" is a 3 x 5 glyph and reads close to an "n".
- From the east and west facings the range's pipe is seen clear of the stove body; the stage pieces are meant for the
  north wall and their other facings are there for completeness.

# The shore kit: Cumberland's north beach and the marina point's rock, Group D, baked

The pictures for the north beach's key scene, `keyscene.cmb_north_beach` (29 rows), and for the rock of the marina's point,
the five ledges and three runs of bank in `keyscene.cmb_marina` (8 rows). They are drawn in node from their records
(`Assets/_Project/Data/KeyScenes/KeyScene_cmb_north_beach.asset` and `KeyScene_cmb_marina.asset`). There is no editor and no
browser here, and no new pipeline. The builders run on the plaza-stores rasteriser (`plaza-stores/nmcStores.js`), with the marina
kit's boards and marine windows, and the resort kit's walls, gable roofs in courses, gable ends and vents. The bake is
the course's bake (`cmb-course-kit/bake.cjs`), itself the resort's. It uses the marina's crop, edge step, despeckle, night
picture and meta writer, and the resort's flat sky share and dash clean-up, all read through `require`, not copied.

## The second pass

Every building here now wears the shared finish ([`cmb-finish/`](../cmb-finish/README.md)): roofs of single shingles and sheets, walls
that have aged, windows with something behind them, rooms that light differently at night. Where the text below says a roof is one flat
tone in courses, or a wall is freshly painted, this section is the newer word. No footprint, door, ground point or facing moved.

- **The canteen**: butter yellow, a striped blind, bottles on the counter, a price board. Shut for the season it is a second picture on the
  same ground point, `CmbYard_CanteenShut` (`cmb-yard-kit`).
- **The change huts**: one chalk white under cedar, one sea green under tarred felt, both worn by the wind.
- **The ledges and bank faces are not redrawn**: the coast session is drawing new ones. Leave them out of the plan.

## What is here

| Path | What |
|---|---|
| `cmbShorePieces.js` | The new builders: the canteen, the change hut, the stairs down the bank, the lifeguard chair, the umbrella, the towel, the snow fence, the swimming line's float, the sandstone ledge, the run of red bank. |
| `bake.cjs` | Reads both records and draws one sprite per distinct piece (piece, facing, options). It draws the CANTEEN board onto the canteen and lays the stairs on the bank's own profile. It writes PNG, `_glow`, `.meta`, the manifest, the sidecars and the pins. |
| `checks/check-kit.cjs` | Draws every picture again and holds it against what is committed. It also checks the boards' words, the rows' facings, the stairs' risers, the swimming line's spacing, the colourways, the bank's sizes and the look rules (95 checks). |
| `contact-sheet.cjs` | Writes the review sheets under `review/`. |
| `gameplay/*.gameplay.json` | One sidecar per sprite: size, foot, colliders, decks, sort, walk, layer, stations, lights. The canteen's board has its corners and words. The canteen and the huts have their doors and glowing windows. The stairs carry the ground profile they were laid on. |
| `pins/*.tsv` | The bake's pins as plain tables, read by `CumberlandShoreBakeTests`. |
| `review/` | Contact sheets, 1x and 4x, day and night, on mid-grey and mid-green, beside Nine Mile Creek's garden cape. The beach review lays the beach's pieces at their rows' places over the ground. |

The sprites land in `Assets/_Project/Art/Sprites/Cumberland/Shore/` with `cmbShore.today.json`. The manifest accounts for
every Group D row of both records: its sprite, or the canteen it is drawn on, and every file's size and sha256. The marina's
other rows are the marina kit's and are not listed here.

## Bake, check, sheets

    node docs/art/rigs/cmb-shore-kit/bake.cjs              (under ten seconds)
    node docs/art/rigs/cmb-shore-kit/checks/check-kit.cjs
    node docs/art/rigs/cmb-shore-kit/contact-sheet.cjs

Give the bake a folder to bake into scratch: that writes no metas, sidecars or pins. A second bake over an unchanged tree
changes no byte and keeps every `.meta` GUID. If a record, a kit script or a shared rig library changes, bake again; the
check names what moved. The resort's and the course's scripts are among this bake's sources, so a change there needs this
bake too. The marina's record is read here, so a change to it needs this bake and the marina's check.

## The pieces

Everything is at 32 px a metre, in the camera's 40 degree three-quarter view. Sizes are width (east-west) by depth
(north-south) by height, in metres, as drawn. The pivot is the record's ground point. The sort line is the foot of the
piece's southmost solid edge (`sort.southEdgeM`, metres south of the pivot); a row's own `SortY` overrides it (the
canteen's does). The walk-blocking outline is each sidecar's `colliders`, and the floors the player stands on are its
`decks`.

| Sprite | Rows | Size (m) | Picture (px) | Pivot (px) | Drawn at | Sort line | Blocks walking | Decks |
|---|---|---|---|---|---|---|---|---|
| `CmbShore_Canteen` | 1 (+1 drawn on it) | 6 x 4 x 4.95, floor +0.15 | 214 x 222 | 107, 160 | 4 (row 6) | -2.05 | the walls | the paved pad before the hatch +0.03 |
| `CmbShore_ChangeHut_1` | 1 | 4 x 3 x 3.47, floor +0.12 | 146 x 134 | 73, 101 | 4 (row 6) | -1.55 | the walls | - |
| `CmbShore_ChangeHut_2` | 1 | 4 x 3 x 3.47, floor +0.12 | 146 x 152 | 73, 101 | 4 (row 6) | -1.55 | the walls | the shower's duckboard +0.07 |
| `CmbShore_BeachStairs` | 1 | 1.62 x 9 x 3.48 (a fall of 2.48) | 295 x 125 | 147, 63 | 6 | -4.5 | the two rails | the boardwalk, two flights (stairs) and the landing, each with its heights |
| `CmbShore_LifeguardChair` | 1 | 1.4 x 1.4 x 2.8, seat 1.9 | 48 x 96 | 24, 80 | 6 | -0.72 | the chair's legs | - |
| `CmbShore_BeachUmbrella_A` / `_B` | 2 / 2 | 2 x 2 x 2.1 | 62 x 62 | 31, 60 | 4 | -0.05 | the pole | - |
| `CmbShore_BeachTowel_A` / `_B` | 2 / 2 | 0.8 x 1.8, flat | 28 x 39 | 14, 20 | 4 | -0.9 | none (lies on the `floor` layer) | - |
| `CmbShore_DuneFence` | 9 | 6 x 0.12 x 1.28 | 6 x 157 | 2, 94 | 2 | -0.03 | the run | - |
| `CmbShore_SwimBuoy` | 5 | 0.5 x 8.25 x 0.4 (the float and its rope) | 18 x 168 | 9, 162 | 4 | -0.25 | none (in the water) | - |
| `CmbShore_SwimBuoy_end` | 1 | 0.5 x 0.5 x 0.4 | 18 x 19 | 9, 13 | 4 | -0.25 | none (in the water) | - |
| `CmbShore_Ledge_0` | 2 | 4.4 x 2.9 x 1.02 | 123 x 73 | 58, 44 | 4 | -1.35 | the beds' outlines | - |
| `CmbShore_Ledge_1` | 2 | 5.2 x 2.1 x 0.84 | 159 x 57 | 78, 34 | 4 | -1.06 | the beds' outlines | - |
| `CmbShore_Ledge_2` | 1 | 4.3 x 2.3 x 0.95 | 130 x 62 | 65, 39 | 4 | -1.07 | the beds' outlines | - |
| `CmbShore_BankFace_1` / `_2` / `_3` | 1 each | 20 x 1 x 3 | 632 x 101 / 636 x 106 / 638 x 101 | 316, 95 / 318, 95 / 319, 95 | 4 | -0.45 | the run's face | - |

- **The canteen and the change huts** face east to the beach in the record (facing 6). This camera never shows an east
  wall, so they are drawn facing the camera (facing 4), each square on its record footprint, and the rows keep facing 6; the
  manifest says `drawnAt`. The canteen is one storey of white clapboard under a gable roof. Its front has the serving hatch
  (a sliding window of two panes, a counter on brackets, two blue shutters folded back) under the navy CANTEEN board and its two goosenecks, and a
  fryer's hood stands on the roof. Its staff door is in the back. Its stations are the hatch (buy) and the staff door. Hut 1
  has two cubicles and a toilet; hut 2 has two cubicles and a cold shower on its front's east end, over a duckboard. Each
  door has a frosted light over it.
- **The CANTEEN board** (`prop.cmb_canteen_sign`) is drawn on the canteen, on its front wall over the hatch, not at the
  row's own point on the east end, where the camera cannot see it. The row points at the canteen's sprite; the sidecar gives
  the board's corners.
- **The stairs** go down the bank from its top at x 41 to the sand at x 50: a boardwalk on sleepers, a flight of four,
  a landing, a flight of eight, all on two stringers with open risers (0.155 m and 0.19 m), and a rail each side. They are laid
  on the bank's own profile, sampled each metre from the plan's height texture (`STAIRS` in the bake, `ground` in the
  sidecar). Posts and piles stop at the ground. There is no middle rail: seen along the run, it cut across every tread.
- **The lifeguard chair** faces the sea at its row's facing. Its red rescue tube hangs on its west side, where the back
  does not hide it.
- **The umbrellas and the towels** come in two colourways each: odd rows A (red and white; sky blue and white), even rows B
  (blue and yellow; butter and orange). The umbrella leans 8 degrees to the south. The towel lies on the `floor` layer.
- **The snow fence** is red-painted lath and three wires on four posts, 1.2 m tall. Its rows stand at facing 2, so at this
  camera each run is a thin upright line seen end on, as the record places it.
- **The swimming line** is six yellow floats. Each carries its rope north to the next float, with a small float each metre
  in red and white; the northmost carries none (`_end`).
- **The ledges** are slabs of red sandstone in flat beds, each bed stepped back from the one under it, in three shapes.
  The two tones are the shore rock kit's sandstone (`Art/Sprites/Shore/RockPx`), its lit and shaded values, and a paler bed.
- **The bank** is a rough, near-vertical face of sandstone beds, each front broken in and out, with joints. The beds shorten
  toward the ends, so the face falls away into the slope, and turf lips its top. Each run is 20 m long, 1 m deep and 3 m high,
  as its row's size gives it, with its own seed. The breaks come from a fixed hash, so every bake is the same.
- **Lights** are in each sidecar, never painted: the two goosenecks over the canteen’s CANTEEN board. They are
  incandescent, warm (`lampKind`, `colour` `#ffc774`, from `cmb-marina-kit/lib/lampKinds.cjs`, after the owner's rulings of
  2026-12-05): the canteen is an old seasonal shack. The canteen and the huts record their era in the sidecar as `era`,
  `rustic` (round 7: signs and lamps follow the building's era), so the board stays painted and its lamps warm. The board is painted, lit from outside, so it has no glow picture. Each says `castsShadows: true`,
  with a pixel anchor, a height and a reach. The huts' lights are window glass in the night picture.

## Look rules the bake holds

- No keyline. A sprite's silhouette edge is the fill one step darker (`EDGE_STEP`, the Nine Mile Creek rule).
- One texel size: 32 px a metre, point filter, no mipmaps, uncompressed, no half-transparent pixel.
- No scattered single pixel (`cmb-marina-kit/lib/despeckle.cjs`), no dots of any kind: the rock is flat beds, not a stipple.
- Buildings square to the grid, showing the roof and one front; a box-like prop shows its top and near side.
- Roofs in flat courses, as the resort's: a level line every 6 px along each slope's eave.
- Flat steps only: one sky value a face (`flatSky`). Short dashes and specks left by the sun's map take their neighbours'
  tone (`cleanDashes`), on the roofs and on the thin timber and steel: the stairs' rails, posts and stringers, the snow fence,
  the lifeguard chair's frame (`FACES` in the bake).
- The night picture (`_glow`) is the canteen's hatch glass and the huts' door lights only, warm in three flat steps.
- The CANTEEN board's letters are one art pixel a pixel.

## What existed and is reused

- The canteen's and the huts' walls, gable roofs in courses, gable ends and the canteen's hood come from the resort kit's
  library (`cmb-resort-kit`, `southWall`, `sideWall`, `northWall`, `gableEC`, `gableOutline`, `hoodVent`). The board and the
  frosted lights are the marina kit's (`cmb-marina-kit`, `board`, `marineWin`). The rasteriser, textures and lamps come from
  plaza-stores.
- The stairs follow Nine Mile Creek's beach stairs (`nmc-shore-kit/nmcShorePieces.js`, `beachStairs`): their timber, treads
  and stringers. They are drawn new, because those stairs are one straight flight and these follow a bank in four parts.
- The ledges' rows were marked as reusing the shore rock kit's sandstone sheets (`Art/Sprites/Shore/RockPx`). Those sheets are
  stippled, which the look rules do not allow, so the ledges are drawn new in the same sandstone tones and the rows now name
  this kit (`cmb_key_scenes.py`).
- No existing art was found for the canteen, the change huts, the lifeguard chair, the umbrellas, the towels, the snow fence
  or the bank. The buoys in the repo are a boat's deck gear (`Art/Sprites/DeckGear/Buoys`), navigation marks
  (`Art/Sprites/NavBuoys`) and a lobster buoy, not a swimming line's floats, so the floats are drawn new.

## What this bake does not do

- It places nothing. The records stay unplaced, and no scene file is touched.
- No interiors: exteriors only. No characters, no swimming or beach play, no lighting code.
- The north beach's grassed bank and the sand are the ground paint. No edge pieces are drawn for them.
- The houses and lanes (Group E) are other work.

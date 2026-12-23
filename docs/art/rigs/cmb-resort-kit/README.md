# The resort kit: Cumberland's resort, Group B, baked

The pictures for the resort's key scene, `keyscene.cmb_resort` (59 rows), drawn in node from its record
(`Assets/_Project/Data/KeyScenes/KeyScene_cmb_resort.asset`). There is no editor and no browser here, and no new pipeline:
the builders run on the plaza-stores rasteriser (`plaza-stores/nmcStores.js`), as the marina's shore pieces do, with Shore
Lane's walls, sashes, doors, rails and garden furniture and the marina kit's boards, gables and marine windows. The bake is
the marina's shore bake (`cmb-marina-kit/bake.cjs`): its crop, its edge step, its despeckle, its night picture and its meta
writer, read through `require`, not copied.

## The second pass

Every building here now wears the shared finish ([`cmb-finish/`](../cmb-finish/README.md)): roofs of single shingles and sheets, walls
that have aged, windows with something behind them, rooms that light differently at night. Where the text below says a roof is one flat
tone in courses, or a wall is freshly painted, this section is the newer word. No footprint, door, ground point or facing moved.

- **The inn** is now two buildings that grew into one. West and centre, the old wing: silver shingle under a sagging cedar roof with a widow's
  walk over the entrance gable, small dormers above the large, a ladder. East of a brick fire wall, the newer wing: cream clapboard,
  wide shed dormers, a dark roof. Along the porch: rocking chairs in pairs, a basket in every bay, and at the steps urns and a red
  runner to the door.
- **The cottages**: one trim in butter and cedar, its turned twin red under tin, one brown shingle with a screened porch, one white with
  blue-grey trim. Each has its own flowers, chair, and curtains.

## What is here

| Path | What |
|---|---|
| `cmbResortPieces.js` | The new builders: the lodge, the cottages, the terrace table, the umbrella (open and closed), the lounger, the planter, the croquet lawn, the path lamp, the gate sign, the boardwalk (lengths and tiling modules) and the steps down the bank to the marina. |
| `bake.cjs` | Reads the record and draws one sprite per distinct piece (piece, facing, options). It draws the name board, the dining sign and the dining room front onto the lodge. It writes PNG, `_glow`, `.meta`, sidecar, manifest and pin tables, and the four module sheets. |
| `checks/check-kit.cjs` | Draws every picture and module sheet again and holds it against what is committed; holds the walk's joints, the boards' words and the look rules. |
| `contact-sheet.cjs` | Writes the review sheets under `review/`. |
| `gameplay/*.gameplay.json` | One sidecar per sprite: size, foot, colliders, decks, sort, walk, layer, stations, lights. Each board has its corners and words (or what it waits for). Each building has its door and glowing windows. |
| `pins/*.tsv` | The bake's pins as plain tables, read by `CumberlandResortBakeTests`. |
| `review/` | Contact sheets, 1x and 4x, day and night, on mid-grey and mid-green, beside Nine Mile Creek's garden cape; and the walk review (the twelve lengths, the steps and the lamps at their record points, the ground drawn flat). |

The sprites land in `Assets/_Project/Art/Sprites/Cumberland/Resort/` with `cmbResort.today.json`. The manifest accounts for
every row of the record: its sprite (or the lodge it is drawn on, or the art it reuses), every file's size and sha256.

## Bake, check, sheets

    node docs/art/rigs/cmb-resort-kit/bake.cjs              (about half a minute)
    node docs/art/rigs/cmb-resort-kit/checks/check-kit.cjs
    node docs/art/rigs/cmb-resort-kit/contact-sheet.cjs

Give the bake a folder to bake into scratch: that writes no metas, sidecars or pins. A second bake over an unchanged tree
changes no byte and keeps every `.meta` GUID. If the record, a kit script or a shared rig library changes, bake again; the
check names what moved.

## The pieces

Everything is at 32 px a metre, in the camera's 40 degree three-quarter view. Sizes are width (east-west) by depth
(north-south) by height, in metres, before the row's facing. The pivot is the record's ground point; the sort line is the
foot of the piece's southmost solid edge (`sort.southEdgeM`, metres south of the pivot), which a row's own `SortY` overrides.
The walk-blocking outline is each sidecar's `colliders`; the floors the player stands on are its `decks`.

| Sprite | Rows | Size (m) | Picture (px) | Pivot (px) | Sort line | Blocks walking | Decks |
|---|---|---|---|---|---|---|---|
| `CmbResort_Lodge` | 1 (+3 drawn on it) | 64 x 22 x 17.6 | 2079 x 748 | 1039, 496 | -11.1 | the walls, the dining room and bar, the verandah rails (open at its steps) | verandah +0.6, its steps |
| `CmbResort_Cottage_a` | 1 | 7.6 x 4.8 x 6.7 | 264 x 248 | 132, 188 | -1.65 | the cottage | - |
| `CmbResort_Cottage_b` | 1 | 6.4 x 6.6 x 6.4 | 232 x 332 | 116, 248 | -3.25 | the house and its screened porch | porch +0.4 |
| `CmbResort_Cottage_c` | 1 | 8 x 6 x 5.2 | 279 x 262 | 139, 188 | -2.85 | the cottage, its wing, the deck's rails | deck +0.35 |
| `CmbResort_Cottage_aTurned` | 1 | 7.6 x 4.8 x 6.7 | 264 x 261 | 132, 201 | -1.65 | as cottage a, mirrored | - |
| `CmbResort_TerraceTable` | 6 | 2.2 x 2.2 x 0.9 | 68 x 66 | 34, 44 | -1.05 | the table and chairs | - |
| `CmbResort_Umbrella_open` / `_closed` | 6 (each) | 2.6 x 2.6 x 2.6 | 78 x 76 / 10 x 65 | 39, 75 / 5, 64 | -1.1 | none (it stands in its table) | - |
| `CmbResort_Lounger` | 4 | 0.7 x 1.9 x 0.8 | 30 x 58 | 15, 38 | -0.98 | the lounger | - |
| `CmbResort_Planter` | 4 | 1.2 x 0.6 x 0.8 | 44 x 32 | 22, 24 | -0.34 | the planter | - |
| `CmbResort_Croquet` | 1 | 14 x 8 x 0.9 | 377 x 154 | 163, 71 | -4 (ground) | the mallet stand | - |
| `CmbResort_PathLamp` | 12 | 0.25 x 0.25 x 1.4 | 10 x 39 | 5, 36 | -0.1 | the post | - |
| `CmbResort_GateSign` | 1 | 3.49 x 0.4 x 2.6 | 114 x 76 | 57, 68 | -0.45 | the sign, its posts and bed | - |
| `CmbResort_Walk_00` .. `_11` | 1 each | 1.8 x 8.04 x 0.2 | per length | per length | ground | none | walk +0.2 |
| `CmbResort_BankSteps` | 1 | 1.8 x 24.4, +0.59 to -1.61 | 160 x 556 | 67, 283 | ground | none | two flights |

- **The umbrella** stands in its table's middle and is drawn after it: its sort line is put at the table's south edge
  (-1.1, a hand south of the table's -1.05), so it never sorts behind the table it stands in. Each umbrella row has its open
  and its closed picture; the record's state picks one (`pins/rows.tsv`: `id` to the open one, `id#closed` to the closed one).
- **The ground pieces** (the croquet lawn, the walks, the bank steps) are on the `ground` layer: the game draws the ground
  flat, without height, so they sort under everything that stands on them.
- **Lights** are in each sidecar, never painted: each cottage's door or porch lamp, the lodge's door lamps, verandah
  lights and goosenecks, the path lamps' lanterns, the gate sign's four goosenecks. Each says `castsShadows: true`, with a pixel anchor, a height and a
  reach, and names its kind and that kind's colour (`lampKind`, `colour`, from `cmb-marina-kit/lib/lampKinds.cjs`), after the owner's
  rulings of 2026-12-05. Lamps follow the building's era (round 7), recorded in the sidecar as `era`: the guest cottages are old
  island summer cottages, `rustic`, so their porch and door lamps are incandescent, warm (`#ffc774`); the lodge is the resort's newer
  main building, `contemporary`, and so are its gate sign and the path lamps, so every lamp on them is LED, cool white (`#f2f5ff`):
  the lodge's door lanterns and verandah lights, the path lamps and the signs' goosenecks. The boards are painted, lit from outside by
  their goosenecks, so none has a glow picture of its own.

## The boardwalk

The record lays the walk as twelve rows, each a length of 8.04 m centred on its row point. The bake cuts each length's ends
to meet its neighbours: a joint lies halfway between two row points, and each end is mitred to the next length's direction,
so the deck runs unbroken from (193, -62) by the lodge down to (126, -126) by the marina (the check holds every gap under
2 cm). Each open end steps down once, 0.4 m long, to the lawn.

For walks the record does not lay, four module sheets tile both ways at 32 px a metre: a 2 m straight (facings 4, 3, 2, 1:
the other four repeat them), the 45 degree bend, three steps down a bank (0.17 m each) and the closed end with its step
(facings 0 to 7 each). A module's pivot is its centre on the ground; its sprite names are `<sheet>_d<facing>`.

## The steps down the bank

The steps from the lodge's lawn to the marina's apron are one picture. They fall from +0.59 at the top landing to -1.61 at the
foot, about the row point, the way Nine Mile Creek's beach stairs draw their own rise; the heights are the ground's at the top
and the apron's (+3.40) at the foot, less the row's own height (5.01).

## Look rules the bake holds

- No keyline. The rasteriser's outline is off; a sprite's silhouette edge is the fill one step darker (`EDGE_STEP`, the Nine
  Mile Creek rule).
- One texel size: 32 px a metre, point filter, no mipmaps, uncompressed, no half-transparent pixel.
- No scattered single pixel (the owner's rule 1 of 2026-12-05): a dot takes its neighbours' colour (`cmb-marina-kit/lib/despeckle.cjs`).
- Buildings square to the grid; a box-like prop shows its top and near side.
- Roofs in flat courses: a level line every 6 px (`COURSE_PX`) along each slope's eave, no shingle pattern. A slope whose eave
  runs up the picture (the cross gable's, the dormers', cottage b's gable-front roof) stands plain, in one flat tone, because its courses
  would run up and down against the level ones. The two slopes of a gable meet in a clean line, with no ridge cap.
- Flat steps only. The sky's share of the light is one value a face (`flatSky` in the bake), so a dormer or a gable throws no fan of
  soft steps onto the roof beside it; only the sun's hard shadows and the steps between faces stay. On a roof face, a short dash or
  speck the sun's map leaves takes its neighbours' tone (`cleanDashes`: `dashPass`, `speckPass`).
- The sun's shadow map is asked for at 64 texels a metre (`SUN_RES`). The lighting pass's default (24) is coarser than the pixel
  and left rows of short dashes along the lodge's eaves and verandah roof. Only this bake and the marina's shore bake ask for the finer
  map; Nine Mile Creek's bakes keep the default. The shared lighting pass is not changed: the bake wraps its calls in its own `load()`.
- Walls stop a hand (`HEAD`, 0.1 m) under the roof, so no wall head pokes through a slope. The lodge's front wall and the cross
  gable's end are two walls, each with a plain outline. There is no frieze board under the lodge's eave: the overhang hides the wall's
  top 0.64 m from the camera, and the board threw a row of specks onto the lowest courses.
- The night picture (`_glow`) carries the window and door glass only, warm in three flat steps. Lamps and the boards under
  their goosenecks are not painted into it; the game lights them from the sidecars.
- House windows: one-over-one sashes with one meeting rail, no cross frame; the dining room's picture windows are one pane.
- Boards carry plain working words (DINING ROOM) or the resort's name as the owner gave it on 2026-12-05. The lodge's name board
  reads THE CUMBERLAND INN on one line. The gate sign reads THE CUMBERLAND / INN on both faces, the back's letters laid on the
  north face so they read from the north (the resort's row stands at facing 0, which shows the back). The name is wider than
  the old 1.9 m board, so the sign widens to fit it: the board fits its widest line with 0.15 m each side, and the posts and
  bed move out with it (3.49 m in all). Every board's corners are in its sidecar. Letters are the 5 x 7 font at one art pixel
  a pixel.

## What existed and is reused

- The benches on the lawn (three rows) are Nine Mile Creek's bench, `Art/Sprites/NineMileCreek/Landing/SetPiece_nmc_bench.png`.
- The resort's flagpole is the marina's, `Cumberland/Marina/CmbMarina_Flagpole.png` (Group A).
- Walls, sashes, doors, rails, the terrace table and its chairs come from Shore Lane's library (`nmc-shore-kit/lib/shoreLaneLib.js`);
  the boards, the gables and the marine windows from the marina kit (`cmb-marina-kit/cmbMarinaPieces.js`); the rasteriser,
  textures and lamps from plaza-stores.

## What this bake does not do

- It places nothing. The record stays unplaced, and no scene file is touched.
- No interiors: exteriors only. No boats, no characters, no lighting code.
- The resort's business, the golf course, the bar float and the door to Nine Mile Creek are other work.

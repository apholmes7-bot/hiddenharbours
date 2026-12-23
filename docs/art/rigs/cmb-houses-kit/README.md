# The houses kit: Cumberland's houses and lanes, Group E, baked

The pictures for the Group E rows of four key scenes:
- the village, `keyscene.cmb_village` (31 rows);
- Route 91, `keyscene.cmb_route_91` (9 rows);
- the fork, `keyscene.cmb_fork` (7 rows);
- the marina's parked cars in `keyscene.cmb_marina_ashore` (4 rows).

It also draws the kit the handoff asks for that no row places yet: every car in four facings, the fences, wall, gates and
hedgerow in both directions, the lamp in each turn, and the road, lane and drive pieces in every turn.

They are drawn in node from their records (`Assets/_Project/Data/KeyScenes/KeyScene_cmb_*.asset`). There is no editor and no
browser here, and no new pipeline:
- The builders run on the plaza-stores rasteriser (`plaza-stores/nmcStores.js`).
- The houses and garages are Nine Mile Creek's own house builder (`north-creek/nmcCreekHouses.js`, `creekHouse`), given
  Cumberland's recipes. Their roof slopes are laid again in the resort's flat courses (`cmb-resort-kit`, `roofC`).
- The mailbox, the picket fence and the stone wall are Nine Mile Creek's own builders, used as they are.
- The bake is the shore's bake (`cmb-shore-kit/bake.cjs`). It uses the marina's crop, edge step, despeckle, night picture and
  meta writer, the resort's flat sky share and dash clean-up, and the course's unstep, all read through `require`, not copied.

## The second pass

Every building here now wears the shared finish ([`cmb-finish/`](../cmb-finish/README.md)): roofs of single shingles and sheets, walls
that have aged, windows with something behind them, rooms that light differently at night. Where the text below says a roof is one flat
tone in courses, or a wall is freshly painted, this section is the newer word. No footprint, door, ground point or facing moved.

- **House 1**, the neat one: blue-grey under weathered cedar, a red door, two dormers over the yard, flowers at every sill.
- **House 2**, the sociable one: the red gambrel, a long shed dormer over the back porch, cream trim, an aerial.
- **House 3**, the retired couple's: sage, a brick base, a bay hung on the front, a little gable over the door.
- **House 4**, the summer people's: white under a slate hip with a widow's walk; boarded for the winter, a lamp in the kitchen.
- **House 5**, the widow's: butter, a red metal roof, a rocker on the porch.
- **House 6**, the one he is painting: new teal as far as the ladder reached, grey primer past it, an old tin roof.
- **House 7**, the oldest: silver shingle, a mossy roof that hangs in its middle, three dormers, a cupola with a vane, green trim.
- **Garages**: a hip with a cupola, a gambrel and a flat shed with a lean-to roof on brackets each, a tall steep gable, a red metal roof with a dormer, a boat shed
  with buoys on its wall, a silver shingle shed. The doors stand where they did.

## What is here

| Path | What |
|---|---|
| `vehicles.json` | The cars as data (round 8: vehicles are driveable meshes, so their pictures are reference only and do not ship): each body's length, width, height, wheelbase, track and wheel, body style, era, paints as hex, and every row that parks one (the village's five, the marina's four), with its place and facing. |
| `cmbHousesPieces.js` | The new builders: the house (seven recipes), the garage, the car, the street lamp, the fork's board, the farm gate, the hedgerow, the road, lane and drive pieces. |
| `bake.cjs` | Reads the four records and draws one sprite per distinct piece (piece, facing, options), and the kit's pieces no row places yet (`KIT_PIECES`). Cuts each hedgerow row into its straight runs. Writes PNG, `_glow`, `.meta`, the manifest, the sidecars and the pins. |
| `checks/check-kit.cjs` | Draws every picture again and holds it against what is committed. Also checks the houses' footprints and garages, the cars' bodies and facings, the road pieces' cells and joins, the hedgerows' runs, the fork's boards, the gate's states and the look rules (32 checks). |
| `contact-sheet.cjs` | Writes the review sheets under `review/`. |
| `gameplay/*.gameplay.json` | One sidecar per sprite: size, foot, colliders, decks, sort, walk, layer, stations, lights, boards. The houses and garages have their doors and glowing windows. The road pieces say how they tile; a hedgerow run says which of its ends are open. |
| `pins/*.tsv` | The bake's pins as plain tables, read by `CumberlandHousesBakeTests`. |
| `review/` | Contact sheets, 1x and 4x, day and night, on mid-grey and mid-green, beside Nine Mile Creek's garden cape. The road pieces butted on their grid, and the village's pieces laid at their rows' places. |

The sprites land in `Assets/_Project/Art/Sprites/Cumberland/Houses/` with `cmbHouses.today.json`. The manifest accounts for
every Group E row of the four records: its sprite (a hedgerow its runs, the farm gate both its states), or for a road or lane
the pieces it is laid from. It lists the kit's pieces no row places yet, and every file's size and sha256.

## Bake, check, sheets

    node docs/art/rigs/cmb-houses-kit/bake.cjs              (about thirty seconds)
    node docs/art/rigs/cmb-houses-kit/checks/check-kit.cjs
    node docs/art/rigs/cmb-houses-kit/contact-sheet.cjs

Give the bake a folder to bake into scratch: that writes no metas, sidecars or pins. A second bake over an unchanged tree
changes no byte and keeps every `.meta` GUID. If a record, a kit script or a shared rig library changes, bake again; the check
names what moved. Nine Mile Creek's house, shore and estate builders are among this bake's sources, so a change there needs
this bake too. The marina's ashore record is read here, so a change to it needs this bake and the marina's check.

## The pieces

Everything is at 32 px a metre, in the camera's 40 degree three-quarter view. Sizes are width (east-west) by depth
(north-south) by height, in metres, as drawn in the piece's own frame, before its facing; they take in eaves, steps and
porches. The pivot is the record's ground point. The sort line is the foot of the piece's southmost solid edge
(`sort.southEdgeM`, metres south of the pivot in the piece's frame). A house's is its main body's south wall, with its
porch and steps in front of it. A row's own `SortY` overrides it. The walk-blocking outline is each sidecar's `colliders`,
and the floors the player stands on are its `decks`.

| Sprite | Rows | Size (m) | Picture (px) | Pivot (px) | Drawn at | Sort line | Blocks walking | Decks |
|---|---|---|---|---|---|---|---|---|
| `CmbHouses_House_1` | 1 | 11.2 x 13.5 x 8.25 | 362 x 404 | 181, 214 | 0 | -4 | the body's and the ell's walls | - |
| `CmbHouses_House_2` | 1 | 13.5 x 12.2 x 8.45 | 435 x 378 | 261, 225 | 0 | -4.5 | the body's and the sunroom's walls | the back porch +0.5 |
| `CmbHouses_House_3` | 1 | 14.5 x 11.4 x 6.05 | 466 x 342 | 213, 202 | 4 | -4.2 | the walls | the porch +0.5 |
| `CmbHouses_House_4` | 1 | 11.1 x 15.5 x 9.85 | 356 x 441 | 178, 268 | 0 | -4.5 | the body's and the kitchen's walls | the front porch +0.5 |
| `CmbHouses_House_5` | 1 | 11.8 x 11.3 x 9.25 | 380 x 389 | 190, 245 | 4 | -4 | the body's and the gable's walls | the porch +0.5 |
| `CmbHouses_House_6` | 1 | 11.7 x 13.3 x 6.0 | 427 x 357 | 229, 257 | 2 | -3.6 | the body's and the wing's walls | the back porch +0.5 |
| `CmbHouses_House_7` | 1 | 11.2 x 13.5 x 8.25 | 435 x 403 | 288, 292 | 6 | -4 | the body's and the ell's walls | - |
| `CmbHouses_Garage_1` .. `_7` | 1 each | 5.8 x 7.7 x 4.3 | 186 x 262 (facing 0, 4); 250 x 178 (facing 2, 6) | 93, 185; 125, 121 | each its house's | -3.5 | the walls | the slab +0.12 |
| `CmbHouses_Car_Sedan_Red` / `_Grey`, `_d0` `_d2` `_d4` `_d6` | 5 in all | 1.76 x 4.77 x 1.36 | 58 x 111 (d0), 154 x 68 (d2, d6), 58 x 114 (d4) | 29, 67; 77, 50; 29, 70 | 0, 2, 4, 6 | -2.39 | the car | - |
| `CmbHouses_Car_Wagon_Blue` / `_White`, `_d0` `_d2` `_d4` `_d6` | 4 in all | 1.76 x 4.87 x 1.36 | 58 x 113 (d0), 158 x 68 (d2, d6), 58 x 126 (d4) | 29, 68; 79, 50; 29, 81 | 0, 2, 4, 6 | -2.44 | the car | - |
| `CmbHouses_StreetLamp_d0` / `_d2` / `_d4` / `_d6` | 0 / 1 / 5 / 1 | 0.4 x 2.45 x 7.4 | 14 x 227 / 80 x 189 / 14 x 189 / 80 x 189 | 7, 223 / 75, 185 / 7, 185 / 5, 185 | each | -0.15 | the pole | - |
| `CmbHouses_ForkSign` | 1 | 1.86 x 0.16 x 2.2 | 62 x 58 | 31, 57 | 4 | 0 | each post | - |
| `CmbHouses_FarmGate_Open_d6` (its row) / `_Shut_d6` | 1 / state | 3.7 x 3.33 x 1.5 open, 3.7 x 0.2 x 1.5 shut | 108 x 115 / 8 x 115 | 104, 76 / 4, 76 | 6 | -0.1 | a post and the gate | - |
| `CmbHouses_FarmGate_Open_d4` / `_Shut_d4` | kit | as above | 120 x 102 / 120 x 43 | 60, 99 / 60, 40 | 4 | -0.1 | a post and the gate | - |
| `CmbHouses_Mailbox_d0` / `_d2` / `_d4` / `_d6` | 3 / 1 / 2 / 2 | 0.24 x 0.5 x 1.38 | 10 x 41 / 18 x 36 / 10 x 39 / 18 x 40 | 5, 39 / 11, 34 / 5, 37 / 7, 38 | each | -0.06 | the post | - |
| `CmbHouses_PicketFence_d0` / `_d4` / `_d2` | 1 / 2 / kit | 6.14 x 0.14 x 1.1 | 198 x 31 / 198 x 32 / 6 x 155 | 99, 28 / 99, 31 / 1, 91 | each | -0.02 | the fence | - |
| `CmbHouses_PicketGate_d4` / `_d2` | kit | 3.14 x 0.23 x 1.11 | 102 x 32 / 9 x 93 | 51, 31 / 4, 60 | each | -0.1 | the fence and the gate, shut | - |
| `CmbHouses_StoneWall_d0` / `_d4` / `_d2` | 2 / kit / kit | 6 x 0.45 x 0.98 | 194 x 39 / 194 x 39 / 16 x 154 | 97, 28 / 97, 28 / 8, 86 | each | -0.23 | the wall | - |
| `CmbHouses_Hedgerow_W1_1` .. `_4`, `_W2_1` .. `_3` | 2 rows, 7 runs | 5.65 to 20.35 long x 2.25 to 4.6 (the bank 2 m, and its mitred ends) x 2.15 | 74 to 150 x 162 to 465 | the run's middle | 6 | -1.12 to -2.3, half the run's depth | the bank | - |
| `CmbHouses_Hedgerow_Run_d4` / `_d2`, `_End_d4` / `_d2` | kit | 6 x 2 x 2.15 | 194 x 87 / 66 x 166; 194 x 87 / 66 x 171 | 97, 65 / 33, 112; 97, 65 / 33, 108 | each | -1 | the bank | - |
| `CmbHouses_Road_Asphalt_Straight` (d2, d4), `_Bend`, `_Tee`, `_End`, `_Mouth` (d0, d2, d4, d6) | laid | 7 x 7 (5.8 of asphalt) | 226 x 146 | 113, 73 | each | -3.5, on the `floor` layer | none | - |
| `CmbHouses_Road_Asphalt_Y` | 1 | 14 x 21, two cells wide and three long | 450 x 435 | 113, 218 | 4 | -3.5, `floor` | none | - |
| `CmbHouses_Road_Lane_Straight` (d2, d4), `_Bend`, `_Tee`, `_End` (d0, d2, d4, d6) | laid | 7 x 3.5 in its 7 m cell | 226 x 74 (d4 straight), 226 x 110 (a tee) and smaller | the cell's middle | each | -3.5, `floor` | none | - |
| `CmbHouses_Road_Drive_Straight` (d2, d4), `_Bend`, `_End` (d0, d2, d4, d6) | kit | 7 x 3 in its 7 m cell | 226 x 64 (d4 straight), 162 x 105 (a bend) and smaller | the cell's middle | each | -3.5, `floor` | none | - |

- **The houses** are seven recipes for Nine Mile Creek's house builder, on a 0.5 m concrete foundation:
  1. a storey-and-a-half Cape with a kitchen ell to the back in a T, two dormers and a centre chimney, in blue-grey clapboard
     with a red door;
  2. a gambrel storey and a half in barn red, with a sunroom wing, a shed dormer and a back porch;
  3. a long, low hip-roofed bungalow in sage, with a picture window, a stoop porch and a brick chimney on its west end;
  4. a two-storey house in white under a hip roof, with navy shutters, a porch across its front and a kitchen to the back;
  5. a storey and a half in butter yellow with a steep centre gable over the door, its arched window, green shutters and a porch;
  6. a low bungalow in an L, in teal, with a gabled wing forward and a back porch;
  7. the first recipe again in natural cedar shingle, with a green door and its chimney moved west.

  Every face has its windows, so a house seen from the back or the side (rows at facings 0, 2 and 6) is whole. The rows'
  recipes: the village's storey-and-a-half houses are 1, 2 and 5, its bungalow 3, its two-storey house 4 (the one for sale).
  Route 91's bungalow, for sale, is 6, and its storey and a half is 7. Each house is drawn at its row's facing: its door faces
  its road, and the camera sees its back or a side when the road is north or beside it.
- **The garages** are one bay, 5 x 7 m, with a gable to the drive and an overhead door with a row of lights. Each is clad and
  roofed as its own house, with a window on each other face and a side door. A light left on inside shows after dark from any
  facing.
- **The cars** are two boxy family cars of the late 1980s: a sedan in maroon red or steel grey, and a wagon in navy blue or
  white with wood-grain sides. Each has flat glass, grey bumpers and square lamps, not lit. The wheels sit under the body,
  which hides all but the tyre's foot from any side. Odd rows are a sedan, even rows a wagon, each in its first paint for rows
  1 and 2 and its second for 3 and 4.
- **The street lamp** is a creosoted pole with a cobra head on an arm reaching out over the road: to the south, the show face,
  so a row turns it to its road. The village's lamps stand on the road's north side at facing 4. The fork's stand either side
  of Route 91 at facings 6 and 2. The light is in the sidecar, not painted lit. It is an older fitting, so its light is
  high-pressure sodium, orange (`lampKind`, `colour` `#ff9a3c`, from `cmb-marina-kit/lib/lampKinds.cjs`, after the owner's rulings of
  2026-12-05). The houses' and garages' door lamps are porch lights, incandescent, warm (`#ffc774`). Lamps follow the building's
  era (round 7), recorded in the sidecar as `era`: the houses are older island houses, so every house, garage, street lamp and the
  fork's board is `rustic`.
- **The fork's board** is two green boards, one over the other, on two posts, drawn blank and unlit. Each board's four corners are in
  the sidecar, waiting for the place names (the key-scene plan's §6, signs waiting for a name).
- **The farm gate** is a five-bar gate on two posts, shut across the lane or swung back to the north. Its row (open) points at
  the open picture, and the manifest names both states.
- **The hedgerows** are hawthorn on a low turf bank, the hedge's top uneven a step each 1.6 m. Each row's line (its `cmb.pts`)
  is cut into its straight runs, one sprite each, its pivot the run's middle (the manifest's `runs`, each with its map point).
  Where two runs meet, both are cut on the same mitre and left open: no end face, and the edge step taken off there, so they
  join without a line. The line's two ends are closed.
- **The road, lane and drive pieces** lie flat on a 7 m module. A straight, bend, tee, end or mouth fills its cell, 224 x 144
  px of ground, to the pixel. Each surface is one tone, with no edge step, and every arm leaves its cell exactly as the straight
  does, so any two pieces butt both ways without a seam (`review/groupE_roads_tiling.png`). The road is 5.8 m of asphalt with
  gravel shoulders to 7 m; the lane is 3.5 m of gravel, the drive 3 m. The mouth is the road with a lane's gravel splayed
  through its south shoulder, for a lane or drive to leave it. The Y is two cells wide and three long: the through road north and south,
  the branch leaving it north-east and turning east on a 10 m radius. It is drawn in the map's own turn (facing 4), not at the
  row's facing 0.
- **The mailbox, the picket fence and gate, and the stone wall** are Nine Mile Creek's own builders. The stone wall stands on
  level ground at its pivot: Nine Mile Creek's wall reads a ground grid, and without one it stands half a metre down, as a
  house's garden does.

## Look rules the bake holds

- No keyline. A sprite's silhouette edge is the fill one step darker (`EDGE_STEP`, the Nine Mile Creek rule), except where a
  piece must butt another: the road pieces whole, and a hedgerow run's open ends.
- One texel size: 32 px a metre, point filter, no mipmaps, uncompressed, no half-transparent pixel.
- No scattered single pixel (`cmb-marina-kit/lib/despeckle.cjs`), no dots of any kind. The hedgerow is flat faces, not Nine
  Mile Creek's stippled privet.
- Buildings square to the grid, showing the roof and one face. A car shows its roof and near side, its wheels tucked under the
  body. A box-like prop shows its top and near side.
- Roofs in flat courses, as the resort's: a level line every 6 px along each slope's eave.
- Flat steps only: one sky value a face (`flatSky`). Short dashes and specks left by the sun's map take their neighbours' tone
  (`cleanDashes`), on the roofs and the thin parts (`FACES` in the bake). A road surface is held to one tone instead
  (`flatTones`).
- The night picture (`_glow`) is the houses' and garages' window glass only, warm in three flat steps.
- The fork's boards are blank; no letters are drawn.

## What existed and is reused

- **The houses and garages** are Nine Mile Creek's house builder (`north-creek/nmcCreekHouses.js`, `creekHouse`): its walls,
  windows, doors, porches, steps, dormers, chimneys and overhead door. The recipes are new. The roofs are re-laid in the
  resort kit's flat courses (`cmb-resort-kit`, `roofC`). The claddings are Nine Mile Creek's and Main Street's colours.
- **The mailbox** (`nmc-shore-kit/nmcShorePieces.js`, `mailbox`), **the picket fence and its gate** (`picketFence`) and **the
  stone wall** (`south-shore/nmcShoreEstates.js`, `stoneWall`) are used as they are, drawn through this bake. The baked Nine
  Mile Creek and Yard sheets for them (`Art/Sprites/NineMileCreek/Shore`, `Art/Sprites/Yard`) carry scattered single pixels as
  baked, so the builders are drawn again here rather than their sheets reused.
- **The cars:** Nine Mile Creek's Main Street cars (`main-street/nmcMainStreet.js`, `msCar`) show full round wheels from the
  side, which the look rules do not allow. The road fleet kit is box trucks, vans and semis, and the dually kit is a pickup, not
  a family car. So the cars are drawn new, in Main Street's car paints.
- **The street lamp:** `Art/Sprites/Utility/streetLamp.png` carries scattered single pixels, so a cobra-head lamp is drawn new.
- **The roads:** the road path kit's baked atlases (`road-path-kit-v3`, `road-path-kit-v4`) have soft edges and scattered
  pixels, and are baked by a Unity-side tool, so flat tiling pieces are drawn here.
- **The hedge:** Nine Mile Creek's hedge is a clipped privet with a stippled face; the rows ask for hawthorn and wild rose on a
  bank, so the hedgerow is drawn new.
- No existing art was found for a farm gate or a direction board.

## What this bake does not do

- It places nothing. The records stay unplaced, and no scene file is touched.
- No interiors: exteriors only. No characters, no lighting code.
- It does not lay the roads. Route 91, the road to Rocky Point and the south farm lane curve at the plan's own angles; these
  pieces turn in quarters. Laying them along the plan's lines (with pieces at other angles, or a road painted on the ground) is
  the road kit's or the placement's work. The manifest's `laid` lists each surface's pieces.
- The wild rose in the hedgerows is not drawn: flowers at this size would be single pixels.

# The course kit: Cumberland's golf course, Group C, baked

The pictures for the clubhouse's and the course's key scenes, `keyscene.cmb_clubhouse` (21 rows) and `keyscene.cmb_course`
(31 rows), drawn in node from their records (`Assets/_Project/Data/KeyScenes/KeyScene_cmb_clubhouse.asset` and
`KeyScene_cmb_course.asset`). There is no editor and no browser here, and no new pipeline. The builders run on the
plaza-stores rasteriser (`plaza-stores/nmcStores.js`), with Shore Lane's rails and roofs, the marina kit's boards, glass
doors and marine windows, and the resort kit's walls, hip and gable roofs, lanterns, chimney and vents. The bake is the
resort's bake (`cmb-resort-kit/bake.cjs`). It uses the marina's crop, edge step, despeckle, night picture and meta writer,
and the resort's flat sky share and dash clean-up, all read through `require`, not copied.

## The second pass

Every building here now wears the shared finish ([`cmb-finish/`](../cmb-finish/README.md)): roofs of single shingles and sheets, walls
that have aged, windows with something behind them, rooms that light differently at night. Where the text below says a roof is one flat
tone in courses, or a wall is freshly painted, this section is the newer word. No footprint, door, ground point or facing moved.

- **The clubhouse**: cream and white under slate, three dormers, a cupola; a veranda roof over part of the east deck, with rockers
  that look at the last green. The deck, its rail and its steps are where they were.
- **The cart shed**: a mended green metal roof, a dormer, rakes hung on its end.

## What is here

| Path | What |
|---|---|
| `vehicles.json` | The golf cart as data (round 8: vehicles are driveable meshes, so its pictures are reference only and do not ship): its length, width, height, wheelbase, wheel, seat and canopy heights, body style, era, paint as hex, and every row that parks one, with its place and facing. |
| `cmbCoursePieces.js` | The new builders: the clubhouse, the cart shed, the golf cart, the bag rack, the tee markers, the ball washer, the bench, the hole board, the flag, the drive lamp, the footbridge, the bunker lip. |
| `bake.cjs` | Reads both records and draws one sprite per distinct piece (piece, facing, options). It draws the name board and the PRO SHOP board onto the clubhouse, and cuts each bunker radius's lip into eight pieces on one sheet. It writes PNG, `_glow`, `.meta`, the manifest, the sidecars and the pins. |
| `checks/check-kit.cjs` | Draws every picture and lip sheet again and holds it against what is committed. It also checks that the eight lip pieces close the ring, that the bridges are square, the carts' facings, the boards' words and the look rules. |
| `contact-sheet.cjs` | Writes the review sheets under `review/`. |
| `gameplay/*.gameplay.json` | One sidecar per sprite: size, foot, colliders, decks, sort, walk, layer, stations, lights. Each board has its corners and words (or what it waits for). The clubhouse has its door and glowing windows. |
| `pins/*.tsv` | The bake's pins as plain tables, read by `CumberlandCourseBakeTests`. |
| `review/` | Contact sheets, 1x and 4x, day and night, on mid-grey and mid-green, beside Nine Mile Creek's garden cape. The bunker review shows each radius's eight pieces laid back into the ring on the lawn and sand. |

The sprites land in `Assets/_Project/Art/Sprites/Cumberland/Course/` with `cmbCourse.today.json`. The manifest accounts for
every row of both records: its sprite, its lip sheet or the clubhouse it is drawn on, and every file's size and sha256.

## Bake, check, sheets

    node docs/art/rigs/cmb-course-kit/bake.cjs              (under ten seconds)
    node docs/art/rigs/cmb-course-kit/checks/check-kit.cjs
    node docs/art/rigs/cmb-course-kit/contact-sheet.cjs

Give the bake a folder to bake into scratch: that writes no metas, sidecars or pins. A second bake over an unchanged tree
changes no byte and keeps every `.meta` GUID. If a record, a kit script or a shared rig library changes, bake again; the
check names what moved. The resort kit's scripts are among this bake's sources, so a change there needs both bakes.

## The pieces

Everything is at 32 px a metre, in the camera's 40 degree three-quarter view. Sizes are width (east-west) by depth
(north-south) by height, in metres, before the row's facing. The pivot is the record's ground point. The sort line is the
foot of the piece's southmost solid edge (`sort.southEdgeM`, metres south of the pivot); a row's own `SortY` overrides it
(the clubhouse's and the cart shed's do). The walk-blocking outline is each sidecar's `colliders`, and the floors the player
stands on are its `decks`.

| Sprite | Rows | Size (m) | Picture (px) | Pivot (px) | Facing | Sort line | Blocks walking | Decks |
|---|---|---|---|---|---|---|---|---|
| `CmbCourse_Clubhouse` | 1 (+2 drawn on it) | 34 x 18 x 8.33 (house 26 x 16, deck 7 x 12) | 1108 x 478 | 561, 250 | 4 | -10.51 | the walls, the porch posts, the deck rail (open at its steps) | porch, shop landing, deck +0.5, their steps |
| `CmbCourse_CartShed` | 1 | 12 x 6 x 3.95 | 216 x 355 | 108, 231 | 6 | -3.1 | the back, the two ends, the front posts | floor +0.1 |
| `CmbCourse_GolfCart_d0` / `_d2` / `_d4` / `_d6` | 0 / 1 / 3 / 2 | 1.2 x 2.4 x 1.8 | 40 x 81 / 78 x 70 / 40 x 85 / 78 x 70 | 20, 61 / 40, 57 / 20, 65 / 38, 57 | 0 / 2 / 4 / 6 | -1.2 | the cart | - |
| `CmbCourse_BagRack` | 1 | 2.4 x 0.6 x 1.1 | 78 x 36 | 39, 30 | 4 | -0.3 | the rack | - |
| `CmbCourse_DriveLamp` | 2 | 0.28 x 0.28 x 3.2 | 10 x 83 | 5, 79 | 4 | -0.13 | the post | - |
| `CmbCourse_GateSign` | 1 | 2.74 x 0.4 x 2.58 | 90 x 78 | 45, 68 | 4 | -0.45 | the sign, its posts and bed | - |
| `CmbCourse_TeeMarkers_d2` / `_d4` | 3 / 2 | 3.2 x 0.2 x 0.19 | 8 x 72 / 106 x 10 | 4, 38 / 53, 7 | 2 / 4 | -0.08 | none | - |
| `CmbCourse_BallWasher_d0` .. `_d6` | 1, 1, 1, 2 | 0.6 x 0.3 x 1.17 | 19 x 34, 9 x 40, 19 x 33, 9 x 34 | 10, 30 / 4, 33 / 9, 30 / 5, 30 | 0 2 4 6 | -0.11 | the washer and bin | - |
| `CmbCourse_Bench_d0` .. `_d6` | 2, 2, 1, 2 | 1.6 x 0.6 x 0.85 | 54 x 28, 20 x 55, 54 x 34, 20 x 55 | 27, 23 / 10, 38 / 27, 28 / 10, 38 | 0 2 4 6 | -0.28 | the bench | - |
| `CmbCourse_HoleSign_1` .. `_5` | 1 each | 1.3 x 0.16 x 1.27 | 46 x 36 | 23, 35 | 4 | -0.05 | the board | - |
| `CmbCourse_GreenFlag_1` .. `_4`, `_18` | 1 each | 0.6 x 0.1 x 2.32 | 24 x 60 | 3, 58 | 4 | -0.07 | none | - |
| `CmbCourse_Footbridge` | 1 | 1.9 x 7 x 1.39 | 226 x 79 | 113, 54 | 2 | -2.96 | the two rails | deck +0.35, a ramp each end |
| `CmbCourse_Footbridge_cart` | 1 | 2.9 x 7 x 1.39 | 226 x 100 | 113, 64 | 2 | -2.96 | the two rails | deck +0.35, a ramp each end |
| `CmbCourse_BunkerLip_r5` / `_r6` / `_r7` | 5 / 3 / 1 | the lip 0.3 high and 1.1 wide round a bowl of radius 5, 6, 7 | 1350 x 126 / 1566 x 147 / 1786 x 168, eight pieces each | the bowl's centre | 4 | ground | none | - |

- **The clubhouse.** One storey of white clapboard on a concrete footing, under a hip roof in flat courses. Along the front,
  west to east: the pro shop (glass door under the PRO SHOP board, shop window, landing and step), the locker rooms (two
  high frosted lights), the front doors (a pair of glass doors under a shallow gabled porch whose frieze carries the name
  board), and the club room's two picture windows. The porch is shallow and its frieze high, so the doors show under it at
  this camera. The deck is level with the floor and runs east from the club room's glass doors, with a rail, steps at its
  east end and two terrace tables. The chimney, the kitchen hood and the soil stack stand on the roof. Stations: the front
  door, the pro shop door, the deck doors, and the deck tables' seats.
- **The carts** are drawn at all four facings, whether a row stands at a facing or not (no row uses facing 0 yet). Their
  lamps are lit by the game if ever a cart is lit; a parked cart has no light in its sidecar.
- **The tee markers** are the same pair turned half round, so facing 0 uses facing 4's picture and facing 6 uses facing 2's.
  The row keeps its own facing; the manifest says `drawnAt`.
- **The hole boards and the flags** are drawn facing the camera whatever the row's facing, so their words read at one art
  pixel a pixel. The record gives the board 0.8 m. It is drawn 1.3 m wide, because HOLE n in the 5 x 7 font needs it. There
  is no plan of the hole on it: at this size there is no room for one.
- **The bridges** carry their deck along the way they cross the brook, their ends square to it. The cart path's bridge is
  2.6 m wide with a wheel curb each side; the fairway's is 1.6 m. The cart path runs 1.15 degrees off its row's facing, so
  that bridge sits 1.15 degrees off its way.
- **The bunkers.** The sand is the ground paint. The lip is a ring of turf 0.3 m over the sand's edge, its sand face inside
  and its turf falling to the lawn outside. Each radius's ring is drawn whole and cut into eight pieces by the ground angle
  from the bowl's centre (east, counter-clockwise, 45 degrees each: `_o0` to `_o7`). All eight share the bowl's centre as
  their pivot. Laid at the row's point they make the ring exactly, with no seam and no pixel twice (the check holds it). A
  bowl that opens onto a green can leave pieces out. The lip lies on the `ground` layer and blocks nothing.
- **The ground paint carries the rough and the fairway.** No edge pieces are drawn for them.
- **Lights** are in each sidecar, never painted: the clubhouse's lanterns, porch lamp and the goosenecks over its two boards
  (nine), the drive lamps, and the gate sign's four goosenecks. Each says `castsShadows: true`, with a pixel anchor, a height
  and a reach.

## Look rules the bake holds

- No keyline. A sprite's silhouette edge is the fill one step darker (`EDGE_STEP`, the Nine Mile Creek rule). The one
  exception is the bunker lip, which lies on the lawn and falls into it: its edge keeps its own tone, because a step would ring
  every bowl with a dark line.
- One texel size: 32 px a metre, point filter, no mipmaps, uncompressed, no half-transparent pixel.
- No scattered single pixel (`cmb-marina-kit/lib/despeckle.cjs`).
- Buildings square to the grid; a box-like prop shows its top and near side.
- Roofs in flat courses, as the resort's: a level line every 6 px along each slope's eave. A slope whose eave runs up the
  picture (the hips seen from the side, the porch roof) stands plain.
- Flat steps only: one sky value a face (`flatSky`). Short dashes and specks left by the sun's map take their neighbours'
  tone (`cleanDashes`), on the roofs and on the thin timber the map dashes the same way: the bridges' rails, posts, stringers,
  curbs and caps, and the deck's rail (`FACES` in the bake).
- The turf is the ground paint's lawn as it comes out of the bake's light: a lip's crown lands on 64 84 48 against the lawn
  texture's 65 84 48, so the lip shows no band.
- The night picture (`_glow`) is the clubhouse's window and door glass only, warm in three flat steps.
- Boards carry plain working words (PRO SHOP, HOLE n PAR p) or the club's name as the owner gave it on 2026-12-05. The
  clubhouse's name board reads CUMBERLAND LINKS on one line; the gate sign reads CUMBERLAND / LINKS on both faces, widened
  to 2.74 m to fit (the resort's sign widens the same way for its own words). Every board's corners are in its sidecar.
- Every lamp names its kind and that kind's colour (`lampKind`, `colour`, from `cmb-marina-kit/lib/lampKinds.cjs`), after
  the owner's rulings of 2026-12-05. Lamps follow the building's era (round 7), recorded in the sidecar as `era`: the links and
  its clubhouse are new, so the clubhouse, the gate sign, the drive lamps and the hole boards are `contemporary`, and every lamp
  is LED, cool white (`#f2f5ff`): the clubhouse's door lanterns and porch lamp, the drive lamps and the signs' goosenecks. The
  boards are painted, lit from outside, so none has a glow picture of its own.

## What existed and is reused

- The club's gate sign is the resort's gate sign builder (`cmb-resort-kit`, `B.cmbGateSign`): its boards wait for the club's
  name instead of the resort's.
- The deck's tables are the resort's terrace table (`B.cmbTerraceTable`), placed on the deck.
- Walls, roofs, lanterns, the chimney and the vents come from the resort kit's library. The boards, glass doors and marine
  windows come from the marina kit, and the rail and roof quads from Shore Lane's library. The rasteriser, textures and lamps
  come from plaza-stores.
- Nine Mile Creek's bench (`Art/Sprites/NineMileCreek/Landing/SetPiece_nmc_bench.png`) has one facing only, and the
  course's benches stand at four, so the course draws its own.
- No existing golf art was found in the repo to reuse.

## What this bake does not do

- It places nothing. The records stay unplaced, and no scene file is touched.
- No interiors: exteriors only. No characters, no golf play, no lighting code.
- The rough and fairway edges, the club's business and the beach, houses and lanes (Groups D and E) are other work.

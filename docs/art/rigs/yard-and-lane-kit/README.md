# Yard and lane kit

House yards and the lanes between them: a 1 m flagstone footpath, a 3 m gravel lane with bends, junctions, ends and
parking pads, a white picket fence that runs both ways with posts and a gate, privet and low box hedges that run both ways
with corners and ends, and post boxes turned to a north-south lane. All drawn directly as pixels by a small rasteriser in
plan metres (`lib/raster.cjs`), at 32 px a metre in the 3/4 view at 40 degrees. No outlines, flat stepped tones, texture
only from flat shapes 2 px or larger, alpha 0 or 255. No night pictures: no piece has a window or a lamp, so nothing changes
at night (no `_glow`).

The east-west standing pieces are the delivered east-west rows, drawn again exactly (same rows, heights, tones, post and
cap), so a run can turn from one of those rows into this kit's north-south run without a seam: the privet hedge and the
picket fence of the Shore Lane kit (PR 1675) and the box hedge of the town props (PR 1674). The picket is the one main's
Nine Mile Creek picket builder makes (`docs/art/rigs/nmc-shore-kit/nmcShorePieces.js`, `picketFence`), whose bake is the
Shore Lane row. Every piece stands upright, north-south ones too, as main's north-south fence and wall pieces do (below).

## Upright, as main's north-south pieces

No piece leans sideways (`UPRIGHT` in `yardLanePieces.cjs`, 0 px a metre of height): a point's column is `32 e` whatever its
height. That is what main's existing north-south fence pieces do, measured on their sprites (the least-squares slope of
each picture's left and right edges, px a row): St Peters
`Assets/_Project/Art/Sprites/StPeters/LightPieces/PicketPanel_fresh/PicketPanel_fresh_a90.png` (6 x 74 px, 0.000),
`.../PicketGate/PicketGate_a90.png` (6 x 64, 0.000), `.../Runs/structure_stp_ne_garden_fence_00.png` (24 x 338, -0.001), and
the 90 and 270 degree views of `Assets/_Project/Art/Sprites/Yard/Yard_picketPanel.png` (0.000); the North Creek stone wall
pieces' ends stand upright too. Seen from the south a north-south run is end on: a picket run is a strip a few pixels wide
(the pickets' faces 2 px and, west of them, the rails' lit tops 2 px, as main's north-south picket strips are 2 to 4 px in
two tones), with its posts standing in it exactly as in an east-west run; a hedge shows its top (the privet with its shelf
in the top's base tone down each side), and its south face only where it ends (`EndS`).


## Run it

From the repository root (Node 18+, built-ins only):

```
node docs/art/rigs/yard-and-lane-kit/bake.cjs                 # pictures, metas, Defs, fixtures, sidecars, contract, sources.json
node docs/art/rigs/yard-and-lane-kit/checks/check-kit.cjs     # look rules and data; last line RESULT: PASS / FAIL
node docs/art/rigs/yard-and-lane-kit/review/contact-sheet.cjs [--refs <dir>]   # review/yard-and-lane-contact-sheet.png, review/yard-and-lane-test-layout.png
```

`--refs <dir>` adds the JOINS to the test layout: a folder holding the delivered rows' sprites `NmcShore_hedge_1.png` and
`NmcShore_picketFence_1.png` (PR 1675) and `hedge_192e43.png` (PR 1674), taken from those PRs. They are read for the
review picture only and are not part of this kit; without the folder the JOINS are left out.

The bake is byte for byte: run it twice and nothing changes. A meta that exists keeps its GUID and sprite ids; a new
meta's ids come from a hash of its path, so a bake into a clean tree gives the same files.

| File | What it is |
|---|---|
| `yardLanePieces.cjs` | every piece, drawn in plan metres (tone table at the top) |
| `lib/raster.cjs` | the projection, faces, boxes, culling and the picture frame |
| `lib/catalogue.cjs` | the one list of pieces: size, anchor, layer, Def id, sprite path |
| `lib/finish.cjs` | grows a standing piece's picture until its ground point is inside it; the review font |
| `lib/meta.cjs`, `lib/png.cjs` | the meta writer (shape copied from the main street kit) and a minimal PNG reader/writer |
| `bake.cjs`, `checks/check-kit.cjs`, `review/contact-sheet.cjs` | bake, checks, review pictures |
| `gameplay/<piece>.gameplay.json` | per piece: size in metres, pivot, footprint, walk, sort line, lights (none) |
| `sources.json` | sha256 of every script the bake loads and of every picture's pixels |

What the bake writes outside this folder:

- `Assets/_Project/Art/Sprites/Yard/YardAndLane/YardLane_<piece>.png` + `.meta` (61 pictures; spriteMode 2, one rect = the
  whole picture, PPU 32, point filter, no compression, mips off, alignment 9 with the pivot at the ground point) and
  `YardAndLane.contract.json` (the kit's manifest: every sprite, size and pivot).
- `Assets/_Project/Data/PropPieces/YardAndLane/`: 7 run `PropPieceDef`s (two pictures each, east-west then north-south,
  `DirectionStepDegrees` 90), 47 single-piece `PropPieceDef`s, and the `PropPieceKitDef` `proppiecekit.yard_and_lane`
  (kit name `yardAndLane`): the picket run with the post bay as its alternate every second bay, the post as its corner and
  end and the gate as its gate (swing 90 degrees, which is the other direction's picture); the path and the lane with their
  crossing as the turn piece; both hedges; and every single piece under its own name, so a key scene row can place any of
  them.
- `Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/<guid>.json` + `.meta`, one per new Def (55).

## The grid and the tile sizes

The world tilemap cell is 32 x 32 px = 1 m east-west x 1.556 m north-south (ADR 0042). On screen a metre east is 32 px, a
metre north is 32 sin 40 = 20.57 px and a metre up is 32 cos 40 = 24.51 px.

- **Footpath tile: 32 x 21 px = 1 m x 1 m of ground.** East-west it is exactly 32 px; north-south 1 m is 20.57 px, so the
  picture is 21 rows and neighbours overlap by under a row (the same rule the run layout uses: overlap, never a gap). Lay
  straights between junctions on a 1 m plan grid; a corner, junction or end sits on the vertex where centre lines meet.
- **Lane tile: 96 x 62 px = 3 m x 3 m**, the same rule on a 3 m plan grid. The pads are 96 x 103 px (3 x 5 m) and
  160 x 62 px (5 x 3 m).
- Gravel edges are soft, stepped and irregular (the edge line is pushed in and out in steps, no dither, no gradient) and
  drawn in the gravel's own flat tone: no darker verge, no worn band, no rim. Outside the edge is transparent so the grass
  shows. The two wheel tracks are flat bands.
- The gravel itself is one flat tone with few, calm stones: flat shapes 3x2 or 4x2 px (some 2x2), one tone lighter or
  darker, covering about 7 to 9 percent of the plain gravel. A stone's cell is 6 px across and 3/16 m up, 16 cells
  each way in a 3 m module, so cells meet the module's edges and a stone never crosses one; the pattern repeats every
  3 m, so neighbouring modules carry on the same pattern. A stone is drawn whole inside plain gravel or not at all.
- Flagstones: each slab one flat tone of three, parted from the next by a clear joint; no darker lip, no edge line.

## Hedges: flat cells, built as the delivered rows

- **Privet** (the Shore Lane hedge): a mulch foot 0.7 m deep to 0.12 m, the body 0.9 m deep to 1.36 m, a clipped top 0.76 m
  deep to 1.5 m, so a dark ledge shows under the top. An east-west bay draws, from its ground point, the top on rows -45 to
  -30, the clipped top's face -29 to -27, the ledge -26 and -25, the body -24 to 5 and the mulch on row 6: the delivered
  row's rows, heights and tones.
- **Box** (the town hedge): one block 0.7 m deep, 1.0 m high: the top on rows -32 to -18, the face -17 to 6, as delivered.
- Texture is flat cells: tops and faces are cut into rectangles in plan metres (privet: top 1/3 x 1/6 m, south face
  1/3 x 0.2 m, as the Shore Lane hedge has them; box: 1/4 x 1/4 m, as the town hedge has them since its flat-tone
  bake, 18% a step down and 10% a step up) and some cells take the tone one
  step down or up. Cells are measured from the run's vertex and repeat every metre, so bays and corners agree. Every
  cell pixel inside a picture sits in a 2 x 2 of its tone, and no patch is under 3 px.
- A north-south bay, upright and end on, is its top (privet 28 px wide, box 22 px): the privet's clipped top with the shelf
  beside it in the top's base tone, so the side of a run never reads as a dark outline. The dark ledge shows only where the
  shelf is seen from the south, along an east-west row, as in the delivered row.

## Look checks

Every picture goes through one cleanup: a pixel with no neighbour (left, right, up, down) of its own tone takes the tone
most of its neighbours have. `checks/check-kit.cjs` fails on any such pixel; on a hedge patch under 3 px or a hedge cell
pixel outside a 2 x 2 of its tone; on a stone or track pixel outside a 2 x 2; on gravel whose stones cover under 6 or over
12 percent or form a cluster over 8 px; on a gravel edge pixel (beside the grass) in any tone but the plain gravel; on the
retired verge, worn and lip tones; on a flagstone tone change between touching pixels (a lip); on a slope other than
main's: it measures main's north-south fence pictures named above (they must stand upright; an LFS pointer fails with the
`git lfs pull` to run) and holds `UPRIGHT` to them, and on a north-south bay, post bay or gate whose columns are not the ones
`32 e` gives it; on a picket whose numbers are not main's builder's (it reads `nmcShorePieces.js` and holds the height,
rails, post, cap, picket pitch and foot, post spacing, gate arch and latch to it); on an east-west hedge, picket bay or post
that does not draw the delivered row's bands (measured on their sprites); and on a gap, or a changed face band, where a
corner meets the row (the row, the corner and the first two north-south bays laid as a run lays them).
`--pictures-from <dir>` runs those look rules on the pictures of another tree (for example an older bake).

## Joins with the delivered rows

The test layout's JOINS (made with `--refs`) lay the delivered east-west rows from their own sprites and turn them into
this kit: a privet ring and a box ring 4 m across with the delivered row on the south and north sides and this kit's four
corners and north-south bays on the others, and the Shore Lane picket row between two of its posts with this kit's fence
leaving one post north and the other south.

The rows are measured on the drafts' flat-tone bakes (PR 1675 at `4dce1fdf0`, PR 1674 at `8eedaf8d3`). Since those bakes the
box hedge's cells are a quarter metre square, and this kit's box cells follow; heights, tones, pivots, post spacing and
caps did not change. Main carries PR 1675's first bake of the Shore Lane rows (brought in by PR 1681): the same picture
sizes, pivots, bands, posts and rails, so the joins meet it too, but its cells still carry the first bake's speckle until
PR 1675 lands. PR 1674's rows are not on main.

- A **hedge corner** turns the row into the north-south run, all of it upright: it draws the corner square and the arm's
  first metre, and carries the row's top on to the square's edge, where the row's first bay, laid from the vertex, draws the
  same pixels over it, so the row's bands carry on into it. A north-arm corner shows the square's south face; a south-arm
  corner shows, of the row's faces, only the clipped top's face beside the arm (the rest is behind the arm). A north-arm corner
  (`CornerNE`, `CornerNW`) stands half a metre north of the vertex, behind the row; a south-arm corner (`CornerSE`,
  `CornerSW`) half a metre south, in front of it. The north-south bays start 1 m from the vertex.
- A **picket run** turns at a post: the corner post is the delivered post (3 px under a 5 px cap, the cap's light top inside
  its rim), and the north-south strips stand in line with it, upright. The east-west bay is the delivered bay: pickets
  2 px wide every 1/6 m with the tip row in the shaded tone at row -23, the face to row -3, rails at rows -21 to -19 and
  -9 to -8. A post stands every second bay (the post bay, the run's alternate), 2 m apart along a straight run; the
  delivered row's posts are 1.5 to 2.7 m apart. Height 0.95 m, rails 0.08 m at 0.25 and 0.72 m, pickets from 0.08 m every
  1/round(1/0.16) m, posts 0.1 m square to 1.05 m under a cap 0.14 m to 1.10 m, the gate's arch 0.16 m and its latch are
  the builder's numbers.

## Junction names

A corner, bend or junction is named by the ways the path, lane or hedge leaves it: `CornerNE` and `BendNE` run north and
east; `TeeN` runs east, west and north (the stem points north). An end is named by which end of the run it is: `EndN` is a
run's north end (it opens south). A hedge corner also draws its north-south arm's first metre. Hedge `EndS` is a
north-south hedge's south face; the other ends show nothing that a bay does not already draw (an east-west hedge simply
stops, as the delivered rows do).

## Every piece

### Flagstone footpath (1 m wide)

| Piece | Size e x n x h (m) | Picture (px) | Ground point (px from top left) | Anchor | Def id |
|---|---|---|---|---|---|
| flagPathEW | 1 x 1 x 0 | 32 x 21 | 16, 11 | the module centre on the ground (the path’s centre line) | proppiece.yard_flagstone_path [EW] |
| flagPathNS | 1 x 1 x 0 | 32 x 21 | 16, 11 | the module centre on the ground (the path’s centre line) | proppiece.yard_flagstone_path [NS] |
| flagPathCornerNE (opens north, east) | 1 x 1 x 0 | 32 x 21 | 16, 11 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_flagstone_path_corner_ne |
| flagPathCornerSE (opens south, east) | 1 x 1 x 0 | 32 x 21 | 16, 11 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_flagstone_path_corner_se |
| flagPathCornerSW (opens south, west) | 1 x 1 x 0 | 32 x 21 | 16, 11 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_flagstone_path_corner_sw |
| flagPathCornerNW (opens north, west) | 1 x 1 x 0 | 32 x 21 | 16, 11 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_flagstone_path_corner_nw |
| flagPathTeeN (opens east, west, north) | 1 x 1 x 0 | 32 x 21 | 16, 11 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_flagstone_path_tee_n |
| flagPathTeeE (opens north, south, east) | 1 x 1 x 0 | 32 x 21 | 16, 11 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_flagstone_path_tee_e |
| flagPathTeeS (opens east, west, south) | 1 x 1 x 0 | 32 x 21 | 16, 11 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_flagstone_path_tee_s |
| flagPathTeeW (opens north, south, west) | 1 x 1 x 0 | 32 x 21 | 16, 11 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_flagstone_path_tee_w |
| flagPathEndN (opens south) | 1 x 1 x 0 | 32 x 21 | 16, 11 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_flagstone_path_end_n |
| flagPathEndE (opens west) | 1 x 1 x 0 | 32 x 21 | 16, 11 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_flagstone_path_end_e |
| flagPathEndS (opens north) | 1 x 1 x 0 | 32 x 21 | 16, 11 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_flagstone_path_end_s |
| flagPathEndW (opens east) | 1 x 1 x 0 | 32 x 21 | 16, 11 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_flagstone_path_end_w |
| flagPathCross (opens north, east, south, west) | 1 x 1 x 0 | 32 x 21 | 16, 11 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_flagstone_path_cross |

### Gravel lane (3 m wide) and parking pads

| Piece | Size e x n x h (m) | Picture (px) | Ground point (px from top left) | Anchor | Def id |
|---|---|---|---|---|---|
| laneEW | 3 x 3 x 0 | 96 x 62 | 48, 31 | the module centre on the ground (the lane’s centre line) | proppiece.yard_gravel_lane [EW] |
| laneNS | 3 x 3 x 0 | 96 x 62 | 48, 31 | the module centre on the ground (the lane’s centre line) | proppiece.yard_gravel_lane [NS] |
| laneBendNE (opens north, east) | 3 x 3 x 0 | 96 x 62 | 48, 31 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_gravel_lane_bend_ne |
| laneBendSE (opens south, east) | 3 x 3 x 0 | 96 x 62 | 48, 31 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_gravel_lane_bend_se |
| laneBendSW (opens south, west) | 3 x 3 x 0 | 96 x 62 | 48, 31 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_gravel_lane_bend_sw |
| laneBendNW (opens north, west) | 3 x 3 x 0 | 96 x 62 | 48, 31 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_gravel_lane_bend_nw |
| laneTeeN (opens east, west, north) | 3 x 3 x 0 | 96 x 62 | 48, 31 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_gravel_lane_tee_n |
| laneTeeE (opens north, south, east) | 3 x 3 x 0 | 96 x 62 | 48, 31 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_gravel_lane_tee_e |
| laneTeeS (opens east, west, south) | 3 x 3 x 0 | 96 x 62 | 48, 31 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_gravel_lane_tee_s |
| laneTeeW (opens north, south, west) | 3 x 3 x 0 | 96 x 62 | 48, 31 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_gravel_lane_tee_w |
| laneEndN (opens south) | 3 x 3 x 0 | 96 x 62 | 48, 31 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_gravel_lane_end_n |
| laneEndE (opens west) | 3 x 3 x 0 | 96 x 62 | 48, 31 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_gravel_lane_end_e |
| laneEndS (opens north) | 3 x 3 x 0 | 96 x 62 | 48, 31 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_gravel_lane_end_s |
| laneEndW (opens east) | 3 x 3 x 0 | 96 x 62 | 48, 31 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_gravel_lane_end_w |
| laneCross (opens north, east, south, west) | 3 x 3 x 0 | 96 x 62 | 48, 31 | the junction’s centre on the ground (where the centre lines meet) | proppiece.yard_gravel_lane_cross |
| gravelPadNS (3 m across, 5 m north-south) | 3 x 5 x 0 | 96 x 103 | 48, 51 | the pad’s centre on the ground | proppiece.yard_gravel_pad_ns |
| gravelPadEW (5 m east-west, 3 m across) | 5 x 3 x 0 | 160 x 62 | 80, 31 | the pad’s centre on the ground | proppiece.yard_gravel_pad_ew |

### Picket fence

| Piece | Size e x n x h (m) | Picture (px) | Ground point (px from top left) | Anchor | Def id |
|---|---|---|---|---|---|
| picketEW | 1 x 0.08 x 0.94 | 32 x 24 | 16, 23 | the bay’s middle on the fence line, at the ground (stands upright) | proppiece.yard_picket_fence [EW] |
| picketNS | 0.08 x 1 x 0.94 | 4 x 39 | 2, 32 | the bay’s middle on the fence line, at the ground (stands upright, seen end on: a strip a few pixels wide) | proppiece.yard_picket_fence [NS] |
| picketPostBayEW | 1 x 0.14 x 1.1 | 32 x 31 | 16, 30 | the bay’s middle on the fence line, at the ground, where its post stands (upright) | proppiece.yard_picket_fence_post_bay [EW] |
| picketPostBayNS | 0.14 x 1 x 1.1 | 5 x 39 | 2, 32 | the bay’s middle on the fence line, at the ground, where its post stands (upright, seen end on) | proppiece.yard_picket_fence_post_bay [NS] |
| picketPost (every corner, end and gate post of the fence) | 0.14 x 0.14 x 1.1 | 5 x 31 | 2, 30 | the post’s foot | proppiece.yard_picket_post |
| picketGateEW | 0.92 x 0.08 x 1.11 | 30 x 27 | 15, 26 | the leaf’s middle on the fence line, at the ground (1 m between the two posts’ centres) | proppiece.yard_picket_gate [EW] |
| picketGateNS | 0.08 x 0.92 x 1.11 | 6 x 39 | 2, 33 | the leaf’s middle on the fence line, at the ground (stands upright, seen end on: a strip a few pixels wide) | proppiece.yard_picket_gate [NS] |

### Hedges

| Piece | Size e x n x h (m) | Picture (px) | Ground point (px from top left) | Anchor | Def id |
|---|---|---|---|---|---|
| hedgeEW | 1 x 0.9 x 1.5 | 32 x 52 | 16, 45 | the bay’s middle on the hedge line, at the ground (stands upright) | proppiece.yard_privet_hedge [EW] |
| hedgeNS | 0.9 x 1 x 1.5 | 28 x 49 | 14, 48 | the bay’s middle on the hedge line, at the ground (upright, seen end on: its top shows) | proppiece.yard_privet_hedge [NS] |
| hedgeCornerNE (runs north and east (a yard’s south-west corner); it draws the corner and the arm’s first metre, so the north-south run starts 1 m from the vertex) | 0.9 x 1.45 x 1.5 | 28 x 65 | 14, 48 | half a metre north of the corner’s vertex (where the two hedge lines cross), at the ground: where the northern arm’s first bay would stand | proppiece.yard_privet_hedge_corner_ne |
| hedgeCornerSE (runs south and east (a yard’s north-west corner); it draws the corner and the arm’s first metre, so the north-south run starts 1 m from the vertex) | 0.9 x 1.45 x 1.5 | 28 x 56 | 14, 55 | half a metre south of the corner’s vertex (where the two hedge lines cross), at the ground: where the southern arm’s first bay would stand | proppiece.yard_privet_hedge_corner_se |
| hedgeCornerSW (runs south and west (a yard’s north-east corner); it draws the corner and the arm’s first metre, so the north-south run starts 1 m from the vertex) | 0.9 x 1.45 x 1.5 | 28 x 56 | 14, 55 | half a metre south of the corner’s vertex (where the two hedge lines cross), at the ground: where the southern arm’s first bay would stand | proppiece.yard_privet_hedge_corner_sw |
| hedgeCornerNW (runs north and west (a yard’s south-east corner); it draws the corner and the arm’s first metre, so the north-south run starts 1 m from the vertex) | 0.9 x 1.45 x 1.5 | 28 x 65 | 14, 48 | half a metre north of the corner’s vertex (where the two hedge lines cross), at the ground: where the northern arm’s first bay would stand | proppiece.yard_privet_hedge_corner_nw |
| hedgeEndS (a north-south hedge’s south end (its south face)) | 0.9 x 0 x 1.5 | 28 x 39 | 14, 38 | the end of the hedge line, at the ground | proppiece.yard_privet_hedge_end_s |
| hedgeLowEW | 1 x 0.7 x 1 | 32 x 39 | 16, 32 | the bay’s middle on the hedge line, at the ground (stands upright) | proppiece.yard_box_hedge [EW] |
| hedgeLowNS | 0.7 x 1 x 1 | 22 x 37 | 11, 36 | the bay’s middle on the hedge line, at the ground (upright, seen end on: its top shows) | proppiece.yard_box_hedge [NS] |
| hedgeLowCornerNE (runs north and east (a yard’s south-west corner); it draws the corner and the arm’s first metre, so the north-south run starts 1 m from the vertex) | 0.7 x 1.35 x 1 | 22 x 53 | 11, 36 | half a metre north of the corner’s vertex (where the two hedge lines cross), at the ground: where the northern arm’s first bay would stand | proppiece.yard_box_hedge_corner_ne |
| hedgeLowCornerSE (runs south and east (a yard’s north-west corner); it draws the corner and the arm’s first metre, so the north-south run starts 1 m from the vertex) | 0.7 x 1.35 x 1 | 22 x 43 | 11, 42 | half a metre south of the corner’s vertex (where the two hedge lines cross), at the ground: where the southern arm’s first bay would stand | proppiece.yard_box_hedge_corner_se |
| hedgeLowCornerSW (runs south and west (a yard’s north-east corner); it draws the corner and the arm’s first metre, so the north-south run starts 1 m from the vertex) | 0.7 x 1.35 x 1 | 22 x 43 | 11, 42 | half a metre south of the corner’s vertex (where the two hedge lines cross), at the ground: where the southern arm’s first bay would stand | proppiece.yard_box_hedge_corner_sw |
| hedgeLowCornerNW (runs north and west (a yard’s south-east corner); it draws the corner and the arm’s first metre, so the north-south run starts 1 m from the vertex) | 0.7 x 1.35 x 1 | 22 x 53 | 11, 36 | half a metre north of the corner’s vertex (where the two hedge lines cross), at the ground: where the northern arm’s first bay would stand | proppiece.yard_box_hedge_corner_nw |
| hedgeLowEndS (a north-south hedge’s south end (its south face)) | 0.7 x 0 x 1 | 22 x 26 | 11, 25 | the end of the hedge line, at the ground | proppiece.yard_box_hedge_end_s |

### Mailboxes for a north-south lane

| Piece | Size e x n x h (m) | Picture (px) | Ground point (px from top left) | Anchor | Def id |
|---|---|---|---|---|---|
| mailboxEastWhite (door to the east (a lane on that side)) | 0.5 x 0.26 x 1.44 | 16 x 39 | 8, 38 | the post’s foot | proppiece.yard_mailbox_east_white |
| mailboxWestWhite (door to the west (a lane on that side)) | 0.5 x 0.26 x 1.44 | 16 x 34 | 8, 33 | the post’s foot | proppiece.yard_mailbox_west_white |
| mailboxEastBlack (door to the east (a lane on that side)) | 0.5 x 0.26 x 1.44 | 16 x 39 | 8, 38 | the post’s foot | proppiece.yard_mailbox_east_black |
| mailboxWestBlack (door to the west (a lane on that side)) | 0.5 x 0.26 x 1.44 | 16 x 34 | 8, 33 | the post’s foot | proppiece.yard_mailbox_west_black |
| mailboxEastCedar (door to the east (a lane on that side)) | 0.5 x 0.26 x 1.44 | 16 x 39 | 8, 38 | the post’s foot | proppiece.yard_mailbox_east_cedar |
| mailboxWestCedar (door to the west (a lane on that side)) | 0.5 x 0.26 x 1.44 | 16 x 34 | 8, 33 | the post’s foot | proppiece.yard_mailbox_west_cedar |
| mailboxesEast (doors to the east; the plank runs north and south) | 0.5 x 2 x 1.48 | 16 x 70 | 8, 52 | the plank’s middle, at the ground between its two posts | proppiece.yard_mailboxes_east |
| mailboxesWest (doors to the west; the plank runs north and south) | 0.5 x 2 x 1.48 | 16 x 65 | 8, 47 | the plank’s middle, at the ground between its two posts | proppiece.yard_mailboxes_west |

The runs' plan lengths: path 1 m, lane 3 m, picket and post bay 1 m, gate 1 m (between post centres), hedges 1 m. Walk
blocks: picket 0.15 m band, privet 0.9 m, box 0.7 m (a corner: its square and its arm's metre), posts 0.14 m square,
mailbox posts 0.12 m square; the gate and the floor pieces block nothing.

## Known limits

- The run tool counts the alternate bay over the whole layout, so a post bay can fall next to a corner or end post (posts
  half a metre apart on a short side). Lay such a side by hand where it shows.
- The run tool flips the north-south picture in x for a run falling slightly west of north (its direction index), which
  puts a north-south picket's lit rail strip east of its pickets on that run.
- A corner is drawn for a ground point a whole number of rows (10) from its vertex; the true offset is 10.28 rows, so where
  the engine rounds the other way the corner's rows sit one row off the row's.

## What already existed (not redrawn)

- **Plank walk, both directions and its turn:** St Peters light pieces, `Assets/_Project/Art/Sprites/StPeters/LightPieces/Plank/Plank_a00..a90.png`
  (a00 east-west, a90 north-south, ten directions), `PlankBend/`, `PlankEnd/`; Defs `proppiece.plank`, `proppiece.plank_bend`,
  `proppiece.plank_end` in `Assets/_Project/Data/Regions/StPetersLightPieces/`. A plank walk is a floor piece, so it reads
  the same either way and its north-south picture is already right.
- **East-west picket fence:** St Peters `PicketPanel_fresh|weathered|broken/`, `PicketCorner.png`, `PicketEnd.png`,
  `PicketGate/` (same folder; their a90 north-south picture stands upright, as this kit's north-south pieces do), and the
  white picket fence of the shore lane kit (PR 1675, `docs/art/rigs/nmc-shore-kit/`). This kit's east-west bay and post
  draw that fence's rows exactly (above).
- **East-west hedges:** the privet hedge of the shore lane kit and the clipped box hedge of the main street kit (both open
  PRs); this kit's privet and box ramps match them. Older yard art: `Assets/_Project/Art/Sprites/Yard/Yard_hedgeRun.png`,
  `Yard_hedgeCorner.png`, `Yard_picketPanel.png`, `Yard_picketGate.png`, `Yard_fenceCorner.png` (turning sheets of eight
  views; their north-south view stands upright). The North Creek bake's two east-west hedge rows
  (`Assets/_Project/Art/Sprites/NineMileCreek/NorthCreek/NmcCreek_hedge_d4_83d5b908.png`, `_dedd8aef.png`).
- **Mailboxes side-on (box running east-west):** the North Creek bake's black, cedar and white boxes on a post
  (`Assets/_Project/Art/Sprites/NineMileCreek/NorthCreek/NmcCreek_mailbox_d4_6736676b.png`, `_1847bcc8.png`,
  `_160dedad.png`), placed in the Nine Mile Creek scene. They are the same piece as this kit's single boxes, without the
  door end drawn.
- **Mailboxes facing south (toward an east-west road):** the main street kit's `mailbox` prop (white, black, cedar and
  stone; open PR, `docs/art/rigs/nmc-main-street-plaza-kit/`) and the shore lane kit's three-box plank (open PR). This kit
  draws only what was missing: the same boxes turned to a north-south lane, doors east or west.

## Editor steps still owed

- Open the project in Unity 6.5 so it imports the 61 pictures and the 55 Defs, then run the EditMode tests (the Def
  identity, meta GUID and content validation tests judge these rows; they were not run here, as no editor was available).
- Placing the pieces in scenes (key scene rows naming kit `yardAndLane`) is not part of this kit.

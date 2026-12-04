# Yard and lane kit

House yards and the lanes between them: a 1 m flagstone footpath, a 3 m gravel lane with bends, junctions, ends and
parking pads, a white picket fence that runs both ways with posts and a gate, privet and low box hedges that run both ways
with corners and ends, and post boxes turned to a north-south lane. All drawn directly as pixels by a small rasteriser in
plan metres (`lib/raster.cjs`), at 32 px a metre in the 3/4 view at 40 degrees. No outlines, flat stepped tones, alpha 0 or
255. No night pictures: no piece has a window or a lamp, so nothing changes at night (no `_glow`).

## Run it

From the repository root (Node 18+, built-ins only):

```
node docs/art/rigs/yard-and-lane-kit/bake.cjs                 # pictures, metas, Defs, fixtures, sidecars, contract, sources.json
node docs/art/rigs/yard-and-lane-kit/checks/check-kit.cjs     # look rules and data; last line RESULT: PASS / FAIL
node docs/art/rigs/yard-and-lane-kit/review/contact-sheet.cjs # review/yard-and-lane-contact-sheet.png and review/yard-and-lane-test-layout.png
```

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
- `Assets/_Project/Data/PropPieces/YardAndLane/`: 6 run `PropPieceDef`s (two pictures each, east-west then north-south,
  `DirectionStepDegrees` 90), 49 single-piece `PropPieceDef`s, and the `PropPieceKitDef` `proppiecekit.yard_and_lane`
  (kit name `yardAndLane`): the picket run with the post as its corner and end and the gate as its gate (swing 90 degrees,
  which is the other direction's picture); the path and the lane with their crossing as the turn piece; both hedges; and
  every single piece under its own name, so a key scene row can place any of them.
- `Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/<guid>.json` + `.meta`, one per new Def (56).

## The grid and the tile sizes

The world tilemap cell is 32 x 32 px = 1 m east-west x 1.556 m north-south (ADR 0042). On screen a metre east is 32 px, a
metre north is 32 sin 40 = 20.57 px and a metre up is 32 cos 40 = 24.51 px.

- **Footpath tile: 32 x 21 px = 1 m x 1 m of ground.** East-west it is exactly 32 px; north-south 1 m is 20.57 px, so the
  picture is 21 rows and neighbours overlap by under a row (the same rule the run layout uses: overlap, never a gap). Lay
  straights between junctions on a 1 m plan grid; a corner, junction or end sits on the vertex where centre lines meet.
- **Lane tile: 96 x 62 px = 3 m x 3 m**, the same rule on a 3 m plan grid. The pads are 96 x 103 px (3 x 5 m) and
  160 x 62 px (5 x 3 m).
- Gravel edges are soft, stepped and irregular (the edge line is pushed in and out in steps, no dither, no gradient): a
  darker dirt verge, a flat worn band, then the gravel; outside the edge is transparent so the grass shows. The two wheel
  tracks are flat bands.
- The gravel itself is one flat tone with sparse stones: clusters of 2x1, 2x2, 3x1, 3x2 or 4x2 px, one tone lighter or
  darker, covering about 11 to 14 percent of the plain gravel. A stone's cell is 6 px across and 3/16 m up, 16 cells
  each way in a 3 m module, so cells meet the module's edges and a stone never crosses one; the pattern repeats every
  3 m, so neighbouring modules carry on the same pattern. A stone is drawn whole inside plain gravel or not at all.

## Hedges: leaf masses

A hedge's top and faces are a flat middle tone carrying leaf masses: flat blobs 3 to 6 px drawn as pixel shapes, a lit
mass one tone up sitting on its own shadow (one tone down, a pixel below and right), and a few shadow pockets. Masses
are placed on a 0.2 m lattice in plan metres that repeats every metre and is measured from the run's vertex, so a bay,
its neighbours, the corner fills and the bays that cross at a corner put their masses on the same pixels. A patch of
one tone under 3 px is merged into its neighbours, so no speck is left.

## No specks

Every picture goes through one cleanup: a pixel with no neighbour (left, right, up, down) of its own tone takes the tone
most of its neighbours have. `checks/check-kit.cjs` fails on any such pixel in any picture, on a hedge patch under 3 px,
and on gravel whose stones cover less than 8 or more than 16 percent of it or form a cluster over 8 px.
`--pictures-from <dir>` runs those look rules on the pictures of another tree (for example an older bake).

## Standing runs that go north-south (the lean)

Seen from the south, a fence or hedge running north-south is end-on: drawn in true projection it is a pole. So a
north-south bay leans its top west, which shows its east face lit and its top:

- **Hedges:** 8 px a metre of height, hinged at the ground. Both directions use the same lean, so a corner joins with no seam.
- **Picket fence:** 12 px a metre of height, hinged at the rails' mid height (0.5 m), so its rails land on an upright post
  within a pixel. The pickets close up (they are seen almost along the run): a lit east face over the shaded backs of the
  pickets beyond, with the points along the top. The east-west bay is drawn straight on, as the delivered fences are.
- Posts and mailboxes stand upright (no lean).

## Junction names

A corner, bend or junction is named by the ways the path, lane or hedge leaves it: `CornerNE` and `BendNE` run north and
east; `TeeN` runs east, west and north (the stem points north). An end is named by which end of the run it is: `EndN` is a
run's north end (it opens south). Hedge `EndS` is a north-south hedge's south face and `EndE` an east-west hedge's east
face; a north end or a west end shows nothing that the run does not already draw.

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
| picketEW | 1 x 0.08 x 0.97 | 32 x 25 | 16, 24 | the bay’s middle on the fence line, at the ground | proppiece.yard_picket_fence [EW] |
| picketNS | 0.08 x 1 x 0.97 | 12 x 40 | 6, 32 | the bay’s middle on the fence line, at the ground (the picture leans; its rails’ mid height stands over this point) | proppiece.yard_picket_fence [NS] |
| picketPost (every corner, end and gate post of the fence) | 0.16 x 0.16 x 1.1 | 6 x 30 | 3, 29 | the post’s foot | proppiece.yard_picket_post |
| picketGateEW | 0.88 x 0.08 x 0.97 | 28 x 25 | 14, 24 | the leaf’s middle on the fence line, at the ground (1 m between the two posts’ centres) | proppiece.yard_picket_gate [EW] |
| picketGateNS | 0.08 x 0.88 x 0.97 | 11 x 37 | 5, 30 | the leaf’s middle on the fence line, at the ground (the picture leans like the north-south bay) | proppiece.yard_picket_gate [NS] |

### Hedges

| Piece | Size e x n x h (m) | Picture (px) | Ground point (px from top left) | Anchor | Def id |
|---|---|---|---|---|---|
| hedgeEW | 1 x 0.9 x 1.5 | 44 x 55 | 28, 46 | the bay’s middle on the hedge line, at the ground (its top leans 8 px a metre of height west) | proppiece.yard_privet_hedge [EW] |
| hedgeNS | 0.9 x 1 x 1.5 | 40 x 56 | 26, 48 | the bay’s middle on the hedge line, at the ground (top leaning west, east face showing) | proppiece.yard_privet_hedge [NS] |
| hedgeCornerNE (runs north and east (a yard’s south-west corner)) | 0.45 x 0.45 x 1.5 | 27 x 46 | 26, 37 | the corner’s vertex (where the two hedge lines cross), at the ground | proppiece.yard_privet_hedge_corner_ne |
| hedgeCornerSE (runs south and east (a yard’s north-west corner)) | 0.45 x 0.45 x 1.5 | 27 x 47 | 26, 46 | the corner’s vertex (where the two hedge lines cross), at the ground | proppiece.yard_privet_hedge_corner_se |
| hedgeCornerSW (runs south and west (a yard’s north-east corner)) | 0.45 x 0.45 x 1.5 | 26 x 47 | 12, 46 | the corner’s vertex (where the two hedge lines cross), at the ground | proppiece.yard_privet_hedge_corner_sw |
| hedgeCornerNW (runs north and west (a yard’s south-east corner)) | 0.45 x 0.45 x 1.5 | 26 x 46 | 12, 37 | the corner’s vertex (where the two hedge lines cross), at the ground | proppiece.yard_privet_hedge_corner_nw |
| hedgeEndS (a north-south hedge’s south end (its south face)) | 0.9 x 0 x 1.5 | 40 x 38 | 26, 37 | the end of the hedge line, at the ground | proppiece.yard_privet_hedge_end_s |
| hedgeEndE (an east-west hedge’s east end (its east face)) | 0 x 0.9 x 1.5 | 13 x 52 | 12, 44 | the end of the hedge line, at the ground | proppiece.yard_privet_hedge_end_e |
| hedgeLowEW | 1 x 0.7 x 1 | 40 x 39 | 24, 32 | the bay’s middle on the hedge line, at the ground (its top leans 8 px a metre of height west) | proppiece.yard_box_hedge [EW] |
| hedgeLowNS | 0.7 x 1 x 1 | 30 x 44 | 19, 35 | the bay’s middle on the hedge line, at the ground (top leaning west, east face showing) | proppiece.yard_box_hedge [NS] |
| hedgeLowCornerNE (runs north and east (a yard’s south-west corner)) | 0.35 x 0.35 x 1 | 20 x 32 | 19, 25 | the corner’s vertex (where the two hedge lines cross), at the ground | proppiece.yard_box_hedge_corner_ne |
| hedgeLowCornerSE (runs south and east (a yard’s north-west corner)) | 0.35 x 0.35 x 1 | 20 x 33 | 19, 32 | the corner’s vertex (where the two hedge lines cross), at the ground | proppiece.yard_box_hedge_corner_se |
| hedgeLowCornerSW (runs south and west (a yard’s north-east corner)) | 0.35 x 0.35 x 1 | 19 x 33 | 8, 32 | the corner’s vertex (where the two hedge lines cross), at the ground | proppiece.yard_box_hedge_corner_sw |
| hedgeLowCornerNW (runs north and west (a yard’s south-east corner)) | 0.35 x 0.35 x 1 | 19 x 32 | 8, 25 | the corner’s vertex (where the two hedge lines cross), at the ground | proppiece.yard_box_hedge_corner_nw |
| hedgeLowEndS (a north-south hedge’s south end (its south face)) | 0.7 x 0 x 1 | 30 x 26 | 19, 25 | the end of the hedge line, at the ground | proppiece.yard_box_hedge_end_s |
| hedgeLowEndE (an east-west hedge’s east end (its east face)) | 0 x 0.7 x 1 | 9 x 36 | 8, 30 | the end of the hedge line, at the ground | proppiece.yard_box_hedge_end_e |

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

The runs' plan lengths: path 1 m, lane 3 m, picket 1 m, gate 0.88 m (1 m between post centres), hedges 1 m. Walk blocks:
picket 0.15 m band, privet 0.9 m, box 0.7 m, posts 0.16 m square, mailbox posts 0.12 m square; the gate and the floor
pieces block nothing.

## What already existed (not redrawn)

- **Plank walk, both directions and its turn:** St Peters light pieces, `Assets/_Project/Art/Sprites/StPeters/LightPieces/Plank/Plank_a00..a90.png`
  (a00 east-west, a90 north-south, ten directions), `PlankBend/`, `PlankEnd/`; Defs `proppiece.plank`, `proppiece.plank_bend`,
  `proppiece.plank_end` in `Assets/_Project/Data/Regions/StPetersLightPieces/`. A plank walk is a floor piece, so it reads
  the same either way and its north-south picture is already right.
- **East-west picket fence:** St Peters `PicketPanel_fresh|weathered|broken/`, `PicketCorner.png`, `PicketEnd.png`,
  `PicketGate/` (same folder; their a90 north-south picture is true projection, which is the pole this kit replaces), and the
  pointed white picket fence of the shore lane kit (open PR, `docs/art/rigs/nmc-shore-kit/`). This kit's tones and heights
  match the shore lane picket (0.08 m pickets every 1/6 m to 0.97 m, rails at 0.25 and 0.72 m, 0.12 m posts to 1.05 m).
- **East-west hedges:** the privet hedge of the shore lane kit and the clipped box hedge of the main street kit (both open
  PRs); this kit's privet and box ramps match them. Older yard art: `Assets/_Project/Art/Sprites/Yard/Yard_hedgeRun.png`,
  `Yard_hedgeCorner.png`, `Yard_picketPanel.png`, `Yard_picketGate.png`, `Yard_fenceCorner.png`.
- **Mailboxes facing south (toward an east-west road):** the main street kit's `mailbox` prop (white, black, cedar and
  stone; open PR, `docs/art/rigs/nmc-main-street-plaza-kit/`) and the shore lane kit's three-box plank (open PR). This kit
  draws only what was missing: the same boxes turned to a north-south lane, doors east or west.

## Editor steps still owed

- Open the project in Unity 6.5 so it imports the 61 pictures and the 56 Defs, then run the EditMode tests (the Def
  identity, meta GUID and content validation tests judge these rows; they were not run here, as no editor was available).
- Placing the pieces in scenes (key scene rows naming kit `yardAndLane`) is not part of this kit.

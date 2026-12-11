# Tavern flat and bar furniture kit (the Dory & Lantern, St Peters)

Furniture for the keeper's flat upstairs and the bar of the Dory & Lantern, the St Peters tavern. The tavern and its
keeper are new: there is no building record, room or Def for them in the repository yet. So this kit draws the furniture
as standalone pieces that drop into a small coastal tavern with a flat above it when that interior is built.

Every piece is drawn on the stores kit's builders and the shared light pass (`plaza-stores/nmcStores.js`,
`nmc-set-pieces-kit/lib/coastalPass.js`, `weatherSky.js` and `nmcSetPieces.js`, all main's own files, loaded unmodified).
The look is the same as the buildings and props beside it: 32 px = 1 m at scale 1, the 40 degree 3/4 view, flat
stepped tones, no keyline, no dither, no texture.

## The look rules this kit holds

The owner's settled rules (art session answers, 2026-12-05), and the check that holds each one:

1. **No dots.** No single pixel carries texture: no lone pixel, no pixel (inside the picture or on its edge) that shares
   its colour with none of its eight neighbours, no dither (`noise`). The look pass clears them (`lib/look.cjs`, steps 4
   and 5). A sign's painted letters are the one exception, below.
2. **No dark outline** (`keylines`: no keyline colour, no dark ring).
3. **One view, square to the grid.** Every piece is drawn by `NmcStores.render`, which frames it with `camBasis(dir)` at
   `ELEV = 40`: the camera of the Nine Mile Creek street buildings, and `ElevationDeg: 40` in every Def (`view`).
4. **Box pieces show their top and their near side in every facing**, the straight-on ones included (`boxes`). Wall
   pieces show their face and a one-pixel sliver of top edge, drawn a band lighter: a frame is `1 / (sin 40 x 32)` m deep
   (about 4.9 cm), which the 40 degree camera turns into exactly one pixel row at dir 4.
5. **Lamps are lit by the game, not painted.** Each lamp has one picture, its shade unlit. Its light point (piece metres,
   its height, and its pixel in every frame) is in its sidecar, its Def (the `light` anchor and emitter) and the manifest
   (`lamps`).
6. **Sign letters one art pixel per pixel.** The chalkboard's dir-4 frame holds the chalk image pixel for pixel
   (`letters`). The look pass leaves faces tagged `px.chalk.board` alone in steps 4 and 5, because the hole in a 3 x 5 A
   or B is one pixel by design.

### The view (ruling 2 of round 2)

The furniture uses the street buildings' own camera, not a camera of its own. A top shows its depth x sin 40 x 32 px and
a front its height x cos 40 x 32 px, exactly as a street building's roof and walls do. The `view` check measures it: each
piece's dir-4 height in pixels is its model's height projected at 40 degrees, within 0.7 px, and the elevation that best
fits all 23 pieces is 39.9 degrees. `review/tavern-view-vs-street.png` shows a Nine Mile Creek street building and bench,
rendered live by the pinned street kit, beside the furniture on one ground line. A street building shows more top
because its pitched roof leans toward the camera; a flat tabletop at the same camera shows 64% of its depth.

## Run it

Node 18 or newer, built-ins only, from the repository root:

```
node docs/art/rigs/tavern-flat-and-bar-kit/bake.cjs                   # re-bake every picture, meta, Def, fixture, sidecar, manifest
node docs/art/rigs/tavern-flat-and-bar-kit/checks/check-kit.cjs       # the look rules and the bake, PASS/FAIL per check
node docs/art/rigs/tavern-flat-and-bar-kit/review/contact-sheet.cjs   # the review pictures in review/
```

The bake writes byte for byte: a second run writes nothing. A meta that already exists keeps its guid and its sprites'
internal ids.

## Files

| Path | What |
|------|------|
| `tavernFurniture.js` | the rig: 23 pieces, their ramps, the 3 x 5 chalk font, each piece's size, mount, anchor and points |
| `lib/host.cjs` | one vm context with the four renderer files and the rig; PNG writer and reader |
| `lib/look.cjs` | the flatten pass: one tone per face, no speckle, no lone pixel, no dot (letters aside) |
| `lib/draw.cjs` | one piece to its 8 facings, cropped onto one row of equal cells; per frame its top and side pixels and, for a lamp, its light point's pixel |
| `lib/unity.cjs` | the texture, folder, text and Def metas and the SetPieceDef asset, in the shapes the repo already uses |
| `bake.cjs` | writes everything below |
| `checks/check-kit.cjs` | the checks |
| `review/contact-sheet.cjs` | the contact sheet, every facing (lamps with their light points marked), the mock rooms, the view beside the street |
| `gameplay/tavern_<key>.gameplay.json` | per piece: size, footprint, bounds, anchor, sort rule, colliders, points, view, light point, facings, cells |
| `sources.json` | sha256 of every script the bake loads and of every picture's pixels |

What the bake writes outside this folder:

- `Assets/_Project/Art/Sprites/Interiors/Props/Tavern/SetPiece_tavern_<key>.png` plus its `.meta`. This is a new folder
  next to the existing interior furniture in `Interiors/Props/`. Each sheet is one row of 8 equal cells. Frame k shows rig
  dir (8 - k) % 8, the SetPiece sheet order. The meta slices 8 sprites `<stem>_0..7`, each with its own pivot.
- `Tavern.json` plus its `.meta`: the manifest (sheets, cells, pivots, sizes, anchors, each lamp's light point).
- `Assets/_Project/Data/SetPieces/SetPiece_tavern_<key>.asset` plus its `.meta`: one SetPieceDef per piece, with id
  `prop.tavern_<snake_case>`.
- `Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/<guid>.json` plus its `.meta`: each Def's identity fixture.

## The frame, anchors and facings

- **Plan metres:** e east, n north, z up. The show face is south, toward the camera at dir 4.
  - The stores builders keep a plan point (e, n, z) as (-e, -n, z). That model frame is the SetPieceDef piece frame
    (+x right, +y the show face, +z up).
  - So bounds, colliders and points in the Defs and sidecars are written as (-e, -n, z).
- **Floor pieces:** the anchor (sprite pivot) is the floor centre of the footprint.
  - Pieces that back onto a wall have their back on +n. That is the north wall when the piece is placed at dir 4.
- **Wall pieces:** the anchor is the **hanging point**, the hook on the wall.
  - The wall plane is n = 0 and the piece comes out to -n.
  - The hook height is snapped to a whole pixel (`hangZ`). The design height is `hang`.
- **Table lamps:** the anchor is the base's contact point. Set it on a table, desk or worktop: the furniture's
  `tabletop`, `desktop` or `worktop` point gives the height.
- **Eight facings:** the owner's ruling for interiors. Frame k shows rig dir (8 - k) % 8.
  - `ShowFaces` is the way the show face points in the world.
  - A chair at a table end uses dir 6 at the west end (facing east) and dir 2 at the east end (facing west).
- **Pixel size:** a piece is its metres x 32 pixels. At dir 4 a floor piece's width is its footprint width x 32,
  within the overhang of a cap or cornice (the `scale` check measures this).

## The pieces

Numbers match the contact sheet. Footprint is w x d in metres. H is the height in metres, or the hook height for wall
pieces. The wall is the one the piece backs onto when it is placed at dir 4.

| # | Key | Id | Footprint | H | Anchor | Wall | Cell px | Points |
|---|-----|----|-----------|---|--------|------|---------|--------|
| | **The flat** | | | | | | | |
| 1 | `diningTable` | `prop.tavern_dining_table` | 1.2 x 0.8 | 0.76 | floor centre | free | 48 x 48 | tabletop |
| 2 | `diningChair` | `prop.tavern_dining_chair` | 0.44 x 0.44 | 0.96 | floor centre | free | 22 x 37 | seat 0.46 |
| 3 | `wardrobe` | `prop.tavern_wardrobe` | 1.125 x 0.6 | 2.0 | floor centre | north | 43 x 75 | interact |
| 4 | `bookshelf` | `prop.tavern_bookshelf` | 0.94 x 0.32 | 1.9 | floor centre | north | 34 x 69 | interact |
| 5 | `writingDesk` | `prop.tavern_writing_desk` | 1.1 x 0.55 | 0.82 | floor centre | north | 40 x 43 | desktop, chair |
| 6 | `coatStand` | `prop.tavern_coat_stand` | 0.5 x 0.5 | 1.96 | floor centre | free | 20 x 56 | hooks |
| 7 | `braidedRug` | `prop.tavern_braided_rug` | 2.0 x 1.3 | 0.01 | floor centre (floor layer, walked on) | free | 66 x 43 | |
| 8 | `woodBox` | `prop.tavern_wood_box` | 0.7 x 0.45 | 0.62 | floor centre (set it by the stove) | free | 28 x 29 | interact |
| 9 | `pictureSchooner` | `prop.tavern_picture_schooner` | 0.5 x 0.06, 16 x 10 px picture | hook 1.754 | hanging point | north | 18 x 22 | hang |
| 10 | `pictureHarbour` | `prop.tavern_picture_harbour` | 0.625 x 0.06, 20 x 10 px | hook 1.754 | hanging point | north | 22 x 25 | hang |
| 11 | `pictureLighthouse` | `prop.tavern_picture_lighthouse` | 0.31 x 0.06, 10 x 11 px | hook 1.795 | hanging point | north | 12 x 20 | hang |
| 12 | `floorLamp` | `prop.tavern_floor_lamp` | 0.44 x 0.44 | 1.56 | floor centre | free | 16 x 46 | light 1.36 |
| 13 | `tableLampBrass` | `prop.tavern_table_lamp_brass` | 0.28 x 0.28 | 0.5 | base on a tabletop | free | 10 x 18 | light 0.38 |
| 14 | `tableLampJar` | `prop.tavern_table_lamp_jar` | 0.34 x 0.34 | 0.46 | base on a tabletop | free | 12 x 16 | light 0.33 |
| | **The bar** | | | | | | | |
| 15 | `dartboard` | `prop.tavern_dartboard` | 1.25 wide (doors open) x 0.05 | hook 2.04 | hanging point | north | 42 x 43 | bull 1.73, oche 2.37 m out |
| 16 | `wallClock` | `prop.tavern_wall_clock` | 0.4 x 0.08 | hook 2.203 | hanging point | north | 14 x 21 | dial |
| 17 | `chalkboard` | `prop.tavern_chalkboard` | 1.75 x 0.05 (board 1.75 x 1.47) | hook 2.366 | hanging point | north | 58 x 74 | interact |
| 18 | `backBar` | `prop.tavern_back_bar` | 2.4 x 0.5 | 2.22 | floor centre | north | 82 x 107 | worktop 0.96, keeper |
| 19 | `pubTable` | `prop.tavern_pub_table` | 0.72 round | 0.75 | floor centre | free | 25 x 34 | tabletop |
| 20 | `pubStool` | `prop.tavern_pub_stool` | 0.36 round | 0.48 | floor centre | free | 16 x 21 | seat |
| 21 | `highTop` | `prop.tavern_high_top` | 0.66 x 0.66 | 1.06 | floor centre | free | 32 x 43 | tabletop |
| 22 | `highStool` | `prop.tavern_high_stool` | 0.38 round | 0.77 | floor centre | free | 18 x 30 | seat |
| 23 | `booth` | `prop.tavern_booth` | 1.9 x 1.3 | 1.2 | floor centre (table end to the wall) | north | 76 x 79 | seatW, seatE, tabletop |

The lamps (12 to 14) are drawn unlit, one picture each, and the game lights them. Each one's light point sits inside its
shade on the lamp's axis: the floor lamp at 1.36 m, the brass lamp at 0.38 m and the jar lamp at 0.33 m above its base
(piece frame `[0, 0, z]`). The sidecar gives its pixel in all eight frames (`light.points[0].pixels`: `px` from the cell's
top-left, which is `SetPieceDef.AnchorPixel`, and the pixel it falls in), and in every frame that pixel is on the shade.
Colour `#ffd9a0`, with the intensity and radius the rig gives, is a suggestion for the light code, which is not written yet.

The chalkboard is chalked TODAY / CHOWDER / FISH & CHIPS / LOBSTER ROLL in the kit's own 3 x 5 pixel hand, which reads at
scale 1, one art pixel per pixel at dir 4. The back bar holds three shelves of bottles in green, amber, clear and brown
glass.

## Data

Each piece is a `SetPieceDef` (`Assets/_Project/Code/Art/SetPieceDef.cs`). That is the repo's Def for one baked,
placeable object, and there is no interior-prop Def type.

- Ids are `prop.tavern_<snake_case>`. `prop` is an allowed SetPieceDef prefix in `ContentIdentityPolicy`.
- Each Def has an identity fixture.
- `SceneId` is empty because the tavern is not in the repository yet.
- `Walk` is `solid` for furniture whose footprint blocks (one polygon collider, the footprint), `on` for the rug, and
  `behind` for pieces with no footprint of their own (wall pieces and table lamps).
- `HasLight` is set on the lamps, with emitter `light` (the `light` anchor, the light point), when `switched on`.
- `GameplayJson` carries the whole sidecar.

## What was already there

- `Interiors/Props/InteriorProp_table.png`, `InteriorProp_chair.png`, `InteriorProp_dresser.png`, `InteriorProp_bed.png`
  and `InteriorProp_seaChest.png` are the old interior prop sheets (`interiorPropRig.js`).
  - They carry the retired 1 px `#1a1c22` keyline (682 to 1792 keyline pixels a sheet) and ordered dither.
  - So the dining table and chair here are new drawings, not redraws of an outline-free sprite.
- Nothing else on the list existed at 32 px/m without an outline. These were checked and do not match:
  - `NineMileCreek/FuelStop/SetPiece_firewood.png` and `Wharf/Decor/chalkSign.png` are outdoor pieces.
  - `CoastalPass.cottagePlan` draws a writing desk, bookcase and long clock only inside its room sheets.

## Where the pieces stand

The tavern stands them (`Assets/_Project/Code/App/Editor/StPetersTavernKit.cs`, step `TavernKitFurniture`, dry run
first). In the bar the back bar replaced the plain back shelf, two booths replaced the two round tables along the back
wall (the west booth's benches are two of the villagers' seats), and the chalkboard stands on the back bar's top with
the harbour picture beside it. In the flat the wardrobe and bookshelf stand on the north wall between the dresser and
the writing desk. The dartboard, the lighthouse picture, the pub table and the pub stool are not placed: no pier of the
window wall is wide enough for the dartboard at a height it can be played, and the table and stool double the bar's own.

## Not done here

- Lighting code.
- The lamps' light: the light points are recorded, and no code lights them yet.
- The editor import has not been run: slicing is in the metas, and Unity has not imported them.
- The chalkboard's words are painted into the picture, as the handoff asked. The set-piece convention for boards the game
  letters, a blank board plus a strings id (`SetPieceDef.Words`), is not used. A changed menu is a re-bake.

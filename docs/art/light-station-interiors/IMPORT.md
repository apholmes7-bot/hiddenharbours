# St Peters light station: interior room art and import list

SOURCE art for the inside of the light station on St Peters: the keepers' house (ground floor and the
storey above) and the round ground room of the tower, plus the free-standing furniture these rooms need
that the furniture set does not have. The sheets are imported by the project menu's
`Art ▸ Import (after a new drop) ▸ Import Light Station Interiors`
(`SourcedInteriorRooms`), and the rooms are built as walk-in prefabs by its
`World ▸ Light Station` item (`LightStationInteriors`). Standing them in St Peters is the
light station rooms layer-refresh step, whose dry run is
`World ▸ St Peters Layer Refresh ▸ Write the Light Station Rooms Patch (dry run)`.
They now stand in StPeters.unity: `LightStationDef.StandRoomsInScene` is ticked and the light station
step applied. The keepers' door is on the house's east side wall (owner ruling): the exterior sprite
draws it there (`tools/rig-recipes/light-station.mjs`, `dwellingDoorEast`; the contract's
`doorMetres`), and the keepers step puts the knock and the keeper's step at that door. Seen straight on,
as the station is drawn, the east wall is edge-on: what shows from outside is what stands out from
it, two wooden steps, a small porch hood on two posts and the door lamp hung under the hood (the
keeper's lamp, `KeepersLampAt`, sits on that drawn lamp). Inside, the sitting room partition's run
east of its doorway has its collider just south of the drawn partition (`KeepersSittingEastX0`), so
the hall along the side door's line is wide enough for his feet.

Every PNG in this folder is written by `tools/light-station-rooms/build.mjs`; no pixel is painted by
hand. The PNGs are covered by the repository's `*.png` Git LFS rule; check with
`git check-attr filter -- <file>`.

> The sections below were written before the import, from the script alone. Where a number below was
> checked in the editor since, the prefab builder and its tests are the record.

## 1. Files

| File | What it is |
|------|------------|
| `Rooms/Interior_keepersHouse.png` | The house's ground floor, 8 facings: sitting room, hall with the stair, kitchen, bathroom |
| `Rooms/Interior_keepersHouseUpper.png` | The storey above, 8 facings: two bedrooms, the landing and the stairwell (ADR 0036: a level is a layer) |
| `Rooms/Interior_lightTower.png` | The tower's round ground room, 8 facings: the spiral stair to the closed hatch, the coat rail, the spares shelf |
| `Props/InteriorProp_<name>.png` | 7 new furniture sheets, 8 facings each (section 6) |
| `rooms.json` | GENERATED. Each sheet's cell, crop, pivot and footprint, its door, per-facing anchors, and every placement in room metres |
| `contact/contact_1x.png` | The reference `Interior_sageCottage` sheet, then every sheet shipped here, at 1x |
| `contact/compare_4x_d0.png`, `compare_4x_d1.png` | Cells d0 and d1 at 4x nearest-neighbour: the sage cottage, then the three rooms **furnished** (preview) |
| `contact/preview_furnished_2x.png` | All 8 facings of each room with the planned furniture and kitchen and bath fixtures drawn in. **A check, not an asset** |
| `contact/props_4x.png` | The new furniture sheets at 4x |

The three room sheets keep the naming of the existing interiors: `Interior_<key>.png` for a ground
floor and `Interior_<key>Upper.png` for the storey above it. The new furniture keeps the naming of the
existing furniture set: `InteriorProp_<name>.png`.

## 2. Regenerating

```bash
node tools/light-station-rooms/build.mjs
```

```bash
node tools/light-station-rooms/build.mjs --check
```

```bash
node tools/light-station-rooms/build.mjs --cells
```

The first command writes everything; `--check` re-renders and exits non-zero if a committed sheet differs;
`--cells` prints the 1 m grid plans in section 4 (`--plans` prints them at 4 characters to the metre). The
few numbers the shell decides are at the top of the script in `P`: the door's position on the side
wall (`doorY`), whether the north gable has a window (`northGableWindow`, now `false` by the owner's
ruling of 2026-12-05), and the tower's radius, wall thickness and door bearing. Change one, re-run,
re-import.

### What the script copies, and what it does differently

- **Camera, light and palette** come from `docs/art/rigs/village-return/houses-kit/Art/interiorIsoRig.js`,
  copied number for number:
  - 32 px = 1 m, elevation 40°, 45° steps;
  - key light `(-0.42, 0.72, 0.52)`, gain 3.1, bias 2.55;
  - the open-dollhouse cutaway (a wall turned more than 0.35 toward the camera is dropped);
  - the 1180 × 900 native cell with the floor centre at (590, 560), the union crop, and the 2048 px
    packing of `BuildingRigBaker.ChooseGrid`.
- **The wall, trim, dado and partition paints** are `coastalPass.js`'s swaps for the cottages: linen
  walls, ivory trim, a green beadboard dado, linen partitions cut at 1.15 m. Wall texture amplitude is the
  pass's 0.48. Wall height is the sage cottage's: 2.41 m to the plate, 2.65 m storey.
- **Catalogue furniture** (armchair, dish hutch, writing desk) is the prop rig's own model. The script
  evaluates `docs/art/rigs/interiorPropRig.js` read-only and paints `PropIso.emit` faces through the same
  camera. Nothing under `docs/art/rigs/**` is changed.
- **Different, on purpose** (the owner's look rules, settled 2026-12-05):
  - **Flat tones.** Every face is rounded to the nearest step of its ramp. The rigs' Bayer dither and
    random grime speckle are **not** used.
  - **No dark outline.** The rig's 1 px near-black keyline and its depth-edge darkening (the darker line
    where a near edge overlaps a far one) are **not** drawn. Shapes are told apart by tone.
  - **No dots.** After painting, no pixel is left without a neighbour of its own colour:
    - a seam, joint or mortar pixel that breaks off a line on a steep or turned surface goes back to its
      face's tone;
    - any other lone pixel (a sliver of a thin face, or a detail under 2 px) takes the colour of its
      neighbours.
    - A 1 px crack where two faces do not quite meet (the keyline used to cover these) is filled from the
      paint beside it.
    - Details that must show (knobs, louvres, the radio's knobs) are drawn 2 px or larger.
  - **Board-wall seams are half a tone step**: the colour halfway between a ramp step and the next darker
    one. This applies to the painted boards, the beadboard dado and the ceiling boards.
  - Since the default branch's flat-tone re-bake (merged here at d92b2fa975), the existing room and
    furniture sheets are flat too. Where the keyline was, they draw a ring one ramp step darker than the
    surface it borders. These sheets draw no ring, so their edges are a step softer beside them; the
    owner accepted that as drawn.

## 3. Importing the sheets

### Target paths

| Source (this folder) | Target |
|---|---|
| `Rooms/Interior_keepersHouse.png` | `Assets/_Project/Art/Sprites/Interiors/Rooms/Interior_keepersHouse.png` |
| `Rooms/Interior_keepersHouseUpper.png` | `Assets/_Project/Art/Sprites/Interiors/Rooms/Interior_keepersHouseUpper.png` |
| `Rooms/Interior_lightTower.png` | `Assets/_Project/Art/Sprites/Interiors/Rooms/Interior_lightTower.png` |
| `Props/InteriorProp_*.png` (7) | `Assets/_Project/Art/Sprites/Interiors/Props/InteriorProp_*.png` |

`Assets/_Project/Art/Sprites/Interiors/Interiors.json` is GENERATED by the interior bake from
`interiorIsoRig.js`. These sheets come from a different script, so do **not** hand-add them to that file:
the next bake would undo the edit. Their numbers live in `rooms.json`.

### Import settings

These are the art-pipeline charter's settings, the same as the existing interior sheets:

- Texture Type Sprite (2D and UI), Sprite Mode **Multiple**, **Pixels Per Unit 32**.
- Filter **Point**, Compression **None**, Generate Mip Maps **off**, Wrap Clamp, Alpha Is Transparency on.
- Slice **Grid By Cell Size** at the cell below, no padding or offset. Cells run left to right, then top
  to bottom; cell *i* depicts the room from +45°·*i* (counter-clockwise, as in `Interiors.json`).
- Pivot **Custom** at the Unity pivot below. That is the floor centre, not bottom-centre (see
  `Interiors.json` `pivotNote`).

| Sheet | Size px | Cell px | Grid | Pivot px (from cell top-left) | Unity pivot | Footprint (room X × Y) |
|---|---|---|---|---|---|---|
| Interior_keepersHouse | 1980 × 542 | 330 × 271 | 6 × 2 | (165, 165) | (0.5, 0.391144) | 8.2 × 6.4 m |
| Interior_keepersHouseUpper | 1980 × 556 | 330 × 278 | 6 × 2 | (165, 172) | (0.5, 0.381295) | 8.2 × 6.4 m, drawn 2.65 m up |
| Interior_lightTower | 1200 × 159 | 150 × 159 | 8 × 1 | (75, 111) | (0.5, 0.301887) | 4.68 × 4.68 m |

The furniture sheets are all 8 × 1 grids:

| Sheet | Cell px | Pivot px | Unity pivot | Footprint W × D |
|---|---|---|---|---|
| InteriorProp_armchair | 32 × 41 | (16, 31) | (0.5, 0.243902) | 0.72 × 0.72 m |
| InteriorProp_kitchenDresser | 36 × 72 | (18, 61) | (0.5, 0.152778) | 1.05 × 0.50 m |
| InteriorProp_logDesk | 44 × 46 | (22, 33) | (0.5, 0.282609) | 1.32 × 0.66 m |
| InteriorProp_radioTable | 24 × 35 | (12, 28) | (0.5, 0.2) | 0.62 × 0.46 m |
| InteriorProp_oilStove | 24 × 42 | (12, 35) | (0.5, 0.166667) | 0.60 × 0.44 m |
| InteriorProp_workBench | 54 × 59 | (27, 43) | (0.5, 0.271186) | 1.60 × 0.64 m |
| InteriorProp_oilCans | 28 × 28 | (14, 19) | (0.5, 0.321429) | 0.80 × 0.48 m |

A furniture piece's front faces −Y in cell 0, as in `interiorPropRig.js` and the existing furniture set.

### What is in a room sheet, and what is not

`BuildingInterior` says the room sheet is "floor and FAR walls only", drawn under the Y-sort band, and
"the FURNITURE is separate sprites that Y-sort". So the three room sheets carry:

- the floors, walls, windows and doors;
- the partitions, cut at 1.15 m like the cottages';
- the stairs, the chimney breast and the tower's hatch;
- what hangs on a wall: the brass clock and barometer, the chart and tide table, the peg rail with two
  oilskins, a sou'wester and boots, the bathroom's mirror cabinet, the tower's coat rail, spares shelf,
  notice and fire extinguisher;
- what lies on the floor: the coir mats inside both doors and the sitting-room rug.

Everything free-standing is a separate sprite, placed by `rooms.json` (section 5). This differs from
`Interior_sageCottage.png`, which has its furniture painted in. Side by side, the new rooms therefore look
emptier at 1x. `contact/preview_furnished_2x.png` shows them as they will look once furnished.

### The room frame and the door: wiring values for `BuildingInterior`

These values are read from the source of `BuildingInterior`. None of them has been tried.

- `BuildingInterior` puts the doorway on the room's **+Y or −Y** wall (`_doorOnPlusY`,
  `_doorAcrossMetres`). The keepers' entry is on a long side wall, the one facing the tower, so the
  house's room frame is the station frame turned 90°:
  - **room +Y = toward the tower** (station east);
  - **room +X = south**.
  - The room is 8.2 m wide (X) by 6.4 m long (Y), and its door is on +Y, as on every cottage.
  - Because all 8 facings are drawn, the turn only renumbers the cells: room cell *d* is the station seen
    through the rig's camera direction (8 − *d*) mod 8 + 2.
- **Cell order.** The rig's `camBasis(dir)` turns the other way from the project's cells. The interior
  bake renders cell *k* through direction (8 − *k*) mod 8 (`RigBaker.DirForCell`), so that cell *k*
  depicts +45°·*k*, and this script now does the same (`dirForCell`). Until 2026-12-06 it rendered cell
  *k* through direction *k*: cells 1–3 and 5–7 were swapped, and the keepers' house stood half a turn out
  at its door-east facing. The regenerated sheets are the old cells renumbered (new cell *d* = old cell
  (8 − *d*) mod 8, pixel for pixel). `LightStationInteriorsTests` checks the drawn door against the cut
  doorway at every facing, and the lino and tiles under the kitchen and bathroom pieces.
- House: `_widthMetres` 8.2, `_lengthMetres` 6.4, `_doorOnPlusY` true, `_doorAcrossMetres` +0.5.
  - The door is 1.0 m wide and 2.05 m high (the rig's door), with walls 0.16 m thick. The component's
    defaults are 1.4 m and 0.3 m, so check both.
  - Upper level: `_upperLevelY` from storey height 2.65 m.
- Tower: `_widthMetres` = `_lengthMetres` = 4.68, `_doorOnPlusY` false, `_doorAcrossMetres` 0, with a
  1.0 m door and 0.34 m walls. The inside test is a rectangle and the room is round, so the four corners
  of the 4.68 m square lie outside the wall. The colliders have to be round.
- Which room cell to show for the placed station is found by `LightStationInteriors`, by measuring which
  facing puts the doorway on the wall facing the tower; it is never typed.

## 4. The rooms on the 1 m grid

Units:

- One grid cell is 1 m (32 px). Cell (i, j) spans x [i, i+1) and y [j, j+1) metres from the floor centre,
  which is the sprite pivot.
- The plans are drawn **north up** in the station frame: +x is east, toward the tower; +y is north.
- To read one in the room frame, turn it a quarter: room X = −y, room Y = x.
- Sizes are clear inside sizes, between finished faces. Walls are 0.16 m and partitions 0.12 m.

### Ground floor (`--cells`)

```
  4  # # # # # # # #
  3  # K K K K B B #
  2  w K K K K B B w
  1  w K K K K B B w
  0  # h H = = = F #
 -1  # h h h h h h D
 -2  w L L L L L L #
 -3  # L L L L L L #
 -4  # L L L L L L #
 -5  # # w # # # # #
    -4-3-2-1 0 1 2 3
```

Legend:

| Mark | Meaning |
|---|---|
| L | sitting room |
| h | hall |
| K | kitchen |
| B | bathroom |
| = | stair |
| F | foot of the stair |
| H | head of the stair |
| D | entry door |
| w | window |
| # | outside wall |

| Room | Inside, metres | Cells (1 m) | x cells | y cells |
|---|---|---|---|---|
| Whole house, outside | 6.40 × 8.20 | 6.4 × 8.2 | | |
| Whole house, inside | 6.08 × 7.88 | 6 × 8 (end rows 0.94 m) | −3…2 | −4…3 |
| Sitting room (south) | 6.08 × 2.88 | 6 × 3 | −3…2 | −4…−2 |
| Hall and stair | 6.08 × 1.88 | 6 × 2 | −3…2 | −1…0 |
| Kitchen (north-west) | 3.88 × 2.88 | 4 × 3 | −3…0 | 1…3 |
| Bathroom (north-east) | 2.08 × 2.88 | 2 × 3 | 1…2 | 1…3 |

**Doors.**

- **Entry:** east wall (the side facing the tower; room +Y), opening y −1.0…0.0, 1.0 × 2.05 m. It enters
  **cell (2, −1)**, where the coir mat lies.
- **Sitting room:** partition at y −1.0, opening x −1.0…0.0, between cells (−1, −2) and (−1, −1).
- **Kitchen:** partition at y +1.0, opening x −2.9…−2.0, between cells (−3, 0) and (−3, 1).
- **Bathroom:** partition at y +1.0, opening x 2.3…3.0, between cells (2, 0) and (2, 1).

**Stair.**

- One straight flight in row 0, rising west.
- 14 risers of 0.189 m, 0.26 m going, 0.88 m wide (y 0.06…0.94).
- **Foot: cell (2, 0)**, clear floor x 2.24…3.04. The bottom tread is x 1.98…2.24.
- Treads over cells (1, 0), (0, 0) and (−1, 0).
- **Head: cell (−2, 0)**, top tread x −1.40…−1.14. You arrive upstairs in cell (−3, 0).
- Headroom under the upper floor's edge is 2.03 m over the second tread.

**Chimney breast:** x −0.3…0.3, y 1.5…2.1, at the kitchen's east side. It meets the exterior stack
(ridge, +0.22 L). The range backs onto its west face, where the stovepipe thimble is.

**Windows:**

- west wall at y −1.6 (sitting room) and y +2.1 (kitchen);
- east wall at y +2.1 (bathroom);
- south wall at x −1.5 (sitting room).
- Sill 1.0 m, 0.8 × 1.15 m.

### Upper storey (`--cells`)

```
  4  # # # # # # # #
  3  # n n n n n n #
  2  # n n n n n n #
  1  # n n n n n n #
  0  # p H o o o p #
 -1  # p p p p p p #
 -2  # s s s s s s #
 -3  # s s s s s s #
 -4  # s s s s s s #
 -5  # # # w w # # #
    -4-3-2-1 0 1 2 3
```

Legend: s south bedroom · n north bedroom · p landing and passage · o stairwell · H head of the stair ·
w gable window.

| Room | Inside, metres | Cells | x cells | y cells |
|---|---|---|---|---|
| South bedroom | 6.08 × 2.98 | 6 × 3 | −3…2 | −4…−2 |
| Landing, passage and stairwell | 6.08 × 1.78 | 6 × 2 | −3…2 | −1…0 |
| North bedroom | 6.08 × 2.88 | 6 × 3 | −3…2 | 1…3 |

**Doorways.** Both bedrooms open off the landing at x −2.45…−1.55, straddling the column −3 / −2 line:

- south bedroom: partition at y −0.9, between rows −2 and −1;
- north bedroom: partition at y +1.0, between rows 0 and 1.

**Stairwell.**

- x −1.40…1.72, y 0.06…0.94: cells (−1, 0), (0, 0) and (1, 0).
- It is railed on its south and east sides. The cottages' upper rooms rail their wells the same way.
- The top tread is flush in **cell (−2, 0)**, and the landing is **cell (−3, 0)**.

**Walls and roof.**

- Knee walls are 1.05 m (the exterior's wall height less the storey). Ceiling peak 3.60 m.
- The gables rise to the exterior's roofline, with a rake trim.
- The roof underside is cut back on the camera side exactly as `interiorIsoRig.js` cuts it. At facings 2
  and 6 it covers one bedroom, as the cottages' upper sheets do at their matching facings; at 0 and 4 both
  bedrooms show.

**Windows.**

- South gable at x 0: 0.7 × 0.9 m, sill 0.65 m (from the exterior's sash height).
- North gable: **no window**, as on the exterior (owner ruling 2026-12-05). The north bedroom keeps its
  small mirror on that gable. `northGableWindow: true` would draw a window matching the south one.

### Tower ground room (`--cells`)

```
  2
  1    H H r #
  0    = r r r
 -1    = r r r
 -2    F r r #
 -3      D D
    -3-2-1 0 1 2
```

Legend: r room · = stair · F foot of the stair · H head of the stair, under the hatch · D door ·
\# wall (the round wall crosses most cells only partly).

- **Round.** Inner radius 2.00 m (4.00 m across), wall 0.34 m. The outside diameter of 4.68 m is the
  committed station's `rB` of 2.34 m.
  - Inside floor about 12.6 m². It covers cells x −2…1, y −2…1 (4 × 4); the corner cells are a fifth
    outside the circle.
  - The whole footprint is 4.68 × 4.68 m: x −3…2, y −3…2.
- **Door** at 270° (room −Y, the lighthouse rig's door bearing), 1.0 × 2.05 m. The opening is x −0.5…0.5;
  it straddles cells (−1, −3) and (0, −3) and enters (−1, −2) and (0, −2). A mat lies inside.
- **Spiral stair:**
  - cantilevered iron treads off the wall, r 1.15…1.98 m, walk line 1.6 m;
  - 13 treads plus the hatch, so 14 risers of 0.189 m and a 0.26 m going;
  - **foot in cell (−2, −2)** at 228°, beside the door;
  - it climbs clockwise up the west wall, through cells (−2, −1) and (−2, 0), to the **head in cells
    (−2, 1) and (−1, 1)** at about 107°;
  - the head is under a **closed hatch**: a planked lid with two strap hinges and a ring, in a ceiling
    ledge at 2.41…2.65 m.
- **Wall fittings:** the coat rail with two oilskins, a sou'wester and boots (east wall, −6…22°); the
  spares shelf over the bench (30…62°); the standing-instructions notice over the oil cans (83…97°); the
  fire extinguisher by the door (300°).
- **No lamp room** is drawn, per the brief.

## 5. Placements (room frame; also in `rooms.json`)

Fields:

- `frontDeg` is where the piece's front points: 0 = room −Y, 90 = +X, 180 = +Y, 270 = −X.
- `turnSteps` = `frontDeg` / 45.
- A sheet's cell *i* shows the piece from +45°·*i*, so a piece turned by `turnSteps` under room facing
  *f* shows cell (*f* − `turnSteps`) mod 8. **Unverified in the editor.**

### Keepers' house, ground floor

| Piece | Sprite | room X, Y (m) | frontDeg |
|---|---|---|---|
| Oil stove (stovepipe up to the ceiling) | InteriorProp_oilStove (new) | 1.36, 1.15 | 90 |
| Armchair, west of the stove | InteriorProp_armchair (new) | 2.30, 0.30 | 180 |
| Armchair, east of the stove | InteriorProp_armchair (new) | 2.30, 2.42 | 0 |
| Desk with the station log, under the chart | InteriorProp_logDesk (new) | 3.56, 0.90 | 270 |
| Desk chair | InteriorProp_chair (reused) | 2.98, 0.90 | 90 |
| Radio-telephone on its table | InteriorProp_radioTable (new) | 3.67, 2.30 | 270 |
| Kitchen table | InteriorProp_table (reused, 1.415 × 0.78 m) | −2.25, −2.00 | 180 |
| Kitchen chairs | InteriorProp_chair (reused) ×2 | −2.25, −2.72 and −2.25, −1.28 | 180 and 0 |
| Kitchen dresser | InteriorProp_kitchenDresser (new) | −3.28, −2.79 | 180 |

The pieces stand in a meaningful arrangement:

- the stove backs onto the hall partition, with the two chairs drawn up to it;
- the desk is under the chart and tide table, with the radio beside it;
- the clock and barometer hang on the west wall.

**Kitchen and bathroom fixtures** are `RoomFixturePlan` rows in this project (the importer adds them;
no C# was touched here). They stand on the north wall (room −X) where they can, and none is on a south
wall:

| Fixture | Kind | Sprite | room X, Y (m) | frontDeg |
|---|---|---|---|---|
| Range, on the chimney's west face | Stove | Appliance_cookStove | −1.80, −0.66 | 0 |
| Sink, north wall | KitchenSink | Fixture_kitchenSink | −3.63, −0.84 | 90 |
| Prep counter, north wall | PrepCounter | Fixture_prepCounter | −3.63, 0.28 | 90 |
| Fridge, north wall | Fridge | Fixture_fridge | −3.60, −1.80 | 90 |
| Bath, along the kitchen partition | Bath | Fixture_bath | −3.12, 1.36 | 90 |
| Basin under the mirror cabinet, north wall | BathroomSink | Fixture_bathroomSink | −3.73, 2.25 | 90 |
| WC, east wall | Toilet | Fixture_toiletModern | −2.95, 2.68 | 0 |

The preview draws these with the prop rig's own range, counter, fridge, tub, WC and basin as stand-ins,
to check that they fit. The fixture sprites themselves were not composited.

### Keepers' house, upper storey

| Piece | Sprite | room X, Y (m) | frontDeg |
|---|---|---|---|
| Bed, south room, head to the west knee wall | InteriorProp_bed (reused) | 2.50, −2.01 | 180 |
| Sea chest at its foot | InteriorProp_seaChest (reused) | 2.50, −0.70 | 180 |
| Dresser, south room, east knee wall | InteriorProp_dresser (reused) | 2.50, 2.79 | 0 |
| Bed, north room | InteriorProp_bed (reused) | −2.75, −2.01 | 180 |
| Dresser, north room | InteriorProp_dresser (reused) | −2.60, 2.79 | 0 |

### Tower

| Piece | Sprite | room X, Y (m) | frontDeg |
|---|---|---|---|
| Work bench with lamp spares, square to the wall at 45° | InteriorProp_workBench (new) | 1.06, 1.06 | 315 |
| Oil cans on a drip tray, north wall | InteriorProp_oilCans (new) | 0.00, 1.70 | 0 |

## 6. Reused or drawn: each piece the brief names

Checked against the furniture set (`Assets/_Project/Art/Sprites/Interiors/Props`, `Interiors.json` →
`props`), the fixtures (`Assets/_Project/Art/Sprites/Fixtures`, `Resources/Appliances`) and
`docs/art/home-furniture-audit.md`.

| Brief item | Decision |
|---|---|
| Kitchen range | **Reused** `Appliance_cookStove` (the kitchen Stove prefab): flue, burners and oven door read |
| Kitchen table | **Reused** `InteriorProp_table` |
| Kitchen chairs, desk chair | **Reused** `InteriorProp_chair` ×3 |
| Kitchen dresser | **New** `InteriorProp_kitchenDresser`, the prop rig's glazed `hutch` in cream paint. `InteriorProp_dresser` is a bedroom chest of drawers, not a dish dresser |
| Sink, counter, fridge, bath, WC, basin | **Reused** `Fixture_kitchenSink`, `Fixture_prepCounter`, `Fixture_fridge`, `Fixture_bath`, `Fixture_toiletModern`, `Fixture_bathroomSink` |
| Sitting-room oil stove | **New** `InteriorProp_oilStove`: a cabinet oil heater with an enamel case, louvred front, sight glass and flue. Checked `Fixture_stove`, which has no prefab: it is a black solid-fuel stove with burner marks and a fire door. The owner ruled (2026-12-05) to keep the new oil stove |
| Two chairs | **New** `InteriorProp_armchair`, the prop rig's own wing armchair (blue, cream, walnut). The set has no upholstered chair; the audit notes there is no standalone settee or armchair |
| Radio | **New** `InteriorProp_radioTable`: a VHF radio-telephone and handset on a small table, with a call-log pad |
| Desk with the station log | **New** `InteriorProp_logDesk`: the prop rig's pedestal `writingDesk` with the open logbook, pen, rolled chart and inkwell |
| Barometer and brass clock, charts, tide table | Hung on the wall, so in the room sheet |
| Oilskins by the door | In the room sheet: a peg rail, two oilskins, a sou'wester and boots beside the entry, and the same on the tower's coat rail |
| Beds, bedroom dressers, sea chest | **Reused** `InteriorProp_bed` ×2, `InteriorProp_dresser` ×2, `InteriorProp_seaChest` |
| Tower work bench and lamp spares | **New** `InteriorProp_workBench`: a vice, a back board, a lower shelf with a toolbox, a big lamp bulb, a brass burner, a glass chimney, a spare lens prism and a tin of mantles. More spares (bulbs, chimneys, burners, prisms) stand on the shelf in the room sheet |
| Tower oil cans | **New** `InteriorProp_oilCans`: two square kerosene tins, a brass feeder can and a pump oiler on a drip tray |
| Tower coat rail, spiral stair, hatch | Room structure and wall fittings, so in the room sheet |
| Rug, mats | Floor pieces, so in the room sheet. The rug is the prop rig's `rug` |

## 7. What still reads wrong

These are the known faults in the art as it stands, looked at side by side with `Interior_sageCottage` and
the existing upper sheets at 1x and 4x.

1. **No tone ring.** The re-baked cottages (default branch, d92b2fa975) are flat like these, but they draw
   a 1 px ring one tone step darker round every shape where the keyline used to be. These sheets have no
   ring, so their edges read a step softer next to them. The owner accepted this as drawn (2026-12-05):
   no tone ring and no outline are to be added.
2. **Some reused pieces still have the old outline.** On the default branch the bed, chair, table,
   dresser and sea chest are re-baked flat. The cook stove and the kitchen and bathroom fixtures are not
   yet.
3. **Board seams are faint now.** At half a tone step the 0.24 m seams read as faint lines at 1x, not
   stripes. The beadboard dado still shows a fine 3 px rhythm.
4. **The rooms look empty bare.** That is the room-sheet contract (section 3). The sage cottage's painted-in
   furniture makes it look fuller next to them.
5. **The ground-floor stair at facings 0 and 4 is seen end-on.** It reads as a dark column, and the treads
   are hard to see. At the diagonal facings it reads well.
6. **The tower:**
   - The cut ends of the thick wall read as heavy tan posts at facings 0 and 4.
   - At this size the hatch reads more as a small blue landing than as a hatch.
   - The underside of the spiral is busy at facings 5 and 6.
7. **The kitchen is tight**, 3.88 × 2.88 m with the chimney in it. The table stands 0.48 m from the
   partition at the kitchen doorway and 0.3 m from the fridge.
8. **The south-west quarter of the sitting room is open floor.** Nothing in the brief stands there.
9. **The upper storey at facings 2 and 6** is half covered by the roof underside, as the cottages' upper
   sheets are.

## 8. Mismatches with the committed station and the shell

- **The tower is round, per the brief, and stays round** (owner ruling 2026-12-05: the outside will be made
  round to match). The committed station
  (`Assets/_Project/Art/Sprites/StPeters/LightStation/LightStation.json`) is still a square pyramid shaft
  with a 2.99 m inner width. This room keeps the committed `rB` (2.34 m outside) and will register once
  the shell is round. `P.towerR` and `P.towerT` set it.
- **The house door stays where it is drawn** (owner ruling 2026-12-05). The house is the rig's
  6.4 × 8.2 m dwelling. Its entry is on the side facing the tower at y −1.0…0.0 (the tower line is about
  y −0.9). If the exterior door ends up elsewhere, set `P.doorY` and re-run.
- **The north gable window is gone**, as on the exterior (owner ruling 2026-12-05). See section 4.
- **The anchors are not measured.** The anchors and pivots in `rooms.json` are computed from the model
  and have not been measured by `InteriorRigAzimuthProbe` against a shell.

## 9. What could not be verified without the editor

- Import, slicing and pivots in Unity.
- Registration with the station shell and its door anchor. The station has no interior wiring today.
- Which room cell shows for the placed station (the facing offset and the house's 90° frame turn).
- `BuildingInterior` with a 1.0 m door and 0.16 m walls, and the round tower inside a rectangular
  footprint.
- Y-sorting of the separate furniture, and the cell a turned piece shows.
- The stair traversal between storeys at the cells given (`StairTraversal`).
- Lighting and night: no night variant is drawn.
- Runtime memory, by arithmetic only, at RGBA32: about 4.3 MB for the ground floor, 4.4 MB for the upper storey and 0.8 MB for the tower.
  It has not been profiled.

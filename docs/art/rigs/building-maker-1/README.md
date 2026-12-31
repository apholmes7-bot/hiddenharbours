# Building maker 1: a building from a short list of choices

One script takes a short list (footprint, floors, walls, roof, windows, doors, extras) and returns the finished building at
eight headings. **This is step 1 of 7: twelve buildings from twelve lists, for judgement.** Outside only.

| File | What it is |
|---|---|
| `buildingMaker.js` | the maker, `globalThis.BuildingMaker` or `require()`; stands alone |
| `data/twelve.json` | the twelve lists |
| `sheets.cjs` | draws the review sheets |
| `checks.cjs` | eleven checks, each also run on work spoiled on purpose |
| `lib/png.cjs` | reads and writes PNG; refuses a half-clear pixel |
| `review/01-twelve-buildings.png` | the twelve beside three houses that stand in the game today (marked TODAY) |
| `review/02-eight-headings.png` | one list, turned eight ways |

    node docs/art/rigs/building-maker-1/checks.cjs
    node docs/art/rigs/building-maker-1/sheets.cjs     (needs the game's LFS pictures for the three houses, the people and the grass)

## Calls

- `plan(list)`: parts, roof planes, walls, openings, `problems` (must be empty) and `notes` (what it changed or left out).
- `faces(plan)`: plain flat faces, corners in metres, an outward normal, a material and a `layer` tag.
- `draw(list, dir, { hide })`: `{ w, h, px, py, rgba, glow, lights, plan }`. `px, py` is the pivot. `glow` is the night light, a picture of
  its own (**made, not yet judged**). `hide(face)` leaves faces out.
- `complete(list)`: the list with every default filled in. `CHOICES`: every allowed value.

32 px a metre, 40 degree camera looking north, depth x 0.643, height x 0.766. Plan: x east, y north, the road on the south side.
`dir` is the village houses' own: **4 the front looks at the camera (south), 5 SE, 6 E, 7 NE, 0 N, 1 NW, 2 W, 3 SW.**
The pivot is the middle of the building's outer rectangle on the ground, the same place at every heading.

## The list, version 1

Everything may be left out; `{}` gives a one-storey white clapboard house, 7 x 5 m.

| Field | Values | Default |
|---|---|---|
| `v` | 1 | 1 |
| `seed` | whole number; which board is pale, which blind is down | 1 |
| `age` | `kept`, `tired`, `old` | `tired` |
| `parts` | one to three rectangles, see below. The first is the main part; the others must stand against it | one, 7 x 5 |
| `walls.kind` | `clapboard`, `shingle`, `board`, `tin`, `brick` | `clapboard` |
| `walls.colour` | `white cream butter red sage blue teal brown weathered`; brick: `red cream white weathered` | `white` |
| `trim` | `white cream green dark red weathered` | `white` |
| `door` | `red navy teal green butter white weathered` | `green` |
| `roofing.kind` | `shingle`, `tin`, `slate`, `tar` | `shingle` |
| `roofing.colour` | shingle `grey brown green weathered`; tin `red green grey weathered`; slate `blue plum weathered` (weathered is drawn as blue); tar `weathered` | the first named |
| `base` | `stone`, `brick`, `slab` | `stone`; `slab` if there is a goods door |
| `windows.shape` | `two`, `six`, `tall`, `square`, `shop` | `two` |
| `windows.shutters` | a door colour, or empty | empty |
| `windows.boxes` | flower boxes, true or false | false |
| `windows.attic` | `none`, `round`, or another shape | `none` |
| `windows.rhythm` | for each side `S E N W`, or one part's side as `"1S"`: `even pairs shop few none` | S `even`, others `few` |
| `edits` | `{ take: true, part, side, floor, at }` or `{ move: 1 or -1, part, side, floor, at }`: one window, by its square | none |
| `doors` | `{ kind, part, side, floor, at, wide, leaf, colour }`; kind `front back goods hatch loft`; `leaf: "roll"` for a roll-up goods door | one front door, south |
| `extras` | `chimney` and `pipe` `{ x, y }`; `porch`, `awning`, `sign` `{ part, side, from, to }`; `lamp` `{ part, side, at }`; `stair` (outside) `{ part, side, from, up }` | none |

A part: `{ x, y, w, d, floors, roof, ridge, pitch }` in whole squares. `floors` 1, 1.5, 2, 3 (1). `roof` `gable hip gambrel saltbox
single flat lean` (`gable`). `ridge` `x` or `y` (along the longer side; a wing's always runs away from the joint). `pitch`
`low normal steep` (`normal`). Smallest 3 x 4 m, largest 14 x 28 m.

## What is reused

- **Cumberland finish** (`cmb-finish/cmbFinish.js`): the colour ramps, roof shingles, boards, the make-up of a window, casings, the stone
  foundation. Its numbers are copied into tables here; the last lift in colour was fitted by eye and by measure to the finished houses.
- **Cumberland and wholesale-homes kits:** the remaining ramps. A check compares them with the source.
- **The plaza stores' letters**, on the review sheets only.
- **`houseIsoRig.js`: the idea, not the code.** One model with axes of choice, at this scale and camera. It has five fixed shapes and one size dial,
  and draws with dither and an outline, both now ruled out.
- **`shop-building-kit`, `wharf-building-kit-v2`: nothing in code.** The first dithers and outlines; the second is built around fixed presets. Only their
  READMEs were read.
- **`building-lifecycle-kit`:** not opened yet; it belongs to step 5.

## Known limits

- Wall shingles are drawn by a rule of this kit's own: the houses' rule read as fieldstone on a whole grey wall.
- No dormers. No cast shadows, where the three houses of today have theirs painted in.
- A wing cannot be taller than the main part, and wings join the main part, not each other.
- On slanted walls some thin window bars show small nicks.
- A steep camera shows much roof: a saltbox's long back slope is seen from the side and the back only, and doors on far sides are not seen.
- `loft` (a door upstairs) and `pitch` were not in the proposal.
- No picture may be mirrored: the light comes from the upper left.

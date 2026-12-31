# Building maker 1: a building from a short list of choices

One script takes a short list (footprint, floors, walls, roof, windows, doors, extras) and returns the finished building at
eight headings. **All seven steps are here:** the twelve, the choosing strip, the whole output, the rules tried on 300 random buildings, the building going up and growing old, bare rooms, and the numbers for a village.

| File | What it is |
|---|---|
| `buildingMaker.js` | the maker, `globalThis.BuildingMaker` or `require()`; stands alone |
| `data/twelve.json` | the twelve lists |
| `sheets.cjs` | draws the review sheets |
| `checks.cjs` | eleven checks on the twelve, each also run on work spoiled on purpose |
| `numbers.cjs` | time, memory and save size |
| `rules.cjs` | twenty rules on 300 random buildings at all eight headings, about a minute; each also run on spoiled work |
| `lib/random.cjs` | a random list from a seed |
| `data/strangest.json` | the seeds of the 40 strangest of the 300 |
| `lib/png.cjs` | reads and writes PNG; refuses a half-clear pixel |
| `review/01-twelve-buildings.png` | the twelve beside three houses that stand in the game today (marked TODAY) |
| `review/02-eight-headings.png` | one list, turned eight ways |
| `review/03-choice-by-choice.png` | one building growing in eight steps, as wide as a phone |
| `review/04-taken-apart.png` | day, night, night light, roof, near walls, each floor |
| `review/05-what-the-tool-offers.png` | five window rhythms for one wall, three places for a stair |
| `review/06`, `07` | the 40 strangest of 300 |
| `review/08-going-up-growing-old.png` | two buildings, from stakes to ten years on |
| `review/09-bare-rooms.png` | thin walls, floors, wall finishes, a near stair cut low |

    node docs/art/rigs/building-maker-1/checks.cjs
    node docs/art/rigs/building-maker-1/rules.cjs
    node docs/art/rigs/building-maker-1/sheets.cjs     (needs the game's LFS pictures for the three houses, the people and the grass)

## Calls

- `make(list)`: **the whole description, plain enough for JSON**; see below.
- `pictures(list, dir)`: `{ w, h, px, py, whole, night, near, roof, inside: [floor 0, floor 1 ...] }`, all RGBA on one canvas with one pivot.
  `near` with `roof` laid over it is exactly `whole`. `inside[f]` is one floor with everything above it and the near walls lifted away.
- **Stages:** `make`, `pictures` and `draw` take `{ stage }` as their last argument: `stakes footing frame roof finished weathered`. Every stage has one canvas and one pivot.
  Floors by themselves are given for `finished` and `weathered` only. A stage is not in the list: the game knows it from the day the work began.
- `shorten(list)`: the list without its defaults, for the save. It gives the same building.
- `plan(list)`: parts, roof planes, walls, openings, `problems` (must be empty) and `notes` (what it changed or left out).
- `faces(plan)`: plain flat faces, corners in metres, an outward normal, a material and a `layer` tag.
- `draw(list, dir, { hide })`: `{ w, h, px, py, rgba, glow, lights, plan }`. `px, py` is the pivot. `glow` is the night light, a picture of
  its own. `hide(face)` leaves faces out.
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
| `stairs` | `"best"`, or `{ kind: "straight" or "turned", turn: "left" or "right", x, y, dir }`: the square one starts from, and the way one walks up (`N E S W`). A place that will not do gives the best one and a note | `"best"` |
| `extras` | `dormer` `{ part, side, at }`; `chimney` and `pipe` `{ x, y }`; `porch`, `awning`, `sign` `{ part, side, from, to }`; `lamp` `{ part, side, at }`; `stair` (outside) `{ part, side, from, up }` | none |
| `rooms` | see below | boards and cream walls; concrete and grey where there is a goods door or tin walls |

`rooms`: `{ floorKind, floorColour, wallKind, wallColour, skirting, dividers, finish }`

- `floorKind` and its colours: `boards` `honey dark pale grey`; `painted` `grey green red blue`; `tiles` `white blue mint greenCheck blueCheck redCheck`; `concrete`.
- `wallKind`: `board`, `plaster`, `panel` (boards below, paint above), `tiles` (to 1.25 m). Colours `cream white rose butter mint sky teal grey`, boards also `pine red`; tiles `white blue mint`.
- `skirting`: true or false.
- `dividers`: thin walls on the lines between squares, `{ floor, line: "x" or "y", at, from, to, door }`. Line `x` runs west to east at y = `at`, from x = `from` to `to`; `door` is the square the
  doorway is in, or left out for the middle. Where two cross, each stretch gets its own doorway.
- `finish`: `{ floor, x, y, ... }` with any of the five fields above: for the room that square is in. `floor` is the storey, 0 the ground.

A part: `{ x, y, w, d, floors, roof, ridge, pitch }` in whole squares. `floors` 1, 1.5, 2, 3 (1). `roof` `gable hip gambrel saltbox
single flat lean` (`gable`). `ridge` `x` or `y` (along the longer side; a wing's always runs away from the joint). `pitch`
`low normal steep` (`normal`). Smallest 3 x 4 m, largest 14 x 28 m.

## What `make` gives

`problems` (empty when the building can stand) and `notes` (what the maker changed, in words). Everything else is in metres and squares, from the list's own zero.

| Part | What is in it |
|---|---|
| `rect`, `centre`, `parts` | the outer rectangle, where the pivot stands, each rectangle with floors, roof and eave height |
| `walls` | each wall with its strips: from, to, low and high at both ends |
| `openings`, `dormers` | kind, shape, wall, floor, place along the wall, width, low, high |
| `stage` | which stage the faces are of |
| `doors` | squares inside and outside, which way they face, whether goods pass, where a hand touches |
| `floors` | height; every square as `free`, `stair`, `well` or `low` (under 1.9 m); doorways between parts |
| `rooms`, `dividers` | each room's squares and finish; each thin wall and its doorways |
| `stairs`, `stairPlaces`, `outsideStairs` | squares of each flight, where one stands at foot and head and which way one faces; up to three places to offer |
| `blocks` | porches and outside stairs: squares outside the walls |
| `lamps`, `smoke` | points |
| `faces`, `materials` | flat faces with an outward normal, a material, a surface name and a layer; windows, doors and lamps as flat panels; each material's colours, dark to light. `tone` moves a face up or down them; `tex`, `seed`, `wear` and `uv` say how its surface is laid, as in `TEX` in the script |

## What cannot go wrong

The maker mends what it can and says so in `notes`: a door moves to the nearest square it fits; a goods door that is too high becomes an ordinary one;
windows give way to a stair; a half storey under a flat roof becomes a whole one; a loft too low for a stair is no room; a building too small for any stair gets one floor;
a dormer with no room is left out; a thin wall that would cut a stair, end on a window or shut a room off moves up to two squares, or is left out. `rules.cjs` then works each thing out again for itself:

roof over every square and joint; no hole at eight headings; near walls and roof make the whole; nothing half clear; openings off corners, ground, roof line,
other parts and each other; a stair clear of doors, windows and doorways, along a wall, a free square at each end, 1.9 m over the head, the same squares on both floors;
every square walked to from the doors; a thin wall on the lines, clear of stairs, windows and doors; every square in one room; every stage on one canvas, with no hole once it has a roof; the short list as good as the long one; a door on the road side that is not hidden; free squares before the doors; the same list, the same building.

## What is reused

- **Cumberland finish** (`cmb-finish/cmbFinish.js`): the colour ramps, roof shingles, boards, the make-up of a window, casings, the stone
  foundation. Its numbers are copied into tables here; the last lift in colour was fitted by eye and by measure to the finished houses.
- **St Peters rooms** (`st-peters-rooms-1`): the colours indoors, and the way a floor is shown: back walls full, near walls a low curb, walls between cut at 0.9 m.
- **Cumberland and wholesale-homes kits:** the remaining ramps. A check compares them with the source.
- **The plaza stores' letters**, on the review sheets only.
- **`houseIsoRig.js`: the idea, not the code.** One model with axes of choice, at this scale and camera. It has five fixed shapes and one size dial,
  and draws with dither and an outline, both now ruled out.
- **`shop-building-kit`, `wharf-building-kit-v2`: nothing in code.** The first dithers and outlines; the second is built around fixed presets. Only their
  READMEs were read.
- **`building-lifecycle-kit`:** its order of stages and the siding that climbs from the sill; no code, as it dithers and outlines. The stages of the shed in the open lots work were looked at so that both read as the same trade.

## Known limits

- Wall shingles are drawn by a rule of this kit's own: the houses' rule read as fieldstone on a whole grey wall.
- No cast shadows, where the three houses of today have theirs painted in.
- Dormers are one size, stand on a slope with room for them, and make no headroom upstairs. Under low roofs they are left out.
- Thin walls are always cut at 0.9 m, and their doorways are gaps: no door leaves indoors yet.
- A stair that would hide floor is cut at 0.9 m; its treads still show on the cut top.
- The frame leaves dormers out; they come with the roof. No ladders, timber piles or tools: others draw those.
- After ten years a wall that was grey from the start changes little.
- A wing's upper floor meets the main one by a doorway; stairs stand in the main part only.
- A wing cannot be taller than the main part, and wings join the main part, not each other.
- On slanted walls some thin window bars show small nicks.
- A steep camera shows much roof: a saltbox's long back slope is seen from the side and the back only, and doors on far sides are not seen.
- `loft` (a door upstairs) and `pitch` were not in the proposal.
- No picture may be mirrored: the light comes from the upper left.

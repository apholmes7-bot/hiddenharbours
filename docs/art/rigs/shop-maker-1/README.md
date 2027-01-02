# Shop maker 1

Shops for every region, made from a short list of choices: outside and bare room, the fittings
that stand in it, and the rules for laying them out. It is the art and the data behind the editor the player uses in the game.
Look at `review/01-a-shop-in-every-region.png` first.

## Use

```js
const ctx = require('./lib/host.cjs').load(), M = ctx.ShopMaker;
M.outside({ region: 'region.st_peters', state: 'let' });       // a model; kit 1's lib/draw.cjs turns it into pictures
M.room({ region: 'region.st_peters', state: 'clean' }, 3);     // the room as seen at heading 3
```

| Choice | Values |
|---|---|
| `region` | a row of `data/regions.js`. What is left out below comes from that row |
| `size` | `small` 5 x 6, `middle` 7 x 8, `large` 10 x 8 squares inside; the ground is one square more each way |
| `state` | `let`: papered windows, "To let" card, bare board, dust, marks of the old counter. `clean`: swept and open |
| `form`, `floors` | `gable`, `false` (a front that hides the roof), `block` (flat roof); 1 or 2 floors |
| `wall` | `shingle`, `clap`, `board`, `brick`, `stone`, `plaster` |
| `body`, `trim`, `roof`, `door`, `board`, `low`, `up`, `floorMat` | a colour of the shared palette |
| `awning` | `null`, or two colours |

Headings: eighths of a turn, counter-clockwise from above; 0 shows the front to the camera.

## Game side

- **Pivot:** the middle of the ground, at ground height, the same for outside and room, for every state and heading.
- **Squares:** 1 m, counted from the room's inner corner. The door opens on the middle of a square: the last column in a small
  shop, column 3 in a middle one, column 4 in a large one (counted from 0). `at.inside` is the first square to stand on.
- **Blocks walking:** the whole ground, except through the door. Keep the door's square free.
- **Name:** `at.board` holds the four corners of the empty sign board; the game writes on it.
- **Room:** walls between the room and the camera are cut at 0.3 m. Lay the room in place of the outside when the player goes in.
- **Light:** `lamps` and `at.bulb`. Nothing shines while a shop is to let. The night light is a picture of its own.
- **Mirrored pictures:** none; the door and the light would be on the wrong side.

## Fittings

37 pieces in `parts/fittings.js` and `parts/groupFittings.js`; `manifest.json` has size, pivot, squares, free squares, tops and memory for each, `pictures/` the strips.

- **A strip:** eight cells, headings 0 to 7. One cell size and one pivot for all finishes, states and goods of a piece. None is mirrored.
- **Finishes:** worn, plain, handsome. The till and the coat pegs have one.
- **Goods:** strips of their own, laid over the piece at the same pivot. Three rows: a few, half, full. Empty has no picture of its own.
- **Which heading:** 0 looks south to the camera, 2 east, 4 north, 6 west. The editor's arrow right, down, left, up is heading 0, 6, 4, 2.
  Example: arrow down, the front looks west, picture 6. If the building itself lies at heading 1, add 1: picture 7.
- **Free squares** (`free`): counted as the arrow points right, in the placing tool's words. Goods go in and out from `Customer` and `Keeper` squares,
  at the heights in `tops`. Repairs and cleaning: `Mend` and `Work`.
- **Tables with guests:** show the state `bare` and the chairs (`kitchenChair` of `home-furniture-1`) by themselves, so that a guest sits between them.
- **Lights:** no fitting here has a lamp. Lamps come from `home-furniture-1`, the bulb from the room.
- **Not redrawn:** chair, stool, rug, door mat, plant, floor lamp, table lamp and hanging lamp are `home-furniture-1`; listed in the manifest under `borrowed`.

## What a shop can sell

Only things a player uses, in seven groups (`data/goods.js`, and `goodsGroups` in the manifest). Each has a full, a half empty and an empty shelf.

| Group | Goods | Lies on |
|---|---|---|
| Food | bread and buns; tins, oatcakes, flour, salt; potatoes, fruit; milk, butter | shelves, counters, window stage, barrel; crate stand; cold counter |
| Kitchen | bowls of chowder, plates, mugs | shelves, counters, display table, window stage |
| Fishing | pails of bait, rope, twine, buoys; a bait tub; ice; rods; pots | shelves; bait tub, ice chest, rod rack, pots on a pallet, rope drums, peg rail |
| Hardware | nails, hinges, tools, paint tins; planks; panes of glass | shelves, display table; plank rack |
| Home | lamps; furniture; rugs; pictures, all in the look of `home-furniture-1` | shelves; show floor, rug rack, picture board |
| Clothes | on hangers; folded; boots | clothes rail; shelves; boot rack |
| Second-hand | beach finds; old furniture | shelves, glass counter; show floor |

Furniture, lamps and pictures are `home-furniture-1`'s own models. The rolled rugs are new, in the colours of its woven rugs.

**Kept aside:** fresh fish, a mix with sweets and preserves, and a mix of tools, lanterns and floats were drawn before this list. They are in `pictures/aside/`
and under `aside` in the manifest. The editor does not offer them.

## Room for the work

Serving, weighing, packing, sorting and carrying are the game's. A good layout keeps: the square behind the till; a bare piece of counter beside it; a way one
square wide from there to a free square at every shelf, never past chairs; two squares side by side behind the counter. `judge()` gives them as `work`.
A shelf that cannot be reached with full hands makes the layout poor: `cannot-carry`.

## Rules

`data/rules.json` holds them in words, `lib/placing.cjs` is a small reading of them, `data/rooms.json` has 25 rooms, one shop for each group among them, with the answer expected.
The editor refuses only what is **impossible**. A **poor** layout is allowed, and guests show it.
A piece two squares deep grows from its first square toward its front. `staffWays` is for the Big Pot's narrow strip, which is not a square.

## Marks

`mark.fits`, `mark.no`, `mark.stand`, `mark.way`, `mark.cut`, `mark.arrow`: what the editor lays on the floor, in `pictures/` too.

## Memory

Uncompressed: all fittings with all finishes and goods 35 MB, all marks 0.2 MB, what is kept aside 6 MB. One fitting is 0.1 to 3.3 MB. A shop, to let and clean, outside and room, all eight headings: 16 MB
(small), 25 to 29 MB (middle), 36 MB (large). A shop that never turns needs one cell of each strip, an eighth of that.
Only each region's own size is baked. Other sizes and colours are drawn from the short list.

## Reused

Palette, roofs, glass painter and drawing from The Big Pot's kit (`shops-you-fit-out-1`) and the kits it loads. None of their files changed.

## Commands

```
node checks/check.cjs 1    # half the regions; 2 is the other half; each rule is also tried on a spoilt copy
node checks/pieces.cjs    # fittings, pictures, rules and sample rooms
node bake.cjs             # pictures and manifest
node review/sheets.cjs
```

## Stand-ins and limits

- "A far port" stands for ports that have no look of their own.
- The screens in sheet 08 are drawings of the editor, not the editor. Words and lettering are the game's to choose.
- Nothing has been loaded in the game.

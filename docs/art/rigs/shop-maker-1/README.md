# Shop maker 1

Shops for every region, made from a short list of choices: outside and bare room, at any of eight headings. Step 1 of 4.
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

## Reused

Palette, roofs, glass painter and drawing from The Big Pot's kit (`shops-you-fit-out-1`) and the kits it loads. None of their files changed.

## Commands

```
node checks/check.cjs 1    # half the regions; 2 is the other half; each rule is also tried on a spoilt copy
node review/sheets.cjs
```

## Not done yet

The fittings, the laying out on squares, the signs of good and bad business, the two scenes. Pictures are not baked yet.
"A far port" is a stand-in for ports that have no look of their own. Nothing has been loaded in the game.

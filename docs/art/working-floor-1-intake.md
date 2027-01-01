# Working floor 1: what the game side has to do

The kit is `docs/art/rigs/working-floor-1/`: 142 sheets in `sprites/`, 356 pictures of the two buildings and 244 of their snow in `sprites/buildings/`, and every number in `data/`. Made and checked with plain Node.
**No game test, no editor and no import has been run.** `NOW.md` puts a plain grey test first; the director approved going on without it on 2026-12-31.

## The pictures

32 pixels per metre. Eight columns, the way the show face looks: N NE E SE S SW W NW. One row a state, in the order given. The pivot is in pixels from the
cell's top left; the data also has it the way the editor wants it (`unityPivot`). It is the floor under the middle of the squares.
For `nailWall` it is the floor under the nail, so it lies below the picture.

| Sheet | Squares | Cell | Pivot | Rows | Packed |
|---|---|---|---|---|---|
| `beltStraight` | 1 x 1 | 42 x 41 | 21, 31 | run0 to run7 | 108 KB |
| `beltLeft` | 1 x 1 | 42 x 43 | 21, 31 | run0 to run7 | 113 KB |
| `beltRight` | 1 x 1 | 42 x 43 | 21, 31 | run0 to run7 | 113 KB |
| `beltEnd` | 1 x 1 | 42 x 47 | 21, 34 | run0 to run7 | 123 KB |
| `washTrough` | 2 x 1 | 66 x 68 | 33, 50 | empty, full, muddy, rinsed | 140 KB |
| `packingTable` | 2 x 1 | 66 x 61 | 33, 41 | empty, work, packed | 94 KB |
| `crateStand` | 1 x 1 | 42 x 42 | 21, 30 | none, fill0, fill1, fill2, fill3, fill4, shut | 96 KB |
| `crank` | 1 x 1 | 40 x 75 | 20, 62 | wound, half, down (0 to 7 each) | 563 KB |
| `nailPost` | 1 x 1 | 20 x 50 | 10, 43 | bare, hung | 16 KB |
| `nailWall` | - | 16 x 25 | 8, 43 | bare, hung | 6 KB |
| `clipboardHeld` | - | 14 x 17 | 7, 10 | held | 2 KB |
| `trayGoods` | - | 26 x 19 | 13, 11 | bare, muddy, rinsed | 12 KB |
| `packedLayer` | - | 28 x 21 | 14, 12 | half, whole | 9 KB |
| `clamCrate` | - | 36 x 36 | 18, 24 | fill0, fill1, fill2, fill3, fill4, shut | 61 KB |

These 14 together 1.4 MB packed at one byte a pixel, 5.7 MB unpacked. The crank is over a third of it, for its eight wheel frames at three heights of the weight.

Import as the other set pieces: Point, no mipmaps, no compression that blurs, 32 per unit, through Git LFS.

## Which pictures may be mirrored

Light comes from the upper left, so most pictures may not. East and west are exact mirrors, pixel for pixel, for `crateStand`, `clamCrate`, `nailPost`, `nailWall` and
`clipboardHeld` only. For the belts, trough, table, crank, tray and packed layer use all eight. No pair of 45 degree headings may be mirrored.

## Where a person stands

Metres from the pivot with the show face south: first number right, second away. `data/pieces.json` has the same places in pixels and with the way to look, for every heading.

| Piece | To do | Place | Looks |
|---|---|---|---|
| Belt, straight | lift a tray on or off | +0.00, -0.80 | N |
| Belt, straight | lift a tray on or off | +0.00, +0.80 | S |
| Belt, corner to the left | lift a tray on or off | +0.00, -0.80 | N |
| Belt, corner to the right | lift a tray on or off | +0.00, +0.80 | S |
| Belt, end | lift a tray off | +0.00, -0.80 | N |
| Belt, end | lift a tray off | +0.00, +0.80 | S |
| Belt, end | lift a tray off | +0.80, +0.00 | W |
| Wash trough | wash | -0.30, -0.80 | N |
| Packing table | pack | +0.00, -0.80 | N |
| Crate stand | fill, shut, lift off | +0.00, -0.80 | N |
| Crank and weight | wind | +0.21, -0.75 | N |
| Clipboard nail, on a post | take or hang up the clipboard | +0.00, -0.55 | N |
| Clipboard nail, on a wall or a building post | take or hang up the clipboard | +0.00, -0.50 | N |

What blocks walking: the whole footprint of each piece (`blocks`); for the nail on a post only the post, 0.2 m; for the nail on a wall nothing.
Hands, goods in and goods out are in the data too, under `hands` and `goods`. No piece has a lamp.

## How it runs

1. **Belt.** Still: any one row, as it stopped. Running: rows run0 to run7, 125 ms each, then again. All belts must show the same row at the same moment, or the arrows jump at the joins. A tray moves 0.0625 m a row, 0.5 m a second.
2. **Corners.** `beltLeft` and `beltRight` take goods in from the west and turn them left or right. A tray follows a quarter circle of 0.5 m round the inner corner; count the whole corner as 1 m of belt so that it keeps step with the arrows. A tray has eight headings and no more, so it turns in steps of 45 degrees.
3. **End.** Goods stop at `rest`, before the red board.
4. **Crank.** Its shaft comes out at the back, at `power`, and meets the axle under the belt square behind it. Winding plays frames 0 to 7, running plays 7 to 0. The weight has three heights: wound, half, down.
5. **Crate.** `none`, then fill0 to fill4, then `shut`. `clamCrate` is the same crate alone, for the floor and for carrying; it has rope handles like the lobster crate. Its weight and its line in the goods list are the game side's to set.
6. **Clipboard.** `nailPost` or `nailWall` turns from `hung` to `bare`, and `clipboardHeld` goes into the hands: 0.30 m in front of the body, 0.98 m up. Behind the body when the person looks N, NE or NW. The clip used on the sheets is `tallyBook` of rig 13.

## What is drawn in front of what

- A piece sorts at its pivot.
- Goods on a belt or table sort 0.72 m nearer the camera than their own place, 0.55 m on a floor at 45 degrees. Then the next square never cuts them, and a person in front of the belt still covers them.
- Round the picture's place to whole pixels. Belts reach half a pixel past their square on each side, so two never leave a gap.

## The shelter

`sprites/shelter_<heading>.png`, one file for each way its open front looks. A building stands one way, so the game loads one file. Each file is a column of six cells of one size with one pivot, the middle of the floor at floor height:
`floor`, `far`, `front`, `near`, `roof`, `glow`. `data/shelter.json` has the numbers.

| Sheet | Cell | Pivot | Packed | Unpacked |
|---|---|---|---|---|
| `shelter_N` | 412 x 202 | 206, 143 | 488 KB | 1.9 MB |
| `shelter_NE` | 428 x 350 | 214, 218 | 878 KB | 3.4 MB |
| `shelter_E` | 192 x 345 | 96, 214 | 388 KB | 1.5 MB |
| `shelter_SE` | 428 x 328 | 214, 196 | 823 KB | 3.2 MB |
| `shelter_S` | 412 x 179 | 206, 120 | 432 KB | 1.7 MB |
| `shelter_SW` | 428 x 328 | 214, 196 | 823 KB | 3.2 MB |
| `shelter_W` | 192 x 345 | 96, 214 | 388 KB | 1.5 MB |
| `shelter_NW` | 428 x 350 | 214, 218 | 878 KB | 3.4 MB |

- **Order:** floor, far, then everything on the floor by its own sort point, then front, near, roof. Someone outside in front of the shelter still sorts before all of it.
- **Lifting:** when the player steps on the floor, hide `near` and `roof` together. `front` stays: posts, and wall feet 0.3 m high.
- **Floor:** 12 x 5 squares. `firstSquare` is the middle of the one at the front left; the rest follow at 1 m.
- **What blocks walking:** the five front posts and the three walls, under `blocks`. All lie outside the squares. The front is open, 2.86 m between posts; the front half of each end is open too.
- **Night:** `glow` is the lit glass alone. The lantern's place is `lamp`, 2.23 m up, colour #ffcf87, reaching about 6 m. The pool of light on sheet 08 is made for the sheet; the game's own light should make it.
- **Clipboard:** two places for `nailWall` are given, on a post outside and on the back wall. Behind the post-side nail, use the heading that looks out of the front.
- No picture of the shelter may be mirrored.
- Where it stands in the yard is not decided here. Sheet 08 puts it about 3 m from the loading dock as an example.

## While moving things

| Sheet | Cell | Pivot | Rows | Use |
|---|---|---|---|---|
| `chalkSquare` | 42 x 28 | 21, 14 | free, fits, blocked | one floor square; free squares while the clipboard is in the hand, the other two under the ghost |
| `pushPlace` | 18 x 12 | 9, 6 | mark | the column is the way the person looks |
| `wayArrow` | 28 x 18 | 14, 9 | arrow | on the square after the piece, turned with it |
| `turnSmall` | 84 x 56 | 42, 28 | left, right | one picture for each way; lies under the piece |
| `turnLarge` | 114 x 74 | 57, 37 | left, right | one picture for each way; lies under the piece |
| `answerSign` | 14 x 13 | 7, 12 | fits, blocked | the same in every column; its foot goes 0.35 m above the piece |

- **Ghosts:** `ghost_<piece>` for every piece that stands on squares; rows `fits` and `blocked`, same cell and pivot as the piece. 3.5 MB packed for all 40. Draw a ghost in front of what stands on the same squares, with `chalkSquare` `fits` or `blocked` under each square and `answerSign` above.
- **Pushing:** `push` in each piece's data gives four places: where the feet go, the way to look, and where both hands touch. The piece moves one square the way the person looks. `pushPlace` marks them; leave out a mark whose place is blocked.
- **Turning:** `turnSmall` for 1 x 1 pieces, `turnLarge` for 2 x 1. Pieces turn by quarters on their floor, so a 2 x 1 piece turned once needs its pivot half a square over in both directions to stay on whole squares. Which half is the game side's rule to set.
- **Flat marks** lie on the floor under everything. Marks may show for eight headings; the sign is the same in all.
- Marks 0.24 MB packed.

## The fish line and the can line

Every machine twice, on the same squares: `...Hand` and `...Mark1`.

| Sheet | Squares | Cell | Pivot | Rows | Packed |
|---|---|---|---|---|---|
| `scaleHand` | 3 x 3 | 134 x 117 | 67, 76 | empty, fish, level | 367 KB |
| `scaleMark1` | 3 x 3 | 134 x 121 | 67, 80 | run0 to run7 | 1013 KB |
| `filletHand` | 3 x 2 | 112 x 92 | 56, 58 | empty, work, done | 242 KB |
| `filletMark1` | 3 x 2 | 112 x 92 | 56, 58 | bare, run0 to run7 | 725 KB |
| `packHand` | 4 x 2 | 134 x 104 | 67, 63 | empty, work, packed | 327 KB |
| `packMark1` | 4 x 2 | 134 x 112 | 67, 71 | bare, run0 to run7 | 1055 KB |
| `iceHand` | 2 x 1 | 68 x 81 | 34, 60 | empty, low, half, full, shut | 215 KB |
| `iceMark1` | 2 x 1 | 66 x 74 | 33, 53 | empty, run0 to run7 | 343 KB |
| `fillerHand` | 2 x 2 | 90 x 76 | 45, 49 | empty, work, filled | 160 KB |
| `fillerMark1` | 2 x 2 | 90 x 92 | 45, 65 | bare, run0 to run7 | 582 KB |
| `closerHand` | 2 x 1 | 66 x 72 | 33, 52 | bare, turn0, turn1, turn2, turn3 | 186 KB |
| `closerMark1` | 2 x 1 | 68 x 72 | 34, 52 | bare, run0 to run7 | 344 KB |
| `cookerHand` | 3 x 2 | 110 x 121 | 55, 87 | cold, open, shut | 312 KB |
| `cookerMark1` | 3 x 2 | 110 x 110 | 55, 76 | cold, run0 to run7 | 851 KB |
| `fishTray` | - | 26 x 19 | 13, 11 | cod, fillets, open, full, shut | 19 KB |
| `fishBox` | - | 28 x 26 | 14, 17 | empty, iced, fillets, shut | 23 KB |
| `canCase` | - | 32 x 26 | 16, 16 | empty, half, full, shut | 26 KB |

Goods run on one row of squares, `row` in the data: the middle row of a piece 1 or 3 deep, the back row of a piece 2 deep. Belts join there.

| Machine | To do | Place | Looks |
|---|---|---|---|
| Scale, by hand | weigh | +0.00, -0.85 | N |
| Scale, Mark 1 | read the dial | +0.00, -0.85 | N |
| Fillet table, by hand | cut | -0.92, -1.30 | N |
| Fillet table, by hand | cut | +0.92, -1.30 | N |
| Fillet table, Mark 1 | feed the round knife | -0.92, -1.30 | N |
| Fillet table, Mark 1 | lay fillets on the belt | +0.92, -1.30 | N |
| Packing table, by hand | pack and ice | +0.00, -1.30 | N |
| Packing table, by hand | nail the lid | +1.15, -1.30 | N |
| Packing table, Mark 1 | pack and ice | +0.00, -1.30 | N |
| Packing table, Mark 1 | nail the lid | +1.15, -1.30 | N |
| Ice bin, by hand | shovel ice | +0.00, -0.80 | N |
| Ice bin, Mark 1 | fill the bin | -0.30, -0.80 | N |
| Can filler, by hand | fill | +0.00, -1.30 | N |
| Can filler, Mark 1 | set cans on the round table | +0.00, -1.30 | N |
| Can closer, by hand | turn the crank | +0.10, -0.80 | N |
| Can closer, Mark 1 | top up the lids | +0.00, -0.80 | N |
| Cooker, by hand | feed the fire, lift the lid | -0.42, -1.30 | N |
| Cooker, Mark 1 | feed the fire | -0.30, -1.30 | N |

- **Blocks:** the whole footprint, but the scale has a gap: its front middle square is free, that is where one stands. Its `blocks` is a list of three boxes.
- **Mark 1 runs** on run0 to run7, 125 ms, in step with all belts. `bare`, `cold` or `empty` is the machine with nothing on it. To show it stopped, hold a row.
- **Power:** `power` is where its axle meets the crank or the next axle. How the push passes from piece to piece is the game side's rule.
- **Goods:** `fishTray` rides the belts. A machine changes its row: cod to fillets at the fillet table, open to full at the filler, full to shut at the closer. `fishBox` leaves the packing table, `canCase` holds twelve cans. A filled can wears a band of blue paper, an open one is bare tin (settled by the director, 2026-12-31).
- **Can closer by hand:** turn0 to turn3, 140 ms; three rounds close one can. The hand's place is given for each.
- **Mirrors:** none of these may be mirrored.

**Goods that go under something.** `over_...` is the part of a Mark 1 that stands before the goods. Draw the machine, then its goods, then this picture with its own pivot on the same point. The fillet table needs none.
A tray within 0.30 m of a machine's end sorts as on a belt, but never behind a machine or belt it touches. Trays inside the cooker need no picture.

**The fire** is a lamp, `lamps`, colour #ff9a4a, reaching 2.5 m. `glow_...` is the fire alone, for the night.

| Sheet | Cell | Pivot | Rows | Packed |
|---|---|---|---|---|
| `over_scaleMark1` | 78 x 35 | 39, 47 | run0 to run7 | 171 KB |
| `over_packMark1` | 90 x 72 | 45, 64 | bare, run0 to run7 | 456 KB |
| `over_fillerMark1` | 66 x 51 | 33, 51 | bare, run0 to run7 | 237 KB |
| `over_closerMark1` | 60 x 40 | 30, 44 | bare, run0 to run7 | 169 KB |
| `over_cookerMark1` | 82 x 63 | 41, 57 | cold, run0 to run7 | 363 KB |
| `glow_cookerHand` | 49 x 26 | 34, 8 | open, shut | 20 KB |
| `glow_cookerMark1` | 40 x 23 | 27, 10 | run0 to run7 | 58 KB |

**A layout that works,** on the shelter's 12 x 5 squares: `FISH` and `CANS` in `lib/scene.cjs`. Checked: nothing overlaps and every working place is free.

## Marks 2 and 3

The belt, the packing machine and the can closer, on the same squares as Mark 1, so one can be swapped for the other.

| Sheet | Cell | Pivot | Packed |
|---|---|---|---|
| `beltStraightMark2` | 42 x 41 | 21, 32 | 54 KB |
| `beltLeftMark2` | 44 x 46 | 22, 32 | 63 KB |
| `beltRightMark2` | 44 x 46 | 22, 32 | 63 KB |
| `beltEndMark2` | 42 x 43 | 21, 34 | 56 KB |
| `beltStraightMark3` | 48 x 43 | 24, 33 | 65 KB |
| `beltLeftMark3` | 48 x 47 | 24, 33 | 71 KB |
| `beltRightMark3` | 48 x 47 | 24, 33 | 71 KB |
| `beltEndMark3` | 48 x 45 | 24, 35 | 68 KB |
| `packMark2` | 134 x 118 | 67, 76 | 618 KB |
| `packMark3` | 138 x 120 | 69, 77 | 647 KB |
| `closerMark2` | 68 x 76 | 34, 56 | 202 KB |
| `closerMark3` | 70 x 79 | 35, 57 | 216 KB |
| `over_packMark2` | 104 x 77 | 52, 67 | 313 KB |
| `over_packMark3` | 126 x 83 | 63, 67 | 409 KB |
| `over_closerMark2` | 66 x 44 | 33, 47 | 113 KB |
| `over_closerMark3` | 66 x 50 | 33, 47 | 129 KB |

| Machine | To do | Place | Looks |
|---|---|---|---|
| Packing machine, Mark 2 | feed boxes and lids | -1.00, -1.30 | N |
| Packing machine, Mark 3 | work the levers | +0.00, -0.46 | N |
| Can closer, Mark 2 | top up the lids | +0.00, -0.80 | N |
| Can closer, Mark 3 | work the lever | +0.62, -0.85 | N |

- **Rows:** belts run0 to run3; machines `bare`, then run0 to run3. 125 ms a row, then again.
- **Speed:** goods move 0.125 m a row, 1 m a second, twice a Mark 1. Start all belts together: run0 falls on run0 and run4 of a Mark 1. Belts of two Marks do join; whether goods then queue is the game side's rule.
- **Two lanes:** `lanes` gives them, 0.24 m either side of the middle of the row, for Mark 3. Two trays fit side by side.
- **Mark 3 corners:** the inner lane is the shorter way round. Turn both lanes in the same time, so that they keep step with the arrows.
- **Mark 3 packing machine** has a gap for its operator, a square wide in the middle of the front. `blocks` is a list of boxes, as for the scale.
- **Operator:** `stands` is where. A Mark 3 stands still while nobody is there: hold its row (settled by the director, 2026-12-31).
- **Goods before and behind:** as for Mark 1. Ghosts are there too. None may be mirrored.

## Worn, stopped, being mended

`wear_<piece>` is laid over the piece: same point, its own pivot, straight after the piece and before its goods. It holds only what wear adds. For the belts and for the packing machine and can closer of Marks 1 to 3, and for Mark 1 of the scale, fillet table, ice bin, can filler and cooker. The hand pieces have none.

| Sheet | Cell | Pivot | Packed |
|---|---|---|---|
| `wear_beltStraight` | 56 x 64 | 28, 56 | 112 KB |
| `wear_beltEnd` | 56 x 64 | 28, 56 | 112 KB |
| `wear_beltLeft` | 36 x 57 | 18, 48 | 64 KB |
| `wear_beltRight` | 44 x 61 | 22, 48 | 84 KB |
| `wear_beltStraightMark2` | 58 x 64 | 29, 56 | 116 KB |
| `wear_beltEndMark2` | 58 x 64 | 29, 56 | 116 KB |
| `wear_beltLeftMark2` | 34 x 57 | 17, 48 | 61 KB |
| `wear_beltRightMark2` | 44 x 61 | 22, 48 | 84 KB |
| `wear_beltStraightMark3` | 62 x 68 | 31, 58 | 132 KB |
| `wear_beltEndMark3` | 62 x 68 | 31, 58 | 132 KB |
| `wear_beltLeftMark3` | 40 x 57 | 20, 48 | 71 KB |
| `wear_beltRightMark3` | 42 x 62 | 21, 48 | 81 KB |
| `wear_packMark1` | 148 x 113 | 74, 86 | 523 KB |
| `wear_packMark2` | 146 x 111 | 73, 85 | 506 KB |
| `wear_packMark3` | 152 x 124 | 76, 86 | 589 KB |
| `wear_closerMark1` | 82 x 77 | 41, 64 | 197 KB |
| `wear_closerMark2` | 82 x 89 | 41, 75 | 228 KB |
| `wear_closerMark3` | 86 x 83 | 43, 69 | 223 KB |
| `wear_scaleMark1` | 112 x 93 | 56, 74 | 326 KB |
| `wear_filletMark1` | 124 x 101 | 62, 78 | 391 KB |
| `wear_iceMark1` | 80 x 88 | 40, 70 | 220 KB |
| `wear_fillerMark1` | 102 x 98 | 51, 78 | 312 KB |
| `wear_cookerMark1` | 106 x 118 | 53, 87 | 391 KB |

| Row | When | The piece under it |
|---|---|---|
| `worn0`, `worn1` | it needs care and still runs; take turns, 250 ms each | runs as usual |
| `stopped` | it has broken down; the flag is up | holds the row named in `over` |
| `mending` | somebody is at it: patch, new wood, tool box; the flag is still up | the same row |

- **Rattle:** `rattle` gives four small steps in whole pixels, 125 ms each. Move the piece, its wear and its goods by them together while it is worn.
- **Under `stopped` and `mending`** always show the row in `over`. Under another row the patches do not fit the arrows.
- The person mending stands where the machine's worker stands.
- **The ice bin** may hold any of its rows while it is stopped or mended, so its ice need not vanish; it has no belt to tear. The others hold the row in `over`: the scale `run0`, fillet table and filler `bare`, the cooker `cold`, so its fire goes out when it breaks.
- **One trouble of its own** each: the scale's glass cracks, the fillet table's strap comes off its wheel, the ice bin loses a board and melts, the filler's hopper splits, bricks fall out of the cooker.

## Power

| Sheet | Squares | Cell | Pivot | Rows | Packed |
|---|---|---|---|---|---|
| `generator` | 1 x 1 | 38 x 51 | 19, 40 | still, run0 to run3 | 76 KB |
| `generatorPuff` | - | 12 x 23 | 6, 22 | puff0 to puff3 | 9 KB |
| `fuelCan` | - | 38 x 27 | 19, 21 | stand, pour | 16 KB |
| `generatorPad` | 1 x 2 | 70 x 48 | 35, 25 | clean, oily | 53 KB |
| `cable` | 1 x 1 | 36 x 26 | 18, 14 | straight, bend, tee, end | 29 KB |
| `motor` | 1 x 1 | 38 x 43 | 19, 31 | still, run0 to run3 | 64 KB |
| `switchBox` | - | 24 x 78 | 12, 75 | off, on | 29 KB |
| `dialPost` | 1 x 1 | 28 x 60 | 14, 52 | none, need0, need1, need2, need3, full, over1, over2 | 105 KB |
| `dialWall` | - | 28 x 57 | 14, 52 | none, need0, need1, need2, need3, full, over1, over2 | 100 KB |
| `lampWall` | - | 42 x 31 | see data | off, on | 81 KB |

| Piece | To do | Place | Looks |
|---|---|---|---|
| Generator | pull the cord, fill the tank | +0.00, -0.78 | N |
| Motor | switch on or off | +0.00, -0.80 | N |
| Switch box | throw the switch | +0.00, -0.60 | N |
| Dial, on a post | read it | +0.00, -0.86 | N |
| Dial, on a wall | read it | +0.00, -0.60 | N |

- **Generator:** `run0` to `run3`, 125 ms, in step with the belts. `points.smoke` is the mouth of its pipe: play `generatorPuff` there, 180 ms a row, then nothing for 360 ms. The puffs are whole pixels and the same in every column. The cable leaves at `points.cable`, at the back.
- **Pad:** 1 x 2, its back edge against the outside wall. The generator stands on the back square, the front one is for the person. One pad a generator; they join side by side. `oily` for one that has run a while. Draw it as ground, under everything; nothing on it is raised.
- **Fuel can:** carried by the handle like other goods. `pour` is for the moment of filling.
- **Too much need:** nothing stops. Everything on that supply runs slower, together (settled by the director, 2027-01-01). Play the same rows with longer frames and move the goods slower by the same share, so belts and goods stay in step; the generator slows with them. Proposal: speed = supply divided by need, and never under 0.4, so a frame of 125 ms becomes 150 ms at 1.2 and 250 ms at 2. No flag and no rattle: those are for wear and jams only.
- **Motor:** not in the brief, and kept by the director (2026-12-31). Every line piece is turned by the axle below it, so a cable needs something that turns the axle. It stands on the crank's square, and `power` is the crank's own point. The crank stays the way without fuel.
- **Cable:** one square a picture, on the floor, drawn as ground; one walks over it and pieces may stand on it. `ends` says which sides each row joins: `straight` W and E, `bend` W and S, `tee` W, E and S, `end` W alone, with its plug. Turn by quarters for the rest. How it passes a wall is the game side's rule; no hole is drawn.
- **Switch box:** hangs on a wall like `nailWall`, up to 2.75 m, so the wall has to be that high or the bracket stands over its top. `points.townLeft` and `townRight` are where the two wires from the town end; the wires themselves are the game's to draw, two pixels thick. The cable goes on from `points.cable`.
- **Dial:** `none` is no power at all, the pointer hangs down. Then `need0` to `need3` as more of the supply is needed, `full` on the black bar, `over1` and `over2` in the red. Position says it, not colour. Need divided by supply: up to 0.15, 0.4, 0.65, 0.9, 1.0, 1.2, more. These steps are a proposal; the numbers belong in the game's data.
- **Blocks:** generator and motor their whole square, the post dial only its foot; pad, cable and what hangs on a wall nothing.
- **Lamp on a wall:** a green shade on a bracket, the same as Plant and Works have built in, for the shed or any other wall 2.4 m high or more. Row `on`, and `glow_lampWall` over the night; its place, colour and a proposed reach are in the data under `lamps`. It blocks nothing.
- None may be mirrored but the puffs. Of these only the lamp gives light.

## Plant and Works

`sprites/buildings/<key>/<heading>_<layer>.png`, and one data file each, `data/building_<key>.json`. The heading is the way the front looks. A building stands one way, so load one heading.

| Key | Squares | Height m, to the vane | Unpacked, straight | Unpacked, at 45 degrees | Middle of receiving, staff, shipping |
|---|---|---|---|---|---|
| `plant12` | 12 x 10 | 9.1 | 1.8 MB | 3.8 MB | -4.2, -1.3, +4.2 |
| `plant16` | 16 x 10 | 9.1 | 2.4 MB | 5.5 MB | -6.1, -3.1, +6.1 |
| `works20` | 20 x 14 | 10.5 | 4.6 MB | 9.7 MB | -7.4, -3.7, +7.4 |
| `works28` | 28 x 14 | 10.5 | 6.5 MB | 15.5 MB | -11.2, -7.4, +11.2 |

Memory is for one standing building at one heading, all its layers, the largest of the four. Packed it is a quarter. The three stages are not in it, nor the snow.

**Snow.** `<heading>_<layer>_snow.png` beside its picture, the same size to the pixel, 8 bit grey, in the form of `Resources/HouseSnow`: the low six bits are the cover at which the pixel turns white (0 never), the top two its tone. The names are in the data under `pictures.<heading>.snow`. The game finds a mask by the name of the sprite's own texture, so copy it there under that name, without `_snow`.
- A layer that has none has no snow: `front` stands under the roof, and so does most of `far`, `near` and `shut`. Nothing indoors ever turns white, also with the roof lifted.
- `floor_swept` is a second mask for `floor`, with ramp, platform and step cleared. Use it while the building is at work, `floor` when nobody has come. Both are for the same picture.
- The chimney's top stays bare, as if it is warm. Nothing lit has snow on it.
- The three stages have theirs; `half` only where there is no roof yet and on the roof that is there.
- Memory: one byte a pixel, 0.4 to 2.7 MB for one standing building at one heading; load it in winter only. Ground, drifts and falling snow are the game's own.

- **Pictures** are cut to what they show, so each has its own size and pivot. All pivots of a building are the same ground point: the middle of the floor, on its top, 0.3 m above the ground.
- **Layers:** `floor` (with footing, ramp, platform), `far`, `front`, `near`, `roof`, and the large doors `shut` or `open`. `order` says for every heading what lies on what; it differs when the front looks away. Then people and pieces sort between `far` and `front`.
- **Lifting:** when the player steps in, hide what `lifted` names, together. `front` stays: the feet of the near walls, 0.28 m high, with gaps at the doors.
- **Doors:** `receiving` with a ramp, `staff` with a step, `shipping` with a platform at floor height, all under `doors`: place, width, height, `from` and `to` for walking through. The staff door has no open picture. `shipping.lorry` is where the tail of a lorry or cart comes to. Give the ramp and platform their height when walking on them.
- **Floor:** `firstSquare` is the middle of the square at the front left. All squares are free, right up to the walls.
- **What blocks walking:** walls and the chimney, under `blocks`, all outside the squares. The doorways are left out; block them while the doors are shut. The open leaves stand 1.3 to 1.7 m out on both sides of a large door and are not in the list.
- **Stages:** `stage_footing`, `stage_frame`, `stage_half`: whole pictures that stand in for the building. No one goes in; what lies in front is under `stages`. The lot and the stakes before them are the shed's, pull request 2033.
- **Night:** `glowOut` over the shut building, `glowOpen` too when the doors are open, `glowIn` when the player is inside. `lamps` gives every lamp with colour and reach, `smoke` the chimney's mouth.
- **What hangs on walls:** `switchBox`, `dialWall` and `nailWall` fit on the back wall, n = depth / 2; outside it is 0.2 m further.
- **Mirrors:** none. Receiving and shipping are not alike, and the light comes from the left.
- Snow pictures are not drawn; the shed has them.
- One pixel: seen at 45 degrees, up to 1.2 % of the pixels at the seams differ between the layers laid on each other and the building drawn in one go.

## Load only what is built

Settled by the director on 2026-12-31: the game loads only the sheets of pieces the player has built, not the whole kit.

- A piece needs its own sheet, `over_` where there is one, and the goods that ride on it. `wear_` only once it is worn, `ghost_` only while the clipboard is in the hand, `glow_` only at night, one shelter.
- Without the two larger buildings the whole kit is 26.9 MB packed, 108 MB unpacked. All four buildings at every heading and stage are 313 MB unpacked: never load them all, one heading is 2 to 15 MB. The first line with one shelter is about 2 MB and 9 MB.

## Outside this folder, not touched

- The working places need poses for washing, packing and winding. The sheets borrow `bench` and `wipeDown`; there is no winding clip yet. Cutting, weighing, filling cans, turning the closer and feeding the fire, working levers, mending, pulling the generator's cord, pouring fuel and throwing the switch borrow the same two.
- A pushing pose, asked for below.
- A clip for opening doors and a cart or lorry at shipping: the kit draws neither.
- Rows for these pieces in the set-piece catalogue, and ids. None are proposed here.

## Asked for: a real pushing pose

The director wants one (2026-12-31); the player sees it whenever a line is laid out. It belongs to the people rig, not to this folder. What it has to meet:

| | |
|---|---|
| Clips | taking hold, pushing one square, and leaning without moving, for a piece that will not go |
| Headings | all eight, as every other clip |
| Body | leans well into the weight, arms nearly straight, head up, back foot digging in; slow and heavy, never a stroll |
| Hands | flat on the edge of the piece, 0.40 m apart, 0.72 m above the floor, 0.36 m in front of the middle of the feet |
| Distance | one push is 1 m, ending on the same foot it began with, so that pushes can follow each other |
| Clipboard | in a back pocket, its top showing: seen from behind and from the side, hidden from the front |
| Who | every body the player can have |

The four places round each piece are in `data/pieces.json` under `push`. Until the pose is there, `twoHandWalk` stands in: it walks with both arms out, but upright.

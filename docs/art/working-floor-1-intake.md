# Working floor 1: what the game side has to do

The kit is `docs/art/rigs/working-floor-1/`: 14 sheets in `sprites/` and every number in `data/pieces.json`. Made and checked with plain Node.
**No game test, no editor and no import has been run.** `NOW.md` puts the plain grey test of this line first; import after that.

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

All together 1.4 MB packed at one byte a pixel, 5.7 MB unpacked. The crank is over a third of it, for its eight wheel frames at three heights of the weight.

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

## Outside this folder, not touched

- The working places need poses for washing, packing and winding. The sheets borrow `bench` and `wipeDown`; there is no winding clip yet.
- Rows for these pieces in the set-piece catalogue, and ids. None are proposed here.

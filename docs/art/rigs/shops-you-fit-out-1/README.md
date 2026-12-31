# Shops you fit out yourself, 1

Steps 1 and 2 of 7: **The Big Pot**, its front and its room. **The director chose front B, the
one-storey kitchen**, because it looks different from the other island shops. Front A stays in the kit
for a later town. Look at `review/04-the-room-empty-and-busy.png` first.

| | A `bigPotTwoStorey` | B `bigPotKitchen` |
|---|---|---|
| What it is | The two-storey cafe front of the shop building kit, redrawn in today's look | A low shingled kitchen with a boarded porch room and a tin scullery that were added later |
| Ground | 6.3 x 7.5 m | 6.3 x 7.5 m |
| Sign | On an iron bracket at the west corner, part of the picture | On its own post, `bigPotSignPost`, a separate piece |
| Lamp | On a bracket at the east corner | On a bracket at the east corner |

Open: a bowl on a white card, steam, bread or pans in the window. Shut: a lidded pot on a dark blue
card, blinds down, no light anywhere. The card has no words. The only words drawn are "The Big Pot".

## Game side: the fronts

32 px per metre, 40 degree camera. Metres are east, north, up from the pivot, which is the middle of
the footprint on the ground. Pixels count from the top left of the picture. All numbers are also in
`manifest.json`.

| Piece | Size px | Pivot px | Door, m | Step, m | Lamp, m | Smoke, m | Pictures | Memory |
|---|---|---|---|---|---|---|---|---|
| `bigPotTwoStorey` | 285 x 358 | 162, 269 | 2.19, -3.75 | 2.19, -4.30 | 3.59, -3.85, 2.45 | 1.35, 1.85, 9.30 | 3 | 1196 KB |
| `bigPotKitchen` | 234 x 264 | 110, 174 | 2.16, -3.75 | 2.16, -4.35 | 3.63, -3.85, 2.04 | -1.84, -0.30, 6.73 | 3 | 724 KB |
| `bigPotSignPost` | 68 x 87 | 5, 84 | | | | | 1 | 23 KB |

- **Standing:** a person stands on the step point and faces north to go in. The handle is on the
  right-hand side of the door.
- **Walking:** the whole footprint blocks. The step and the ground before the door stay free. The
  awning of A hangs above head height and does not block.
- **Lot:** 6.3 x 7.5 m is not whole squares, because that size was given. Reserve 7 x 9 squares, so
  the step lies inside the lot. A's sign and bracket reach about 1.8 m past
  its west wall, above the ground, so keep the next lot free on that side.
- **Night:** `_night` holds only what shines: windows, door glass and lamp. Lay it over the darkened
  day picture. The shut building has no night picture.
- **Headings:** only heading 0, front to the player, is stored, since that is how the cafe stands.
  `node bake.cjs --all` writes all eight in one larger picture size with one
  pivot of their own (use the manifest written with them). None may share a mirrored picture: the
  door, sign and lamp are not in the middle, and the light comes from the upper left.
- **Memory** is the uncompressed picture, width x height x 4.

## Game side: the room

The room, the street wall and the roof have the size and pivot of `bigPotKitchen` (234 x 264, pivot
110, 174). Lay all on one spot, in this order: `bigPotRoom`, things and people, `bigPotStreet_open` or
`_shut`, `bigPotRoof`. Street wall and roof together are the outside again, pixel for pixel. Going in,
take off the roof, then the street wall. Room and layers: 1207 KB. All 35 loose things: 261 KB.

- **Floor:** 5 x 7 squares of 1 m, 0.245 m above the ground. Column 0 is west, row 0 is by the
  street. The south-west corner of the grid is at -2.35, -3.5. Beside the grid stay 0.6 m in the west
  and 0.3 m in the east where one can walk.
- **What is where:** `room.squares`, `room.fixed`, `room.tables`, `room.lamps` in `manifest.json`.
- **Tables:** a table for two with its chairs takes 2 x 1 squares, the big table 2 x 2. Seats are
  metres from the table's middle, with the way the guest looks.
- **The lesson:** `room.tableInTheWay` is the same table put down wrong. Right, the way to the counter
  is 1.2 m wide and two people pass; wrong, it is 0.5 m and only one gets through.

| Place | Metres east, north | Looks | For |
|---|---|---|---|
| enter | 2.15, -3.00 | north | coming in |
| order | 1.60, 0.20 | north | the guest at the counter |
| serve | 1.40, 1.72 | south | Ginny; goods go out over the counter |
| till | 2.05, 1.72 | south | taking money |
| cook | 1.95, 2.30 | north | the range |
| wash | 0.02, 2.40 | north | dirty dishes in, clean ones out |
| pot | -2.05, 0.55 | south | ladling chowder |
| bread | -2.00, 2.35 | north | taking bread |

- **Things** are strips: `cell`, `pivot` and `cellOfHeading` (which cell for headings 0 to 7) are in the
  manifest. Both tables, the chair and the big pot have all eight headings. No mirrored pictures, since
  the light comes from the upper left; headings that look the same share a cell. Small things always
  face the player and have one picture. The counter, range, sink and shelf have heading 0 only; they
  do not move in this room, and step 5 draws them all round.
- **A thing on another thing** has its pivot at its own foot: raise it by the height it stands on
  (0.75 table for two, 0.76 big table, 0.95 counter, 1.1 glass counter).
- **In the hand:** the four dishes have a `hold` point under the rim.
- **Sorting line:** the south edge of the footprint. A chair with its back to the player is laid over
  whoever sits on it.
- **Price cards and the lines on the board are empty**; the game writes there. `ChalkBoard_blank` has
  no drawings either.
- **Lamps** shine only in `_lit_night`; light on floor and walls is the game's.

## Reused

Loaded from their own folders and not changed: the drawing host, colour steps and stamps of
`shop-fittings-1`; gable, roof slope and shingle drawing of `st-peters-village-1`; window glass and
roof colours of `nine-mile-creek-1`; the room shell of `nmc-rooms-1`; the clean-up pass of `tavern-flat-and-bar-kit`.
Out of `shop-fittings-1` as they are: glass counter, counter, till, bread shelf, sink, range, copper pans,
coat pegs, door mat, table for two, chair, chairs up on the table; its chowder stove and bell are built on.
The layout of A comes from the cafe type of `shop-building-kit`; its dither and outline are gone.
For the review sheets only: `ground-10`, the maples of tree pass 7, the rig 12 people, and the wood
row and flower border of `st-peters-village-1`. The seated guests use the tavern clips of rig 12.

## Stand-ins, on the review sheets only

The evening darkening, the pools of light on the ground, the plot with its trees and road, and
Aunt Ginny's clothes. In the room: the lamplight on floor and walls, and the guests, who sit still
and do not eat yet (step 3).

## Run

Node 18 or newer, nothing to install. The borrowed kits must be there with their Git LFS files.

```
node bake.cjs             # pictures/ and manifest.json
node checks/check.cjs     # 21 checks, each also tried on a spoilt copy
node review/sheets.cjs    # review/
```

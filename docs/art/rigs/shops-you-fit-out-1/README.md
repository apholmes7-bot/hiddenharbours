# Shops you fit out yourself, 1

Step 1 of 7: **The Big Pot, two fronts to choose from.** The choice is open. Look at
`review/01-two-fronts-day-and-dusk.png` first.

| | A `bigPotTwoStorey` | B `bigPotKitchen` |
|---|---|---|
| What it is | The two-storey cafe front of the shop building kit, redrawn in today's look | A low shingled kitchen with a boarded porch room and a tin scullery that were added later |
| Ground | 6.3 x 7.5 m | 6.3 x 7.5 m |
| Sign | On an iron bracket at the west corner, part of the picture | On its own post, `bigPotSignPost`, a separate piece |
| Lamp | On a bracket at the east corner | On a bracket at the east corner |

Open: a bowl on a white card, steam, bread or pans in the window. Shut: a lidded pot on a dark blue
card, blinds down, no light anywhere. The card has no words. The only words drawn are "The Big Pot".

## Game side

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

## Reused

Loaded from their own folders and not changed: the drawing host, colour steps and stamps of
`shop-fittings-1`; gable, roof slope and shingle drawing of `st-peters-village-1`; window glass and
roof colours of `nine-mile-creek-1`; the clean-up pass of `tavern-flat-and-bar-kit`.
The layout of A comes from the cafe type of `shop-building-kit`; its dither and outline are gone.
For the review sheets only: `ground-10`, the maples of tree pass 7, the rig 12 people, and the wood
row and flower border of `st-peters-village-1`.

## Stand-ins, on the review sheets only

The evening darkening, the pools of light on the ground, the plot with its trees and road, and
Aunt Ginny's clothes.

## Run

Node 18 or newer, nothing to install. The borrowed kits must be there with their Git LFS files.

```
node bake.cjs             # pictures/ and manifest.json
node checks/check.cjs     # 11 checks, each also tried on a spoilt copy
node review/sheets.cjs    # review/
```

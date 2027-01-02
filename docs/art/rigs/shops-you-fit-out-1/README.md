# Shops you fit out yourself, 1

Steps 1 to 3 of 7, and 6 and 7 as far as they are about **The Big Pot**: its front, its room, what the
people do in it and how one sees that it goes well or badly. **The director chose front B, the
one-storey kitchen**, because it looks different from the other island shops. Front A stays in the kit
for a later town. Look at `review/09-two-mornings.png` first, then at
`review/08-the-movements-running.png`, which moves when opened in a browser.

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
take off the roof, then the street wall. Room and layers: 1207 KB. All 46 loose things: 333 KB.

- **Floor:** 5 x 7 squares of 1 m, 0.245 m above the ground. Column 0 is west, row 0 is by the
  street. The south-west corner of the grid is at -2.35, -3.5. Beside the grid stay 0.6 m in the west
  and 0.3 m in the east where one can walk.
- **What is where:** `room.squares`, `room.fixed`, `room.tables`, `room.lamps` in `manifest.json`.
- **Tables:** a table for two with its chairs takes 2 x 1 squares, the big table 2 x 2. Seats are
  metres from the table's middle, with the way the guest looks.
- **The lesson:** `room.tableInTheWay` is the same table put down wrong. Right, the way to the counter
  is 1.1 m wide and two people pass; wrong, it is 0.5 m and only one gets through.

| Place | Metres east, north | Looks | For |
|---|---|---|---|
| enter | 2.15, -3.00 | north | coming in |
| order | 1.60, 0.48 | north | the guest at the counter |
| serve | 0.75, 1.55 | south | Ginny; goods go out over the counter |
| till | 2.05, 1.55 | south | taking money |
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
- **Sorting line:** the south edge of the footprint; what lies on a table goes just after that table. A chair with its back to the player is laid over
  whoever sits on it.
- **Price cards and the lines on the board are empty**; the game writes there. `ChalkBoard_blank` has
  no drawings either.
- **Lamps** shine only in `_lit_night`; light on floor and walls is the game's.

## Game side: the movements

No new figure: the people of rig 12, their bones, sizes and shading. `people/cafeClips.js` adds 19 clips to
them, the way the tavern clips do. Load order: `characterIsoRig12.js`, `characterIsoRig12.tavern.js`,
`people/cafeClips.js`, `characterIsoRig12.poses.js`. Rig 12's own clips stay the same to the last number.

| Clip | Length | Starts on frame 0 of | Ends on frame 0 of | How it fits the skeleton | Cell px | Memory, one person, 8 headings |
|---|---|---|---|---|---|---|
| `spoonUp` | 9 x 100 ms | sitIdle f0 | eatSeated f0 | From rig 12's `sitIdle`; the hand finds the spoon | 38 x 52 | 555 KB |
| `eatSeated` | 20 x 110 ms, loop | eatSeated f0 | eatSeated f0 | Trunk leans to the plate, neck and head go up and down with the spoon | 35 x 51 | 1115 KB |
| `spoonDown` | 9 x 100 ms | eatSeated f0 | sitIdle f0 | `spoonUp` backward | 38 x 52 | 555 KB |
| `dishSet` | 12 x 90 ms | twoHandIdle f0 | idle f0 | From rig 12's `twoHandIdle`; table 0.76 m | 42 x 52 | 819 KB |
| `dishTake` | 12 x 90 ms | idle f0 | twoHandIdle f0 | `dishSet` backward, also for clearing | 42 x 52 | 819 KB |
| `dishSetCounter` | 12 x 90 ms | twoHandIdle f0 | idle f0 | The same, counter 0.95 m | 42 x 52 | 819 KB |
| `dishTakeCounter` | 12 x 90 ms | idle f0 | twoHandIdle f0 | The same, backward | 42 x 52 | 819 KB |
| `pourAtTable` | 26 x 100 ms | idle f0 | idle f0 | From `idle`, the jug hanging in the right hand | 32 x 52 | 1352 KB |
| `wipeStart` | 8 x 90 ms | idle f0 | wipeTable f0 | From `idle`, the cloth in the right hand | 32 x 53 | 424 KB |
| `wipeTable` | 16 x 90 ms, loop | wipeTable f0 | wipeTable f0 | Right hand goes round, left hand leans on the table | 34 x 53 | 901 KB |
| `wipeEnd` | 8 x 90 ms | wipeTable f0 | idle f0 | `wipeStart` backward | 32 x 53 | 424 KB |
| `coinsGive` | 18 x 90 ms | idle f0 | idle f0 | `idle`, pocket, counter, `idle` | 33 x 50 | 928 KB |
| `coinsTake` | 18 x 90 ms | idle f0 | idle f0 | The other way: counter to apron | 33 x 50 | 928 KB |
| `coinsSeated` | 18 x 90 ms | sitIdle f0 | sitIdle f0 | The same from `sitIdle`, by the plate | 40 x 52 | 1170 KB |
| `waitSeated` | 28 x 130 ms, loop | waitSeated f0 | waitSeated f0 | A guest looks round: left, right, ahead | 40 x 53 | 1855 KB |
| `impatientSeated` | 32 x 90 ms | sitIdle f0 | sitIdle f0 | Chin on the left hand, right hand drums, toe taps | 38 x 52 | 1976 KB |
| `impatientStanding` | 32 x 90 ms | idle f0 | idle f0 | Arms crossed, toe taps, a look aside | 18 x 50 | 900 KB |
| `happySeated` | 26 x 100 ms | sitIdle f0 | sitIdle f0 | Leans back, pats the belly, smiles | 46 x 55 | 2055 KB |
| `happyStanding` | 20 x 100 ms | idle f0 | idle f0 | A wave of thanks, a nod, a smile | 30 x 53 | 993 KB |

All clips of one person take 19.0 MB unpacked, as the figure is drawn 8 ways. Bake only what a person does:
a guest eats at the headings of the chairs, Ginny serves.

- **Already there and used as they are:** `twoHandIdle`, `twoHandStart` and `twoHandWalk` carry a dish
  (its foot 0.045 m under the middle of the palms); `idle` and `walk` carry the jug or the cloth in the
  right hand; `drinkSeated`, `talkSeated` and `toast` for guests; `barPour` and `barWipe` behind a bar.
- **Numbers:** `people/cafe.clips.json` has, for each of the ten people, where plate, cup and coins lie
  from their feet, and frame by frame both hands and what they hold, for Ginny or a guest. All settings
  are together at the top of `cafeClips.js`. Pins use the tavern clips' own form.
- **Sitting:** a person's pivot is at their feet. Put the seat on the chair: move the feet ahead by
  `seatBehindFeet`, 0.19 to 0.37 m.
- **Hands above the table:** draw the person, the table, what lies on it, then once more what of the
  person is higher than the table top (`person().over` in `lib/folk.cjs`). Nothing higher than a top is
  ever hidden by it, so this is right at all eight headings.
- **In the hand:** `tableSpoon`, `coin`, `cup`, `jugBlue` and `stream` (what runs from the jug) are in
  `people/cafeProps.js`; the cloth is the tavern's; the dish and the coins lying down are this kit's pictures.
- **Bodies:** eating, paying at the table and all five moods fit all ten. The other standing ones are not for children:
  the counter is at their chin. A tall person bends further to a table, worked out for each.
- **Mirrored pictures:** none. The working hand is always the right one.

## Game side: how the morning goes

No sign floats over anyone. The game shows it by swapping these:

| What the player should see | What to show |
|---|---|
| People are coming | `room.queue` in the manifest: `right`, inside, from the counter back; `wrong`, with the table in the way; `outside`, on the walk, at ground height |
| A guest waits | `waitSeated`; standing, rig 12's `idleLook` |
| A guest waited too long | `impatientSeated`, `impatientStanding` |
| A guest is pleased | `happySeated` after eating, `happyStanding` at the door |
| Bread and cakes run out | `BreadShelf` and `CakeCase`: `empty`, `few`, `half`, `full`. Same size and pivot, swap in place |
| Money in the till | `Till_0`, `_1`, `_2`, drawer out. Shut, use the plain till. Same foot on the counter |
| A table to clear | an eaten dish, `Dirty`, `Coins` and an empty chair |

The impatient and happy clips begin and end sitting or standing still: play one, then wait a little.
`BreadShelf_full` and `CakeCase_full` look the same as `stepShelf` and `glassCounter` in this room.
These pieces have heading 0 only, like the rest of the kitchen; all eight come with step 5.
`review/09-two-mornings.png` shows it all together: the same cafe with the table right, and in the way.

## Reused

Loaded from their own folders and not changed: the drawing host, colour steps and stamps of
`shop-fittings-1`; gable, roof slope and shingle drawing of `st-peters-village-1`; window glass and
roof colours of `nine-mile-creek-1`; the room shell of `nmc-rooms-1`; the clean-up pass of `tavern-flat-and-bar-kit`.
Out of `shop-fittings-1` as they are: glass counter, counter, till, bread shelf, sink, range, copper pans,
coat pegs, door mat, table for two, chair, chairs up on the table; its chowder stove and bell are built on.
The layout of A comes from the cafe type of `shop-building-kit`; its dither and outline are gone.
For the review sheets only: `ground-10`, the maples of tree pass 7, the rig 12 people, and the wood
row and flower border of `st-peters-village-1`. The talking guest uses a tavern clip of rig 12, the jug
is the tavern's, in blue.

## Stand-ins, on the review sheets only

The evening darkening, the pools of light on the ground, the plot with its trees and road, and
Aunt Ginny's clothes. In the room: the lamplight on floor and walls.

## Run

Node 18 or newer, nothing to install. The borrowed kits must be there with their Git LFS files.

```
node bake.cjs             # pictures/ and manifest.json
node people/data.cjs --write   # people/cafe.clips.json
node checks/check.cjs     # 24 checks, each also tried on a spoilt copy
node checks/people.cjs    # 15 checks of the movements; add 1 or 2 for one half, to run both side by side
node review/sheets.cjs    # review/
```

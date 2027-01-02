# Intake: shops you fit out yourself, 1

Source: `docs/art/rigs/shops-you-fit-out-1/`. Sizes, pivots and points: its `README.md` and
`manifest.json`. **The front is B, `bigPotKitchen`.**

## The front

1. Take `bigPotKitchen` and `bigPotSignPost`. Leave `bigPotTwoStorey` out.
2. Import at 32 px per unit, point filter, no compression, pivot from the manifest. Manifest pivots
   count from the top left; an importer that counts from the bottom needs `height - y`.
3. Switch between `open` and `shut` with the cafe's hours. Mondays are shut.
4. In the evening lay `_night` over the building at full strength, only while it is open.
5. Put the lamp light and the chimney smoke at their points. Neither is painted in.
6. Block the footprint and leave the step free. The door point is where the room is entered.

## The room

1. Lay `bigPotRoom`, the things, `bigPotStreet` and `bigPotRoof` on the front's own spot; they share its
   size and pivot. With the roof and street wall on, `bigPotKitchen` itself is not needed.
2. Build the floor from `room.grid` and `room.squares`; place things from `room.fixed` and `room.tables`.
3. Things are strips of equal cells; `cellOfHeading` says which cell to show.
4. The table for two by the door is the one the player moves. `room.tableInTheWay` is a wrong place for it.
5. The game writes the prices on the three cards and the board, and lights the room at `room.lamps`.
6. Check on the game's side: sorting of seated guests, and lamps that hang before a guest's face.

## The movements

1. Add `people/cafeClips.js` as a clip add-on between rig 12's tavern clips and its poses; take the names
   from `people/cafe.clips.json`.
2. Register the hand pieces of `people/cafeProps.js`, and let the dish pictures ride between the two palms.
3. Move seated guests ahead by `seatBehindFeet`, so that the seat, not the feet, is on the chair.
4. Draw what is above the table top a second time, over the table and the dishes.
5. Swap things on the frame where the hand lets go: `held` turns false in the clip's props.
6. Bake only the clips and headings that are used; the memory is in the README.
7. A walk with a dish: `twoHandStart`, `twoHandWalk`, then `dishSet`.

## How the morning goes

1. Let guests take the spots of `room.queue` in order; when the inside is full they line up outside.
2. Swap `BreadShelf`, `CakeCase` and `Till` by stock and takings; states of one piece share size and pivot.
3. Choose a guest's clip by how long they have waited: `waitSeated`, then `impatientSeated`.
4. When it goes on is the game's to set; no time is given here.

## Outside this folder, not changed here

- The cafe needs a lot by the main road on St Peters, 7 x 9 squares, front to the south.
- `NOW.md` puts new art on hold. This work was asked for on its own, for the demo; that page may want
  a line about it.

## Not tried

Nobody has walked this room in the game; ways and widths were measured by the kit's own check. Nothing has been loaded in the engine, the movements neither. The evening on the sheets is a stand-in for the game's own.

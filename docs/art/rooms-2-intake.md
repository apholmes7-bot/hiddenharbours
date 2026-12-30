# The rooms of Nine Mile Creek, pass 1: what the game side needs

Source: `docs/art/rigs/nmc-rooms-1/` (rooms and plans) and `docs/art/rigs/shop-fittings-1/` (what stands in them). Their READMEs say how they are built and
what still reads wrong. **Nothing here has run in the game:** there was no Unity, GPU or C# toolchain, and no game test was run.

## Lines for `docs/art/rigs/README.md`

> `shop-fittings-1/`: shop, restaurant, work and shed fittings, bones and goods apart. Global `ShopFittings`; built on the tavern kit's builders.
>
> `nmc-rooms-1/`: the insides of 28 Nine Mile Creek buildings with one plan file each. Global `NmcRooms`; load after `ShopFittings`.

## What is delivered

| | Where | How many |
|---|---|---|
| Bare rooms: walls, floor, stairs, windows, nothing loose | `nmc-rooms-1/pictures/nmRoom_<building>.png` | 28 |
| Fittings, one picture a piece, goods and facing | `shop-fittings-1/pictures/sf_*.png` | 387, and a `_lit` one for the lamps that have lit glass |
| Plans, one a building | `nmc-rooms-1/plan/<building>.plan.json`, with a drawing that proves the axes (`.axes.png`) | 28 |
| Sizes, ground points, footprints, lamps, sha256 | `nmc-rooms-1/manifest.json` | one file |

Import settings as for the town: 32 pixels a metre, point filter, no compression, no mipmaps, pivot = `pivotPx` from the top left. **The plant's front row has
its ground point outside the picture** (above it), because the building's ground point is the middle of the plant.

**Three kinds of row are named in the plans but not drawn here:** `home-furniture-1` (the other room session, branch `art/rooms-1`; read at commit
`52b0a94b`), `appliance-kit` and the tavern's `SetPiece_tavern_*`. The home pieces have to be in the game before the rooms that name them are complete.

## A plan file

Metres from the building's own ground point: `+e` east (picture right), `+n` north, `z` above the ground. `floorM` is the front's own floor height; a row's `z` is
above that floor.

| Key | Meaning |
|---|---|
| `frontDoors`, `frontWindows` | read from the front's own model, not typed (typed and sourced for the chandlery's windows, the restaurant and the work buildings) |
| `rooms`, `walls`, `stairs`, `backDoors` | rooms as boxes; each wall with its height (0.9 or 2.7) and its doorways |
| `rows` | piece, picture, place, facing, goods, `footprint` as it stands (already turned), `topM`, `blocks`, `walkedOn`, `sortN` |
| `keepers`, `customers`, `places` | who stands where; seats, browsing, serving, cooking and washing places |
| `lamps` | light points of the lamps you see; all steady but the fires, which have `flicker: true`; `night: true` stays on when the shop is shut |
| `ceilingLamps` | light points with no picture: the ceiling is cut away |
| `closed`, `festive` | loose pieces to add; `closed.hide` gives the numbers of the rows to take away (the chairs that go up on the tables) |

## Which picture replaces which

| Today | New | Notes |
|---|---|---|
| `MainStreetShops/NmcMainStreet_chandlery_room.png` | `nmRoom_chandlery` | Same plan, but the counter stands 0.3 m further south, so that somebody fits behind it, and the west floor shelf now stands against the west wall. **The back store is now an open room** behind a 0.9 m wall, so the block `BackStoreWall` becomes a wall with a doorway |
| `MainStreetShops/NmcMainStreet_post_office_room.png` | `nmRoom_post_office` | Same plan. The ground point is now the middle of the **front**, as for every street block. The sorting room is open: `StaffWall` gets its doorway |
| `Buildings/NineMileCreek/NmcCommunityHall_cutaway.png` | `nmRoom_hall` | Same walls and doorways. The stoop outside the west door is not in the picture |
| `NmcBoatGearWholesaler_cutaway.png`, `NmcFishingGearWholesaler_cutaway.png` | `nmRoom_wholesale_boat`, `nmRoom_wholesale_fish` | Same walls. The racks are now loose pieces on their old blocks |
| `NmcFishPlant_cutaway.png` | **kept**; `nmRoom_plant_front` is laid over its south row, from 14 m west to 24 m east of the middle | The rest of the plant is unchanged |
| the props `NmcWholesalers` and `NmcMainStreetShops` stand in those rooms | the plan's rows | |
| nothing | the other 22 | new insides |

## Order of drawing

The bare room first, then what is walked over (rugs, mats), then every other row by `sortN`, north to south, with people among them by their feet. A wall piece
sorts on its wall. A piece on another piece is drawn right after it. The low inner walls are part of the bare room, so **somebody standing just north of a 0.9 m
wall is drawn over it**, not behind it. If that looks wrong, cut the walls' faces into their own strip; the plan has their places.

## What blocks walking

Rows with `blocks: true` (box = `at` and `footprint`), every wall outside its doorways, the stairs, and the street wall outside its doors. The checks walk the
game's own foot (round, 0.70 m, on a floor whose depth counts 0.64) to every place, with 1.0 m clear from door to counter, on these boxes. Look at:

- **The street doors of the ice cream shop and the chocolates are too narrow to walk through.** They are 1.0 m wide in the east wall, which runs up the screen, so
  only 0.64 m is left for a 0.70 m foot. The fronts are finished, so I did not change them: the gap in the wall's collider has to be 1.15 m or more there. The game's
  usual 1.4 m does it. The checks start just inside each street door, so they do not test the door itself.
- **The other street doors are 1.0 m wide or more** and lie across the screen, where that is enough.
- **The stair up** is a full flight. What is above is not drawn, so the stair has to stop the player at its foot or lead to a flat when one exists.

## Things I would move, and drew without moving

The plant's reception bench stays on its block, but faces into the room.

1. **The fishing gear wholesaler's `OilskinRack`** stands behind the two float bins, so nobody can walk up to it. Moving the bins 0.8 m south would free it.
2. **The boat gear wholesaler's `ShelfGondola`** stands under the display window, which leaves no room for a window stage there. The stage is short and to the west.
3. **The two buildings on one lot:** the fish market block and the boat gear wholesaler. Settled below.

## Settled by the director

1. **The shared lot:** the boat gear wholesaler stays where it is. The fish market block goes to **the east end of
   Water Street, just past the captain's flats: the middle of its front at (-109.7, 226), facing south** (dir 4), 12.6 x 12.4 m, so its box is x -116 to -103.4,
   y 226 to 238.4 in the record's metres. `structure.nmc_main_street_east_block` moves there from (-148.9, 232.16) with its front and its room (`nmRoom_east_block`).
   The records show no building, tree or prop on the spot. **Still to check in the scene:** that the ground is level and clear of the riverbank, and the walk from
   the lane to the door. Move the lot in `NineMileCreekGroundMasks` too. The small fish market on the wharf stays.
2. **The flats** are reached by the stair at the back, from the back lane.
3. **The chandlery's back store and the post office's sorting room** are open to walk into.
4. **The home furniture goes into the game first.**
5. **Goods stay part of their shelf's picture.** Shelves do not empty piece by piece.

## Stand-ins and gaps

- **The gym's equipment** is not in the hall's rows. Its boxes, from the shell's fittings and their footprints, are in the plan under `game`, and the checks keep
  the new pieces off them.
- **Staff microwaves** of the wholesalers and the plant are not in the rows; the game places them.
- **The east block's ground floor flat** is a bare room.
- **The restaurant's windows** were read off its picture, to about 0.1 m; its record has no list of them.
- **No keeper names, prices or words** are painted. The record names no keeper for the restaurant.

## Memory, as loaded (uncompressed)

| | MB |
|---|---|
| Main street: 14 rooms, and all the fittings they use | 7.2 (limit asked: 30) |
| Hall, two wholesalers, the plant's front | 2.5 |
| Ten sheds | 1.5 |
| Every fitting, each counted once | 3.0 |
| **All of it at once** | **12.1** |
| Pictures it replaces | 2.5 |
| **New on top of today** | **9.6** |

The biggest single room with its pieces is the fishing gear wholesaler, 1.1 MB. The home, appliance and tavern pictures are not in these numbers.

## Order of work, so each building is whole on its own

1. **The fittings' pictures,** and the home pieces the plans name.
2. **The bookshop and gift shop** (`west_block`): the first shell with two shops, a shared stair and a back door. It proves the plan format.
3. **The one-shop buildings:** pharmacy, wine, flowers, antiques, outfitter, gallery. One shell each, one door each.
4. **The post office and the chandlery:** swap the pictures and change the two blocks named above.
5. **The corner block and the east corner,** with a door across the corner and doors on the east side.
6. **The visitor centre** (three doors, floor at 0.45 m), **then the restaurant** (two doors, floor at 0.45 m, ground point 3.25 m before the front wall).
7. **The hall and the wholesalers,** then the plant's front row.
8. **The sheds,** in any order.
9. **Closing time, night lamps and midwinter,** for all of them together.

The fish market comes last, on its new lot at the east end of Water Street.

## Not checked

- How the rooms look under the game's light, at dusk and at night. The evening sheets are a flat tint.
- Whether the camera's framing shows a whole room from the door.
- Sorting with real figures, and the player with a friend behind in the narrow shops (flowers, antiques, the deli's front).
- The staff microwaves against the new rows.

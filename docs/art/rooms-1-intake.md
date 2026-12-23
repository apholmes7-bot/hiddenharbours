# St Peters rooms 1: what the game side needs

Sources: `docs/art/rigs/st-peters-rooms-1/` (rooms) and `docs/art/rigs/home-furniture-1/` (furniture). **None of this has been seen in the game.** It was
drawn and checked with Node: no Unity, no C#, no game test. Collisions, sorting, routes, light and frame rate are all still to be checked there.

## The plan files

`plan/<building>.plan.json`, one a building, in **the house metres `StPetersInteriors.cs` uses**: origin the floor's centre, +y toward the front door, +x to
your left as you come in. `review/axes.png` draws three of them back over their pictures from the files alone.

![The axes](rigs/st-peters-rooms-1/review/axes.png)

Each storey has: rooms, partitions, doorways, stair and stairwell with where one stands, furniture rows, and places (lamps, seats, beds, wash, cook, toilets).

- **A furniture row:** `key`, `colourway`, `x`, `y`, `z` (height it stands at, if not the floor), `faces` (on screen), `frame` (the cell of its sheet at the
  facing the house stands at), `blocks` (its rectangle, if it blocks walking). Beds give the side their `pillow` is on.
- **`appliance:`** is the appliance the game has already, front to `faces`. **`tavern:`** is a tavern piece the game has already.
- **`sets`** (the hall): the furniture that comes on top when it is `empty` or laid for a `supper`. **`festive`**: what comes on top in that season.
- **`litAtEight`:** the lamps lit at eight in the evening, by the `name` in the rows. Swap in the colourway `lit` and place the light.

## The pictures

One picture a storey, at the facing the building stands at once the village plan is in: **door south, Ginny's door east**. If a house still stands at its
old facing (the red saltbox, the farmhouse), move it first, or run `bake.cjs --all`. The room contract expects eight facings; these have one.

<!-- rooms -->
| picture | stands in for | size (px) | ground point (px from top left) | strips | KB |
|---|---|---|---|---:|---:|
| `Room_teachers_cape` | nothing | 228 x 216 | 114, 151 | 2 | 197 |
| `Room_teachers_cape_upper` | nothing | 228 x 159 | 114, 94 | 6 | 208 |
| `Room_nurses_ell` | nothing | 196 x 297 | 98, 162 | 7 | 278 |
| `Room_nurses_ell_upper` | nothing | 196 x 238 | 98, 163 | 6 | 248 |
| `Room_island_hall` | nothing | 428 x 277 | 214, 181 | 7 | 510 |
| `Room_school` | `Interior_school` | 208 x 222 | 104, 141 | 4 | 199 |
| `Room_white_gable` | `Interior_whiteGable` | 224 x 272 | 112, 182 | 5 | 291 |
| `Room_white_gable_upper` | `Interior_whiteGableUpper` | 224 x 286 | 112, 196 | 6 | 351 |
| `Room_red_saltbox` | `Interior_redSaltbox` | 228 x 248 | 114, 156 | 6 | 261 |
| `Room_cream_saltbox` | `Interior_creamSaltbox` | 224 x 272 | 112, 182 | 6 | 285 |
| `Room_cream_saltbox_upper` | `Interior_creamSaltboxUpper` | 224 x 286 | 112, 196 | 6 | 350 |
| `Room_harbour_gable` | `Interior_harbourGable` | 270 x 235 | 135, 163 | 3 | 260 |
| `Room_harbour_gable_upper` | `Interior_harbourGableUpper` | 270 x 183 | 135, 111 | 6 | 288 |
| `Room_sage_cottage` | `Interior_sageCottage` | 216 x 233 | 108, 147 | 4 | 222 |
| `Room_basil_house` | the white gable’s, `Interior_whiteGable` | 224 x 272 | 112, 182 | 5 | 290 |
| `Room_basil_house_upper` | the white gable’s, `Interior_whiteGableUpper` | 224 x 291 | 112, 201 | 6 | 350 |
| `Room_white_farmhouse` | `Interior_whiteFarmhouse` | 250 x 307 | 125, 202 | 8 | 405 |
| `Room_white_farmhouse_upper` | nothing: a new storey | 250 x 324 | 125, 219 | 6 | 453 |
| `Room_ginny_cottage` | `Interior_ginnyCottage` | 296 x 248 | 148, 171 | 5 | 379 |
| `Room_ginny_cottage_upper` | `Painted/GinnyCottage_Upstairs` | 296 x 219 | 148, 142 | 6 | 414 |
| `Room_general_store_flat_upper` | nothing | 260 x 309 | 130, 203 | 10 | 460 |
| `Room_post_office_loft_upper` | nothing | 228 x 271 | 114, 181 | 8 | 361 |
| `Room_boathouse` | nothing | 158 x 198 | 79, 127 | 0 | 122 |
| `Room_root_cellar` | nothing | 94 x 116 | 47, 83 | 0 | 43 |
| `Room_fuel_shed` | nothing | 108 x 108 | 54, 82 | 0 | 46 |
| `Room_net_loft` | nothing | 136 x 176 | 68, 116 | 0 | 94 |
| `Room_ice_house` | nothing | 206 x 257 | 103, 164 | 0 | 207 |
<!-- /rooms -->

The old sheets keep their names and GUIDs. Basil's house no longer shares the white gable's rooms.

## Order of drawing

1. The room picture, its ground point on the building's (upstairs: lifted by `storeyRise`, as today).
2. Rugs and mats. 3. What hangs on the walls.
4. Everything else by its near edge, people among it. A piece with a `z` comes just after what it stands on.
5. **The strips.** The room picture has the partitions in it. `Room_..._parts.png` has each partition and rail once more, alone, with its ground point and
   `sortsAt` (house y). Draw them in the same sort as the people, or somebody behind a partition stands in front of it.

## What blocks walking

The outer walls as today (0.30 m), every rectangle in `partitions`, `stair.treads`, `stairwell.hole`, and `blocks` on each row. The hall's opening of kind
`hatch` is closed by the counter.

**Doorways in a wall that runs north to south must be 1.09 m or more**, because the ground is squashed by 0.643 and the player's foot is 0.70 across. The
brief's 0.9 m would have shut him out of rooms on 14 floors. All are now 1.15 m or wider, and `checks/game-foot.cjs` walks that foot into every room.

## Where today's places move to

House metres. The player's bed and Ginny's keep their ends and move 0.1 m at most; her stair, doors, table and wardrobe stay.

<!-- places -->
| building | sleep: bed, where, pillow | cook: stand at | wash: stand at | toilet: sit at | seats |
|---|---|---|---|---|---:|
| the teacher’s cape | bedIronSingle 1.35, 2.3 east (up) | -1.35, -1.87 | sink -2.333, -1.88; shower -2.005, 2.3 (up); basin -2.52, 0.5 (up) | -1.38, -0.2 (up) | 5 |
| the nurse’s ell | bedIronSingle 2.3, 2.28 north (up); bedIronSingle 2.3, -0.45 north (up); bedWoodSingle -1.75, 2.72 east (up) | 2.45, 0.18; 0.1, -2.37 | bath 1.75, 2.17; basin 1.44, 1.95; sink 1.26, -2.36; washstand 1.15, 1.2 (up) | 2.42, 1.85 | 6 |
| the island hall | - | -4, -3.39 | sink -5, -3.36; basin -4.9, 0.06 | -6.02, -0.2; -6.02, 0.75 | 5 |
| the school | - | -2.06, -1.95 | basin 2.15, 2.94 | 2.6, 3.1 | 11 |
| the white gable | bedWoodDouble 2.1, 3.25 west (up); cot 0.1, 3.3 north (up); bedIronSingle -1.43, 3.5 west (up); bedIronSingle -2.72, 0.85 north (up) | -0.62, -3.11 | sink 1.436, -3.1; bath -2.4, -2.91; basin -2.45, -2.2 | -1.63, -2.72 | 12 |
| the red saltbox | bedWoodDouble 2.2, 3.36 west | 0, -3.26; 2.37, -2.2 | sink 1.462, -3.21; bath 2.42, 0.29; basin 1.22, -0.01 | 2.92, 0.75 | 6 |
| the cream saltbox | bedIronDouble 2.12, 3.28 west (up); bedWoodSingle -2.12, 3.45 east (up) | 0.6, -3.11; -2.32, 2.1 | sink 1.5, -3.1; bath 2.38, 2.91; basin 1.82, 2.79; washstand 1.02, -0.9 (up) | 2.82, 2.48 | 8 |
| the harbour gable | bunk 2.86, 2.7 west (up); bedIronSingle -1, 2.65 east (up) | 1.75, -2.24; -2.1, -1.75 | sink 2.753, -2.23; shower 3.45, 1.935; basin 3.14, 1.65 | 2.6, 2.78 | 12 |
| the sage cottage | bunk -2.05, -3.36 west | 0.42, -2.91 | sink 1.386, -2.9; shower -2.66, 2.145; basin -2.5, 3.04 | -1.6, 3.42 | 4 |
| Basil’s gambrel | bedWoodSingle 2.1, 3.45 west (up) | 0.35, -3.11; 2.32, 2.1 | sink 1.436, -3.1; shower -2.77, 2.865; basin -2.44, 2.4 | -1.85, 3.62 | 6 |
| the white farmhouse | bedWoodDouble 2.5, 4 west (up); bedIronSingle -1.4, 4.2 west (up); bedIronSingle -3.12, 1.5 north (up) | -2.62, -3.84 | sink -1.613, -3.82; bath -2.8, 3.64; basin -1.75, 2.6; washstand 0.6, 3.6 (up); washstand -2.8, -2.52 (up) | -3.2, 2.75 | 9 |
| aunt Ginny’s cottage | bedWoodSingle -2.35, 2.5 south (up); bedWoodDouble -2.33, -2.6 south (up) | 2.47, -3.88 | sink 2.46, -2.92; bath -2.24, -3.4; basin -1.29, -2.6; washstand 0.4, 3.5 (up) | -1.4, -3.95 | 7 |
| over the general store | bedIronDouble -2.65, 4 east (up) | 0.53, -2.3 (up) | sink 0.54, -1.25 (up); bath -2.95, 0.26 (up); basin -1.45, -0.08 (up) | -3.38, 0.8 (up) | 4 |
| over the post office | - | 1.59, -0.9 (up) | sink 1.9, 2.2 (up) | 2.9, 3.3 (up) | 3 |
<!-- /places -->

**New upstairs for the farmhouse**, which has one floor in the game today, and new floors over the store and the post office. **The red saltbox and the sage
cottage stay on one floor**, their bedroom behind a partition.

## Tests that will object

Read, not run: anything that names today's furniture keys, counts rooms or beds, expects eight facings a room, or fixes the bed places above.

## Memory

Uncompressed: rooms 7.4 MB, furniture 13.6 MB, together **21.0 MB** while old and new both stand, inside the 25 MB allowed. The old room sheets that then go
are 45 MB, so St Peters' insides end at about 42 MB against 66 MB today. Baking only the facings that are used would shrink the furniture further.

## What is still a stand-in

- **The four new sinks and stoves** (`sinkApron`, `sinkPump`, `stoveEnamel`, `stoveLittle`) are one still picture each. The game's running water and its cooking
  belong to `appliance:kitchenSink` and `appliance:cookStove`: give the new ones the same use, at the places the plan files list. They have the same footprints.
- **Over the general store and over the post office:** the shop rig draws no upper storey, so the roof line, the storey height and the two back windows are
  this kit's own. Check them against the shopfronts.
- **The sheds' wall heights** are this kit's own. The root cellar's room is only the stone-lined part inside its bank, 2.8 x 2.9 m.
- **Tavern pieces** (coat stand, wood box, writing desk, dart board) stand in a few rooms as they are.
- **No light, no fire, no smoke, no snow on a sill.** Glass is day-blue in every picture; at night the game must darken it.
- **The village plan's document names no children at the farmhouse.** The character list does (Danielle, Marc), so they have a room there.

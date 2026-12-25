# Homes that wait 1: what the game side needs

Source: `docs/art/rigs/homes-that-wait-1/`. The idea and the places: `docs/design/homes-that-wait.md`. Positions are world units: x metres east, y
screen-north (1 m of ground north is 0.6428 units), 32 px to the metre.

**Nothing here has been seen in the game.** It was drawn and checked outside the editor. Sorting, collisions, light, frame rate and the feel of the change
overnight are all still to be tried.

## The line for `docs/art/rigs/README.md`

> - **`homes-that-wait-1/`**: every house of St Peters, Nine Mile Creek, Cumberland and Rice Point asleep, on moving day, opened, lived in and grown; a shed of
>   the player's own in six stages; empty lots in three sizes. Driver `bake.cjs`, checks `checks.cjs`. Intake: `docs/art/homes-that-wait-1-intake.md`.

## The lists

| Where | What |
|---|---|
| `LISTS.md` | To read: size, pivot, ground line, door, smoke, lights, households and memory for every house, shed, lot and yard thing |
| `manifest.json` | All 2192 pictures with size and pivot, snow masks among them, the ten places, memory, the first version |
| `data/homes/<key>.json` | One house: footprint, door, smoke, and for each step the lamps, what blocks the way and the yard things with their places |
| `data/shed.json`, `data/lots.json`, `data/yard.json` | The same for the shed, the lots and the things in the yard |

In every `data` file `e` is metres to the right of the pivot, `n` metres away from the camera, `z` metres up. `at` is the same place in pixels from the top left
of the picture. `pivot.normalized` is the pair an importer wants, counted from the bottom left. The pivot is the ground at the middle of the house, as
in the house pictures the game has.

## The smallest first version

`sp_laneCape` at (-32, 21.5): agreed as the first house, with one household. Household `a` there is the rowers: oars by the
door, a boat on trestles. Summer and winter with yard things and snow masks: 48 pictures, 9.51 MB plain, 2.38 MB packed. All three households: 72 pictures, 19.46 and 4.86 MB.

1. Import `sprites/homes/sp_laneCape/`, and from `sprites/yard/` its cart, its household's things and the `longGrass` pieces with their winter twins. Point filter, 32 px per unit, no mip maps, pivots from the data.
2. Stand `boarded` at (-32, 21.5) with the long grass round it. Lay the footpath from `manifest.json`, `places.StPeters[0].footpath`.
3. A step counter for the house, saved. Everything seen follows from it and from the season: picture, night picture, light mask, snow mask, smoke, lights, blocks, yard things.
4. Change the step overnight.

## Swapping one step for the next

- All steps of one house share size, pivot, ground line, footprint and door. Change the picture and nothing jumps.
- `lamps` is empty for `boarded` and `moving`, and there is no night picture. **The house must then have no light of any kind:** no glow of the game's own at a window, no
  door lantern, no smoke.
- `opened` has exactly one lit window.
- `blocks` changes with the step. The house itself is always solid. `soft` things can be walked through.
- `yard` things are pictures of their own, sorted by their own pivots, so a player can walk round them. None stands in the way to the door.
- `enter` says when the door may open: never while `boarded`.

## Winter and snow

**Which picture.** Four pictures take the place of others while it is winter. They have the same size and pivot, so nothing jumps.

| The house's step | Spring, summer, fall | Winter |
|---|---|---|
| Asleep | `boarded` | `boarded_winter` |
| Moving day, opened | `moving`, `opened` | the same; better not to start a move in winter |
| Lived in and grown | `lived_a`, `grown_a` | `winter_a` for both |
| Long grass round it | `longGrass_a` | `longGrass_a_winter` |

The game's houses change their picture by season already (`VillageSeasonSprite`), four pictures in a row, one a season. The same row works here for each step.
The yard things a household has in winter are listed under `yard` of each `winter` step.

**The snow itself.** Every day picture has a grey picture beside it, `<name>_snow.png`, the same size to the pixel. It is in the form the game has today:

1. Copy it to `Assets/_Project/Art/Resources/HouseSnow/` **under the same name as the sprite's own texture.** The game finds it by that name.
2. Import it as the ones there are: numbers, not colour (no sRGB), point filter, no packing that changes a value.
3. The low six bits say at what cover the pixel turns white: 1 early, 63 late, 0 never. The top two are the tone.

Nothing more is needed. The sprite's material lays the snow on, as on every other house. If the mask is missing the house stands bare among white roofs.

**Where the snow comes from.** On every part of a house that the game already shows, the kit keeps the game's own snow. New parts, and the two new
homes, follow the same rule the game's masks were made by. Four things differ on purpose: a cold chimney is white, a warm one is bare, the way to the
door is swept where somebody lives, and nothing falls on a lit pane.

**The shed.** Every stage has its mask. For the inside, `room`, `near_<paint>` and `roof_<paint>` each have their own, and together they are the
finished shed's snow. None falls inside. `5_open_<paint>` has a swept ramp and step.

**The lots.** `<set>_<size>_winter.png` is the whole lot with dead grass. The grass pieces have a `_winter` twin at the same places.

**The ground is the game's own.** A footpath to a house that waits should stay under snow until `opened`.

## What must be hidden or changed outside these folders

Nothing below was touched. It is written down because the picture alone does not do it.

| Where | While a house waits |
|---|---|
| Cumberland house 1 | Hide `CmbYard_House_1`, `_1b` and their ground pictures |
| Cumberland house 5 | Hide `CmbYard_House_5`, `_5b` and their ground pictures |
| Cumberland house 7 | Hide `CmbYard_House_7` and its ground picture |
| Cumberland garages 1, 5, 7 | They stay, shut and unlit |
| Nine Mile Creek, Shore Lane, garden cape | Hide the clothes line, lawn chairs, potting bench, bike rack and birdbath. Beds, fence and shed may stay |
| Nine Mile Creek, creek houses 2 and 6 | Boats at their docks, if any, belong to nobody: hide them |
| Rice Point marsh cottage | Hide the clothes line |
| Rice Point cove house | Hide the skiff |
| All existing houses | Today's night picture and window lights off until `opened`; today's snow, mask and normal pictures belong to the old house picture and do not show the boards. The snow for each step is in this kit |
| St Peters | Two footpaths in the painted ground, twelve and eight metres. The lawns there are fixed places in `tools/ground-10/StPeters.json`; a new home gets one only once it is kept (`grown`), or none |
| The game's own `NmcProp_ForSaleSign` and `NmcProp_MovingBoxes` | Still good beside these. Do not stand a for-sale sign at a house that says "Empty" |

## The shed

- Pictures in `sprites/shed/<8m|12m>_<south|east>/`. Stages 0 to 3 are the same for all paints, 4 and 5 have the paint in the name.
- `room`, `near_<paint>` and `roof_<paint>` laid on each other are `5_done_<paint>` to the pixel. Fade the roof, then the near wall, when the player goes in.
- `5_open_<paint>` is the finished shed with the large doors standing open.
- `goods_1`, `goods_2`, `goods_3` stand beside the large door when nobody works there. Take them in when somebody does.
- The first stage is drawn on the lot. If the lot itself is standing there, leave stage 0 out.
- The floor is whole squares: `inside.squares` in `data/shed.json`, floor 0.3 m above the ground.

## The lots

- `<set>_<size>.png` is the whole lot in one picture, handy for a plan or a menu. In the game use `<set>_<size>_ground.png` for what lies flat, and stand the posts, the
  board, stones and grass from `standing`, so that a player can walk behind them.
- `way_<set>_<n|s|e|w>.png` is the way in, laid over the edge towards the road.
- Once a shed is on its way up, take the board away. The corner posts stay.

## Checks

`node checks.cjs` in the kit, about a minute. Each check was also shown spoiled work once (`node checks.cjs spoil`) and noticed it.

| Check | Over |
|---|---|
| Same picture size, pivot and ground in every step | 47 houses, 13 pictures each |
| The house stands on the same pixels, the door in the same place | the same |
| No half-clear pixel | 1267 pictures |
| Snow only on drawn pixels, never on a lit pane; a cold chimney white, a warm one bare; at least 95 % of the game's own snow kept on a house the game has | 47 houses, 13 pictures each |
| No lamp, night picture, smoke or lamp-coloured pixel in a boarded house, winter or summer, or on moving day; one lit window when opened | 47 houses |
| Room, near wall and roof make the finished shed exactly | 4 sheds, 3 paints |
| No more single dots or dark edge than the game's own bare house | 720 pictures |
| Nothing solid before a door that opens | 47 houses |
| The two new homes are clear of paths, water, trees and buildings | St Peters |
| Nothing over 4096 px, every picture in LFS | all |
| The same seed draws the same picture | 5 houses, a shed and the yard each time; all 47 houses were drawn a second time in full, with no picture different |

Without its boards and furniture, each house that stands today comes out the same as the picture the game has, with no pixel different.

## What is a stand-in

- **The scenes' path edges, grass tufts and evening light** come from the scene composer, not from the game's shaders.
- **No normal pictures and no paint masks.** Snow is here. Where the game's own house has a normal picture for low sunlight, these pictures have none yet and are lit flat.
- **The snow in scenes 7 and 8** is laid on by the scene composer at one depth. The drifts, the falling snow and the ground's own white are the game's.
- **Smoke is only a place** in the data. No smoke is drawn.
- **The doors do not swing.** Only the shed's large doors have an open picture.
- **Rooms.** The inside of the homes is not part of this. A house that opens needs its room, bare at first.

## Known faults

- At Cumberland and on the north bank of the creek some front doors face away from the camera (`door.seen` is false). There the boarded windows and the "Empty" board carry it.
- Three houses have no chimney (`nmc_creek3`, `nmc_creek4`, `nmc_estate6`), so no smoke tells that somebody is home.
- The wharf house at Rice Point keeps its boarded door on moving day, because the picture it starts from has it so.
- The lettering on the boards can be read at true size, not at phone width. The boards and the grass carry the meaning, not the word.

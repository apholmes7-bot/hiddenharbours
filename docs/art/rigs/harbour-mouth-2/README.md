# Harbour Mouth, pass 2

The region between St Peters and the city, 1900 x 438 m, its middle at (1330, 279) in the shared world. This folder follows `harbour-mouth-1`, which stays as it was. It is complete in itself. The game side begins with `docs/art/harbour-mouth-2-intake.md`; the plan in plain words is `docs/design/harbour-mouth-2.md`.

Look first: `review/02-region-west.png`, `review/03-region-east.png`, `review/04-sailing-times-and-places.png`.

| Where | What |
|---|---|
| `plan.json`, `growing.json`, `life.json` | the hand-over: every placed thing, every tree and plant, and who lives here. Written by `handover.cjs` |
| `ground/HarbourMouthSeabed_HeightTex_plan.png`, `..StillTex_plan.png` | height and still water: 3800 x 876, 16-bit grey, height = -13 + 25 x code / 65535, as in pass 1. The still sheet holds the brook now |
| `ground/HarbourMouthSplatA.png` to `F` | the 24 ground kinds, one a place, in the city's order |
| `ground/plan.json`, `seams.json`, `surface-rules.json` | every line and place, the edges with their table, the rules |
| `ground/walls.json` | the banks and the red cliff as running walls, one row an asset in the game's own form (`CliffWallDef`): brow, toe, drop and height of the foot every quarter metre |
| `ground/shore-pieces.json`, `stones.json` | the falls of stone at the foot, the steps, and the stones of `coast-11`, each with its place |
| `src/places.cjs` | the twenty places: what one does, when, what the game has, what is missing |
| `src/ways.cjs` | the six ways, the boats' speeds from the game's own numbers, the times |
| `sea/rig.cjs`, `sea/things.cjs` | what stands in the open water, drawn and placed: tide pole, weir, old ribs, perch, floats, finds, seals |
| `src/land.cjs`, `src/doors.cjs` | paths, the three lots, lamps, hay, the bus; every door with where one stands |
| `land/` | the bus, landing stage, hay cocks, lot boards and stakes |
| `rooms/` | the insides of the waiting room and four houses: plans, pictures, list |
| `terminal/`, `ferry/`, `day/`, `marks/` | the terminal, the two sisters, their hours, bell buoy and range marks, carried over from pass 1 |
| `src/lines.cjs` | the one source of every line; `src/neighbours.cjs` reads the neighbours' ground as the game has it today |

Build: `node ground/build.cjs`, `node ground/pieces.cjs`, `node rooms/bake.cjs`, `node handover.cjs`. Pictures: `node scenes/look.cjs seams|west|east|ledge|landing|bight|houses|night|lot` and `node scenes/journey.cjs`. The pictures the scripts read must be there: `git lfs pull`. The same files come out every time.

Check: `sh checks/all.sh`, and `sh checks/all.sh --prove`, which breaks each rule once on purpose. `checks/seams.cjs` measures the edges against the game's own ground and says when a neighbour has changed.

What has to change outside this folder stands in the intake page, section 3.

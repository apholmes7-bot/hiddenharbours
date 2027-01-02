# Harbour Mouth, pass 2

The region between St Peters and the city, 1900 x 438 m, its middle at (1330, 279) in the shared world. This folder follows `harbour-mouth-1`, which stays as it was. Steps 1 to 3 are here: the edges, the shores and what a player does on the water. The lots, the rooms, the night and the hand-over follow.

Look first: `review/01-seams.png`, `02-region-west.png`, `03-region-east.png`.

| Where | What |
|---|---|
| `ground/HarbourMouthSeabed_HeightTex_plan.png`, `..StillTex_plan.png` | height and still water: 3800 x 876, 16-bit grey, height = -13 + 25 x code / 65535, as in pass 1. The still sheet holds the brook now |
| `ground/HarbourMouthSplatA..F.png` | the 24 ground kinds, one a place, in the city's order |
| `ground/plan.json`, `seams.json`, `surface-rules.json` | every line and place, the edges with their table, the rules |
| `ground/walls.json` | the banks and the red cliff as running walls, one row an asset in the game's own form (`CliffWallDef`): brow, toe, drop and height of the foot every quarter metre |
| `ground/shore-pieces.json`, `stones.json` | the falls of stone at the foot, the steps, and the stones of `coast-11`, each with its place |
| `src/places.cjs` | the twenty places: what one does, when, what the game has, what is missing |
| `src/ways.cjs` | the six ways, the boats' speeds from the game's own numbers, the times |
| `sea/rig.cjs`, `sea/things.cjs` | what stands in the open water, drawn and placed: tide pole, weir, old ribs, perch, floats, finds, seals |
| `src/lines.cjs` | the one source of every line; `src/neighbours.cjs` reads the neighbours' ground as the game has it today |

Build: `node ground/build.cjs`, `node ground/pieces.cjs`, then `node scenes/look.cjs seams|west|east|before|cliff|brook|point`. The pictures the scripts read must be there: `git lfs pull`. The same files come out every time.

Check: `sh checks/all.sh`, and `sh checks/all.sh --prove`, which breaks each rule once on purpose. `checks/seams.cjs` measures the edges against the game's own ground and says when a neighbour has changed.

## Outside this folder, for the game side

- The city's 20 north cardinal buoys on HBM y 236, x -448 to 46, shut the mouth. They go when this region opens.
- The city's bed drops 1.3 m within 5 m north of the edge at x 42 to 56. It is under water; the city may want to ease it.
- The East Water lies 40 m over this region. Two ways out stand in `seams.json` under `east_water`. Neither touches the demo until this region goes in.
- St Peters' new shoreline (`release/shore-wake-tunes`) changes nothing at this edge.

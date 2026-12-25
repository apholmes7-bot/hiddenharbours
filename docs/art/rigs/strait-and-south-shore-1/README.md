# The strait, Bell Bank and Burnt Point Shore

Finished art and a plan for the crossing to New Scotland and for the dark shore in the south. Nothing here has been run in the game.
**Burnt Point Shore waits for a Mi'kmaw reader and does not go into the game before.** The water regions can.
In plain words: [`docs/design/strait-and-south-shore.md`](../../../design/strait-and-south-shore.md). For whoever puts it into the game: [`docs/art/strait-and-south-shore-1-intake.md`](../../strait-and-south-shore-1-intake.md).

**Look here first:** `review/`, twelve sheets for a phone, 01 to 12.

| Folder | What |
|---|---|
| `review/` | 01 the plan, 02 the 24 minutes, 03 the landing's plan, 04 marks, 05 light vessel and sleeping ship, 06 the crossing, 07 the landing, 08 the wall of trees, 09 the fog, 10 the edges, 11 the joins, 12 things at the landing |
| `scenes/` | seventeen scenes in the game's camera, and the landing in four seasons |
| `bake/` | every new piece for the game: day, normals, heights, seasons, night; `strait.json` says where each lies |
| `lists/` | positions, lamps, sounds, ferries and ships, the edges, memory, what is missing in code |
| `ground/` | `places.cjs` is the whole plan as data; `field.cjs` gives depth, bottom and fog at any point; `build.cjs` writes the soundings, `plan.json` and `seams.json` |
| `plan/` | the 24 minutes, both ways, by day, by night and in fog |
| `place/`, `pieces/` | what stands at the landing; the drawing of every piece |
| `checks/` | `plan.cjs` and `art.cjs`; with `--prove` each check is spoiled once on purpose to see that it notices |
| `lib/` | the drawing code of East Point, copied from its branch (`docs/art/rigs/east-point-1/lib`, commit f0ae1367), because that branch is not on main yet, and what was added for this place |
| `from-chart/` | the world chart's own sea floor and frame, copied from its branch (`docs/art/rigs/world-chart-1`, commit 61dab6c8), so that these regions meet every neighbour the chart has met. Only the two paths in `known.cjs` were changed |

To make it again, from this folder, with plain Node: `git lfs pull` for `docs/art/rigs` and `Assets/_Project/Data/Terrain`, then

| Step | Takes |
|---|---|
| `node ground/build.cjs`, then `node plan/timeline.cjs` | 20 seconds |
| `node bake.cjs`, then `node lists/build.cjs` | 40 seconds the first time, 15 after |
| `node scenes/scenes.cjs 1,2,3` or `all`; `node scenes/scenes.cjs year spring summer autumn winter`; `node review.cjs wall` | 5 to 25 seconds a scene, up to two minutes for the wide ones |
| `node chart.cjs`, then `node review.cjs` (a browser sets the words, nothing else) | one minute |
| `node checks/plan.cjs --prove`, `node checks/art.cjs --prove` | one minute |

The same seed draws the same picture: `node checks/art.cjs` draws everything again in fresh processes and compares every byte.

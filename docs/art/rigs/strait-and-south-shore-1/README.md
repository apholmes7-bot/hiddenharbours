# The strait, Bell Bank and Burnt Point Shore

Finished art and a plan for the crossing to New Scotland and for the dark shore in the south. Nothing here has been run in the game.
In plain words: [`docs/design/strait-and-south-shore.md`](../../../design/strait-and-south-shore.md).

Status: the plan stands and is checked; the art follows step by step.

| Folder | What |
|---|---|
| `ground/` | `places.cjs` is the whole plan as data; `field.cjs` gives depth, bottom and fog at any point; `build.cjs` writes the soundings, `plan.json` and `seams.json` |
| `plan/` | the 24 minutes, both ways, by day, by night and in fog: `timeline.cjs` writes `timeline.json` and `timeline.md` |
| `chart.cjs` | draws the three plan sheets in `review/` |
| `checks/` | `node checks/plan.cjs`, and with `--prove` each check is spoiled once on purpose to see that it notices |
| `lib/` | the drawing code of East Point, copied from its branch (`docs/art/rigs/east-point-1/lib`, commit f0ae1367), because that branch is not on main yet |
| `from-chart/` | the world chart's own sea floor and frame, copied from its branch (`docs/art/rigs/world-chart-1`, commit 61dab6c8), so that these regions meet every neighbour the chart has met. Only the two paths in `known.cjs` were changed |

To make it again, from this folder, with plain Node (no packages): `git lfs pull` for `docs/art/rigs` and `Assets/_Project/Data/Terrain`, then
`node ground/build.cjs`, `node plan/timeline.cjs`, `node chart.cjs` (this last one uses a browser to set the words), `node checks/plan.cjs --prove`.

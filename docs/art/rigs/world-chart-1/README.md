# world-chart-1

The whole world as one chart, a south shore to close it, and four far ports: **concept and plan**, drawn so that the director can choose.
Nothing here is a finished region and nothing is wired into the game. The words that go with it are in
[`docs/design/world-chart.md`](../../../design/world-chart.md); what a builder should know is in
[`docs/art/world-chart-1-intake.md`](../../world-chart-1-intake.md).

**Look first at `review/`**, in the order of the numbers. The sheets are made for a phone.

| Here | What it is |
|---|---|
| `world.cjs`, `marks.cjs`, `waters.cjs` | the world as data: rectangles, doors, boats; buoys, lights and the ways that pass them; the character of each water |
| `lib/land.cjs`, `lib/bed.cjs` | the coasts, and one sea floor for the whole world, bent to the edges of the regions that already have heights |
| `chart.cjs` | draws `chart/world-chart.png` (the paper chart), `chart/world-plan.png` (the plain one) and review sheets 1 and 2 |
| `floor.cjs` | writes `ground/<ID>.png`: planned heights of each new region, sixteen bits, half a dot to the metre, -200 to 12 m |
| `tables.cjs` | writes the tables of the design page from the same data |
| `checks/world.cjs` | what can be proved without a game; `--prove` breaks each rule once to see that it notices |

Everything is Node alone: `node chart.cjs`, `node floor.cjs`, `node tables.cjs`, `node checks/world.cjs --prove`. Same seed, same picture.
It reads, and never writes, the height pictures of the standing regions and the kits beside this folder, so run `git lfs pull` for them first.

# world-chart-1

The whole world as one chart, a south shore to close it, four far ports, and room for two new cities: **concept and plan**, drawn so that the director can choose.
Nothing here is a finished region and nothing is wired into the game. The words that go with it are in
[`docs/design/world-chart.md`](../../../design/world-chart.md); what a builder should know is in
[`docs/art/world-chart-1-intake.md`](../../world-chart-1-intake.md).

**Look first at `review/`**, in the order of the numbers. The sheets are made for a phone.

| Here | What it is |
|---|---|
| `world.cjs`, `marks.cjs`, `waters.cjs` | the world as data: rectangles, doors, boats; buoys, lights and the ways that pass them; the character of each water |
| `lib/land.cjs`, `lib/bed.cjs` | the coasts, and one sea floor for the whole world, bent to the edges of the regions that already have heights |
| `chart.cjs` | draws `chart/world-chart.png` (the paper chart), `chart/world-plan.png` (the plain one) and review sheets 1 and 2 |
| `floor.cjs` | writes `ground/<ID>.png`: planned heights of each new region, sixteen bits, half a dot to the metre, -200 to 20 m |
| `between.cjs` | one picture for every water between the places (`waters/`) and for the other edges (`edges/`) |
| `cove.cjs` | Burnt Point Shore, the south shore the director chose: by day, in fog, at night, the bog behind it, and one cove in four seasons (`south/`) |
| `south.cjs` | the two south shores that were not chosen, kept for the record (`south/not-chosen/`) |
| `ports/outport.cjs`, `sands.cjs`, `tides.cjs`, `river.cjs` | the four far ports, Hollett's Harbour, Martin Islands, Port Harding and Port St. Aubin (the files keep their working names): each file holds its houses, its boat, its ground, its plan, its scenes and its words; pictures in the folder of the same name |
| `cargo.cjs`, `lib/roads.cjs`, `rounds.cjs` | the cargo roads: ships, berths, goods, anchorages and four rounds that tie three big cities together, as data; the sums; review sheet 12 |
| `air.cjs`, `lib/skies.cjs`, `airmap.cjs` | a proposal for flying: where three airports and a few short strips could lie, as data; the sums; `chart/world-by-air.png`, the plan with the minutes by air beside the minutes by sea |
| `marinas.cjs`, `lib/cruise.cjs`, `marinatables.cjs`, `marinamap.cjs` | a proposal for people in their own boats: marinas, guest moorings, anchorages for large yachts and four rounds of a season, as data; the sums; the tables; `chart/world-of-marinas.png` |
| `lib/others.cjs`, `lib/water.cjs` | the ground every artist has drawn so far, laid together as one height picture (`chart/world-heights.png`, 4 m to a dot) with the water in every berth (`lib/soundings.json`); depth, shelter, room to swing and the shortest way with enough water. `lib/others.cjs` reads the other artists' branches, so it needs them fetched; nothing else does |
| `ports/page.cjs`, `sheets.cjs` | lay the pictures out as review sheets 3 to 11 |
| `lib/stage.cjs` | paints one window of ground in the game's camera and stands the pieces on it; the only place where light, fog, rain or snow is added |
| `lib/pieces.cjs`, `lib/hull.cjs`, `lib/wild.cjs`, `lib/leaf.cjs`, `lib/plan.cjs` | houses and small things; boats; trees, plants and animals; a sheet of pictures; a port's plan |
| `tables.cjs` | writes the tables of the design page from the same data |
| `checks/world.cjs` | what can be proved without a game; `--prove` breaks each rule once to see that it notices |
| `checks/cargo.cjs` | the cargo roads: water under every hull, room to swing and to pass, fuel, something in the hold on every stretch, three cities that feed each other, and a reason for every small port; `--prove` as above |
| `checks/air.cjs` | the runways: true size, dry at the highest tide with clear ground round them, off every river, no ground taken from a place, none at St Peters, and every flight shorter than the voyage; `--prove` as above |
| `checks/marinas.cjs` | the marinas: one answer for every region, the water in every berth, room at every buoy and anchor, a way in and out, and four rounds in daylight; `--prove` as above; name a part (`data`, `ways`, `map`) to run only that |
| `checks/race.cjs` | the tide race in Fraser's Passage guards Cobb's Flats: there is no deeper way round it |
| `checks/pictures.cjs` | every piece is see-through or solid, every stored scene is what the code draws today, and the review sheets are in order; name a part (`cove`, `outport`, `sands`, `tides`, `river`, `waters`, `review`) to run only that |

**The pieces carry no light and no shadow.** The mood pictures add them, and say so on the sheet. Every piece is a concept: the artist who builds a
port draws it again, properly, from here.

Everything is Node alone: `node chart.cjs`, `node floor.cjs`, `node between.cjs`, `node cove.cjs`, `node south.cjs`,
`node ports/outport.cjs` (and the other three), `node sheets.cjs`, `node rounds.cjs`, `node airmap.cjs`, `node marinamap.cjs`, `node tables.cjs`, `node checks/world.cjs --prove`,
`node checks/cargo.cjs --prove`, `node checks/air.cjs --prove`, `node checks/marinas.cjs --prove`, `node checks/race.cjs`, `node checks/pictures.cjs`. Same seed, same picture.
It reads, and never writes, the height pictures of the standing regions and the kits beside this folder, so run `git lfs pull` for them first.

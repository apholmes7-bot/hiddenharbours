# Harbour Mouth 1

The water between the home islands and the city: its ground, its marks, the car ferry finished, her sister, and the terminal kit for both ends of her trip. Art and plan only. **No game test has been run on any of this**: it was drawn and measured in plain Node, with no editor and no GPU.

`docs/design/harbour-mouth.md` is the plan in plain words. `docs/art/harbour-mouth-1-intake.md` tells the game side what to do with the files.

![The terminal, west half](proofs/mini-terminal-west-day.png)

## What is here

| Folder | What |
|---|---|
| `src/` | `lines.cjs`, every line of the region; `terminal.cjs`, the terminal's plan; `marks.cjs`; and the picture makers |
| `ground/` | height, still water, six splat sheets, `plan.json`, `surface-rules.json`, `seams.json`. `build.cjs` writes them all |
| `ferry/` | one rig for both sisters, a walk for each, `loads.json`, `lamps.json`, `plates.json` |
| `terminal/` | `terminal-kit.json` (the numbers both shores use), `rig.cjs` (the pieces), `yard.cjs` (the painted ground) |
| `marks/` | the bell buoy and the two range marks |
| `day/` | `ferryDay.cjs`, `hours.json` (every clock time) and the day as one page |
| `scenes/` | what draws the chart, the region, the mini regions and the sheets |
| `keyscenes/` | five key scenes: a map each, and `rows.tsv` |
| `checks/` | plain Node; `--prove` breaks each subject and shows the check catch it |
| `proofs/` | the pictures |

The ferry's rig is made from `new-hulls-cargo-kit/hull-rigs/islandFerryIsoRig.js` at commit `962ff14cdcc8e05bfbdb4819b83d8566e331ae6b`.

## Pictures to look at first

- `proofs/region-west.png`, `region-east.png`: the whole region at one tenth. `proofs/chart.png`: the chart.
- `proofs/mini-*.png`: places at full size, by day and at dusk. The two terminal halves join.
- `proofs/ferry-headings-1.png`, `-2`, `ferry-states.png`, `ferry-paints.png`.
- `proofs/sisters-*.png`: the two ships from the same four headings, by day, by night and in black. `proofs/mini-sisters-day.png`, `-dusk`: they pass at sea.
- `proofs/terminal-pieces.png`, `terminal-water.png`, `span-nine-tides.png`, `far-shore.png`, `marks.png`.
- `proofs/look-first-*.png`: what was there before.

## Making it again

```
node ground/build.cjs
node terminal/numbers.cjs
node ferry/build.cjs
node checks/hull-walk.mjs --write
node scenes/chart.cjs
node scenes/region.cjs west        (and east)
node scenes/minis.cjs <name>       (scenes/minis.cjs list)
node scenes/sheets.cjs ferry       (ferry-more, pieces, tides, marks, far-shore,
                                    sisters-day, sisters-night, sisters-shapes)
node scenes/keyscenes.cjs
node day/page.cjs
sh checks/all.sh --city <main-port-city-kit at b8e84ec6>
```

`HBM_CACHE=<folder>` keeps grown trees between runs; the picture is the same without it. The ground and the cliff stand behind a switch: `HBM_GROUND=<folder of tiles>` and `HBM_COAST=next` put `ground-10` and `coast-11` in today's place.

## The checks

| File | What it holds |
|---|---|
| `region.cjs` | seams, no overlap, depth and width of both ways, the ledge, the marks, the range line |
| `ferry.cjs` | her decks, lanes, ramps, doors and ids are the delivered ferry's; rails, lamps, loads, triangles. The sister: same hull, own shape, blank plates. `--today <rig>` shows the starred ones fail on her as delivered |
| `hull-layout-check.mjs` | her own 34 layout checks, copied, on both ships |
| `terminal.cjs` | the span at nine tides, the longest lorry, the walker, the lamps, clean pictures |
| `day.cjs` | same input same output, no jumps, which ship it is, the hours table, never through a pier, the bed, a buoy or a ship |
| `pictures.cjs` | the ground's tones, memory, two bakes |

## The two sisters

Same hull, decks, lanes, ramps, doors, berth. What tells them apart, the strongest first:

| | First ship, `island_ferry` | Second ship, `island_ferry_2` |
|---|---|---|
| Shape | two tall round funnels, one pole mast, raft drums | two short square funnels under a broad wing, a four-legged mast, an orange lifeboat hung out each side, striped awnings to port, a lookout box on each wheelhouse |
| Paint | black hull, red line and funnels | pale hull, dark slate band, ochre funnels |
| By night | one even row of eight windows | long, short, long, short, long, over a row of small round lights |
| Age | older, `kept` | newer, `light` |

One company: the same white band and diamond on both. Name plates are blank; `ferry/plates.json` has their size, places and three pairs of names to choose from.

## The livery

One white band and one diamond in the funnel's own paint, on both funnels and on the terminal's boards. No name, no letters.

## What still reads wrong

- **The berth is drawn 2.6 m lower than it lies.** The quay's ground at +3.4 is drawn flat, so all that floats beside it sits lower in the picture. See the intake.
- **From dead ahead only the lifeboats tell the sisters apart** in outline. Paint and lights do the rest.
- **The second ship's lounge has the first ship's windows on the inside.** Only the outside was changed.
- **Her awnings and lifeboats carry no snow** in winter.
- **Both name plates are blank.**
- **The booth shows its back,** with its door, a lamp and a striped awning. Its ticket window looks north, on the entry lane.
- **The bus is a crew van.** No kit has a bus.
- **On the far shore the fender wall stands in front of her** and hides part of her side.
- **Snow on the shore houses is a stand-in** laid over their pictures. The yard's cars carry none.
- **The hay is a tint on the grass tile,** not a crop that stands up.
- **The lobster boats are cut on a straight line at the water:** their rigs give pictures, not faces.
- **The deep water is quiet to the point of flat.** The game's own water is meant to lie here.

Not made: a fog day, a day too rough to sail, rooms for the waiting room and the houses.

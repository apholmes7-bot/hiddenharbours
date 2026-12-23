# Harbour Mouth 1

The water between the home islands and the city: its ground, its marks, the car ferry finished, and the terminal kit for both ends of her trip. Art and plan only. **No game test has been run on any of this**: it was drawn and measured in plain Node, with no editor and no GPU.

`docs/design/harbour-mouth.md` is the plan in plain words. `docs/art/harbour-mouth-1-intake.md` tells the game side what to do with the files.

![The terminal, west half](proofs/mini-terminal-west-day.png)

## What is here

| Folder | What |
|---|---|
| `src/` | `lines.cjs`, every line of the region; `terminal.cjs`, the terminal's plan; `marks.cjs`; and the picture makers |
| `ground/` | height, still water, six splat sheets, `plan.json`, `surface-rules.json`, `seams.json`. `build.cjs` writes them all |
| `ferry/` | our own copy of the ferry's rig, her walk, `loads.json`, `lamps.json` |
| `terminal/` | `terminal-kit.json` (the numbers both shores use), `rig.cjs` (the pieces), `yard.cjs` (the painted ground) |
| `marks/` | the bell buoy and the two range marks |
| `day/` | `ferryDay.cjs` and her day as one page |
| `scenes/` | what draws the chart, the region, the mini regions and the sheets |
| `keyscenes/` | five key scenes: a map each, and `rows.tsv` |
| `checks/` | plain Node; `--prove` breaks each subject and shows the check catch it |
| `proofs/` | the pictures |

The ferry's rig is made from `new-hulls-cargo-kit/hull-rigs/islandFerryIsoRig.js` at commit `962ff14cdcc8e05bfbdb4819b83d8566e331ae6b`.

## Pictures to look at first

- `proofs/region-west.png`, `region-east.png`: the whole region at one tenth. `proofs/chart.png`: the chart.
- `proofs/mini-*.png`: places at full size, by day and at dusk. The two terminal halves join.
- `proofs/ferry-headings-1.png`, `-2`, `ferry-states.png`, `ferry-paints.png`.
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
node scenes/sheets.cjs ferry       (ferry-more, pieces, tides, marks, far-shore)
node scenes/keyscenes.cjs
node day/page.cjs
sh checks/all.sh --city <main-port-city-kit at b8e84ec6>
```

`HBM_CACHE=<folder>` keeps grown trees between runs; the picture is the same without it. The ground and the cliff stand behind a switch: `HBM_GROUND=<folder of tiles>` and `HBM_COAST=next` put `ground-10` and `coast-11` in today's place.

## The checks

| File | What it holds |
|---|---|
| `region.cjs` | seams, no overlap, depth and width of both ways, the ledge, the marks, the range line |
| `ferry.cjs` | her decks, lanes, ramps, doors and ids are the delivered ferry's; rails, lamps, loads, triangles. `--today <rig>` shows the starred ones fail on her as delivered |
| `hull-layout-check.mjs` | her own 34 layout checks, copied |
| `terminal.cjs` | the span at nine tides, the longest lorry, the walker, the lamps, clean pictures |
| `day.cjs` | same input same output, no jumps, never through a pier, the bed, a buoy or a ship |
| `pictures.cjs` | the ground's tones, memory, two bakes |

## The livery

One white band and one diamond in the funnel's own paint, on both funnels and on the terminal's boards. No name, no letters.

## What still reads wrong

- **The berth is drawn 2.6 m lower than it lies.** The quay's ground at +3.4 is drawn flat, so all that floats beside it sits lower in the picture. See the intake.
- **The waiting room's doors are in its end walls,** which this camera never shows. Canopies mark them.
- **The booth shows its back.** Its window looks north, on the entry lane.
- **The bus is a crew van.** No kit has a bus.
- **On the far shore the fender wall stands in front of her** and hides part of her side.
- **Snow on the shore houses is a stand-in** laid over their pictures. The yard's cars carry none.
- **The hay is a tint on the grass tile** with ruled swaths, a little too even.
- **The lobster boats are cut on a straight line at the water:** their rigs give pictures, not faces.
- **The red cliff is low:** the plateau there is 3.5 to 5 m, which draws as a wall of about 2.5 m.
- **The deep water is quiet to the point of flat.** The game's own water is meant to lie here.

Not made: a fog day, a day too rough to sail, rooms for the waiting room and the houses.

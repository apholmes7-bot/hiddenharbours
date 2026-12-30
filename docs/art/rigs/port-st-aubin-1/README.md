# Port St. Aubin, pass 1

A whole region: an old French river town that builds wooden ships and loads timber, as plan and art. Source, pictures, lists and checks.
**The game has not been run with any of it.** What the place is: `docs/design/port-st-aubin.md`. How it goes in: `docs/art/port-st-aubin-1-intake.md`.

Look first at `review/`, twelve numbered sheets made to be read on a phone.

Run from this folder. Node 18 or later; nothing to install for the pictures, the lists and the checks. Only `chart.cjs` and `review.cjs` need more, a browser that runs without a window (`lib/sheet.cjs`), to set the words on the sheets. The rigs this reads (trees, plants, people, boats, ground) are the repository's own; pictures among them are LFS files, so run `git lfs pull` for `docs/art/rigs/**` and `Assets/_Project/Art/Terrain/CliffPx/**` first.

```
node ground/build.cjs            heights, still water, six splats, plan.json, seams.json        20 s
node ground/cliffs.cjs           the lines of the low cliffs, read from the heights             11 s
node bake.cjs                    every new picture and bake/port-st-aubin.json                  20 s
node lists/build.cjs             placements, green, lamps, people, sounds, calendar, memory      3 s   after the bake
node checks/ground.cjs --prove   the plan, read back; each check is also shown to fail when its subject is spoilt
node checks/art.cjs --prove      the pictures and lists, likewise; then the bake, the ground and the lists are made again and compared, byte for byte
node chart.cjs                   the two maps, sheets 1 and 2
node scenes/scenes.cjs all       the ten key scenes, 800 x 448, 5 to 15 s each (longer the first time: the kits' pieces are drawn and kept)
node scenes/aerial.cjs OUT x0 x1 y0 y1 [shrink] [hour] [season] [t] [weather]     any stretch, made smaller
node scenes/aerial.cjs lib/cache/town.png -160 240 22 150 8 day summer 10.4 day   sheet 7 (some minutes)
node scenes/aerial.cjs lib/cache/seam-summer.png 440 480 -270 130 8 day summer 10.4 day    sheet 12; likewise autumn, and  winter winter
node review.cjs --year N         one panel of sheet 7, N from 0 to 5
node review.cjs [3 to 12]        the review sheets, once those are drawn. Sheet 11 takes East Point from its own folder beside this one, or from PSA_EAST, and home and the other far ports from the world chart's folder, or from PSA_CHART; without them they are left out
```

| Folder | What it is |
|---|---|
| `ground/` | `places.cjs` is the plan as data: coast, channel, quays, streets, lots, berths, depths, ice, doors, scenes. `field.cjs` gives the height at a point, `kinds.cjs` what the ground is made of, `neighbours.json` the bed Timber Bay is planned to have. The rest is written by `build.cjs`, and `cliffs.json` by `cliffs.cjs` |
| `buildings/` | 51 pictures for the 63 buildings, and one more for the sugar cabin when it is shut: a farmhouse, a barn or a hill house may stand two to four times |
| `pieces/` | `quay`, `stone`, `yard`, `river`, `boats`, `ice`, `town`, `farm`, `sugar`, `ways`: the loose pieces. Drawn but not placed: see the intake |
| `place/` | where things, trees, lamps, people, vehicles, birds, boats, floats and sounds are, and when. `calendar.cjs` says when the river is open, frozen, or at its sugar |
| `lib/` | `painter.cjs` and `town.cjs` paint walls and roofs, `solid.cjs` draws small true solids; both keep a normal and a height for every pixel. `paving.cjs` lays setts and flags. `cast_a`, `cast_b`, `life2` dress the game's own character rig, and take the vehicles and birds from their kits. `hulls`, `wharf`, `groundKit`, `faces` read the repository's kits and change nothing in them. `life2`, `hulls`, `wharf`, `groundKit`, `house`, `png`, `sea`, `show` and `solid` began in the folder of East Point; when both are in, keep one copy of whatever is still the same. `stage.cjs` puts a scene together. `cache/` is not committed |
| `scenes/` | the world put together, the ten scenes; `seen.json` says how much of each figure shows in them |
| `bake/` | the delivery: the pictures and one file that says where everything is on them |
| `lists/` | the delivery: where it all goes, and when |
| `checks/` | the checks of the plan and of the pictures and lists |

## How the pictures are made

32 px a metre. Depth is drawn at 0.643, height at 0.766. Light from the upper left, in flat steps. A pixel is there or it is not. No light, no shade cast on anything else, no outline.
Everything is seeded by name: the same pictures every time.

A **normal** is in view space: x right, y up, z to the camera, `(n x .5 + .5) x 255`; empty is 128, 128, 255. A **height** is `R x 256 + G`, millimetres above -10 m, counted from the ground at the piece's own pivot.

To add a building: copy the shape of a file in `buildings/`, give it a lot in `ground/places.cjs`; build, cliffs, bake, lists, checks. To move a thing: change its numbers in `place/`, then `lists/build.cjs` and the checks.

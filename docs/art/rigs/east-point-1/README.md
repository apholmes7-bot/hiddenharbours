# East Point, pass 1

A whole region: the commercial fishing port on the east side of the home bay, as plan and art. Source, pictures, lists and checks.
**The game has not been run with any of it.** What the place is: `docs/design/east-point.md`. How it goes in: `docs/art/east-point-1-intake.md`.

Look first at `review/`, twelve numbered sheets made to be read on a phone.

Run from this folder. Node 18 or later; nothing to install for the pictures, the lists and the checks. Only `chart.cjs`, `review.cjs` and `cargo-pier/pictures.cjs` need a browser, to set the words on the sheets; if it is missing they say what to install.

```
node ground/build.cjs            heights, still water, six splats, plan.json, seams.json        20 s
node ground/winter.cjs           where feet and wheels keep the ground bare in winter             60 s
node ground/cliffs.cjs           the lines of the low cliffs, read from the heights              8 s
node bake.cjs                    every new picture and bake/east-point.json                     10 s
node kits.cjs                    the reused pieces as pictures, and bake/kits.json                15 s (1 s when they are kept)
node lists/build.cjs             placements, lamps, people, sounds, memory                       1 s
node checks/ground.cjs --prove   the plan, read back; each check is also shown to fail when its subject is spoilt
node checks/art.cjs --prove      the pictures and lists, likewise; then everything is drawn again and compared, byte for byte   10 min
node checks/art.cjs --quick --no-pier     the same of the port with the cargo pier left out
node checks/pier.cjs --prove     the cargo pier against the ground, the houses and the ships' lane
node chart.cjs                   the map
node scenes/scenes.cjs all       the ten key scenes, 800 x 448, about 7 s each (longer the first time: the kits' pieces are drawn and kept)
node scenes/aerial.cjs OUT x0 x1 y0 y1 [shrink] [hour] [season] [t] [weather] [ship]     any stretch, made smaller
node scenes/aerial.cjs lib/cache/harbour.png -264 236 -184 161 10                 sheet 3 (15 minutes)
node scenes/aerial.cjs lib/cache/winter.png -120 200 -60 50 5 day winter 11 day   sheet 3, winter
node scenes/aerial.cjs lib/cache/gap.png -335 -175 -45 45 2                       sheet 4, both heads
node review.cjs --day N          one panel of sheet 12, N from 0 to 7
node review.cjs [2 to 12]        the review sheets, once those are drawn
node cargo-pier/pictures.cjs     the cargo pier's plan and its picture, a minute
```

| Folder | What it is |
|---|---|
| `ground/` | `places.cjs` is the plan as data: coast, quays, roads, lots, berths, depths, doors, scenes. `field.cjs` gives the height at a point, `kinds.cjs` what the ground is made of. `neighbour_StraitWest_south_edge.png` is the strait's own bed along our wall, cut out of its plan. The rest is written: the trodden picture by `winter.cjs`, `cliffs.json` by `cliffs.cjs`, all else by `build.cjs`. Run all three after a change; the checks say so when one of them is old |
| `buildings/` | 49 pieces: the 46 buildings, the ice chute, the covered belt and the fuel pumps |
| `pieces/` | `breakwater`, `quays`, `wharf`, `goods`, `yard`, `shore`, `yards`, `pier`: 238 loose pieces. Drawn but not yet placed: `cradle_empty`, `timber_leaning`, `bw_parapet_45`, `bw_parapet_135` |
| `place/` | where things, lamps, people, boats, floats and sounds are, and when. `pier.cjs` has all of the cargo pier's, and the days its ships come |
| `lib/` | `painter.cjs` paints walls and roofs, `solid.cjs` draws small true solids, both keep a normal and a height for every pixel. `hulls`, `wharf`, `life2`, `groundKit`, `faces` read the repository's own kits and change nothing in them. `stage.cjs` puts a scene together. `cache/` is not committed |
| `scenes/` | the world put together, the ten scenes |
| `bake/` | the delivery: 316 new pictures and `east-point.json`, which says where everything is; `kits/` and `kits.json`, the same for 203 reused pieces |
| `lists/` | the delivery: where it all goes |
| `checks/` | 28 checks of the plan, 49 of the pictures and lists, 14 of the cargo pier |
| `cargo-pier/` | two sheets that show the cargo pier: its plan and its picture |

## How the pictures are made

32 px a metre. Depth is drawn at 0.643, height at 0.766. Light from the upper left, in flat steps. A pixel is there or it is not. No light, no shade cast on anything else, no outline.
Everything is seeded by name: the same pictures every time.

A **normal** is in view space: x right, y up, z to the camera, `(n x .5 + .5) x 255`; empty is 128, 128, 255. A **height** is one channel of sixteen bits: 0 is empty, any other code is millimetres above -10 m, counted from the ground at the piece's own pivot.

To add a building: copy the shape of a file in `buildings/`, give it a lot in `ground/places.cjs` and a line in `LOTS` in `scenes/world.cjs`; the three of `ground/`, bake, lists, checks. To move a thing: change its numbers in `place/`, then `lists/build.cjs` and the checks.

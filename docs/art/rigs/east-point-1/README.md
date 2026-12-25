# East Point, pass 1

A whole region: the commercial fishing port on the east side of the home bay, as plan and art. Source, pictures, lists and checks.
**The game has not been run with any of it.** What the place is: `docs/design/east-point.md`. How it goes in: `docs/art/east-point-1-intake.md`.

Look first at `review/`, twelve numbered sheets made to be read on a phone.

Run from this folder (Node 18 or later, nothing to install; a browser is used for the words on the sheets and for nothing else):

```
node ground/build.cjs            heights, still water, six splats, plan.json, seams.json        20 s
node ground/cliffs.cjs           the lines of the low cliffs, read from the heights              8 s
node bake.cjs                    every new picture and bake/east-point.json                     10 s
node lists/build.cjs             placements, lamps, people, sounds, memory                       1 s
node checks/ground.cjs --prove   the plan, read back; each check is also shown to fail when its subject is spoilt
node checks/art.cjs --prove      the pictures and lists, likewise; then everything is drawn again and compared, byte for byte
node chart.cjs                   the map
node scenes/scenes.cjs all       the ten key scenes, 800 x 448, about 7 s each (longer the first time: the kits' pieces are drawn and kept)
node scenes/aerial.cjs OUT x0 x1 y0 y1 [shrink] [hour] [season] [t] [weather]     any stretch, made smaller
node review.cjs [2 to 12]        the review sheets
```

| Folder | What it is |
|---|---|
| `ground/` | `places.cjs` is the plan as data: coast, quays, roads, lots, berths, depths, doors, scenes. `field.cjs` gives the height at a point, `kinds.cjs` what the ground is made of. The rest is written by `build.cjs` |
| `buildings/` | 49 painters, one place or one row a file |
| `pieces/` | `breakwater`, `quays`, `wharf`, `yard`, `shore`, `yards`: 183 loose pieces |
| `place/` | where things, lamps, people, boats and sounds are, and when |
| `lib/` | `painter.cjs` paints walls and roofs, `solid.cjs` draws small true solids, both keep a normal and a height for every pixel. `hulls`, `wharf`, `life2`, `groundKit`, `faces` read the repository's own kits and change nothing in them. `stage.cjs` puts a scene together. `cache/` is not committed |
| `scenes/` | the world put together, the ten scenes |
| `bake/` | the delivery: 308 pictures and one file that says where everything is |
| `lists/` | the delivery: where it all goes |
| `checks/` | 18 checks of the plan, 22 of the art |

## How the pictures are made

32 px a metre. Depth is drawn at 0.643, height at 0.766. Light from the upper left, in flat steps. A pixel is there or it is not. No light, no shade cast on anything else, no outline.
Everything is seeded by name: the same pictures every time.

A **normal** is in view space: x right, y up, z to the camera, `(n x .5 + .5) x 255`; empty is 128, 128, 255. A **height** is `R x 256 + G`, millimetres above -10 m, counted from the ground at the piece's own pivot.

To add a building: copy the shape of a file in `buildings/`, give it a lot in `ground/places.cjs` and a line in `LOTS` in `scenes/world.cjs`; build, bake, lists, checks. To move a thing: change its numbers in `place/`, then `lists/build.cjs` and the checks.

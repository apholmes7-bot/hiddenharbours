# Martin Islands, pass 1

A whole region: three green hills on a ring of sand, the nearest far port, as plan and art. Source, pictures, lists and checks.
**The game has not been run with any of it.** What the place is: `docs/design/martin-islands.md`. How it goes in: `docs/art/martin-islands-1-intake.md`.

Look first at `review/`, twelve numbered sheets made to be read on a phone.

Run from this folder. Node 18 or later; nothing to install for the pictures, the lists and the checks. Only `chart.cjs` and `review.cjs` need one more package and a browser, to set the words on the sheets; they say which when it is missing. The kits' pictures must be there, not their pointers: `git lfs pull` first.

```
node ground/cliffs.cjs           the lines of the cliffs and banks, worked out from the plan
node ground/build.cjs            heights, still water, the bar's three places, six splats, plan.json, seams.json    1 min
node bake.cjs                    every new picture and bake/martin-islands.json                     30 s
node lists/build.cjs             placements, lamps, people, sounds, memory                          1 s
node checks/ground.cjs --prove   the plan, read back; each check is also shown to fail when its subject is spoilt
node checks/art.cjs --prove      the pictures and lists, likewise; then everything is drawn again and compared, byte for byte
node checks/piece.cjs FILE       one painter's file: no half-clear pixel, no lone dots, maps that fit
node card/card.cjs               the card with the two range boards: its layers, four examples, card.json
node chart.cjs                   sheets 1 and 2, the map and the way in. The second wants scene 2, so draw the scenes first
node scenes/scenes.cjs all       the ten key scenes, 800 x 448, about 12 s each
node scenes/aerial.cjs OUT x0 x1 y0 y1 [shrink] [hour] [season] [t] [weather] [tide]
                                 any stretch, made smaller by a whole number, 1 to 16. Time and weather follow the hour if left out or given as -.
                                 season august is late summer: the herring run over, the hay mown
node scenes/aerial.cjs lib/cache/harbour.png -130 120 236 446 5 day august 10.4 day    what sheet 6 is made of
node review.cjs [3 to 12]        the review sheets, once those are drawn
node lib/show.cjs FILE:NAME OUT all 3     one piece by day, snow, night, normal and height, three times as large
```

Sheet 11 wants East Point's silhouettes: its folder is on another branch, so name the place where it is checked out in `EAST`. Without it the sheet leaves that port out.

| Folder | What it is |
|---|---|
| `ground/` | `places.cjs` is the plan as data: hills, bars, channel, berths, tracks, paths, trodden ground, guts, pools, lots, fields, posts, scenes. `field.cjs` gives the height at a point, `kinds.cjs` what the ground is made of. The rest is written by `build.cjs` and `cliffs.cjs` |
| `buildings/` | 53 pieces: 33 houses and what is built for work and for Sunday |
| `pieces/` | `wharf`, `smoke`, `boats`, `marks`, `yard`, `beach`, `cliffs`, `farm`, `crown`, `ice`: 341 loose pieces |
| `place/` | where things, lamps, people, boats, ice and sounds are, and when |
| `lib/` | what draws. Most of it was first made for `east-point-1`, which is on another branch, and is copied here so that this folder stands alone: `painter` (itself read from `nmc-outskirts-1`), `solid`, `house`, `stage`, `hulls`, `wharf`, `faces`, `life2`, `sea`, `ground`, `groundKit`, `png`, `sheet`. New here: `folk` (the people), `hay`, `ice`, and most of `land`. The kits themselves are read from the repository and never changed. `cache/` is not committed |
| `scenes/` | the world put together, the ten scenes |
| `bake/` | the delivery: 315 pictures and one file that says where everything is. `buildings`, `pieces`, `people` (each in warm and in winter clothes), `life` (birds and seals) |
| `lists/` | the delivery: where it all goes |
| `card/` | the delivery: the card with the two range boards, and what paints it |
| `checks/` | 40 checks of the plan, 52 of the pictures and lists |

## How the pictures are made

32 px a metre. Depth is drawn at 0.643, height at 0.766. Light from the upper left, in flat steps. A pixel is there or it is not. No light, no shade cast on anything else, no outline.
Everything is seeded by name: the same pictures every time.

A **normal** is in view space: x right, y up, z to the camera, `(n x .5 + .5) x 255`; empty is 128, 128, 255. A **height** is `R x 256 + G`, millimetres above -10 m, counted from the ground at the piece's own pivot.

To add a building: copy the shape of a file in `buildings/`, give it a lot in `ground/places.cjs`; build, bake, lists, checks. To move a thing: change its numbers in `place/`, then `lists/build.cjs` and the checks. To move the bar: `P.states` in `ground/places.cjs`.

# Nine Mile Creek, the outskirts, pass 1

The service station, the packing plant, the hall, the two wholesalers, the dealer, the shed and the campground, drawn again at the
same size and on the same feet as today, with the ground and the clutter that belongs to each. Source art, sheets and checks only:
**the game has not been run with any of it.** How it goes in is in `docs/art/nmc-outskirts-1-intake.md`.

Run from the repository root (Node 18 or later, nothing to install):

```
node docs/art/rigs/nmc-outskirts-1/bake.cjs                 every picture and outskirts.json, into bake/
node docs/art/rigs/nmc-outskirts-1/checks/check.cjs         the checks; it ends with "N of N hold"
node docs/art/rigs/nmc-outskirts-1/sheets.cjs [name ...]    the review sheets, into review/
```

| File | What it is |
|---|---|
| `lib/core.cjs` | The painter. A picture is a grid of palette numbers, so no colour can leave the ramps. Letters, PNG in and out. |
| `lib/finish.cjs` | **The finish for big roofs and walls**: `seam`, `ribbed`, `membrane`, `shingle`; stains, mended sheets, gear, gutters; snow. Each takes a set of layers, a region in pixels and a short list of options. |
| `lib/glass.cjs` | A window with something behind it, painted once for day and night. |
| `lib/trim.cjs`, `lib/props.cjs` | Doors, boards, bollards, spruce; the single things the groups are made of. |
| `buildings/*.cjs` | One file a building. Each paints day, snow, night, lit sign and December into one set of layers. |
| `groups.cjs`, `ground.cjs` | The clutter groups; the flat ground pieces. |
| `campers.cjs` | New roofs for the camp's eight painted trailers, laid over their own pictures. |
| `plans.cjs` | Where everything goes, in plan metres. |
| `lib/scene.cjs`, `sheets.cjs` | The review scenes. Grass, road, dusk and lamp pools in them are stand-ins. |
| `today/` | Today's pictures, frozen on 23 December, so "before" can still be measured after they are replaced. |
| `bake/` | The delivery. |

To add a building: copy the shape of a file in `buildings/`, name today's picture in `today`, paint, bake, check. Painting the day
picture wipes any overlay under the brush, so an overlay can never show through what stands in front of it: paint back to front,
snow on a roof before the gear on it.

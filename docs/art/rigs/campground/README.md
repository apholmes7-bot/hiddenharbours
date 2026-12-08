# The campground kit and bake

Sprites for `keyscene.nmc_campground`: Loop A's campers, the brook loop's tents and pads, the pool, the court, and the
set pieces kit's comfort station, fire rings, picnic tables, site posts, site lights and benches.

## Files

| File | What it is |
|---|---|
| `nmcCampKit.js` | The campground's rig (`globalThis.NmcCampKit`), on the stores' builder: `boxCamper`, `fifthWheel`, `popup`, `cabinTent`, `dome`, `ridgeTent`, `tarp`, `tentPad`, `campChairs`, `cooler`, `poolArea`, `tennisCourt`. The record names this file; it was not in the repository, so it is written here to the record's options. |
| `bake.cjs` | Bakes this scene through `../north-creek-bake/sceneBake.cjs`. |
| `checks/check-kit.cjs` | Checks the committed bake. |
| `contact-sheet.cjs` | Writes the review sheets into `review/`. |
| `gameplay/*.gameplay.json` | One sidecar a kind: foot, walk, collider, sort line, lights and anchors of each baked variant. |

Run from the repository root (Node 18+, built-ins only):

```
node docs/art/rigs/campground/bake.cjs
node docs/art/rigs/campground/checks/check-kit.cjs
node docs/art/rigs/campground/contact-sheet.cjs
```

Output goes to `Assets/_Project/Art/Sprites/NineMileCreek/Campground/` with the manifest `NmcCampground.sprites.json`.
The file layout, the glow sprites and the rules the check holds are those of `../north-creek-bake/README.md`.

Five pictures are drawn by `../nmc-missing-buildings-kit/` and only read here (`drawnElsewhere` in `bake.cjs`; their manifest
entries carry `drawnBy`): the comfort station, the tennis court and the trailers at a6, a10 and a24. That kit writes them into
this folder under these sprites' names and keeps their metas; this bake writes neither picture nor meta for them, and the
court's floodlights come from that kit's sidecar. Run `node docs/art/rigs/nmc-missing-buildings-kit/bake.cjs` first.

## Known limits

- The three aluminium trailers' pictures are the missing buildings kit's; `../camper-iso-kit/camperIsoRig.js` still renders
  them at the record's options (its `flat` mode) for their frame, lamps and glass, so their recorded porch lamps are the
  rig's, a few pixels from where the replacement draws them.
- The comfort station's picture is the missing buildings kit's, with lit glass and a glow; its recorded lamps are still the
  set pieces kit's porch-beam lamps.
- A tent has no glow sprite: lit canvas is not window glass. The pop-up trailer's mesh panels are its windows.
- Camp chairs are baked one sprite a ring (count, radius, first angle, fabrics), so 31 rings are 31 sprites.

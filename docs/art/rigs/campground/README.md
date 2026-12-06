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

## Known limits

- The three aluminium trailers come from `../camper-iso-kit/camperIsoRig.js` at the record's options, drawn with its
  `flat` mode: whole ramp steps, no ordered dither. The rig's default is unchanged, so the St Peters camper sheets are
  still dithered until they are re-baked in the editor with `flat`.
- The comfort station's sign boards and lamps hang on its porch beam (changed in the shared set pieces kit). It has no
  window glass, so it has no glow sprite; its two lamps are recorded.
- A tent has no glow sprite: lit canvas is not window glass. The pop-up trailer's mesh panels are its windows.
- Camp chairs are baked one sprite a ring (count, radius, first angle, fabrics), so 31 rings are 31 sprites.

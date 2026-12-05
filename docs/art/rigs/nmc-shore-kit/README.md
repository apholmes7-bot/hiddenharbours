# The shore kit: South Shore and Shore Lane, baked

The pictures for two Nine Mile Creek key scenes, `keyscene.nmc_south_shore` (66 rows) and
`keyscene.nmc_shore_lane` (40 rows), drawn in node from the two records themselves
(`Assets/_Project/Data/KeyScenes/KeyScene_nmc_south_shore.asset`, `KeyScene_nmc_shore_lane.asset`).
No editor and no browser: the same route as `nmc-buildings-bake/`.

## What is here

| Path | What |
|---|---|
| `bake.cjs` | Reads the two records, draws one sprite per distinct piece (piece, facing, options), writes PNG, night overlay, `.meta`, sidecar, manifest and pin tables. |
| `nmcShorePieces.js` | The pieces the records name that no kit in the repo draws: the saltbox, summer cottage, garden cape and shed, beach stairs, lantern post, mailboxes, fences, hedges, beds, racks, trailer, canoe and the rest. |
| `lib/shoreLaneLib.js` | **A stand-in.** The delivered creek houses and shore estates rigs draw through a Shore Lane library (`NmcShoreLane.lib`) that never came into the repo. This file supplies the calls they make (walls, sashes, doors, roofs, rails, deck furniture) so they load. It declares `standIn: true`. |
| `lib/host.cjs`, `lib/keyScene.cjs` | The node host for the rig scripts, and the reader for a key scene record. |
| `checks/check-kit.cjs` | Draws everything again and holds it against what is committed. |
| `contact-sheet.cjs` | Writes the review sheets under `review/`. |
| `gameplay/*.gameplay.json` | One sidecar per sprite: foot, colliders, sort, walk, layer, stations, lights, and for a house its door, glowing windows and rooms. |
| `pins/*.tsv` | The bake's pins as plain tables, read by `NmcShoreKitBakeTests`. |
| `review/` | Contact sheets: before, pieces on mid-grey, pieces on a ground tone, the scene laid out by day and by night. |

Sprites land in `Assets/_Project/Art/Sprites/NineMileCreek/Shore/` with `nmcShore.today.json`, the manifest
(every row, its sprite, its place, every file's size and sha256).

## Bake, check, sheets

    node docs/art/rigs/nmc-shore-kit/bake.cjs
    node docs/art/rigs/nmc-shore-kit/checks/check-kit.cjs
    node docs/art/rigs/nmc-shore-kit/contact-sheet.cjs

A second bake over an unchanged tree changes no byte, and keeps every `.meta` GUID. If a record, a kit script
or a shared rig library changes, bake again; the check names what moved.

## Look rules the bake holds

- No keyline. The rasteriser's outline is off; a silhouette edge is the fill beside it one step darker
  (`EDGE_STEP` in `bake.cjs`, applied only where the form is at least three pixels thick). ADR 0031.
- One texel size: 32 px a metre, point filter, no half-transparent pixel.
- Flat stepped tones from the rig ramps; three-quarter top-down, the kit's 40 degree camera, facing 4.
- A house has a door, sashes that glow, and a night overlay (the lit parts only, same size and pivot as the
  day sprite, the way a store front's night sprite works).
- Every light in a sidecar says `castsShadows: true` with a pixel anchor, a height and a reach, for the scene
  step to hang a shadow-casting 2D light on.
- The word is bucket.

## What this bake does not do

- It places nothing. Both records stay `Placed: 0`, and no scene file is touched. The placing step reads
  `nmcShore.today.json`: each row's sprite, `at`, `z` and `sortY`.
- Five rows are other rigs' pictures (the dory, the parked truck, cars and van). The manifest lists them
  under `notBakedHere`.
- One facing per piece, as the records ask (each row names one `Dir`). No eight-way set.
- No cutaway interiors. Three Shore Lane houses carry a room list in the record, each naming a kitchen and a
  bath; the sidecar repeats it. The six estate houses carry no room list yet.
- Houses stand on flat ground. The records give each house a `grade` but not the delivered lot heights, so
  foundations meet a level lot.
- The fire ring is the set-pieces kit's own builder, drawn unchanged, with its lit state as the night overlay.

## When the delivered Shore Lane kit arrives

Put its library in its own folder, swap it for `lib/shoreLaneLib.js` in `lib/host.cjs`' script list, drop
from `nmcShorePieces.js` whichever pieces the delivered kit draws, and bake again. Row ids, sprite names and
`.meta` GUIDs stay; pixels and hashes move.

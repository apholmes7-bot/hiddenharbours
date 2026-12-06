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
| `lib/shoreLaneLib.js` | The Shore Lane library the delivered creek houses and shore estates rigs draw through (`NmcShoreLane.lib`): walls, sashes, doors, roofs, rails, deck furniture. Written here as a stand-in and since ruled the final source; it still declares `standIn: true`. |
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
  (`EDGE_STEP`), and only on a form five pixels or thicker (`EDGE_MIN_PX`), so a rail, a picket or a post
  keeps its own tone. ADR 0031.
- Flat tones, no dots. Textures are whole boards, courses, stones and leaf masses a step lighter or darker;
  no joint lines, no speckle. The joint-line textures of the delivered rigs are replaced by name for this
  bake in `nmcShorePieces.js` (their files stay as delivered). After drawing, any patch of one tone under
  `SHAPE_MIN_PX` pixels inside a form, and any one-pixel-thin run under `LINE_MIN_PX`, takes the tone beside
  it (`flatten` in `bake.cjs`).
- Roofs: the sun shadow map is drawn at `SUN_MAP_RES` texels a metre, so the shadow an upper eave casts on a
  lower roof has a clean edge.
- One texel size: 32 px a metre, point filter, no half-transparent pixel.
- Three-quarter top-down, the kit's 40 degree camera, so every box shows its top and its near side.
- Night: a building with windows has a night picture that holds its window glass in three flat warm steps
  (`WARM_GLASS`) and nothing else, the same size and pivot as the day sprite. Each pane is brighter in its
  upper part, and every third pane is a step dimmer, so a house shows two or three steps. No lamp or fire light is
  painted: no halo, no pool; the game lights those. The lantern post, gate piers and fire ring keep a small picture of
  their lantern glass or flame in the same three steps, and the garden cape, garden shed and saltbox keep their door
  lantern's glass (`GLOW_KEPT` in `bake.cjs`). That is only because the placing step works out each glow child's position
  from the lit pixels of the night picture, so the placed scene needs them unchanged; empty that list and run the placing
  step in the same change to drop them.
- Every lamp is recorded in its sidecar (`light.lights`: position, pixel anchor, reach, `castsShadows: true`,
  `lampType` and a hex `colour`). Lamps here are warm incandescent lanterns; a fire's light is typed `fire`.
  There is no lit sign in these two scenes.
- The word is bucket.

## What this bake does not do

- It places nothing and touches no scene file. The placing step (done locally) reads `nmcShore.today.json`:
  each row's sprite, `at`, `z` and `sortY`.
- Five rows are other rigs' pictures (the dory, the parked truck, cars and van). The manifest lists them
  under `notBakedHere`.
- One facing per piece, as the records ask (each row names one `Dir`). No eight-way set.
- No cutaway interiors. Three Shore Lane houses carry a room list in the record, each naming a kitchen and a
  bath; the sidecar repeats it. The six estate houses carry no room list yet.
- Houses stand on flat ground. The records give each house a `grade` but not the delivered lot heights, so
  foundations meet a level lot.
- The fire ring rows are to use the shared campground picture (`useShared` on the sprite in the manifest).
  This bake's own copy stays on disk only so the placed scene keeps a picture until the placing step is run again.

## The stand-in is the source

Ruled 12-05: no other Shore Lane kit is coming. `lib/shoreLaneLib.js` and `nmcShorePieces.js` are the final
source for these pieces. Houses stand on level lots; estate houses have no interiors for now.

## Held at the earlier bake

The four sand fences (`NmcShore_sandFence_1`..`_4`) keep the earlier bake's pictures. This bake's flatten pass breaks
their two thin wires into scattered dark ticks, which read as dots. Their pins and manifest rows carry the earlier
pictures' hashes, so `checks/check-kit.cjs` names those four as moved until the wire is drawn as a whole run again.

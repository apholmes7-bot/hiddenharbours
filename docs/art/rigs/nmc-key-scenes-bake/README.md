# Nine Mile Creek key scene bakes: the town bridge and the Falls

Gameplay sprites for the set pieces of two key scenes, `keyscene.nmc_town_bridge` and `keyscene.nmc_the_falls`.
The art is drawn by the set pieces kit (`../nmc-set-pieces-kit/nmcSetPieces.js`). This folder only bakes it: it
edits no rig, writes no prefab, no Def and no scene. Placing the sprites in Nine Mile Creek is a later editor step,
described below.

## Files

| File | What it is |
|---|---|
| `bake.cjs` | Reads each scene's record, renders every set piece at the record's facing and options, and writes the sprites, their `.meta` files and one manifest per scene. |
| `contact-sheet.cjs` | The review sheets in `review/`: each scene laid out as the record places it, before and after, on mid-grey and on a grass tone, plus close-ups at three times size. |
| `checks/check-bake.cjs` | Re-bakes every sprite in memory and holds the committed PNGs, metas and manifests to it. |
| `review/` | The committed review sheets. Nothing in the game reads them. |

Run from the repository root (Node 18+, built-ins only):

```
node docs/art/rigs/nmc-key-scenes-bake/bake.cjs
node docs/art/rigs/nmc-key-scenes-bake/checks/check-bake.cjs
node docs/art/rigs/nmc-key-scenes-bake/contact-sheet.cjs
```

## Output

`Assets/_Project/Art/Sprites/NineMileCreek/KeyScenes/TownBridge/` (22 sprites for 40 placements) and
`.../KeyScenes/TheFalls/` (6 sprites for 6 placements). Import settings: PPU 32, point filter, no compression, no
mipmaps. Each sprite's pivot is the piece's ground point, which is the record's `At`; for a wall or a lamp that stands
on a bench or a deck the pivot lies below the pixels. Pieces that share a kit piece, a facing and options share one
sprite (the fourteen boardwalk lamps, the five street lamps, two of the wall stairs).

Each folder's `<Folder>.bake.json` lists:

- `sprites`: file, guid, size, pivot (pixels from the top-left), pixel hash and the ids that use it.
- `placements`: one row per record piece, in the record's order: id, sprite, `At`, height, facing, sort line, layer,
  the record's walk note and its lights.
- `held`: the pictures held back (below), each with its reason and the ids that wait for it.
- `gameplay`: per sprite, the kit's own layer, walk, mount, bounds, colliders and anchors at the record's options,
  and the path of the kit's sidecar. For the bridge, `surfaces` gives the deck in map coordinates: one strip to drive
  (the 6.6 m roadway), two to walk (the sidewalks) and two that block (the parapets), all at +6 m. The bridge has no
  ground collider, because the boardwalks and small craft pass under it.
- `otherKits`: the record's pieces that other kits draw (the town dory; the Falls' five rock blocks). Not baked here.
- `kit` and `bake`: the hashes of the three kit scripts and the sky.

## Held back

Twelve of the town bridge's 34 pictures are not baked into the game until the kit draws them to the look rules
(`HELD` in `bake.cjs`). Their rows stay in the record and wait; the placement step reports them as waiting.

- The eleven boardwalk runs (`nmc_town_north_00`..`05`, `nmc_town_south_00`..`04`): the deck's board joints break
  into a grid of short ticks, with lone dark pixels along the fascia and the rail shadow. That reads as dots.
- The river deck (`nmc_river_deck`): the amber bulbs on its patio strings read lit by day, which is painted light.
  The strings belong to the game, as the restaurant's do.

Taking a picture off the list is a kit change plus one re-bake; nothing else moves.

## Flat tones

The flat-tone pass is the kit's own (`nmcSetPieces.js`, `flat`, settings in `FLAT`), and it is opt-in: this bake asks
for it with `{ flatPass: true }`. An opted-in frame is lit on light maps as fine as the art grid (32 and 64 a metre)
and ends with the pass, which clears stray pixels inside a face; the bridge's brick walks and granite parapets carry
courses that land on whole pixels. Every other caller of the kit keeps the light's own flat mode (`fr.flatLight`) and
the coarse maps, so the wharf's and the landing's sheets do not move. `review/*_detail.png` shows the kit before and
after.

## The Falls' water

The cascade is baked as rock only. The kit also has a painter for white water (`NmcSetPieces.paint`), for pictures;
the bake never calls it and refuses a sprite that carries a water material. The moving water is the game's to draw.

## Placing the sprites (owed, needs the editor)

Both records still say `Placed: 0`, and this folder does not change that. Per
`docs/design/nine-mile-creek-scene-updater.md`, a scene change goes through a named patch of the layer refresh, never
a hand edit of `NineMileCreek.unity`. The step that places them already exists: `21-key-scene-pieces`
(`NineMileCreekKeyScenePieces`), which reads these manifests (schema `nmc-key-scene-bake@1`) for every record that
says `Placed`. `NineMileCreekKeyScenePieces.PreviewCli` plans the two scenes as if placed and writes the patch and a
site report, without touching the scene or the records. Applying is a separate decision:

1. Set `Placed: 1` on both records.
2. Close the Nine Mile Creek scene, run **Nine Mile Creek Layers → Key scene pieces (dry run)**, read the patch, then
   **Apply key scene pieces**. Run it twice; the second run must change nothing.

## Known limits

- One sprite per run of wall or stairs: 22 textures for the town bridge and 6 for the Falls. There is no sprite
  atlas for Nine Mile Creek set pieces yet.
- The sprites are the daytime, unlit bake. The lamps' glow and their light pools come from the record's `lights`
  (carried in each placement's `lightsJson`, with `lampKind`, `lampColour` and `era` beside it), which the placement
  step has to turn into lights that cast shadows.
- The kit can also draw each piece's cast shadow on the ground (`NmcSetPieces.castShadow`); this bake does not write it.
- The placement step does not turn the bridge's drive, walk and block strips into colliders or road surfaces.

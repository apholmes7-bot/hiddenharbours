# Nine Mile Creek key scene bakes: the town bridge and the Falls

Gameplay sprites for the set pieces of two key scenes, `keyscene.nmc_town_bridge` and `keyscene.nmc_the_falls`.
The art is drawn by the set pieces kit (`../nmc-set-pieces-kit/nmcSetPieces.js`). This folder only bakes it: it
edits no rig, writes no prefab, no Def and no scene. Placing the sprites in Nine Mile Creek is a later editor step,
described below.

## Files

| File | What it is |
|---|---|
| `bake.cjs` | Reads each scene's record, renders every set piece at the record's facing and options, runs the look pass, and writes the sprites, their `.meta` files and one manifest per scene. |
| `look.cjs` | The look pass: removes lighting speckle inside a face so tones are flat and stepped. It never touches a silhouette or a boundary between two faces, and adds no colour. |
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

`Assets/_Project/Art/Sprites/NineMileCreek/KeyScenes/TownBridge/` (34 sprites for 52 placements) and
`.../KeyScenes/TheFalls/` (6 sprites for 6 placements). Import settings: PPU 32, point filter, no compression, no
mipmaps. Each sprite's pivot is the piece's ground point, which is the record's `At`; for a wall or a lamp that stands
on a bench or a deck the pivot lies below the pixels. Pieces that share a kit piece, a facing and options share one
sprite (the fourteen boardwalk lamps, the five street lamps, two of the wall stairs).

Each folder's `<Folder>.bake.json` lists:

- `sprites`: file, guid, size, pivot (pixels from the top-left), pixel hash, the hash of the kit's render under it,
  and the ids that use it.
- `placements`: one row per record piece, in the record's order: id, sprite, `At`, height, facing, sort line, layer,
  the record's walk note and its lights.
- `gameplay`: per sprite, the kit's own layer, walk, mount, bounds, colliders and anchors at the record's options,
  and the path of the kit's sidecar. For the bridge, `surfaces` gives the deck in map coordinates: one strip to drive
  (the 6.6 m roadway), two to walk (the sidewalks) and two that block (the parapets), all at +6 m. The bridge has no
  ground collider, because the boardwalks and small craft pass under it.
- `otherKits`: the record's pieces that other kits draw (the town dory; the Falls' five rock blocks). Not baked here.
- `kit` and `bake`: the hashes of the three kit scripts and of the look pass, the sky, and the look pass settings.

## The look pass

The kit lights each piece from occlusion maps that are coarser than the art's pixel grid, so its render carries
single-pixel speckle inside faces that should be one tone, and a few textures finer than a pixel alias into stipple
(the bridge's brick sidewalks). The kit is the art director's source and is pinned byte for byte by
`NmcSetPiecesIntakeTests`, so the fix is made here, after the render:

1. The bridge's sidewalk and parapet textures are swapped for courses that land on whole pixels.
2. Faces at most 6 px wide (paint lines, kerbs), and the bridge faces under its railing, take the commonest colour of
   their own pixels in a small window.
3. Inside one untextured face, an island of at most 4 px wholly inside that face takes the colour round it. In a
   textured face only a lone pixel is taken, and never a joint or a board gap.

The settings are in `look.cjs` (`TUNING`). `review/*_detail.png` shows the difference.

## The Falls' water

The cascade is baked as rock only. The kit also has a painter for white water (`NmcSetPieces.paint`), for pictures;
the bake never calls it and refuses a sprite that carries a water material. The moving water is the game's to draw.

## Placing the sprites (owed, needs the editor)

Both records still say `Placed: 0`, and this folder does not change that. Per
`docs/design/nine-mile-creek-scene-updater.md`, a scene change goes through a named patch of the layer refresh, never
a hand edit of `NineMileCreek.unity`. What that patch needs is in the two manifests: for each placement, the sprite's
guid and file id, the position (`atX`, `atY`, plus `z` times the height scale), the sort line, and for the bridge the
drive, walk and block strips. The steps still owed:

1. Add a named patch for these two scenes' roots to the Nine Mile Creek layer refresh, reading the two manifests
   (the wharf's `NineMileCreekWharfLandSide.Placement` is the model: one object per row, a SpriteRenderer, a
   `YSortSprite`, colliders from the kit's polygons).
2. Close the Nine Mile Creek scene, then run **Hidden Harbours → Nine Mile Creek Layers → Write patches (dry run)**,
   read the patch, and **Apply named patches**. Run it twice; the second run must change nothing.
3. Set `Placed: 1` on both records in the same change.

## Known limits

- One sprite per run of wall or boardwalk means 40 textures. Pack them in a SpriteAtlas when they are placed.
- The sprites are the daytime, unlit bake. The lamps' glow and their light pools come from the record's `lights`
  (carried in each placement's `lightsJson`), which the placement step has to turn into lights that cast shadows.
- The kit can also draw each piece's cast shadow on the ground (`NmcSetPieces.castShadow`); this bake does not write it.

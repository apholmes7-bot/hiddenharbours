# The north creek bake

Sprites for `keyscene.nmc_north_creek`: the seven waterfront houses and the garage, the yard props, the seven docks with
their stairs and gangways. Baked by node from the rig sources. Nothing here places a piece in the scene.

## Files

| File | What it is |
|---|---|
| `../north-creek/nmcCreekHouses.js` | The houses' rig, as delivered. Not edited here (its bytes are pinned by `NmcFourKitsIntakeTests`). |
| `shoreLaneLib.js` | The fifteen builders the houses take from the Shore Lane kit (walls with openings, sashes, doors, roof planes, rails, yard furniture). The Shore Lane kit is not in the repository, so the houses could not draw. This file was written from the houses' call sites. It installs itself only when no `NmcShoreLane` is loaded. |
| `nmcCreekProps.js` | The yard props the record names (`north-creek/nmcCreekProps.js` and `shore-lane/nmcShoreLaneProps.js` are not in the repository): boat cradle, canoe, dock bench, garden bed, hedge, hoop, lamp post, lawn ring, mailbox, paddleboards, split rail, swing set, gangway, beach stairs, birdbath, kayak rack. |
| `bakeLib.cjs` | PNG in and out, `.meta` writer, the record reader, the review sheet composer. Shared with `../campground/`. |
| `sceneBake.cjs` | The bake engine, shared with the campground: one sprite per distinct (piece, facing, options). |
| `sceneCheck.cjs`, `sheets.cjs` | The check engine and the review sheet engine, shared likewise. |
| `bake.cjs` | Bakes this scene. |
| `checks/check-bake.cjs` | Checks the committed bake. |
| `contact-sheet.cjs` | Writes the review sheets into `review/`. |
| `gameplay/*.gameplay.json` | One sidecar a kind: foot, walk, collider, sort line, lights and anchors of each baked variant. |

Run from the repository root (Node 18+, built-ins only):

```
node docs/art/rigs/north-creek-bake/bake.cjs
node docs/art/rigs/north-creek-bake/checks/check-bake.cjs
node docs/art/rigs/north-creek-bake/contact-sheet.cjs
```

## What the bake writes

Into `Assets/_Project/Art/Sprites/NineMileCreek/NorthCreek/`:

- `NmcCreek_<piece>_d<dir>_<options hash>.png`: the piece by day, lights off. 32 px a metre, point filter, no outline.
  The pivot is the piece's origin on its ground.
- `..._glow.png`, only for a piece with window glass: that glass lit warm in three flat steps and nothing else, at the
  same size and pivot. It is meant to be shown over the sprite from dusk. No runtime part shows it yet. Lamps, sign
  light, fire and pools of light are not painted: each sprite's `lamps` in the manifest gives every lamp's place, in the
  piece's metres and in pixels on the sprite, and the game hangs a light there.
- Every picture is flattened after it is lit: a pixel with no neighbour of its own colour takes the commonest colour
  round it, so there is no dither and no speckle. The check holds this (`look.flat_tones`).
- `NmcNorthCreek.sprites.json`: the manifest. It pins the record and every rig file by sha256, lists each sprite's size,
  pivot and pixel hash, and maps every piece id to its sprite, ground point and sort line. Rows that come from kits
  baked elsewhere (the dory, the two trucks) are listed under `notBakedHere` with the reason.

A `.meta` is written once. A re-bake keeps its GUID and sprite ids and moves only the rect and the pivot.

## Rules the check holds

No silhouette edge pixel carries the old outline colour `#1a1c22` or the light pass's keyline colour, and no dark colour
rings a silhouette. No picture is over 2048 px a side, so none is scaled on import. A fresh render must equal every
committed PNG pixel for pixel, so a rig edit without a re-bake fails.

## Known limits

- The houses are exteriors. The rig has no section of them, so no kitchen or bathroom is drawn. No house has an interior
  record yet (`home.nmc_waterfront_house` names a building, not rooms).
- `shoreLaneLib.js` is a stand-in. When the delivered Shore Lane kit lands, load it first and re-bake: sashes, doors and
  rails will change to the delivered ones.
- Each dock is baked at the bank heights its record row gives (`ground`), so the seven docks are seven sprites.

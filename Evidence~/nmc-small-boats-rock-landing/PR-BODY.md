## What & why
Small boats and the bluff's rock for Nine Mile Creek, drawn by script, with SetPieceDef rows:
- **Boats:** a buff dory, a plank skiff, an aluminium skiff and a fibreglass work skiff. Each comes moored and hauled out, in four facings.
- **The bluff:** five rock pieces and the rock face under the lookout stair. The red sandstone is rough and vertical.

The parked vehicles are reference only: pictures under `docs/art/rigs/nmc-street-and-shore-pieces-kit/reference/vehicles/` and their numbers in `vehicles.data.json`, for whoever builds the game's vehicles. They have no sprite, row or meta under `Assets/`.

The branch is brought up to date with main (no conflicts). Main moved the shared `nmc-set-pieces-kit/nmcSetPieces.js`. The kit re-bakes byte-identical with main's copy, so only its pin in `sources.json` is updated.

**Backlog item:** Nine Mile Creek street and shore pieces
**Pillar(s) served:** P3 Living Coast
**Owning role:** art-pipeline

## How I tested
- `node docs/art/rigs/nmc-street-and-shore-pieces-kit/bake.cjs` in place against main: all 179 files are unchanged except the `sources.json` pin. The line-ending noise on the json fixtures from the Windows checkout was not committed.
- `checks/check-kit.cjs`: all checks pass. They cover:
  - the re-bake byte for byte;
  - metas: PPU 32, point filter, no compression, no mips, pivot at the foot;
  - pixels: alpha 0 or 255, no keyline colour, no dark outline, no lone pixel, checker, stepped band or one-pixel line;
  - widths against the footprints, and wheels hidden in the side views;
  - rows, ids and fixtures, LFS, and the vehicle data read back from the key scenes;
  - the boats and bluff pin.
- My own audit: every game sprite has 0 semi-transparent and 0 single pixels, and every .meta is correct.
- No scene, prefab or C# is touched.
- Contact picture at 2x on grey: `Evidence~/nmc-small-boats-rock-landing/boats-vs-main-2x.png`. It shows each boat beside the nearest boat main already draws, and the bluff pieces.
- Not run: the EditMode and PlayMode suites, including content validation for the 14 new rows (no editor was used). CI must be green before merging.

## Definition of Done (check all; see coordination.md §3)
- [x] Meets the backlog item's acceptance criteria (art, rows, data; the editor steps are in the kit README)
- [x] Obeys the ten project rules
- [ ] Tests pass locally (EditMode and PlayMode not run here; CI to confirm)
- [ ] If `Data/` changed: content-validation test passes (14 new SetPieceDef rows with identity fixtures; CI to confirm)
- [x] No stray files (`Library/`, builds, secrets); new binaries are LFS-tracked
- [x] Docs updated in this PR
- [ ] Leaves a working, playable build (CI to confirm)

## Notes for reviewers
- **Two boats duplicate boats main already has as rig meshes:**
  - The buff dory is main's dory (`DoryIso`, with its hull mesh and the `DoryIso_DoryBuff` paint).
  - The grey plank skiff is main's punt (`PuntIso`, a flat-bottomed plank skiff, with grey and buff paints).
  - Main's versions are the better source. They have eight facings, paint schemes and the lit mesh, and they are the boats the player handles; a moored copy drawn another way would not match them.
  - This branch's sprites are flatter (main's baked sheets still show some stipple), but their interiors are blotchy, and the dory's thwarts do not read.
  - Suggestion: place main's dory and punt for these two, and drop or hold the two sprite sets.
- **The aluminium skiff and the work skiff** are new hull types. Main's sport skiff is a centre-console boat, not a tiller skiff. Keep them.
- **The aluminium skiff on its trailer** overlaps main's `NmcShore_skiffTrailer.png` (one picture, one facing, with dither). This branch's version is better: four facings and flat tones.
- **The keel-up dory** is left to #1666, as the README says. Main also has `IslandYard_doryKeelUp.png`.
- **The rows carry no frames** (`Frames: []`). A builder that reads `StreetAndShore.bake.json` (four facings, or one) is editor work still owed.

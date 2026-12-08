## What & why
Small boats and the bluff's rock for Nine Mile Creek, drawn by script, with SetPieceDef rows:
- **Boats:** an aluminium skiff and a fibreglass work skiff. Each comes moored and hauled out, in four facings; the aluminium skiff is hauled out on its trailer.
- **The bluff:** five rock pieces and the rock face under the lookout stair. The red sandstone is rough and vertical.

**Two boats are left out.** The buff dory and the grey plank skiff were left out because the game already has those boats as full models: the dory (`DoryIso`) and the punt (`PuntIso`), each with its hull mesh and paint schemes. Main's dory and punt stay the only ones. This change has no sprite, meta, row or identity fixture for them under `Assets/`. They remain drawable in the kit source for reference only (`HELD` in `bake.cjs`).

The parked vehicles are reference only: pictures under `docs/art/rigs/nmc-street-and-shore-pieces-kit/reference/vehicles/` and their numbers in `vehicles.data.json`, for whoever builds the game's vehicles. They have no sprite, row or meta under `Assets/`.

The branch is brought up to date with main (no conflicts). Main moved the shared `nmc-set-pieces-kit/nmcSetPieces.js`. The kit re-bakes byte-identical with main's copy, so only its pin in `sources.json` is updated.

**Backlog item:** Nine Mile Creek street and shore pieces
**Pillar(s) served:** P3 Living Coast
**Owning role:** art-pipeline

## How I tested
- `node docs/art/rigs/nmc-street-and-shore-pieces-kit/bake.cjs` in place against main. With the two boats held, it writes 131 files: 10 game pieces and the 10 reference vehicle bodies.
  - The remaining boat and bluff sprites, metas, rows and fixtures are byte-identical to before.
  - The manifest loses the two boats' entries.
  - The boats-and-bluff pin drops their files and re-hashes the manifest entries.
- `checks/check-kit.cjs`: all checks pass. They cover:
  - the re-bake byte for byte;
  - metas: 22 sprites at PPU 32, point filter, no compression, no mips, pivot at the foot;
  - pixels: alpha 0 or 255, no keyline colour, no dark outline, no lone pixel, checker, stepped band or one-pixel line;
  - widths against the footprints, and wheels hidden in the side views;
  - rows: 10, with unique ids and their fixtures;
  - LFS, and the vehicle data read back from the key scenes;
  - the boats-and-bluff pin.

  On a Windows checkout the json fixtures arrive with CRLF line endings, and two checks then report them. Written with LF, as the bake writes them, every check passes.
- My own audit: every game sprite has 0 semi-transparent and 0 single pixels, and every .meta is correct.
- No scene, prefab or C# is touched. No test on main names the two held boats.
- The kit's `review/contact-sheet.png` is re-made without the held boats.
- Contact picture at 2x on grey: `Evidence~/nmc-small-boats-rock-landing/boats-vs-main-2x.png`. It shows each boat drawn here beside the nearest boat main already draws (the held dory and plank skiff included, for the record), and the bluff pieces.
- Not run: the EditMode and PlayMode suites, including content validation for the 10 new rows (no editor was used). CI must be green before merging.

## Definition of Done (check all; see coordination.md §3)
- [x] Meets the backlog item's acceptance criteria (art, rows, data; the editor steps are in the kit README)
- [x] Obeys the ten project rules
- [ ] Tests pass locally (EditMode and PlayMode not run here; CI to confirm)
- [ ] If `Data/` changed: content-validation test passes (10 new SetPieceDef rows with identity fixtures; CI to confirm)
- [x] No stray files (`Library/`, builds, secrets); new binaries are LFS-tracked
- [x] Docs updated in this PR
- [ ] Leaves a working, playable build (CI to confirm)

## Notes for reviewers
- **The aluminium skiff and the work skiff** are new hull types. Main's sport skiff is a centre-console boat, not a tiller skiff.
- **The aluminium skiff on its trailer** overlaps main's `NmcShore_skiffTrailer.png` (one picture, one facing, with dither). This version has four facings and flat tones.
- **The keel-up dory** is left to #1666, as the README says.
- **The rows carry no frames** (`Frames: []`). A builder that reads `StreetAndShore.bake.json` (four facings, or one) is editor work still owed.

## What & why
Draws and bakes the real art for Nine Mile Creek's main street and the plaza from the two key scene records (`keyscene.nmc_main_street`, `keyscene.nmc_plaza`): 15 main-street blocks, the grocery and the lumber store with their yards, and the props, garden pieces and parked cars both records name. 115 variants, 136 pictures (day, plus a night picture of lit glass for every piece with windows and a glow picture for every lit sign), each with its meta, a gameplay sidecar and one manifest row per record piece. Nothing is placed: neither scene file nor either record changes.

Brought up to date with main: the shared set-pieces script changed on main, so its pin in `sources.json` is renewed (a full re-bake against main gives byte-identical pictures, metas and sidecars). The post office's two gooseneck lamps hung over the first and last letters of POST OFFICE; they now stand at three eighths of the board's span either side of the middle, clear of the word (only that picture changes).

**Backlog item:** key scenes, Nine Mile Creek main street and plaza art
**Pillar(s) served:** P3 Living Working Coast
**Owning role:** art-pipeline

## How I tested
- `node docs/art/rigs/nmc-main-street-plaza-kit/bake.cjs` re-run on the merged tree: only the post office picture and the pins change.
- `node docs/art/rigs/nmc-main-street-plaza-kit/checks/check-kit.cjs`: 41/41 (every source pinned, every record row in its manifest once by id and in order, real PNG bytes, pinned pixels, no soft edge, no outline colours, 32 PPU point-filter metas, no dot outside lettering, one tone per coping/sill/awning, night and glow pictures hold only glass and sign colour, large letters drawn at size, two goosenecks per shop sign, a door per block).
- A separate script compared each of the 15 blocks with its record row: facing, place and every option match; each picture is the record width at 32 px a metre plus eaves, awnings and side signs.
- `NmcTownBakeTests` (EditMode) holds the same contract inside the editor; it passed on the branch's last CI run. Not run locally on the merged tree.
- Contact picture of the 15 blocks at 2x: `Evidence~/nmc-main-street/blocks-2x.png`.

## Definition of Done (check all; see coordination.md §3)
- [ ] Meets the backlog item's acceptance criteria (art and data only; placement is a later, separate step)
- [x] Obeys the ten project rules
- [ ] Tests pass locally (kit check passes; the EditMode suite was not run locally)
- [x] If `Data/` changed: content-validation test passes (no `Data/` file changes)
- [x] No stray files (`Library/`, builds, secrets); new binaries are LFS-tracked
- [x] Docs updated in this PR (kit README)
- [x] Leaves a working, playable build (no scene, prefab or code path changes outside the test)

## Notes for reviewers
- Not placed. `NineMileCreek.unity` and both records are untouched; the records still say Placed 0. The manifest's sort line is each row's ground point, not the record's `SortY` (kept beside it as `recordSortY`); the placement step must choose.
- Known look issues, left for a follow-up in the drawing scripts: the outfitter's green standing-seam roof shows broken one-pixel diagonal dashes that read like rain; the corner block's two blade signs on its east face cut off their first letters (CANDY, FUDGE) behind the wall's corner, as does the CAFE fascia; the porch walls of the two east-side porch houses carry ragged small shadow fragments.
- Vehicles are reference pictures only (`referenceOnly`); the cars are built as driveable meshes elsewhere.

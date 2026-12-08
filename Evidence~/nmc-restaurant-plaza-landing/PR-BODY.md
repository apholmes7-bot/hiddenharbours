## What & why
Source art and set piece rows for four buildings that the Nine Mile Creek records name but nothing drew, all drawn by script:
- **The main street restaurant and bar** (`structure.nmc_restaurant_bar`): THE TIDE TABLE, a rustic converted manor. Its name board and BAR board are painted, under goosenecks; nothing is lit.
- **Three plaza blocks:** the cannery lofts, the walk-up and the coastal terrace.

It also draws new pictures for five campground pieces whose first pictures broke the look rules: the loop A comfort station, the tennis court and the three trailers (a6, a10, a24).

Every piece is flat-toned, has no keyline, uses the warm-glass `_glow` for its windows, and records its lamps in a sidecar with kind, colour and era.

The branch is brought up to date with main (no conflicts). Main moved the shared `nmc-set-pieces-kit/nmcSetPieces.js`. The kit re-bakes byte-identical with main's copy, so only its pin in `sources.json` is updated.

**Backlog item:** Nine Mile Creek missing buildings (main street, plaza) and campground fix-ups
**Pillar(s) served:** P3 Living Coast
**Owning role:** art-pipeline

## How I tested
- `node docs/art/rigs/nmc-missing-buildings-kit/bake.cjs --check` against main: every picture, meta, row and fixture is unchanged. Only the `sources.json` pin of `nmcSetPieces.js` moved, plus line-ending noise on the json files from the Windows checkout, which was not committed.
- After the in-place bake, `checks/check-kit.cjs`: 335 passed, 0 failed (the look rules, contracts, ids, metas and the re-bake byte for byte).
- Every PNG is Git LFS. Every .meta has PPU 32, point filter, no compression and no mipmaps.
  - No picture has a semi-transparent pixel.
  - Single pixels are few and come from sign letters, lamp lenses and the court fence: 0 to 9 per picture, 19 on the tennis court.
- Sizes against the key scene rows:
  - The restaurant is 14.0 m wide against its 13.25 m lot.
  - The cannery is 31.1 m against 30.3 m.
  - The terrace is 28.4 m against 28 m.
  - The walk-up is 26 m against 22.6 m, the extra being its side stair.
  - All face dir 4, as the rows do.
- No scene, prefab or C# is touched. There are no cutaways in this set.
- Contact pictures at 2x on grey, under `Evidence~/nmc-restaurant-plaza-landing/`:
  - `missing-buildings-2x.png`: the four buildings by day and by night.
  - `campground-replacements-vs-1673-2x.png`: the five replacements beside the pictures in the campground pull request.
- Not run: the EditMode and PlayMode suites, including content validation for the six new set piece rows (no editor was used). CI must be green before merging.

## Definition of Done (check all; see coordination.md §3)
- [x] Meets the backlog item's acceptance criteria (art, rows and sidecars; the editor steps are in the kit README)
- [x] Obeys the ten project rules
- [ ] Tests pass locally (EditMode and PlayMode not run here; CI to confirm)
- [ ] If `Data/` changed: content-validation test passes (six new SetPieceDef rows with identity fixtures; CI to confirm)
- [x] No stray files (`Library/`, builds, secrets); new binaries are LFS-tracked
- [x] Docs updated in this PR
- [ ] Leaves a working, playable build (CI to confirm)

## Notes for reviewers
- **The same pieces are drawn twice.** The campground pull request (#1673) re-bakes `NmcCamp_comfortStation_d4_4f53cda1`, `NmcCamp_tennisCourt_d4_4f53cda1` and the three `NmcCamp_CamperIso_*` pictures. Those stand for the same ids as this branch's five replacements: `structure.nmc_camp_comfort_a`, `structure.nmc_camp_tennis` and `camper.nmc_camp_a6`/`a10`/`a24`.
  - No file is changed by both pull requests.
  - The comfort station and the tennis court get a SetPieceDef row here. The campground's sprites json maps the same ids. Only one picture per id should stay.
  - Side by side with #1673 as its branch stood at f913191e2c1, this branch's pictures are the cleaner ones. They have flat tones; the campground versions have a dotted roof, dithered trailer skins and dark fence-shadow streaks across the court.
- The restaurant here is The Tide Table on main street, not The Sandbar. The Sandbar is the patio restaurant on the wharf, drawn by the set pieces kit, and is not touched here.
- The cannery's rooftop water tower casts a flat shadow on the roof. That is the light pass's cast shadow, not a smudge on a floor.

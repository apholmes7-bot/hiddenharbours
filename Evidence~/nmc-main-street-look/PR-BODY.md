## What & why
Fixes three look flaws in the Nine Mile Creek main-street blocks, all by the drawing scripts:

1. **Seam roof read as rain.** The outfitter's green standing-seam roof drew its seams at a two-texel joint and half-metre pitch. On the slope those came out under two screen pixels thick and broke into dashes. A roof now asks for its own seam (`seamRoof` in `lib/lookRules.js`, used by `roofQ` in `lib/shoreLaneLib.js`): four texels at a metre's pitch, so each seam is one unbroken stepped line. The grey roofs use a course texture parallel to the eave, which draws as clean vertical lines, so they do not change. The plaza's lumber shed has a seam roof too: its shallow roof drew thin unbroken lines before and now draws the same wider, sparser seams.
2. **Words cut off on the side and chamfer faces.**
   - The corner block's blade signs (CANDY, FUDGE) ran through the bay's awning, whose cloth hid each word's first letter. A gooseneck also hung over each word. The blades are now drawn a little higher, over the awning, and the east face's goosenecks stand north of them.
   - The chamfer words (CAFE on the corner block, DELI on the east corner) were squeezed onto the slanted fascia and did not read. They are now on a small board facing the street, hung on two rods, with the goosenecks near each end of the bay.
   - All of this is an override in `nmcTownProps.js`; the delivered main-street script is not edited.
3. **Ragged shade under the porches.** The light pass left scraps of shade on the house front and deck under each porch roof. A pass in `lib/draw.cjs` (`porchShade`) gives every pixel under a porch's roof outline the commonest tone of its own material, texture step and facing. The shade becomes one flat shape, and the rails and columns keep their light. The visitor centre has a porch too, so it changes as well.

The kit README also records the open sort-line question for the later placement step, with a recommendation (place blocks on the wall line, keep the record's line as data) and the reason.

Pictures changed (day pictures, their sidecars where lamps moved, and the pins):
- `msBlock_66b94d` (outfitter)
- `msBlock_1b52f9` (corner block)
- `msBlock_6c2360` (east corner)
- `msBlock_e596ca` (east decker)
- `msBlock_f5d9c2` (east captains)
- `msBlock_df0c7b` (visitor centre)
- `lumberShed_937213` (the plaza's lumber shed roof)
- the night pictures of `msBlock_1b52f9` and `msBlock_6c2360` (the new chamfer boards cover a strip of the lit glass)

Nothing is placed; no scene or record changes.

**Backlog item:** key scenes, Nine Mile Creek main street look fixes
**Pillar(s) served:** P3 Living Working Coast
**Owning role:** art-pipeline

## How I tested
- Re-ran `node docs/art/rigs/nmc-main-street-plaza-kit/bake.cjs`: only the pictures listed above, their sidecars and the pins move.
- `checks/check-kit.cjs`: 41/41. That covers no dot outside lettering, no soft edge, no outline colour, one tone per trim face, two goosenecks per shop sign, large letters at size, and the night and glow pictures as drawn.
- Before/after pictures of the changed blocks at 1x and 2x are in `Evidence~/nmc-main-street-look/`; I looked at each one.
- EditMode tests were not run locally (`NmcTownBakeTests` reads the same pins and counts; the picture count is unchanged at 136).

## Definition of Done (check all; see coordination.md §3)
- [x] Meets the acceptance criteria (the three flaws, drawing scripts only)
- [x] Obeys the ten project rules
- [ ] Tests pass locally (kit check passes; EditMode not run locally)
- [x] If `Data/` changed: content-validation test passes (no `Data/` changes)
- [x] No stray files (`Library/`, builds, secrets); new binaries are LFS-tracked
- [x] Docs updated in this PR (kit README)
- [x] Leaves a working, playable build

## Notes for reviewers
- Still reads less well:
  - the porch roofs keep small dark ticks along their front edge;
  - under the captains' and visitor centre's porches the shaded rails sit close in tone to the shaded wall behind;
  - DELI's right-hand gooseneck touches its board's corner;
  - the gable peaks show a few stray pixels of the back wall's colour.

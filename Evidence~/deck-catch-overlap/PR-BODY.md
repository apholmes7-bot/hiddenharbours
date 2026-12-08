## What & why
Pot-buoy marks: one paint scheme per fisher, drawn at the deck-loop buoy's own size, so every fisher's floats can be told apart on the water. Twelve new pictures in `Assets/_Project/Art/Sprites/DeckGear/Buoys/Marks`, baked by a new kit, `docs/art/rigs/deck-catch-kit`. Flat stepped tones, no outline, no dots, day only.

- **New:** marks for the eight schemes main already has (the Side Dragger recoloured so it no longer mirrors the player's colours), plus four new schemes: `ChiassonPurple`, `Player`, `SamsonLime`, `StPetersRose`.
- **Unchanged:** nothing main already draws is written over. Main's `DeckGear/Buoys/<scheme>.png` are the deck-loop kit's baked sheets, pinned by its recipes and contract, so the marks sit in their own folder beside them. No scene, prefab or data points at the marks yet.
- **Held in the kit, not in `Assets/`:** the kit also draws a deck lobster (plain and banded), rock crab, green crab, held lobster, lobster crate and an eight-facing lobster pot. Main keeps its own pictures of all of them, so these pieces are on the kit's hold list (`lib/plan.cjs`). The kit still draws them on its review sheet, but no picture, sidecar, set-piece row or fixture of them is in `Assets/`.

**Backlog item:** deck work art, catch, crates and pot buoys
**Pillar(s) served:** P3 Living Working Coast
**Owning role:** art-pipeline

## Sizes and pivots
Each mark is 10 x 32 px, the deck-loop buoy's own cell, with the pivot under the keel toggle (5,30), the same as main's buoys.

## For a later art pass: the crate
To come back as the open, half, full and two-high states of main's crate, the held crate has to be redrawn at main's size: 0.72 x 0.56 x 0.40 m instead of 0.9 x 0.6 x 0.35 m, with main's lid line, lighter wood and eight true 40 degree turntable facings instead of the squashed 2:1 diagonals. Then it reads as main's crate opened and can return as the wharf set pieces `prop.lobster_crate` and `prop.lobster_crate_stack`.

## How I tested
- Merged with main: no conflicts.
- `node docs/art/rigs/deck-catch-kit/checks/check-kit.cjs`: 448 checks, 0 failed (12 pictures). The check re-runs the bake and holds every written file to it byte for byte.
- `bake.cjs` is reproducible; `review/contact-sheet.cjs` still draws every held piece, and its picture is unchanged.
- Outside the new `Buoys/Marks` and `DeckCatch` folders (the second holds only the kit's contract), nothing under `Assets/` differs from main.
- EditMode, focused on the deck sprites and all content validation: 1356 tests in 43 classes, 1351 passed, 0 failed, 5 skipped (ignored on main: one in `LobsterPotCompositionTests`, four in `StPetersContentValidationTests`). It includes `TrapKitArtTests`, `CatchStorageSheetSliceTests`, `CatchItemLibraryPass2Tests`, `CatchPass2KitTests`, `SetPieceDefTests`, `DefIdentityContractTests`, `DefIdentityLedgerTests` and every content-validation class.
- An independent dot count finds 0 single-pixel dots in the twelve marks.
- Pictures: `Evidence~/deck-catch-overlap/today-vs-new-1x.png` and `...-3x.png`, today's deck-loop buoy beside the new mark for each scheme main has, then the four new schemes.

## Definition of Done (check all; see coordination.md §3)
- [x] Meets the backlog item's acceptance criteria (the lead's choices applied: buoy marks only)
- [x] Obeys the ten project rules
- [x] Tests pass locally (kit checks and focused EditMode; full EditMode left to CI)
- [x] If `Data/` changed: no `Data/` change
- [x] No stray files (`Library/`, builds, secrets); new binaries are LFS-tracked
- [x] Docs updated in this PR (kit README: the decisions and the hold)
- [x] Leaves a working, playable build (no existing picture or reference changes)

## Notes for reviewers
- The marks are not wired to anything yet; pointing each fisher's pot day at its mark is a later step.
- Next to today's buoys the new marks are darker and more muted, and the body shape is a little longer.

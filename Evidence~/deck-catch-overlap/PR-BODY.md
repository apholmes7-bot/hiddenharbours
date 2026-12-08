## What & why
A deck catch kit (`docs/art/rigs/deck-catch-kit`), applied with the project lead's row-by-row choices. What lands in `Assets/` is new files only:
- one pot-buoy mark per fisher, including three new fishers' schemes (`DeckGear/Buoys/Marks`)
- a wooden lath lobster pot in eight facings, empty and with catch, as the set piece `prop.lobster_pot` (`DeckGear/LobsterPot`)

All in flat stepped tones, no outline, no dots, day only. Nothing main already draws is written over.

- **Kept as today, byte for byte:**
  - the deck lobster and crabs: `Fishing/LobsterDeck.png`, `RockCrabDeck.png`, `GreenCrabDeck.png`
  - the laid catch: `Fishing/Storage/CatchItem2_lobster.png`, `CatchItem2_crab.png`
  - the held lobster: `Fishing/Storage/Crust2Held_lobster.png`
  - the pot on deck: `Fishing/PotWood.png`, `PotWoodWet.png`
  - the lobster crate: `Fishing/DeckCrate.png`
  - totes and buckets
- **Held in the kit.** The kit's own deck lobster (plain and banded), rock crab, green crab, held lobster and lobster crate are on its hold list (`lib/plan.cjs`). It still draws them on its review sheet, but no picture, sidecar, set-piece row or fixture of them is in `Assets/`.

**Backlog item:** deck work art, catch, crates and pot buoys
**Pillar(s) served:** P1 Sea Has Moods, P5 Cozy but with Teeth
**Owning role:** art-pipeline

## Sizes and pivots
- **Buoy marks:** 10 x 32 px, the deck-loop buoy's own cell and pivot (5,30). They stay in their own folder: main's `DeckGear/Buoys/<scheme>.png` are the deck-loop kit's baked sheets, pinned by its recipes and contract and used by no data, so they are not written over.
- **Eight-facing pot:** 0.9 x 0.55 x 0.40 m; the pivot is the ground under the middle of the pot. No scene or data uses it yet.

## For a later art pass: the crate
To come back as the open, half, full and two-high states of main's crate, the held crate has to be redrawn at main's size: 0.72 x 0.56 x 0.40 m instead of 0.9 x 0.6 x 0.35 m, with main's lid line, lighter wood and eight true 40 degree turntable facings instead of the squashed 2:1 diagonals. Then it reads as main's crate opened and can return as the wharf set pieces `prop.lobster_crate` and `prop.lobster_crate_stack`.

## How I tested
- Merged with main: no conflicts.
- `node docs/art/rigs/deck-catch-kit/checks/check-kit.cjs`: 909 checks, 0 failed (28 pictures). The check re-runs the bake and holds every written file to it byte for byte.
- `bake.cjs` is reproducible; `review/contact-sheet.cjs` still draws every held piece, and its picture is unchanged.
- `git diff main -- Assets/_Project/Art/Fishing` is empty.
- EditMode, focused on the sprites near this and all content validation: 1356 tests in 43 classes, 1351 passed, 0 failed, 5 skipped (ignored on main: one in `LobsterPotCompositionTests`, four in `StPetersContentValidationTests`). It includes `TrapKitArtTests`, `CatchStorageSheetSliceTests`, `CatchItemLibraryPass2Tests`, `CatchPass2KitTests`, `LobsterPotCompositionTests`, `SetPieceDefTests`, `DefIdentityContractTests`, `DefIdentityLedgerTests` and every content-validation class.
- An independent dot count finds 0 single-pixel dots in every written picture.
- The word "bucket" is used throughout; the other word does not appear anywhere in the kit.
- Pictures:
  - `Evidence~/deck-catch-overlap/today-vs-new-1x.png` and `...-3x.png`: what this change adds, with today's pot on the left for comparison.
  - `main-left-change-right-1x.png` and `...-3x.png`: the comparison the choices were made from.

## Definition of Done (check all; see coordination.md §3)
- [x] Meets the backlog item's acceptance criteria (the lead's choices applied)
- [x] Obeys the ten project rules
- [x] Tests pass locally (kit checks and focused EditMode; full EditMode left to CI)
- [x] If `Data/` changed: content-validation test passes
- [x] No stray files (`Library/`, builds, secrets); new binaries are LFS-tracked
- [x] Docs updated in this PR (kit README: the decisions and the hold)
- [x] Leaves a working, playable build (no existing picture or reference changes)

## Notes for reviewers
- **The eight-facing pot is the same grey design** that was turned down for the pot on deck. It reads more like a weathered metal hut than a wooden pot, and from N and S it reads like a flat-topped crate. It is kept as an unused set piece so it can be judged beside today's pot (top two rows of the picture). Dropping it is one line on the kit's hold list.
- **Pot with catch:** it differs from the empty pot only by a little olive inside.

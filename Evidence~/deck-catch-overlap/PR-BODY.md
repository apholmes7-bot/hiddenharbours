## What & why
A deck catch kit (`docs/art/rigs/deck-catch-kit`), applied with the project lead's row-by-row choices. It draws:
- the held lobster (also banded), with and without the player's hand
- a wooden lath lobster pot
- one pot-buoy mark per fisher

All in flat stepped tones, no outline, no dots, day only.

- **Taken, written over main's own files.** Where main already draws the thing, the kit's bake writes the new pixels into main's file. Each sheet keeps its size, cells and pivots, and its `.meta` and GUID are untouched, so no scene, prefab or data reference moves:
  - `Fishing/Storage/Crust2Held_lobster.png`: the held lobster, for the player and the fishers.
  - `Fishing/PotWood.png`, `PotWoodWet.png`: the pot on deck.
- **Taken, new files.** These have no counterpart on main:
  - the held lobster pictures with the player's hand, plain and banded
  - the eight-facing pot and its set-piece row `prop.lobster_pot`
  - the buoy marks, including three new fishers' schemes
- **Kept as today: the deck lobster and crabs.** `Fishing/LobsterDeck.png`, `RockCrabDeck.png`, `GreenCrabDeck.png` and the laid `Fishing/Storage/CatchItem2_lobster.png` and `CatchItem2_crab.png` are main's, byte for byte. The kit's true-size deck lobster, banded deck lobster, rock crab and green crab are on its hold list (`lib/plan.cjs`): still drawn on the review sheet, not written to `Assets/`.
- **Kept as today: the lobster crate.** Main's `Fishing/DeckCrate.png` stays the crate. The kit's own crate and its two-high stack are on the same hold list; no picture, set-piece row or fixture for them is in `Assets/`.
- **No change.** Totes and buckets stay main's.

**Backlog item:** deck work art, catch, crates and pot buoys
**Pillar(s) served:** P1 Sea Has Moods, P5 Cozy but with Teeth
**Owning role:** art-pipeline

## Sizes and pivots against main
Every replaced sheet keeps main's size, cells and pivots exactly. What is drawn inside them differs:
- **Held lobster:** the grip sits on the old grip (32,16). Facings N, NE, E and SE hold the lobster head right; S, SW, W and NW hold it head left.
- **Pot:** now the south-west view, 0.9 m long against the old 1.0 m front-on drawing. Its bottom edge sits on the old foot line (pivot 22,32), so it stands where the old pot stood. From the long side the arched top read as a flat-topped chest, too close to a crate.
- **Buoy marks:** they stay in their own folder. Main's `DeckGear/Buoys/<scheme>.png` are the deck-loop kit's baked sheets, pinned by its recipes and contract and used by no data, so they are not written over.

## For a later art pass: the crate
To come back as the open, half, full and two-high states of main's crate, the held crate has to be redrawn at main's size: 0.72 x 0.56 x 0.40 m instead of 0.9 x 0.6 x 0.35 m, with main's lid line, lighter wood and eight true 40 degree turntable facings instead of the squashed 2:1 diagonals. Then it reads as main's crate opened and can return as the wharf set pieces `prop.lobster_crate` and `prop.lobster_crate_stack`.

## How I tested
- Merged with main: no conflicts.
- `node docs/art/rigs/deck-catch-kit/checks/check-kit.cjs`: 1104 checks, 0 failed (36 pictures). The check re-runs the bake and holds every written file to it byte for byte, the three replaced sheets included.
- `bake.cjs` is reproducible; `review/contact-sheet.cjs` still draws every held piece, and its picture is unchanged.
- The replaced sheets' `.meta` files are byte-identical to main's, and the five kept sheets are byte-identical to main's.
- EditMode, focused on the sprites this touches and all content validation: 1356 tests in 43 classes, 1351 passed, 0 failed, 5 skipped (ignored on main: one in `LobsterPotCompositionTests`, four in `StPetersContentValidationTests`). It includes `TrapKitArtTests`, `CatchStorageSheetSliceTests`, `CatchItemLibraryPass2Tests`, `CatchPass2KitTests`, `LobsterPotCompositionTests`, `SetPieceDefTests`, `DefIdentityContractTests`, `DefIdentityLedgerTests` and every content-validation class.
- An independent dot count finds 0 single-pixel dots in every written picture and replaced sheet.
- The word "bucket" is used throughout; the other word does not appear anywhere in the kit.
- Pictures:
  - `Evidence~/deck-catch-overlap/today-vs-new-1x.png` and `...-3x.png`: just what changes, today on the left, new on the right.
  - `main-left-change-right-1x.png` and `...-3x.png`: the comparison the choices were made from.

## Definition of Done (check all; see coordination.md §3)
- [x] Meets the backlog item's acceptance criteria (the lead's choices applied)
- [x] Obeys the ten project rules
- [x] Tests pass locally (kit checks and focused EditMode; full EditMode left to CI)
- [x] If `Data/` changed: content-validation test passes
- [x] No stray files (`Library/`, builds, secrets); new binaries are LFS-tracked
- [x] Docs updated in this PR (kit README: the decisions, the replacements, the hold)
- [x] Leaves a working, playable build (no reference moves)

## Notes for reviewers
What reads wrong, or differently, in the pictures:
- **Pot:** the new pot reads grey, more like weathered metal or a hooped shelter than wood, next to today's brown pot. The wet pot differs from the dry one only by a little olive inside; today's wet pot shows weed and drips.
- **Held lobster:** at true size it reads as a small green arch; the claws and tail are hard to make out, and head left and head right look alike. It is one side-on picture per side, not eight views.
- **Editor baker:** `CatchPass2StorageBaker` still writes the old held sheet. Running it would put the old picture back; the kit's check would then fail and catch it.

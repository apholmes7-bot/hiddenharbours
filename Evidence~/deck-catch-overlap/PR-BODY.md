## What & why
A deck catch kit (`docs/art/rigs/deck-catch-kit`), applied with the project lead's row-by-row choices. It draws:
- live lobster (also banded), rock crab and green crab at true size
- the held lobster
- a wooden lath lobster pot
- one pot-buoy mark per fisher

All in flat stepped tones, no outline, no dots, day only.

- **Taken, written over main's own files.** Where main already draws the thing, the kit's bake writes the new pixels into main's file. Each sheet keeps its size, cells and pivots, and its `.meta` and GUID are untouched, so no scene, prefab or data reference moves:
  - `Fishing/LobsterDeck.png`, `RockCrabDeck.png`, `GreenCrabDeck.png`: the player's deck work.
  - `Fishing/Storage/CatchItem2_lobster.png`, `CatchItem2_crab.png`: the laid catch.
  - `Fishing/Storage/Crust2Held_lobster.png`: the held lobster, for the player and the fishers.
  - `Fishing/PotWood.png`, `PotWoodWet.png`: the pot on deck.
- **Taken, new files.** These have no counterpart on main:
  - the per-heading deck catch pictures and the banded lobster
  - the held lobster with the player's hand
  - the eight-facing pot and its set-piece row `prop.lobster_pot`
  - the buoy marks, including three new fishers' schemes
- **Held back.** The new lobster crate and its two-high stack. Main's `Fishing/DeckCrate.png` stays the crate. The kit still draws them (hold list in `lib/plan.cjs`), but no picture, set-piece row or fixture for them is in `Assets/`.
- **No change.** Totes and buckets stay main's.

**Backlog item:** deck work art, catch, crates and pot buoys
**Pillar(s) served:** P1 Sea Has Moods, P5 Cozy but with Teeth
**Owning role:** art-pipeline

## Sizes and pivots against main
Every replaced sheet keeps main's size, cells and pivots exactly. What is drawn inside them differs:
- **Deck animals:** now true size (the lobster about 0.38 m with claws), much smaller than the 48 px drawings they replace. Each picture's ground point sits on the cell pivot.
- **Held lobster:** the grip sits on the old grip (32,16). Facings N, NE, E and SE hold the lobster head right; S, SW, W and NW hold it head left.
- **Pot:** now the south-west view, 0.9 m long against the old 1.0 m front-on drawing. Its bottom edge sits on the old foot line (pivot 22,32), so it stands where the old pot stood. From the long side the half-round top read as a flat box, too close to a crate.
- **Buoy marks:** they stay in their own folder. Main's `DeckGear/Buoys/<scheme>.png` are the deck-loop kit's baked sheets, pinned by its recipes and contract and used by no data, so they are not written over.

## For a later art pass: the crate
To come back as the open, half, full and two-high states of main's crate, the held crate has to be redrawn at main's size: 0.72 x 0.56 x 0.40 m instead of 0.9 x 0.6 x 0.35 m, with main's lid line, lighter wood and eight true 40 degree turntable facings instead of the squashed 2:1 diagonals. Then it reads as main's crate opened and can return as the wharf set pieces `prop.lobster_crate` and `prop.lobster_crate_stack`.

## How I tested
- Merged with main: no conflicts.
- `node docs/art/rigs/deck-catch-kit/checks/check-kit.cjs`: 1657 checks, 0 failed (60 pictures). The check re-runs the bake and holds every written file to it byte for byte, the eight replaced sheets included.
- `bake.cjs` is reproducible.
- `review/contact-sheet.cjs` still draws the held crate, and its picture is unchanged.
- The replaced sheets' `.meta` files are byte-identical to main's. The tests that read these sheets check cell size, count and pivot, which are unchanged:
  - `TrapKitArtTests`
  - `CatchStorageSheetSliceTests`
  - `CatchItemLibraryPass2Tests`
- An independent dot count finds 0 single-pixel dots in all 60 pictures and all 8 replaced sheets.
- The word "bucket" is used throughout; the other word does not appear anywhere in the kit.
- Pictures:
  - `Evidence~/deck-catch-overlap/today-vs-new-1x.png` and `...-3x.png`: just what changes, today on the left, new on the right.
  - `main-left-change-right-1x.png` and `...-3x.png`: the comparison the choices were made from.
- **Not run:** content validation, the tests that touch these sprites, and the full EditMode suite. They need an editor, and three were already running on the machine (the limit). They are owed before merge, from CI or a freed editor.

## Definition of Done (check all; see coordination.md §3)
- [x] Meets the backlog item's acceptance criteria (the lead's choices applied)
- [x] Obeys the ten project rules
- [ ] Tests pass locally (kit checks pass; EditMode not run, see above)
- [ ] If `Data/` changed: content-validation test passes (not run, see above)
- [x] No stray files (`Library/`, builds, secrets); new binaries are LFS-tracked
- [x] Docs updated in this PR (kit README: the decisions, the replacements, the hold)
- [x] Leaves a working, playable build (no reference moves; EditMode owed)

## Notes for reviewers
What reads wrong, or differently, in the pictures:
- **Deck animals:** the six crawl frames all hold one still picture (the kit draws no crawl cycle), so keepers on deck no longer crawl. Rear and defend show the head-on view instead of a raised-claw pose, so the nip beat loses its claws-up picture.
- **Green crab:** at true size it is a 5 x 4 px fleck on deck.
- **Wet pot:** it differs from the dry one only by a little olive inside. The old wet pot showed weed and drips.
- **Held lobster:** it is one side-on picture per side (left or right), not eight views.
- **Editor bakers:** two editor bakers still write the old pictures: `CoastSpeciesBaker` (`GreenCrabDeck.png`) and `CatchPass2StorageBaker` (the laid and held sheets). Running either would put the old pictures back; the kit's check would then fail and catch it.

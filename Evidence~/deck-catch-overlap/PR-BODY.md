## What & why
A deck catch kit (`docs/art/rigs/deck-catch-kit`):
- live lobster (eight headings, also banded), rock crab and green crab at true size on deck
- the lobster in the player's hand, with and without the hand
- a slatted lobster crate (empty, half, full, two high)
- a wooden lath lobster pot (empty, with catch)
- one pot-buoy mark per fisher

All in flat stepped tones, no outline, no dots, day only. That is 92 pictures and three set-piece rows (`prop.lobster_crate`, `prop.lobster_crate_stack`, `prop.lobster_pot`), one per file, each with a stable id and its identity fixture.

**This change overlaps pictures main already has, and the choice between them is left to the project lead.** Nothing of main's is edited, and nothing in this change is wired into gameplay data yet. Landing it alone changes no picture in the game.

**Backlog item:** deck work art, catch, crates and pot buoys
**Pillar(s) served:** P1 Sea Has Moods, P5 Cozy but with Teeth
**Owning role:** art-pipeline

## The overlaps (main on the left, this change on the right)
`Evidence~/deck-catch-overlap/main-left-change-right-1x.png` and `...-3x.png` show one row per overlapping thing, on the dory's deck tone. The single-pixel dot counts below are pixels that differ from all eight neighbours; this change has none.

1. **Catch on deck.** Main has two versions.
   - The player's deck uses `Fishing/LobsterDeck.png`, `RockCrabDeck.png` and `GreenCrabDeck.png`: 48 px frames, keylined, cooked red, about 1.5 m on deck, 270 / 143 / 34 dots.
   - The fishers' boats use `Fishing/Storage/CatchItem2_lobster.png` and `CatchItem2_crab.png`: true size, a few dots.
   - This change: true size, live olive, eight headings for the lobster and four for the crabs, no dots.
2. **Lobster crate.**
   - Main: `Fishing/DeckCrate.png`, lid on, lighter new wood, 0.72 x 0.56 x 0.40 m, eight turntable facings, 40 dots. It is wired on all four pot days.
   - This change: open top, empty / half / full, two high, greyer weathered wood, 0.9 x 0.6 x 0.35 m. Its diagonal facings step depth 2:1, about a fifth shallower than main's turntable.
3. **Totes, buckets and crates.**
   - Main: totes (`Storage/Tote_*`), buckets (`Storage/Bucket_tote_*`) and a generic `Sprites/Crate.png`.
   - This change draws no tote or bucket. Its crate is for lobster (the catch seen through the slats), which keeps to the standing rule: crate for lobster and crab, tote for clams, mussels and oysters.
   - The overlap is only crate against crate (row 2).
4. **Pot buoys and floats.**
   - Main: the deck-loop buoys `Sprites/DeckGear/Buoys/<scheme>.png` (eight facings each, 16 dots each), `Fishing/LobsterBuoys.png` (keylined) and `Fishing/PotFloats.png` (the floats on the water).
   - This change: one mark per fisher, one facing, in the deck-loop buoy's cell. Seven schemes are kept, SideDragger is recoloured off the player's colours, and three are new: StPetersRose, ChiassonPurple, SamsonLime. There is also a Player mark for comparison.
   - This change draws no float on the water, so the "pot floats drawn 2x" rule is untouched.

Two more overlaps that are not in the four named:

5. **Lobster pot.**
   - Main: `Fishing/PotWood.png`, in use, front-on, keylined, 13 dots. Also `Sprites/DeckGear/Traps/wood.png`: eight facings, 342 dots, used by no data.
   - This change: eight facings, flat, no dots.
6. **Lobster in hand.**
   - Main: `Storage/Crust2Held_lobster.png`, the fishers' held catch, 7 dots.
   - This change: the lobster in the player's hand, left and right, plus bare-grip versions for any carrier.

## What is new, with no overlap
- **The banded lobster** and the **three new fishers' buoy marks** (and the Player mark). Main has no picture for any of them.
- **The lobster pot** is in practice also free to land. Main's pot in use is keylined, and its eight-facing one is dotted and used by no data, so landing this pot replaces nothing until `LobsterTrap.asset` is pointed at it.
- The open crate states and the two-high stack are new as *states*, but they are a second crate style. They only make sense if the lead keeps this change's crate.

**Can it be split? Yes, by the kit's own plan.** Every picture, Def and check comes from the one list in `lib/plan.cjs`. Removing a group from that list and re-running `bake.cjs` and `check-kit.cjs` yields a smaller, self-consistent kit. A natural split:
- **(A) now:** lobster pot, buoy marks, banded lobster.
- **(B) after the lead chooses:** deck lobster and crabs, the held lobster, and the crates.

I did not make the split, because the lead has not chosen yet.

## How I tested
- Merged with main: no conflicts. Every file in the change is new. No scene or prefab is touched. PNGs are LFS, and every file has its `.meta`.
- `node docs/art/rigs/deck-catch-kit/checks/check-kit.cjs`: 2599 checks, 0 failed. On a fresh Windows checkout it first shows 17 rows failing on CRLF line endings only. After the bake re-writes the text at LF they pass, and `git` sees no change.
- `node docs/art/rigs/deck-catch-kit/bake.cjs`: byte-identical. The kit is reproducible.
- An independent dot count: 0 in all 92 pictures. The ids `prop.lobster_crate`, `prop.lobster_crate_stack` and `prop.lobster_pot` are not used anywhere on main.
- Not verified: no EditMode tests were run locally (identity fixtures, set-piece content tests). CI runs them.

## Definition of Done (check all; see coordination.md §3)
- [ ] Meets the backlog item's acceptance criteria (waits on the lead's choice for rows 1, 2, 4 and 6)
- [x] Obeys the ten project rules
- [ ] Tests pass locally (kit checks pass; EditMode left to CI)
- [ ] If `Data/` changed: content-validation test passes (left to CI)
- [x] No stray files (`Library/`, builds, secrets); new binaries are LFS-tracked
- [x] Docs updated in this PR (kit README, which already lists these duplicates)
- [x] Leaves a working, playable build

## Notes for reviewers
For the project lead to choose, row by row, from the side-by-side picture. The kit README's "Duplicates on main" and "Changes owed" sections list the data wiring each choice needs (deck rules, pot-day float colours, boat-owner buoy schemes).

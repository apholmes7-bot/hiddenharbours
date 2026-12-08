## What & why
Nothing is left to land from this change. Recommend closing it.

It brought the Nine Mile Creek town bridge, the river walls, the Falls deck and water, the bank stairs, the boardwalk spurs and lamps, plus twelve more boardwalk and river-deck pictures. Main has since baked the same kit:
- 28 pictures (bridge, 13 river walls, Falls deck and landing, Falls water, lookout bench, rail and sign, bank stairs, boardwalk lamps, north spurs, wall stairs) are byte-identical on main, metas included.
- The other 12 (`nmc_town_north_*`, `nmc_town_south_*`, `nmc_river_deck`) are the ones main deliberately held back, and they still break the look rules:
  - The boardwalk decks carry a scattered dot texture on every plank (no dots or dither).
  - The river deck paints its string lights as lit bulbs in the day picture. The night look belongs on its own sheet.

  Landing them would re-add exactly what main kept out.

Merged on top of the previous wharf change (itself wholly on main), taking main's side in all 31 conflicts and dropping the 12 held pictures, the branch differs from main by zero files.

**Backlog item:** key scenes, Nine Mile Creek bridge and Falls art
**Pillar(s) served:** P3 Living Working Coast
**Owning role:** art-pipeline

## How I tested
- `git diff main <merged branch>`: no files.
- `node docs/art/rigs/nmc-key-scenes-bake/checks/check-bake.cjs`: 49/49 PASS.
- Contact picture of main's 28 bridge and Falls pictures: `Evidence~/nmc-bridge-falls/contact-main-bridge-falls-2x.png`. Flat tones, no keylines, reads correctly.
- The held pictures from this change at 4x, showing the dots and the lit bulbs: `Evidence~/nmc-bridge-falls/held-boardwalk-and-river-deck-4x.png`.

## Definition of Done (check all; see coordination.md §3)
- [x] Obeys the ten project rules
- [x] No stray files; binaries LFS-tracked
- [x] Leaves a working, playable build (no change against main)

## Notes for reviewers
Close without merging. The boardwalk and river deck need a re-bake by their script, without the plank dots and with the bulbs unlit by day, before they come back as a new change. A branch that makes the bridge walkable and adds roads may later touch the same boardwalk pictures and the bridge bake record. This change now lands nothing, so the two do not collide.

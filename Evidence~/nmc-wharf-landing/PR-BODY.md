## What & why
This change is now wholly on main and there is nothing left to land. Recommend closing it.

It brought the Nine Mile Creek wharf's sign lamps, the landing's pieces in flat stepped tones, the restaurant's neon OPEN glow sheet, and lamp kind and era records. A later change on main re-baked the same kit with the same result:
- Every picture, `.meta` and set-piece asset in this change is byte-identical on main.
- The only files that differed were the eight that conflicted. In each, main carries the newer state: the restaurant's era is `contemporary` (ruled, so its OPEN sign may be neon), and the set-pieces script also draws the town bridge and Falls pieces.

Merged with main, taking main's side in all eight, the branch differs from main by zero files.

**Backlog item:** key scenes, Nine Mile Creek wharf and landing art
**Pillar(s) served:** P3 Living Working Coast
**Owning role:** art-pipeline

## How I tested
- `git diff main <merged branch>`: no files.
- `node docs/art/rigs/nmc-set-pieces-kit/checks/bake-sheets.cjs --check`: 47/47 with the text outputs at LF. With the Windows checkout's CRLF it shows 7 text rows failing, the known line-ending effect; every picture passes.
- Contact picture of the wharf and landing sheets: `Evidence~/nmc-wharf-landing/contact-2x.png`.

## Definition of Done (check all; see coordination.md §3)
- [x] Obeys the ten project rules
- [x] No stray files; binaries LFS-tracked
- [x] Leaves a working, playable build (no change against main)

## Notes for reviewers
Close without merging.

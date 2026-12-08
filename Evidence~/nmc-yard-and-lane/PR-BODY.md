## What & why
Yard and lane pieces for the house yards: a 1 m flagstone footpath, a 3 m gravel lane, gravel parking pads, a white picket fence with posts and a gate, privet and low box hedges, and post boxes. The path, lane, fence and hedges run both ways, with bends, junctions, corners and ends. Every piece is drawn by the kit's own script (`docs/art/rigs/yard-and-lane-kit`) in flat stepped tones, with no outlines and no night pictures (no piece has a lamp or a window). There are 61 pictures and 55 Defs: 54 `PropPieceDef` plus one `PropPieceKitDef`, one per file, each with a stable `id`.

**Backlog item:** key scenes, yard and lane pieces
**Pillar(s) served:** P3 Living Working Coast
**Owning role:** art-pipeline

## How I tested
- Merged with main: no conflicts. Every file in the change is new.
- `node docs/art/rigs/yard-and-lane-kit/checks/check-kit.cjs`: 2099 checks, 0 failed. This includes no specks, texture in flat cells 2 x 2 px or larger, no darker verge onto grass, one pixel size, upright north-south pieces, joins with the delivered east-west rows, unique ids and GUIDs, and metas.
- `node docs/art/rigs/yard-and-lane-kit/bake.cjs` re-run on the merged tree: byte-identical output. The bake is reproducible, and nothing on main moved its inputs.
- An independent speck count found no opaque pixel that differs from all four neighbours, and no semi-transparent pixel, in any of the 61 pictures. The same count finds 34 such pixels on main's old campground tent pad, so it does catch speckle.
- Pictures:
  - `Evidence~/nmc-yard-and-lane/contact-3x.png`: every picture.
  - `Evidence~/nmc-yard-and-lane/runs-tiled-3x.png`: every run piece repeated four times each way. The flagstones, hedges, lane and fence join with no visible seam.
  - `Evidence~/nmc-yard-and-lane/gravel-lane-8x.png`: the gravel is flat 2 x 2 to 4 x 2 px pebbles in two tones on a plain base, with darker wheel bands. No single-pixel dots.
  - `Evidence~/nmc-yard-and-lane/yard-gate-4x.png`: the kit's own test yard; the gate sits cleanly between its posts.
- No scene or prefab is touched. PNGs are LFS, and every file and folder has its `.meta`.
- Not verified: no EditMode tests were run locally (the Def identity fixtures, the content validator). CI runs them.

## Definition of Done (check all; see coordination.md §3)
- [x] Meets the backlog item's acceptance criteria
- [x] Obeys the ten project rules
- [ ] Tests pass locally (kit checks pass; EditMode left to CI)
- [ ] If `Data/` changed: content-validation test passes (left to CI)
- [x] No stray files (`Library/`, builds, secrets); new binaries are LFS-tracked
- [x] Docs updated in this PR (kit README)
- [x] Leaves a working, playable build

## Notes for reviewers
- The gravel reads as scattered small pebbles. That is within the rules (no single-pixel dots, cells 2 px or more), but busier than the large two-tone patches the campground tent pads now use. Say if the lane should be calmer.
- The privet hedge's east-west run has a one-pixel dark soil line along its foot. It copies the delivered Shore Lane privet row exactly, so the two join.
- The hedge and picket joins are drawn to match rows from two other open changes (the Shore Lane kit and the main street town props). If either of those rows changes before landing, the join needs a re-check.
- Main already has a different picket panel and fence pieces in `Sprites/Yard` (the St Peters yard kit). This kit's picket is the Nine Mile Creek one. Both can coexist; they are separate kits.

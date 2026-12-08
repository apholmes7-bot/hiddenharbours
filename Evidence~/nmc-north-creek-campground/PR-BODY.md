## What & why
This brings the Nine Mile Creek north creek and campground key-scene sprites into the flat-tone look and keeps their lights to the scene's era:
- Everything is re-baked by the kits' own scripts.
- Tent-pad gravel becomes two-tone patches (no pixel dots).
- The trailer rig gains an opt-in flat mode, so the rounded campers lose their dither.
- Night pictures light window glass only. The game places the lamps from the recorded data, so the painted lamp and fire glows are dropped.
- The comfort station gets its sign boards and gooseneck lamps on a porch beam.
- Each building records its era, and its lamps keep to it.

**Backlog item:** key scenes, Nine Mile Creek north creek and campground art
**Pillar(s) served:** P3 Living Working Coast
**Owning role:** art-pipeline

## How I tested
Merged with main, then re-baked:
- The five conflicts were all set-piece pin files: the today and contract records, and the intake test's script hashes. I took main's side in each, then re-ran the set-pieces bake on the merged scripts so every pin matches the merged source.
- Main's newer set pieces (flat tones on docks, benches, picnic tables, fire ring, site lights and posts) moved the bridge and Falls manifests' pins. They also changed 14 north creek and campground sprites that are drawn from those set pieces. All were re-baked by script, and the new sprites have the same sizes and pivots. Before and after: `Evidence~/nmc-north-creek-campground/rebake-before-after-3x.png`. The re-bake removes the plank and roof speckle the branch's copies still carried.

Kit checks (node, no Unity):
- `node docs/art/rigs/north-creek-bake/checks/check-bake.cjs`: 26/26
- `node docs/art/rigs/campground/checks/check-kit.cjs`: 26/26
- `node docs/art/rigs/nmc-key-scenes-bake/checks/check-bake.cjs`: 49/49
- `node docs/art/rigs/nmc-set-pieces-kit/checks/bake-sheets.cjs --check`: 47/47
- The intake test's 24 pinned script hashes all match the tree.

Review:
- No scene, prefab or asset file changed. PNGs are LFS. Every sprite keeps its `.meta`.
- The 19 removed glow sprites are referenced by no scene, prefab or asset. The three new camper glows have fresh GUIDs, and no GUID repeats in the folder.
- The trailer rig change is opt-in (`flat`). The default render is unchanged, so the player camper recipes move only their rig hash.

Pictures:
- `Evidence~/nmc-north-creek-campground/contact-north-creek-1x.png`: all 42 sprites
- `Evidence~/nmc-north-creek-campground/contact-campground-1x.png`: all 85 sprites
- `Evidence~/nmc-north-creek-campground/main-vs-branch-campground-4x.png`: tent pad, campers and dome against main

Not verified: the EditMode tests that read these files (the set-piece intake, creek and camp sprites, rig catalogue and dwelling rig fleet tests) were not run locally. CI is the runner for them.

## Definition of Done (check all; see coordination.md §3)
- [x] Meets the backlog item's acceptance criteria
- [x] Obeys the ten project rules
- [ ] Tests pass locally (kit checks pass; EditMode left to CI)
- [x] If `Data/` changed: content-validation test passes (no `Data/` change)
- [x] No stray files (`Library/`, builds, secrets); new binaries are LFS-tracked
- [x] Docs updated in this PR (kit READMEs)
- [x] Leaves a working, playable build

## Notes for reviewers
- Some single-pixel speckle remains on the house roof eaves and siding, and as rivet dashes on the trailers. Main's copies have it too, so this change does not introduce it. It is a follow-up for the house and trailer scripts.
- The fire ring and the string of site lights still show a flame and bulbs in the day picture, as before.
- `KeyScenes/TownBridge/TownBridge.bake.json` changes by one pin line. A branch placing the bridge may touch the same file, which would be a trivial conflict.

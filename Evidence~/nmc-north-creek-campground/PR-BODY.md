## What & why
This brings the Nine Mile Creek north creek and campground key-scene sprites into the flat-tone look and keeps their lights to the scene's era:
- Everything is re-baked by the kits' own scripts.
- Tent-pad gravel becomes two-tone patches (no pixel dots).
- The trailer rig gains an opt-in flat mode, so the rounded campers lose their dither.
- Night pictures light window glass only. The game places the lamps from the recorded data, so the painted lamp and fire glows are dropped.
- Each building records its era, and its lamps keep to it.

It also brings in the restaurant, plaza and campground replacement buildings (the missing buildings kit):
- The comfort station, the tennis court and the trailers at a6, a10 and a24 take that kit's flat-toned pictures.
  - They keep this branch's file names, metas, GUIDs and sprite ids, so the scene's references hold.
  - The campground bake reads those five pictures instead of drawing its own (`drawnElsewhere`). It takes the court's floodlights from the replacement's sidecar.
  - The court's era is contemporary.
  - a10 and the court show no lit glass, so the a10 glow goes. The comfort station gains a glow.
- The restaurant and bar, the cannery lofts, the walk-up and the coastal terrace come as pictures, sidecars and set piece rows.
  - Their rows are buildings in scenes the key scene step does not place yet, so they touch no scene.

**Backlog item:** key scenes, Nine Mile Creek north creek and campground art; the restaurant, plaza and campground buildings
**Pillar(s) served:** P3 Living Working Coast
**Owning role:** art-pipeline

## Scene
- The art and record changes ask the key scene pieces step (21) for a different campground and north creek than `NineMileCreek.unity` holds.
- Dry run on this branch:
  - campground: 252 documents deleted, 88 edited, 32 added
  - north creek: 16 deleted, 28 edited, 0 added
  - landing, shore lane, south shore: none
- What it is: the 63 window-glow lights of the dropped tent, fire, site-light and court glows go, and 8 come back for the new camper and comfort station glass. Lamp heights and positions move to the recorded lamps, and the court's floodlights move under the drawn heads. The north creek loses its lamp post and lawn ring glows.
- A trial apply leaves a second plan empty. With it, `NmcKeyScenePiecesTests` and the full EditMode suite pass. The scene is applied and committed in this PR only after the plates are reviewed: `Assets/_Project/Scenes/NineMileCreek.unity` (the `NmcKeyScene_nmc_campground` and `NmcKeyScene_nmc_north_creek` roots only).

## How I tested
Kit checks (node, no Unity):
- `node docs/art/rigs/north-creek-bake/checks/check-bake.cjs`: 26/26
- `node docs/art/rigs/campground/checks/check-kit.cjs`: 26/26
- `node docs/art/rigs/nmc-missing-buildings-kit/checks/check-kit.cjs`: 344 checks, re-bake byte-identical

EditMode, with the trial-applied scene:
- key scene pieces and fittings, night colour, content validation, creek and camp sprites, set piece intake, Def identity: 910 passed, 0 failed
- the full suite: 25,743 passed, 298 skipped, 1 failed. The failure was the main street and plaza kit's pin of the set pieces script, which this branch changes. It was re-pinned by that kit's own bake: pictures unchanged, its check 41/41.

Review:
- PNGs are LFS. Every kept sprite keeps its `.meta`.
- The removed glows and the removed duplicate copies in the missing buildings folder are referenced by no scene, prefab or asset.

## Definition of Done (check all; see coordination.md §3)
- [x] Meets the backlog item's acceptance criteria
- [x] Obeys the ten project rules
- [ ] Tests pass locally (they pass with the scene applied; the scene is committed after review)
- [x] If `Data/` changed: content-validation test passes
- [x] No stray files (`Library/`, builds, secrets); new binaries are LFS-tracked
- [x] Docs updated in this PR (kit READMEs)
- [x] Leaves a working, playable build

## Notes for reviewers
- The night court is dimmer and more even than before. The floods stand at the fence corners and the middle of the court stays darker.
- The comfort station's three window glows throw a bright pool on the ground in front of it at night.
- The trailers' and the comfort station's recorded lamps are still the rigs' (a few pixels from where the replacements draw them). The manifest's pixel positions for the court's floods are mirrored north to south, because the bake's projection turns a sidecar light by the row's facing and the scene step does not.

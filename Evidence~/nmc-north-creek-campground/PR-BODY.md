## What & why
This places the re-baked Nine Mile Creek north creek and campground in the scene, and makes them read at night.

**The art (re-baked by the kits' own scripts):**
- The sprites move to the flat-tone look:
  - Tent-pad gravel becomes two-tone patches (no pixel dots).
  - The trailer rig gains an opt-in flat mode, so the rounded campers lose their dither.
- Night pictures light window glass only. The game places the lamps from the recorded data, so the painted lamp and fire glows are dropped.
- Each building records its era, and its lamps keep to it.
- The restaurant, plaza and campground replacement buildings (the missing buildings kit) come in:
  - The comfort station, the tennis court and the trailers at a6, a10 and a24 take that kit's flat-toned pictures. They keep this branch's file names, metas, GUIDs and sprite ids, so the scene's references hold.
  - The campground bake reads those five pictures instead of drawing its own (`drawnElsewhere`), and takes the court's floodlights from the replacement's sidecar.
  - The restaurant and bar, the cannery lofts, the walk-up and the coastal terrace come as pictures, sidecars and set piece rows. The key scene step does not place their scenes yet, so they touch no scene.

**The night lights.** At 23:00 the ground pools showed but no window glass was lit, and some lights read badly. Each fault, its cause and its fix:
1. **No lit panes on the campers, the comfort station and the creek houses.**
   - Cause: the bakes ship a glass-only lit-window overlay per building (`*_glow.png`). The key scene step (21) only used it to place window-spill pools on the ground, and never drew it.
   - Why it reads dark: the day/night look is a whole-frame multiply at sorting order about 32760, so anything drawn under it goes dark. Store fronts and lit signs draw their lit pictures above it.
   - Fix: a new `NightGlass` component shows the overlay from dusk to dawn at the top sorting order. It is pinned in depth between the ground pools and the lamp glows, as lit signs are. Step 21 places one hidden `litGlass` child per building that has an overlay.
2. **Bright pool in front of the comfort station.**
   - Cause: a window spill sat between the two door lamps, stacking three pools.
   - Fix: a spill within `WindowGlowLampClearanceMetres` (2.5 m) of one of the building's own lamps is no longer placed.
3. **Blue tarp at site a9 glowing white.**
   - Cause: the pop-up's porch lamp and a window spill both pooled on it, and pools have no height test.
   - Fix: the same clearance rule drops the spill, and the tarp reads blue-grey.
4. **Tennis court dim in the middle.**
   - Cause: every flood stands about 10 m from the middle of the court, but reached only 9 m.
   - Fix: each flood now reaches the nearest pole across the court (13.3 m). Its strength scales by the ratio of the two pool areas (0.7 to 0.321), so the court is lit evenly without blowing out.
5. **Creek window pools apart from the houses.**
   - Cause: a spill stood at the lowest drawn pixel below its window, and the creek house pictures include their terraces, gardens and shore.
   - Fix: it now stands at the nearest front face of the building's own wall blocks below the window (`WindowGlowFootAtWalls`), and keeps the old foot where there is no block.

All three new tunables live in `KeySceneFittings.asset`.

**Not changed, causes only:**
- The daytime speckle on the sand is the ground layer's own texture grain and flower dots, not the key scene pictures.
- The flat shadow slabs come from the runtime sun shadow: every placed sprite gets a `SpriteShadow` that casts its whole outline (roof, awning, table) as one shape north of its foot.

**Backlog item:** key scenes, Nine Mile Creek north creek and campground art; the restaurant, plaza and campground buildings
**Pillar(s) served:** P1 Sea Has Moods, P3 Living Working Coast
**Owning role:** art-pipeline

## Scene
- Touched: `Assets/_Project/Scenes/NineMileCreek.unity`, written only by the key scene pieces step (21). No prefab changes.
- After the merge with main, the scene was main's, re-planned and applied by step 21. The second plan is empty.

| Root | Documents deleted | Edited | Added |
|---|---|---|---|
| campground | 272 | 108 | 64 |
| north creek | 16 | 51 | 32 |
| the shore street key scene | 4 | 20 | 24 |
| south shore | 4 | 90 | 80 |
| landing | 0 | 0 | 0 |

- The campground and north creek counts are the new placements, plus their lit glass, spill feet and clearance.
- The shore street and south shore roots change only for the night lights: their buildings also have overlays and walls.
- The town bridge and the Falls are not placed. Step 21's plan holds no root for either.
- If another change to this scene conflicts, re-run step 21 (dry run, then apply) instead of hand-merging the roots.

## How I tested
Kit checks (node, no Unity), on the merged tip:
- set pieces kit: 267/267
- key scenes bake (bridge and Falls): 51/51
- main street and plaza kit: 41/41
- north creek bake: 26/26
- campground kit: 26/26
- missing buildings kit: 344/344, re-bake byte-identical

EditMode, focused, on the applied scene and merged tip: 990 run: 986 passed, 0 failed, 4 skipped (the one failure on the first pass was the set piece intake pin of the comfort station sidecar; fixed, and that class re-ran 25/25). The run covered:
- key scene pieces, fittings and bake
- region seams
- night colour
- content validation and Def identity
- set piece intake
- town bake
- the town bridge deck
- the four new tests: the wall foot, the lamp clearance, `NightGlass` with no clock, and lit glass for every building with an overlay

Plates: day 13:00 and night 23:00 of the comfort station, tennis court, campers a6, a10 and a24, the pool, creek houses 2 and 5, and creek dock 3, before and after the night fixes.

Review:
- PNGs are LFS. Every kept sprite keeps its `.meta`.
- The removed glows and the removed duplicate copies in the missing buildings folder are referenced by no scene, prefab or asset.

## Definition of Done (check all; see coordination.md §3)
- [x] Meets the backlog item's acceptance criteria
- [x] Obeys the ten project rules
- [x] Tests pass locally (the focused set on the merged tip)
- [x] If `Data/` changed: content-validation test passes
- [x] No stray files (`Library/`, builds, secrets); new binaries are LFS-tracked
- [x] Docs updated in this PR (kit READMEs, bake comments)
- [x] Leaves a working, playable build

## Still reads badly
- The comfort station's two fluorescent door lamps still overlap into a soft teal wash between the doors.
- Creek house 5's wall block runs about 1.5 m past its drawn facade, so its spills sit a little in front of the wall.
- Lit glass draws above everything, so a tree in front of a house shows the panes through its crown. Store-front night pictures have the same limit.
- The court floods also light the grass beside the court.
- Camper roofs under a porch lamp take a warm wash, because pools have no height test.
- The trailers' and the comfort station's recorded lamps are still the rigs', a few pixels from where the replacements draw them.
- The manifest's pixel positions for the court's floods are mirrored north to south. The bake's projection turns a sidecar light by the row's facing and the scene step does not; the scene uses the metre positions, which are right.
- The warm-glass kit's own check fails two items on main as well as here. The fish plant's script and day picture changed after that kit pinned them; this branch's set pieces change adds two more stale pins to the same `kit.sources` item.

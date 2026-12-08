## What & why
Night fixes for the Nine Mile Creek campground and north creek after they were placed in the scene. At 23:00 the ground pools showed but the panes stayed dark, and some lights read badly.

1. **No lit panes on the campers, the comfort station and the creek houses.**
   - Cause: the creek and camp bakes ship a lit-window overlay per building (`*_glow.png`, warm glass only). The key scene step (21) only used it to place window-spill pools on the ground. It never drew it.
   - The day/night look is a whole-frame multiply at sorting order ~32760, so anything drawn under it goes dark. Store fronts and lit signs draw their lit pictures above it. The main street uses a whole-picture night swap (`CottageDayNight`) under the multiply.
   - Fix: a new `NightGlass` component (Art) shows the overlay from dusk to dawn, at the top sorting order. It is pinned in depth between the ground pools and the lamp glows, as lit signs are. Step 21 now places one hidden `litGlass` child per building that has an overlay.
2. **Green-white hot spot in front of the comfort station.**
   - Cause: a window spill sat between the two fluorescent door lamps, so three pools stacked on one patch of ground.
   - Fix: a spill whose foot is within `WindowGlowLampClearanceMetres` (2.5 m) of one of the building's own lamps is no longer placed.
3. **Blue tarp at site a9 blown to white.**
   - Cause: the pop-up's porch lamp and a window spill both pooled on the tarp. Ground pools have no height test, so the pale canvas at their peak saturated.
   - Fix: the clearance rule in (2) removes the spill. The tarp now reads blue-grey under the porch lamp alone.
4. **Tennis court dimmer in the middle than at the corners.**
   - Cause: every flood pole stands about 10 m from the middle of the court, but the sidecar's reach was 9 m.
   - Fix: in the campground bake, each flood now reaches the nearest pole across the court (13.3 m). Its strength scales by the ratio of the two pool areas (0.7 to 0.321), so the court is lit evenly without blowing out.
5. **Creek window pools sitting apart from the houses.**
   - Cause: a spill stood at the lowest drawn pixel below its window, and the creek house pictures include their terraces, gardens and shore.
   - Fix: a spill now stands at the nearest front face of the building's own wall blocks below the window (`WindowGlowFootAtWalls`). If no block stands below the window, it keeps the old foot.

All three new tunables live in `KeySceneFittings.asset` (`KeySceneFittingsDef`).

Not changed, causes only:
- **Daytime speckled sand:** the one-pixel light and dark grains, and the flower dots, come from the ground layer's own sand and meadow texture. They are not in the key scene pictures.
- **Shadow slabs:** at runtime `SunCasterInstaller` gives each placed sprite a `SpriteShadow`. That casts the sprite's whole outline (roof, awning, table) as one flat shape north of its foot, so a tall picture lays a solid slab behind it.

**Pillar(s) served:** P1 Sea Has Moods, P3 Living Working Coast
**Owning role:** art-pipeline

## Scene
- Touched: `Assets/_Project/Scenes/NineMileCreek.unity`, re-applied by the same idempotent step 21 (dry run first; the second plan is empty).
- First apply:
  - campground: 44 documents deleted, 48 edited, 56 added
  - north creek: 0 deleted, 48 edited, 32 added
  - the shore street key scene: 4 deleted, 20 edited, 24 added
  - south shore: 4 deleted, 90 edited, 80 added
  - landing: none
- The court strength change then edited 8 campground documents. A dry run after that is empty for every root.
- The shore street and south shore roots change too, because their buildings also have overlays and walls. They get the same lit glass, spill feet and clearance. If another change to this scene conflicts, re-run step 21 (dry run, then apply) instead of hand-merging these roots.
- No prefab changes. No pictures changed. The campground bake re-ran, and only the court's reach and strength moved in `NmcCampground.sprites.json` and its court sidecar.

## How I tested
- `node docs/art/rigs/campground/checks/check-kit.cjs`: 26/26
- EditMode, filter `Nmc|RegionSeam|ContentValidationTests|NightColour|LampPalette|LitSign|LightPresets|SceneLight`, on the applied scene: 785 passed, 0 failed, 10 skipped.
- New tests:
  - the wall foot (front face nearest below the glass, never a back edge)
  - the lamp clearance
  - `NightGlass` with no clock
  - every building with an overlay has a hidden `litGlass` child at the top order, driven by `NightGlass`
- Day 13:00 and night 23:00 plates of the comfort station, tennis court, campers a6, a10 and a24, the pool, creek houses 2 and 5, and creek dock 3, before and after.

## Still reads badly
- The comfort station's two fluorescent door lamps still overlap into a soft teal wash, centred between the doors.
- Creek house 5's wall block runs about 1.5 m past its drawn facade, so its spills still sit a little in front of the wall.
- Lit glass draws above everything, so a tree standing in front of a house shows the panes through its crown (house 5). Store-front night pictures have the same limit.
- The court floods now light the grass beside the court as well.
- Camper roofs under a porch lamp still pick up a warm wash, because pools have no height test.

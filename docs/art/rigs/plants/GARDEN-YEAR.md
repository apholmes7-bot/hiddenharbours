# Garden year

## Rebaking

After the source kits have baked their normal facing sheets, run `node docs/art/rigs/plants/bakeGardenYear.cjs` at repository root. It reads the rig rasters, preserves the original cell boundaries and emits GardenYear.png plus GardenYearIndex.json in Art/Resources. Review the palette masks whenever the source colours change. The bridge and boardwalk share the basket material ramp, so road paint must never enter that ramp. The neutral greys of the dory are planking. A multi-facing row on the sheet retains all its original pivots.

The seven columns in the index are turning, fall, bare, light snow, heavy snow, bud and spring. High Summer always uses the scene reference. The plate hook shares TreeSeasonBridge's zero-based day and FoliageSnowBridge's independent cover. Garden props use cached Sprite views of one point-sampled atlas with a one-pixel gutter. Props retain their renderer, sorting, shared material and shadow owner. The atlas is 4096 by 2657 RGBA32 without mipmaps, about 42 MiB at full resolution, loaded on the first non-summer garden view.

For the village kit, the continuous YardLane runs and south shore estate hedges are evergreen. The clipped tavern hedge, older yard hedge and other town hedges shed. The original rasters carry no species label. Decorative drills and raised beds are crop rows. The kitchen bed borrows its rig's bare and seedling pictures until an explicit stage swap takes over. Mixed flower borders and planters retain their wood and soil. The two early flower motifs are violet cups and yellow trumpets. Colour changes share the foot and seed stagger with the tree calendar. The first part of spring retains last year's bare stems before buds break. Soil opens before the last of the tree snow melts.

## Older placements

The seasonal grove is a reference asset. Rebuild it with **Hidden Harbours / Art / Bind seasonal grove** after a pass-six tree rebake. It links the five shedding species and their four mature variants to the existing stepped material, ramp and shape sheets. Existing pass-six renderers continue to own their sprites. For older trees the original summer sprite, material, property block and caster return in summer. The branch never moves a trunk or collider.

Plants5 uses its own existing atlas, light and tide channels. Only dates near a season boundary need a staggered choice between two existing cells. A scene with no game clock uses its ground provider's season. The older shrub, shore, grass and flower shaders keep their original UVs and use the tree bridge's global season sample. The light binder identifies old calendar and tide sheets. It excludes the six marine species. Grass chunks keep their bottom-pivot UVs. Cattail and rush groups stay upright.

## Review

Run PlantYearTests in EditMode for calendar arithmetic, sheet coverage, summer selection and grove binding. See INVENTORY.md for the baseline catalogue and the distinction between the farm simulation and decorative foliage.

## Harvest and picking boundaries

The seasonal view changes pictures. FarmMath, FarmService, crop windows, inventory, picking beds, pick colliders and the save schema stay at the original revision. A scene decoration never changes a resource count. The field's seasonal state selects a cell after scatter and before drawing. It never edits the authored plant, scatter plane, seed or gameplay rules. A missing season picture cannot authorize a harvest.

Ginny's authored bed shows sprouting potatoes when play starts. The calendar can draw its dormant soil or spring seedlings without setting GardenBed.Stage or CropId. An explicit GardenBed.Show sprite change takes precedence. The harvest window for potato spans The Turn 1–28, so a decorative fall bed can already look lifted while the simulation still has produce. The unplaced homestead field has no visible crop layer to change. Turnips still lack dedicated stage art.

### Decisions for design

- Should the kitchen bed eventually show FarmMath's exact planted, ready and lifted dates, including the actual year's crop, instead of the decorative calendar?
- If fruit trees and shrubs become pickable, should bare, spent or snow-covered plants suppress the prompt, and should winter berries remain available? This change grants and removes no picking rights.

# Garden year

## Rebaking

After the source kits have baked their normal facing sheets, run `node docs/art/rigs/plants/bakeGardenYear.cjs` at repository root. Commit GardenYear.png, GardenPalette.png and GardenYearIndex.json together in Art/Resources. Review pigment masks whenever the source colours change. The bridge and boardwalk share the basket material ramp, so road paint must never enter that ramp. The neutral greys of the dory are planking. Multi-facing sheets retain their original rects, density and pivots.

The seven states are turning, fall, bare, light snow, heavy snow, bud and spring. The plate hook shares TreeSeasonBridge's zero-based day and FoliageSnowBridge's independent cover. High Summer restores the scene sprite and material. The other states share cached sprite views and materials by season. The renderer, sorting and shadow owner stay in place.

The baker groups frames by identical alpha within each kit. For each opaque pixel, its sequence of colours across those states gets one 12-bit index. The three linear RGB nibbles in GardenYear store that index. The remaining nibble is the actual cutout alpha for sun and lamp shadows. Identical cells across kits share a rectangle. A one-pixel gutter protects the edges. GardenYearSprite reads the selected row of the sRGB palette before applying URP 2D lighting. Both textures require exact point samples and no mips. Lossy block compression, colour correction on the index page or import resizing corrupts the addresses.

The bridge and lamps keep their original textures. The first 256 palette columns hold basket colours keyed by red. The eighth row holds the original pigment for an exact RGB check so unrelated paint survives. The rest of the columns belong to the packed shapes. See [COST.md](COST.md) for the texture budget.

For the village kit, the continuous YardLane runs and south shore estate hedges are evergreen. The clipped tavern hedge, older yard hedge and other town hedges shed. The original rasters carry no species label. Decorative drills and raised beds are crop rows. The kitchen bed borrows its rig's bare and seedling pictures until an explicit stage swap takes over. Mixed flower borders and planters retain their wood and soil. The two early flower motifs are violet cups and yellow trumpets. Colour changes share the foot and seed stagger with the tree calendar. The first part of spring retains last year's bare stems before buds break. Soil opens before the last of the tree snow melts.

## Older placements

The seasonal grove is a reference asset. Rebuild it with **Hidden Harbours / Art / Bind seasonal grove** after a pass-six tree rebake. It links the five shedding species and their four mature variants to the existing stepped material, ramp and shape sheets. Existing pass-six renderers continue to own their sprites. For older trees the original summer sprite, material, property block and caster return in summer. The branch never moves a trunk or collider.

Plants5 uses its own existing atlas, light and tide channels. Only dates near a season boundary need a staggered choice between two existing cells. A scene with no game clock uses its ground provider's season. The older shrub, shore, grass and flower shaders keep their original UVs and use the tree bridge's global season sample. The light binder identifies old calendar and tide sheets. It excludes the six marine species. Grass chunks keep their bottom-pivot UVs. Cattail and rush groups stay upright.

## Review

Run PlantYearTests in EditMode for calendar arithmetic, sheet coverage, summer selection and grove binding. See INVENTORY.md for the baseline catalogue and the distinction between the farm simulation and decorative foliage.

For a palette or bed rebake, also run SpriteRectContentValidationTests. Check the texture formats in the graphics run against COST.md. At 32 pixels per metre the garden should keep its original footprint. Compare the bare and snowy columns of sheet-Kitchen and species/gardenBed_00ce2e. Snow should break into irregular patches across the soil and leave the frame legible. On the long bed, check for gaps repeating at the summer flowers' spacing. The bare and snow states share the exact same silhouette. Light and heavy cover sample the same drift pattern with different thresholds.

## Harvest and picking boundaries

The seasonal view changes pictures. FarmMath, FarmService, crop windows, inventory, picking beds, pick colliders and the save schema stay at the original revision. A scene decoration never changes a resource count. The field's seasonal state selects a cell after scatter and before drawing. It never edits the authored plant, scatter plane, seed or gameplay rules. A missing season picture cannot authorize a harvest.

Ginny's authored bed shows sprouting potatoes when play starts. The calendar can draw its dormant soil or spring seedlings without setting GardenBed.Stage or CropId. An explicit GardenBed.Show sprite change takes precedence. The harvest window for potato spans The Turn 1–28, so a decorative fall bed can already look lifted while the simulation still has produce. The unplaced homestead field has no visible crop layer to change. Turnips still lack dedicated stage art.

### Decisions for design

- Should the kitchen bed eventually show FarmMath's exact planted, ready and lifted dates, including the actual year's crop, instead of the decorative calendar?
- If fruit trees and shrubs become pickable, should bare, spent or snow-covered plants suppress the prompt, and should winter berries remain available? This change grants and removes no picking rights.

## Game-camera proof

Set `HH_PLANT_CAPTURE` to a writable evidence directory and run the PlayMode filter `WharfBuildingPass2PlatePlayTests.PlantYearVillage` with a graphics device. Use a redirected test save. The test holds the light and camera, then PlantDate pins the tree bridge at midday on a one-based season day, sets foliage cover independently and refreshes the field. It waits at least three frames before sampling and releases both overrides in a finally block.

The five columns are High Summer 14, The Turn 15, Hard Winter 14 without snow, the same day with 0.72 cover, and Early Spring 21. The top row shows the wider framing. The bottom row moves closer. Village sheets use 32 and 64 pixels per metre, the whole apple tree uses 16 and 32, and isolated specimens use 32 and 48. The isolated field uses an exposed flat patch, including for tidal species, to keep the foliage visible.

The pictures directory gets paired views of the tavern, Basil's house, Ginny's garden, the vegetable rows, dunes and reed bank. Files ending in `-before` use the original presentation in the same build. The test compares raw summer bytes, checks the return to the original sprites, records timing.csv and renders a two-scale sheet for each field species and selected props. The placed vegetable plots and kitchen bed stand in for the unplaced homestead field.

Set `HH_PLANT_GARDENS=1` for snowy Basil and Ginny views, six garden sheets, isolated props, texture formats and a summer restoration check. For other quick art checks set `HH_PLANT_COTTAGE=1` to restrict the world views to Ginny's cottage and retake the separate prop sheets, or `HH_PLANT_PROPS=1` for only the isolated props. Leave all three unset for timing and the complete proof. See [COST.md](COST.md) for the comparison method.

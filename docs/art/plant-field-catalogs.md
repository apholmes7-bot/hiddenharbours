# Plant field catalogs and St Peters cover

## Bake

Run **Hidden Harbours / Art / Bake Plant Catalogs** or pass
`-batchmode -quit -projectPath <worktree> -executeMethod HiddenHarbours.Art.Editor.PlantRig5Baker.Bake`
to the project editor. Node must be on PATH. The command runs the checked-in
scripts in fresh Library directories and copies only the pages owned by each
kit. It reuses existing Defs, texture paths and GUIDs.

`docs/art/plant-catalogs.json` assigns each runtime key to exactly one source
directory. To change a kit, move the selected keys to its catalog row, then
rebake. A kit supplies catalog.json at 32 pixels per metre and bake.cjs with
the staging directory as argument. Each page has unlit, normal, light and
detail maps. Preserve the species Def's Id and Code. Register new entities in
the identity ledger and bind each new Def in the field. For a group, create
one Group_<key> asset, reference the main species, and choose its Role.
Confirm the upstream catalog dimensions and stage counts in PlantRig5CatalogTests.
Missing and duplicate keys fail during resolution before page copying.

## Placement

The seed and the original packed species/stage plane drive singles. Groups
use transient draw IDs above the codec range. A mature plant in a strong
clump can replace its own footprint with a patch. Tune MinimumCore, Share and
Salt per group. WidthM and DepthM come from the rig. WindScale controls the
fraction of tip displacement in both the colour mesh and the sun shadow.

On St Peters the meadow recipe and named ground Zones select open grass.
Step and Jitter space staggered strips. Standing strips share a foot row
inside DrawWidth. LowJitter breaks up the shorter strips independently.
HeightSpan, HeightVariation, MiddleAbove and TallAbove control height,
FlowerSpan and FlowersAbove the drifts, and Rim, RimGaps and SingleFlowers
the transitions. Shade and Bank are independent plant mixes around trees.
Keep the ground names in sync when adding terrain zones. No grass paint
weight is sampled. The sedge recipe rows carry bog cranberry.

## Refresh after moving paths or props

Run `HiddenHarbours.App.Editor.StPetersPlantClearancePatch.Refresh` as an
editor execute method. It previews St Peters, runs a dry pass, writes only
the referenced field definition when the mask differs, and checks a repeat
pass. The editable radii are under Clearance. The mask is a separate compressed
array aligned to the existing grid. Leave the ground payload and scene alone.
StPetersPlantClearanceTests recomputes the mask, checks the placements twice,
and tests projected seasonal bounds against protected cells.

## Review

Run the PlayMode method StPeters_LandPlantSurvey with HH_LAND_SURVEY set to
an empty output folder and HH_TEST_RUN_SAVE redirected to a test file.
With the switch absent the method skips. The game camera settles twelve frames
per view. cost.csv records 120 explicit camera renders per timed view in the
editor, with the intervening player loop included. Peak draw calls cover the
whole camera. visiblePlantPasses is a frustum count of field renderers, not
a GPU timestamp or a count of visible pixels.

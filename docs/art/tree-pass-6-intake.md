# Tree rig pass 6: the intake

Pass 6 (`docs/art/rigs/treeIsoRig6.js`, kit in `docs/art/tree-rig-kit-v6/`) is accepted. This page says what
is in the tree without the editor, what still needs the editor, in order, and what is still to decide.
**Pass 4 is still what every scene draws** (`TreeKitCatalog.RigScriptPath`); nothing here switches it.

## In the tree (no editor needed)

| What | Where |
|---|---|
| Rig, bake harness, ten sidecars, kit (checks, proofs, audit, checksums) | `docs/art/rigs/treeIsoRig6.js`, `_treeBake6.js`, `gameplay/trees/treeIsoRig6.*.gameplay.json`, `docs/art/tree-rig-kit-v6/` |
| One Def per species: states, year table, turn and stagger days, peak colours, the four growth stages with cell, pivot, trunk anchor, sheet size and crown per shape, four variants | `Assets/_Project/Data/Trees6/<Key>.asset` (`TreeSpeciesDef`, ids `tree.balsam_fir` ... `tree.white_pine`) |
| The season function, the C# twin of `TreeRig6.seasonAt` and `peakOf` | `Assets/_Project/Code/Art/TreeSeasonMath.cs` |
| Where the bake writes, the sheet names, how each channel imports, the texture cost | `Assets/_Project/Art/Editor/TreeKit6Catalog.cs` |
| The tree set: 25 tones, trees only, beside the unchanged master | `Assets/_Project/Art/Palette/TreeSet.gpl` |
| EditMode contract | `Assets/Tests/EditMode/Art/TreePass6IntakeTests.cs`, golden `Assets/Tests/EditMode/Fixtures/TreePass6SeasonGolden.txt` |
| The writer of the Defs and the golden file | `tools/tree-pass-6/defs.mjs` (`--check` writes nothing and fails on drift) |

The Defs are written from the sidecars, never by hand. After a rig change: in the kit, `node checks/run.js
sidecars`, then `node tools/tree-pass-6/defs.mjs`, then the EditMode tests.

**States.** bare, bud (red maple only), leafout, summer, flush (the spruces, fir and pine), peak, fall. Shapes:
bare; thin (bud, leafout); full (summer, flush, peak); fall. An evergreen has the full shape only; the cedar has
one state. **Snow is not a state**: it is weather, the existing cover number against each sheet's snow channel, on
any shape, and a laden tree keeps half its state's sway (`SnowWindShare`). Day 0 is the first day of EarlySpring
in the 112-day year. A tree's own number `u` (0 to 1) staggers its year and picks its peak colour; it should be a
hash of its placement, so it is recomputed and never saved.

## Ground contact

Main already turns the circular ground pool off for trees: the `tree` class in `Resources/SunCasterRules.asset`
names the ten species (`RedMaple*` ...), with `CastsGroundContact` off and `CastsTrunkFoot` on. Pass 6 sheets
are named `<Key>_<stage>_<shape>[_channel]`, so the same class reaches them (pinned by a test). Pass 6 bakes no
shadow sheet; `SpriteShadow` shears the bound shape's alpha, so it must rebind when a tree's shape swaps.

Pass 6's own foot shade is its root-flare shade (the trunk's bottom rows shifted toward the shadow). Main's is the
trunk-foot shade, drawn by `SpriteShadow` from the trunk's own columns. They do the same job; one should draw, and
the plate decides. The sidecars' `SHADOW.contact` says the same: no disc, and the ground-contact pool off for trees.

## Texture memory

From `checks/out/budget.txt` (the rig's raw count: RGBA32 4 B a texel, snow 1 B, no mips, no compression). Per
shape 17 B/px (albedo, mask, normal, form, snow); 13 B/px lean, once the shader colours from the ramp table and
the albedo sheet is dropped.

| Ten species | Pass 4 (shipped) | Pass 6 | Pass 6 lean |
|---|---|---|---|
| Mature only (what the game imports today) | 132.87 MB | 105.89 MB (111.04 MB as baked) | 80.98 MB (84.91 MB as baked) |
| All four stages (510 sheets) | 236.87 MB | 183.52 MB | 140.34 MB |

The biggest are the red oak (30.41 MB mature) and the red maple (20.82 MB); the black spruce is 1.02 MB. The
largest sheet side is 1408 px, under the 2048 cap. A Node bake of all 510 sheets is 6.3 MB of PNG (3.6 MB for the
125 mature sheets). There is no numeric texture budget in the docs; the rule is "mind texture memory" (ADR 0005).
Under the bible's narrow-format rule the normal sheet could import as RGB24 on Standalone (3 B), as the snow sheet
already does R8; that is 1 B less per texel of every shape, not counted above.

**Under today's figure, done.** Today's ten planted pass-4 trees bind 66.15 MB from size and format (140.41 MB by
the editor profiler). The mature pass-6 set as the game holds it is **65.32 MB** (139.82 MB by the profiler), measured
in the grove plate: 110 sheets, Alpha8 x50, RGBA32 x60. All four variants are kept.

| Step | Saves | Leaves | On screen |
|---|---|---|---|
| As baked before (rig sheets RGBA32, snow R8, shadow casters Alpha8) | | 117.57 MB | |
| Drop the mask sheet (the stepped shader never read it) | 26.13 MB | 91.44 MB | identical |
| Colour sheet as an Alpha8 coverage sprite (every opaque texel is leaf or wood, which the shader colours from the ramp table) | 19.60 MB | 71.84 MB | identical |
| Normal sheet as RG16, z rebuilt | 13.06 MB | (58.79 MB) | **dropped**: moved 4,200 screen pixels of the grove plate and 1,116 of the close plate a band (about 1,050 and 124 art pixels); 4 of the 4,800 golden samples |
| Snow byte into the normal sheet's alpha, no snow sheet (the alpha was only a coverage gate; a covered texel's snow byte is never 0) | 6.53 MB | **65.32 MB** | identical |

Pixel-identical means the new trees' halves of the grove and close plates, rendered before and after, differ in 0
pixels (the trees are held still for the comparison; two renders of the old sheets also differ in 0). Today's
trees sway on the clock, so their halves differ between any two renders and are not compared. The reflection pass
colours from the ramp table too now that the colour sheet carries no colour (not in the plates: no water).

## Drawing (written and checked without the editor)

Mature only: the bake writes the full-grown stage (75 rig sheets, no mask or snow sheet, 25 shadow casters and 10 ramp tables). Measured off the baked sheets' own sizes the rig's sheets are 111.04 MB, 84.91 MB lean, and the shadow casters add 6.53 MB (117.57 MB, 91.44 MB lean): the rig's budget line counts about 5 % less than the sheets it writes (the cause is not traced yet). The
Defs keep every stage's rows, so adding a stage later is a bake, not a data change.

- **Shader** `HiddenHarbours/TreeStepped` (`Art/Shaders/HiddenHarboursTreeStepped.shader`), the rule in
  `Include/TreeSteppedLight.hlsl`, its C# twin `TreeSteppedLightMath`. Per pixel from the normal, form and snow
  sheets: exposure from the sky and the live sun (`_SunDir`, `_SunElevation`, `_ShadowStrength`), four flat bands
  cut at 0.28 / 0.64 / 0.80, the key only with 0.30 of direct sun, the dim-sky normaliser, the tone step (never
  up into the key), pale bark a band darker while snow lies, snow from `_FoliageSnow` against the snow byte, the
  turn clump by clump from form alpha, the colour read from the ramp table, the boat lamp lifting a mass one or two
  steps by distance (high crowns on their lower faces only). The colour is a palette tone; the frame's day and night
  grade does the rest, and only the lamp's lift is compensated for the night. No ground-contact pool (the `tree`
  sun-caster class keeps it off). Held to the rig: `TreePass6LightGolden.txt` (4,800 sampled leaf and twig pixels,
  ten species, every shape, six skies, two snow covers, written by `tools/tree-pass-6/light-golden.mjs` from
  `TreeRig6.light()`): 0 differences from the rig's float normals, 4 pixels one band off from the 8-bit sheets.
- **Wind, in whole texels.** In the fragment: each row of the cell is read a whole number of texels to the side
  (a steady lean with the shared wind `_WindWorld` plus a gust, growing from the trunk anchor to the crown top),
  then each leaf mass (keyed by its form R and G, the mass centre) flutters one texel on its own phase. The beat is
  a slow tick (`_TreeWindTickHz`, 6 Hz), the phase the tree's number `u` (seed and placement), the size the state's
  wind share and what snow leaves of it. A screen pixel always copies exactly one sheet texel, so the sway cannot
  make a mixel; the colour sheet imports as a full rect so a moved texel has room, and no read leaves the drawn cell
  (`_TreeCell`). Nothing on the CPU: the renderer publishes `u` once a day. The legacy vertex sway stays off behind
  `_TreeInterimSway`.
- **Lamp under broadleaf crowns** (ruling 12-08): where the rig's rule gives nothing, a leaf texel of a broadleaf
  species (`TreeSpeciesDef.Broadleaf`: maple, oak, aspen, birch) facing the lamp gets one step if the mass is within
  0.45 of the lamp's range on the ground (the lean put to the ruling: about 4 m for a 9 m lamp). Conifers and wood keep the rig's rule.
- **Not in the shader yet:** the rig's line passes (leaf edge and tip lines, bark held one band at a time, the
  bark's sun side, a snow cap's lower edge).
- **Season driver** `TreeSeasonBridge` (self-installing, like the snow bridge) and `TreeStateRenderer` (one per
  tree). Once a day (`DayStarted`, `SeasonChanged`, `GameLoaded`) and when a tree enables, each tree computes its
  look from `(worldSeed, gameTime, placement)` through `GameServices`: the day of the year (`TreeSeasonClock`), its
  number `u` (FNV-1a of the seed and its placement key, the foot in whole pixels or an id the replant writes), its
  state, shape, ramp rows and turn (`TreeSpeciesDef.SeasonAt`), and swaps the sprite on a shape change. No Update,
  nothing saved, no per-frame allocation (one shared property block). `OverrideDay` pins a day for plates.
- **Bake** `Hidden Harbours/Art/Trees pass 6/Bake mature sheets` (`TreePass6Baker`), with a dry run beside it. The
  editor's host runs `tools/tree-pass-6/glue6.js`, which does the async harness's work synchronously;
  `tools/tree-pass-6/glue-check.mjs` holds the two equal (135 sheets, every byte, and `Trees6.json`). The bake
  refuses when the rig is not the one the Defs were written from, then import-locks each sheet (`TreeKit6Import`):
  the colour sheet four variant sprites, trunk-foot pivot, full rect, Alpha8 (coverage only); data sheets plain
  textures, sRGB off (`_form` is now a data suffix in `ArtImportPipeline`); ramps plain colour; the shadow
  caster four variant sprites, Tight, Alpha8. The mask and snow sheets are rendered (the clean-up reads them) but
  not written; the snow byte rides in the normal sheet's alpha.
- **Clean-up** (`TreeSheetCleanup`, version 1, after the glue and before the sheets are written, deterministic):
  a leaf or twig texel with no 4-neighbour is cleared in every sheet; a texel whose four neighbours agree on a
  normal or a tone step and it does not takes theirs; a bark texel with nothing above it turns to snow from 160 of
  254 (about 63 % cover), a twig from 230 (about 91 %), so 50 % snow is the rig's own and 100 % caps every limb and
  crotch; and a sixth sheet, `_shadow`, the coverage in whole 2x2 blocks laid from each cell's corner, which
  `TreeStateRenderer` hands `SpriteShadow` as its silhouette so a twig casts no one-pixel sliver. The bake log lists
  what it changed per shape (bare red oak: 88 lone, 7 steps, 6 normals, 7,911 capped texels; conifers in full leaf:
  nothing but caps).

## The replant step (to show before it runs)

Today's trees are pass 4: `StPetersWoodsPlanter` and `NineMileCreekFieldPlanter` place them, every one through
`AcadianTreeCatalog.Configure` (sprite `{species}_{stage}_{season}_v{n}`, `Tree.mat`, `TreeTrunkAnchor`,
`YSortSprite`, `ReflectiveObject`, `SpriteShadow`), and `AcadianTreeRebind` re-binds them in place. The replant is
the same shape of tool: **`Hidden Harbours/Art/Replant trees to pass 6`**, with **Dry run** beside it and a headless
entry for the two region scenes.

- For each tree under the planters' roots: read species and variant from its sprite name; the stage becomes mature
  (the only one baked). Swap in a `TreeStateRenderer` (species Def, variant, ramp table, each shape's sprite and
  sheets, the lowest mass height read from the form sheet, a placement id from the tree's current position) and
  the `TreeStepped` material; remove `TreeTrunkAnchor` (the new component publishes the anchor and root, and two
  writers on one property block would fight); keep position, parent, name, sorting, `YSortSprite`,
  `ReflectiveObject` and `SpriteShadow`.
- Idempotent: a tree that already carries a `TreeStateRenderer` with the same Def and variant is left alone, so a
  second run changes nothing. It refuses, rather than guesses, a tree whose sprite names no species, a prefab
  instance, or a scaled tree, and saves a scene only when every tree in it went over.
- The dry run lists per scene how many trees, by species and variant, would change and which would be refused,
  and writes nothing. That list goes in the PR before the step runs on St Peters or Nine Mile Creek.

## Needs the editor, in order

1. **Bake** (the menu above), then commit the PNGs (LFS) and `.meta` files. Expect 110 sheets and `Trees6.json`.
2. **Compile and tests.** `TreePass6DrawTests` (the shader compile guard is in it) and `TreePass6IntakeTests`.
3. **Memory check** in the profiler against the figures above.
4. **Grove plates**, beside pass 4, 1x and 3x: day, sunset and night (with and without the boat lamp), in each
   season (`TreeSeasonBridge.OverrideDay`: leaf-out, summer, peak, fall, bare, and 0 / 50 / 100 % snow). Look for
   single-pixel dots where the neighbourhood passes are missing, the night colour under the frame's grade, the
   trunk-foot shade with the pool off, and the shadow following a shape swap.
5. **Replant** dry run, shown, then the run.

### What the editor turn found (steps 1 to 4 done; 5 not run)

- The bake writes 135 sheets and `Trees6.json` in 32 s (6.3 MB of PNG). The import rules hold. The sheets take
  111.04 MB from size and format: 26.13 MB each for colour, mask, normal and form, and 6.53 MB for snow. Today's ten
  planted pass-4 trees bind 66.15 MB. The editor profiler counts about twice that for both sets, because it
  includes the CPU copy.
- `TreePass6GrovePlatePlayTests` builds the grove in a scene it creates and never saves, then writes
  `trees-pass-6-grove.png` and `trees-pass-6-close.png`.
- **The interim sway is off** (`_TreeInterimSway` 0). The legacy sway moves each vertex of a Tight mesh by whole
  art pixels independently, so a swaying tree sheared into half-pixel mixels: the first plate counted 37,744
  mixed 2x2 blocks against today's 5,335. With the sway off, a full-leaf grove counts 5,595, which is the grass's
  own baseline. Pass-6 trees stand still until they have their own wind.
- **Bare, leaf-out and late-fall trees still show mixels and dots.**
  - The mixels are in the sun shadow. SpriteShadow projects one-pixel twigs into half-pixel slivers.
  - The dots are lone twig-tip pixels: about 130 to 300 per grove frame, against 5 to 10 in full leaf. Today's
    trees show about 870.
  - Both are left for the neighbourhood passes and a coarser shadow caster.
- **The boat lamp barely lifts a pass-6 tree.** A lamp 3 m in front, at 2.5 m height, lifts the lower trunk and
  a few leaves. The crown sits above the "lamp below the mass" rule, so it stays dark. Today's trees wash
  grey-white under the same lamp.
- Plate traps:
  - Self-installed bridges republish the day/night globals and the one decor lamp between frames, so the plate
    sets them again right before each shot.
  - The night tint needs the moon overload, or a linear-space multiply turns the frame black.

## The old apple: the eleventh species, and the first pass-6 tree in a scene (2026-12-16)

The rig's own species `AppleTree` (`tree.apple_tree`, an old dooryard apple: 7.2 m, crown 9.2 m) is pass 6's
only species with no pass-4 tree. It adds:

- **A seventh ramp column, fruit** (`TreeRig6.MAT.FRUIT` = 6). Its ramp table is 28 px wide (seven columns of four
  tones); the other ten keep 24. The Def lists its columns (`RampMaterials`, written by `defs.mjs` only where
  they differ from the six), and the baker and the memory figures read the width per species
  (`TreeKit6Catalog.RampTableWidthOf`). The glue writes the seventh column as the rig's harness does.
- **Fruit draws as the leaf mass it hangs in.** The rig lights every pixel of a clump as foliage, so the shader
  counts material 6 as foliage (`TreeStepIsFoliage`: the tone, both lamp steps and the leaf flutter), and so
  does the C# twin (`TreeSteppedLightMath.MatFruit`, `IsFoliage`). No other species has a texel of it: the light
  golden gains the apple's rows (eight fruit pixels a frame among them) and not one of the ten species' rows
  changed; the season golden gains the apple's year and nothing else.
- **Two states**, blossom and fruit, in its year table and ramp rows. The fruit column is the leaf colour in every
  state but fruit, so the apples show only then. Both are data: the season clock needed no change.
- **Two tones** in the tree set, `bl1` and `bl2` (the blossom): 27 tones.
- **Memory:** 8.90 MB at the rig's count, 5.23 MB as imported (948 x 138 a shape, four shapes, a 28 x 7 table;
  4.96 and 2.92 MB before it grew to 7.2 m). The pins: 119.94 / 126.99 / 98.77 MB and 70.55 MB as imported for the eleven. The ten that replace a pass-4 tree
  stay at 65.32 MB, under today's 66.15.

**Planted.** One tree stands in St Peters, through the tavern street step: `old_apple` at (-27.6, -2.7), variant
1, made by `TreeKit6Plant.Configure` (the stepped material `Art/Materials/TreeStepped.mat`, a `YSortSprite`, a
`TreeStateRenderer` with the four mature shapes, the tree class's shadow, a `ReflectiveObject` and a trunk
`CircleCollider2D` of the Def's trunk radius). The replant of the island's pass-4 woods is still to come.

## For a separate change: snap the sun shadow to the art grid

The bare, leaf-out and late-fall grove frames still count 7,000 to 12,000 mixed 2x2 blocks against the grass's
5,582, and they are in the sun shadow, not the trees. `HiddenHarboursSpriteShadow.shader` shears the caster by
its height and reads the caster's alpha at that continuous position, so a shadow edge falls on half and quarter
art pixels however coarse the caster is (the 2x2 block caster cut the count from about 17,300 to 12,013, no
further). The fix, in that shader's fragment and nowhere else:

1. Snap the fragment's own position to the art grid first: `floor(positionWS.xy * ppu) + 0.5` over `ppu`, so
   every screen pixel of one art pixel asks the same question.
2. Work out the shear from that snapped height above the pivot, and round the sheared offset to whole art
   pixels before turning it into uv (`round(shear * ppu) / ppu * _ShadowUVPerUnit.xy`).
3. Read the caster with a Load at that texel, not a filtered sample.

That moves every shadow in the game (boats, people, props, both tree sets) by up to half an art pixel, so it
wants its own plates of a boat, a figure and a grove at noon and at sunset before and after, and the sun-shadow
render tests run.

## Still to decide

- **A night lamp under full-grown broadleaf crowns.** Ruled 12-08: one step. Done (see Drawing).
- **Which stages to import.** Decided: mature only for now.
- **Foot shade.** Main's trunk-foot shade or the rig's root-flare shade, not both.
- **Folding the tree set into the master palette.** Kept separate, as decided, until after the night and snow fixes.

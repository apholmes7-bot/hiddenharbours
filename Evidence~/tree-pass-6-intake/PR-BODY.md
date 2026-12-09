## What & why
Brings the accepted pass 6 tree rig into the tree and does every intake step that needs no editor: the rig sources and kit, one Def per species with its year and growth stages, the season function in C#, the sheet and import catalog, the 25-tone tree set, and EditMode tests that pin all of it to the rig. Nothing is baked, imported or placed; **pass 4 stays the kit every scene draws.** The editor steps, in order, are listed below and in `docs/art/tree-pass-6-intake.md`.

**Backlog item:** tree rig pass 6 intake (accepted pass 6, draft #1762)
**Pillar(s) served:** P1 Sea Has Moods (light and seasons read the hour and the year), P3 Living Working Coast
**Owning role:** art-pipeline (rig sources: art-director)

## What is in
- **Sources** from #1762, unchanged: `docs/art/rigs/treeIsoRig6.js`, `_treeBake6.js`, ten sidecars `gameplay/trees/treeIsoRig6.*.gameplay.json`, and `docs/art/tree-rig-kit-v6/` (checks, check outputs, proofs, audit, checksums). Pass 4 and pass 5 files are not touched.
- **Ten Defs**, `Assets/_Project/Data/Trees6/<Key>.asset` (`TreeSpeciesDef`, ids `tree.balsam_fir`, `tree.black_spruce`, `tree.red_maple`, `tree.red_oak`, `tree.red_spruce`, `tree.tamarack`, `tree.trembling_aspen`, `tree.white_birch`, `tree.white_cedar`, `tree.white_pine`), registered in the identity ledger. Each holds:
  - states with shape and wind share: bare, bud (maple), leafout, summer, flush (spruces, fir, pine), peak, fall;
  - the year table on the 112-day year, turn days and stagger days;
  - peak colours (3 for maple, birch, oak and aspen) and the pick multiplier;
  - the four stages (sapling, young, pole, mature) with cell, pivot, trunk anchor, rest sheet size, trunk radii and the crown per shape (height band, plan, walk-under);
  - four variants.
  - Snow is weather, not a state. It is the existing cover number against each sheet's snow channel. A laden tree keeps half its state's sway.
- **`TreeSeasonMath`**: the twin of `TreeRig6.seasonAt` and `peakOf`. It is pure, so a tree's look is recomputed from the day and its own number and never saved.
- **`TreeKit6Catalog`** (editor): the rig, harness and prerequisites, the output folder `Art/Foliage/Trees6/`, the sheet names, the import rule per channel and the texture cost.
- **`TreeSet.gpl`**: the 25 tree tones as a separate named set. The master palette is unchanged.
- **`tools/tree-pass-6/defs.mjs`**: writes the Defs and the golden file from the sidecars and the rig. `--check` writes nothing and fails on drift.

## Ground contact
Main already drops the circular pool for trees (#1774): the sun-caster `tree` class names the ten species, with the pool off and the trunk-foot shade on. Pass 6 sheets are named `<Key>_<stage>_<shape>[_channel]`, so the same class reaches all 500 of them. A test pins this and fails if another class would catch a sheet first. Pass 6 bakes no shadow sheet, so `SpriteShadow` must rebind when a tree's shape swaps.

## How I tested
- **Kit checks** (`node docs/art/tree-rig-kit-v6/checks/run.js`): all 13 checks pass, and their outputs match the committed ones byte for byte apart from line endings. The kit's own `sums` check fails in a CRLF checkout. Against the committed blobs, with the LFS oid for each PNG, all 67 checksums match.
- **Season function:** compiled outside the editor and run against the rig's own answers. 6,610 rows (ten species × 112 days × five tree numbers, plus the peak pick over 101 numbers): 0 differ.
- **Compile:** the new runtime, editor and test code compiles against the editor's own 6000.5.0f1 assemblies, with two small stand-ins for project types it does not touch. The editor was not run.
- **Scratch bake:** see the harness note below. With one variable renamed in a scratch copy, the Node bake writes 510 sheets and `Trees6.json` in 17 s. Its cells, pivots, anchors, sheet sizes, shapes and ramp rows equal the Defs' sources for all 40 trees. Nothing from that bake is committed.
- `node tools/check-metas.mjs`: all four rules pass. `node tools/tree-pass-6/defs.mjs --check`: no drift.
- **New EditMode tests, `TreePass6IntakeTests` (not yet run in the editor):**
  - one Def per species, and the ids;
  - every Def field equals its sidecar;
  - the sidecars were written from the rig on disk (hash, line endings ignored);
  - the season function matches the golden file;
  - the year tables are well formed;
  - the stages: pivot on the trunk foot, every sheet under the 2048 cap;
  - 510 sheets, and every one falls under the `tree` caster class;
  - texture memory equals the kit's budget;
  - the tree set is the rig's 25 tones, apart from the master, and covers every ramp;
  - pass 4 stays the live kit.

## Texture memory (the kit's raw count: RGBA32 4 B, snow R8 1 B, no mips, no compression)
| Ten species | Pass 4 (shipped) | Pass 6 | Pass 6 lean (no albedo) |
|---|---|---|---|
| Mature only (what the game imports today) | 132.87 MB | 105.89 MB | 80.98 MB |
| All four stages (510 sheets) | 236.87 MB | 183.52 MB | 140.34 MB |

- Per shape the sheets cost 17 B/px, or 13 lean. The largest species is the red oak (30.41 MB mature) and the smallest the black spruce (1.02 MB).
- The largest sheet side is 1408 px. The PNGs are 6.3 MB for all stages and 3.6 MB for mature only.
- The docs set no numeric texture budget. At the stage the game imports, pass 6 costs 27 MB less than pass 4 (52 MB less lean).

## Needs the editor (in order)
1. **Fix the bake harness (rig author), then bake.** `_treeBake6.js` throws on its first sheet. Inside the species loop, `const rows = R.rampRows(key)` shadows the sheet's row count, so `H = ch * rows` is NaN. `node checks/run.js bake <dir>` fails the same way. Renaming the inner variable fixes it (see the scratch bake above). Then bake into `Art/Foliage/Trees6/`.
2. **Import and slice.**
   - Albedo and ramp tables: sRGB on.
   - Mask, normal and form: sRGB off. The form alpha is a number.
   - Snow: R8 on the Standalone override.
   - All sheets: Point, no compression, no mips, full rect, PPU 32, pivot from the Def. Commit the metas.
3. **Shader.** None exists. It needs the four light bands from the ramp table, the leaf edges and tips, the dim-sky rule, the lamp by mass, the bark's sun side, the snow cap edge, the turn by mass order, and wind by whole mass from `_form`. Pass 4's wind word is not written by pass 6.
4. **Season driver.** Nothing changes a tree's season at run time today. Each tree reads `SeasonAt(day, u)` when the day changes and rebinds its sheets on a shape swap. `u` is a hash of the tree's placement.
5. **Memory check** in the profiler, against the table above.
6. **Plates.** A grove at morning, noon, evening and night under a lamp, in summer, peak, bare and snow, at 1x and 3x, beside pass 4. Check:
   - the trunk-foot shade with the pool off;
   - flat tones, no dither dots;
   - the look beside terrain and buildings.
7. **Replant St Peters and Nine Mile Creek.** A named, idempotent step with a dry run, only after the plates are accepted. No scene is edited here.

## Decisions for the project lead
- **Night lamp under full-grown broadleaf crowns (open).** As written, the rule lights no leaves on a mature maple, oak, aspen or white pine. The lean is yes: one step, reaching to about 4 m above the lamp head. With a reach of 0.45 of the range, a mature maple then lights 612 px, a birch 335 and an aspen 220. The rig's lamp only draws proof sheets; the game's own night lights light trees.
- **Stages to import:** mature only, as today, or all four. All four cost 77.6 MB more (59.4 MB lean).
- **Foot shade:** use the game's trunk-foot shade or the rig's root-flare shade, not both. The sidecars' `SHADOW.contact` text says "ellipse on the foot". That text is stale (the README and the checks say no disc), and nothing reads it.
- **Tree set:** stays a separate set of 25 tones. Folding it into the master comes later, as decided.

## Definition of Done
- [x] Intake steps that need no editor: sources, Defs, season function, catalog, palette, tests, docs
- [x] Ten rules: content is data (one Def per species, ids append-only), no magic numbers (every figure in a Def, the catalog or read from the kit), deterministic season, in phase (nothing switched or placed)
- [ ] Tests pass locally: the kit checks, the season twin and the meta check pass; **the EditMode tests have not been run in the editor**
- [x] `Data/` changed: ids registered in the identity ledger (the content tests themselves not run)
- [x] No stray files; the kit's PNGs are LFS pointers under the `*.png` rule
- [x] Docs: `docs/art/tree-pass-6-intake.md`
- [x] Working build: no scene, prefab or live-kit change (compile checked outside the editor)

## Notes for reviewers
- The rig sources belong to the art director, and the harness fix is theirs to make.
- `TreeSpeciesDef` is a new Def type in the Art module. It touches nothing in Core.

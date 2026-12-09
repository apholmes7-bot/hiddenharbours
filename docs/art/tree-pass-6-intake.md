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
the plate decides. The sidecars' `SHADOW.contact` text ("ellipse on the foot") is stale: the kit's README and the
checks say there is no disc. Nothing reads that field.

## Texture memory

From `checks/out/budget.txt` (the rig's raw count: RGBA32 4 B a texel, snow 1 B, no mips, no compression). Per
shape 17 B/px (albedo, mask, normal, form, snow); 13 B/px lean, once the shader colours from the ramp table and
the albedo sheet is dropped.

| Ten species | Pass 4 (shipped) | Pass 6 | Pass 6 lean |
|---|---|---|---|
| Mature only (what the game imports today) | 132.87 MB | 105.89 MB | 80.98 MB |
| All four stages (510 sheets) | 236.87 MB | 183.52 MB | 140.34 MB |

The biggest are the red oak (30.41 MB mature) and the red maple (20.82 MB); the black spruce is 1.02 MB. The
largest sheet side is 1408 px, under the 2048 cap. A Node bake of all 510 sheets is 6.3 MB of PNG (3.6 MB for the
125 mature sheets). There is no numeric texture budget in the docs; the rule is "mind texture memory" (ADR 0005).
Under the bible's narrow-format rule the normal sheet could import as RGB24 on Standalone (3 B), as the snow sheet
already does R8; that is 1 B less per texel of every shape, not counted above.

## Needs the editor, in order

1. **Fix the harness, then bake.** `_treeBake6.js` cannot bake as committed: inside the species loop
   `const rows = R.rampRows(key)` shadows the sheet's row count, so `H = ch * rows` is NaN and the first sheet
   throws (Node: `ERR_OUT_OF_RANGE`; `node checks/run.js bake <dir>` fails the same way). Renaming the inner
   `rows` fixes it: in a scratch copy, the Node bake then writes all 510 sheets and `Trees6.json` in 17 s, and
   its cells, pivots, anchors, sheet sizes, shapes and ramp rows equal the sidecars (40 of 40 trees). The fix is
   the rig author's to make (`docs/art/rigs/`). Then bake into `Art/Foliage/Trees6/` (in the editor through
   the V8 host, or the Node bake and import).
2. **Import and slice.** Albedo and ramp tables sRGB on; mask, normal and form sRGB off (data, the form alpha is a
   number); snow R8 on the Standalone override; all Point, no compression, no mips, full rect, PPU 32, pivot from
   the Def's stage row. `TreeKit6Catalog.Channels` holds the rule per channel. Commit the `.meta` files.
3. **Shader.** None exists. Pass 4's tree shader reads a packed wind word and a lit albedo; pass 6 needs the four
   light bands from the ramp table, the leaf edges and tips, the dim-sky rule, the lamp by mass, the bark's sun
   side, the snow cap's lower edge, the turn by mass order, and wind by whole mass from `_form`.
   `TreeRig6.light()` is the reference.
4. **Season driver.** Today nothing changes a tree's season at run time (scenes show summer). A tree reads
   `TreeSpeciesDef.SeasonAt(day, u)` when the day changes and rebinds sheets on a shape swap.
5. **Memory check** in the editor's profiler: what Unity counts against the figures above, mature only and all
   stages.
6. **Plates.** A grove at morning, noon, evening and night under a lamp, in summer, peak, bare and snow, 1x and
   3x, beside pass 4. Check the trunk-foot shade with the pool off, flat tones (no dither dots), and the look
   beside terrain and buildings under the real grade.
7. **Replant.** A named, idempotent step with a dry run that swaps each placed pass-4 tree for its pass-6 Def,
   stage and variant; run on St Peters and Nine Mile Creek only after the plates are accepted.

## Still to decide

- **A night lamp under full-grown broadleaf crowns.** The rule as written lights no leaves on a mature maple, oak,
  aspen or white pine (their lowest masses start 3.9 to 6.2 m up). Lean: yes, one step, reaching to about 4 m above
  the lamp head (the kit's `LAMP_LOW` 4 m; with a reach of 0.45 of the range a mature maple lights 612 px, birch
  335, aspen 220). Open. The rig's lamp only draws proof sheets; the game's own night lights light the trees.
- **Which stages to import.** The game imports mature only today; all four stages cost 77.6 MB more (59.4 lean).
- **Foot shade.** Main's trunk-foot shade or the rig's root-flare shade, not both.
- **Folding the tree set into the master palette.** Kept separate, as decided, until after the night and snow fixes.

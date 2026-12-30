# Tree rig pass 7: what the game side needs to take it in

Pass 7 (`docs/art/rigs/treeIsoRig7.js`, kit in [`tree-rig-kit-v7/`](tree-rig-kit-v7/README.md)) is a rig, its checks and
its proof sheets. **Nothing in the game reads it, and nothing here was seen in the game**: it was drawn and checked in Node,
with no editor, no graphics card and no C# tools. This page is the list for whoever takes it in. It changes no code itself.

File names below are pass 6's intake as it stands on main; each needs a pass 7 twin or a wider rule.

## Decided

1. **The game learns the two-picture year first** (section 3). Until it does, only the wood trees and the apple fit.
2. **The trees are replanted by place, not swapped** (section 7): yard conifers at the front edge of a wood, one or two big
   trees to a yard, mixed kinds on a shore.
3. **A lighter leaf pattern is tried later, on its own,** once these trees have been seen in the game.
4. **The village street's old apple needs no drawing of its own.** `AppleTree` `yard` has blossom, fruit and bare states.

## Ready for the game side

Every sheet there is. Height is in the game's own metres, the shortest and the tallest drawing. The last column has one number
a drawing; see "South of a path" in section 7. `node docs/art/tree-rig-kit-v7/checks/run.js table` prints it.

| Species | Stand (key) | Drawings | Height in the game, m | Sheet, px | South of a path, m |
|---|---|---|---|---|---|
| RedMaple | wood (`mature`) | 4 | 11.6 to 12.4 | 728 x 335 | 6, 6, 6, 5.5 |
| RedMaple | yard (`yard`) | 2 | 8.8 to 9.6 | 616 x 273 | 1, 0.75 |
| RedSpruce | wood (`mature`) | 4 | 11.8 to 13 | 476 x 331 | 3, 2, 4.5, 2 |
| RedSpruce | yard (`yard`) | 2 | 9.3 to 10.6 | 318 x 271 | no, no |
| BlackSpruce | wood (`mature`) | 4 | 6 to 7.1 | 300 x 183 | 0.75, no, 6, no |
| BlackSpruce | shore (`coast`) | 2 | 2.7 to 3.7 | 208 x 105 | no, no |
| BalsamFir | wood (`mature`) | 4 | 9 to 10.6 | 380 x 269 | 1.25, no, 2.75, no |
| BalsamFir | shore (`coast`) | 2 | 3.8 to 5 | 200 x 139 | no, no |
| WhitePine | wood (`mature`) | 4 | 15.4 to 16.5 | 704 x 421 | 6, 6, 6, 6 |
| WhitePine | yard (`yard`) | 2 | 11.7 to 13 | 470 x 340 | no, no |
| WhiteCedar | wood (`mature`) | 4 | 7.6 to 8.1 | 412 x 210 | 0.75, no, 2, no |
| WhiteCedar | yard (`yard`) | 2 | 5.6 to 6.2 | 228 x 166 | no, no |
| Tamarack | wood (`mature`) | 4 | 9.4 to 10.8 | 400 x 275 | 2.25, no, 2.75, 4 |
| Tamarack | shore (`coast`) | 2 | 4 to 5.1 | 258 x 144 | no, no |
| WhiteBirch | wood (`mature`) | 4 | 10.2 to 10.9 | 688 x 290 | 6, 6, 6, 5.25 |
| WhiteBirch | yard (`yard`) | 2 | 8.1 to 8.8 | 418 x 250 | 0.75, 1 |
| WhiteBirch | shore (`coast`) | 2 | 3.9 to 5.1 | 366 x 160 | 0.75, no |
| RedOak | wood (`mature`) | 4 | 12.7 to 13.6 | 924 x 374 | 6, 6, 6, 5.75 |
| RedOak | yard (`yard`) | 2 | 9.4 to 9.8 | 720 x 291 | 0.75, no |
| TremblingAspen | wood (`mature`) | 4 | 10.6 to 11.7 | 544 x 309 | 6, 6, 6, 5.75 |
| TremblingAspen | yard (`yard`) | 2 | 8.2 to 9.1 | 370 x 248 | 1.25, 0.75 |
| AppleTree | yard (`yard`) | 2 | 4.4 to 4.7 | 410 x 137 | no, no |
| MountainAsh | yard (`yard`) | 2 | 4.4 to 4.9 | 268 x 143 | no, no |
| SugarMaple | wood (`mature`) | 4 | 12.8 to 13.9 | 720 x 373 | 6, 6, 6, 6 |
| SugarMaple | yard (`yard`) | 2 | 9.7 to 10.6 | 482 x 293 | 1.5, 0.75 |
| WhiteSpruce | wood (`mature`) | 4 | 11.4 to 12.4 | 500 x 316 | 1.75, 2.75, 2, 1.75 |
| WhiteSpruce | yard (`yard`) | 2 | 8.4 to 9.8 | 296 x 252 | no, no |
| WhiteSpruce | shore (`coast`) | 3 | 4.6 to 6.9 | 363 x 180 | no, no, 2 |
| DeadSpruce | anywhere (`dead`) | 2 | 9.3 to 10.8 | 208 x 274 | 6, 6 |
| BrokenTrunk | anywhere (`dead`) | 1 | 5.3 | 50 x 139 | 6 |
| StumpFresh | anywhere (`dead`) | 1 | 0.5 | 43 x 23 | 6 |
| StumpOld | anywhere (`dead`) | 1 | 0.6 | 45 x 26 | 6 |
| FallenTrunk | anywhere (`dead`) | 2 | lies, 5.5 to 7.2 long | 514 x 86 | yes, it hides nobody |
| RootPlate | anywhere (`dead`) | 1 | lies, 5.2 long | 156 x 114 | yes, it hides nobody |

## What stays exactly as it is

Species keys, state names, shape names, the 112-day year tables, `seasonAt(key, day, u)`, the peak-colour pick, the channels
and what every byte means, the ramp table's columns, the light rule, 32 px a metre at 0.6 of true height, the pivot on the
trunk-foot column, binary alpha, and one cell and pivot for every state of a tree. The check `contract` compares them with
pass 6, value by value. The top bit of `_form` blue is never set, so today's shader reads every pass 7 sheet.

`mature` keeps its key and its four drawings in a row, so **a `mature` sheet is a drop-in for today's**, with new cell sizes.

## 1. New sheet keys

`<Key>_<habit>_<shape>[_mask|_normal|_form|_snow].png` and `<Key>_ramps.png`, as before, where the second word is now a
**habit**: `mature`, `yard`, `coast` or `dead`. Drawings stand side by side: four in a `mature` sheet, two in `yard` and
`coast` (three in the white spruce's `coast`), one or two in `dead`. Read the count from the sidecar.

| Reads it today | What must change |
|---|---|
| `TreeKit6Catalog` | rig, harness, sidecar and sheet paths; `BakeStages` lists `mature` only: it becomes each species' own list of habits |
| `tools/tree-pass-6/defs.mjs` | the sidecars are schema `tree-gameplay@2`: `HABITS` in place of `STAGES`, and `TRUNK`, `CANOPY` and `FOOTPRINT` hold **one entry a drawing** (the drawings now differ too much to share one) |
| `TreeSpeciesDef.Variants` | one number a species today; the count now belongs to the habit |
| `TreeKit6Import` | cuts `def.Variants` cells from every sheet; it must take the habit's count |
| `TreeKit6Plant`, `TreeStateRenderer.Stage` | `"mature"` is fixed in the planter; a planted tree now has a habit and a drawing |
| `TreeSheetCleanup` | see "The bake's clean-up" below |

Three more kinds of sheet are new and optional, for what falls (section 5): `<Key>_litter[_mask|_normal|_form|_snow].png`,
`<Key>_leaf.png` and `Snow_clump.png`. `falls: false` leaves them out.

Baked: `TREE_BAKE7({ dir, year: 'two' })` writes 314 PNGs and `Trees7.json`. `year: 'four'` adds `thin` and `fall`, which is
all today's reader needs.

## 2. New species

| Key | Def id, a suggestion | Habits | Note |
|---|---|---|---|
| `WhiteSpruce` | `tree.white_spruce` | mature, yard, coast | evergreen; states as the red spruce |
| `SugarMaple` | `tree.sugar_maple` | yard, mature | leaf-dropping; one peak colour, orange |
| `MountainAsh` | `tree.mountain_ash` | yard | leaf-dropping; blossom and berries in the apple's ramp columns; berries stay on the bare tree |
| `DeadSpruce` | `tree.dead_spruce` | dead, 2 drawings | |
| `BrokenTrunk`, `StumpFresh`, `StumpOld`, `RootPlate` | `tree.broken_trunk`, ... | dead, 1 drawing each | |
| `FallenTrunk` | `tree.fallen_trunk` | dead, 2 drawings | |

- **The palette** `TreeSet.gpl` needs three tones: `ws2` #33523F, `ws3` #6F8869, `dw3` #8F897B (`TreeSetTones` 27 to 30).
- **Night lamp.** `defs.mjs` calls a tree a broadleaf when it drops its leaves and is not a larch, so the sugar maple and
  the mountain ash get the lamp under the crown without a change. Dead wood is evergreen by that rule (it has one state)
  and gets none: right, but by luck, so say it in the Def.
- **The sun-shadow class.** `SunCasterRules.asset`, class `tree`, names each species. Add `WhiteSpruce*`, `SugarMaple*`,
  `MountainAsh*`, `DeadSpruce*` and `BrokenTrunk*`. **The lying pieces and the stumps want a class of their own** (section 4).
- **Dead wood has one state all year**, takes the snow byte like any tree, and does not sway.

## 3. The two-picture year (the reader change)

A leaf-dropping tree needs `full` and `bare` only. Until the reader changes, bake with `year: 'four'` and today's reader
works, at the cost in section 6.

The number that says when a leaf comes and goes is **the alpha of the full sheet's `_form`**, which today's shader already
reads as `order` for the colour turn. Its meaning does not change.

1. `TreeStateRenderer` binds both pictures: `_form` and `_normal` of `full` and of `bare` (four textures and the ramp table,
   where today there are two and the table). They share cell and pivot, so one texel address serves both.
2. It sends one more number, the step's cut: 0, 76, 140, 205 or 254 (`LEAF_STEPS` in each sidecar).
3. The shader reads the full sheet's `_form` first. If its alpha is over the cut, that texel is drawn from the full sheets.
   Otherwise **every** channel comes from the bare sheets. Never mix the two: a leaf's colour with the bare wood's normal
   gives a wrong tone.
4. The day's step comes from `leavesAt(key, day, u)`, by thirds of the days `seasonAt` already gives to spring and autumn.
   It needs a C# twin and a golden file, as `seasonAt` has.
5. The sprite's mesh must be the full rectangle, or must cover both pictures: some bare twigs reach past the leaves.

`TreeRig7.twoPicture(key, { habit, variant, step })` is the reference: a reader is right when it gives the same bytes.

**Use the five named cuts and no others.** The rig has settled the numbers so that nothing floats at those five. A cut in
between is not checked and will leave leaves hanging in the air.

The steps are chosen by the day, so a tree changes between days, not while the player watches, as today.

### The bake's clean-up

`TreeSheetCleanup` runs after the rig. Three things to know before it runs on pass 7:

- It adds snow caps to limbs at high cover. **Leave that step out for every pass 7 tree:** bare limbs
  and twigs, a conifer's dead ones and the dead spruces' too, carry their own broken white lines, and forks their own heaps,
  in the snow byte. A second set would close the gaps and could cut twigs loose.
- It clears lone pixels sheet by sheet. Pass 7 has none in the sheets, so it should report 0; anything else is a fault.
- It must leave `_form` alpha alone. As far as reading it can tell, it does.

## 4. Shadow, sorting and standing on the ground

- **Standing trees:** as today. The sprite's own silhouette sheared from the pivot; no disc and no ground pool
  (`CastsGroundContact` off). The rig's root-flare shade is the seat, now on a wider, uneven foot.
- **Which silhouette casts:** `full` at the steps `full`, `most` and `half`; `bare` at `few` and `none`. So the shadow
  changes once in autumn and once in spring, at the step where the crown looks open. With four pictures, each casts its own.
- **Lying pieces** (`FallenTrunk`, `RootPlate`): **do not shear them from the pivot.** Their far end is far away, not high
  up, and a sheared shadow would stand off the ground like a wall's. Draw the piece's own silhouette under it, moved toward
  the shadow side by its thickness.
- **Sorting.** Standing trees and stumps sort by the pivot row, as now. A lying piece crosses many rows: a person can be
  behind one end and in front of the other. Sort it by its footprint: whether the person's feet are above or below the line
  of the trunk at their own x. With one pivot row it will sometimes sort wrongly near the ends.
- **Stopping a person.** `HABITS.<habit>.TRUNK` has a circle for each standing drawing (`r_m`, with `foot_r_m` where the roots
  end); each lying piece has a `FOOTPRINT` in metres on the ground from the pivot. `proofs/dead-wood.png` draws them.
- **Headroom.** Every broadleaf yard tree clears a standing person under its outer boughs, 1.85 m at the least (the apple).
  Yard conifers are clothed to the ground: nobody walks under them.
- **Never mirror a coast drawing.** The wind blows to the north-east in every region. The sidecar says so
  (`may_mirror: false`); a planter that flips trees at random must read it. The other habits may be mirrored.
- **Coast trees lean and the shader's wind leans them more.** The sheets carry the lean of years; the shader's sway is on top.
  They may want less sway than a wood tree. That is a value to tune in the game, and it was not tried.

## 5. What falls (optional; nothing else waits for it)

- **Leaves on the ground.** One flat patch for each leaf-dropping species, its pivot under the trunk foot. It is lit as the tree
  is, in the ramp row the sidecar names (`LITTER.ramp_state`) and the tree's own peak colour. It casts no shadow and stops
  nobody.
  - It is read the other way round from the crown: a texel is drawn where its `_form` alpha is **no more than** the cut.
  - The cut comes from `litterOn(key, day, u)`, not from `leavesAt`: leaves lie from the first fall day to the end of winter.
    In spring the crown fills by the same steps, and the ground must not follow it.
  - Snow **hides** it: do not draw a texel whose snow byte is no more than the cover. It must not be whitened as a tree is.
  - It lies above the ground tiles and below every shadow, person and trunk.
  - One patch fits a wood tree. Under a yard tree lay two or three, moved apart and mirrored. It may always be mirrored.
  - It is one more thing to draw for every leaf-dropping tree, in autumn and winter only. That cost was not measured.
- **Leaves in the air.** `<Key>_leaf.png`: 8 px cells, four frames across, a row for each peak colour. Plain colour, no
  channels, so tint them with the day as other small bits are. A few at a time, only while the tree is at `most`, `half` or `few`.
- **Snow off a bough.** `Snow_clump.png`: 16 px cells, four frames: it leans, slides, falls in two, breaks up.

## 6. Memory

At 10 bytes a pixel, as the game holds a tree today (`checks/run.js memory`).

| MB (cell, px) | mature | yard | coast | total |
|---|---|---|---|---|
| RedMaple (two pictures) | 4.88 (182 x 335) | 3.36 (308 x 273) |  | 8.24 |
| RedSpruce | 1.58 (119 x 331) | 0.86 (159 x 271) |  | 2.44 |
| BlackSpruce | 0.55 (75 x 183) |  | 0.22 (104 x 105) | 0.77 |
| BalsamFir | 1.02 (95 x 269) |  | 0.28 (100 x 139) | 1.30 |
| WhitePine | 2.96 (176 x 421) | 1.60 (235 x 340) |  | 4.56 |
| WhiteCedar | 0.87 (103 x 210) | 0.38 (114 x 166) |  | 1.24 |
| Tamarack (two pictures) | 2.20 (100 x 275) |  | 0.74 (129 x 144) | 2.94 |
| WhiteBirch (two pictures) | 3.99 (172 x 290) | 2.09 (209 x 250) | 1.17 (183 x 160) | 7.25 |
| RedOak (two pictures) | 6.91 (231 x 374) | 4.19 (360 x 291) |  | 11.10 |
| TremblingAspen (two pictures) | 3.36 (136 x 309) | 1.84 (185 x 248) |  | 5.20 |
| AppleTree (two pictures) |  | 1.12 (205 x 137) |  | 1.12 |
| MountainAsh (two pictures) |  | 0.77 (134 x 143) |  | 0.77 |
| SugarMaple (two pictures) | 5.37 (180 x 373) | 2.82 (241 x 293) |  | 8.20 |
| WhiteSpruce | 1.58 (125 x 316) | 0.75 (148 x 252) | 0.65 (121 x 180) | 2.98 |
| Dead wood, eight drawings | | | | 1.28 |
| What falls | | | | 0.89 |
| **All** | **35.27** | **19.78** | **3.06** | **60.28** |
| Limit (pass 6 today) | | | | 70.55 |
| Left over | | | | 10.27 |
| The same with four pictures | | | | 105.10 |

Nothing was cut to get there. No sheet side is near 2048 px (the widest is 924 px). The two-picture year is what pays
for the new habits: **taking pass 7 in with four pictures costs 101.2 MB, 30.6 MB over the limit.** To run on today's reader
within the limit, bake only the `mature` habit and the apple first: 64.2 MB with four pictures, without what falls.

## 7. Placing them

Not done here, and the reason the habits exist.

- **A wood:** `mature` inside. At its edge, and at any gap wide enough for sun, put `yard` conifers in the front row: a wood's
  outer trees keep their low boughs. Without them the eye goes straight in between the poles.
- **A lived-in place:** one or two `yard` trees, apart, as the middle of the place. On the game's
  own metres an oak's crown is 10 to 11 m wide, a red maple's 8 to 9, a sugar maple's or a birch's 6 to 7, an apple's 5 to 6,
  a mountain ash's 3 to 4.
- **A shore:** `coast`, mixed species, close together, tallest at the back. There are two drawings of each, and they all lean
  the same way, so a row of one species shows it. The white spruce has a third, taller and straighter: put it among the others.
- **South of a path.** A tree on the south side of a path stands in front of the people on it. `SOUTH_OF_PATH_m` in each
  sidecar, and the last column of the table above, say how far north of the trunk foot the middle of the path may run, in
  metres, with nobody on it half hidden for longer than 0.75 m. It was measured up to 6 m, in leaf. `proofs/south-of-path.png`
  shows it.
  - **Yes, right beside the path:** the wood (`mature`) red maple, sugar maple, red oak, white birch, trembling aspen and white
    pine, every drawing; dead standing trees, stumps and lying pieces.
  - **Yes, for a path close by (2 to 4.5 m):** red spruce 1 to 4, white spruce 2 and 3, balsam fir 3, tamarack 1, 3 and 4,
    white cedar 3, all `mature`; and white spruce `coast` 3. Black spruce 3 is so narrow that it hides nobody as far as was measured.
  - **No:** every `yard` tree, conifers above all, and every other `coast` tree. Put them north of the path. The nearest misses
    are yard sugar maple 1, at 1.5 m, and yard aspen 1, at 1.25 m.
  - Past 6 m a high crown can hide people again, until the path is 1.19 times the tree's height away.

- **Dead wood:** a few in a hundred trees, inside a wood. A stump or a fallen trunk near a path; the fresh stump only where
  someone cuts wood.
- **A replant must choose habits, not only swap sheets.** Today's trees are all `mature`, the yards' too.

## 8. In order

1. The two-picture reader, on the red maple, against the reference bytes and beside four pictures.
2. Bake with two pictures and look at a grove plate against pass 6, summer, peak and deep snow, by day and by night.
3. The Defs, the importer and the renderer by habit; then `yard`, `coast` and the new species.
4. Dead wood: its shadow class, its sort rule, its footprints.
5. The replant, with a dry run first, as pass 6 did it.
6. What falls, last: the ground patch first, then the leaf and the snow.

## What could not be checked here

Colours under the game's day and night grade; the shader reading these sheets at all; sway on the new shapes, the coast trees
above all; the change from one leaf step to the next while someone looks; the cost of two more textures a tree on the target
machine; sorting and stopping at the lying pieces; and how a planted region looks. No game test was run.

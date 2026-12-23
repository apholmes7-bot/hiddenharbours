# St Peters village 1: what the game side needs

Source: `docs/art/rigs/st-peters-village-1/`. The plan is `plan/st-peters-village-1.plan.json`, in world units (x east, y
screen-north, 32 px each; 1 m of ground north is 0.6428 units). Every position below is in that file.

**Nothing here has been seen in the game.** It was drawn and checked with Node: no Unity, no C# and no game test was run. Rooms,
collisions, sorting, routes, the frame rate and the real light are all still to be checked in the editor.

## The line for `docs/art/rigs/README.md`

> - **`st-peters-village-1/`**: the village of St Peters, pass 1: a plan for a square, a green and the lots, the island hall, three
>   houses, what was built on to the old ones, and square and yard furniture. Loader `stPetersVillage1.js`, driver `bake.cjs`,
>   checks `checks/check.cjs`. Intake: `docs/art/st-peters-village-1-intake.md`.

## Decided by the owner, 2026-12-23

- **Nine homes.** The teacher's cape and the nurse's ell go in; `docs/vision-and-pillars.md` says so.
- **One facing.** Bake and import each building only at the facing the plan gives it: about 22 MB in all.
- **The hearth keeps 6 m** of clear ground, not 8 m, and stands where the plan puts it.
- **The hall starts tired**, and the village mends it from Rose's list.

## What differs from the brief

1. **A third building never moved: the post office.** It stands at (15, 43); its path runs to its empty lot at (18.2, 33).
2. **The white farmhouse stands on Green Row itself**, not only its fence.
3. **A fuel shed with a hand pump already stands** at (180.5, 4.2), and a hen house in Aunt Ginny's yard. The shed drawn here is what
   that lean-to becomes when it is put right. The hen house is today's art, stood a second time by the flakes.
4. **The Garden Path and the Cross Walk run through the ground kept for the tavern.** The plan takes them away.

## The order, so the village is whole after every step

| step | do | why then |
|---:|---|---|
| 1 | Import the sheets and snow sheets. Stand nothing. | |
| 2 | Move the **post office** to (16.5, 35.77). | Its path and lantern are already there. |
| 3 | Move the **red saltbox** to (23.4, 18.0) and the **white farmhouse** to (39.2, 16.9), both at cell 4, **together**: take away both old fences, lay all of Rose's Lane (y 11) as far as x 39.2, move the Farm Walk to x 31.2, and stand the new fences, walks and lanterns. | Each one's old fence crosses the other's new lot or its lane, so neither can go first. The street is clear for the first time. |
| 4 | Move the **Garden Walk**'s end to y 15.9 and hang `garden_gate` on `bluff_walk_foot`; then take away the Garden Path. | The gardeners keep a way in. |
| 5 | Move the **Green Walk** round x 0.9 and the **East Walk** to x 17.4, with their lane nodes. Then stand the **hall** (tired) at (9.3, 20.7). | Both old lines run under it. |
| 6 | Lay the square: cobbles, well, hearth, log benches, notice board, table (bare), wall, rope, lanterns. In the same step take away the old hearth, benches, board and beds, and move the harbour sign to (18.0, 6.6). | One hearth, never two or none. |
| 7 | The green and the west garden. | |
| 8 | Swap **Basil's** picture. Same position, footprint, door and rooms. | |
| 9 | What is built on, and the overlays. | Each stands alone. |
| 10 | The teacher's cape, the nurse's ell, the root cellar and its end of the lane. | |
| 11 | The boathouse, ice house, fog bell, fuel shed and drum rack. | Their ground must be looked at first. |

The hall goes in `tired`; Rose's list turns it to `mended`. The same for the fuel shed and the fog bell (`worn`, then `painted`).

## What moves

| what | from | to | facing |
|---|---|---|---|
| post office | (15, 43) | (16.5, 35.77) | 4, as now |
| red saltbox | (25, 8) | (23.4, 18.0) | 6 to **4** |
| white farmhouse | (21, 26) | (39.2, 16.9) | 5 to **4** |
| harbour sign | (9.5, 7.37) | (18.0, 6.6) | as now |

**Two houses turn, so their rooms turn with them:** the room sheet's cell, the walls' colliders, the doorway and the furniture. The
door stays on the same wall of the house. No plan here needs a door on another wall.

## Lane lines and the villagers' tree

`lanes` in the plan lists every node that changes: eight move or change parent, six are new. Names are kept.

- Everybody on Rose's Lane now reaches the store through the square. That is the reason to cross it.
- The east and farm walks each close a loop, so they stay the player's, as the five links of today do.
- **Stations to move:** the two hearth benches, the notice board, the two green benches, the garden beds and the garden bench, and the
  dooryards of the red saltbox and the farmhouse. New: the hall door, the long table (24 seats), the well, the mending, washing and
  chopping corners, the horseshoe pits.

**Paths by surface:** gravel for the street, Rose's Lane, the Green Step and the East Walk; flagstone for the Green Walk and the
walks to the store, post office, hall, red saltbox, farmhouse and nurse; cobble for the heart of the square; dirt for the rest.

## Tests that will object

Read, not run. In `StPetersVillagePlanTests`:

- **G01** counts 23 nodes and five player links; the plan has 29 nodes.
- **G06 and G08** fix the hearth at (0, 14), and its 8 m of clear ground. The new hearth is at (5.6, 13.6), about 6.5 m from the hall's
  wall. The clear space becomes **6 m**, so both need the new place and the new number.
- **G09** wants house walks of exactly three points, in dirt. Several here have two points or are flagstone.
- **G05 and G07** (4 m between footprints, the bar in sight): this kit's own check applies the same rule and passes. It leaves out the
  old tavern street, whose houses already stand closer.
- **G02 to G04** need the new yard outlines.

Tests that name today's positions, facings or number of homes will need the new ones. The canon counts **nine homes**
since 2026-12-23; the village plan and its tests still say seven, and change when the two houses are stood.

## Importing the sheets

- 32 px a metre, point filter, no compression. Cell k looks 45 k degrees clockwise from north; cell 4 shows the front. Cells run left to
  right, top to bottom. `manifest.json` gives each pivot in pixels from the cell's top left, and as Unity wants it.
- **Buildings** have colour, `_mask`, `_normal` and `_emit`. The mask, normal and emitter bytes are written by the game's own law: the
  school re-baked by this kit matches the committed sheets byte for byte.
- **Snow.** `HouseSnow/<same name>.png` is in the game's format (two bits of tone, six of threshold). `FoliageSnowBridge` finds a sheet by
  its name and size, so keep the `Village_` and `Yard_` prefixes.
- **Overlays** (`Village_dress_*`) are one picture, at cell 4. Stand each on its house's own ground point, drawn just after it. If a
  house's sheet is ever re-baked, bake its overlay again: the driver refuses when they no longer match.
- **The teacher's cape has its door on the long side**, so it stands at cell 2, as the harbour gable does.
- **What is built on** sorts behind its house's front wall, except the storm porch, which sorts before it.
- **The storm porch** stands on the porch deck and has an open doorway 0.92 m wide in line with the house's own. Its two sides block
  walking; the doorway must not. Use it at cell 4 only: at a slant the porch roof should cover it, and a separate picture cannot.
- **The rain barrel** from the dooryard rig carries a downpipe: only against a wall.

**Smoke, lanterns and doors** are in the table below, in metres from the ground point at cell 4 (east, north, up), and in pixels for every
facing in the manifest (`anchors`). **Festive points** are there too: the four eave corners of each new house, and the hall's eave and
porch gable. The standing houses keep the ones `docs/art/rigs/festive.cjs` gives them.

## Trees

The square's tree (15.3, 15.2), the green's (-2.9, 21.5) and Rose's apple are **yard-grown** trees of tree pass 7
(`treeIsoRig7.js`, habit `yard`): two mountain ashes and an apple. They are not baked here. Import them with that pass; if it is not in yet,
leave the three spots empty. The rest are trees the game already has.

## The ground

The scenes' lanes and cobbles are stand-ins, not sheets to import. What the ground kit should give: two or three flat tones, the middle
worn by wheels, a broken grassy rim; on the cobbles, a few larger stones, moss only at the rim, and a smoother way where people walk. Those
ways are `square.heart.worn` in the plan: from the hall's door to the tavern, and from lane to lane.

## Fire and lamps

`Yard_hearthRing_burning` has the flame and embers and **no glow**: the glow is the game's own lamp, at the hearth's ground point
(5.6, 13.6). The plan's `lights` lists all of them with who lights each and when.

## Rooms

Everybody else's rooms still fit. **The teacher's cape and the nurse's ell have none**: stand them with their doors shut.
`docs/art/rigs/st-peters-village-1/ROOMS-NEXT.md` lists what each could hold, with sizes.

## Memory

Uncompressed, every sheet at every facing: new houses 58 MB, what is built on 20 MB, other buildings 79 MB, overlays under 1 MB, square
and yard 16 MB: **about 175 MB**. That is too much for one village, and seven eighths of it is never seen, because a building stands at one
facing. **Bake each building only at the facing the plan gives it: about 20 MB, and 2 MB for the square and yard.** The driver keeps all
eight because the contract asks for them.

## Where the ground was not looked at

The plan is drawn on the flat shelf. These spots are proposals: the boathouse (-36.4, 40.2), the teacher's cape (36.3, 43.0), the ice house
(157.5, 9.5), the fog bell (205.6, 57.2).

## Every piece

Blocks walking: metres from the ground point, at cell 4. A porch deck is walked on and is not listed.

| sheet | cell | foot point | blocks walking (m) | door | smoke | lanterns | MB |
|---|---|---|---|---|---|---|---:|
| `Village_basilGambrel` | 434 x 472 | 217, 336 | house e -3.48 to 3.48, n -4.29 to 4.29 | (0, -4.235, 0) | (2, 1.2, 8.1) | (1.03, -4.465, 2.462) (-1.03, -4.465, 2.462) | 21.9 |
| `Village_teachersCape` | 378 x 386 | 189, 266 | house e -3.06 to 3.06, n -3.56 to 3.56 | (-3, 0, 0) | (0, 1.96, 9.06) | (-5.7, -1.24, 1.924) | 15.6 |
| `Village_nursesEll` | 472 x 410 | 236, 258 | house e -3.06 to 3.06, n -3.56 to 3.56; wing e -0.97 to 2.75, n -6.44 to -3 | (0.89, -6.44, 0) | (0, 1.96, 8.76) | (1.92, -6.67, 2.462) (-0.14, -6.67, 2.462) | 20.7 |
| `Village_islandHall_tired` | 538 x 485 | 269, 321 | e -6.6 to 6.6, n -4.5 to 4.5 | (0, -4.5, 0) | (-4.2, 0.9, 7.95) | (-1.62, -4.7, 2.2) (1.62, -4.7, 2.2) | 27.9 |
| `Village_islandHall_mended` | 538 x 485 | 269, 321 | e -6.6 to 6.6, n -4.5 to 4.5 | (0, -4.5, 0) | (-4.2, 0.9, 7.95) | (-1.62, -4.7, 2.2) (1.62, -4.7, 2.2) | 27.9 |
| `Village_fuelShed_worn` | 174 x 169 | 87, 113 | e -1.6 to 1.6, n -1.1 to 1.1 | (-0.85, -1.1, 0) | - | - | 3.1 |
| `Village_fogBell_worn` | 82 x 128 | 41, 102 | e -0.95 to 0.95, n -0.7 to 0.7 | - | - | - | 1.1 |
| `Village_fuelShed_painted` | 174 x 169 | 87, 113 | e -1.6 to 1.6, n -1.1 to 1.1 | (-0.85, -1.1, 0) | - | - | 3.1 |
| `Village_fogBell_painted` | 82 x 128 | 41, 102 | e -0.95 to 0.95, n -0.7 to 0.7 | - | - | - | 1.1 |
| `Village_rootCellar` | 200 x 149 | 100, 84 | e -2.4 to 2.4, n -1.7 to 1.9 | (0, -1.46, 0) | - | - | 3.2 |
| `Village_boathouse` | 354 x 298 | 177, 184 | e -2.4 to 2.4, n -3.3 to 3.3 | - | - | - | 11.3 |
| `Village_leanTo_harbourGable` | 142 x 160 | 71, 118 | e -1.7 to 1.7, n -0.95 to 0.95 | - | - | - | 2.4 |
| `Village_leanTo_sage` | 142 x 160 | 71, 118 | e -1.7 to 1.7, n -0.95 to 0.95 | - | - | - | 2.4 |
| `Village_backKitchen_redSaltbox` | 162 x 185 | 81, 136 | e -1.8 to 1.8, n -1.3 to 1.3 | - | (1.15, 0.45, 4.25) | - | 3.2 |
| `Village_backKitchen_white` | 162 x 185 | 81, 136 | e -1.8 to 1.8, n -1.3 to 1.3 | - | (1.15, 0.45, 4.25) | - | 3.2 |
| `Village_stormPorch_sage` | 106 x 127 | 53, 105 | e -0.81 to 0.81, n -0.75 to 0.75 | - | - | - | 1.4 |
| `Village_stormPorch_cream` | 106 x 127 | 53, 105 | e -0.81 to 0.81, n -0.75 to 0.75 | - | - | - | 1.4 |
| `Village_wallWoodshed` | 126 x 133 | 63, 99 | e -1.6 to 1.6, n -0.7 to 0.7 | - | - | - | 1.8 |
| `Village_cellarHatch` | 76 x 68 | 38, 43 | e -0.85 to 0.85, n -0.75 to 0.75 | - | - | - | 0.6 |
| `Village_cellarHatch_open` | 106 x 77 | 53, 43 | e -0.85 to 0.85, n -0.75 to 0.75 | - | - | - | 0.9 |
| `Village_outsideStair` | 130 x 195 | 65, 153 | e -2 to 2, n -0.55 to 0.55 | - | - | - | 2.7 |

| sheet | cell | facings | foot point | blocks walking (m) |
|---|---|---:|---|---|
| `Village_dress_school` | 166 x 96 | 1 | 70, 1 | none |
| `Village_dress_sage_cottage` | 184 x 345 | 1 | 72, 246 | none |
| `Village_dress_cream_saltbox` | 222 x 130 | 1 | 111, 1 | none |
| `Village_dress_white_gable` | 148 x 103 | 1 | 74, 1 | none |
| `Village_dress_red_saltbox` | 169 x 96 | 1 | 75, 1 | none |
| `Village_dress_white_farmhouse` | 221 x 148 | 1 | 82, 28 | none |
| `Yard_woodBox` | 46 x 53 | 8 | 23, 41 | e -0.5 to 0.5, n -0.3 to 0.3 |
| `Yard_washPulley` | 198 x 193 | 8 | 99, 129 | e -3 to 3, n -0.15 to 0.15 |
| `Yard_washPulley_bare` | 198 x 193 | 8 | 99, 129 | e -3 to 3, n -0.15 to 0.15 |
| `Yard_hearthRing` | 74 x 56 | 8 | 37, 32 | e -0.95 to 0.95, n -0.95 to 0.95 |
| `Yard_hearthRing_burning` | 74 x 56 | 8 | 37, 32 | e -0.95 to 0.95, n -0.95 to 0.95 |
| `Yard_logBench` | 66 x 50 | 8 | 33, 32 | e -1 to 1, n -0.22 to 0.22 |
| `Yard_longTable` | 232 x 160 | 8 | 116, 94 | e -3.6 to 3.6, n -1.15 to 1.15 |
| `Yard_longTable_set` | 234 x 161 | 8 | 117, 95 | e -3.6 to 3.6, n -1.15 to 1.15 |
| `Yard_noticeBoardRoofed` | 76 x 106 | 8 | 38, 86 | e -1 to 1, n -0.25 to 0.25 |
| `Yard_cappedWell` | 114 x 101 | 8 | 57, 64 | e -1.2 to 1.75, n -0.75 to 0.75 |
| `Yard_cappedWell_worn` | 114 x 101 | 8 | 57, 64 | e -1.2 to 1.75, n -0.75 to 0.75 |
| `Yard_drumRack` | 78 x 71 | 8 | 39, 47 | e -1.2 to 1.2, n -0.55 to 0.55 |
| `Yard_fiddlerStand` | 98 x 73 | 8 | 49, 43 | e -1.2 to 1.2, n -0.9 to 0.9 |
| `Yard_horseshoePit` | 72 x 50 | 8 | 36, 27 | e -0.9 to 0.9, n -0.65 to 0.65 |
| `Yard_horseshoePit_shoes` | 72 x 50 | 8 | 36, 27 | e -0.9 to 0.9, n -0.65 to 0.65 |
| `Yard_ropeEdge` | 74 x 66 | 8 | 37, 42 | e -1 to 1, n -0.12 to 0.12 |
| `Yard_ropeEdge_post` | 10 x 25 | 1 | 5, 22 | e -1 to 1, n -0.12 to 0.12 |
| `Yard_bankSteps` | 90 x 82 | 8 | 45, 53 | e -0.95 to 0.95, n -0.95 to 0.95 |
| `Yard_stile` | 46 x 57 | 8 | 23, 44 | e -0.6 to 0.6, n -0.55 to 0.55 |
| `Yard_plankBridge` | 88 x 84 | 8 | 44, 55 | e -1.3 to 1.3, n -0.6 to 0.6 |
| `Yard_pottingBench` | 54 x 58 | 8 | 27, 42 | e -0.8 to 0.8, n -0.35 to 0.35 |
| `Yard_choppingBlock` | 37 x 46 | 8 | 19, 38 | e -0.35 to 0.35, n -0.35 to 0.35 |
| `Yard_sawbuck` | 62 x 56 | 8 | 31, 42 | e -0.75 to 0.75, n -0.4 to 0.4 |
| `Yard_splitHeap` | 54 x 38 | 8 | 27, 21 | e -0.8 to 0.8, n -0.5 to 0.5 |
| `Yard_woodRow` | 76 x 81 | 8 | 38, 57 | e -1.1 to 1.1, n -0.25 to 0.25 |
| `Yard_woodRow_low` | 72 x 80 | 8 | 36, 56 | e -1.1 to 1.1, n -0.25 to 0.25 |
| `Yard_washTub` | 50 x 51 | 8 | 25, 36 | e -0.75 to 0.75, n -0.35 to 0.35 |
| `Yard_meshHorse` | 54 x 56 | 8 | 27, 41 | e -0.8 to 0.8, n -0.4 to 0.4 |
| `Yard_stool` | 14 x 22 | 1 | 7, 17 | e -0.2 to 0.2, n -0.2 to 0.2 |
| `Yard_buckets` | 26 x 25 | 8 | 13, 17 | e -0.4 to 0.4, n -0.2 to 0.2 |
| `Yard_basket_potato` | 16 x 19 | 1 | 8, 14 | e -0.25 to 0.25, n -0.2 to 0.2 |
| `Yard_basket_cabbage` | 16 x 19 | 1 | 8, 14 | e -0.25 to 0.25, n -0.2 to 0.2 |
| `Yard_basket_berries` | 16 x 19 | 1 | 8, 14 | e -0.25 to 0.25, n -0.2 to 0.2 |
| `Yard_lowWall_run1` | 66 x 57 | 8 | 33, 35 | e -1 to 1, n -0.25 to 0.25 |
| `Yard_lowWall_run2` | 66 x 57 | 8 | 33, 35 | e -1 to 1, n -0.25 to 0.25 |
| `Yard_lowWall_run3` | 66 x 57 | 8 | 33, 35 | e -1 to 1, n -0.25 to 0.25 |
| `Yard_lowWall_run4` | 66 x 57 | 8 | 33, 35 | e -1 to 1, n -0.25 to 0.25 |
| `Yard_lowWall_end` | 24 x 33 | 1 | 12, 26 | e -1 to 1, n -0.25 to 0.25 |
| `Yard_lowWall_corner` | 28 x 38 | 1 | 14, 30 | e -1 to 1, n -0.25 to 0.25 |
| `Yard_seesaw_w` | 104 x 84 | 8 | 52, 60 | e -1.6 to 1.6, n -0.35 to 0.35 |
| `Yard_seesaw_level` | 104 x 68 | 8 | 52, 52 | e -1.6 to 1.6, n -0.35 to 0.35 |
| `Yard_seesaw_e` | 104 x 84 | 8 | 52, 60 | e -1.6 to 1.6, n -0.35 to 0.35 |
| `Yard_gate_postRail_shut` | 64 x 61 | 8 | 32, 45 | e -0.9 to 0.9, n -0.08 to 0.08 |
| `Yard_gate_postRail_open` | 120 x 102 | 8 | 60, 66 | e -0.9 to 0.9, n -0.08 to 0.08 |
| `Yard_gate_wire_shut` | 64 x 63 | 8 | 32, 47 | e -0.9 to 0.9, n -0.08 to 0.08 |
| `Yard_gate_wire_open` | 120 x 104 | 8 | 60, 67 | e -0.9 to 0.9, n -0.08 to 0.08 |
| `Yard_gate_stone_shut` | 64 x 60 | 8 | 32, 44 | e -0.9 to 0.9, n -0.08 to 0.08 |
| `Yard_gate_stone_open` | 118 x 95 | 8 | 59, 60 | e -0.9 to 0.9, n -0.08 to 0.08 |
| `Yard_beanPoles_spring` | 98 x 113 | 8 | 49, 81 | e -1.5 to 1.5, n -0.65 to 0.65 |
| `Yard_flowerBorder_spring` | 86 x 62 | 8 | 43, 34 | e -1.3 to 1.3, n -0.4 to 0.4 |
| `Yard_beanPoles_summer` | 98 x 113 | 8 | 49, 81 | e -1.5 to 1.5, n -0.65 to 0.65 |
| `Yard_flowerBorder_summer` | 86 x 74 | 8 | 43, 46 | e -1.3 to 1.3, n -0.4 to 0.4 |
| `Yard_beanPoles_fall` | 98 x 113 | 8 | 49, 81 | e -1.5 to 1.5, n -0.65 to 0.65 |
| `Yard_flowerBorder_fall` | 86 x 63 | 8 | 43, 35 | e -1.3 to 1.3, n -0.4 to 0.4 |
| `Yard_beanPoles_winter` | 98 x 113 | 8 | 49, 81 | e -1.5 to 1.5, n -0.65 to 0.65 |
| `Yard_flowerBorder_winter` | 86 x 60 | 8 | 43, 32 | e -1.3 to 1.3, n -0.4 to 0.4 |

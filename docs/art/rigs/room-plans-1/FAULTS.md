# Faults in the 94 room plans, the worst first

212 faults: 83 in 40 buildings, and 129 rows that want a picture nobody has baked. The other 54 buildings have no fault but, some of them, a missing picture. Found by `checks/check.cjs`; no kit was changed.
Numbers in brackets are house metres (`FORM.md`). `review/` has a floor map of every storey with each fault in red.

## Before anything else

1. **Aunt Ginny’s room is drawn for a door to the east. Her house stands in the game with its door to the west** (`RoomFixturePlan.GinnyCottageDoor`). Her plan file also counts +x to the north, which with an east door is your right as you come in: every other plan has +x to your left, and that is how the game turns a plan into the world. Placed as it is, her walls would block north for south. The form turns her x about, so that it is right for the picture as drawn. Mend, one of two: bake her two storeys left to right mirrored, which gives today’s house exactly, door west and stair north; or turn the house, and with it the path and the yard.
2. **93 pictures are not baked**, wanted by 129 rows in 21 buildings, mostly the shop fittings in Cumberland and Rice Point. Their kits draw them in memory and never saved them. Mend: bake those 93; the names are at the end.
3. **Nine Mile Creek has no wall strips.** The other three kits have each partition once more by itself, so that a person behind it is hidden to the waist. There the partitions are only in the room picture, and a person behind one would stand in front of it. Mend: bake strips, as the other kits do.

## Building by building

### the harbour gable (`stp.harbour_gable`, St Peters)

| what | where | fault | mend |
|---|---|---|---|
| street door | ground | the south door at (0, 3.96) stands 0.60 m outside the wall | Plan file only: door y 3.96 becomes 3.36. The picture is right. |
| place | ground | nobody can get to shower.23 to wash, at (3.45, 1.94); the nearest free floor is 0.23 m off, at (3.22, 1.94) | Move the point to the free floor, (3.22, 1.94), or move the piece as far. |
| facing | ground | stool.15 has its back or side to cardTable.12 | A stool has no back, so the picture may stay. Seat the person facing the table, not the way the stool faces. |
| facing | ground | stool.16 has its back or side to cardTable.12 | A stool has no back, so the picture may stay. Seat the person facing the table, not the way the stool faces. |

### The fish market (`nmc.east_block`, Nine Mile Creek)

| what | where | fault | mend |
|---|---|---|---|
| doorway | ground, festive | festive:festiveTree.2 stands in the doorway at (0.85, -1.4) | Move the tree along the wall, clear of the doorway and of the point one stands at. |
| room | ground, festive | nobody can get into the cutting room | Move the tree along the wall, clear of the doorway and of the point one stands at. |
| doorway | ground, festive | nobody gets through the doorway at (0.85, -1.4) | Move the tree along the wall, clear of the doorway and of the point one stands at. |
| doorway | ground, festive | nobody gets through the doorway at (0.65, -4) | Move the tree along the wall, clear of the doorway and of the point one stands at. |
| place | ground, festive | nobody can get to iceBin.10 to stand, at (5.2, -4.6) | Move the tree along the wall, clear of the doorway and of the point one stands at. |
| place | ground, festive | nobody can get to dishSink.11 to wash, at (3.4, -4.9) | Move the tree along the wall, clear of the doorway and of the point one stands at. |
| place | ground, festive | nobody can get to toilet.13 to toilet, at (0.75, -4.9); the nearest free floor is 1.20 m off, at (-0.45, -4.9) | Move the tree along the wall, clear of the doorway and of the point one stands at. |
| street door | ground | the north door at (-0.7, -6.2) is 0.80 m wide | A back door for the look of it. Draw it 0.90 m wide, or let nobody through. |

### The bakery and its café corner (`nmc.corner_block`, Nine Mile Creek)

| what | where | fault | mend |
|---|---|---|---|
| doorway | ground, festive | festive:festiveTree.8 stands in the doorway at (3.5, -0.1) | Move the tree along the wall, clear of the doorway and of the point one stands at. |
| table | ground | deskLamp.45 stands on nothing, 1.75 m up | It stands 1.75 m up with nothing under it. Lower it to a table, or hang it. |
| street door | ground | the north door at (1.92, -6.75) is 0.73 m wide | A back door for the look of it. Draw it 0.90 m wide, or let nobody through. |

### The visitor information centre (`nmc.visitor`, Nine Mile Creek)

| what | where | fault | mend |
|---|---|---|---|
| place | ground, festive | nobody can get to wallMapBay.0 to stand, at (0, -3.4); the nearest free floor is 0.40 m off, at (0, -3.8) | Move the tree along the wall, clear of the doorway and of the point one stands at. |
| spare place | ground | 1 of the 3 places to browse at bayModel.1 cannot be used, the first at (2.8, 0.8); the nearest free floor is 0.60 m off, at (3.4, 0.8) | The other places serve. Leave this one out. |

### The dining room (`nmc.restaurant`, Nine Mile Creek)

| what | where | fault | mend |
|---|---|---|---|
| doorway | ground | settle.33 stands in the doorway at (0.91, -1.9) | Move the settle 0.4 m along the wall. |
| place | ground | nobody can get to counter.26 to serve, at (6.86, 4.6), which is outside the room; the nearest free floor is 1.09 m off, at (6.18, 5.45) | The point lies through the wall: turn it to the front of the piece, (6.18, 5.45). |
| place | ground | nobody can get to counter.27 to serve, at (6.86, 1.6), which is outside the room; the nearest free floor is 1.09 m off, at (6.18, 0.75) | The point lies through the wall: turn it to the front of the piece, (6.18, 0.75). |
| place | ground | nobody can get to sideboard, counter.28 to serve, at (4.61, -2.25); the nearest free floor is 0.47 m off, at (5.08, -2.25) | The waiter stands on the kitchen side of the wall. Move the point to the free floor on that side. |
| place | ground | nobody can get to passCounter.53 to serve, at (3.41, -2); the nearest free floor is 0.90 m off, at (3.43, -1.1) | The waiter stands on the kitchen side of the wall. Move the point to the free floor on that side. |
| place | ground | nobody can get to sideboard, counter.28 to stand, at (4.61, -0.85); the nearest free floor is 0.15 m off, at (4.63, -1) | Move the point to the free floor, (4.63, -1), or move the piece as far. |
| place | ground | nobody can get to lobsterTank.35 to browse, at (-1.44, 0.9); the nearest free floor is 0.17 m off, at (-1.27, 0.9) | Move the point to the free floor, (-1.27, 0.9), or move the piece as far. |

### the second house on the route, the oldest (`cmb.house_7`, Cumberland)

| what | where | fault | mend |
|---|---|---|---|
| spare place | upper | the point to stand at beside bedWoodSingle.6, at (5.25, 4.9), which is outside the room; the nearest free floor is 1.65 m off, at (3.6, 4.9) | The point lies through the wall: turn it to the front of the piece, (3.6, 4.9). |
| place | ground | nobody can get to organ.5 to stand, at (3.9, -0.6); the nearest free floor is 0.43 m off, at (4.05, -1) | Move the point to the free floor, (4.05, -1), or move the piece as far. |
| spare place | upper | the point to stand at beside cot.7, at (4.1, 3.85), is not free; the nearest free floor is 0.47 m off, at (3.65, 3.7) | The bed itself can be got to. Stand up on the free side, at (3.65, 3.7). |

### house 2, the sociable one (`cmb.house_2`, Cumberland)

| what | where | fault | mend |
|---|---|---|---|
| spare place | upper | the point to stand at beside bunk.0, at (-2.36, -4.55), which is outside the room; the nearest free floor is 1.36 m off, at (-1.1, -4.05) | The point lies through the wall: turn it to the front of the piece, (-1.1, -4.05). |
| place | upper | nobody can get to writingDesk.6 to stand, at (0.25, 1.3); the nearest free floor is 0.50 m off, at (0.75, 1.3) | Move the point to the free floor, (0.75, 1.3), or move the piece as far. |

### house 3, the retired couple’s (`cmb.house_3`, Cumberland)

| what | where | fault | mend |
|---|---|---|---|
| spare place | ground | the point to stand at beside bedWoodDouble.21, at (-4.7, 4.35), which is outside the room; the nearest free floor is 1.43 m off, at (-3.4, 3.75) | The point lies through the wall: turn it to the front of the piece, (-3.4, 3.75). |
| place | ground | nobody can get to workBench.10 to stand, at (3.55, -2.9); the nearest free floor is 0.45 m off, at (3.1, -2.9) | Move the point to the free floor, (3.1, -2.9), or move the piece as far. |

### house 5, the widow’s (`cmb.house_5`, Cumberland)

| what | where | fault | mend |
|---|---|---|---|
| spare place | upper | the point to stand at beside bedWoodSingle.6, at (-4, 3.9), which is outside the room; the nearest free floor is 1.41 m off, at (-2.7, 3.35) | The point lies through the wall: turn it to the front of the piece, (-2.7, 3.35). |
| place | ground | nobody can get to sewingMachine.20 to stand, at (-4.4, -3.05); the nearest free floor is 0.50 m off, at (-4.9, -3.05) | Move the point to the free floor, (-4.9, -3.05), or move the piece as far. |

### the south farmhouse (`cmb.south_farmhouse`, Cumberland)

| what | where | fault | mend |
|---|---|---|---|
| spare place | upper | the point to stand at beside bedIronSingle.7, at (5.58, 2), which is outside the room; the nearest free floor is 1.36 m off, at (5.05, 0.75) | The point lies through the wall: turn it to the front of the piece, (5.05, 0.75). |
| spare place | upper | the point to stand at beside bedWoodDouble.0, at (-0.35, 0.95), is not free; the nearest free floor is 0.30 m off, at (-0.3, 0.65) | The bed itself can be got to. Stand up on the free side, at (-0.3, 0.65). |
| spare place | upper | the point to stand at beside bedIronSingle.4, at (2.68, 2), is not free; the nearest free floor is 0.62 m off, at (3.3, 2) | The bed itself can be got to. Stand up on the free side, at (3.3, 2). |

### the brook house (`rpt.brook_house`, Rice Point)

| what | where | fault | mend |
|---|---|---|---|
| spare place | upper | the point to stand at beside bedIronSingle.7, at (2.2, -5.08), which is outside the room; the nearest free floor is 1.63 m off, at (2.2, -3.45) | The point lies through the wall: turn it to the front of the piece, (2.2, -3.45). |
| place | ground | nobody can get to netFrame.0 to stand, at (2.4, 2); the nearest free floor is 0.45 m off, at (1.95, 2) | Move the point to the free floor, (1.95, 2), or move the piece as far. |

### the strand house (`rpt.strand_house`, Rice Point)

| what | where | fault | mend |
|---|---|---|---|
| spare place | upper | the point to stand at beside bedIronSingle.8, at (-4.6, 2.13), which is outside the room; the nearest free floor is 1.38 m off, at (-3.35, 1.55) | The point lies through the wall: turn it to the front of the piece, (-3.35, 1.55). |
| place | ground | nobody can get to plateDresser.11 to stand, at (-4.7, -0.3); the nearest free floor is 0.97 m off, at (-3.8, -0.65) | Move the point to the free floor, (-3.8, -0.65), or move the piece as far. |

### The deli (`nmc.east_corner`, Nine Mile Creek)

| what | where | fault | mend |
|---|---|---|---|
| place | ground | nobody can get to counter.1 to serve, at (2.5, -6.5), which is outside the room; the nearest free floor is 1.20 m off, at (2.5, -5.3) | The point lies through the wall: turn it to the front of the piece, (2.5, -5.3). |
| street door | ground | the north door at (-0.42, -6.3) is 0.75 m wide | A back door for the look of it. Draw it 0.90 m wide, or let nobody through. |

### resort cottage 1 (`cmb.cottage_1`, Cumberland)

| what | where | fault | mend |
|---|---|---|---|
| spare place | upper | the point to stand at beside bedIronSingle.3, at (-2.6, 2.58), which is outside the room; the nearest free floor is 1.38 m off, at (-1.35, 2) | The point lies through the wall: turn it to the front of the piece, (-1.35, 2). |

### the north farmhouse (`cmb.north_farmhouse`, Cumberland)

| what | where | fault | mend |
|---|---|---|---|
| spare place | upper | the point to stand at beside bedWoodDouble.3, at (4.1, 1.95), which is outside the room; the nearest free floor is 1.41 m off, at (3.55, 0.65) | The point lies through the wall: turn it to the front of the piece, (3.55, 0.65). |

### The fishing gear floor (`nmc.wholesale_fish`, Nine Mile Creek)

| what | where | fault | mend |
|---|---|---|---|
| place | ground | nobody can get to anchors, anchorRow.12 to browse, at (-7.2, 7.2), which is outside the room; the nearest free floor is 1.23 m off, at (-6.05, 6.75) | The point lies through the wall: turn it to the front of the piece, (-6.05, 6.75). |

### the wharf house (`rpt.wharf_house`, Rice Point)

| what | where | fault | mend |
|---|---|---|---|
| doorway | upper | nobody gets through the doorway at (-1.2, -2.32) | The floor of the corridor and of the bathroom do not meet under the doorway at (-1.2, -2.32). Join the two areas in the kit. |

### the inn (`cmb.inn`, Cumberland)

| what | where | fault | mend |
|---|---|---|---|
| place | ground | nobody can get to longBar.101 to stand, at (15.67, -5.55); the nearest free floor is 0.22 m off, at (15.45, -5.55) | Move the point to the free floor, (15.45, -5.55), or move the piece as far. |
| place | ground | nobody can get to writingDesk.133 to stand, at (-13.6, 8.15); the nearest free floor is 0.47 m off, at (-14.05, 8.3) | Move the point to the free floor, (-14.05, 8.3), or move the piece as far. |
| place | ground | nobody can get to organ.152 to stand, at (-26.2, -0.06); the nearest free floor is 0.45 m off, at (-26.65, -0.05) | Move the point to the free floor, (-26.65, -0.05), or move the piece as far. |
| place | upper | nobody can get to writingDesk.175 to stand, at (11.4, -8.2); the nearest free floor is 0.43 m off, at (11, -8.35) | Move the point to the free floor, (11, -8.35), or move the piece as far. |
| facing | ground | barStool.102 has its back or side to longBar.101 | A stool has no back, so the picture may stay. Seat the person facing the table, not the way the stool faces. |
| facing | ground | barStool.103 has its back or side to longBar.101 | A stool has no back, so the picture may stay. Seat the person facing the table, not the way the stool faces. |
| facing | ground | barStool.104 has its back or side to longBar.101 | A stool has no back, so the picture may stay. Seat the person facing the table, not the way the stool faces. |
| facing | ground | barStool.105 has its back or side to longBar.101 | A stool has no back, so the picture may stay. Seat the person facing the table, not the way the stool faces. |
| facing | ground | barStool.106 has its back or side to longBar.101 | A stool has no back, so the picture may stay. Seat the person facing the table, not the way the stool faces. |
| facing | upper | stool.176 has its back or side to writingDesk.175 | A stool has no back, so the picture may stay. Seat the person facing the table, not the way the stool faces. |

### the cove house (`rpt.cove_house`, Rice Point)

| what | where | fault | mend |
|---|---|---|---|
| place | ground | nobody can get to toilet.14 to toilet, at (-2.12, -2.95); the nearest free floor is 0.99 m off, at (-1.7, -2.05) | Move the point to the free floor, (-1.7, -2.05), or move the piece as far. |
| spare place | ground | the point to stand at beside bunk.13, at (-2.22, -2.24), is not free; the nearest free floor is 0.55 m off, at (-1.7, -2.05) | The bed itself can be got to. Stand up on the free side, at (-1.7, -2.05). |

### the cream saltbox (`stp.cream_saltbox`, St Peters)

| what | where | fault | mend |
|---|---|---|---|
| place | ground | nobody can get to toilet.18 to toilet, at (2.15, 2.48); the nearest free floor is 0.24 m off, at (2.13, 2.72) | Move the point to the free floor, (2.13, 2.72), or move the piece as far. |
| drawing order | ground | the kit draws oilLamp.12 before tableRound.9, which then covers 40 pixels of it; the form draws them the other way | The kit’s scene lets the table hide what stands on it. The form draws it after its table, which is right. |

### the marina office and chandlery (`cmb.marina_office`, Cumberland)

| what | where | fault | mend |
|---|---|---|---|
| place | ground | nobody can get to radioDesk.2 to stand, at (5.98, -2.2); the nearest free floor is 0.45 m off, at (6, -1.75) | Move the point to the free floor, (6, -1.75), or move the piece as far. |

### The chandlery (`nmc.chandlery`, Nine Mile Creek)

| what | where | fault | mend |
|---|---|---|---|
| overlap | ground, festive | stepShelf.5 and festive:festiveTree.2 stand in one spot | Move the tree half a metre off the piece. |

### The pharmacy (`nmc.pharmacy`, Nine Mile Creek)

| what | where | fault | mend |
|---|---|---|---|
| overlap | ground, festive | waitChair.12 and festive:festiveTree.3 stand in one spot | Move the tree half a metre off the piece. |

### the ice house (`rpt.ice_house`, Rice Point)

| what | where | fault | mend |
|---|---|---|---|
| way in | upper | the plan gives no way in | The upper floor has no stair, only a hatch. Add a ladder and a landing, or keep it shut. |

### the school (`stp.school`, St Peters)

| what | where | fault | mend |
|---|---|---|---|
| place | ground | nobody can get to basin.19 to wash, at (2.15, 2.94); the nearest free floor is 0.18 m off, at (1.97, 2.94) | Move the point to the free floor, (1.97, 2.94), or move the piece as far. |

### over the post office (`stp.post_office_loft`, St Peters)

| what | where | fault | mend |
|---|---|---|---|
| facing | upper | stool.4 has its back or side to trestle.2 | A stool has no back, so the picture may stay. Seat the person facing the table, not the way the stool faces. |

### the hall (`cmb.hall`, Cumberland)

| what | where | fault | mend |
|---|---|---|---|
| place | ground | nobody can get to lectern.5 to stand, at (-6, -0.5); the nearest free floor is 1.05 m off, at (-4.95, -0.5) | The lectern is on the stage, and the kit keeps people off the stage. Open the stage by its steps, or leave the lectern unused. |
| overlap | ground | paintedFlat.1 and paintedFlat.2 stand in one spot | By design: two flats stand one before the other. Make them one piece that blocks. |

### the beach canteen (`cmb.beach_canteen`, Cumberland)

| what | where | fault | mend |
|---|---|---|---|
| name | ground, shut | the set takes away "cooler lit", and no row has that name | The row is named "cooler". Name it so in the set, or the cooler stays lit when the place is shut. |

### The antiques shop (`nmc.antiques`, Nine Mile Creek)

| what | where | fault | mend |
|---|---|---|---|
| street door | ground | the north door at (1.45, -5.5) is 0.68 m wide | A back door for the look of it. Draw it 0.90 m wide, or let nobody through. |

### The flower shop (`nmc.flowers`, Nine Mile Creek)

| what | where | fault | mend |
|---|---|---|---|
| street door | ground | the north door at (-1.45, -5.25) is 0.68 m wide | A back door for the look of it. Draw it 0.90 m wide, or let nobody through. |

### The outfitter (`nmc.outfitter`, Nine Mile Creek)

| what | where | fault | mend |
|---|---|---|---|
| street door | ground | the north door at (-2.4, -5.5) is 0.68 m wide | A back door for the look of it. Draw it 0.90 m wide, or let nobody through. |

### the floating bar (`cmb.float_bar`, Cumberland)

| what | where | fault | mend |
|---|---|---|---|
| table | ground | lampTableM.2 stands on nothing, 0.95 m up | It stands on the bar, which is painted into the deck. Name the bar as its table. |
| way in | ground | the plan gives no way in | By design: an open deck, and the kit walks nobody on it. Give it a gangway before anybody is let on. |

### The hall (`nmc.hall`, Nine Mile Creek)

| what | where | fault | mend |
|---|---|---|---|
| drawing order | ground | the kit draws urn.29 before hatCounter.28, which then covers 132 pixels of it; the form draws them the other way | The kit’s scene lets the table hide what stands on it. The form draws it after its table, which is right. |
| drawing order | ground | the kit draws cupTray.30 before hatCounter.28, which then covers 123 pixels of it; the form draws them the other way | The kit’s scene lets the table hide what stands on it. The form draws it after its table, which is right. |

### the boat shed (`cmb.boat_shed`, Cumberland)

| what | where | fault | mend |
|---|---|---|---|
| overlap | ground | chainHoist.3 and engine.4 stand in one spot | By design: the engine hangs in the hoist. Let only the hoist block. |

### change hut 2 (`cmb.change_hut_2`, Cumberland)

| what | where | fault | mend |
|---|---|---|---|
| room | ground | nobody can get into the cupboard | By design: a locked cupboard. Mark the room shut in the kit. |

### Basil’s gambrel (`stp.basil_house`, St Peters)

| what | where | fault | mend |
|---|---|---|---|
| drawing order | ground | the kit draws oilLamp.5 before dropLeaf.3, which then covers 32 pixels of it; the form draws them the other way | The kit’s scene lets the table hide what stands on it. The form draws it after its table, which is right. |

### the island hall (`stp.island_hall`, St Peters)

| what | where | fault | mend |
|---|---|---|---|
| drawing order | ground | the kit draws cupTray.6 before hatCounter.0, which then covers 116 pixels of it; the form draws them the other way | The kit’s scene lets the table hide what stands on it. The form draws it after its table, which is right. |

### the nurse’s ell (`stp.nurses_ell`, St Peters)

| what | where | fault | mend |
|---|---|---|---|
| drawing order | ground | the kit draws the wall strip part2 before vaseFlowers.10, which then covers 12 pixels of it; the form draws them the other way | The kit draws the flowers over the low wall in front of them. The form draws the wall last, which is right. |

### the sage cottage (`stp.sage_cottage`, St Peters)

| what | where | fault | mend |
|---|---|---|---|
| drawing order | ground | the kit draws tableLamp.22 before chestDrawers.21, which then covers 40 pixels of it; the form draws them the other way | The kit’s scene lets the table hide what stands on it. The form draws it after its table, which is right. |

### the teacher’s cape (`stp.teachers_cape`, St Peters)

| what | where | fault | mend |
|---|---|---|---|
| drawing order | ground | the kit draws oilLamp.22 before dropLeaf.20, which then covers 32 pixels of it; the form draws them the other way | The kit’s scene lets the table hide what stands on it. The form draws it after its table, which is right. |

## Pictures not baked

| building | rows without a picture |
|---|---:|
| the inn (`cmb.inn`) | 36 |
| the clubhouse (`cmb.clubhouse`) | 28 |
| the general store (`cmb.store`) | 13 |
| the marina office and chandlery (`cmb.marina_office`) | 10 |
| the harbour office (`rpt.harbour_office`) | 8 |
| the boat shed (`cmb.boat_shed`) | 4 |
| the church (`cmb.church`) | 4 |
| the hall (`cmb.hall`) | 4 |
| the garage of house 2 (`cmb.garage_2`) | 3 |
| the beach canteen (`cmb.beach_canteen`) | 2 |
| the floating bar (`cmb.float_bar`) | 2 |
| house 5, the widow’s (`cmb.house_5`) | 2 |
| the marina washrooms (`cmb.marina_washrooms`) | 2 |
| the gear store (`rpt.gear_store`) | 2 |
| the ice house (`rpt.ice_house`) | 2 |
| the net loft (`rpt.net_loft`) | 2 |
| house 3, the retired couple’s (`cmb.house_3`) | 1 |
| The fish market (`nmc.east_block`) | 1 |
| The dining room (`nmc.restaurant`) | 1 |
| the marsh cottage (`rpt.marsh_cottage`) | 1 |
| the wharf house (`rpt.wharf_house`) | 1 |

`Home_hallRunner_red`, `Home_panRow_iron`, `sf_ballRack_N`, `sf_bikeStand_804c7_E`, `sf_bikeStand_98d47_E`, `sf_chair_27cfc_E`, `sf_chair_27cfc_W`, `sf_clothesRail_d6008_S`, `sf_coatPegs_S`, `sf_copperPans_S`, `sf_counter_130c6_E`, `sf_counter_13a5f_S`, `sf_counter_983ac_S`, `sf_counter_cc4bd_S`, `sf_counter_f3abb_S`, `sf_dishSink_381aa_S`, `sf_dishSink_5f678_S`, `sf_doormat_1e693_S`, `sf_doormat_21ce5_S`, `sf_doormat_4df68_S`, `sf_doormat_5be2c_S`, `sf_doormat_600b0_S`, `sf_doormat_7d697_S`, `sf_doormat_8aff0_S`, `sf_doormat_9822f_S`, `sf_doormat_a4f5e_S`, `sf_doormat_c032c_S`, `sf_doormat_dbd59_S`, `sf_doormat_fe920_S`, `sf_dressForm_S`, `sf_dustCloth_26cce_S`, `sf_dustCloth_4df68_S`, `sf_dustCloth_c7927_S`, `sf_dustCloth_d1b41_E`, `sf_dustCloth_d1b41_S`, `sf_dustCloth_df28a_S`, `sf_easel_E`, `sf_engine_N`, `sf_engine_W`, `sf_filing_e4b2e_E`, `sf_filing_e4b2e_S`, `sf_floatBin_S`, `sf_glassCounter_deli_a0631_S`, `sf_leafletRack_N`, `sf_lockers_89380_S`, `sf_lockers_9e79a_S`, `sf_lockers_ad984_S`, `sf_lockers_e4b2e_S`, `sf_officeDesk_381aa_S`, `sf_officeDesk_863d4_S`, `sf_officeDesk_e257f_S`, `sf_oilskinRail_d6008_S`, `sf_outboards_5f678_S`, `sf_prepTable_98128_S`, `sf_readingBench_5396b_N`, `sf_readingBench_87160_E`, `sf_readingBench_87160_W`, `sf_readingBench_96a03_E`, `sf_readingBench_96a03_W`, `sf_readingBench_ca734_E`, `sf_readingBench_ca734_N`, `sf_readingBench_e4c9d_N`, `sf_readingBench_eebe2_S`, `sf_rug_1cdaa_S`, `sf_rug_5953b_S`, `sf_rug_74edd_S`, `sf_rug_e8474_S`, `sf_rug_f7bd4_S`, `sf_sacks_E`, `sf_sacks_N`, `sf_servery_98128_E`, `sf_stage_26b0b_S`, `sf_stage_feb28_S`, `sf_stepShelf_marine_6ef78_W`, `sf_stockRack_parcels_22f13_W`, `sf_stockRack_parcels_cff6c_E`, `sf_stockRack_parcels_cff6c_W`, `sf_stockRack_stock_915a4_W`, `sf_stockRack_stock_cb520_E`, `sf_stockRack_stock_ccc58_W`, `sf_stoveRange_381aa_S`, `sf_stoveRange_41e4c_S`, `sf_tableTwo_142a5_S`, `sf_tableTwo_27cfc_S`, `sf_tallRack_1b101_E`, `sf_tallRack_1b101_W`, `sf_trayRack_E`, `sf_trunk_N`, `sf_trunk_W`, `sf_waitChair_c440c_W`, `sf_washStall_27779_S`, `sf_washStall_4c73a_S`, `sf_washStall_a6e84_S`

## The foot the game has now

The walk above is for a person 0.50 m wide. The game’s foot is 0.70 m across on a floor that is squashed up the screen, so it needs 1.09 m from north to south. It cannot get to 273 more things, nearly all of them points close to a counter, which it uses from a step away: `checks/foot.json`. Those that matter:

- the wharf house, upper: nobody can get into the bathroom.
- the harbour gable, ground: nobody can get in at (0, 3.36).
- the nurse’s ell, ground: the foot of the stair at (-2.37, 1.45) cannot be reached.
- the white farmhouse, ground: the foot of the stair at (3.19, -0.05) cannot be reached.
- the white gable, ground: the foot of the stair at (2.79, 0.5) cannot be reached.

Mend: a smaller foot indoors (0.50 m), or a person counts as there when within 0.45 m, as the kits’ own checks do.

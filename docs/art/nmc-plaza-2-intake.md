# The plaza of Nine Mile Creek, pass 2: intake

For whoever puts it into the game. Source and bake: `docs/art/rigs/nmc-plaza-2/`. Every size, pivot, sorting line, lamp, word and place is in `bake/plaza.json`; this page says what to do with them.
**None of this has been run in the game.** It was made and checked with Node alone. The art is ready to be placed, except where "What still reads wrong" says otherwise.

## Where the brief and the files differ

1. **The stores' sorting line is wrong today.** The record sorts the grocery at y 108.5 and the hardware store at y 110, the front of the plan. Both pictures are drawn with their doors at y 112.1 and 113.2. Everything on the walk between those lines, the player too, would vanish behind the store. Use the lines in the table below (grocery 8.3 m, hardware 7.8 m south of the ground point).
2. **Each dock wing stands further north than its store.** One sorting line cannot serve both. A person right at the lifts (y 116 to 118) would show in front of nothing and behind the picture. Cut the picture at column 987 (grocery) and 358 (hardware) into two sprites, the wing sorting at its own wall: y 120 for both.
3. **Fences drawn north to south are too short on the map today.** They were drawn squashed: the run at x -258 covers about 12 of its 18.5 m. They come in 4 m lengths at map scale now, and so does the cart return.
4. **The new lit overlays are cut to their ink**, with a pivot of their own, as in the outskirts pass. `lit-sign-sidecar.md` asks for a lit picture as large as the day one: the reader must learn the cut form, or pad them on import.
5. The files count 2,799 and 2,210 see-through pixels inside the two pictures, exactly as the brief says. The side boards' contrast is 1.6 to 1, as it says.

## What lies over what

From the bottom: day, snow, December (`fest`), night glass, lit sign, December at night. `closed` (blinds and a CLOSED card) lies over the day picture after closing; leave `night` and `sign` out then. Each overlay lands by its own pivot on the place of its day picture.

- **Front pieces.** `canopy_day` goes at the hardware store's ground point and sorts on its posts. `bollards` is a row of its own.
- **Take off** today's `_night` and `_glow` pictures, and the gooseneck lamps over both signs with their lights: the signs are lit from inside.
- **Lamps** are points. Those with `staysOnAfterClosing` burn all night; the rest go out with the shops.
- **December** is Hard Winter 10 to 18: `fest` overlays, `festTree`, the rooms' `when` rows, and `stringLights` for the game to hang. No bulb is painted.
- **Winter.** Lay `winterGround` over the summer ground, take in the rows marked `inForWinter` and everything whose season is summer, and set out what is marked winter.

## The ground

`lay` 0 surfaces, 1 what is set in them, 2 what is left on them, 3 snow; within a lay, the plan's order. All of it goes under everything that stands. `ploughHeapL` and `ploughHeapS` stand and block. `greenWalk` and `cartReturn` lie over painted stalls: all 36 are painted.

**The road file needs** (proposals, in its own style):

| Id | What | Points | Width |
|---|---|---|---|
| `drive.nmc_plaza_front_lane` | town asphalt, both ways, no bands | (-256, 101) to (-197, 101) | 7 |
| `drive.nmc_plaza_lane_west` | the way south through the strip | (-253, 97.5) to (-253, 96) | 6 |
| `yard.nmc_plaza_lumber_floor` | gravel, the yard's floor | (-273, 78) to (-273, 142) | 30 |
| `walk.nmc_plaza_front` | slab, the front walk | (-256.5, 107.4) to (-198, 107.4) | 5.8 |
| `walk.nmc_plaza_r91` | slab, from Route 91 to the crossing | (-187.2, 99.6) to (-180.2, 99.6) | 1.5 |

Its east drive must be measured again against the buildings: the court's east edge is x -186.5 and the wing's east wall x -187.

## What else the game side must do

- **The stand-in house at (-206, 116)**, step at (-206, 112.5), stands on the grocery's lot. It is the fishing rod shop: keep it reachable until it has a new place. The cottage at (-208, 60) stands on the south stalls.
- **Rows that go:** `prop.nmc_lot_strip_01`, `_02`, `_03`, `prop.nmc_lot_strip2_w`, `_c`, `_e`, all `prop.nmc_lot_island_*`, `prop.nmc_lot_corral_1`, `_2`, `_3`, the seven `prop.nmc_yard_fence_*` and the three `prop.nmc_flats_hedge_*`. The beds are ground now; fences and hedges are short runs. A bed's kerb should still stop wheels: take its box from `ground` in `plaza.json`.
- `prop.nmc_flats_garden_birdbath` stands at (0, 0) by mistake.
- **Snow masks** in `HouseSnow/` for both stores, the shed and the gatehouse no longer fit. Use the `snow` overlays.
- **Colliders:** stores as today. New: the canopy's four posts, the four bollards, the cart return's rails, every group's box (`colliderWorld`, its depth already squashed).
- **Rooms:** a floor collider, the doors, the walls and every row with `blocks`. Partitions also come as strips, each sorting on its own south line. Openings to the dock wings are kept.
- **Sellers:** none exists for either store. The grocery's five listings are on main; the hardware store's six places wait for goods.
- **Tests that will change:** the ones that pin today's plaza pictures and `nmcPlaza.today.json`, and the one that counts stall rows if it reads the old islands. This was read, not run.

**An order that is whole at each step:** 1 the road rows and the ground; 2 both stores with their front pieces and new sorting lines; 3 the walks' goods, strips and trees; 4 night and lamps; 5 yard and docks; 6 the grocery's room, then the hardware's; 7 snow; 8 December and closing.

## What still reads wrong

- The yard is large and its middle is bare gravel. It needs the forklift and a lorry, which are the game's.
- Shelves on the side walls are seen end on: you see colours in steps, not goods.
- The lamps that hang in the rooms are drawn as short white bars over the aisles. By day they look a little adrift.
- The two rooms are laid out by one hand: low runs in rows. The hardware store's floor is the plainer of the two.
- Snow on the car park is cleared very neatly. One heavy day would leave more.
- The canopy's roof has rust at three laps close together; at 1x it can look like a repeat.
- The asphalt's darker spots are all of one kind. They read as wear, but seen from high up they look scattered.
- The drive to the yard gate keeps the road kit's plain asphalt beside the new sheets.

## Questions for the director

1. **Which store gets the counter for lenses and frames?** A place is kept in both rooms (`lensCounter`). Recommended: the grocery. More people pass it, and the hardware store already has three counters.
2. **Is one stall for the planted walk right?** Recommended: yes. It is the only way from the flats to the shops that does not cross open tarmac, and 19 stalls remain in that row, 15 in the other beside the cart return.
3. **Goods for the hardware store.** Six places wait: tools, paint, nails, rope, propane, seed. Recommended: start with nails and paint, which island repairs already use.
4. **Can the road sign carry the plaza's own name later?** Its top line says NINE MILE CREEK. Recommended: leave it so until the plaza has a name.

## Tables

<!-- tables: written by docs.cjs -->

### Pictures of the buildings

| Picture | Row | Takes the place of | Size | Pivot, px | Sorting line, m from the ground point | Lies over it |
| --- | --- | --- | --- | --- | --- | --- |
| `grocery_day` | `structure.nmc_plaza_grocery` | `grocery_8f3fde` | 1346 x 767 | 503, 429 | -8.3 | snow, fest, night, sign, closed |
| `hardware_day` | `structure.nmc_plaza_lumber` | `lumber_31621d` | 1154 x 746 | 746, 399 | -7.8 | snow, fest, night, sign, closed |
| `canopy_day` | `prop.nmc_lumber_canopy` (proposed) | nothing: a front piece of `hardware` | 809 x 175 | 404, -109 | -8.95 | snow, fest |
| `pylon_day` | `structure.nmc_plaza_pylon` | `pylon_930735` | 141 x 161 | 70, 149 | -0.2 | snow, fest, sign |
| `shed_day` | `structure.nmc_lumber_shed` | `lumberShed_937213` | 564 x 598 | 281, 405 | -5.75 | snow, fest, night |
| `gatehouse_day` | `prop.nmc_yard_gatehouse` | `yardOffice_f32635` | 127 x 139 | 63, 100 | -1.05 | snow, fest, night |

### Rows that move or change

| Id | Piece | From | To |
| --- | --- | --- | --- |
| `prop.nmc_grocery_flowers_1` | `flowerStand` | -227, 107.3 | -225.7, 109.5 |
| `prop.nmc_grocery_flowers_2` | `flowerCart` | -224.6, 107.3 | -223.1, 109.4 |
| `prop.nmc_grocery_produce_bins` | `produceStand` | -221.6, 106.9 | -220.4, 109.5 |
| `prop.nmc_grocery_carts` | `cartNest` | -205.9, 106.8 | -207.3, 109.5 |
| `prop.nmc_grocery_news` | `newsBoxes` | -218.95, 107.7 | -204.3, 109.5 |
| `prop.nmc_grocery_ice` | `iceChest` | -202.3, 107.6 | -201.9, 109.5 |
| `prop.nmc_grocery_bikes` | `bikeRack` | -199.6, 105.6 | -200.4, 105.8 |
| `prop.nmc_lumber_bbqs` | `barbecues` | -253.4, 108.9 | -254.1, 109.3 |
| `prop.nmc_lumber_mowers` | `mowers` | -251.5, 105.7 | -250.3, 109.4 |
| `prop.nmc_lumber_barrows` | `barrows` | -238.4, 108.9 | -237.5, 109.4 |
| `prop.nmc_lumber_soil` | `soil` | -236, 105.5 | -233.8, 109.3 |
| `prop.nmc_lumber_propane` | `propaneCage` | -234.4, 109.3 | -238, 105.9 |
| `prop.nmc_lot_pole_01` | `lotPole` | -251.5, 96.75 | -248.5, 96.6 |
| `prop.nmc_lot_pole_02` | `lotPole` | -228.5, 96.75 | -228.5, 96.6 |
| `prop.nmc_lot_pole_03` | `lotPole` | -205.5, 96.75 | -198, 82.4 |
| `prop.nmc_lot_pole_strip2_w` | `lotPole` | -251.5, 77.25 | -251.5, 77.1 |
| `prop.nmc_lot_pole_strip2_c` | `lotPole` | -228.5, 77.25 | -228.5, 77.1 |
| `prop.nmc_lot_pole_strip2_e` | `lotPole` | -205.5, 77.25 | -205.5, 77.1 |
| `prop.nmc_lot_pole_s2_w` | `lotPoleOne` | -255, 61.25 | -255, 61.1 |
| `prop.nmc_lot_pole_s2_e` | `lotPoleOne` | -198, 61.25 | -198, 61.1 |
| `prop.nmc_lot_corral_4` | `cartReturn` | -208.625, 61.25 | -208.625, 58.62 |
| `prop.nmc_lot_access_14` | `accessSign` | -214.125, 95.85 | -214.125, 77.8 |
| `prop.nmc_lot_access_15` | `accessSign` | -211.375, 95.85 | -211.375, 77.8 |
| `prop.nmc_lot_access_3` | `accessSign` | -244.375, 95.85 | -244.375, 77.8 |
| `prop.nmc_lot_access_4` | `accessSign` | -241.625, 95.85 | -241.625, 77.8 |
| `prop.nmc_lot_access_s2_8` | `accessSign` | -230.625, 58.65 | -230.625, 58.4 |
| `prop.nmc_lot_access_s2_9` | `accessSign` | -227.875, 58.65 | -227.875, 58.4 |
| `prop.nmc_yard_rack_s` | `timberStack` | -272.6, 127.6 | -272.6, 127.4 |
| `prop.nmc_yard_rack_n` | `timberStack` | -272.6, 134.8 | -272.6, 134.6 |
| `prop.nmc_yard_soil` | `soil` | -285.2, 83.2 | -286, 83.2 |
| `prop.nmc_yard_pavers` | `pavers` | -285.2, 88.6 | -285, 88.7 |
| `prop.nmc_yard_shed` | `shedDisplay` | -285, 95 | -284.6, 94.2 |

### New rows (ids are proposals)

| Id | Piece | At |
| --- | --- | --- |
| `prop.nmc_grocery_melons` | `melonBin` | -217.9, 109.2 |
| `prop.nmc_grocery_bottles` | `bottleReturn` | -199.5, 109.4 |
| `prop.nmc_grocery_bench` | `bench` | -205.4, 105.7 |
| `prop.nmc_plaza_notice` | `noticeBoard` | -222.8, 105.7 |
| `prop.nmc_grocery_bollards` | `bollards` | -213, 111.28 |
| `prop.nmc_plaza_planter_1` | `planter` | -217.2, 105.6 |
| `prop.nmc_plaza_planter_2` | `planter` | -208.8, 105.6 |
| `prop.nmc_plaza_planter_3` | `planter` | -248.2, 105.6 |
| `prop.nmc_plaza_planter_4` | `planter` | -240, 105.6 |
| `prop.nmc_lumber_garden` | `gardenTables` | -253.7, 105.8 |
| `prop.nmc_lumber_timber` | `timberRack` | -250.4, 105.9 |
| `prop.nmc_plaza_pickup_pallets` | `pickupPallets` | -229.4, 109.2 |
| `prop.nmc_plaza_pickup_sign` | `pickupSign` | -226.3, 105.7 |
| `prop.nmc_plaza_garden_seat` | `gardenSeat` | -230, 113.4 |
| `prop.nmc_yard_dock_things` | `dockThings` | -283, 83.3 |
| `prop.nmc_yard_cardboard` | `cardboard` | -269.4, 122.6 |
| `prop.nmc_grocery_cardboard` | `cardboard` | -184.3, 116.4 |
| `prop.nmc_grocery_dock_things` | `dockThings` | -184.4, 118.2 |
| `prop.nmc_plaza_shovels` | `shovels` | -250.4, 109.3 |
| `prop.nmc_plaza_shovels_g` | `shovels` | -220.6, 109.4 |
| `prop.nmc_plaza_tree` | `festTree` | -224.6, 108.8 |
| `prop.nmc_plaza_bedding_red_01` and on | `beddingRed` | 5 of them, in `plaza.json` |
| `prop.nmc_plaza_bedding_blue_01` and on | `beddingBlue` | 4 of them, in `plaza.json` |
| `prop.nmc_plaza_bedding_pink_01` and on | `beddingPink` | 3 of them, in `plaza.json` |
| `prop.nmc_plaza_edge_a_01` and on | `edgeA` | 4 of them, in `plaza.json` |
| `prop.nmc_plaza_edge_b_01` and on | `edgeB` | 4 of them, in `plaza.json` |
| `prop.nmc_plaza_hedge_run_01` and on | `hedgeRun` | 22 of them, in `plaza.json` |
| `prop.nmc_plaza_fence_e_w_01` and on | `fenceEW` | 16 of them, in `plaza.json` |
| `prop.nmc_plaza_fence_n_s_01` and on | `fenceNS` | 26 of them, in `plaza.json` |

### Trees that move

| Tree | From | To |
| --- | --- | --- |
| RedMaple | -252, 77.25 | -249, 77.2 |
| WhiteBirch | -240, 77.25 | -237.4, 77.2 |
| RedMaple | -228, 77.25 | -224, 77.2 |
| WhiteBirch | -216, 77.25 | -207.6, 77.2 |
| RedMaple | -204, 77.25 | -200.6, 77.2 |
| RedMaple | -221, 96.75 | -222.4, 96.7 |
| WhiteBirch | -201, 96.75 | -183.2, 106 |
| RedMaple | -231.5, 57 | -234.6, 57.4 |
| WhiteBirch | -210, 57 | -211.4, 57.4 |
| RedMaple | -184.6, 111 | -184.2, 110.6 |

### Standing pieces

| Piece | What it is | Footprint, m | Size | When |
| --- | --- | --- | --- | --- |
| `flowerStand` | cut flowers in buckets on three steps | 2.3, 1 | 77 x 63 | all year |
| `flowerCart` | potted plants on a barrow of their own | 2.1, 0.9 | 77 x 53 | all year |
| `produceStand` | fruit and roots by the crate, under an awning | 2.7, 1 | 93 x 59 | all year |
| `melonBin` | melons and pumpkins in a bin | 1.4, 0.9 | 44 x 36 | all year |
| `iceChest` | ice chest | 2.1, 0.9 | 64 x 60 | all year |
| `newsBoxes` | three paper boxes and a bin | 2.2, 0.6 | 73 x 33 | all year |
| `cartNest` | trolleys pushed together at the wall | 3.1, 0.7 | 100 x 30 | all year |
| `cartReturn` | cart return: laid over one stall | 2, 5.5 | 64 x 226 | all year |
| `bikeRack` | bicycles left at the rack | 3.3, 0.9 | 100 x 32 | all year |
| `bottleReturn` | bottles and cans, back by the crate | 2.2, 0.9 | 67 x 52 | all year |
| `bench` | a bench by the doors | 1.7, 0.6 | 54 x 32 | all year |
| `noticeBoard` | notice board | 1.7, 0.4 | 60 x 57 | all year |
| `mowers` | mowers in a row | 3.3, 1 | 104 x 30 | all year |
| `barbecues` | barbecues, lids up and down | 3, 0.8 | 113 x 39 | all year |
| `barrows` | wheelbarrows, one on end | 3, 0.8 | 94 x 36 | all year |
| `soil` | soil and mulch by the sack | 3, 1.1 | 90 x 43 | all year |
| `propaneCage` | propane exchange | 2.2, 0.9 | 72 x 72 | all year |
| `timberRack` | posts and boards on a rack | 3.2, 1 | 100 x 58 | all year |
| `gardenTables` | plants on tables before a small open greenhouse | 4, 1.6 | 124 x 89 | all year |
| `pickupPallets` | two pallets made up for somebody | 2.9, 1.1 | 90 x 38 | all year |
| `pickupSign` | post with its board: pick up | 0.5, 0.3 | 48 x 72 | all year |
| `lotPole` | lamp pole with two heads, 7.5 m | 0.7, 0.7 | 100 x 192 | all year |
| `lotPoleOne` | lamp pole with one head, 7.5 m | 0.7, 0.7 | 59 x 192 | all year |
| `accessSign` | the sign at the head of an accessible stall | 0.3, 0.2 | 19 x 58 | all year |
| `bollards` | four bollards before the grocery doors | 8, 0.3 | 254 x 28 | all year |
| `beddingRed` | red and white bedding, 2.4 m | 2.4, 0.7 | 86 x 23 | summer |
| `beddingBlue` | blue spikes behind yellow, 2.4 m | 2.4, 0.7 | 87 x 31 | summer |
| `beddingPink` | pink and white, a loose clump, 1.4 m | 1.4, 0.7 | 53 x 22 | summer |
| `edgeA` | a tuft for the narrow beds | 0.4, 0.5 | 25 x 18 | summer |
| `edgeB` | the same, blue and yellow | 0.4, 0.5 | 24 x 16 | summer |
| `planter` | a square planter, set out at a pier | 0.9, 0.7 | 39 x 41 | all year |
| `hedgeRun` | clipped hedge, 4 m | 4, 0.8 | 128 x 32 | all year |
| `gardenSeat` | the small garden between the stores: a bench under a frame of climbers | 3, 1.2 | 102 x 83 | all year |
| `timberStack` | cantilever rack of long boards | 6.4, 1.4 | 206 x 83 | all year |
| `pavers` | paving stones on pallets | 2.8, 1.1 | 87 x 40 | all year |
| `shedDisplay` | a garden shed, for sale | 2.8, 2.2 | 93 x 108 | all year |
| `cardboard` | cardboard flattened and tied, beside its bin | 3.2, 1.2 | 98 x 54 | all year |
| `dockThings` | pallets, a hand truck and a yard broom | 3, 1 | 92 x 40 | all year |
| `fenceEW` | yard fence running east, 3 m | 3, 0.2 | 96 x 56 | all year |
| `fenceNS` | yard fence running north, 4 m of the map | 0.2, 4 | 8 x 181 | all year |
| `shovels` | snow shovels, salt and two sledges, for the winter | 3, 0.9 | 93 x 42 | winter |
| `festTree` | one spruce in a stand, with paper stars | 1.3, 1 | 50 x 103 | Hard Winter 10 to 18 |
| `cartsChained` | the trolleys with a chain through them, after closing | 3.1, 0.7 | 100 x 30 | after closing, in place of cartNest |

### Selling places

| Store | Listing | Stand at, m from the ground point | Cover | Note |
| --- | --- | --- | --- | --- |
| grocery | `supply.bread` | -3.72, -4.65 | `cover_grocery_bread.png` | on main |
| grocery | `supply.oatcakes` | -2.72, -4.65 | `cover_grocery_oatcakes.png` | on main |
| grocery | `supply.tinned_beans` | 3.83, -4.65 | `cover_grocery_beans.png` | on main |
| grocery | `supply.soap_bar` | 6.83, -4.65 | `cover_grocery_soap.png` | on main |
| grocery | `supply.ice` | 11.9, -4.695 | `cover_grocery_ice.png` | on main |
| hardware | `place.tools` | 6.15, 9.73 | `cover_hardware_tools.png` | no good defined yet: a place kept for one |
| hardware | `place.paint` | 1.88, -3.65 | `cover_hardware_paint.png` | no good defined yet: a place kept for one |
| hardware | `place.nails` | -3.6, 3.255 | `cover_hardware_nails.png` | no good defined yet: a place kept for one |
| hardware | `place.rope` | -3.72, -3.65 | `cover_hardware_rope.png` | no good defined yet: a place kept for one |
| hardware | `place.propane` | 10.4, -9.22 | `cover_hardware_propane.png` | no good defined yet: a place kept for one |
| hardware | `place.seed` | 0.6, 3.33 | `cover_hardware_seed.png` | no good defined yet: a place kept for one |

### Memory, uncompressed

| Part | MB |
| --- | --- |
| Outside, all | 38.248 |
| of which takes the old pictures’ place | 8.663 |
| Both rooms | 7.221 |

<!-- end of tables -->

# Every building, measured

Written by `tools/survey.cjs` from `data/shells.json`, which `tools/read-shells.cjs` reads out of the outsides' own builders: every pane, leaf, chimney and
pipe is gathered from the faces they draw. Places are metres **on the screen** from the building's ground point (right and up), as it stands: N is the wall at the back
of the screen. The records' own frame is in the shell file.

## Cumberland

| outside | record | walls, m | floor | faces | floors | doors on the screen: wall, place (width) | windows on the wall at the back of the screen | flues | what it promises | what it gets |
|---|---|---|---|---|---|---|---|---|---|---|
| `CmbHouses_House_1` | cmb_house_1 | 10.4 x 12.4 | 0.5 | 0 | 1.5 | S 0 (0.95); N 0 (0.95) | 3.8; 1.9; -1.9; -3.8; 0; 2.6 up; -2.6 up | chimney 0, 0; stovepipe -0.9, -6.2 | the neat one; a gardener | home, drawn |
| `CmbHouses_House_2` | cmb_house_2 | 12.8 x 9 | 0.5 | 0 | 1.5 | S -0.8 (1.6); N 0 (0.95) | -6.4; 3.5; 1.6; -1.6; -3.5; 0; 0 up | chimney 4, -1.6 | the sociable one; children; a sunroom | home, drawn |
| `CmbHouses_House_3` | cmb_house_3 | 12 x 8.4 | 0.5 | 4 | 1 | N -0.4 (0.95); S 0.6 (0.95) | -4.5; -2.6; 2.4; 4.5; -0.4 | chimney -6.27, 1.1 | a retired couple; hearth on the west wall | home, drawn |
| `CmbHouses_House_4` | cmb_house_4 | 10 x 12.1 | 0.5 | 0 | 2 | S 0.5 (0.95); N 0 (0.95) | 3.1; -3.1; 0; 3.4 up; 1.2 up; -1.2 up; -3.4 up | chimney -3.5, -0.8; chimney 3.5, -0.8 | summer people; for sale; only the kitchen lit | home for sale, drawn |
| `CmbHouses_House_5` | cmb_house_5 | 11 x 8.35 | 0.5 | 4 | 1.5 | N -1.7 (0.95); S 0 (0.95) | -3.9; 1.9; 3.9; -1.7 | chimney 4, 0.6; stovepipe -3.4, 0.6 | the widow’s | home, drawn |
| `CmbHouses_House_6` | cmb_route_house_1 | 10.6 x 10.2 | 0.5 | 2 | 1 | E -0.4 (2.4); W 0.6 (0.95) | -1.4; 1.4 | stovepipe 0.9, 2.9 | the one he is painting; for sale | home for sale, drawn |
| `CmbHouses_House_7` | cmb_route_house_2 | 10.4 x 12.4 | 0.5 | 6 | 1.5 | W 0 (0.95); E 0 (0.95) | 1.4; -1.4; -6.2; 0 up | chimney 0, -2.6 | the oldest; walls as house 1 | home, house 1’s plan, drawn |
| `CmbHouses_Garage_1` | cmb_garage_1 | 5 x 7 | 0.12 | 0 | 1 | N 0 (2.6); E -1.5 (0.95) |  |  | its household’s | garage, one shell and seven fillings, drawn |
| `CmbHouses_Garage_2` | cmb_garage_2 | 5 x 7 | 0.12 | 0 | 1 | N 0 (2.6); E -1.5 (0.95) |  |  | its household’s | garage, one shell and seven fillings, drawn |
| `CmbHouses_Garage_3` | cmb_garage_3 | 5 x 7 | 0.12 | 4 | 1 | S 0 (2.6); W 1.5 (0.95) | 0 | stovepipe 1.5, 1.9 | its household’s | garage, one shell and seven fillings, drawn |
| `CmbHouses_Garage_4` | cmb_garage_4 | 5 x 7 | 0.12 | 0 | 1 | N 0 (2.6); E -1.5 (0.95) | 0 up |  | its household’s | garage, one shell and seven fillings, drawn |
| `CmbHouses_Garage_5` | cmb_garage_5 | 5 x 7 | 0.12 | 4 | 1 | S 0 (2.6); W 1.5 (0.95) | 0 |  | its household’s | garage, one shell and seven fillings, drawn |
| `CmbHouses_Garage_6` | cmb_route_garage_1 | 5 x 7 | 0.12 | 2 | 1 | W 0 (2.6); N 1.5 (0.95) | -1.1; 1.5 |  | boat shed, buoys | garage, one shell and seven fillings, drawn |
| `CmbHouses_Garage_7` | cmb_route_garage_2 | 5 x 7 | 0.12 | 6 | 1 | E 0 (2.6); S -1.5 (0.95) | 0 |  | its household’s | garage, one shell and seven fillings, drawn |
| `CmbVillage_Store` | cmb_store | 16 x 8 | 0.5 | 2 | 2 | E -2 (0.95); W 0 (1.6) | -1; 3; -1 up; 3 up | chimney 3, -5; stovepipe 2.6, 3 | store and gas bar, deli counter, washroom | shop, stock room over, drawn |
| `CmbVillage_Hall` | cmb_hall | 20 x 11.8 | 0.5 | 4 | 1 | N 0 (0.95); S 0 (1.6); S 0 (1.6); S 8.4 (0.95) | -8; -5; 5; 8; 0 | chimney 7.6, 3.2 | hall kitchen, two washrooms, stage at the east end | hall, drawn |
| `CmbVillage_Church` | cmb_church | 9 x 17.6 | 0.5 | 4 | 1 | N 2.3 (0.95); S 0 (0.95) | -2; 2.3; 0 up |  | coloured glass, a bell, one washroom | church, drawn |
| `CmbVillage_Farmhouse_South` | cmb_south_farmhouse | 11 x 6.5 | 0.5 | 6 | 2 | W 1 (0.95); E 0 (0.95) | 0.9; -2.3; 0.9 up; -2.3 up | chimney -0.8, 0.4; stovepipe -2.4, -3.2 | farm household | home, drawn |
| `CmbVillage_Farmhouse_North` | cmb_north_farmhouse | 11 x 6.9 | 0.5 | 6 | 2 | N -2.1 (0.95); E -1.5 (0.95) | 0; -2.1; -0.9 up | chimney -1.6, -4.4 | farm household; kitchen wing | home, drawn |
| `CmbVillage_Barn_South` | cmb_south_farm_barn | 26 x 13 | 0.15 | 4 | 2 levels | E 0 (0.95); N -4.8 (2.6); S -6.51 (2.57); S -1.54 (1.92); S 1.51 (1.92); S 6.49 (2.47); S 10.59 (1.47) | -10.8; 5.2; 10.6 |  | low cow house, hay door | barn, drawn |
| `CmbVillage_Barn_North` | cmb_north_farm_barn | 19.5 x 12 | 0.15 | 4 | 2 levels | N -2.25 (2.6); S -5.51 (3.57); S -1.14 (1.32); S 1.11 (1.32); W 0 (0.95) | -9; 4.5 |  | silo, hay door | barn, drawn |
| `CmbResort_Lodge` | cmb_resort_lodge | 64.2 x 22.2 | 0.6 | 4 | 3 | S -26.8 (1.8); S -21.2 (1.8); S 0 (2.8) |  | chimney 14, 2.1; chimney -14, 2.1; stovepipe -24.6, 3.2; stovepipe 21, 3.4 | the inn: a bath in every room, commercial kitchen | inn, two floors shown, drawn |
| `CmbResort_Cottage_a` | cmb_resort_cottage_1 | 7.7 x 4.9 | 0.35 | 4 | 1 + loft | S 0 (1) |  | vent.hood 3.2, -1.69; chimney 2.9, 1 | kitchenette, bathroom with a shower | guest cottage, drawn |
| `CmbResort_Cottage_b` | cmb_resort_cottage_2 | 6.5 x 6.7 | 0.4 | 4 | 1 |  |  | stovepipe 1.7, 1.6; vent.hood 1.9, -0.2 | screened porch | guest cottage, drawn |
| `CmbResort_Cottage_c` | cmb_resort_cottage_3 | 8.1 x 6.1 | 0.35 | 4 | 1 | S -1.5 (2) |  | vent.hood -3.85, -0.69; chimney -3, 1.5; stovepipe 2.9, 1.9 | deck, picture window | guest cottage, drawn |
| `CmbResort_Cottage_aTurned` | cmb_resort_cottage_4 | 7.7 x 4.9 | 0.35 | 4 | 1 + loft | S 0 (1) |  | vent.hood -3.2, -1.69; chimney -2.9, 1; stovepipe 1.4, 1.4 | as cottage 1, mirrored | guest cottage, the mirror, drawn |
| `CmbMarina_Office` | cmb_marina_office | 14.1 x 9.05 | 0.3 | 4 | 1 | S -2.9 (1); S 0 (2.2) |  | stovepipe 5.6, 1.9 | harbourmaster, chandlery counter, washrooms, showers | office and shop, drawn |
| `CmbMarina_Washrooms` | cmb_marina_washrooms | 6.1 x 5.1 | 0.15 | 4 | 1 | S -2.2 (0.9); S 2.2 (0.9) |  |  | men, women, showers | washrooms, drawn |
| `CmbMarina_BoatShed` | cmb_marina_shed | 24.2 x 14.1 | 0 | 4 | 1 | S -8.9 (1); S 0 (14.2); S 8.9 (1) |  | stovepipe -10.2, -2.6 | a hull on props seen through the open doors; workshop | boat shed, drawn |
| `CmbCourse_Clubhouse` | cmb_clubhouse | 26.2 x 16.2 | 0.5 | 4 | 1 | E 0 (2); S -10 (1.2); S 0 (1.8) |  | chimney 4, 2; vent.hood -5, 4 | pro shop, two frosted locker lights, club room, grill kitchen | clubhouse, drawn |
| `CmbCourse_CartShed` | cmb_cart_shed | 12.2 x 6.2 | 0.1 | 6 | 1 |  |  |  | eight carts | shed, drawn |
| `CmbShore_Canteen` | cmb_beach_canteen | 6.1 x 4.1 | 0.15 | 4 | 1 | N -1.05 (0.9) |  | vent.hood 1.6, 0.9; stovepipe -0.3, 1 | a fryer and a grill behind the hatch | canteen, drawn |
| `CmbShore_ChangeHut_1` | cmb_change_hut_1 | 4.1 x 3.1 | 0.12 | 4 | 1 | S -1.27 (0.75); S 0 (0.75); S 1.27 (0.75) |  |  | two cubicles, one toilet | change hut, drawn |
| `CmbShore_ChangeHut_2` | cmb_change_hut_2 | 4.1 x 3.1 | 0.12 | 4 | 1 | S -1.27 (0.75); S 0 (0.75) |  |  | two cubicles; the shower outside | change hut, drawn |

## Rice Point

| outside | record | walls, m | floor | faces | floors | doors on the screen: wall, place (width) | windows on the wall at the back of the screen | flues | what it promises | what it gets |
|---|---|---|---|---|---|---|---|---|---|---|
| `RptHarbour_harbourOffice` | shed.rpt_store | 12 x 8 | 0.3 | 4 | 1 + loft | S 1.4 (1.26) |  | chimney -4.05, 0.75 | HARBOUR OFFICE | office, loft over, drawn |
| `RptHarbour_iceHouse` | rpt_ice_house | 7 x 7 | 0.05 | 4 | bin + machine room | S -1.4 (1.96); S 2.45 (0.86) |  |  | ICE; a chute port in the east wall | ice house, drawn |
| `RptHarbour_netLoft` | rpt_net_loft | 8 x 14 | 0.25 | 4 | 2 | S 0 (2.96) |  |  | NET LOFT; hoist beam, a net half hauled up | net loft, drawn |
| `RptHarbour_gearStore` | shed.rpt_head_shed | 6 x 5 | 0.02 | 4 | 1 | S 0 (1.36) |  | stovepipe 1.3, 1.2 | GEAR STORE; stovepipe | gear store, drawn |
| `RptHarbour_weighShed` | rpt_weigh_shed | 3.6 x 4.4 | 0.02 | 4 | 1 | S -1.1 (1.06) |  |  | WEIGH SCALE; scale window, tote hatch | weigh shed, drawn |
| `RptLanding_timeClockShed` | rpt_time_clock | 1.8 x 1.5 | 0.02 | 4 | 1 | S -0.4 (0.92) |  | stovepipe 0.45, 0.3 | stovepipe | one standing place, drawn |
| `RptRoad_strandHouse` | rpt_strand_house | 12 x 8 | 0.45 | 4 | 1.5 | S 0 (1.06) |  | chimney 0, 1 | glassed porch, dormers | home, drawn |
| `RptRoad_coveHouse` | rpt_cove_house | 9 x 7 | 0.4 | 4 | 1 | S -2.05 (1.06) |  | stovepipe 2.6, 0.6 | picture window, woodstove | home, drawn |
| `RptRoad_brookHouse` | rpt_brook_house | 7 x 10 | 0.45 | 4 | 1.5 | S -2.25 (1.06) |  | chimney -1.25, 3 | open net lean-to on the east side | home, drawn |
| `RptRoad_marshCottage` | rpt_marsh_cottage | 8 x 6 | 0.4 | 4 | 1 + loft | S 0 (1.06) |  | chimney -2.6, 0 | one room across the front | home, drawn |
| `RptRoad_wharfHouse` | rpt_wharf_house | 7 x 8 | 0.5 | 4 | 2 + attic | S -2.25 (1.26) |  | chimney 0, 2.25 | boarded today | one plan, two sets |
| `RptRoad_wharfHouse_bunkhouse` | rpt_wharf_house | 7 x 8 | 0.5 | 4 | 2 + attic | S -2.25 (1.06) |  | chimney 0, 2.25; stovepipe -1.6, -1.2 | crew bunkhouse, second stovepipe | the same plan, drawn |
| `RptPoint_pointHouse` | rpt_point_house | 10 x 8 | 0.5 | 4 | 1.5 | S 0 (1.06) |  | chimney 3.35, 0 | centre bay; for sale | home for sale, drawn |

Not rooms: the fuel locker (its doors do not open to anybody), the truck dock (an open platform), the beached trawler, and the floating bar, whose deck is
already walked on and only gets loose pieces.

## Shared plans

- **Houses 1 and 7** have the same walls and stand a quarter turn apart: one arrangement of rooms, two pictures, other people. **Cottages 1 and 4** mirror one another.
- **Seven garages**, one shell. **Two change huts**, one shell. The wharf house has one plan and two sets of furniture.

## Where the sources disagree

Nothing outside was changed. The picture decides where a door is; the sidecar decides sizes.

| building | one says | the other says | used |
|---|---|---|---|
| house 3 | sidecar: front door at e 6.6, past the wall's end at 6 | the picture: e 0.6, under the little gable | 0.6 |
| canteen, both change huts | records: facing 6 until the director settled it, now 4 | pictures and sidecars: drawn at 4 | 4 |
| cove and point houses | words: bathroom window on the east | drawn bathroom vent on the west (e -3.0, -3.4) | the words; the vents are listed, not moved |
| brook house | words: bathroom at the north end | drawn vent at n -1 | the words |
| boat shed | sidecar: two doors | the picture: a second man door at e 8.9 | both are kept |
| cottage 2 | sidecar: a screen door at e 0 | its faces carry no door tag | the sidecar's |
| several houses, store, church, south farmhouse | sidecar: the back step at the mirrored e | the drawn back door | the drawn door |
| Rice Point's north walls | words only | nothing drawn or measured | windows and back doors placed from the words, marked `chosen` |

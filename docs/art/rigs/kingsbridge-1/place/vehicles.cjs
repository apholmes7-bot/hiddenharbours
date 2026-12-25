'use strict';
/* The city's wheels, from the vehicle kits, in plain paint: [what, where, when]. They keep to the right. Parked, their lamps are out. A picture's last letter is the way its nose points */
const list = [], V = (c, x, y, o) => list.push(Object.assign({ c, x, y, q: { out: true } }, o));
const WORK = { t: [[7, 12], [13, 18]], day_of: 'work', wx: '!storm' }, RUN = Object.assign({}, WORK, { q: {} }), ANY = { t: [[7, 22.5]] }, MARKET = { t: [[6.6, 13.4]], day_of: 'market', wx: '!storm' }, EVE = { t: [[18, 23.4]] }, TRAIN = { t: [[10, 14.6]], day_of: 'train' };
/* ---- Main Street: along the north kerb they look west, along the south kerb east; between them they drive, each on its own right hand */
V('ev_pickup_w', 38.6, -54.6, WORK); V('v_pickup_red_w', 60.8, -54.6, WORK); V('v_sedan_cream_w', 88, -54.6, ANY); V('v_sedan_blue_e', 76.6, -65.8, ANY); V('ev_pickup_e', 63.4, -65.8, WORK); V('v_panel_van_w', 26.4, -54.6, WORK); V('ev_stake_e', 47, -63.3, RUN); V('ev_van_w', 85, -57.4, RUN); V('ev_bikes', 82.4, -51, { t: [[8, 18]] });
V('ev_van_blue_w', -14, -54.6, WORK); V('ev_pickup_red_w', -47.6, -54.6, WORK); V('v_suv_green_w', -78, -54.6, ANY); V('ev_box_w', -92, -54.6, WORK); V('v_sedan_cream_w', -118, -54.6, ANY); V('ev_bike_red', -61, -51.4, { t: [[7, 18]] }); V('ev_bikes', -78.4, -51, EVE); V('v_suv_blue_e', -92.6, -65.8, ANY); V('v_pickup_work_s', 14.2, -84, RUN); V('ev_pickup_boxes_e', -118.4, -63.3, RUN); V('ev_reefer_w', -30, -57.4, RUN);
/* the town bus: once an hour it comes down from the square, waits a few minutes by the shelter at the foot of the street, and goes back */
const BUS = { t: Array.from({ length: 15 }, (_, i) => [7.3 + i, 7.65 + i].map(v => +v.toFixed(2))), q: {} }; V('ev_bus_w', 76, -54.6, BUS);
/* more of them along both kerbs, and a row nose to the fence on the waste ground behind the south walk */
V('ev_van_blue_w', 47, -54.6, WORK); V('ev_pickup_red_w', 94.6, -54.6, WORK); V('v_van_teal_e', 55.4, -65.8, ANY); V('ev_pickup_red_e', 83.4, -65.8, WORK); V('v_suv_blue_e', 89.8, -65.8, ANY); V('ev_van_blue_e', 30.4, -65.8, WORK);
V('v_sedan_cream_w', -64.2, -54.6, ANY); V('v_pickup_red_w', -106.4, -54.6, WORK); V('v_suv_green_w', -135, -54.6, ANY); V('v_suv_blue_e', -20.4, -65.8, ANY); V('ev_pickup_e', -9, -65.8, WORK); V('v_sedan_blue_e', -112.6, -65.8, ANY); V('v_van_teal_e', -143, -65.8, ANY); V('ev_van_e', -101, -65.8, WORK);
V('v_sedan_silver_n', 58.6, -80.4, ANY); V('ev_pickup_n', 61.7, -80.4, WORK); V('v_van_champagne_n', 65, -80.4, ANY); V('ev_pickup_red_n', 71.4, -80.4, WORK);
/* market day: farmers' trucks along the south kerb, tail boards to the walk, one still coming in */
V('ev_stake_e', -71, -65.8, MARKET); V('ev_flat_e', -61.4, -65.8, MARKET); V('ev_pickup_boxes_e', -40, -65.8, MARKET); V('ev_pickup_red_e', -31.4, -65.8, MARKET); V('ev_stake_w', -56, -57.4, MARKET);
/* ---- the crossing on Harbour Road: whoever waits */
const GATE = { t: [[11.15, 11.75]], day_of: 'work', q: {} }; V('ev_stake_n', 18, -36.4, GATE); V('ev_bike', 20.6, -34, GATE); V('ev_box_s', 14, -9.6, GATE);
/* ---- the quays */
V('ev_flat_n', 109.4, -39, RUN); V('ev_fork_boxes_w', 114.2, -52.6, RUN); V('ev_box_n', 114, -77, WORK); V('ev_semi_e', 214, 75.4, WORK); V('ev_flat_e', 148, 75.4, WORK); V('ev_fork_empty_n', 256, 74, RUN); V('ev_semi_w', 190, 158.6, WORK); V('ev_flat_w', 236, 158.6, WORK); V('ev_reefer_s', 112, -152, WORK); V('ev_pickup_s', 100.6, -166, ANY); V('ev_fork_tub_w', 128, -159.6, RUN); V('ev_stake_n', 111.6, 26, RUN);
/* ---- grain from the near farms, waiting for the old elevator */
V('ev_stake_w', -13.6, -30.6, WORK); V('ev_flat_w', -2.4, -31.2, Object.assign({}, WORK, { season: 'autumn' }));
/* ---- the station square, the hotel, the express shed */
V('v_sedan_maroon_s', -231.9, -82, ANY); V('v_sedan_silver_n', -228.1, -96, ANY); V('v_van_teal_e', -262, -52.6, TRAIN); V('ev_van_blue_n', -150.4, -37, WORK); V('v_parcel_truck_n', -136, -36.6, WORK);
/* ---- the rest of town */
V('ev_flat_w', -318, -104.6, WORK); V('ev_pickup_e', -262, -110.6, WORK); V('v_suv_silver_s', -232, -128, ANY); V('ev_van_w', 330, -249.6, ANY); V('v_sedan_cream_w', 356, -249.6, WORK); V('ev_stake_s', 14, 60, RUN); V('ev_box_e', -8, 41.6, WORK); V('ev_pickup_w', 176, 248.4, ANY); V('ev_flat_e', 156, 262, WORK); V('ev_bikes', 162.6, 249.6, WORK); V('ev_bikes', 164.4, 249.6, WORK); V('ev_pickup_red_e', -122, -160.2, EVE); V('ev_pickup_e', -48, -210.4, EVE); V('v_sedan_cream_w', 30, -205.4, EVE); V('ev_pickup_red_e', -204, 162.4, EVE);
module.exports = { list };

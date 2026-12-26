'use strict';
/* The city's wheels, from the vehicle kits, in plain paint: [what, where, when]. They keep to the right. Parked, their lamps are out. A picture's last letter is the way its nose points */
const list = [], V = (c, x, y, o) => list.push(Object.assign({ c, x, y, q: { out: true } }, o));
const WORK = { t: [[7, 12], [13, 18]], day_of: 'work', wx: '!storm' }, RUN = Object.assign({}, WORK, { q: {} }), ANY = { t: [[7, 22.5]] }, MARKET = { t: [[6.6, 13.4]], day_of: 'market', wx: '!storm' }, EVE = { t: [[18, 23.4]] }, TRAIN = { t: [[10, 14.6]], day_of: 'train' };
/* ---- Main Street: along the north kerb they look west, along the south kerb east; between them they drive, each on its own right hand. Whoever parks at the north kerb stands between two trees of the middle strip, not behind one; at the south kerb between two lamp posts */
V('ev_pickup_w', 36, -54.6, WORK); V('ev_van_blue_w', 48.6, -54.6, WORK); V('ev_suv_green_w', 60.6, -54.6, WORK); V('ev_sedan_cream_w', 87, -54.6, ANY); V('ev_truck_grey_w', 94.8, -54.6, WORK); V('ev_van_w', 26.6, -54.6, WORK);
V('ev_van_blue_e', 29.6, -65.8, WORK); V('ev_sedan_maroon_e', 43, -65.8, ANY); V('ev_wagon_teal_e', 59, -65.8, ANY); V('ev_pickup_e', 65.6, -65.8, WORK); V('ev_sedan_blue_e', 74.6, -65.8, ANY); V('ev_truck_green_e', 81.6, -65.8, WORK); V('ev_suv_silver_e', 91.6, -65.8, ANY);
V('ev_stake_e', 47, -63.3, RUN); V('ev_van_w', 84.4, -57.4, Object.assign({}, RUN, { t: [[8.2, 11.6], [13, 18]] })); V('ev_bikes', 82.4, -51, { t: [[8, 18]] });
V('ev_van_blue_w', -11, -54.6, WORK); V('ev_pickup_red_w', -62.6, -54.6, WORK); V('ev_suv_green_w', -84.8, -54.6, ANY); V('ev_box_w', -101, -54.6, WORK); V('ev_sedan_cream_w', -111.6, -54.6, ANY); V('ev_wagon_maroon_w', -133.6, -54.6, ANY); V('ev_bike_red', -61, -51.4, { t: [[7, 18]] }); V('ev_bikes', -78.4, -51, EVE);
V('ev_suv_silver_e', -20.6, -65.8, ANY); V('ev_pickup_e', -9, -65.8, WORK); V('ev_suv_blue_e', -90, -65.8, ANY); V('ev_wagon_white_e', -97.4, -65.8, WORK); V('ev_sedan_blue_e', -112, -65.8, ANY); V('ev_wagon_teal_e', -143, -65.8, ANY);
V('ev_pickup_boxes_e', -118.4, -63.3, RUN); V('ev_reefer_w', -22.6, -57.4, RUN); V('ev_pickup_s', 14.2, -84, RUN);
/* the town bus: once an hour it comes down from the square, waits a few minutes by the shelter at the foot of the street, its nose just behind it, and goes back */
const BUS = { t: Array.from({ length: 15 }, (_, i) => [7.3 + i, 7.65 + i].map(v => +v.toFixed(2))), q: {} }; V('bus_w', 77.2, -54.6, BUS);
/* and a row nose to the fence on the cinders behind the south walk */
V('ev_sedan_silver_n', 58.8, -80.2, ANY); V('ev_pickup_n', 62.2, -80, WORK); V('ev_wagon_champagne_n', 65.8, -80.2, ANY); V('ev_truck_green_n', 71.2, -79.8, WORK);
/* market day: farmers' trucks along the south kerb, tail boards to the walk, one still coming in */
V('ev_stake_e', -74.8, -65.8, MARKET); V('ev_flat_e', -60.6, -65.8, MARKET); V('ev_pickup_boxes_e', -40.6, -65.8, MARKET); V('ev_pickup_red_e', -27.4, -65.8, MARKET); V('ev_stake_w', -55.4, -57.4, MARKET);
/* ---- the crossing on Harbour Road: whoever waits */
const GATE = { t: [[11.15, 11.75]], day_of: 'work', q: {} }; V('ev_stake_n', 18, -36.4, GATE); V('ev_bike', 20.6, -34, GATE); V('ev_box_s', 14, -9.6, GATE);
/* ---- the quays */
V('ev_flat_n', 109.4, -39, RUN); V('ev_fork_boxes_w', 114.2, -52.6, RUN); V('ev_box_n', 114, -77, WORK); V('ev_semi_e', 214, 79.4, WORK); V('ev_flat_e', 148, 79.4, WORK); V('ev_fork_empty_n', 261.4, 73, RUN); V('ev_semi_w', 190, 160.4, WORK); V('ev_flat_w', 248.6, 160.2, WORK); V('ev_reefer_s', 112, -152, WORK); V('ev_pickup_s', 100.6, -166, ANY); V('ev_fork_tub_w', 128, -159.6, RUN); V('ev_stake_n', 111.6, 26, RUN);
/* ---- grain from the near farms, waiting for the old elevator */
V('ev_stake_w', -13.6, -30.6, WORK); V('ev_flat_w', -2.4, -31.2, Object.assign({}, WORK, { season: 'autumn' }));
/* ---- the station square, the hotel, the express shed */
V('ev_sedan_maroon_s', -231.9, -82, ANY); V('ev_sedan_silver_n', -228.1, -96, ANY); V('ev_wagon_teal_e', -262, -52.6, TRAIN); V('ev_van_blue_n', -150.4, -37, WORK); V('ev_box_n', -136, -36.6, WORK);
/* ---- the rest of town */
V('ev_flat_w', -318, -104.6, WORK); V('ev_pickup_e', -262, -110.6, WORK); V('ev_suv_silver_s', -232, -128, ANY); V('ev_van_w', 330, -249.6, ANY); V('ev_sedan_cream_w', 356, -249.6, WORK); V('ev_stake_s', 14, 60, RUN); V('ev_box_e', -8, 41.6, WORK); V('ev_pickup_w', 176, 248.4, ANY); V('ev_flat_e', 156, 262, WORK); V('ev_bikes', 162.6, 249.6, WORK); V('ev_bikes', 164.4, 249.6, WORK); V('ev_pickup_red_e', -122, -160.2, EVE); V('ev_pickup_e', -48, -210.4, EVE); V('ev_sedan_cream_w', 30, -205.4, EVE); V('ev_pickup_red_e', -204, 162.4, EVE);
module.exports = { list };

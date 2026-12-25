'use strict';
/* The city's wheels, from the vehicle kits, in plain paint: [what, where, when]. They keep to the right. Parked, their lamps are out */
const list = [], V = (c, x, y, o) => list.push(Object.assign({ c, x, y, q: { out: true } }, o));
const WORK = { t: [[7, 12], [13, 18]], day_of: 'work', wx: '!storm' }, RUN = Object.assign({}, WORK, { q: {} }), ANY = { t: [[7, 22.5]] };
/* ---- Main Street: along the north kerb they look west, along the south kerb east; between them they drive, each on its own right hand */
V('ev_pickup_w', 38.6, -54.6, WORK); V('v_pickup_red_w', 62, -54.6, WORK); V('v_sedan_cream_w', 88, -54.6, ANY); V('v_sedan_blue_e', 76.6, -65.8, ANY); V('ev_pickup_e', 63.4, -65.8, WORK); V('v_panel_van_w', 26.4, -54.6, WORK);
V('ev_stake_e', 47, -61.8, RUN); V('ev_van_w', 78, -57.6, RUN); V('ev_bikes', 82.4, -51, { t: [[8, 18]] });
/* ---- the quay */
V('ev_flat_s', 109.4, -39, RUN); V('ev_fork_boxes_w', 114.2, -52.6, RUN); V('ev_box_n', 114, -77, WORK);
module.exports = { list };

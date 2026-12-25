'use strict';
/* Everything that stands about, as data: what (a cell's name), where (region metres, the foot of the thing), and when it is there (see scenes/world.cjs, on). q: how the picture lays it (flat, key, lift, dx) */
const P = require('../ground/places.cjs'), list = [], T = (c, x, y, o) => list.push(Object.assign({ c, x: +x.toFixed(2), y: +y.toFixed(2) }, o)), flat = { q: { flat: true } };
const WORK = { t: [[7, 12], [13, 18]], day_of: 'work', wx: '!storm' }, FAIR = { t: [[5, 21]], wx: '!storm' };
/* ---- the grain pier: the gallery on its legs, a bay every sixteen metres, and the spouts */
const LEG = -32, BAY = ['gallery_a', 'gallery_b', 'gallery_c', 'gallery_a', 'gallery_c', 'gallery_b', 'gallery_a', 'gallery_b', 'gallery_c'], BEHIND = { q: { key: LEG + 5.4 } }, BEFORE = { q: { key: LEG, shadow: false } };
T('transfer_tower', 101, LEG, BEHIND); T('transfer_tower_front', 101, LEG, BEFORE); BAY.forEach((c, i) => { T(c, 113 + i * 16, LEG, BEHIND); T(c === 'gallery_b' ? 'gallery_front_b' : 'gallery_front', 113 + i * 16, LEG, BEFORE); }); T('gallery_end', 251.5, LEG, BEHIND); T('gallery_end_front', 251.5, LEG, BEFORE);
const SPOUTS = [[130, 'up'], [146.3, 'down'], [165.7, 'down_b'], [186, 'up'], [214.6, 'up'], [236, 'up']]; /* they hang down only while the ship is in */
const SHIP = { port: 'grain_ship' }, NOSHIP = { port: 'grain_ship', away: true }; for (const [x, w] of SPOUTS) { const q = { q: { key: LEG - 15.4 } }; if (w === 'up') T('spout_up', x, LEG, q); else { T('spout_' + w, x, LEG, Object.assign({}, q, SHIP)); T('spout_up', x, LEG, Object.assign({}, q, NOSHIP)); } }
for (let x = 126, i = 0; x < 260; x += 16, i++) if (i === 0 || i === 6 || i === 7) { T('bollard_rope', x, -33.2, SHIP); T('bollard', x, -33.2, NOSHIP); } else T('bollard', x, -33.2); for (const y of [-30.6, -6.6]) T('bollard', 299.1, y); for (const x of [275, 291]) T('bollard', x, .9);
/* whoever turns a hand wheel has the winding post under it (0.84 m to the side the wheel is on), whoever sits down to eat has a crate */
T('winding_post', 24.64, -33); T('winding_post', 147.76, -30.8, { q: { key: -30.59 } }); T('winding_post', -106.84, 38.4, { q: { key: 38.61 } });
T('sitting_crate', 118.85, -8.88); T('sitting_crate', 218.65, 226.52, { season: '!winter' }); T('sitting_crate', 262.65, 240.52); T('sitting_crate', -140.75, 106.92); T('sitting_crate', -54.35, -75.88, { t: [[7, 13]], day_of: 'market' });
/* the first trunks off the train, and the fireman's back */
T('trunk_pile', -245.9, -16.7, { t: [[11.6, 14.4]], day_of: 'train' });
/* the king's bridge on the old road: its deck on the ground, its two walls standing, so that whoever crosses walks between them */
T('king_bridge_deck', 66.75, 254, flat); T('king_bridge_back', 66.75, 256); T('king_bridge_front', 66.75, 251.875);
/* where the region ends in the west: the gate and the ties across the road, and the board beside the line */
T('forest_gate', -556, -72.97); T('tie_stack', -553.4, -65.6); T('line_board', -551, 28.4);
/* the pier's head in the rush: what waits there with the ships */
{ const RU = { part: 'rush' }; T('sacks_pile', 297.3, -3.7, RU); T('sacks_few', 295.4, -.5, RU); T('barrels_row', 297.9, .1, RU); } for (let x = 130; x < 262; x += 16) T('bollard', x, -8.6);
T('buffer_stop_e', 254.6, -17); T('buffer_stop_e', 254.6, -23); T('buffer_stop_e', 254.6, -28.5); T('life_ring_post', 121.4, -10.2); T('life_ring_post', 189, -10.2);
/* spilled wheat lies where the cars stand and under the spouts, and the pigeons know it */
T('wheat_spill_a', 142.4, -31.2, flat); T('wheat_spill_c', 158.6, -31, flat); T('wheat_spill_b', 126.4, -26.2, flat); T('wheat_spill_a', 174, -26.1, flat); T('wheat_heap', 150.4, -30.9); T('pigeon_flock_a', 156.2, -30.8, FAIR); T('pigeon_pair', 128.6, -26.4, FAIR); T('pigeon_peck', 141.2, -30.9, FAIR); T('pigeon_walk', 140.4, -31.4, FAIR);
T('sacks_pile', 133.4, -11, WORK); T('sacks_pile', 136.2, -11.4, WORK); T('sacks_few', 139, -11.2, WORK); T('sack_truck', 142.4, -11.2, WORK); T('tarpaulin_heap', 152, -11.2); T('crates_general', 164, -11.2, WORK);
/* ---- the shed's front, and the yard beside the track */
T('wheat_spill_b', 45, -30.2, flat); T('wheat_spill_a', 60, -30.3, flat); T('wheat_spill_c', 74.6, -30.1, flat); T('sweepings', 67, -30.4, flat); T('pigeon_flock_a', 73, -30.7, FAIR); T('pigeon_walk', 64.2, -31, FAIR); T('scoop_and_barrel', 82.6, -27.1); T('grain_barrow', 86.2, -26.6); T('sample_table', 88.4, -26.8, FAIR); T('switch_stand', 95.4, -26); T('track_tools', 90.8, -34.4); T('tie_stack', 86, -34.8); T('wheelset_pair', 79.4, -34.6); T('water_barrel', 32.4, -27); T('sacks_pile', 30, -26.8);
/* ---- behind the shops: a strip of cinders, back doors, coal and washing */
T('coal_bunker', 41, -39.9); T('barrels_row', 47, -40.2); T('crates_general', 56.4, -40.6); T('ash_can', 59, -40.4); T('ash_can', 71.4, -40.2); T('coal_bunker', 84.2, -40.4); T('crates_general', 97.8, -42.4); T('barrels_row', 27.4, -39.4);
/* ---- the quay at the foot of Main Street */
for (let y = -95; y < -48; y += 8) T('bollard', 117.2, y); T('life_ring_post', 116.4, -63); T('crates_general', 115.3, -47); T('barrels_row', 115.2, -44.6); T('sacks_pile', 115.7, -42.4, WORK); T('milk_cans', 100.6, -50.4, { t: [[5, 11]] }); T('bench_iron', 99.4, -70.4); T('planter_box', 101.8, -70); T('planter_box', 97.2, -70.2); T('pigeon_flock_a', 109.6, -61.6, FAIR); T('pigeon_puff', 106.8, -56.6, FAIR);
/* ---- the walks at the foot of Main Street */
T('bench_iron', 73.6, -49.7); T('planter_box', 57.4, -49.4); T('bus_shelter', 69.6, -51.1); T('planter_box', 84.6, -49.4); T('barrels_row', 41.2, -49.6); T('crates_general', 26.4, -49.8); T('news_box', 86.2, -50.4); T('bicycle_rack', 63.4, -51.6); T('hydrant', 98.4, -52.2); T('notice_post', 75.6, -69.4); T('bench_iron', 64, -69.6); T('planter_box', 60, -69.4); T('drinking_trough', 45, -69.6); T('ash_can', 55.6, -49.5);
/* a board fence between the cars on the cinders and the walk */
for (let x = 57.5; x < 73; x += 3) T('fence_board_e', x, -76.9);
/* the wheat itself, falling: from the two mouths that are down, while the ship is being filled */
const LOAD = { t: [[7, 12], [13, 18], [19, 24]], day_of: 'work', wx: '!storm', port: 'grain_ship', over: 'grain_ship' }; T('grain_fall_a', 146.3, LEG, Object.assign({ q: { key: LEG - 15.38, dy: 176, shadow: false } }, LOAD)); T('grain_fall_b', 165.7, LEG, Object.assign({ q: { key: LEG - 15.42, dx: 88, dy: 153, shadow: false } }, LOAD));
/* what would stand wholly behind a house, where the camera never looks, is left out: [height of the body for buildings whose size counts a tower] */
const BODY = { boilers: 14, station: 13, town_hall: 13, fire: 9, church_brick: 9, church_dome: 9, church_white: 8, chapel: 6, elevator: 30, elevator_old: 14 }, hidden = (x, y) => P.lots.some(l => { const h = BODY[l.id.slice(8)] || l.h; return Math.abs(x - l.at[0]) < l.size[0] / 2 - .3 && y > l.at[1] + .3 && y < l.at[1] + l.size[1] * .643 + h * .766 - 1.7 && !/track_shed|lumber_shed|market/.test(l.id); });
{ const all = [...list, ...require('./city.cjs').list, ...require('./homes.cjs').list]; list.length = 0; for (const o of all) if (/^(gallery|transfer|spout|grain_fall|telegraph|canopy|crane|jack|washing_bare|fence)/.test(o.c) || !hidden(o.x, o.y)) list.push(o); }
module.exports = { list, SPOUTS };

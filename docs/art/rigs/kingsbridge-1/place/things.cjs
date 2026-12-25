'use strict';
/* Everything that stands about, as data: what (a cell's name), where (region metres, the foot of the thing), and when it is there (see scenes/world.cjs, on). q: how the picture lays it (flat, key, lift, dx) */
const P = require('../ground/places.cjs'), list = [], T = (c, x, y, o) => list.push(Object.assign({ c, x: +x.toFixed(2), y: +y.toFixed(2) }, o)), flat = { q: { flat: true } };
const WORK = { t: [[7, 12], [13, 18]], day_of: 'work', wx: '!storm' }, FAIR = { t: [[5, 21]], wx: '!storm' };
/* ---- the grain pier: the gallery on its legs, a bay every sixteen metres, and the spouts */
const LEG = -32, BAY = ['gallery_a', 'gallery_b', 'gallery_c', 'gallery_a', 'gallery_c', 'gallery_b', 'gallery_a', 'gallery_b', 'gallery_c'], BEHIND = { q: { key: LEG + 5.4 } }, BEFORE = { q: { key: LEG, shadow: false } };
T('transfer_tower', 101, LEG, BEHIND); T('transfer_tower_front', 101, LEG, BEFORE); BAY.forEach((c, i) => { T(c, 113 + i * 16, LEG, BEHIND); T(c === 'gallery_b' ? 'gallery_front_b' : 'gallery_front', 113 + i * 16, LEG, BEFORE); }); T('gallery_end', 251.5, LEG, BEHIND); T('gallery_end_front', 251.5, LEG, BEFORE);
const SPOUTS = [[130, 'up'], [146.3, 'down'], [165.7, 'down_b'], [186, 'up'], [214.6, 'up'], [236, 'up']]; for (const [x, w] of SPOUTS) T('spout_' + w, x, LEG, { q: { key: LEG - 15.4 } });
for (let x = 126, i = 0; x < 260; x += 16, i++) T(i === 0 || i === 6 || i === 7 ? 'bollard_rope' : 'bollard', x, -33.2); for (let x = 130; x < 262; x += 16) T('bollard', x, -8.6);
T('buffer_stop_e', 262.6, -17); T('buffer_stop_e', 262.6, -23); T('buffer_stop_e', 262.6, -28.5); T('life_ring_post', 121.4, -10.2); T('life_ring_post', 189, -10.2);
/* spilled wheat lies where the cars stand and under the spouts, and the pigeons know it */
T('wheat_spill_a', 142.4, -31.2, flat); T('wheat_spill_c', 158.6, -31, flat); T('wheat_spill_b', 126.4, -26.2, flat); T('wheat_spill_a', 174, -26.1, flat); T('wheat_heap', 150.4, -30.9); T('pigeon_flock_a', 156.2, -30.8, FAIR); T('pigeon_pair', 128.6, -26.4, FAIR); T('pigeon_peck', 141.2, -30.9, FAIR); T('pigeon_walk', 140.4, -31.4, FAIR);
T('sacks_pile', 133.4, -11, WORK); T('sacks_pile', 136.2, -11.4, WORK); T('sacks_few', 139, -11.2, WORK); T('sack_truck', 131, -11.6, WORK); T('tarpaulin_heap', 152, -11.2); T('crates_general', 164, -11.2, WORK);
/* ---- the shed's front, and the yard beside the track */
T('wheat_spill_b', 45, -30.2, flat); T('wheat_spill_a', 60, -30.3, flat); T('wheat_spill_c', 74.6, -30.1, flat); T('sweepings', 67, -30.4, flat); T('pigeon_flock_a', 73, -30.7, FAIR); T('pigeon_walk', 64.2, -31, FAIR); T('scoop_and_barrel', 82.6, -27.1); T('grain_barrow', 85, -28); T('sample_table', 88.4, -26.8, FAIR); T('switch_stand', 95.4, -26); T('track_tools', 90.8, -34.4); T('tie_stack', 86, -34.8); T('wheelset_pair', 79.4, -34.6); T('water_barrel', 32.4, -27); T('sacks_pile', 30, -26.8);
/* ---- behind the shops: a strip of cinders, back doors, coal and washing */
T('coal_bunker', 41, -39.9); T('barrels_row', 47, -40.2); T('crates_general', 56.4, -40.6); T('ash_can', 59, -40.4); T('ash_can', 71.4, -40.2); T('coal_bunker', 84.2, -40.4); T('crates_general', 97.8, -42.4); T('barrels_row', 27.4, -39.4);
/* ---- the quay at the foot of Main Street */
for (let y = -95; y < -48; y += 8) T('bollard', 117.2, y); T('fender_tyres', 0, 0, { t: [[0, 0]] }); T('life_ring_post', 116.4, -63); T('crates_general', 113, -46.6); T('barrels_row', 109.6, -46.2); T('sacks_pile', 111.4, -39, WORK); T('milk_cans', 104.2, -50.2, { t: [[5, 11]] }); T('bench_iron', 104.6, -70.4); T('planter_box', 101.8, -70); T('planter_box', 107.6, -70); T('pigeon_flock_a', 109.6, -61.6, FAIR); T('pigeon_puff', 106.8, -56.6, FAIR);
T('buffer_stop_e', 0, 0, { t: [[0, 0]] });
/* ---- the walks at the foot of Main Street */
T('bench_iron', 73.6, -49.7); T('planter_box', 69.8, -49.4); T('planter_box', 84.6, -49.4); T('barrels_row', 41.2, -49.6); T('crates_general', 26.4, -49.8); T('news_box', 86.2, -50.4); T('bicycle_rack', 66, -51.9); T('hydrant', 98.4, -52.2); T('notice_post', 75.6, -69.4); T('bench_iron', 64, -69.6); T('planter_box', 60, -69.4); T('drinking_trough', 45, -69.6); T('ash_can', 55.6, -49.5);
module.exports = { list, SPOUTS };

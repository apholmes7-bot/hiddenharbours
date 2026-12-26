'use strict';
/* The wharf laid out: its deck, its side to the water, its two ends, and what stands on it. x 4 to 76, the lip at y 168, the deck's back edge on the rock at y 175.4, 3.4 m over mean water.
   Kept free: the way along the middle (y 170.6 to 173.4), the fronts of the shop and the store, every place of P.stands, and the edge between one bollard and the next. */
const P = require('../ground/places.cjs'), D = P.decks[0], [X0, Y0] = D.poly[0], [X1, Y1] = D.poly[2], Z = D.z, list = [];
/* the floor: it takes shadows. Not marked `floor`, because the stage would let winter's ground snow lie over it, and it is swept */
[...'abcbac'].forEach((v, i) => { const a = X0 + i * 12; list.push({ c: 'wharf_deck_12' + v, x: a + 6, y: Y0, z: Z, q: { deck: true, shadow: false, key: Y1 + .02, clip: [a, a + 12, Y0, Y1] }, w: 8 }); });
/* the side, drawn a hair after whoever stands at the lip: its wheel guard covers their heels. z0 lets the tide cover its feet */
const BAYS = 'bcabac'; [...BAYS].forEach((v, i) => { const a = X0 + i * 12; list.push({ c: 'wharf_face_12' + v, x: a + 6, y: Y0, z: Z, q: { z0: Z, key: Y0 - .002, shadow: false, clip: [a, a + 12, Y0 - 7, Y0 + 2] }, w: 8 }); if (v === 'a') list.push({ c: 'wharf_ladder_head', x: a + 6.03, y: Y0 + .02, z: Z, q: { key: Y0 - .004 } }); });
const LADDERS = [...BAYS].map((v, i) => v === 'a' ? X0 + i * 12 + 6.03 : 0).filter(Boolean);
for (const [k, x] of [['w', X0], ['e', X1]]) { list.push({ c: 'wharf_edge_' + k, x: k === 'w' ? x + .2 : x - .2, y: Y0 + .1, z: Z, q: { deck: true, shadow: false, key: Y1 + .01 } }); list.push({ c: 'wharf_end_' + k, x: k === 'w' ? x - .1 : x + .1, y: Y0, z: Z, q: { z0: Z, key: Y0 - .003, shadow: false } }); }

/* ---- to make fast to: never more than 5 m apart, iron at the berths' ends, timber between. A line lies on some, left by the last boat */
const BOLLARDS = [[5.9, 'iron_a'], [10.2, 'timber_a'], [14.8, 'iron_b'], [19.6, 'timber_b'], [24.5, 'iron_a'], [29.4, 'iron_a'], [32.5, 'timber_a'], [36.6, 'iron_a'], [40.8, 'timber_b'], [44.7, 'iron_b'], [49.6, 'iron_a'], [54.4, 'timber_a'], [59, 'iron_a'], [63.6, 'iron_b'], [68, 'timber_a'], [71.4, 'iron_a'], [74.6, 'iron_a']];
for (const [x, k] of BOLLARDS) list.push({ c: 'bollard_' + k, x, y: Y0 + .55, z: Z });
/* the lighter's two rings, in the rock west of the wharf */
const RINGS = [[-7.2, 174.7], [.6, 175.2]]; for (const [x, y] of RINGS) list.push({ c: 'wharf_ring', x, y, z: 3.4, q: { flat: true } });

/* ---- gear */
const g = (c, x, y, o) => list.push(Object.assign({ c, x, y, z: Z }, o));
g('wharf_hoist', 47.2, 169.3); g('wharf_sling', 43.2, 169.7, { season: '!winter' });
g('wharf_coil', 20.9, 169.7); g('wharf_coil', 65.4, 169.6, { season: '!winter' }); g('wharf_coil_hawser', 72.9, 173.9); g('wharf_coil_hawser', 8, 174.2, { season: 'winter' });
g('wharf_lifering', 28.6, 175.1); g('wharf_lifering', 68.6, 175.1);
g('wharf_scales', 31.3, 178); g('wharf_barrow', 46.8, 175); g('wharf_barrow_down', 65.6, 174.2, { season: '!winter' }); g('wharf_cart', 9.8, 173.9, { season: '!winter' }); g('wharf_cart', 65.2, 174.4, { season: 'winter' });
module.exports = { list, BOLLARDS: BOLLARDS.map(([x, k]) => ({ x, y: Y0 + .55, c: 'bollard_' + k })), RINGS, LADDERS };

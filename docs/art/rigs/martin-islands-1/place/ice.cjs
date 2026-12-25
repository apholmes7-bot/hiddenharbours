'use strict';
/* The winter's own things on the ice: the mail's way over it, marked with small bushes from the beach to the sea's edge, the ice boat that is rowed over water and hauled over ice, holes cut for smelts and eels, blocks the tide has shoved up along the shore, and collars of ice round the piles.
   The ice itself, plate by plate, is lib/ice.cjs. Everything here rides the tide with the ice: z is 0 and floats is true, but for what lies on the sand. */
const F = require('../ground/field.cjs'), P = require('../ground/places.cjs'), I = require('../lib/ice.cjs'), list = [], WIN = { season: 'winter' }, T = (c, x, y, o) => list.push(Object.assign({ c, x: +x.toFixed(2), y: +y.toFixed(2), ...WIN }, o));
/* the way: from the yard's beach over the lagoon, round the pool where the current runs, over the low middle of the east bar's foot and out to where the ice ends */
const WAY = [[125, 256], [127, 236], [122, 206], [116, 170], [108, 120], [104, 70], [98, 20], [96, -34], [100, -84], [108, -130]];
for (let i = 1, k = 0; i < WAY.length; i++) { const [a, b] = WAY[i - 1], [c, d] = WAY[i], n = Math.max(1, Math.round(Math.hypot(c - a, d - b) / 24)); for (let q = 0; q < n; q++, k++) { const x = a + (c - a) * q / n, y = b + (d - b) * q / n; T('ice_way_stake', x + (k % 2 ? 2.6 : -2.2), y - 1.4, { id: `stake.mis_ice_${k + 1}`, floats: true, ice: true }); } }
T('ice_boat_n', 125.1, 252.4, { id: 'boat.mis_ice', t: [[7, 11]], wx: '!storm', floats: true, ice: true }); T('sledge_mail', 133.8, 261, { t: [[7, 11]], wx: '!storm' }); T('sledge', 139.6, 266, {});
/* smelt holes and eel holes, off the stages and before the yard */
for (const [x, y] of [[117.4, 251.6], [112.6, 247.4], [-262, 30], [-256.4, 25.6], [212.4, 130], [207, 126.2]]) T('ice_hole', x, y, { floats: true, ice: true, q: { flat: true } });
/* shoved up along the south-facing shores: where the lagoon ice grinds on the sand */
const B = ['ice_shore_a', 'ice_shore_b', 'ice_shore_c', 'ice_shore_d']; let n = 0; const shore = (x0, x1, top, skip = []) => { for (let x = x0; x < x1; x += 6.4) { if (skip.some(([a, b]) => x > a - 3.4 && x < b + 3.4)) continue; let y = top; while (y > top - 60 && F.height(x, y) > .55) y -= .4; if (y <= top - 60) continue; if (F.h2(Math.round(x), 7, 91) < .3) continue; T(B[Math.floor(F.h2(Math.round(x), 8, 91) * 4)], x + (F.h2(Math.round(x), 9, 91) - .5) * 1.6, y); n++; } };
shore(-140, -100, 280); shore(70, 118, 276); shore(138, 176, 276); shore(-300, -240, 36, [[-299, -266]]); shore(222, 262, 152, [[220, 250]]);
T('ice_ridge_a', 142, 236, { floats: true, ice: true }); T('ice_ridge_b', 88, 232, { floats: true, ice: true }); T('ice_ridge_a', 60, 150, { floats: true, ice: true }); T('ice_ridge_b', 156, 120, { floats: true, ice: true }); T('ice_ridge_a', -160, 110, { floats: true, ice: true });
/* collars of ice round what stands in the water */
for (const r of P.marks(0).range.slice(0, 3)) T('ice_skirt_pile', r.at[0], r.at[1] - .1, { ice: true, floats: true }); T('ice_skirt_pile', 36, 246.5, { ice: true, floats: true });
/* icicles from the wharf's lip, not along the whole of it */
for (const x of [-108, -90, -84, -58, -46, -30, -12, 6, 30, 48]) T('icicles_deck', x, 248, { q: { key: 247.95, z0: P.DECK, shadow: false } });
/* the two hauling lines: from the ice boat's stem head to the strap across each man's back (place/people.cjs, mail_b and mail_c). from and to: east, north, metres above the ice */
const LINES = [['a', 124.3, 256.1], ['b', 125.9, 255.9]].map(([k, x, y]) => ({ id: 'line.mis_ice_' + k, from: [125.1, 254.18, 1.08], to: [x, y, .98], between: ['boat.mis_ice', 'worker.mis_mail_' + (k === 'a' ? 'b' : 'c')], what: 'a hauling line, tarred, nearly tight', t: [[8, 10]], wx: '!storm', ...WIN }));
module.exports = { list, WAY, lines: LINES };

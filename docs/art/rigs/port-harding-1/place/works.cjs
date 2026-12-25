'use strict';
/* The works that have a place of their own in the plan: the tide berth's bed, the yard's timbers, the weir and its long fence to the shore, the covered bridge, the sluice, the stair, the kerb of the hard, the culverts. */
const P = require('../ground/places.cjs'), F = require('../ground/field.cjs'), list = [], T = (c, x, y, q = {}, o = {}) => list.push(Object.assign({ c: 'ph_' + c, x, y, q }, o)), R = 8 * .643, [wx, wy] = P.weir.at;
/* the bed of flat stone and logs where a cargo boat sits */
T('berth_bed_w', 1, 58.2, { flat: true, shadow: false }); for (let x = 7; x < 58; x += 12) T('berth_bed', x, 58.2, { flat: true, shadow: false, clip: [1, 59, 50, 70] }); T('berth_bed_e', 59, 58.2, { flat: true, shadow: false });
/* the yard: timbers in the mud, posts to lean on */
T('yard_grid', 76, 67.45, { key: 72, z0: P.yard.top - .35 }); for (const x of [66.2, 71.8, 82.2, 87.8]) T('yard_post', x, 70, { key: 70.6, z0: -1.75 });
/* the weir: the far half stands behind whoever is inside, the near half before them */
T('weir_far', wx, wy + R, { z0: P.weir.bed }); T('weir_near', wx, wy - R, { z0: P.weir.bed }); T('weir_gate_open', wx - 5.75, wy + 3.57, { z0: P.weir.bed });
{ const L = P.weir.leader; let x = wx + .2, y = wy + R + .6, k = 0; while (y < 158) { const z = F.height(x + .4, y + 3), c = z < -1.05 ? (k % 3 === 1 ? 'leader_ns_b' : 'leader_ns') : z < .1 ? 'leader_ns_mid' : 'leader_ns_low'; if (z > 1.4) break; T(c, x, y, { z0: F.height(x, y) }); /* the fence leans east as it goes north: every piece goes .88 m east in 6 */ x += .88; y += 6; k++; } }
/* the bridge, the sluice, the stair, the hard */
T('bridge', -154, 110.2, { z0: 6.9 }); T('sluice', -132.4, 108.6, { z0: 6.7 }, { w: [3.6, 9] }); T('sluice_open', -132.4, 108.6, { z0: 6.7 }, { w: [-9, 3.6] }); T('stone_stair', -64, 100, { z0: 5.8 });
for (const [n, w] of [['', [-9, 2.6]], ['_half', [2.6, 4]], ['_full', [4, 9]]]) T('sluice_run' + n, -132.4, 108.6, { flat: true, shadow: false }, { w });
{ let k = 0; for (let y = 78; y < 108; y += 6, k++) { const mid = P.hard.pts.reduce((a, b) => Math.abs(b[1] - y) < Math.abs(a[1] - y) ? b : a), i = P.hard.pts.findIndex(p => p[1] <= y), a = P.hard.pts[Math.max(0, i - 1)], b = P.hard.pts[i], t = (y - a[1]) / (b[1] - a[1] || 1), x = a[0] + (b[0] - a[0]) * t; T(F.height(x, y) > 3.6 ? 'hard_edge' : 'hard_edge_wet', x + 3.4, y); } for (const [x, y] of [[157.2, 80], [150.4, 97], [146, 109]]) T('hard_post', x + 3, y); }
const draw = (s, now, { lay, near }) => { for (const o of list) { if (o.w && !(now.water >= o.w[0] && now.water < o.w[1])) continue; if (near(s, o.x, o.y, 16, 14, 14)) lay(s, o.c, o.x, o.y, Object.assign({}, o.q)); } };
module.exports = { list, draw };

'use strict';
/* south.cjs: three south shores to choose from, each seen by day, in fog and at night, and what a curious player may find there.
   The coast faces north, away from the camera: the land lies along the bottom of the picture and the sea above it.
     node south.cjs [dunes|forest|barrens] [panel ...]     draws into south/ */
const fs = require('fs'), path = require('path'), S = require('./lib/stage.cjs'), { piece } = require('./lib/pieces.cjs'), { soft, ss, hash, clamp } = S, OUT = path.join(__dirname, 'south'); fs.mkdirSync(OUT, { recursive: true });
const n1 = (x, k, s) => soft(x / k, s * 1.7, s) - .5, mix = (a, b, t) => a + (b - a) * t;

/* ---------------------------------------------------------------- one: miles of shoals, surf, one long dune */
const dunes = (() => { const line = x => 8.2 + n1(x, 17, 3) * 3 + n1(x, 5, 4) * .8, crest = x => 2.4 + n1(x, 13, 5) * 2.2, top = x => 4.6 + n1(x, 9, 6) * 2.6 + n1(x, 3.4, 7) * .9, gap = x => ss(3.4, 1.2, Math.abs(x - 40));
  const ground = (x, y) => { const L = line(x), h = low(x, y); return y > L ? h : Math.max(h, Math.min(.5, (L - y) * .16)); }, low = (x, y) => { const L = line(x), c = crest(x), T = top(x) * (1 - gap(x) * .7); if (y > L) return -.05 - (y - L) * .085; const b = .0 + (L - y) * .16; if (y > c) { const w = ss(c + 3.2, c + .4, y); return b * (1 - w) + mix(b, T, w) * w + soft(x / 1.6, y / 1.3, 8) * .14 * w; } return T - (c - y) * .42 + (soft(x / 3, y / 2, 9) - .5) * 1.1 * ss(0, 2.5, c - y); };
  const kind = (x, y, z) => { if (z < .3) return ['wetsand', .4]; return ['dune', y > crest(x) + .3 ? .1 : soft(x / 4, y / 3, 12) * .7]; };
  return { ground, kind, looks: { dune: { tile: 'sand', ramp: ['#8f7f63', '#a3926f', '#b8a67e', '#c9b78e', '#d6c69e', '#e0d3b0'] }, wetsand: { tile: 'sand', step: 0, ramp: ['#6d6352', '#7d715c', '#8b7e66', '#988a70', '#a4967a', '#aea084'] }, cliff: { tile: 'sand', step: 2, ramp: ['#8f7f63', '#a3926f', '#b8a67e', '#c9b78e', '#d6c69e', '#e0d3b0'] } }, sea: 'sand', swell: 2, datum: 1.2, steep: 9, relief: 1, breakers: (x, y) => y - line(x), surf: 26, line, crest, gap }; })();
const tuft = (x, y) => soft(x / 3.4, y / 2.4, 11) + (y > dunes.crest(x) ? -.18 : .06) - dunes.gap(x) * .6;
dunes.items = [{ c: piece('wreck'), at: [70, 6.7], front: 5 }, { c: piece('log'), at: [62.5, 5.6] }, { c: piece('log'), at: [31, 6.2] }, { c: 'b_gull_stand_e', at: [66, 6.6] }, { c: 'b_gull_walk_w', at: [77, 7.4] }, { c: 'w_wrack_a', at: [8, 7.3] }, { c: 'w_wrack_b', at: [17, 7.1] }, { c: 'w_wrack_a', at: [73, 5.6] }, { c: piece('legLight'), at: [44.5, 1.2] }, ...S.scatter({ at: [0, 90, -7, 5.4], n: 420, min: .62, kinds: ['w_cordlow_a', 'w_cordlow_b', 'w_salthay_a', 'w_cordlow_a', 'w_cordlow_b', 'w_salthay_b'], seed: 6, more: { noShadow: true, dry: true }, ok: (x, y) => tuft(x, y) > .5 && y < dunes.crest(x) + 1.6 && !(x > 60 && x < 79 && y > 3.2) }), ...S.scatter({ at: [0, 90, -7, 0], n: 16, min: 2.4, kinds: ['l_bayberry_a', 'l_rose_a', 'l_juniper_b'], seed: 8, ok: (x, y) => tuft(x, y) > .6 && Math.abs(x - 44.5) > 3 })];

/* ---------------------------------------------------------------- two: dark forest to the tide line, no harbour */
const forest = (() => { const cove = x => 6.2 * ss(7.5, 2.5, Math.abs(x - 63)), line = x => 6.3 + n1(x, 14, 23) * 3.4 + n1(x, 4.2, 24) * 1.3 - cove(x), rock = (x, y) => .9 * (soft(x / 2.3, y / 1.7, 25) - .35);
  const ground = (x, y) => { const L = line(x), d = L - y; if (d < 0) return -.3 + d * .42 + Math.max(0, rock(x, y)) * (d > -3.2 ? 1.5 : 0); return .25 + 1.5 * ss(0, 1.8, d) + Math.max(0, rock(x, y)) * .9 + d * .1; };
  const kind = (x, y, z) => { const d = line(x) - y; if (z < .3) return ['weedrock', .5]; if (d < 2.3 + soft(x / 2, y / 2, 26) * 1.2) return ['shore', .5]; return ['woodsfloor', soft(x / 5, y / 4, 27)]; };
  return { ground, kind, looks: { shore: { rock: 'slab', ramp: 'slate', size: 24, tone: 3 }, weedrock: { rock: 'slab', ramp: ['#211d14', '#2d2719', '#3a331f', '#494028', '#594f33', '#6a6041'], size: 15 }, cliff: { rock: 'block', ramp: 'slate', size: 18 } }, sea: 'south', swell: 1, datum: .6, line }; })();
forest.items = [...S.scatter({ at: [-4, 94, -12, 5], n: 190, min: 1.25, seed: 9, kinds: ['y_spruce_wood_a', 'y_spruce_wood_b', 'y_spruce_wood_c', 'y_spruce_wood_d', 'y_fir_coast_a', 'y_bspruce_coast_a', 'y_wspruce_coast_a', 'y_spruce_wood_b'], ok: (x, y) => y < forest.line(x) - 2.5 && !(Math.abs(x - 63) < 4.6 && y > -14) }), ...S.scatter({ at: [0, 90, -2, 7], n: 26, min: 2.2, seed: 12, kinds: ['l_fern_a', 'l_fern_b', 'l_bracken_a', 'l_juniper_a'], ok: (x, y) => y < forest.line(x) - 1.9 && y > forest.line(x) - 3.6 }), { c: 'dead_spruce_0', at: [11.5, 4.2] }, { c: 'dead_spruce_2', at: [35.6, 3.4] }, { c: 'fallen_trunk_0', at: [20, 4.6] }, { c: piece('cabin'), at: [60.6, -4.3] }, { c: piece('slip', { tide: 0 }), at: [66.4, -1.7], z: 0, front: 8 }, { c: 'c_barrels', at: [63.9, -4] }, { c: 's_oilskin_line', at: [66.3, -4.6] }, { c: 'c_net_pile', at: [67.4, -2.7] }];

/* ---------------------------------------------------------------- three: high bare headlands and a tide race */
const barrens = (() => { const line = x => 5.6 + n1(x, 20, 33) * 6 + n1(x, 6, 34) * 1.8 - 7 * ss(4.4, .6, Math.abs(x - 38)), high = x => 8.5 + n1(x, 12, 35) * 3;
  /* two stacks stand off it: the only walls of this coast the camera ever sees */
  const STACKS = [[15.5, 9.2, 3.1, 2.0, 7.2], [22.4, 8.1, 1.3, 1.0, 3.4], [55, 9.6, 2.6, 1.7, 6]], stack = (x, y) => { let z = -9; for (const [cx, cy, a, b, h] of STACKS) { const q = Math.hypot((x - cx) / a, (y - cy) / b) + (soft(x / 1.3, y / 1.1, 39) - .5) * .5; if (q < 1.25) z = Math.max(z, q < 1 ? h - q * q * 1.1 + (soft(x / 1.5, y / 1.5, 40) - .5) * .7 : -.6 + (1.25 - q) * 6); } return z; };
  const ground = (x, y) => { const d = line(x) - y; if (d < 0) return Math.max(-1.6 + d * .7, stack(x, y)); return high(x) * ss(0, .7, d) + (soft(x / 5, y / 4, 36) - .5) * 1.6 * ss(.5, 3, d) - d * .12; };
  const kind = (x, y, z) => z < .5 ? ['weedrock', .5] : y > line(x) ? ['whiterock', .5] : soft(x / 3.4, y / 2.6, 37) > .54 ? ['heath', soft(x / 6, y / 5, 38)] : ['barerock', .5];
  return { ground, kind, looks: { whiterock: { rock: 'slab', ramp: 'pale', size: 20 }, weedrock: { rock: 'slab', ramp: 'black', size: 16 }, barerock: { rock: 'slab', ramp: 'greyred', size: 34, moss: .2 }, cliff: { rock: 'block', ramp: 'greyred', size: 30 } }, sea: 'cold', swell: 3, wind: -.5, datum: 7.5, south: 20, line }; })();
barrens.items = [{ c: piece('stoneLight'), at: [45.5, -2.4] }, { c: piece('cairn'), at: [66.5, .6] }, { c: piece('hoist'), at: [72.6, 3.2], front: 3 }, { c: piece('boulder_greyred_4'), at: [8, 1.4] }, { c: piece('boulder_greyred_2'), at: [10.6, .7] }, { c: piece('boulder_granite_4'), at: [20.5, 1.1] }, { c: piece('boulder_greyred_3'), at: [62, -1] }, { c: piece('boulder_granite_3'), at: [77, .4] }, { c: 'b_gull_stand_e', at: [15, 9.4] }, { c: 'b_gull_perch_nw', at: [16.6, 9.8] }, { c: 'b_gull_stand_sw', at: [14, 9.1] }, { c: 'b_cormorant_dry', at: [22.4, 8.2] }, { c: 'b_gull_fly_e', at: [18.6, 8.4], z: 9 }, { c: 'b_gull_glide_sw', at: [11.4, 9], z: 8 }, ...S.scatter({ at: [0, 90, -9, 6], n: 34, min: 2, seed: 14, kinds: ['l_juniper_a', 'l_juniper_b', 'l_juniper_a'], ok: (x, y) => y < barrens.line(x) - 1.4 })];

const boat = (c, x, y, o) => Object.assign({ c, at: [x, y], on: 'water' }, o);
const PANELS = {
  'dunes-day': [dunes, { at: [4, 0], items: [boat('b_gull_fly_e', 15, 9, { z: 5 }), boat('b_gull_fly_w', 9, 11, { z: 4 })] }],
  'dunes-fog': [dunes, { at: [6, 4], weather: 'fog', fog: { eye: [18, 16], clear: 4.5, thick: .92 }, items: [boat('cape_e', 18, 14.6)] }],
  'dunes-night': [dunes, { at: [32, 0], hour: 'night', moon: true, lamps: [{ at: [44.5, 2], reach: 6, glade: 0, c: [1.7, 1.5, 1.2] }], beams: [{ at: [44.5, 2.5], foot: [44.5, 1.2], z: 9.8, a: 142, wide: 8, reach: 26 }] }],
  'dunes-find': [dunes, { at: [58, 0], items: [{ c: 'p_celeste_look', at: [78.2, 5.2] }] }],
  'forest-day': [forest, { at: [3, -1.5], items: [boat('b_gull_fly_w', 17, 10, { z: 3 })] }],
  'forest-fog': [forest, { at: [14, 5], weather: 'fog', fog: { eye: [27, 16.4], clear: 2.6, span: 15, thick: .84 }, items: [boat('lobster_e', 27, 14.2)] }],
  'forest-night': [forest, { at: [51, -2.6], hour: 'night', moon: true, lamps: [{ at: [64.4, .1], reach: 7, z: 2.6, glade: 0, c: [3.4, 2.6, 1.6] }], items: [{ c: piece('lampPost'), at: [65, .2] }, boat('dory_w', 60.6, 4.6)] }],
  'forest-find': [forest, { at: [50, -5.5], hour: 'dusk', lamps: [{ at: [59.4, -4.9], reach: 4.2, glade: 0 }], items: [{ c: 'p_by_elder', at: [63.7, -4.7] }, boat('dory_n', 63.2, 3.2)] }],
  'barrens-day': [barrens, { at: [2, -4] }],
  'barrens-fog': [barrens, { at: [12, 0], weather: 'fog', fog: { eye: [30, 14], clear: 4, thick: .88 }, items: [boat('cape_w', 30.4, 11.4)] }],
  'barrens-night': [barrens, { at: [30, -4], hour: 'night', moon: true, lamps: [{ at: [45.5, -2.8], reach: 5, glade: 0, c: [1.9, 1.6, 1.2] }], beams: [{ at: [45.5, -.4], foot: [45.5, -2.4], z: 8.5, a: 24, wide: 7, reach: 24 }] }],
  'barrens-find': [barrens, { at: [58, -3], items: [{ c: 'p_paul_boathook', at: [71.2, 2.6] }] }],
};
function draw(id) { const [place, o] = PANELS[id], im = S.scene(Object.assign({}, place, o, { items: place.items.concat(o.items || []) })); im.save(path.join(OUT, id + '.png')); return im; }
module.exports = { PANELS, draw, dunes, forest, barrens };
if (require.main === module) { const a = process.argv.slice(2), ids = Object.keys(PANELS).filter(k => !a.length || a.some(q => k.startsWith(q))); for (const k of ids) { const t = Date.now(); draw(k); console.log(k, Date.now() - t, 'ms'); } }

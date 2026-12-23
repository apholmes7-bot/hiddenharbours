'use strict';
/* The working harbour's own buildings, gear and floats (cityHarbour.js), as cells. node port.cjs <outDir> [names...]
   Floats stand with z = 0 on the water and carry a mask of what is under it. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const { write } = require('./cells.cjs'), front = require('./front.cjs');
const lazy = (f) => { let v, d; return () => { if (!d) { d = 1; v = f(); } return v; }; };
const ready = lazy(() => { vm.runInContext(fs.readFileSync(path.join(__dirname, 'cityHarbour.js'), 'utf8'), front.host(), { filename: 'cityHarbour.js' }); return 1; });
const RIG = 'main-port-city-kit/scene/cityHarbour.js on plaza-stores/nmcStores.js';
const THIN = new RegExp(front.PARTS.source + '|^(awning|bar\\.|bridge|box\\.|cabin|canopy|chute|cleat|cupola|float\\.(edge|kerb|pod)|goods|hull|lamp|mast|monitor|pedestal|pile|pipe|pool\\.(edge|ladder|line)|pump|ring|roof\\.|shell|shop|slide|stage|stand|string|tank\\.(rail|stair|vent|band)|tower\\.(leg|step|rail|bar|deck|eave|cap)|veranda|win\\.|wall\\.(band|bund|panel))');
const mk = (kind, opts, o) => (name) => { ready(); return front.stores(name, kind, opts || {}, Object.assign({ rig: RIG, version: '1.0.0', steady: THIN, clean: true, own: true, storeys: [] }, o)); };
const raft = (kind, opts, o) => mk(kind, opts, Object.assign({ afloat: true, lampKind: 'float lamp' }, o));
/* ---- freight boxes in stacks: [east, north, level, colour, length] */
const HUES = ['red', 'sheetB', 'seaG', 'prodO', 'stucco', 'navy', 'yel', 'barn', 'steel'];
const stack = (cols, seed, o) => { o = o || {}; const rows = [], L = o.L || 6.06, h = (a, b) => { let q = Math.imul(a + seed, 374761393) + Math.imul(b + 7, 668265263) | 0; q ^= q >>> 13; q = Math.imul(q, 1274126177); return ((q ^ q >>> 16) >>> 0) / 4294967296; }; cols.forEach((deep, i) => deep.forEach((tall, d) => { for (let k = 0; k < tall; k++) rows.push([(i - (cols.length - 1) / 2) * (L + 0.35), d * 2.6, k, HUES[Math.floor(h(i * 7 + d, k) * HUES.length)], L]); })); return { rows }; };
const LIST = {
  terminal: mk('fl_terminal', {}, { storeys: [4.9, 4.6], lampKind: 'canopy lamp' }), gangway: mk('fl_bridge', { len: 13, z0: 4.4, z1: 5.0 }, { lampKind: 'gangway lamp' }),
  tallcrane_a: mk('fl_crane2', { jib: [-6, -26], zJib: 32, zHook: 13, load: true }, { lampKind: 'work lamp' }), tallcrane_b: mk('fl_crane2', { jib: [9, -23], zJib: 34, zHook: 21, load: false }, { lampKind: 'work lamp' }), tallcrane_c: mk('fl_crane2', { jib: [-19, -15], zJib: 30, zHook: 9, load: true }, { lampKind: 'work lamp' }),
  coldstore: mk('fl_cold', {}, { storeys: [4.6, 4.6], lampKind: 'gooseneck' }), fishhall: mk('fl_fish', {}, { storeys: [5.4], lampKind: 'canopy lamp' }), icehouse: mk('fl_ice', {}, { storeys: [11.4], lampKind: 'gooseneck' }), portcontrol: mk('fl_control', {}, { storeys: [3.3, 3.3], lampKind: 'gooseneck' }), bunkers: mk('fl_tanks', {}, {}),
  boxes_a: mk('fl_boxes', stack([[2, 3], [3, 3], [1, 2]], 3)), boxes_b: mk('fl_boxes', stack([[1, 2, 3], [2, 3, 3], [2, 2, 3], [0, 1, 2]], 11)), boxes_c: mk('fl_boxes', stack([[1], [2]], 5)), boxes_d: mk('fl_boxes', stack([[2, 2], [1, 3]], 21, { L: 12.19 })), box_one: mk('fl_boxes', { rows: [[0, 0, 0, 'sheetB', 6.06]] }),
  yachtclub: mk('fl_club', {}, { storeys: [3.6, 3.4], lampKind: 'veranda lamp' }), marinaoffice: mk('fl_office', {}, { storeys: [3.2], lampKind: 'gooseneck' }), boatshed: mk('fl_hoist', {}, { storeys: [8.4], lampKind: 'gooseneck' }),
  float_bar: raft('fl_bar'), float_chips: raft('fl_food', { word: 'FISH & CHIPS', kind: 'chips', m1: 'red', wall: 'cream' }), float_oysters: raft('fl_food', { word: 'OYSTERS', kind: 'oysters', m1: 'sheetB', wall: 'seaG', tables: 'stool', sign: 'red' }), float_ices: raft('fl_food', { word: 'ICES', kind: 'ices', m1: 'pink', wall: 'mintB', sign: 'red' }), float_coffee: raft('fl_food', { word: 'COFFEE', kind: 'coffee', m1: 'seaG', wall: 'trimW', sign: 'fence' }),
  float_lido: raft('fl_lido'), float_stage: raft('fl_stage'), float_fuel: raft('fl_fuel'),
};
/* ---- pontoons by size: float_ew_<length>[p]  float_ns_<length>[x]   p = service pedestals and lamps, x = a bare finger; pk / pw the wide ones for big yachts */
const PON = /^pon_(ew|ns)_(\d+)_(\d+)([a-z]*)$/;
const pon = (n) => { const m = PON.exec(n), L = +m[2], w = +m[3] / 10, f = m[4], ns = m[1] === 'ns', ped = [], posts = [], piles = []; if (f.includes('p')) for (let a = 4; a < L - 2; a += 8) ped.push(a); if (f.includes('l')) for (let a = 8; a < L - 1; a += 16) posts.push(a); if (f.includes('k')) for (let a = f.includes('e') ? L - 0.6 : 6; a < L; a += 14) piles.push([a, w / 2 + 0.28]); return raft('fl_float', { L, w, ns, ped, posts, piles, fb: w > 2.6 ? 0.7 : 0.55, pedAt: -w / 2 + 0.3, postAt: w / 2 - 0.3, cleats: f.includes('f') ? 3 : 4 }); };
const has = (n) => n in LIST || PON.test(n), make = (n) => (LIST[n] || pon(n))(n);
module.exports = { list: () => Object.assign(Object.keys(LIST), { includes: has }), make };
if (require.main === module) { const out = process.argv[2], ns = process.argv.slice(3); fs.mkdirSync(out, { recursive: true }); for (const n of ns.length ? ns : Object.keys(LIST)) { const t = Date.now(), c = make(n); write(out, c); console.log(n, c.w + 'x' + c.h, 'pivot', c.px, c.py, 'lamps', c.lamps.length, Date.now() - t, 'ms'); } }

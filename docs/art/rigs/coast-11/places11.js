/* coast-11: REAL PLACES on St Peters, redrawn from the island's own data, today beside new, and the list of bank pieces for the island.

     node places11.js            writes StPetersBanks.json (what stands where, for the game to place), and review/low-to-high.png, light-head.png and west-point.png
     node places11.js --list     only the list, to the screen

   Read from main: the height map, the six ground weights and the walls in StPeters.unity. Drawn the way the game draws them, as far as a still picture can:
   grounds by the strongest weight, a wall's foot at toe.y - drop x 0.766, the wall cut and faded at an open end, the soft strip down a bank without
   a wall, the hanging grass on a bank that faces the screen, and rock under the sea's level drowned in it. It is a picture for judging, not the game: no live light, shadow, wet foot or foam.
   BANKS below is the hand-made part: which stretches of edge get pieces, and where paths and brooks cross them. After it come WALLS, the walls the
   island does not have yet, and REPAINT, the ground that has to follow. */
'use strict';
const fs = require('fs'), path = require('path');
const PNG = require('./png11.js'), C = require('./coastRig11.js'), T = require('./today11.js'), L = require('./light11.js'), SC = require('./scene11.js'), TH = require('./things11.js');
C.LUT = T.LUT;
const { hash2, clamp } = globalThis.PxLang, FL = Math.floor, RD = Math.round, D = path.join(__dirname, '../../../../Assets/_Project'), DY = .766, LEAD = 5.35;
const NAMES = 'Grass Marram Sand Shingle Ripple Shelf Silt Dirt Marsh Sedge Foreshore Talus Ledge Rockweed Musselbed Oysterreef Eelgrass Irishmoss Lawn Mud Path'.split(' ');

/* ------------------------------------------------------------------------------------------- the island */
const NW = 1520, NH = 1040, HM = (() => { const i = PNG.read(path.join(D, 'Data/Terrain/StPetersSeabed_HeightTex.png')), h = new Float32Array(NW * NH); for (let k = 0; k < h.length; k++) h[k] = (i.d[k * 4] * 256 + i.d[k * 4 + 1]) / 65535 * 25 - 13; return h; })();
const SPLAT = [...'ABCDEF'].map(k => PNG.read(path.join(D, `Data/Terrain/StPetersSplat${k}.png`)).d);
const at = (x, y, f) => { const c = (x + 380) * 2 - .5, r = (260 - y) * 2 - .5, c0 = FL(c), r0 = FL(r), fx = c - c0, fy = r - r0, g = (i, j) => f(clamp(j, 0, NH - 1) * NW + clamp(i, 0, NW - 1)); return (g(c0, r0) * (1 - fx) + g(c0 + 1, r0) * fx) * (1 - fy) + (g(c0, r0 + 1) * (1 - fx) + g(c0 + 1, r0 + 1) * fx) * fy; };
const height = (x, y) => at(x, y, i => HM[i]);
const dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1]);
/* which stone the game gives a wall at a toe: CliffFaceMixMath, with St Peters' own share, run and seed, and no blend. A new wall names its own */
const MIX = (() => { const t = fs.readFileSync(path.join(D, 'Data/Resources/CliffFaceMixes/CliffFaceMix_StPeters.asset'), 'utf8'), v = (k) => +new RegExp('\\n  ' + k + ': (\\S+)').exec(t)[1]; return { share: v('VariantShare'), run: v('RunMetres'), seed: v('Seed') }; })();
const corner = (x, y, s) => { let h = (Math.imul(x, 0x8DA6B343) ^ Math.imul(y, 0xD8163841) ^ Math.imul(s + 1, 0xCB1AB31F)) >>> 0; h = (h ^ h >>> 15) >>> 0; h = Math.imul(h, 0x2C1B3C6D) >>> 0; h = (h ^ h >>> 12) >>> 0; h = Math.imul(h, 0x297A2D39) >>> 0; h = (h ^ h >>> 15) >>> 0; return (h & 0xFFFFFF) / 16777216; };
const mixNoise = (x, y, s) => { const ix = FL(x), iy = FL(y), e = (t) => t * t * (3 - 2 * t), tx = e(x - ix), ty = e(y - iy), a = corner(ix, iy, s), b = corner(ix + 1, iy, s), c = corner(ix, iy + 1, s), d = corner(ix + 1, iy + 1, s), p = a + (b - a) * tx, q = c + (d - c) * tx; return p + (q - p) * ty; };
let CUT = null; const stoneAt = (t) => { if (CUT == null) { const g = new Float32Array(65536); for (let j = 0; j < 256; j++) for (let i = 0; i < 256; i++) g[j * 256 + i] = mixNoise(i / 8, j / 8, MIX.seed); g.sort(); CUT = g[RD((1 - MIX.share) * 65535)]; } return mixNoise(t[0] / MIX.run, t[1] / MIX.run, MIX.seed) > CUT ? 'tan' : 'red'; };
/* the walls, joined into runs. One station: brow, toe, drop, name, keep (how much of the wall the game leaves near an open end) */
const SRC = fs.readFileSync(path.join(D, 'Scenes/StPeters.unity'), 'utf8').split('\n--- ');
const RUNS = (() => {
  const src = SRC, names = {}, W = [];
  for (const d of src) { const m = /^!u!1 &(\d+)/.exec(d); if (m) names[m[1]] = (/m_Name: (.*)/.exec(d) || [])[1]; }
  for (const d of src) { if (!d.includes('\n  _browPlan:')) continue; const pts = (k) => { const m = new RegExp('\\n  ' + k + ':[^\\n]*\\n((?:  - .*\\n)+)').exec(d); return m ? m[1].trim().split('\n').map(l => (l.replace(/^\s*- /, '').match(/-?\d+\.?\d*(?:e-?\d+)?/g) || []).map(Number)) : []; };
    const b = pts('_browPlan'), t = pts('_toePlan'), h = pts('_dropMetres'); if (b.length > 1) W.push(b.map((v, i) => ({ b: v, t: t[i], d: h[i][0], name: names[(/m_GameObject: \{fileID: (\d+)/.exec(d) || [])[1]] || '' }))); }
  const same = (p, q) => dist(p, q) <= .01, first = W.filter(w => !W.some(v => v !== w && same(v[v.length - 1].b, w[0].b))), runs = first.map(w => { const r = [], seen = new Set(); while (w && !seen.has(w)) { seen.add(w); r.push(...(r.length ? w.slice(1) : w)); const e = w[w.length - 1].b; w = W.find(v => !seen.has(v) && same(v[0].b, e)); } return r; });
  const ends = runs.map(r => [r[0].b, r[r.length - 1].b]), open = (r, e) => !ends.some((E, k) => E.some((p, j) => !(k === r && j === e) && dist(p, ends[r][e]) <= 1.5)), smooth = (u) => .08 + .92 * u * u * (3 - 2 * u), keep = (s, d) => smooth(clamp(s / clamp(d * 1.4, 3, 12), 0, 1));
  runs.forEach((r, k) => { let s = 0; r.forEach((c, i) => { if (i) s += dist(c.b, r[i - 1].b); c.s = s; }); for (const c of r) c.keep = Math.min(open(k, 0) ? keep(c.s, r[0].d) : 1, open(k, 1) ? keep(s - c.s, r[r.length - 1].d) : 1); });
  return runs;
})();

/* -------------------------------------------------------------------------------------- what gets pieces
   from, to: metres along x. look: the rows of y searched for the front-most edge. stop: the wall that meets this stretch ends here instead (a box; stations inside
   it go), because its last metres are the part the game cuts and fades today, and the pieces take their place */
/* a value along x, straight from one named point to the next */
const knots = (k) => (x) => { let i = 1; while (i < k.length - 1 && k[i][0] < x) i++; const [a, b] = [k[i - 1], k[i]]; return a[1] + (b[1] - a[1]) * clamp((x - a[0]) / (b[0] - a[0]), 0, 1); };
const BANKS = {
  'main beach': { from: -5.2, to: 69.6, look: [-85, -40], skin: (x) => x < 5 ? 'red' : x < 61 ? 'soil' : 'tan', cuts: [{ x: 11.2, half: .97 }, { x: 14.9, half: .97, brook: true, front: true }], joinLeft: 9.5, joinRight: 10.4, stop: [[-4.7, 4, -70, -45], [60, 69.3, -90, -60]] },
  /* the brook comes down in two falls on its own line, with a shelf between them at 2.9 m: one tall ledge cannot follow a brook that drifts 6 m sideways as it drops */
  'brook mouth, west side': { from: 153.4, to: 160.6, lead: 4.7, look: [-60, -40], skin: () => 'red', joinLeft: 6.5, openRight: true, stop: [[152.8, 163, -60, -45]] },
  'brook mouth, upper fall': { from: 160.3, to: 166.5, lead: 4.2, look: [-60, -40], brow: () => -48.4, high: 4.95, floor: () => 2.9, skin: () => 'red', cuts: [{ x: 161.6, half: .97, brook: true }, { x: 163.54, half: .97 }], openRight: true },
  'brook mouth, lower fall': { from: 160.3, to: 168.57, lead: 2.2, look: [-60, -40], brow: (x) => x < 164.6 ? -52 : -51.7, high: knots([[165, 2.9], [165.6, 2.05], [167, 1.6]]), drop: knots([[164.9, 3], [165.6, 1.6]]), skin: () => 'red', cuts: [{ x: 164.05, half: .97, brook: true }, { x: 167.6, half: .97 }], openRight: true, least: 1, gentle: 0 },
  'brook mouth, east side': { from: 164.9, to: 168.7, look: [-60, -30], skin: () => 'red', drop: knots([[164.9, 3], [166.2, 4.2], [167.4, 6.4], [168.4, 8.8]]), lengths: [42, 38, 44], openLeft: true, stop: [[163, 168.2, -60, -39]] },
  'west point': { from: -50.2, to: -42.9, look: [-32, -14], lengths: [68, 40, 46, 80], skin: () => 'red', openLeft: true, joinRight: 8.8, blend: 3, stop: [[-50, -42.75, -24.4, -10]] },
};
BANKS["the light's head, neck"] = (() => { const top = (x) => { const k = [[166, 6.6], [168, 7.2], [172, 8.8], [176, 10.6], [179, 11], [999, 11]]; let i = 1; while (k[i][0] < x) i++; const [a, b] = [k[i - 1], k[i]]; return a[1] + (b[1] - a[1]) * clamp((x - a[0]) / (b[0] - a[0]), 0, 1); }; /* the steep part only: it starts at nothing where the neck is a ramp and grows to the head's own height */
  const drop = (x) => { const k = [[168, 1.4], [170, 2.2], [172, 3.9], [174, 5.2], [176, 6.7], [180, 7.5], [184, 8]]; let i = 1; while (i < k.length - 1 && k[i][0] < x) i++; const [a, b] = [k[i - 1], k[i]]; return a[1] + (b[1] - a[1]) * clamp((x - a[0]) / (b[0] - a[0]), 0, 1); };
  return { from: 168.6, to: 183.6, look: [30, 46], drop, lengths: [58, 52, 60, 56, 66, 88, 100], brow: (x) => { for (let y = 36.5; y < 46; y += 1 / 32) if (height(x, y) >= top(x) - .8) return y; return null; }, high: top, lead: 5.6, skin: (x) => x < 175 ? 'soil' : 'red', joinRight: 10, blend: 4 }; })();
/* the valley the Storm Brook runs out through is 3 m deep, between two fields at 6 m. Its north side faces the screen and is a bank like the others; its south side faces away */
BANKS['the marsh, north side'] = (() => { const top = (x) => Math.min(6, height(x, -5)); return { from: -54.6, to: -38.2, look: [-14, -4], brow: (x) => { for (let y = -14; y < -4; y += 1 / 32) if (height(x, y) >= top(x) - .65) return y; return null; }, high: top, lead: 5, drop: knots([[-54.6, 2], [-53, 2.8], [-50, 3], [-46, 3], [-42, 2.5], [-40.6, 1.7], [-38, 1.5]]), skin: () => 'soil', cuts: [{ x: -41.8, half: .97 }], gentle: 0, openLeft: true, openRight: true }; })();
/* ------------------------------------------------------------------------------------- the lip of a drop that faces away
   One line along the edge of the high ground, found on ground evened out over a metre, so a knoll or a stone in the ground does not bend it.
   box: x0, x1, y0, y1. lead: the height of the edge. openings: circles the line stops at, where a path goes over or the slope is a way up.
   A stretch of line is laid with TurfLip_Away where it lies across the screen and with TurfLip_Side where it runs up it. The two run on past each other
   round a corner (AWAY, SIDE: how far the drop may turn from straight up the screen, as the up part of its direction), so the corner is never cut square */
const even = (x, y) => { let s = 0; for (const [a, b] of [[0, 0], [.6, 0], [-.6, 0], [0, .6], [0, -.6], [.45, .45], [-.45, .45], [.45, -.45], [-.45, -.45]]) s += height(x + a, y + b); return s / 9; };
const AWAY = .44, SIDE = .95;
function edges(q) {
  if (q.lines) return q.lines.flatMap(l => edges(Object.assign({}, q, l, { lines: null })));
  if (q.line) { const l = []; for (let i = 1; i < q.line.length; i++) { const [a, b] = [q.line[i - 1], q.line[i]], m = Math.ceil(dist(a, b) / .5); for (let k = 0; k < m; k++) l.push([a[0] + (b[0] - a[0]) * k / m, a[1] + (b[1] - a[1]) * k / m]); } l.push(q.line[q.line.length - 1]); return [{ line: l, n: l.map((p, i) => { const a = l[Math.max(0, i - 2)], b = l[Math.min(l.length - 1, i + 2)], d = dist(a, b); return [-(b[1] - a[1]) / d, (b[0] - a[0]) / d]; }), thin: q.thin }]; }
  const [bx0, bx1, by0, by1] = q.box, D = .5, seen = new Map(), lead = typeof q.lead === 'function' ? q.lead : () => q.lead, h = (i, j) => { const k = i * 4096 + j; if (!seen.has(k)) { const x = bx0 + i * D; seen.set(k, even(x, by0 + j * D) - lead(x)); } return seen.get(k); }, seg = [];
  for (let i = 0; i < (bx1 - bx0) / D; i++) for (let j = 0; j < (by1 - by0) / D; j++) { const c = [[i, j], [i + 1, j], [i + 1, j + 1], [i, j + 1]], o = []; for (let e = 0; e < 4; e++) { const A = c[e], B = c[(e + 1) % 4], u = h(...A), v = h(...B); if ((u >= 0) !== (v >= 0)) { const w = u / (u - v); o.push([bx0 + (A[0] + (B[0] - A[0]) * w) * D, by0 + (A[1] + (B[1] - A[1]) * w) * D, u >= 0]); } }
    if (o.length === 2) seg.push(o[0][2] ? [o[0], o[1]] : [o[1], o[0]]); }                     /* every piece runs with the high ground on the same hand */
  const key = (p) => RD(p[0] * 1000) + ',' + RD(p[1] * 1000), from = new Map(seg.map(s => [key(s[0]), s])), into = new Set(seg.map(s => key(s[1]))), left = new Set(seg), lines = [];
  const walk = (s) => { const l = [s[0]]; while (s && left.has(s)) { left.delete(s); l.push(s[1]); s = from.get(key(s[1])); } return l; };
  for (const s of seg) if (!into.has(key(s[0]))) lines.push(walk(s)); for (const s of seg) if (left.has(s)) lines.push(walk(s));
  const out = [];
  for (let l of lines) {
    if (l.length < 6) continue; l = l.map((p, i) => { const a = l.slice(Math.max(0, i - 3), i + 4), m = Math.min(i, l.length - 1 - i, 3), b = l.slice(i - m, i + m + 1); return a.length ? [0, 1].map(k => b.reduce((v, c) => v + c[k], 0) / b.length) : p; });
    if (l[0][0] > l[l.length - 1][0]) l.reverse(); const n = l.map((p, i) => { const a = l[Math.max(0, i - 2)], b = l[Math.min(l.length - 1, i + 2)], d = dist(a, b) || 1; let v = [-(b[1] - a[1]) / d, (b[0] - a[0]) / d]; return even(p[0] + v[0], p[1] + v[1]) > even(p[0] - v[0], p[1] - v[1]) ? v.map(c => -c) : v; });
    const on = l.map((p, i) => n[i][1] > (q.down || -.45) && even(...p) - even(p[0] + n[i][0] * 3, p[1] + n[i][1] * 3) >= (q.steep || 1.1) && !(q.openings || []).some(o => dist(o, p) < o[2]));
    for (let i = 0; i < l.length; i++) { if (!on[i]) continue; let j = i; while (j + 1 < l.length && [1, 2, 3, 4, 5, 6, 7, 8, 9].some(k => on[j + k]) && !(q.openings || []).some(o => dist(o, l[j + 1]) < o[2])) j++; if (dist(l[i], l[j]) > (q.min || 3)) out.push({ line: l.slice(i, j + 1), n: n.slice(i, j + 1), thin: q.thin || (q.openings || []).some(o => o[3]) ? [l[i], l[j]].map((p, z) => ((q.openings || []).find(o => o[3] && dist(o, p) < o[2] + 1.2) || [])[3] || (q.thin ? q.thin[z] : 6)) : undefined }); i = j; }
  }
  if (q.tail) { const e = out[out.length - 1]; e.line = e.line.concat(q.tail); e.n = e.line.map((p, i, l) => { const a = l[Math.max(0, i - 2)], b = l[Math.min(l.length - 1, i + 2)], d = dist(a, b); return [-(b[1] - a[1]) / d, (b[0] - a[0]) / d]; }); }      /* on to the end of the wall that takes over */
  return out;
}
/* the same line as the game lays it: runs, each with its strip and the way it faces, one value per column (or per row, along a side). thin: metres over which each
   end thins out to nothing: long at a free end, short where the other strip carries on round a corner */
function runsOf(e) {
  const R = [], last = e.line.length - 1; for (const [faces, ok] of [['up', v => v[1] >= AWAY], ['right', v => v[0] > 0 && Math.abs(v[1]) <= SIDE], ['left', v => v[0] < 0 && Math.abs(v[1]) <= SIDE]]) { const k = faces === 'up' ? 0 : 1;
    for (let i = 0; i <= last; i++) { if (!ok(e.n[i])) continue; let j = i; const way = Math.sign((e.line[Math.min(last, i + 1)][k] - e.line[i][k]) || 1); while (j < last && ok(e.n[j + 1]) && (e.line[j + 1][k] - e.line[j][k]) * way > 0) j++;
      if (dist(e.line[i], e.line[j]) > .9 && (k === 0 || e.n.slice(i, j + 1).some(v => v[1] < AWAY))) R.push({ faces, strip: (/^Rock/.test(e.kind) ? 'RockLip_' : 'TurfLip_') + (k ? 'Side' : 'Away') + (e.kind || '').replace(/^Rock/, ''), i, j }); i = j; } }
  return R.map(q => { const k = q.faces === 'up' ? 0 : 1, thin = [q.i, q.j].map((a, z) => R.some(o => o !== q && o.i < a - 1 && o.j > a + 1) ? (k ? .7 : R.some(o => o !== q && o.i < a && o.j > a && (z ? a - o.i : o.j - a) >= 4) ? 1.6 : 1.6) : a === 0 && e.thin || a === last && e.thin ? e.thin[a ? 1 : 0] : 6), l = e.line.slice(q.i, q.j + 1), fwd = l[0][k] <= l[l.length - 1][k]; return { faces: q.faces, strip: q.strip, thin: fwd ? thin : thin.reverse(), line: fwd ? l : l.reverse() }; });
}
const NORTH = {
  'north shore, west': { box: [-48, 5, 26, 66], lead: knots([[-40, 5.2], [-24, 5.3], [-20, 5.5]]), openings: [[3.7, 58.8, 1.4]] },
  /* the dune goes on down to the sand below the path: a second, lower edge along it, with a gap where a path goes through to the beach */
  'north shore, west, the dune': { kind: 'Low', lines: [{ line: [[-44, 36], [-43, 37.2], [-42, 38.4], [-41, 39.4], [-40, 40.4], [-39, 41.3], [-38.2, 42]], thin: [4, 1] }, { line: [[-35.8, 44], [-35, 44.7], [-34, 45.5], [-33, 46.3], [-32, 47], [-31, 47.7], [-30, 48.4], [-29, 49.1], [-28, 49.8], [-26, 51.1], [-24, 52.3]], thin: [1, 4] }] },
  'north shore, the knoll': { box: [15, 48, 56, 74], lead: knots([[15, 3.7], [20, 4.7], [24, 5.5]]), openings: [[43.2, 57.4, 2.3]] },
  'north shore, the point': { box: [54, 120, 52, 78], lead: (x) => x > 100 ? knots([[100, 4.6], [103.6, 3.8], [108.6, 3.8], [110, 4.5]])(x) : x > 88 ? 4.6 : x > 84 ? 5.5 - (x - 84) * .225 : 5.5, openings: [[65.5, 61.6, 1.2], [106.3, 60.8, 2, .8]] },     /* the last one is Alder Fall */
  /* the brook goes over a ledge of rock there, away from us. The game has the falling water and no rock: one low rock lip on each side of it */
  'Alder Fall': { kind: 'RockLow', lines: [{ line: [[103.8, 60.5], [104.4, 60.8], [105, 61], [105.75, 61.05]], thin: [.6, 0] }, { line: [[106.85, 61.05], [107.5, 61], [108.2, 60.8], [108.8, 60.4]], thin: [0, .6] }] },
  /* east of the point the ground goes on down below the first lip, to the marsh: a second edge, with a shelf of sedge two metres wide between them */
  'the point, lower edge': { kind: 'Low', line: [[85.2, 72.7], [86, 71.5], [86.4, 70.5], [86.6, 69.5], [86.6, 68.5], [86.8, 67.5], [87.3, 66.5], [88.1, 65.5], [89.7, 64.6], [91.6, 63.6], [93.1, 62.6]], thin: [2, 3] },
  'north shore, east': { box: [120, 157.6, 40, 66], lead: 5.5 },
  "the light's head, back": { box: [168.6, 219, 48, 74], openings: [[217, 59.4, 4]], tail: [[215.9, 62.8], [216.6, 62.3], [217.5, 61.3], [218, 60.6], [218.2, 60.1], [218.1, 59.7], [217.9, 59.1], [217.6, 58.2], [217.3, 57.2], [217, 56.2], [216.85, 55.7]], thin: [4, 1.6], high: 173, lead: knots([[160, 5.5], [168, 7.5], [172, 9], [177, 10.4], [216, 10.4]]) },
  'the hollow under the head': { box: [173, 188, 23.4, 33], lead: 5.5, thin: [6, .8] },                 /* its low end runs in behind the net loft */
  'the cove, far side': { box: [182, 192, -9, 1.6], lead: 5.4, min: 1.5, down: -.85, openings: [[183.9, .3, 1.1]], thin: [.6, .8] },       /* from the slip road round to the south. North of the road the wharf stands on it */
  /* the shingle under it is a ridge two and a half metres up, and drops to the water on its far side */
  'the cove, the shingle': { kind: 'RockLow', line: [[187.7, -2.7], [188.2, -3.2], [189, -3.7], [190, -4], [191, -4.05], [192, -4.1], [193, -4.2], [194, -4.35], [195, -4.5], [196, -4.65], [197, -4.75], [198, -4.8], [199, -4.75], [199.8, -4.6]], thin: [.5, 1.2] },
  /* the brook path stands four metres over the pocket of sand at the brook's mouth */
  'brook mouth, over the sand': { line: [[164.6, -44.8], [164.45, -45.4], [164.6, -46], [165, -46.6], [165.5, -47.1], [165.9, -47.6], [166.2, -48.2]], thin: [0, 2] },
  'brook mouth, the shelf': { kind: 'Low', line: [[168.4, -47.3], [169, -48.1], [169.5, -49], [169.5, -49.9], [169, -50.6]], thin: [2, .6] },
  /* the way up to the lighthouse climbs five metres in sixteen: two low steps, each with a gap where people walk, the first at its north end and the second at its south end */
  'the neck, two steps': { kind: 'Low', lines: [{ line: [[167.2, 41.4], [166.3, 42.6], [165.5, 44.2], [164.7, 45.8], [164.2, 47], [163.9, 48]], thin: [.4, 2.6] }, { line: [[169.9, 47.6], [169.2, 49.2], [168.5, 50.8], [168, 52.4], [167.8, 53.8], [167.9, 54.9], [168.4, 55.8], [169.3, 56.3], [170.6, 56.5], [172, 56.7]], thin: [2.6, 3] }] },
  /* the edge of the 6 m field round the neck: down beside the shore path, round the corner and along under the head, where the ground goes on down below the first lip */
  'the neck, outer edge': { box: [156.6, 175.4, 43.4, 64], lead: 5.5, steep: .5, thin: [1, 1], high: 170.6 },
  'the neck, by the shore path': { kind: 'Low', line: [[161, 42.9], [160.7, 43.6], [160.3, 44.4], [160.1, 45]], thin: [1.6, .4] },
  'the rock at the point': { kind: 'Rock', line: [[77.4, 74.9], [79, 74.9], [80, 74.7], [81.2, 74.3], [82.6, 74.2], [84.2, 74.4], [85.6, 73.9], [86.8, 73]], thin: [2, 2] },
  /* laid by hand: the ground falls away by half a metre at a time where the brook comes out */
  'the marsh, south side': { line: [[-50.4, -20.2], [-50.8, -19.1], [-50.3, -18.1], [-49.2, -17.3], [-48, -16.9], [-46.6, -16.3], [-45, -16], [-43.6, -16.2], [-42.6, -16.7], [-41.6, -17.3], [-40.6, -17.8], [-39.4, -17.9], [-38, -17.6], [-36.6, -17.4], [-35.4, -17.2]], thin: [.6, 4] },
};
/* a path that comes up through such a lip: the foot point is its high end */
const RISES = [
  { at: 'the marsh, south side', form: 'Rise3', skin: 'soil', variant: 0, mirror: false, x: -39.4, y: -19.1, top: 5.5, ground: true },
  { at: 'north shore, west', form: 'Rise3', skin: 'soil', variant: 1, mirror: false, x: -36.7, y: 36.05, top: 5.5, ground: true },
  { at: 'north shore, the point', form: 'Rise3', skin: 'soil', variant: 0, mirror: true, x: 70.45, y: 70.6, top: 6, ground: true },
  { at: 'the cove, far side', form: 'Rise3', skin: 'soil', variant: 1, mirror: true, x: 186.7, y: -6.6, top: 6, ground: true },
  { at: 'north shore, the point', form: 'Rise3', skin: 'soil', variant: 1, mirror: false, x: 111.2, y: 60.9, top: 4.9, ground: true },
  { at: 'the cove, far side', form: 'Slip4', skin: 'soil', variant: 0, mirror: false, x: 185.9, y: -.72, top: 5.4, ground: true },
  { at: 'north shore, the point', form: 'Rise4', skin: 'soil', variant: 2, mirror: false, x: 98.4, y: 57.4, top: 5.6, ground: true },
];
/* over a drop of 7 m and more the lip changes to the one with rock and a wide dark under it. The two run on past each other, each running out under the other */
function deepen(e, q) { if (!q.high) return [e]; const i = e.line.findIndex(p => p[0] >= q.high), cut = (a, b, thin, kind) => ({ line: e.line.slice(a, b), n: e.n.slice(a, b), thin, kind }), t = e.thin || [3.5, 3.5]; return i < 6 ? [e] : [cut(0, i + 5, [t[0], 4]), cut(i - 5, undefined, [6, t[1]], 'High')]; }
const LIPS = Object.fromEntries(Object.entries(NORTH).map(([k, q]) => [k, edges(q).map(e => Object.assign(e, { kind: q.kind })).flatMap(e => deepen(e, q)).flatMap(runsOf)]));
const browOf = (q) => q.brow || ((x) => { for (let y = q.look[0]; y < q.look[1]; y += 1 / 32) if (height(x, y) >= (q.lead || LEAD)) return y; return null; });
const LINES = Object.fromEntries(Object.entries(BANKS).map(([k, q]) => [k, C.bankLine(Object.assign({ x0: q.from, x1: q.to, floor: height }, q, { brow: browOf(q) }))]));
const stopped = (p) => Object.values(BANKS).some(q => (q.stop || []).some(s => p[0] > s[0] && p[0] < s[1] && p[1] > s[2] && p[1] < s[3]));

/* ------------------------------------------------------------------------------- walls that are not there yet
   In the walls' own form: a station every quarter metre of brow, right to left, land on the right hand. brow and toe in plan, drop in metres.
     the light's head     the brow is the island plan's own (Form_NeHead.asset, "its face is still to come"), from its east end to the neck
     the slit             one short piece from the last station of one run to the first of the next */
const WALLS = (() => {
  const src = fs.readFileSync(path.join(D, 'Data/Terrain/StPetersPlan/Form_NeHead.asset'), 'utf8'), P = [...src.slice(src.indexOf('  Brow:'), src.indexOf('  TopInset:')).matchAll(/x: ([-\d.]+), y: ([-\d.]+)/g)].map(m => [+m[1], +m[2]]), TOPZ = +/\n  Top: ([\d.]+)/.exec(src)[1];
  const line = P.slice(0, P.reduce((k, p, i) => p[0] > P[k][0] ? i : k, 0) + 1), L = [0]; for (let i = 1; i < line.length; i++) L.push(L[i - 1] + dist(line[i], line[i - 1])); const on = (s) => { let i = 1; while (i < line.length - 1 && L[i] < s) i++; const u = (s - L[i - 1]) / (L[i] - L[i - 1]); return [0, 1].map(k => line[i - 1][k] + (line[i][k] - line[i - 1][k]) * u); };
  const head = []; for (let s = L[L.length - 1]; s >= 0; s -= .25) { const b = on(s); if (b[0] < 183.2) break; const p = on(Math.max(0, s - 1.5)), q = on(Math.min(L[L.length - 1], s + 1.5)), l = dist(p, q), n = [(q[1] - p[1]) / l, -(q[0] - p[0]) / l]; let o = .8; while (o < 2.4 && height(b[0] + n[0] * o, b[1] + n[1] * o) > 1.5) o += .1; const t = [b[0] + n[0] * o, b[1] + n[1] * o], z = Math.max(-1, height(t[0] + n[0] * .4, t[1] + n[1] * .4)); head.push({ b, t, n, d: TOPZ - z, keep: 1 }); }
  for (let k = 0; k < 3; k++) { const c = head.map(q => [q.d, ...q.t]); head.forEach((q, i) => { const a = c.slice(Math.max(0, i - 4), i + 5), m = [0, 1, 2].map(j => a.reduce((v, r) => v + r[j], 0) / a.length); q.d = m[0]; if (i > 4 && i < head.length - 5) q.t = [m[1], m[2]]; }); }
  const asp = (n) => { const a = Math.atan2(n[1], n[0]) * 180 / Math.PI; return a > -22.5 ? 'E' : a > -67.5 ? 'SE' : a > -112.5 ? 'S' : 'SW'; }; head.forEach(q => { q.name = `Cliff_${asp(q.n)}_steep`; q.skin = 'red'; });
  const a = RUNS.find(r => dist(r[r.length - 1].b, [124.21, -60.78]) < .1), b = RUNS.find(r => dist(r[0].b, [123.97, -61.69]) < .1), A = a && a[a.length - 1], B = b && b[0], mix = (p, q, u) => p.map((v, i) => v + (q[i] - v) * u), slit = A && B ? [0, .25, .5, .75, 1].map(u => ({ b: mix(A.b, B.b, u), t: mix(A.t, B.t, u), d: A.d + (B.d - A.d) * u, keep: 1, name: 'Cliff_E_steep', skin: 'tan' })) : [];
  return { "the light's head": head, 'the slit': slit };
})();
/* join pieces that stand on walls. Where the slit was, two walls meet at a corner: a gully is what the sea makes there */
const STANDS = [{ form: 'Gully9', skin: 'tan', variant: 2, mirror: false, x: 125.4, y: -71.3 }, { form: 'Buttress9', skin: 'red', variant: 1, mirror: false, x: 202.6, y: 37.8 }];
/* ground to paint again, in order: name, half width, line. The Gap Brook leaves its old line for a few metres only, the Heath Brook not at all.
   WATER: where the thread of fresh water runs. In the game that is the still water's; here it is laid flat, for the picture */
const BED = [[[160.2, -46.6], [161.4, -48.1], [161.6, -49]], [[161.6, -50], [161.7, -50.6], [162.3, -51.1], [163.5, -51.4], [164.05, -52.4]], [[164.05, -53.6], [164.1, -54.4], [165, -55], [167, -55.3], [170, -56], [171.6, -57.6]]];
const HEATH = [[16.03, -56.5], [15.6, -57.9], [15.1, -59.25], [14.9, -60.8]], HEATH0 = [[16.5, -55], [16.03, -56.53], [15.6, -57.9], [15.1, -59.25]], HEATH1 = [[13.8, -63.6], [13.75, -64.98], [13.7, -66.2], [13.1, -67.4], [12.5, -68.6], [12.9, -69.8], [13.3, -71], [12.67, -72.38], [12.1, -73.6], [12.4, -74.95], [12.55, -76.25], [12.2, -77.4], [11.62, -78.4], [11.75, -82.45]];
/* the low ground below a lip is never the same lawn as the field above it: a belt of dune grass, or sedge beside a marsh, laid over grass and over nothing else, from .2 to 5 m past the line. And no bog on the edge of the high ground: grass over it, 3.4 m in */
const belt = (at, name, keep = () => true, out = 2.6, half = 2.4, only = 'Grass') => LIPS[at].filter(e => e.faces).flatMap(e => { const s = { up: [1, 1], right: [0, 1], left: [0, -1] }[e.faces], l = [], L = e.line; for (let i = 0; i < L.length; i += 4) { if (Math.min(dist(L[i], L[0]), dist(L[i], L[L.length - 1])) < 1.2) continue; const a = L[Math.max(0, i - 3)], b = L[Math.min(L.length - 1, i + 3)], d = dist(a, b) || 1; let v = [-(b[1] - a[1]) / d, (b[0] - a[0]) / d]; if (v[s[0]] * s[1] < 0) v = v.map(c => -c); const p = [+(L[i][0] + v[0] * out).toFixed(1), +(L[i][1] + v[1] * out).toFixed(1)]; if (keep(...p)) l.push(p); } return l.length > 1 ? [[name, half, l, only]] : []; });
const REPAINT = {
  'below the lips': [...belt('north shore, west', 'Marram'), ...belt('north shore, the knoll', 'Marram'), ...belt('north shore, the point', 'Marram', x => x < 103 || x > 111), ...belt('north shore, the point', 'Sedge', x => x > 102 && x < 112), ...belt('north shore, east', 'Marram'), ...belt('the hollow under the head', 'Marram'), ...belt('the neck, outer edge', 'Marram', x => x > 159.6 && x < 164),
    ...['north shore, the knoll', 'north shore, the point', 'north shore, east'].flatMap(k => ['Marsh', 'Sedge'].flatMap(m => belt(k, 'Grass', undefined, -1.6, 1.8, m)))],
  'brook mouth': [
    ['Sedge', 1.1, [[161.6, -45.4], [162.4, -46.6], [163.8, -47.8]]], ['Grass', 1.2, [[162.6, -47.4], [165, -49.4]]], ['Grass', 1.7, [[161, -50.7], [164.6, -51], [168, -50.7]]], ['Shingle', 1.3, [[165, -53.8], [168.6, -54.2]]],
    ['Path', .5, [[160.6, -43.2], [162, -45.4], [163.3, -46.9], [163.54, -49]]], ['Grass', 1, [[164.6, -47.2], [165.4, -48], [166.2, -48.8]]], ['Marram', .8, [[166, -45.2], [166.6, -46.4], [167.4, -47.4], [168.2, -48.6], [168.6, -49.8]]], ['Path', .5, [[163.54, -50.1], [164.4, -50.8], [166.6, -51], [167.6, -51.9]]], ['Path', .5, [[167.6, -53.6], [167.9, -54.3], [169, -54.6]]],
    ...BED.map((l, i) => ['Mud', [1, .8, 1][i], l]), ...BED.map((l, i) => ['Silt', [.45, .4, .5][i], l])],
  'main beach': [['Grass', 1.55, HEATH.slice(0, 3)], ['Path', .5, [[18, -56.9], [16.9, -56.5]]], ['Path', .5, [[15.1, -56.1], [14.2, -55.8]]], ['Grass', 1.4, [[11.4, -57.8], [11.2, -59.6]]], ['Mud', 1, HEATH], ['Silt', .45, HEATH], ['Path', .6, [[11.9, -56.8], [11.4, -58.2], [11.2, -59.2], [11.2, -60.4]]], ['Path', .6, [[11.2, -61.6], [11.1, -63.4], [10.7, -65]]]],
  'the marsh': [['Shingle', .7, [[-51.3, -17.2], [-51.2, -21]]], ['Mud', 1.15, [[-49.8, -16.3], [-48.4, -15.7], [-46, -15], [-43, -14.9], [-41, -15.3], [-37.6, -15.6], [-34, -15.9]]], ['Grass', 1.75, [[-51.4, -7.6], [-47, -7.5], [-43, -7.4], [-38.4, -7.6]]], ['Grass', 1.7, [[-48.6, -18.7], [-46, -17.7], [-43, -17.5], [-41, -17.9], [-40, -19]]], ['Grass', .7, [[-49.7, -17.8], [-49.7, -18.5]]], ['Grass', .6, [[-42, -16.7], [-41, -17]]], ['Grass', .9, [[-41, -9.7], [-38.6, -9.7], [-37.2, -10], [-36.2, -10.8]]], ['Grass', 1.2, [[-38, -18.8], [-37, -18], [-34.4, -17.8]]], ['Path', .5, [[-42.9, -6], [-42.2, -8.4], [-41.8, -9.8]]], ['Path', .5, [[-41.6, -11], [-41, -12.6], [-40.2, -14.8], [-39.6, -16]]], ['Path', .5, [[-39.4, -18.9], [-38.9, -19.5], [-37.4, -21.4]]]],
  'the north shore': [['Grass', .4, [[77.6, 71.3], [79, 71.1], [80, 70.8], [80.9, 70.3]]], ['Grass', .5, [[71.2, 71.4], [72.8, 71.4]]], ['Grass', .5, [[90.2, 61.3], [91.8, 60.4]]], ['Marram', 1.3, [[88.4, 63.6], [86.6, 65.8], [85.7, 68], [85.5, 70.2], [84.8, 71.8]]], ['Marram', 1.1, [[88.4, 63.6], [90.2, 62.6], [92, 61.7]]], ['Sedge', .5, [[99.4, 60.3], [99.8, 59.9]]], ['Shingle', 1, [[107.6, 63.9], [108.8, 64.6], [110.2, 64.9], [111.4, 64.6]]], ['Sedge', .8, [[108.6, 63], [109.6, 62.6], [110.2, 61.8]]], ['Path', .5, [[107.05, 64.06], [108.4, 64.7], [109.8, 64.9], [111.2, 64.2]]], ['Grass', 1, [[86.4, 61.2], [90, 60.3], [95, 59.4], [98.4, 60]]], ['Path', .5, [[85.4, 61.4], [87.6, 60.2], [91, 58.6], [94.6, 57.4], [97.8, 56.6]]], ['Path', .5, [[96.6, 55.8], [98.4, 57.2]]], ['Path', .5, [[98.4, 62], [99.2, 62.6], [100.4, 63.4]]], ['Path', .5, [[-38.6, 33], [-37.4, 34.1], [-36.7, 35.4]]], ['Marram', 1.1, [[-41.4, 36.8], [-39, 39.4], [-36.6, 41.8], [-33.4, 44.6], [-30.4, 47], [-27, 49.2]]], ['Grass', .4, [[87, 62.75], [88.2, 62.35], [89.4, 61.85], [90.4, 61.2]]], ['Marram', .75, [[-35.9, 38.1], [-34.3, 40.3], [-32.7, 42.4]]], ['Grass', .5, [[-35.6, 37.3], [-34.7, 38.2], [-33.4, 39.6], [-32.2, 40.8]]], ['Path', .5, [[-36.7, 38.8], [-36.2, 40], [-34.6, 41.5], [-32.2, 43.7], [-30, 45.5], [-26.5, 48.5], [-23, 51.5]]], ['Path', .4, [[-35.9, 40.4], [-36.6, 41.8], [-37.2, 43.2], [-37.8, 44.6]]], ['Grass', .7, [[-9, 57.3], [-4, 58.8], [2.4, 60.3]]], ['Path', .5, [[-12, 56.7], [-9.4, 57.8], [-6.8, 59.2], [-3.8, 60.5], [-1, 61.6], [1.4, 61.6], [3.6, 60.9], [5, 61]]]],
  'the shore path under the neck': [['Marram', 1.6, [[156.2, 53.6], [157, 52.8], [157.6, 52]]], ['Marram', .8, [[157, 55.4], [158.4, 54], [159.5, 52.9]]], ['Marram', .9, [[156.6, 52], [156.9, 50.2], [157.4, 48.4], [158.6, 45.4], [159.4, 43.6]]], ['Grass', .5, [[160.3, 47.6], [160.5, 46.2], [161, 44.8]]], ['Grass', .3, [[159.9, 47.2], [160, 46.4], [160.3, 45.6]]], ['Path', .5, [[151.6, 55.2], [155, 51], [156.4, 48.6], [157.1, 46.6], [157.9, 44.8], [159.1, 43.1], [160.3, 41.2], [160.9, 38]]]],
  'the way up to the lighthouse': [['Dirt', .6, [[161.1, 40.3], [161.95, 43], [162.8, 45.8], [163.6, 48.4]]], ['Dirt', .42, [[163.6, 48.2], [164.4, 49.1], [165.6, 48.7], [167, 46.9], [168.2, 45.3]]]],
  'the cove': [['Path', .5, [[186.7, -8.4], [186.7, -6.4]]], ['Path', .5, [[186.7, -3.5], [186.4, -2.4], [186.6, -1.2]]], ['Shingle', .85, [[188.6, 0], [190.4, 0]]], ['Shingle', .8, [[188.9, -5.3], [190, -6], [190.8, -6.7]]], ['Shingle', .7, [[185, -1.7], [185, -2.6], [185.6, -3.4]]]],
  "the light's head": [['Grass', .8, WALLS["the light's head"].filter((c, i, a) => i % 6 === 0 || i === a.length - 1).map((c, i, a) => { const k = i && i < a.length - 1 ? .4 : 1.3; return [+(c.b[0] - c.n[0] * k).toFixed(2), +(c.b[1] - c.n[1] * k).toFixed(2)]; })]],
};
const STORM = [[-27.5, -11], [-33, -12], [-40, -12.8], [-47, -13.8], [-53, -17], [-58, -19.5], [-63.5, -21.5]].flatMap((p, i, a) => i ? [1, 2, 3, 4].map(k => { const q = a[i - 1], w = k < 4 ? (hash2(i, k, 77) - .5) * .9 : 0; return [q[0] + (p[0] - q[0]) * k / 4 + w * .4, q[1] + (p[1] - q[1]) * k / 4 + w]; }) : [p]);
const ALDER = [[107, 53.8], [106.93, 55.3], [106.78, 57.5], [106.62, 58.6], [106.42, 60], [106.28, 61.05], [106.1, 62.6], [105.8, 64.44], [105.5, 66], [105.22, 67.6], [105, 69]];
const WATER = { today: [ALDER, [[154, -36], [155.5, -39], [156.6, -41.2], [158.1, -43.5], [159.9, -46.2], [161.1, -48.1], [163.5, -50.5], [167, -53.5], [170, -55.5]], [...HEATH0, [14.6, -60.6], [14.18, -62.18], ...HEATH1], STORM], new: [ALDER, STORM, [[154, -36], [155.5, -39], [156.6, -41.2], [158.1, -43.5], [159.9, -46.2], [161.4, -48.1], [161.6, -48.6]], [...BED[1].slice(0, 4), [164.05, -52]], BED[2], [...HEATH0, [14.9, -60.4]], [[14.9, -63], [14.7, -64.2], ...HEATH1.slice(1)]] };
const FALLS = Object.values(LINES).flatMap(l => l.runs.filter(r => r.c && r.c.brook && r.on).map(r => [r.x, -r.top / 32, -r.y / 32]));

/* what stands on the island, read when it is first asked for; and what a wall's own face hides, because it stands behind the foot of it */
let THS = null; const TH_ALL = () => THS || (THS = TH.things(SRC));
const inWall = (w, x, y) => w.some((c, i) => { if (!i) return false; const a = w[i - 1], T = (s) => [s.t[0], s.t[1] - s.d * DY], P = [a.b, c.b, T(c), T(a)]; let s = 0; for (let e = 0; e < 4; e++) { const u = P[e], v = P[(e + 1) % 4], z = (v[0] - u[0]) * (y - u[1]) - (v[1] - u[1]) * (x - u[0]); if (Math.abs(z) < 1e-9) continue; if (!s) s = Math.sign(z); else if (Math.sign(z) !== s) return false; } return true; });
const behind = (t, which) => (which === 'new' ? [...RUNS, ...Object.values(WALLS)] : RUNS).some(w => w.length && inWall(w, t.x, t.y));

/* ---------------------------------------------------------------------------------------- the picture */
function place(which, cx, cy, wm, hm, o) {
  o = Object.assign({ hour: 'noon', tide: -.6 }, o); const W = RD(wm * 32), H = RD(hm * 32), x0 = cx - wm / 2, y1 = cy + hm / 2, gx = RD(x0 * 32), gy = RD(-y1 * 32), im = PNG.image(W, H, '#000000'), mat = new Uint8Array(W * H), hour = o.hour, isNew = which === 'new', md = (v, n) => ((v % n) + n) % n;
  const px = (x, y, s, sx, sy, al) => { if (x < 0 || y < 0 || x >= W || y >= H) return; const i = (sy * s.w + sx) * 4, a = s.d[i + 3] / 255 * (al == null ? 1 : al); if (!a) return; const j = (y * W + x) * 4; for (let c = 0; c < 3; c++) im.d[j + c] = s.d[i + c] * a + im.d[j + c] * (1 - a); };
  const G = {}, ground = (n) => G[n] || (G[n] = (() => { const t = L.grade(SC.tileOf(which, n), hour); for (let i = 3; i < t.d.length; i += 4) t.d[i] = 255; return t; })()), sea = L.HOURS[hour].grade.map((g, i) => [70, 112, 126][i] * g), wx = (X) => x0 + (X + .5) / 32, wy = (Y) => y1 - (Y + .5) / 32;
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    if (height(wx(x), wy(y)) < o.tide) { const j = (y * W + x) * 4; for (let c = 0; c < 3; c++) im.d[j + c] = sea[c]; mat[y * W + x] = 255; continue; }
    let k = 0, best = -1; for (let q = 0; q < NAMES.length; q++) { const v = at(wx(x), wy(y), i => SPLAT[q >> 2][i * 4 + (q & 3)]) + (hash2((gx + x) >> 1, (gy + y) >> 1, q) - .5) * 40; if (v > best) { best = v; k = q; } }
    mat[y * W + x] = k; const t = ground(NAMES[k]); px(x, y, t, md(gx + x, t.w), md(gy + y, t.h));
  }
  if (!isNew) softBanks(W, H, x0, y1, gx, px, mat, hour);
  const segD = (p, a, b) => { const v = [b[0] - a[0], b[1] - a[1]], u = clamp(((p[0] - a[0]) * v[0] + (p[1] - a[1]) * v[1]) / (v[0] * v[0] + v[1] * v[1]), 0, 1); return Math.hypot(p[0] - a[0] - v[0] * u, p[1] - a[1] - v[1] * u); }, near = (p, l) => { let d = 1e9; for (let i = 1; i < l.length; i++) d = Math.min(d, segD(p, l[i - 1], l[i])); return d; };
  const span = (l, m) => { const c = (v, n) => clamp(v, 0, n), xs = l.map(p => (p[0] - x0) * 32), ys = l.map(p => (y1 - p[1]) * 32); return [c(FL(Math.min(...xs) - m * 32), W), c(FL(Math.max(...xs) + m * 32), W), c(FL(Math.min(...ys) - m * 32), H), c(FL(Math.max(...ys) + m * 32), H)]; };
  const paint = () => { for (const S of Object.values(REPAINT)) for (const [n, half, l, only] of S) { const [xa, xb, ya, yb] = span(l, half + 1), over = only ? NAMES.indexOf(only) : -1; for (let y = ya; y < yb; y++) for (let x = xa; x < xb; x++) { if (only && mat[y * W + x] !== over) continue; const X = wx(x), Y = wy(y); if (height(X, Y) < o.tide || near([X, Y], l) > half + (hash2((gx + x) >> 1, (gy + y) >> 1, 7) - .5) * .12 + (only ? (globalThis.PxLang.fbmP((X + 400) / 64, (Y + 300) / 64, 30, 30, 8, 2) - .5) * 1.8 : 0)) continue; const t = ground(n); mat[y * W + x] = NAMES.indexOf(n); px(x, y, t, md(gx + x, t.w), md(gy + y, t.h)); } } };
  if (isNew) paint();
  /* the sea stands up the rock, as the game's cliff shader has it: only where there is sea */
  const under = (x, y, k) => { if (x < 0 || y < 0 || x >= W || y >= H || mat[y * W + x] !== 255) return; const j = (y * W + x) * 4; for (let c = 0; c < 3; c++) im.d[j + c] += (sea[c] - im.d[j + c]) * k; };
  const wet = (x, y, k) => { if (x < 0 || y < 0 || x >= W || y >= H) return; const j = (y * W + x) * 4; for (let c = 0; c < 3; c++) im.d[j + c] = sea[c] * k + (k > 1 ? 14 : 0); };
  for (const l of WATER[which]) for (let [xa, xb, y, yb] = span(l, 1); y < yb; y++) for (let x = xa; x < xb; x++) { const X = wx(x), Y = wy(y); if (height(X, Y) >= o.tide && near([X, Y], l) < .24 + (hash2((gx + x) >> 3, (gy + y) >> 2, 9) - .5) * .14) wet(x, y, 1.08); }
  const drown = (e) => e < o.tide ? .82 * clamp(.25 + (o.tide - e) / 2.2, 0, 1) : 0, lips = [], put = (b, x, y, top) => { const S = L.grade({ w: b.w, h: b.h, d: hour === 'night' ? b.unlit : b.albedo }, hour), X = RD(x * 32) - gx - b.pivot[0], Y = RD(-y * 32) - gy - b.pivot[1]; for (let v = 0; v < b.h; v++) for (let u = 0; u < b.w; u++) { px(X + u, Y + v, S, u, v); const k = top == null ? 0 : drown(top - (v - b.top) / C.BANKS.PXM); if (k && S.d[(v * b.w + u) * 4 + 3]) under(X + u, Y + v, k); } };
  for (const run of isNew ? [...RUNS, ...Object.values(WALLS)] : RUNS) if (run.length) lips.push(drawWall(isNew ? run.filter(c => !stopped(c.b)) : run, which, hour, W, H, x0, y1, gx, px, (x, y, e) => { const k = drown(e); if (k) under(x, y, k); }));
  if (isNew) for (const p of STANDS) put(C.join(p.form, { variant: p.variant, mirror: p.mirror, tide: 'awash' }), p.x, p.y);
  lips.forEach(f => f());                              /* the grass hangs over the walls and over what stands on them */
  if (isNew) for (const f of ['left', 'right', 'up']) for (const R of Object.values(LIPS)) for (const e of R) if (e.faces === f) layLip(e, W, H, gx, gy, px, hour);
  const all = [];
  if (isNew) for (const [name, r] of Object.entries(LINES)) {
    /* grass up to the new edge and a third of a metre under it. A brook bed or a path keeps its own ground */
    const X0 = RD(BANKS[name].from * 32), g = ground('Grass'), lead = BANKS[name].lead || LEAD, brow = browOf(BANKS[name]);
    for (const q of r.runs) if (q.on && !q.c) for (let X = X0 + q.i - gx; X < X0 + q.i + q.l - gx; X++) { if (X < 0 || X >= W) continue; const b = brow(wx(X)), yb = q.top - gy; let seen = false; for (let Y = yb + 10; Y > yb - 200; Y--) { const e = height(wx(X), wy(Y)), m = Y >= 0 && Y < H ? mat[Y * W + X] : 0; if (e >= lead + .3) seen = true; if ((seen || b == null || wy(Y) > b + .4) && (e < lead || Y < yb - 6 && ![1, 2, 3, 11].includes(m))) break; if (![6, 7, 10, 19, 20].includes(m)) px(X, Y, g, md(gx + X, g.w), md(gy + Y, g.h)); } }
    for (const p of r.pieces) { const w = height(p.x, p.y) < o.tide ? 'awash' : 'dry'; all.push({ y: p.ground ? 1e4 : p.y, f: () => put(p.join ? C.join(p.form, { variant: p.variant, mirror: p.mirror, tide: w }) : C.bank(p.form, Object.assign({ tide: w }, p)), p.x, p.y, w === 'awash' ? p.top : null) }); }
  }
  if (isNew) for (const c of RISES) all.push({ y: 1e4, f: () => put(C.bank(c.form, c), c.x, c.y) });
  if (o.things !== false) for (const t of TH_ALL()) { if (t.x1 < x0 || t.x0 > x0 + wm || t.y1 < y1 - hm || t.y0 > y1 || behind(t, which)) continue; all.push({ y: t.flat ? 5e3 - t.order : t.y, f: () => { const p = t.pic(); if (!p) return; const s = L.grade(p, hour), X = RD((t.x0 - x0) * 32), Y = RD((y1 - t.y1) * 32); for (let v = 0; v < s.h; v++) for (let u = 0; u < s.w; u++) px(X + u, Y + v, s, u, v); } }); }
  for (const [a, b] of o.who || []) all.push({ y: b, f: () => { const v = L.grade(SC.villager(3), hour), X = RD(a * 32) - gx - 40, Y = RD(-b * 32) - gy - 90; for (let y = 0; y < v.h; y++) for (let x = 0; x < v.w; x++) px(X + x, Y + y, v, x, y); } });
  all.sort((a, b) => b.y - a.y).forEach(a => a.f());
  /* the falls, for the picture only: a thread of the same flat water over the ledges, pale where it breaks on a lit edge */
  if (isNew) for (const [x, ya, yb] of FALLS) for (let Y = RD((y1 - ya) * 32); Y < RD((y1 - yb) * 32); Y++) for (let X = RD((x - x0) * 32) - 9; X < RD((x - x0) * 32) + 9; X++) { if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const e = Math.abs(X + .5 - RD((x - x0) * 32)), j = (Y * W + X) * 4, v = im.d[j]; if (e > 6 + hash2((gy + Y) >> 2, X < (x - x0) * 32 ? 1 : 2, 11) * 3) continue; wet(X, Y, v > 178 ? 1.75 : v < 90 ? .85 : 1.12); }
  /* one that falls away from us shows only where it goes over, the shade under the edge, and the foam at its foot */
  if (isNew) for (const [x, yl, out] of [[106.28, 61.05, 1.15]]) for (let Y = RD((y1 - yl - out - .3) * 32); Y <= RD((y1 - yl) * 32) + 2; Y++) for (let X = RD((x - x0) * 32) - 14; X < RD((x - x0) * 32) + 14; X++) { if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const e = Math.abs(X + .5 - RD((x - x0) * 32)), up = (y1 - Y / 32) - yl, n = hash2((gx + X) >> 1, (gy + Y) >> 1, 13); if (up > out - .1 ? e < 14 - n * 6 && n > .35 : e < 9 + hash2((gy + Y) >> 2, X < (x - x0) * 32 ? 1 : 2, 11) * 3) wet(X, Y, up > out - .1 ? 1.7 : up < .06 ? 1.55 : up < .45 ? .42 : .62); }
  return im;
}
/* the lip of a hidden drop, laid as the game does it: one column of the strip to each column of the screen, turned over; along a side one to each row */
function layLip(e, W, H, gx, gy, px, hour) {
  const s = L.grade((() => { const l = C.lip(e.strip, 'summer'); return { w: l.W, h: l.H, d: l.rgba, line: l.line }; })(), hour), line = C.LIP.FAR[e.strip].line, k = e.faces === 'up' ? 0 : 1, md = (v, n) => ((v % n) + n) % n;
  const U0 = RD(e.line[0][k] * 32), U1 = RD(e.line[e.line.length - 1][k] * 32), left = (u) => Math.min(e.thin[0] ? (u - U0) / 32 / e.thin[0] : 1, e.thin[1] ? (U1 - u) / 32 / e.thin[1] : 1);
  for (let i = 1; i < e.line.length; i++) { const a = e.line[i - 1], b = e.line[i]; for (let u = RD(a[k] * 32); u < RD(b[k] * 32); u++) { const q = clamp(left(u), 0, 1), gone = RD((s.h - line - 5) * (1 - Math.pow(q, .85))), in_ = q >= 1 ? 999 : line * Math.min(1, q * 1.6), f = clamp(((u + .5) / 32 - a[k]) / (b[k] - a[k]), 0, 1), at = RD((a[1 - k] + (b[1 - k] - a[1 - k]) * f) * 32);
    for (let v = 0; v < s.h; v++) { let o = v - line; if (-o > in_ || o > 4 && o <= 4 + gone) continue; if (o > 4) o -= gone; k ? px(at + (e.faces === 'left' ? -o - 1 : o) - gx, -u - 1 - gy, s, md(u, s.w), v) : px(u - gx, -at - o - 1 - gy, s, md(u, s.w), v); } } }
}
/* a wall: columns between the stations, with today's cut and fade at an open end, or whole to its end in the new half */
/* how a wall's stone is laid (CliffJagMath.PlanarInRun): where a run, over 24 m of it, turns more than about 21 degrees from the screen, the stone lies level on the screen's
   own grid; elsewhere it is counted down from the brow */
const facingOf = (c) => { const u = [c.t[0] - c.b[0], c.t[1] - c.b[1]], v = [u[0], u[1] - c.d * DY], q = Math.hypot(...u) * Math.hypot(...v); return q > 1e-6 ? Math.abs(u[0] * v[0] + u[1] * v[1]) / q : 1; };
const acrossOf = (run) => { const s = [0]; for (let i = 1; i < run.length; i++) s.push(s[i - 1] + dist(run[i].b, run[i - 1].b)); const g = run.map(facingOf); return run.map((c, i) => { let a = 0, n = 0; run.forEach((_, j) => { if (Math.abs(s[j] - s[i]) <= 12) { a += g[j]; n++; } }); return a / n < .93; }); };
function drawWall(run, which, hour, W, H, x0, y1, gx, px, sink) {
  const across = acrossOf(run), gy = RD(-y1 * 32);
  const isNew = which === 'new', md = (v, n) => ((v % n) + n) % n, sx = (p) => (p[0] - x0) * 32, sy = (p) => (y1 - p[1]) * 32, toe = (c) => [c.t[0], c.t[1] - c.d * DY];
  for (let i = 1; i < run.length; i++) {
    const a = run[i - 1], b = run[i], ka = isNew ? 1 : a.keep, kb = isNew ? 1 : b.keep, q = [a.b, toe(a), b.b, toe(b)], X = q.map(sx), Y = q.map(sy); if (Math.max(...X) < 0 || Math.min(...X) > W || Math.max(...Y) < 0 || Math.min(...Y) > H) continue;
    const asp = (/_(\w+?)_(?:steep|ramp)/.exec(a.name.replace(/.*Cliff_/, '_')) || [0, 'S'])[1], f = SC.wallOf(which, a.skin || stoneAt(a.t), asp, hour), keep = (ka + kb) / 2, surf = Math.hypot(dist(a.b, a.t), a.d), seen = new Set(), up = Math.max(...[0, 1, 2, 3, 4, 5, 6, 7].map(k => height(a.b[0] + 1.6 * Math.cos(k * Math.PI / 4), a.b[1] + 1.6 * Math.sin(k * Math.PI / 4))));
    const fade = (t, k) => { const s = clamp((.5 - k) / .42, 0, 1); if (s <= 0) return 1; const band = Math.min(3, .4 * k * surf), u = band > 1e-4 ? clamp((k - t) * surf / band, 0, 1) : 0; return 1 - s * (1 - u * u * (3 - 2 * u)); };
    const nu = Math.ceil(Math.max(Math.abs(X[2] - X[0]), Math.abs(X[3] - X[1]), Math.abs(Y[2] - Y[0]))) * 2 + 1, nt = Math.ceil(Math.max(Math.hypot(X[1] - X[0], Y[1] - Y[0]), Math.hypot(X[3] - X[2], Y[3] - Y[2]))) * 2 + 1;
    for (let u = 0; u <= nu; u++) for (let k = 0; k <= nt; k++) { const t = k / nt, p = u / nu, kp = ka + (kb - ka) * p; if (t > kp) break; const x = FL((X[0] + (X[2] - X[0]) * p) * (1 - t) + (X[1] + (X[3] - X[1]) * p) * t), top = Y[0] + (Y[2] - Y[0]) * p, y = FL(top * (1 - t) + (Y[1] + (Y[3] - Y[1]) * p) * t); if (x < 0 || y < 0 || x >= W || y >= H || seen.has(y * W + x)) continue; seen.add(y * W + x); px(x, y, f, md(gx + x, f.w), across[i] ? md(gy + y, f.h) : FL(Math.max(0, y - top)) % f.h, fade(t, kp)); if (fade(t, kp) > .5) sink(x, y, up - a.d * t); }
  }
  return () => { const lip = L.grade(SC.lipOf(which), hour); for (let i = 1; i < run.length; i++) { const xa = sx(run[i - 1].b), xb = sx(run[i].b); for (let x = Math.ceil(Math.min(xa, xb)); x < Math.max(xa, xb); x++) { const p = (x - xa) / (xb - xa || 1), y = RD(sy(run[i - 1].b) + (sy(run[i].b) - sy(run[i - 1].b)) * p) - 10; for (let v = 0; v < lip.h; v++) px(x, y + v, lip, md(gx + x, lip.w), v); } } };
}
/* today's banks: the soft strip down from the traced brow, on turf only, and the bank grass where turf ends down the screen */
function softBanks(W, H, x0, y1, gx, px, mat, hour) {
  const LV = 5.75, seg = [], q = .5, hx = (i) => x0 - 5 + i * q, hy = (j) => y1 + 5 - j * q, wall = (x, y, r) => RUNS.some(c => c.some(s => dist(s.b, [x, y]) < r)), md = (v, n) => ((v % n) + n) % n;
  for (let j = 0; j < H / 32 / q + 20; j++) for (let i = 0; i < W / 32 / q + 20; i++) { const Q = [[hx(i), hy(j)], [hx(i + 1), hy(j)], [hx(i + 1), hy(j + 1)], [hx(i), hy(j + 1)]], c = Q.map(p => height(...p)), o = [];
    for (let e = 0; e < 4; e++) { const u = c[e], v = c[(e + 1) % 4], A = Q[e], B = Q[(e + 1) % 4]; if ((u >= LV) !== (v >= LV)) { const t = (LV - u) / (v - u); o.push([A[0] + (B[0] - A[0]) * t, A[1] + (B[1] - A[1]) * t]); } }
    if (o.length < 2) continue; const m = [(o[0][0] + o[1][0]) / 2, (o[0][1] + o[1][1]) / 2], g = [height(m[0] + .5, m[1]) - height(m[0] - .5, m[1]), height(m[0], m[1] + .5) - height(m[0], m[1] - .5)], l = Math.hypot(...g) || 1, n = [-g[0] / l, -g[1] / l]; if ((height(...m) - height(m[0] + n[0] * 1.5, m[1] + n[1] * 1.5)) / 1.5 < .12 || wall(...m, 1)) continue; seg.push({ a: o[0], b: o[1], n, m }); }
  const S = L.grade(T.tile('Edges/Scarp'), hour), TURF = new Set([0, 7, 18, 19]);
  if (seg.length) for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { if (!TURF.has(mat[y * W + x])) continue; const X = x0 + (x + .5) / 32, Y = y1 - (y + .5) / 32; let bd = 9, bs = null; for (const s of seg) { if (Math.abs(s.m[0] - X) > 4 || Math.abs(s.m[1] - Y) > 4) continue; const ax = s.b[0] - s.a[0], ay = s.b[1] - s.a[1], t = clamp(((X - s.a[0]) * ax + (Y - s.a[1]) * ay) / Math.max(ax * ax + ay * ay, 1e-8), 0, 1), dx = X - s.a[0] - ax * t, dy = Y - s.a[1] - ay * t, d = Math.hypot(dx, dy); if (d < bd) { bd = d; bs = [s, dx, dy]; } }
    if (!bs) continue; const n = bs[0].n, r = bd * (bs[1] * n[0] + bs[2] * n[1] < 0 ? -1 : 1), v = r / 4 + .24; if (v < 0 || v >= 1) continue; const f = clamp(Math.min(r + .96, 3.04 - r) / .25, 0, 1); px(x, y, S, md(FL((X * -n[1] + Y * n[0]) * 32), 256), Math.min(127, FL(v * 128)), f * f * (3 - 2 * f)); }
  /* the grass the game hangs where turf ends at such a brow: TurfLip_Bank where it faces the screen, TurfLip_Edge, turned over, where it faces away */
  for (const up of [false, true]) { const lip = L.grade(T.lip(up ? 'TurfLip_Edge' : 'TurfLip_Bank'), hour), lift = up ? 13 : 14, fy = (Y) => up ? H - 1 - Y : Y, E = Array.from({ length: W }, () => []);
    for (let X = 0; X < W; X++) for (let Y = 0, g = 0; Y < H; Y++) { if (mat[fy(Y) * W + X] === 0) { g++; continue; } if (g > 20) { let ok = 0; for (let k = 0; k < 20 && Y + k < H; k++) if (mat[fy(Y + k) * W + X]) ok++; const a = x0 + X / 32, b = y1 - fy(Y) / 32, s = up ? -1 : 1; if (ok > 15 && height(a, b + 1.5 * s) - height(a, b - 2.5 * s) > .6 && !wall(a, b, 1.5)) E[X].push(Y); } g = 0; }
    const used = E.map(() => new Set()); for (let X = 0; X < W; X++) for (const Y0 of E[X]) { if (used[X].has(Y0)) continue; const run = [[X, Y0]]; let y = Y0, miss = 0; for (let x = X + 1; x < W && miss < 8; x++) { const c = E[x].find(v => Math.abs(v - y) < 14); if (c == null) { miss++; continue; } miss = 0; used[x].add(c); run.push([x, c]); y = c; } if (run.length < 64) continue;
      const V = []; let k = 0; for (let x = X; x <= run[run.length - 1][0]; x++) { while (k + 1 < run.length && run[k + 1][0] <= x) k++; V.push(run[k][1]); } V.forEach((_, i) => { const w = V.slice(Math.max(0, i - 6), i + 7).sort((a, b) => a - b), Y = w[w.length >> 1]; for (let v = 0; v < lip.h; v++) px(X + i, fy(Y - lift + v), lip, md(gx + X + i, lip.w), v); }); } }
}

const VIEWS = {
  'main beach, west end': [5, -63, 24, 17, { who: [[8.4, -67.6]] }],
  'main beach, east end': [65, -72, 24, 17, { who: [[56.5, -78.5]] }],
  'brook mouth': [163, -49, 24, 17, { who: [[165.8, -56.4]] }],
  'west point': [-46, -17, 24, 17, { who: [[-44.8, -12], [-43.5, -18.6], [-52, -14.6]] }],
  "the light's head, seen from the beach below it": [189, 38, 24, 17, { who: [[193.5, 32.6]] }],
  'where two walls meet, x 124': [124, -66, 24, 17, {}],
  'north shore, by the west beach': [-31, 41, 24, 17, { who: [[-34.6, 36.6], [-28.4, 47.6]] }],
  'the cove, its far side': [188, 0, 24, 17, { who: [[183.6, -5.6], [190.4, -5.2]] }],
  'the neck, the way up to the lighthouse': [167, 50, 24, 17, { who: [[164.6, 52.6], [172, 50.6]] }],
  'north shore, where the brook falls': [105, 60, 24, 17, { who: [[111.2, 59.6], [101.4, 63.6]] }],
};
/* the lips: one line each, with the strip the game lays along it. foot: where the drawn bank ends, the way it faces. It runs out at an end as the strip does. The ground past it goes on down, but gently, and is walked on */
let LL = null; const lipList = () => LL || (LL = Object.entries(LIPS).flatMap(([k, R]) => R.map(e => { const m = (v) => +v.toFixed(3), l = e.line, s = [0]; for (let i = 1; i < l.length; i++) s.push(s[i - 1] + dist(l[i - 1], l[i])); const end = s[s.length - 1], n = { up: [0, 1], right: [1, 0], left: [-1, 0] }[e.faces], deep = C.LIP.FAR[e.strip].deep, at = l.map((p, i) => i).filter(i => i % 2 === 0 || i === l.length - 1);
    return { at: k, strip: e.strip, faces: e.faces, thin: e.thin, line: at.map(i => l[i].map(m)), foot: at.map(i => { const d = deep * Math.min(1, e.thin[0] ? s[i] / e.thin[0] : 1, e.thin[1] ? (end - s[i]) / e.thin[1] : 1); return [m(l[i][0] + n[0] * d), m(l[i][1] + n[1] * d)]; }) }; })));
/* the list the game can place from: metres, y up the screen; brow is where grass must reach, foot where the drop ends, and nobody walks between them except on a ground piece */
function list() {
  const m = (v) => +v.toFixed(3), out = { schema: 'hidden-harbours/coast-11-banks@1', region: 'StPeters', note: 'Made by places11.js. Metres, y up the screen. x, y is the foot point, top the height of the grass on top. lips: the brow of every drop that faces away, one line each: the strip to lay, the way it faces, over how many metres each end thins out, and foot, where the slope under it ends; nobody walks between the two but by a piece of rises, whose foot point is its high end. ground: lies under people. join: a piece of joins/, the rest are banks/. walls: new walls in the walls\' own form, a station every quarter metre, right to left: brow x, y, toe x, y in plan, drop. stands: join pieces on walls. repaint: ground, half width, line, in order; a fourth word names the one ground it may be laid over. pathsMoved: the stretches of the island plan\'s paths that repaint takes off their line: name, from, to. brooksMoved: a brook leaves its own line at from and runs on along line; its still water is made again. inTheWay: what stands today where a new face or a lip is drawn. plantsInTheWay: the same for the plants set by hand, by id, and on stairs and new paths too.', stretches: {} };
  for (const [k, r] of Object.entries(LINES)) out.stretches[k] = { wallStops: (BANKS[k].stop || []).map(s => { const run = RUNS.find(c => c.some(q => q.b[0] > s[0] && q.b[0] < s[1] && q.b[1] > s[2] && q.b[1] < s[3])); if (!run) return null; const i = run.map((q, j) => j).filter(j => !stopped(run[j].b)), e = stopped(run[0].b) && dist(run[0].b, run[i[0]].b) < 12 && s[0] < run[0].b[0] && s[1] > run[0].b[0] ? run[i[0]].b : run[i[i.length - 1]].b; return e.map(m); }).filter(Boolean), brow: r.brow.map(p => p.map(m)), foot: r.foot.map(p => p.map(m)), pieces: r.pieces.map(p => Object.assign({ form: p.form, skin: p.skin, variant: 'ABCD'[p.variant], mirror: p.mirror, x: m(p.x), y: m(p.y) }, p.top != null ? { top: +p.top.toFixed(2) } : {}, p.ground ? { ground: true } : {}, p.join ? { join: true } : {})) };
  out.lips = lipList();
  out.rises = RISES.map(p => ({ at: p.at, form: p.form, skin: p.skin, variant: 'ABCD'[p.variant], mirror: p.mirror, x: p.x, y: p.y, top: p.top, ground: true }));
  const q = (v) => +v.toFixed(2); out.walls = Object.fromEntries(Object.entries(WALLS).map(([k, w]) => [k, { skin: w[0].skin, stations: w.map(c => [...c.b, ...c.t, c.d].map(q)) }]));
  out.stands = STANDS.map(s => ({ form: s.form, skin: s.skin, variant: 'ABCD'[s.variant], mirror: s.mirror, x: s.x, y: s.y, on: 'wall' })); out.repaint = REPAINT; out.pathsMoved = moved().map(({ n, a, b }) => [n, ...[a, b].map(p => [+p[0].toFixed(1), +p[1].toFixed(1)])]); out.brooksMoved = BROOKS; out.inTheWay = inTheWay(out.lips); out.plantsInTheWay = plants(out.lips); return out;
}
/* the island plan's own paths, and what the repaint does to them. road: a point lies on path or dirt, on a stair, or where a path crosses a brook's bed.
   Worked out, not typed in: walk each path as it is painted today, and wherever it is not road any more, that stretch has moved. joined: its two ends still meet by some other way */
const PLAN = path.join(D, 'Data/Terrain/StPetersPlan'), CODE = { SlipRoad: [[143.16, 2.81], [190, 0]] };      /* a road whose line the game makes in code, not in its file */
let PP = null; const planPaths = () => PP || (PP = Object.fromEntries(fs.readdirSync(PLAN).filter(n => /^Path_.*\.asset$/.test(n)).map(f => { const k = f.slice(5, -6), l = [...fs.readFileSync(path.join(PLAN, f), 'utf8').matchAll(/x: ([-\d.]+), y: ([-\d.]+)/g)].map(m => [+m[1], +m[2]]); return [k, l.length > 1 ? l : CODE[k] || l]; })));
const segTo = (p, a, b) => { const v = [b[0] - a[0], b[1] - a[1]], u = clamp(((p[0] - a[0]) * v[0] + (p[1] - a[1]) * v[1]) / (v[0] * v[0] + v[1] * v[1]), 0, 1); return Math.hypot(p[0] - a[0] - v[0] * u, p[1] - a[1] - v[1] * u); }, lineTo = (p, l) => { let d = 1e9; for (let i = 1; i < l.length; i++) d = Math.min(d, segTo(p, l[i - 1], l[i])); return d; };
const groundAt = (which, x, y) => { let k = 0, best = -1; for (let q = 0; q < NAMES.length; q++) { const v = at(x, y, i => SPLAT[q >> 2][i * 4 + (q & 3)]); if (v > best) { best = v; k = q; } } let g = NAMES[k]; if (which === 'new') for (const S of Object.values(REPAINT)) for (const [n, half, l, only] of S) if ((!only || only === g) && lineTo([x, y], l) <= half) g = n; return g; };
const onSteps = (x, y) => Object.values(LINES).some(L => L.pieces.some(p => p.form.startsWith('Steps') && Math.abs(p.x - x) < 1 && y > p.y - .3 && y < p.y + C.BANKS.FORMS[p.form].px / 32 + .3));
const shutBy = (x, y) => lipList().some(e => onLip(e, x, y)) && !onStair(x, y), road = (which, x, y) => { const g = groundAt(which, x, y); if (which === 'new' && shutBy(x, y)) return false; return g === 'Path' || g === 'Dirt' || which === 'new' && (g === 'Mud' || g === 'Silt' || onStair(x, y) || onSteps(x, y)); };
let MV = null; const moved = (again) => { if (MV && !again) return MV; MV = []; for (const [n, P] of Object.entries(planPaths())) { const S = []; for (let i = 1, s = 0; i < P.length; i++) { const l = dist(P[i], P[i - 1]); for (let k = 0, m = Math.ceil(l / .1); k < m; k++) S.push([P[i - 1][0] + (P[i][0] - P[i - 1][0]) * k / m, P[i - 1][1] + (P[i][1] - P[i - 1][1]) * k / m, s + l * k / m]); s += l; }
    if (!Object.values(REPAINT).some(v => v.some(q => q[2].some(a => lineTo(a, P) < 4)))) continue; const off = S.map(q => road('today', q[0], q[1]) && !road('new', q[0], q[1]) || shutBy(q[0], q[1])); for (let i = 0; i < S.length; i++) { if (!off[i]) continue; let j = i; for (let k = i; k < S.length && k - j < 12; k++) if (off[k]) j = k; if (S[j][2] - S[i][2] > .6) MV.push({ n, a: S[Math.max(0, i - 1)], b: S[Math.min(S.length - 1, j + 1)] }); i = j; } } MV = MV.reduce((r, m) => { const l = r[r.length - 1]; if (l && l.n === m.n && m.a[2] - l.b[2] < 2) l.b = m.b; else r.push(Object.assign({}, m)); return r; }, []); return MV; };
function joined({ a, b }) { const Q = .2, seen = new Set(), q = [[RD(a[0] / Q), RD(a[1] / Q)]], ok = (i, j) => [[0, 0], [.3, 0], [-.3, 0], [0, .3], [0, -.3]].some(o => road('new', i * Q + o[0], j * Q + o[1])), x0 = Math.min(a[0], b[0]) - 14, x1 = Math.max(a[0], b[0]) + 14, y0 = Math.min(a[1], b[1]) - 14, y1 = Math.max(a[1], b[1]) + 14;
  while (q.length) { const [i, j] = q.shift(); if (Math.hypot(i * Q - b[0], j * Q - b[1]) < .8) return true; for (const [u, v] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const k = (i + u) + ',' + (j + v), x = (i + u) * Q, y = (j + v) * Q; if (seen.has(k) || x < x0 || x > x1 || y < y0 || y > y1) continue; seen.add(k); if (ok(i + u, j + v)) q.push([i + u, j + v]); } } return false; }
/* the two brooks whose beds move: from a point of its own line on, these points instead. Their still water has to be made again with them. The Heath Brook only straightens to come down in the middle of its ledge */
const BROOKS = [{ name: 'GapBrook', from: [161.1, -48.1], line: [...BED[0].slice(1), ...BED[1], ...BED[2]] }, { name: 'HeathBrook', from: [15.1, -59.25], line: [[14.9, -60.4], [14.9, -63], [14.7, -64.2], ...HEATH1.slice(1)] }];
const OWN = (n) => { const t = fs.readFileSync(path.join(PLAN, `Stream_${n}.asset`), 'utf8'); return [...t.slice(t.indexOf('  Points:'), t.indexOf('  BedZ:')).matchAll(/x: ([-\d.]+), y: ([-\d.]+)/g)].map(m => [+m[1], +m[2]]); };
/* what stands in the scene today where a new face will be drawn over it: scene objects, rock pools and, by their ids, the plants that were set by hand */
const onLip = (e, x, y) => e.line.some((p, i) => { if (!i) return false; const P = [e.line[i - 1], p, e.foot[i], e.foot[i - 1]]; let s = false; for (let a = 0, b = 3; a < 4; b = a++) if ((P[a][1] > y) !== (P[b][1] > y) && x < (P[b][0] - P[a][0]) * (y - P[a][1]) / (P[b][1] - P[a][1]) + P[a][0]) s = !s; return s; });
const onStair = (x, y, R = RISES) => R.some(r => Math.abs(r.x - x) < (r.form.startsWith('Slip') ? 2 : .8) && y > r.y - .1 && y < r.y + C.BANKS.FORMS[r.form].px / 32);
function inTheWay(lips) {
  const res = {}, all = TH_ALL().map(t => ({ n: t.name, x: t.x, y: t.y, at: TH.onGround(t) })), dir = path.join(D, 'Data/Terrain/StPetersPlan'); for (const f of fs.readdirSync(dir)) if (/^Pool_.*\.asset$/.test(f)) { const m = /\n  Centre: \{x: ([-\d.]+), y: ([-\d.]+)/.exec(fs.readFileSync(path.join(dir, f), 'utf8')); if (m) all.push({ n: 'rock pool/' + f.slice(0, -6), x: +m[1], y: +m[2], at: [[+m[1], +m[2]]] }); }
  const add = (k, hit) => { const v = all.filter(t => t.at.some(p => hit(...p))).map(t => [t.n, +t.x.toFixed(1), +t.y.toFixed(1)]).sort((a, b) => a[1] - b[1]); if (v.length) res[k] = v; };
  for (const [k, r] of Object.entries(LINES)) add(k, (x, y) => { const n = RD((x - BANKS[k].from) * 32), g = r.runs.find(v => v.on && !v.c && n >= v.i && n < v.i + v.l); return g && -y * 32 > g.top + 6 && -y * 32 < g.y - 2; });
  for (const [k, w] of Object.entries(WALLS)) add(k, (x, y) => inWall(w, x, y));
  for (const c of RISES) add((c.form.startsWith('Slip') ? 'on the slip, ' : 'on the stair, ') + c.at, (x, y) => onStair(x, y, [c]));
  /* and on a lip: between the line and the foot, where nobody can walk any more */
  for (const k of new Set(lips.map(e => e.at))) add('lip, ' + k, (x, y) => lips.some(e => e.at === k && onLip(e, x, y)) && !onStair(x, y));
  return res;
}
function plants(lips) {
  const res = {}, put = (k, id) => (res[k] = res[k] || []).push(id), P = [...fs.readFileSync(path.join(D, 'Data/Plants5/StPetersPlantField.asset'), 'utf8').matchAll(/- Id: (plant\.\S+)\n    At: \{x: ([-\d.]+), y: ([-\d.]+)\}/g)].map(m => [m[1], +m[2], +m[3]]);
  const onBank = (k, x, y) => { const r = LINES[k], n = RD((x - BANKS[k].from) * 32), g = r.runs.find(v => v.on && n >= v.i && n < v.i + v.l); return g && -y * 32 > g.top + 2 && -y * 32 < g.y; }, paths = Object.values(REPAINT).flat().filter(s => s[0] === 'Path' || s[0] === 'Dirt');
  const J = [...STANDS, ...Object.values(LINES).flatMap(l => l.pieces.filter(p => p.join))].map(p => ({ p, b: C.join(p.form, { skin: p.skin, variant: p.variant, mirror: p.mirror }) })).map(j => { const a = j.b.albedo; return Object.assign(j, { d: Uint8Array.from({ length: j.b.w * j.b.h }, (_, i) => a[i * 4 + 3]) }); }), under = (x, y) => J.some(({ p, b, d }) => { const X = RD(b.pivot[0] + (x - p.x) * 32), Y = RD(b.pivot[1] - (y - p.y) * 32); return X >= 0 && Y >= 0 && X < b.w && Y < b.h && d[Y * b.w + X] > 0; });
  for (const [id, x, y] of P) { const b = Object.keys(LINES).find(k => onBank(k, x, y)), w = !b && Object.keys(WALLS).find(k => inWall(WALLS[k], x, y)), s = !b && !w && RISES.find(r => onStair(x, y, [r])), e = !b && !w && !s && lips.find(l => onLip(l, x, y)); if (b || w) put(b || w, id); else if (s) put('stair, ' + s.at, id); else if (e) put('lip, ' + e.at, id); else if (under(x, y)) put('under a buttress, a gully or a rockfall', id); else if (BROOKS.some(b => lineTo([x, y], b.line) < .6 && lineTo([x, y], OWN(b.name)) >= .6)) put('in a brook\'s new line', id); else if (paths.some(l => lineTo([x, y], l[2]) < l[1]) && !['Path', 'Dirt'].includes(groundAt('today', x, y))) put('new paths', id); }
  return res;
}
module.exports = { height, stoneAt, RUNS, WALLS, STANDS, REPAINT, BANKS, LINES, NORTH, LIPS, RISES, moved, joined, inWall, planPaths, groundAt, BROOKS, VIEWS, place, list, onLip, onStair };
const { Worker, isMainThread, parentPort, workerData } = require('worker_threads');
if (!isMainThread && workerData && workerData.places11) { const { jobs } = workerData; parentPort.on('message', i => { if (i < 0) return process.exit(0); const m = place(...jobs[i]); parentPort.postMessage([i, m.w, m.h, m.d]); }); }
/* every picture in its own thread, as many at once as there are processors */
function places(jobs) { return new Promise((ok, no) => { const res = []; let at = 0, left = jobs.length; for (let k = 0; k < Math.min(jobs.length, Math.max(1, require('os').cpus().length)); k++) { const w = new Worker(__filename, { workerData: { places11: true, jobs } }), next = () => w.postMessage(at < jobs.length ? at++ : -1); w.on('error', no); w.on('message', ([i, W, H, d]) => { res[i] = { w: W, h: H, d }; next(); if (!--left) ok(res); }); next(); } }); }
if (isMainThread && require.main === module) {
  const l = list(), row = (o) => JSON.stringify(o), n = Object.values(l.stretches).reduce((v, s) => v + s.pieces.length, 0);
  if (process.argv.includes('--list')) { console.log(row(l)); process.exit(0); }
  fs.writeFileSync(path.join(__dirname, 'StPetersBanks.json'), `{\n "schema": ${row(l.schema)},\n "region": ${row(l.region)},\n "note": ${row(l.note)},\n "stretches": {\n` + Object.entries(l.stretches).map(([k, s]) => `  ${row(k)}: {\n   "wallStops": ${row(s.wallStops)},\n   "brow": ${row(s.brow)},\n   "foot": ${row(s.foot)},\n   "pieces": [\n${s.pieces.map(p => '    ' + row(p)).join(',\n')}\n   ]\n  }`).join(',\n') + '\n },\n "lips": [\n' + l.lips.map(e => '  ' + row(e)).join(',\n') + '\n ],\n "rises": [\n' + l.rises.map(e => '  ' + row(e)).join(',\n') + '\n ],\n "walls": {\n' + Object.entries(l.walls).map(([k, w]) => `  ${row(k)}: { "skin": ${row(w.skin)}, "stations": ${row(w.stations)} }`).join(',\n') + `\n },\n "stands": ${row(l.stands)},\n "repaint": {\n` + Object.entries(l.repaint).map(([k, v]) => `  ${row(k)}: [\n${v.map(s => '   ' + row(s)).join(',\n')}\n  ]`).join(',\n') + `\n },\n "pathsMoved": ${row(l.pathsMoved)},\n "brooksMoved": ${row(l.brooksMoved)},\n` + ['inTheWay', 'plantsInTheWay'].map(q => ` "${q}": {\n` + Object.entries(l[q]).map(([k, v]) => `  ${row(k)}: ${row(v)}`).join(',\n') + '\n }').join(',\n') + '\n}\n');
  const V = Object.entries(VIEWS), w = V[0][1][2] * 32, h = V[0][1][3] * 32, S = PNG.image(w * 2 + 12, V.length * (h + 26), '#23272b');
  /* three places big, today above new */
  const BIG = [['north-shore', 'the north shore, the point', [82, 63.5, 44, 27, { who: [[76.5, 70.4], [74.6, 76.6], [98.4, 60.4], [92, 57.9]] }]], ['light-head', "the light's head, 11 m", [196, 51, 52, 40, { who: [[193.5, 32.6], [211, 57], [200, 69.4]] }]], ['west-point', 'the west point and the marsh', [-45, -14, 34, 27, { who: [[-44.8, -12], [-43.5, -18.6], [-38.6, -6.6], [-52, -14.6]] }]]].map(b => [...b, PNG.image(b[2][2] * 32, (b[2][3] * 32 + 26) * 2, '#23272b')]);
  const Q = ['today', 'new'], keys = V.flatMap(([k, v], r) => Q.map((q, c) => [q, v, c * (w + 12), r * (h + 26), k, S])).concat(BIG.flatMap(([, k, v, to]) => Q.map((q, r) => [q, v, 0, r * (v[3] * 32 + 26), k, to])));
  places(keys.map(([q, v]) => [q, ...v])).then(ims => { keys.forEach(([q, , x, y, k, to], i) => { PNG.text(to, `${q} - ${k}`, x + 4, y + 7); PNG.blit(to, ims[i], x, y + 24); }); for (const [f, , , to] of BIG) PNG.write(path.join(__dirname, `review/${f}.png`), to); PNG.write(path.join(__dirname, 'review/low-to-high.png'), S); console.log(n + ' pieces, ' + l.lips.length + ' lips; low-to-high.png ' + S.w + 'x' + S.h); });
}

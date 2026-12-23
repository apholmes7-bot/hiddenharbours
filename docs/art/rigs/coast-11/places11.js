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
const PNG = require('./png11.js'), C = require('./coastRig11.js'), T = require('./today11.js'), L = require('./light11.js'), SC = require('./scene11.js');
C.LUT = T.LUT;
const { hash2, clamp } = globalThis.PxLang, FL = Math.floor, RD = Math.round, D = path.join(__dirname, '../../../../Assets/_Project'), DY = .766, LEAD = 5.35;
const NAMES = 'Grass Marram Sand Shingle Ripple Shelf Silt Dirt Marsh Sedge Foreshore Talus Ledge Rockweed Musselbed Oysterreef Eelgrass Irishmoss Lawn Mud Path'.split(' ');

/* ------------------------------------------------------------------------------------------- the island */
const NW = 1520, NH = 1040, HM = (() => { const i = PNG.read(path.join(D, 'Data/Terrain/StPetersSeabed_HeightTex.png')), h = new Float32Array(NW * NH); for (let k = 0; k < h.length; k++) h[k] = (i.d[k * 4] * 256 + i.d[k * 4 + 1]) / 65535 * 25 - 13; return h; })();
const SPLAT = [...'ABCDEF'].map(k => PNG.read(path.join(D, `Data/Terrain/StPetersSplat${k}.png`)).d);
const at = (x, y, f) => { const c = (x + 380) * 2 - .5, r = (260 - y) * 2 - .5, c0 = FL(c), r0 = FL(r), fx = c - c0, fy = r - r0, g = (i, j) => f(clamp(j, 0, NH - 1) * NW + clamp(i, 0, NW - 1)); return (g(c0, r0) * (1 - fx) + g(c0 + 1, r0) * fx) * (1 - fy) + (g(c0, r0 + 1) * (1 - fx) + g(c0 + 1, r0 + 1) * fx) * fy; };
const height = (x, y) => at(x, y, i => HM[i]);
const dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1]);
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
const BANKS = {
  'main beach': { from: -5.2, to: 69.6, look: [-85, -40], skin: (x) => x < 5 ? 'red' : x < 61 ? 'soil' : 'tan', cuts: [{ x: 11.2, half: .97 }, { x: 14.9, half: .97, brook: true, front: true }], joinLeft: 9.5, joinRight: 10.4, stop: [[-4.7, 4, -70, -45], [60, 69.3, -90, -60]] },
  /* the brook comes down in two falls on its own line, with a shelf between them at 2.9 m: one tall ledge cannot follow a brook that drifts 6 m sideways as it drops */
  'brook mouth, west side': { from: 153.4, to: 160.6, lead: 4.7, look: [-60, -40], skin: () => 'red', joinLeft: 6.5, openRight: true, stop: [[152.8, 163, -60, -45]] },
  'brook mouth, upper fall': { from: 160.3, to: 165.2, lead: 4.2, look: [-60, -40], brow: () => -48.4, high: 4.95, floor: () => 2.9, skin: () => 'red', cuts: [{ x: 161.6, half: .97, brook: true }, { x: 164.1, half: .97 }], openRight: true },
  'brook mouth, lower fall': { from: 160.3, to: 168.57, lead: 2.2, look: [-60, -40], brow: (x) => x < 164.6 ? -51.4 : -51.1, high: 2.9, skin: () => 'red', cuts: [{ x: 163.7, half: .97, brook: true }, { x: 167.6, half: .97 }], openRight: true, least: 1, gentle: 0 },
  'brook mouth, east side': { from: 165, to: 168.6, look: [-60, -30], skin: () => 'tan', openLeft: true, joinRight: 7, stop: [[163, 168.2, -60, -39]] },
  'west point': { from: -50.2, to: -42.9, look: [-32, -14], lengths: [68, 40, 46, 80], skin: () => 'red', openLeft: true, joinRight: 8.8, blend: 3, stop: [[-50, -42.75, -24.4, -10]] },
  'north-east cove': { from: 186.4, to: 191.8, look: [0, 14], skin: () => 'red', openLeft: true, openRight: true },
};
BANKS["the light's head, neck"] = (() => { const top = (x) => { const k = [[166, 6.6], [168, 7.2], [172, 8.8], [176, 10.6], [179, 11], [999, 11]]; let i = 1; while (k[i][0] < x) i++; const [a, b] = [k[i - 1], k[i]]; return a[1] + (b[1] - a[1]) * clamp((x - a[0]) / (b[0] - a[0]), 0, 1); }; /* the steep part only: it starts at nothing where the neck is a ramp and grows to the head's own height */
  const drop = (x) => { const k = [[168, 1.4], [170, 2.2], [172, 3.9], [174, 5.2], [176, 6.7], [180, 7.5], [184, 8]]; let i = 1; while (i < k.length - 1 && k[i][0] < x) i++; const [a, b] = [k[i - 1], k[i]]; return a[1] + (b[1] - a[1]) * clamp((x - a[0]) / (b[0] - a[0]), 0, 1); };
  return { from: 168.6, to: 183.6, look: [30, 46], drop, lengths: [58, 52, 60, 56, 66, 88, 100], brow: (x) => { for (let y = 36.5; y < 46; y += 1 / 32) if (height(x, y) >= top(x) - .8) return y; return null; }, high: top, lead: 5.6, skin: (x) => x < 175 ? 'soil' : 'red', joinRight: 10, blend: 4 }; })();
/* the valley the Storm Brook runs out through is 3 m deep, between two fields at 6 m. Its north side faces the screen and is a bank like the others; its south side faces away */
const knots = (k) => (x) => { let i = 1; while (i < k.length - 1 && k[i][0] < x) i++; const [a, b] = [k[i - 1], k[i]]; return a[1] + (b[1] - a[1]) * clamp((x - a[0]) / (b[0] - a[0]), 0, 1); };
BANKS['the marsh, north side'] = (() => { const top = (x) => Math.min(6, height(x, -5)); return { from: -57.4, to: -38.2, look: [-14, -4], brow: (x) => { for (let y = -14; y < -4; y += 1 / 32) if (height(x, y) >= top(x) - .65) return y; return null; }, high: top, lead: 5, drop: knots([[-57, 1.7], [-54, 2.3], [-51, 3], [-46, 3], [-42, 2.5], [-38, 1.7]]), skin: () => 'soil', cuts: [{ x: -42.2, half: .97 }], gentle: 0, openLeft: true, openRight: true }; })();
/* the last edge of the high ground on its far side: from the top of the screen down to the first row that is up, evened out over a metre and a half */
const farEdge = (y1, y0, lead, end) => { const one = (x) => { x = Math.min(x, end); for (let y = y1; y > y0; y -= 1 / 16) if (height(x, y) >= lead) return y; return y0; }; return (x) => [-.75, -.4, 0, .4, .75].reduce((s, d) => s + one(x + d), 0) / 5; };
const EDGES = {
  'the marsh, south side': { x0: -50.4, x1: -34.6, edge: knots([[-50.4, -17.5], [-48.6, -16.8], [-46, -16], [-43, -15.9], [-41, -16.3], [-38, -16.6], [-36, -16.9], [-34, -16.5]]), drop: knots([[-50, 2.6], [-46, 3.3], [-41, 3], [-37, 2], [-34, 1.3]]), rises: [{ x: -39.4, half: .85, y: -19.6, form: 'Rise3' }], openLeft: true },
  "the light's head, back": { x0: 172.4, x1: 217.4, edge: farEdge(74, 45, 10.4, 216.9), drop: knots([[171, 2.4], [174, 4], [178, 6]]), high: knots([[171, 9], [176, 11]]), openRight: true },
};
const browOf = (q) => q.brow || ((x) => { for (let y = q.look[0]; y < q.look[1]; y += 1 / 32) if (height(x, y) >= (q.lead || LEAD)) return y; return null; });
const LINES = Object.fromEntries(Object.entries(BANKS).map(([k, q]) => [k, C.bankLine(Object.assign({ x0: q.from, x1: q.to, floor: height }, q, { brow: browOf(q) }))]));
const BACKS = Object.fromEntries(Object.entries(EDGES).map(([k, q]) => [k, C.edgeLine(q)]));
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
const STANDS = [{ form: 'Gully9', skin: 'tan', variant: 2, mirror: false, x: 125.4, y: -71.3 }];
/* ground to paint again, in order: name, half width, line. The Gap Brook leaves its old line for a few metres only, the Heath Brook not at all.
   WATER: where the thread of fresh water runs. In the game that is the still water's; here it is laid flat, for the picture */
const BED = [[[160.2, -46.6], [161.4, -48.1], [161.6, -49]], [[161.6, -50], [161.7, -50.5], [162.3, -50.8], [163.4, -50.9], [163.7, -51.8]], [[163.7, -53.3], [163.8, -54.2], [164.8, -54.8], [167, -55.1], [170, -56], [171.6, -57.6]]];
const HEATH = [[16.03, -56.5], [15.6, -57.9], [15.1, -59.25], [14.9, -60.8]], HEATH0 = [[16.5, -55], [16.03, -56.53], [15.6, -57.9], [15.1, -59.25]], HEATH1 = [[13.8, -63.6], [13.75, -64.98], [13.7, -66.2], [13.1, -67.4], [12.5, -68.6], [12.9, -69.8], [13.3, -71], [12.67, -72.38], [12.1, -73.6], [12.4, -74.95], [12.55, -76.25], [12.2, -77.4], [11.62, -78.4], [11.75, -82.45]];
const REPAINT = {
  'brook mouth': [
    ['Sedge', 1.1, [[161.6, -45.4], [162.4, -46.6], [163.8, -47.8]]], ['Grass', 1.2, [[162.6, -47.4], [165, -49.4]]], ['Grass', 1.4, [[161, -50.4], [164.6, -50.7], [168, -50.4]]], ['Shingle', 1.3, [[165, -53.8], [168.6, -54.2]]],
    ['Path', .5, [[160.6, -43.2], [162.3, -45.4], [163.9, -46.9], [164.1, -49]]], ['Path', .5, [[164.1, -50.1], [165, -50.5], [167, -50.6], [167.6, -51.4]]], ['Path', .5, [[167.6, -52.8], [168, -53.4], [169, -53.8]]],
    ...BED.map((l, i) => ['Mud', [1, .8, 1][i], l]), ...BED.map((l, i) => ['Silt', [.45, .4, .5][i], l])],
  'main beach': [['Mud', 1, HEATH], ['Silt', .45, HEATH]],
  'the marsh': [['Shingle', .7, [[-51.3, -17.2], [-51.2, -21]]], ['Mud', 1.15, [[-49.8, -16.3], [-48.4, -15.7], [-46, -15], [-43, -14.9], [-41, -15.3], [-37.6, -15.6], [-34, -15.9]]], ['Grass', 1.75, [[-51.4, -7.6], [-47, -7.5], [-43, -7.4], [-38.4, -7.6]]], ['Grass', 1.7, [[-48.6, -18.7], [-46, -17.7], [-43, -17.5], [-41, -17.9], [-40, -19]]], ['Grass', .7, [[-49.7, -17.8], [-49.7, -18.5]]], ['Grass', .6, [[-42, -16.7], [-41, -17]]], ['Grass', .9, [[-41, -9.7], [-38.6, -9.7]]], ['Grass', 1.2, [[-38, -18.8], [-37, -18], [-34.4, -17.8]]], ['Path', .5, [[-42.9, -6], [-42.2, -8.2], [-42.2, -9.6]]], ['Path', .5, [[-42.2, -11.2], [-41.6, -12.6], [-40.2, -14.6], [-39.4, -15.8], [-39.4, -16.6]]], ['Path', .5, [[-39.4, -19.4], [-38.4, -20.2], [-37, -22]]]],
  "the light's head": [['Grass', .8, WALLS["the light's head"].filter((c, i, a) => i % 6 === 0 || i === a.length - 1).map(c => [+(c.b[0] - c.n[0] * .4).toFixed(2), +(c.b[1] - c.n[1] * .4).toFixed(2)])]],
};
const STORM = [[-27.5, -11], [-33, -12], [-40, -12.8], [-47, -13.8], [-53, -17], [-58, -19.5], [-63.5, -21.5]].flatMap((p, i, a) => i ? [1, 2, 3, 4].map(k => { const q = a[i - 1], w = k < 4 ? (hash2(i, k, 77) - .5) * .9 : 0; return [q[0] + (p[0] - q[0]) * k / 4 + w * .4, q[1] + (p[1] - q[1]) * k / 4 + w]; }) : [p]);
const WATER = { today: [[[154, -36], [155.5, -39], [156.6, -41.2], [158.1, -43.5], [159.9, -46.2], [161.1, -48.1], [163.5, -50.5], [167, -53.5], [170, -55.5]], [...HEATH0, [14.6, -60.6], [14.18, -62.18], ...HEATH1], STORM], new: [STORM, [[154, -36], [155.5, -39], [156.6, -41.2], [158.1, -43.5], [159.9, -46.2], [161.4, -48.1], [161.6, -48.6]], [...BED[1].slice(0, 4), [163.7, -51.4]], BED[2], [...HEATH0, [14.9, -60.4]], [[14.9, -63], [14.7, -64.2], ...HEATH1.slice(1)]] };
const FALLS = Object.values(LINES).flatMap(l => l.runs.filter(r => r.c && r.c.brook && r.on).map(r => [r.x, -r.top / 32, -r.y / 32]));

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
  const paint = () => { for (const S of Object.values(REPAINT)) for (const [n, half, l] of S) { const [xa, xb, ya, yb] = span(l, half + 1); for (let y = ya; y < yb; y++) for (let x = xa; x < xb; x++) { const X = wx(x), Y = wy(y); if (height(X, Y) < o.tide || near([X, Y], l) > half + (hash2((gx + x) >> 3, (gy + y) >> 2, 7) - .5) * .3) continue; const t = ground(n); mat[y * W + x] = NAMES.indexOf(n); px(x, y, t, md(gx + x, t.w), md(gy + y, t.h)); } } };
  if (isNew) paint();
  /* the sea stands up the rock, as the game's cliff shader has it: only where there is sea */
  const under = (x, y, k) => { if (x < 0 || y < 0 || x >= W || y >= H || mat[y * W + x] !== 255) return; const j = (y * W + x) * 4; for (let c = 0; c < 3; c++) im.d[j + c] += (sea[c] - im.d[j + c]) * k; };
  const wet = (x, y, k) => { if (x < 0 || y < 0 || x >= W || y >= H) return; const j = (y * W + x) * 4; for (let c = 0; c < 3; c++) im.d[j + c] = sea[c] * k + (k > 1 ? 14 : 0); };
  for (const l of WATER[which]) for (let [xa, xb, y, yb] = span(l, 1); y < yb; y++) for (let x = xa; x < xb; x++) { const X = wx(x), Y = wy(y); if (height(X, Y) >= o.tide && near([X, Y], l) < .24 + (hash2((gx + x) >> 3, (gy + y) >> 2, 9) - .5) * .14) wet(x, y, 1.08); }
  const drown = (e) => e < o.tide ? .82 * clamp(.25 + (o.tide - e) / 2.2, 0, 1) : 0, lips = [], put = (b, x, y, top) => { const S = L.grade({ w: b.w, h: b.h, d: hour === 'night' ? b.unlit : b.albedo }, hour), X = RD(x * 32) - gx - b.pivot[0], Y = RD(-y * 32) - gy - b.pivot[1]; for (let v = 0; v < b.h; v++) for (let u = 0; u < b.w; u++) { px(X + u, Y + v, S, u, v); const k = top == null ? 0 : drown(top - (v - b.top) / C.BANKS.PXM); if (k && S.d[(v * b.w + u) * 4 + 3]) under(X + u, Y + v, k); } };
  for (const run of isNew ? [...RUNS, ...Object.values(WALLS)] : RUNS) if (run.length) lips.push(drawWall(isNew ? run.filter(c => !stopped(c.b)) : run, which, hour, W, H, x0, y1, gx, px, (x, y, e) => { const k = drown(e); if (k) under(x, y, k); }));
  if (isNew) for (const p of STANDS) put(C.join(p.form, { variant: p.variant, mirror: p.mirror, tide: 'awash' }), p.x, p.y);
  lips.forEach(f => f());                              /* the grass hangs over the walls and over what stands on them */
  const all = [];
  if (isNew) for (const [name, r] of Object.entries(LINES)) {
    /* grass up to the new edge and a third of a metre under it. A brook bed or a path keeps its own ground */
    const X0 = RD(BANKS[name].from * 32), g = ground('Grass'), lead = BANKS[name].lead || LEAD, brow = browOf(BANKS[name]);
    for (const q of r.runs) if (q.on && !q.c) for (let X = X0 + q.i - gx; X < X0 + q.i + q.l - gx; X++) { if (X < 0 || X >= W) continue; const b = brow(wx(X)), yb = q.top - gy; let seen = false; for (let Y = yb + 10; Y > yb - 200; Y--) { const e = height(wx(X), wy(Y)), m = Y >= 0 && Y < H ? mat[Y * W + X] : 0; if (e >= lead + .3) seen = true; if ((seen || b == null || wy(Y) > b + .4) && (e < lead || Y < yb - 6 && ![1, 2, 3, 11].includes(m))) break; if (![6, 7, 10, 19, 20].includes(m)) px(X, Y, g, md(gx + X, g.w), md(gy + Y, g.h)); } }
    for (const p of r.pieces) { const w = height(p.x, p.y) < o.tide ? 'awash' : 'dry'; all.push({ y: p.ground ? 1e4 : p.y, f: () => put(p.join ? C.join(p.form, { variant: p.variant, mirror: p.mirror, tide: w }) : C.bank(p.form, Object.assign({ tide: w }, p)), p.x, p.y, w === 'awash' ? p.top : null) }); }
  }
  if (isNew) for (const r of Object.values(BACKS)) for (const p of r.pieces) all.push({ y: p.ground ? 1e4 : p.y, f: () => put(C.bank(p.form, p), p.x, p.y) });
  if (isNew) { const g = ground('Grass'); for (const [k, r] of Object.entries(BACKS)) { const X0 = RD(EDGES[k].x0 * 32) - gx; for (const q of r.runs) if (q.on && !q.c) for (let X = Math.max(0, X0 + q.i); X < Math.min(W, X0 + q.i + q.l); X++) for (let Y = Math.max(0, q.y - gy); Y < Math.min(H, q.y - gy + 34); Y++) if (mat[Y * W + X] && mat[Y * W + X] !== 20) px(X, Y, g, md(gx + X, g.w), md(gy + Y, g.h)); } }
  for (const [a, b] of o.who || []) all.push({ y: b, f: () => { const v = L.grade(SC.villager(3), hour), X = RD(a * 32) - gx - 40, Y = RD(-b * 32) - gy - 90; for (let y = 0; y < v.h; y++) for (let x = 0; x < v.w; x++) px(X + x, Y + y, v, x, y); } });
  all.sort((a, b) => b.y - a.y).forEach(a => a.f());
  /* the falls, for the picture only: a thread of the same flat water over the ledges, pale where it breaks on a lit edge */
  if (isNew) for (const [x, ya, yb] of FALLS) for (let Y = RD((y1 - ya) * 32); Y < RD((y1 - yb) * 32); Y++) for (let X = RD((x - x0) * 32) - 9; X < RD((x - x0) * 32) + 9; X++) { if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const e = Math.abs(X + .5 - RD((x - x0) * 32)), j = (Y * W + X) * 4, v = im.d[j]; if (e > 6 + hash2((gy + Y) >> 2, X < (x - x0) * 32 ? 1 : 2, 11) * 3) continue; wet(X, Y, v > 178 ? 1.75 : v < 90 ? .85 : 1.12); }
  return im;
}
/* a wall: columns between the stations, with today's cut and fade at an open end, or whole to its end in the new half */
function drawWall(run, which, hour, W, H, x0, y1, gx, px, sink) {
  const isNew = which === 'new', md = (v, n) => ((v % n) + n) % n, sx = (p) => (p[0] - x0) * 32, sy = (p) => (y1 - p[1]) * 32, toe = (c) => [c.t[0], c.t[1] - c.d * DY];
  for (let i = 1; i < run.length; i++) {
    const a = run[i - 1], b = run[i], ka = isNew ? 1 : a.keep, kb = isNew ? 1 : b.keep, q = [a.b, toe(a), b.b, toe(b)], X = q.map(sx), Y = q.map(sy); if (Math.max(...X) < 0 || Math.min(...X) > W || Math.max(...Y) < 0 || Math.min(...Y) > H) continue;
    const asp = (/_(\w+?)_(?:steep|ramp)/.exec(a.name.replace(/.*Cliff_/, '_')) || [0, 'S'])[1], f = SC.wallOf(which, a.skin || (hash2(FL(a.b[0] / 10), 3, 6) < .5 ? 'tan' : 'red'), asp, hour), keep = (ka + kb) / 2, surf = Math.hypot(dist(a.b, a.t), a.d), seen = new Set(), up = Math.max(...[0, 1, 2, 3, 4, 5, 6, 7].map(k => height(a.b[0] + 1.6 * Math.cos(k * Math.PI / 4), a.b[1] + 1.6 * Math.sin(k * Math.PI / 4))));
    const fade = (t, k) => { const s = clamp((.5 - k) / .42, 0, 1); if (s <= 0) return 1; const band = Math.min(3, .4 * k * surf), u = band > 1e-4 ? clamp((k - t) * surf / band, 0, 1) : 0; return 1 - s * (1 - u * u * (3 - 2 * u)); };
    const nu = Math.ceil(Math.max(Math.abs(X[2] - X[0]), Math.abs(X[3] - X[1]), Math.abs(Y[2] - Y[0]))) * 2 + 1, nt = Math.ceil(Math.max(Math.hypot(X[1] - X[0], Y[1] - Y[0]), Math.hypot(X[3] - X[2], Y[3] - Y[2]))) * 2 + 1;
    for (let u = 0; u <= nu; u++) for (let k = 0; k <= nt; k++) { const t = k / nt, p = u / nu, kp = ka + (kb - ka) * p; if (t > kp) break; const x = FL((X[0] + (X[2] - X[0]) * p) * (1 - t) + (X[1] + (X[3] - X[1]) * p) * t), top = Y[0] + (Y[2] - Y[0]) * p, y = FL(top * (1 - t) + (Y[1] + (Y[3] - Y[1]) * p) * t); if (x < 0 || y < 0 || x >= W || y >= H || seen.has(y * W + x)) continue; seen.add(y * W + x); px(x, y, f, md(gx + x, f.w), FL(Math.max(0, y - top)) % f.h, fade(t, kp)); if (fade(t, kp) > .5) sink(x, y, up - a.d * t); }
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
  const lip = L.grade(T.lip('TurfLip_Bank'), hour), E = Array.from({ length: W }, () => []); for (let X = 0; X < W; X++) for (let Y = 0, g = 0; Y < H; Y++) { if (mat[Y * W + X] === 0) { g++; continue; } if (g > 20) { let ok = 0; for (let k = 0; k < 20 && Y + k < H; k++) if (mat[(Y + k) * W + X]) ok++; const a = x0 + X / 32, b = y1 - Y / 32; if (ok > 15 && height(a, b + 1.5) - height(a, b - 2.5) > .6 && !wall(a, b, 1.5)) E[X].push(Y); } g = 0; }
  const used = E.map(() => new Set()); for (let X = 0; X < W; X++) for (const Y0 of E[X]) { if (used[X].has(Y0)) continue; const run = [[X, Y0]]; let y = Y0, miss = 0; for (let x = X + 1; x < W && miss < 8; x++) { const c = E[x].find(v => Math.abs(v - y) < 14); if (c == null) { miss++; continue; } miss = 0; used[x].add(c); run.push([x, c]); y = c; } if (run.length < 64) continue;
    const V = []; let k = 0; for (let x = X; x <= run[run.length - 1][0]; x++) { while (k + 1 < run.length && run[k + 1][0] <= x) k++; V.push(run[k][1]); } V.forEach((_, i) => { const w = V.slice(Math.max(0, i - 6), i + 7).sort((a, b) => a - b), Y = w[w.length >> 1]; for (let v = 0; v < lip.h; v++) px(X + i, Y - 14 + v, lip, md(gx + X + i, lip.w), v); }); }
}

const VIEWS = {
  'main beach, west end': [5, -63, 24, 17, { who: [[8.4, -67.6]] }],
  'main beach, east end': [65, -72, 24, 17, { who: [[56.5, -78.5]] }],
  'brook mouth': [163, -49, 24, 17, { who: [[165.8, -56.4]] }],
  'west point': [-46, -17, 24, 17, { who: [[-45.6, -15.3], [-43.5, -18.6], [-52, -14.6]] }],
  "the light's head, seen from the beach below it": [189, 38, 24, 17, { who: [[193.5, 32.6]] }],
  'where two walls meet, x 124': [124, -66, 24, 17, {}],
};
/* the list the game can place from: metres, y up the screen; brow is where grass must reach, foot where the drop ends, and nobody walks between them except on a ground piece */
function list() {
  const m = (v) => +v.toFixed(3), out = { schema: 'hidden-harbours/coast-11-banks@1', region: 'StPeters', note: 'Made by places11.js. Metres, y up the screen. x, y is the foot point, top the height of the grass on top. faces away: a brow seen from behind, its foot point is on the brow and brow to foot is the slope nobody walks. ground: lies under people. join: a piece of joins/, the rest are banks/. walls: new walls in the walls\' own form, a station every quarter metre, right to left: brow x, y, toe x, y in plan, drop. stands: join pieces on walls. repaint: ground, half width, line, in order. inTheWay: what stands today where a new face is drawn over it.', stretches: {} };
  for (const [k, r] of Object.entries(LINES)) out.stretches[k] = { wallStops: (BANKS[k].stop || []).map(s => { const run = RUNS.find(c => c.some(q => q.b[0] > s[0] && q.b[0] < s[1] && q.b[1] > s[2] && q.b[1] < s[3])); if (!run) return null; const i = run.map((q, j) => j).filter(j => !stopped(run[j].b)), e = stopped(run[0].b) && dist(run[0].b, run[i[0]].b) < 12 && s[0] < run[0].b[0] && s[1] > run[0].b[0] ? run[i[0]].b : run[i[i.length - 1]].b; return e.map(m); }).filter(Boolean), brow: r.brow.map(p => p.map(m)), foot: r.foot.map(p => p.map(m)), pieces: r.pieces.map(p => Object.assign({ form: p.form, skin: p.skin, variant: 'ABCD'[p.variant], mirror: p.mirror, x: m(p.x), y: m(p.y) }, p.top != null ? { top: +p.top.toFixed(2) } : {}, p.ground ? { ground: true } : {}, p.join ? { join: true } : {})) };
  for (const [k, r] of Object.entries(BACKS)) out.stretches[k] = { faces: 'away', wallStops: [], brow: r.brow.map(p => p.map(m)), foot: r.brow.map(([x, y]) => { let s = 0, lo = height(x, y); for (let d = .25; d <= 7; d += .25) { const h = height(x, y + d); if (h < lo - .08) { lo = h; s = d; } else if (h > lo + .15) break; } return [m(x), m(y + s)]; }), pieces: r.pieces.map(p => Object.assign({ form: p.form, skin: p.skin, variant: 'ABCD'[p.variant], mirror: p.mirror, x: m(p.x), y: m(p.y), top: +p.top.toFixed(2) }, p.ground ? { ground: true } : {})) };
  const q = (v) => +v.toFixed(2); out.walls = Object.fromEntries(Object.entries(WALLS).map(([k, w]) => [k, { skin: w[0].skin, stations: w.map(c => [...c.b, ...c.t, c.d].map(q)) }]));
  out.stands = STANDS.map(s => ({ form: s.form, skin: s.skin, variant: 'ABCD'[s.variant], mirror: s.mirror, x: s.x, y: s.y, on: 'wall' })); out.repaint = REPAINT; out.inTheWay = inTheWay(); return out;
}
/* what stands in the scene today where a new face will be drawn over it: scene objects and rock pools, by place */
function inTheWay() {
  const N = {}, Tr = {}, res = {}; for (const d of SRC) { let m = /^!u!1 &(\d+)/.exec(d); if (m) N[m[1]] = (/m_Name: (.*)/.exec(d) || [])[1]; m = /^!u!4 &(\d+)/.exec(d); if (!m) continue; const p = /m_LocalPosition: \{x: ([-\d.e]+), y: ([-\d.e]+)/.exec(d), g = /m_GameObject: \{fileID: (\d+)/.exec(d), f = /m_Father: \{fileID: (\d+)/.exec(d); if (p && g) Tr[m[1]] = { x: +p[1], y: +p[2], g: g[1], f: f && f[1] }; }
  const seen = new Set(SRC.filter(d => d.startsWith('!u!212 ')).map(d => (/m_GameObject: \{fileID: (\d+)/.exec(d) || [])[1])), things = []; for (const k in Tr) { if (!seen.has(Tr[k].g)) continue; let x = 0, y = 0, q = k, root = ''; while (q && Tr[q]) { x += Tr[q].x; y += Tr[q].y; root = N[Tr[q].g] || ''; q = Tr[q].f; } if (!/^(CliffWalls|Terrain|Ground)/.test(root)) things.push([`${root}/${N[Tr[k].g]}`, x, y]); }
  const dir = path.join(D, 'Data/Terrain/StPetersPlan'); for (const f of fs.readdirSync(dir)) if (/^Pool_.*\.asset$/.test(f)) { const m = /\n  Centre: \{x: ([-\d.]+), y: ([-\d.]+)/.exec(fs.readFileSync(path.join(dir, f), 'utf8')); if (m) things.push(['rock pool/' + f.slice(0, -6), +m[1], +m[2]]); }
  const add = (k, hit) => { const v = things.filter(([, x, y]) => hit(x, y)).map(([n, x, y]) => [n, +x.toFixed(1), +y.toFixed(1)]).sort((a, b) => a[1] - b[1]); if (v.length) res[k] = v; };
  for (const [k, r] of Object.entries(LINES)) add(k, (x, y) => { const n = RD((x - BANKS[k].from) * 32), g = r.runs.find(v => v.on && !v.c && n >= v.i && n < v.i + v.l); return g && -y * 32 > g.top + 6 && -y * 32 < g.y - 2; });
  for (const [k, w] of Object.entries(WALLS)) add(k, (x, y) => w.some((c, i) => { if (!i) return false; const a = w[i - 1], T = (s) => [s.t[0], s.t[1] - s.d * DY], P = [a.b, c.b, T(c), T(a)]; let s = 0; for (let e = 0; e < 4; e++) { const u = P[e], v = P[(e + 1) % 4], z = (v[0] - u[0]) * (y - u[1]) - (v[1] - u[1]) * (x - u[0]); if (Math.abs(z) < 1e-9) continue; if (!s) s = Math.sign(z); else if (Math.sign(z) !== s) return false; } return true; }));
  return res;
}
module.exports = { height, RUNS, WALLS, STANDS, REPAINT, BANKS, LINES, EDGES, BACKS, VIEWS, place, list };
const { Worker, isMainThread, parentPort, workerData } = require('worker_threads');
if (!isMainThread && workerData && workerData.places11) { const { jobs } = workerData; parentPort.on('message', i => { if (i < 0) return process.exit(0); const m = place(...jobs[i]); parentPort.postMessage([i, m.w, m.h, m.d]); }); }
/* every picture in its own thread, as many at once as there are processors */
function places(jobs) { return new Promise((ok, no) => { const res = []; let at = 0, left = jobs.length; for (let k = 0; k < Math.min(jobs.length, Math.max(1, require('os').cpus().length)); k++) { const w = new Worker(__filename, { workerData: { places11: true, jobs } }), next = () => w.postMessage(at < jobs.length ? at++ : -1); w.on('error', no); w.on('message', ([i, W, H, d]) => { res[i] = { w: W, h: H, d }; next(); if (!--left) ok(res); }); next(); } }); }
if (isMainThread && require.main === module) {
  const l = list(), row = (o) => JSON.stringify(o), n = Object.values(l.stretches).reduce((v, s) => v + s.pieces.length, 0);
  if (process.argv.includes('--list')) { console.log(row(l)); process.exit(0); }
  fs.writeFileSync(path.join(__dirname, 'StPetersBanks.json'), `{\n "schema": ${row(l.schema)},\n "region": ${row(l.region)},\n "note": ${row(l.note)},\n "stretches": {\n` + Object.entries(l.stretches).map(([k, s]) => `  ${row(k)}: {\n${s.faces ? '   "faces": "away",\n' : ''}   "wallStops": ${row(s.wallStops)},\n   "brow": ${row(s.brow)},\n   "foot": ${row(s.foot)},\n   "pieces": [\n${s.pieces.map(p => '    ' + row(p)).join(',\n')}\n   ]\n  }`).join(',\n') + '\n },\n "walls": {\n' + Object.entries(l.walls).map(([k, w]) => `  ${row(k)}: { "skin": ${row(w.skin)}, "stations": ${row(w.stations)} }`).join(',\n') + `\n },\n "stands": ${row(l.stands)},\n "repaint": {\n` + Object.entries(l.repaint).map(([k, v]) => `  ${row(k)}: [\n${v.map(s => '   ' + row(s)).join(',\n')}\n  ]`).join(',\n') + '\n },\n "inTheWay": {\n' + Object.entries(l.inTheWay).map(([k, v]) => `  ${row(k)}: ${row(v)}`).join(',\n') + '\n }\n}\n');
  const V = Object.entries(VIEWS), w = V[0][1][2] * 32, h = V[0][1][3] * 32, S = PNG.image(w * 2 + 12, V.length * (h + 26), '#23272b');
  /* two places big, today above new */
  const BIG = [['light-head', "the light's head, 11 m", [196, 51, 52, 40, { who: [[193.5, 32.6], [206, 61], [200, 69.4]] }]], ['west-point', 'the west point and the marsh', [-45, -14, 34, 27, { who: [[-45.6, -15.3], [-43.5, -18.6], [-38.6, -6.6], [-52, -14.6]] }]]].map(b => [...b, PNG.image(b[2][2] * 32, (b[2][3] * 32 + 26) * 2, '#23272b')]);
  const Q = ['today', 'new'], keys = V.flatMap(([k, v], r) => Q.map((q, c) => [q, v, c * (w + 12), r * (h + 26), k, S])).concat(BIG.flatMap(([, k, v, to]) => Q.map((q, r) => [q, v, 0, r * (v[3] * 32 + 26), k, to])));
  places(keys.map(([q, v]) => [q, ...v])).then(ims => { keys.forEach(([q, , x, y, k, to], i) => { PNG.text(to, `${q} - ${k}`, x + 4, y + 7); PNG.blit(to, ims[i], x, y + 24); }); for (const [f, , , to] of BIG) PNG.write(path.join(__dirname, `review/${f}.png`), to); PNG.write(path.join(__dirname, 'review/low-to-high.png'), S); console.log(n + ' pieces; low-to-high.png ' + S.w + 'x' + S.h); });
}

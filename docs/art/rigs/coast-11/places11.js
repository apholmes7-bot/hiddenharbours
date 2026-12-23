/* coast-11: REAL PLACES on St Peters, redrawn from the island's own data, today beside new, and the list of bank pieces for the island.

     node places11.js            writes StPetersBanks.json (what stands where, for the game to place) and review/low-to-high.png
     node places11.js --list     only the list, to the screen

   Read from main: the height map, the six ground weights and the walls in StPeters.unity. Drawn the way the game draws them, as far as a still picture can:
   grounds by the strongest weight, a wall's foot at toe.y - drop x 0.766, the wall cut and faded at an open end, the soft strip down a bank without
   a wall, the hanging grass on a bank that faces the screen. It is a picture for judging, not the game: no live light, shadow, wet foot or foam.
   BANKS below is the one hand-made part: which stretches of edge get pieces, and where paths and brooks cross them. */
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
const RUNS = (() => {
  const src = fs.readFileSync(path.join(D, 'Scenes/StPeters.unity'), 'utf8').split('\n--- '), names = {}, W = [];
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
  'main beach': { from: -5.2, to: 69.6, look: [-85, -40], skin: (x) => x < 5 ? 'red' : x < 61 ? 'soil' : 'tan', cuts: [{ x: 11.2, half: .97 }, { x: 15.6, half: 1.31, brook: true }], joinLeft: 9.5, joinRight: 10.4, stop: [[-4.7, 4, -70, -45], [60, 69.3, -90, -60]] },
  'brook mouth, west side': { from: 153.4, to: 164.8, lead: 4.7, look: [-60, -40], skin: () => 'red', cuts: [{ x: 163.8, half: .97, brook: true }], joinLeft: 7.5, stop: [[154, 163, -60, -45]] },
  'brook mouth, east side': { from: 165.2, to: 168.6, look: [-60, -30], skin: () => 'tan', openLeft: true, joinRight: 7, stop: [[163, 168.2, -60, -39]] },
  'west point': { from: -49.6, to: -43.4, look: [-32, -14], skin: () => 'red', openLeft: true, joinRight: 8.8, blend: 4, stop: [[-50, -43.5, -24, -10]] },
  'north-east cove': { from: 186.4, to: 191.8, look: [0, 14], skin: () => 'red', openLeft: true, openRight: true },
};
const browOf = (q) => (x) => { for (let y = q.look[0]; y < q.look[1]; y += 1 / 32) if (height(x, y) >= (q.lead || LEAD)) return y; return null; };
const LINES = Object.fromEntries(Object.entries(BANKS).map(([k, q]) => [k, C.bankLine(Object.assign({ x0: q.from, x1: q.to, brow: browOf(q), floor: height }, q))]));
const stopped = (p) => Object.values(BANKS).some(q => (q.stop || []).some(s => p[0] > s[0] && p[0] < s[1] && p[1] > s[2] && p[1] < s[3]));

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
  for (const run of RUNS) drawWall(isNew ? run.filter(c => !stopped(c.b)) : run, which, hour, W, H, x0, y1, gx, px);
  const all = [];
  if (isNew) for (const [name, r] of Object.entries(LINES)) {
    /* grass up to the new edge and a third of a metre under it. A brook bed or a path keeps its own ground */
    const X0 = RD(BANKS[name].from * 32), g = ground('Grass'), lead = BANKS[name].lead || LEAD, brow = browOf(BANKS[name]);
    for (const q of r.runs) if (q.on && !q.c) for (let X = X0 + q.i - gx; X < X0 + q.i + q.l - gx; X++) { if (X < 0 || X >= W) continue; const b = brow(wx(X)), yb = q.top - gy; let seen = false; for (let Y = yb + 10; Y > yb - 200; Y--) { const e = height(wx(X), wy(Y)), m = Y >= 0 && Y < H ? mat[Y * W + X] : 0; if (e >= lead + .3) seen = true; if ((seen || b == null || wy(Y) > b + .4) && (e < lead || Y < yb - 6 && ![1, 2, 3, 11].includes(m))) break; if (![6, 7, 10, 19, 20].includes(m)) px(X, Y, g, md(gx + X, g.w), md(gy + Y, g.h)); } }
    for (const p of r.pieces) { const w = height(p.x, p.y) < o.tide ? 'awash' : 'dry'; all.push({ y: p.ground ? 1e4 : p.y, f: () => put(p.join ? C.join(p.form, { variant: p.variant, mirror: p.mirror, tide: w }) : C.bank(p.form, Object.assign({ tide: w }, p)), p.x, p.y) }); }
  }
  const put = (b, x, y) => { const S = L.grade({ w: b.w, h: b.h, d: hour === 'night' ? b.unlit : b.albedo }, hour), X = RD(x * 32) - gx - b.pivot[0], Y = RD(-y * 32) - gy - b.pivot[1]; for (let v = 0; v < b.h; v++) for (let u = 0; u < b.w; u++) px(X + u, Y + v, S, u, v); };
  for (const [a, b] of o.who || []) all.push({ y: b, f: () => { const v = L.grade(SC.villager(3), hour), X = RD(a * 32) - gx - 40, Y = RD(-b * 32) - gy - 90; for (let y = 0; y < v.h; y++) for (let x = 0; x < v.w; x++) px(X + x, Y + y, v, x, y); } });
  all.sort((a, b) => b.y - a.y).forEach(a => a.f()); return im;
}
/* a wall: columns between the stations, with today's cut and fade at an open end, or whole to its end in the new half */
function drawWall(run, which, hour, W, H, x0, y1, gx, px) {
  const isNew = which === 'new', md = (v, n) => ((v % n) + n) % n, sx = (p) => (p[0] - x0) * 32, sy = (p) => (y1 - p[1]) * 32, toe = (c) => [c.t[0], c.t[1] - c.d * DY];
  for (let i = 1; i < run.length; i++) {
    const a = run[i - 1], b = run[i], ka = isNew ? 1 : a.keep, kb = isNew ? 1 : b.keep, q = [a.b, toe(a), b.b, toe(b)], X = q.map(sx), Y = q.map(sy); if (Math.max(...X) < 0 || Math.min(...X) > W || Math.max(...Y) < 0 || Math.min(...Y) > H) continue;
    const asp = (/_(\w+?)_(?:steep|ramp)/.exec(a.name.replace(/.*Cliff_/, '_')) || [0, 'S'])[1], f = SC.wallOf(which, hash2(FL(a.b[0] / 10), 3, 6) < .5 ? 'tan' : 'red', asp, hour), keep = (ka + kb) / 2, surf = Math.hypot(dist(a.b, a.t), a.d), seen = new Set();
    const fade = (t, k) => { const s = clamp((.5 - k) / .42, 0, 1); if (s <= 0) return 1; const band = Math.min(3, .4 * k * surf), u = band > 1e-4 ? clamp((k - t) * surf / band, 0, 1) : 0; return 1 - s * (1 - u * u * (3 - 2 * u)); };
    const nu = Math.ceil(Math.max(Math.abs(X[2] - X[0]), Math.abs(X[3] - X[1]), Math.abs(Y[2] - Y[0]))) * 2 + 1, nt = Math.ceil(Math.max(Math.hypot(X[1] - X[0], Y[1] - Y[0]), Math.hypot(X[3] - X[2], Y[3] - Y[2]))) * 2 + 1;
    for (let u = 0; u <= nu; u++) for (let k = 0; k <= nt; k++) { const t = k / nt, p = u / nu, kp = ka + (kb - ka) * p; if (t > kp) break; const x = FL((X[0] + (X[2] - X[0]) * p) * (1 - t) + (X[1] + (X[3] - X[1]) * p) * t), top = Y[0] + (Y[2] - Y[0]) * p, y = FL(top * (1 - t) + (Y[1] + (Y[3] - Y[1]) * p) * t); if (x < 0 || y < 0 || x >= W || y >= H || seen.has(y * W + x)) continue; seen.add(y * W + x); px(x, y, f, md(gx + x, f.w), FL(Math.max(0, y - top)) % f.h, fade(t, kp)); }
  }
  const lip = L.grade(SC.lipOf(which), hour); for (let i = 1; i < run.length; i++) { const xa = sx(run[i - 1].b), xb = sx(run[i].b); for (let x = Math.ceil(Math.min(xa, xb)); x < Math.max(xa, xb); x++) { const p = (x - xa) / (xb - xa || 1), y = RD(sy(run[i - 1].b) + (sy(run[i].b) - sy(run[i - 1].b)) * p) - 10; for (let v = 0; v < lip.h; v++) px(x, y + v, lip, md(gx + x, lip.w), v); } }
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
  'main beach, west end': [1, -62, 24, 17, { who: [[9, -68.4]] }],
  'main beach, east end': [65, -72, 24, 17, { who: [[56.5, -78.5]] }],
  'brook mouth': [161, -48, 24, 17, { who: [[158, -55.3]] }],
  'west point': [-46, -21, 24, 17, { who: [[-53, -15]] }],
};
/* the list the game can place from: metres, y up the screen; brow is where grass must reach, foot where the drop ends, and nobody walks between them except on a ground piece */
function list() {
  const m = (v) => +v.toFixed(3), out = { schema: 'hidden-harbours/coast-11-banks@1', region: 'StPeters', note: 'Made by places11.js. Metres, y up the screen. x, y is the foot point. ground: lies under people. join: a piece of joins/, the rest are banks/.', stretches: {} };
  for (const [k, r] of Object.entries(LINES)) out.stretches[k] = { wallStops: (BANKS[k].stop || []).map(s => { const run = RUNS.find(c => c.some(q => q.b[0] > s[0] && q.b[0] < s[1] && q.b[1] > s[2] && q.b[1] < s[3])); if (!run) return null; const i = run.map((q, j) => j).filter(j => !stopped(run[j].b)), e = stopped(run[0].b) && dist(run[0].b, run[i[0]].b) < 12 && s[0] < run[0].b[0] && s[1] > run[0].b[0] ? run[i[0]].b : run[i[i.length - 1]].b; return e.map(m); }).filter(Boolean), brow: r.brow.map(p => p.map(m)), foot: r.foot.map(p => p.map(m)), pieces: r.pieces.map(p => Object.assign({ form: p.form, skin: p.skin, variant: 'ABCD'[p.variant], mirror: p.mirror, x: m(p.x), y: m(p.y) }, p.ground ? { ground: true } : {}, p.join ? { join: true } : {})) };
  return out;
}
module.exports = { height, RUNS, BANKS, LINES, VIEWS, place, list };
if (require.main === module) {
  const l = list(), row = (o) => JSON.stringify(o), n = Object.values(l.stretches).reduce((v, s) => v + s.pieces.length, 0);
  if (process.argv.includes('--list')) { console.log(row(l)); process.exit(0); }
  fs.writeFileSync(path.join(__dirname, 'StPetersBanks.json'), `{\n "schema": ${row(l.schema)},\n "region": ${row(l.region)},\n "note": ${row(l.note)},\n "stretches": {\n` + Object.entries(l.stretches).map(([k, s]) => `  ${row(k)}: {\n   "wallStops": ${row(s.wallStops)},\n   "brow": ${row(s.brow)},\n   "foot": ${row(s.foot)},\n   "pieces": [\n${s.pieces.map(p => '    ' + row(p)).join(',\n')}\n   ]\n  }`).join(',\n') + '\n }\n}\n');
  const V = Object.entries(VIEWS), w = V[0][1][2] * 32, h = V[0][1][3] * 32, S = PNG.image(w * 2 + 12, V.length * (h + 26), '#23272b');
  V.forEach(([k, v], r) => ['today', 'new'].forEach((q, c) => { PNG.text(S, `${q} - ${k}`, c * (w + 12) + 4, r * (h + 26) + 7); PNG.blit(S, place(q, ...v), c * (w + 12), r * (h + 26) + 24); }));
  PNG.write(path.join(__dirname, 'review/low-to-high.png'), S); console.log(n + ' pieces; low-to-high.png ' + S.w + 'x' + S.h);
}

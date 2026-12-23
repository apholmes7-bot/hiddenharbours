'use strict';
/* The region's ground from one source (src/lines.cjs): node ground/build.cjs [outDir]
   Writes the height sheet, the still-water sheet, six splat sheets, plan.json, surface-rules.json and seams.json.
   Heights are metres about mean sea level; a texel's middle is x = -950 + (col + .5)/2, y = 219 - (row + .5)/2. */
const fs = require('fs'), path = require('path'), P = require('../lib/png.cjs'), L = require('../src/lines.cjs');
const { clamp, ss, lerp, soft, hash, near, inside } = L, OUT = process.argv[2] || __dirname, CW = 3800, CH = 876, LO = -13, RG = 25, N = CW * CH;
const ROOT = path.resolve(__dirname, '../../../../..'), TER = path.join(ROOT, 'Assets/_Project/Data/Terrain');
const xOf = c => -950 + (c + .5) / 2, yOf = r => 219 - (r + .5) / 2;

/* ---- signed metres to the shoreline, + on land, out to 90 m */
const REACH = 90, sd = new Float32Array(N).fill(REACH), land = new Uint8Array(N);
for (const S of [L.POINT, [...L.BANK]]) for (let i = 0; i + 1 < S.length; i++) {
  const [ax, ay] = S[i], [bx, by] = S[i + 1], vx = bx - ax, vy = by - ay, l2 = vx * vx + vy * vy || 1e-9, c0 = Math.max(0, Math.floor((Math.min(ax, bx) - REACH + 950) * 2)), c1 = Math.min(CW - 1, Math.ceil((Math.max(ax, bx) + REACH + 950) * 2)), r0 = Math.max(0, Math.floor((219 - Math.max(ay, by) - REACH) * 2)), r1 = Math.min(CH - 1, Math.ceil((219 - Math.min(ay, by) + REACH) * 2));
  for (let r = r0; r <= r1; r++) { const y = yOf(r); for (let c = c0; c <= c1; c++) { const x = xOf(c), t = clamp(((x - ax) * vx + (y - ay) * vy) / l2, 0, 1), dx = x - ax - t * vx, dy = y - ay - t * vy, d = Math.sqrt(dx * dx + dy * dy), q = r * CW + c; if (d < sd[q]) sd[q] = d; } } }
for (const poly of Object.values(L.LAND)) for (let r = 0; r < CH; r++) { const y = yOf(r) + 1e-5, xs = []; for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) if ((poly[i][1] > y) !== (poly[j][1] > y)) xs.push(poly[i][0] + (y - poly[i][1]) * (poly[j][0] - poly[i][0]) / (poly[j][1] - poly[i][1])); xs.sort((a, b) => a - b); for (let k = 0; k + 1 < xs.length; k += 2) for (let c = Math.max(0, Math.ceil((xs[k] + 950) * 2 - .5)); c <= Math.min(CW - 1, Math.floor((xs[k + 1] + 950) * 2 - .5)); c++) land[r * CW + c] = 1; }
for (let q = 0; q < N; q++) if (!land[q]) sd[q] = -sd[q];

/* ---- the forms. Offshore: Cumberland's own peninsula profile, so the coast carries on */
const prof = [[0, 0], [8, -.7], [20, -1.8], [34, -3.3], [48, -4.7], [58, -5.6], [65, -6], [90, -6.6]], under = d => { for (let i = 1; i < prof.length; i++) if (d <= prof[i][0]) return lerp(prof[i - 1][1], prof[i][1], (d - prof[i - 1][0]) / (prof[i][0] - prof[i - 1][0])); return -6.6; };
const cliffAt = x => ss(-884, -846, x) * (1 - ss(-610, -560, x)), bay = (x, y) => Math.exp(-(((x - 536) / 52) ** 2 + ((y - 66) / 34) ** 2));
const top = (x) => x < 0 ? lerp(6, 3.2, ss(-930, -520, x)) : 0;
/* the cliff's crest stands 1.8 m over the plateau behind it and falls back to it by 50 m inland, so no seam feels it */
const crest = (x, y, d) => 1.8 * cliffAt(x) * (1 - ss(20, 50, d)) * (1 - ss(203, 216, y));
function ashore(x, y, d) {
  if (x < 0) { const c = cliffAt(x), foot = 9 + 5 * Math.exp(-(((x + 708) / 26) ** 2)) + (soft(x / 13, 3, 11) - .5) * 4 * c, w = lerp(24, 1.1, ss(0, .7, c)), bz = lerp(1.7, 1.45, c), T = top(x) + crest(x, y, d) + (soft(x / 60, y / 50, 12) - .5) * .5 * ss(20, 60, d); return d < foot ? bz * (d / foot) ** 1.05 : lerp(bz, T, ss(foot, foot + w, d)); }
  const b = ss(L.BEACH[0] - 26, L.BEACH[0] + 8, x) * (1 - ss(L.BEACH[1] - 8, L.BEACH[1] + 26, x)) * ss(90, 60, y), foot = lerp(6, 17, b), T = 2.3 + Math.min(2, d * .016) + (soft(x / 46, y / 40, 13) - .5) * .5 * ss(16, 50, d), hook = inside(L.HOOK, x, y);
  if (hook) return Math.min(2.5, .16 * d) + (soft(x / 7, y / 6, 14) - .5) * .3 * ss(3, 9, d);
  return d < foot ? 1.45 * (d / foot) : lerp(1.45, T, ss(foot, foot + lerp(8, 11, b), d)); }
const lineDist = (S, reach) => { const o = new Float32Array(N).fill(1e3); for (let i = 0; i + 1 < S.length; i++) { const [ax, ay] = S[i], [bx, by] = S[i + 1], vx = bx - ax, vy = by - ay, l2 = vx * vx + vy * vy || 1e-9, c0 = Math.max(0, Math.floor((Math.min(ax, bx) - reach + 950) * 2)), c1 = Math.min(CW - 1, Math.ceil((Math.max(ax, bx) + reach + 950) * 2)), r0 = Math.max(0, Math.floor((219 - Math.max(ay, by) - reach) * 2)), r1 = Math.min(CH - 1, Math.ceil((219 - Math.min(ay, by) + reach) * 2)); for (let r = r0; r <= r1; r++) { const y = yOf(r); for (let c = c0; c <= c1; c++) { const x = xOf(c), t = clamp(((x - ax) * vx + (y - ay) * vy) / l2, 0, 1), d = Math.hypot(x - ax - t * vx, y - ay - t * vy), q = r * CW + c; if (d < o[q]) o[q] = d; } } } return o; };
const dShip = lineDist(L.SHIP.beyond, 70), dFerry = lineDist([...L.FERRY.line, [1010, -100]], 60), dRoad = lineDist(L.ROAD.line, 16), dLane = lineDist(L.LANE.line, 12);
/* a line's own height every metre or so: the ground under it, smoothed, for the road to lie on */
const h = new Float32Array(N), ledgeR = (x, y) => { const e = L.LEDGE, u = (x - e.x) * .97 + (y - e.y) * .24, v = (y - e.y) * .97 - (x - e.x) * .24; return Math.hypot(u / e.a, v / e.b) + (soft(x / 7, y / 6, 21) - .5) * .28 * ss(0, .4, Math.hypot(u / e.a, v / e.b)); };
const cum = P.read(path.join(TER, 'CumberlandGround/CumberlandSeabed_HeightTex_plan.png')), cumCol = y => { const row = (280 - (y + 279 - 560)) * 2 - .5, r = clamp(row, 0, cum.h - 1.001), i = Math.floor(r), f = r - i, v = k => -6 + 12 * cum.c[k * cum.w + cum.w - 1] / 65535; return lerp(v(i), v(Math.min(cum.h - 1, i + 1)), f); };
const yardIn = (x, y) => { let m = 1e9; const Y = L.YARD; for (let i = 0, j = Y.length - 1; i < Y.length; j = i++) { const n = near([Y[j], Y[i]], x, y); if (n.d < m) m = n.d; } return inside(Y, x, y) ? m : -m; };
for (let r = 0; r < CH; r++) { const y = yOf(r); for (let c = 0; c < CW; c++) { const x = xOf(c), q = r * CW + c, d = sd[q]; let z;
  const flat = lerp(-6, -4, ss(-138, -219, y)) + (soft(x / 70, y / 46, 31) - .5) * .5 * ss(-215, -170, y);
  if (d > 0) z = ashore(x, y, d); else {
    z = Math.max(flat, under(-d) + (soft(x / 16, y / 13, 32) - .5) * .5 * ss(4, 26, -d)); z = Math.min(z, lerp(9, -4.7, ss(.25, .7, bay(x, y))));
    for (const f of L.FISH) { const e = Math.hypot((x - f.at[0]) / f.r[0], (y - f.at[1]) / f.r[1]); if (e < 1.8) z = lerp(z, f.bed + (soft(x / 9, y / 8, 33) - .5) * .3, 1 - ss(.7, 1.7, e)); }
    const e = ledgeR(x, y); if (e < 2.6) z = Math.max(z, e < 1 ? -1.6 - 1.5 * e ** 1.6 - .55 * soft(x / 3.2, y / 2.6, 22) * ss(.05, .3, e) : -3.1 - (e - 1) * 4.4); }
  /* the yard is graded to the quay's +3.4; the road and the lane lie on their own even beds */
  if (x > 40 && x < 190 && y > 88) { const e = yardIn(x, y); if (e > 0) z = 3.4; else if (e > -14 && d > 0) z = lerp(3.4, z, ss(0, 14, -e)); }
  /* dug ways last: they win over everything but the quay */
  if (dShip[q] < 70) z = Math.min(z, L.SHIP.bed - .1 + Math.max(0, dShip[q] - L.SHIP.half - 1) / L.SHIP.side);
  if (dFerry[q] < 60) z = Math.min(z, L.FERRY.bed - .1 + Math.max(0, dFerry[q] - L.FERRY.half - 1) / L.FERRY.side);
  if (x < 60 && x > -110 && y > 60) { const [a, b, u, v] = L.BERTH.pocket, e = Math.hypot(Math.max(a - x, x - u, 0), Math.max(b - y, y - v, 0)); if (d <= 0) z = Math.min(z, L.FERRY.bed - .1 + Math.max(0, e - .5) / L.BERTH.side); }
  h[q] = z; } }
/* the road and lane: level across, on a bed smoothed along their length */
for (const [S, dd, w] of [[L.ROAD.line, dRoad, 3.4], [L.LANE.line, dLane, 2.4]]) { const raw = []; const len = L.lengthOf(S); for (let s = 0; s <= len; s += 2) { const p = L.along(S, s), c = clamp(Math.round((p.x + 950) * 2 - .5), 0, CW - 1), r = clamp(Math.round((219 - p.y) * 2 - .5), 0, CH - 1); raw.push(h[r * CW + c]); } const sm = raw.map((_, i) => { let a = 0, n = 0; for (let k = -9; k <= 9; k++) if (raw[i + k] !== undefined) { a += raw[i + k]; n++; } return a / n; });
  for (let r = 0; r < CH; r++) for (let c = 0; c < CW; c++) { const q = r * CW + c; if (dd[q] < w + 6) { const n = near(S, xOf(c), yOf(r)), z = sm[Math.min(sm.length - 1, Math.round(n.s / 2))]; if (sd[q] > 0) h[q] = lerp(z, h[q], ss(w, w + 6, dd[q])); } } }
/* the steps' cutting up the red cliff from the landing */
for (let r = 0; r < CH; r++) for (let c = 0; c < CW; c++) { const x = xOf(c), y = yOf(r); if (Math.abs(x + 700) < 1.6 && y > 169 && y < 186) { const q = r * CW + c; h[q] = Math.min(h[q], lerp(1.45, top(-700) + 1.8, clamp((y - 171) / 12, 0, 1))); } }
/* the seams. West: Cumberland's last column, eased out over 45 m; Nine Mile Creek's flat -6 likewise. South: St Peters' and the East Water's -4, which wins the corner */
const west = () => { for (let r = 0; r < CH; r++) { const y = yOf(r), want = y > 1 ? cumCol(y) : -6, q0 = r * CW, d0 = want - h[q0]; if (y > -209) for (let c = 0; c < 100; c++) h[q0 + c] += d0 * (1 - ss(0, 90, c)); } }; west();
for (let c = 0; c < CW; c++) { const q0 = (CH - 1) * CW + c, d0 = -4 - h[q0]; for (let k = 0; k < 40; k++) h[q0 - k * CW] += d0 * (1 - ss(0, 36, k)); }
west();
for (let r = CH - 20; r < CH; r++) { const q0 = r * CW, d0 = lerp(-4, -6, ss(-218.75, -209, yOf(r))) - h[q0]; for (let c = 0; c < 100; c++) h[q0 + c] += d0 * (1 - ss(0, 90, c)); }

/* ---- the ground kinds, one a texel, in the splat order (TerrainSplatSurface.cs) */
const KIND = ['grass', 'marram', 'sand', 'shingle', 'ripple', 'shelf', 'silt', 'dirt', 'marsh', 'sedge', 'foreshore', 'talus', 'ledge', 'rockweed', 'musselbed', 'oysterreef', 'eelgrass', 'irishmoss', 'lawn', 'mud', 'path'], K = Object.fromEntries(KIND.map((k, i) => [k, i]));
const kind = new Uint8Array(N), wob = (x, y, s) => (soft(x / 7, y / 6, s) - .5) * 1.0 + (soft(x / 2.1, y / 1.8, s + 1) - .5) * .5;
const TM = require('../src/terminal.cjs'), nearYard = (x, y, r) => { if (r <= 0) return false; for (let a = 0; a < 8; a++) if (TM.surface(x - 60 + r * Math.cos(a * Math.PI / 4), y - 130 + r * Math.sin(a * Math.PI / 4))) return true; return !!TM.surface(x - 60, y - 130); };
/* two layers of noise laid across each other, so no patch keeps the grid's lines */
const blot = (x, y, sz, s) => { const u = x * .81 + y * .58, v = y * .81 - x * .58; return .6 * soft(u / sz, v / sz, s) + .4 * soft((v * 1.7 + 9) / sz, (u * 1.9) / sz, s + 40); };
const nearHouse = (x, y) => L.HOUSES.some(o => Math.abs(x - o.at[0]) < 12 + 2 * wob(x, y, 61) && Math.abs(y - o.at[1]) < 10 + 2 * wob(y, x, 62));
for (let r = 0; r < CH; r++) { const y = yOf(r); for (let c = 0; c < CW; c++) { const x = xOf(c), q = r * CW + c, z = h[q], d = sd[q], w = wob(x, y, 41), west = x < 0; let k;
  const gx = h[q + (c < CW - 1 ? 1 : 0)] - h[q - (c ? 1 : 0)], gy = h[q - (r ? CW : 0)] - h[q + (r < CH - 1 ? CW : 0)], steep = Math.hypot(gx, gy);          // metres of rise in a metre
  const beach = x > L.BEACH[0] - 14 + 9 * w && x < L.BEACH[1] + 14 + 9 * w && y < 100, hook = !west && x > 396 && inside(L.HOOK, x + 7 * w, y + 7 * wob(y, x, 63)), e = ledgeR(x, y);
  if (e < 1.25 + .2 * w && z > -4.6) k = z > -2.5 + .5 * w ? (blot(x, y, 2.4, 42) > .58 ? 'ledge' : 'rockweed') : blot(x, y, 4, 43) > .52 ? 'irishmoss' : 'ledge';
  else if (d <= 0 && z < -2.2 + .3 * w) { k = 'silt'; const f = L.FISH.find(f => Math.hypot((x - f.at[0]) / f.r[0], (y - f.at[1]) / f.r[1]) < 1 + .34 * w); if (f) k = f.kind === 'eelgrass' && soft(x / 5, y / 4, 44) < .3 ? 'sand' : f.kind === 'shingle' && soft(x / 6, y / 5, 45) < .22 ? 'silt' : f.kind; else if (Math.min(dShip[q] - 35, dFerry[q] - 25) < 0) k = 'mud'; else if (d > -44) k = west ? 'shelf' : 'ripple'; }
  else if (z < 0) k = west ? (blot(x, y, 4.4, 46) > .55 ? 'rockweed' : blot(x, y, 5, 47) > .5 ? 'shingle' : 'shelf') : beach || hook || x > 440 && x < 640 ? 'ripple' : blot(x, y, 4.4, 46) > .64 ? 'rockweed' : 'foreshore';
  else if (z < 1.45 + .25 * w && d < 34) k = west ? (z > .95 + .3 * w ? 'talus' : 'shingle') : beach || hook ? 'sand' : z > .8 + .3 * w ? 'sand' : 'shingle';
  else if (west && Math.abs(x + 700) < 4.5 && y > 171 && y < 189) k = Math.abs(x + 700) < 1.4 + .5 * w ? 'dirt' : 'grass';
  else if (steep > .75 && west) k = 'ledge';
  else if (hook) k = z > 1.1 + .4 * w ? 'marram' : 'sand';
  else if (beach && d < 14 + 6 * w + 13 * ss(L.BEACH[0] - 14, L.BEACH[0] + 34, x) * (1 - ss(L.BEACH[1] - 34, L.BEACH[1] + 14, x))) k = 'marram';
  else if (west ? steep > .3 : d < 9 + 5 * w) k = west ? 'talus' : blot(x, y, 5, 48) > .5 ? 'marram' : 'grass';
  else if (nearHouse(x, y)) k = 'lawn';
  else if (!west && x < 210 && y > 100 && nearYard(x, y, 1.1 + .8 * w)) k = 'dirt';
  else if (west && y > 176 && soft(x / 34, y / 16, 49) > .56) k = 'lawn';
  else if (L.FIELDS.some(f => inside(f.poly, x + 2 * w, y + 2 * w))) k = 'grass';
  else k = L.WOODS.some(f => inside(f.poly, x + 4 * w, y + 4 * w)) && blot(x, y, 5, 50) > .62 ? 'dirt' : 'grass';
  kind[q] = K[k]; } }

/* ---- the files */
const file = (n, b) => { fs.mkdirSync(OUT, { recursive: true }); fs.writeFileSync(path.join(OUT, n), b); return { fileBytes: b.length, fileSha256: P.sha(b) }; };
const code = new Uint16Array(N); let lo = 99, hi = -99; for (let q = 0; q < N; q++) { code[q] = clamp(Math.round((h[q] - LO) / RG * 65535), 0, 65535); const z = LO + RG * code[q] / 65535; if (z < lo) lo = z; if (z > hi) hi = z; }
const H16 = P.encode16({ w: CW, h: CH, c: code }), S16 = P.encode16({ w: CW, h: CH, c: new Uint16Array(N) }), tex = {};
tex.height = { file: 'ground/HarbourMouthSeabed_HeightTex_plan.png', format: `16-bit grey PNG (IHDR, one IDAT, IEND), ${CW} x ${CH}, codes big-endian, filter 0, deflate 9`, decode: 'height = -13 + 25 x code / 65535', ...file('HarbourMouthSeabed_HeightTex_plan.png', H16.png), pixelsSha256: H16.pixels };
tex.still = { file: 'ground/HarbourMouthSeabed_StillTex_plan.png', format: tex.height.format, decode: 'code 0 = no still water; else level = -13 + 25 x code / 65535. This region has no pond: every code is 0', ...file('HarbourMouthSeabed_StillTex_plan.png', S16.png), pixelsSha256: S16.pixels };
'ABCDEF'.split('').forEach((s, n) => { const d = new Uint8Array(N * 4); for (let q = 0; q < N; q++) { const k = kind[q] - n * 4; if (k >= 0 && k < 4) d[q * 4 + k] = 255; } const e = P.encodeRaw8({ w: CW, h: CH, d }), nm = `HarbourMouthSplat${s}.png`; tex['splat' + s] = { file: 'ground/' + nm, format: `8-bit RGBA PNG, ${CW} x ${CH}, filter 0`, decode: 'channels r g b a = ' + [0, 1, 2, 3].map(i => KIND[n * 4 + i] || 'empty').join(', '), ...file(nm, e.png), pixelsSha256: e.pixels }; });
const at = (x, y) => { const c = clamp((x + 950) * 2 - .5, 0, CW - 1.001), r = clamp((219 - y) * 2 - .5, 0, CH - 1.001), i = Math.floor(c), j = Math.floor(r), f = c - i, g = r - j, v = (a, b) => LO + RG * code[Math.min(CH - 1, b) * CW + Math.min(CW - 1, a)] / 65535; return lerp(lerp(v(i, j), v(i + 1, j), f), lerp(v(i, j + 1), v(i + 1, j + 1), f), g); };
const counts = {}; for (let q = 0; q < N; q++) counts[KIND[kind[q]]] = (counts[KIND[kind[q]]] || 0) + 1;
const stats = { texels: N, heightRange: [+lo.toFixed(3), +hi.toFixed(3)], stillTexels: 0, dryM2: Object.fromEntries([['spring_low', -2.2], ['mean', 0], ['spring_high', 2.2]].map(([k, t]) => { let n = 0; for (let q = 0; q < N; q++) if (LO + RG * code[q] / 65535 > t) n++; return [k, n / 4]; })), kindsM2: Object.fromEntries(Object.entries(counts).map(([k, v]) => [k, v / 4])), rule: 'dry: above the tide’s level' };
require('./plan-doc.cjs')({ L, tex, stats, at, file, code, CW, CH, LO, RG, xOf, yOf, sd, cumCol });
console.log(JSON.stringify(stats));

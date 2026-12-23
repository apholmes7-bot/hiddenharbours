'use strict';
/* The headland's edge: where the land ends in a low bank and not in a quay. node shore.cjs <plan> <outDir>
   P.shore = { box: [x0, y0, x1, y1], poly: [[x, y]...] } in metres. The outline is stepped in runs of whole pixels, as the coast kit bends
   its walls; the bank is 2.3 m, the drop of every quay here. Wall and turf lip are coast rig 11's own pictures, called and not copied.
   Writes shore-mask.png (the land), shore-day.png and shore-dusk.png (the bank and the lip, laid over the ground and the water).
   A plan with P.shores instead ([{ name, box }], plan-region.cjs) takes its outline from regionLand.cjs: P.bankAt(x, y) is the bank's height there and
   fall(x, y) how much of it stands, so that a bank runs out into a graded shore. `skin` is
   the wall's: red rock, or soil for a river's cut bank. Those pictures are named shore-<name>-... */
const fs = require('fs'), path = require('path');
const { png, RIGS } = require('./cells.cjs'), plans = require('./plan.cjs'), LIFE = require('./life.cjs');
const X11 = require(path.join(RIGS, 'coast-11/scene11.js')), M = 32;
const [, , key, out, only] = process.argv, P = plans[key], { hash2 } = globalThis.PxLang, RD = Math.round, FL = Math.floor;
fs.mkdirSync(out, { recursive: true });
function shore(S, tag) {
const L = P.shores ? require('./regionLand.cjs') : null, B = S.box.map(v => Math.round(v * M)), W = B[2] - B[0], H = B[3] - B[1], stands = (x, y) => L ? L.fall((x + B[0]) / M, (y + B[1]) / M) : 1, drop = (x, y) => L ? RD(P.bankAt((x + B[0]) / M, (y + B[1]) / M) * 24.5 * (stands(x, y) - L.STAND) / (1 - L.STAND)) : P.drop;
/* the outline, then a ragged step of a few pixels along it, held for runs so that the lip has level ground to hang from */
const { vn } = globalThis.TerrainLight6, rag = (x, y) => (vn(x / 9, y / 7, 43) - .5) * 1.3 + (vn(x / 3.2, y / 2.6, 53) - .5) * .9;          // the ground's own ragged edge (groundRegion.cjs)
const Q = L ? [] : S.poly.map(([x, y]) => [x * M - B[0], y * M - B[1]]), land = new Uint8Array(W * H);
if (L) for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const X = (x + B[0]) / M, Y = (y + B[1]) / M, d = L.sd(X, Y); if (d <= -4 || d > 4) { land[y * W + x] = d > 0 ? 1 : 0; continue; } const f = L.fall(X, Y); land[y * W + x] = d + L.wave(X, Y, f) + rag(x + B[0], y + B[1]) * .3 * Math.max(.2, 1 - f) > 0 ? 1 : 0; }
else for (let y = 0; y < H; y++) { const Y = y + .5 + (hash2(FL((y + B[1]) / 13), 3, 71) - .5) * 7, xs = []; for (let i = 0; i < Q.length; i++) { const a = Q[i], b = Q[(i + 1) % Q.length]; if ((a[1] <= Y) !== (b[1] <= Y)) xs.push(a[0] + (Y - a[1]) / (b[1] - a[1]) * (b[0] - a[0])); } xs.sort((a, b) => a - b); for (let k = 0; k + 1 < xs.length; k += 2) for (let x = Math.max(0, RD(xs[k])); x < Math.min(W, RD(xs[k + 1])); x++) land[y * W + x] = 1; }
/* level runs: every column of a run takes the height of its middle one. A region's shore turns every way: there only an edge that looks south is
   levelled, a run is halved until it rises no more than STEP pixels from end to end, and a shore that has almost run out keeps its own ragged line */
const STEP = 9, BIT = 8, south = (x, y) => y > 0 && y < H && land[(y - 1) * W + x] && !land[y * W + x], next = (x, y) => { for (let d = 0; d < 9; d++) { if (south(x, y + d)) return y + d; if (south(x, y - d)) return y - d; } return -1; };
function level(x0, x1) { const n = x1 - x0, xm = (x0 + x1) >> 1, cut = []; for (let y = 1; y < H; y++) { if (!south(xm, y) || stands(xm, y) < L.STAND) continue; const h = [[xm, y]]; let lo = y, hi = y, ok = true; for (const s of [-1, 1]) for (let x = xm + s, v = y; ok && x >= x0 && x < x1; x += s) { v = next(x, v); if (v < 0) ok = false; else { h.push([x, v]); lo = Math.min(lo, v); hi = Math.max(hi, v); } }
  if (ok && hi - lo <= STEP) cut.push([y, h]); else if (n > 5) return level(x0, xm), level(xm, x1); }
  for (const [y, h] of cut) for (const [x, v] of h) for (let k = Math.min(v, y); k < Math.max(v, y); k++) land[k * W + x] = v < y ? 1 : 0; }
/* no loose bits: a gap or a scrap less than BIT pixels deep in its column goes */
const tidy = () => { for (const v of [0, 1]) for (let x = 0; x < W; x++) for (let y = 0, a = 0; y <= H; y++) if (y === H || land[y * W + x] !== land[a * W + x]) { if (y < H && a && y - a < BIT && land[a * W + x] === v) for (let k = a; k < y; k++) land[k * W + x] = 1 - v; a = y; } };
if (L) { tidy(); for (let x0 = 0, q = 0; x0 < W; q++) { const x1 = Math.min(W, x0 + 12 + FL(hash2(q, 1, 73) * 20)); level(x0, x1); x0 = x1; } tidy(); }
else for (let x0 = 0, q = 0; x0 < W; q++) { const n = 12 + FL(hash2(q, 1, 73) * 20), x1 = Math.min(W, x0 + n), xm = (x0 + x1) >> 1; for (let x = x0; x < x1; x++) if (x !== xm) for (let y = 0; y < H; y++) { const near = land[y * W + xm]; if (near !== land[y * W + x] && y > 0 && y < H - 1) { let edge = 0; for (let d = 1; d < 26; d++) if ((y - d >= 0 && land[(y - d) * W + xm] !== near) || (y + d < H && land[(y + d) * W + xm] !== near)) { edge = 1; break; } if (edge) land[y * W + x] = near; } } x0 = x1; }
/* where the land goes on as a quay or a street, the bank stops: that edge has its own face */
const quay = new Uint8Array(W * H); for (const [a, b, c, d] of P.lands) for (let y = Math.max(0, RD(b * M) - B[1]); y < Math.min(H, RD(d * M) - B[1]); y++) for (let x = Math.max(0, RD(a * M) - B[0]); x < Math.min(W, RD(c * M) - B[0]); x++) { quay[y * W + x] = 1; }
const own = Uint8Array.from(land); for (let i = 0; i < W * H; i++) if (quay[i]) land[i] = 1;
const day = new Uint8ClampedArray(W * H * 4), SKIN = S.skin || 'red', wall = X11.wallOf('new', SKIN, 'S', 'key'), wallE = X11.wallOf('new', SKIN, 'SE', 'key'), lip = X11.lipOf('new'), LINE = 10;
const put = (x, y, s, sx, sy, f) => { if (x < 0 || y < 0 || x >= W || y >= H) return; const i = (sy * s.w + sx) * 4; if (s.d[i + 3] < 128) return; const j = (y * W + x) * 4; for (let c = 0; c < 3; c++) day[j + c] = s.d[i + c] * (f || 1); day[j + 3] = 255; };
/* the bank below every edge that looks south. Its last three rows are wet */
const brow = new Int32Array(W).fill(-1);
for (let x = 0; x < W; x++) for (let y = 1; y < H; y++) if (land[(y - 1) * W + x] && !land[y * W + x] && !quay[(y - 1) * W + x]) { const X = x + B[0], D = drop(x, y), full = D >= 14; let slope = 0; if (D < 4) continue; for (let d = 1; d < 40; d++) if (x + d < W && land[(y - 1 - 6) * W + x + d] === 0) { slope = 1; break; } const s = slope ? wallE : wall; for (let v = 0; v < D; v++) if (y + v < H && !land[(y + v) * W + x]) put(x, y + v, s, ((X % s.w) + s.w) % s.w, (v + 24) % s.h, v > D - 4 ? .55 : v > D - 12 + 4 * hash2(FL(X / 7), 5, 75) ? .74 : 1); brow[x] = y; for (let v = 0; full && v < Math.min(lip.h, D + LINE - 10); v++) { const Y = y - LINE + v; if (Y >= 0 && Y < H && (v < LINE || !land[Y * W + x])) put(x, Y, lip, ((X + 300) % lip.w + lip.w) % lip.w, v); } }
/* an edge that looks east or west shows no face, only the turf's own rim and a line of its shade on the water */
for (let y = 0; y < H; y++) for (let x = 1; x < W; x++) { const a = land[y * W + x - 1], b = land[y * W + x]; if (a === b || quay[y * W + x - 1] || quay[y * W + x] || (L && stands(x, y) < L.STAND)) continue; const s = a ? 1 : -1, x0 = a ? x : x - 1, w = Math.min(2 + FL(hash2(FL((y + B[1]) / 5), 7, 77) * 4), RD(drop(x, y) / 5)); for (let k = 0; k < w; k++) { const X = x0 + s * k, j = (y * W + X) * 4; if (X < 0 || X >= W || day[j + 3] || land[y * W + X]) continue; const c = k < w - 1 ? [96, 58, 42] : [52, 40, 38]; day[j] = c[0]; day[j + 1] = c[1]; day[j + 2] = c[2]; day[j + 3] = 255; } }
const mask = new Uint8ClampedArray(W * H * 4); for (let i = 0; i < W * H; i++) if (own[i] && (!L || stands(i % W, FL(i / W)) >= L.STAND)) mask[i * 4 + 3] = 255;
fs.writeFileSync(path.join(out, tag + '-mask.png'), png(W, H, mask)); fs.writeFileSync(path.join(out, tag + '-day.png'), png(W, H, day)); fs.writeFileSync(path.join(out, tag + '-dusk.png'), png(W, H, LIFE.duskMap(day)));
console.log(tag, W, H); }
if (P.shores) { for (const s of P.shores) if (!only || only === s.name) shore(s, 'shore-' + s.name); } else shore(P.shore, 'shore');

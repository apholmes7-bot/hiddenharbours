'use strict';
/* pieces.cjs: the first line. Six pieces a pair of hands could build in a shed, and the goods that ride on them.
   Goods run left to right (+e) when the show face looks south. Every working top lies at TOP, so a tray slides from piece to piece. */
const { bag, face, box, bar, drum, stamp } = require('./draw.cjs');
const TOP = 0.72, PI = Math.PI;
const hsh = (i, j, s) => { let n = (i * 73856093) ^ (j * 19349663) ^ ((s || 1) * 83492791); n = (n ^ (n >>> 13)) * 1274126177 | 0; return ((n ^ (n >>> 16)) >>> 0) / 4294967296; };
const mod = (a, b) => ((a % b) + b) % b;
/* planks: seams every `w` along one axis, a tone up or down from plank to plank */
const planks = (axis, w, s) => (e, n, z) => { const u = [e, n, z][axis] + 9, i = Math.floor(u / w); return u - i * w < 0.036 ? -1 : hsh(i, 3, s) > 0.72 ? 1 : 0; };

// ---- goods -------------------------------------------------------------------------------------------------------------------------------
const CLAM = [['.334.', '34443', '23332', '.111.'], ['.433.', '33443', '22332', '.111.'], ['.343.', '33332', '12221', '.111.']], FLAT = ['.44.', '4444', '2222'];
const clam = (C, e, n, z, mat, k) => stamp(C, e, n, z, CLAM[k % 3], mat);
const laid = (C, e, n, z) => stamp(C, e, n, z, FLAT, 'wfClam');
/* clams heaped inside a rectangle: a bed, then a second layer that leaves the edge free */
function heap(C, e0, e1, n0, n1, z, mat, s, layers) { for (let l = 0; l < (layers || 2); l++) { const a = l * 0.08, de = 0.165, dn = 0.16; const L = e1 - e0 - 2 * a - 0.14, D2 = n1 - n0 - 2 * a - 0.05, R = Math.max(1, Math.floor(D2 / dn + 1e-6)); for (let r = 0; r <= R; r++) { const K = Math.max(1, Math.floor(L / de + 1e-6)) - (r % 2), n = (n0 + n1) / 2 - 0.02 + (R / 2 - r) * dn; for (let q = 0; q <= K; q++) { const e = (e0 + e1) / 2 + (q - K / 2) * de; const i = Math.round(e * 100), j = Math.round(n * 100) + l * 7; clam(C, e + (hsh(i, j, s) - 0.5) * 0.03, n, z + l * 0.07, mat, Math.floor(hsh(j, i, s) * 3)); } } } }
/* the line's own flat tray, 0.60 x 0.44 x 0.12: two hands wide, narrower than the belt */
function tray(C, e, n, z, load) { const w = 0.30, d = 0.22, t = 0.04, zt = z + 0.12, m = 'wfTimber';
  box(C, e - w, e + w, n - d, n - d + t, z, zt, m); box(C, e - w, e + w, n + d - t, n + d, z, zt, m); box(C, e - w, e - w + t, n - d, n + d, z, zt, m); box(C, e + w - t, e + w, n - d, n + d, z, zt, m);
  face(C, [[e - w, n - d, z + 0.02], [e + w, n - d, z + 0.02], [e + w, n + d, z + 0.02], [e - w, n + d, z + 0.02]], m, { b: -2 });
  if (load) heap(C, e - w + 0.04, e + w - 0.04, n - d + 0.06, n + d - 0.05, z + 0.05, load === 'muddy' ? 'wfMud' : 'wfClam', 5, 2); }
/* one packed layer: clams in straight rows on a bed of rockweed, on a thin board */
function layer(C, e, n, z, w, d, part) { box(C, e - w, e + w, n - d, n + d, z, z + 0.04, 'wfWeed', { b: 0, bs: { top: -1 } }); const k = Math.round(2 * w / 0.17), r = Math.round(2 * d / 0.165); for (let j = 0; j < r; j++) for (let i = 0; i < k; i++) if (!part || j * k + i < part * k * r) laid(C, e - w + (i + 0.5) * 2 * w / k, n + d - (j + 0.72) * 2 * d / r, z + 0.04); }
/* the clam crate: the lobster crate's length, width, wood and rope handles, 0.46 m deep, with four gaps in its boards. One layer of clams
   stands behind each gap, so the crate shows from outside how full it is. fill 0 to 4; shut puts the lid on */
const CR = { w: 0.45, d: 0.30, h: 0.46, t: 0.04, gaps: [0.065, 0.165, 0.265, 0.365] };
function crate(C, e, n, z, fill, shut) { const { w, d, h, t } = CR, inG = (q) => CR.gaps.findIndex((g) => q - z >= g && q - z < g + 0.045), m = 'wfWood';
  const side = (len, mid, along) => (a, b, q) => { const u = along ? b - mid : a - mid, g = inG(q); if (!along && Math.abs(u) > len - 0.05) return 1; if (along && Math.abs(u) <= 0.1 && q - z > 0.24 && q - z < 0.35) return ['hfTwine', 4]; if (g < 0 || Math.abs(u) > len - 0.06) return 0; return g < fill ? ['wfClam', 3] : [m, 0]; };
  const P = { s: side(w, e, false), n: side(w, e, false), w: side(d, n, true), e: side(d, n, true) }, wall = (a, b, c, f) => box(C, a, b, c, f, z, z + h, m, { paint: P });
  wall(e - w, e + w, n - d, n - d + t); wall(e - w, e + w, n + d - t, n + d); wall(e - w, e - w + t, n - d, n + d); wall(e + w - t, e + w, n - d, n + d);
  if (shut) { box(C, e - w, e + w, n - d, n + d, z + h, z + h + 0.04, m, { bs: { top: 1 }, paint: { top: (a, b) => mod(b - n + d, 0.15) < 0.045 && Math.abs(b - n) < d - 0.03 ? -2 : 0 } }); for (const x of [-0.28, 0.28]) box(C, e + x - 0.045, e + x + 0.045, n - d, n + d, z + h + 0.04, z + h + 0.075, 'wfTimber'); return; }
  face(C, [[e - w + t, n - d + t, z + 0.02], [e + w - t, n - d + t, z + 0.02], [e + w - t, n + d - t, z + 0.02], [e - w + t, n + d - t, z + 0.02]], m, { b: -3 });
  if (fill) layer(C, e, n, z + CR.gaps[fill - 1] - 0.03 + (fill === 4 ? 0.02 : 0), w - t, d - t); }

// ---- belt ----------------------------------------------------------------------------------------------------------------------------------
const FR = 8, PITCH = 0.5, HALF = 0.30, RAIL = 0.38, PAINT = 'tvSage';
/* arrowheads sewn on the canvas: s metres along, t across. Two a square; eight pictures carry one to the place of the next */
const canvas = (s, t, f) => mod(s + Math.abs(t) * 0.9 - f / FR * PITCH - 0.32, PITCH) < 0.16 && Math.abs(t) < 0.21 ? ['tvCloth', 3] : Math.abs(t) > 0.262 ? ['wfBelt', 2] : ['wfBelt', 3];
const leg = (C, e, n) => { bar(C, [e, n, TOP - 0.12], [e, n + Math.sign(n) * 0.05, 0], 0.075, 'wfTimber'); };
const axle = (C, a, b, z) => { bar(C, a.concat(z), b.concat(z), 0.07, 'hfStove', { b: 1 }); };
function belt(kind, f) { const C = bag(), z1 = TOP, z0 = TOP - 0.15, E = 0.5 + 1 / 64;
  if (kind === 'straight' || kind === 'end') { const x1 = kind === 'end' ? 0.30 : E;
    for (const s of [-1, 1]) { const a = s < 0 ? -RAIL : HALF, b = s < 0 ? -HALF : RAIL; box(C, -E, kind === 'end' ? 0.5 : E, a, b, z0, z1, PAINT, { paint: { s: bolts, n: bolts } }); leg(C, 0, s * 0.33); }
    face(C, [[-E, -HALF, z1], [x1, -HALF, z1], [x1, HALF, z1], [-E, HALF, z1]], 'wfBelt', { paint: (e, n) => canvas(e, n, f) }); box(C, -E, x1, -HALF, HALF, z0 + 0.03, z1 - 0.01, 'wfBelt', { b: -1, skip: ['top'] });
    bar(C, [0, -0.33, 0.2], [0, 0.33, 0.2], 0.06, 'wfTimber'); axle(C, [0, -0.5], [0, 0.5], 0.46);
    if (kind === 'end') { box(C, 0.30, 0.38, -HALF, HALF, z0, z1 - 0.02, 'hfSteel', { b: -1 }); box(C, 0.38, 0.5, -HALF, HALF, z1 - 0.05, z1, 'wfTimber'); box(C, 0.44, 0.5, -RAIL, RAIL, z0, z1 + 0.09, 'tvRed'); for (const s of [-1, 1]) leg(C, 0.4, s * 0.33); }
    return C; }
  // a corner: in from the west, out to the north (left) or the south (right), round a post that stands in the corner between
  const m = kind === 'left' ? 1 : -1, cx = -0.5, cy = 0.5 * m, N = 10, at = (r, i, z) => { const a = i / N * PI / 2; return [cx + Math.sin(a) * r, cy - m * Math.cos(a) * r, z]; };
  const top = (e, n) => { const x = e - cx, y = (cy - n) * m, r = Math.hypot(x, y), t = r - 0.5; if (Math.abs(t) > RAIL) return null; if (Math.abs(t) > HALF) return [PAINT, 4]; const s = Math.atan2(Math.max(-0.02, x), Math.max(-0.02, y)) / (PI / 2); return canvas(s - 0.5, t, f); };
  face(C, [[-E, -E, z1], [E, -E, z1], [E, E, z1], [-E, E, z1]], PAINT, { mask: true, paint: (e, n) => (m > 0 ? e < 0.5 + 1 / 64 && n > -0.5 : n < 0.5) ? top(e, n) : null });
  for (const r of [0.5 - RAIL, 0.5 - HALF, 0.5 + HALF, 0.5 + RAIL]) for (let i = 0; i < N; i++) face(C, [at(r, i, z0), at(r, i + 1, z0), at(r, i + 1, z1), at(r, i, z1)], PAINT);
  for (const q of [[-0.5 - 0.0156, 0], [0, 1]]) { const v = q[1] ? [[-RAIL, cy], [RAIL, cy], [RAIL, cy], [-RAIL, cy]] : [[-E, -RAIL], [-E, RAIL], [-E, RAIL], [-E, -RAIL]]; face(C, v.map((p, i) => [p[0], p[1], i < 2 ? z0 : z1 - 0.01]), 'wfBelt', { b: -1 }); }
  leg(C, 0.03, -0.33 * m * 0.9); leg(C, -0.32, 0.33 * m); leg(C, 0.33, 0.3 * m); bar(C, [0.33, 0.3 * m, 0.2], [0.03, -0.3 * m, 0.2], 0.06, 'wfTimber'); return C; }
const bolts = (e, n, z) => Math.abs(mod(e + 0.125, 0.25) - 0.125) < 0.036 && Math.abs(z - TOP + 0.075) < 0.042 ? ['hfStove', 3] : 0;

// ---- wash trough ----------------------------------------------------------------------------------------------------------------------------
function trough(state) { const C = bag(), w = 0.90, d = 0.42, z0 = 0.42, z1 = 0.86, t = 0.05, zin = 'hfSteel', LIP = 0.62;
  for (const e of [-0.78, 0.0, 0.70]) for (const n of [-0.34, 0.34]) box(C, e - 0.045, e + 0.045, n - 0.045, n + 0.045, 0, z0, 'wfTimber');
  for (const n of [-0.34, 0.34]) box(C, -0.78, 0.70, n - 0.03, n + 0.03, 0.14, 0.2, 'wfTimber');
  const hoop = (a) => (e, n, z) => { const u = a ? n : e; return z > z1 - 0.045 ? 1 : Math.abs(mod(u + 0.3, 0.6) - 0.3) < 0.035 ? -1 : 0; }, P = { s: hoop(0), n: hoop(0), w: hoop(1), e: hoop(1) };
  box(C, -w, LIP, -d, -d + t, z0, z1, zin, { paint: P }); box(C, -w, LIP, d - t, d, z0, z1, zin, { paint: P }); box(C, -w, -w + t, -d, d, z0, z1, zin, { paint: P });
  // the drain board: out of the water, up over the lip, onto the belt
  const slat = (e, n) => mod(n + 0.045, 0.13) < 0.045 ? -2 : 0; for (const n of [-1, 1]) { const a = n < 0 ? -d : d - t, b = a + t; box(C, LIP - 0.01, 0.98, a + (n < 0 ? 0.06 : 0) - (n > 0 ? 0.06 : 0), b + (n < 0 ? 0.06 : 0) - (n > 0 ? 0.06 : 0), TOP - 0.12, TOP + 0.05, 'wfTimber'); }
  face(C, [[LIP - 0.32, -0.33, 0.70], [LIP, -0.33, 0.80], [LIP, 0.33, 0.80], [LIP - 0.32, 0.33, 0.70]], 'wfTimber', { paint: slat }); face(C, [[LIP, -0.33, 0.80], [1.0, -0.33, TOP], [1.0, 0.33, TOP], [LIP, 0.33, 0.80]], 'wfTimber', { paint: slat, b: 1 });
  box(C, LIP - 0.02, LIP + 0.03, -d, d, z0, 0.78, zin, { b: -1 }); box(C, 0.93, 1.0, -0.33, 0.33, TOP - 0.1, TOP - 0.01, 'wfTimber');
  const inside = [[-w + t, -d + t], [LIP, -d + t], [LIP, d - t], [-w + t, d - t]], wat = { full: ['wfWater', 3, 5], muddy: ['wfMudWater', 2, 4], rinsed: ['wfCloud', 3, 5] }[state], zw = state === 'empty' ? z0 + 0.06 : 0.75;
  /* light on the water: short strokes, level on the screen at every heading */
  const glint = (x, y) => { const r = Math.floor(y / 5); return mod(y, 5) === 2 && mod(x + r * 9, 21) < 7; };
  face(C, inside.map((p) => [...p, zw]), zin, { b: -1, paint: (e, n, z, x, y) => wat ? [wat[0], glint(x, y) ? wat[2] : wat[1]] : mod(e + 0.05, 0.3) < 0.05 ? -1 : 0 });
  if (state === 'muddy') heap(C, -0.80, 0.12, -0.26, 0.30, zw - 0.01, 'wfMud', 3, 2);
  if (state === 'rinsed') { heap(C, 0.28, 0.66, -0.26, 0.28, 0.76, 'wfClam', 4, 2); heap(C, -0.10, 0.28, -0.24, 0.24, zw - 0.01, 'wfClam', 9, 1); }
  // the standpipe at the back, its tap over the water; it runs only while there is mud to move
  bar(C, [-0.45, 0.45, 0], [-0.45, 0.45, 1.36], 0.075, 'hfStove', { b: 1 }); bar(C, [-0.45, 0.47, 1.34], [-0.45, 0.20, 1.34], 0.075, 'hfStove', { b: 1 }); box(C, -0.49, -0.41, 0.17, 0.25, 1.2, 1.36, 'tvBrass', { b: 1 }); bar(C, [-0.55, 0.31, 1.43], [-0.35, 0.31, 1.43], 0.07, 'tvRed', { b: 1 });
  if (state === 'muddy') box(C, -0.485, -0.415, 0.18, 0.25, zw, 1.2, 'wfWater', { b: 2 });
  // a scrubbing brush on the near rim
  if (state !== 'full') { box(C, -0.28, -0.02, -0.44, -0.35, z1, z1 + 0.05, 'wfTimber', { b: 1 }); } return C; }

// ---- packing table ---------------------------------------------------------------------------------------------------------------------------
function table(state) { const C = bag(), w = 0.97, d = 0.44; for (const e of [-0.86, 0.86]) for (const n of [-0.34, 0.34]) box(C, e - 0.05, e + 0.05, n - 0.05, n + 0.05, 0, TOP - 0.06, 'wfTimber');
  box(C, -0.86, 0.86, -0.34, 0.34, 0.2, 0.25, 'wfTimber', { b: -1 }); box(C, -w, w, -d, d, TOP - 0.07, TOP, 'wfTimber', { bs: { top: 1 }, paint: { top: planks(1, 0.22, 2) } }); box(C, -0.86, 0.86, -0.37, -0.31, TOP - 0.2, TOP - 0.07, PAINT); box(C, -0.86, 0.86, 0.31, 0.37, TOP - 0.2, TOP - 0.07, PAINT);
  for (let i = 0; i < 2; i++) tray(C, -0.42, 0, 0.25 + i * 0.12, null);                                                      // empty trays below
  drum(C, 0.42, 0.02, 0.2, 0.25, 0.5, 10, 'hfSteel', { top: 'wfWeed' });                                                      // a pail of rockweed below
  box(C, -w, w, 0.38, 0.44, TOP, TOP + 0.10, PAINT);                                                                         // a low board along the back, so nothing slides off
  drum(C, -0.04, 0.26, 0.075, TOP, TOP + 0.13, 8, 'hfTwine', { b: 1 }); box(C, -0.14, 0.02, -0.30, -0.22, TOP, TOP + 0.04, 'tvRed', { b: 1 }); // twine, and a knife's red handle
  if (state === 'work') { tray(C, -0.6, -0.04, TOP, 'rinsed'); layer(C, 0.52, -0.04, TOP, 0.34, 0.24, 0.5); } if (state === 'packed') { tray(C, -0.6, -0.04, TOP, null); layer(C, 0.52, -0.04, TOP, 0.34, 0.24); } return C; }

// ---- crate stand -------------------------------------------------------------------------------------------------------------------------------
const STAND = TOP - CR.h;
function stand(state) { const C = bag(); for (const e of [-0.38, 0.38]) { for (const n of [-0.30, 0.30]) box(C, e - 0.05, e + 0.05, n - 0.05, n + 0.05, 0, STAND - 0.06, 'wfTimber'); box(C, e - 0.05, e + 0.05, -0.40, 0.40, STAND - 0.07, STAND, 'wfTimber', { bs: { top: 1 } }); }
  for (const n of [-0.24, 0, 0.24]) box(C, -0.46, 0.46, n - 0.05, n + 0.05, STAND - 0.06, STAND, 'wfTimber', { bs: { top: 1 } }); for (const s of [-1, 1]) box(C, -0.47, 0.47, s < 0 ? -0.40 : 0.34, s < 0 ? -0.34 : 0.40, STAND - 0.07, STAND + 0.07, PAINT);
  if (state !== 'none') crate(C, 0, 0, STAND, state === 'shut' ? 4 : +state, state === 'shut'); return C; }

// ---- crank ----------------------------------------------------------------------------------------------------------------------------------------
/* a weight on a rope: wind it up and it pulls the belts for a while, like a tall clock. drop 0 wound, 1 half, 2 run down; a: eighths of a turn */
function crank(drop, a) { const C = bag(), m = 'wfTimber', zt = 2.0, X = 0.36, w = [1.28, 0.74, 0.12][drop];
  for (const e of [-X, X]) { box(C, e - 0.06, e + 0.06, -0.42, 0.42, 0, 0.09, m); box(C, e - 0.05, e + 0.05, -0.02, 0.10, 0.09, zt, m); bar(C, [e, -0.36, 0.09], [e, 0.02, 0.62], 0.07, m, { b: -1 }); bar(C, [e, 0.40, 0.09], [e, 0.06, 0.62], 0.07, m, { b: -1 }); }
  box(C, -X - 0.1, X + 0.1, -0.05, 0.13, zt, zt + 0.1, PAINT); box(C, -X, X, 0.0, 0.08, 0.02, 0.09, m);
  const we = -0.19, wn = 0.04; box(C, we - 0.035, we + 0.035, -0.02, 0.1, zt - 0.14, zt, 'hfStove', { b: 1 });                                       // the block under the beam
  bar(C, [we, wn, w + 0.42], [we, wn, zt - 0.1], 0.036, 'hfTwine', { b: 2 }); box(C, we - 0.14, we + 0.14, wn - 0.18, wn + 0.18, w, w + 0.36, 'hfStove', { b: 1, paint: { s: ring, n: ring, w: ring, e: ring } }); box(C, we - 0.05, we + 0.05, wn - 0.05, wn + 0.05, w + 0.36, w + 0.45, 'tvBrass');
  function ring(e, n, z) { const q = z - w; return q > 0.13 && q < 0.22 ? ['tvRed', 3] : 0; }
  const cz = 1.02, ce = 0.21, cn = -0.20, R = 0.23; bar(C, [ce, -0.24, cz], [ce, 0.2, cz], 0.08, 'hfStove', { b: 1 }); box(C, ce - 0.09, ce + 0.09, -0.04, 0.14, cz - 0.09, cz + 0.09, 'wfTimber'); bar(C, [ce, 0.04, cz], [we + 0.04, wn, zt - 0.12], 0.036, 'hfTwine', { b: 2 }); box(C, -X, X, 0.13, 0.19, cz - 0.05, cz + 0.05, m, { b: -1 });
  const P = (r, k, n) => [ce + Math.sin(k) * r, n, cz + Math.cos(k) * r], th = a * PI / 4; for (let i = 0; i < 12; i++) bar(C, P(R, i / 12 * 2 * PI, cn), P(R, (i + 1) / 12 * 2 * PI, cn), 0.075, 'tvRed', { b: 1 }); for (let i = 0; i < 2; i++) bar(C, P(R, th + i * PI / 2, cn), P(R, th + i * PI / 2 + PI, cn), 0.055, 'tvRed', { b: 0 });
  bar(C, P(R, th, cn), P(R, th, cn - 0.17), 0.085, 'tvPine', { b: 2 });
  bar(C, [ce, 0.17, cz], [ce, 0.17, 0.46], 0.06, 'tvLeather', { b: 0 }); bar(C, [0, -0.02, 0.46], [0, 0.5, 0.46], 0.07, 'hfStove', { b: 1 }); bar(C, [-X, 0.17, 0.46], [X, 0.17, 0.46], 0.07, 'hfStove', { b: 1 }); return C; }
const crankGrip = (a) => [0.21 + Math.sin(a * PI / 4) * 0.23, -0.33, 1.02 + Math.cos(a * PI / 4) * 0.23];

// ---- the clipboard --------------------------------------------------------------------------------------------------------------------------------
const sheetInk = (u, v) => Math.abs(u) > 0.115 || v < 0.035 || v > 0.33 ? ['tvOak', 3] : Math.abs(u) < 0.075 && v > 0.285 ? ['hfSteel', 4] : Math.abs(u) < 0.085 && ((v > 0.20 && v < 0.24) || (v > 0.115 && v < 0.155 && u < 0.03)) ? ['tvInk', 4] : ['tvPaper', 4];
/* hung: the board on its nail, its foot at z */
function hung(C, n, z) { box(C, -0.15, 0.15, n - 0.03, n, z, z + 0.37, 'tvOak', { paint: { s: (e, b, q) => sheetInk(e, q - z) } }); }
function nail(post, on) { const C = bag(), n = post ? -0.06 : 0, z = 1.0; if (post) { box(C, -0.06, 0.06, -0.06, 0.06, 0, 1.62, 'wfTimber'); box(C, -0.28, 0.28, -0.05, 0.05, 0, 0.08, 'wfTimber'); box(C, -0.05, 0.05, -0.28, 0.28, 0, 0.08, 'wfTimber'); }
  box(C, -0.22, 0.22, n - 0.04, n, z - 0.02, z + 0.52, PAINT, { b: 0 }); if (on) hung(C, n - 0.05, z + 0.03); bar(C, [0, n - 0.04, z + 0.43], [0, n - 0.12, z + 0.45], 0.065, 'hfStove', { b: 0 }); return C; }
/* in the hand: read lying back, its foot toward the reader, who looks the way the show face looks. Origin: between the two hands */
function held() { const C = bag(), a = 62 * PI / 180, at = (u, v) => [u, 0.13 - v * Math.cos(a), -0.06 + v * Math.sin(a)]; const q = (d) => [[-0.15, 0], [0.15, 0], [0.15, 0.37], [-0.15, 0.37]].map((p) => { const r = at(...p); r[2] -= d; return r; });
  face(C, q(0), 'tvOak', { paint: (e, n) => sheetInk(e, (0.13 - n) / Math.cos(a)) }); face(C, q(0.03), 'tvOak', { b: 1 }); const A = q(0), B = q(0.03); for (let i = 0; i < 4; i++) face(C, [B[i], B[(i + 1) % 4], A[(i + 1) % 4], A[i]], 'tvOak'); return C; }
const solo = (fn) => { const C = bag(); fn(C); return C; };

// ---- the list ----------------------------------------------------------------------------------------------------------------------------------------
const seq = (n, f) => Array.from({ length: n }, (_, i) => f(i));
const S1 = (e, n, f, what) => ({ e, n, face: f, what });   // a place to stand, in the piece's own metres, and the way one looks from there
const beltP = (kind, name, out) => ({ name, squares: [1, 1], h: TOP, group: 'piece', states: seq(FR, (f) => ({ key: 'run' + f, make: () => belt(kind, f) })), clips: { still: { frames: ['run0'] }, run: { frames: seq(FR, (f) => 'run' + f), ms: 125, loop: true, note: 'a tray moves 0.0625 m a frame, 0.5 m a second' } }, goods: { in: [{ e: -0.5, n: 0, z: TOP, from: 'W' }], out }, stands: [S1(0, -0.8, 'N', 'lift a tray on or off'), S1(0, 0.8, 'S', 'lift a tray on or off')], hands: [], solid: 'whole' });
const PIECES = {
  beltStraight: beltP('straight', 'Belt, straight', [{ e: 0.5, n: 0, z: TOP, to: 'E' }]),
  beltLeft: Object.assign(beltP('left', 'Belt, corner to the left', [{ e: 0, n: 0.5, z: TOP, to: 'N' }]), { stands: [S1(0, -0.8, 'N', 'lift a tray on or off')] }),
  beltRight: Object.assign(beltP('right', 'Belt, corner to the right', [{ e: 0, n: -0.5, z: TOP, to: 'S' }]), { stands: [S1(0, 0.8, 'S', 'lift a tray on or off')] }),
  beltEnd: Object.assign(beltP('end', 'Belt, end', []), { goods: { in: [{ e: -0.5, n: 0, z: TOP, from: 'W' }], out: [], rest: { e: 0.12, n: 0, z: TOP } }, stands: [S1(0, -0.8, 'N', 'lift a tray off'), S1(0, 0.8, 'S', 'lift a tray off'), S1(0.8, 0, 'W', 'lift a tray off')] }),
  washTrough: { name: 'Wash trough', squares: [2, 1], h: 1.46, group: 'piece', states: ['empty', 'full', 'muddy', 'rinsed'].map((k) => ({ key: k, make: () => trough(k) })), goods: { in: [{ e: -0.4, n: -0.42, z: 0.86, from: 'S', what: 'muddy clams tipped in' }], out: [{ e: 1.0, n: 0, z: TOP, to: 'E', what: 'rinsed clams' }] }, stands: [S1(-0.3, -0.8, 'N', 'wash')], hands: [{ e: -0.5, n: -0.40, z: 0.86, what: 'left hand on the rim' }, { e: -0.1, n: -0.40, z: 0.86, what: 'right hand on the rim' }, { e: -0.45, n: 0.31, z: 1.43, what: 'the tap' }], solid: 'whole' },
  packingTable: { name: 'Packing table', squares: [2, 1], h: 0.85, group: 'piece', states: ['empty', 'work', 'packed'].map((k) => ({ key: k, make: () => table(k) })), goods: { in: [{ e: -1.0, n: 0, z: TOP, from: 'W', what: 'a tray of rinsed clams' }], out: [{ e: 1.0, n: 0, z: TOP, to: 'E', what: 'a packed layer' }] }, stands: [S1(0, -0.8, 'N', 'pack')], hands: [{ e: -0.2, n: -0.30, z: TOP, what: 'left hand' }, { e: 0.25, n: -0.30, z: TOP, what: 'right hand' }], solid: 'whole' },
  crateStand: { name: 'Crate stand', squares: [1, 1], h: 0.8, group: 'piece', states: ['none', '0', '1', '2', '3', '4', 'shut'].map((k) => ({ key: k === 'none' || k === 'shut' ? k : 'fill' + k, make: () => stand(k) })), goods: { in: [{ e: -0.5, n: 0, z: TOP, from: 'W', what: 'a packed layer' }], out: [{ e: 0, n: -0.4, z: STAND, to: 'S', what: 'the packed crate, lifted off' }], rest: { e: 0, n: 0, z: STAND } }, stands: [S1(0, -0.8, 'N', 'fill, shut, lift off')], hands: [{ e: -0.45, n: 0, z: STAND + 0.3, what: 'rope handle' }, { e: 0.45, n: 0, z: STAND + 0.3, what: 'rope handle' }], solid: 'whole' },
  crank: { name: 'Crank and weight', squares: [1, 1], h: 2.1, group: 'piece', states: ['wound', 'half', 'down'].flatMap((k, d) => seq(8, (a) => ({ key: k + a, make: () => crank(d, a) }))), clips: { wind: { ms: 90, note: 'frames 0 to 7: the wheel turns to the right; at the top of a wind the weight goes up one step' }, unwind: { ms: 125, note: 'frames 7 to 0 while the belts run' } }, goods: { in: [], out: [] }, power: { e: 0, n: 0.5, z: 0.46, to: 'N', what: 'its shaft meets the axle under the belt behind it' }, stands: [S1(0.21, -0.75, 'N', 'wind')], hands: seq(8, (a) => { const g = crankGrip(a); return { e: +g[0].toFixed(3), n: g[1], z: +g[2].toFixed(3), what: 'handle, frame ' + a }; }), solid: 'whole' },
  nailPost: { name: 'Clipboard nail, on a post', squares: [1, 1], h: 1.62, group: 'piece', states: [{ key: 'bare', make: () => nail(true, false) }, { key: 'hung', make: () => nail(true, true) }], goods: { in: [], out: [] }, stands: [S1(0, -0.55, 'N', 'take or hang up the clipboard')], hands: [{ e: 0, n: -0.13, z: 1.30, what: 'the clipboard' }], solid: [-0.1, 0.1, -0.1, 0.1] },
  nailWall: { name: 'Clipboard nail, on a wall or a building post', squares: [0, 0], h: 1.52, group: 'wall', states: [{ key: 'bare', make: () => nail(false, false) }, { key: 'hung', make: () => nail(false, true) }], goods: { in: [], out: [] }, stands: [S1(0, -0.5, 'N', 'take or hang up the clipboard')], hands: [{ e: 0, n: -0.07, z: 1.30, what: 'the clipboard' }], solid: 'none' },
  clipboardHeld: { name: 'Clipboard in the hand', group: 'held', states: [{ key: 'held', make: held }], hands: [{ e: 0.15, n: 0.05, z: -0.02, what: 'left thumb' }, { e: -0.15, n: 0.05, z: -0.02, what: 'right thumb' }], solid: 'none' },
  trayGoods: { name: 'Tray', group: 'goods', size: [0.60, 0.44, 0.12], states: [['bare', null], ['muddy', 'muddy'], ['rinsed', 'rinsed']].map(([k, l]) => ({ key: k, make: () => solo((C) => tray(C, 0, 0, 0, l)) })), solid: 'none' },
  packedLayer: { name: 'Packed layer', group: 'goods', size: [0.68, 0.48, 0.04], states: [{ key: 'half', make: () => solo((C) => layer(C, 0, 0, 0, 0.34, 0.24, 0.5)) }, { key: 'whole', make: () => solo((C) => layer(C, 0, 0, 0, 0.34, 0.24)) }], solid: 'none' },
  clamCrate: { name: 'Clam crate, on the floor or carried', group: 'goods', size: [0.90, 0.60, 0.46], states: ['0', '1', '2', '3', '4', 'shut'].map((k) => ({ key: k === 'shut' ? k : 'fill' + k, make: () => solo((C) => crate(C, 0, 0, 0, k === 'shut' ? 4 : +k, k === 'shut')) })), hands: [{ e: -0.45, n: 0, z: 0.3, what: 'rope handle' }, { e: 0.45, n: 0, z: 0.3, what: 'rope handle' }], solid: 'whole' },
};
module.exports = { PIECES, TOP, STAND, CR, FR, tray, canvas, bolts, planks, hsh, mod, S1, seq };

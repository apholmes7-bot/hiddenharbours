'use strict';
/* bed.cjs: one sea floor for the whole world. Every new region samples the same sum, so two new regions always meet; beside a region that
   already has heights, the sum is bent to that region's own edge. Heights are metres about mean sea; the tide is 2.2 up and 2.2 down. */
const { R } = require('../world.cjs'), F = require('./frame.cjs'), L = require('./land.cjs'), K = require('./known.cjs'), { ss, soft } = L;
const STEP = 10, W = Math.round((L.X1 - L.X0) / STEP) + 1, H = Math.round((L.Y1 - L.Y0) / STEP) + 1;
/* ---------------------------------------------------------------- how far from the nearest shore: + over water, - inside the land */
function edt(f, n, m) { const INF = 1e12, d = new Float64Array(n * m), v = new Int32Array(Math.max(n, m)), z = new Float64Array(Math.max(n, m) + 1);
  const one = (get, set, len) => { let k = 0; v[0] = 0; z[0] = -INF; z[1] = INF; for (let q = 1; q < len; q++) { let s; do { const p = v[k]; s = ((get(q) + q * q) - (get(p) + p * p)) / (2 * q - 2 * p); } while (s <= z[k] && --k >= 0); k++; v[k] = q; z[k] = s; z[k + 1] = INF; } k = 0; const o = new Float64Array(len); for (let q = 0; q < len; q++) { while (z[k + 1] < q) k++; o[q] = (q - v[k]) ** 2 + get(v[k]); } for (let q = 0; q < len; q++) set(q, o[q]); };
  for (let i = 0; i < n * m; i++) d[i] = f[i] ? 0 : 1e9; for (let x = 0; x < n; x++) one(q => d[q * n + x], (q, o) => { d[q * n + x] = o; }, m); for (let y = 0; y < m; y++) one(q => d[y * n + q], (q, o) => { d[y * n + q] = o; }, n); return d; }
let grid = null;
function fillPoly(M, P, v = 1) { for (let j = 0; j < H; j++) { const y = L.Y0 + j * STEP + .01, xs = []; for (let i = 0; i < P.length; i++) { const a = P[i], b = P[(i + 1) % P.length]; if ((a[1] <= y) !== (b[1] <= y)) xs.push(a[0] + (y - a[1]) / (b[1] - a[1]) * (b[0] - a[0])); } xs.sort((a, b) => a - b); for (let k = 0; k + 1 < xs.length; k += 2) for (let i = Math.max(0, Math.ceil((xs[k] - L.X0) / STEP)); i <= Math.min(W - 1, Math.floor((xs[k + 1] - L.X0) / STEP)); i++) M[j * W + i] = v; } }
function build() { const M = new Uint8Array(W * H); for (const P of Object.values(L.LANDS)) fillPoly(M, P); for (const P of Object.values(L.DUG)) fillPoly(M, P, 0);
  for (const r of F.list) if (K.has(r.id)) for (let y = Math.ceil((r.rect[1] - L.Y0) / STEP); y <= (r.rect[3] - L.Y0) / STEP; y++) for (let x = Math.ceil((r.rect[0] - L.X0) / STEP); x <= (r.rect[2] - L.X0) / STEP; x++) M[y * W + x] = K.known(r.id, x * STEP + L.X0, y * STEP + L.Y0) > 2.2 ? 1 : 0;
  const a = edt(M, W, H), n = new Uint8Array(W * H); for (let i = 0; i < n.length; i++) n[i] = M[i] ? 0 : 1; const b = edt(n, W, H); grid = new Float32Array(W * H); for (let i = 0; i < grid.length; i++) grid[i] = M[i] ? -(Math.sqrt(b[i]) - .5) * STEP : (Math.sqrt(a[i]) - .5) * STEP; }
function shore(x, y) { if (!grid) build(); const u = Math.max(0, Math.min(W - 1.001, (x - L.X0) / STEP)), v = Math.max(0, Math.min(H - 1.001, (y - L.Y0) / STEP)), i = Math.floor(u), j = Math.floor(v), f = u - i, g = v - j, q = j * W + i; return (grid[q] * (1 - f) + grid[q + 1] * f) * (1 - g) + (grid[q + W] * (1 - f) + grid[q + W + 1] * f) * g; }

/* ---------------------------------------------------------------- the open floor: depths set by hand, everything between them eased */
const FLOOR = [
  [2320, 180, -12], [2320, 420, -8], [2320, 760, -7], [2320, 1000, -8], [2560, 150, -15], [2860, 170, -19], [3120, 160, -24], [3400, 60, -32], [2560, 640, -17], [3000, 560, -23], [3400, 560, -30], [2700, 960, -16], [3260, 960, -26], [2500, -560, -26], [2900, -640, -40], [3360, -520, -38], [3460, -260, -40],
  [3700, -650, -52], [4000, -900, -44], [4300, -1022, -22], [4300, -200, -40], [3800, -150, -46], [3500, -1100, -50],
  [2100, -600, -22],
  [600, -700, -26], [1000, -620, -16], [1600, -640, -18], [1750, -1000, -30], [1350, -1250, -20], [800, -1300, -22], [500, -1100, -44], [1000, -1000, -14],
  [2100, -1100, -36], [2650, -1080, -58], [3100, -1000, -52], [2500, -1420, -30], [3100, -1420, -40], [1950, -1420, -24],
  [3700, 200, -34], [3900, 600, -29], [4300, 560, -24], [4600, 800, -28], [4600, 200, -34], [4950, 560, -70], [5160, 560, -140], [5300, 560, -185], [5300, 100, -160], [5300, 1100, -175], [3700, 1000, -30],
  [3500, 1452, -44], [4000, 1252, -58], [4400, 1452, -84], [4650, 1852, -90], [4040, 1952, -56], [4040, 2152, -42], [3500, 1952, -48], [4040, 2252, -34], [4040, 2372, -26], [4040, 2512, -18], [4040, 2612, -7],
  [2800, 1202, -13], [2400, 1242, -9], [3200, 1242, -16], [3200, 1502, -14], [2320, 1602, -8], [2320, 2102, -12], [2800, 2242, -18], [3000, 2202, -20],
  [1330, -1560, -14], [600, -1560, -18], [2000, -1560, -20], [1330, -1720, -8],
  [-1500, -1560, -62], [-1200, -1700, -44], [-1560, -1840, -26], [-1700, -1890, -24], [-1900, -1900, -20], [-1200, -1950, -30], [-2020, -1880, -14],
  [-2200, -1800, -1.9], [-2600, -1800, -1.3], [-2600, -1400, -1.0], [-2900, -1500, -1.2], [-2300, -1200, -1.6], [-2700, -1100, -1.4], [-3100, -1500, -1.1],
  [-2200, -700, -30], [-2300, -300, -16], [-2300, 0, -13], [-2700, 0, -8], [-2700, -500, -12], [-2700, -850, -9], [-2940, 60, -5.6], [-2400, -900, -20], [-2200, 200, -12],
  [-3300, 80, -7.4], [-3600, 90, -7.0], [-3900, 90, -5.6], [-3400, -1560, -1.4], [-3700, -1510, -1.1], [-3950, -1535, -.8],
  [-1560, -100, -3.4], [-1600, -240, -6],
  [2600, 1602, -1.4], [2560, 1802, -1.6], [2700, 1902, -2.6], [2800, 1802, -3.2], [2980, 1702, -2.0], [3000, 1842, -1.6], [2880, 1502, -5.6],
];
function floor(x, y) { let s = 0, t = 0; for (const [a, b, z] of FLOOR) { const d = (a - x) ** 2 + (b - y) ** 2 + 900, w = 1 / (d * d); s += w; t += w * z; } return t / s; }
/* rises: [x, y, half length, half width, top, turn in degrees] */
const RISES = [
  [742, -1012, 60, 44, -.6, 0], [790, -1020, 60, 40, -.8, 10], [660, -1080, 44, 26, -1.4, 30], [900, -1120, 70, 30, -1.1, -20], [1002, -1216, 48, 30, -.2, 20], [1080, -1130, 50, 28, -1.6, 50], [860, -860, 54, 30, -1.5, -30], [1420, -1080, 64, 34, -1.2, 25], [1530, -960, 40, 28, -1.7, 0], [1360, -820, 50, 26, -1.9, -15], [560, -900, 40, 26, -2.6, 0], [700, -1240, 60, 34, -1.7, 15],
  [1180, -960, 210, 160, -2.4, 0],
  [4260, 560, 190, 120, -13.6, 20], [4440, 700, 120, 80, -16, -30], [4060, 420, 110, 70, -18, 10],
  [3890, 1592, 120, 84, -3.4, 0], [3760, 1672, 60, 34, -1.8, 35], [3710, 1512, 44, 26, -1.2, -20], [3800, 1432, 38, 22, -2.6, 10],
  [2140, -1010, 90, 46, -9, 20], [3700, -120, 90, 60, -26, 0],
];
/* cuts: channels in the floor [points, half width, bottom]; deep only where they are deeper than what they pass */
const CUTS = [
  [[[2280, 179], [2400, 179], [3380, 90], [3420, 40]], 44, -14], [[[4046, 2230], [4050, 2300], [4050, 2400], [4042, 2500]], 17, -12.5],
  [[[-1560, -1840], [-1760, -1905], [-1960, -1890], [-2120, -1800], [-2340, -1720], [-2560, -1640], [-2820, -1600], [-3060, -1570], [-3230, -1560], [-3420, -1545]], 46, -5.4],
  [[[-3420, -1545], [-3600, -1522], [-3800, -1524], [-4020, -1540]], 20, -2.0],
  [[[-3420, -1545], [-3490, -1536], [-3534, -1512], [-3558, -1470], [-3567, -1430], [-3568, -1412]], 14, -2.2], [[[-3590, -1412], [-3546, -1412]], 14, -2.2],   // the gut up to Port Harding's wharf, dug so that a small coaster floats in on the flood and sits when it leaves
  [[[-2340, -1720], [-2420, -1520], [-2360, -1320], [-2180, -1160]], 22, -3.6], [[[-2820, -1600], [-2860, -1380], [-2800, -1160]], 18, -3.2],
  [[[-2020, -620], [-2400, -300], [-2700, -60], [-2940, 60], [-3060, 72], [-3300, 80], [-3600, 92], [-4020, 86]], 50, -8.2],
  [[[2800, 1302], [2850, 1402], [2882, 1502], [2876, 1622], [2830, 1742], [2796, 1892], [2790, 1962]], 40, -5.8], [[[2777, 1896], [2777, 1966]], 14, -7.6],   // and a hole at Martin Islands' cargo wharf, so that a ship lies afloat while the channel is shut
  /* Kingsbridge: the way in from Timber Bay, the pool she turns in and the water at the quay, all dug to -10.2 */
  [[[-2420, -432], [-2860, -560], [-2960, -570]], 72, -10.2], ...[[-2930, -470], [-2880, -510], [-2850, -550], [-2850, -590], [-2880, -630], [-2930, -670]].map(([x, y]) => [[[-3172, y], [x, y]], 40, -10.2]), [[[-3158, -706], [-3158, -434]], 34, -10.2],
  [[[380, -640], [560, -720], [760, -900], [840, -960], [860, -1040], [960, -1080], [1060, -1060], [1200, -1200], [1330, -1480]], 40, -12],
];
/* the bar that makes the race the only deep way: from Keating's Island west into the flats. It is laid on last, after the floor has been bent to South
   Water's edge, or that bend would wash it out; the marked channel is cut through it again. Checked by checks/race.cjs */
const BAR = [[[-1860, -1700], [-1940, -1660], [-2040, -1625], [-2200, -1620], [-2350, -1640], [-2480, -1660]], 74, -1.4];
const barZ = (x, y, z) => { const q = F.project(BAR[0], [x, y]), w = BAR[1] * (.86 + soft(x / 30, y / 30, 74) * .28); return q.off < w ? cutZ(x, y, Math.max(z, z + (BAR[2] - z) * (1 - ss(.4, 1, q.off / w)))) : z; };
const cutZ = (x, y, z) => { for (const [P, hw, bottom] of CUTS) { const q = F.project(P, [x, y]); if (q.off < hw * 2.2) { const b = z + (bottom - z) * (1 - ss(hw * .55, hw * 2.2, q.off)); z = Math.min(z, b); } } return z; };
/* how far the shore takes to reach the open floor: long on sand and mud, short under rock */
const REACH = [[-3220, -2020, -1980, -980, 90], [2870, 3310, -400, 40, 40], [3300, 5900, 2102, 3000, 46], [3780, 4000, 1532, 1672, 34], [-2020, -1020, -2280, -1600, 90], [2280, 3320, 1382, 2300, 110], [-4300, -3060, -200, 420, 34], [-4300, -3220, -1900, -1200, 60], [600, 1100, -1260, -960, 24]];
const reach = (x, y) => { let s = 1, t = 170; for (const [a, b, c, d, r] of REACH) { const q = 1 - ss(0, 220, Math.hypot(Math.max(0, a - x, x - b), Math.max(0, c - y, y - d))); if (q > 0) { const g = q / (1.0001 - q); s += g; t += g * r; } } return t / s; };
/** the new floor, before it is bent to the regions that stand */
function own(x, y) { const d = shore(x, y); if (d <= 0) return Math.min(6, 2.2 + -d * .12); const wave = 1 + (soft(x / 160, y / 160, 71) - .5) * .22 + (soft(x / 47, y / 47, 72) - .5) * .08; let z = floor(x, y) * wave; z = 1.6 + (z - 1.6) * Math.pow(ss(0, reach(x, y) * 2, d), .7);
  for (const [cx, cy, a, b, top, turn] of RISES) { const t = turn * Math.PI / 180, u = (x - cx) * Math.cos(t) + (y - cy) * Math.sin(t), v = -(x - cx) * Math.sin(t) + (y - cy) * Math.cos(t), q = Math.hypot(u / a, v / b) * (.88 + soft(x / 24, y / 24, 73) * .24); if (q < 1) z = Math.max(z, z + (top - z) * (1 - ss(.25, 1, q))); }
  return Math.min(cutZ(x, y, z), z); }
/* edges that already have heights and look onto a new region: [the region, its side, how far the new floor takes to leave it] */
const HELD = []; for (const e of F.edges()) { for (const [a, b, side] of [[e.a, e.b, e.side], [e.b, e.a, F.OTHER[e.side]]]) if (K.has(a) && !K.has(b)) HELD.push({ id: a, to: b, side, at: e.at, from: e.from, end: e.to, far: a === 'SOW' ? 300 : a === 'EPT' ? 90 : 160 }); }
const edgeZ = (h, x, y) => { const c = Math.max(h.from, Math.min(h.end, h.side === 'e' || h.side === 'w' ? y : x)), i = .25; return h.side === 'e' ? K.known(h.id, h.at - i, c) : h.side === 'w' ? K.known(h.id, h.at + i, c) : h.side === 'n' ? K.known(h.id, c, h.at - i) : K.known(h.id, c, h.at + i); };
/** the floor of a new region at a place in the shared frame */
function bed(x, y) { let s = 1, t = 0, n = 0; for (const h of HELD) { const up = h.side === 'e' || h.side === 'w', out = up ? (h.side === 'e' ? x - h.at : h.at - x) : (h.side === 'n' ? y - h.at : h.at - y); const c = up ? y : x, side = Math.max(0, h.from - c, c - h.end), d = Math.hypot(out, side); if (d >= h.far) continue; const w = 1 - ss(0, h.far, d); s *= 1 - w; const g = w / (1 - w + 1e-6); t += g * edgeZ(h, x, y); n += g; }
  const z = n ? (own(x, y) * s + t) / (s + n) : own(x, y); return shore(x, y) > 0 || z < BAR[2] ? barZ(x, y, z) : z; }                    // under water it is laid everywhere: the north side of Keating's Island is washed out by that bend, and a gap 45 m deep was left there
/** the height anywhere: a standing region's own, else the new floor */
function world(x, y) { for (const r of F.list) if (K.has(r.id) && F.inside(r, x, y)) return K.known(r.id, x, y); return bed(x, y); }
module.exports = { bed, world, shore, HELD, FLOOR, RISES, CUTS };

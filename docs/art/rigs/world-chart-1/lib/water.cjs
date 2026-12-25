'use strict';
/* water.cjs: depth, shelter, swinging room and the shortest way for a boat, all read from chart/world-heights.png (lib/others.cjs): four metres to a square, the highest ground in each.
   Floats, piers on piles and moored boats are not in it, so a breakwater shelters and a pontoon does not. */
const O = require('./others.cjs'), { read } = require('../../island-map-1/lib/png.cjs'), { TIDE } = require('../world.cjs');
const { STEP, X0, Y1, W, H } = O; let V = null; const map = () => V || (V = read(O.FILE).v);
const cell = (x, y) => { const i = Math.floor((x - X0) / STEP), j = Math.floor((Y1 - y) / STEP); return i < 0 || j < 0 || i >= W || j >= H ? -1 : j * W + i; };
/** metres about mean sea; off the paper there is no boat to be */
const height = (x, y) => { const c = cell(x, y); return c < 0 ? 200 : (map()[c] - 2000) / 10; };
/** half the tide of the place, in metres: five at Port Harding, over Cobb's Flats and forty metres beyond, two and a fifth from seven hundred metres on, a straight slope between.
    That is Port Harding's artist's rule for the waters beside it (COBBS-FLATS.md on that artist's branch). Kingsbridge and Port St. Aubin are drawn for the common tide, so they keep it here,
    though by distance alone the rule would reach into Kingsbridge's harbour: the director has settled that it does not */
const OWN = [[-4180, -800, -3060, -160], [-4020, -160, -3060, 400]], FAR = [[-4020, -1820, -3220, -1260], [-3220, -1980, -2020, -980]], off = (r, x, y) => Math.hypot(Math.max(0, r[0] - x, x - r[2]), Math.max(0, r[1] - y, y - r[3]));
const rise = (x, y) => { if (OWN.some(r => off(r, x, y) === 0)) return TIDE.high; const d = Math.min(off(FAR[0], x, y), off(FAR[1], x, y)); return d <= 40 ? 5 : d >= 700 ? TIDE.high : 5 - (5 - TIDE.high) * (d - 40) / 660; };
const lowest = (x, y) => -rise(x, y);
const depth = (x, y) => lowest(x, y) - height(x, y);
const WINDS = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];
/** open water, in metres, towards each of the eight winds, as far as `far`: each the middle of three looks 15 degrees apart, stopped by anything that stands above the highest tide */
function fetch(x, y, far = 1500) { const one = deg => { const h = deg * Math.PI / 180, u = Math.sin(h), v = Math.cos(h); let d = 0; while (d < far && height(x + u * d, y + v * d) < rise(x + u * d, y + v * d)) d += STEP / 2; return Math.min(d, far); }; return Object.fromEntries(WINDS.map((w, i) => [w, [-15, 0, 15].map(q => one(i * 45 + q)).sort((a, b) => a - b)[1]])); }
/** how far a boat that needs so much water can swing round a point before she touches */
function room(x, y, need, far = 400) { for (let r = 0; r <= far; r += STEP) { const n = Math.max(1, Math.ceil(2 * Math.PI * r / STEP)); for (let i = 0; i < n; i++) { const a = i / n * 2 * Math.PI; if (depth(x + Math.sin(a) * r, y + Math.cos(a) * r) < need) return Math.max(0, r - STEP); } } return far; }
/** the least water inside a straight box: its middle, its length along the heading, its breadth across */
function least(at, long, wide, heading) { const h = heading * Math.PI / 180, u = Math.sin(h), v = Math.cos(h); let m = 1e9; for (let s = -long / 2; s <= long / 2 + .01; s += 2) for (let t = -wide / 2; t <= wide / 2 + .01; t += 2) m = Math.min(m, depth(at[0] + s * u + t * v, at[1] + s * v - t * u)); return m; }
/** the shortest way by water from one place to many: metres, and the way itself. Water must be `need` deep at the lowest tide; or, when `part` is given, with the tide that part of its rise above
    the middle: 0 is half tide, 1 the top. `half`: so many metres to each side of the line must be as deep.
    `shut`: boxes in the way, each a middle, a length, a breadth and a heading, as in marinas.cjs */
function ways(from, tos, need, part, half, shut) { const m = map(), N = W * H, dist = new Float64Array(N).fill(Infinity), back = new Int32Array(N).fill(-1), ok = new Uint8Array(N);
  for (let j = 0; j < H; j++) for (let i = 0; i < W; i++) { const k = j * W + i, x = X0 + (i + .5) * STEP, y = Y1 - (j + .5) * STEP; ok[k] = (part === undefined ? -1 : part) * rise(x, y) - (m[k] - 2000) / 10 >= need ? 1 : 0; }
  for (const b of shut || []) { const h = b.heading * Math.PI / 180, u = Math.sin(h), v = Math.cos(h); for (let s = -b.long / 2; s <= b.long / 2; s++) for (let t = -b.wide / 2; t <= b.wide / 2; t++) { const c = cell(b.at[0] + s * u + t * v, b.at[1] + s * v - t * u); if (c >= 0) ok[c] = 0; } }
  const q = Math.ceil((half || 0) / STEP); if (q) { const a = new Uint8Array(N); for (let j = 0; j < H; j++) { let run = 0; for (let i = 0; i < W + q; i++) { run = i < W && ok[j * W + i] ? run + 1 : 0; if (i >= q && run > 2 * q) a[j * W + i - q] = 1; } } ok.fill(0); for (let i = 0; i < W; i++) { let run = 0; for (let j = 0; j < H + q; j++) { run = j < H && a[j * W + i] ? run + 1 : 0; if (j >= q && run > 2 * q) ok[(j - q) * W + i] = 1; } } }
  const near = p => { let best = -1, bd = 1e9; const c = cell(...p), a = c % W, b = (c / W) | 0; for (let q = -12; q <= 12; q++) for (let r = -12; r <= 12; r++) { const i = a + r, j = b + q, d = Math.hypot(q, r); if (i >= 0 && j >= 0 && i < W && j < H && ok[j * W + i] && d < bd) { bd = d; best = j * W + i; } } return best; };
  const s = near(from), ends = tos.map(near), left = new Set(ends.filter(e => e >= 0)); if (s < 0) return tos.map(() => null);
  const Q = [[]]; dist[s] = 0; Q[0].push(s); const D = [[1, 0, 1], [-1, 0, 1], [0, 1, 1], [0, -1, 1], [1, 1, Math.SQRT2], [1, -1, Math.SQRT2], [-1, 1, Math.SQRT2], [-1, -1, Math.SQRT2], [2, 1, Math.sqrt(5)], [2, -1, Math.sqrt(5)], [-2, 1, Math.sqrt(5)], [-2, -1, Math.sqrt(5)], [1, 2, Math.sqrt(5)], [1, -2, Math.sqrt(5)], [-1, 2, Math.sqrt(5)], [-1, -2, Math.sqrt(5)]];
  for (let b = 0; b < Q.length && left.size; b++) { const L = Q[b]; if (!L) continue; for (const k of L) { if (Math.floor(dist[k]) !== b) continue; left.delete(k); const i = k % W, j = (k / W) | 0; for (const [a, c, l] of D) { const x = i + a, y = j + c; if (x < 0 || y < 0 || x >= W || y >= H) continue; const n = y * W + x; if (!ok[n] || (l > 2 && !(ok[(j + Math.trunc(c / 2)) * W + i + Math.trunc(a / 2)] && ok[(j + Math.sign(c)) * W + i + Math.sign(a)]))) continue; const d = dist[k] + l; if (d < dist[n] - 1e-9) { dist[n] = d; back[n] = k; const q = Math.floor(d); (Q[q] = Q[q] || []).push(n); } } } }
  const clear = (a, b) => { const x = a % W, y = (a / W) | 0, u = b % W - x, v = ((b / W) | 0) - y, n = Math.max(Math.abs(u), Math.abs(v)) * 2; for (let q = 0; q <= n; q++) if (!ok[Math.round(y + v * q / n) * W + Math.round(x + u * q / n)]) return false; return true; };
  return ends.map(e => { if (e < 0 || dist[e] === Infinity) return null; const P = []; for (let k = e; k >= 0; k = back[k]) P.push(k); P.reverse(); const T = [P[0]]; let i = 0; while (i < P.length - 1) { let lo = i + 1, st = 1; for (let q = i + 1; q < P.length; q += st) { if (clear(P[i], P[q])) lo = q; else if (q > lo + 60) break; } i = lo; T.push(P[i]); }
    const line = T.map(k => [X0 + (k % W + .5) * STEP, Y1 - (((k / W) | 0) + .5) * STEP]); return { m: line.slice(1).reduce((q, p, n) => q + Math.hypot(p[0] - line[n][0], p[1] - line[n][1]), 0), line }; }); }
const KNOT = .5144, minutes = (m, knots) => m / (knots * KNOT) / 60;
module.exports = { height, depth, lowest, rise, fetch, room, least, ways, minutes, WINDS };

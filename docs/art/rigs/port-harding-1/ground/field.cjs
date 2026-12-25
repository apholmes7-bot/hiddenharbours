'use strict';
/* The height of the ground at any point, in metres, from places.cjs. One function, read by the ground files, the pictures and the checks. */
const P = require('./places.cjs');
const clamp = (v, a, b) => v < a ? a : v > b ? b : v, lerp = (a, b, t) => a + (b - a) * t;
const sm = (a, b, v) => { v = clamp((v - a) / (b - a), 0, 1); return v * v * (3 - 2 * v); };
const h2 = (a, b, s) => { let h = Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(s | 0, 1274126177) | 0; h ^= h >>> 13; h = Math.imul(h, 1103515245) | 0; h ^= h >>> 16; return (h >>> 0) / 4294967296; };
const vn = (x, y, s) => { const X = Math.floor(x), Y = Math.floor(y), a = x - X, b = y - Y, u = a * a * (3 - 2 * a), v = b * b * (3 - 2 * b); return lerp(lerp(h2(X, Y, s), h2(X + 1, Y, s), u), lerp(h2(X, Y + 1, s), h2(X + 1, Y + 1, s), u), v); };
const segd = (x, y, a, b) => { const vx = b[0] - a[0], vy = b[1] - a[1], t = clamp(((x - a[0]) * vx + (y - a[1]) * vy) / (vx * vx + vy * vy || 1), 0, 1); return Math.hypot(x - a[0] - t * vx, y - a[1] - t * vy); };
const lined = (x, y, pts) => { let d = 1e9; for (let i = 1; i < pts.length; i++) d = Math.min(d, segd(x, y, pts[i - 1], pts[i])); return d; };
const inside = (x, y, p) => { let c = false; for (let i = 0, j = p.length - 1; i < p.length; j = i++) if ((p[i][1] > y) !== (p[j][1] > y) && x < (p[j][0] - p[i][0]) * (y - p[i][1]) / (p[j][1] - p[i][1]) + p[i][0]) c = !c; return c; };
const sdf = (x, y, p) => { let d = 1e9; for (let i = 0, j = p.length - 1; i < p.length; j = i++) d = Math.min(d, segd(x, y, p[i], p[j])); return inside(x, y, p) ? -d : d; };   // below 0 inside
const prof = (t, d) => { if (d <= t[0][0]) return t[0][1]; for (let i = 1; i < t.length; i++) if (d <= t[i][0]) return lerp(t[i - 1][1], t[i][1], (d - t[i - 1][0]) / (t[i][0] - t[i - 1][0])); return t[t.length - 1][1]; };
/* a line with values along it: [distance, value at the nearest point, how far along, index, side: + left of its run] */
/* true while the floor under the threads is being measured */ let noThreads = false;
const zline = (x, y, pts, z) => { let bd = 1e9, bz = 0, s = 0, bs = 0, sd = 0;
  for (let i = 1; i < pts.length; i++) { const a = pts[i - 1], b = pts[i], vx = b[0] - a[0], vy = b[1] - a[1], L = Math.hypot(vx, vy), t = clamp(((x - a[0]) * vx + (y - a[1]) * vy) / (L * L), 0, 1), d = Math.hypot(x - a[0] - t * vx, y - a[1] - t * vy);
    if (d < bd) { bd = d; bz = typeof z === 'number' ? z : z.length === pts.length ? lerp(z[i - 1], z[i], t) : null; bs = s + t * L; sd = vx * (y - a[1]) - vy * (x - a[0]) > 0 ? 1 : -1; } s += L; }
  if (bz === null) bz = lerp(z[0], z[z.length - 1], bs / s); return [bd, bz, bs, sd]; };
const boxOf = new Map(), box = (p) => { let b = boxOf.get(p); if (!b) { b = [1e9, 1e9, -1e9, -1e9]; for (const [x, y] of p) { b[0] = Math.min(b[0], x); b[1] = Math.min(b[1], y); b[2] = Math.max(b[2], x); b[3] = Math.max(b[3], y); } boxOf.set(p, b); } return b; };
const near = (x, y, pts, m) => { const b = box(pts); return x > b[0] - m && x < b[2] + m && y > b[1] - m && y < b[3] + m; };

/* ---- the harbour's own shapes ---- */
const seam = (y) => { const s = P.seam; if (y >= s[0][0]) return s[0][1]; for (let i = 1; i < s.length; i++) if (y >= s[i][0]) return lerp(s[i][1], s[i - 1][1], (y - s[i][0]) / (s[i - 1][0] - s[i][0])); return s[s.length - 1][1]; };
/* the head marsh lies between the mud's edge and the dyke: its polygon is made of both lines */
const headMarsh = (() => { const a = P.basin.findIndex(p => p[0] === -167), b = P.basin.findIndex(p => p[0] === 84 && p[1] < 0), shore = P.basin.slice(a, b + 1); return shore.concat(P.dyke.pts.slice().reverse()); })();
const MARSH = P.marshes.map(m => Object.assign({}, m, { poly: typeof m.poly === 'string' ? headMarsh : m.poly }));
const WALLS = P.quays, MADE = P.made.poly, HILLWAYS = P.roads.concat(P.lanes, P.paths.filter(p => Array.isArray(p.z)));
const wallD = (x, y) => { let d = 1e9; for (const w of WALLS) d = Math.min(d, segd(x, y, w.a, w.b)); return d; };
/* a way of water: its middle wanders inside its own bed */
const wander = (t, s, amp) => ((vn(s / 13, 0, 301 + t.length) - .5) * 1.5 + (vn(s / 5.2, 3, 303 + t.length) - .5) * .6) * amp;
const THREADS = P.threads.map((t, k) => { const src = t.from === 'channel' ? P.channel : t.from === 'creek' ? P.creek : P.south_gut; let pts = src.pts, z = src.z;
  if (t.x) { const q = src.pts.map((p, i) => [p, src.z[i]]).filter(([p]) => p[0] >= t.x[0] - 1 && p[0] <= t.x[1] + 1); pts = q.map(a => a[0]); z = q.map(a => a[1]); }
  /* cut fine and pushed about, so the water draws its own line */
  const P2 = [], Z2 = []; let s = 0; for (let i = 1; i < pts.length; i++) { const a = pts[i - 1], b = pts[i], L = Math.hypot(b[0] - a[0], b[1] - a[1]), n = Math.max(1, Math.round(L / 2.5)); for (let q = i === 1 ? 0 : 1; q <= n; q++) { const u = q / n, w = wander(t.id, s + u * L + k * 97, t.wander) * Math.min(1, (s + u * L) / 12 + (t.from === 'creek' ? 1 : 0)), nx = -(b[1] - a[1]) / L, ny = (b[0] - a[0]) / L; P2.push([lerp(a[0], b[0], u) + nx * w, lerp(a[1], b[1], u) + ny * w]); Z2.push(lerp(z[i - 1], z[i], u)); } s += L; }
  for (let i = Z2.length - 2; i >= 0; i--) if (z[0] < z[z.length - 1]) Z2[i] = Math.min(Z2[i], Z2[i + 1]); for (let i = 1; i < Z2.length; i++) if (z[0] > z[z.length - 1]) Z2[i] = Math.min(Z2[i], Z2[i - 1]);
  return Object.assign({}, t, { pts: P2, z: Z2 }); });

/* the country before anybody built on it */
function country(x, y, d) {
  const north = y > 40 ? 1 : 0; const top = north ? 13 + 5 * sm(130, 270, y) + 2.5 * sm(-180, -330, x) : 9.5 + 2 * sm(-200, -270, y);
  let z = prof([[0, 2.0], [1.4, 3.5], [4, 4.8], [8, 5.7], [18, 6.5], [32, 7.6], [58, 10.6], [92, 13.6], [150, 17], [400, 22]], d); z = z > top - 3 ? lerp(z, Math.min(z, top), .8) : z;
  z += ((vn(x / 21, y / 17, 7) - .5) * 1.7 + (vn(x / 8, y / 7, 11) - .5) * .6) * sm(10, 40, d);
  /* the church's knoll, and the shoulder the apple store is dug into */
  z += 2.6 * Math.exp(-(((x - 100) / 20) ** 2 + ((y - 164) / 15) ** 2)); return z; }
/* the open mud: falls from the foot of the banks, and is Cobb's Flats' own bed at the east edge */
function mud(x, y, d) {
  const wide = sm(120, 320, x), a = prof([[0, 2.0], [1.5, 1.1], [4, .5], [10, -.2], [20, -.9], [34, -1.4], [52, -1.78], [110, -2.05]], d), b = prof([[0, 2.0], [3, 1.6], [16, .9], [40, -.1], [80, -1.0], [140, -1.5]], d); let z = lerp(a, b, wide);
  /* before the long wharf the mud is raked and trodden level */
  { const e = sm(-66, -56, x) * sm(112, 104, x) * sm(26, 40, y); z = lerp(z, -1.84, e); const w = sm(-140, -120, x) * sm(-56, -64, x) * sm(42, 54, y); if (w > 0) z = lerp(z, lerp(-1.78, .7, sm(68, 96, y)), w); const v = sm(-141, -136, x) * sm(-107, -110, x) * sm(66, 74, y); z = lerp(z, -.92, v); }
  for (const q of P.bars) { const r = Math.hypot((x - q.at[0]) / q.r[0], (y - q.at[1]) / q.r[1]) + (vn(x / 14, y / 11, 91) - .5) * .5; if (r < 1) z += q.up * sm(1, .25, r); }
  const quiet = sm(3, 14, wallD(x, y)); z += ((vn(x / 17, y / 12, 21) - .5) * .34 + (vn(x / 5.5, y / 4.4, 22) - .5) * .16) * quiet * sm(1, 8, d);
  return z; }
function cut(z, x, y, w) { if (!near(x, y, w.pts, 60)) return z; const [d, b] = zline(x, y, w.pts, w.z), [, hw] = zline(x, y, w.pts, w.half); const c = b + Math.max(0, d - hw) / w.side; return c < z ? c : z; }

function height(x, y) {
  const wn = wallD(x, y), made = near(x, y, MADE, 0) && inside(x, y, MADE), d0 = -sdf(x, y, P.basin);           // above 0 in the mud
  const wob = ((vn(x / 12, y / 12, 3) - .5) * 5 + (vn(x / 4.5, y / 4.5, 5) - .5) * 1.8) * sm(5, 14, wn) * sm(3, 14, Math.abs(x + 154) + (y > 90 && y < 175 ? 0 : 20)) * sm(385, 360, x), d = d0 + wob * sm(40, 20, Math.abs(d0));
  let z = d > 0 ? mud(x, y, d) : country(x, y, -d);
  /* the meadows, let down level, and the way up out of them */
  for (const m of P.meadows) { if (!near(x, y, m.poly, 26)) continue; const s = sdf(x, y, m.poly); if (s <= 0) z = P.MEADOW_Z + (vn(x / 9, y / 7, 31) - .5) * .16; else if (s < 24 && d < 0) z = lerp(P.MEADOW_Z + .05, Math.max(z, P.MEADOW_Z), sm(0, 24, s)); }
  /* salt marsh: a flat of turf that ends in a small bank */
  for (const m of MARSH) { if (!near(x, y, m.poly, 6)) continue; const e = (/isle|creek$/.test(m.id) ? (vn(x / 9, y / 7, 36) - .5) * 9 : 0) + (vn(x / 6, y / 5, 33) - .5) * 3.4 + (vn(x / 2.2, y / 1.9, 34) - .5) * .9, s = sdf(x, y, m.poly) + (m.id === 'marsh.phg_head' && near(x, y, P.dyke.pts, 6) && lined(x, y, P.dyke.pts) < 5 ? -1 : e); if (s < 2.2 && !made) { const top = m.z + (vn(x / 10, y / 8, 35) - .5) * .34 + .3 * sm(-4, -26, s); if (s <= 0) z = top; else if (z < top) z = Math.max(z, lerp(top - .25, top - m.edge - .5, sm(0, 2.2, s))); } }
  for (const c of P.marsh_creeks) if (near(x, y, c.pts, 8)) { const [q, b] = zline(x, y, c.pts, [2.9, .9]); z = Math.min(z, b + Math.max(0, q - c.half) * 1.5); }
  /* the ditches */
  for (const c of P.ditches) if (near(x, y, c.pts, 3)) { const q = lined(x, y, c.pts); if (q < c.half + .5) z = Math.min(z, c.bed + Math.max(0, q - c.half) * 1.1); }
  /* the channel, the creek, the guts, the Hole */
  z = cut(z, x, y, P.channel); z = cut(z, x, y, P.south_gut); { const c = cut(z, x, y, P.creek); if (c < z) z = c; }
  for (const g of P.guts) if (near(x, y, g.pts, 6)) { const q = lined(x, y, g.pts); if (q < g.half * 2.6) z -= g.deep * sm(g.half * 2.6, 0, q) * sm(0, 10, d); }
  /* the ledge in steps, then the Hole at its foot */
  { const s = sdf(x, y, P.ledge.poly) + (vn(x / 6, y / 4, 41) - .5) * 4.4; if (s < 14) { const north = sm(34, 52, y), t = prof([[-20, P.ledge.top], [-9, -1.25], [-8.4, -1.9], [-4.6, -2.15], [-4, -3.0], [-.6, -3.3], [0, -4.2], [6, -5.2]], s + north * -5) + (vn(x / 3, y / 2.4, 43) - .5) * .5; if (t > z) z = lerp(z, t, sm(14, 9, s) * (north > .5 ? sm(6, -2, s) : 1)); } }
  { const q = (Math.hypot((x - P.hole.at[0]) / P.hole.r[0], (y - P.hole.at[1]) / P.hole.r[1]) - 1) * P.hole.r[1] + (vn(x / 17, y / 10, 46) - .5) * 13 + (vn(x / 6, y / 5, 48) - .5) * 3 + 2 * sm(300, 372, x); const c = P.hole.bed + Math.max(0, q) / P.hole.side + (q < 0 ? (vn(x / 13, y / 9, 47) - .5) * .3 - .1 : 0); if (q < 26 && c < z) z = c; }
  for (const r of P.rocks) { const q = Math.hypot(x - r.at[0], (y - r.at[1]) * 1.3) + (vn(x / 3.4, y / 3, 49) - .5) * 5; if (q < r.r) z = Math.max(z, r.top * sm(r.r, r.r * .4, q) + z * (1 - sm(r.r, r.r * .4, q)) + (vn(x / 1.9, y / 1.7, 50) - .5) * .6); }
  /* the prepared berth and the yard's timbers */
  { const s = sdf(x, y, P.berth_bed.poly); if (s <= .6) z = P.berth_bed.z; else if (s < 3 && y < 70) z = lerp(P.berth_bed.z, z, sm(.6, 3, s)); }
  /* made ground, level, ending in true steps; the sides without a wall are let down */
  if (made) { z = P.made.z; if (x < -109.9 && y < 100) z = P.crib.z; else if (x < -104 && y >= 100) z = lerp(P.crib.z, P.made.z, sm(-112, -104, x)); }
  else if (near(x, y, MADE, 14)) { const s = sdf(x, y, MADE); if (s < 12 && y > 98 && x < 116) z = lerp(P.made.z, Math.max(z, P.made.z), sm(0, 12, s)); else if (x >= 104 && x < 116 && y > 88) z = lerp(P.made.z, z, sm(0, 11, x - 104)); }
  if (made && y > 104) z = lerp(P.made.z, 6.55, sm(104, 109, y));
  /* lots stand level, and the ground is let down from them */
  for (const l of P.lots) { if (l.group === 'wharf') continue; const w = l.size[0] / 2 + .8, dn = l.size[1] * P.DEPTH, dx = Math.max(0, Math.abs(x - l.at[0]) - w), dy = Math.max(0, l.at[1] - 1.2 - y, y - l.at[1] - dn - .8), q = Math.hypot(dx, dy); if (q < 7) z = q === 0 ? l.z : lerp(l.z, z, sm(0, 7, q)); }
  /* the hard, a true ramp */
  { const H = P.hard; if (near(x, y, H.pts, 14)) { const [q, v] = zline(x, y, H.pts, H.z), hw = H.width / 2; if (q < hw) z = v; else if (q < hw + 9) z = lerp(v, z, sm(hw, hw + 9, q)); } }
  /* ways: a level bed, its sides let down into the ground */
  for (const r of HILLWAYS) { if (!near(x, y, r.pts, 14)) continue; const [q, v] = zline(x, y, r.pts, r.z), hw = r.width / 2 + .6; if (made && r.id !== 'road.phg_street' && y < 103) continue; if (q < hw) z = v; else if (q < hw + 9 && !(made && y < 104) && !r.onMade && !(r.id === 'lane.phg_marsh' && z < 5)) { const g = (q - hw) / 2.2; z = clamp(z, v - g, v + g); } }
  /* the dyke stands over marsh and meadow; the road's bank carries it on to the bridge */
  if (near(x, y, P.dyke.pts, 8)) { const [q, , s] = zline(x, y, P.dyke.pts, 0), end = sm(0, 3, s), t = P.dyke.crest + (vn(x / 7, y / 7, 61) - .5) * .22 - Math.max(0, q - P.dyke.half) / P.dyke.side; if (q < 6) z = Math.max(z, Math.min(P.dyke.crest + .1, lerp(z, t, end))); }
  if (x > -400 && lined(x, y, [[-272, 102], [-272, 78]]) < 2.1) z = Math.min(z, 6.7);
  /* before the stone bank by the store the mud runs right up to the wall's foot */
  if (!made && x > -110.01 && x < -59.99 && y > 82 && y <= 100.01) z = Math.min(z, lerp(-1.78, .7, sm(68, 96, y)) + (vn(x / 5, y / 4, 66) - .5) * .12);
  /* the creek goes through the bank, under the bridge, and past the made ground. Its sides there are laid stone */
  if (y > 99 && y < 124 && x > -170 && x < -138) { const mid = lerp(-151, -154, sm(99, 108, y)), hw = lerp(7.6, 6.6, sm(99, 108, y)), q = Math.abs(x - mid); if (q < hw) z = Math.min(z, lerp(.5, 2.2, sm(2.2, hw, q)) + (y - 108) * .02); }
  /* the threads of water that never leave: a groove in the floor they run on */
  for (const t of THREADS) if (!noThreads && near(x, y, t.pts, 6)) { const [q, b] = zline(x, y, t.pts, t.z); if (b > -5.1 && q < t.half * 3.5) z = Math.min(z, b - t.deep + Math.max(0, q - t.half * .55) * (t.deep / (t.half * .75))); }
  /* the marsh pans */
  for (const p of P.pans) if (Math.abs(x - p.c[0]) < 9 && Math.abs(y - p.c[1]) < 7) { const q = Math.hypot((x - p.c[0]) / p.r[0], (y - p.c[1]) / p.r[1]) + (vn(x / 2.4, y / 2.2, 65) - .5) * .5; if (q < 1) z = Math.min(z, 4.0 - .3 * sm(1, .5, q)); }
  /* the edges: Cobb's Flats' own bed in the east, dry land in the west */
  if (x > 340) z = lerp(z, seam(y), sm(340, 394, x)); if (x > 399) z = seam(y);
  if (x < -380) z = Math.max(z, 5.34);
  return clamp(z, -23.9, 23.9); }

/* a thread's water stands four centimetres under the floor it runs on, whatever the plan's line says, or it would stand up in the air; in the Hole there is none, for the sea never leaves it */
noThreads = true; for (const t of THREADS) { const up = t.z[0] < t.z[t.z.length - 1], n = t.pts.length; for (let i = 0; i < n; i++) { const a = t.pts[Math.max(0, i - 1)], b = t.pts[Math.min(n - 1, i + 1)], L = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1; let lo = 99; for (const u of [-1.7, -1, -.5, 0, .5, 1, 1.7]) lo = Math.min(lo, height(t.pts[i][0] - (b[1] - a[1]) / L * u * t.half, t.pts[i][1] + (b[0] - a[0]) / L * u * t.half)); t.z[i] = Math.min(t.z[i], lo - .04); } for (let i = 1; i < n; i++) if (!up) t.z[i] = Math.min(t.z[i], t.z[i - 1]); for (let i = n - 2; i >= 0; i--) if (up) t.z[i] = Math.min(t.z[i], t.z[i + 1]); } noThreads = false;

/* still water: the threads, the ditches, the pans. A level, or null */
function still(x, y) {
  let s = null; for (const t of THREADS) if (near(x, y, t.pts, 3)) { const [q, b] = zline(x, y, t.pts, t.z); if (b > -5.05 && q < t.half * 1.5) s = s == null ? b : Math.max(s, b); }
  for (const c of P.ditches) if (s == null && near(x, y, c.pts, 2) && lined(x, y, c.pts) < c.half + .4) s = c.water;
  for (const p of P.pans) if (s == null && Math.abs(x - p.c[0]) < 9 && Math.abs(y - p.c[1]) < 7 && Math.hypot((x - p.c[0]) / p.r[0], (y - p.c[1]) / p.r[1]) < 1.4) s = 3.94;
  return s != null && height(x, y) < s - .01 ? s : null; }
module.exports = { height, still, seam, sdf, inside, segd, lined, zline, sm, lerp, clamp, vn, h2, prof, near, wallD, MARSH, THREADS, headMarsh, MADE };

'use strict';
/* The height of the ground at any point, in metres, from places.cjs. One function, read by the ground files, the pictures and the checks.

   The one rule of this place: the map is the picture. The ground is not lifted on the screen, so rock that drops to the SOUTH shows its whole face, and the face takes 0.766 m of map for every metre
   it falls. Here the heights say the same: under every such face the ground climbs 1 / 0.766 m a metre, from the foot where the picture has it to the lip. So a boat cannot be steered under a drawn
   face, the water line on the rock is the water line of the map, and it wanders up and down the face with the tide. Rock that drops NORTH shows no face: there the ground is a true step.
   Built things (wharf, stage heads, boardwalks, stairs, floors) are level and end in true steps; they hang their own posts and walls.

   target() is the land as it was laid out, with sheer edges; column() lets the faces down from the lips, once for every quarter metre of x. */
const P = require('./places.cjs');
const clamp = (v, a, b) => v < a ? a : v > b ? b : v, lerp = (a, b, t) => a + (b - a) * t;
const sm = (a, b, v) => { v = clamp((v - a) / (b - a), 0, 1); return v * v * (3 - 2 * v); };
const h2 = (a, b, s) => { let h = Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(s | 0, 1274126177) | 0; h ^= h >>> 13; h = Math.imul(h, 1103515245) | 0; h ^= h >>> 16; return (h >>> 0) / 4294967296; };
const vn = (x, y, s) => { const X = Math.floor(x), Y = Math.floor(y), a = x - X, b = y - Y, u = a * a * (3 - 2 * a), v = b * b * (3 - 2 * b); return lerp(lerp(h2(X, Y, s), h2(X + 1, Y, s), u), lerp(h2(X, Y + 1, s), h2(X + 1, Y + 1, s), u), v); };
const segd = (x, y, a, b) => { const vx = b[0] - a[0], vy = b[1] - a[1], t = clamp(((x - a[0]) * vx + (y - a[1]) * vy) / (vx * vx + vy * vy || 1), 0, 1); return Math.hypot(x - a[0] - t * vx, y - a[1] - t * vy); };
const lined = (x, y, pts) => { let d = 1e9; for (let i = 1; i < pts.length; i++) d = Math.min(d, segd(x, y, pts[i - 1], pts[i])); return d; };
const inside = (x, y, p) => { let c = false; for (let i = 0, j = p.length - 1; i < p.length; j = i++) if ((p[i][1] > y) !== (p[j][1] > y) && x < (p[j][0] - p[i][0]) * (y - p[i][1]) / (p[j][1] - p[i][1]) + p[i][0]) c = !c; return c; };
const sdf = (x, y, p) => { let d = 1e9; for (let i = 0, j = p.length - 1; i < p.length; j = i++) d = Math.min(d, segd(x, y, p[i], p[j])); return inside(x, y, p) ? -d : d; };   // below 0 inside
const prof = (t, d) => { for (let i = 1; i < t.length; i++) if (d <= t[i][0]) return lerp(t[i - 1][1], t[i][1], clamp((d - t[i - 1][0]) / (t[i][0] - t[i - 1][0]), 0, 1)); return t[t.length - 1][1]; };
/* a line with heights along it: [distance to it, height at the nearest point, how far along] */
const zline = (x, y, pts, z) => { let bd = 1e9, bz = 0, s = 0, bs = 0;
  for (let i = 1; i < pts.length; i++) { const a = pts[i - 1], b = pts[i], vx = b[0] - a[0], vy = b[1] - a[1], L = Math.hypot(vx, vy) || 1e-9, t = clamp(((x - a[0]) * vx + (y - a[1]) * vy) / (L * L), 0, 1), d = Math.hypot(x - a[0] - t * vx, y - a[1] - t * vy);
    if (d < bd) { bd = d; bz = typeof z === 'number' ? z : lerp(z[i - 1], z[i], t); bs = s + t * L; } s += L; } return [bd, bz, bs]; };
const box = (pts) => pts.bb || (Object.defineProperty(pts, 'bb', { value: pts.reduce((b, [x, y]) => [Math.min(b[0], x), Math.max(b[1], x), Math.min(b[2], y), Math.max(b[3], y)], [1e9, -1e9, 1e9, -1e9]) }), pts.bb);
const near = (x, y, pts, m) => { const b = box(pts); return x > b[0] - m && x < b[1] + m && y > b[2] - m && y < b[3] + m; };
const FACE = 1 / P.UP, LOW = -2.4;

/* ---- the country before anybody built on it: a black back of rock, in steps, with hollows ---- */
function country(x, y) {
  let z = 13 + (vn(x / 34, y / 26, 7) - .5) * 5 + (vn(x / 13, y / 10, 11) - .5) * 2.2;
  for (const h of P.hills) { const q = ((x - h.at[0]) / h.r[0]) ** 2 + ((y - h.at[1]) / h.r[1]) ** 2; if (q < 9) z += h.up * Math.exp(-q); }
  /* rock breaks in steps: flats, and a short face to the next */
  const T = 2.3, q = z / T + (vn(x / 21, y / 17, 17) - .5) * .9, f = q - Math.floor(q), s = T * (Math.floor(q) + sm(.62, .7, f)) - (vn(x / 21, y / 17, 17) - .5) * .9 * T; z = lerp(z, s, .8);
  for (const w of P.hollows) { if (!near(x, y, w.poly, 14)) continue; const s = sdf(x, y, w.poly); if (s < 12) z = lerp(z, Math.min(z, w.z + (vn(x / 9, y / 7, 19) - .5) * .7), sm(12, -3, s)); }
  return z; }

/* ---- the sea bed ---- */
function bed(x, y, d) { // d: how far from the rock
  const n = (vn(x / 23, y / 19, 21) - .5) * 2.4 + (vn(x / 8, y / 7, 22) - .5) * .7, open = sm(6, -40, y) * (y < 60 && !(y > -48 && x > 40 && x < 80) ? 1 : 0);
  let z = prof([[0, -2.6], [1, -4.4], [4, -8], [12, -12.5], [30, -17], [60, -22], [110, -29], [170, -36], [260, -42]], d) + n * sm(1, 14, d);
  if (y < -210) z = lerp(z, seam(x), sm(-212, -276, y));
  for (const w of P.waters) { if (!near(x, y, w.poly, 26)) continue; const s = sdf(x, y, w.poly); if (s >= 26) continue; const v = w.bed + n * (w.rough == null ? .16 : w.rough), side = Math.min(1, d / (w.side || 5)); if (s <= 0) z = lerp(Math.min(-2.6, w.bed * .55), v, side); else z = lerp(lerp(Math.min(-2.6, w.bed * .55), v, side), z, sm(0, 26, s)); }
  for (const w of P.shoals) { const q = Math.hypot((x - w.at[0]) / w.r[0], (y - w.at[1]) / w.r[1]) + (vn(x / 6, y / 5, 41) - .5) * .5; if (q < 3) z = Math.max(z, prof([[0, w.top], [.6, w.top - .4 - vn(x / 3, y / 3, 43) * .8], [1, w.top - 3.2], [3, w.foot || -26]], q)); }
  return z; }
const seam = (x) => { const s = P.seam, i = clamp((x - s.x0) / s.step, 0, s.bed.length - 1.0001), k = Math.floor(i); return lerp(s.bed[k], s.bed[k + 1], i - k); };

/* ---- the land as laid out: country, then the shelves, sheer at every edge ---- */
const warp = (x, y, a) => [x + (vn(x / 9, y / 8, 31) - .5) * a * 1.3, y + (vn(x / 4.6, y / 5.4, 32) - .5) * a + (vn(x / 1.6, y / 1.8, 34) - .5) * a * .34];
/* a shore that runs north and south shows no face, so its line has to be broken by hand: ledges and nicks half a metre deep, square-cut. In the gap it never takes from the water a ship needs: the east wall only gives */
const NS = P.coast.map((a, i) => [a, P.coast[(i + 1) % P.coast.length]]).filter(([a, b]) => Math.abs(b[0] - a[0]) < .45 * Math.abs(b[1] - a[1])).map(([a, b]) => [Math.min(a[0], b[0]) - 3.4, Math.max(a[0], b[0]) + 3.4, Math.min(a[1], b[1]), Math.max(a[1], b[1])]);
const broken = (x, y) => { if (!NS.some(b => x > b[0] && x < b[1] && y >= b[2] && y <= b[3])) return 0; const k = vn(x / 5, y / 2.6, 35) + .5 * vn(x / 3, y / .9, 36); const b = (Math.round(k * 7) / 7 - .75) * 1.9; return near(x, y, P.gate, 0) ? -Math.abs(b) * (x < 62 ? .45 : 1) : b; };
function target(x, y) {
  const w = warp(x, y, 3.2), v = warp(x, y, 1.5), quiet = near(x, y, P.village, 0) && inside(x, y, P.village) || near(x, y, P.gate, 0), c = quiet ? v : w; let on = inside(c[0] + broken(x, y), c[1], P.coast), z = null;
  for (const s of P.shelves) if ((!s.shore || on) && near(v[0], v[1], s.poly, 0) && inside(v[0], v[1], s.poly)) { z = s.z + (vn(x / 6, y / 5, 37) - .5) * (s.rough == null ? .3 : s.rough); if (s.fall) z += (y - s.fall.y) * s.fall.per; on = on || s.z > 0; }
  if (z == null) { if (!on) return null; z = country(x, y); const e = -sdfCoast(x, y); if (e < 7) z -= (1 - e / 7) * (1.4 + 2.4 * vn(x / 11, y / 9, 25)); z = Math.max(z, 1.2); }
  /* footpaths: a level bed worn into the rock, its sides let down */
  for (const r of P.paths) { if (!r.z || !near(x, y, r.pts, 9)) continue; const [q, u] = zline(x, y, r.pts, r.z), hw = r.width / 2 + .45; if (q < hw) z = u; else if (q < hw + 7) { const g = (q - hw) * .62; z = clamp(z, u - g, u + g); } }
  for (const p of P.ponds) { const q = pondQ(p, x, y); if (q < 1) z = lerp(p.surface, p.bed, sm(1, .7, q)) - .02; else if (q < 1.6) z = lerp(p.surface + .22, z, sm(1, 1.6, q)); }
  return z; }
const pondQ = (p, x, y) => Math.hypot((x - p.c[0]) / p.r[0], (y - p.c[1]) / p.r[1]) + (vn(x / 7, y / 6, 61) - .5) * .34;
/* how far from the coast line, below 0 on land. Asked for close by only; far off, a round number is enough */
const CS = P.coast.map((a, i) => [a, P.coast[(i + 1) % P.coast.length]]);
function sdfCoast(x, y) { let d = 1e9; for (const [a, b] of CS) { if (Math.min(a[0], b[0]) - d > x || Math.max(a[0], b[0]) + d < x || Math.min(a[1], b[1]) - d > y || Math.max(a[1], b[1]) + d < y) continue; const q = segd(x, y, a, b); if (q < d) d = q; } return inside(x, y, P.coast) ? -d : d; }

/* ---- the faces let down from their lips, one column of x at a time, from the north edge to the south ---- */
const PER = 4, ROWS = P.SIZE[1] * PER + 1, COL = new Map();
function column(i) { let c = COL.get(i); if (c) return c; const x = P.X0 + i / PER, z = new Float32Array(ROWS), f = new Uint8Array(ROWS); let up = -99;
  for (let j = 0; j < ROWS; j++) { const y = P.Y1 - j / PER, t = target(x, y); up -= FACE / PER; let v; if (t == null) { v = bed(x, y, Math.max(0, sdfCoast(x, y))); } else v = t;
    if (up > v + .02 && up > LOW) { f[j] = 1; v = up; } else if (t != null || v > LOW) up = v; else up = Math.max(up, -99);
    z[j] = v; }
  c = { z, f }; COL.set(i, c); return c; }
const NX = P.SIZE[0] * PER + 1, at = (x, y) => [clamp(Math.round((x - P.X0) * PER), 0, NX - 1), clamp(Math.round((P.Y1 - y) * PER), 0, ROWS - 1)];
/* where a face is let down beside open water its side is as straight as the column it hangs in. There the edge wanders by a hand or two, in steps a foot long; in the gap it only gives, so no ship loses water by it */
const SIDES = Array.from({ length: ROWS }, (_, j) => { const y = P.Y1 - j / PER; return NS.filter(b => y >= b[2] - 10 && y <= b[3] + .5).map(b => [b[0], b[1]]); });
const frayed = (x, y) => { const s = SIDES[clamp(Math.round((P.Y1 - y) * PER), 0, ROWS - 1)]; if (!s.some(b => x > b[0] && x < b[1])) return 0; const k = Math.round((.6 * vn(3.7, y / .52, 38) + .4 * vn(7.1, y / 1.7, 39)) * 9) / 9; return near(x, y, P.gate, 0) ? (x < 62 ? 1 : -1) * k * .42 : (k - .5) * .5; };
/* the rock itself, without anything built on it */
const rock = (x, y) => { const [i, j] = at(x + frayed(x, y), y); return column(i).z[j]; };
/* true where the ground at this point is the face of a drop to the south */
const face = (x, y) => { const [i, j] = at(x + frayed(x, y), y); return column(i).f[j] === 1; };

/* ---- what is built: floors, decks, stairs. The height there is the floor's own ---- */
const MADE = []; { const r = (a, b, c, d) => [[a, c], [b, c], [b, d], [a, d]];
  for (const w of P.decks) MADE.push({ id: w.id, poly: w.poly, z: w.z });
  for (const w of P.walks) for (let i = 1; i < w.pts.length; i++) { const a = w.pts[i - 1], b = w.pts[i], za = Array.isArray(w.z) ? w.z[i - 1] : w.z, zb = Array.isArray(w.z) ? w.z[i] : w.z, h = w.width / 2, ew = Math.abs(b[1] - a[1]) < .01, hs = h * P.DEPTH; if (!ew && Math.abs(b[0] - a[0]) > .01) throw Error('a boardwalk runs square: ' + w.id);
    MADE.push(ew ? { id: w.id, poly: r(Math.min(a[0], b[0]) - (za === zb ? h : 0), Math.max(a[0], b[0]) + (za === zb ? h : 0), a[1] - hs, a[1] + hs), z: za, a, b, za, zb, ew } : { id: w.id, poly: r(a[0] - h, a[0] + h, Math.min(a[1], b[1]) - (za === zb ? hs : 0), Math.max(a[1], b[1]) + (za === zb ? hs : 0)), z: za, a, b, za, zb }); }
  MADE.sort((a, b) => (a.za !== a.zb) - (b.za !== b.zb)); }
/* made(x, y) -> the floor there, or null. Level decks win over stairs, so a landing is flat; the highest wins where two meet */
function made(x, y) { let v = null, ramp = null; for (const m of MADE) { if (!near(x, y, m.poly, 0)) continue; if (!inside(x, y, m.poly)) continue; if (m.a && m.za !== m.zb) { const t = m.ew ? (x - m.a[0]) / (m.b[0] - m.a[0]) : (y - m.a[1]) / (m.b[1] - m.a[1]), z = lerp(m.za, m.zb, clamp(t, 0, 1)); if (ramp == null || z > ramp) ramp = z; } else if (v == null || m.z > v) v = m.z; } return v != null ? v : ramp; }
const lotAt = (x, y) => { for (const l of P.lots) { const w = l.size[0] / 2, d = l.size[1] * P.DEPTH; if (Math.abs(x - l.at[0]) <= w && y >= l.at[1] && y <= l.at[1] + d) return l; } return null; };
/* the slip: a true plane from the yard down into the water */
const slip = (x, y) => { const S = P.slip; return Math.abs(y - S.y) <= S.half * P.DEPTH && x <= S.foot.x + 1.3 - 1.8 * vn(y / .8, 3, 73) && x >= S.head.x - 1 ? lerp(S.foot.z, S.head.z, clamp((x - S.foot.x) / (S.head.x - S.foot.x), 0, 1)) : null; };
/* and the stone tipped down either side of it and off its end, which is what holds it: the shoulder falls away into deep water */
const tipped = (x, y) => { const S = P.slip, dx = Math.max(0, x - S.foot.x - 1), dy = Math.max(0, Math.abs(y - S.y) / P.DEPTH - S.half), d = Math.hypot(dx, dy); if (x < -152 || d > 6) return -99; return lerp(S.foot.z, S.head.z, clamp((x - S.foot.x) / (S.head.x - S.foot.x), 0, 1)) - .25 - d * (1 + 1.1 * vn(x / 2.2, y / 1.6, 71)) - (vn(x / 1.1, y / .9, 72) - .3) * 1.1; };
function height(x, y) { const q = slip(x, y); if (q != null) return q; const m = made(x, y); if (m != null) return m; if (near(x, y, [[P.slip.foot.x - 14, P.slip.y - 6], [P.slip.foot.x + 8, P.slip.y + 6]], 0)) { const r = rock(x, y); if (r < 1) return Math.max(r, tipped(x, y)); } const l = lotAt(x, y); if (l && l.floor !== false) return l.z; return clamp(rock(x, y), P.RANGE[0] + .1, P.RANGE[1] - .1); }
/* still water: a pond's level, or null */
function still(x, y) { for (const p of P.ponds) if (near(x, y, [[p.c[0] - p.r[0] * 1.4, p.c[1] - p.r[1] * 1.4], [p.c[0] + p.r[0] * 1.4, p.c[1] + p.r[1] * 1.4]], 0) && pondQ(p, x, y) < 1.15 && height(x, y) < p.surface - .01) return p.surface; return null; }
module.exports = { height, rock, face, made, still, target, column, lotAt, sdfCoast, pondQ, MADE, sdf, inside, segd, lined, zline, sm, lerp, clamp, vn, h2, prof, near, box, FACE };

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
const prof = (t, d) => { for (let i = 1; i < t.length; i++) if (d <= t[i][0]) return lerp(t[i - 1][1], t[i][1], (d - t[i - 1][0]) / (t[i][0] - t[i - 1][0])); return t[t.length - 1][1]; };
/* a line with heights along it: [distance to it, height at the nearest point, how far along] */
const zline = (x, y, pts, z) => { let bd = 1e9, bz = 0, s = 0, bs = 0;
  for (let i = 1; i < pts.length; i++) { const a = pts[i - 1], b = pts[i], vx = b[0] - a[0], vy = b[1] - a[1], L = Math.hypot(vx, vy), t = clamp(((x - a[0]) * vx + (y - a[1]) * vy) / (L * L), 0, 1), d = Math.hypot(x - a[0] - t * vx, y - a[1] - t * vy);
    if (d < bd) { bd = d; bz = typeof z === 'number' ? z : lerp(z[i - 1], z[i], t); bs = s + t * L; } s += L; } return [bd, bz, bs]; };
/* the y of a west-to-east line at x */
const lineY = (l, x) => { for (let i = 1; i < l.length; i++) if (x <= l[i][0]) return lerp(l[i - 1][1], l[i][1], clamp((x - l[i - 1][0]) / (l[i][0] - l[i - 1][0]), 0, 1)); return l[l.length - 1][1]; };
const near = (x, y, pts, m) => { let b = pts.box; if (!b) { b = [1e9, 1e9, -1e9, -1e9]; for (const [a, c] of pts) { b[0] = Math.min(b[0], a); b[2] = Math.max(b[2], a); b[1] = Math.min(b[1], c); b[3] = Math.max(b[3], c); } Object.defineProperty(pts, 'box', { value: b, enumerable: false }); } return x > b[0] - m && x < b[2] + m && y > b[1] - m && y < b[3] + m; };

/* the north shore's land is closed far outside the region: a closing line nearer than that would be taken for a shore, and the hill would sink towards the map's edge */
const NORTH = [[-900, 44]].concat(P.north, [[900, 99], [900, 900], [-900, 900]]), SOUTH = P.south.concat([[520, -340], [-520, -340]]), WALLS = P.quays, APRON = P.apron;
const WAYS = P.roads.concat(P.lanes, P.paths.filter(p => p.z));
const shore = (x, y) => Math.min(sdf(x, y, NORTH), sdf(x, y, SOUTH));                                    // + over water, - inside the land
const wallD = (x, y) => { let d = 1e9; for (const w of WALLS) d = Math.min(d, segd(x, y, w.a, w.b)); return d; };
const onApron = (x, y) => APRON.some(p => near(x, y, p, 0) && inside(x, y, p));
const NB = require('./neighbours.json'), MEAN = NB.timber_bay.map((v, i) => (v + NB.chart_river[i]) / 2);
const seamZ = (y) => { if (y < 139) { const u = clamp((y - NB.first_row_y) / NB.row_every_m, 0, MEAN.length - 1.0001), i = Math.floor(u); return lerp(MEAN[i], MEAN[i + 1], u - i); } return seamLand(y); }, seamLand = (y) => { const u = clamp((y - P.seam.from) / P.seam.step, 0, P.seam.z.length - 1.0001), i = Math.floor(u); return lerp(P.seam.z[i], P.seam.z[i + 1], u - i); };

function plateau(x, y) { let s = 0, t = 0; for (const [a, b, z] of P.spots) { const d = (a - x) ** 2 + ((b - y) * 1.35) ** 2 + 260, w = 1 / (d * d * d); s += w; t += w * z; }
  return t / s + (vn(x / 17, y / 14, 7) - .5) * 1.1 + (vn(x / 6, y / 5, 11) - .5) * .4; }
const BANK = [[0, 0], [2, .7], [5, 1.7], [9, 2.7], [14, 3.3], [30, 4.4], [60, 9], [90, 16], [999, 60]], REED = [[0, 0], [5, .5], [12, 1.4], [20, 2.4], [30, 3.4], [60, 7], [999, 60]], ROCK = [[0, 0], [1.2, 1.2], [3, 2.4], [7, 3.6], [13, 4.6], [18, 8], [24, 13], [999, 60]];
const SLACK = [[0, 0], [6, -.45], [16, -1], [30, -1.9], [50, -3.4], [80, -5.2], [120, -6.4]], STEEP = [[0, -.1], [1.4, -1.2], [4, -2.2], [10, -3.4], [24, -5], [60, -6.4]];
const still0 = (x, y) => { for (const p of P.ponds) if (Math.hypot((x - p.c[0]) / p.r[0], (y - p.c[1]) / p.r[1]) < 1.25 && y > P.pond.weir.a[1]) return p.surface; return null; };

/* a road's height as its whole neighbourhood feels it: in the crook of a bend the nearest point leaps from one leg to the other, this does not */
const ALONG = {}; function felt(r, x, y) { const l = ALONG[r.id] || (ALONG[r.id] = r.pts.slice(1).flatMap((b, i) => { const a = r.pts[i], n = Math.ceil(Math.hypot(b[0] - a[0], b[1] - a[1]) * 2); return Array.from({ length: n }, (_, k) => [lerp(a[0], b[0], k / n), lerp(a[1], b[1], k / n), lerp(r.z[i], r.z[i + 1], k / n)]); })); let s = 0, t = 0; for (const [a, b, z] of l) { const d = (a - x) ** 2 + (b - y) ** 2 + .2, w = 1 / (d * d); s += w; t += w * z; } return t / s; }

function height(x, y) {
  if (x > 479.4) return seamZ(y);
  const wn = wallD(x, y), nd = sdf(x, y, NORTH), sd = sdf(x, y, SOUTH), d0 = Math.min(nd, sd), south = sd < nd;
  const point = sm(246, 262, x) * sm(352, 338, x) * (south ? 0 : 1), rough = sm(3, 11, wn) * sm(476, 440, x) * (Math.abs(x - P.ramp.x) < 14 && y < 70 && y > 30 ? 0 : 1);
  const wob = ((vn(x / 13, y / 11, 3) - .5) * 5 + (vn(x / 4.5, y / 4, 5) - .5) * (1.6 + point * 1.6)) * rough, d = d0 + wob * sm(34, 16, Math.abs(d0)), land = wn < 3 ? d0 < 0 : d < 0; let z;
  if (!land) { const o = Math.max(0, d), open = lerp(prof(south ? SLACK : P.steepTo, o), prof(STEEP, o), point); z = open + (vn(x / 21, y / 13, 21) - .5) * .9 * sm(6, 26, d) + (vn(x / 7, y / 5, 22) - .5) * .25 * sm(3, 14, d);
    /* the point's foot runs out under water */ { const q = Math.hypot(x - P.ledges.at[0], (y - P.ledges.at[1]) * 1.5) + (vn(x / 5, y / 4, 41) - .5) * 7; if (q < 40) z = Math.max(z, prof([[0, P.ledges.top], [7, P.ledges.top - .3], [13, -3.2], [22, -5.4], [40, -7]], q)); }
    for (const c of P.cribs) { const q = Math.hypot(x - c.at[0], y - c.at[1]); if (q < 9) z = Math.max(z, prof([[0, -2.6], [2.6, -3], [6, -5], [9, -7]], q)); }
    let c = 1e9; if (near(x, y, P.way.pts, 90)) c = P.way.bed + Math.max(0, lined(x, y, P.way.pts) - P.way.half) / 7 + (vn(x / 31, y / 19, 25) - .5) * .5 * sm(0, 1, 1);
    for (const g of P.dredges) if (near(x, y, g.poly, 30)) { const s = sdf(x, y, g.poly); if (s < 26) c = Math.min(c, g.bed + Math.max(0, s) / 4.5); } if (z > c) z = c;
  } else {
    const din = Math.max(0, -d), top = plateau(x, y), bank = lerp(lerp(prof(BANK, din), prof(REED, din), south ? 1 : sm(352, 392, x)), prof(ROCK, din), point); z = Math.min(bank, top); if (south) z = Math.min(z, 3.8 + (vn(x / 14, y / 9, 13) - .5) * .5);
    if (onApron(x, y)) z = 3.4;
    for (const b of P.benches) { if (!near(x, y, b.poly, 16)) continue; const s = sdf(x, y, b.poly), w = b.wall; if (s <= 0) z = onApron(x, y) ? z : b.z; else if (s < 14 && !onApron(x, y) && !(b !== P.benches[0] && inside(x, y, P.benches[0].poly))) { if (w && y < w[0][1]) { if (x > w[0][0] - 1 && x < w[1][0] + 1) z = Math.min(z, b.foot); } else z = lerp(b.z, z, sm(0, 14, s)); } }
    for (const b of P.bluffs) { const l = b.line, x0 = l[0][0], x1 = l[l.length - 1][0]; if (x < x0 - 2 || x > x1 + 2) continue; const ly = lineY(l, x) + (vn(x / 5, 1, 27) - .5) * 1.6; if (y < ly - 14 || y > ly + 18) continue; const e = Math.min(sm(x0 - 1, x0 + 9, x), sm(x1 + 1, x1 - 9, x)); if (e <= 0) continue;
      if (y < ly && y > ly - 12) z = lerp(z, Math.min(z, b.foot), e * sm(ly - 12, ly - 4, y)); if (y >= ly) z = lerp(z, Math.max(z, lerp(b.top + (vn(x / 7, 3, 28) - .5) * 1.2, z, sm(ly + 5, ly + 18, y))), e); }
    /* the pond lies in a hollow; the brook has cut its own bed */
    for (const p of P.ponds) { const q = Math.hypot((x - p.c[0]) / p.r[0], (y - p.c[1]) / p.r[1]) + (vn(x / 6, y / 6, 61) - .5) * .14; if (y > P.pond.weir.a[1]) { if (q < 1) z = lerp(p.surface, p.bed, sm(1, .7, q)) - .02; else if (q < 1.6) z = lerp(p.surface + .3, z, sm(1, 1.6, q)); } else if (y > P.pond.weir.a[1] - 11 && (x > P.pond.weir.b[0] || x < P.pond.weir.a[0])) { const e = Math.hypot((x - p.c[0]) / p.r[0], (P.pond.weir.a[1] - p.c[1]) / p.r[1]); /* beside the weir the bank that holds the pond goes on, and lets itself down in ten metres */ if (e < 1.6) z = lerp(z, Math.max(z, lerp(p.surface + .3, z, sm(1, 1.6, e))), sm(P.pond.weir.a[1] - 11, P.pond.weir.a[1], y)); } }
    { const W = P.pond.weir; if (y <= W.a[1] && y > W.a[1] - 9 && x > W.a[0] - 6 && x < W.b[0] + 6) z = lerp(Math.min(z, W.foot), z, Math.max(sm(W.a[1] - 3, W.a[1] - 9, y), sm(W.b[0] - 1, W.b[0] + 6, x), sm(W.a[0] + 1, W.a[0] - 6, x))); if (y > W.a[1] && y < W.a[1] + 1.4 && x > W.a[0] && x < W.b[0]) z = Math.abs(x - P.brook.pts[6][0]) < 2.6 ? W.top - .5 : W.top; }
    if (near(x, y, P.brook.pts, 12)) { const [q, b] = zline(x, y, P.brook.pts, P.brook.z), h = P.brook.half + (vn(x / 4, y / 4, 63) - .5) * 1.1; const inPond = P.ponds.some(p => y > P.pond.weir.a[1] && Math.hypot((x - p.c[0]) / p.r[0], (y - p.c[1]) / p.r[1]) < 1); if (!inPond && q < h + 9 && !(y > 159 && y < 162.2)) z = Math.min(z, q < h ? b - .1 * (1 - q / h) : b + (q - h) / (y < 70 ? 1.3 : 1.05)); }
    /* lots stand level, and the ground is let down from them */
    for (const l of P.lots) { const w = l.size[0] / 2 + .8, dn = l.size[1] * P.DEPTH, dx = Math.max(0, Math.abs(x - l.at[0]) - w), dy = Math.max(0, l.at[1] - 1 - y, y - l.at[1] - dn - .8), q = Math.hypot(dx, dy); if (q < 6 && !onApron(x, y) && !(l.group === 'upper' && y < 98) && !(l.group === 'lower' && y > 97.9)) z = q === 0 ? l.z : lerp(l.z, z, sm(0, 6, q)); }
    /* ways: a level bed, its sides let down into the ground */
    for (const r of WAYS) { if (!near(x, y, r.pts, 14)) continue; const [q, v] = zline(x, y, r.pts, r.z), hw = r.width / 2 + .7, bridge = r.id === 'road.psa.king_west' && Math.abs(x + 231) < 4.6; if (bridge && (q < hw || lined(x, y, P.brook.pts) < P.brook.half + 1.2)) continue; /* the road's bank does not dam the brook: the bridge stands there */ const up = y > 97.95 && x < 98 && x > -158, low = y <= 97.95 && x < 98 && x > -158 && y > 73; if (q < hw) { if (!onApron(x, y)) z = v; } else if (!onApron(x, y) && !up && !low && q < hw + 9) { const g = (q - hw) / 2.2; z = clamp(z, v - g, v + g); } }
    /* the two ends of the terrace. The ground before the wall climbs to meet the street behind it, so the wall runs out into the hill (pieces terrace_end_e and _w) */
    for (const e of P.terrace_ends) { const [a, b] = e.x, lo = Math.min(a, e.out), hi = Math.max(a, e.out); if (x < lo || x > hi || y < e.y[0] || y > e.y[1]) continue; const r = P.roads.find(r => r.id === e.road), [q, v] = zline(x, y, r.pts, r.z), t = clamp((x - a) / (b - a), 0, 1), side = e.top == null ? lineY(r.pts, x) - r.width / 2 - .7 : 98.4, slope = lerp(e.low, e.top == null ? v : e.top, clamp((y - e.y[0]) / (side - e.y[0]), 0, 1));
      if (q > r.width / 2 + .7) { const s = y < 98 ? lerp(e.low, slope, t) : e.top == null ? lerp(10, slope, t) : z, k = e.top == null ? sm(e.out, e.out - Math.sign(e.out - a) * 9, x) : /* the foot of the end runs out into the flat below it */ sm(e.y[0], e.y[0] + 3.6, y); z = lerp(z, e.top == null ? s : lerp(s, lerp(v, felt(r, x, y), sm(r.width / 2 + .7, r.width / 2 + 1.1, q)), (1 - sm(r.width / 2 + .7, 8, q)) * t), k); } }
    /* the stairs, cut back into the terrace */
    for (const p of P.paths) if (p.surface === 'stair') { const [x0, yT] = p.pts[0], yB = p.pts[1][1]; if (Math.abs(x - x0) < p.width / 2 && y > yB - 1 && y < yT) z = lerp(4, 10, clamp((y - yB) / (98 - yB), 0, 1)); }
  }
  /* planes that run down into the river: the stone ramp, the launching ways, the mending slip. Under water the made ground slopes away to the river's bed on all sides */
  { const R = P.ramp, v = Math.abs(x - R.x); if (v < R.half + 8 && y > R.foot.y - 10 && y < R.head.y + 2) { const t = clamp((y - R.foot.y) / (R.head.y - R.foot.y), 0, 1), r = lerp(R.foot.z, R.head.z, t); if (v <= R.half) z = y < R.foot.y ? Math.min(z, R.foot.z) : r; else if (!land || y < 62) z = Math.min(z, Math.max(r - .6, -4.4) + (v - R.half) * .5); } }
  { const R = P.ways, v = Math.max(0, R.x[0] - x, x - R.x[1]); if (v < 9 && y > R.foot.y - 10 && y < R.head.y + 9) { const t = clamp((y - R.foot.y) / (R.head.y - R.foot.y), 0, 1), r = lerp(R.foot.z, R.head.z, t) + Math.max(0, y - R.head.y) * .09; if (v <= 0) z = y < R.foot.y ? Math.min(z, R.foot.z) : y > R.head.y ? Math.min(z, r) : r; else z = lerp(Math.min(z, r + v * .4), z, sm(3, 9, v)); z = Math.max(z, r - Math.hypot(v, Math.max(0, R.foot.y - y)) * .8); } }
  { const R = P.slip, v = Math.abs(x - R.x); if (v < R.half + 7 && y > R.foot.y - 8 && y < R.head.y + 2) { const t = clamp((y - R.foot.y) / (R.head.y - R.foot.y), 0, 1), r = lerp(R.foot.z, R.head.z, t); if (v <= R.half) z = y < R.foot.y ? Math.min(z, R.foot.z) : r; else z = lerp(Math.min(z, r + (v - R.half) * .5), z, sm(R.half + 2, R.half + 7, v)); z = Math.max(z, r - Math.hypot(Math.max(0, v - R.half), Math.max(0, R.foot.y - y)) * .8); } }
  /* the edge meets Timber Bay as the chart planned it */
  if (x > 430) z = lerp(z, seamZ(y), sm(430, 478, x));
  return clamp(z, -23.9, 23.9); }
/* water that stands or runs above the river: the pond and the brook; its level, or null */
function still(x, y) { const s = still0(x, y); if (s != null) return height(x, y) < s - .01 ? s : null; if (y < 66 || !near(x, y, P.brook.pts, 5)) return null; const [q, b] = zline(x, y, P.brook.pts, P.brook.z); if (q > P.brook.half + .8 || y > 159 && y < 162.2) return null; const l = b + P.brook.water; return l > 1.4 && height(x, y) < l - .02 ? l : null; }
module.exports = { height, still, shore, sdf, inside, segd, lined, zline, sm, lerp, clamp, vn, h2, prof, lineY, near, wallD, onApron, seamZ, NORTH, SOUTH, APRON };

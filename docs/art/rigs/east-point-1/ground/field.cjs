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
    if (d < bd) { bd = d; bz = typeof z === 'number' ? z : z.length === pts.length ? lerp(z[i - 1], z[i], t) : null; bs = s + t * L; } s += L; }
  if (bz === null) bz = lerp(z[0], z[1], bs / s); return [bd, bz, bs]; };
/* the y of a west-to-east line at x */
const lineY = (l, x) => { for (let i = 1; i < l.length; i++) if (x <= l[i][0]) return lerp(l[i - 1][1], l[i][1], clamp((x - l[i - 1][0]) / (l[i][0] - l[i - 1][0]), 0, 1)); return l[l.length - 1][1]; };
const near = (x, y, pts, m) => { let x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9; for (const [a, b] of pts) { x0 = Math.min(x0, a); x1 = Math.max(x1, a); y0 = Math.min(y0, b); y1 = Math.max(y1, b); } return x > x0 - m && x < x1 + m && y > y0 - m && y < y1 + m; };

const HILL = P.roads.filter(r => r.id === 'road.epw.hill'), WAYS = HILL.concat(P.roads.filter(r => !HILL.includes(r)), P.lanes, P.paths.filter(p => p.z)), WALLS = P.quays, APRON = P.apron[0], BW = [P.breakwater.south, P.breakwater.north];
const wallD = (x, y) => { let d = 1e9; for (const w of WALLS) d = Math.min(d, segd(x, y, w.a, w.b)); return d; };

function plateau(x, y) { // the country before anybody built on it: a low red back rising to the hill behind the street, falling away east and south
  const hill = Math.exp(-(((x - 20) / 105) ** 2 + ((y - 168) / 46) ** 2)), point = sm(-100, -150, x), east = sm(210, 330, x), south = sm(-60, -120, y);
  let z = 7.4 + hill * 6.4 + point * (1.0 - hill) + east * 1.4 * sm(-60, 40, y) - south * 1.6;
  if (y < 96) z = lerp(z, Math.min(z, 4.0 + sm(214, 300, x) * 1.0 + sm(330, 430, x) * 1.6), sm(96, 76, y) * sm(205, 216, x) * (1 - sm(-60, -120, y) * .0));
  z += (vn(x / 19, y / 15, 7) - .5) * 1.5 + (vn(x / 7, y / 6, 11) - .5) * .5;
  return z; }
function natural(x, y, din, d0) {
  const top = plateau(x, y), k = sm(8, 40, din); let z = Math.min(prof([[0, 0], [2, .8], [5, 1.9], [9, 3], [18, 4.4], [40, 6.6], [80, 9], [999, 40]], din), lerp(Math.min(top, 5.6), top, k));
  for (const c of P.sea_cliffs) { if (!near(x, y, c.line, 30)) continue; const d = lined(x, y, c.line), a = c.line[0][0], b = c.line[c.line.length - 1][0], lo = Math.min(a, b), hi = Math.max(a, b), e = c.id === 'cliff.epw_point' ? sm(-128, -142, x) * sm(116, 104, y) : sm(98, 126, x); if (e <= 0) continue;
    const lip = c.top + (vn(x / 9, y / 9, 23) - .5) * 1.4, w = 1.1 + vn(x / 4, y / 4, 29) * 1.3; const f = prof([[0, .1], [w, 1.1], [w + .5, lip - .7], [w + 2.2, lip], [30, lip + .4]], d0 > 0 ? 0 : d); if (d < 30) z = lerp(z, Math.min(f, top + 1.2), e * sm(30, 9, d)); }
  return z; }

function height(x, y) {
  const wn = wallD(x, y), slipNear = Math.abs(y - P.slip.y) < 16 && x > 90 && x < 215;
  const wob = (vn(x / 11, y / 11, 3) - .5) * 5 + (vn(x / 4, y / 4, 5) - .5) * 1.8, rough = sm(4, 12, wn) * (slipNear ? 0 : 1) * (inside(x, y, APRON) ? 0 : 1);
  const d0 = sdf(x, y, P.coast), d = d0 + wob * rough * sm(40, 20, Math.abs(d0)), land = wn < 3 ? d0 < 0 : d < 0;
  let z;
  if (!land) {
    z = prof(P.steepTo, Math.max(0, d)) + (vn(x / 15, y / 13, 21) - .5) * .9 * sm(6, 24, d);
    const strait = sm(196, 252, y) * sm(-96, -10, x) + sm(210, 256, y) * 0; z = lerp(z, Math.min(z, -10), clamp(strait, 0, 1));
    /* off the light the rock goes straight down: a boat may pass close under it */
    { const e = sm(-236, -242, x) * sm(92, 100, y) * sm(136, 126, y); if (e > 0) z = lerp(z, Math.min(z, prof([[0, -.7], [1.2, -2.4], [3, -4.2], [8, -5.2], [40, -5.4]], Math.max(0, d))), e); }
    /* the tide pools: a shelf of ledge */
    { const s = sdf(x, y, P.pools.poly); if (s < 10) { const pit = vn(x / 3.4, y / 2.6, 81), t = -.9 + (vn(x / 8, y / 6, 83) - .5) * 1.1 - (pit > .7 ? (pit - .7) * 2.4 : 0); z = Math.max(z, lerp(t, -5, sm(0, 10, s))); } }
    { const s = sdf(x, y, P.beach.poly); if (s < 16) { const t = -clamp(-d0 * -1, 0, 40) * .085 - .1; z = Math.max(z, lerp(Math.max(-3.4, t), -5.4, sm(0, 16, s))); } }
    { const q = Math.hypot((x - P.ledges.at[0]) * .8, (y - P.ledges.at[1]) * 1.3) + (vn(x / 5, y / 5, 41) - .5) * 8; if (q < 60) z = Math.max(z, Math.min(P.ledges.top - vn(x / 3, y / 3, 43) * .9 * sm(0, 5, q), prof([[0, -.7], [9, -1], [16, -2.6], [26, -4.6], [60, -7]], q))); }
    /* and the rocks on it */
    for (const r of P.rocks) { const q = Math.hypot((x - r.at[0]) / r.half[0], (y - r.at[1] - r.half[1]) / r.half[1]); if (q < 1.9) z = Math.max(z, r.z - 1.4 * Math.max(0, q - 1) + r.rise * sm(.95, .5, q)); }
    /* dredged water and its banks */
    let c = 1e9; if (near(x, y, P.way.pts, 60)) { const w = lined(x, y, P.way.pts); c = Math.min(c, P.way.bed + Math.max(0, w - P.way.half) / 2.6); }
    for (const g of P.dredges) { if (!near(x, y, g.poly, 24)) continue; const s = sdf(x, y, g.poly); if (s < 20) c = Math.min(c, g.bed + Math.max(0, s) / 2.2); }
    if (z > c) z = c;
    /* the breakwater, over the bed and never over the land */
    for (const pts of BW) { if (!near(x, y, pts, 24)) continue; const q = lined(x, y, pts); if (q < 22) { const j = (vn(x / 2.4, y / 2.4, 51) - .5) * 1.1 * sm(P.breakwater.half, P.breakwater.half + 1.5, q); z = Math.max(z, P.breakwater.crest - Math.max(0, q - P.breakwater.half) / P.breakwater.side + j); } }
  } else {
    z = natural(x, y, Math.max(0, -d), d0);
    if (inside(x, y, APRON)) z = 3.4 + .2 * sm(74, 84, y);
    else { const s = near(x, y, APRON, 16) ? sdf(x, y, APRON) : 99; if (s < 14 && (y < 84 || x > 212 || x < -118) ) z = lerp(clamp(z, 3.4, 3.4 + s * .5), z, sm(7, 14, s)); }
    /* the breakwater's roots come up out of the land */
    for (const pts of BW) { if (!near(x, y, pts, 10)) continue; const q = lined(x, y, pts); if (q < P.breakwater.half + 1) z = Math.max(z, P.breakwater.crest); }
    /* the shelf behind the lorry road, the street's terrace, its wall a true step */
    if (x > -118 && x < 212 && y >= 84 && y < 90) z = lerp(clamp(z, 3.6, 3.6 + (y - 84) * .5), 3.6, sm(-118, -108, x));
    for (const b of P.benches) { const s = near(x, y, b.poly, 16) ? sdf(x, y, b.poly) : 99; if (s <= 0) z = b.z; else if (s < 14) { const south = b.wall && y < b.wall[0][1]; if (south && x > b.wall[0][0] - 2 && x < b.wall[1][0] + 2) z = Math.min(z, b.foot); else if (!south) z = lerp(b.z, z, sm(0, 14, s)); } }
    for (const b of P.bluffs) { const x0 = b.line[0][0], x1 = b.line[b.line.length - 1][0]; if (x < x0 - 14 || x > x1 + 14 || y < b.line[0][1] - 40 || y > b.line[0][1] + 40) continue; const ly = lineY(b.line, x), e = Math.min(sm(x0 - 1, x0 + 9, x), sm(x1 + 1, x1 - 9, x)); if (e <= 0) continue;
      if (y < ly && y > ly - 12) z = lerp(z, Math.min(z, b.foot), e * sm(ly - 12, ly - 4, y)); if (y >= ly && y < ly + 18) z = lerp(z, Math.max(z, lerp(b.top, z, sm(ly + 5, ly + 18, y))), e); }
    /* lots stand level, and the ground is let down from them */
    for (const l of P.lots) { const w = l.size[0] / 2 + .8, dn = l.size[1] * P.DEPTH, dx = Math.max(0, Math.abs(x - l.at[0]) - w), dy = Math.max(0, l.at[1] - 1.2 - y, y - l.at[1] - dn - .8), q = Math.hypot(dx, dy); if (q < 6) z = q === 0 ? l.z : lerp(l.z, z, sm(0, 6, q)); }
    /* ways: a level bed, its sides let down into the ground */
    for (const r of WAYS) { if (!near(x, y, r.pts, 14)) continue; const [q, v] = zline(x, y, r.pts, r.z), hw = r.width / 2 + .7; if (q < hw) { if (!(inside(x, y, APRON) && r.id === 'road.epw.wharf')) z = v; } else if (inside(x, y, APRON)) { if (r.id !== 'road.epw.wharf' && q < hw + 9) z = Math.max(z, v - (q - hw) / 2.4); } else if (!(y > 84 && y < 90 && x > -118 && x < 212) && q < hw + 9) { const g = (q - hw) / 2.4; const s = near(x, y, P.benches[0].poly, 2) && inside(x, y, P.benches[0].poly); z = lerp(z, s ? Math.max(z, v - g) : clamp(z, v - g, v + g), sm(hw + 9, hw + 5, q)); } }
    if (x > -104 && x < 192 && y >= 84 && y < 90) z = 3.6;
    /* the two stairs down the street's wall */
    for (const sx of [-52, 53]) if (Math.abs(x - sx) < 1.4 && y > 82 && y < 90) z = lerp(3.5, 7, clamp((y - 82.4) / 7.4, 0, 1));
    for (const p of P.ponds) { const q = Math.hypot((x - p.c[0]) / p.r[0], (y - p.c[1]) / p.r[1]) + (vn(x / 6, y / 6, 61) - .5) * .16; if (q < 1) z = lerp(p.surface, p.bed, sm(1, .7, q)) - .02; else if (q < 1.7) z = lerp(p.surface + .25, z, sm(1, 1.7, q)); }
  }
  /* the slip runs from the yard down into the water, a true plane between low walls */
  { const S = P.slip, v = Math.abs(y - S.y); if (x > S.foot.x - 6 && x < S.head.x + 4 && v < S.half + 9) { const t = clamp((x - S.foot.x) / (S.level.from - S.foot.x), 0, 1), r = lerp(S.foot.z, S.level.z, t); if (v <= S.half) z = x < S.foot.x ? Math.min(z, S.foot.z) : r; else if (!land && x < 150) { const c = Math.max(r - .0, P.beds.slipFoot); z = Math.min(z, c + (v - S.half) * .9); } } }
  /* the edges meet the neighbours: -4.00 flat by the west door and Harbour Mouth, the strait at -10.00 */
  const e4 = Math.max(sm(-462, -474, x), sm(242, 254, y) * sm(-60, -100, x)); if (!land) { if (x < -100 || y < 242) z = lerp(z, -4, e4); if (y > 242 && x > -100) z = lerp(z, -4 - 6 * sm(-100, -30, x), sm(242, 254, y)); }
  if (x < -474) z = -4; if (y > 254 && x < -100) z = -4; if (y > 254 && x >= -100) z = -4 - 6 * sm(-100, -30, x);
  return clamp(z, -23.9, 23.9); }
/* still water: the pond's level, or null */
function still(x, y) { for (const p of P.ponds) if (Math.hypot((x - p.c[0]) / p.r[0], (y - p.c[1]) / p.r[1]) < 1.2 && height(x, y) < p.surface - .01) return p.surface; return null; }
/* a way as it is driven and drawn: every corner of the plan rounded, 12 m or more on a road where lorries go, and points enough along it. The road kit and the game's own TerrainPlanMath.Catmull both bend a curve through
   the points they are given; through a few far apart it swings metres off the straight, through these it stays on them. -> { pts, z }; z of a way with heights: the height at each point */
function dense(r) { const turn = (a, b, c) => Math.abs(Math.atan2((b[0] - a[0]) * (c[1] - b[1]) - (b[1] - a[1]) * (c[0] - b[0]), (b[0] - a[0]) * (c[0] - b[0]) + (b[1] - a[1]) * (c[1] - b[1]))), p = r.pts.filter((q, i, l) => !i || i === l.length - 1 || turn(l[i - 1], q, l[i + 1]) >= .005), lorry = r.cls === 'route' || r.cls === 'service', o = [], L = (a, b) => Math.hypot(b[0] - a[0], b[1] - a[1]), go = (a, b, t) => [lerp(a[0], b[0], t), lerp(a[1], b[1], t)], run = (a, b) => { const l = L(a, b), n = l > 17 ? Math.ceil((l - 10) / 12) + 2 : Math.max(1, Math.ceil(l / 6)); for (let k = 1; k <= n; k++) o.push(l > 17 ? go(a, b, k === n ? 1 : (5 + (l - 10) * (k - 1) / (n - 2)) / l) : go(a, b, k / n)); };
  let from = p[0]; o.push(from); for (let i = 1; i < p.length; i++) { if (i === p.length - 1) { run(from, p[i]); break; } const A = L(p[i - 1], p[i]), B = L(p[i], p[i + 1]), u = go([0, 0], [p[i][0] - p[i - 1][0], p[i][1] - p[i - 1][1]], 1 / A), v = go([0, 0], [p[i + 1][0] - p[i][0], p[i + 1][1] - p[i][1]], 1 / B), th = turn(p[i - 1], p[i], p[i + 1]);
    const h = Math.tan(th / 2), soft = .5 / (1 / Math.cos(th / 2) - 1), R = Math.min(Math.min(A, B) / 2 / h, Math.max(lorry ? 14 : 1.5, Math.min(soft, 40))), t = R * h, a = go(p[i], p[i - 1], t / A), b = go(p[i], p[i + 1], t / B), side = u[0] * v[1] - u[1] * v[0] > 0 ? 1 : -1, c = [a[0] - u[1] * side * R, a[1] + u[0] * side * R], n = Math.max(1, Math.ceil(R * th / 4), Math.ceil(th / .3)); if (L(from, a) > .05) run(from, a);
    for (let k = 1; k <= n; k++) { const w = th * k / n * side, dx = a[0] - c[0], dy = a[1] - c[1]; o.push([c[0] + dx * Math.cos(w) - dy * Math.sin(w), c[1] + dx * Math.sin(w) + dy * Math.cos(w)]); } from = b; }
  const pts = o.map(q => q.map(w => +w.toFixed(3))); return typeof r.z === 'object' ? { pts, z: pts.map(q => +zline(q[0], q[1], r.pts, r.z)[1].toFixed(3)) } : { pts }; }
module.exports = { height, still, dense, sdf, inside, segd, lined, zline, sm, lerp, clamp, vn, h2, prof, lineY, near, wallD, APRON };

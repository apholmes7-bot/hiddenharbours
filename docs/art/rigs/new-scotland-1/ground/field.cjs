'use strict';
/* The height of the ground at any point, in metres, from places.cjs. One function, read by the ground files, the pictures and the checks. */
const P = require('./places.cjs');
const clamp = (v, a, b) => v < a ? a : v > b ? b : v, sm = (a, b, v) => { v = clamp((v - a) / (b - a), 0, 1); return v * v * (3 - 2 * v); }, lerp = (a, b, t) => a + (b - a) * t;
const h2 = (a, b, s) => { let h = Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(s | 0, 1274126177) | 0; h ^= h >>> 13; h = Math.imul(h, 1103515245) | 0; h ^= h >>> 16; return (h >>> 0) / 4294967296; };
const vn = (x, y, s) => { const X = Math.floor(x), Y = Math.floor(y), a = x - X, b = y - Y, u = a * a * (3 - 2 * a), v = b * b * (3 - 2 * b); return lerp(lerp(h2(X, Y, s), h2(X + 1, Y, s), u), lerp(h2(X, Y + 1, s), h2(X + 1, Y + 1, s), u), v); };
const segd = (x, y, a, b) => { const vx = b[0] - a[0], vy = b[1] - a[1], t = clamp(((x - a[0]) * vx + (y - a[1]) * vy) / (vx * vx + vy * vy || 1), 0, 1); return Math.hypot(x - a[0] - t * vx, y - a[1] - t * vy); };
const lined = (x, y, pts) => { let d = 1e9; for (let i = 1; i < pts.length; i++) d = Math.min(d, segd(x, y, pts[i - 1], pts[i])); return d; };
const inside = (x, y, p) => { let c = false; for (let i = 0, j = p.length - 1; i < p.length; j = i++) if ((p[i][1] > y) !== (p[j][1] > y) && x < (p[j][0] - p[i][0]) * (y - p[i][1]) / (p[j][1] - p[i][1]) + p[i][0]) c = !c; return c; };
const sdf = (x, y, p) => { let d = 1e9; for (let i = 0, j = p.length - 1; i < p.length; j = i++) d = Math.min(d, segd(x, y, p[i], p[j])); return inside(x, y, p) ? -d : d; };   // below 0 inside
const prof = (t, d) => { for (let i = 1; i < t.length; i++) if (d <= t[i][0]) return lerp(t[i - 1][1], t[i][1], (d - t[i - 1][0]) / (t[i][0] - t[i - 1][0])); return t[t.length - 1][1]; };
/* a line with heights along it: [distance to it, height at the nearest point, how far along] */
const zline = (x, y, pts, z) => { let bd = 1e9, bz = 0, s = 0, bs = 0; for (let i = 1; i < pts.length; i++) { const a = pts[i - 1], b = pts[i], vx = b[0] - a[0], vy = b[1] - a[1], L = Math.hypot(vx, vy), t = clamp(((x - a[0]) * vx + (y - a[1]) * vy) / (L * L), 0, 1), d = Math.hypot(x - a[0] - t * vx, y - a[1] - t * vy); if (d < bd) { bd = d; bz = typeof z === 'number' ? z : z.length === pts.length ? lerp(z[i - 1], z[i], t) : null; bs = s + t * L; } s += L; }
  if (bz === null) bz = lerp(z[0], z[1], bs / s); return [bd, bz, bs]; };
const QX0 = -60, walls = P.quays, coast = P.coast;
/* the made ground: inside these the land is flat and ends in a true step */
const APRON = [[[-60, 5], [85, 5], [85, 0], [340, 0], [340, -60], [441, -60], [441, 62], [330, 62], [330, 92], [80, 92], [80, 95], [-60, 95]]];
const WHARF = [[-290, 142], [-219, 142], [-219, 147], [-290, 147]];
const isWallNear = (x, y) => { let d = 1e9; for (const w of walls) d = Math.min(d, segd(x, y, w.a, w.b)); return d; };
const MUD = (x, y) => sm(412, 432, x) * sm(-172, -160, y) * sm(-56, -64, y);
function natural(x, y, din) { // land away from everything built: din metres in from the shore
  const lift = sm(100, 205, y), west = sm(-60, -100, x), east = sm(300, 370, x);
  let top = lerp(5.2, 11.2, lift) + west * .8 * lift + sm(-196, -240, x) * -1.6 * (1 - sm(180, 230, y)) + east * 1.0 * lift - sm(110, 60, y) * 1.0;
  top = lerp(top, lerp(6.2, 4.6, sm(-160, -260, y)), sm(86, 40, y));
  const lump = (vn(x / 17, y / 13, 7) - .5) * 2.2 + (vn(x / 6.5, y / 5, 11) - .5) * .8;
  const shore = prof([[0, 0], [2, 1.0], [4.5, 2.3], [8, 3.6], [16, 5], [34, 7.5], [999, 30]], din);
  return Math.min(shore, top + lump * sm(6, 30, din)); }
function height(x, y) {
  const wob = (vn(x / 9, y / 9, 3) - .5) * 3.2 + (vn(x / 3.6, y / 3.6, 5) - .5) * 1.1, wn = isWallNear(x, y), rough = sm(3, 9, wn) * sm(-352, -342, x) * (y > 84 && x < -296 ? 0 : 1);
  let d = sdf(x, y, coast); const dq = d; if (rough > 0) d += wob * rough;
  let z;
  const land = wn < 3 ? dq < 0 : d < 0;
  if (!land) {
    z = prof(P.steepTo, Math.max(0, d)); z += (vn(x / 14, y / 14, 21) - .5) * 1.6 * sm(4, 20, d) * sm(-19.6, -17.6, z);
    if (x < -354) z = Math.min(z, prof([[0, -4], [1.5, -11], [6, -13.5], [20, -17], [60, -19], [100, -20]], Math.max(0, -358 - x)));                    // under the west cliff the deep comes close in
    if (y > 60 && y < 88 && x > -360 && x < -300) z = Math.max(-9, Math.min(z, -1.2 - (88 - y) * .32));                                                         // blocks at the foot of the south cliff
    const mud = MUD(x, y); if (mud > 0) z = lerp(z, Math.max(-1.75, Math.min(-.4, -1.15 + (vn(x / 12, y / 9, 31) - .5) * .7)), mud);
    if (y > 60 && x > -300 && x < -204) z = Math.max(z, lerp(-10.4, -5.0, sm(60, 78, y)));
    { let w = 1e9; for (const q of walls) if (q.id !== 'wall.nsc_cove_wharf') w = Math.min(w, segd(x, y, q.a[1] === 74 ? [-60, 50] : q.a, q.b)); if (w < 26 && mud < 1) z = lerp(Math.min(z, -7 - w * .17), z, Math.max(mud, sm(12, 26, w), sm(372, 420, x) * (y < -60 ? 1 : 0))); }
  } else z = natural(x, y, -d);
  /* headland */
  if (x < -286 && y > 84) { const s = sdf(x, y, P.headland.poly); if (s < 0) { const e = x > -334 ? sm(0, 16, -Math.min(0, sdf(x, y, [[-400, 60], [-400, 300], [-300, 300], [-296, 215], [-304, 170], [-300, 128], [-300, 88], [-300, 60]]))) : 1; z = lerp(Math.max(z, 5.5), 12 + (vn(x / 11, y / 9, 17) - .5) * 1.1, e); } else if (land) z = Math.max(z, 5.5 - s * .45); }
  /* the ledges */
  { const q = Math.hypot(x - P.ledges.at[0], (y - P.ledges.at[1]) * 1.15), r = q + (vn(x / 5, y / 5, 41) - .5) * 7; if (r < 80) z = Math.max(z, Math.min(P.ledges.top - (vn(x / 3, y / 3, 43)) * .7 * sm(0, 4, r), prof([[0, -1], [13, -1.3], [20, -4.2], [27, -10], [42, -16], [70, -20], [80, -24]], r))); }
  /* dredged water, and the banks of it */
  if (!land) { const F = P.fairway; let c = 1e9; if (x < F.x[1] + 60) c = Math.min(c, F.bed + 1.0 / 2.5 * Math.max(0, F.y[0] - y, y - F.y[1])); const q = Math.hypot(x - P.circle.at[0], y - P.circle.at[1]); c = Math.min(c, P.circle.bed + Math.max(0, q - P.circle.r) / 2.5);
    const w = lined(x, y, P.ferry.way); c = Math.min(c, P.circle.bed + Math.max(0, w - P.ferry.wayWidth / 2) / 1.7);
    for (const g of P.dredges) { const s = sdf(x, y, g.poly); if (s < 40) c = Math.min(c, g.bed + Math.max(0, s) / (g.side || 2.2)); }
    if (z > c) z = c; }
  /* the breakwater, over the bed and never over the land */
  { const q = lined(x, y, P.breakwater.pts); if (q < 40 && !land) { const j = (vn(x / 2.2, y / 2.2, 51) - .5) * 1.2 * sm(3, 4.5, q); z = Math.max(z, P.breakwater.crest - Math.max(0, q - P.breakwater.half) / P.breakwater.side + j); } }
  if (land) {
    if (y > -60 && x > -60 && x < 441 && inside(x, y, APRON[0])) z = 3.4 + .6 * sm(84, 97, y) * (x < 330 ? 1 : 0); else if (inside(x, y, WHARF)) z = 3.4;
    else if (x > -60 && x < 441 && y >= 92 && y < 112 && x < 330) z = 3.4 + .6 * sm(84, 97, y);
    /* the east yard's back edge, the cove's bank */
    if (x > 330 && x < 460 && y >= 62 && y < 92) z = lerp(3.4, Math.min(z, 5.4), sm(62, 84, y)); if (x >= 441 && x < 456 && y < 92 && y > -60) z = lerp(3.4, z, sm(441, 454, x));
    /* town: level 0 behind the shore road, then the benches */
    if (x > -66 && x < 330 && y >= 100 && y < 200) { const k = sm(-66, -56, x) * sm(330, 306, x), t = 4.0; z = lerp(z, Math.min(z, t + Math.max(0, y - 150) * .16), k); }
    for (const b of P.bluffs) { const [x0, x1] = [b.line[0][0], b.line[b.line.length - 1][0]]; if (x > x0 - 14 && x < x1 + 14) { let ly = b.line[0][1]; for (let i = 1; i < b.line.length; i++) if (x >= b.line[i - 1][0]) ly = lerp(b.line[i - 1][1], b.line[i][1], clamp((x - b.line[i - 1][0]) / (b.line[i][0] - b.line[i - 1][0]), 0, 1)); const e = Math.min(sm(x0 - 12, x0 + 1, x), sm(x1 + 12, x1 - 1, x)); if (y < ly && y > ly - 16) z = lerp(z, Math.min(z, b.foot), e * sm(ly - 16, ly - 8, y)); if (y >= ly && y < ly + 26) z = lerp(z, Math.max(lerp(b.top, z, sm(ly + 6, ly + 26, y)), Math.min(z, b.top + .4)), e); } }
    { const q = Math.hypot((x - 150) / 1.25, y - 250); if (q < 46 && y > 196) { const H = prof([[0, 22], [9, 21.9], [16, 20], [30, 16], [46, 8]], q); z = Math.max(z, y >= 231 ? H : lerp(Math.min(H, 13.4), H, sm(24, 34, Math.abs(x - 152)) * sm(222, 231, y))); } }
    for (const b of P.benches) { const s = sdf(x, y, b.poly); if (s <= 0) z = b.id.endsWith('upper') ? 14 + sm(212, 226, y) * .5 : b.z; else if (s < 12) { if (b.shelf) continue; const south = b.wall && y < b.wall[0][1] && x > b.wall[0][0] - 1 && x < b.wall[1][0] + 1; if (south) { if (s < 9) z = Math.min(z, b.foot); } else z = lerp(b.z, z, sm(0, 12, s)); } }
    /* ways: a level bed, its sides let down into the ground */
    for (const r of P.roads.concat(P.lanes)) { if (!r.z) continue; const xs = r.pts; let near = false; for (let i = 1; i < xs.length && !near; i++) near = x > Math.min(xs[i - 1][0], xs[i][0]) - 14 && x < Math.max(xs[i - 1][0], xs[i][0]) + 14 && y > Math.min(xs[i - 1][1], xs[i][1]) - 14 && y < Math.max(xs[i - 1][1], xs[i][1]) + 14; if (!near) continue;
      const [q, v] = zline(x, y, r.pts, r.z), hw = r.width / 2 + (r.id === 'road.nsc.main_street' ? 1.6 : 1), st = r.id === 'road.nsc.main_street'; if (st && y < 100) continue; if (r.id === 'lane.nsc_lower' || r.id === 'lane.nsc_upper') continue;
      if (q < hw) z = v; else if (!st && !(inside(x, y, APRON[0]))) { const g = (q - hw) / 2.2; z = clamp(z, v - g, v + g + (q > hw + 6 ? 99 : 0)); } }
    for (const o of P.outcrops) { const l = o.line, x0 = l[0][0], x1 = l[2][0]; if (x < x0 || x > x1) continue; const ly = x < l[1][0] ? lerp(l[0][1], l[1][1], (x - x0) / (l[1][0] - x0)) : lerp(l[1][1], l[2][1], (x - l[1][0]) / (x1 - l[1][0])); if (y >= ly && y < ly + 10) z += o.h * (1 - sm(4, 10, y - ly)) * Math.min(1, Math.min(x - x0, x1 - x) / 3); }
    if (y > 224 && y <= 228.5 && x > 36.6 && x < 43.4) z = 16;
    for (const l of P.lots) { const w = l.size[0] / 2 + .8, dn = l.size[1] * .643, dx = Math.max(0, Math.abs(x - l.at[0]) - w), dy = Math.max(0, l.at[1] - 1 - y, y - l.at[1] - dn - .8), q = Math.hypot(dx, dy); if (q < 5) { if (q === 0) z = l.z; else if (z > l.z - 1.6 && z < l.z + 3) z = lerp(l.z, z, sm(0, 5, q)); } }
    { const [q, v] = zline(x, y, P.brook.pts, P.brook.z); if (q < 9 && zline(x, y, P.roads[0].pts, 0)[0] > 4.4) z = Math.min(z, v - .55 + Math.max(0, q - P.brook.half) * .55); }
    for (const p of P.ponds) { const q = Math.hypot((x - p.c[0]) / p.r[0], (y - p.c[1]) / p.r[1]) + (vn(x / 6, y / 6, 61) - .5) * .16; if (q < 1) z = lerp(p.surface, p.bed, sm(1, .7, q)) - .02; else if (q < 1.7) z = lerp(p.surface + .25, z, sm(1, 1.7, q)); }
    if (x > 338 && x < 420 && y > -48 && y < -26) { const D = P.dock.inside; if (x < D[1] && y > D[2] && y < D[3]) z = P.dock.floor; }
  } else if (y > 74 && x > -300 && x < -204) { const q = lined(x, y, [[-290, 142], [-219, 142]]); if (q > 3 && MUD(x, y) === 0 && y > 141) z = Math.min(z, -4.9); }
  /* the breakwater's stair: from its crest up through the cliff's lip */
  if (Math.abs(x + 351) < 1.5 && y > 79.8 && y < 94.2) z = lerp(P.breakwater.crest, 12, clamp((y - 80) / 13.6, 0, 1));
  /* the edges: the strait is -20.0 flat, so that a later strait can meet it */
  if (x < -440) z = lerp(-20, z, sm(-470, -440, x)); if (y < -262 && x < 110) z = lerp(-20, z, Math.max(sm(-276, -262, y), sm(60, 110, x)));
  if (x < -372 && y > 262) z = lerp(-20, z, Math.max(sm(276, 262, y), sm(-384, -372, x)));
  if (x < -470) z = -20;
  return clamp(z, -24, 24); }
/* still water: a pond's or the brook's level, or null */
function still(x, y) { for (const p of P.ponds) if (Math.hypot((x - p.c[0]) / p.r[0], (y - p.c[1]) / p.r[1]) < 1.2 && height(x, y) < p.surface - .01) return p.surface; const [q, v] = zline(x, y, P.brook.pts, P.brook.z); if (q < 3 && v > 2.2) { const h = height(x, y); if (h < v - .12) return v - .12; } return null; }
module.exports = { height, still, sdf, inside, segd, lined, zline, sm, lerp, clamp, vn, h2, prof, APRON: APRON[0], WHARF };

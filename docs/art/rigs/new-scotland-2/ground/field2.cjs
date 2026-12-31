'use strict';
/* The height of the ground at any point of the grown city, in metres: today's harbour (new-scotland-1/ground/field.cjs, read and never edited) with what places2.cjs changes laid over it, and the new
   ground north of it. One function for both regions, so the seam between them is one ground and not two that were made to agree. */
const path = require('path'), G1 = path.join(__dirname, '../../new-scotland-1/ground'), P2 = require('./places2.cjs'), F1 = require(path.join(G1, 'field.cjs'));
const { sm, lerp, clamp, vn, sdf, inside, lined, zline, prof } = F1;
/* our own copy of today's height code in memory, with the pieces that give way taken out of its data: the real files and every other reader of them stay as they are */
const B = (() => { const keys = ['places.cjs', 'field.cjs'].map(f => require.resolve(path.join(G1, f))), old = keys.map(k => require.cache[k]); for (const k of keys) delete require.cache[k];
  const p = require(keys[0]), f = require(keys[1]); keys.forEach((k, i) => { if (old[i]) require.cache[k] = old[i]; else delete require.cache[k]; });
  const gone = P2.givesWay, sl = P2.slip.ground; p.outcrops = p.outcrops.filter(o => !gone.outcrops.includes(o.id));
  { const i = p.coast.findIndex(q => q[0] === 340 && q[1] === -60); p.coast.splice(i, 2, sl[1], sl[2]); } { const i = p.quays.findIndex(q => q.id === 'wall.nsc_yard_south'); p.quays.splice(i, 1); for (const w of P2.walls) p.quays.push({ id: w.id, a: w.a, b: w.b, top: w.top }); }
  /* the shore moves out beside the slip, and the brook runs on to it */ p.brook.pts.push([458.6, -66.4], [459.6, -71]); p.brook.z.push(1.2, .8);
  p.woods = p.woods.filter(w => !/_middle|_north/.test(w.id)); return { P: p, height: f.height, still: f.still }; })();
const tz = (y) => { const t = P2.tram.profile; if (y <= t[0][0]) return t[0][1]; for (let i = 1; i < t.length; i++) if (y <= t[i][0]) return lerp(t[i - 1][1], t[i][1], (y - t[i - 1][0]) / (t[i][0] - t[i - 1][0])); return t[t.length - 1][1]; };   // the tram street's height at y
const edgeZ = (y) => { const w = y + P2.WORLD[1], t = P2.strait.edge; if (w <= t[0][0]) return t[0][1]; for (let i = 1; i < t.length; i++) if (w <= t[i][0]) return lerp(t[i - 1][1], t[i][1], (w - t[i - 1][0]) / (t[i][0] - t[i - 1][0])); return t[t.length - 1][1]; };
const COAST = [[-359.6, 60]].concat(P2.coast, [[-60, 700], [700, 900], [700, 60]]), SEA = P2.steepTo.map(([d, z]) => [d, z]);
/* the hill the city climbs, before anybody built on it */
const CLIMB = [[205, 9.6], [228, 13], [258, 18], [280, 21.4], [300, 25], [350, 32], [400, 39.4], [440, 43.5], [480, 46.5], [560, 51]];
const lump = (x, y) => (vn(x / 19, y / 14, 107) - .5) * 2 + (vn(x / 6.5, y / 5, 111) - .5) * .7;
const hill = (x, y) => prof(CLIMB, y) + sm(330, 420, x) * 1.2 * sm(300, 360, y) + lump(x, y) * sm(214, 240, y);
const heathZ = (x, y) => lerp(9, 15.5, sm(280, 372, y)) + sm(380, 540, y) * 13 + sm(-300, -160, x) * 3.5 * sm(290, 330, y) + lump(x, y) * 1.1;                                                   // the open west, lower and rounder
const lift = (x) => sm(-228, -110, x);
function shoreZ(x, y) { // sea and cliff north of the seam
  const wob = (vn(x / 9, y / 9, 3) - .5) * 4.4 + (vn(x / 3.6, y / 3.6, 5) - .5) * 1.3, d = sdf(x, y, COAST) + wob * sm(282, 300, y);
  if (d >= 0) return [prof(SEA, d) + (vn(x / 14, y / 14, 21) - .5) * 1.6 * sm(6, 24, d), false];
  return [prof([[0, .6], [1.5, 3.4], [3.5, 6.6], [7, 9.8], [14, 12.6], [30, 15], [70, 25], [120, 60]], -d), true]; }
const lineAt = (l, x) => { for (let i = 1; i < l.length; i++) if (x <= l[i][0]) return lerp(l[i - 1][1], l[i][1], clamp((x - l[i - 1][0]) / (l[i][0] - l[i - 1][0]), 0, 1)); return l[l.length - 1][1]; };
const S2 = P2.slip, slipY = (x) => S2.at[1] + (x - S2.at[0]) * S2.axis, slipZ = (x) => Math.min(S2.top, S2.z0[1] + (x - S2.z0[0]) * S2.slope * 1.064), along = (x, y) => x + (y - slipY(x)) * .5;   // the slope runs along the keel: every point as high as the one square to it on the middle line
const benches = P2.benches.slice().sort((a, b) => (a.after ? 1 : 0) - (b.after ? 1 : 0)), TX = P2.tram.street;
/* where today's ground is changed, south of the seam: outside these it is today's, texel for texel */
const CHANGED = [[[-240, 205], [-54, 205], [-54, 218], [108, 218], [108, 280], [-240, 280]], [[98, 100], [345, 100], [345, 160], [480, 160], [480, 280], [98, 280]], [[318, 86], [480, 64], [480, 162], [318, 162]], [[296, -20], [296, -140], [474, -140], [474, -20]], [[328, -20], [474, -20], [474, 100], [328, 100]], [[-32, 146], [104, 146], [104, 222], [-40, 222]]];
const changedAt = (x, y) => y > 280 || CHANGED.some(p => inside(x, y, p));
function height(x, y) {
  const south = y <= P2.SEAM; let z, land = true;
  if (south) { if (!changedAt(x, y)) return F1.height(x, y); z = B.height(x, y); if (y < -20) z = lerp(F1.height(x, y), z, sm(0, 16, -sdf(x, y, CHANGED[3]))); land = z > 2.4;
    if (y > 206) { const k = lift(x) * sm(206, 226, y) * (x > 370 && x < 412 ? sm(207, 222, y) : 1), p = B.P.ponds[0], hold = sm(1.12, 1.9, Math.hypot((x - p.c[0]) / p.r[0], (y - p.c[1]) / p.r[1])) /* the heath's pond keeps its banks */, up = hill(x, y) - z; if (up > 0) z += up * k * hold; } }
  else { const [s, dry] = shoreZ(x, y), y0 = B.height(x, P2.SEAM); land = dry;
    if (dry) { const at = lerp(heathZ(x, y), hill(x, y), lift(x)), w = sm(280, 304, y) * (1 - lift(x)); z = Math.min(s, lift(x) >= 1 ? at : lerp(Math.max(y0, lerp(y0, hill(x, y), lift(x))), at, Math.max(w, lift(x) * sm(280, 304, y)))); if (y < 300 && y0 > 0) z = lerp(Math.max(y0, lerp(y0, hill(x, 280), lift(x))), z, sm(280, 300, y)); }
    else { z = lerp(y0 < 0 ? y0 : s, s, sm(280, 300, y)); if (y0 > 0 && y < 300) z = lerp(y0, s, sm(280, 283, y)); z = lerp(edgeZ(y), z, sm(-478, -424, x)); if (x < -478) z = edgeZ(y); return clamp(z, -48, 80); } }
  /* the yard's new ground and the slip in it */
  if (y < -50 && x > 316 && x < 446) { const a = inside(x, y, S2.ground); if (a) z = S2.top; const q = Math.abs(y - slipY(x)); const u = along(x, y); if (q <= S2.half && x >= 340 && x <= S2.x[1] && (a || y > -62 && y < -50)) z = slipZ(u);
    if (x < 340 && x >= S2.x[0] && q <= S2.half) z = Math.max(z, Math.min(slipZ(u), lerp(-3.4, slipZ(340), sm(S2.x[0], 340, u)))); if (x < 446) return clamp(z, -24, 24); }
  if (!land) return z;
  for (const b of P2.bluffs) { const l = b.line, x0 = l[0][0], x1 = l[l.length - 1][0]; if (x < x0 - 10 || x > x1 + 10) continue; const ly = lineAt(l, x), e = Math.min(sm(x0 - 10, x0 + 1, x), sm(x1 + 10, x1 - 1, x)); if (y < ly && y > ly - 18) z = lerp(z, Math.min(z, b.foot), e * sm(ly - 18, ly - 7, y)); if (y >= ly && y < ly + 24) z = lerp(z, lerp(b.top, z, sm(ly + 5, ly + 24, y)), e); }
  /* the warehouse yards: level with the shore road's back edge */
  if (y > 103 && y < 141.6 && x > 154 && x < 318 && !(x > 206 && x < 209.4 && y > 126)) z = lerp(z, 4.2, sm(154, 158, x) * sm(318, 312, x) * sm(103, 105, y) * (x > 206 && x < 209.4 ? 0 : 1));
  for (const p of P2.pads) { const s = sdf(x, y, p.poly); if (s <= 0) z = p.z; else if (s < p.edge) z = lerp(p.z, z, sm(0, p.edge, s)); }
  /* the quarry's three steps */
  { const Q = P2.quarry, f = Q.faces, x0 = 366, x1 = 456; if (x > x0 - 14 && x < x1 + 10 && y > 299 && y < 412) { const e = Math.min(sm(x0 - 14, x0 + 3, x), sm(x1 + 10, x1 - 2, x)), l = f.map(a => lineAt(a.line, clamp(x, a.line[0][0], a.line[a.line.length - 1][0]))); let v = null; if (y >= l[2]) v = lerp(f[2].top, z, sm(l[2] + 8, l[2] + 38, y)); else if (y >= l[1]) v = f[1].top; else if (y >= l[0]) v = f[0].top; else if (y > 318) v = Q.floor; if (v != null) z = lerp(z, v, e); }
    const p = Q.pool, r = Math.hypot((x - p.c[0]) / p.r[0], (y - p.c[1]) / p.r[1]) + (vn(x / 4, y / 4, 61) - .5) * .14; if (r < 1) z = lerp(p.surface, p.bed, sm(1, .62, r)) - .02; }
  /* benches, and the ground let down to their ends */
  for (const b of benches) { const s = sdf(x, y, b.poly); if (s > 12) continue; if (s <= 0) { z = b.z; continue; } const [w0, w1] = b.wall; if (y < w0[1] && x > w0[0] - 1 && x < w1[0] + 1) { if (b.foot != null && s < 7) z = lerp(b.foot, Math.min(z, b.foot), sm(3, 7, s)); else if (b.foot == null) z = lerp(b.z, z, sm(0, 10, s)); continue; }
    if (x > TX[0] - 1 && x < TX[1] + 1 || y < w0[1] - .5) continue; const nextUp = benches.some(o => o !== b && sdf(x, y, o.poly) <= 0); if (!nextUp) z = lerp(b.z, z, sm(0, 12, s)); }
  /* ways with a grade of their own */
  for (const r of P2.roads) { if (typeof r.z === 'number') continue; const [q, v] = zline(x, y, r.pts, r.z), hw = r.width / 2 + 1.4 + 3.4 * sm(104, 92, y); if (q > 30) continue; if (q < hw) z = v; else { const g = (q - hw) / 2.2; z = clamp(z, v - g, v + g); } }
  /* the crescent's two ends come down to High Street */
  if (y > 296 && y < 313 && x > 98 && x < 181) { const l = P2.lanes.find(q => q.ramps), q = lined(x, y, l.pts), v = lerp(l.down, l.z, clamp((y - 297) / 14, 0, 1)); if (q < 1.9) z = v; else z = Math.min(z, v + (q - 1.9) / 1.7); }
  /* flights that climb away from the player */
  for (const s of P2.stairs) { if (s.kind !== 'up' || s.follows) continue; const [a, b] = s.pts; if (Math.abs(x - a[0]) <= s.width / 2 + .3 && y >= a[1] && y <= b[1]) z = lerp(s.z[0], s.z[1], (y - a[1]) / (b[1] - a[1])); }
  /* the tram's street, one even climb between the lanes it crosses */
  if (y > 104 && y < 414) { const q = Math.max(TX[0] - x, x - TX[1]); if (q <= 0) z = tz(y); else if (q < 7 && !benches.some(b => sdf(x, y, b.poly) <= 0) && !(y > 103 && y < 141.6)) z = lerp(tz(y), z, sm(0, 7, q)); }
  for (const l of P2.lots) { if (l.arc) continue; const w = l.size[0] / 2 + .5, dn = l.size[1] * .643, dx = Math.max(0, Math.abs(x - l.at[0]) - w), dy = Math.max(0, l.at[1] - 1 - y, y - l.at[1] - dn - .6), q = Math.hypot(dx, dy); if (q < 4) { if (q === 0) z = l.z; else if (Math.abs(z - l.z) < 1.6 && !(x > TX[0] && x < TX[1])) z = lerp(l.z, z, sm(0, 4, q)); } }
  for (const w of P2.streams) { const [q, v] = zline(x, y, w.pts, w.z); if (q < 6 && !(y > 283 && y < 308)) z = Math.min(z, v - .5 + Math.max(0, q - w.half) * .8); }
  /* today's brook keeps its bed, whatever is built beside it: from the pond to the sea, but for the culvert under the shore road */
  if (south && x > 394 && x < 470 && y < 192) { const [q, v] = zline(x, y, B.P.brook.pts, B.P.brook.z); if (q < 7 && lined(x, y, B.P.roads[0].pts) > 4.4) z = Math.min(z, v - .55 + Math.max(0, q - B.P.brook.half) * .7); }
  return clamp(z, south ? -24 : -48, south ? 23.98 : 80); }
function still(x, y) { const Q = P2.quarry.pool; if (y > 280) { if (Math.hypot((x - Q.c[0]) / Q.r[0], (y - Q.c[1]) / Q.r[1]) < 1.25 && height(x, y) < Q.surface - .01) return Q.surface; }
  for (const w of P2.streams) { const [q, v] = zline(x, y, w.pts, w.z); if (q < (y < 214 ? 1.4 : 2.2)) { const h = height(x, y); if (h < v - .1) return v - .1; } } if (y < 196 && x > 390 && changedAt(x, y)) { const [q, v] = zline(x, y, B.P.brook.pts, B.P.brook.z); if (q < 3 && v > 2.2 && height(x, y) < v - .13) return v - .12; }
  if (y <= 280) return changedAt(x, y) ? B.still(x, y) != null && height(x, y) < B.still(x, y) ? B.still(x, y) : null : F1.still(x, y); return null; }
module.exports = Object.assign({}, F1, { height, still, tz, edgeZ, slipZ, slipY, changedAt, CHANGED, base: B, F1, COAST });

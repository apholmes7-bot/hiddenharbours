'use strict';
/* The height of the ground at any point, in metres, from places.cjs. One function, read by the ground files, the pictures and the checks. */
const P = require('./places.cjs'), NB = require('./neighbours.json');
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
const lineY = (l, x) => { for (let i = 1; i < l.length; i++) if (x <= l[i][0]) return lerp(l[i - 1][1], l[i][1], clamp((x - l[i - 1][0]) / (l[i][0] - l[i - 1][0]), 0, 1)); return l[l.length - 1][1]; };
const near = (x, y, pts, m) => { let b = pts.box; if (!b) { b = [1e9, 1e9, -1e9, -1e9]; for (const [a, c] of pts) { b[0] = Math.min(b[0], a); b[2] = Math.max(b[2], a); b[1] = Math.min(b[1], c); b[3] = Math.max(b[3], c); } Object.defineProperty(pts, 'box', { value: b, enumerable: false }); } return x > b[0] - m && x < b[2] + m && y > b[1] - m && y < b[3] + m; };

const BASIN = P.basin.pts.map(p => [p[0], p[1]]), BANKS = []; P.basin.pts.forEach((a, i) => { if (a[2] !== 'w') { const b = P.basin.pts[(i + 1) % P.basin.pts.length]; if (!(a[0] > 600 && b[0] > 600)) BANKS.push([[a[0], a[1]], [b[0], b[1]]]); } });
const WAYS = P.roads.concat(P.lanes, P.paths.filter(p => p.z));
const MOLEWALK = P.paths.filter(p => /mole/.test(p.id));
const wallD = (x, y) => { let d = 1e9; for (const w of P.walls) d = Math.min(d, segd(x, y, w.a, w.b)); return d; };
const bankD = (x, y) => { let d = 1e9; for (const [a, b] of BANKS) d = Math.min(d, segd(x, y, a, b)); return d; };
const inWater = (x, y) => inside(x, y, BASIN), shore = (x, y) => { const d = Math.min(wallD(x, y), bankD(x, y)); return inWater(x, y) ? d : -d; };                   // + over water, - inside the land
/* the chart's own floor along our east edge, and Port St. Aubin's own heights along our north edge */
const TB = NB.timber_bay, SA = NB.port_st_aubin, row = (z, u) => { u = clamp(u, 0, z.length - 1.0001); const i = Math.floor(u); return lerp(z[i], z[i + 1], u - i); };
const chartZ = (y) => row(TB.z, (y - TB.first_y) / TB.step), northZ = (x) => row(SA.z, (x - SA.first_x) / SA.step);
/* what the dug way makes of any place, in our water or outside it: its bed, and its sides at one in three */
const wayZ = (x, y) => { const d = Math.max(0, lined(x, y, P.way.pts) - P.way.half); return P.way.bed + d / P.way.slope; };
/* the east edge as we need it: the chart's floor, cut where the way goes through */
const seamZ = (y) => Math.min(chartZ(y), wayZ(560, y));

/* a mole's own section. o: metres east of its middle line; a: metres back from its head; z: the top of it here. Level on top; out to sea and round the head stone lies as it fell, one metre down for one out;
   on the harbour's side stand cribs of squared timber, a true wall, and the stone of the head runs out along their foot. Null where no mole is near */
const LINES = P.moles.map(m => { const n = m.line, up = Math.sign(n[1][1] - n[0][1]); return { m, up, y0: n[0][1], len: Math.abs(n[n.length - 1][1] - n[0][1]), mid: up > 0 ? n : n.map(p => [p[0], -p[1]]) }; });
/* the strip along Timber Bay, x 555 to 560: the bay's floor banked up against the moles, by their first and wider outline */
const RIM = [[[539, 42], [551, 42], [551, 88], [545, 104], [533, 104], [539, 88]], [[539, -62], [551, -62], [551, -104], [545, -118], [533, -118], [539, -104]]];
const rimAt = (x, y, r) => x > 545 && RIM.some(p => near(x, y, p, r) && sdf(x, y, p) < r), rim = (x, y, z) => { for (const p of RIM) if (near(x, y, p, 24)) { const s = sdf(x, y, p); if (s < 24) z = Math.max(z, Math.min(4.2, 4.2 - s * 1.05)); } return z; };
function moleAt(x, y) { for (const { m, up, y0, len, mid } of LINES) { const a = (y - y0) * up; if (a < -26 || a > len + 24 || x < 510) continue; const o = x - lineY(mid.map(([u, v]) => [v, u]), y * up), [W, E] = m.crest, r = 2, rough = (vn(x / 2.3, y / 1.7, 171) - .5) * 1.7 + (vn(x / .9, y / .7, 172) - .5) * .8;
    const back = Math.max(0, r - a), side = o > 0 ? Math.max(0, o - E + r) : Math.max(0, -o - W + r), root = Math.max(0, a - len), s = Math.hypot(side, back) - r + root * .4, wall = o < 0 ? sm(3, 8, a) * (1 - sm(len - 18, len - 10, a)) : 0, heap = Math.max(0, a - 3) * wall * 1.2;
    /* a crib falls straight, thrown stone lies at its slope */ const z = s <= 0 ? m.top : wall ? m.top - Math.max(0, Math.min(s * 9, s + heap + rough * .6 * sm(0, 2, s))) : m.top - Math.max(-.3, s + .013 * s * s + rough * sm(0, 1.6, s)); return { m, o, a, s, z, wall, len }; } return null; }
function plateau(x, y) { let s = 0, t = 0; for (const [a, b, z] of P.spots) { const d = (a - x) ** 2 + ((b - y) * 1.2) ** 2 + 900, w = 1 / (d * d * d); s += w; t += w * z; }
  return t / s + (vn(x / 23, y / 19, 7) - .5) * .7 + (vn(x / 7, y / 6, 11) - .5) * .22; }
const BANK = [[0, 0], [2.4, .8], [6, 1.9], [10, 2.8], [15, 3.4], [26, 4], [60, 9], [999, 60]], SLACK = [[0, -.05], [5, -.8], [12, -1.8], [24, -3.2], [44, -5], [80, -6.4], [140, -7.4]];

function height(x, y) {
  const water = inWater(x, y), bd = bankD(x, y), wd = wallD(x, y), wob = ((vn(x / 13, y / 11, 3) - .5) * 4 + (vn(x / 4.5, y / 4, 5) - .5) * 1.8) * sm(4, 14, wd) * sm(556, 530, x); let z;
  if (water) { const o = Math.max(0, bd + wob); z = Math.min(prof(SLACK, o), -3.4 - Math.min(2, wd * .06) + Math.max(0, wd - bd)) + (vn(x / 21, y / 13, 21) - .5) * .6 * sm(4, 20, o); if (bd > wd) z = Math.min(z, -3.4);
    let c = wayZ(x, y); c = Math.min(c, P.turning.bed + Math.max(0, Math.hypot(x - P.turning.at[0], y - P.turning.at[1]) - P.turning.r) / 3.4); for (const g of P.dredges) if (near(x, y, g.poly, 50)) { const s = sdf(x, y, g.poly); if (s < 46) c = Math.min(c, g.bed + Math.max(0, s) / (g.slope || 3.2)); }
    c += (vn(x / 27, y / 17, 25) - .7) * .5; if (z > c) z = c; }
  else { const din = Math.max(0, bd + wob * .6), top = plateau(x, y); z = Math.min(top, prof(BANK, din));
    /* the bank of ash the railway tipped: the lookout */
    { const L = P.lookout, q = Math.hypot((x - L.at[0]) / L.r[0], (y - L.at[1]) / L.r[1]) + (vn(x / 9, y / 7, 31) - .5) * .12; if (q < 1.05) z = lerp(z, Math.max(z, L.top + (vn(x / 6, y / 5, 33) - .5) * .4), sm(1.03, .42, q)); }
    for (const b of P.benches) { if (!near(x, y, b.poly, b.ease)) continue; const s = sdf(x, y, b.poly), L = P.lookout, q = Math.hypot((x - L.at[0]) / L.r[0], (y - L.at[1]) / L.r[1]); if (s < b.ease && q > 1.05) z = lerp(Math.min(b.grade ? prof(b.grade, x) : b.z, prof(BANK, din)), z, s <= 0 ? 0 : sm(0, b.ease, s)); else if (s < b.ease && q > .8) z = lerp(z, b.z, 0); }
    { const s = near(x, y, P.quayside.poly, 14) ? sdf(x, y, P.quayside.poly) : 99; if (s < 12) z = lerp(P.QUAY, z, s <= 0 ? 0 : sm(0, 12, s)); if (wd < 9 && bd > wd) z = lerp(P.QUAY, z, sm(3, 9, wd)); } for (const b of P.piers) if (x >= b.box[0] && x <= b.box[1] && y >= b.box[2] && y <= b.box[3]) z = P.QUAY;
    /* lots stand level, and the ground is let down from them */
    if (!onPier(x, y)) for (const l of P.lots) { const w = l.size[0] / 2 + .8, dn = l.size[1] * P.DEPTH, dx = Math.max(0, Math.abs(x - l.at[0]) - w), dy = Math.max(0, l.at[1] - 1 - y, y - l.at[1] - dn - .8); if (dx > 6 || dy > 6) continue; const q = Math.hypot(dx, dy); if (q < 6) z = q === 0 ? l.z : lerp(l.z, z, sm(0, 6, q)); }
    /* the creek has cut its own bed */
    if (near(x, y, P.creek.pts, 12)) { const [q, b] = zline(x, y, P.creek.pts, P.creek.z), h = P.creek.half + (vn(x / 4, y / 4, 63) - .5) * 1.8 + (vn(x / 1.5, y / 1.2, 64) - .5) * .6; if (q < h + 9) z = Math.min(z, q < h ? b - .15 * (1 - q / h) : b + (q - h) / 1.5); }
    /* ways: a level bed, its sides let down into the ground. The old bridge carries its road over the creek: there the ground stays the creek's */
    for (const r of WAYS) { if (!near(x, y, r.pts, 14)) continue; const [q, v] = zline(x, y, r.pts, r.z), hw = r.width / 2 + .6 - (r.id === 'road.kbr.old' ? 1.1 * sm(11, 7, Math.hypot(x - P.bridge.at[0], y - P.bridge.at[1])) : 0) /* at the bridge the road is no wider than its parapets */; if (q >= hw + 7) continue; if (lined(x, y, P.creek.pts) < P.creek.half + (r.id === 'road.kbr.old' ? 1 : 9) && Math.hypot(x - P.bridge.at[0], y - P.bridge.at[1]) < 14) continue; if (onPier(x, y)) continue; if (q < hw) z = v; else { const g = (q - hw) / 2.4; /* the road's foot never lies in the creek */ z = r.id === 'road.kbr.old' && near(x, y, P.creek.pts, 12) && lined(x, y, P.creek.pts) < P.creek.half + 9 ? Math.min(z, v + g) : clamp(z, v - g, v + g); } }
    /* and the rails: level at the height of the yard, only cut into what stands higher */
    if (!onPier(x, y) && nearRail(x, y)) { const d = railD(x, y); if (d < 6) z = lerp(3.6 + (x < -480 ? sm(-480, -560, x) : 0) - .2 * sm(60, 92, x) * (1 - sm(150, 176, y)), z, sm(2.4, 6, d)); } }
  /* the edges: Timber Bay's floor as the chart planned it with our way cut through; Port St. Aubin's own heights. Our own ground runs into them over thirty metres; the moles lie on top of that, and their last stones are gone before x 555: the strip beyond is the one Timber Bay was matched to, and stays as it was (rim) */
  const mole = moleAt(x, y); if (x > 526) { const e = seamZ(y), t = sm(527, 559.4, x), own = z; if (!(x < 545 && MOLEWALK.some(p => lined(x, y, p.pts) < p.width / 2 + 1))) z = lerp(z, e, t); if (mole) z = Math.max(z, mole.z); if (x > 552) { const o = lerp(rim(x, y, own), e, t); z = x < 555 ? lerp(z, o, sm(552, 555, x)) : o; } } else if (mole) z = Math.max(z, mole.z);
  if (y > 288) { const w = sm(-430, -396, x); if (w > 0) z = lerp(z, northZ(x), sm(290, 319.4, y) * w * (1 - sm(552, 559.4, x))); }
  return clamp(z, -23.9, 23.9); }
const onPier = (x, y) => P.piers.some(b => x >= b.box[0] && x <= b.box[1] && y >= b.box[2] && y <= b.box[3]);
/* how far the nearest rail is: the tracks' points are kept in squares of eight metres */
const RG = new Map(); for (const t of P.tracks) { const p = t.pts; for (let i = 0; i < p.length; i += 2) { const k = Math.floor(p[i][0] / 8) * 1000 + Math.floor(p[i][1] / 8); let a = RG.get(k); if (!a) RG.set(k, a = []); a.push(p[i][0], p[i][1]); } }
const railD = (x, y) => { let d = 1e9; const X = Math.floor(x / 8), Y = Math.floor(y / 8); for (let i = -1; i < 2; i++) for (let j = -1; j < 2; j++) { const a = RG.get((X + i) * 1000 + Y + j); if (a) for (let k = 0; k < a.length; k += 2) { const q = (a[k] - x) ** 2 + (a[k + 1] - y) ** 2; if (q < d) d = q; } } return Math.sqrt(d); };
const nearRail = (x, y) => { const X = Math.floor(x / 8), Y = Math.floor(y / 8); for (let i = -1; i < 2; i++) for (let j = -1; j < 2; j++) if (RG.has((X + i) * 1000 + Y + j)) return true; return false; };
/* water that stands or runs above the sea: the creek; its level, or null */
function still(x, y) { if (!near(x, y, P.creek.pts, 5)) return null; const [q, b] = zline(x, y, P.creek.pts, P.creek.z); if (q > P.creek.half + 2) return null; const l = b + P.creek.water; return l > 1.4 && height(x, y) < l - .02 ? l : null; }
module.exports = { height, still, moleAt, rimAt, shore, sdf, inside, segd, lined, zline, sm, lerp, clamp, vn, h2, prof, lineY, near, wallD, bankD, inWater, onPier, railD, nearRail, chartZ, northZ, seamZ, wayZ, BASIN };

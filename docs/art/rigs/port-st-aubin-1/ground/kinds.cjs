'use strict';
/* What the ground is made of at a point: [kind, strength]. The splats and the pictures both ask here. The kinds and their numbers are the game's own list, 0 to 20, and ground-10's three, 21 to 23.
   Paving is not a kind of ground: paved(x, y) says where the stone is laid, and the splat has Path under it. */
const P = require('./places.cjs'), F = require('./field.cjs'), { vn, sdf, inside, lined, near } = F;
const NAMES = 'Grass Marram Sand Shingle Ripple Shelf Silt Dirt Marsh Sedge Foreshore Talus Ledge Rockweed Musselbed Oysterreef Eelgrass Irishmoss Lawn Mud Path Woodsfloor Heath Tilled'.split(' ');
/* a patch's shape: two sizes of noise on a grid turned a quarter of the way round and pushed about, so nothing lies square to the map */
const bl = (x, y, a, b, s) => { const u = x * .82 + y * .74, v = y * 1.1 - x * .47, e = (vn(u / (a * .7), v / (b * .7), s + 200) - .5) * a * .9, g = (vn(u / (a * .7) + 9, v / (b * .7), s + 201) - .5) * b * .9; return Math.max(0, Math.min(1, .5 + 1.22 * (.68 * vn((u + e) / a, (v + g) / b, s) + .32 * vn((u - g) / (a * .37), (v + e) / (b * .37), s + 1) - .5))); };
const inn = (l, x, y) => l.find(q => { const p = q.poly || q; return near(x, y, p, 0) && inside(x, y, p); });
/* stone underfoot: 'flags' on the quay, 'setts' in the square and the two old streets, or null */
const SETT = P.roads.filter(r => /setts/.test(r.surface)).concat(P.paths.filter(p => p.surface === 'setts'));
function paved(x, y) { const s = inn(P.squares, x, y); if (s) return s.surface; if (y < 71 || y > 108 || x < -176 || x > 122) return null; for (const r of SETT) if (near(x, y, r.pts, 4)) { const e = r.width / 2 + (vn(x / 2.3, y / 1.7, 91) - .5) * .5; if (lined(x, y, r.pts) < e) return 'setts'; } return null; }
/* packed earth, worn pale where wheels go, gravel tipped in the wet places, thin grass where nothing passes */
const trodden = (x, y, n, n2, n3) => { const q = vn(x / 3.4, y / 2.3, 83), w = vn(x / 9, y / 2.6, 87) * .6 + n2 * .4; return w > .69 ? ['Path', 60] : q < .36 ? ['Dirt', 20] : q > .8 ? ['Dirt', 250] : ['Dirt', 130]; };
function kindAt(x, y, z, slope) {
  const n = vn(x / 5, y / 4, 71) - .5, n2 = bl(x, y, 13, 10, 73), n3 = bl(x, y, 8, 6, 79);
  for (const p of P.ponds) if (y > P.pond.weir.a[1] && Math.hypot((x - p.c[0]) / p.r[0], (y - p.c[1]) / p.r[1]) < 1.04) return ['Silt', 255];
  if (y > 60 && near(x, y, P.brook.pts, 5)) { const q = lined(x, y, P.brook.pts); if (q < P.brook.half - .5) return n3 > .55 ? ['Shingle', 230] : ['Silt', 200]; if (q < P.brook.half + 1.5 + n * 2) return n3 > .5 ? ['Shingle', 200] : ['Sedge', 170]; }
  if (paved(x, y)) return ['Path', 200];
  if (Math.abs(x - P.ramp.x) < P.ramp.half + .2 && y > P.ramp.foot.y - 2 && y < P.ramp.head.y + 1) return ['Path', 200];
  if (x > P.ways.x[0] - 1 && x < P.ways.x[1] + 1 && y < P.ways.head.y + 1 && y > P.ways.foot.y - 4 || Math.abs(x - P.slip.x) < P.slip.half + 1 && y < P.slip.head.y && y > P.slip.foot.y - 3) return z < .4 + n ? ['Mud', 200] : ['Dirt', 220];
  const north = y > -100, shore = z < 3.1, rock = x > 244 && x < 356 && north, beach = north && near(x, y, P.beach.poly, 0) && inside(x, y, P.beach.poly), reed = P.reeds.find(q => near(x, y, q.poly, 0) && inside(x, y, q.poly));
  if (rock && z < 5.4 && F.sdf(x, y, F.NORTH) > -13) return z < -4.6 ? ['Silt', 255] : z < -2 ? ['Shelf', 200] : z < 1.4 + n ? (n3 > .56 ? ['Rockweed', 200] : ['Ledge', 255]) : z < 3.4 ? ['Ledge', 230] : n3 > .55 ? ['Ledge', 200] : ['Heath', 200];
  if (z < -3.4 + n * 1.4) return ['Silt', n2 > .7 ? 160 : 255];
  if (beach && z < 2.9 + n) return z < -1.6 ? ['Silt', 220] : z < -.4 + n ? (n2 > .5 ? ['Mud', 200] : ['Shingle', 160]) : n2 > .66 ? ['Shingle', 120] : ['Shingle', 235];
  if (reed && z < 1.9 + n && z > -1.5) return z < -.9 + n * .8 ? ['Mud', 220] : z < .7 + n ? ['Marsh', n3 > .5 ? 240 : 120] : ['Sedge', n3 > .5 ? 230 : 140];
  if (z < -1 + n) return n2 > .62 ? ['Mud', 210] : ['Silt', 230]; if (z < 1.2 + n * .8) return n2 > .64 ? ['Shingle', 200] : ['Mud', 200]; if (shore && z < 2.3 + n * .7) return n2 > .55 ? ['Sedge', 180] : ['Shingle', 160];
  if (slope > 1.5) return ['Ledge', 255];
  if (F.onApron(x, y)) { if (inn(P.kept, x, y)) return ['Lawn', 200]; return x < -176 || x > 112 ? trodden(x, y, n, n2, n3) : ['Grass', n3 > .5 ? 150 : 90]; }
  if (inn(P.kept, x, y)) return ['Lawn', 200]; if (inn(P.gardens, x, y)) return ['Tilled', 210];
  const f = inn(P.fields, x, y); if (f) return f.kind === 'potato' ? ['Tilled', 130] : f.kind === 'oats' ? ['Grass', 245] : f.kind === 'stubble' ? ['Tilled', 30] : f.kind === 'hay' ? ['Grass', 170] : n3 > .84 ? ['Heath', 150] : ['Grass', 70];
  if (inn(P.yards, x + (vn(x / 5, y / 4, 95) - .5) * 4.4, y + (vn(x / 6, y / 4, 96) - .5) * 3.4)) { if (n3 > .8 && y > 88) return ['Grass', 60]; return trodden(x, y, n, n2, n3); }
  { const p = P.sugar.poly; if (near(x, y, p, 3) && sdf(x, y, p) < n * 5) return ['Woodsfloor', 120]; } { const e = (vn(x / 7, y / 6, 93) - .5) * 13 + (vn(x / 21, y / 17, 95) - .5) * 16, w = inn(P.woods, Math.max(-479.9, Math.min(479.9, x + e)), Math.max(-279.9, Math.min(279.9, y + e * .7))); if (w) return ['Woodsfloor', n2 > .66 ? 230 : n2 < .22 ? 60 : 150]; }
  { const l = P.lots.reduce((m, l) => { const a = Math.max(0, Math.abs(x - l.at[0]) - l.size[0] / 2), b = Math.max(0, l.at[1] - y, y - l.at[1] - l.size[1] * .643); return Math.min(m, Math.hypot(a, b * 1.3)); }, 99); if (l < 3 && n3 > .32 + l * .13) return ['Dirt', 60]; if (l < 7) return ['Grass', n3 > .5 ? 60 : 118]; }
  return n3 > .86 ? ['Heath', 180] : ['Grass', n2 > .62 ? 60 : n2 < .28 ? 200 : 118]; }
module.exports = { NAMES, K: Object.fromEntries(NAMES.map((n, i) => [n, i])), kindAt, paved };

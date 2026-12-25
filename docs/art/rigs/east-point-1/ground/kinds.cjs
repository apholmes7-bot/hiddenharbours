'use strict';
/* What the ground is made of at a point: [kind, strength]. The splats and the pictures both ask here. The kinds and their numbers are the game's own list, 0 to 20, and ground-10's three, 21 to 23. */
const P = require('./places.cjs'), F = require('./field.cjs'), { vn, sdf, inside, lined, near } = F;
const NAMES = 'Grass Marram Sand Shingle Ripple Shelf Silt Dirt Marsh Sedge Foreshore Talus Ledge Rockweed Musselbed Oysterreef Eelgrass Irishmoss Lawn Mud Path Woodsfloor Heath Tilled'.split(' ');
/* a patch's shape: two sizes of noise on a grid turned a quarter of the way round and pushed about, so nothing lies square to the map */
const bl = (x, y, a, b, s) => { const u = x * .82 + y * .74, v = y * 1.1 - x * .47, e = (vn(u / (a * .7), v / (b * .7), s + 200) - .5) * a * .9, g = (vn(u / (a * .7) + 9, v / (b * .7), s + 201) - .5) * b * .9; return Math.max(0, Math.min(1, .5 + 1.22 * (.68 * vn((u + e) / a, (v + g) / b, s) + .32 * vn((u - g) / (a * .37), (v + e) / (b * .37), s + 1) - .5))); };
const BW = [P.breakwater.south, P.breakwater.north];
const inn = (l, x, y) => l.find(q => near(x, y, q.poly, 0) && inside(x, y, q.poly));
/* made ground a boot or a wheel walks on: concrete, planks, tar. The game lays its own surfaces there; the splat says Dirt */
const made = (x, y) => (near(x, y, F.APRON, 0) && inside(x, y, F.APRON)) ? ((y > -44 && y < -28 && x < 146) ? 'plank' : 'concrete') : (x > 146 + 3 * vn(1, y / 5, 85) && x < 224 && y > -130 && y < -72 - 4 * vn(x / 6, 1, 84)) ? 'yard' : null;
/* packed earth, worn pale where wheels go, gravel tipped in the wet places, thin grass where nothing passes: along walls and under fences */
const trodden = (x, y, n, n2, n3) => { const q = vn(x / 3.4, y / 2.3, 83), l = P.lots.some(l => Math.abs(x - l.at[0]) < l.size[0] / 2 + 1.1 + n * 1.4 && y > l.at[1] + 2 && y < l.at[1] + l.size[1] * .643 + 1.2 + n * 2); if (l && n3 > .3) return ['Grass', 60]; const w = vn(x / 9, y / 2.6, 87) * .6 + n2 * .4; return w > .69 ? ['Path', 60] : q < .4 ? ['Dirt', 20] : q > .76 ? ['Dirt', 250] : ['Dirt', 130]; };
function kindAt(x, y, z, slope) {
  const n = vn(x / 5, y / 4, 71) - .5, n2 = bl(x, y, 13, 10, 73), n3 = bl(x, y, 8, 6, 79);
  for (const p of P.ponds) if (Math.hypot((x - p.c[0]) / p.r[0], (y - p.c[1]) / p.r[1]) < 1.02) return ['Silt', 255];
  if (z < 4.8) for (const pts of BW) if (near(x, y, pts, 20) && lined(x, y, pts) < 17 && F.sdf(x, y, P.coast) > -2) return ['Talus', 255];
  if (Math.abs(y - P.slip.y) < P.slip.half + (x < 146 ? 3 + 5 * n : .1) && x > 90 && x < 172) return ['Silt', 255];
  const pools = near(x, y, P.pools.poly, 12) ? sdf(x, y, P.pools.poly) : 99, beach = near(x, y, P.beach.poly, 12) ? sdf(x, y, P.beach.poly) : 99, small = x > 122 && x < 180 && y > -28 && y < 30;
  if (z < -6.6) return ['Silt', 255]; if (z < -3.2 + n * 1.6) return n2 > .62 ? ['Shelf', 230] : n2 < .3 ? ['Eelgrass', 200] : ['Silt', 255];
  if (pools < 6 && z < 1.6) return n3 > .62 ? ['Rockweed', 230] : n3 < .2 ? ['Irishmoss', 200] : ['Ledge', 255];
  if ((beach < 6 || small) && z < 2.7) return z < -1 ? ['Ripple', 255] : z < 1.1 + n ? ['Sand', 255] : n2 > .5 ? ['Shingle', 255] : ['Sand', 230];
  if (z < -1.2 + n * .8) return n3 > .6 ? ['Irishmoss', 200] : ['Ripple', 220]; if (z < .9 + n * .9) return n2 > .4 ? ['Rockweed', 230] : ['Foreshore', 255]; if (z < 2.2 + n * .7) return n2 > .6 ? ['Shingle', 255] : ['Ledge', 255];
  const m = made(x, y); if (m) return trodden(x, y, n, n2, n3);
  if (slope > 1.5) return ['Ledge', 255]; if (z < 3.4 + n && F.sdf(x, y, P.coast) > -9) return n3 > .5 ? ['Marram', 220] : ['Shingle', 220];
  if (inn(P.kept, x, y)) return ['Lawn', 200]; const f = inn(P.fields, x, y);
  if (f) return f.kind === 'tilled' ? ['Tilled', 255] : f.kind === 'the drying field' ? (n3 > .74 ? ['Dirt', 200] : ['Grass', 70]) : f.kind === 'hay' ? ['Grass', 230] : n3 > .86 ? ['Heath', 180] : ['Grass', 120];
  const ex = x + 6 * n, ey = y + 6 * (n2 - .5); if (inn(P.woods, ex, ey)) return ['Woodsfloor', 255]; if (inn(P.heaths, ex, ey)) return n2 > .3 ? ['Heath', 230] : ['Grass', 90];
  if (n3 > .5 && P.yards.some(p => near(x, y, p, 0) && inside(x, y, p) && sdf(x, y, p) < -1.5 * n2)) return ['Dirt', n3 > .7 ? 150 : 70];
  { const l = P.lots.reduce((m, l) => { const a = Math.max(0, Math.abs(x - l.at[0]) - l.size[0] / 2), b = Math.max(0, l.at[1] - y, y - l.at[1] - l.size[1] * .643); return Math.min(m, Math.hypot(a, b * 1.3)); }, 99); if (l < 3.4 && n3 > .34 + l * .12) return ['Dirt', 60]; if (l < 7) return ['Grass', n3 > .5 ? 60 : 118]; }
  return n3 > .8 ? ['Heath', 200] : ['Grass', n2 > .62 ? 60 : n2 < .28 ? 190 : 118]; }
module.exports = { NAMES, K: Object.fromEntries(NAMES.map((n, i) => [n, i])), kindAt, made };

'use strict';
/* What the ground is made of at a point: [kind, strength]. The splats and the pictures both ask here. The kinds and their numbers are the game's own list, 0 to 20, and ground-10's three, 21 to 23.
   Ledge, Shelf, Talus, Shingle, Rockweed and Irishmoss are drawn here in this place's own dark stone (lib/ground.cjs 'dark:'); the numbers are the same ones. */
const P = require('./places.cjs'), F = require('./field.cjs'), { vn, sdf, inside, lined, near, sm } = F;
const NAMES = 'Grass Marram Sand Shingle Ripple Shelf Silt Dirt Marsh Sedge Foreshore Talus Ledge Rockweed Musselbed Oysterreef Eelgrass Irishmoss Lawn Mud Path Woodsfloor Heath Tilled'.split(' ');
/* a patch's shape: two sizes of noise on a grid turned a quarter of the way round and pushed about, so nothing lies square to the map */
const bl = (x, y, a, b, s) => { const u = x * .82 + y * .74, v = y * 1.1 - x * .47, e = (vn(u / (a * .7), v / (b * .7), s + 200) - .5) * a * .9, g = (vn(u / (a * .7) + 9, v / (b * .7), s + 201) - .5) * b * .9; return Math.max(0, Math.min(1, .5 + 1.22 * (.68 * vn((u + e) / a, (v + g) / b, s) + .32 * vn((u - g) / (a * .37), (v + e) / (b * .37), s + 1) - .5))); };
const inn = (l, x, y) => l.find(q => near(x, y, q.poly, 0) && inside(x, y, q.poly)), LEDGE = ['Ledge', 130];
const beach = P.shelves.find(s => s.id === 'shelf.hol_black_beach');
/* how much of the ground is bare rock: nearly all of it at the sea and in the village, less in the hollows and far inland */
function bare(x, y) { const d = near(x, y, [[-400, -60], [400, 175]], 0) ? Math.max(0, -F.sdfCoast(x, y)) : 60, e = (vn(x / 13, y / 11, 93) - .5) * 15 + (vn(x / 5, y / 4, 94) - .5) * 5, fade = (p, a, b) => near(x, y, p, 24) ? sm(a, b, sdf(x, y, p) + e) : 0;
  const v = fade(P.village, 13, -4), w = P.hollows.reduce((m, h) => Math.max(m, fade(h.poly, 9, -2)), 0), all = Math.max(.40, .86 - d * .0085, v * .60); return all + (.12 - all) * w; }
function kindAt(x, y, z, slope) {
  const n = vn(x / 5, y / 4, 71) - .5, n2 = bl(x, y, 15, 11, 73), n3 = bl(x, y, 7, 5.4, 79);
  for (const p of P.ponds) { const q = F.pondQ(p, x, y); if (q < 1.04) return ['Silt', 255]; if (q < 1.22 + n3 * .3) return n3 > .42 ? ['Sedge', 150] : ['Heath', 240]; }
  if (Math.abs(y - P.slip.y) < P.slip.half * P.DEPTH + .4 && x < P.slip.foot.x && x > P.slip.head.x) return ['Shingle', 130];
  /* the sea bed and the shore, from the bottom up: kelp, weed, bare black rock */
  if (z < -9) return ['Silt', 255]; if (z < -2.4 + n * .8) return n2 > .56 ? ['Irishmoss', 200] : ['Shelf', 130]; if (z < -.5 + n * .6) return n3 > .5 ? ['Irishmoss', 200] : ['Rockweed', 230]; if (z < 1.3 + n * .7) return n3 > .2 ? ['Rockweed', 230] : LEDGE;
  if (near(x, y, beach.poly, 3) && sdf(x, y, beach.poly) < 2 && z < 3) return ['Shingle', n2 > .5 ? 200 : 130];
  if (z < 2.9 + n * .6 || slope > 1.1) return LEDGE;
  /* what people have made of it */
  if (inn(P.gardens, x, y)) return ['Tilled', 255]; if (near(x, y, P.graveyard.poly, 0) && inside(x, y, P.graveyard.poly)) return ['Grass', n3 > .3 ? 128 : 255]; if (near(x, y, P.goats.poly, 0) && inside(x, y, P.goats.poly)) return n3 > .62 ? LEDGE : n3 < .16 ? ['Heath', 60] : ['Grass', 128];
  { const wx = x + (vn(x / 9, y / 7, 91) - .5) * 13, wy = y + (vn(x / 8, y / 8, 92) - .5) * 11; if (inn(P.woods, wx, wy)) return ['Woodsfloor', 200]; }
  { const l = P.lots.reduce((m, l) => { const a = Math.max(0, Math.abs(x - l.at[0]) - l.size[0] / 2), b = Math.max(0, l.at[1] - y, y - l.at[1] - l.size[1] * .643); return Math.min(m, Math.hypot(a, b * 1.2)); }, 99); /* thin grass takes hold where slops and offal have fed the rock, round the houses and nowhere else */
    if (l < 1.1 && n3 > .66) return ['Dirt', 60]; if (l < 4.4 && z > 3.3 && n3 < .46 - l * .055) return ['Grass', 128]; }
  const b = bare(x, y), m = .58 * n2 + .42 * n3;
  if (m < b * .86 + .05) return LEDGE; if (m < b * .86 + .12) return ['Heath', 40];
  return n2 > .74 ? ['Heath', 240] : ['Heath', 130]; }
module.exports = { NAMES, K: Object.fromEntries(NAMES.map((n, i) => [n, i])), kindAt, bare };

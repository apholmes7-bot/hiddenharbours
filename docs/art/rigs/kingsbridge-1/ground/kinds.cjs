'use strict';
/* What the ground is made of at a point: [kind, strength]. The splats and the pictures both ask here. The kinds and their numbers are the game's own list, 0 to 20, and ground-10's three, 21 to 23.
   Laid ground is not a kind: paved(x, y) says where concrete, plank, brick or cinders lie, and the splat has Path or Dirt under them. */
const P = require('./places.cjs'), F = require('./field.cjs'), { vn, sdf, inside, lined, near } = F;
const NAMES = 'Grass Marram Sand Shingle Ripple Shelf Silt Dirt Marsh Sedge Foreshore Talus Ledge Rockweed Musselbed Oysterreef Eelgrass Irishmoss Lawn Mud Path Woodsfloor Heath Tilled'.split(' ');
/* a patch's shape: two sizes of noise on a grid turned a quarter of the way round and pushed about, so nothing lies square to the map */
const bl = (x, y, a, b, s) => { const u = x * .82 + y * .74, v = y * 1.1 - x * .47, e = (vn(u / (a * .7), v / (b * .7), s + 200) - .5) * a * .9, g = (vn(u / (a * .7) + 9, v / (b * .7), s + 201) - .5) * b * .9; return Math.max(0, Math.min(1, .5 + 1.22 * (.68 * vn((u + e) / a, (v + g) / b, s) + .32 * vn((u - g) / (a * .37), (v + e) / (b * .37), s + 1) - .5))); };
const inn = (l, x, y) => l.find(q => { const p = q.poly || q; return near(x, y, p, 0) && inside(x, y, p); });
/* streets laid in concrete: the slab, then a kerb a hand high */
const HARD = P.roads.filter(r => r.surface === 'concrete' && !r.hide).concat(P.lanes.filter(r => r.surface === 'concrete')), KERB = .32, OPEN = P.paved.filter(p => /apron|quay$|tug$/.test(p.id));
const onHard = (x, y) => { let d = 9; for (const r of HARD) if (near(x, y, r.pts, 9)) d = Math.min(d, lined(x, y, r.pts) - r.width / 2); return d; };
/* the street a point lies in: [metres from its middle, half its width, which way it runs] */
const streetOf = (x, y) => { let best = null, h = 9; for (const r of HARD) if (near(x, y, r.pts, 9)) { const d = lined(x, y, r.pts), e = d - r.width / 2; if (e < h) { h = e; let k = 0, m = 1e9; for (let i = 1; i < r.pts.length; i++) { const q = lined(x, y, [r.pts[i - 1], r.pts[i]]); if (q < m) { m = q; k = i; } } best = [d, r.width / 2, Math.abs(r.pts[k][0] - r.pts[k - 1][0]) >= Math.abs(r.pts[k][1] - r.pts[k - 1][1]) ? 'x' : 'y']; } } return best; };
const SLABS = P.paths.filter(p => p.surface === 'slab'), CINDER_WAY = P.lanes.filter(p => p.surface === 'cinder');
const WALKS = P.paths.filter(p => p.surface !== 'slab');
const GRAVEL = P.roads.concat(P.lanes).filter(r => r.surface === 'gravel');
/* the top of a mole: a walk of poured slabs in the middle, wider round the light; on the harbour's side the cribs, long squared timbers with others across them, filled with stone (that is left to the kinds); on the sea's side only stone */
const OUT = P.paths.filter(p => /mole/.test(p.id));
/* a timber that runs east and west; read as a name (the chart does) it is plank like the others */ const CROSS = ['plank', 'x']; Object.defineProperty(CROSS, 'toString', { value: () => 'plank' });
function moleTop(x, y) { const g = F.moleAt(x, y); if (!g || g.s > (g.o < 0 ? .4 * g.wall : 0)) return null; const { o, a, len } = g, crib = a > 3.4 && a < len - 13; if (a > 5.5 && a < len - 4 && OUT.some(p => near(x, y, p.pts, 2) && lined(x, y, p.pts) < 1.55 - .35 * F.sm(len - 15, len - 5, a)) || a > .5 && a < 6.6 && o > -2.6 && o < 2.3) return 'concrete'; if (!crib || o > -1.9) return null; if (o < -5.05 || o > -2.5) return 'plank'; return (a - 3.4) % 4.4 < .62 ? CROSS : null; }
/* the strip down the middle of the street: round ends, a kerb about it, brick, and beds of bare earth for the trees. [how far in from its edge, in a bed] or null */
const isleAt = (x, y) => { if (y < -61.4 || y > -58.6) return null; for (const q of P.isles) { const [a, b, h] = [q.poly[0][0], q.poly[1][0], 1.3]; if (x < a || x > b) continue; const d = h - Math.hypot(Math.max(0, a + h - x, x - b + h), y + 60); if (d > 0) return [d, q.beds.some(c => Math.hypot((x - c) / 1.5, (y + 60) / .72) < 1 + (vn(x / .9, y / .7, 91) - .5) * .12)]; } return null; };
const kerbIn = (x, y) => { const q = isleAt(x, y); return q ? q[0] : onHard(x, y); };
function paved(x, y) { const isle = isleAt(x, y); if (isle) return isle[0] < KERB ? 'kerb' : isle[1] ? null : 'brick'; if (x > 530) { const t = moleTop(x, y); if (t) return t; } const s = inn(P.paved, x, y), h = onHard(x, y); if (s && x > 106.4 && /quay$/.test(s.id)) return s.surface; if (h < 0) return 'street'; if (s) return h < KERB && s.surface === 'brick' ? 'kerb' : s.surface; for (const p of SLABS) if (near(x, y, p.pts, 3) && lined(x, y, p.pts) < p.width / 2) return 'concrete'; if (h < KERB) return P.drops.some(q => x > q[0] && x < q[1] && y > q[2] && y < q[3]) ? 'street' : 'kerb';
  const e = (vn(x / 6, y / 5, 97) - .5) * 5 + (vn(x / 2, y / 1.6, 98) - .5) * 1.6; for (const c of P.cinder) if (near(x, y, c, 4) && sdf(x, y, c) < e - .5) return 'cinder'; if (F.nearRail(x, y) && F.railD(x, y) < 2.7 + e * .2) return 'cinder'; for (const p of CINDER_WAY) if (near(x, y, p.pts, 4) && lined(x, y, p.pts) < p.width / 2 + e * .1) return 'cinder'; return null; }
/* packed earth, worn pale where wheels go, gravel tipped in the wet places */
const trodden = (x, y, n, n2, n3) => { const q = vn(x / 3.4, y / 2.3, 83), w = vn(x / 9, y / 2.6, 87) * .6 + n2 * .4; return w > .62 ? ['Path', 60] : q < .36 ? ['Dirt', 20] : q > .8 ? ['Dirt', 250] : ['Dirt', 130]; };
function kindAt(x, y, z, slope) {
  const n = vn(x / 5, y / 4, 71) - .5, n2 = bl(x, y, 13, 10, 73), n3 = bl(x, y, 8, 6, 79);
  if (near(x, y, P.creek.pts, 6)) { const q = lined(x, y, P.creek.pts); if (q < P.creek.half - .5 || q < P.creek.half + 2 && F.still(x, y) != null) return n3 > .5 ? ['Shingle', 230] : ['Silt', 200]; if (q < P.creek.half + 2.3 + n * 2) return n3 > .5 ? ['Shingle', 200] : ['Marsh', 120]; }
  const pv = paved(x, y); if (pv && z > 2.6) return pv === 'cinder' ? ['Dirt', 40] : ['Path', 200];
  if (z > 2.4) { const e = (vn(x / 2.4, y / 1.8, 99) - .5) * .7; for (const p of WALKS) if (near(x, y, p.pts, 3) && lined(x, y, p.pts) < p.width / 2 + e) return p.surface === 'gravel' ? ['Path', n3 > .6 ? 120 : 200] : ['Dirt', n3 > .55 ? 60 : 140]; }
  /* the moles: thrown stone from the crest down to the bay's floor, weed on it between the tides; smaller stone in the cribs. At the shore it runs out ragged into what is there */
  /* past x 555 the strip Timber Bay was matched to: weed and shelf, as it was */ if (x > 555 - 2.6 * n3 && F.rimAt(x, y, 17)) return z > 3 ? ['Path', 120] : z < -6 ? ['Silt', 255] : z < -1.4 ? ['Shelf', 200] : z < 1.2 + n ? ['Rockweed', 200] : ['Talus', 200];
  const g = F.moleAt(x, y); if (g && z > -8 && z < g.z + .7 && g.a < g.len + n * 9 + n3 * 4 && !(g.o < -2.4 - n * 2 && g.a > g.len - 13 + n * 9)) { if (g.s <= (g.wall > .9 ? 1 : 0) && g.o < -1.5 && g.a > 3.4 && g.a < g.len - 13) return ['Shingle', 235]; return z < -5 ? ['Silt', 255] : z < -1.4 ? ['Shelf', 200] : z < 1 + n ? ['Rockweed', 200] : ['Talus', n2 > .6 ? 160 : 235]; }
  const beach = [P.beach, P.beach_s].some(b => near(x, y, b.poly, 0) && inside(x, y, b.poly));
  if (z < -3.2 + n * 1.4) return ['Silt', n2 > .7 ? 160 : 255];
  if (beach && z < 3.1 + n) return z < -1.4 ? ['Silt', 220] : z < .3 + n ? (n2 > .56 ? ['Rockweed', 120] : ['Shingle', 235]) : z < 1.5 + n ? (n2 > .6 ? ['Sand', 120] : ['Shingle', 200]) : z < 2.4 + n * .6 ? ['Shingle', n3 > .5 ? 120 : 60] : ['Marram', n3 > .5 ? 200 : 100];
  if (z < -1 + n) return n2 > .62 ? ['Mud', 210] : ['Silt', 230]; if (z < 1.2 + n * .8) return n2 > .6 ? ['Mud', 200] : ['Shingle', 220]; if (z < 2.4 + n * .7) return n2 > .6 ? (g ? ['Marsh', 120] : ['Sedge', 160]) : ['Shingle', 140];
  if (isleAt(x, y)) return ['Tilled', 210]; if (inn(P.kept, x, y)) return ['Lawn', 200]; if (inn(P.gardens, x, y)) return ['Tilled', 210];
  /* a lot nobody has built on: rough grass, worn through here and there */
  for (const l of P.reserved.lots) for (const c of [l.corners, l.yard.corners]) if (x > c[0][0] - 1 && x < c[1][0] + 1 && y > c[0][1] - 1 && y < c[2][1] + 1) return n3 > .74 ? ['Dirt', 130] : n3 < .2 ? ['Path', 60] : ['Grass', n2 > .6 ? 60 : n2 < .34 ? 200 : 130];
  if (inn(P.yards, x + (vn(x / 5, y / 4, 95) - .5) * 4.4, y + (vn(x / 6, y / 4, 96) - .5) * 3.4)) { if (n3 > .69) return ['Grass', n3 > .8 ? 130 : 60]; return trodden(x, y, n, n2, n3); }
  { const q = Math.hypot((x - P.lookout.at[0]) / P.lookout.r[0], (y - P.lookout.at[1]) / P.lookout.r[1]); if (q < 1.02) return n3 > .8 ? ['Heath', 180] : ['Grass', n2 > .55 ? 230 : 150]; }
  { const e = (vn(x / 7, y / 6, 93) - .5) * 13 + (vn(x / 21, y / 17, 95) - .5) * 14, w = inn(P.woods, Math.max(-559.9, Math.min(559.9, x + e)), Math.max(-319.9, Math.min(319.9, y + e * .7))); if (w) return ['Woodsfloor', n2 > .66 ? 230 : n2 < .22 ? 60 : 150]; }
  { let l = 99; for (const q of P.lots) { const a = Math.max(0, Math.abs(x - q.at[0]) - q.size[0] / 2), b = Math.max(0, q.at[1] - y, y - q.at[1] - q.size[1] * .643); if (a < 9 && b < 9) l = Math.min(l, Math.hypot(a, b * 1.3)); } if (l < 3 && n3 > .32 + l * .13) return ['Dirt', 60]; if (l < 7) return ['Grass', n3 > .5 ? 60 : 118]; }
  return n3 > .86 ? ['Heath', 180] : ['Grass', n2 > .62 ? 60 : n2 < .28 ? 200 : 118]; }
module.exports = { isleAt, kerbIn, streetOf, NAMES, K: Object.fromEntries(NAMES.map((n, i) => [n, i])), kindAt, paved, onHard };

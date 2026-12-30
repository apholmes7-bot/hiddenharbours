'use strict';
/* What the ground is made of at a point: [kind, strength]. The splats and the pictures both ask here. The kinds and their numbers are the game's own list, 0 to 20, and ground-10's three, 21 to 23. */
const P = require('./places.cjs'), F = require('./field.cjs'), { vn, sdf, inside, lined, near, sm, lerp } = F;
const NAMES = 'Grass Marram Sand Shingle Ripple Shelf Silt Dirt Marsh Sedge Foreshore Talus Ledge Rockweed Musselbed Oysterreef Eelgrass Irishmoss Lawn Mud Path Woodsfloor Heath Tilled'.split(' ');
/* a patch's shape: two sizes of noise on a grid turned a quarter of the way round and pushed about, so nothing lies square to the map */
const bl = (x, y, a, b, s) => { const u = x * .82 + y * .74, v = y * 1.1 - x * .47, e = (vn(u / (a * .7), v / (b * .7), s + 200) - .5) * a * .9, g = (vn(u / (a * .7) + 9, v / (b * .7), s + 201) - .5) * b * .9; return Math.max(0, Math.min(1, .5 + 1.22 * (.68 * vn((u + e) / a, (v + g) / b, s) + .32 * vn((u - g) / (a * .37), (v + e) / (b * .37), s + 1) - .5))); };
const inn = (l, x, y) => l.find(q => near(x, y, q.poly, 0) && inside(x, y, q.poly)), FL = P.flat.poly, YD = F.SM.yard;
/* the hay lies in swaths that follow the height of the hill, so that a mown field is itself a drawing of the hill's roundness: one swath to every so much height */
const swath = (x, y, z) => { const v = z * 1.55 + (vn(x / 19, y / 15, 61) - .5) * .5; return v - Math.floor(v); };
const onSand = (p) => F.hillAt(p[0], p[1])[0] > -5 || F.inside(p[0], p[1], P.flat.poly), TRK = P.tracks.map(r => ({ pts: r.pts, box: F.bounds(r.pts, 3) })), FOOT = P.paths.map(r => ({ pts: r.pts, w: r.width / 2, box: F.bounds(r.pts, 3) })), WORN = P.worn.map(q => ({ ...q, box: F.bounds(q.pts, q.half + 3) }));
const worn = (x, y, m) => WORN.some(q => F.within(q.box, x, y) && lined(x, y, q.pts) < q.half + m);
function kindAt(x, y, z, slope) {
  if (z < -8) return ['Silt', 255];
  const n = vn(x / 5, y / 4, 71) - .5, n2 = bl(x, y, 17, 12, 73), n3 = bl(x, y, 9, 6.5, 79);
  if (F.deckAt(x, y) != null) return ['Sand', 60];
  const ck = F.cliffAt(x, y, 30), [hd] = F.hillAt(x, y), lag = F.inLagoon(x, y), pools = near(x, y, P.pools.poly, 8) ? sdf(x, y, P.pools.poly) : 99, rock = pools < 4 || P.shelves.some(s => near(x, y, s.poly, 6) && sdf(x, y, s.poly) < 4 + n * 4) || (ck && ck[2] > .2 && ck[0] < 13 && hd > -4 && z < 2.6);
  if (rock && z > -3.6 && z < 2.4) return z > .9 + n ? (n3 > .6 ? ['Talus', 220] : ['Ledge', 255]) : n3 > .63 ? ['Rockweed', 230] : n3 < .22 ? ['Irishmoss', 200] : ['Ledge', 255];
  if (z < -7 + n * 2) return ['Silt', 255];
  if (z > .3 && z <= 1.55 && P.fields.some(q => q.kind === 'salt' && near(x, y, q.poly, 5) && sdf(x, y, q.poly) < 4 + n * 3)) return ['Mud', 150];
  if (lag && z < .3) { const m = P.shoals[2], f = Math.hypot((x - m.at[0]) / m.r[0], (y - m.at[1]) / m.r[1]); if (f < .9 && n3 > .5) return ['Musselbed', 220]; if (F.works(x, y) > .5 + n * .9 + (n3 - .5) * .5 && z > -2.2) return n2 > .6 ? ['Mud', 160] : ['Ripple', 200]; if (z < -.75 + n * .8 && z > -2.9) return n2 > .56 ? ['Eelgrass', n3 > .5 ? 230 : 130] : n2 < .24 ? ['Mud', 140] : ['Ripple', 160]; return z < -2.9 ? ['Silt', 255] : ['Ripple', z > -.3 ? 230 : 150]; }
  if (z < -4.6 + n) return n2 > .7 ? ['Eelgrass', 90] : ['Ripple', 110]; if (z < -.9) return ['Ripple', z > -2.4 ? 220 : 160]; if (z < 1 + n) return ['Ripple', 90];
  /* a cart track over sand: two ruts, packed sand between them */
  for (const r of TRK) if (F.within(r.box, x, y)) { const d = lined(x, y, r.pts); if (d < 1.15 + n * .5 && onSand([x, y])) { const w = Math.abs(d - .68) + (vn(x / 2.2, y / 2, 67) - .5) * .22; /* red earth from the hill is carried a few metres on by the wheels */ return w < .2 ? [hd < -.6 + (vn(x / 1.7, y / 1.5, 68) - .5) * 5 && !inside(x, y, FL) ? 'Dirt' : 'Path', 200] : z > 2.6 && worn(x, y, n) ? ['Path', 120] : ['Sand', 60]; } }
  for (const r of FOOT) if (z > 2.4 && F.within(r.box, x, y) && lined(x, y, r.pts) < r.w * .9 + n * .4 && onSand([x, y])) return ['Path', 90];
  /* the landing and the yard: sand, trodden dark where people walk, red only where they stand all day (places.cjs, worn and red), a little shingle, bare to a few metres outside */
  const fd = near(x, y, FL, 12) ? sdf(x, y, FL) : 99, yd = near(x, y, YD, 12) ? sdf(x, y, YD) : 99, zs = z + n * .9 + (n3 - .5) * .7;
  if (fd < 0 || yd < 3 + n * 3 || fd + yd < 14 + n * 4 && hd > -3) { const edge = n * 1.3 + (n3 - .5) * 1.6; for (const q of P.red) if (Math.hypot((x - q.at[0]) / q.r[0], (y - q.at[1]) / q.r[1]) < 1 + n * 1.1 + (vn(x / 1.9, y / 1.4, 70) - .5) * .7) return ['Dirt', 60];
    if (fd < 0 && P.lots.some(l => !l.deck && Math.abs(x - l.at[0]) < l.size[0] / 2 + 1 + n && y > l.at[1] + 1.6 && y < l.at[1] + 7)) return n3 > .4 ? ['Grass', 60] : ['Sand', 120];
    if (zs > 2.4 && worn(x, y, edge)) return ['Path', n3 > .55 ? 70 : 120];
    if (fd < 0) return ['Sand', n3 > .62 ? 130 : 60];
    return zs > 2.3 && n3 > .87 ? ['Shingle', 60] : ['Sand', n2 > .6 ? 130 : 70]; }
  const wx = x + (vn(x / 11, y / 11, 63) - .5) * 9, wy = y + (vn(x / 11, y / 11, 64) - .5) * 9, salt = P.fields.find(q => q.kind === 'salt' ? near(wx, wy, q.poly, 0) && inside(wx, wy, q.poly) : near(x, y, q.poly, 0) && inside(x + n, y + n, q.poly)); if (salt && salt.kind === 'salt' && z > 1.55 && z < 2.95 + n) return z < 2.15 + n * .5 + (n2 - .5) * .7 ? ['Marsh', n3 > .5 ? 200 : 110] : n2 > .7 ? ['Sedge', 170] : ['Grass', n3 > .55 ? 60 : 110];
  if (slope > 1.5 && ck && ck[2] > .1 && ck[0] < 14) return ['Ledge', 255];
  if (hd > -5 + n * 9 + (n2 - .5) * 8 && !(ck && ck[2] > .25 && z > 4.2)) { /* sand and marram: bare below, sprigs, then a closed stand on the backs of the dunes; blown hollows stay bare */ if (z < 2.5 + n * .5) return n3 > .82 && !lag ? ['Shingle', 60] : ['Sand', 130]; const m = n2 * .62 + n3 * .38 + Math.min(.22, (z - 3) * .075); return m > .56 ? ['Marram', m > .7 ? 230 : 140] : m > .47 ? ['Marram', 50] : ['Sand', n3 > .5 ? 130 : 60]; }
  if (inn(P.kept, x, y)) return ['Lawn', 170];
  if (salt) { if (salt.kind === 'potato') return ['Tilled', 200]; if (salt.kind === 'hay') { const s = swath(x, y, z); return s < .34 ? ['Grass', 40] : ['Grass', 210]; } }
  if (P.lots.some(q => !q.deck && y < q.at[1] + .4 && Math.hypot((x - q.at[0]) / (q.size[0] * .34 + n), (y - q.at[1] + .5) / (1.1 + n)) < 1)) return ['Dirt', 60];
  /* the open hill, laid out by its own round shape: short dry turf, pale the whole year, where wind and sun come at it, on the shoulders to the upper left and on every knoll; sward between; and at the foot, on the damp side to
     the lower right and in the hollows long grass with dark heath in it, which keeps its colour when the grass turns. So the hill is darker below than above in every season. On the crown, where the wind never stops, low heath.
     The belts run with the contours, ragged, no two of one width. Close about a house it is plain green sward, dug and dunged and trodden; under a brow it stands rank, out of the wind */
  const [up, lean, steep, knoll] = F.round(x + (vn(x / 10 + 5, y / 8, 85) - .5) * 18 + (vn(x / 3.4, y / 3, 88) - .5) * 3, y + (vn(x / 9, y / 8 + 5, 87) - .5) * 9 + (vn(x / 3, y / 2.6, 89) - .5) * 2.4), run = (x * .8 - y * .45) / 62, home = P.lots.reduce((m, l) => l.deck ? m : Math.min(m, Math.hypot(Math.max(0, Math.abs(x - l.at[0]) - l.size[0] / 2), 1.3 * Math.max(0, l.at[1] - y, y - l.at[1] - l.size[1] * .643))), 99);
  if (home + (vn(x / 7, y / 6, 72) - .5) * 9 + (vn(x / 2.1, y / 1.7, 74) - .5) * 2.4 < 3.6) return ['Grass', n2 > .62 ? 70 : 118];
  const frill = (vn(x / 1.7, y / 1.5, 68) - .5) * .08 + (n3 - .5) * .14, go = run + (vn(x / 15, y / 12, 82) - .5) * .5 + (vn(x / 5, y / 4, 84) - .5) * .14;
  let q = up * .3 + lean + knoll * 1.7 + F.lump(x, y) * .45 + (n2 - .5) * .16 + frill;
  const xe = x + n * 7 + (n3 - .5) * 9;
  for (const b of F.SM.brows) if (near(x, y, b, 7)) { const d = F.lineY(b, x) - y; if (d > -1.5 + n) q -= .5 * sm(6.5, 2.5, d - n * 2) * Math.min(sm(b[0][0] - 1, b[0][0] + 9, xe), sm(b[b.length - 1][0] + 1, b[b.length - 1][0] - 9, xe)); }
  /* a heath's edge is not a line: it goes out into the grass in clumps a pace or two across */
  const tuft = (vn(x / 1.7, y / 1.2, 90) - .5) * .15 + (vn(x / .8, y / .6, 92) - .5) * .05, belts = (vn(up * 15, go * 1.6, 61) - .5) * .2 + (vn(up * 30 + 7, go * 2.6, 62) - .5) * .14;
  /* and it stands off a hay field, where the scythe has gone round */
  const mown = P.fields.some(f => f.kind === 'hay' && near(x, y, f.poly, 8) && sdf(x, y, f.poly) < 2 + (vn(x / 5, y / 4, 96) - .5) * 9);
  if (!mown && home > 5 && up + (n2 - .5) * .42 + (vn((x + y * .9) / 9, (y - x * .5) / 6, 73) - .5) * .3 + (vn((x - y * .7) / 3.4, (y + x * .6) / 2.6, 75) - .5) * .14 + tuft * .8 + lean * .2 > .95) return ['Heath', n3 > .64 ? 186 : 120];
  if (q + belts > .2) return ['Grass', 20];
  if (!mown && .2 * vn(up * 12 + 3, go * 4, 81) + .5 * bl(x, y, 24, 10, 83) + .3 * bl(x, y, 7, 4, 86) + tuft > .553 + Math.max(-.1, q + .1)) return ['Heath', n3 > .75 ? 186 : 140];
  /* where sheep have gone round a slope for a hundred years: a step of shorter turf to every metre and a half of height, a few short runs of them on the steeper sides and none between */
  if (home > 6 && steep + n * .05 > .27 && vn(x / 13, y / 11, 69) > .36 && vn(up * 4 + 3, go * 2, 66) + Math.min(.12, (steep - .2) * .8) + n * .1 > .6) { const v = F.round(x, y)[0] * 10.5 + (vn(x / 26, y / 22, 65) - .5) * .4; if (v - Math.floor(v) < .15 + n * .12) return ['Grass', 46]; }
  return ['Grass', q + belts > .02 ? 90 : n2 > .5 ? 226 : 124]; }
module.exports = { onSand, NAMES, K: Object.fromEntries(NAMES.map((n, i) => [n, i])), kindAt, swath };

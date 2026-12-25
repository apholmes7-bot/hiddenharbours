'use strict';
/* What the ground is made of at a point: [kind, strength]. The splats and the pictures both ask here. The kinds and their numbers are the game's own list, 0 to 23. Brown mud leads, grey shingle and salt marsh follow. No red. */
const P = require('./places.cjs'), F = require('./field.cjs'), { vn, sdf, inside, lined, near, zline } = F;
const NAMES = 'Grass Marram Sand Shingle Ripple Shelf Silt Dirt Marsh Sedge Foreshore Talus Ledge Rockweed Musselbed Oysterreef Eelgrass Irishmoss Lawn Mud Path Woodsfloor Heath Tilled'.split(' ');
const bl = (x, y, a, b, s) => { const u = x * .82 + y * .74, v = y * 1.1 - x * .47, e = (vn(u / (a * .7), v / (b * .7), s + 200) - .5) * a * .9, g = (vn(u / (a * .7) + 9, v / (b * .7), s + 201) - .5) * b * .9; return Math.max(0, Math.min(1, .5 + 1.22 * (.68 * vn((u + e) / a, (v + g) / b, s) + .32 * vn((u - g) / (a * .37), (v + e) / (b * .37), s + 1) - .5))); };
const inn = (l, x, y) => l.find(q => near(x, y, q.poly, 0) && inside(x, y, q.poly));
const made = (x, y) => near(x, y, F.MADE, 0) && inside(x, y, F.MADE) ? (y < 86 && x > -60 && x < 60 ? 'plank' : y < 96 && x < -110 ? 'plank' : 'gravel') : null;
/* packed grey gravel, worn pale where wheels go, thin grass where nothing passes */
const trodden = (x, y, n, n2, n3) => { const w = vn(x / 9, y / 2.6, 87) * .6 + n2 * .4, q = vn(x / 3.4, y / 2.3, 83); return n3 > .8 ? ['Grass', 60] : w > .69 ? ['Path', 60] : q < .4 ? ['Dirt', 20] : q > .76 ? ['Dirt', 250] : ['Dirt', 130]; };
function kindAt(x, y, z, slope) {
  const n = vn(x / 5, y / 4, 71) - .5, n2 = bl(x, y, 13, 10, 73), n3 = bl(x, y, 8, 6, 79), m = made(x, y); if (m) { if (m === 'gravel') for (const g of P.greens) if (near(x, y, g.poly, 1) && sdf(x, y, g.poly) < -.4 + n * 3.4) return n3 > .74 ? ['Dirt', 130] : ['Grass', n2 > .5 ? 60 : 118]; return trodden(x, y, n, n2, n3); }
  const led = near(x, y, P.ledge.poly, 10) ? sdf(x, y, P.ledge.poly) : 99;
  if (led < 3 + n * 6 && z < .4 && z > -6) return z > -1.7 + n ? (n3 > .55 ? ['Rockweed', 230] : ['Ledge', 200]) : z > -3.6 ? (n3 > .42 ? ['Irishmoss', 230] : ['Ledge', 255]) : ['Ledge', 255];
  for (const r of P.rocks) if (Math.hypot(x - r.at[0], (y - r.at[1]) * 1.3) < r.r + n * 4) return z < 1.6 + n ? ['Rockweed', 230] : ['Ledge', 230];
  if (z < -4.6) return n2 > .62 ? ['Shelf', 200] : ['Silt', 255];
  if (near(x, y, P.berth_bed.poly, 1) && sdf(x, y, P.berth_bed.poly) < .8) return ['Shingle', 90];
  if (near(x, y, P.hard.pts, 6) && z < 6.9 && y < 115.6 && lined(x, y, P.hard.pts) < P.hard.width / 2 + 1 + n * 3) return ['Shingle', z > 2 ? 200 : 120];
  const creek = near(x, y, P.creek.pts, 10) ? zline(x, y, P.creek.pts, P.creek.half) : [99, 0];
  if (creek[0] < creek[1] + 1.2 + n * 2 && z > -1.6 && z < 9) return y > 150 ? (n3 > .5 ? ['Shingle', 255] : ['Shingle', 170]) : n3 > .56 ? ['Shingle', 160] : ['Mud', 240];
  /* open mud: rippled where the tide runs over it, soft and smooth where it lies, mussels in a few beds */
  const inMud = F.sdf(x, y, P.basin) < 1.5, marsh = F.MARSH.some(k => near(x, y, k.poly, 1) && sdf(x, y, k.poly) < .6) || (z > 3.0 && z < 5.2);
  if (!marsh && z < 3.2) {
    if (slope > .7 && z < 2.6) return ['Mud', 250];
    const town = x > -145 && x < 150 && y > 60;
    if (z > .5 + n * 1.4) return town || n2 > .55 ? ['Shingle', z > 1.7 ? 230 : 140] : ['Mud', 180];
    if (town && z > -.6 + n && n3 > .5) return ['Shingle', 110];
    const bed = Math.min(Math.hypot((x - 96) / 34, (y + 74) / 11), Math.hypot((x + 30) / 26, (y + 50) / 9), Math.hypot((x - 262) / 30, (y - 78) / 12)); if (bed < .75 + n3 * .5 && n3 > .42) return ['Musselbed', 220];
    if (z < -3.2) return n2 > .45 ? ['Silt', 230] : ['Ripple', 220];
    if (n2 > .64) return ['Silt', 200]; if (n2 < .3) return ['Mud', 200]; return ['Ripple', n3 > .5 ? 230 : 140]; }
  if (marsh && z < 5.2) { for (const c of P.ditches) if (near(x, y, c.pts, 2) && lined(x, y, c.pts) < 1.2) return ['Mud', 200]; if (slope > .9) return ['Mud', 250]; for (const p of P.pans) if (Math.hypot((x - p.c[0]) / p.r[0], (y - p.c[1]) / p.r[1]) < 1.08) return ['Silt', 200]; return z < 3.45 + n * .8 ? ['Marsh', 60] : n3 > .7 ? ['Marsh', 250] : ['Marsh', 160]; }
  if (near(x, y, P.dyke.pts, 5) && lined(x, y, P.dyke.pts) < 1.2) return n3 > .6 ? ['Path', 60] : ['Grass', 70];
  const md = inn(P.meadows, x, y); if (md) { const u = x * .94 + y * .34, k = Math.floor(u / 26 + (y < -100 ? .4 : 0)); return Math.abs(u / 26 + (y < -100 ? .4 : 0) - Math.round(u / 26 + (y < -100 ? .4 : 0))) < .03 ? ['Sedge', 160] : F.h2(k, y < -100 ? 2 : 1, 91) > .5 ? ['Grass', 235] : ['Grass', 150]; }
  if (P.kept.some(p => near(x, y, p, 0) && inside(x, y, p))) return ['Lawn', 200]; if (inn(P.gardens, x, y)) return ['Tilled', 255];
  if (slope > 1.7) return ['Shingle', 255];
  if (z < 5.7 + n && F.sdf(x, y, P.basin) < 9) return x > -145 && x < 160 && y > 60 ? (n3 > .5 ? ['Shingle', 230] : ['Grass', 60]) : n3 > .6 ? ['Marram', 180] : ['Grass', 70];
  if (inn(P.orchards, x, y)) return n3 > .78 ? ['Grass', 60] : ['Grass', 190]; const f = inn(P.pastures, x, y); if (f) return n3 > .84 ? ['Heath', 170] : ['Grass', n2 > .5 ? 120 : 80];
  { const e = 11, u = x + (vn(x / 13, y / 13, 121) - .5) * e + (vn(x / 4, y / 4, 123) - .5) * 4, v = y + (vn(x / 13, y / 13, 122) - .5) * e + (vn(x / 4, y / 4, 124) - .5) * 4; if (inn(P.woods, u, v)) return ['Woodsfloor', 255]; }
  { const l = P.lots.reduce((q, l) => { const a = Math.max(0, Math.abs(x - l.at[0]) - l.size[0] / 2), b = Math.max(0, l.at[1] - y, y - l.at[1] - l.size[1] * .643); return Math.min(q, Math.hypot(a, b * 1.3)); }, 99); if (l < 3.4 && n3 > .34 + l * .12) return ['Dirt', 60]; if (l < 7) return ['Grass', n3 > .5 ? 60 : 118]; }
  return n3 > .82 ? ['Heath', 180] : ['Grass', n2 > .62 ? 60 : n2 < .28 ? 200 : 118]; }
module.exports = { NAMES, K: Object.fromEntries(NAMES.map((n, i) => [n, i])), kindAt, made };

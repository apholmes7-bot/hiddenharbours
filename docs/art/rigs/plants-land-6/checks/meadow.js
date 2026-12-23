'use strict';
/* The meadow the way the game lays it (PlantField.GrowMeadow, with the numbers of StPetersPlantField.asset), over open field.

     node checks/render.js planted           proofs/10-meadow-as-planted.png: 20 x 9 m of the map in summer, autumn and winter
     node checks/run.js planted              how much ground it covers

   One unit of the map is 32 px both ways.  A step of 0.71 in the map is therefore 1.1 m of ground seen from 40 degrees, more than
   a piece is deep; the low grass of a piece spills forward over its root line so that the rows still close. */
const R = globalThis.LandPlantRig6 || require('../loadRig.cjs').rig, O = [-380, -260], SEED = 9109, SALT = 92, WINDOWS = [[0, 0], [40, 10], [90, -30], [-60, 40], [140, 60], [-120, -70]];
const NOW = { x: 1.87, y: 0.71, jitter: 0.22, low: 0.42, row: 16, vary: 0.12, span: 5, flower: 4, middle: 0.52, tall: 0.65, flowers: 0.72 };
const TONE = [[1.09, 1.05, 0.88], [1.04, 1.02, 0.95], [1, 1, 1], [0.94, 0.97, 0.95], [0.86, 0.92, 0.92]].map(t => t.map(v => 1 + (v - 1) * 0.8));
function hash(x, y, salt) { let h = 2166136261; for (const v of [x, y, SEED, salt]) h = Math.imul((h ^ (v | 0)) >>> 0, 16777619) >>> 0; h = (h ^ (h >>> 13)) >>> 0; h = Math.imul(h, 0x85ebca6b) >>> 0; h = (h ^ (h >>> 16)) >>> 0; return h / 4294967296; }
function lattice(X, Y, m, salt) { const i = Math.floor(X / m), j = Math.floor(Y / m), e = (t) => t * t * (3 - 2 * t), u = e(X / m - i), v = e(Y / m - j), a = hash(i, j, salt), c = hash(i, j + 1, salt), p = a + (hash(i + 1, j, salt) - a) * u; return p + (c + (hash(i + 1, j + 1, salt) - c) * u - p) * v; }
/* the pieces whose roots fall in or near a window: {key, x, y, variant, tone}, in map units */
function sites(x0, y0, w, h, set) {
  const m = Object.assign({}, NOW, set), out = [];
  for (let j = Math.floor((y0 - O[1] - 2) / m.y); j < (y0 + h - O[1] + 2) / m.y; j++) for (let i = Math.floor((x0 - O[0] - 3) / m.x); i < (x0 + w - O[0] + 3) / m.x; i++) {
    const roll = (k) => hash(i, j, SALT + k), x = O[0] + (i + (j & 1) * 0.5 + (roll(1) * 2 - 1) * m.jitter) * m.x; let y = O[1] + (j + (hash(Math.floor(x / m.row), j, SALT + 2) * 2 - 1) * m.jitter) * m.y;
    const up = lattice(x, y, m.span, SALT + 3) + (roll(6) * 2 - 1) * m.vary, fl = lattice(x, y, m.flower, SALT + 4) > m.flowers ? 'flowers' : '', key = up < m.middle ? 'MeadowGrass.short' + fl : up < m.tall ? 'MeadowGrass.middle' + fl : 'Timothy.tall';
    if (up < m.middle) y = O[1] + (j + (roll(7) * 2 - 1) * m.low) * m.y; out.push({ key, x, y, variant: Math.floor(hash(i, j, 5) * 4), tone: TONE[Math.min(4, Math.floor(lattice(x, y, 11, 25) * 5))] });
  }
  return out;
}
/* the share of the ground that is covered, over six windows of 20 x 9 */
function cover(season, set) {
  const looks = {}; let n = 0; for (const [x0, y0] of WINDOWS) { const W = 640, H = 288, map = new Uint8Array(W * H); for (const s of sites(x0, y0, 20, 9, set)) { const id = s.key + s.variant, f = looks[id] || (looks[id] = R.frame(s.key, { season, variant: s.variant, stage: 'mature' })), X = Math.round((s.x - x0) * 32) - f.mdl.pivot.x, Y = Math.round((y0 + 9 - s.y) * 32) - f.mdl.pivot.y; for (let i = 0; i < f.v.a.length; i++) if (f.v.a[i]) { const a = X + i % f.v.w, b = Y + ((i / f.v.w) | 0); if (a >= 0 && b >= 0 && a < W && b < H) map[b * W + a] = 1; } } for (const c of map) n += c; }
  return n / (WINDOWS.length * 640 * 288);
}
module.exports = { sites, cover, NOW };

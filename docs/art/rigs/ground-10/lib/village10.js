/* Hidden Harbours, ground pass 10: the village scene, 24 x 16 m. One layout; the ground under it is today's or this pass's.
   West to east: a strip of spruce and birch, wild grass, a cottage in its yard. A lane runs along the south, a trodden way
   leaves it for the door. Everything that is not the ground is the same picture in both. */
'use strict';
const S = require('./scene10.js');
const M = 32, W = 24 * M, H = 16 * M;
const box = (x, y, x0, y0, x1, y1, r) => { const dx = Math.max(x0 + r - x, 0, x - x1 + r), dy = Math.max(y0 + r - y, 0, y - y1 + r); return Math.hypot(dx, dy) - r; };       // under 0 inside
const cl = (v) => v < 0 ? 0 : v > 1 ? 1 : v;
function at(x, y) {
  const r = S.ragged(x, y, 1), slow = (S.vn(x / 70, y / 60, 5) - .5) * 2, X = x / M, Y = y / M;
  const lane = Math.abs(Y - (13.2 + .35 * Math.sin(X * .42 + 1))) - 1.35 + r * .16;
  if (lane < 0) return ['path', cl(.45 - lane * .9)];
  const way = Y > 9.1 && Y < 12.6 ? Math.abs(X - (17 + .25 * Math.sin((Y - 9.2) * 1.3))) - .5 + r * .14 : 9;
  if (way < 0) return ['path', .5];
  const yard = box(X, Y, 11.4, 4.2, 22.6, 11.3, .8) + r * .07;
  if (yard < 0) return ['lawn', X < 17 ? .5 : .98];                     // the kept side and the proud side
  const wood = X - 5.4 - slow * .9 - .5 * Math.sin(Y * .55) + r * .3;
  if (wood < 0) return ['woodsfloor', cl(.1 - wood * .42)];
  /* wild grass: worn by the lane and the yard, rank where nobody goes */
  const near = Math.min(lane, way, yard * 2 + .35), far = Math.min(X - 6, 11 - X, Y - .5, 10.5 - Y);
  return ['grass', cl(.12 + near * .32 + slow * .1 + (far > 1 ? .45 : 0) * cl(far - 1) + (X > 11.4 && Y < 3.4 ? .5 : 0))];
}
const THINGS = [
  { kind: 'house', opts: { era: 'plain', body: 'greyShingle', roof: 'asphaltBrown', shape: 'saltbox', siding: 'shingle', size: 0, porch: 'none', dormers: 0, chimneys: 1, bay: false, attic: 'gable', weather: .3 }, dir: 6, x: 17 * M, y: 6.7 * M, w: 7 * M, d: 4 * M, up: 110 },
  { kind: 'tree', key: 'RedSpruce', x: 1.2 * M, y: 6.1 * M, variant: 0, u: .3 }, { kind: 'tree', key: 'RedSpruce', x: 3.4 * M, y: 8.3 * M, variant: 1, u: .6 }, { kind: 'tree', key: 'RedSpruce', x: .7 * M, y: 10.4 * M, variant: 2, u: .5 },
  { kind: 'tree', key: 'WhiteBirch', x: 4.5 * M, y: 5.4 * M, variant: 1, u: .5 }, { kind: 'tree', key: 'WhiteBirch', x: 9.3 * M, y: 9.4 * M, variant: 0, u: .5 },
  { kind: 'person', build: 'fisher', dir: 4, x: 14.2 * M, y: 13.3 * M },
];
function scene(set, season, hour, o) { const fl = S.floor(W, H, at, { set, season }); return S.render(fl, S.sky(hour), o && o.bare ? [] : THINGS, o); }
module.exports = { W, H, M, at, THINGS, scene, box };

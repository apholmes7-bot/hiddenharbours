'use strict';
/* A stone house on the lower street: the plain good house of this town. Field stone, a tin roof turned up at the eave, two dormers, a chimney at each gable, green shutters, one step to the street. */
const A = require('../lib/painter.cjs'), H = require('../lib/town.cjs'), { F, P, c, K } = A, C = H.CURTAIN;
function draw() { const L = H.sheet('low_a', 420, 380), G = ['green', 3];
  const R = H.bellEW(L, { x0: -4.8, x1: 4.8, depth: 8.5, eave: 3.3, ridge: 8.6, over: .8, m: { kind: 'canadienne' } });
  for (const x of [-4.1, 4.1]) H.chimney(L, { x, n: 3.6, w: 1.2, zr: 7.7, z1: 9.7, smoke: x < 0 });
  for (const [x, s] of [[-2, C.lace], [2, C.half('white')]]) H.dormer(L, { x, n: 1.5, w: 1.25, z0: 4.6, z1: 5.75, za: 6.5, win: [22, 28], glass: { scene: s } }, R);
  const y = R.foot, foot = L.at(0)[1], x0 = L.at(-4.8)[0], w = L.at(4.8)[0] - x0; L.front(0); H.rubble(L, x0, y, w, foot - y, { key: 'low_a', under: 5 });
  for (const [x, s] of [[-3.1, C.lace], [3.1, C.plant]]) { const X = L.at(x)[0] - 16; H.casement(L, X, foot - 60, 32, 38, { scene: s }); H.shutters(L, X, foot - 60, 32, 38, G[0], G[1], 'board'); H.flowerBox(L, X, foot - 17, 32, ['red', 'white'], 'lowa' + x); }
  H.door(L, L.at(0)[0] - 15, foot, 30, 52, 'green', 3, { over: false }); H.steps(L, L.at(0)[0] - 20, foot + 8, 40, 1); P.pail(L, x0 + 178, foot + 6); L.lamps.length = 0; H.lantern(L, L.at(1.05)[0], foot - 56, { east: true });
  return H.done(L); }
module.exports = { name: 'low_a', draw };

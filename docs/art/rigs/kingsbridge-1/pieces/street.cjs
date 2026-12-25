'use strict';
/* street.cjs: what the foot of Main Street was missing: a shelter where the town bus stops, and the board that stands by a lot nobody has built on. */
const S = require('../lib/solid.cjs'), B = require('../lib/kb.cjs'), { A } = S, { K, c, PX, GY, UZ } = A, list = [], add = (name, draw) => list.push({ name, draw: () => draw(name) });
const finish = (L, metres, info) => { L.floor = new K.Canvas(L.w, L.h); L.info = Object.assign({}, L.info, { metres }, info); return L; };
/* green posts, boards to the knee, glass above them, a bench along the back, a tin roof that falls to the rear. Open to the street and to the player */
add('bus_shelter', (name) => { const m = S.mesh(), W = 3.2, D = 1.2, H = 2.2, g = ['green', 3], edge = (q, w = 1) => Math.min(q.u, q.U - q.u) * PX < w || (q.V - q.v) * UZ < w ? 1 : q.v * UZ < 1 ? -2 : 0;
  const boards = (q) => Math.abs(q.n[2]) > .7 ? 1 : (q.V - q.v) * UZ < 2 ? 1 : (q.u * PX) % 6 < 1 ? -1 : 0, glass = (q) => { if (Math.abs(q.n[2]) > .7) return 0; const u = (q.u * PX) % 24, v = (q.V - q.v) * UZ; return u < 2 || v < 2 || q.v * UZ < 1 ? ['green', 3] : v < 4 ? ['glass', 3] : u + v > 17 && u + v < 23 ? ['glass', 6] : 0; };
  m.box([0, D - .06, 0], [W, .08, .74], ['green', 4], { tex: boards }); m.box([0, D - .06, .74], [W, .06, 1.26], ['glass', 4], { tex: glass });
  for (const s of [-1, 1]) { m.box([s * (W / 2 - .05), D * .62, 0], [.07, D * .7, .74], ['green', 4]); m.box([s * (W / 2 - .05), D * .62, .74], [.05, D * .7, 1.26], ['glass', 4]); }
  for (const x of [-W / 2 + .05, W / 2 - .05]) for (const y of [.06, D - .06]) m.box([x, y, 0], [.11, .11, H - .1], g, { tex: (q) => edge(q) });
  m.box([0, D - .34, .4], [W - .5, .36, .06], ['deal', 4], { tex: (q) => Math.abs(q.n[2]) > .7 ? (q.v * GY % 3 < 1 ? -1 : 1) : -1 }); for (const x of [-1.1, 0, 1.1]) m.box([x, D - .34, 0], [.07, .28, .4], ['deal', 2]);
  m.box([0, .02, H - .22], [W + .1, .07, .24], ['green', 2]); m.box([0, D / 2, H], [W + .3, D + .36, .1], ['tin', 4], { top: ['tin', 5], tex: (q) => Math.abs(q.n[2]) > .7 ? ((q.u * PX) % 13 < 1 ? -1 : (q.u * PX) % 13 < 2 ? 1 : 0) : q.v * UZ < 1 ? -2 : 0 });
  const L = S.draw(name, m, { pad: 14, snow: true }), a = L.at(0, -.02, H + .02); L.front(-.04); B.word(L, a[0] - 21, a[1] - 2, 42, 14, 'BUS', { face: ['cream', 5], edge: ['green', 1], ink: ['green', 1], lw: 8, lh: 8, t: 2, gap: 4 }); return finish(L, [W + .3, D + .3, H + .2], { group: 'street', pivotIs: 'the middle of its open side' }); });
/* two posts and a board: the lot behind it can be bought */
add('lot_board', (name) => { const m = S.mesh(); for (const x of [-.72, .72]) m.box([x, .06, 0], [.1, .1, 1.84], ['deal', 3], { tex: (q) => q.v * UZ < 5 ? -2 : 0 }); m.box([0, 0, .74], [1.7, .05, .98], ['white', 5], { tex: (q) => { if (Math.abs(q.n[2]) > .7) return 0; const e = Math.min(q.u, q.U - q.u) * PX, v = q.v * UZ; return v < 2 ? -2 : e < 2 || (q.V - q.v) * UZ < 2 ? -1 : 0; } });
  const L = S.draw(name, m, { pad: 10, snow: true }), a = L.at(0, -.03, 1.72); L.front(-.05); for (const [i, t] of [[0, 'FOR'], [1, 'SALE']]) B.word(L, a[0] - 25, a[1] + 1 + i * 11, 50, 11, t, { board: false, ink: ['red', 2], lw: 8, lh: 9, t: 2, gap: 3 }); return finish(L, [1.8, .3, 1.9], { group: 'street' }); });
/* the peg at each corner of it, red at the top so that nobody trips over it */
add('lot_stake', (name) => { const m = S.mesh(); m.box([0, .05, 0], [.11, .11, .72], ['deal', 3], { top: ['red', 4], tex: (q) => Math.abs(q.n[2]) > .7 ? 0 : (q.V - q.v) * UZ < 5 ? ['red', 3] : q.v * UZ < 3 ? -2 : 0 }); return finish(S.draw(name, m, { pad: 6, snow: true }), [.2, .2, .75], { group: 'street' }); });
module.exports = { list };

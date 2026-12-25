'use strict';
/* Sleighs that go up and down the ice road, which runs north and south. Metres: x east, y north, z up; the pivot is the ground under the middle of the front edge. */
const { S, H, winter, maker, stack, sack, strokes, FL } = require('./town.cjs').kit, { horse, sled } = require('./farm.cjs').kit, { c } = H.A || S.A, list = [], piece = maker(list);
/* dir: 1 she goes north, away from you; -1 south, towards you. The bed's middle at (0, yb), the horse's at (0, yh) */
const D = 180 / Math.PI, turned = (m, y, dir, fn) => m.move([0, y, 0], 90 * dir, fn);
const rein = (m, y0, z0, y1) => { for (const s of [-1, 1]) m.tube([[s * .12, y0, z0], [s * .3, (y0 + y1) / 2, 1.38], [s * .22, y1, 1.5]], .018, ['ink', 1], { lift: .3 }); };
const crumbs = (key, z0, few) => { const r = S.run(key); return (x, y, z) => z > .1 && (z < z0 || r(FL(x * 9) * .7 + FL(y * 7) * .41) < few); };
piece('sleigh_wood_n', [1.5, 5.4, 2], (m) => { turned(m, 1.35, 1, () => { sled(m, { x: 0, y: 0, len: 2.2, f: 1, mat: ['oxide', 3] }); }); for (const y of [.36, 2.4]) for (const s of [-1, 1]) m.rod([s * .5, y, .4], [s * .5, y, 1.5], .046, ['cedar', s < 0 ? 5 : 3]);
  stack(m, -.52, .52, .47, .42, 2.28, 4, 'wn', .125);
  m.tube([[-.56, 1.3, .46], [-.5, 1.3, 1.3], [.5, 1.3, 1.3], [.56, 1.3, .46]], .03, ['ochre', 4], { lift: .14 }); horse(m, { at: [0, 4.15, 0], yaw: 90 }); rein(m, 2.3, 1.3, 4.6); const cr = crumbs('sn', 1.3, .4); return { snow: { dry: (x, y, z) => y > 2.7 ? cr(x, y, z) : z > .5 && z < 1.2 } }; });
piece('sleigh_farm_s', [1.5, 5.4, 2], (m) => { turned(m, 4.0, -1, () => { sled(m, { x: 0, y: 0, len: 2.2, f: 1, mat: ['duck', 3] }); }); /* what the farm goes home with: sacks, a cask, a box, straw to sit on */
  sack(m, [-.24, 4.7, .47], [.5, .32, .5], ['cream', 3]); sack(m, [.28, 4.7, .47], [.5, .32, .46], ['cream', 2]); m.box([.26, 4.2, .47], [.5, .4, .34], ['deal', 4], { top: ['deal', 5], tex: (q) => q.n[1] < -.5 && q.v > .16 && q.v < .2 ? -2 : 0 }); m.box([-.26, 4.16, .47], [.5, .5, .2], ['ochre', 4], { bevel: .05 }); m.box([0, 3.5, .47], [.98, .4, .42], ['red', 3], { bevel: .05, top: ['red', 4], tex: (q) => q.n[1] < -.5 && q.v < .08 ? ['cream', 3] : 0 });
  const h = horse(m, { at: [0, 1.25, 0], yaw: -90 }); rein(m, 3.2, 1.2, .8); const cr = crumbs('sf', 1.34, .35);
  return { paint: (L) => { for (const s of [-.1, .1]) { const p = h.body.out([1.06, s, 1.79]), [x, y] = L.at(...p); L.day.rect(x - 1, y, 2, 2, c('ink', 0)); L.hold(x - 1, y, 2, 2); } }, snow: { dry: (x, y, z) => y < 2.6 ? cr(x, y, z) : z > .5 } }; });
module.exports = { list };

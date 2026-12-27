'use strict';
/* rest.cjs: four small things the first drawings lacked. The iron post under the hand wheel a keeper turns; the bar gate that shuts the west road where the forest begins; the board that keeps people off the line; and a crate to sit on.
   Metres: x east, y north, z up, from each piece's pivot. */
const S = require('../lib/solid.cjs'), B = require('../lib/kb.cjs'), { A } = S, { c } = A, { vn } = B;
/* the winding post. The figures who turn it bring the wheel with them, so here is only what it sits on: a pad, a cast column, a bracket and the end of the axle.
   The pivot is the ground straight under the end of the axle, which is 1 m up: lay the wheel's hub there. The column stands behind the wheel */
function winding_post() { const m = S.mesh(), y = .24;
  m.box([0, y, 0], [.5, .42, .08], ['pale', 3], { top: ['pale', 4] }); m.box([0, y, .08], [.32, .28, .07], ['green', 2], {}); m.box([0, y, .15], [.18, .16, .6], ['green', 3], { taper: .015 });
  /* the bracket: it widens to carry the bearing, and its shoulders are cut */
  m.prism([[-.085, .66], [.085, .66], [.15, .84], [.15, 1.08], [.09, 1.16], [-.09, 1.16], [-.15, 1.08], [-.15, .84]], y - .12, y + .1, ['green', 4], {});
  m.rod([0, y - .1, 1], [0, 0, 1], .055, ['steel', 4], { n: 8, bare: true });
  const L = S.draw('winding_post', m, { pad: 4, snow: true, floor: true, info: { group: 'rail', pivotIs: 'the ground under the end of its axle', metres: [.5, .45, 1.16] } }); L.info.anchors = { hub: L.at(0, 0, 1) }; return L; }
/* the gate across the west road. The road runs east and west, so the gate stands north and south and is seen from its end */
function forest_gate() { const m = S.mesh(), D = 9, mid = 4.6, W = (s) => ['white', s], wear = (k) => (q) => vn(q.y / 1.3 + k, q.z * 2, 11 + k) < .27 ? -1 : 0;
  /* two posts, tarred at the foot, with a cap that sheds the rain */
  for (const y of [.22, D - .22]) { m.box([0, y, 0], [.38, .38, 1.62], W(4), { tex: (q) => q.z < .45 ? ['tarred', 3] : 0 }); m.box([0, y, 1.62], [.5, .5, .16], W(5), { bevel: .06 }); }
  /* the bars: the lowest on the east side of the uprights, the next on the west side, the top one over their heads, so all three can be seen from above */
  for (const [x, z] of [[.24, .4], [-.24, .74]]) m.box([x, D / 2, z], [.1, D - .86, .16], W(4), { tex: wear(3) });
  for (const y of [.85, 2.35, D - 2.35, D - .85]) m.box([0, y, .3], [.58, .14, .84], W(3), {});
  m.box([0, D / 2, 1.14], [.2, D - .8, .14], W(5), { tex: (q) => q.y < .95 || q.y > D - .8 ? ['steel', 3] : wear(1)(q) });
  /* the red board: two boards leant together over the top bar, so that it is seen from both ways of the road. A white band, and a hook for the lamp */
  const band = (q) => Math.abs(q.y - mid) < .2 ? ['white', 5] : Math.abs(q.n[1]) > .8 ? -1 : 0; m.prism([[-.44, 1.2], [.44, 1.2], [.44, 1.26], [.05, 1.58], [-.05, 1.58], [-.44, 1.26]], mid - .72, mid + .72, ['red', 4], { tex: band, bare: true });
  m.tube([[0, mid + .36, 1.58], [0, mid + .36, 1.98], [.19, mid + .36, 1.98], [.19, mid + .36, 1.8]], .032, ['steel', 2]);
  const L = S.draw('forest_gate', m, { pad: 6, snow: true, floor: true, info: { group: 'road', pivotIs: 'the south side of its south post', metres: [.88, 9, 2] } }); L.info.anchors = { hook: L.at(.19, mid + .36, 1.8) }; return L; }
/* the board beside the line. The words face the camera, as the news board's do */
function line_board() { const m = S.mesh(), w = 2.28, z = 1.3, h = 1.14; m.box([0, .12, 0], [.15, .15, z + h + .06], ['white', 3], { tex: (q) => q.z < .4 ? ['tarred', 3] : 0 }); m.box([0, .02, z], [w, .07, h], ['cream', 3], { top: ['cream', 5] });
  const L = S.draw('line_board', m, { pad: 5, snow: true, floor: true, info: { group: 'rail', pivotIs: 'the foot of its post', metres: [w, .2, z + h] } }), a = L.at(-w / 2, -.015, z + h), W = Math.round(w * 32), H = Math.round(h * 24.51); L.front(-.015); B.word(L, a[0], a[1], W, H, '', { face: ['cream', 5], edge: ['green', 2] });
  for (const [i, t, lw] of [[0, 'KEEP OFF', 6], [1, 'THE LINE', 7]]) B.word(L, a[0], a[1] + 4 + i * 11, W, 9, t, { board: false, ink: ['oxide', 1], lw, lh: 8, t: 2, gap: 2 }); return L; }
/* an apple box turned over: whoever wants to sit, sits. The pivot is the middle of its front edge */
function sitting_crate() { const m = S.mesh(), w = .56, d = .4, h = .42; m.box([0, d / 2, 0], [w, d, h], ['deal', 3], { top: ['deal', 3], tex: (q) => { if (q.n[2] > .7) { const v = q.y / d * 3 % 1; return v < .14 ? ['deal', 1, 1] : q.y > d * 2 / 3 ? 0 : q.y > d / 3 ? -1 : 0; } const u = Math.abs(q.x); return u > w / 2 - .075 ? 1 : (q.z + .02) % .15 < .045 ? ['tarred', 2, 1] : q.z > .28 ? 0 : q.z > .13 ? -1 : 0; } });
  return S.draw('sitting_crate', m, { pad: 4, snow: true, floor: true, info: { group: 'goods', pivotIs: 'the middle of its front edge', metres: [w, d, h] } }); }
const list = [{ name: 'winding_post', draw: winding_post }, { name: 'forest_gate', draw: forest_gate }, { name: 'line_board', draw: line_board }, { name: 'sitting_crate', draw: sitting_crate }];
module.exports = { list };

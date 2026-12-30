'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), { bars } = require('./_open.cjs')
const B = { cx: 240, cy: 76, deg: 18, look: .45, w: 9, gw: 19, grip: [156, 216], pts: [[0, 0, 0], [26, 0, 2], [50, -2, 34], [96, -8, 38], [222, -56, 26]], cable: [[92, 26, 30], [36, 34, -8]] }
module.exports = {
  name: 'trike_200', title: 'Trike', kind: 'pod', w: 480, cuts: [['frame', 100, 280]], vehicles: ['Trike200'],
  body(c) {
    // the fat front tyre ahead, seen between the fork legs
    c.form(P.rrect(196, 0, 88, 46, 12), 'rubber', 1, { t: [[2, 2]], l: 2, r: 2 })
    for (const y of [8, 22, 36]) for (const x of [202, 226, 250]) c.form(P.poly([[x + 2, y], [x + 20, y], [x + 18, y + 8], [x, y + 8]]), 'rubber', 3, { t: [[1, 1]], b: 1 })
    H.tube(c, [[214, 30], [206, 132]], 13, 'galv', -1); H.tube(c, [[266, 30], [274, 132]], 13, 'galv', -1)
    // the back of the headlamp, a plain round shell
    c.form(P.ell(240, 40, 35, 33), 'iron', 2, { t: [[3, 2], [8, 1]], l: 2, r: 3 })
    // the clamp
    c.form(P.rrect(196, 74, 88, 16, 6), 'galv', 2, { t: [[2, 2]] })
    c.form(P.rrect(200, 84, 80, 22, 8), 'iron', 2, { t: [[2, 2]] })
  },
  paint: { part: 'tank', at: [182, 104], size: [116, 40], draw(c, m) {
    c.form(P.poly([[186, 144], [190, 124], [206, 110], [224, 106], [256, 106], [274, 110], [290, 124], [294, 144]]), m, 3, { t: [[3, 2], [8, 1]], l: 2, r: 3 })
    c.form(P.ell(240, 126, 13, 9), 'iron', 3, { t: [[2, 2]] }); c.form(P.ell(240, 124, 6, 4), 'iron', 4)
  } },
  speed: { rect: [216, 16, 48, 48], house(c) { c.fill(P.ell(240, 40, 23, 23), c.m('iron', 1)) }, blankR: 23, g: { cx: 240, cy: 40, r: 19, bw: 3, major: 4, minor: 1, tail: 3, hub: 2, len: 14 } },
  lamps: [{ id: 'brake', at: [205, 87], shape: 'round' }, { id: 'headlamps', at: [230, 87], shape: 'round' }, { id: 'reverse', at: [255, 87], shape: 'round' }],
  wheel: { lock: 30, split: 240, draw: (c, s) => bars(c, B, s) },
  touch: { left: [6, 30, 150, 70], right: [324, 30, 150, 70], lamp: [218, 60, 44, 44] },
  wet: [[204, 24], [270, 34], [214, 118], [262, 116], [234, 0], [206, 80]], scars: [[200, 120, 18]],
  cab: { top: 'bars', w: 24 }
}

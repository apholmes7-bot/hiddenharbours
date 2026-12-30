'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), { bars } = require('./_open.cjs')
const B = { cx: 200, cy: 98, deg: 15, look: .4, w: 10, gw: 19, grip: [132, 186], pts: [[0, 0, 0], [18, 0, 0], [56, -4, 40], [88, -8, 46], [186, -34, 38]], cable: [[84, 30, 20], [26, 40, -10]], brace: { x: 47, z: 28, pad: 32, w: 16 }, guards: 'trim' }
module.exports = {
  name: 'enduro_250', title: 'Enduro', kind: 'pod', w: 400, cuts: [['frame', 100, 200]], vehicles: ['Enduro250'],
  body(c) {
    // the high front mudguard running out ahead, then the back of the lamp shroud, tall and narrow
    c.form(P.poly([[186, 0], [214, 0], [220, 30], [180, 30]]), 'plastic', 2, { t: [[2, 2]] })
    c.form(P.poly([[156, 66], [164, 14], [172, 4], [228, 4], [236, 14], [244, 66]]), 'plastic', 1, { t: [[2, 3], [4, 2]], l: 3, r: 2 })
    // fork tops and the clamp
    c.form(P.poly([[146, 80], [160, 72], [240, 72], [254, 80], [250, 100], [150, 100]]), 'galv', 1, { t: [[2, 2], [4, 1]] })
    for (const x of [164, 236]) { H.bezel(c, x, 86, 10, 5, 'chr'); c.disc(x, 86, 5, c.m('chr', 1)) }
    c.form(P.ell(200, 88, 9, 7), 'galv', 3)
    H.tube(c, [[152, 98], [148, 144]], 15, 'galv', -1); H.tube(c, [[248, 98], [252, 144]], 15, 'galv', -1)
  },
  paint: { part: 'tank', at: [156, 100], size: [88, 44], draw(c, m) {
    c.form(P.poly([[160, 144], [168, 116], [186, 104], [214, 104], [232, 116], [240, 144]]), m, 3, { t: [[2, 2], [6, 1]], l: 2, r: 3 })
    c.form(P.ell(200, 122, 10, 7), 'rubber', 2, { t: [[2, 2]] }); H.tube(c, [[200, 122], [186, 106]], 4, 'rubber', 0)
    c.form(P.poly([[182, 144], [186, 134], [214, 134], [218, 144]]), 'cloth', 1, { t: [[2, 2]] })
  } },
  speed: { rect: [170, 5, 60, 39], house(c) { c.form(P.rrect(170, 5, 60, 39, 6), 'rubber', 2, { t: [[2, 2]] }) }, g: { kind: 'fan', win: [174, 9, 52, 31], bez: null, cx: 200, cy: 38, r: 28, a0: -54, a1: 54, major: 4, minor: 2, len: 23, tail: 0, hub: 2 } },
  lamps: [{ id: 'brake', at: [177, 45], shape: 'square' }, { id: 'headlamps', at: [202, 45], shape: 'square' }], lampPanel: { rect: [173, 44, 54, 19], r: 3, mat: 'rubber', i: 1 },
  wheel: { lock: 32, draw: (c, s) => bars(c, B, s) },
  touch: { left: [2, 14, 130, 80], right: [268, 14, 130, 80], lamp: [178, 34, 44, 44] },
  wet: [[162, 30], [226, 14], [172, 122], [222, 118], [148, 92], [196, 2]], scars: [[186, 136, 18]],
  cab: { top: 'bars', w: 24 }
}

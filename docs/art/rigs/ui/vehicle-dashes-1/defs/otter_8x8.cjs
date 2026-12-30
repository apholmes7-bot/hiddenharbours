'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), O = require('./_open.cjs')
const B = { cx: 256, cy: 92, deg: 22, look: .5, w: 12, gw: 21, grip: [82, 134], pts: [[0, 0, 0], [40, 0, 0], [138, 0, 0]], levers: false }
const rim = P.prof([[0, 78], [70, 48], [180, 38], [332, 38], [442, 48], [512, 78]]), well = x => rim(x) + 30
const dial = x => ({ rect: [x, 14, 54, 54], house(c) { c.form(P.rrect(x, 14, 54, 54, 8), 'rubber', 2, { t: [[1, 1]] }) }, g: { cx: x + 27, cy: 41, r: 21, bw: 3, major: 4, minor: 2, len: 16, tail: 3, hub: 2 } })
module.exports = {
  name: 'otter_8x8', title: 'Eight-wheeler', kind: 'pod', w: 512, cuts: [['tub', 0, 512]], vehicles: ['Otter8x8'], goes: 'both track needles',
  body(c) {
    c.fill(P.under(well, 14, 498), c.m('plastic', 0)); c.form(P.under(x => well(x) + 26, 14, 498), 'plastic', 1, { t: [[2, 1]], b: 0 })
    for (const x of [96, 392]) c.form(P.rrect(x, 128, 26, 20, 4), 'plastic', 2)
    H.tube(c, [[256, 80], [256, 144]], 20, 'iron', 0); c.form(P.ell(256, 96, 20, 12), 'iron', 2, { t: [[2, 2]] })
  },
  paint: { part: 'tub', at: [0, 34], size: [512, 110], draw(c, m) {
    c.form(P.diff(P.under(rim, 0, 512), P.under(well, 14, 498)), m, 3, { t: [[3, 2], [9, 1]], l: 2, r: 3, b: 3 })
    // the console stands on the tub's wall
    c.form(P.poly([[166, 80], [172, 34], [340, 34], [346, 80]]), 'plastic', 2, { t: [[2, 2]], l: 2, r: 2 })
  } },
  speedValue: 'track.left', speed: dial(178), slots: [{ name: 'track_right', status: 'live', value: 'track.right', ...dial(280) }],
  lamps: [{ id: 'water', at: [235, 22] }, { id: 'brake', at: [257, 22] }, { id: 'headlamps', at: [235, 42] }, { id: 'reverse', at: [257, 42] }].map(l => ({ ...l, shape: 'square' })), lampPanel: { rect: [232, 14, 48, 54], r: 4, mat: 'plastic', i: 3 },
  wheel: { name: 'stick', lock: 22, draw: (c, s) => O.bars(c, B, s) },
  touch: { left: [110, 60, 72, 44], right: [330, 60, 72, 44], lamp: [234, 22, 44, 44] },
  says: 'The water lamp lights when she swims. The two needles part as she turns: that is how she steers.',
  wet: [[40, 70], [120, 48], [420, 52], [470, 74], [176, 40], [330, 60], [80, 58], [380, 46]], scars: [[60, 126, 36]], cab: {}
}

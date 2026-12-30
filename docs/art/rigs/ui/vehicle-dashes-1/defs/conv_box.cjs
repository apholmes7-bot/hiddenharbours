'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), C = require('./_cab.cjs')
const cx = 330, cy = 132, W = { R: 112, t: 12, k: .84, spokes: [68, 180, 292], sw: 15, taper: .9, hub: 24, hk: .8, cap: 'plastic', marks: [0], sm: 'iron' }
const L = ['brake', 'headlamps', 'reverse', 'hood', 'doors', 'rollup', 'gate']
module.exports = {
  name: 'conv_box', title: 'Long-nose box truck', kind: 'band', w: 1216, phoneX: 20, cuts: [['door', 0, 164], ['driver', 164, 330], ['centre', 494, 340], ['passenger', 834, 382]], vehicles: ['ConvBox'],
  tile(c) { c.form(P.under(28, 0, 64), 'plastic', 2, { t: [[2, 2]], b: 0, l: 0, r: 0 }) },
  body(c) {
    C.door(c, 164, 28, 'plastic', 2, { panel: 'plastic', pi: 1 }); C.crank(c, 106, 92, 300); c.form(P.under(28, 1062, 1216), 'plastic', 2, { t: [[2, 2]], b: 0, r: 0, l: 3 })
    // wide and plain: one flat slab, five vents in a row
    c.form(P.under(P.prof([[164, 34], [1062, 34]], false), 164, 1062), 'cream', 0, { t: [[2, 2], [8, 1]], b: 0 }); c.rect(164, 112, 898, 32, c.m('plastic', 1)); c.rect(164, 112, 898, 2, c.m('plastic', 0))
    for (const x of [182, 448, 594, 740, 886]) H.vent(c, x, 48, x === 182 ? 54 : 120, 26, { n: 4, r: 1 })
    H.vent(c, 1016, 48, 34, 26, { n: 4, r: 1 }); C.glovebox(c, 768, 82, 270, 28, 'cream', 1, { r: 1 }); H.slider(c, 676, 94, 80, .5)
    C.column(c, cx, 104, 54, 'plastic', 2); C.stalk(c, cx - 24, 112, 74, 292)
  },
  paint: C.sill(164, 12, 40, { cut: 16, drop: 14 }),
  speed: { rect: [294, 46, 72, 58], house(c) { c.form(P.rrect(294, 46, 72, 58, 4), 'plastic', 2, { t: [[1, 1]] }) }, blankRad: 2, g: { cx: 330, cy: 75, r: 24, bw: 3, bez: 'plastic', major: 5, minor: 2 } },
  lamps: L.map((id, i) => ({ id, at: [453 + i * 24, 84] })), lampPanel: { rect: [447, 80, 178, 25], r: 2, mat: 'plastic', i: 1 },
  parts: [C.lampToggle(652, 90)],
  wheel: { lock: 32, draw: (c, s) => H.wheel(c, W, -32 * s, cx, cy) },
  touch: { left: [212, 42, 80, 62], right: [368, 42, 78, 62], horn: [308, 60, 44, 44], lamp: [630, 60, 44, 44], out: [62, 58, 84, 44] },
  scars: [[900, 38, 60]], cab: {}
}

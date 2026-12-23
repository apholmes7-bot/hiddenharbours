'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), C = require('./_cab.cjs')
const cx = 290, cy = 98, W = { R: 138, t: 13, k: .27, spokes: [0, 120, 240], sw: 17, taper: .8, hub: 27, hk: .5, marks: [60] }
const L = ['brake', 'headlamps', 'reverse', 'tilt', 'doors', 'rollup', 'gate']
module.exports = {
  name: 'cabover_box', title: 'Cabover box truck', kind: 'band', w: 1088, phoneX: 0, cuts: [['door', 0, 132], ['driver', 132, 340], ['centre', 472, 340], ['passenger', 812, 276]], vehicles: ['CaboverBox'],
  tile(c) { c.form(P.under(48, 0, 64), 'cloth', 1, { t: [[2, 2]], b: 0, l: 0, r: 0 }) },
  body(c) {
    c.form(P.under(48, 0, 132), 'cloth', 1, { t: [[2, 2]], b: 0, l: 0, r: 3 }); C.crank(c, 40, 88, 60); c.form(P.under(48, 966, 1088), 'cloth', 1, { t: [[2, 2]], b: 0, r: 0, l: 3 })
    // a shallow, near upright face; the floor falls away dark beneath it
    c.form(P.box(132, 40, 834, 58), 'plastic', 3, { t: [[2, 2], [5, 1]], b: 3 }); c.rect(132, 98, 834, 46, c.m('rubber', 0)); c.rect(132, 98, 834, 4, c.m('rubber', 1))
    c.form(P.poly([[236, 60], [244, 20], [258, 6], [322, 6], [336, 20], [344, 60]]), 'plastic', 2, { t: [[2, 2], [5, 1]], l: 2, r: 3 })
    H.vent(c, 146, 50, 60, 18, { n: 3 }); H.vent(c, 880, 50, 70, 18, { n: 3 }); C.glovebox(c, 800, 74, 150, 20, 'plastic', 4, { r: 2 }); H.button(c, 676, 52, 40, 12); H.button(c, 722, 52, 40, 12); H.slider(c, 680, 80, 90, .6)
    // the steep column, and the quilted cover over the engine between the seats
    c.form(P.poly([[270, 104], [310, 104], [322, 144], [258, 144]]), 'iron', 2, { b: 0 })
    c.form(P.under(P.prof([[476, 144], [500, 104], [540, 88], [760, 88], [800, 104], [826, 144]]), 476, 826), 'cloth', 3, { t: [[3, 2], [9, 1]], b: 0, bands: [[32, -1]] })
    for (const x of [566, 650, 734]) { c.rect(x, 96, 2, 48, c.m('cloth', 1)); c.rect(x + 2, 96, 1, 48, c.m('cloth', 4)) }
  },
  paint: C.sill(132, 34, 34, { cut: 2, drop: 8 }),
  speed: { rect: [262, 8, 56, 46], house(c) { c.form(P.rrect(262, 8, 56, 46, 16), 'rubber', 1, { t: [[1, 1]] }) }, blankRad: 14, g: { cx: 290, cy: 31, r: 19, bw: 3, major: 5, minor: 1, len: 14, tail: 3, hub: 2 } },
  lamps: L.map((id, i) => ({ id, at: [440 + i * 24, 50], shape: 'square' })), lampPanel: { rect: [435, 46, 174, 25], r: 3, mat: 'rubber', i: 1 },
  parts: [C.lampRocker(626, 47)],
  wheel: { lock: 160, frames: 25, draw: (c, s) => H.wheel(c, W, -160 * s, cx, cy) },
  touch: { left: [146, 60, 100, 44], right: [334, 60, 96, 44], horn: [268, 60, 44, 44], lamp: [617, 40, 44, 44], out: [14, 58, 80, 44] },
  says: 'The tilted-cab lamp is hers alone.', scars: [[840, 44, 40]], cab: {}
}

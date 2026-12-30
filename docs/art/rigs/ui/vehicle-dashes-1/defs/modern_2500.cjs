'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), C = require('./_cab.cjs')
const cx = 356, cy = 130, W = { R: 104, t: 13, spokes: [70, 125, 235, 290], sw: 15, taper: .8, hub: 0, pad: [60, 60, 6], marks: [0], sm: 'cloth' }
const top = P.prof([[176, 26], [262, 26], [263, 5], [449, 5], [450, 26], [523, 26], [524, 9], [735, 9], [736, 26], [1104, 26]], false)
module.exports = {
  name: 'modern_2500', title: 'Modern pickup, 2500', kind: 'band', w: 1280, phoneX: 40, cuts: [['door', 0, 176], ['driver', 176, 330], ['centre', 506, 300], ['passenger', 806, 474]], vehicles: ['Modern2500'],
  tile(c) { c.form(P.under(36, 0, 64), 'plastic', 3, { t: [[2, 2], [6, 1]], b: 0, l: 0, r: 0 }) },
  body(c) {
    C.door(c, 176, 36, 'plastic', 3, { panel: 'cloth' }); C.pull(c, 56, 88, 94)
    c.form(P.under(36, 1104, 1280), 'plastic', 3, { t: [[2, 2], [6, 1]], b: 0, r: 0, l: 2 })
    C.dash(c, top, 176, 1104, 'plastic', 3, { l: 2, r: 2, bands: [[26, -1], [70, -2]] })
    // the two square hoods
    for (const [x, w, y] of [[263, 187, 5], [524, 212, 9]]) { c.form(P.box(x, y, w, x > 500 ? 100 : 86), 'plastic', 3, { t: [[2, 2], [8, 1]], l: 3, r: 3, b: 2 }); c.rect(x + 9, y + 12, w - 18, x > 500 ? 84 : 72, c.m('plastic', 0)) }
    // a stack of plain square things, wide vents over and under
    H.vent(c, 192, 42, 56, 40, { r: 1, n: 5 }); H.vent(c, 966, 42, 116, 28, { r: 1, n: 4 })
    c.form(P.rrect(536, 112, 188, 32, 2), 'cloth', 2); for (const x of [546, 592, 638, 684]) H.button(c, x, 116, 34, 14, { r: 1, i: 3 });
    c.form(P.rrect(764, 42, 184, 28, 1), 'cloth', 3); C.glovebox(c, 764, 80, 318, 58, 'plastic', 3, { r: 2 })
  },
  paint: C.sill(176, 20, 38, { cut: 2, drop: 6 }),
  speed: { rect: [320, 20, 72, 66], house(c) { c.form(P.rrect(320, 20, 72, 66, 3), 'cloth', 1, { t: [[1, 1]] }) }, blankRad: 2, g: { cx: 356, cy: 53, r: 27, bw: 3, bez: 'galv', major: 6, minor: 2 } },
  slots: [{ name: 'clock', rect: [534, 24, 56, 62], status: 'live', value: 'hour', blankRad: 2, house(c) { c.form(P.rrect(534, 24, 56, 62, 2), 'cloth', 1, { t: [[1, 1]] }) }, g: { cx: 562, cy: 55, r: 21, bw: 3, bez: 'galv', a0: 0, a1: 360, major: 12, minor: 1 } }],
  lamps: [{ id: 'brake', at: [536, 87] }, { id: 'headlamps', at: [559, 87] }, { id: 'reverse', at: [582, 87] }].map(l => ({ ...l, shape: 'square' })),
  screen: C.screen(600, 24, 126, 62, { r: 2, len: 40, wid: 19, bed: 22 }),
  parts: [C.lampRocker(470, 62)],
  wheel: { lock: 40, draw: (c, s) => H.wheel(c, W, -40 * s, cx, cy) },
  touch: { left: [252, 34, 66, 70], right: [394, 34, 60, 70], horn: [334, 60, 44, 44], lamp: [462, 52, 44, 44], out: [56, 58, 96, 44] },
  scars: [[800, 34, 66]], cab: {}
}

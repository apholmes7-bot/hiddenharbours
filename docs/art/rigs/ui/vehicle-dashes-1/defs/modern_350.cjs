'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), C = require('./_cab.cjs')
const cx = 322, cy = 126, W = { R: 98, t: 15, spokes: [86, 180, 274], sw: 24, taper: .8, hub: 0, pad: [74, 50, 16], marks: [0], base: 0 }
const top = P.prof([[150, 44], [180, 34], [214, 14], [430, 14], [452, 34], [1110, 34], [1140, 44]], false)
module.exports = {
  name: 'modern_350', title: 'Modern pickup, 350', kind: 'band', w: 1280, phoneX: 6, cuts: [['door', 0, 150], ['driver', 150, 360], ['centre', 510, 330], ['passenger', 840, 440]], vehicles: ['Modern350'],
  tile(c) { c.form(P.under(44, 0, 64), 'cloth', 2, { t: [[2, 2], [6, 1]], b: 0, l: 0, r: 0, bands: [[34, -1]] }) },
  body(c) {
    C.door(c, 150, 44, 'cloth', 2, { panel: 'plastic' }); C.pull(c, 26, 92, 92)
    C.dash(c, top, 150, 1140, 'plastic', 2, { l: 3 })
    c.form(P.under(44, 1140, 1280), 'cloth', 2, { t: [[2, 2], [6, 1]], b: 0, r: 0, l: 2, bands: [[34, -1]] })
    // one blunt block for the instruments, one for the stack
    c.form(P.rrect(214, 14, 216, 144, 12), 'rubber', 2, { t: [[3, 2], [7, 1]], l: 2, r: 3 })
    c.form(P.rrect(502, 40, 300, 124, 10), 'rubber', 2, { t: [[2, 2]], l: 2, r: 3 })
    H.vent(c, 514, 50, 30, 60, { up: true, n: 5 }); H.vent(c, 760, 50, 30, 60, { up: true, n: 5 })
    for (const x of [560, 598, 636, 674, 712]) H.button(c, x, 110, 34, 12, { mat: 'plastic', i: 3 })
    // the bar across the passenger's side, and her glovebox
    H.vent(c, 1060, 50, 60, 30, { n: 4 }); c.form(P.rrect(822, 52, 220, 24, 5), 'galv', 1, { t: [[2, 1]] }); C.glovebox(c, 822, 88, 298, 48, 'plastic', 2)
  },
  paint: C.sill(150, 28, 40, { cut: 6, drop: 26 }),
  speed: { rect: [274, 24, 96, 56], house(c) { c.form(P.rrect(274, 24, 96, 56, 10), 'rubber', 1, { t: [[1, 1]] }) }, g: { kind: 'fan', win: [280, 28, 84, 48], bez: null, face: 'slate', cx: 322, cy: 74, r: 45, a0: -62, a1: 62, major: 6, minor: 2, len: 38, tail: 0, hub: 4 } },
  lamps: [{ id: 'brake', at: [448, 48] }, { id: 'headlamps', at: [448, 67] }, { id: 'reverse', at: [448, 86] }], lampPanel: { rect: [443, 44, 31, 62], r: 5, mat: 'rubber', i: 2 },
  screen: C.screen(556, 44, 192, 60, { r: 6, len: 38, wid: 18, bed: 22 }),
  parts: [C.lampRocker(168, 74)],
  wheel: { lock: 42, draw: (c, s) => H.wheel(c, W, -42 * s, cx, cy) },
  touch: { left: [218, 30, 54, 74], right: [372, 30, 54, 74], horn: [300, 60, 44, 44], lamp: [160, 60, 44, 44], out: [24, 58, 96, 44] },
  scars: [[840, 60, 72]], cab: {}
}

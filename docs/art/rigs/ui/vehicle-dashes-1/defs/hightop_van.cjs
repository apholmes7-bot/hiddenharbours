'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), C = require('./_cab.cjs')
const cx = 286, cy = 112, W = { R: 122, t: 12, k: .42, spokes: [60, 180, 300], sw: 16, taper: .8, hub: 26, hk: .6, marks: [0], ribs: 15 }
const top = P.prof([[148, 40], [160, 18], [1010, 18], [1022, 40]], false), L = ['brake', 'headlamps', 'reverse', 'hood', 'doors', 'slide', 'barn']
module.exports = {
  name: 'hightop_van', title: 'High-top van', kind: 'band', w: 1152, phoneX: 6, cuts: [['door', 0, 148], ['driver', 148, 330], ['centre', 478, 330], ['passenger', 808, 344]], vehicles: ['HightopVan'],
  tile(c) { c.form(P.under(40, 0, 64), 'rubber', 2, { t: [[2, 2], [5, 1]], b: 0, l: 0, r: 0 }) },
  body(c) {
    C.door(c, 148, 40, 'rubber', 2); C.pull(c, 28, 92, 92, 'rubber'); c.form(P.under(40, 1022, 1152), 'rubber', 2, { t: [[2, 2], [5, 1]], b: 0, r: 0, l: 2 })
    // two paper trays stand on top, full of the day's slips
    for (const [x, w] of [[520, 118], [672, 118]]) { H.paper(c, x + 12, 1, w - 34, 26, { lean: 3 }); H.paper(c, x + 28, 5, w - 40, 22, { lean: -2 }); c.cls('tray'); c.form(P.poly([[x, 10], [x + 8, 10], [x + 8, 16], [x + w - 8, 16], [x + w - 8, 10], [x + w, 10], [x + w, 30], [x, 30]]), 'rubber', 3, { t: [[1, 1]] }); c.cls('body') }
    // a short, high, plain face, stepped back under the dials
    C.dash(c, top, 148, 1022, 'cloth', 2, { l: 3, r: 3, bands: [[50, -1]] })
    c.form(P.poly([[226, 66], [232, 18], [470, 18], [476, 66]]), 'rubber', 2, { t: [[2, 2]], b: 2, l: 2, r: 2 })
    H.vent(c, 176, 30, 34, 28, { n: 4 }); H.vent(c, 820, 34, 60, 26, { n: 4 }); H.vent(c, 940, 34, 60, 26, { n: 4 })
    // the stack stands forward, its lever sprouting from it
    c.form(P.rrect(500, 38, 290, 106, 6), 'rubber', 2, { t: [[2, 2]], l: 3, r: 3 }); for (const x of [568, 622, 676]) H.knob(c, x, 64, 13); H.tray(c, 700, 50, 74, 30)
    H.tube(c, [[650, 128], [664, 96]], 9, 'iron', 0); H.knob(c, 666, 92, 12); c.form(P.ell(648, 134, 26, 12), 'iron', 2)
    H.tray(c, 830, 76, 170, 40, { r: 3 }); H.paper(c, 850, 84, 70, 30)
  },
  paint: C.sill(148, 26, 42, { cut: 4, drop: 12 }),
  speed: { rect: [246, 20, 96, 42], house(c) { c.form(P.rrect(246, 20, 96, 42, 5), 'rubber', 1, { t: [[1, 1]] }) }, blankRad: 3, g: { kind: 'fan', win: [250, 24, 88, 34], bez: null, face: 'white', cx: 294, cy: 70, r: 46, a0: -58, a1: 58, major: 6, minor: 2, len: 38, tail: -16, noHub: true } },
  lamps: L.map((id, i) => ({ id, at: i < 4 ? [360 + i * 25, 22] : [372 + (i - 4) * 25, 42] })),
  parts: [C.lampRocker(518, 52)],
  wheel: { lock: 130, frames: 25, draw: (c, s) => H.wheel(c, W, -130 * s, cx, cy) },
  touch: { left: [160, 60, 94, 44], right: [318, 60, 94, 44], horn: [264, 60, 44, 44], lamp: [509, 42, 44, 44], out: [28, 58, 96, 44] },
  scars: [[850, 24, 60]], cab: {}
}

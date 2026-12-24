'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), C = require('./_cab.cjs')
const cx = 296, cy = 134, W = { R: 106, t: 17, spokes: [98, 262, 180], sw: 30, taper: .55, hub: 30, hk: .8, sm: 'galv', sb: 0, cap: 'iron', marks: [0] }
const top = P.prof([[142, 50], [196, 26], [260, 20], [350, 20], [430, 30], [1090, 34], [1136, 50]])
module.exports = {
  name: 'modern_3500', title: 'Modern pickup, 3500', kind: 'band', w: 1280, phoneX: 0, cuts: [['door', 0, 142], ['driver', 142, 330], ['centre', 472, 340], ['passenger', 812, 468]], vehicles: ['Modern3500'],
  tile(c) { c.form(P.under(50, 0, 64), 'cloth', 1, { t: [[2, 2], [8, 1]], b: 0, l: 0, r: 0 }); c.form(P.under(92, 0, 64), 'cream', 2, { t: [[2, 1]], b: 0, l: 0, r: 0 }) },
  body(c) {
    const low = P.prof([[142, 92], [430, 84], [1136, 84], [1280, 92]])
    C.door(c, 142, 50, 'cloth', 1); c.form(P.under(92, 0, 142), 'cream', 2, { t: [[2, 1]], b: 0, r: 3 }); C.pull(c, 22, 98, 88, 'shingle')
    // a heavy double roll over a pale lower half
    C.dash(c, top, 142, 1136, 'cloth', 1, { t: [[3, 2], [11, 1]], bands: [[26, 1], [30, -1]] })
    c.form(P.under(low, 142, 1136), 'cream', 2, { t: [[2, 2], [7, 1]], b: 0, bands: [[30, -1]] })
    c.form(P.under(50, 1136, 1280), 'cloth', 1, { t: [[2, 2], [8, 1]], b: 0, r: 0, l: 2 }); c.form(P.under(92, 1136, 1280), 'cream', 2, { t: [[2, 1]], b: 0, r: 0, l: 2 })
    // stack: the screen's stand, a row of round knobs, and two cup rings in a pale tray
    c.form(P.poly([[506, 144], [512, 52], [700, 52], [706, 144]]), 'rubber', 2, { t: [[2, 1]], l: 2, r: 3 })
    for (const x of [540, 606, 672]) { H.bezel(c, x, 96, 13, 10, 'galv'); H.knob(c, x, 96, 10) }
    H.tray(c, 724, 88, 118, 50, { r: 10, mat: 'shingle', i: 1 }); for (const x of [754, 812]) { c.cls('tray'); H.bezel(c, x, 112, 22, 17, 'galv'); c.disc(x, 112, 17, c.m('iron', 0)); c.cls('body') }
    for (const [x, y] of [[172, 66], [462, 62], [880, 62], [1090, 64]]) H.roundVent(c, x, y, 16, { ring: 'galv' })
    C.glovebox(c, 868, 94, 246, 44, 'cream', 2, { r: 8 })
  },
  paint: C.sill(142, 34, 40, { cut: 30, drop: 22 }),
  speed: { rect: [258, 28, 76, 66], house(c) { c.form(P.rrect(258, 28, 76, 66, 24), 'rubber', 1, { t: [[2, 1]] }) }, blankRad: 20, g: { cx: 296, cy: 62, r: 28, bw: 3, face: 'white', major: 6, minor: 2 } },
  lamps: [{ id: 'brake', at: [410, 40] }, { id: 'headlamps', at: [410, 59] }, { id: 'reverse', at: [410, 78] }].map(l => ({ ...l, shape: 'round' })), lampPanel: { rect: [406, 37, 29, 62], r: 12, mat: 'rubber', i: 2 },
  screen: C.screen(500, 4, 212, 70, { r: 8, len: 46, wid: 23, bed: 26 }),
  parts: [C.lampKnob(478, 92)],
  wheel: { lock: 38, draw: (c, s) => H.wheel(c, W, -38 * s, cx, cy) },
  touch: { left: [186, 34, 70, 70], right: [336, 34, 66, 70], horn: [274, 60, 44, 44], lamp: [454, 60, 44, 44], out: [18, 58, 96, 44] },
  scars: [[900, 44, 72]], cab: {}
}

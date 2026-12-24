'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), C = require('./_cab.cjs')
const cx = 330, cy = 128, W = { R: 100, t: 14, spokes: [90, 180, 270], sw: 17, taper: .9, hub: 0, pad: [46, 46, 12], marks: [0], holes: [.4, .68], sm: 'galv', sb: 1 }
const top = P.prof([[160, 30], [240, 30], [241, 18], [600, 18], [601, 30], [1110, 30]], false)
module.exports = {
  name: 'suv_4door', title: 'Tall family wagon', kind: 'band', w: 1280, phoneX: 24, cuts: [['door', 0, 160], ['driver', 160, 350], ['centre', 510, 320], ['passenger', 830, 450]], vehicles: ['Suv4Door'],
  tile(c) { c.form(P.under(30, 0, 64), 'plastic', 1, { t: [[2, 2], [5, 1]], b: 0, l: 0, r: 0 }) },
  body(c) {
    C.door(c, 160, 30, 'plastic', 1); H.tube(c, [[36, 74], [36, 112], [124, 112], [124, 74]], 10, 'cloth', 1, { cls: 'switch' })
    c.form(P.under(30, 1110, 1280), 'plastic', 1, { t: [[2, 2], [5, 1]], b: 0, r: 0, l: 2 }); H.tube(c, [[1150, 74], [1150, 112], [1240, 112], [1240, 74]], 10, 'cloth', 1, { cls: 'switch' })
    // an upright, square face: one long box holds dials and stack together
    C.dash(c, top, 160, 1110, 'plastic', 2, { l: 2, r: 2, bands: [] })
    c.form(P.rrect(248, 26, 346, 72, 3), 'rubber', 1, { t: [[1, 1]], b: 1 })
    H.vent(c, 174, 44, 44, 44, { r: 1, up: true, n: 4 }); H.vent(c, 616, 44, 54, 44, { r: 1, up: true, n: 5 }); H.vent(c, 1050, 44, 44, 44, { r: 1, up: true, n: 4 })
    // the stack's square keys stand in two rows
    for (let i = 0; i < 4; i++) H.button(c, 486 + i * 26, 70, 23, 20, { r: 2, mat: 'cloth', i: 2 })
    // grab bar on two posts, on the passenger's side
    c.form(P.rrect(700, 40, 330, 40, 4), 'plastic', 1, { t: [[1, 1]] }); for (const x of [722, 1000]) c.form(P.rrect(x, 46, 18, 30, 4), 'cloth', 2); H.tube(c, [[716, 58], [1024, 58]], 15, 'cloth', 1, { round: true, cls: 'switch' })
    C.glovebox(c, 700, 94, 330, 48, 'plastic', 3, { r: 2 }); c.form(P.box(470, 104, 190, 40), 'plastic', 1, { t: [[2, 2]], b: 0 }); H.knob(c, 512, 124, 12); H.knob(c, 566, 124, 12); H.knob(c, 620, 124, 12)
  },
  paint: C.sill(160, 14, 40, { cut: 1, drop: 3 }),
  speed: { rect: [296, 30, 68, 64], house(c) { c.form(P.rrect(296, 30, 68, 64, 4), 'plastic', 1, { t: [[1, 1]] }) }, blankRad: 2, g: { cx: 330, cy: 62, r: 27, bw: 3, bez: 'plastic', face: 'black', major: 5, minor: 2 } },
  slots: [{ name: 'clock', rect: [540, 28, 48, 40], status: 'live', value: 'hour', blankRad: 2, house(c) { c.form(P.rrect(540, 28, 48, 40, 3), 'plastic', 1, { t: [[1, 1]] }) }, g: { cx: 564, cy: 48, r: 16, bw: 2, bez: 'galv', a0: 0, a1: 360, major: 4, minor: 1 } }],
  lamps: [{ id: 'brake', at: [446, 30] }, { id: 'headlamps', at: [446, 49] }, { id: 'reverse', at: [446, 68] }].map(l => ({ ...l, shape: 'square' })),
  parts: [C.lampRocker(490, 32)],
  wheel: { lock: 46, draw: (c, s) => H.wheel(c, W, -46 * s, cx, cy) },
  touch: { left: [232, 34, 62, 70], right: [366, 34, 60, 70], horn: [308, 60, 44, 44], lamp: [482, 24, 44, 44], out: [32, 58, 96, 44] },
  scars: [[760, 34, 60]], cab: {}
}

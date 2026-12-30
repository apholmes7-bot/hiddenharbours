'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), C = require('./_cab.cjs')
const cx = 288, cy = 142, W = { R: 98, t: 11, spokes: [80, 280], sw: 22, taper: .5, hub: 26, hk: .8, marks: [0] }
const top = P.prof([[130, 74], [190, 62], [222, 40], [262, 32], [314, 32], [360, 42], [420, 60], [1140, 66], [1180, 74]])
module.exports = {
  name: 'sedan_4door', title: 'Family car', kind: 'band', w: 1280, phoneX: 0, cuts: [['door', 0, 130], ['driver', 130, 340], ['centre', 470, 320], ['passenger', 790, 490]], vehicles: ['Sedan4Door'],
  tile(c) { c.form(P.under(74, 0, 64), 'graph', 2, { t: [[2, 2], [6, 1]], b: 0, l: 0, r: 0 }) },
  body(c) {
    C.door(c, 130, 74, 'graph', 2); c.form(P.rrect(12, 104, 100, 60, 10), 'cloth', 3, { t: [[2, 1]], b: 0 }); C.pull(c, 20, 90, 84)
    c.form(P.under(74, 1180, 1280), 'graph', 2, { t: [[2, 2], [6, 1]], b: 0, r: 0, l: 2 })
    // long and low: one thin line of a dash
    C.dash(c, top, 130, 1180, 'graph', 2, { t: [[2, 2], [7, 1]], bands: [[42, -1]] })
    // the thin hood over the dials
    c.form(P.both(P.under(top, 200, 384), P.shape(200, 0, 384, 60, (x, y) => y < top(x) + 9)), 'graph', 3, { t: [[2, 2]], b: 2 })
    // one long slit from the wheel to the far door, its vents hidden in it
    c.cls('vent'); c.rr(404, 76, 736, 11, 5, c.m('graph', 0)); for (const x of [430, 640, 850, 1060]) { c.rect(x, 78, 56, 2, c.m('graph', 4)); c.rect(x, 82, 56, 2, c.m('graph', 3)); c.rect(x + 27, 77, 3, 9, c.m('graph', 4)) } c.cls('body')
    c.rect(404, 87, 736, 1, c.m('graph', 4))
    H.tray(c, 520, 112, 176, 32, { r: 8 }); for (const x of [540, 606, 672]) H.knob(c, x, 101, 7)
    C.glovebox(c, 780, 98, 330, 46, 'graph', 2, { r: 8 })
  },
  paint: C.sill(130, 58, 34, { cut: 40, drop: 18 }),
  speed: { rect: [248, 46, 80, 52], house(c) { c.form(P.rrect(248, 46, 80, 52, 16), 'rubber', 1, { t: [[1, 1]] }) }, blankRad: 13, g: { kind: 'fan', win: [252, 50, 72, 44], wr: 14, bez: null, cx: 288, cy: 86, r: 36, a0: -78, a1: 78, major: 7, minor: 2, len: 29, tail: 0, hub: 5 } },
  slots: [{ name: 'clock', rect: [430, 92, 1, 1] }].slice(1),
  lamps: [{ id: 'brake', at: [410, 88] }, { id: 'headlamps', at: [434, 88] }, { id: 'reverse', at: [458, 88] }].map(l => ({ ...l, at: [l.at[0], 87] })),
  parts: [C.lampRocker(160, 78)],
  wheel: { lock: 36, draw: (c, s) => H.wheel(c, W, -36 * s, cx, cy) },
  touch: { left: [200, 46, 46, 58], right: [330, 46, 60, 58], horn: [266, 60, 44, 44], lamp: [151, 60, 44, 44], out: [12, 60, 96, 44] },
  scars: [[720, 68, 60]], cab: {}
}

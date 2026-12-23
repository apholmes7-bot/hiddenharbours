'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), C = require('./_cab.cjs')
const cx = 276, cy = 116, W = { R: 116, t: 10, k: .56, spokes: [0, 90, 180, 270], sw: 9, taper: .9, sm: 'iron', hub: 20, hk: .6, marks: [45] }
const top = P.prof([[134, 48], [470, 48], [504, 28], [524, 8], [596, 8], [616, 28], [650, 48], [1150, 48]])
module.exports = {
  name: 'creek_panel', title: 'Low panel van', kind: 'band', w: 1240, phoneX: 0, steel: true, cuts: [['door', 0, 134], ['driver', 134, 340], ['centre', 474, 340], ['passenger', 814, 426]], vehicles: ['creek_panel', 'creek_panel_glazed'],
  tile(c) { c.form(P.under(56, 0, 64), 'iron', 2, { t: [[2, 2]], b: 0, l: 0, r: 0 }) },
  body(c) {
    c.form(P.under(56, 0, 134), 'iron', 2, { t: [[2, 2]], b: 0, l: 0, r: 3 }); C.crank(c, 88, 108, 300); c.form(P.under(56, 1150, 1240), 'iron', 2, { t: [[2, 2]], b: 0, l: 2, r: 0 })
    // pale steel, empty before the driver; the one dial stands in the middle for both seats
    c.form(P.under(top, 134, 1150, 84), 'galv', 0, { t: [[2, 2], [7, 1]], b: 2, l: 0, r: 0 })
    // the parcel shelf runs from door to door
    c.cls('tray'); c.rect(134, 84, 1016, 60, c.m('iron', 0)); c.rect(134, 84, 1016, 4, c.m('iron', 1)); c.form(P.box(134, 122, 1016, 10), 'galv', 0, { t: [[2, 2]], b: 2 }); c.rect(134, 132, 1016, 12, c.m('iron', 1))
    for (const [x, w, h, m] of [[440, 60, 26, 'shingle'], [506, 44, 20, 'cream'], [690, 76, 30, 'cream'], [774, 50, 22, 'shingle'], [960, 92, 28, 'shingle']]) { c.form(P.box(x, 122 - h, w, h), m, 2, { t: [[2, 1]], b: 1 }); c.rect(x + (w >> 1) - 2, 122 - h, 5, h, c.m('paper', 1)) }
    c.cls('body'); H.vent(c, 146, 58, 62, 16, { n: 2 }); H.vent(c, 1070, 58, 62, 16, { n: 2 }); H.knob(c, 720, 66, 8); H.knob(c, 750, 66, 8); H.knob(c, 780, 66, 8)
  },
  paint: C.sill(134, 40, 48, { cut: 18, drop: 14 }),
  speed: { rect: [520, 10, 80, 72], house(c) { c.fill(P.rrect(520, 10, 80, 72, 34), c.m('galv', 0)) }, blankR: 33, bmat: 'galv', g: { cx: 560, cy: 46, r: 30, bw: 5, face: 'cream', major: 5, minor: 4 } },
  lamps: ['brake', 'headlamps', 'reverse', 'load'].map((id, i) => ({ id, at: [404 + i * 25, 58] })), lampPanel: { rect: [399, 54, 106, 25], r: 10, mat: 'iron', i: 1 },
  parts: [C.lampKnob(646, 66)],
  wheel: { lock: 130, frames: 25, draw: (c, s) => H.wheel(c, W, -130 * s, cx, cy) },
  touch: { left: [160, 60, 90, 44], right: [302, 60, 90, 44], horn: [254, 60, 44, 44], lamp: [624, 44, 44, 44], out: [30, 60, 80, 44] },
  scars: [[900, 54, 80, 'galv']], cab: {}
}

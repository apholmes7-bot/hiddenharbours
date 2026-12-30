'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), C = require('./_cab.cjs')
const cx = 322, cy = 142, W = { R: 100, t: 12, spokes: [76, 128, 232, 284], sw: 9, taper: .9, sm: 'iron', hub: 23, cap: 'plastic', marks: [0] }
module.exports = {
  name: 'creek_highroof', title: 'High-roof work van', kind: 'band', w: 1240, phoneX: 14, steel: true, cuts: [['door', 0, 166], ['driver', 166, 330], ['centre', 496, 340], ['passenger', 836, 404]], vehicles: ['creek_highroof', 'creek_highroof_cold', 'creek_highroof_ladder'],
  tile(c) { c.form(P.under(34, 0, 64), 'iron', 2, { t: [[2, 2]], b: 0, l: 0, r: 0 }) },
  body(c) {
    c.form(P.under(34, 0, 166), 'iron', 2, { t: [[2, 2]], b: 0, l: 0, r: 3 }); C.pull(c, 40, 92, 92, 'iron'); c.form(P.under(34, 1090, 1240), 'iron', 2, { t: [[2, 2]], b: 0, l: 2, r: 0 })
    // the deep shelf over the dials: a board, its posts, and what is kept on it
    c.cls('tray'); c.rect(166, 6, 924, 30, c.m('iron', 0)); c.rect(166, 6, 924, 4, c.m('iron', 1))
    for (const [x, w, h, m] of [[196, 44, 18, 'cream'], [430, 60, 22, 'shingle'], [560, 40, 16, 'sage'], [820, 80, 20, 'shingle'], [960, 56, 24, 'cream']]) c.form(P.box(x, 34 - h, w, h), m, 2, { t: [[2, 1]], b: 1 })
    for (let i = 0; i < 4; i++) H.tube(c, [[640 + (i % 2) * 8, 30 - i * 5], [780 + (i % 2) * 8, 30 - i * 5]], 7, 'paper', -1)
    c.cls('body'); c.form(P.box(166, 0, 924, 7), 'iron', 3, { t: [[2, 2]], b: 1 }); for (const x of [166, 392, 618, 844, 1078]) c.form(P.box(x, 6, 12, 30), 'iron', 3, { t: [], b: 0, l: 2, r: 2 })
    // the tall face beneath
    c.form(P.box(166, 34, 924, 110), 'slate', 1, { t: [[3, 2], [8, 1]], b: 0, bands: [[72, -1]] })
    H.vent(c, 184, 52, 34, 40, { n: 5 }); H.vent(c, 1020, 52, 52, 40, { n: 5 }); C.glovebox(c, 780, 56, 220, 40, 'slate', 2, { r: 2 }); C.column(c, cx, 100, 48, 'iron', 2)
    for (const x of [706, 736]) H.knob(c, x, 74, 9); H.tray(c, 520, 108, 480, 24, { r: 2, mat: 'iron', i: 0 })
  },
  paint: C.sill(166, 18, 44, { cut: 8, drop: 22 }),
  speed: { rect: [286, 44, 72, 58], house(c) { c.form(P.rrect(286, 44, 72, 58, 28), 'iron', 2, { t: [[2, 1]] }) }, blankR: 26, g: { cx: 322, cy: 73, r: 23, bw: 4, face: 'black', major: 5, minor: 2 } },
  lamps: ['brake', 'headlamps', 'reverse', 'load'].map((id, i) => ({ id, at: [440 + (i % 2) * 25, 46 + (i >> 1) * 21], shape: 'round' })), lampPanel: { rect: [434, 41, 58, 48], r: 4, mat: 'iron', i: 2 },
  panels: [{ name: 'chiller', vehicles: ['creek_highroof_cold'], shape: 'square', panel: { rect: [506, 40, 116, 56], r: 4, mat: 'galv', i: 1 }, lamps: [{ id: 'chill', at: [513, 48] }], note: 'the chiller\'s own box: a lamp, a blank where its thermometer would go, a setting wheel',
    under(c) { c.form(P.rrect(540, 46, 48, 44, 3), 'iron', 3, { t: [[2, 1]] }); for (const [x, y] of [[543, 49], [582, 49], [543, 84], [582, 84]]) H.screw(c, x, y); H.knob(c, 604, 68, 10, 'rubber', { mark: true }); c.cls('vent'); for (let q = 0; q < 4; q++) c.rect(513, 70 + q * 5, 21, 2, c.m('iron', 1)); c.cls('body') } }],
  parts: [C.lampToggle(652, 72)],
  wheel: { lock: 36, draw: (c, s) => H.wheel(c, W, -36 * s, cx, cy) },
  touch: { left: [218, 44, 66, 60], right: [360, 44, 66, 60], horn: [300, 60, 44, 44], lamp: [630, 50, 44, 44], out: [40, 58, 92, 44] },
  behaviour: [['chiller, on the cold one', 'none yet', 'none yet', 'press its box', 'chiller lamp', 'cold on or off']],
  scars: [[860, 100, 80, 'slate']], cab: {}
}

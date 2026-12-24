'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), C = require('./_cab.cjs')
const cx = 296, cy = 120, W = { R: 114, t: 10, spokes: [60, 180, 300], sw: 10, taper: .9, sm: 'galv', sb: 1, hub: 22, cap: 'iron', marks: [0], k: .82, hk: .8 }
const top = P.prof([[150, 52], [412, 52], [414, 10], [914, 10], [916, 52], [1190, 52]], false)
module.exports = {
  name: 'wharf_service', title: 'Wharf service pickup', kind: 'band', w: 1280, phoneX: 0, steel: true, cuts: [['door', 0, 150], ['driver', 150, 340], ['centre', 490, 340], ['passenger', 830, 450]], vehicles: ['wharf_service', 'wharf_service_pipe'],
  tile(c) { c.form(P.under(40, 0, 64), 'iron', 3, { t: [[2, 2]], b: 0, l: 0, r: 0 }) },
  body(c) {
    c.form(P.under(40, 0, 150), 'iron', 3, { t: [[2, 2]], b: 0, l: 0, r: 3 }); C.crank(c, 60, 98, 60); c.form(P.under(40, 1190, 1280), 'iron', 3, { t: [[2, 2]], b: 0, l: 2, r: 0 })
    // the island pickup's pressed steel, one shelf lower
    c.form(P.box(150, 52, 1040, 56), 'shingle', 2, { t: [[2, 2], [7, 1]], b: 2 }); c.cls('tray'); c.rect(150, 108, 1040, 36, c.m('iron', 0)); c.form(P.box(150, 128, 1040, 8), 'iron', 3, { t: [[2, 2]], b: 2 }); c.cls('body')
    // the rail over it: nine switches, one for each cabinet, under a guard bar
    c.form(P.rrect(414, 10, 500, 50, 5), 'galv', 1, { t: [[2, 2]], l: 2, r: 3, b: 3 }); c.fill(P.rrect(546, 20, 356, 30, 3), c.m('iron', 1))
    for (let i = 0; i < 9; i++) { const x = 566 + i * 40; H.toggle(c, x, 40); c.rect(x + 14, 22, 2, 26, c.m('iron', 3)) }
    H.tube(c, [[540, 48], [540, 14], [908, 14], [908, 48]], 5, 'galv', 0)
    // tins and a rolled plan on the shelf
    c.cls('tray'); c.form(P.box(560, 110, 26, 18), 'red', 2, { t: [[2, 1]] }); c.form(P.box(590, 114, 30, 14), 'slate', 2, { t: [[2, 1]] }); H.tube(c, [[660, 122], [800, 122]], 11, 'paper', -1); c.cls('body'); C.glovebox(c, 950, 64, 200, 34, 'shingle', 3)
  },
  paint: C.sill(150, 24, 50, { cut: 18, drop: 14 }),
  speed: { rect: [258, 54, 76, 50], house(c) { c.form(P.rrect(258, 54, 76, 50, 3), 'iron', 2, { t: [[1, 1]] }) }, blankRad: 2, g: { cx: 296, cy: 79, r: 20, bw: 3, face: 'black', major: 5, minor: 1, len: 15, tail: 3 } },
  lamps: ['brake', 'headlamps', 'reverse', 'load'].map((id, i) => ({ id, at: [425 + (i % 2) * 25, i < 2 ? 17 : 36], shape: 'square' })),
  parts: [C.lampToggle(500, 36), { name: 'cabinet_switches', at: [560, 26], cell: [330, 28], frames: 2, drive: 'cabinet_switches', status: 'proposal', loose: 'the switches thrown; the game has no cabinets to open from the seat', draw(c, i) { for (let k = 0; k < 9; k++) { const x = 566 + k * 40; H.toggle(c, x, 40); if (i) c.rect(x - 2, 28, 4, 4, P.R.green[3]) } } }],
  wheel: { lock: 34, draw: (c, s) => H.wheel(c, W, -34 * s, cx, cy) },
  touch: { left: [186, 44, 70, 60], right: [336, 44, 64, 60], horn: [274, 60, 44, 44], lamp: [478, 14, 44, 44], out: [16, 58, 90, 44] },
  scars: [[700, 66, 90, 'shingle']], cab: {}
}

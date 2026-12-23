'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), C = require('./_cab.cjs'), S = C
const top = P.prof([[0, 30], [168, 30], [170, 42], [1180, 42], [1182, 30], [1280, 30]], false)
const W = { R: 102, t: 9, k: 1, spokes: [[90, 7], [270, -7]], sw: 9, taper: .8, sm: 'galv', sb: 2, hub: 25, cap: 'iron', marks: [0] }, cx = 330, cy = 128
module.exports = {
  name: 'banks_pickup', title: 'Island work pickup', kind: 'band', w: 1280, phoneX: 12, steel: true, scale: 12,
  cuts: [['door', 0, 170], ['driver', 170, 400], ['centre', 570, 330], ['passenger', 900, 380]],
  vehicles: ['banks_pickup', 'banks_pickup_crew_short', 'banks_pickup_deck', 'banks_pickup_extended_long', 'banks_pickup_extended_short', 'banks_pickup_plate', 'banks_pickup_regular_long', 'banks_pickup_regular_short', 'banks_pickup_topper'],
  tile(c) { c.form(P.under(30, 0, 64), 'iron', 3, { t: [[2, 2]], b: 0, l: 0, r: 0 }) },
  body(c) {
    // pressed steel: a flat face under a folded lip, and the open iron shelf below it
    c.form(P.under(top, 0, 170), 'iron', 3, { t: [[2, 2]], b: 0, l: 0, r: 3 })
    C.dash(c, top, 170, 1280, 'shingle', 2, { bot: 98, t: [[2, 2], [9, 1]], bands: [] })
    c.rect(170, 51, 1010, 1, c.m('shingle', 1))
    c.form(P.under(30, 1180, 1280), 'iron', 3, { t: [[2, 2]], b: 0, l: 2, r: 0 })
    // shelf: dark inside, its lip rolled
    c.cls('tray'); c.rect(170, 98, 1010, 46, c.m('iron', 0)); c.rect(170, 98, 1010, 3, c.m('iron', 1))
    c.form(P.rrect(170, 124, 1010, 9, 2), 'iron', 3, { t: [[2, 2]], b: 2 }); c.rect(170, 133, 1010, 11, c.m('iron', 1))
    for (const x of [566, 872, 1160]) c.form(P.box(x, 98, 8, 30), 'iron', 2, { t: [], b: 0 })
    // things on the shelf: gloves, a folded chart, a coil of line
    c.form(P.rrect(610, 108, 54, 16, 7), 'cream', 2, { t: [[2, 2]] }); c.form(P.rrect(640, 104, 40, 14, 6), 'cream', 3, { t: [[2, 1]] })
    H.paper(c, 720, 106, 84, 18); H.bezel(c, 960, 116, 17, 9, 'cream'); H.bezel(c, 960, 113, 15, 9, 'cream')
    c.cls('body')
    // the plain heater panel and a pull knob
    H.recess(c, 706, 60, 150, 28, 4, 'shingle', 1); H.slider(c, 718, 71, 58, .3); H.slider(c, 786, 71, 58, .7)
    H.knob(c, 882, 74, 8, 'rubber')
    C.glovebox(c, 930, 58, 210, 32, 'shingle', 3)
    C.crank(c, 92, 100, 300); C.column(c, cx, 96, 44, 'iron', 2)
    for (const x of [186, 1160]) H.screw(c, x, 84)
  },
  paint: { part: 'door top', at: [0, 12], size: [172, 58], draw(c, m) { c.form(P.poly([[0, 14], [150, 14], [168, 28], [168, 66], [0, 66]]), m, 3, { t: [[3, 2], [9, 1]], l: 0, r: 4, b: 3 }); c.rect(0, 40, 164, 1, c.m(m, 1)) } },
  speed: { rect: [282, 28, 96, 70], house(c) { c.form(P.poly([[282, 98], [282, 46], [298, 28], [362, 28], [378, 46], [378, 98]]), 'shingle', 2, { t: [[2, 2], [6, 1]], b: 0 }) }, blankRad: 14, g: { cx: 330, cy: 66, r: 29, bw: 4, major: 5, minor: 2, face: 'cream' }, numerals: { nums: ['0', '3', '6', '9', '12'], major: 4, minor: 3 } },
  lamps: [{ id: 'brake', at: [452, 62] }, { id: 'headlamps', at: [478, 62] }, { id: 'reverse', at: [504, 62] }, { id: 'load', at: [530, 62] }], lampPanel: { rect: [446, 57, 110, 27], r: 4, mat: 'iron', i: 2 },
  panels: [{ name: 'trailer', vehicles: ['banks_pickup_crew_short'], panel: { rect: [562, 55, 88, 33], r: 3, mat: 'galv', i: 1 }, lamps: [{ id: 'aligned', at: [570, 63] }, { id: 'coupled', at: [595, 63] }, { id: 'refused', at: [620, 63] }], note: 'a box bolted on afterwards: only the crew cab with the short bed draws a trailer' }],
  parts: [S.lampKnob(674, 73)],
  wheel: { lock: 48, draw: (c, s) => H.wheel(c, W, -48 * s, cx, cy) },
  touch: { left: [212, 26, 70, 78], right: [378, 26, 66, 78], horn: [308, 60, 44, 44], lamp: [652, 52, 44, 44], out: [22, 36, 60, 44] },
  scars: [[600, 46, 90, 'shingle']], cab: { w: 48 }
}

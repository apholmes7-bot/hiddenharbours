'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), C = require('./_cab.cjs')
const cx = 344, cy = 142, W = { R: 131, t: 8, k: .92, spokes: [70, 110, 250, 290], sw: 8, taper: .9, sm: 'galv', sb: 0, hub: 20, cap: 'galv', marks: [0] }
const top = P.prof([[180, 24], [184, 8], [724, 8], [740, 30], [1130, 30]], false)
const small = (name, x, value) => ({ name, rect: [x - 19, 14, 38, 38], status: 'proposal', value, blankR: 17, bmat: 'galv', house(c) { c.fill(P.ell(x, 33, 18, 18), c.m('iron', 2)) }, g: { cx: x, cy: 33, r: 13, bw: 4, major: 2, minor: 2, len: 9, tail: 2, hub: 2, bez: 'galv' } })
module.exports = {
  name: 'banks_tractor', title: 'Island road tractor', kind: 'band', w: 1280, phoneX: 40, steel: true, cuts: [['door', 0, 180], ['driver', 180, 330], ['centre', 510, 320], ['passenger', 830, 450]], vehicles: ['banks_tractor', 'banks_tractor_day'],
  tile(c) { c.form(P.under(24, 0, 64), 'iron', 3, { t: [[2, 2]], b: 0, l: 0, r: 0 }) },
  body(c) {
    c.form(P.under(24, 0, 180), 'iron', 3, { t: [[2, 2]], b: 0, l: 0, r: 3 }); C.crank(c, 90, 100, 60); c.form(P.under(24, 1130, 1280), 'iron', 3, { t: [[2, 2]], b: 0, l: 2, r: 0 })
    // a high steel panel, bolted together and rubbed through where hands go
    c.form(P.under(top, 180, 1130), 'iron', 3, { t: [[2, 2], [5, 1]], b: 0, l: 2, r: 3 }); c.form(P.box(180, 104, 950, 40), 'iron', 1, { t: [[2, 1]], b: 0 })
    C.worn(c, 210, 70, 30, 11, 'shingle', 2); C.worn(c, 656, 58, 40, 8, 'shingle', 2); C.worn(c, 790, 31, 86, 6, 'shingle', 2); C.worn(c, 1030, 86, 48, 8, 'shingle', 2); C.worn(c, 486, 95, 38, 7, 'shingle', 2); C.worn(c, 560, 9, 60, 4, 'shingle', 2)
    for (const x of [192, 470, 706]) for (const y of [16, 92]) H.screw(c, x, y); for (const x of [760, 1110]) for (const y of [40, 92]) H.screw(c, x, y)
    c.form(P.box(728, 30, 6, 74), 'iron', 1, { t: [], b: 0 }); H.vent(c, 900, 44, 100, 30, { n: 4, mat: 'iron', r: 1 }); C.glovebox(c, 780, 56, 100, 40, 'iron', 4, { r: 1 }); H.toggle(c, 1040, 66); H.toggle(c, 1070, 66)
    c.cls('tray'); c.rect(520, 112, 560, 20, c.m('iron', 0)); c.form(P.rrect(600, 114, 50, 16, 7), 'cream', 1, { t: [[2, 2]] }); c.cls('body'); H.tube(c, [[344, 100], [344, 144]], 28, 'iron', 0)
  },
  paint: C.sill(180, 8, 52, { cut: 10, drop: 14 }),
  speed: { rect: [306, 28, 76, 70], house(c) { c.fill(P.ell(344, 63, 36, 34), c.m('iron', 1)) }, blankR: 33, bmat: 'galv', g: { cx: 344, cy: 63, r: 28, bw: 5, bez: 'galv', face: 'cream', major: 6, minor: 1 } },
  slots: [small('fuel', 508, 'fuel'), small('oil', 552, 'oil'), small('air', 596, 'air'), small('heat', 640, 'heat')],
  lamps: ['brake', 'headlamps', 'reverse', 'coupled'].map((id, i) => ({ id, at: [494 + i * 27, 64], shape: 'round', ...(id === 'coupled' ? { status: 'proposal' } : {}) })), lampPanel: { rect: [488, 60, 115, 25], r: 12, mat: 'iron', i: 2 },
  parts: [C.lampToggle(680, 38)],
  wheel: { lock: 38, draw: (c, s) => H.wheel(c, W, -38 * s, cx, cy) },
  touch: { left: [212, 36, 92, 68], right: [386, 36, 82, 68], horn: [322, 60, 44, 44], lamp: [660, 14, 44, 44], out: [46, 58, 90, 44] },
  says: 'The four small plates hide gauges the game cannot feed yet. She pulls no trailer today, so her coupled lamp waits.', scars: [[930, 78, 70]], cab: {}
}

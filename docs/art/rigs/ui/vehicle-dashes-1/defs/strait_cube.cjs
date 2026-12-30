'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), C = require('./_cab.cjs')
const cx = 266, cy = 122, W = { R: 114, t: 12, k: .7, spokes: [105, 255], sw: 20, taper: .6, sm: 'rubber', hub: 28, hk: .6, cap: 'iron', marks: [0] }
const top = P.prof([[128, 40], [210, 28], [560, 28], [640, 44], [1090, 44]])
module.exports = {
  name: 'strait_cube', title: 'Cutaway cube van', kind: 'band', w: 1200, phoneX: 0, cuts: [['door', 0, 128], ['driver', 128, 330], ['centre', 458, 480], ['passenger', 938, 262]], vehicles: ['strait_cube', 'strait_cube_parcel'],
  tile(c) { c.form(P.under(52, 0, 64), 'shingle', 0, { t: [[2, 2], [6, 1]], b: 0, l: 0, r: 0 }) },
  body(c) {
    c.form(P.under(52, 0, 128), 'shingle', 0, { t: [[2, 2], [6, 1]], b: 0, l: 0, r: 3 }); C.pull(c, 20, 104, 86, 'rubber'); c.form(P.under(52, 1090, 1200), 'shingle', 0, { t: [[2, 2], [6, 1]], b: 0, l: 2, r: 0 })
    C.dash(c, top, 128, 1090, 'plastic', 3, { t: [[2, 2], [9, 1]], bands: [[40, -1]] })
    // one long shallow panel holds the dial at its right hand end, clear of the wheel
    c.form(P.rrect(166, 40, 366, 62, 9), 'rubber', 2, { t: [[1, -1]], b: 2 }); H.vent(c, 140, 62, 20, 34, { n: 4 }); C.glovebox(c, 930, 66, 140, 60, 'plastic', 4)
    c.cls('tray'); c.rect(610, 58, 296, 20, c.m('rubber', 0)); c.rect(610, 78, 296, 2, c.m('plastic', 5)); c.cls('body')
    // the engine cover rises between the seats, and the delivery book lives on it
    c.form(P.under(P.prof([[540, 144], [566, 104], [610, 86], [860, 86], [904, 104], [930, 144]]), 540, 930), 'shingle', 2, { t: [[3, 2], [10, 1]], b: 0, l: 2, r: 3, bands: [[40, -1]] })
    c.cls('tray'); c.form(P.poly([[652, 98], [736, 94], [820, 98], [830, 134], [736, 130], [642, 134]]), 'red', 1, { t: [[2, 1]] }); H.paper(c, 658, 99, 72, 30); H.paper(c, 742, 99, 72, 30); c.cls('body')
    H.tube(c, [[822, 104], [846, 122]], 4, 'pop', -3)
    for (const x of [582, 888]) c.form(P.rrect(x - 6, 118, 12, 18, 3), 'galv', 2)
  },
  paint: C.sill(128, 36, 46, { cut: 30, drop: 16 }),
  speed: { rect: [404, 38, 74, 64], house(c) { c.form(P.rrect(404, 38, 74, 64, 8), 'plastic', 2, { t: [[1, 1]] }) }, blankRad: 6, g: { cx: 441, cy: 70, r: 25, bw: 4, bez: 'galv', face: 'white', major: 5, minor: 2 } },
  lamps: ['brake', 'headlamps', 'reverse', 'load'].map((id, i) => ({ id, at: [486 + (i % 2) * 22, 48 + (i >> 1) * 22], shape: 'pill' })),
  parts: [C.lampRocker(564, 54)],
  wheel: { lock: 40, draw: (c, s) => H.wheel(c, W, -40 * s, cx, cy) },
  touch: { left: [158, 50, 80, 54], right: [294, 50, 96, 54], horn: [244, 60, 44, 44], lamp: [555, 44, 44, 44], out: [18, 60, 92, 44] },
  scars: [[960, 52, 60]], cab: {}
}

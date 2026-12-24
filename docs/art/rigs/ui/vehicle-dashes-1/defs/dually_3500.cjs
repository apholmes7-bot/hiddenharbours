'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), C = require('./_cab.cjs')
const cx = 372, cy = 140, W = { R: 108, t: 13, spokes: [[84, 0], [276, 0]], sw: 26, taper: .7, hub: 34, hk: .75, cap: 'cloth', marks: [0], ribs: 12 }
const top = P.prof([[190, 40], [236, 16], [1040, 16], [1090, 40]])
module.exports = {
  name: 'dually_3500', title: 'Dually pickup', kind: 'band', w: 1280, phoneX: 70, cuts: [['door', 0, 190], ['driver', 190, 340], ['centre', 530, 320], ['passenger', 850, 430]], vehicles: ['Dually3500'],
  tile(c) { c.form(P.under(40, 0, 64), 'shingle', 1, { t: [[2, 2], [10, 1]], b: 0, l: 0, r: 0 }) },
  body(c) {
    C.door(c, 190, 40, 'shingle', 1, { panel: 'cloth' }); C.crank(c, 128, 88, 290)
    c.form(P.under(40, 1090, 1280), 'shingle', 1, { t: [[2, 2], [10, 1]], b: 0, r: 0, l: 2 })
    // the deep roll, then the set-back face under it
    C.dash(c, top, 190, 1090, 'cloth', 1, { t: [[3, 3], [9, 2], [17, 1]], bands: [], l: 2, r: 3 }); c.rect(190, 45, 900, 4, c.m('cloth', 0))
    c.form(P.box(196, 49, 888, 95), 'cloth', 2, { t: [[1, 1]], b: 0, bands: [[48, -1]] })
    // wood-toned strip, wide low vents set in it
    c.form(P.box(478, 52, 606, 30), 'wood', 3, { t: [[2, 1]], b: 2 }); c.rect(478, 66, 606, 1, c.m('wood', 2))
    H.vent(c, 716, 56, 88, 22, { n: 3 }); H.vent(c, 980, 56, 88, 22, { n: 3 }); H.vent(c, 204, 56, 44, 22, { n: 3 })
    // console: a tall soft box between the seats, its lever and lid
    c.form(P.poly([[556, 144], [566, 92], [700, 92], [712, 144]]), 'cloth', 3, { t: [[3, 2], [9, 1]], l: 2, r: 3 }); H.tray(c, 580, 104, 50, 34, { r: 5 }); c.form(P.rrect(642, 102, 48, 42, 6), 'shingle', 2, { t: [[3, 2]] })
    C.glovebox(c, 810, 92, 260, 46, 'cloth', 3)
    // the column, with its long lever
    C.column(c, cx, 92, 66, 'cloth', 2); C.stalk(c, cx + 34, 108, 86, 62, 'galv')
  },
  paint: C.sill(190, 24, 44, { cut: 26, drop: 18 }),
  speed: { rect: [300, 48, 144, 42], house(c) { c.form(P.rrect(300, 48, 144, 42, 6), 'rubber', 2, { t: [[2, 1]] }) }, blankRad: 3, g: { kind: 'ribbon', win: [308, 56, 128, 26], bw: 3, bez: 'galv', major: 6, minor: 2 } },
  lamps: [{ id: 'brake', at: [492, 58] }, { id: 'headlamps', at: [518, 58] }, { id: 'reverse', at: [544, 58] }], lampPanel: { rect: [486, 54, 85, 25], r: 4, mat: 'rubber', i: 2 },
  parts: [C.lampKnob(628, 67, 'galv')],
  wheel: { lock: 34, draw: (c, s) => H.wheel(c, W, -34 * s, cx, cy) },
  touch: { left: [266, 44, 78, 60], right: [402, 44, 74, 60], horn: [350, 60, 44, 44], lamp: [606, 50, 44, 44], out: [92, 58, 80, 44] },
  scars: [[800, 24, 84]], cab: {}
}

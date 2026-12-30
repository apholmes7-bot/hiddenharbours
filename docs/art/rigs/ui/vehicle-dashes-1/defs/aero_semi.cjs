'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), C = require('./_cab.cjs')
const cx = 316, cy = 138, W = { R: 126, t: 15, k: .8, spokes: [88, 120, 240, 272], sw: 13, taper: .9, hub: 30, hk: .75, cap: 'cloth', marks: [0] }
const top = P.prof([[126, 52], [180, 20], [260, 6], [500, 6], [640, 24], [760, 66], [840, 76], [1150, 76], [1190, 60]])
module.exports = {
  name: 'aero_semi', title: 'Aero sleeper semi', kind: 'band', w: 1280, phoneX: 0, cuts: [['door', 0, 126], ['driver', 126, 350], ['centre', 476, 330], ['passenger', 806, 474]], vehicles: ['AeroSemi'],
  tile(c) { c.form(P.under(60, 0, 64), 'cloth', 2, { t: [[2, 2], [6, 1]], b: 0, l: 0, r: 0 }) },
  body(c) {
    C.door(c, 126, 60, 'cloth', 2, { panel: 'plastic' }); C.pull(c, 16, 100, 84); c.form(P.under(60, 1190, 1280), 'cloth', 2, { t: [[2, 2], [6, 1]], b: 0, r: 0, l: 2 })
    C.dash(c, top, 126, 1190, 'plastic', 1, { t: [[3, 2], [9, 1]], bands: [] })
    // the instrument side curls round to face the driver
    c.form(P.under(x => top(x) + 14, 470, 766, x => 144), 'cloth', 3, { t: [[2, 1]], b: 0, l: 3, r: 0 }); c.poly([[766, 82], [784, 92], [784, 144], [766, 144]], c.m('plastic', 0))
    c.form(P.under(x => top(x) + 12, 176, 462), 'rubber', 1, { t: [[2, -1]], b: 0, l: 0, r: 3 })
    // low shelf on the passenger's side
    H.tray(c, 830, 92, 320, 26, { r: 8 }); H.paper(c, 880, 96, 80, 20); H.vent(c, 1060, 126, 80, 14, { n: 2 })
    for (const x of [694, 734]) H.roundVent(c, x, 84 + (x - 694) / 5, 15, { ring: 'plastic' }); for (const x of [500, 540, 580, 620]) H.button(c, x, 116, 32, 16, { mat: 'plastic' })
  },
  paint: C.sill(126, 44, 36, { cut: 34, drop: 20 }),
  speed: { rect: [276, 38, 80, 66], house(c) { c.form(P.rrect(276, 38, 80, 66, 30), 'rubber', 2, { t: [[2, 1]] }) }, blankRad: 26, g: { cx: 316, cy: 71, r: 27, bw: 4, bez: 'galv', face: 'slate', major: 6, minor: 2 } },
  slots: [{ name: 'swing', rect: [568, 44, 88, 52], status: 'live', value: 'trailer.swing', frames: 41, blankRad: 6, scale: { zero: 'folded to the left', full: 'folded to the right', unit: 'share of the angle at which she would jackknife' }, house(c) { c.form(P.rrect(568, 44, 88, 52, 9), 'rubber', 2, { t: [[1, 1]] }) },
    g: { kind: 'fan', win: [573, 49, 78, 42], bez: null, face: 'slate', cx: 612, cy: 88, r: 38, a0: -58, a1: 58, major: 4, minor: 2, len: 31, tail: 0, hub: 3, red: [-60, -46] } }],
  lamps: ['brake', 'headlamps', 'reverse', 'hood', 'doors', 'coupled'].map((id, i) => ({ id, at: [490 + (i % 3) * 25, i < 3 ? 48 : 68] })), lampPanel: { rect: [484, 43, 83, 47], r: 8, mat: 'rubber', i: 1 },
  parts: [C.lampRocker(140, 72)],
  wheel: { lock: 34, draw: (c, s) => H.wheel(c, W, -34 * s, cx, cy) },
  touch: { left: [198, 40, 76, 64], right: [360, 40, 76, 64], horn: [294, 60, 44, 44], lamp: [131, 60, 44, 44], out: [16, 60, 90, 44] },
  says: 'The swing needle stands upright with the trailer straight behind.', scars: [[900, 84, 60]], cab: {}
}

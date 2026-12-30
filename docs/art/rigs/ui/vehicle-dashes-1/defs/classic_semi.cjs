'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), C = require('./_cab.cjs')
const cx = 306, cy = 138, W = { R: 132, t: 9, k: .74, spokes: [90, 180, 270], sw: 11, taper: .8, sm: 'chr', sb: 2, hub: 22, hk: .7, cap: 'chr', marks: [0], mat: 'rubber' }
const rnd = (name, x, y, r, value, status, extra = {}) => ({ name, rect: [x - r - 6, y - r - 6, 2 * r + 13, 2 * r + 13], status, value, blankR: r + 4, bmat: 'galv', house(c) { c.fill(P.ell(x, y, r + 6, r + 6), c.m('wood', 1)) }, g: { cx: x, cy: y, r, bw: 4, major: 4, minor: 2, len: r - 6, tail: 3, hub: 2, ...extra } })
module.exports = {
  name: 'classic_semi', title: 'Classic long-nose semi', kind: 'band', w: 1280, phoneX: 70, cuts: [['door', 0, 140], ['driver', 140, 330], ['centre', 470, 330], ['passenger', 800, 480]], vehicles: ['ClassicSemi'],
  tile(c) { c.form(P.under(36, 0, 64), 'red', 1, { t: [[2, 1]], b: 0, l: 0, r: 0 }) },
  body(c) {
    c.form(P.under(36, 0, 140), 'red', 1, { t: [[2, 1]], b: 0, l: 0, r: 3 }); C.crank(c, 52, 92, 60); c.form(P.under(36, 1130, 1280), 'red', 1, { t: [[2, 1]], b: 0, r: 0, l: 2 })
    // the windscreen post comes down and splits a flat wooden panel
    c.form(P.box(634, 0, 26, 40), 'galv', 1, { t: [], b: 0, l: 5, r: 5 })
    c.form(P.box(140, 28, 990, 116), 'wood', 3, { t: [[2, 2], [4, 1]], b: 0, l: 2, r: 2 }); for (const y of [50, 78, 106]) c.rect(140, y, 990, 2, c.m('wood', 2)); c.rect(140, 134, 990, 10, c.m('wood', 1))
    c.form(P.box(140, 28, 990, 5), 'chr', 3, { t: [[2, 1]], b: 1 }); c.form(P.box(640, 33, 14, 111), 'chr', 2, { t: [], l: 4, r: 4, b: 0 })
    for (const x of [860, 1080]) { H.roundVent(c, x, 62, 18, { ring: 'chr' }) } C.glovebox(c, 900, 46, 150, 50, 'wood', 4, { r: 3, latch: 'chr' })
    H.tray(c, 830, 108, 280, 22, { r: 2, mat: 'wood', i: 0 }); H.toggle(c, 166, 76); H.toggle(c, 166, 104)
  },
  paint: C.sill(140, 20, 42, { cut: 14, drop: 14 }),
  speed: { rect: [272, 40, 69, 64], blankR: 30, bmat: 'galv', house(c) { c.fill(P.ell(306, 72, 33, 31), c.m('wood', 1)) }, g: { cx: 306, cy: 72, r: 26, bw: 4, major: 6, minor: 2, face: 'cream' } },
  slots: [rnd('clock', 482, 60, 18, 'hour', 'live', { a0: 0, a1: 360, major: 12, minor: 1, face: 'cream' }), { ...rnd('distance', 536, 60, 18, 'distance', 'live', { a0: 0, a1: 360, major: 10, minor: 1, pic: null }), scale: { zero: 0, full: 1000, unit: 'metres, then round again; it runs back in reverse' } },
    { ...rnd('swing', 590, 60, 18, 'trailer.swing', 'live', { a0: -70, a1: 70, major: 4, minor: 1, red: [-72, -56] }), scale: { zero: 'folded to the left', full: 'folded to the right', unit: 'share of the angle at which she would jackknife' } },
    rnd('fuel', 690, 50, 11, 'fuel', 'proposal', { major: 2 }), rnd('oil', 726, 50, 11, 'oil', 'proposal', { major: 2 }), rnd('air', 762, 50, 11, 'air', 'proposal', { major: 2 }), rnd('heat', 690, 84, 11, 'heat', 'proposal', { major: 2 }), rnd('battery', 726, 84, 11, 'battery', 'proposal', { major: 2 }), rnd('revs', 762, 84, 11, 'revs', 'proposal', { major: 2 })],
  lamps: ['brake', 'headlamps', 'reverse', 'hood', 'doors', 'coupled'].map((id, i) => ({ id, at: [462 + i * 25, 87], shape: 'round' })),
  parts: [C.lampKnob(196, 60, 'red')],
  wheel: { lock: 48, draw: (c, s) => H.wheel(c, W, -48 * s, cx, cy) },
  touch: { left: [222, 40, 46, 64], right: [344, 40, 70, 64], horn: [284, 60, 44, 44], lamp: [174, 40, 44, 44], out: [74, 58, 62, 44] },
  says: 'The distance hand goes round once every kilometre and runs back in reverse. The six small plates hide gauges the game cannot feed yet.', steel: true, scars: [[940, 98, 50, 'wood']], cab: {}
}

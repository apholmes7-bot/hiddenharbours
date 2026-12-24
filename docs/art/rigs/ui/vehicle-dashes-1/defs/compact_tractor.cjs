'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), O = require('./_open.cjs')
const W = { R: 126, t: 8, k: .42, spokes: [0, 120, 240], sw: 9, taper: .8, sm: 'galv', sb: 1, hub: 17, hk: .6, cap: 'iron', marks: [60, 180, 300] }
module.exports = {
  name: 'compact_tractor', title: 'Compact tractor', kind: 'pod', w: 440, cuts: [['frame', 60, 372]], vehicles: ['CompactTractor'],
  body(c) {
    // the pre-cleaner and the exhaust stand up ahead of her panel
    H.tube(c, [[186, 0], [186, 20]], 13, 'plastic', 0); c.form(P.rrect(174, 0, 24, 7, 3), 'plastic', 3)
    H.tube(c, [[258, 0], [258, 20]], 10, 'iron', 1); H.tube(c, [[258, 8], [258, 20]], 17, 'iron', 0)
    H.tube(c, [[220, 100], [220, 144]], 18, 'iron', 0)
    // her lift console, right of the seat
    c.form(P.poly([[338, 144], [344, 92], [404, 92], [412, 144]]), 'iron', 2, { t: [[2, 2], [5, 1]] })
    // the left footboard's edge and the clutch side guard
    c.form(P.poly([[70, 144], [84, 122], [128, 122], [128, 144]]), 'iron', 2, { t: [[2, 2]] })
  },
  paint: { part: 'cowl', at: [120, 8], size: [200, 136], draw(c, m) {
    c.form(P.poly([[132, 28], [148, 12], [292, 12], [308, 28], [318, 144], [122, 144]]), m, 3, { t: [[3, 2], [8, 1]], l: 3, r: 4, b: 0, bands: [[72, -1]] })
    c.fill(P.rrect(140, 19, 160, 62, 5), c.m('plastic', 1)); c.form(P.rrect(140, 20, 160, 61, 5), 'plastic', 2, { t: [[1, 1]] })
  } },
  speed: { rect: [195, 22, 50, 36], house(c) { c.form(P.rrect(195, 22, 50, 36, 5), 'plastic', 1, { t: [[1, 1]] }) }, blankRad: 3, g: { kind: 'fan', win: [198, 25, 44, 30], bez: null, cx: 220, cy: 52, r: 27, a0: -50, a1: 50, major: 4, minor: 1, len: 22, tail: 0, hub: 2 } },
  slots: [{ name: 'fork_height', rect: [146, 22, 38, 56], status: 'live', value: 'fork.height', frames: 41, blankRad: 3, scale: { zero: 0.06, full: 1.26, unit: 'metres', mark: 'the height to travel at' }, house(c) { c.form(P.rrect(146, 22, 38, 56, 4), 'plastic', 1, { t: [[1, 1]] }) }, dress(c) { require('../lib/icons.cjs').icon(c, 'fork', 168, 28, c.night ? P.R.amb[5] : P.R.pop[5]) }, g: { kind: 'vert', win: [149, 25, 18, 50], bez: null, major: 4, minor: 2, mark: .2 } },
    { name: 'fork_load', rect: [255, 22, 40, 40], status: 'live', value: 'fork.load', blankRad: 3, scale: { zero: 0, full: 'her rating at this height', unit: 'share' }, house(c) { c.form(P.rrect(255, 22, 40, 40, 4), 'plastic', 1, { t: [[1, 1]] }) }, g: { cx: 275, cy: 42, r: 15, bw: 3, a0: -110, a1: 110, major: 2, minor: 2, len: 11, tail: 3, hub: 2, red: [76, 112] } }],
  lamps: [{ id: 'brake', at: [188, 61], shape: 'square' }, { id: 'headlamps', at: [210, 61], shape: 'square' }, { id: 'reverse', at: [232, 61], shape: 'square' }],
  wheel: { round: true, lock: 150, frames: 25, draw: (c, s) => H.wheel(c, W, -150 * s, 220, 138) },
  parts: [O.lift(350, 4)],
  touch: { left: [92, 60, 90, 44], right: [260, 60, 80, 44], lamp: [198, 60, 44, 44], up: [348, 6, 48, 46], down: [348, 53, 48, 46] },
  wet: [[150, 14], [280, 14], [124, 100], [306, 96], [350, 100], [178, 4]], scars: [[356, 110, 30]], cab: {}
}

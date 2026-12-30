'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), O = require('./_open.cjs')
const W = { R: 82, t: 11, k: .5, spokes: [60, 180, 300], sw: 12, taper: .7, hub: 17, hk: .7, sm: 'iron', knob: 250, marks: [0] }
module.exports = {
  name: 'forklift', title: 'Forklift', kind: 'pod', w: 600, cuts: [['frame', 60, 480]], vehicles: ['Forklift'],
  body(c) {
    // the mast stands ahead: two channels, the lift chains between them, a tie across the top
    for (const x of [214, 372]) { c.form(P.box(x, 0, 20, 70), 'iron', 2, { t: [], b: 0, l: 3, r: 3 }); c.rect(x + 8, 0, 4, 70, c.m('iron', 0)) }
    c.form(P.box(234, 0, 138, 8), 'iron', 2, { t: [[1, 1]], b: 1 }); for (const x of [262, 338]) for (let y = 8; y < 40; y += 8) { c.rect(x, y, 6, 6, c.m('galv', 1)); c.rect(x + 2, y + 2, 2, 2, c.m('iron', 0)) }
    c.form(P.box(146, 90, 18, 14), 'iron', 2, { t: [], b: 0 })
    H.tube(c, [[303, 90], [303, 144]], 16, 'iron', 0)
    c.form(P.poly([[420, 144], [424, 98], [528, 98], [534, 144]]), 'iron', 2, { t: [[2, 2], [5, 1]] })
  },
  paint: { part: 'cowl', at: [80, 30], size: [348, 114], draw(c, m) { c.form(P.poly([[196, 58], [206, 46], [400, 46], [410, 58], [424, 144], [182, 144]]), m, 3, { t: [[3, 2], [8, 1]], l: 3, r: 4, b: 0, bands: [[50, -1]] }); c.form(P.poly([[84, 144], [90, 110], [104, 100], [180, 100], [182, 144]]), m, 2, { t: [[2, 2], [6, 1]], l: 2, b: 0 }) } },
  speed: { rect: [276, 14, 54, 52], house(c) { c.form(P.rrect(276, 14, 54, 52, 6), 'plastic', 2, { t: [[2, 2]] }) }, blankRad: 4, g: { cx: 303, cy: 40, r: 20, bw: 3, face: 'cream', major: 3, minor: 2, len: 15, tail: 3, hub: 2 } },
  slots: [{ name: 'fork_height', rect: [128, 4, 52, 94], status: 'live', value: 'fork.height', frames: 61, blankRad: 4, scale: { zero: 0.08, full: 3.08, unit: 'metres', mark: 'the height to travel at' }, house(c) { c.form(P.rrect(128, 4, 52, 94, 5), 'plastic', 2, { t: [[2, 2]] }) }, dress(c) { require('../lib/icons.cjs').icon(c, 'fork', 161, 12, c.night ? P.R.amb[5] : P.R.pop[5]) }, g: { kind: 'vert', win: [134, 10, 24, 82], bez: null, major: 6, minor: 2, mark: .073 } },
    { name: 'fork_load', rect: [338, 18, 48, 48], status: 'live', value: 'fork.load', blankRad: 4, scale: { zero: 0, full: 'her rating at this height', unit: 'share' }, house(c) { c.form(P.rrect(338, 18, 48, 48, 6), 'plastic', 2, { t: [[2, 2]] }) }, g: { cx: 362, cy: 42, r: 18, bw: 3, face: 'cream', a0: -110, a1: 110, major: 2, minor: 2, len: 13, tail: 3, hub: 2, red: [76, 112] } }],
  lamps: [{ id: 'brake', at: [220, 20] }, { id: 'headlamps', at: [246, 20] }, { id: 'reverse', at: [220, 41] }, { id: 'refuse', at: [246, 41] }].map(l => ({ ...l, shape: 'square' })), lampPanel: { rect: [215, 14, 57, 50], r: 5, mat: 'plastic', i: 2 },
  wheel: { round: true, lock: 140, frames: 25, draw: (c, s) => H.wheel(c, W, -140 * s, 303, 122) },
  parts: [O.lift(428, 8), { name: 'tilt_lever', at: [478, 8], cell: [44, 92], frames: 3, drive: 'tilt', status: 'proposal', rest: 1, note: 'tilts the mast; the game has no tilt', draw(c, i) { O.lift(478, 8, { knob: 'graph' }).draw(c, i) } }],
  touch: { left: [212, 60, 66, 44], right: [330, 60, 66, 44], lamp: [282, 60, 44, 44], up: [428, 6, 48, 48], down: [428, 55, 48, 48], more: [['mast forward', [480, 6, 48, 48], 'fork_tilt', 'proposal', 'hold'], ['mast back', [480, 55, 48, 48], 'fork_tilt', 'proposal', 'hold']] },
  behaviour: [['mast tilt', 'J, U', 'right stick, left and right', 'hold the tilt lever', 'tilt lever', 'mast leans forward or back']],
  says: 'The green mark on the fork scale is the height to travel at. The crossed lamp lights when the forks refuse a load.',
  wet: [[210, 48], [392, 52], [204, 100], [400, 110], [440, 102], [96, 106]], scars: [[440, 116, 36]], cab: {}
}

'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), C = require('./_cab.cjs')
const cx = 318, cy = 128, W = { R: 116, t: 12, k: .66, spokes: [90, 180, 270], sw: 17, taper: .6, hub: 27, hk: .75, marks: [0], mat: 'cloth', sm: 'cloth', sb: 2 }
const top = P.prof([[0, 58], [150, 50], [560, 6], [820, 6], [1200, 46], [1280, 58]])
const lip = P.prof([[150, 66], [440, 46], [660, 56], [820, 56], [1200, 76]])
module.exports = {
  name: 'family_van', title: 'Family van', kind: 'band', w: 1280, phoneX: 16, cuts: [['door', 0, 150], ['driver', 150, 350], ['centre', 500, 340], ['passenger', 840, 440]], vehicles: ['FamilyVan'],
  tile(c) { c.form(P.under(58, 0, 64), 'shingle', 2, { t: [[2, 2], [6, 1]], b: 0, l: 0, r: 0 }) },
  body(c) {
    c.form(P.under(58, 0, 150), 'shingle', 2, { t: [[2, 2], [6, 1]], b: 0, l: 0, r: 2 }); c.form(P.under(58, 1200, 1280), 'shingle', 2, { t: [[2, 2], [6, 1]], b: 0, l: 2, r: 0 }); C.pull(c, 28, 104, 92, 'shingle')
    // one deep shelf running out under the windscreen, then one sweep down across the cab
    c.form(P.under(top, 150, 1200, lip), 'shingle', 3, { t: [[2, 2], [5, 1]], b: 0, l: 0, r: 0 })
    c.form(P.under(x => top(x) + 14, 330, 1190, x => lip(x) - 6), 'shingle', 2, { t: [[1, -1]], b: 0, l: 0, r: 0 })
    c.form(P.under(lip, 150, 1200), 'cream', 1, { t: [[3, 2], [9, 1]], b: 0, l: 0, r: 0, bands: [[52, -1]] })
    // vents lie along the sweep as ovals
    for (const [x, y] of [[178, 82], [468, 64], [830, 76], [1160, 92]]) { c.cls('vent'); c.fill(P.ell(x, y, 24, 11), c.m('shingle', 0)); for (const q of [-6, 0, 6]) c.fill(P.both(P.box(x - 24, y + q - 1, 49, 2), P.ell(x, y, 22, 9)), c.m('shingle', 4)); c.cls('body') }
    // the oval of knobs in the middle, and the open tray
    c.form(P.ell(660, 82, 104, 24), 'shingle', 1, { t: [[2, -1]], b: 2 }); for (const x of [600, 660, 720]) { H.bezel(c, x, 82, 14, 11, 'shingle'); H.knob(c, x, 82, 11, 'cloth') }
    H.tray(c, 540, 112, 250, 32, { r: 12, mat: 'shingle', i: 0 }); H.paper(c, 570, 118, 54, 26); c.cls('tray'); c.form(P.rrect(652, 122, 40, 22, 9), 'cream', 3); c.cls('body')
    C.glovebox(c, 880, 100, 260, 44, 'cream', 2, { r: 14 })
    C.column(c, cx, 100, 52, 'shingle', 1)
  },
  paint: C.sill(150, 42, 38, { cut: 60, drop: 10 }),
  speed: { rect: [246, 10, 144, 42], house(c) { c.form(P.poly([[246, 52], [250, 26], [270, 11], [366, 11], [386, 26], [390, 52]]), 'shingle', 1, { t: [[2, 2], [5, 1]] }) }, blankRad: 8, g: { kind: 'fan', win: [270, 18, 96, 31], bez: null, face: 'cream', cx: 318, cy: 62, r: 47, a0: -46, a1: 46, major: 6, minor: 2, len: 38, tail: -20, noHub: true } },
  lamps: [{ id: 'brake', at: [398, 58] }, { id: 'headlamps', at: [420, 58] }, { id: 'reverse', at: [398, 76] }].map((l, i) => ({ ...l, at: [402 + i * 23, 28 - i * 2], shape: 'round' })),
  parts: [C.lampKnob(518, 84, 'cloth')],
  wheel: { lock: 100, frames: 21, draw: (c, s) => H.wheel(c, W, -100 * s, cx, cy) },
  touch: { left: [206, 56, 80, 48], right: [350, 56, 80, 48], horn: [296, 60, 44, 44], lamp: [497, 60, 44, 44], out: [28, 58, 96, 44] },
  scars: [[860, 30, 72]], cab: {}
}

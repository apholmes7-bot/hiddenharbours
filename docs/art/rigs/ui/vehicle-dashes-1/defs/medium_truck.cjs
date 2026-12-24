'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), C = require('./_cab.cjs')
const cx = 340, cy = 140, W = { R: 130, t: 10, k: .82, spokes: [75, 180, 285], sw: 12, taper: .8, sm: 'galv', sb: 0, hub: 26, hk: .8, cap: 'iron', marks: [0], ribs: 14 }
const top = P.prof([[176, 38], [196, 22], [1100, 22], [1120, 38]], false), R = [512, 40, 178, 56], at = (id, x = 520, y = 60) => ({ id, at: [x, y], shape: 'square' })
const strip = (name, vehicles, lamps, note, under) => ({ name: 'job_' + name, vehicles, lamps, note, under, panel: { rect: R, r: 3, mat: 'galv', i: 1 } })
const blank = (c, x, y, w, h) => { c.form(P.rrect(x, y, w, h, 3), 'iron', 3, { t: [[2, 1]] }); H.screw(c, x + 3, y + 3); H.screw(c, x + w - 6, y + h - 6) }
const lever = (c, x, y, m = 'red') => { c.cls('switch'); H.recess(c, x - 7, y, 14, 34, 4, 'iron', 1); H.tube(c, [[x, y + 20], [x, y + 6]], 5, 'galv', 0); H.knob(c, x, y + 5, 7, m); c.cls('body') }
module.exports = {
  name: 'medium_truck', title: 'Medium work truck', kind: 'band', w: 1280, phoneX: 24, steel: true, cuts: [['door', 0, 176], ['driver', 176, 330], ['centre', 506, 320], ['passenger', 826, 454]],
  vehicles: ['wharf_stake', 'wharf_stake_flat', 'landings_reefer', 'landings_reefer_overnight', 'ironbound_oil', 'ironbound_oil_split', 'quarry_tipper', 'quarry_tipper_high', 'banks_boom', 'banks_boom_bolsters', 'strait_freight', 'strait_freight_barn', 'strait_freight_curtain', 'strait_freight_long', 'strait_freight_short'],
  tile(c) { c.form(P.under(38, 0, 64), 'iron', 2, { t: [[2, 2]], b: 0, l: 0, r: 0 }) },
  body(c) {
    c.form(P.under(38, 0, 176), 'iron', 2, { t: [[2, 2]], b: 0, l: 0, r: 3 }); C.crank(c, 118, 98, 300); c.form(P.under(38, 1120, 1280), 'iron', 2, { t: [[2, 2]], b: 0, l: 2, r: 0 })
    // one broad steel dash, folded once along its length
    c.form(P.under(top, 176, 1120), 'sage', 2, { t: [[2, 2], [8, 1]], b: 0, l: 2, r: 3 }); c.rect(176, 104, 944, 2, c.m('sage', 3)); c.fill(P.box(176, 106, 944, 22), c.m('sage', 1)); c.cls('tray'); c.rect(176, 128, 944, 16, c.m('iron', 0)); c.cls('body')
    // the place for the job strip: a bare plate
    c.form(P.rrect(...R, 3), 'sage', 1, { t: [[2, -1]] }); for (const x of [190, 1094]) for (const y of [42, 88]) H.screw(c, x, y)
    H.vent(c, 790, 42, 90, 30, { n: 4, r: 1 }); H.vent(c, 1000, 42, 80, 30, { n: 4, r: 1 }); C.glovebox(c, 896, 42, 90, 48, 'sage', 3, { r: 2 }); H.slider(c, 792, 88, 84, .4); H.knob(c, 758, 60, 9); H.knob(c, 758, 86, 9)
    C.column(c, cx, 104, 50, 'iron', 2)
  },
  paint: C.sill(176, 22, 50, { cut: 20, drop: 16 }),
  speed: { rect: [300, 36, 80, 66], house(c) { c.form(P.poly([[300, 102], [300, 46], [310, 36], [370, 36], [380, 46], [380, 102]]), 'iron', 2, { t: [[2, 2]] }) }, blankRad: 8, g: { cx: 340, cy: 69, r: 27, bw: 4, face: 'black', major: 5, minor: 2, bez: 'galv' } },
  lamps: ['brake', 'headlamps', 'reverse'].map((id, i) => ({ id, at: [480, 38 + i * 20], shape: 'pill' })),
  panels: [
    strip('bed', ['wharf_stake', 'wharf_stake_flat'], [at('load')], 'open bed: only its load lamp', c => { blank(c, 550, 50, 130, 36) }),
    strip('chiller', ['landings_reefer', 'landings_reefer_overnight'], [at('load', 520, 48), at('chill', 520, 70)], 'cold box', c => { blank(c, 550, 46, 74, 44); H.knob(c, 654, 68, 14, 'rubber', { mark: true }) }),
    strip('tank', ['ironbound_oil', 'ironbound_oil_split'], [at('load', 520, 48), at('tank', 520, 70)], 'oil tank and its pump', c => { for (let i = 0; i < 3; i++) blank(c, 552 + i * 26, 46, 20, 44); H.button(c, 640, 50, 38, 16, { mat: 'red', i: 2 }); H.button(c, 640, 72, 38, 16, { mat: 'cloth', i: 3 }) }),
    strip('tip', ['quarry_tipper', 'quarry_tipper_high'], [at('load', 520, 48), at('tip', 520, 70)], 'tipping body', c => { lever(c, 570, 50, 'amb'); blank(c, 596, 50, 80, 36) }),
    strip('crane', ['banks_boom', 'banks_boom_bolsters'], [at('load', 520, 48), at('crane', 520, 70)], 'crane, folded before she moves', c => { for (const x of [570, 598, 626, 654]) lever(c, x, 50) }),
    strip('freight', ['strait_freight', 'strait_freight_barn', 'strait_freight_curtain', 'strait_freight_long', 'strait_freight_short'], [at('load', 520, 48), at('freight', 520, 70)], 'closed box: its door', c => { H.button(c, 556, 52, 50, 32, { mat: 'amb', i: 3 }); blank(c, 616, 50, 62, 36) })],
  parts: [C.lampToggle(722, 70)],
  wheel: { lock: 44, draw: (c, s) => H.wheel(c, W, -44 * s, cx, cy) },
  touch: { left: [212, 40, 84, 64], right: [384, 40, 84, 64], horn: [318, 60, 44, 44], lamp: [692, 48, 44, 44], out: [76, 58, 84, 44] },
  behaviour: [['the job strip', 'none yet', 'none yet', 'press it', 'its second lamp', 'chiller, pump, tipping, crane or freight door, by truck; only the load lamp is true today']],
  says: 'One dash, six job strips.', scars: [[900, 96, 100, 'sage']], cab: {}
}

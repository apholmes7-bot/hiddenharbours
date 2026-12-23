'use strict'
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs'), { bars, turn } = require('./_open.cjs')
const B = { cx: 300, cy: 76, deg: 15, look: .36, w: 13, gw: 25, grip: [198, 276], pts: [[0, 0, 0], [52, 0, 2], [96, -4, 26], [150, -10, 30], [280, -34, 24]], cable: [[120, 24, 30], [70, 40, 4]] }
const cowl = P.poly([[222, 34], [240, 14], [360, 14], [378, 34], [388, 96], [366, 116], [234, 116], [212, 96]])
module.exports = {
  name: 'utility_quad', title: 'Utility quad', kind: 'pod', w: 600, cuts: [['frame', 154, 292]], vehicles: ['UtilityQuad'],
  body(c) {
    // the front rack: rails across, runners going ahead
    const rail = (a, b) => H.tube(c, [a, b], 9, 'iron', 0)
    for (const x of [178, 240, 300, 360, 422]) rail([x, 40], [300 + (x - 300) * .9, 5])
    H.tube(c, H.curve([[160, 52], [166, 20], [182, 5], [300, 4], [418, 5], [434, 20], [440, 52]]), 11, 'iron', 1)
    rail([172, 27], [428, 27])
    // stem, then the tank and the front of the saddle
    c.form(P.rrect(286, 98, 28, 40, 4), 'iron', 2)
    c.form(P.poly([[204, 144], [212, 122], [232, 112], [368, 112], [388, 122], [396, 144]]), 'plastic', 2, { t: [[2, 2], [5, 1]] })
    c.form(P.poly([[246, 144], [252, 130], [348, 130], [354, 144]]), 'cloth', 1, { t: [[2, 2]] })
  },
  paint: { part: 'cowl', at: [210, 12], size: [180, 106], draw(c, m) {
    c.form(cowl, m, 3, { t: [[2, 2], [5, 1]], l: 2, r: 2, bands: [[58, -1]] })
    c.form(P.poly([[212, 96], [234, 116], [246, 116], [226, 84], [222, 60]]), m, 2, { t: [], b: 0, l: 0, r: 0 })
    c.form(P.poly([[388, 96], [366, 116], [354, 116], [374, 84], [378, 60]]), m, 1, { t: [], b: 0, l: 0, r: 0 })
  } },
  speed: { rect: [262, 7, 76, 70], house(c) { c.form(P.rrect(262, 7, 76, 70, 20), 'rubber', 2, { t: [[2, 2], [4, 1]] }) }, g: { cx: 300, cy: 42, r: 29, bw: 3, major: 5, minor: 2, pic: null } },
  lamps: [{ id: 'brake', at: [262, 87] }, { id: 'headlamps', at: [290, 87] }, { id: 'reverse', at: [318, 87] }], lampPanel: { rect: [256, 84, 88, 23], r: 5, mat: 'rubber', i: 1 },
  wheel: { lock: 28, split: 300, draw: (c, s) => bars(c, B, s) },
  parts: [{ name: 'thumb', cell: [30, 30], frames: 3, drive: 'throttle', status: 'today', over: true,
    at_steer: s => { const q = turn(B.cx, B.cy, s * B.deg, B.look)([190, -10, 26]); return [P.rd(q[0]) - 8, P.rd(q[1]) - 2] },
    draw(c, i) { c.cls('switch'); c.form(P.rrect(4, 0, 16, 11, 4), 'rubber', 3); H.tube(c, [[11, 8], [17 + i * 3, 25 - i * 4]], 9, 'rubber', 1, { round: true }) }, note: 'her go lever, under the right thumb' }],
  touch: { left: [18, 40, 150, 60], right: [432, 40, 150, 60], lamp: [278, 60, 44, 44] },
  wet: [[236, 20], [352, 26], [228, 60], [370, 70], [250, 100], [340, 108], [182, 6], [404, 4], [258, 118], [328, 122]], scars: [[262, 124, 24]],
  cab: { top: 'bars', w: 24 }
}

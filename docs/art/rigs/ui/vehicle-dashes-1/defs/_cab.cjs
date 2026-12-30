'use strict'
// What every closed cab needs drawn in her own way: a dash under a top edge, and the door beside it.
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs')
const dash = (c, top, x0, x1, mat, i, o = {}) => c.form(P.under(top, x0, x1, o.bot || 144), mat, i, { t: [[2, 2], [6, 1]], b: 0, l: 0, r: 0, bands: [[34, -1]], ...o })
// The inside of the door: its panel, a pull, a crank or a switch, and the sill her paint wraps.
function door(c, x1, y, mat, i, o = {}) {
  c.form(P.under(o.top || (() => y), 0, x1), mat, i, { t: [[2, 1]], b: 0, l: 0, r: 2 })
  if (o.panel) c.form(P.rrect(10, y + 30, x1 - 24, 144, 8), o.panel, o.pi ?? 2, { t: [[2, 1]], b: 0 })
}
function crank(c, x, y, deg = 60) { const k = c.k; c.cls('switch'); const [dx, dy] = H.dir(deg); c.disc(x, y, 7, c.m('galv', 1)); H.tube(c, [[x, y], [x + dx * 26, y + dy * 26]], 7, 'galv', 0, { round: true }); H.knob(c, P.rd(x + dx * 26), P.rd(y + dy * 26), 6); c.k = k }
function pull(c, x, y, w, mat = 'plastic') { const k = c.k; c.cls('switch'); H.recess(c, x, y, w, 15, 6, mat, 1); H.plate(c, x + 6, y + 4, w - 18, 7, 3, 'galv', 3); c.k = k }
function column(c, cx, y0, w, mat = 'plastic', i = 2, bot = 144) { c.form(P.poly([[cx - w * .42, y0], [cx + w * .42, y0], [cx + w * .6, bot], [cx - w * .6, bot]]), mat, i, { t: [[2, 2]], b: 0, l: 2, r: 3 }) }
// A stalk from the column: left or right.
function stalk(c, x, y, len, deg, mat = 'rubber') { const k = c.k; c.cls('switch'); const [dx, dy] = H.dir(deg); H.tube(c, [[x, y], [x + dx * len, y + dy * len]], 6, mat, 0, { round: true }); H.tube(c, [[x + dx * (len - 14), y + dy * (len - 14)], [x + dx * len, y + dy * len]], 9, mat, 1, { round: true }); c.k = k }
function glovebox(c, x, y, w, h, mat, i, o = {}) { H.plate(c, x, y, w, h, o.r ?? 5, mat, i, { t: [[1, 1]], b: 2 }); H.seam(c, x + 3, y, x + w - 4, y, mat, i - 1); H.plate(c, x + (w >> 1) - 12, y + 7, 24, 7, 3, o.latch || 'galv', 2) }
// The lamp switch: a proposal, two frames, out and lit when on.
const lampSwitch = (x, y, w, h, draw) => ({ name: 'lamp_switch', at: [x, y], cell: [w, h], frames: 2, status: 'proposal', drive: 'lamp_switch', rest: 0, draw, note: 'lamps on or off by hand; today they come on by themselves in the dark' })
const lampKnob = (cx, cy, mat = 'rubber') => lampSwitch(cx - 14, cy - 14, 28, 28, (c, i) => { c.cls('switch'); H.bezel(c, cx, cy, 13, 9, 'galv'); c.disc(cx, cy, 10, c.m('iron', 0)); H.knob(c, cx, cy + (i ? -1 : 0), i ? 10 : 8, mat); c.rect(cx - 2, cy - 3 + (i ? -1 : 0), 5, 5, i ? P.R.green[3] : c.m('iron', 4)) })
const lampRocker = (x, y, mat = 'plastic') => lampSwitch(x, y, 26, 24, (c, i) => { c.cls('switch'); H.recess(c, x, y, 26, 24, 3, 'rubber', 1); H.plate(c, x + 3, y + (i ? 3 : 2), 20, 19, 2, mat, i ? 2 : 4, { t: i ? [[2, -1]] : [[2, 1]] }); c.k = 5; require('../lib/icons.cjs').icon(c, 'head', x + 6, y + 7, i ? P.R.green[3] : c.m('trim', 0)) })
const lampToggle = (cx, cy) => lampSwitch(cx - 9, cy - 14, 18, 28, (c, i) => { c.cls('switch'); c.disc(cx, cy, 8, c.m('galv', 1)); c.disc(cx, cy, 6, c.m('galv', 3)); H.tube(c, [[cx, cy], [cx, cy + (i ? 10 : -10)]], 6, 'galv', 0, { round: true }); c.rect(cx - 1, cy + (i ? 9 : -11), 3, 3, i ? P.R.green[3] : c.m('galv', 5)) })
// The door top her paint wraps.
const sill = (w, y, h, o = {}) => ({ part: 'door top', at: [0, Math.max(0, y - 14)], size: [w + 2, h + 14], draw(c, m) { c.form(P.poly([[0, y], [w - (o.cut ?? 18), y], [w, y + (o.drop ?? 14)], [w, y + h - 2], [0, y + h - 2]]), m, 3, { t: [[3, 2], [9, 1]], l: 0, r: 4, b: 3 }); for (let u = 0; u < w - 4; u++) if (c.get(u, y + h - 13) >= 0) c.set(u, y + h - 12, c.m(m, 1)) } })
// A small screen: glass, and her own outline seen from above.
const screen = (x, y, w, h, o = {}) => ({ rect: [x, y, w, h],
  glass(c, st) { c.form(P.rrect(x, y, w, h, o.r ?? 5), 'rubber', 2, { t: [[2, 2]] }); c.rr(x + 4, y + 4, w - 8, h - 8, 2, st === 'day' ? P.R.sea[2] : st === 'night' ? P.R.sea[1] : P.R.sea[0]) },
  picture(c, steer, brake, head) { const cx = x + (w >> 1), cy = y + (h >> 1) + 2, L = o.len || 30, W = o.wid || 15, q = P.R, line = c.night ? q.sea[4] : q.slate[5], y0 = cy - (L >> 1); c.cls('screen')
    if (head) for (const s of [-1, 1]) c.poly([[cx + s * (W / 2 - 1), y0], [cx + s * (W / 2 - 5), y0], [cx + s * (W / 2 - 7), y0 - 8], [cx + s * (W / 2 + 4), y0 - 8]], q.pop[3])
    for (const s of [-1, 1]) { const wx = cx + s * (W / 2 + 1), wy = y0 + 7, a = -steer * 28 * P.RAD; c.line(wx - Math.sin(a) * 3, wy + Math.cos(a) * 3, wx + Math.sin(a) * 3, wy - Math.cos(a) * 3, 3, q.trim[5]); c.rect(P.rd(wx) - 1, y0 + L - 10, 3, 7, q.trim[2]) }
    c.rr(cx - (W >> 1), y0, W, L, 3, line); c.rect(cx - (W >> 1) + 2, y0 + 9, W - 4, 4, q.sea[1]); c.rect(cx - (W >> 1) + 2, y0 + (o.bed || 18), W - 4, L - (o.bed || 18) - 2, q.sea[3])
    if (brake) for (const s of [0, 1]) c.rect(cx - (W >> 1) - 1 + s * (W - 4), y0 + L - 1, 6, 4, q.red[4]) } })
// Paint and steel rubbed bare: a patch with an uneven edge.
function worn(c, x, y, w, h, mat, i) { c.poly([[x, y + 2], [x + w * .2, y], [x + w * .55, y + 2], [x + w * .8, y], [x + w, y + h * .4], [x + w * .86, y + h], [x + w * .5, y + h * .74], [x + w * .24, y + h], [x + w * .06, y + h * .7]], c.m(mat, i)) }
module.exports = { worn, screen, lampSwitch, lampKnob, lampRocker, lampToggle, sill, dash, door, crank, pull, column, stalk, glovebox }

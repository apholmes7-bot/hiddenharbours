'use strict'
// Handlebars. Points are [across, ahead, up] from the stem; the rider looks down and forward at them,
// so what is further ahead stands a little higher. Each frame is drawn at its own angle.
const P = require('../lib/px.cjs'), H = require('../lib/parts.cjs')
const turn = (cx, cy, deg, look = .5) => ([x, y, z]) => { const a = deg * P.RAD, c = Math.cos(a), s = Math.sin(a); return [cx + x * c - y * s, cy - z - (x * s + y * c) * look] }
// Steer +1 is left: the left grip comes back toward the rider, the right one goes ahead.
function bars(c, o, steer) {
  const { cx, cy, pts, w = 11, grip = [215, 285], gw = 21, mat = 'galv', gmat = 'rubber', deg = 28, levers = true, brace, guards } = o, f = turn(cx, cy, steer * deg, o.look), k = c.k
  c.cls('wheel')
  const whole = H.curve([...pts.slice(1).reverse().map(([x, y, z]) => [-x, y, z]), ...pts]).map(f)
  if (o.cable) for (const s of [-1, 1]) { const p = H.curve(pts).find(q => q[0] >= grip[0] - 14); H.tube(c, H.curve([p, ...o.cable].map(([x, y, z]) => f([x * s, y, z]))), 4, 'rubber', 0) }
  H.tube(c, whole, w, mat, 0)
  for (const s of [-1, 1]) {
    const side = H.curve(pts).map(([x, y, z]) => [x * s, y, z]), at = x => { let i = side.findIndex(p => Math.abs(p[0]) >= x); if (i < 1) i = side.length - 1
      const a = side[i - 1], b = side[i], t = (x - Math.abs(a[0])) / (Math.abs(b[0]) - Math.abs(a[0]) || 1); return a.map((v, q) => v + (b[q] - v) * t) }
    if (guards) { const g = at(grip[0]), e = at(grip[1]); H.tube(c, H.curve([[g[0], g[1] + 8, g[2]], [(g[0] + e[0]) / 2, g[1] + 46, g[2] + 6], [e[0], e[1] + 14, e[2]]].map(f)), 13, guards, 0, { round: true }) }
    if (levers) { const g = at(grip[0] - 8), e = at(grip[1] - 6); H.tube(c, H.curve([[g[0], g[1] + 4, g[2]], [(g[0] + e[0]) / 2, g[1] + 30, g[2] + 2], [e[0], e[1] + 26, e[2] - 1]].map(f)), 5, 'galv', 0, { round: true }) }
    const G = [at(grip[0]), at((grip[0] + grip[1]) / 2), at(grip[1])].map(f); H.tube(c, G, gw, gmat, 0, { round: true })
    // the grip's flats: broad bands, not knurls
    for (let q = grip[0] + 9; q < grip[1] - 4; q += 12) { const a = f(at(q)), b = f(at(q + 4)); H.tube(c, [a, b], gw, gmat, -1) }
    const cl = at(grip[0] - 9), d = at(grip[0] - 1); H.tube(c, [cl, d].map(f), gw + 4, 'rubber', 1)
  }
  if (brace) { const a = [-brace.x, brace.y || 0, brace.z], b = [brace.x, brace.y || 0, brace.z]; H.tube(c, [f(a), f(b)], 7, mat, 0); H.tube(c, [f([-brace.pad, brace.y || 0, brace.z]), f([brace.pad, brace.y || 0, brace.z])], brace.w || 18, 'rubber', 0, { round: true }) }
  c.k = k; return f
}
// The lift lever: down, at rest, up. It leans with the hand.
const lift = (x, y, o = {}) => ({ name: 'lift_lever', at: [x, y], cell: [44, 92], frames: 3, drive: 'lift', value: 'lift', status: 'today', rest: 1, note: 'raises and lowers the forks', draw(c, i) {
  c.cls('switch'); c.form(P.rrect(x + 8, y + 74, 28, 18, 4), 'iron', 2); c.rect(x + 13, y + 78, 18, 8, c.m('iron', 0)); const tx = x + 22 + (i - 1) * 3, ty = y + 14 + (1 - i) * 9
  H.tube(c, [[x + 22, y + 82], [tx, ty + 6]], 7, 'galv', 0); H.knob(c, tx, ty, 10, o.knob || 'red'); } })
module.exports = { lift, bars, turn }

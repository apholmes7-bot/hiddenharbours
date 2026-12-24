'use strict'
// Puts a dash together from its pieces, the way a host would.
const { Cv, rd } = require('./px.cjs')
const ROW = { day: 0, night: 1, off: 0, broken: 0 }
function frame(c, part, i, st, x, y) {
  const r = part.rows.length > 1 ? ROW[st] : 0, [w, h] = part.cell; i = Math.max(0, Math.min(part.frames - 1, i))
  c.blit(part.sheet, x, y, (i % part.columns) * w, (r * part.lines_per_state + Math.floor(i / part.columns)) * h, w, h)
}
const DEF = { state: 'day', steer: 0, speed: 0, lamps: [], paint: 0, values: {}, slots: {}, wet: false, all: false }
function compose(m, o = {}) {
  o = { ...DEF, ...o }; const c = new Cv(m.d.w, 144, o.state), st = o.state, si = STATES.indexOf(st), by = Object.fromEntries(m.pieces.map(p => [p.id, p]))
  const wf = m.d.wheel.frames || 17, k = Math.round((1 - o.steer) / 2 * (wf - 1)), v01 = v => (v === 'speed' ? Math.min(1, Math.abs(o.speed) / m.scale) : o.values[v] ?? 0)
  for (const s of m.stack) {
    if (s.layer === 'wet' && !o.wet) continue
    if (s.vehicles && !s.vehicles.includes(o.vehicle)) continue
    const p = by[(s.slot && o.slots[s.slot]) || s.piece], [x, y] = s.at_steer ? s.at_steer[k] : s.at
    if (o.skip && o.skip(p, s)) continue
    if (p.body) c.blit(p.body[si], x, y)
    for (const q of p.parts || []) {
      if (p.kind === 'lamps') { if (st === 'day' || st === 'night') for (const l of q.lamps) if (o.lamps === 'all' || o.lamps.includes(l.lamp)) frame(c, q, l.frame, st, x + l.at[0], y + l.at[1]); continue }
      if (p.kind === 'screen') { if (st === 'day' || st === 'night') frame(c, q, Math.round((1 - o.steer) * 2) + (o.lamps === 'all' || o.lamps.includes('brake') ? 5 : 0) + (o.lamps === 'all' || o.lamps.includes('headlamps') ? 10 : 0), st, x + q.at[0], y + q.at[1]); continue }
      if (q.name === 'hour' || q.name === 'minute') { if (st !== 'broken') frame(c, q, st === 'off' ? 0 : Math.floor(((o.values.hour || 0) * (q.name === 'hour' ? 1 : 12) % 1) * q.frames), st, x + q.at[0], y + q.at[1]); continue }
      let i = p.kind === 'paint' ? o.paint : p.kind === 'wheel' ? k : p.kind === 'wet' ? 0 : rd(v01(q.value.value) * (q.frames - 1))
      if (q.value.value !== 'speed' && s.rest != null && o.values[q.value.value] == null) i = s.rest
      if (p.kind === 'instrument') { if (st === 'broken') continue; if (st === 'off') i = q.off_frame }
      frame(c, q, i, st, x + q.at[0], y + q.at[1])
    }
  }
  return c
}
const STATES = ['day', 'night', 'off', 'broken']
module.exports = { compose }

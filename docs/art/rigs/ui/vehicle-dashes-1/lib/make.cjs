'use strict'
// Turns one dash definition into its pieces: pixels first, then data.
const fs = require('node:fs'), path = require('node:path')
const P = require('./px.cjs'), H = require('./parts.cjs'), { Cv, rd } = P, { rig } = require('./rigs.cjs')
const REPO = path.resolve(__dirname, '../../../../../..'), DATA = path.join(REPO, 'Assets/_Project/Data/Vehicles')
const STATES = ['day', 'night', 'off', 'broken']
const LAMP = { // picture, colour, value, source
  brake: ['brake', 'red', 'brake', 'live'], headlamps: ['head', 'green', 'headlamps', 'live'], reverse: ['reverse', 'white', 'reverse', 'live'],
  hood: ['hood', 'amber', 'open.hood', 'live'], doors: ['door', 'red', 'open.cab_doors', 'live'], tilt: ['tilt', 'red', 'open.tilt', 'live'],
  rollup: ['rollup', 'amber', 'open.rollup', 'live'], gate: ['gate', 'amber', 'open.gate', 'live'], barn: ['barn', 'amber', 'open.barn', 'live'], slide: ['slide', 'amber', 'open.slide', 'live'],
  aligned: ['aligned', 'white', 'trailer.aligned', 'proposal'], refused: ['refuse', 'red', 'trailer.refused', 'proposal'], chill: ['chill', 'white', 'chiller', 'proposal'],
  tank: ['tank', 'amber', 'tank', 'proposal'], tip: ['tip', 'red', 'tipping', 'proposal'], crane: ['crane', 'red', 'crane', 'proposal'], freight: ['freight', 'amber', 'freight_door', 'proposal'],
  coupled: ['coupled', 'green', 'trailer.coupled', 'live'], load: ['load', 'amber', 'bed.loaded', 'live'], refuse: ['refuse', 'red', 'fork.refusal', 'live'], water: ['water', 'green', 'afloat', 'live']
}
const SOURCES = {
  speed: 'VehicleController.SpeedMetersPerSecond, its size', steer: 'VehicleController.Steer, +1 is left', brake: 'VehicleController.Brake', reverse: 'VehicleController.SpeedMetersPerSecond below zero',
  throttle: 'VehicleController.Throttle', distance: 'VehicleController.OdometerMeters', 'track.left': 'VehicleController.LeftTrackSpeedMetersPerSecond', 'track.right': 'VehicleController.RightTrackSpeedMetersPerSecond',
  lift: 'ForkCarrier.LiftDemand', minute: 'the game clock', screen: 'VehicleController.Steer and Brake, and RoadLamps',
  afloat: 'VehicleController.IsAfloat', headlamps: 'RoadLamps: someone at the wheel (VehicleDoor.RunningLights) and the dark', 'open.hood': 'VehicleDoors, group hood', 'open.cab_doors': 'VehicleDoors, groups drive and ride',
  'open.tilt': 'VehicleDoors, group tilt', 'open.rollup': 'VehicleDoors, group rollup', 'open.gate': 'VehicleDoors, group gate', 'open.barn': 'VehicleDoors, group barn', 'open.slide': 'VehicleDoors, group slide',
  'bed.loaded': 'RoadBed.IsEmpty is false', 'fork.height': 'ForkCarrier.LiftMeters', 'fork.load': 'ForkCarrier.Load, its weight against ForkImplementDef.RatedKg', 'fork.refusal': 'ForkCarrier.LastRefusal',
  'trailer.coupled': 'VehicleHitch.IsCoupled, or BallHitch.Trailer', 'trailer.swing': 'the trailer\'s heading less the tractor\'s, against VehicleHitch.JackknifeCapDegrees', hour: 'the game clock'
}
const field = (t, k) => { const m = t.match(new RegExp('^  ' + k + ': (.*)$', 'm')); return m && m[1].trim() }
const guidOf = {}; for (const f of fs.readdirSync(path.join(DATA, 'PaintSchemes'))) if (f.endsWith('.meta')) guidOf[fs.readFileSync(path.join(DATA, 'PaintSchemes', f), 'utf8').match(/guid: (\w+)/)[1]] = f.slice(0, -5)
// A scheme carries its own ramp, or names one of its rig's.
function ramp(p) { const m = p.match(/^  RigPaintRamp:\n((?:  - .*\n)+)/m); return (m ? [...m[1].matchAll(/#[0-9a-fA-F]{6}/g)].map(q => q[0]) : [...rig(field(p, 'SourceRigPath')).BODY[field(p, 'RigPaint')]]).map(q => q.toLowerCase()) }
function vehicle(asset) {
  const t = fs.readFileSync(path.join(DATA, asset + '.asset'), 'utf8'), block = (t.match(/^  PaintSchemes:\n((?:  - .*\n)*)/m) || [, ''])[1]
  const paints = [...block.matchAll(/guid: (\w+)/g)].map(m => { const p = fs.readFileSync(path.join(DATA, 'PaintSchemes', guidOf[m[1]]), 'utf8')
    return { id: field(p, 'Id'), rig: field(p, 'RigPaint'), file: field(p, 'SourceRigPath'), weather: +field(p, 'RigWeather'), ramp: ramp(p) } })
  return { asset, id: field(t, 'Id'), max: +field(t, 'MaxSpeedMetersPerSecond'), back: +field(t, 'MaxReverseSpeedMetersPerSecond'), accel: +field(t, 'AccelerationMetersPerSecondSquared'), braking: +field(t, 'BrakingMetersPerSecondSquared'),
    coast: +field(t, 'CoastDecelerationMetersPerSecondSquared'), steerRate: +field(t, 'SteerRateFullLocksPerSecond'), steerBack: +field(t, 'SteerReturnFullLocksPerSecond'), paints }
}
// Lay frames out in lines no wider than 2048; the night frames start on a new line, as on the boats' sheets.
function strip(rows) {
  const n = rows[0].length, w = rows[0][0].w, h = rows[0][0].h, cols = Math.min(n, Math.floor(2048 / w)), lines = Math.ceil(n / cols)
  const s = new Cv(cols * w, lines * h * rows.length); rows.forEach((r, a) => r.forEach((f, i) => s.blit(f, (i % cols) * w, (a * lines + Math.floor(i / cols)) * h)))
  return { sheet: s, frames: n, columns: cols, lines_per_state: lines, rows: rows.length > 1 ? ['day', 'night'] : ['day and night'], cell: [w, h] }
}
const nights = [false, true].map(n => (n ? 'night' : 'day'))
const SCHEMA = 'hh.dash-piece/1', FRAME_AT = 'frame i of state row r (0 day, 1 night) is the cell at x = (i % columns) * cell.w, y = (r * lines_per_state + i // columns) * cell.h'

function make(d) {
  const W = d.w, pieces = [], stack = [], live = (v, s) => ({ value: v, source: s === 'proposal' ? 'not known to the game' : SOURCES[v] || v, status: s || 'live' })
  const cars = d.vehicles.map(vehicle), top = Math.max(...cars.map(v => v.max)), scale = d.scale || Math.ceil(top / .9 * 2) / 2
  const add = (name, o, at, layer) => { const p = { name: `${d.name}_${name}`, id: `dash_piece.${d.name}_${name}`, ...o }; pieces.push(p); if (at) stack.push({ piece: p.id, at, layer }); return p }
  const canvas = st => new Cv(W, 144, st)
  // 1. the fixed body, sliced where a seam falls
  const full = STATES.map(st => { const c = canvas(st); d.body(c); if (st === 'broken') (d.scars || []).forEach(s => (d.steel ? H.dent : H.tear)(c, ...s)); return c.clean() })
  for (const [n, x, w] of d.cuts) add(n, { kind: 'body', size: [w, 144], body: full.map(c => c.cut(x, 0, w, 144).clean()) }, [x, 0], 'body')
  if (d.tile) { const T = STATES.map(st => { const c = new Cv(64, 144, st); d.tile(c); return c.clean() }); add('tile', { kind: 'tile', size: [64, 144], body: T }) }
  // 2. her paint
  if (d.paint) {
    const seen = new Map(); for (const v of cars) for (const p of v.paints) { const k = p.ramp.join(); if (!seen.has(k)) seen.set(k, { ramp: p.ramp, ids: [] }); seen.get(k).ids.push(p.id) }
    const list = [...seen.values()], [px, py] = d.paint.at, [pw, ph] = d.paint.size
    list.forEach((p, i) => P.addPaint(`p_${d.name}_${i}`, p.ramp))
    const rows = nights.map(st => list.map((p, i) => { const c = canvas(st); d.paint.draw(c, `p_${d.name}_${i}`); return c.clean().cut(px, py, pw, ph) }))
    add('paint', { kind: 'paint', size: [pw, ph], part: d.paint.part, parts: [{ name: 'paint', at: [0, 0], ...strip(rows), drive: 'frame = the paint she wears', value: live('paint'), paints: list.map((p, i) => ({ frame: i, schemes: p.ids, ramp: p.ramp })) }] }, [px, py], 'paint')
  }
  // 3. instruments, each in a slot with a blank plate its size
  const slots = [], instrument = (n, s, status, g, valueName) => {
    const [x, y, w, h] = s.rect, N = s.frames || 41
    const body = STATES.map(st => { const c = canvas(st); c.cls('dial'); s.house(c); H.dialFace(c, g); if (s.dress) s.dress(c); if (st === 'broken') { if (valueName !== 'hour') H.needle(c, g, .35, 60); const [a, b] = g.win ? [g.win[0], g.win[1]] : [g.cx - g.r * .7, g.cy - g.r * .6], q = g.win ? Math.min(g.win[2], g.win[3] * 1.6) : g.r * 1.4; H.crack(c, [[a + 2, b + 2], [a + q * .4, b + q * .22], [a + q * .5, b + q * .5], [a + q * .9, b + q * .58]].map(e => e.map(rd)), P.R.pop[9]) } return c.clean().cut(x, y, w, h) })
    if (valueName === 'hour') { // two hands, each turning the whole way round
      const hand = (n, L, w, N) => { const f = nights.map(st => Array.from({ length: N }, (_, i) => { const c = canvas(st), [dx, dy] = H.dir(360 * i / N); c.cls('dial'); c.line(g.cx - dx * 2, g.cy - dy * 2, g.cx + dx * L, g.cy + dy * L, w, H.FACES[g.face || 'black'].ink(c)); if (n === 'minute') c.disc(g.cx, g.cy, 2, c.m('chr', 3)); return c })), b = bounds(f.flat())
        return { name: n, at: [b[0] - x, b[1] - y], ...strip(f.map(r => r.map(c => c.clean().cut(...b)))), drive: 'frame = floor(value01 * frames)', value: live(n), off_frame: 0, tips: [] } }
      return add(n, { kind: 'instrument', size: [w, h], body, parts: [hand('hour', Math.round(g.r * .5), 3, 48), hand('minute', g.r - 5, 2, 60)] }, null) }
    const nd = nights.map(st => Array.from({ length: N }, (_, i) => { const c = canvas(st); H.needle(c, g, i / (N - 1)); return c })), bb = bounds(nd.flat())
    const t = strip(nd.map(r => r.map(c => c.clean().cut(...bb))))
    return add(n, { kind: 'instrument', size: [w, h], body, parts: [{ name: 'needle', at: [bb[0] - x, bb[1] - y], ...t, drive: 'frame = round(value01 * (frames - 1)); in broken draw no needle, it is in the body', value: live(valueName, status), off_frame: valueName === 'trailer.swing' ? (N - 1) / 2 : 0,
      tips: Array.from({ length: N }, (_, i) => { const q = H.tip(g, i / (N - 1)); return [q[0] - x, q[1] - y] }), sweep_deg: g.kind === 'ribbon' || g.kind === 'vert' ? null : [g.a0 ?? -120, g.a1 ?? 120] }], scale: valueName === 'speed' || valueName.startsWith('track') ? { zero: 0, full: scale, unit: 'metres a second', note: 'marks only; reverse reads the same way' } : s.scale }, null)
  }
  const blank = (n, s) => { const [x, y, w, h] = s.rect; return add(n, { kind: 'blank', size: [w, h], body: STATES.map(st => { const c = canvas(st); s.house(c)
    if (s.blankR) { const cx = x + (w >> 1), cy = y + (h >> 1); c.form(P.ell(cx, cy, s.blankR - 2, s.blankR - 2), s.bmat || 'iron', 3, { t: [[2, 1]] }); c.rect(cx - 5, cy - 1, 10, 2, c.m(s.bmat || 'iron', 1)) }
    else { c.form(P.rrect(x + 4, y + 4, w - 8, h - 8, s.blankRad ?? 6), s.bmat || 'iron', 3, { t: [[2, 1]] }); const q = 9; for (const [a, b] of [[x + q, y + q], [x + w - q - 3, y + q], [x + q, y + h - q - 3], [x + w - q - 3, y + h - q - 3]]) H.screw(c, a, b) }
    return c.clean().cut(x, y, w, h) }) }, null) }
  const sv = d.speedValue || 'speed', sp = instrument('speed', d.speed, 'live', d.speed.g, sv), sb = blank('blank', d.speed)
  slots.push({ name: 'speed', rect: d.speed.rect, holds: sp.id, blank: sb.id }); stack.push({ piece: sp.id, at: d.speed.rect.slice(0, 2), layer: 'instrument', slot: 'speed' })
  if (d.speed.numerals) { const g = { ...d.speed.g, ...d.speed.numerals }, p = instrument('speed_numerals', d.speed, 'live', g, sv); p.loose = 'the same dial with numerals, to compare'; slots[0].alternate = p.id }
  for (const s of d.slots || []) {
    const p = s.g ? instrument(s.name, s, s.status, s.g, s.value) : null, b = blank(s.name + '_blank', s), on = p && s.status !== 'proposal'
    slots.push({ name: s.name, rect: s.rect, holds: on ? p.id : b.id, blank: b.id, ...(p && !on ? { proposal: p.id } : {}) }); stack.push({ piece: on ? p.id : b.id, at: s.rect.slice(0, 2), layer: 'instrument', slot: s.name })
  }
  // 4. lamps: every lens unlit in the body, its lit picture a frame. Some panels are on certain vehicles only.
  for (const q of [{ name: 'lamps', lamps: d.lamps, panel: d.lampPanel, shape: d.lampShape }, ...(d.panels || [])]) {
    const Ls = q.lamps.map(l => { const [pic, col, val, st] = LAMP[l.id]; return { ...l, pic, col, val, status: l.status || st, sh: l.shape || q.shape || 'pill' } })
    const pr = q.panel ? q.panel.rect : null, xs = Ls.map(l => l.at[0]), ys = Ls.map(l => l.at[1])
    const lx = pr ? pr[0] : Math.min(...xs), ly = pr ? pr[1] : Math.min(...ys), lw = pr ? pr[2] : Math.max(...xs) + 21 - lx, lh = pr ? pr[3] : Math.max(...ys) + 17 - ly
    add(q.name, { kind: 'lamps', size: [lw, lh], note: q.note, body: STATES.map(st => { const c = canvas(st); if (pr) H.plate(c, ...pr, q.panel.r, q.panel.mat, q.panel.i); if (q.under) q.under(c); Ls.forEach(l => H.lens(c, ...l.at, l.pic, l.col, false, l.sh)); return c.clean().cut(lx, ly, lw, lh) }),
      parts: [{ name: 'lit', ...strip([Ls.map(l => { const c = new Cv(21, 17); H.lens(c, 0, 0, l.pic, l.col, true, l.sh); return c.clean() })]), drive: 'draw frame i at lamps[i].at while its value is true; none in off or broken', lamps: Ls.map((l, i) => ({ lamp: l.id, picture: l.pic, colour: l.col, frame: i, at: [l.at[0] - lx, l.at[1] - ly], value: live(l.val, l.status) })) }] }, [lx, ly], 'lamps')
    if (q.vehicles) stack[stack.length - 1].vehicles = q.vehicles.map(v => cars.find(c => c.asset === v).id)
  }
  // a screen: her own outline from above, with the front wheels turned and the lamps she shows
  if (d.screen) { const s = d.screen, [x, y, w, h] = s.rect, F = nights.map(st => Array.from({ length: 20 }, (_, i) => { const c = canvas(st); s.picture(c, 1 - (i % 5) / 2, Math.floor(i / 5) % 2, Math.floor(i / 10)); return c.clean().cut(x + (w >> 1) - 24, y + 4, 48, h - 8) }))
    add('screen', { kind: 'screen', size: [w, h], body: STATES.map(st => { const c = canvas(st); c.cls('screen'); s.glass(c, st); return c.clean().cut(x, y, w, h) }), parts: [{ name: 'picture', at: [(w >> 1) - 24, 4], ...strip(F), drive: 'frame = round((1 - steer) * 2) + 5 if braking + 10 if the headlamps are lit; none in off or broken', value: { ...live('screen'), of: ['steer', 'brake', 'headlamps'] } }] }, [x, y], 'instrument') }
  // 5. what else moves
  const part = p => {
    const st = nights.map(s => Array.from({ length: p.frames }, (_, i) => { const c = p.at_steer ? new Cv(...p.cell, s) : canvas(s); p.draw(c, i, p.frames); return p.at_steer ? c.clean() : c.clean().cut(p.at[0], p.at[1], ...p.cell) }))
    const t = strip(p.emissive ? [st[0]] : st), q = add(p.name, { kind: p.status === 'proposal' ? 'proposal' : 'part', size: p.cell, note: p.note, parts: [{ name: p.name, at: [0, 0], ...t, drive: p.drive, value: live(p.value || p.drive, p.status === 'proposal' ? 'proposal' : p.status), ...(p.range ? { range: p.range } : {}) }] }, null)
    const wn = d.wheel.frames || 17, item = { piece: q.id, at: p.at_steer ? p.at_steer(1) : p.at, layer: p.over ? 'over' : 'part', ...(p.at_steer ? { at_steer: Array.from({ length: wn }, (_, i) => p.at_steer(1 - 2 * i / (wn - 1))) } : {}), ...(p.when ? { when: p.when } : {}), ...(p.rest != null ? { rest: p.rest } : {}) }
    if (p.loose) { q.loose = p.loose; q.at = item.at } else stack.push(item)
  }
  for (const p of d.parts || []) if (!p.over) part(p)
  // 6. the wheel, bars or stick: each frame drawn at its own angle
  { const w = d.wheel, n = w.frames || 17, F = nights.map(st => Array.from({ length: n }, (_, i) => { const c = canvas(st), s = 1 - 2 * i / (n - 1); w.draw(c, s); return c.clean() }))
const box = bounds(F.flat()), cells = w.split ? [[0, w.split], [w.split, W]].map(([a, b]) => { const q = bounds(F.flat().map(c => c.cut(a, 0, b - a, 144))); q[0] += a; return q }) : [box]
    if (box[0] < 1 || box[1] < 1 || box[0] + box[2] > W - 1) throw Error(`${d.name}: the wheel leaves the dash: ${box}`)
    w.cells = cells
    cells.forEach((q, i) => add(w.split ? 'bars_' + ['left', 'right'][i] : (w.name || 'wheel'), { kind: 'wheel', size: [q[2], q[3]], parts: [{ name: 'turn', at: [0, 0], ...strip(F.map(r => r.map(c => c.cut(...q)))), drive: 'frame = round((1 - steer) / 2 * (frames - 1)): frame 0 is full left', value: live('steer'), lock_deg: w.lock }] }, [q[0], q[1]], 'wheel')) }
  for (const p of d.parts || []) if (p.over) part(p)
  // 7. rain on an open machine
  if (d.wet) { const c = canvas('day'), [bx, bw] = [d.cuts[0][1], d.cuts[0][2]]; for (const [x, y] of d.wet) { c.rect(x, y, 4, 2, P.R.slate[5]); c.rect(x + 1, y + 2, 3, 2, P.R.slate[3]); c.rect(x + 1, y + 4, 2, 5, P.R.slate[4]) }
    add('wet', { kind: 'wet', size: [bw, 144], parts: [{ name: 'wet', at: [0, 0], ...strip([[c.clean().cut(bx, 0, bw, 144)]]), drive: 'draw while it rains', value: { value: 'rain', source: 'the weather service', status: 'proposal' } }] }, [bx, 0], 'wet') }
  return { d, cars, scale, pieces, stack, slots }
}
function bounds(list) { let a = [1e9, 1e9, -1, -1]; for (const c of list) for (let y = 0; y < c.h; y++) for (let x = 0; x < c.w; x++) if (c.p[y * c.w + x] >= 0) a = [Math.min(a[0], x), Math.min(a[1], y), Math.max(a[2], x), Math.max(a[3], y)]; return [a[0], a[1], a[2] - a[0] + 1, a[3] - a[1] + 1] }
module.exports = { make, STATES, SCHEMA, FRAME_AT, SOURCES, LAMP, vehicle, REPO, DATA, nights }

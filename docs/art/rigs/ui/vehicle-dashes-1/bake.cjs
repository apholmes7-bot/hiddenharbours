'use strict'
// node bake.cjs            every dash, then the page and the contact sheets
// node bake.cjs NAME ...   only these dashes, then the page and the contact sheets
const fs = require('node:fs'), path = require('node:path'), { spawn } = require('node:child_process'), os = require('node:os')
const P = require('./lib/px.cjs'), M = require('./lib/make.cjs'), { compose } = require('./lib/compose.cjs'), all = require('./defs/_index.cjs')
const ROOT = process.env.DASH_OUT || __dirname, to = (...a) => { const f = path.join(ROOT, ...a); fs.mkdirSync(path.dirname(f), { recursive: true }); return f }
const json = (f, o) => fs.writeFileSync(f, JSON.stringify(o, null, 1).replace(/\[\s+(-?[\d.]+(?:,\s+-?[\d.]+)*)\s+\]/g, (_, a) => '[' + a.replace(/\s+/g, ' ') + ']') + '\n')
const clean = o => Object.fromEntries(Object.entries(o).filter(([, v]) => v !== undefined))
const wipe = (dir, pre) => { const d = path.join(ROOT, dir); if (fs.existsSync(d)) for (const f of fs.readdirSync(d)) if (f.startsWith(pre)) fs.unlinkSync(path.join(d, f)) }
const DEMO = { hour: .35, distance: .4, 'fork.height': .3, 'fork.load': .55, 'track.left': .6, 'track.right': .75, 'trailer.swing': .62 }

function writePiece(p, dash) {
  let bytes = 0; const sheet = (n, c) => { const f = `sheets/${p.name}_${n}.png`; fs.writeFileSync(to(f), P.png(c)); bytes += c.w * c.h * 4; return f }
  const body = p.body && { sheet: sheet('body', (() => { const c = new P.Cv(p.size[0] * 4, p.size[1]); p.body.forEach((b, i) => c.blit(b, i * p.size[0], 0)); return c })()), cell: p.size, cells: M.STATES }
  const parts = (p.parts || []).map(q => { const { sheet: s, ...rest } = q; return clean({ ...rest, sheet: sheet(q.name, s) }) })
  json(to('pieces', p.name + '.json'), clean({ schema: M.SCHEMA, id: p.id, dash: dash ? 'vehicle_dash.' + dash : 'shared by all', kind: p.kind, size: p.size, scale: 'drawn at 1 art pixel; shown at a whole-number scale, never resampled, never rotated', stack: 'body, then each part in the order listed',
    frame_at: M.FRAME_AT, body: body || null, parts, part: p.part, note: p.note, loose: p.loose, at: p.at, speed_scale: p.kind === 'instrument' ? p.scale : undefined, bytes }))
  return bytes
}
// Her dash as a later rig would show it through the glass: 32 pixels a metre, drawn small, not shrunk.
function cab(m, day) {
  const d = m.d, step = 25, w = Math.ceil(d.w / step), h = 6, g = Array.from({ length: h }, () => Array(w).fill('.')), top = x => { for (let y = 0; y < 144; y++) { const c = day.c[y * d.w + x]; if (day.p[y * d.w + x] >= 0 && c !== P.CLS.wheel) return y } return 144 }
  for (let x = 0; x < w; x++) { const y = Math.min(h - 1, Math.floor(top(Math.min(d.w - 1, x * step + 12)) / step)); if (top(Math.min(d.w - 1, x * step + 12)) >= 144) continue; for (let v = y; v < h; v++) g[v][x] = v === y ? 'l' : 'd' }
  const put = (X, Y, s) => { const x = Math.floor(X / step), y = Math.floor(Y / step); if (y >= 0 && y < h && x >= 0 && x < w) g[y][x] = s }
  const r = d.speed.rect; put(r[0] + r[2] / 2, r[1] + r[3] / 2, 'f'); for (const s of d.slots || []) put(s.rect[0] + s.rect[2] / 2, s.rect[1] + s.rect[3] / 2, 'f')
  for (const s of (d.parts || [])) if (s.name === 'screen') { put(s.at[0] + 10, s.at[1] + 10, 's'); put(s.at[0] + 35, s.at[1] + 10, 's') }
  for (const [x, y, q, u] of m.d.wheel.cells) for (let k = 0; k <= 20; k++) { const X = x + q * k / 20, Y0 = (() => { for (let v = 0; v < 144; v++) if (day.c[v * d.w + Math.min(d.w - 1, Math.floor(X))] === P.CLS.wheel) return v })(); if (Y0 != null) put(X, Y0, 'w') }
  const tone = s => '#' + s.toString(16).padStart(6, '0'), R = P.R
  return { px_per_m: 32, size: [w, h], rows: g.map(q => q.join('')), key: { '.': null, l: tone(R.plastic[4]), d: tone(R.plastic[2]), w: tone(R.rubber[1]), f: tone(R.pop[4]), s: tone(R.sea[3]) }, note: 'seen from the driver\'s side; left is the driver\'s door' }
}
function one(name) {
  const m = M.make(require('./defs/' + name + '.cjs')), d = m.d; ['sheets', 'pieces', 'review'].forEach(x => { for (const f of [name + '_', name + '.']) wipe(x, f) })
  let bytes = 0; const sizes = {}; for (const p of m.pieces) bytes += sizes[p.id] = writePiece(p, name)
  const T = d.touch, area = (what, r, control, status, how) => r && { what, rect: r, control, status, how }, last = m.cars[m.cars.length - 1]
  const touch = [area('steer left', T.left, 'steer', 'proposal', 'hold'), area('steer right', T.right, 'steer', 'proposal', 'hold'), area('horn', T.horn, 'horn', 'proposal', 'press'), area('lamps', T.lamp, 'lamp_switch', 'proposal', 'press'),
    area('get out', T.out, 'get_out', 'proposal', 'press'), area('forks up', T.up, 'fork_up', 'proposal', 'hold'), area('forks down', T.down, 'fork_down', 'proposal', 'hold'), ...(T.more || []).map(a => area(...a))].filter(Boolean)
  const day = compose(m, { speed: m.scale * .55, values: DEMO, vehicle: last.id })
  json(to('dashes', name + '.json'), clean({ schema: 'hh.vehicle-dash/1', id: 'vehicle_dash.' + name, title: d.title, shape: d.kind === 'pod' ? 'pod' : 'band', size: [d.w, 144],
    vehicles: m.cars.map(v => ({ id: v.id, top_speed: v.max, reverse: v.back })), speed_full_scale: m.scale, stack: m.stack, slots: m.slots, tile: d.tile ? `dash_piece.${name}_tile` : null,
    phone: { rows: 104, x: d.kind === 'pod' ? null : d.phoneX, width: d.kind === 'pod' ? d.w : 844, pedals_from: d.kind === 'pod' ? null : d.phoneX + 712, note: d.kind === 'pod' ? 'centred' : 'the stretch shown; the last 132 are under the pedals' }, touch, cab: cab(m, day), bytes }))
  // pictures
  const list = [{ state: 'day' }, { state: 'day', steer: 1, lamps: 'all' }, { state: 'night', lamps: ['headlamps'] }, { state: 'night', steer: -1, lamps: 'all' }, { state: 'off' }, { state: 'broken' }].map(o => compose(m, { speed: m.scale * .55, values: DEMO, vehicle: last.id, ...o }))
  if (d.wet) list.push(compose(m, { speed: m.scale * .3, wet: true, values: DEMO, vehicle: last.id }))
  const G = P.hex('#b1a891'), c = new P.Cv(d.w + 16, list.length * 152 + 8); c.rect(0, 0, c.w, c.h, G); list.forEach((r, i) => c.blit(r, 8, 8 + i * 152))
  fs.writeFileSync(to('review', name + '_states_1x.png'), P.png(c)); 
  const half = list.slice(0, 1).concat(list[3]).map(r => r.cut(0, 0, Math.min(640, d.w), 144)), q = new P.Cv(Math.min(640, d.w) + 8, 300); q.rect(0, 0, q.w, q.h, G); half.forEach((r, i) => q.blit(r, 4, 4 + i * 148)); fs.writeFileSync(to('review', name + '_4x.png'), P.png(q, 4))
  // the vehicle from eight sides, for the page and the contact sheet
  const { draw } = require('./lib/rigs.cjs')
  for (const v of m.cars) { const p = v.paints[0], variant = p.file.includes('road-fleet-kit-2') ? { variant: variantOf(p.file, v.asset) } : p.file.includes('atv-pack') ? { body: { UtilityQuad: 'quad', Trike200: 'trike', Enduro250: 'dirtbike' }[v.asset] } : {}
    for (const night of [false, true]) { const f = [0, 1, 2, 3, 4, 5, 6, 7].map(k => draw(p.file, k, { paint: p.rig, weather: Math.min(.3, p.weather || 0), night, ...variant })), W = Math.max(...f.map(e => e.w)), H = Math.max(...f.map(e => e.h)), s = new P.Cv(W * 8, H); f.forEach((e, k) => s.blit(e, k * W + ((W - e.w) >> 1), (H - e.h) >> 1)); fs.writeFileSync(to('page/vehicles', v.asset + (night ? '_night' : '') + '.png'), P.png(s)) } }
  console.log(name.padEnd(18), String(m.pieces.length).padStart(3) + ' pieces', (bytes / 1048576).toFixed(1) + ' MB', 'scale to ' + m.scale)
}
function variantOf(file, asset) { const r = require('./lib/rigs.cjs').rig(file), l = r.list(), q = l.filter(v => asset.endsWith('_' + v) || asset.endsWith(v)).sort((a, b) => b.length - a.length)[0]; return q || r.resolve({}).variant }
function shared() {
  const S = require('./defs/_shared.cjs'), rows = tall => M.nights.map(st => [0, 1, 2].map(i => { const c = new P.Cv(...S.size, st); S.pedal(c, i, tall); return c.clean() }))
  for (const [n, tall] of [['pedal_go', true], ['pedal_stop', false]]) { const r = rows(tall), s = new P.Cv(180, 208); r.forEach((q, a) => q.forEach((c, i) => s.blit(c, i * 60, a * 104)))
    writePiece({ name: n, id: 'dash_piece.' + n, kind: 'phone', size: S.size, note: tall ? 'right foot: go' : 'left of it: stop; held once she stands, back', parts: [{ name: 'press', at: [0, 0], sheet: s, frames: 3, columns: 3, lines_per_state: 1, rows: ['day', 'night'], cell: S.size, drive: 'up, half, down', value: { value: tall ? 'throttle' : 'brake', source: M.SOURCES[tall ? 'throttle' : 'brake'], status: 'live' } }] }) }
}
function finish() {
  shared()
  const D = all.filter(n => fs.existsSync(path.join(ROOT, 'dashes', n + '.json'))).map(n => JSON.parse(fs.readFileSync(path.join(ROOT, 'dashes', n + '.json')))), pieces = {}
  for (const f of fs.readdirSync(path.join(ROOT, 'pieces')).sort()) { const p = JSON.parse(fs.readFileSync(path.join(ROOT, 'pieces', f))); pieces[p.id] = { id: p.id, kind: p.kind, size: p.size, body: p.body && p.body.sheet, note: p.note, loose: p.loose, parts: p.parts.map(({ ramp, tips, drive, ...q }) => ({ ...q, paints: q.paints && q.paints.map(e => ({ schemes: e.schemes })) })) } }
  const cars = {}; for (const n of all) for (const a of require('./defs/' + n + '.cjs').vehicles) { const v = M.vehicle(a), s = P.unpng(fs.readFileSync(path.join(ROOT, 'page/vehicles', a + '.png'))); cars[v.id] = { ...v, paints: v.paints.map(p => p.id), size: [s.w / 8, s.h], dash: 'vehicle_dash.' + n } }
  fs.mkdirSync(path.join(ROOT, 'page'), { recursive: true }); fs.writeFileSync(to('page/data.js'), 'window.DASH = ' + JSON.stringify({ dirs: [0, 1, 2, 3, 4, 5, 6, 7], dashes: Object.fromEntries(D.map(d => [d.id, d])), pieces, cars }).replaceAll('},{', '},\n{') + '\n')
  require('./lib/sheets.cjs')(ROOT, D, all)
  fs.writeFileSync(to('behaviour.md'), require('./lib/behaviour.cjs')(D, pieces, all))
}
async function main() {
  const a = process.argv.slice(2); if (a[0] === '--one') return one(a[1])
  const names = a.length ? a : all, q = [...names]; let bad = 0
  await Promise.all(Array.from({ length: Math.min(4, os.cpus().length) }, async () => { while (q.length) { const n = q.shift(); await new Promise(r => spawn(process.execPath, [__filename, '--one', n], { stdio: 'inherit' }).on('exit', e => { bad += e ? 1 : 0; r() })) } }))
  if (bad) { console.error(bad + ' failed'); process.exit(1) } finish()
}
if (require.main === module) main()
module.exports = { DEMO }

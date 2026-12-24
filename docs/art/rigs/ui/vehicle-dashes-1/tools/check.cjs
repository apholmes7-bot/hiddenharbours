'use strict'
// node tools/check.cjs           every check; ends in RESULT: PASS or FAIL
// node tools/check.cjs --prove   breaks one thing at a time and shows its check catches it
const fs = require('node:fs'), os = require('node:os'), path = require('node:path'), { spawn } = require('node:child_process')
const P = require('../lib/px.cjs'), M = require('../lib/make.cjs'), { compose } = require('../lib/compose.cjs'), names = require('../defs/_index.cjs'), ROOT = path.join(__dirname, '..')
const { Cv, PAL } = P, lum = c => .299 * (c >> 16) + .587 * (c >> 8 & 255) + .114 * (c & 255)
const LIVE = new Set(['speed', 'brake', 'steer', 'reverse', 'throttle', 'distance', 'track.left', 'track.right', 'afloat', 'headlamps', 'open.hood', 'open.cab_doors', 'open.tilt', 'open.rollup', 'open.gate', 'open.barn', 'open.slide',
  'bed.loaded', 'fork.height', 'fork.load', 'fork.refusal', 'trailer.coupled', 'trailer.swing', 'hour', 'minute', 'paint', 'lift'])
const sheetsOf = m => m.pieces.flatMap(p => [...(p.body || []).map((c, i) => [p, 'body ' + M.STATES[i], c]), ...(p.parts || []).map(q => [p, q.name, q.sheet])])
const inside = (r, W, H) => r[0] >= 0 && r[1] >= 0 && r[0] + r[2] <= W && r[1] + r[3] <= H
const over = (a, b) => a[0] < b[0] + b[2] && b[0] < a[0] + a[2] && a[1] < b[1] + b[3] && b[1] < a[1] + a[3]
const stretch = d => (d.kind === 'pod' ? [0, d.w] : [d.phoneX, d.phoneX + 712])
const touches = d => Object.entries(d.touch).filter(([, r]) => r).flatMap(([k, r]) => (k === 'more' ? r.map(a => [a[0], a[1]]) : [[k, r]]))
// The driver's half as outline and part classes only. Pods sit in the middle of the same 640.
function classes(m) {
  const c = compose(m, { vehicle: m.cars[0].id }), o = new Uint8Array(640 * 144), dx = m.d.kind === 'pod' ? (640 - m.d.w) >> 1 : 0
  for (let y = 0; y < 144; y++) for (let x = 0; x < 640; x++) { const u = x - dx; if (u >= 0 && u < c.w && c.p[y * c.w + u] >= 0) o[y * 640 + x] = c.c[y * c.w + u] || 1 }
  return o
}
const apart = (a, b) => { let n = 0; for (let i = 0; i < a.length; i++) if (a[i] !== b[i]) n++; return n / a.length }

const CHECKS = {
  'palette closed, no half-transparent pixel': ms => ms.flatMap(m => sheetsOf(m).filter(([, , c]) => c.badAlpha || c.p.some(v => v >= 0 && !PAL.has(v))).map(([p, n]) => p.name + ' ' + n)),
  'no lone pixels': ms => ms.flatMap(m => sheetsOf(m).flatMap(([p, n, c]) => { let k = 0; for (let y = 0; y < c.h; y++) for (let x = 0; x < c.w; x++) { const v = c.p[y * c.w + x]; if (v < 0) continue; let s = 0; for (let a = -1; a < 2 && !s; a++) for (let b = -1; b < 2; b++) if ((a || b) && c.get(x + b, y + a) === v) { s = 1; break } if (!s) k++ } return k ? [`${p.name} ${n}: ${k}`] : [] })),
  'no dark outlines': ms => ms.flatMap(m => sheetsOf(m).filter(([p, n]) => !/lamps/.test(p.kind) && n !== 'body night').flatMap(([p, n, c]) => { let edge = 0, dark = 0; for (let y = 2; y < c.h - 2; y++) for (let x = 2; x < c.w - 2; x++) { const v = c.p[y * c.w + x]; if (v < 0) continue
    for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) if (c.get(x - a, y - b) < 0) { edge++; const q = c.get(x + 2 * a, y + 2 * b); if (lum(v) <= 24 && q >= 0 && lum(q) >= lum(v) + 18) dark++; break } } return edge > 40 && dark / edge > .25 ? [`${p.name} ${n}: ${Math.round(100 * dark / edge)}% of the edge`] : [] })),
  'sizes': ms => ms.flatMap(m => { const e = [], d = m.d; if (d.w > (d.kind === 'pod' ? 640 : 1280)) e.push(d.name + ' is too wide'); for (const p of m.pieces) { if (p.size[0] > 512 || p.size[1] > 144) e.push(p.name + ' size ' + p.size); if (p.size[0] * 4 > 2048 && p.body) e.push(p.name + ' sheet'); for (const q of p.parts || []) if (q.sheet.w > 2048 || q.sheet.h > 2048) e.push(p.name + ' sheet') }
    for (const p of m.pieces.filter(p => p.kind === 'body')) if (p.size[1] !== 144) e.push(p.name + ' height'); for (const p of m.pieces.filter(p => p.kind === 'wheel')) if (p.parts[0].frames < 17) e.push(p.name + ' has too few frames'); return e }),
  'the needle\'s tip shows at every speed and lock': ms => ms.flatMap(m => { const e = [], wf = m.d.wheel.frames || 17, by = Object.fromEntries(m.pieces.map(p => [p.id, p]))
    for (const s of m.stack.filter(s => s.slot === 'speed' || s.slot === 'track_right')) for (let k = 0; k < wf; k++) { const top = new Cv(m.d.w, 144); let on = false; for (const t of m.stack) { if (t === s) { on = true; continue } if (!on || t.layer === 'wet') continue; const p = by[t.piece], at = t.at_steer ? t.at_steer[k] : t.at; if (p.body) top.blit(p.body[0], ...at); for (const q of p.parts || []) if (p.kind !== 'lamps') { const i = p.kind === 'wheel' ? k : 0, [w, h] = q.cell; top.blit(q.sheet, at[0] + q.at[0], at[1] + q.at[1], (i % q.columns) * w, Math.floor(i / q.columns) * h, w, h) } }
      for (const n of by[s.piece].parts) n.tips.forEach(([x, y], i) => { if (top.get(s.at[0] + x, s.at[1] + y) >= 0) e.push(`${m.d.name}: lock ${k}, needle ${i}`) }) } return e.slice(0, 3) }),
  'every instrument and its blank fit the slot': ms => ms.flatMap(m => m.slots.flatMap(s => { const e = []; for (const k of ['holds', 'blank', 'alternate', 'proposal']) { if (!s[k]) continue; const p = m.pieces.find(q => q.id === s[k]); if (!p || p.size[0] !== s.rect[2] || p.size[1] !== s.rect[3]) e.push(`${m.d.name} ${s.name} ${k}`) } if (!inside(s.rect, m.d.w, 144)) e.push(`${m.d.name} ${s.name} leaves the dash`); return e })),
  'all that is read lies in the phone\'s 104 rows': ms => ms.flatMap(m => { const [a, b] = stretch(m.d), rs = [...m.slots.map(s => [s.name, s.rect]), ...m.stack.filter(s => s.layer === 'lamps').map(s => { const p = m.pieces.find(q => q.id === s.piece); return p.parts[0].lamps.map(l => [p.name + ' ' + l.lamp, [s.at[0] + l.at[0], s.at[1] + l.at[1], 21, 17]]) }).flat()]
    return rs.filter(([, r]) => r[1] + r[3] > 104 || r[0] < a || r[0] + r[2] > b).map(([n, r]) => `${m.d.name} ${n} ${r}`) }),
  'touch areas are 44 by 44, in the 104 rows, apart': ms => ms.flatMap(m => { const [a, b] = stretch(m.d), t = touches(m.d), e = []; t.forEach(([n, r], i) => { if (r[2] < 44 || r[3] < 44) e.push(`${m.d.name} ${n} is ${r[2]} by ${r[3]}`); if (r[1] < 0 || r[1] + r[3] > 104 || r[0] < a || r[0] + r[2] > b) e.push(`${m.d.name} ${n} lies outside`); t.slice(i + 1).forEach(([q, s]) => { if (over(r, s)) e.push(`${m.d.name} ${n} on ${q}`) }) }); return e }),
  'different by shape: 15% of the driver\'s half': ms => { const c = ms.map(classes), e = []; ms.near = []; for (let i = 0; i < c.length; i++) for (let j = i + 1; j < c.length; j++) { const v = apart(c[i], c[j]); ms.near.push([v, ms[i].d.name, ms[j].d.name]); if (v < .15) e.push(`${ms[i].d.name} and ${ms[j].d.name}: ${(v * 100).toFixed(1)}%`) } ms.near.sort((a, b) => a[0] - b[0]); return e },
  'lit and unlit lamps differ in grey': ms => ms.flatMap(m => m.pieces.filter(p => p.kind === 'lamps').flatMap(p => p.parts[0].lamps.filter(l => { let a = 0, b = 0, n = 0; for (let y = 0; y < 17; y++) for (let x = 0; x < 21; x++) { const v = p.parts[0].sheet.get(l.frame * 21 + x, y), u = p.body[0].get(l.at[0] + x, l.at[1] + y); if (v < 0 || u < 0) continue; a += lum(v); b += lum(u); n++ } return Math.abs(a - b) / n < 40 }).map(l => p.name + ' ' + l.lamp))),
  'no digit off a scale': ms => { const F = digits(); return ms.flatMap(m => m.pieces.filter(p => !p.loose).flatMap(p => [...(p.body ? [p.body[0]] : []), ...(p.parts || []).map(q => q.sheet)].flatMap(c => { const h = find(c, F); return h ? [`${p.name}: ${h}`] : [] }))) },
  'every live value is one the game knows': ms => ms.flatMap(m => m.pieces.flatMap(p => (p.parts || []).flatMap(q => (q.lamps || [q]).flatMap(l => (l.value && l.value.of ? l.value.of.map(v => ({ value: v, status: l.value.status })) : [l.value]))).filter(v => v && v.status !== 'proposal' && !LIVE.has(v.value)).map(v => p.name + ' ' + v.value)))
}
function digits() { const { numeral } = require('../lib/icons.cjs'); return [0, 2, 3, 4, 5, 6, 7, 8, 9].map(d => { const c = new Cv(4, 7); numeral(c, d, 0, 0, 1); return [d, c] }) }
function find(c, F) { for (let y = 1; y < c.h - 8; y++) for (let x = 1; x < c.w - 5; x++) { const v = c.p[y * c.w + x] >= 0 ? c.p[y * c.w + x] : -9
  for (const [d, f] of F) { const ink = d === 4 || f.p[0] >= 0 ? v : -9; if (ink < 0) continue; let ok = true; for (let b = -1; b <= 7 && ok; b++) for (let a = -1; a <= 4; a++) if ((c.get(x + a, y + b) === ink) !== (f.get(a, b) >= 0)) { ok = false; break } if (ok) return `${d} at ${x},${y}` } } return null }
function files(dir, base = dir) { return fs.readdirSync(dir, { withFileTypes: true }).flatMap(e => (e.isDirectory() ? files(path.join(dir, e.name), base) : [path.relative(base, path.join(dir, e.name))])).sort() }
async function sameBytes(tamper) {
  const t = fs.mkdtempSync(path.join(os.tmpdir(), 'dash-')), e = []
  try { const status = await new Promise(f => spawn(process.execPath, [path.join(ROOT, 'bake.cjs')], { env: { ...process.env, DASH_OUT: t }, stdio: ['ignore', 'ignore', 'inherit'] }).on('exit', f)); if (status) return ['the bake failed']
    if (tamper) { const f = path.join(t, 'sheets', files(path.join(t, 'sheets'))[0]), b = fs.readFileSync(f); b[b.length - 20] ^= 1; fs.writeFileSync(f, b) }
    for (const d of ['sheets', 'pieces', 'dashes', 'page/vehicles', 'review']) { const a = files(path.join(ROOT, d)), b = files(path.join(t, d)); for (const f of new Set([...a, ...b])) { if (d === 'review' && f.startsWith('window_')) continue; if (!a.includes(f) || !b.includes(f) || !fs.readFileSync(path.join(ROOT, d, f)).equals(fs.readFileSync(path.join(t, d, f)))) e.push(d + '/' + f) } }
    for (const f of ['page/data.js', 'behaviour.md']) if (!fs.readFileSync(path.join(ROOT, f)).equals(fs.readFileSync(path.join(t, f)))) e.push(f)
  } finally { fs.rmSync(t, { recursive: true, force: true }) } return e.slice(0, 6)
}
const build = list => list.map(n => M.make({ ...require('../defs/' + n + '.cjs') }))
function run(ms, quiet) { const bad = {}; for (const [n, f] of Object.entries(CHECKS)) { const e = f(ms); bad[n] = e; if (!quiet) { console.log((e.length ? 'FAIL ' : 'ok   ') + n); e.slice(0, 8).forEach(x => console.log('       ' + x)) } } return bad }

;(async () => {
if (process.argv.includes('--prove')) {
  const fresh = () => build(names.slice(0, 1).concat(names.includes('banks_pickup') ? ['banks_pickup'] : names[1])), pc = (m, k) => m.pieces.find(p => p.kind === k)
  const BREAK = {
    'palette closed, no half-transparent pixel': ms => { pc(ms[0], 'body').body[0].p.fill(0x123456, 0, 900) },
    'no lone pixels': ms => { const b = pc(ms[1], 'body').body[0]; b.set(40, 100, P.R.red[3]) },
    'no dark outlines': ms => { const b = pc(ms[0], 'blank').body[0]; b.p.fill(-1); b.rr(4, 4, 60, 58, 8, P.R.iron[0]); b.rr(5, 5, 58, 56, 8, P.R.trim[3]) },
    'sizes': ms => { pc(ms[1], 'body').size = [600, 144] },
    'the needle\'s tip shows at every speed and lock': ms => { const w = pc(ms[1], 'wheel').parts[0].sheet; w.p.fill(P.R.iron[1]) },
    'every instrument and its blank fit the slot': ms => { pc(ms[0], 'blank').size = [70, 70] },
    'all that is read lies in the phone\'s 104 rows': ms => { ms[1].slots[0].rect = [282, 60, 96, 70] },
    'touch areas are 44 by 44, in the 104 rows, apart': ms => { ms[1].d = { ...ms[1].d, touch: { left: [212, 26, 70, 40], right: [230, 26, 66, 78] } } },
    'different by shape: 15% of the driver\'s half': ms => { const d = require('../defs/banks_pickup.cjs'), swap = { shingle: 'sage', iron: 'cloth' }; ms.push(M.make({ ...d, name: 'a_repainted_copy', body(c) { const f = c.m.bind(c); c.m = (a, i) => f(swap[a] || a, i); d.body(c) } })) },
    'lit and unlit lamps differ in grey': ms => { const p = pc(ms[0], 'lamps'); p.parts[0].sheet.p.fill(P.R.graph[1]) },
    'no digit off a scale': ms => { require('../lib/icons.cjs').numeral(pc(ms[1], 'body').body[0], 7, 60, 120, P.R.trim[5]) },
    'every live value is one the game knows': ms => { pc(ms[0], 'instrument').parts[0].value = { value: 'fuel', status: 'live' } }
  }
  const rebake = sameBytes(true); let ok = true; for (const n of Object.keys(CHECKS)) { const good = CHECKS[n](fresh()); const ms = fresh(); BREAK[n](ms); const e = CHECKS[n](ms), pass = !good.length && e.length > 0; ok &&= pass; console.log((pass ? 'caught ' : 'MISSED ') + n + (e[0] ? ': ' + e[0] : '') + (good.length ? ' (and fails unbroken)' : '')) }
  const s = await rebake; console.log((s.length === 1 ? 'caught ' : 'MISSED ') + 'same input, same bytes: ' + s[0]); ok &&= s.length === 1
  console.log('RESULT: ' + (ok ? 'PASS' : 'FAIL')); process.exit(ok ? 0 : 1)
}
const only = process.argv.slice(2).filter(a => !a.startsWith('-')), rebake = only.length ? null : sameBytes(), ms = build(only.length ? only : names), bad = run(ms); let fail = Object.values(bad).some(e => e.length)
for (const m of ms) { const b = sheetsOf(m).reduce((a, [, , c]) => a + c.w * c.h * 4, 0) / 1048576; console.log(`${b > 10 ? 'over ' : '     '}${m.d.name.padEnd(16)} ${b.toFixed(1)} MB`) }
if (ms.near && ms.near.length) { console.log('nearest pairs:'); ms.near.slice(0, 6).forEach(([v, a, b]) => console.log(`       ${(v * 100).toFixed(1)}%  ${a}, ${b}`)) }
if (!only.length) { const e = await rebake; console.log((e.length ? 'FAIL ' : 'ok   ') + 'same input, same bytes'); e.forEach(x => console.log('       ' + x)); fail ||= !!e.length }
console.log('RESULT: ' + (fail ? 'FAIL' : 'PASS')); process.exit(fail ? 1 : 0)
})()

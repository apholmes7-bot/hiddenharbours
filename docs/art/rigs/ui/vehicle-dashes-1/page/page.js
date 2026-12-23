'use strict'
const $ = id => document.getElementById(id), cv = $('c'), g = cv.getContext('2d'), D = window.DASH, img = {}
const load = f => img[f] || (img[f] = Object.assign(new Image(), { src: f })), clamp = (v, a, b) => Math.max(a, Math.min(b, v))
const S = { v: 0, steer: 0, dist: 0, head: 0, lift: .08, keys: {}, ptr: new Map(), sw: false, horn: 0, vals: {}, x: 0, y: 0 }
let car, dash, P, view = {}, last = 0
const NAMES = { 'open.hood': 'hood open', 'open.cab_doors': 'a cab door open', 'open.tilt': 'cab tilted', 'open.rollup': 'roll-up door open', 'open.gate': 'tail lift or gate down', 'open.barn': 'barn doors open', 'open.slide': 'side door open', 'bed.loaded': 'something on the bed', 'trailer.coupled': 'trailer coupled', 'trailer.aligned': 'trailer lined up', 'trailer.refused': 'trailer refused', 'fork.refusal': 'forks refused', afloat: 'afloat', chiller: 'chiller on', tank: 'tank low', tipping: 'body up', crane: 'crane out', freight_door: 'freight door open' }
for (const [id, c] of Object.entries(D.cars)) $('car').append(new Option(`${D.dashes[c.dash].title} (${id.split('.')[1]})`, id))
function pick() {
  car = D.cars[$('car').value]; dash = D.dashes[car.dash]; S.v = S.steer = 0; S.vals = {}; S.sw = false
  $('paint').replaceChildren(...car.paints.map(p => new Option(p.split('.')[1].replace(car.asset.toLowerCase() + '_', '').replaceAll('_', ' '), p)))
  const seen = new Set(); $('vals').replaceChildren()
  for (const s of shown()) for (const q of D.pieces[s.piece].parts) for (const l of q.lamps || []) { const n = l.value.value; if (!NAMES[n] || seen.has(n)) continue; seen.add(n); $('vals').append(box(n, NAMES[n], l.value.status)) }
  const vs = new Set(shown(true).flatMap(s => D.pieces[s.piece].parts.map(q => q.value && q.value.value)))
  if (vs.has('fork.load')) $('vals').append(range('fork.load', 'load on the forks', 0, 1, 0)); if (vs.has('hour')) $('vals').append(range('hour', 'hour', 0, 1, .35)); if (vs.has('trailer.swing')) $('vals').append(range('trailer.swing', 'trailer swing', 0, 1, .5))
  if (!$('vals').children.length) $('vals').textContent = 'Nothing opens or loads on this one.'
  const rows = [['go, back', 'W S, up, down', 'today'], ['steer', 'A D, left, right', 'today'], ['brake', 'Space', 'today'], ['get out', 'E', 'today']]
  if (vs.has('fork.height')) rows.push(['forks up, down', 'R F', 'today']); rows.push(['lamps', 'L, or press the switch', 'proposal'])
  if (dash.touch.some(t => t.what === 'horn')) rows.push(['horn', 'B, or press the hub', 'proposal']); rows.push(['pedals and wheel by touch', 'the phone', 'proposal'])
  $('keys').innerHTML = '<tr><th>control<th>how<th>status</tr>' + rows.map(r => `<tr><td>${r[0]}<td>${r[1]}<td${r[2] === 'today' ? '' : ' class="p"'}>${r[2]}</tr>`).join('')
}
const box = (n, t, st) => { const l = document.createElement('label'), i = document.createElement('input'); l.className = 't'; i.type = 'checkbox'; i.onchange = () => { S.vals[n] = i.checked }; l.append(i, t); if (st === 'proposal') { const b = document.createElement('span'); b.className = 'p'; b.textContent = '(proposal)'; l.append(b) } return l }
const range = (n, t, a, b, v) => { S.vals[n] = v; const l = document.createElement('label'), i = document.createElement('input'); i.type = 'range'; i.min = a; i.max = b; i.step = .01; i.value = v; i.oninput = () => { S.vals[n] = +i.value }; l.append(t, i); return l }
const shown = slots => dash.stack.filter(s => !s.vehicles || s.vehicles.includes($('car').value)).map(s => { if (!s.slot) return s; const q = dash.slots.find(e => e.name === s.slot); return { ...s, piece: ($('nums').checked && q.alternate) || ($('prop').checked && q.proposal) || q.holds } })
const phone = () => $('win').value === '844x390'
function layout() {
  const [w, h] = $('win').value.split('x').map(Number); if (cv.width !== w || cv.height !== h) { cv.width = w; cv.height = h }
  const pod = dash.shape === 'pod', x = pod ? (w - dash.size[0]) >> 1 : phone() ? -dash.phone.x : w > dash.size[0] ? (w - dash.size[0]) >> 1 : 0
  view = { w, h, x, y: h - (phone() ? 104 : 144), pod, pedals: phone() ? [w - 128, w - 64] : null }
}
function part(q, i, x, y, st) { const r = q.rows.length > 1 && st === 'night' ? 1 : 0, [w, h] = q.cell; i = clamp(i, 0, q.frames - 1); g.drawImage(load('../' + q.sheet), i % q.columns * w, (r * q.lines_per_state + Math.floor(i / q.columns)) * h, w, h, x, y, w, h) }
function value(n) {
  const fork = car.id.includes('forklift') ? 3 : 1.2
  switch (n) { case 'speed': return Math.abs(S.v) / dash.speed_full_scale; case 'track.left': return Math.abs(S.v * (1 - S.steer * .45) - S.steer * .8) / dash.speed_full_scale; case 'track.right': return Math.abs(S.v * (1 + S.steer * .45) + S.steer * .8) / dash.speed_full_scale
    case 'distance': return ((S.dist / 1000) % 1 + 1) % 1; case 'fork.height': return S.lift / fork; case 'throttle': return Math.abs(want().go); case 'lift': return want().up ? 1 : want().down ? 0 : .5; case 'lamp_switch': return S.sw ? 1 : 0; case 'horn': return S.horn > 0 ? 1 : 0; case 'steer': return (1 - S.steer) / 2 }
  return +(S.vals[n] ?? 0)
}
const lit = n => ({ brake: want().brake, headlamps: st() === 'night' || S.sw, reverse: S.v < -.05 }[n] ?? !!S.vals[n]), st = () => $('state').value
function want() {
  const k = S.keys, t = [...S.ptr.values()], on = n => t.includes(n)
  return { go: clamp((k.w || k.arrowup || on('go') ? 1 : 0) - (k.s || k.arrowdown || on('back') ? 1 : 0), -1, 1), steer: (k.a || k.arrowleft || on('steer left') ? 1 : 0) - (k.d || k.arrowright || on('steer right') ? 1 : 0), brake: !!(k[' '] || on('stop')), up: !!(k.r || on('forks up')), down: !!(k.f || on('forks down')) }
}
function drive(dt) {
  const w = want(), to = (a, b, r) => (a < b ? Math.min(b, a + r * dt) : Math.max(b, a - r * dt)), live = st() === 'day' || st() === 'night'
  S.steer = to(S.steer, w.steer, w.steer ? car.steerRate : car.steerBack)
  if (!live || w.brake) S.v = to(S.v, 0, car.braking); else if (w.go) S.v = to(S.v, w.go > 0 ? car.max : -car.back, S.v * w.go < 0 ? car.braking : car.accel); else S.v = to(S.v, 0, car.coast)
  for (const [i, n] of S.ptr) if (n === 'stop' && Math.abs(S.v) < .05 && performance.now() - (S.since || 0) > 400) S.ptr.set(i, 'back')
  S.dist += S.v * dt; S.head -= S.steer * S.v * dt * .16; S.x += Math.sin(S.head) * S.v * dt; S.y -= Math.cos(S.head) * S.v * dt; S.lift = clamp(S.lift + (w.up ? .35 : w.down ? -.45 : 0) * dt, .08, car.id.includes('forklift') ? 3 : 1.2); S.horn = Math.max(0, S.horn - dt)
}
function world() {
  const n = st() === 'night', { w, h } = view, m = 32, top = view.y, ox = Math.round(w / 2 - S.x * m), oy = Math.round(top / 2 - S.y * m)
  g.fillStyle = n ? '#22262b' : '#889777'; g.fillRect(0, 0, w, h)
  const mod = (a, b) => ((a % b) + b) % b; g.fillStyle = n ? '#2a2d33' : '#718063'; for (let y = mod(oy, 256) - 256; y < h; y += 256) for (let x = mod(ox, 256) - 256; x < w; x += 256) { g.fillRect(x + 20, y + 30, 40, 6); g.fillRect(x + 150, y + 170, 56, 6) }
  g.fillStyle = n ? '#3a3e46' : '#a99d8c'; g.fillRect(ox - 130, 0, 260, h); g.fillStyle = n ? '#4d525a' : '#c8bfa7'; for (let y = mod(oy, 128) - 128; y < h; y += 128) g.fillRect(ox - 3, y, 6, 60)
  const i = load(`vehicles/${car.asset}${n ? '_night' : ''}.png`), [cw, ch] = car.size, turn = mod(Math.round(S.head / (Math.PI / 4)), 8), f = D.dirs[turn]; g.drawImage(i, f * cw, 0, cw, ch, (w - cw) >> 1, Math.max(2, (top - ch) >> 1), cw, ch)
}
function frame(t) {
  const dt = Math.min(.05, (t - last) / 1000 || 0); last = t; drive(dt); layout(); g.imageSmoothingEnabled = false; world()
  const s = st(), si = ['day', 'night', 'off', 'broken'].indexOf(s), { x: ox, y: oy } = view, props = []
  if (dash.tile) { const q = D.pieces[dash.tile], im = load('../' + q.body); for (let x = ox - 64; x > -64; x -= 64) g.drawImage(im, si * 64, 0, 64, 144, x, oy, 64, 144); for (let x = ox + dash.size[0]; x < view.w; x += 64) g.drawImage(im, si * 64, 0, 64, 144, x, oy, 64, 144) }
  const paint = $('paint').value
  for (const e of shown()) {
    if (e.layer === 'wet' && !$('wet').checked) continue
    const p = D.pieces[e.piece], [w, h] = p.size
    if (p.body) g.drawImage(load('../' + p.body), si * w, 0, w, h, ox + e.at[0], oy + e.at[1], w, h)
    for (const q of p.parts) {
      if (p.kind === 'lamps') { for (const l of q.lamps) { if (si < 2 && ($('all').checked || lit(l.value.value))) part(q, l.frame, ox + e.at[0] + l.at[0], oy + e.at[1] + l.at[1], s); if (l.value.status === 'proposal') props.push([e.at[0] + l.at[0], e.at[1] + l.at[1], 21, 17]) } continue }
      if (p.kind === 'screen') { if (si < 2) part(q, Math.round((1 - S.steer) * 2) + (lit('brake') ? 5 : 0) + (lit('headlamps') ? 10 : 0), ox + e.at[0] + q.at[0], oy + e.at[1] + q.at[1], s); continue }
      if (q.name === 'hour' || q.name === 'minute') { if (s !== 'broken') part(q, s === 'off' ? 0 : Math.floor(((S.vals.hour ?? .35) * (q.name === 'hour' ? 1 : 12) % 1) * q.frames), ox + e.at[0] + q.at[0], oy + e.at[1] + q.at[1], s); continue }
      const n = q.frames; let i, at = e.at
      if (p.kind === 'paint') i = Math.max(0, q.paints.findIndex(z => z.schemes.includes(paint))); else if (p.kind === 'wet') i = 0; else i = Math.round((q.name === 'turn' ? (1 - S.steer) / 2 : clamp(value(q.value.value), 0, 1)) * (n - 1))
      if (e.at_steer) at = e.at_steer[Math.round((1 - S.steer) / 2 * (e.at_steer.length - 1))]
      if (p.kind === 'instrument' && s === 'broken') continue; if (p.kind === 'instrument' && s === 'off') i = q.off_frame
      part(q, i, ox + at[0] + q.at[0], oy + at[1] + q.at[1], s)
      if (q.value && q.value.status === 'proposal' && p.kind !== 'wet') props.push([...at, w, h])
    }
  }
  if (view.pedals) { const w = want(); part(D.pieces['dash_piece.pedal_stop'].parts[0], w.brake || [...S.ptr.values()].includes('back') ? 2 : 0, view.pedals[0], view.h - 104, s); part(D.pieces['dash_piece.pedal_go'].parts[0], w.go > 0 ? 2 : 0, view.pedals[1], view.h - 104, s) }
  g.lineWidth = 1; g.font = '12px system-ui'
  if ($('marks').checked) for (const [x, y, w, h] of props) { g.strokeStyle = '#2ba39a'; g.setLineDash([4, 3]); g.strokeRect(ox + x - 1.5, oy + y - 1.5, w + 3, h + 3); g.setLineDash([]) }
  if ($('areas').checked) for (const a of areas()) { const [x, y, w, h] = a.r; g.strokeStyle = '#e07b27'; g.strokeRect(x + .5, y + .5, w - 1, h - 1); g.fillStyle = '#e07b27'; g.fillRect(x, y, g.measureText(a.what).width + 6, 15); g.fillStyle = '#1b2228'; g.fillText(a.what, x + 3, y + 12) }
  if (S.horn > 0) { g.strokeStyle = '#ffc247'; g.lineWidth = 3; for (let i = 1; i < 4; i++) { g.beginPath(); g.arc(view.w / 2, view.y / 2, 60 + i * 16, -2, -1.1); g.stroke() } }
  $('now').textContent = `${S.v.toFixed(1)} m/s of ${car.max} (dial full at ${dash.speed_full_scale}); steer ${S.steer.toFixed(2)}, +1 is left; ${S.dist.toFixed(0)} m travelled. ${(dash.bytes / 1048576).toFixed(1)} MB for this dash.`
  requestAnimationFrame(frame)
}
const areas = () => [...dash.touch.map(t => ({ what: t.what, r: [view.x + t.rect[0], view.y + t.rect[1], t.rect[2], t.rect[3]] })), ...(view.pedals ? [{ what: 'stop', r: [view.pedals[0], view.h - 104, 60, 104] }, { what: 'go', r: [view.pedals[1], view.h - 104, 60, 104] }] : [])]
const hit = e => { const b = cv.getBoundingClientRect(), x = (e.clientX - b.left) * cv.width / b.width, y = (e.clientY - b.top) * cv.height / b.height; const a = areas().filter(q => x >= q.r[0] && y >= q.r[1] && x < q.r[0] + q.r[2] && y < q.r[1] + q.r[3]); return a.length ? a[a.length - 1].what : null }
function press(n) { if (n === 'lamps') S.sw = !S.sw; if (n === 'horn') S.horn = .5; if (n === 'get out') { S.v = 0; $('state').value = 'off' } if (n === 'stop') S.since = performance.now() }
cv.addEventListener('pointerdown', e => { cv.focus(); const n = hit(e); if (!n) return; e.preventDefault(); cv.setPointerCapture(e.pointerId); S.ptr.set(e.pointerId, n); press(n) })
for (const n of ['pointerup', 'pointercancel', 'lostpointercapture']) cv.addEventListener(n, e => S.ptr.delete(e.pointerId))
addEventListener('keydown', e => { if (/^(SELECT|INPUT)$/.test(e.target.tagName) && !/^[wasdlebrf]$/i.test(e.key)) return; const k = e.key.toLowerCase(); if (!S.keys[k]) { if (k === 'l') press('lamps'); if (k === 'b') press('horn'); if (k === 'e') press('get out') } S.keys[k] = true; if (/^(arrow|[ wasdrf]$)/.test(k)) e.preventDefault() })
addEventListener('keyup', e => { S.keys[e.key.toLowerCase()] = false }); addEventListener('blur', () => { S.keys = {}; S.ptr.clear() })
$('car').onchange = pick
const q = new URLSearchParams(location.search); for (const k of ['car', 'state', 'win']) if (q.get(k)) $(k).value = q.get(k); for (const k of ['areas', 'all', 'wet', 'nums', 'prop', 'marks']) if (q.get(k)) $(k).checked = q.get(k) === '1'
pick(); window.S = S; requestAnimationFrame(frame)

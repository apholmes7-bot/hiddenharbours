'use strict'
const P = require('./px.cjs'), { icon, numeral } = require('./icons.cjs')
const { Cv, R, sn, rd, RAD, LX, LY, box, rrect, ell, diff, both, poly, bar, shape } = P
const step = (n, t) => Math.max(0, Math.min(n - 1, Math.floor(sn(t * n))))

// ---- fixed parts of a dash -------------------------------------------------------------------
function screw(c, x, y, mat = 'galv') { c.rect(x, y, 3, 3, c.m(mat, 3)); c.rect(x, y, 2, 1, c.m(mat, 5)); c.rect(x, y + 2, 3, 1, c.m(mat, 1)); }
function plate(c, x, y, w, h, r, mat, i, o = {}) { c.form(rrect(x, y, w, h, r), mat, i, { t: [[1, 1]], b: 1, l: 1, r: 1, ...o }) }
// A hole: shaded under its top edge, lit along its bottom lip.
function recess(c, x, y, w, h, r, mat, i) {
  c.fill(rrect(x, y, w, h, r), c.m(mat, i - 1)); c.fill(rrect(x, y + 2, w, h - 2, r), c.m(mat, i))
  c.fill(diff(rrect(x, y, w, h, r), rrect(x, y - 1, w, h, r)), c.m(mat, i + 2))
}
function vent(c, x, y, w, h, o = {}) {
  const { r = 2, mat = 'plastic', n = Math.max(2, Math.round(h / 6)), up = false, ring = null } = o, k = c.k; c.cls('vent')
  if (ring) plate(c, x - 2, y - 2, w + 4, h + 4, r + 2, ring, 3)
  const f = rrect(x, y, w, h, r); c.fill(f, c.m(mat, 0))
  const L = up ? w : h, d = L / n
  for (let i = 0; i < n; i++) {
    const a = rd(i * d + 1), b = Math.max(2, rd(d) - 2)
    const s = q => (up ? box(x + a + q, y, 1, h) : box(x, y + a + q, w, 1))
    for (let q = 0; q < b; q++) c.fill(both(s(q), f), c.m(mat, q === 0 ? 4 : 2))
  }
  if (!up) c.fill(both(box(x + (w >> 1) - 1, y + 1, 3, h - 2), f), c.m(mat, 3))
  c.k = k
}
function roundVent(c, cx, cy, r, o = {}) {
  const { mat = 'plastic', ring = mat, n = 5 } = o, k = c.k; c.cls('vent')
  bezel(c, cx, cy, r + 2, r - 1, ring); c.disc(cx, cy, r - 1, c.m(mat, 0))
  for (let i = 0; i < n; i++) { const y = rd(cy - r + 2 + i * (2 * r - 3) / n); c.fill(both(box(cx - r, y, 2 * r + 1, 1), ell(cx, cy, r - 1, r - 1)), c.m(mat, 4)); c.fill(both(box(cx - r, y + 1, 2 * r + 1, 1), ell(cx, cy, r - 1, r - 1)), c.m(mat, 2)) }
  c.disc(cx, cy, 2, c.m(mat, 4)); c.k = k
}
function bezel(c, cx, cy, ro, ri, mat = 'chr') {
  const f = diff(ell(cx, cy, ro, ro), ell(cx, cy, ri, ri))
  f.scan(c, (x, y) => { const d = Math.hypot(x - cx, y - cy) || 1, l = 0.5 + 0.5 * ((x - cx) * LX + (y - cy) * LY) / d; c.set(x, y, c.m(mat, 1 + step(5, l))) })
}
function knob(c, cx, cy, r, mat = 'rubber', o = {}) {
  const k = c.k; c.cls(o.cls || 'switch')
  ell(cx, cy, r, r).scan(c, (x, y) => { const d = Math.hypot(x - cx, y - cy) / r, l = 0.5 + 0.5 * ((x - cx) * LX + (y - cy) * LY) / r; c.set(x, y, c.m(mat, 1 + step(5, l * 0.8 + (d < 0.6 ? 0.12 : 0)))) })
  if (o.mark) c.rect(cx - 1, cy - r + 1, 2, Math.max(2, r - 2), c.m('trim', 3))
  c.k = k
}
function toggle(c, x, y, o = {}) { const k = c.k; c.cls('switch'); c.disc(x, y, 4, c.m('galv', 1)); c.disc(x, y, 3, c.m('galv', 3)); c.form(rrect(x - 2, y - 9, 4, 11, 2), o.mat || 'galv', 3, { t: [[2, 2]], b: 1, l: 1, r: 1 }); c.k = k }
function button(c, x, y, w, h, o = {}) { const k = c.k; c.cls('switch'); plate(c, x, y, w, h, o.r ?? 2, o.mat || 'plastic', o.i ?? 3, { b: 2 }); if (o.icon) icon(c, o.icon, x + ((w - 13) >> 1), y + ((h - 11) >> 1), c.night ? R.amb[4] : c.m('trim', 1)); c.k = k }
function slider(c, x, y, w, at = 0.5) { const k = c.k; c.cls('switch'); recess(c, x, y, w, 5, 2, 'rubber', 1); plate(c, x + rd((w - 9) * at), y - 3, 9, 11, 2, 'galv', 3); c.k = k }
function tray(c, x, y, w, h, o = {}) { const k = c.k; c.cls('tray'); recess(c, x, y, w, h, o.r ?? 3, o.mat || 'rubber', o.i ?? 1); c.k = k }
function seam(c, x0, y0, x1, y1, mat, i) { c.line(x0, y0, x1, y1, 1, c.m(mat, i - 1)); c.line(x0, y0 + 1, x1, y1 + 1, 1, c.m(mat, i + 1)) }
function paper(c, x, y, w, h, o = {}) { const k = c.k; c.cls('tray'); c.form(poly([[x + (o.lean || 0), y], [x + w + (o.lean || 0), y], [x + w, y + h], [x, y + h]]), 'paper', 3, { t: [[1, 1]], b: 1, l: 0, r: 1 })
  for (let i = 0; i < Math.floor((h - 6) / 5); i++) c.rect(x + 4 + (o.lean > 0 ? 1 : 0), y + 4 + i * 5, w - 9 - (i % 3) * 5, 2, c.m('paper', 1)); c.k = k }
// A split in a pad, its stuffing showing; for the broken state.
function tear(c, x, y, len, s = 1) { for (let i = 0; i < len; i += 6) { const a = (i / 6) % 2 ? 2 : -1; c.line(x + i, y + a * s, x + i + 6, y - a * s + 1, 4, c.m('rubber', 0)); c.line(x + i, y + a * s, x + i + 6, y - a * s + 1, 2, c.m('cream', 4)) } }
// A crease in pressed steel.
function dent(c, x, y, len, mat = 'iron') { c.poly([[x, y], [x + len * .5, y + 9], [x + len, y + 2], [x + len * .55, y + 17]], c.m(mat, 1)); c.poly([[x + len * .5, y + 13], [x + len, y + 2], [x + len * .55, y + 19]], c.m(mat, 4)) }
function crack(c, pts, col) { for (let i = 1; i < pts.length; i++) c.line(...pts[i - 1], ...pts[i], 2, col) }

// ---- dials -----------------------------------------------------------------------------------
const dir = d => [Math.sin(d * RAD), -Math.cos(d * RAD)]
const FACES = {
  black: { face: c => (c.night ? R.amb[1] : R.graph[0]), ink: c => (c.night ? R.amb[7] : R.pop[4]), dim: c => (c.night ? R.amb[4] : R.pop[5]) },
  cream: { face: c => (c.night ? R.amb[2] : R.cream[5]), ink: c => (c.night ? R.amb[8] : R.iron[1]), dim: c => (c.night ? R.amb[5] : R.iron[4]) },
  slate: { face: c => (c.night ? R.amb[0] : R.sea[2]), ink: c => (c.night ? R.amb[6] : R.trim[5]), dim: c => (c.night ? R.amb[3] : R.trim[1]) },
  white: { face: c => (c.night ? R.amb[3] : R.trim[4]), ink: c => (c.night ? R.amb[8] : R.graph[1]), dim: c => (c.night ? R.amb[6] : R.graph[4]) }
}
// Every dial: value 0..1 sweeps a0..a1 (0 is up). kind 'round', 'fan' (a window over a low pivot) or 'ribbon' (a straight scale).
function dialFace(c, g) {
  const { cx, cy, r, a0 = -120, a1 = 120, major = 6, minor = 2, face = 'black', bez = 'chr', bw = 4, pic, nums, red } = g, F = FACES[face], k = c.k; c.cls('dial')
  const ink = F.ink(c), dim = F.dim(c)
  if (g.kind === 'ribbon') {
    const [x, y, w, h] = g.win; if (bez) plate(c, x - bw, y - bw, w + 2 * bw, h + 2 * bw, 4, bez, 3); c.rr(x, y, w, h, 2, F.face(c))
    for (let i = 0; i <= major * minor; i++) { const u = rd(x + 7 + (w - 15) * i / (major * minor)); i % minor ? c.rect(u, y + h - 6, 1, 4, dim) : c.rect(u - 1, y + h - 9, 2, 7, ink) }
    if (pic) icon(c, pic, x + w - 17, y + 3, dim); c.k = k; return
  }
  if (g.kind === 'vert') { // an upright scale; mark is the height to travel at
    const [x, y, w, h] = g.win; if (bez) plate(c, x - bw, y - bw, w + 2 * bw, h + 2 * bw, 4, bez, 3); c.rr(x, y, w, h, 2, F.face(c))
    for (let i = 0; i <= major * minor; i++) { const v = rd(y + h - 5 - (h - 10) * i / (major * minor)); i % minor ? c.rect(x + 3, v, 4, 1, dim) : c.rect(x + 3, v - 1, 8, 2, ink) }
    if (g.mark != null) { const v = rd(y + h - 5 - (h - 10) * g.mark); c.rect(x + w - 8, v - 2, 6, 5, c.night ? R.green[3] : R.green[2]) }
    c.k = k; return
  }
  if (g.kind === 'fan') {
    const [x, y, w, h] = g.win; if (bez) plate(c, x - bw, y - bw, w + 2 * bw, h + 2 * bw, g.wr ?? 5, bez, 3); c.rr(x, y, w, h, 3, F.face(c))
  } else { if (bez) bezel(c, cx, cy, r + bw, r, bez); c.disc(cx, cy, r, F.face(c)) }
  const R1 = r - 3
  for (let i = 0; i <= major * minor; i++) {
    const [dx, dy] = dir(a0 + (a1 - a0) * i / (major * minor)), big = !(i % minor), L = big ? Math.max(5, rd(r * .2)) : Math.max(3, rd(r * .1))
    c.line(cx + dx * (R1 - L), cy + dy * (R1 - L), cx + dx * R1, cy + dy * R1, big ? 2 : 1, big ? ink : dim)
    if (big && nums) { const s = String(nums[i / minor]), W = s.length * 5 - 1, q = R1 - L - 8; numeral(c, s, rd(cx + dx * q - W / 2), rd(cy + dy * q - 3), ink) }
  }
  if (red) for (let a = red[0]; a < red[1]; a += 2) { const [dx, dy] = dir(a); c.line(cx + dx * (r - 3), cy + dy * (r - 3), cx + dx * (r - 1), cy + dy * (r - 1), 3, c.night ? R.red[4] : R.red[3]) }
  if (pic) icon(c, pic, cx - 6, g.picY ?? rd(cy + r * (g.kind === 'fan' ? -0.55 : 0.36)), dim)
  c.k = k
}
function needle(c, g, v, bent = 0) {
  const k = c.k; c.cls('dial'); const col = c.night ? R.red[4] : g.face === 'cream' || g.face === 'white' ? R.red[2] : R.pop[0]
  if (g.kind === 'ribbon') { const [x, y, w, h] = g.win, u = rd(x + 7 + (w - 15) * v); c.rect(u - 1, y + 2, 3, h - 6, col); c.k = k; return }
  if (g.kind === 'vert') { const [x, y, w, h] = g.win, u = rd(y + h - 5 - (h - 10) * v); c.rect(x + 4, u - 1, w - 7, 3, col); c.rect(x + 4, u - 2, 3, 5, col); c.k = k; return }
  const { cx, cy, r, a0 = -120, a1 = 120, tail = 5 } = g, a = a0 + (a1 - a0) * v, [dx, dy] = dir(a), L = g.len || r - 6
  if (bent) { const [ex, ey] = dir(a + bent); c.line(cx, cy, cx + dx * L * .55, cy + dy * L * .55, 3, col); c.line(cx + dx * L * .55, cy + dy * L * .55, cx + dx * L * .55 + ex * L * .4, cy + dy * L * .55 + ey * L * .4, 3, col) }
  else c.line(cx - dx * tail, cy - dy * tail, cx + dx * L, cy + dy * L, 3, col)
  if (!g.noHub) { c.disc(cx, cy, g.hub || 3, c.m('chr', 2)); c.rect(cx - 1, cy - 1, 2, 2, c.m('chr', 4)) }
  c.k = k
}
// The end of the needle, the part that must never be hidden.
function tip(g, v) {
  if (g.kind === 'ribbon') { const [x, y, w] = g.win; return [rd(x + 7 + (w - 15) * v), y + 4] }
  if (g.kind === 'vert') { const [x, y, , h] = g.win; return [x + 5, rd(y + h - 5 - (h - 10) * v)] }
  const { cx, cy, r, a0 = -120, a1 = 120 } = g, [dx, dy] = dir(a0 + (a1 - a0) * v), L = (g.len || r - 6) - 1; return [rd(cx + dx * L), rd(cy + dy * L)]
}

// ---- lamps -----------------------------------------------------------------------------------
const LENS = { red: ['red', 3, 0], amber: ['amb', 6, 0], green: ['green', 3, 0], white: ['trim', 5, 0] }
const LENS_W = 21, LENS_H = 17
function lensShape(kind, x, y) { return kind === 'round' ? ell(x + 10, y + 8, 10, 8) : rrect(x, y, LENS_W, LENS_H, kind === 'square' ? 2 : 6) }
function lens(c, x, y, pic, colour, on, kind = 'pill') {
  const k = c.k; c.cls('lamp'); const f = lensShape(kind, x, y)
  if (on) { const [m, i] = LENS[colour]; c.fill(f, R[m][i]); c.fill(diff(f, shape(x, y, x + 20, y + 16, (u, v) => f.test(u, v - 1))), R[m][Math.min(R[m].length - 1, i + 1)]); icon(c, pic, x + 4, y + 3, colour === 'white' ? R.graph[1] : R[m][0]) }
  else { c.fill(f, c.night ? R.rubber[0] : R.graph[0]); c.fill(diff(f, shape(x, y, x + 20, y + 16, (u, v) => f.test(u, v + 1))), c.m('graph', 3)); icon(c, pic, x + 4, y + 3, c.night ? R.graph[2] : R.graph[3]) }
  c.k = k
}

// ---- wheels ----------------------------------------------------------------------------------
// R radius, t rim thickness, k flatness (1 is seen face on), spokes in degrees from the top, hub radius.
function wheel(c, s, ang, cx, cy) {
  const { R: Rr, t = 11, k = 1, spokes = [90, 180, 270], sw = 9, taper = 0.7, hub = 20, mat = 'rubber', sm = mat, hm = mat, base = 0, marks = [], hk = Math.max(k, .6), ribs = 0 } = s
  const keep = c.k; c.cls('wheel')
  const at = (a, r) => { const q = a * RAD; return [cx + r * Math.sin(q), cy - r * Math.cos(q) * k] }
  for (const q of spokes) {
    const [a, off = 0] = Array.isArray(q) ? q : [q], A = a + ang, [x1, y1] = at(A + off, Rr - 1), [x0, y0] = at(A, hub * .3), L = Math.hypot(x1 - x0, y1 - y0), nx = -(y1 - y0) / L, ny = (x1 - x0) / L
    const w0 = sw / 2, w1 = sw * taper / 2, f = poly([[x0 + nx * w0, y0 + ny * w0], [x1 + nx * w1, y1 + ny * w1], [x1 - nx * w1, y1 - ny * w1], [x0 - nx * w0, y0 - ny * w0]])
    const up = ny < 0 || (ny === 0 && nx < 0) ? 1 : -1
    f.scan(c, (x, y) => { const e = ((x - x0) * nx + (y - y0) * ny) * up / (sw / 2); c.set(x, y, c.m(sm, (s.sb ?? 3) + (e > .35 ? 2 : e < -.4 ? -1 : 0))) })
    if (s.holes) for (const h of s.holes) { const [hx, hy] = at(A, hub + (Rr - hub) * h); c.disc(rd(hx), rd(hy), 2, c.m(sm, 0)) }
  }
  shape(cx - Rr - t, cy - Rr * k - t, cx + Rr + t, cy + Rr * k + t, () => true).scan(c, (x, y) => {
    const u = x - cx, v = (y - cy) / k, r = Math.hypot(u, v); if (r < 2) return
    const gx = u / r, gy = v / r / k, g = Math.hypot(gx, gy), T = t * (k < .8 ? 1 - .25 * Math.abs(gy) / g : 1), d = (r - Rr) / g, q = d / (T / 2); if (sn(Math.abs(q)) > 1) return
    const l = (gx * LX + gy * LY) / g * q; let tone = base + (l > .55 ? 5 : l > .15 ? 4 : l > -.35 ? 3 : 2)
    if (marks.length || ribs) { let a = Math.atan2(u, -v) / RAD - ang; const w = 100 / Rr
      for (const m of marks) if (Math.abs(((a - m) % 360 + 540) % 360 - 180) < w) tone = base + (tone > base + 3 ? 2 : 1)
      if (ribs && q < 0) { a = (a % ribs + ribs) % ribs; if (a < 260 / Rr) tone -= 1 } }
    c.set(x, y, c.m(mat, tone))
  })
  if (s.pad) { const [pw, ph, pr] = s.pad, a = ang * RAD, co = Math.cos(a), si = Math.sin(a), f = rrect(-pw / 2, -ph / 2, pw, ph, pr)
    c.form(shape(cx - pw, cy - pw, cx + pw, cy + pw, (x, y) => { const u = x - cx, v = (y - cy) / hk; return f.test(Math.floor(sn(u * co + v * si)), Math.floor(sn(-u * si + v * co))) }), hm, 2, { t: [[2, 2], [4, 1]] }) }
  else if (hub) { c.form(ell(cx, cy, hub, hub * hk), hm, 2, { t: [[2, 2], [5, 1]] }); if (s.cap) c.form(ell(cx, cy - 1, hub * .55, hub * .55 * hk), s.cap, 3, { t: [[2, 2]] }) }
  if (s.knob != null) { const [x, y] = at(s.knob + ang, Rr); knob(c, rd(x), rd(y) - 3, 8, 'rubber', { cls: 'wheel' }) }
  c.k = keep
}
// A round tube along a path, lit from the upper left; each point is [x, y].
function tube(c, pts, w, mat, base = 0, o = {}) {
  const k = c.k, h = w / 2, near = new Map(); if (o.cls) c.cls(o.cls)
  for (let i = 1; i < pts.length; i++) {
    const [ax, ay] = pts[i - 1], [bx, by] = pts[i], dx = bx - ax, dy = by - ay, L2 = dx * dx + dy * dy || 1, L = Math.sqrt(L2), first = i === 1 && !o.round, last = i === pts.length - 1 && !o.round
    const x0 = Math.max(0, Math.floor(Math.min(ax, bx) - h)), x1 = Math.min(c.w - 1, Math.ceil(Math.max(ax, bx) + h)), y0 = Math.max(0, Math.floor(Math.min(ay, by) - h)), y1 = Math.min(c.h - 1, Math.ceil(Math.max(ay, by) + h))
    for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) {
      let t = ((x - ax) * dx + (y - ay) * dy) / L2; if ((first && t * L < -.6) || (last && (t - 1) * L > .6)) continue
      t = t < 0 ? 0 : t > 1 ? 1 : t; const ex = x - ax - dx * t, ey = y - ay - dy * t, d = Math.sqrt(ex * ex + ey * ey); if (d > h + 1e-6) continue
      const i = y * c.w + x, e = near.get(i); if (!e || d < e[0] - 1e-6) near.set(i, [d, ex, ey])
    }
  }
  for (const [i, [d, ex, ey]] of near) { const l = sn((ex * LX + ey * LY) / h); c.set(i % c.w, Math.floor(i / c.w), c.m(mat, base + (l > .5 ? 5 : l > .1 ? 4 : l > -.4 ? 3 : 2))) }
  c.k = k
}
// Smooth a path through its points.
function curve(pts, n = 8) {
  const out = []; for (let i = 0; i < pts.length - 1; i++) { const a = pts[Math.max(0, i - 1)], b = pts[i], d = pts[i + 1], e = pts[Math.min(pts.length - 1, i + 2)]
    for (let j = 0; j < n; j++) { const t = j / n, f = q => .5 * (2 * b[q] + (d[q] - a[q]) * t + (2 * a[q] - 5 * b[q] + 4 * d[q] - e[q]) * t * t + (3 * b[q] - a[q] - 3 * d[q] + e[q]) * t * t * t); out.push(b.map((_, q) => f(q))) } }
  out.push(pts[pts.length - 1]); return out
}
module.exports = { tube, curve, screw, plate, recess, vent, roundVent, bezel, knob, toggle, button, slider, tray, seam, paper, tear, dent, crack, dialFace, needle, tip, lens, LENS_W, LENS_H, wheel, dir, FACES, step }

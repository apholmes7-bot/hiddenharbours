'use strict'
// Whole pixels, flat tones, one closed palette. Each pixel also carries a part class,
// so two dashes can be compared by shape with their colours taken away.
const zlib = require('node:zlib')
const hex = h => parseInt(h.replace('#', ''), 16)
const RAMP = {
  // From the boats' instruments (docs/art/helm-instruments/helmpx.py).
  graph: ['#12171b', '#1b2228', '#28323a', '#3a4750', '#4f5e68', '#6b7c86'],
  chr: ['#1e242a', '#3a454d', '#647079', '#9fb0b6', '#cdd9db', '#eff6f6'],
  red: ['#2a0b08', '#6e1f16', '#b3372a', '#e0554a', '#ff6f5c', '#ffb2a6'],
  green: ['#0e3a22', '#1c6a3b', '#2f9e57', '#66d585'],
  amb: ['#201604', '#2b1d04', '#4a3305', '#8a6a2c', '#c7942f', '#e6b53f', '#ffc247', '#ffd77a', '#ffe0a0'],
  paper: ['#8a6f4e', '#b49a74', '#d8c39a', '#e9dcbc', '#f3ead2'],
  wood: ['#241a10', '#38271a', '#4d3722', '#63472c', '#7a5a3a', '#916c46'],
  pop: ['#e07b27', '#e8b23a', '#2ba39a', '#f4d58d', '#e8eef0', '#a7b0b3', '#3a1712', '#142a1c', '#33270e', '#dfe8ea'],
  sea: ['#0b1620', '#16242e', '#1e3a4c', '#2f6079', '#4a8aa6']
}
// Added ramps. Each is a material or a paint of the vehicle rigs, named after where it stands there.
const ADDED = {
  iron: ['#111216', '#1c1e23', '#2a2d33', '#3a3e46', '#4d525a', '#636970'],        // IRON, all road rigs
  rubber: ['#121417', '#191c20', '#22262b', '#2c3137', '#383e45', '#464d55'],      // RUBBER, all road rigs
  plastic: ['#1c1f23', '#24282d', '#2e3338', '#3a4046', '#474e55', '#565e66'],     // PLASTIC, sedan rig
  cloth: ['#23262b', '#2e3238', '#3a3f46', '#484e56', '#575e67', '#686f79'],       // CLOTH, all road rigs
  galv: ['#565b5f', '#6d7276', '#868b8f', '#a0a5a8', '#bbbfc1', '#d6d9da'],        // GALV, all road rigs
  trim: ['#8c928c', '#a6aaa2', '#bfc2b9', '#d5d8cf', '#e7e9e0', '#f3f4ec'],        // TRIM, all road rigs
  shingle: ['#4c463f', '#5d564c', '#6f665a', '#82786a', '#968b7b', '#a99d8c'],     // greyShingle, work fleet
  sage: ['#3a4636', '#4a5843', '#5c6b52', '#718063', '#889777', '#a1ae90'],        // sage, work fleet
  slate: ['#33454a', '#43585d', '#556d72', '#6a848a', '#849ea3', '#a3b9bd'],       // blue, work fleet
  cream: ['#7c7462', '#978e79', '#b1a891', '#c8bfa7', '#dbd3bb', '#ebe4cd']        // TRIM, tractor rig
}
const R = {}
for (const [k, v] of Object.entries({ ...RAMP, ...ADDED })) R[k] = v.map(hex)
// Pale ramps have no dark end of their own; their night steps go on down through these rig tones.
const DEEP = { galv: ['#2e3338', '#3a4046'], trim: ['#3a4046', '#565b5f'], shingle: ['#4c463f', '#4c463f'],
  sage: ['#22262b', '#2e3338'], slate: ['#1b2228', '#28323a'], cream: ['#3a3e46', '#5d564c'], paper: ['#38271a', '#4d3722'] }
const PAL = new Set(Object.values(R).flat())
const addPaint = (name, ramp) => { R[name] = ramp.map(hex); R[name].forEach(c => PAL.add(c)) }

const CLS = { none: 0, body: 1, wheel: 2, dial: 3, vent: 4, switch: 5, tray: 6, screen: 7, lamp: 8 }
const SNAP = 1048576
const sn = v => Math.round(v * SNAP) / SNAP
const rd = v => Math.floor(sn(v) + 0.5)
const RAD = Math.PI / 180
const LX = -0.6 / Math.hypot(0.6, 0.72), LY = -0.72 / Math.hypot(0.6, 0.72)

class Cv {
  constructor(w, h, state = 'day') {
    this.w = w; this.h = h; this.state = state; this.night = state === 'night'
    this.p = new Int32Array(w * h).fill(-1); this.c = new Uint8Array(w * h); this.k = CLS.body
  }
  cls(name) { this.k = CLS[name]; return this }
  // material tone for this state: night is two steps down the same ramp, as in the vehicle rigs
  m(mat, i) {
    const r = R[mat]; if (!r) throw Error('No ramp ' + mat)
    i = Math.max(0, Math.min(r.length - 1, i))
    if (!this.night) return r[i]
    i -= 2
    if (i >= 0) return r[i]
    const d = DEEP[mat]
    return d ? hex(d[Math.max(0, i + 2)]) : r[0]
  }
  set(x, y, col) {
    if (x < 0 || y < 0 || x >= this.w || y >= this.h) return
    const i = y * this.w + x; this.p[i] = col; this.c[i] = col < 0 ? 0 : this.k
  }
  get(x, y) { return x < 0 || y < 0 || x >= this.w || y >= this.h ? -1 : this.p[y * this.w + x] }
  rect(x, y, w, h, col) { for (let v = y; v < y + h; v++) for (let u = x; u < x + w; u++) this.set(u, v, col) }
  rr(x, y, w, h, r, col) { this.fill(rrect(x, y, w, h, r), col) }
  fill(f, col) { f.scan(this, (x, y) => this.set(x, y, col)) }
  disc(cx, cy, r, col) { this.fill(ell(cx, cy, r, r), col) }
  ring(cx, cy, ro, ri, col) { this.fill(diff(ell(cx, cy, ro, ro), ell(cx, cy, ri, ri)), col) }
  line(x0, y0, x1, y1, w, col) { this.fill(bar(x0, y0, x1, y1, w), col) }
  poly(pts, col) { this.fill(poly(pts), col) }
  // A lit solid: light on the top and left edges, shade on the bottom and right.
  // t: [[depth, tone step]...] from the top edge; b, l, r: edge widths; bands: tone steps by depth.
  form(f, mat, base, o = {}) {
    const { t = [[2, 2], [4, 1]], b = 2, l = 1, r = 1, bands = [] } = o
    const { w, h } = this, M = new Uint8Array(w * h); let any = [w, h, 0, 0]
    f.scan(this, (x, y) => { M[y * w + x] = 1; any = [Math.min(any[0], x), Math.min(any[1], y), Math.max(any[2], x), Math.max(any[3], y)] })
    const at = (x, y) => (x < 0 || x >= w ? 1 : y < 0 ? 0 : y >= h ? 1 : M[y * w + x])
    const run = (x, y, dx, dy, max) => { let n = 1; while (n <= max && at(x + dx * n, y + dy * n)) n++; return n }
    const tm = Math.max(0, ...t.map(q => q[0])), bm = Math.max(tm, ...bands.map(q => q[0]))
    for (let y = any[1]; y <= any[3]; y++) for (let x = any[0]; x <= any[2]; x++) {
      if (!M[y * w + x]) continue
      const u = run(x, y, 0, -1, bm + 1), rr = run(x, y, 1, 0, r + 1), ll = run(x, y, -1, 0, l + 1), dd = run(x, y, 0, 1, b + 1)
      let s = 0
      for (const [d, k] of bands) if (u > d) s = k
      if (rr <= r && u > 1) s -= 1
      else if (dd <= b && u > b) s -= 1
      else { const e = t.find(q => u <= q[0]); if (e) s = e[1]; else if (ll <= l) s += 1 }
      this.set(x, y, this.m(mat, base + s))
    }
    return this
  }
  // Take single pixels and checker centres out: they read as dots.
clean() {
    const { w, h, p } = this
    for (let pass = 0; pass < 6; pass++) {
      const hits = []
      for (let y = 0; y < h; y++) for (let x = 0, i = y * w; x < w; x++, i++) {
        const c = p[i]; if (c < 0 || (x && p[i - 1] === c) || (x < w - 1 && p[i + 1] === c) || (y && p[i - w] === c) || (y < h - 1 && p[i + w] === c)) continue
        const n = []; for (let dy = -1; dy < 2; dy++) for (let dx = -1; dx < 2; dx++) if (dx || dy) n.push(this.get(x + dx, y + dy))
        if (n.includes(c)) continue
        const cnt = new Map(); n.forEach(g => cnt.set(g, (cnt.get(g) || 0) + 1)); hits.push([i, [...cnt].sort((a, b) => b[1] - a[1] || b[0] - a[0])[0][0]])
      }
      for (const [i, v] of hits) { p[i] = v; if (v < 0) this.c[i] = 0 }
      if (!hits.length) break
    }
    return this
  }
  blit(s, x, y, sx = 0, sy = 0, w = s.w, h = s.h) {
    for (let v = 0; v < h; v++) for (let u = 0; u < w; u++) {
      const c = s.get(sx + u, sy + v); if (c < 0) continue
      const X = x + u, Y = y + v; if (X < 0 || Y < 0 || X >= this.w || Y >= this.h) continue
      this.p[Y * this.w + X] = c; this.c[Y * this.w + X] = s.c[(sy + v) * s.w + sx + u]
    }
    return this
  }
  cut(x, y, w, h) { const c = new Cv(w, h, this.state); return c.blit(this, 0, 0, x, y, w, h) }
}

// Shapes: a box to search and a test at the pixel's centre.
const shape = (x0, y0, x1, y1, test) => ({ x0, y0, x1, y1, test,
  scan(c, f) {
    for (let y = Math.max(0, Math.floor(y0)); y <= Math.min(c.h - 1, Math.ceil(y1)); y++)
      for (let x = Math.max(0, Math.floor(x0)); x <= Math.min(c.w - 1, Math.ceil(x1)); x++) if (test(x, y)) f(x, y)
  } })
const box = (x, y, w, h) => shape(x, y, x + w - 1, y + h - 1, (u, v) => u >= x && v >= y && u < x + w && v < y + h)
const rrect = (x, y, w, h, r) => { r = Math.min(r, w >> 1, h >> 1); return shape(x, y, x + w - 1, y + h - 1, (u, v) => {
  if (u < x || v < y || u >= x + w || v >= y + h) return false
  const dx = Math.max(x + r - u - 0.5, u + 0.5 - (x + w - r), 0), dy = Math.max(y + r - v - 0.5, v + 0.5 - (y + h - r), 0)
  return sn(dx * dx + dy * dy) <= r * r }) }
const ell = (cx, cy, a, b) => shape(cx - a, cy - b, cx + a, cy + b, (x, y) => sn((x - cx) ** 2 / ((a + .3) ** 2) + (y - cy) ** 2 / ((b + .3) ** 2)) <= 1)
const diff = (a, b) => shape(a.x0, a.y0, a.x1, a.y1, (x, y) => a.test(x, y) && !b.test(x, y))
const both = (a, b) => shape(a.x0, a.y0, a.x1, a.y1, (x, y) => a.test(x, y) && b.test(x, y))
const poly = pts => { const xs = pts.map(p => p[0]), ys = pts.map(p => p[1])
  return shape(Math.min(...xs) - 1, Math.min(...ys) - 1, Math.max(...xs) + 1, Math.max(...ys) + 1, (x, y) => {
    let on = false; const px = x + 0.4999, py = y + 0.4999
    for (let i = 0, j = pts.length - 1; i < pts.length; j = i++) {
      const [xi, yi] = pts[i], [xj, yj] = pts[j]
      if ((yi > py) !== (yj > py) && px < sn((xj - xi) * (py - yi) / (yj - yi) + xi)) on = !on
    } return on }) }
// A bar with square ends, w wide, between two points.
const bar = (x0, y0, x1, y1, w) => { const dx = x1 - x0, dy = y1 - y0, L = Math.hypot(dx, dy) || 1
  return shape(Math.min(x0, x1) - w, Math.min(y0, y1) - w, Math.max(x0, x1) + w, Math.max(y0, y1) + w, (x, y) => {
    const a = sn(((x - x0) * dx + (y - y0) * dy) / L), e = sn(Math.abs((x - x0) * dy - (y - y0) * dx) / L)
    return a >= -0.5 && a <= L + 0.5 && e <= w / 2 }) }
// The band's silhouette under a top edge given as points; smooth or straight between them.
const prof = (pts, smooth = true) => x => {
  if (x <= pts[0][0]) return pts[0][1]
  for (let i = 1; i < pts.length; i++) if (x <= pts[i][0]) {
    const [a, b] = pts[i - 1], [c, d] = pts[i]; let k = (x - a) / (c - a); if (smooth) k = k * k * (3 - 2 * k)
    return rd(b + (d - b) * k)
  }
  return pts[pts.length - 1][1]
}
const under = (top, x0, x1, bot = 144) => { const f = typeof top === 'function' ? top : () => top, g = typeof bot === 'function' ? bot : () => bot
  return shape(x0, 0, x1 - 1, 143, (x, y) => x >= x0 && x < x1 && y >= f(x) && y < g(x)) }

const u32 = n => { const b = Buffer.alloc(4); b.writeUInt32BE(n >>> 0); return b }
const chunk = (t, d) => { const b = Buffer.concat([Buffer.from(t), d]); return Buffer.concat([u32(d.length), b, u32(zlib.crc32(b))]) }
function png(c, n = 1) {
  const W = c.w * n, H = c.h * n, out = Buffer.alloc((W * 4 + 1) * H)
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    const v = c.p[Math.floor(y / n) * c.w + Math.floor(x / n)]; if (v < 0) continue
    const o = y * (W * 4 + 1) + 1 + x * 4; out[o] = v >> 16; out[o + 1] = v >> 8 & 255; out[o + 2] = v & 255; out[o + 3] = 255
  }
  return Buffer.concat([Buffer.from('89504e470d0a1a0a', 'hex'), chunk('IHDR', Buffer.concat([u32(W), u32(H), Buffer.from([8, 6, 0, 0, 0])])),
    chunk('IDAT', zlib.deflateSync(out, { level: 9 })), chunk('IEND', Buffer.alloc(0))])
}
// Reads back the PNGs this file writes (RGBA, filter 0).
function unpng(b) {
  const w = b.readUInt32BE(16), h = b.readUInt32BE(20), c = new Cv(w, h); let o = 8; const d = []; c.badAlpha = 0
  if (b.toString('latin1', 1, 4) !== 'PNG') throw Error('Not a picture (a pointer?)')
  while (o < b.length) { const n = b.readUInt32BE(o); if (b.toString('latin1', o + 4, o + 8) === 'IDAT') d.push(b.subarray(o + 8, o + 8 + n)); o += n + 12 }
  const r = zlib.inflateSync(Buffer.concat(d))
  for (let y = 0; y < h; y++) { if (r[y * (w * 4 + 1)]) throw Error('Unexpected PNG filter'); for (let x = 0; x < w; x++) {
    const i = y * (w * 4 + 1) + 1 + x * 4, a = r[i + 3]; if (a && a !== 255) c.badAlpha++
    if (a) c.set(x, y, r[i] << 16 | r[i + 1] << 8 | r[i + 2]) } }
  return c
}
module.exports = { Cv, R, ADDED, PAL, CLS, addPaint, hex, sn, rd, RAD, LX, LY, box, rrect, ell, diff, both, poly, bar, prof, under, shape, png, unpng }

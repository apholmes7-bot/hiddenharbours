'use strict';
// px: the pixel canvas, the closed palette and the PNG reader and writer behind the helm dashes.
// The primitives and the shared ramps are those of docs/art/helm-instruments/helmpx.py, copied, so a
// dash and an instrument are drawn by the same hand. Every pixel is one flat colour; alpha is 0 or 255.
const fs = require('fs'), path = require('path'), zlib = require('zlib');

const hx = (h) => parseInt(h.slice(1), 16);
const R = (s) => s.split(' ').map((c) => hx('#' + c));
const rgb = (c) => [(c >> 16) & 255, (c >> 8) & 255, c & 255];
const mk = (r, g, b) => (r << 16) | (g << 8) | b;
const hex = (c) => '#' + c.toString(16).padStart(6, '0');

// ---- the shared ramps (helmpx.py) ----------------------------------------------------------------
const P = {
  GRAPH: R('12171b 1b2228 28323a 3a4750 4f5e68 6b7c86'),
  STEEL: R('232a30 39434b 556069 7a8892 9db0b8'),
  RUBBER: R('0b0e11 11161a 1a2126 252e35 333f47 42505a'),
  GOLD: R('7a5a1c a8842a e0b13a'),
  CHR: R('1e242a 3a454d 647079 9fb0b6 cdd9db eff6f6'),
  RED: R('2a0b08 6e1f16 b3372a e0554a ff6f5c ffb2a6'),
  GREEN: R('0e3a22 1c6a3b 2f9e57 66d585'),
  BRASS: R('5f4715 8a6a22 b98f2f dbb043 efc85a'),
  CORK: R('786a46 94855a ac9c6c c0b082 d2c393 e0d3a8'),
  WOOD: R('241a10 38271a 4d3722 63472c 7a5a3a 916c46'),
  AMB: R('201604 2b1d04 4a3305 8a6a2c c7942f e6b53f ffc247 ffd77a ffe0a0'),
  LCD: R('1c2119 3a4436 54604f 7f8a78 aeb6a6 cbd2c4'),
  PHO: R('020a07 05130d 0b2a1b 1d5a3c 3f9068 6bf0a0 d6ffe6'),
  SEA: R('0b1620 16242e 1e3a4c 2f6079 4a8aa6'),
  PAPER: R('8a6f4e b49a74 d8c39a e9dcbc f3ead2'),
  WATER: R('4a8aa6 7fb0c4 a9c7d4 cfe2e8'),
  TANK: R('3f120d 7c2a20 a8322a c0392b d9584a ef8a7a'),
  WHT: R('8f9a99 aab4b2 c6cfcb dde4de eef2ec fbfdfa'),
  LITEF: R('e7ece3 c2cabf 1a2226 5c6b6a c23a2b 2a343a'),
  ECHO: R('2f6079 4a8aa6 2f9e57 e8b23a e07b27 c0392b 6e1f16'),
  PLATE: [mk(40, 46, 52), mk(20, 24, 28), mk(22, 26, 30), mk(8, 10, 12), mk(62, 70, 78), mk(30, 30, 30)],
  POP: R('e07b27 e8b23a 2ba39a f4d58d e8eef0 a7b0b3 3a1712 142a1c 33270e dfe8ea 140f08 b9f0c8'),
};

// ---- the added ramps: what a dash is made of. Each is a ramp the hull rigs or the older dashes already
// use, value for value where one exists. ---------------------------------------------------------------
const M = {
  PLANK: R('4f4130 665540 7d6950 937d60 a89172 b9a384 c8b496'),   // scrubbed boards (the dory's own)
  OAK: R('4b3925 675030 846940 a18453 b99b67 ccb17d ddc695'),     // oak rail and rail cap
  OILED: R('33271b 473627 5e4630 6b4f35 8a6a48 9a7853 a98352'),   // oiled wood
  JOIN: R('2e2016 4a3423 6a4c30 8a6840 a98656 c4a474'),           // varnished joinery, every big wheelhouse
  MAHOG: R('241a10 38271a 4d3722 63472c 7a5a3a 916c46 ab855a'),   // the old dash's dark wood frame
  VARN: R('3a1c0e 57290f 7c3d17 9c5522 b97032 d2924e e6b878'),    // bright varnish
  TEAK: R('3f2814 54351d 6c4626 855a31 9c6e40 b28553'),           // the yachts' teak
  DTEAK: R('2e1d10 432b16 5a3a1e 714a27 8a5c31 a4703c'),          // dark teak joinery
  GEL: R('7f8b8d 98a4a5 b6c0bf cdd6d3 e2e8e3 f2f5ef fcfdf8'),     // moulded white gelcoat
  GREYG: R('5f6a6c 78868a 8c9a9b 9dabab b0bcba c5cecb dbe1dc'),   // the sport skiffs' smooth grey
  CREAMH: R('8f8672 a89c80 c2b79c d8cdb4 eae0c8 f4ecd8'),         // cream-painted house
  DECKG: R('5f655f 767c73 8d9289 a2a79d b6bbb0 c8ccc2'),          // grey non-skid
  WORKG: R('33393f 444c53 586169 6d777f 848e95 9ca5aa b5bcbf'),   // workboat grey paint
  ALLOY: R('3a4148 565f66 7a858c 9fabb1 c3ced2 e6edee'),          // bare alloy, stainless
  SAGE: R('2b3a36 3a4d47 4d635b 628074 7b998c 98b2a5'),           // wheelhouse green paint
  STEELG: R('2c373b 3d4b50 536368 697b80 82949a 9eafb3'),         // painted steel, blue-grey
  RUSTP: R('4a2114 6f3219 96481f b9642e'),                        // primer and rust
  OXIDE: R('3e1610 5a2218 7a3022 96402c a8452f bd5d45 d07c63'),   // red oxide
  LEATH: R('6e5f4c 8a7a62 a69378 c0ac8d d6c4a4 e8d9bd'),          // tan leather
  BLANKET: R('3f1a1c 5e2626 7f3430 9c4a3e b96a58'),               // the helm chairs and settees
  LINO: R('22302c 30423c 42574f 577067 6f887e'),                  // green deck lino
  IRON: R('171b21 232a32 333c46 465260 5c6a79'),                  // the dark instrument top
  BLACKG: R('15181c 1f2429 2b3138 3b434b 515b64 6f7b85'),         // gloss black panel
  CARBON: R('1a1d20 262a2e 33383d 454c52 5d666d'),                // dark sport liner
  TUBEO: R('5f2412 833218 a8441f c65a2b dd7644 ee9464 f8b48c'),   // orange collar
  TUBEG: R('33383d 484c51 5f6469 73777c 8b9095 a5a9ad c0c4c7'),   // grey collar
  SAFE: R('7a2a14 a63a18 cf5320 e8722e f39a52'),                  // signal orange
  ROPE: R('6f6040 8d7b53 a99567 c3af7f d7c699'),
  RUSTR: R('4a100e 7c1a15 a8241b cf3626 e2573c'),                 // tank and breaker red
  TEAL: R('0d3f3c 14554e 1c7367 2ba39a 49b8aa'),
  NAVY: R('0e1526 172644 223764 2f4c88 4166ac'),
  GLASS: R('16333c 24505a 3a7680 5fa3a6 8fc9c4'),                 // windscreen glass
  STONE: R('6d7270 868b88 a0a5a1 bac0ba d3d8d1'),                 // the grey sealed top
  CARPET: R('2b333d 3a4450 4a5665 5c6b7c 73849a'),
  OCHRE: R('5c4a1e 7a6228 987c34 b59644 cdae5a dec274 ead492'),
  KNOBW: R('4a2f16 6f4823 8f5f2e b57f3e d59f56'),                 // the wooden wheel knob
  PLY: R('392c1d 5a4532 6b543b 796848 8c7a56 b39d75'),              // the plywood the cabins are lined with, as the cabin rig draws it
  ICE: R('0a2632 0f4a63 1d7fa8 3aa8d4 6fccef'),                   // cool instrument glow
  PINET: R('1d1610 281f16 362a1e 42331f 4e3d2b 5d4a35'),          // tarred inside
};

// ---- the panel's light, as closed ramps -----------------------------------------------------------------
// N: the board after dark. L1, L2: the board in the near and far reach of the amber panel lamp.
// Every ramp colour has exactly these three partners, so the palette stays a list.
const cl = (v) => Math.max(0, Math.min(255, Math.round(v)));
const fN = (c) => { const [r, g, b] = rgb(c); return mk(cl(r * 0.27 + 4), cl(g * 0.30 + 5), cl(b * 0.36 + 9)); };
const fL1 = (c) => { const [r, g, b] = rgb(c); return mk(cl(r * 0.80 + 22), cl(g * 0.62 + 10), cl(b * 0.38 + 2)); };
const fL2 = (c) => { const [r, g, b] = rgb(c); return mk(cl(r * 0.55 + 12), cl(g * 0.47 + 6), cl(b * 0.38 + 4)); };
const NIGHT = new Map(), LAMP1 = new Map(), LAMP2 = new Map(), PALETTE = new Set(), BASE = new Set();
function admit(c) {
  if (BASE.has(c)) return c;
  BASE.add(c); const n = fN(c), a = fL1(c), b = fL2(c);
  NIGHT.set(c, n); LAMP1.set(c, a); LAMP2.set(c, b);
  for (const v of [c, n, a, b]) PALETTE.add(v);
  return c;
}
for (const t of [P, M]) for (const k of Object.keys(t)) t[k].forEach(admit);

// wet: the same board under spray, one step down its own ramp (no new colour)
const WETMAP = new Map(), LOOSE = new Set(['ECHO', 'POP', 'PLATE', 'LITEF']);      // lists of single colours, not ramps
for (const t of [M, P]) for (const k of Object.keys(t)) if (!LOOSE.has(k)) t[k].forEach((c, i) => { if (!WETMAP.has(c)) WETMAP.set(c, t[k][Math.max(0, i - 1)]); });

// ---- light and rounding (helmpx.py) ----------------------------------------------------------------------
const SNAP = 1048576;
const snap = (v) => Math.round(v * SNAP) / SNAP;
const rs = (v) => Math.floor(snap(v) + 0.5);
const LN = Math.hypot(0.60, 0.72), LIGHT = [-0.60 / LN, -0.72 / LN];
const lit = (nx, ny) => 0.5 + 0.5 * (nx * LIGHT[0] + ny * LIGHT[1]);
const step = (ramp, t) => ramp[Math.min(ramp.length - 1, Math.floor(snap(Math.max(0, Math.min(1, t)) * ramp.length)))];
function lcg(seed) { let s = seed >>> 0; return () => { s = (Math.imul(s, 1103515245) + 12345) >>> 0; return ((s >>> 8) & 0xffff) / 65536; }; }

const CLS = { none: 0, post: 1, cheek: 2, housing: 3, wheel: 4, lever: 5, switch: 6, blank: 7 };

class Canvas {
  constructor(w, h) { this.w = w | 0; this.h = h | 0; this.a = new Int32Array(this.w * this.h).fill(-1); this.k = new Uint8Array(this.w * this.h); this.cls = 0; this.clipR = null; }
  // everything drawn inside f is counted as this part class
  as(name, f) { const p = this.cls; this.cls = CLS[name]; f(); this.cls = p; return this; }
  clip(x, y, w, h, f) { x = Math.floor(x) + (this.ox || 0); y = Math.floor(y); const p = this.clipR; this.clipR = [x, y, x + w, y + h]; f(); this.clipR = p; return this; }
  px(x, y, c) {
    x = rs(x) + (this.ox || 0); y = rs(y); if (x < 0 || y < 0 || x >= this.w || y >= this.h) return;
    const q = this.clipR; if (q && (x < q[0] || y < q[1] || x >= q[2] || y >= q[3])) return;
    const i = y * this.w + x; if (c == null) { this.a[i] = -1; this.k[i] = 0; } else { this.a[i] = c; this.k[i] = this.cls; }
  }
  get(x, y) { return x < 0 || y < 0 || x >= this.w || y >= this.h ? -1 : this.a[y * this.w + x]; }
  rect(x, y, w, h, c) {
    x += this.ox || 0; let x0 = Math.max(0, Math.floor(x)), y0 = Math.max(0, Math.floor(y)), x1 = Math.min(this.w, Math.floor(x) + Math.floor(w)), y1 = Math.min(this.h, Math.floor(y) + Math.floor(h));
    const q = this.clipR; if (q) { x0 = Math.max(x0, q[0]); y0 = Math.max(y0, q[1]); x1 = Math.min(x1, q[2]); y1 = Math.min(y1, q[3]); }
    if (x1 <= x0) return;
    for (let v = y0; v < y1; v++) { this.a.fill(c == null ? -1 : c, v * this.w + x0, v * this.w + x1); this.k.fill(c == null ? 0 : this.cls, v * this.w + x0, v * this.w + x1); }
  }
  static inset(v, h, r) { if (v < r) { const d = r - v; return r - Math.floor(Math.sqrt(Math.max(0, r * r - d * d))); } if (v >= h - r) { const d = v - (h - r) + 1; return r - Math.floor(Math.sqrt(Math.max(0, r * r - d * d))); } return 0; }
  rrect(x, y, w, h, r, c) { r = Math.max(0, Math.min(r, Math.floor(Math.min(w, h) / 2))); for (let v = 0; v < h; v++) { const i = Canvas.inset(v, h, r); this.rect(x + i, y + v, w - 2 * i, 1, c); } }
  circle(cx, cy, r, c) { cx = rs(cx); cy = rs(cy); for (let d = -r; d <= r; d++) { const e = Math.floor(Math.sqrt(Math.max(0, r * r - d * d))); this.rect(cx - e, cy + d, 2 * e + 1, 1, c); } }
  ellipse(cx, cy, a, b, c) { for (let d = -Math.ceil(b); d <= b; d++) { const e = Math.floor(snap(a * Math.sqrt(Math.max(0, 1 - (d * d) / (b * b))))); if (e > 0) this.rect(rs(cx) - e, rs(cy) + d, 2 * e + 1, 1, c); } }
  ring(cx, cy, ro, ri, c) { for (let d = -ro; d <= ro; d++) { const xo = Math.floor(Math.sqrt(ro * ro - d * d)); if (Math.abs(d) < ri) { const xi = Math.floor(Math.sqrt(ri * ri - d * d)); this.rect(cx - xo, cy + d, xo - xi, 1, c); this.rect(cx + xi + 1, cy + d, xo - xi, 1, c); } else this.rect(cx - xo, cy + d, 2 * xo + 1, 1, c); } }
  // a disc (or ring, ri >= 0) whose every pixel is one step of a ramp under the fixed light; no lone tone
  disc(cx, cy, r, ramp, o) {
    o = o || {}; const ri = o.ri == null ? -1 : o.ri, lo = o.lo || 0, hi = o.hi == null ? 1 : o.hi, bowl = !!o.bowl, t = new Map(), K = (x, y) => (y + r + 2) * (4 * r + 8) + x + r + 2;
    for (let dy = -r; dy <= r; dy++) { const e = Math.floor(Math.sqrt(Math.max(0, r * r - dy * dy))); for (let dx = -e; dx <= e; dx++) {
      const d = snap(Math.hypot(dx, dy)); if (ri >= 0 && d <= ri + 0.5 && Math.floor(Math.sqrt(Math.max(0, ri * ri - dy * dy))) >= Math.abs(dx)) continue;
      const l = d < 0.5 ? 0.5 : lit(dx / d, dy / d); t.set(K(dx, dy), [dx, dy, step(ramp, lo + (hi - lo) * (bowl ? 1 - l : l))]); } }
    for (let n = 0; n < 2; n++) for (const e of [...t.values()]) { const c = {}; let same = false; for (let j = -1; j < 2; j++) for (let i = -1; i < 2; i++) if (i || j) { const q = t.get(K(e[0] + i, e[1] + j)); if (q) { if (q[2] === e[2]) same = true; c[q[2]] = (c[q[2]] || 0) + 1; } } if (!same) { let b = null, m = 0; for (const z in c) if (c[z] > m) { m = c[z]; b = +z; } if (b != null) e[2] = b; } }
    for (const [dx, dy, c] of t.values()) this.px(cx + dx, cy + dy, c);
  }
  line(x0, y0, x1, y1, w, c) { const dx = x1 - x0, dy = y1 - y0, L = Math.max(1, Math.hypot(dx, dy)), n = Math.ceil(snap(L)), ux = -dy / L, uy = dx / L, hw = (w - 1) / 2; for (let i = 0; i <= n; i++) { const t = i / n; for (let j = -hw; j <= hw + 1e-9; j += 0.5) this.px(x0 + dx * t + ux * j, y0 + dy * t + uy * j, c); } }
  poly(pts, c) {
    let y0 = Infinity, y1 = -Infinity; for (const p of pts) { y0 = Math.min(y0, p[1]); y1 = Math.max(y1, p[1]); }
    for (let y = Math.floor(snap(y0)); y <= Math.ceil(snap(y1)); y++) { const yc = y + 0.5, xs = []; for (let i = 0; i < pts.length; i++) { const [ax, ay] = pts[i], [bx, by] = pts[(i + 1) % pts.length]; if ((ay <= yc && yc < by) || (by <= yc && yc < ay)) xs.push(snap(ax + (yc - ay) * (bx - ax) / (by - ay))); }
      xs.sort((a, b) => a - b); for (let i = 0; i + 1 < xs.length; i += 2) { const a = Math.ceil(xs[i] - 0.5), b = Math.floor(xs[i + 1] - 0.5); if (b >= a) this.rect(a, y, b - a + 1, 1, c); } }
  }
  blit(o, x, y, sx, sy, sw, sh) { x += this.ox || 0; sx = sx || 0; sy = sy || 0; sw = sw == null ? o.w : sw; sh = sh == null ? o.h : sh; for (let v = 0; v < sh; v++) { const ty = y + v; if (ty < 0 || ty >= this.h || sy + v < 0 || sy + v >= o.h) continue; for (let u = 0; u < sw; u++) { const tx = x + u; if (tx < 0 || tx >= this.w || sx + u >= o.w) continue; const c = o.a[(sy + v) * o.w + sx + u]; if (c >= 0) { const i = ty * this.w + tx; this.a[i] = c; this.k[i] = this.cls || o.k[(sy + v) * o.w + sx + u]; } } } return this; }
  crop(x, y, w, h) { const c = new Canvas(w, h); for (let v = 0; v < h; v++) for (let u = 0; u < w; u++) if (x + u >= 0 && y + v >= 0 && x + u < this.w && y + v < this.h) { c.a[v * w + u] = this.a[(y + v) * this.w + x + u]; c.k[v * w + u] = this.k[(y + v) * this.w + x + u]; } return c; }
  copy() { const c = new Canvas(this.w, this.h); c.a.set(this.a); c.k.set(this.k); return c; }
  map(f) { const c = this.copy(); for (let i = 0; i < c.a.length; i++) if (c.a[i] >= 0) c.a[i] = f(c.a[i], i % c.w, (i / c.w) | 0); return c; }
  // a lone pixel takes its neighbours' commonest colour; a pixel at the heart of a checker takes its sides'
  clean() {
    const { w, h, a } = this; const at = (x, y) => (x < 0 || y < 0 || x >= w || y >= h ? -1 : a[y * w + x]);
    for (let pass = 0; pass < 6; pass++) { let n = 0;
      for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const c = a[y * w + x]; if (c < 0) continue;
        const nb = [at(x - 1, y - 1), at(x, y - 1), at(x + 1, y - 1), at(x - 1, y), at(x + 1, y), at(x - 1, y + 1), at(x, y + 1), at(x + 1, y + 1)];
        if (!nb.includes(c)) { let b = nb[0], m = 0; for (const v of nb) { let q = 0; for (const z of nb) if (z === v) q++; if (q > m) { m = q; b = v; } } a[y * w + x] = b; if (b < 0) this.k[y * w + x] = 0; n++; }
        else if (nb[1] >= 0 && nb[1] !== c && nb[1] === nb[3] && nb[1] === nb[4] && nb[1] === nb[6] && nb[0] === c && nb[2] === c && nb[5] === c && nb[7] === c) { a[y * w + x] = nb[1]; n++; } }
      if (!n) break; }
    return this;
  }
  colours() { const s = new Set(); for (const c of this.a) if (c >= 0) s.add(c); return s; }
  rgba() { const b = Buffer.alloc(this.w * this.h * 4); for (let i = 0; i < this.a.length; i++) { const c = this.a[i]; if (c >= 0) { b[i * 4] = c >> 16; b[i * 4 + 1] = (c >> 8) & 255; b[i * 4 + 2] = c & 255; b[i * 4 + 3] = 255; } } return b; }
}

// ---- PNG ---------------------------------------------------------------------------------------------------
const CT = (() => { const t = new Uint32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c >>> 0; } return t; })();
const crc = (b) => { let c = 0xffffffff; for (const x of b) c = CT[(c ^ x) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
function encode(w, h, d) {
  const raw = Buffer.alloc(h * (w * 4 + 1)); for (let y = 0; y < h; y++) d.copy(raw, y * (w * 4 + 1) + 1, y * w * 4, (y + 1) * w * 4);
  const ch = (t, b) => { const o = Buffer.alloc(b.length + 12); o.writeUInt32BE(b.length, 0); o.write(t, 4, 'latin1'); b.copy(o, 8); o.writeUInt32BE(crc(o.subarray(4, 8 + b.length)), 8 + b.length); return o; };
  const H = Buffer.alloc(13); H.writeUInt32BE(w, 0); H.writeUInt32BE(h, 4); H[8] = 8; H[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), ch('IHDR', H), ch('IDAT', zlib.deflateSync(raw, { level: 9 })), ch('IEND', Buffer.alloc(0))]);
}
function decode(buf) {
  if (buf.length < 200 && buf.toString('latin1', 0, 7) === 'version') throw new Error('this PNG is a pointer: run git lfs pull');
  let p = 8, w = 0, h = 0, bd = 0, ct = 0, pal = null, trns = null; const id = [];
  while (p < buf.length) { const n = buf.readUInt32BE(p), t = buf.toString('latin1', p + 4, p + 8), b = buf.subarray(p + 8, p + 8 + n); p += n + 12;
    if (t === 'IHDR') { w = b.readUInt32BE(0); h = b.readUInt32BE(4); bd = b[8]; ct = b[9]; if (b[12]) throw new Error('interlaced'); } else if (t === 'PLTE') pal = b; else if (t === 'tRNS') trns = b; else if (t === 'IDAT') id.push(b); }
  const ch = { 0: 1, 2: 3, 3: 1, 4: 2, 6: 4 }[ct], bpp = Math.max(1, (ch * bd) >> 3), st = Math.ceil(w * ch * bd / 8), raw = zlib.inflateSync(Buffer.concat(id)), out = Buffer.alloc(w * h * 4); let prev = Buffer.alloc(st);
  for (let y = 0; y < h; y++) { const f = raw[y * (st + 1)], l = Buffer.from(raw.subarray(y * (st + 1) + 1, (y + 1) * (st + 1)));
    for (let i = 0; i < st; i++) { const a = i >= bpp ? l[i - bpp] : 0, b = prev[i], c = i >= bpp ? prev[i - bpp] : 0; let v = 0; if (f === 1) v = a; else if (f === 2) v = b; else if (f === 3) v = (a + b) >> 1; else if (f === 4) { const q = a + b - c, pa = Math.abs(q - a), pb = Math.abs(q - b), pc = Math.abs(q - c); v = pa <= pb && pa <= pc ? a : pb <= pc ? b : c; } l[i] = (l[i] + v) & 255; }
    prev = l;
    for (let x = 0; x < w; x++) { const o = (y * w + x) * 4; if (ct === 3) { const ix = bd === 8 ? l[x] : (l[(x * bd) >> 3] >> (8 - bd - ((x * bd) & 7))) & ((1 << bd) - 1); out[o] = pal[ix * 3]; out[o + 1] = pal[ix * 3 + 1]; out[o + 2] = pal[ix * 3 + 2]; out[o + 3] = trns && ix < trns.length ? trns[ix] : 255; } else if (ch >= 3) { out[o] = l[x * ch]; out[o + 1] = l[x * ch + 1]; out[o + 2] = l[x * ch + 2]; out[o + 3] = ch === 4 ? l[x * ch + 3] : 255; } else { out[o] = out[o + 1] = out[o + 2] = l[x * ch]; out[o + 3] = ch === 2 ? l[x * ch + 1] : 255; } } }
  return { w, h, d: out };
}
function toCanvas(img) { const c = new Canvas(img.w, img.h); for (let i = 0; i < c.a.length; i++) if (img.d[i * 4 + 3]) c.a[i] = mk(img.d[i * 4], img.d[i * 4 + 1], img.d[i * 4 + 2]); return c; }
const readCanvas = (f) => toCanvas(decode(fs.readFileSync(f)));

module.exports = { P, M, PALETTE, BASE, NIGHT, LAMP1, LAMP2, WETMAP, admit, hx, hex, rgb, mk, snap, rs, lit, step, lcg, LIGHT, CLS, Canvas, encode, decode, toCanvas, readCanvas };

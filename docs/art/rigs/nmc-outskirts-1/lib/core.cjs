'use strict';
/* core.cjs: the painter every rig in this folder draws with. A picture is a grid of palette numbers, never of free colours, so
   nothing can leave the ramps and a shadow is always "the same ramp, a step or two down". Node built-ins only.
   Screen rule of the whole region: 32 px a metre across, 20.57 px a metre north (sin 40), 24.51 px a metre up (cos 40). */
const zlib = require('zlib');
const PX = 32, GY = 32 * Math.sin(40 * Math.PI / 180), UZ = 32 * Math.cos(40 * Math.PI / 180);

// ---- ramps, dark to light. The greys, reds, glass and concretes are read off today's sheets so a new part sits beside an old one.
const RAMPS = {
  galv: ['525d62', '667075', '7e878a', '979c9d', 'a8adab', 'b3b7b5', 'bdc0bc', 'd0d2cc'],
  coat: ['4a2a27', '5c332c', '743f34', '8e5646', 'a06450', 'ab6b54', 'b4745d', 'c78872'],
  rust: ['4a2e22', '633a27', '7f4c2e', '9a6038', 'b27746'],
  char: ['272d30', '30383c', '3d4447', '484d4e', '525756', '5d6160', '6a6d6b', '7a7c78'],
  tar: ['4b4e4b', '5c5e5a', '6b6c67', '777872', '82827b', '8d8d85', '9a9990', 'a8a69b'],
  conc: ['555a55', '646963', '737871', '80857d', '8d9189', '9a9d93', 'a7a89c', 'b6b5a7'],
  asph: ['303536', '3a3f40', '454a4a', '4f5353', '595d5c', '646766', '717371', '7f807c'],
  grav: ['6d6454', '7e7461', '8d836f', '9b917c', 'a99f8a', 'b8ae99'],
  earth: ['4f3d2d', '65503a', '7b6247', '8f7354', 'a08261', 'b09270'],
  glass: ['1b2930', '233640', '2e4650', '3c5964', '51727c', '7398a0', 'a3c0c2', 'd0dfdb'],
  wood: ['33261d', '4a3728', '634a35', '7c5f44', '957654', 'ae8f69', 'c6aa82', 'dac49e'],
  grey: ['3b3f3f', '4e524f', '62655f', '777970', '8c8d82', 'a1a195', 'b7b6a8', 'cccaba'],
  cream: ['8c8468', 'a59d7d', 'beb694', 'd3cba9', 'e4ddbd', 'f1ecd3'],
  white: ['7d8887', '98a3a0', 'b1b9b4', 'c8cdc5', 'dbddd3', 'eceae0', 'f7f5ee'],
  red: ['3c1719', '561f20', '722b28', '8f3a31', 'ac4d3d', 'c56450'],
  green: ['1a2e27', '254236', '2e5240', '3b684f', '4d8062', '69997a', '8ab394'],
  leaf: ['2f4526', '3f5a2d', '526d34', '67833e', '7f984b', '9bae5f'],
  blue: ['1c2c40', '263d55', '304f6b', '3d6480', '517e99', '729db3', '9bbfcd'],
  navy: ['182338', '22314a', '2a3d53', '3a506a', '506882'],
  teal: ['12393d', '1a5054', '23696c', '378486', '58a2a2', '86c1bf'],
  patina: ['1f4446', '275052', '2d5b5d', '336466', '396c6e', '437778', '5a8f8f'],
  yell: ['5e4a1c', '7f6625', '9b812d', 'b99d3a', 'd2b750', 'e6d078'],
  oran: ['6b3414', '8d471b', 'b05f27', 'cc7b38', 'e09c58'],
  ink: ['14191d', '1d2429', '272f35', '343d43', '444d52'],
  water: ['2f7f95', '3c93a7', '4da5b6', '62b6c3', '7cc7cf', '9ad7da', 'bfe7e4'],
  snow: ['8399ab', '9fb3c1', 'bccad3', 'd5dfe3', 'e7edee', 'f5f7f4'],
  brick: ['4b2a24', '62362c', '7b4537', '8d5443', '9e6552'],
  // light, for the night pictures only: lamp-warm, tube-cool, and the letters of lit signs
  warm: ['2a1a14', '4a2c1a', '7d4d22', 'b8792f', 'e5a84a', 'f4cd7a', 'fdeab4'],
  tube: ['1f2b2b', '3c5350', '6c8d81', 'a2c4ae', 'cfe6c8', 'effae4'],
  sign: ['e04030', 'ff6a4c', 'fff2d8', 'ffd05a', '38d8c8', '5a9cff', 'ff5fa0'],
};
const NAMES = Object.keys(RAMPS), RGB = [null], ID = {}, RAMP_OF = [-1], STEP_OF = [-1];
for (const [r, n] of NAMES.entries()) { ID[n] = []; for (const [s, h] of RAMPS[n].entries()) { ID[n].push(RGB.length); RGB.push([parseInt(h.slice(0, 2), 16), parseInt(h.slice(2, 4), 16), parseInt(h.slice(4, 6), 16)]); RAMP_OF.push(r); STEP_OF.push(s); } }
/* c('galv', 3): one palette number; a step off either end is the end */
function c(name, step) { const a = ID[name]; if (!a) throw new Error('no ramp ' + name); return a[Math.max(0, Math.min(a.length - 1, step | 0))]; }
function stepBy(i, d) { return i ? c(NAMES[RAMP_OF[i]], STEP_OF[i] + d) : 0; }
const LIGHT = new Set(['warm', 'tube', 'sign']);

// ---- seeded numbers: the same key gives the same picture for ever
function rng(seed) { let s = 2166136261; for (const ch of String(seed)) { s ^= ch.charCodeAt(0); s = Math.imul(s, 16777619); }
  const f = () => { s = Math.imul(s ^ (s >>> 15), 2246822507) + 0x6d2b79f5 | 0; let t = s ^ (s >>> 13); t = Math.imul(t, 3266489909); return ((t ^ (t >>> 16)) >>> 0) / 4294967296; };
  f(); f(); return Object.assign(f, { r: (a, b) => a + (b - a) * f(), i: (a, b) => Math.floor(a + (b - a + 1) * f()), pick: (l) => l[Math.floor(f() * l.length)], ok: (p) => f() < p }); }

class Canvas {
  constructor(w, h) { this.w = w; this.h = h; this.d = new Uint8Array(w * h); this.over = []; this.clip = null; }
  set(x, y, v) { x |= 0; y |= 0; if (x < 0 || y < 0 || x >= this.w || y >= this.h) return; const i = y * this.w + x; if (this.clip && !this.clip[i]) return; this.d[i] = v; for (const o of this.over) o.d[i] = 0; }
  get(x, y) { return x < 0 || y < 0 || x >= this.w || y >= this.h ? 0 : this.d[y * this.w + x]; }
  rect(x, y, w, h, v) { x = Math.round(x); y = Math.round(y); w = Math.round(w); h = Math.round(h); for (let j = y; j < y + h; j++) for (let i = x; i < x + w; i++) this.set(i, j, v); return this; }
  frame(x, y, w, h, v, t = 1) { this.rect(x, y, w, t, v); this.rect(x, y + h - t, w, t, v); this.rect(x, y, t, h, v); this.rect(x + w - t, y, t, h, v); return this; }
  each(pts, fn) { let y0 = 1e9, y1 = -1e9; for (const p of pts) { y0 = Math.min(y0, p[1]); y1 = Math.max(y1, p[1]); }
    for (let y = Math.max(0, Math.floor(y0)); y <= Math.min(this.h - 1, Math.ceil(y1)); y++) { const xs = [], cy = y + 0.5;
      for (let k = 0; k < pts.length; k++) { const a = pts[k], b = pts[(k + 1) % pts.length]; if ((a[1] <= cy) !== (b[1] <= cy)) xs.push(a[0] + (cy - a[1]) / (b[1] - a[1]) * (b[0] - a[0])); }
      xs.sort((a, b) => a - b); for (let k = 0; k + 1 < xs.length; k += 2) for (let x = Math.max(0, Math.ceil(xs[k] - 0.5)); x < Math.min(this.w, xs[k + 1] - 0.5 + 1e-9); x++) fn(x, y); } }
  poly(pts, v) { this.each(pts, (x, y) => this.set(x, y, v)); return this; }
  ell(cx, cy, rx, ry, v) { for (let y = Math.floor(cy - ry); y <= cy + ry; y++) for (let x = Math.floor(cx - rx); x <= cx + rx; x++) { const u = (x + 0.5 - cx) / rx, w = (y + 0.5 - cy) / ry; if (u * u + w * w <= 1) this.set(x, y, v); } return this; }
  line(x0, y0, x1, y1, v, t = 1) { x0 = Math.round(x0); y0 = Math.round(y0); x1 = Math.round(x1); y1 = Math.round(y1); const n = Math.max(Math.abs(x1 - x0), Math.abs(y1 - y0), 1);
    for (let k = 0; k <= n; k++) { const x = Math.round(x0 + (x1 - x0) * k / n), y = Math.round(y0 + (y1 - y0) * k / n); for (let a = 0; a < t; a++) for (let b = 0; b < t; b++) this.set(x + a, y + b, v); } return this; }
  /* shift the tone of what is there; empty stays empty. Used for every shadow, wash and stain edge. */
  shadeAt(x, y, d) { if (x < 0 || y < 0 || x >= this.w || y >= this.h) return; const i = y * this.w + x; if ((this.clip && !this.clip[i]) || !this.d[i]) return; this.d[i] = stepBy(this.d[i], d); }
  shade(pts, d) { this.each(pts, (x, y) => this.shadeAt(x, y, d)); return this; }
  /* a wash takes only the tone it is laid on, so two washes never pile up into a third shade */
  wash(pts, on, d) { const to = stepBy(on, d); this.each(pts, (x, y) => { const i = y * this.w + x; if (this.d[i] === on && !(this.clip && !this.clip[i])) this.d[i] = to; }); return this; }
  shadeRect(x, y, w, h, d) { for (let j = Math.round(y); j < Math.round(y + h); j++) for (let i = Math.round(x); i < Math.round(x + w); i++) this.shadeAt(i, j, d); return this; }
  blit(o, x, y) { for (let j = 0; j < o.h; j++) for (let i = 0; i < o.w; i++) { const v = o.d[j * o.w + i]; if (v) this.set(x + i, y + j, v); } return this; }
  copy() { const n = new Canvas(this.w, this.h); n.d.set(this.d); return n; }
  ink() { let a = this.w, b = this.h, p = -1, q = -1; for (let y = 0; y < this.h; y++) for (let x = 0; x < this.w; x++) if (this.d[y * this.w + x]) { if (x < a) a = x; if (x > p) p = x; if (y < b) b = y; if (y > q) q = y; } return p < 0 ? null : [a, b, p + 1, q + 1]; }
  crop(b) { const n = new Canvas(b[2] - b[0], b[3] - b[1]); for (let y = 0; y < n.h; y++) for (let x = 0; x < n.w; x++) n.d[y * n.w + x] = this.get(b[0] + x, b[1] + y); return n; }
  rgba() { const o = Buffer.alloc(this.w * this.h * 4); for (let i = 0; i < this.d.length; i++) { const v = this.d[i]; if (v) { const k = RGB[v]; o[i * 4] = k[0]; o[i * 4 + 1] = k[1]; o[i * 4 + 2] = k[2]; o[i * 4 + 3] = 255; } } return o; }
  /* patches of `n` pixels or fewer take the commonest tone beside them. keep: a mask of pixels left as drawn (letters, thin wires). */
  clean(n = 2, keep = null) { const W = this.w, H = this.h, seen = new Uint8Array(W * H); let count = 0;
    for (let i = 0; i < W * H; i++) { const v = this.d[i]; if (!v || seen[i]) continue; const s = [i], q = [i]; seen[i] = 1;
      while (q.length) { const k = q.pop(), x = k % W, y = (k / W) | 0; for (let dy = -1; dy < 2; dy++) for (let dx = -1; dx < 2; dx++) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const j = Y * W + X; if (!seen[j] && this.d[j] === v) { seen[j] = 1; s.push(j); q.push(j); } } }
      if (s.length > n || (keep && s.some(k => keep[k]))) continue; const t = new Map();
      for (const k of s) { const x = k % W, y = (k / W) | 0; for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const o = this.d[Y * W + X]; if (o !== v) t.set(o, (t.get(o) || 0) + 1); } }
      let best = 0, bn = -1; for (const [o, m] of t) if (m > bn || (m === bn && o < best)) { best = o; bn = m; } for (const k of s) this.d[k] = best; count += s.length; } return count; }
}

/* a set of layers over one picture: day, and what is laid over it. Painting day wipes whatever overlay lay there, so an overlay can
   never show through a thing standing in front of it. */
class Layers {
  constructor(w, h) { this.w = w; this.h = h; for (const k of ['day', 'snow', 'night', 'sign', 'fest', 'festNight']) this[k] = new Canvas(w, h); this.day.over = [this.snow, this.night, this.sign, this.fest, this.festNight]; this.keep = new Uint8Array(w * h); this.glows = []; }
  shadow(pts, d = -2) { this.day.shade(pts, d); this.snow.shade(pts, -1); return this; }
  clip(m) { for (const k of ['day', 'snow', 'night', 'sign', 'fest', 'festNight']) this[k].clip = m; return this; }
  /* after the last stroke: patches of two pixels or fewer go, letters stay. No overlay may lie where the day picture is empty, except
     snow, ice and spruce, which hang past an edge. */
  finish() { if (this.done) return this; this.done = true; this.day.clean(2, this.keep); this.day.clean(2, this.keep); for (const k of ['snow', 'night', 'fest', 'festNight']) { this[k].clean(k === 'night' ? 1 : 2, null); this[k].clean(1, null); } for (let i = 0; i < this.day.d.length; i++) if (!this.day.d[i]) { this.night.d[i] = 0; this.sign.d[i] = 0; } return this; }
  mask(fn) { const t = new Canvas(this.w, this.h); fn(t); return t.d; }
  /* a thing lying flush with the roof: painted under whatever snow is already there */
  flush(fn) { const o = this.day.over; this.day.over = [this.night, this.sign, this.fest, this.festNight]; fn(); this.day.over = o; return this; }
  hold(x, y, w, h) { for (let j = Math.max(0, y | 0); j < Math.min(this.h, y + h); j++) for (let i = Math.max(0, x | 0); i < Math.min(this.w, x + w); i++) this.keep[j * this.w + i] = 1; }
}

/* a soft-cornered patch: a ring of points wandering slowly in and out, so its edge steps in runs and never frays */
function lobe(cx, cy, rx, ry, R, k = 0.26) { const n = Math.max(12, Math.min(56, Math.round((rx + ry) / 2.4))), p = [], a = R() * 6.28, b = R() * 6.28, e = R() * 6.28;
  for (let i = 0; i < n; i++) { const t = i / n * 2 * Math.PI, m = 1 + k * (0.6 * Math.sin(2 * t + a) + 0.45 * Math.sin(3 * t + b) + 0.2 * Math.sin(5 * t + e)); p.push([cx + Math.cos(t) * rx * m, cy + Math.sin(t) * ry * m]); } return p; }
/* a wandering line of offsets, one a pixel, that changes in steps no shorter than `run` */
function wander(n, lo, hi, run, R, jump) { const o = []; let v = R.r(lo, hi); while (o.length < n) { const L = R.i(run, run * 3); for (let i = 0; i < L && o.length < n; i++) o.push(Math.round(v)); v = Math.max(lo, Math.min(hi, v + (jump ? R.r(-jump, jump) : R.r(-(hi - lo) * 0.45, (hi - lo) * 0.45)))); } return o; }

// ---- letters: strokes on a 5 x 7 lattice, laid at any size on the picture's own pixels and drawn two pixels thick
const GLYPH = { A: '06 01 10 30 41 46|03 43', B: '00 30 41 42 33 03|33 44 45 36 06 00', C: '41 30 10 01 05 16 36 45', D: '00 30 41 45 36 06 00', E: '40 00 06 46|03 33', F: '40 00 06|03 33',
  G: '41 30 10 01 05 16 36 45 43 23', H: '00 06|40 46|03 43', I: '00 06', J: '40 45 36 16 05', K: '00 06|40 03 46', L: '00 06 46', M: '06 00 23 40 46', N: '06 00 46 40', O: '10 30 41 45 36 16 05 01 10',
  P: '06 00 30 41 42 33 03', Q: '10 30 41 45 36 16 05 01 10|24 46', R: '06 00 30 41 42 33 03|23 46', S: '41 30 10 01 02 13 33 44 45 36 16 05', T: '00 40|20 26', U: '00 05 16 36 45 40', V: '00 26 40',
  W: '00 16 23 36 40', X: '00 46|40 06', Y: '00 23 40|23 26', Z: '00 40 06 46', 0: '10 30 41 45 36 16 05 01 10', 1: '01 10 16', 2: '01 10 30 41 42 06 46', 4: '36 30 04 44', 7: '00 40 16', '/': '06 40', '-': '03 43', 3: '00 40 23 33 44 45 36 16 05', 5: '40 00 03 33 44 45 36 06', 6: '30 10 01 05 16 36 45 44 33 03', 8: '10 30 41 42 33 13 02 01 10|13 04 05 16 36 45 44 33', 9: '16 36 45 41 30 10 01 02 13 43', ',': '26 17', '.': '16 26', ':': '22 22|25 25' };
function textWidth(s, w = 7, gap = 2) { let t = 0; for (const ch of s) t += (ch === ' ' ? Math.round(w * 0.7) : ch === 'I' ? 2 : ch === 'M' || ch === 'W' ? w + 2 : w) + gap; return t - gap; }
/* v may be one colour or a function of the letter's index. w, h are the outside size of a letter. */
function text(cv, x, y, s, v, w = 7, h = 10, gap = 2, t = 2) { let k = 0; for (const ch of s) { const cw = ch === ' ' ? Math.round(w * 0.7) : ch === 'I' ? 2 : ch === 'M' || ch === 'W' ? w + 2 : w; if (ch !== ' ') { const g = GLYPH[ch]; if (!g) throw new Error('no letter ' + ch);
      for (const run of g.split('|')) { const p = run.split(' ').map(q => [x + (ch === 'I' ? 0 : Math.round(+q[0] / 4 * (cw - t))), y + Math.round(+q[1] / 6 * (h - t))]); for (let i = 0; i + 1 < p.length; i++) cv.line(p[i][0], p[i][1], p[i + 1][0], p[i + 1][1], typeof v === 'function' ? v(k) : v, t); } }
    x += cw + gap; k++; } return x - gap; }

// ---- PNG
const crcT = (() => { const t = new Int32Array(256); for (let n = 0; n < 256; n++) { let q = n; for (let k = 0; k < 8; k++) q = q & 1 ? 0xedb88320 ^ (q >>> 1) : q >>> 1; t[n] = q; } return t; })();
const crc = (b) => { let q = -1; for (let i = 0; i < b.length; i++) q = crcT[(q ^ b[i]) & 255] ^ (q >>> 8); return (q ^ -1) >>> 0; };
const chunk = (type, data) => { const len = Buffer.alloc(4); len.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(type), data]), k = Buffer.alloc(4); k.writeUInt32BE(crc(td)); return Buffer.concat([len, td, k]); };
function png(w, h, rgba) { const raw = Buffer.alloc((w * 4 + 1) * h); for (let y = 0; y < h; y++) rgba.copy(raw, y * (w * 4 + 1) + 1, y * w * 4, (y + 1) * w * 4);
  const head = Buffer.alloc(13); head.writeUInt32BE(w); head.writeUInt32BE(h, 4); head[8] = 8; head[9] = 6; return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]); }
/* reads 8-bit RGBA, RGB, grey and palette pictures (today's sheets, frozen in today/, come in any of them) */
function unpng(b) { const w = b.readUInt32BE(16), h = b.readUInt32BE(20), bits = b[24], type = b[25], idat = []; let pal = null, trns = null;
  for (let p = 8; p < b.length;) { const n = b.readUInt32BE(p), t = b.toString('ascii', p + 4, p + 8), d = b.subarray(p + 8, p + 8 + n); if (t === 'IDAT') idat.push(d); if (t === 'PLTE') pal = d; if (t === 'tRNS') trns = d; p += n + 12; }
  if (b[28]) throw new Error('interlaced'); const ch = { 0: 1, 2: 3, 3: 1, 4: 2, 6: 4 }[type], bpp = Math.max(1, ch * bits / 8), st = Math.ceil(w * ch * bits / 8), s = zlib.inflateSync(Buffer.concat(idat)), L = Buffer.alloc(st * h), out = Buffer.alloc(w * h * 4);
  let p = 0; for (let y = 0; y < h; y++) { const f = s[p++]; for (let x = 0; x < st; x++) { const i = y * st + x, a = x >= bpp ? L[i - bpp] : 0, u = y ? L[i - st] : 0, q = y && x >= bpp ? L[i - st - bpp] : 0; let r = 0; if (f === 1) r = a; else if (f === 2) r = u; else if (f === 3) r = (a + u) >> 1; else if (f === 4) { const e = a + u - q, da = Math.abs(e - a), du = Math.abs(e - u), dq = Math.abs(e - q); r = da <= du && da <= dq ? a : du <= dq ? u : q; } L[i] = (s[p++] + r) & 255; } }
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const o = (y * w + x) * 4; if (type === 3) { const v = (L[y * st + (x * bits >> 3)] >> (8 - bits - (x * bits & 7))) & ((1 << bits) - 1); out[o] = pal[v * 3]; out[o + 1] = pal[v * 3 + 1]; out[o + 2] = pal[v * 3 + 2]; out[o + 3] = trns && v < trns.length ? trns[v] : 255; }
    else { const i = y * st + x * ch; out[o] = L[i]; out[o + 1] = L[i + (ch > 2 ? 1 : 0)]; out[o + 2] = L[i + (ch > 2 ? 2 : 0)]; out[o + 3] = ch === 4 ? L[i + 3] : ch === 2 ? L[i + 1] : 255; } }
  return { w, h, rgba: out }; }
/* an old picture taken into the ramps: every colour to the nearest one here (redmean distance). `ramps`: only those ramps. */
function adopt(img, ramps) { const cv = new Canvas(img.w, img.h), memo = new Map(), list = []; for (const n of ramps || NAMES.filter(q => !LIGHT.has(q) && q !== 'snow')) for (const i of ID[n]) list.push(i);
  for (let i = 0; i < img.w * img.h; i++) { if (img.rgba[i * 4 + 3] < 128) continue; const r = img.rgba[i * 4], g = img.rgba[i * 4 + 1], b = img.rgba[i * 4 + 2], k = r << 16 | g << 8 | b; let v = memo.get(k);
    if (!v) { let bd = 1e9; for (const q of list) { const e = RGB[q], m = (r + e[0]) / 2, d = (2 + m / 256) * (r - e[0]) ** 2 + 4 * (g - e[1]) ** 2 + (2 + (255 - m) / 256) * (b - e[2]) ** 2; if (d < bd) { bd = d; v = q; } } memo.set(k, v); } cv.d[i] = v; } return cv; }

module.exports = { PX, GY, UZ, RAMPS, NAMES, RGB, ID, RAMP_OF, STEP_OF, LIGHT, c, stepBy, rng, Canvas, Layers, lobe, wander, text, textWidth, png, unpng, adopt };

'use strict';
/* sheet.cjs: a sheet of whole pixels: fills, lines, the notebook's letters at whole-number sizes, pictures laid on by whole-number sizes.
   Nothing here is half see-through. */
const fs = require('fs'), path = require('path'), zlib = require('zlib'), { NB, INK } = require('../../island-map-1/lib/kit.cjs');
const T = (() => { const t = new Int32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c; } return t; })();
const crc = b => { let c = -1; for (let i = 0; i < b.length; i++) c = T[(c ^ b[i]) & 255] ^ (c >>> 8); return (c ^ -1) >>> 0; };
const chunk = (t, d) => { const l = Buffer.alloc(4), c = Buffer.alloc(4), td = Buffer.concat([Buffer.from(t), d]); l.writeUInt32BE(d.length); c.writeUInt32BE(crc(td)); return Buffer.concat([l, td, c]); };
const SIG = Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]);
/** PNG bytes; 256 colours or fewer go as a palette. Same picture in, same bytes out. */
function encode(im) { const { w, h } = im, N = w * h, d = im.rgba, map = new Map(), idx = new Uint8Array(N); let ok = true; const v = new DataView(d.buffer, d.byteOffset, d.byteLength);
  for (let i = 0; i < N; i++) { const c = d[i * 4 + 3] ? v.getUint32(i * 4) : 0; let k = map.get(c); if (k === undefined) { if (map.size === 256) { ok = false; break; } k = map.size; map.set(c, k); } idx[i] = k; }
  const hd = Buffer.alloc(13); hd.writeUInt32BE(w); hd.writeUInt32BE(h, 4); hd[8] = 8;
  if (ok) { hd[9] = 3; const P = Buffer.alloc(map.size * 3), A = Buffer.alloc(map.size); for (const [c, k] of map) { P[k * 3] = c >>> 24; P[k * 3 + 1] = c >>> 16 & 255; P[k * 3 + 2] = c >>> 8 & 255; A[k] = c & 255; } const raw = Buffer.alloc((w + 1) * h); for (let y = 0; y < h; y++) Buffer.from(idx.buffer, y * w, w).copy(raw, y * (w + 1) + 1); return Buffer.concat([SIG, chunk('IHDR', hd), chunk('PLTE', P), chunk('tRNS', A), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]); }
  hd[9] = 6; const st = w * 4, raw = Buffer.alloc((st + 1) * h); for (let y = 0; y < h; y++) { raw[y * (st + 1)] = 1; for (let i = 0; i < st; i++) raw[y * (st + 1) + 1 + i] = d[y * st + i] - (i > 3 ? d[y * st + i - 4] : 0); }
  return Buffer.concat([SIG, chunk('IHDR', hd), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]); }
/** sixteen-bit grey */
function grey16(w, h, v) { const hd = Buffer.alloc(13); hd.writeUInt32BE(w); hd.writeUInt32BE(h, 4); hd[8] = 16; hd[9] = 0; const raw = Buffer.alloc((w * 2 + 1) * h); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) raw.writeUInt16BE(v[y * w + x], y * (w * 2 + 1) + 1 + x * 2); return Buffer.concat([SIG, chunk('IHDR', hd), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]); }
const C = Object.fromEntries(Object.entries(INK).map(([k, v]) => [k, v[0]]));                     // the paper map's own day colours
Object.assign(C, { shoal2: '#dfe7e2', white: '#ffffff', black: '#14181c', green: '#4f7a5a' });
const memo = {}, rgb = c => memo[c] || (memo[c] = Array.isArray(c) ? c : (h => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16)))(C[c] || c));
const textW = (s, k) => NB.textW(s, 1) * (k || 1);
/** the notebook's letters, but for its 2 and its 9: doubled and trebled for a sheet those read as a Z and as an underlined o, so here they are round */
const OWN = { 2: ['.##.', '#..#', '...#', '.##.', '#...', '####'], 9: ['.##.', '#..#', '#..#', '.###', '...#', '.##.'] };
function letters(s, f) { const cut = []; for (let i = 0; i < s.length; i++) if (OWN[s[i]]) cut.push([textW(s.slice(0, i + 1)) - 4, OWN[s[i]]]); NB.text({ set fillStyle(v) { }, fillRect: (X, Y, W, H) => { if (!cut.some(([a]) => X >= a && X < a + 4)) f(X, Y, W, H); } }, s, 0, 0, 1, '#000000'); for (const [a, g] of cut) g.forEach((row, y) => { for (let x = 0; x < 4; x++) if (row[x] === '#') f(a + x, y, 1, 1); }); }
class Sheet {
  constructor(w, h, c) { this.w = w; this.h = h; this.rgba = new Uint8Array(w * h * 4); if (c) this.fill(0, 0, w, h, c); }
  dot(x, y, c) { x = Math.round(x); y = Math.round(y); if (x < 0 || y < 0 || x >= this.w || y >= this.h) return; const q = rgb(c), i = (y * this.w + x) * 4; this.rgba[i] = q[0]; this.rgba[i + 1] = q[1]; this.rgba[i + 2] = q[2]; this.rgba[i + 3] = 255; }
  fill(x, y, w, h, c) { x = Math.round(x); y = Math.round(y); w = Math.round(w); h = Math.round(h); const q = rgb(c), x0 = Math.max(0, x), x1 = Math.min(this.w, x + w); for (let j = Math.max(0, y); j < Math.min(this.h, y + h); j++) for (let i = x0, k = (j * this.w + x0) * 4; i < x1; i++, k += 4) { this.rgba[k] = q[0]; this.rgba[k + 1] = q[1]; this.rgba[k + 2] = q[2]; this.rgba[k + 3] = 255; } }
  frame(x, y, w, h, c, t) { t = t || 1; this.fill(x, y, w, t, c); this.fill(x, y + h - t, w, t, c); this.fill(x, y, t, h, c); this.fill(x + w - t, y, t, h, c); }
  line(x0, y0, x1, y1, c, o) { o = o || {}; const n = Math.max(1, Math.round(Math.max(Math.abs(x1 - x0), Math.abs(y1 - y0)))), t = o.dash ? o.dash[0] + o.dash[1] : 0, s = o.w || 1; let p = o.phase || 0; for (let i = 0; i <= n; i++, p++) if (!t || p % t < o.dash[0]) { const x = x0 + (x1 - x0) * i / n, y = y0 + (y1 - y0) * i / n; if (s === 1) this.dot(x, y, c); else this.fill(x - (s - 1) / 2, y - (s - 1) / 2, s, s, c); } return p; }
  way(P, c, o) { o = Object.assign({}, o); for (let i = 0; i + 1 < P.length; i++) o.phase = this.line(...P[i], ...P[i + 1], c, o) - 1; }
  poly(P, c) { const ys = P.map(p => p[1]); for (let y = Math.floor(Math.min(...ys)); y <= Math.max(...ys); y++) { const q = []; for (let i = 0; i < P.length; i++) { const a = P[i], b = P[(i + 1) % P.length]; if ((a[1] <= y) !== (b[1] <= y)) q.push(a[0] + (y - a[1]) * (b[0] - a[0]) / (b[1] - a[1])); } q.sort((a, b) => a - b); for (let i = 0; i + 1 < q.length; i += 2) this.fill(Math.round(q[i]), y, Math.max(1, Math.round(q[i + 1]) - Math.round(q[i])), 1, c); } }
  disc(X, Y, r, c) { for (let y = -Math.ceil(r); y <= r; y++) for (let x = -Math.ceil(r); x <= r; x++) if (x * x + y * y <= r * r + r * .4) this.dot(X + x, Y + y, c); }
  ring(X, Y, r, c) { for (let y = -r - 1; y <= r + 1; y++) for (let x = -r - 1; x <= r + 1; x++) if (Math.abs(Math.hypot(x, y) - r) < .5) this.dot(X + x, Y + y, c); }
  /** the notebook's letters, each dot k pixels; o.halo a colour laid round them, o.align 'c' or 'r' */
  text(s, x, y, c, k, o) { k = k || 1; o = o || {}; s = String(s); const w = textW(s, k); x = Math.round(o.align === 'c' ? x - w / 2 : o.align === 'r' ? x - w : x); y = Math.round(y); const run = f => letters(s, f); if (o.halo) run((X, Y, W, H) => this.fill(x + X * k - (o.pad || k), y + Y * k - (o.pad || k), W * k + (o.pad || k) * 2, H * k + (o.pad || k) * 2, o.halo)); run((X, Y, W, H) => this.fill(x + X * k, y + Y * k, W * k, H * k, c)); return w; }
  /** words broken into lines no wider than w; returns the y below the last line */
  lines(s, x, y, w, c, k, o) { k = k || 1; const gap = (o && o.gap) || 11 * k; for (const para of String(s).split('\n')) { let cur = ''; for (const word of para.split(' ')) { const t = cur ? cur + ' ' + word : word; if (textW(t, k) > w && cur) { this.text(cur, x, y, c, k, o); y += gap; cur = word; } else cur = t; } if (cur) this.text(cur, x, y, c, k, o); y += gap; } return y; }
  /** another picture, k pixels to its one; only what is solid is laid */
  lay(im, X, Y, k, box) { k = k || 1; const [bx, by, bw, bh] = box || [0, 0, im.w, im.h]; for (let y = 0; y < bh; y++) for (let x = 0; x < bw; x++) { const i = ((y + by) * im.w + x + bx) * 4; if (!im.rgba[i + 3]) continue; for (let v = 0; v < k; v++) { const Q = Y + y * k + v; if (Q < 0 || Q >= this.h) continue; for (let u = 0; u < k; u++) { const P = X + x * k + u; if (P < 0 || P >= this.w) continue; const j = (Q * this.w + P) * 4; this.rgba[j] = im.rgba[i]; this.rgba[j + 1] = im.rgba[i + 1]; this.rgba[j + 2] = im.rgba[i + 2]; this.rgba[j + 3] = 255; } } } return this; }
  times(k) { const o = new Sheet(this.w * k, this.h * k); return o.lay(this, 0, 0, k); }
  save(file) { fs.mkdirSync(path.dirname(file), { recursive: true }); fs.writeFileSync(file, encode(this)); return file; }
}
module.exports = { Sheet, encode, grey16, rgb, C, textW };

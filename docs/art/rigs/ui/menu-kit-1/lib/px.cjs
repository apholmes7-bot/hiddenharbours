'use strict';
/* px.cjs: plain RGBA pictures { w, h, d } on whole pixels, and PNG out. Node built-ins only. */
const zlib = require('zlib'), fs = require('fs'), crypto = require('crypto');
const rnd = (v) => Math.floor(v + 0.5);
const hex = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];
const HC = new Map(), col = (c) => { if (typeof c !== 'string') return c; let v = HC.get(c); if (!v) HC.set(c, v = hex(c)); return v; };
const mk = (w, h, c) => { const o = { w, h, d: new Uint8ClampedArray(w * h * 4) }; if (c) rect(o, 0, 0, w, h, c); return o; };
function set(o, x, y, c, a) { if (x < 0 || y < 0 || x >= o.w || y >= o.h) return; const i = (y * o.w + x) * 4, d = o.d; c = col(c);
  if (a == null || a >= 1) { d[i] = c[0]; d[i + 1] = c[1]; d[i + 2] = c[2]; d[i + 3] = 255; return; }
  const A = d[i + 3] / 255, R = a + A * (1 - a); for (let k = 0; k < 3; k++) d[i + k] = rnd((c[k] * a + d[i + k] * A * (1 - a)) / R); d[i + 3] = rnd(R * 255); }
const get = (o, x, y) => { const i = (y * o.w + x) * 4; return [o.d[i], o.d[i + 1], o.d[i + 2], o.d[i + 3]]; };
function rect(o, x, y, w, h, c, a) { for (let j = Math.max(0, y); j < Math.min(o.h, y + h); j++) for (let i = Math.max(0, x); i < Math.min(o.w, x + w); i++) set(o, i, j, c, a); }
/* draw s on o at x, y, k times as large; f(rgb) may change the colour */
function blit(o, s, x, y, k, f) { k = k || 1; x = rnd(x); y = rnd(y); const d = s.d || s.rgba; for (let j = Math.max(0, y); j < Math.min(o.h, y + s.h * k); j++) { const sy = Math.floor((j - y) / k); for (let i = Math.max(0, x); i < Math.min(o.w, x + s.w * k); i++) { const q = (sy * s.w + Math.floor((i - x) / k)) * 4, a = d[q + 3]; if (!a) continue; const c = [d[q], d[q + 1], d[q + 2]]; set(o, i, j, f ? f(c, i, j) : c, a / 255); } } }
function crop(s, x, y, w, h) { const o = mk(w, h); for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) { const X = i + x, Y = j + y; if (X < 0 || Y < 0 || X >= s.w || Y >= s.h) continue; const q = (Y * s.w + X) * 4, t = (j * w + i) * 4; for (let k = 0; k < 4; k++) o.d[t + k] = s.d[q + k]; } return o; }
const scale = (s, k) => { const o = mk(s.w * k, s.h * k); blit(o, s, 0, 0, k); return o; };
const T = (() => { const t = new Int32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c; } return t; })();
const crc = (b) => { let c = -1; for (let i = 0; i < b.length; i++) c = T[(c ^ b[i]) & 255] ^ (c >>> 8); return (c ^ -1) >>> 0; };
const chunk = (t, d) => { const l = Buffer.alloc(4), c = Buffer.alloc(4), td = Buffer.concat([Buffer.from(t), d]); l.writeUInt32BE(d.length); c.writeUInt32BE(crc(td)); return Buffer.concat([l, td, c]); };
function png(o) { const st = o.w * 4, raw = Buffer.alloc((st + 1) * o.h), src = Buffer.from(o.d.buffer, o.d.byteOffset, o.d.byteLength); for (let y = 0; y < o.h; y++) src.copy(raw, y * (st + 1) + 1, y * st, (y + 1) * st);
  const hd = Buffer.alloc(13); hd.writeUInt32BE(o.w); hd.writeUInt32BE(o.h, 4); hd[8] = 8; hd[9] = 6; return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', hd), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]); }
/* reads back this kit's own pictures (8 bit RGBA, no filter) */
function unpng(b) { if (b.readUInt32BE(0) !== 0x89504e47) throw new Error('not a picture (a pointer? pull this folder first)'); let p = 8; const id = [], w = b.readUInt32BE(16), h = b.readUInt32BE(20); while (p < b.length) { const l = b.readUInt32BE(p); if (b.toString('ascii', p + 4, p + 8) === 'IDAT') id.push(b.subarray(p + 8, p + 8 + l)); p += 12 + l; }
  const raw = zlib.inflateSync(Buffer.concat(id)), o = mk(w, h); for (let y = 0; y < h; y++) o.d.set(raw.subarray(y * (w * 4 + 1) + 1, (y + 1) * (w * 4 + 1)), y * w * 4); return o; }
const write = (f, o) => fs.writeFileSync(f, png(o)), read = (f) => unpng(fs.readFileSync(f)), sha = (o) => crypto.createHash('sha256').update(o.d || o).digest('hex');
/* whole-number noise, the same on every machine */
const hsh = (a, b, s) => { let h = Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(s | 0, 1274126177) | 0; h ^= h >>> 13; h = Math.imul(h, 1103515245) | 0; h ^= h >>> 16; return (h >>> 0) / 4294967296; };
const vn = (x, y, s) => { const a = Math.floor(x), b = Math.floor(y), S = (t) => t * t * (3 - 2 * t), m = (p, q, t) => p + (q - p) * t, u = S(x - a), v = S(y - b); return m(m(hsh(a, b, s), hsh(a + 1, b, s), u), m(hsh(a, b + 1, s), hsh(a + 1, b + 1, s), u), v); };
const lin = (v) => { v /= 255; return v <= 0.04045 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4); }, lum = (c) => { c = col(c); return 0.2126 * lin(c[0]) + 0.7152 * lin(c[1]) + 0.0722 * lin(c[2]); };
const contrast = (a, b) => { const x = lum(a), y = lum(b); return (Math.max(x, y) + 0.05) / (Math.min(x, y) + 0.05); };
module.exports = { rnd, col, hex, mk, set, get, rect, blit, crop, scale, png, unpng, write, read, sha, hsh, vn, lum, contrast };
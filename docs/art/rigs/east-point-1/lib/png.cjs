'use strict';
/* PNG in and out: 8-bit RGBA, 8-bit and 16-bit grey. One IDAT, filter 0 (RGBA rows may use filter 2, chosen by size), deflate 9. No clock, no text chunks. */
const fs = require('fs'), zlib = require('zlib');
const CRC = (() => { const t = new Uint32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c >>> 0; } return t; })();
const crc = (b) => { let c = 0xffffffff; for (let i = 0; i < b.length; i++) c = CRC[(c ^ b[i]) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
const chunk = (t, d) => { const b = Buffer.alloc(12 + d.length); b.writeUInt32BE(d.length, 0); b.write(t, 4, 'latin1'); d.copy(b, 8); b.writeUInt32BE(crc(b.subarray(4, 8 + d.length)), 8 + d.length); return b; };
const SIG = Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]);
function pack(w, h, bits, type, raw, level) { const H = Buffer.alloc(13); H.writeUInt32BE(w, 0); H.writeUInt32BE(h, 4); H[8] = bits; H[9] = type; return Buffer.concat([SIG, chunk('IHDR', H), chunk('IDAT', zlib.deflateSync(raw, { level: level == null ? 9 : level })), chunk('IEND', Buffer.alloc(0))]); }
/* 16-bit grey from codes (Uint16Array) */
function grey16(w, h, codes) { const raw = Buffer.alloc(h * (1 + w * 2)); let p = 0; for (let y = 0; y < h; y++) { raw[p++] = 0; for (let x = 0; x < w; x++) { const c = codes[y * w + x]; raw[p++] = c >> 8; raw[p++] = c & 255; } } return pack(w, h, 16, 0, raw); }
function grey8(w, h, v) { const raw = Buffer.alloc(h * (1 + w)); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) raw[y * (w + 1) + 1 + x] = v[y * w + x]; return pack(w, h, 8, 0, raw); }
/* RGBA, or RGB when opaque is set (sheets are smaller so) */
function rgba(w, h, px, o) { o = o || {}; const n = o.opaque ? 3 : 4, raw = Buffer.alloc(h * (1 + w * n)); let p = 0; const up = o.up !== false; let prev = new Uint8Array(w * n), row = new Uint8Array(w * n);
  for (let y = 0; y < h; y++) { for (let x = 0; x < w; x++) for (let k = 0; k < n; k++) row[x * n + k] = px[(y * w + x) * 4 + k]; raw[p++] = up ? 2 : 0; for (let i = 0; i < row.length; i++) raw[p++] = up ? row[i] - prev[i] & 255 : row[i]; [prev, row] = [row, prev]; }
  return pack(w, h, 8, n === 3 ? 2 : 6, raw, o.level); }
function read(f) { const b = Buffer.isBuffer(f) ? f : fs.readFileSync(f); if (b.length < 200 && b.toString('latin1', 0, 7) === 'version') throw Error('only a pointer, run git lfs pull: ' + f);
  const w = b.readUInt32BE(16), h = b.readUInt32BE(20), bits = b[24], type = b[25], z = []; let plte = null, trns = null; for (let i = 8; i < b.length;) { const n = b.readUInt32BE(i), t = b.toString('latin1', i + 4, i + 8), d = b.subarray(i + 8, i + 8 + n); if (t === 'IDAT') z.push(d); if (t === 'PLTE') plte = d; if (t === 'tRNS') trns = d; i += 12 + n; }
  const ch = { 0: 1, 2: 3, 3: 1, 4: 2, 6: 4 }[type], bpp = Math.max(1, ch * bits >> 3), W = Math.ceil(w * ch * bits / 8), r = zlib.inflateSync(Buffer.concat(z)), o = Buffer.alloc(W * h);
  for (let y = 0; y < h; y++) { const t = r[y * (W + 1)]; for (let x = 0; x < W; x++) { const v = r[y * (W + 1) + 1 + x], L = x >= bpp ? o[y * W + x - bpp] : 0, U = y ? o[(y - 1) * W + x] : 0, C = x >= bpp && y ? o[(y - 1) * W + x - bpp] : 0; let q = 0; if (t === 1) q = L; else if (t === 2) q = U; else if (t === 3) q = (L + U) >> 1; else if (t === 4) { const p = L + U - C, a = Math.abs(p - L), c = Math.abs(p - U), d = Math.abs(p - C); q = a <= c && a <= d ? L : c <= d ? U : C; } o[y * W + x] = v + q; } }
  if (bits === 16 && type === 0) { const c = new Uint16Array(w * h); for (let i = 0; i < c.length; i++) c[i] = o[i * 2] << 8 | o[i * 2 + 1]; return { w, h, codes: c }; }
  const px = new Uint8ClampedArray(w * h * 4); for (let i = 0; i < w * h; i++) { const a = i * 4; if (type === 6) { px[a] = o[a]; px[a + 1] = o[a + 1]; px[a + 2] = o[a + 2]; px[a + 3] = o[a + 3]; } else if (type === 2) { px[a] = o[i * 3]; px[a + 1] = o[i * 3 + 1]; px[a + 2] = o[i * 3 + 2]; px[a + 3] = 255; }
    else if (type === 3) { const y = Math.floor(i / w), x = i % w, by = o[y * W + (x * bits >> 3)], v = bits === 8 ? by : (by >> (8 - bits - (x * bits & 7))) & ((1 << bits) - 1); px[a] = plte[v * 3]; px[a + 1] = plte[v * 3 + 1]; px[a + 2] = plte[v * 3 + 2]; px[a + 3] = trns && v < trns.length ? trns[v] : 255; } else { px[a] = px[a + 1] = px[a + 2] = o[i * ch]; px[a + 3] = ch === 2 ? o[i * 2 + 1] : 255; } }
  return { w, h, px }; }
module.exports = { grey16, grey8, rgba, read };

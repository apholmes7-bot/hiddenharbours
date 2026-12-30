'use strict';
/* PNG in and out, no packages: 8 bit RGB(A)/grey and 16 bit grey. A picture is {w, h, d} (RGBA bytes); a height sheet {w, h, c} (16 bit codes).
   Every write is the same bytes for the same picture: one IDAT, deflate 9. */
const fs = require('fs'), path = require('path'), z = require('zlib'), crypto = require('crypto');
const T = (() => { const t = new Uint32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c >>> 0; } return t; })();
const crc = (b) => { let c = ~0; for (let i = 0; i < b.length; i++) c = T[(c ^ b[i]) & 255] ^ (c >>> 8); return ~c >>> 0; };
const chunk = (k, d) => { const h = Buffer.alloc(8), e = Buffer.alloc(4); h.writeUInt32BE(d.length, 0); h.write(k, 4, 'latin1'); e.writeUInt32BE(crc(Buffer.concat([h.subarray(4), d])), 0); return Buffer.concat([h, d, e]); };
const file = (w, h, bits, type, raw) => { const i = Buffer.alloc(13); i.writeUInt32BE(w, 0); i.writeUInt32BE(h, 4); i[8] = bits; i[9] = type; return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', i), chunk('IDAT', z.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]); };
const sha = (b) => crypto.createHash('sha256').update(b).digest('hex');
/* pictures: one filter for the sheet, 0 or up, whichever packs smaller */
function encode(im) {
  const { w, h, d } = im; let opaque = true; for (let i = 3; i < d.length; i += 4) if (d[i] !== 255) { opaque = false; break; }
  const n = opaque ? 3 : 4, L = w * n + 1, flat = Buffer.alloc(L * h);
  for (let y = 0; y < h; y++) for (let x = 0, o = y * L + 1, i = y * w * 4; x < w; x++, i += 4) { flat[o++] = d[i]; flat[o++] = d[i + 1]; flat[o++] = d[i + 2]; if (n === 4) flat[o++] = d[i + 3]; }
  const up = Buffer.from(flat); for (let y = h - 1; y >= 0; y--) { up[y * L] = 2; if (y) for (let k = 1; k < L; k++) up[y * L + k] = (flat[y * L + k] - flat[(y - 1) * L + k]) & 255; }
  const a = file(w, h, 8, n === 3 ? 2 : 6, flat), b = file(w, h, 8, n === 3 ? 2 : 6, up); return a.length <= b.length ? a : b;
}
function encode16(s) { const { w, h, c } = s, px = Buffer.alloc(w * h * 2), raw = Buffer.alloc((w * 2 + 1) * h); for (let i = 0; i < c.length; i++) px.writeUInt16BE(c[i], i * 2); for (let y = 0; y < h; y++) px.copy(raw, y * (w * 2 + 1) + 1, y * w * 2, (y + 1) * w * 2); return { png: file(w, h, 16, 0, raw), pixels: sha(px) }; }
function encodeRaw8(s) { const { w, h, d } = s, raw = Buffer.alloc((w * 4 + 1) * h); for (let y = 0; y < h; y++) Buffer.from(d.buffer, d.byteOffset + y * w * 4, w * 4).copy(raw, y * (w * 4 + 1) + 1); return { png: file(w, h, 8, 6, raw), pixels: sha(Buffer.from(d.buffer, d.byteOffset, d.length)) }; }
function read(f) {
  const b = Buffer.isBuffer(f) ? f : fs.readFileSync(f); if (b.length < 300 && b.toString('latin1', 0, 7) === 'version') throw new Error('only a pointer, run git lfs pull: ' + f);
  let p = 8, w, h, bits, type, pal, trns; const id = []; while (p < b.length) { const n = b.readUInt32BE(p), k = b.toString('latin1', p + 4, p + 8), d = b.subarray(p + 8, p + 8 + n); if (k === 'IHDR') { w = d.readUInt32BE(0); h = d.readUInt32BE(4); bits = d[8]; type = d[9]; if (d[12]) throw new Error('interlaced'); } if (k === 'IDAT') id.push(d); if (k === 'PLTE') pal = d; if (k === 'tRNS') trns = d; p += 12 + n; }
  const ch = { 0: 1, 2: 3, 3: 1, 4: 2, 6: 4 }[type], bpp = Math.max(1, ch * bits >> 3), L = Math.ceil(w * ch * bits / 8), raw = z.inflateSync(Buffer.concat(id)), o = Buffer.alloc(L * h);
  for (let y = 0; y < h; y++) { const f0 = raw[y * (L + 1)]; for (let x = 0; x < L; x++) { const v = raw[y * (L + 1) + 1 + x], a = x >= bpp ? o[y * L + x - bpp] : 0, u = y ? o[(y - 1) * L + x] : 0, c = x >= bpp && y ? o[(y - 1) * L + x - bpp] : 0; let q = 0; if (f0 === 1) q = a; else if (f0 === 2) q = u; else if (f0 === 3) q = (a + u) >> 1; else if (f0 === 4) { const t = a + u - c, A = Math.abs(t - a), B = Math.abs(t - u), C = Math.abs(t - c); q = A <= B && A <= C ? a : B <= C ? u : c; } o[y * L + x] = v + q & 255; } }
  if (bits === 16 && ch === 1) { const c = new Uint16Array(w * h); for (let i = 0; i < c.length; i++) c[i] = o.readUInt16BE(i * 2); return { w, h, c }; }
  const d = new Uint8ClampedArray(w * h * 4); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const j = (y * w + x) * 4; if (type === 3) { const n = bits === 8 ? o[y * L + x] : (o[y * L + (x * bits >> 3)] >> (8 - bits - (x * bits & 7))) & ((1 << bits) - 1); d[j] = pal[n * 3]; d[j + 1] = pal[n * 3 + 1]; d[j + 2] = pal[n * 3 + 2]; d[j + 3] = trns && n < trns.length ? trns[n] : 255; } else { const i = y * L + x * ch; if (ch < 3) { d[j] = d[j + 1] = d[j + 2] = o[i]; d[j + 3] = ch === 2 ? o[i + 1] : 255; } else { d[j] = o[i]; d[j + 1] = o[i + 1]; d[j + 2] = o[i + 2]; d[j + 3] = ch === 4 ? o[i + 3] : 255; } } }
  return { w, h, d };
}
const image = (w, h, rgb) => { const d = new Uint8ClampedArray(w * h * 4); if (rgb) for (let i = 0; i < d.length; i += 4) { d[i] = rgb[0]; d[i + 1] = rgb[1]; d[i + 2] = rgb[2]; d[i + 3] = 255; } return { w, h, d }; };
const write = (f, im) => { if (im.w > 4096 || im.h > 4096) throw new Error(`${path.basename(f)} is ${im.w} x ${im.h}: over 4096 a side`); fs.mkdirSync(path.dirname(f), { recursive: true }); const b = encode(im); fs.writeFileSync(f, b); return b.length; };
module.exports = { encode, encode16, encodeRaw8, read, image, write, sha };

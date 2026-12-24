// Shared by render.js and run.js. Node 18+, built-ins only: a PNG writer and small image helpers (from the tree kit).
'use strict';
const zlib = require('zlib'), fs = require('fs'), path = require('path');
const CRC = Array.from({ length: 256 }, (_, n) => { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; return c >>> 0; });
const crc = (b) => { let c = 0xffffffff; for (const x of b) c = CRC[(c ^ x) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
function png(w, h, rgba) {
  const row = w * 4 + 1, raw = Buffer.alloc(row * h), src = Buffer.from(rgba.buffer, rgba.byteOffset, rgba.byteLength);
  for (let y = 0; y < h; y++) src.copy(raw, y * row + 1, y * w * 4, (y + 1) * w * 4);
  const chunk = (t, d) => { const n = Buffer.alloc(4), c = Buffer.alloc(4), td = Buffer.concat([Buffer.from(t, 'latin1'), d]); n.writeUInt32BE(d.length); c.writeUInt32BE(crc(td)); return Buffer.concat([n, td, c]); };
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4); ihdr[8] = 8; ihdr[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}
/* an animated PNG that runs for ever: frames of one size, ms each */
function apng(frames, ms) {
  const { w, h } = frames[0], be = (...v) => { const b = Buffer.alloc(v.length * 4); v.forEach((x, i) => b.writeUInt32BE(x, i * 4)); return b; }, chunk = (t, d) => { const td = Buffer.concat([Buffer.from(t, 'latin1'), d]); return Buffer.concat([be(d.length), td, be(crc(td))]); };
  const raw = (f) => { const row = w * 4 + 1, r = Buffer.alloc(row * h), s = Buffer.from(f.rgba.buffer, f.rgba.byteOffset, f.rgba.byteLength); for (let y = 0; y < h; y++) s.copy(r, y * row + 1, y * w * 4, (y + 1) * w * 4); return zlib.deflateSync(r, { level: 9 }); }, out = [Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', Buffer.concat([be(w, h), Buffer.from([8, 6, 0, 0, 0])])), chunk('acTL', be(frames.length, 0))]; let seq = 0;
  frames.forEach((f, i) => { const t = Buffer.alloc(6); t.writeUInt16BE(ms, 0); t.writeUInt16BE(1000, 2); out.push(chunk('fcTL', Buffer.concat([be(seq++, w, h, 0, 0), t]))); const d = raw(f); out.push(i ? chunk('fdAT', Buffer.concat([be(seq++), d])) : chunk('IDAT', d)); }); out.push(chunk('IEND', Buffer.alloc(0))); return Buffer.concat(out);
}
const img = (w, h, bg) => { const rgba = new Uint8ClampedArray(w * h * 4); if (bg) for (let i = 0; i < w * h; i++) { rgba[i * 4] = bg[0]; rgba[i * 4 + 1] = bg[1]; rgba[i * 4 + 2] = bg[2]; rgba[i * 4 + 3] = 255; } return { w, h, rgba }; };
function blit(dst, src, x, y) {
  for (let j = 0; j < src.h; j++) { const Y = y + j; if (Y < 0 || Y >= dst.h) continue;
    for (let i = 0; i < src.w; i++) { const X = x + i; if (X < 0 || X >= dst.w) continue; const s = (j * src.w + i) * 4; if (src.rgba[s + 3] < 128) continue; const d = (Y * dst.w + X) * 4;
      dst.rgba[d] = src.rgba[s]; dst.rgba[d + 1] = src.rgba[s + 1]; dst.rgba[d + 2] = src.rgba[s + 2]; dst.rgba[d + 3] = 255; } }
}
function up(src, k) { const o = img(src.w * k, src.h * k); for (let y = 0; y < o.h; y++) { const sy = (y / k | 0) * src.w; for (let x = 0; x < o.w; x++) { const s = (sy + (x / k | 0)) * 4, d = (y * o.w + x) * 4; o.rgba[d] = src.rgba[s]; o.rgba[d + 1] = src.rgba[s + 1]; o.rgba[d + 2] = src.rgba[s + 2]; o.rgba[d + 3] = src.rgba[s + 3]; } } return o; }
// a row of images, bottoms aligned
function row(ims, bg, gap) { gap = gap == null ? 4 : gap; const W = ims.reduce((a, i) => a + i.w + gap, gap), H = Math.max(...ims.map(i => i.h)) + 2 * gap, o = img(W, H, bg); let x = gap; for (const i of ims) { blit(o, i, x, H - gap - i.h); x += i.w + gap; } return o; }
function stack(ims, bg) { const W = Math.max(...ims.map(i => i.w)), H = ims.reduce((a, i) => a + i.h, 0), o = img(W, H, bg); let y = 0; for (const i of ims) { blit(o, i, 0, y); y += i.h; } return o; }
function save(file, im) { fs.mkdirSync(path.dirname(file), { recursive: true }); fs.writeFileSync(file, png(im.w, im.h, im.rgba)); }
module.exports = { png, apng, img, blit, up, row, stack, save };

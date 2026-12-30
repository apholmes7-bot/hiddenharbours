// Shared by render.js and run.js — Node 18+, built-ins only. PNG (RGBA8) writer and reader, and small image helpers.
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
// a 5 x 7 pixel letter for the sheets' labels (columns of bits, space to tilde; a middle dot and a times sign map to . and x)
const FONT = '0000000000 00005F0000 0007000700 147F147F14 242A7F2A12 2313086462 3649552250 0005030000 001C224100 0041221C00 14083E0814 08083E0808 0050300000 0808080808 0060600000 2010080402 3E5149453E 00427F4000 4261514946 2141454B31 1814127F10 2745454539 3C4A494930 0171090503 3649494936 064949291E 0036360000 0056360000 0814224100 1414141414 0041221408 0201510906 324979413E 7E1111117E 7F49494936 3E41414122 7F4141221C 7F49494941 7F09090901 3E4149497A 7F0808087F 00417F4100 2040413F01 7F08142241 7F40404040 7F020C027F 7F0408107F 3E4141413E 7F09090906 3E4151215E 7F09192946 4649494931 01017F0101 3F4040403F 1F2040201F 3F4038403F 6314081463 0708700807 6151494543 007F414100 0204081020 0041417F00 0402010204 4040404040 0001020400 2054545478 7F48444438 3844444420 384444487F 3854545418 087E090102 0C5252523E 7F08040478 00447D4000 2040443D00 7F10284400 00417F4000 7C04180478 7C08040478 3844444438 7C14141408 081414187C 7C08040408 4854545420 043F444020 3C4040207C 1C2040201C 3C4030403C 4428102844 0C5050503C 4464544C44 0008364100 00007F0000 0041360800 0808080808'.split(' ');
const textW = (t, k) => String(t).length * 6 * (k || 1);
function text(im, t, x, y, c, k) { k = k || 1; for (const ch of String(t)) { const g = FONT[(ch === '·' ? 46 : ch === '×' ? 120 : ch.charCodeAt(0)) - 32] || FONT[31]; for (let i = 0; i < 5; i++) { const b = parseInt(g.slice(i * 2, i * 2 + 2), 16); for (let j = 0; j < 7; j++) if (b >> j & 1) for (let v = 0; v < k; v++) for (let u = 0; u < k; u++) { const X = x + i * k + u, Y = y + j * k + v; if (X < 0 || Y < 0 || X >= im.w || Y >= im.h) continue; const d = (Y * im.w + X) * 4; im.rgba[d] = c[0]; im.rgba[d + 1] = c[1]; im.rgba[d + 2] = c[2]; im.rgba[d + 3] = 255; } } x += 6 * k; } }
module.exports = { text, textW, png, img, blit, up, row, stack, save };

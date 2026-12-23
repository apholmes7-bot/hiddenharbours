/* Hidden Harbours, ground pass 10: PNG in and out (8-bit RGB or RGBA), and a 5 x 7 letter for the review sheets.
   Built-ins only. write() is the pass 9 driver's encoder: 8-bit RGBA, filter 0. */
'use strict';
const fs = require('fs'), zlib = require('zlib');
const CRC = new Uint32Array(256);
for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? (0xedb88320 ^ (c >>> 1)) >>> 0 : c >>> 1; CRC[n] = c; }
function crc32(buf) { let c = 0xffffffff; for (let i = 0; i < buf.length; i++) c = (CRC[(c ^ buf[i]) & 255] ^ (c >>> 8)) >>> 0; return (c ^ 0xffffffff) >>> 0; }
function chunk(type, data) {
  const head = Buffer.alloc(4), tail = Buffer.alloc(4), td = Buffer.concat([Buffer.from(type, 'ascii'), data]);
  head.writeUInt32BE(data.length); tail.writeUInt32BE(crc32(td)); return Buffer.concat([head, td, tail]);
}
function encode(rgba, w, h, best) {
  const row = w * 4 + 1, raw = Buffer.alloc(row * h);
  for (let y = 0; y < h; y++) Buffer.from(rgba.buffer, rgba.byteOffset + y * w * 4, w * 4).copy(raw, y * row + 1);
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4); ihdr[8] = 8; ihdr[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr), chunk('IDAT', zlib.deflateSync(raw, { level: best === false ? 6 : 9 })), chunk('IEND', Buffer.alloc(0))]);
}
function decode(b) {
  let p = 8, w = 0, h = 0, bd = 0, ct = 0; const id = [];
  while (p < b.length) { const l = b.readUInt32BE(p), t = b.toString('ascii', p + 4, p + 8), d = b.subarray(p + 8, p + 8 + l); if (t === 'IHDR') { w = d.readUInt32BE(0); h = d.readUInt32BE(4); bd = d[8]; ct = d[9]; } else if (t === 'IDAT') id.push(d); p += 12 + l; }
  const ch = ct === 6 ? 4 : ct === 2 ? 3 : 0; if (!ch || bd !== 8) throw new Error(`PNG: colour type ${ct}, ${bd} bit`);
  const raw = zlib.inflateSync(Buffer.concat(id)), st = w * ch, o = Buffer.alloc(st * h);
  for (let y = 0; y < h; y++) {
    const ft = raw[y * (st + 1)];
    for (let x = 0; x < st; x++) {
      const a = x >= ch ? o[y * st + x - ch] : 0, u = y ? o[(y - 1) * st + x] : 0, c = y && x >= ch ? o[(y - 1) * st + x - ch] : 0; let q = raw[y * (st + 1) + 1 + x];
      if (ft === 1) q += a; else if (ft === 2) q += u; else if (ft === 3) q += (a + u) >> 1;
      else if (ft === 4) { const P = a + u - c, pa = Math.abs(P - a), pb = Math.abs(P - u), pc = Math.abs(P - c); q += pa <= pb && pa <= pc ? a : pb <= pc ? u : c; }
      o[y * st + x] = q & 255;
    }
  }
  const rgba = new Uint8ClampedArray(w * h * 4);
  for (let i = 0; i < w * h; i++) { for (let k = 0; k < 3; k++) rgba[i * 4 + k] = o[i * ch + k]; rgba[i * 4 + 3] = ch === 4 ? o[i * ch + 3] : 255; }
  return { w, h, rgba };
}
const read = (f) => decode(fs.readFileSync(f));
const write = (f, rgba, w, h, best) => fs.writeFileSync(f, encode(rgba, w, h, best));

// ---- a picture to lay things on, and its labels ----------------------------------------------------------
const GLYPH = {}; ('A 0E11111F111111|B 1E11111E11111E|C 0E11101010110E|D 1E11111111111E|E 1F10101E10101F|F 1F10101E101010|G 0E11101711110F|H 1111111F111111|I 0E04040404040E|J 0702020202120C|K 11121418141211|L 1010101010101F|M 111B1515111111|N 11191513111111|O 0E11111111110E|P 1E11111E101010|Q 0E11111115120D|R 1E11111E141211|S 0F10100E01011E|T 1F040404040404|U 1111111111110E|V 11111111110A04|W 11111115151B11|X 11110A040A1111|Y 11110A04040404|Z 1F01020408101F|0 0E11131519110E|1 040C040404040E|2 0E11010204081F|3 1F02040201110E|4 02060A121F0202|5 1F101E0101110E|6 0608101E11110E|7 1F010204080808|8 0E11110E11110E|9 0E11110F01020C|. 00000000000C0C|, 000000000C0408|: 000C0C000C0C00|- 0000001F000000|_ 0000000000001F|/ 00010204081000|( 02040808080402|) 08040202020408|+ 0004041F040400|% 18190204081303|> 08040201020408|= 00001F001F0000|\' 0C040800000000')
  .split('|').forEach(s => { const k = s[0], v = s.slice(2); GLYPH[k] = Array.from({ length: 7 }, (_, i) => parseInt(v.substr(i * 2, 2), 16)); });
class Sheet {
  constructor(w, h, bg) { this.w = w; this.h = h; this.rgba = new Uint8ClampedArray(w * h * 4); const c = bg || [22, 24, 26]; for (let i = 0; i < w * h; i++) { this.rgba.set(c, i * 4); this.rgba[i * 4 + 3] = 255; } }
  /* lay an RGBA picture; o = {x0, y0, w, h} crops the source, o.wrap repeats it, o.z enlarges it by whole pixels */
  put(src, sw, sh, x, y, o) {
    o = o || {}; const z = o.z || 1, w = o.w || sw, h = o.h || sh, X0 = o.x0 | 0, Y0 = o.y0 | 0;
    for (let v = 0; v < h * z; v++) for (let u = 0; u < w * z; u++) {
      const px = x + u, py = y + v; if (px < 0 || py < 0 || px >= this.w || py >= this.h) continue;
      let sx = X0 + ((u / z) | 0), sy = Y0 + ((v / z) | 0); if (o.wrap) { sx = ((sx % sw) + sw) % sw; sy = ((sy % sh) + sh) % sh; } else if (sx < 0 || sy < 0 || sx >= sw || sy >= sh) continue;
      const s = (sy * sw + sx) * 4, a = src[s + 3]; if (!a) continue;
      const d = (py * this.w + px) * 4; this.rgba[d] = src[s]; this.rgba[d + 1] = src[s + 1]; this.rgba[d + 2] = src[s + 2];
    }
    return this;
  }
  text(s, x, y, o) {
    o = o || {}; const z = o.z || 2, c = o.c || [232, 232, 224];
    for (const ch of String(s).toUpperCase()) {
      const g = GLYPH[ch]; if (g) for (let r = 0; r < 7; r++) for (let b = 0; b < 5; b++) if (g[r] >> (4 - b) & 1) for (let v = 0; v < z; v++) for (let u = 0; u < z; u++) {
        const px = x + b * z + u, py = y + r * z + v; if (px < 0 || py < 0 || px >= this.w || py >= this.h) continue;
        const d = (py * this.w + px) * 4; this.rgba[d] = c[0]; this.rgba[d + 1] = c[1]; this.rgba[d + 2] = c[2];
      }
      x += 6 * z;
    }
    return this;
  }
  save(f) { write(f, this.rgba, this.w, this.h); return f; }
}
module.exports = { encode, decode, read, write, Sheet };

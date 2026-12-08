'use strict';
/* png.cjs: an 8-bit RGBA PNG writer and reader. Node 18+, built-ins only (zlib).
   Copied from the main street kit's lib/host.cjs (an open pull request at the time of writing), so this kit depends on
   nothing unmerged. png() writes one IDAT run, filter 0, deflate level 9: the same pixels always give the same bytes.
   unpng() reads any 8-bit RGBA or RGB, non-interlaced PNG (every picture this kit reads is one). */
const zlib = require('zlib');
const crcT = (() => { const t = new Int32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c; } return t; })();
const crc = (b) => { let c = -1; for (let i = 0; i < b.length; i++) c = crcT[(c ^ b[i]) & 255] ^ (c >>> 8); return (c ^ -1) >>> 0; };
const chunk = (type, data) => { const len = Buffer.alloc(4); len.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(type), data]), c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([len, td, c]); };
function png(w, h, rgba) {
  const src = Buffer.from(rgba.buffer, rgba.byteOffset, rgba.byteLength), raw = Buffer.alloc((w * 4 + 1) * h);
  for (let y = 0; y < h; y++) src.copy(raw, y * (w * 4 + 1) + 1, y * w * 4, (y + 1) * w * 4);
  const head = Buffer.alloc(13); head.writeUInt32BE(w); head.writeUInt32BE(h, 4); head[8] = 8; head[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}
function unpng(buf) {
  if (buf.length < 8 || buf.toString('latin1', 1, 4) !== 'PNG') throw new Error('unpng: not a PNG (an LFS pointer? run git lfs pull)');
  let p = 8, w = 0, h = 0, ch = 4; const idat = [];
  while (p < buf.length) { const len = buf.readUInt32BE(p), type = buf.toString('latin1', p + 4, p + 8), data = buf.subarray(p + 8, p + 8 + len); p += 12 + len;
    if (type === 'IHDR') { w = data.readUInt32BE(0); h = data.readUInt32BE(4); ch = data[9] === 6 ? 4 : data[9] === 2 ? 3 : 0;
      if (data[8] !== 8 || !ch || data[12] !== 0) throw new Error('unpng: 8-bit RGBA or RGB, no interlace only'); }
    else if (type === 'IDAT') idat.push(data); }
  const raw = zlib.inflateSync(Buffer.concat(idat)), st = w * ch, rows = new Uint8Array(w * h * ch), prev = new Uint8Array(st);
  for (let y = 0; y < h; y++) { const ft = raw[y * (st + 1)], row = raw.subarray(y * (st + 1) + 1, (y + 1) * (st + 1)), cur = rows.subarray(y * st, (y + 1) * st);
    for (let x = 0; x < st; x++) { const a = x >= ch ? cur[x - ch] : 0, b = prev[x], c = x >= ch ? prev[x - ch] : 0; let v = row[x];
      if (ft === 1) v += a; else if (ft === 2) v += b; else if (ft === 3) v += (a + b) >> 1; else if (ft === 4) { const pa = Math.abs(b - c), pb = Math.abs(a - c), pc = Math.abs(a + b - 2 * c); v += pa <= pb && pa <= pc ? a : pb <= pc ? b : c; }
      cur[x] = v & 255; }
    prev.set(cur); }
  if (ch === 4) return { w, h, rgba: rows };
  const out = new Uint8Array(w * h * 4); for (let i = 0, j = 0; i < rows.length; i += 3, j += 4) { out[j] = rows[i]; out[j + 1] = rows[i + 1]; out[j + 2] = rows[i + 2]; out[j + 3] = 255; }
  return { w, h, rgba: out };
}
module.exports = { png, unpng };

'use strict';
/* host.cjs: one vm context holding the sky, the light pass, the set pieces kit (for the Falls' rock), the stores' builder and this kit's
   own pieces; and the PNG writer and reader. Node 18+, built-ins only. The four delivered files load unmodified, in this order, exactly
   as the main street bake loads them; this kit's file adds its kinds to NmcStores.B and its ramps to NmcStores.RAMP at run time. */
const fs = require('fs'), path = require('path'), vm = require('vm'), zlib = require('zlib'), crypto = require('crypto');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..');
const FILES = ['nmc-set-pieces-kit/lib/weatherSky.js', 'nmc-set-pieces-kit/lib/coastalPass.js', 'nmc-set-pieces-kit/nmcSetPieces.js', 'plaza-stores/nmcStores.js',
  'nmc-street-and-shore-pieces-kit/parts.js', 'nmc-street-and-shore-pieces-kit/vehicles.js', 'nmc-street-and-shore-pieces-kit/boats.js', 'nmc-street-and-shore-pieces-kit/bluff.js'];
const lf = (file) => fs.readFileSync(file, 'utf8').replace(/\r\n/g, '\n');
const sha = (b) => crypto.createHash('sha256').update(b).digest('hex');
const shaText = (file) => sha(Buffer.from(lf(file), 'utf8'));
function load() {
  const ctx = vm.createContext({ console });
  for (const f of FILES) vm.runInContext(lf(path.join(RIGS, f)), ctx, { filename: f });
  return ctx;
}
const crcT = (() => { const t = new Int32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c; } return t; })();
const crc = (b) => { let c = -1; for (let i = 0; i < b.length; i++) c = crcT[(c ^ b[i]) & 255] ^ (c >>> 8); return (c ^ -1) >>> 0; };
const chunk = (type, data) => { const len = Buffer.alloc(4); len.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(type), data]), c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([len, td, c]); };
/* 8-bit RGBA, filter 0 on every row, one IDAT: the same pixels always give the same bytes */
function png(w, h, rgba) { const src = Buffer.from(rgba.buffer, rgba.byteOffset, rgba.byteLength), raw = Buffer.alloc((w * 4 + 1) * h);
  for (let y = 0; y < h; y++) src.copy(raw, y * (w * 4 + 1) + 1, y * w * 4, (y + 1) * w * 4);
  const head = Buffer.alloc(13); head.writeUInt32BE(w); head.writeUInt32BE(h, 4); head[8] = 8; head[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]); }
/* any 8-bit RGB or RGBA PNG without interlace back to { w, h, rgba } */
function unpng(buf) { let p = 8, w = 0, h = 0, ct = 6; const idat = [];
  while (p < buf.length) { const len = buf.readUInt32BE(p), type = buf.toString('latin1', p + 4, p + 8), data = buf.subarray(p + 8, p + 8 + len); p += 12 + len;
    if (type === 'IHDR') { w = data.readUInt32BE(0); h = data.readUInt32BE(4); ct = data[9]; if (data[8] !== 8 || (ct !== 6 && ct !== 2) || data[12] !== 0) throw new Error('unpng: 8-bit RGB(A), no interlace only'); }
    else if (type === 'IDAT') idat.push(data); }
  const bpp = ct === 6 ? 4 : 3, raw = zlib.inflateSync(Buffer.concat(idat)), st = w * bpp, out = new Uint8Array(w * h * 4), prev = new Uint8Array(st), cur = new Uint8Array(st);
  for (let y = 0; y < h; y++) { const ft = raw[y * (st + 1)], row = raw.subarray(y * (st + 1) + 1, (y + 1) * (st + 1));
    for (let x = 0; x < st; x++) { const a = x >= bpp ? cur[x - bpp] : 0, b = prev[x], c = x >= bpp ? prev[x - bpp] : 0; let v = row[x];
      if (ft === 1) v += a; else if (ft === 2) v += b; else if (ft === 3) v += (a + b) >> 1; else if (ft === 4) { const pa = Math.abs(b - c), pb = Math.abs(a - c), pc = Math.abs(a + b - 2 * c); v += pa <= pb && pa <= pc ? a : pb <= pc ? b : c; }
      cur[x] = v & 255; }
    prev.set(cur); for (let x = 0; x < w; x++) for (let k = 0; k < 4; k++) out[(y * w + x) * 4 + k] = k < bpp ? cur[x * bpp + k] : 255; }
  return { w, h, rgba: out }; }
module.exports = { KIT, RIGS, ROOT, FILES, load, png, unpng, lf, sha, shaText };

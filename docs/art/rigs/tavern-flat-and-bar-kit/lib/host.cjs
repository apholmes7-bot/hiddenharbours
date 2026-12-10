'use strict';
/* host.cjs: one vm context holding the sky, the shared light pass, the stores kit's builders and this kit's furniture, and the
   PNG reader and writer. Node 18+, built-ins only. Copied in shape from nmc-main-street-plaza-kit/lib/host.cjs (an open pull
   request at the time), so nothing here depends on an unmerged file. The four renderer files are main's own, loaded unmodified. */
const fs = require('fs'), path = require('path'), vm = require('vm'), zlib = require('zlib'), crypto = require('crypto');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..');
/* load order matters: each file takes its builders from the ones before it */
const FILES = ['nmc-set-pieces-kit/lib/weatherSky.js', 'nmc-set-pieces-kit/lib/coastalPass.js', 'nmc-set-pieces-kit/nmcSetPieces.js',
  'plaza-stores/nmcStores.js', 'tavern-flat-and-bar-kit/tavernFurniture.js'];
const lf = (file) => fs.readFileSync(file, 'utf8').replace(/\r\n/g, '\n');
const shaText = (file) => crypto.createHash('sha256').update(lf(file), 'utf8').digest('hex');
const shaBytes = (buf) => crypto.createHash('sha256').update(buf).digest('hex');
function load() {
  const ctx = vm.createContext({ console });
  for (const f of FILES) vm.runInContext(lf(path.join(RIGS, f)), ctx, { filename: f });
  return ctx;
}
const crcT = (() => { const t = new Int32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c; } return t; })();
const crc = (b) => { let c = -1; for (let i = 0; i < b.length; i++) c = crcT[(c ^ b[i]) & 255] ^ (c >>> 8); return (c ^ -1) >>> 0; };
const chunk = (type, data) => { const len = Buffer.alloc(4); len.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(type), data]), c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([len, td, c]); };
function png(w, h, rgba) { const src = Buffer.from(rgba.buffer, rgba.byteOffset, rgba.byteLength), raw = Buffer.alloc((w * 4 + 1) * h);
  for (let y = 0; y < h; y++) src.copy(raw, y * (w * 4 + 1) + 1, y * w * 4, (y + 1) * w * 4);
  const head = Buffer.alloc(13); head.writeUInt32BE(w); head.writeUInt32BE(h, 4); head[8] = 8; head[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]); }
/* an 8-bit RGBA PNG back to { w, h, rgba } (the bake's own files: no interlace) */
function unpng(buf) { let p = 8, w = 0, h = 0; const idat = [];
  while (p < buf.length) { const len = buf.readUInt32BE(p), type = buf.toString('latin1', p + 4, p + 8), data = buf.subarray(p + 8, p + 8 + len); p += 12 + len;
    if (type === 'IHDR') { w = data.readUInt32BE(0); h = data.readUInt32BE(4); if (data[8] !== 8 || data[9] !== 6 || data[12] !== 0) throw new Error('unpng: 8-bit RGBA, no interlace only'); }
    else if (type === 'IDAT') idat.push(data); }
  const raw = zlib.inflateSync(Buffer.concat(idat)), st = w * 4, out = new Uint8Array(w * h * 4), prev = new Uint8Array(st);
  for (let y = 0; y < h; y++) { const ft = raw[y * (st + 1)], row = raw.subarray(y * (st + 1) + 1, (y + 1) * (st + 1)), cur = out.subarray(y * st, (y + 1) * st);
    for (let x = 0; x < st; x++) { const a = x >= 4 ? cur[x - 4] : 0, b = prev[x], c = x >= 4 ? prev[x - 4] : 0; let v = row[x];
      if (ft === 1) v += a; else if (ft === 2) v += b; else if (ft === 3) v += (a + b) >> 1; else if (ft === 4) { const pa = Math.abs(b - c), pb = Math.abs(a - c), pc = Math.abs(a + b - 2 * c); v += pa <= pb && pa <= pc ? a : pb <= pc ? b : c; }
      cur[x] = v & 255; }
    prev.set(cur); }
  return { w, h, rgba: out }; }
module.exports = { KIT, RIGS, ROOT, FILES, load, png, unpng, lf, shaText, shaBytes };

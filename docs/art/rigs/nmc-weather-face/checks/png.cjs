'use strict';
// PNG read and write on Node built-ins: 8-bit RGBA, filter 0 on write, every filter on read.
const zlib = require('node:zlib');
const table = (() => { const t = new Uint32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c >>> 0; } return t; })();
const crc = bytes => { let c = 0xffffffff; for (const b of bytes) c = table[(c ^ b) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
function chunk(type, data) {
  const length = Buffer.alloc(4), body = Buffer.concat([Buffer.from(type), data]), sum = Buffer.alloc(4);
  length.writeUInt32BE(data.length); sum.writeUInt32BE(crc(body));
  return Buffer.concat([length, body, sum]);
}
function encode(w, h, rgba) {
  const stride = w * 4 + 1, raw = Buffer.alloc(stride * h);
  for (let y = 0; y < h; y++) Buffer.from(rgba.buffer, rgba.byteOffset + y * w * 4, w * 4).copy(raw, y * stride + 1);
  const head = Buffer.alloc(13); head.writeUInt32BE(w, 0); head.writeUInt32BE(h, 4); head[8] = 8; head[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head),
    chunk('IDAT', zlib.deflateSync(raw, {level: 9})), chunk('IEND', Buffer.alloc(0))]);
}
function decode(png) {
  if (png[24] !== 8 || png[25] !== 6) throw new Error('PNG is not 8-bit RGBA');
  const w = png.readUInt32BE(16), h = png.readUInt32BE(20), parts = [];
  for (let p = 8; p < png.length;) {
    const n = png.readUInt32BE(p);
    if (png.toString('ascii', p + 4, p + 8) === 'IDAT') parts.push(png.subarray(p + 8, p + 8 + n));
    p += n + 12;
  }
  const scan = zlib.inflateSync(Buffer.concat(parts)), rgba = new Uint8Array(w * h * 4), stride = w * 4;
  let p = 0;
  for (let y = 0; y < h; y++) {
    const filter = scan[p++];
    for (let x = 0; x < stride; x++) {
      const i = y * stride + x, a = x >= 4 ? rgba[i - 4] : 0, b = y ? rgba[i - stride] : 0, c = y && x >= 4 ? rgba[i - stride - 4] : 0;
      let predictor = 0;
      if (filter === 1) predictor = a; else if (filter === 2) predictor = b; else if (filter === 3) predictor = (a + b) >> 1;
      else if (filter === 4) { const q = a + b - c, da = Math.abs(q - a), db = Math.abs(q - b), dc = Math.abs(q - c); predictor = da <= db && da <= dc ? a : db <= dc ? b : c; }
      rgba[i] = (scan[p++] + predictor) & 255;
    }
  }
  return {w, h, rgba};
}
module.exports = {encode, decode};

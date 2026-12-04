// png.cjs: minimal PNG read/write (8-bit RGBA / RGB / grey / palette, non-interlaced) for the kit scripts
const zlib = require('zlib'); const fs = require('fs');
function crc32(buf) { let c, crc = 0xffffffff; for (let n = 0; n < buf.length; n++) { c = (crc ^ buf[n]) & 0xff; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; crc = (crc >>> 8) ^ c; } return (crc ^ 0xffffffff) >>> 0; }
function chunk(type, data) { const len = Buffer.alloc(4); len.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(type), data]); const crc = Buffer.alloc(4); crc.writeUInt32BE(crc32(td)); return Buffer.concat([len, td, crc]); }
function write(file, w, h, rgba) { const raw = Buffer.alloc((w * 4 + 1) * h); for (let y = 0; y < h; y++) { raw[y * (w * 4 + 1)] = 0; Buffer.from(rgba.buffer, rgba.byteOffset + y * w * 4, w * 4).copy(raw, y * (w * 4 + 1) + 1); }
  const ih = Buffer.alloc(13); ih.writeUInt32BE(w, 0); ih.writeUInt32BE(h, 4); ih[8] = 8; ih[9] = 6; ih[10] = 0; ih[11] = 0; ih[12] = 0;
  const png = Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ih), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]); if (file) fs.writeFileSync(file, png); return png; }
function read(file) { const b = Buffer.isBuffer(file) ? file : fs.readFileSync(file); let p = 8, w, h, bd, ct, idat = [], pal = null, trns = null;
  while (p < b.length) { const len = b.readUInt32BE(p), type = b.toString('ascii', p + 4, p + 8), d = b.slice(p + 8, p + 8 + len); p += 12 + len;
    if (type === 'IHDR') { w = d.readUInt32BE(0); h = d.readUInt32BE(4); bd = d[8]; ct = d[9]; } else if (type === 'IDAT') idat.push(d); else if (type === 'PLTE') pal = d; else if (type === 'tRNS') trns = d; else if (type === 'IEND') break; }
  if (bd !== 8) throw new Error('bit depth ' + bd); const ch = { 0: 1, 2: 3, 3: 1, 4: 2, 6: 4 }[ct], raw = zlib.inflateSync(Buffer.concat(idat)), stride = w * ch, out = new Uint8ClampedArray(w * h * 4), prev = Buffer.alloc(stride), cur = Buffer.alloc(stride);
  for (let y = 0; y < h; y++) { const f = raw[y * (stride + 1)]; raw.copy(cur, 0, y * (stride + 1) + 1, (y + 1) * (stride + 1));
    for (let x = 0; x < stride; x++) { const a = x >= ch ? cur[x - ch] : 0, up = prev[x], c = x >= ch ? prev[x - ch] : 0; let v = cur[x];
      if (f === 1) v += a; else if (f === 2) v += up; else if (f === 3) v += (a + up) >> 1; else if (f === 4) { const pp = a + up - c, pa = Math.abs(pp - a), pb = Math.abs(pp - up), pc = Math.abs(pp - c); v += pa <= pb && pa <= pc ? a : pb <= pc ? up : c; } cur[x] = v & 255; }
    for (let x = 0; x < w; x++) { const o = (y * w + x) * 4; if (ct === 6) { out[o] = cur[x * 4]; out[o + 1] = cur[x * 4 + 1]; out[o + 2] = cur[x * 4 + 2]; out[o + 3] = cur[x * 4 + 3]; }
      else if (ct === 2) { out[o] = cur[x * 3]; out[o + 1] = cur[x * 3 + 1]; out[o + 2] = cur[x * 3 + 2]; out[o + 3] = 255; } else if (ct === 0) { out[o] = out[o + 1] = out[o + 2] = cur[x]; out[o + 3] = 255; }
      else if (ct === 4) { out[o] = out[o + 1] = out[o + 2] = cur[x * 2]; out[o + 3] = cur[x * 2 + 1]; } else if (ct === 3) { const i = cur[x]; out[o] = pal[i * 3]; out[o + 1] = pal[i * 3 + 1]; out[o + 2] = pal[i * 3 + 2]; out[o + 3] = trns && i < trns.length ? trns[i] : 255; } }
    cur.copy(prev); }
  return { w, h, rgba: out }; }
// montage: items [{file|img, label}], scale, bg [r,g,b]
function montage(out, items, scale, bg, pad) { scale = scale || 3; bg = bg || [110, 128, 96]; pad = pad || 6; const imgs = items.map(it => it.img || read(it.file));
  const W = imgs.reduce((s, im) => s + im.w * scale + pad, pad), H = Math.max(...imgs.map(im => im.h)) * scale + pad * 2, o = new Uint8ClampedArray(W * H * 4);
  for (let i = 0; i < W * H; i++) { o[i * 4] = bg[0]; o[i * 4 + 1] = bg[1]; o[i * 4 + 2] = bg[2]; o[i * 4 + 3] = 255; } let x0 = pad;
  for (const im of imgs) { for (let y = 0; y < im.h * scale; y++) for (let x = 0; x < im.w * scale; x++) { const s = ((y / scale | 0) * im.w + (x / scale | 0)) * 4; if (im.rgba[s + 3] < 128) continue; const d = ((pad + y) * W + x0 + x) * 4; o[d] = im.rgba[s]; o[d + 1] = im.rgba[s + 1]; o[d + 2] = im.rgba[s + 2]; } x0 += im.w * scale + pad; }
  write(out, W, H, o); return { W, H }; }
module.exports = { read, write, montage, crc32 };

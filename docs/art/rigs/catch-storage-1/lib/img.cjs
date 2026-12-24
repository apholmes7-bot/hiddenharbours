'use strict';
/* img.cjs: small picture helpers shared by the bake, the checks and the review sheets. */
const fs = require('fs'), path = require('path'), PNG = require('./png.cjs');
const hex = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];
const make = (w, h, bg) => { const im = { w, h, rgba: new Uint8ClampedArray(w * h * 4) }; if (bg) { const c = hex(bg); for (let i = 0; i < w * h; i++) im.rgba.set([c[0], c[1], c[2], 255], i * 4); } return im; };
const read = (f) => PNG.decode(fs.readFileSync(f));
const write = (f, im) => { const b = PNG.encode(im.w, im.h, im.rgba); fs.mkdirSync(path.dirname(f), { recursive: true }); if (fs.existsSync(f) && fs.readFileSync(f).equals(b)) return 0; fs.writeFileSync(f, b); return 1; };
function sub(im, x, y, w, h) { const o = make(w, h); for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) { const X = x + i, Y = y + j; if (X < 0 || Y < 0 || X >= im.w || Y >= im.h) continue; const p = (Y * im.w + X) * 4; o.rgba.set(im.rgba.subarray(p, p + 4), (j * w + i) * 4); } return o; }
// alpha-over at whole-number scale k, nearest pixel: for review only, no delivered picture is ever scaled
function over(dst, src, x, y, k) { k = k || 1; for (let j = 0; j < src.h * k; j++) for (let i = 0; i < src.w * k; i++) { const X = x + i, Y = y + j; if (X < 0 || Y < 0 || X >= dst.w || Y >= dst.h) continue;
  const s = (Math.floor(j / k) * src.w + Math.floor(i / k)) * 4, d = (Y * dst.w + X) * 4, a = src.rgba[s + 3] / 255; if (!a) continue; const b = dst.rgba[d + 3] / 255, t = a + b * (1 - a);
  for (let c = 0; c < 3; c++) dst.rgba[d + c] = Math.round((src.rgba[s + c] * a + dst.rgba[d + c] * b * (1 - a)) / t); dst.rgba[d + 3] = Math.round(t * 255); } return dst; }
const zoom = (im, k) => over(make(im.w * k, im.h * k), im, 0, 0, k);
module.exports = { hex, make, read, write, sub, over, zoom, PNG };

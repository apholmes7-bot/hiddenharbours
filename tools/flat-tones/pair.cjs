'use strict';
/* before | after, nearest-neighbour. node tools/flat-tones/pair.cjs before.png after.png x y w h scale out.png
   (transparent shows as a dark check so a silhouette reads) */
const fs = require('fs'), PNG = require('./png.cjs');
const [a, b, X, Y, Wd, Ht, S, out] = process.argv.slice(2);
const A = PNG.decode(fs.readFileSync(a)), B = PNG.decode(fs.readFileSync(b)), x0 = +X, y0 = +Y, w = +Wd, h = +Ht, s = +S, gap = 8 * s;
const OW = w * s * 2 + gap, OH = h * s, o = new Uint8ClampedArray(OW * OH * 4).fill(255);
function put(im, ox) {
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const xx = x0 + x, yy = y0 + y, i = (yy * im.w + xx) * 4, inb = xx < im.w && yy < im.h;
    let c = inb ? [im.rgba[i], im.rgba[i + 1], im.rgba[i + 2], im.rgba[i + 3]] : [0, 0, 0, 0];
    if (c[3] < 128) c = ((x >> 2) + (y >> 2)) & 1 ? [58, 60, 68] : [70, 72, 80];
    for (let dy = 0; dy < s; dy++) for (let dx = 0; dx < s; dx++) { const k = ((y * s + dy) * OW + ox + x * s + dx) * 4; o[k] = c[0]; o[k + 1] = c[1]; o[k + 2] = c[2]; o[k + 3] = 255; }
  }
}
put(A, 0); put(B, w * s + gap);
fs.writeFileSync(out, PNG.encode(OW, OH, o));

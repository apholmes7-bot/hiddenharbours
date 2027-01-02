'use strict';
/* the whole terminal by night, the ferry in: the one night picture. Judging only: the game does its own light. node scenes/night.cjs <out.png> [x0 y0 x1 y1 step] */
const P = require('../lib/png.cjs'), W = require('./world.cjs'), NIGHT = { light: 'dusk', grade: [.19, .25, .42], strict: true };
/* n x n pixels to one, a plain mean: for showing a wide place on a small sheet */
const small = (im, n) => { const w = Math.floor(im.w / n), h = Math.floor(im.h / n), o = P.image(w, h, [0, 0, 0]), c = o.d.length / w / h; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) for (let k = 0; k < 3; k++) { let a = 0; for (let v = 0; v < n; v++) for (let u = 0; u < n; u++) a += im.d[((y * n + v) * im.w + x * n + u) * 4 + k]; o.d[(y * w + x) * c + k] = Math.round(a / n / n); } return o; };
if (require.main === module) { const a = process.argv.slice(3).map(Number), box = a.length >= 4 ? a.slice(0, 4) : [6, 96, 206, 190], im = W.lay(box, { ...NIGHT, tide: 0 }); console.log(P.write(process.argv[2], small(im, a[4] || 4))); }
module.exports = { NIGHT, small };

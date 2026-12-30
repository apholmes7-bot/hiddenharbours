'use strict';
/* show.cjs: node lib/show.cjs <building> [day|snow|night|fest] [zoom] [x0 y0 x1 y1] [out]: one look, for the person drawing. */
const fs = require('fs'), path = require('path'), K = require('./core.cjs');
const [, , name, mode = 'day', z = '1', x0, y0, x1, y1] = process.argv, L = require('../buildings/' + name + '.cjs').draw(), W = L.w, H = L.h; L.finish(); let out = Buffer.alloc(W * H * 4);
for (let i = 0; i < W * H; i++) { let v = L.day.d[i], q = v ? K.RGB[v] : [92, 112, 60]; if (/snow|fest/.test(mode) && L.snow.d[i]) q = K.RGB[L.snow.d[i]]; if (/fest/.test(mode) && L.fest.d[i]) q = K.RGB[L.fest.d[i]]; if (/night/.test(mode)) { q = [q[0] * 0.24, q[1] * 0.3, q[2] * 0.42]; for (const k of ['night', 'sign'].concat(/fest/.test(mode) ? ['festNight'] : [])) if (L[k].d[i]) q = K.RGB[L[k].d[i]]; } out[i * 4] = q[0]; out[i * 4 + 1] = q[1]; out[i * 4 + 2] = q[2]; out[i * 4 + 3] = 255; }
const b = x0 == null ? [0, 0, W, H] : [+x0, +y0, +x1, +y1], Z = +z, w = (b[2] - b[0]) * Z, h = (b[3] - b[1]) * Z, o = Buffer.alloc(w * h * 4); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) out.copy(o, (y * w + x) * 4, ((b[1] + (y / Z | 0)) * W + b[0] + (x / Z | 0)) * 4, ((b[1] + (y / Z | 0)) * W + b[0] + (x / Z | 0)) * 4 + 4);
fs.writeFileSync(process.env.OUT || '/tmp/show.png', K.png(w, h, o));

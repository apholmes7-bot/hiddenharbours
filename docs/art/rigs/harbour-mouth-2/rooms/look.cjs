'use strict';
/* the furnished rooms on one sheet, to look at. node rooms/look.cjs <id> <out.png> [evening|night] */
const P = require('../lib/png.cjs'), R = require('./plans.cjs'), C = require('../../cumberland-rooms-1/lib/plan.cjs');
const b = R.byId(process.argv[2]), ims = Object.keys(b.levels).map(n => C.compose(b, n, { at: process.argv[4] }).im), W = ims.reduce((a, i) => a + i.w + 20, 20), H = Math.max(...ims.map(i => i.h)) + 40, o = P.image(W, H, [30, 34, 42]); let x = 20;
for (const i of ims) { for (let r = 0; r < i.h; r++) for (let c = 0; c < i.w; c++) { const k = (r * i.w + c) * 4; if (i.rgba[k + 3]) { const j = ((r + 20) * W + x + c) * (o.d.length / W / H); o.d[j] = i.rgba[k]; o.d[j + 1] = i.rgba[k + 1]; o.d[j + 2] = i.rgba[k + 2]; } } x += i.w + 20; }
P.write(process.argv[3], o);

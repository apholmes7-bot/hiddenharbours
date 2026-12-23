'use strict';
/* pieces.cjs <out.png> <scale> key[:json] ... : a quick strip of pieces on a plain floor tone */
const fs = require('fs'), H = require('../lib/host.cjs'), D = require('../lib/draw.cjs'), ctx = H.load(), SF = ctx.ShopFittings;
const [out, sc, ...ks] = process.argv.slice(2), k = +sc, ims = ks.map((q) => { const i = q.indexOf(':'), key = i < 0 ? q : q.slice(0, i), o = i < 0 ? {} : JSON.parse(q.slice(i + 1)); return D.draw(ctx, [{ C: SF.make(key, o), face: o.face }]); });
let x = 6, y = 6, rh = 0; const pl = []; for (const im of ims) { if (x + im.w * k > 1400) { x = 6; y += rh + 8; rh = 0; } pl.push([im, x, y]); x += im.w * k + 8; rh = Math.max(rh, im.h * k); }
const s = D.sheet(1410, y + rh + 8, [150, 128, 100]); pl.forEach(([im, a, b]) => D.blit(s, im, a, b, k)); fs.writeFileSync(out, H.png(s.w, s.h, s.rgba)); console.log(s.w, s.h);

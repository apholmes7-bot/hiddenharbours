'use strict';
/* all.cjs <out.png> [scale] id ... : several insides side by side */
const fs = require('fs'), S = require('../lib/scene.cjs'), ctx = S.load(); const [out, sc, ...ids] = process.argv.slice(2), k = +sc, ims = ids.map((id) => S.compose(ctx, ctx.NmcRooms.PLANS[id])); let x = 6, y = 6, rh = 0; const pl = []; for (const im of ims) { if (x + im.w * k > 1700) { x = 6; y += rh + 8; rh = 0; } pl.push([im, x, y]); x += im.w * k + 8; rh = Math.max(rh, im.h * k); }
const s = S.D.sheet(Math.max(...pl.map(([im, a]) => a + im.w * k)) + 8, y + rh + 8, [70, 72, 78]); pl.forEach(([im, a, b]) => S.D.blit(s, im, a, b, k)); fs.writeFileSync(out, S.FH.png(s.w, s.h, s.rgba)); console.log(s.w, s.h);

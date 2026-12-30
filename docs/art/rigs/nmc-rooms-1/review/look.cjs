'use strict';
/* look.cjs <building> <out.png> [scale] [bare]: one building's inside, furnished */
const fs = require('fs'), S = require('../lib/scene.cjs'), ctx = S.load(); const [id, out, sc, b] = process.argv.slice(2), spec = ctx.NmcRooms.PLANS[id], im = b ? S.bare(ctx, spec) : S.compose(ctx, spec), k = +(sc || 1), s = S.D.sheet(im.w * k, im.h * k, [70, 72, 78]); S.D.blit(s, im, 0, 0, k); fs.writeFileSync(out, S.FH.png(s.w, s.h, s.rgba)); console.log(im.w, im.h);

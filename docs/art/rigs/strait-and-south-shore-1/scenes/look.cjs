'use strict';
/* node scenes/look.cjs out.png x0 x1 y0 y1 hour season tide     the bare ground of any window: for the hand that draws */
const St = require('../lib/stage.cjs'), [, , out, ...a] = process.argv, box = a.slice(0, 4).map(Number), t = Date.now(), s = St.open(box, a[4] || 'day', { season: a[5] || 'summer', tide: a[6] == null ? undefined : +a[6] }), r = s.finish(); St.save(out, r); console.log(out, r.w, r.h, Date.now() - t, 'ms');

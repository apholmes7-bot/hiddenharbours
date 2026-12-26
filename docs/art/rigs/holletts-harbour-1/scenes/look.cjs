'use strict';
/* node scenes/look.cjs x0 x1 y0 y1 day|night|storm|fog|dawn spring|summer|autumn|winter out.png [hour] [packet]    any box of the region as the lists have it. Leaves out what is not drawn yet */
process.env.LOOSE = '1'; const [, , a, b, c, d, hour = 'day', season = 'summer', out = 'look.png', t, pk] = process.argv, St = require('../lib/stage.cjs'), W = require('./world.cjs'), s = St.open([a, b, c, d].map(Number), hour, { season });
W.all(s, { t: t ? +t : hour === 'night' ? 20 : 11, wx: hour === 'dawn' ? 'day' : hour, season, packet: pk === 'packet' }); const r = s.finish(); St.save(out, r); console.log(out, r.w, r.h, 'lamps', r.lamps);

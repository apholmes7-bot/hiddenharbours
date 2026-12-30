'use strict';
/* The tide as the game reckons it, with this port's own size: mean 0, 5.0 m either way at springs, 0.45 of that at neaps, one turn in 12.42 game hours. Used by the plan, the lists and the checks. */
const P = require('./places.cjs'), T = 12.4206, NEAP = .45;
const env = (day) => NEAP + (1 - NEAP) * (.5 + .5 * Math.cos(2 * Math.PI * day / 14)), at = (hour, day = 0) => P.TIDE * env(day + hour / 24) * Math.sin(2 * Math.PI * (hour + 1) / T);
/* of one turn of 12.42 h, how many hours the water stands above z */
const above = (z, amp) => z <= -amp ? T : z >= amp ? 0 : T * (.5 - Math.asin(z / amp) / Math.PI), r1 = (v) => +v.toFixed(1);
/* a berth's day: hours afloat in every turn at springs and at neaps, and hours with a dry bed to walk on */
const berthTide = (bed, draught) => ({ floats_from: +(bed + draught).toFixed(2), afloat_h: { spring: r1(above(bed + draught, P.TIDE)), neap: r1(above(bed + draught, P.TIDE * NEAP)) }, dry_h: { spring: r1(T - above(bed, P.TIDE)), neap: r1(T - above(bed, P.TIDE * NEAP)) }, water: { full: +(P.TIDE - bed).toFixed(2), neap_high: +(P.TIDE * NEAP - bed).toFixed(2) } });
/* which of the five waters a level is nearest to in use, and the tide words the people go by */
const word = (z) => z > 2 ? 'high' : z > -1.3 ? 'half' : 'low';
module.exports = { T, NEAP, at, above, berthTide, word, amp: (day) => P.TIDE * env(day) };

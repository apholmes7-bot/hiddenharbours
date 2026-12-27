'use strict';
/* The street lamps, from the plan, and how long the windows of each house burn. The rest of the night's light comes from lamps on buildings and things (each piece lists its own), from what people carry, and from ships.
   The game's sun goes down at 21:30 all the year round, so every until is later than that. until: the hour they go out; from: the hour they are lit again before dawn; dark: shut before dusk, no light at night; {}: all night. A city that never quite sleeps: the elevator, the mill, the roundhouse and the two signal cabins burn till morning, and the bakery is lit at two */
const P = require('../ground/places.cjs'), list = P.lamps.map(l => ({ c: l.piece, x: l.at[0], y: l.at[1], lit: 'dusk to dawn', id: l.id }));
const ALL = {}, EVE = { until: 22.5 }, LATE = { until: 23.75 }, SHOP = { dark: true }, SHOW = { until: 23 }; /* SHOW: a shop shut for the day, but its window left lit until eleven, for people walking home */
const GLASS = Object.assign({}, ...[
  [ALL, 'great_elevator track_shed roundhouse coal_stage cabin_east cabin_west yard_office boilers machine_hall grinders finishing wood_room station hospital keeper harbour_office bunkhouse tugs_house fire'],
  [LATE, 'hotel tavern seamens_hall pictures boarding_a boarding_b lunch_a lunch_counter union mill_canteen'], [SHOW, 'barber drugs hardware general grocer boots tea chandler outfitter exchange'], [EVE, 'rink library town_hall school nurses church_brick church_dome church_white chapel tea_hut post'],
  [SHOP, 'feed machinery laundry smith mill_office store_a store_b market'], [{ from: 4.5, until: 22 }, 'express freight_house flour_mill elevator_old fish ice_house machine_shop car_shop freight_shed_a freight_shed_b paper_shed lumber_shed'], [{ from: 2 }, 'bakery']].map(([g, l]) => Object.fromEntries(l.split(' ').map(n => [n, g]))));
/* a hundred and twenty houses do not go to bed at one hour: each its own, from its name; the shift workers' rows are lit again early */
const own = (n) => { let h = 7; for (const c of n) h = (h * 31 + c.charCodeAt(0)) >>> 0; return { until: [22, 22.25, 22.5, 22.75, 23, 23.5][h % 6], from: /row|back/.test(n) ? [5, 5.25, 5.5][h % 3] : [5.5, 5.75, 6][h % 3] }; }, glass = (n) => GLASS[n] || (/^house_/.test(n) ? own(n) : EVE);
/* are they lit at hour t of a night? A storm day is dark enough for lamps from morning on */
const lit = (n, now) => { const g = glass(n), t = now.t; if (now.wx === 'storm' && !g.dark) return true; if (g.dark) return false; if (t >= 6 && t < 21.5) return true; return t > 12 ? !g.until || t < g.until : !Object.keys(g).length || g.from != null && t >= g.from; };
/* fires people work at: out at noon, at night and on Sundays */
const FIRES = { smith: [[7, 12], [13, 18]] }, burning = (n, now) => !FIRES[n] || now.day !== 'sunday' && FIRES[n].some(([a, b]) => now.t >= a && now.t < b);
module.exports = { list, GLASS, FIRES, glass, lit, burning };

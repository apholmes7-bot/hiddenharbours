'use strict';
/* The street lamps, from the plan. The rest of the night's light comes from lamps on buildings (each piece lists its own), from fires, and from what people carry. lit: from dusk to dawn, and all day in a storm.
   GLASS: how long the windows and the door lamp of a house burn. A town asleep is dark but for its street lamps, the sea lights and one bakery. until: the hour they go out; from: the hour they are lit again before dawn; part: only then; hours: by day as well, a fire people work at. */
const P = require('../ground/places.cjs'), list = P.lamps.map(l => ({ c: l.piece, x: l.at[0], y: l.at[1], lit: 'dusk to dawn', id: l.id }));
const GLASS = { inn: { until: 23.5 }, bakery: { until: 21, from: 2 }, church: { until: 21.5 }, doctor: { until: 24 }, pilot: {}, pilot_boat: {}, port_office: {}, cabin: { part: 'sap', hours: [[7, 22]] }, oven: { hours: [[8, 11]] }, yard_forge: { hours: [[7, 12], [13, 18]] }, smith: { until: 21 }, foundry: { until: 19 }, mill: { until: 18.5 } }, glass = (id) => GLASS[id] || { until: 22.5 };
/* are they lit? at hour t of a night */
const lit = (id, now, part) => { const g = glass(id), t = now.t; if (g.part && g.part !== part) return false; if (g.hours && !g.hours.some(([a, b]) => t >= a && t < b)) return false; if (g.hours || now.wx === 'storm' || t >= 6 && t < 17) return true; return t > 12 ? !g.until || t < g.until : !Object.keys(g).length || t >= (g.from || 4.6); };
module.exports = { list, GLASS, glass, lit };

'use strict';
/* The floats of the small boats, piece by piece, from the plan's numbers: the same list for the pictures and for the game side. Every float rides the tide. The gangway hangs from the quay's lip with the
   two piles that hold the floats: it does not move, it changes its slope, and there is a picture for every 0.55 m of tide. */
const P = require('../ground/places.cjs'), g = P.gangway, main = P.floats[0], list = [], F = (c, x, y, o) => list.push(Object.assign({ id: 'float.epw_piece_' + (list.length + 1), c, x: +x.toFixed(2), y: +y.toFixed(2) }, o));
F('wh_gangway_p11', g.hinge[0], g.hinge[1], { hinge: true, key: main.at[1] + .9, byTide: { '-2.2': 'wh_gangway_m22', '-1.65': 'wh_gangway_m17', '-1.1': 'wh_gangway_m11', '-0.55': 'wh_gangway_m06', 0: 'wh_gangway_000', 0.55: 'wh_gangway_p06', 1.1: 'wh_gangway_p11', 1.65: 'wh_gangway_p17', 2.2: 'wh_gangway_p22' }, of: g.id });
for (let x = main.at[0] - main.length / 2 + 6; x < main.at[0] + main.length / 2; x += 12) F('wh_float_12', x, main.at[1], { key: main.at[1] + 1, of: main.id });
for (const f of P.floats.slice(1)) F('wh_float_ns_12', f.at[0], f.at[1], { key: main.at[1] - .5, of: f.id });
module.exports = { list };

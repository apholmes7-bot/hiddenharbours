'use strict';
/* The lamp posts of the plan, with the picture each one has. Lit from dusk to dawn. */
const P = require('../ground/places.cjs'), PIC = { wharf: 'ph_lamp_wharf', street: 'ph_lamp_street' };
const list = P.lamps.map(l => ({ id: l.id, c: /bridge|hard/.test(l.id) ? 'ph_lamp_bridge' : PIC[l.c], x: l.at[0], y: l.at[1] }));
/* a small light at the head of every long ladder: the one that matters when you come in at night */
for (const [k, x] of [['a', -52.4], ['b', -30.6], ['c', -6.4], ['d', 10.6], ['e', 51.4]]) list.push({ id: 'lamp.phg_ladder_' + k, c: 'ph_lamp_ladder', x: x + .7, y: 70.25, ladder: x });
module.exports = { list };

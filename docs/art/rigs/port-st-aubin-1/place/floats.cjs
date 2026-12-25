'use strict';
/* The floats: they ride the tide. key: their far edge, so whoever stands on one is drawn after it. The one under the church is drawn up on the quay's back for the winter; the pilots' stays, in the lead they keep sawn open. */
const P = require('../ground/places.cjs'), C = { 'float.psa_small': 'float_small', 'float.psa_pilot': 'float_pilot' };
module.exports = { list: P.floats.map(f => ({ id: f.id, c: C[f.id], x: f.at[0], y: f.at[1] - f.width * .643 / 2, key: f.at[1] + f.width / 2, ...(f.id === 'float.psa_pilot' ? {} : { part: 'open' }) })) };

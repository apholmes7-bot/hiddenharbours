'use strict';
/* The floats: they ride the tide. */
const P = require('../ground/places.cjs'), C = { 'float.psa_small': 'float_small', 'float.psa_pilot': 'float_pilot' };
module.exports = { list: P.floats.map(f => ({ id: f.id, c: C[f.id], x: f.at[0], y: f.at[1] - f.width * .643 / 2, key: f.at[1] - .5, part: 'open' })) };

'use strict';
/* The street lamps, from the plan. The rest of the night's light comes from lamps on buildings (each piece lists its own), from fires, and from what people carry. lit: from dusk to dawn, and all day in a storm. */
const P = require('../ground/places.cjs'), list = P.lamps.map(l => ({ c: l.piece, x: l.at[0], y: l.at[1], lit: 'dusk to dawn', id: l.id }));
module.exports = { list };

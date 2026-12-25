'use strict';
/* The lamp posts, from the plan: five on the wharf, seven ashore. Lit from dusk to dawn by the game's own daylight, and all day in fog and storm. The range lamps burn on their marks, the rest of the night's light comes out of windows. */
const P = require('../ground/places.cjs');
module.exports = { list: P.lamps.map(l => ({ c: /wharf_/.test(l.id) ? 'wharf_lamp' : 'land_lamp', x: l.at[0], y: l.at[1], id: l.id, lit: 'dusk to dawn' })) };

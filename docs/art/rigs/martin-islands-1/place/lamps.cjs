'use strict';
/* The lamp posts, from the plan: five on the wharf, seven ashore; and what every light and every fire of the islands goes by.
   DARK: from dusk to dawn, by the game's own daylight. FOUL: those hours, and all day in fog and storm: the posts, the marks and the bell. The rest of the night's light comes out of windows.
   fires: when each smokehouse burns; its coals glow and its vents smoke then, and at no other time. In the herring run four burn, later one is kept in, in autumn two. */
const P = require('../ground/places.cjs'), DARK = 'dusk to dawn', FOUL = 'dusk to dawn, and all day in fog and storm', RUN = 'spring|early summer';
module.exports = { DARK, FOUL, fires: { smoke_1: { season: RUN }, smoke_2: { season: RUN }, smoke_3: { t: [[0, 24]] }, smoke_5: { season: RUN + '|autumn' } }, list: P.lamps.map(l => ({ c: /wharf_/.test(l.id) ? 'wharf_lamp' : 'land_lamp', x: l.at[0], y: l.at[1], id: l.id, lit: FOUL })) };

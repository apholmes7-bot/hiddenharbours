'use strict';
/* The lamp posts. Every light of the night comes from one of these, from a lamp on a building (its own list of lamps) or from a boat. lit: from dusk to dawn, by the game's own daylight, winter and summer, and all day in a storm or a fog. */
const list = [], NIGHT = 'dusk to dawn, and all day in a storm or a fog', L = (c, x, y, o) => list.push(Object.assign({ c, x, y, lit: NIGHT }, o));
for (let x = -76; x <= 140; x += 16) L('lamp_wharf_double', x, -33.4, { id: 'lamp.epw_wharf_' + (x + 92) / 16 });
for (const [i, x] of [-108, -92, -66, -44, -28, -12, 6, 47, 64, 82, 100, 118].entries()) L('lamp_wharf', x, 33.2, { id: 'lamp.epw_quay_' + (i + 1) });
for (const [i, [x, y]] of [[-90, 66], [-54, 70], [-10, 70], [24, 66], [58, 73.1], [118, 58], [142, 66], [183, 64], [200, 40], [206, -6], [190, -31]].entries()) L('lamp_yard', x, y, { id: 'lamp.epw_court_' + (i + 1) });
for (const [i, [x, y]] of [[168, -78.4], [204, -84], [198, -110], [150, -106]].entries()) L('lamp_yard', x, y, { id: 'lamp.epw_yard_post_' + (i + 1) });
for (let x = -97, i = 1; x <= 196; x += 22, i++) L('lamp_street', x, 100.3, { id: 'lamp.epw_street_' + i });
for (const [i, [x, y]] of [[-49.7, 82.6], [55, 82.6], [-2.8, 116], [2.4, 130.4], [48, 132.4], [92, 132.4], [147, 133], [-10, 151], [-206, 99.4], [232, 24.4], [282, 24.6], [330, 24.8], [108.6, 31.4]].entries()) L('lamp_street', x, y, { id: 'lamp.epw_way_' + (i + 1) });
for (const [c, x, y, id] of require('./pier.cjs').lamps) L(c, x, y, { id: 'lamp.epw_' + id, part: 'cargo_pier', q: { z0: 3.4 } });
module.exports = { list };

'use strict';
/* core.cjs: the outskirts pass's painter, loaded and not copied, with the few ramps this place needs beside it. */
const K = require('../../nmc-outskirts-1/lib/core.cjs');
const MORE = {
  brik: ['3d1f1a', '54291f', '6d3425', '83402b', '975036', 'aa6447'],          // the grocery's brick, read off today's sheet
  cool: ['121a24', '21323f', '3c5a68', '6f98a4', 'abced3', 'dbeff0', 'f2f6ff'], // white LED, for the night pictures only
  pink: ['7a2f4c', 'a84468', 'cf6488', 'e694ac', 'f3c3cd'],
  purp: ['3a2a4e', '55406f', '755a93', '9a80b5', 'c1abd2'],
  mulch: ['33231b', '432e22', '553a2a', '684a36', '7d5b43'],
  tile: ['8d918b', 'a3a69e', 'b7b9af', 'c9cabf', 'd9d9ce', 'e8e7dd'],
};
for (const n of Object.keys(MORE)) if (!K.ID[n]) { K.RAMPS[n] = MORE[n]; const r = K.NAMES.length; K.NAMES.push(n); K.ID[n] = MORE[n].map((h, s) => { K.RGB.push([0, 2, 4].map(i => parseInt(h.slice(i, i + 2), 16))); K.RAMP_OF.push(r); K.STEP_OF.push(s); return K.RGB.length - 1; }); }
K.LIGHT.add('cool'); if (K.RGB.length > 256) throw new Error('too many colours for a byte');
/* brightness 0 to 255, for contrast and for what stands dark against a light */
K.lum = (i) => { const q = K.RGB[i]; return q ? 0.3 * q[0] + 0.59 * q[1] + 0.11 * q[2] : 0; };
module.exports = K;

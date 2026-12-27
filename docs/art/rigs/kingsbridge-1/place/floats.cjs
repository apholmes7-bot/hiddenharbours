'use strict';
/* What rides the tide: the floats of the plan. at: the middle of the float's south edge; it lies on the water wherever the water stands */
const P = require('../ground/places.cjs');
/* the wharf kit's own floats, twelve metres each; their pivot is the middle */
const KIT = { x: 'wh_float_12', y: 'wh_float_ns_12' }, pieces = (f) => f.along === 'x' ? Array.from({ length: Math.round(f.length / 12) }, (_, i, n = Math.round(f.length / 12)) => ({ c: KIT.x, x: f.at[0] + (i - (n - 1) / 2) * 12, y: f.at[1] + f.width * .643 / 2 })) : [{ c: KIT.y, x: f.at[0], y: f.at[1] + f.length * .643 / 2 }];
module.exports = { pieces, list: P.floats.map(f => ({ pieces: pieces(f), id: f.id, at: f.at, length: f.length, width: f.width, along: f.along, what: f.what })) };

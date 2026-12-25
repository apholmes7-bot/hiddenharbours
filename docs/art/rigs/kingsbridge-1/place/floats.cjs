'use strict';
/* What rides the tide: the floats of the plan. at: the middle of the float's south edge; it lies on the water wherever the water stands */
const P = require('../ground/places.cjs');
module.exports = { list: P.floats.map(f => ({ id: f.id, at: f.at, length: f.length, width: f.width, along: f.along, what: f.what })) };

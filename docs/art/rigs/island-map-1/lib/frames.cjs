'use strict';
/* frames.cjs: the sums. X = ax + k x, Y = ay - k y. */
const { sum } = require('./fold.cjs');
module.exports = { island: sum(316, 178, 0.8), village: sum(258, 208, 3.2), wharf: sum(-148, 292, 3.2), coast: sum(309, 224, 0.25) };
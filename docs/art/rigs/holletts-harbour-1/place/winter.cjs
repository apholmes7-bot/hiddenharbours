'use strict';
/* Hard winter on the water: the shelf of ice that spray and tide build along the rock's foot, laid between the stages and never under one. The way in, the turning place and the wharf stay open.
   Each line is the rock's foot from west to east, map metres; it may climb 0.19 a metre and no more, or the ice leaves the rock. (The sheets of thin new ice in pieces/ice.cjs are drawn but not laid: one alone looks like a mat.) */
const { shelf } = require('./ice.cjs'), list = [];
[[[-60.6, 163.5], [-52.4, 165]], [[-41, 167.6], [-30, 169.4], [-13, 171.2]], [[5.2, 85.8], [13.2, 84.6]]].forEach((l, i) => list.push(...shelf(l, 'winter' + i)));
module.exports = { list };

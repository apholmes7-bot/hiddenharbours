'use strict';
/* Hard winter on the water: the shelf of ice that spray and tide build along the rock's foot, laid between the stages and never under one, and new ice, thin and grey, in the quiet corners of the bowl. The way in, the turning place and the wharf stay open.
   Each line is the rock's foot from west to east, map metres. */
const { shelf } = require('./ice.cjs'), F = require('../ground/field.cjs'), list = [];
[[[-85, 154.2], [-74.4, 157.4]], [[-64, 161.6], [-51, 165.1]], [[-41, 167.6], [-30, 169.4], [-13, 171.2]], [[5.4, 86.2], [16, 84.6]]].forEach((l, i) => list.push(...shelf(l, 'winter' + i)));
const NEW = ['ice_new_a', 'ice_new_b'], AT = [[-33.6, 164], [-25.4, 165.4], [-17.2, 166.6], [-29.6, 159.8], [-58.6, 157.6], [-60.4, 153.2], [-80.6, 150.4], [-101.4, 133], [-104.4, 128.6], [-126.4, 110.6], [-131, 106.4]];
AT.forEach(([x, y], i) => { if (F.height(x, y) < -1.6) list.push({ c: NEW[i % 2], x, y, season: 'winter', q: { flat: true, shadow: false } }); });
module.exports = { list };

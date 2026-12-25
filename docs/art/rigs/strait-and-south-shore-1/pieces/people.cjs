'use strict';
/* people.cjs: somebody with a camera. The keeper is with the house (pieces/cove_house.cjs), the light vessel's crew stand with their ship (pieces/lightship.cjs). Pivot: the ground between the feet. Winter clothes are the winter picture. */
const W = { photo_stand: 'photo_stand' };
module.exports = { list: Object.entries(W).map(([k, name]) => ({ name, draw: () => { const C = require('../lib/crew.cjs'); return Object.assign(C.make(k), { name, what: C.DEF.get(k).note }); } })) };

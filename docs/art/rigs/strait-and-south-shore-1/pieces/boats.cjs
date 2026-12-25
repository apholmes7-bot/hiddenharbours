'use strict';
/* boats.cjs: the small boats that come out here, with people in them. Hulls, people and oars are the kits' own (lib/aboard.cjs puts them together). Pivot: amidships on the waterline. */
const A = () => require('../lib/aboard.cjs'), C = () => require('../lib/crew.cjs');
const OIL = { b: { sex: 'm', hair: 'black', hairStyle: 'crop', beard: 'stubble', skin: 'tan', garment: 'oilskins', outfit: 'oil', hat: 'souwester', hatCol: 'oil' }, p: { footwear: 'rubber' } }, YOU = { b: { sex: 'm', hair: 'auburn', hairStyle: 'mop', skin: 'fair', garment: 'sweater', shirt: 'cream', outfit: 'denim', hat: 'watchcap', hatCol: 'rust' }, p: { footwear: 'rubber' } }, KEEP = 'peacoat';
const dirs = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'], add = (name, what, draw) => ({ name, what, draw: () => Object.assign(draw(), { name, what }) });
const row = (d, o = {}) => A().aboard('dory', d, { scheme: o.scheme || 'dory-buff', oars: 'row', swept: true }, [A().rower('dory', o.oil ? OIL : YOU, { t: o.t || 0 })]);
const photo = (d) => A().aboard('dory', d, { scheme: 'harbour-white', oars: 'resting', swept: true }, [{ d: Object.assign({}, C().def('photo_sit')), at: [0, .52, .09], face: 'star' }, { d: Object.assign({}, YOU, { clip: 'sitIdle', u: .3, empty: 1, opts: { seatZ: .216 } }), at: [0, -.75, .09], face: 'star' }]);
const motor = (d, st) => A().aboard('dory_motor', d, { scheme: 'pine-tar', state: st || 'dark', swept: true }, [A().helm('dory_motor', OIL)]);
module.exports = { list: [
  ...['E', 'SW', 'S', 'W', 'NE'].map(d => add('dory_row_' + d.toLowerCase(), 'the dory under oars', () => row(d))), ...['E', 'W', 'NW'].map(d => add('dory_photo_' + d.toLowerCase(), 'a dory lying still, a camera up', () => photo(d))),
  ...['SW', 'E', 'W', 'S'].map(d => add('dory_motor_' + d.toLowerCase(), 'the dory with her small engine', () => motor(d))), ...['W', 'E', 'SW'].map(d => add('dory_motor_' + d.toLowerCase() + '_lit', 'the same at night, one white light on a staff', () => motor(d, 'underway'))),
] };

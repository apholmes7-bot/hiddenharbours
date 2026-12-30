'use strict';
/* More of the harbour's own cars, nose west, for the waiting lanes: the city's vehicle drawing (life.cjs) on the car kits, in paints the kits already have. */
const L = require('./life.cjs'), W = 2, CARS = { c_sedan_blue_w: ['sedan', 'harbourBlue'], c_sedan_maroon_w: ['sedan', 'maroon'], c_sedan_silver_w: ['sedan', 'silverGrey'], c_suv_silver_w: ['suv', 'silver'], c_suv_blue_w: ['suv', 'midnightBlue'], c_suv_red_w: ['suv', 'fadedRed'], c_van_champagne_w: ['van', 'champagne'], c_van_teal_w: ['van', 'harbourTeal'] };
const N = Object.fromEntries(Object.entries(CARS).map(([k, v]) => ['ns' + k.slice(1), v]));
module.exports = { list: () => Object.keys(N), make: (name) => { const [rig, preset] = N[name], c = L.vehicle({ rig, preset, dir: W }); return Object.assign({ name }, L.trim(Object.assign({ name }, c)), { name, group: 'vehicles', note: rig + ', ' + preset + ', nose west' }); } };

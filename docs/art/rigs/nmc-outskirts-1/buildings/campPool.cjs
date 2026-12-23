'use strict';
/* The campground pool in the season: open from the first warm week to the last. light0 to light3 slide over the water. */
module.exports = { name: 'NmcOutskirts_campPool', today: 'NmcCamp_poolArea', era: 'mid', front: 3.9, draw: () => require('../lib/pool.cjs')(false) };

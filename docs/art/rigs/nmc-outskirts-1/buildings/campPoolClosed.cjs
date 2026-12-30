'use strict';
/* The same pool, shut for the winter: the cover laced down, the sail furled, the loungers under a sheet. Show it in place of campPool. */
module.exports = { name: 'NmcOutskirts_campPoolClosed', today: 'NmcCamp_poolArea', era: 'mid', front: 3.9, extraPicture: true, draw: () => require('../lib/pool.cjs')(true) };

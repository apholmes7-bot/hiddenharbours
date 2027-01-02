'use strict';
/* host.cjs: kit 1's own context (The Big Pot, the shop fittings, the village paints), loaded as it is, and this kit's files on top. */
const path = require('path'), vm = require('vm'), H = require('../../shops-you-fit-out-1/lib/host.cjs');
const KIT = path.resolve(__dirname, '..'), OWN = ['data/colours.js', 'data/regions.js', 'shopMaker.js', 'data/goods.js', 'parts/fittings.js', 'parts/groupFittings.js']; let ready = null;
function load() { if (ready) return ready; const ctx = H.load(); for (const f of OWN) vm.runInContext(H.lf(path.join(KIT, f)), ctx, { filename: f }); return (ready = ctx); }
module.exports = Object.assign({}, H, { KIT, OWN, load });

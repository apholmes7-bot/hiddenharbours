'use strict';
/* contact-sheet.cjs: the north creek's review sheets.   node docs/art/rigs/north-creek-bake/contact-sheet.cjs [outDir] */
const path = require('path'), { CFG } = require('./bake.cjs'), { sheets } = require('./sheets.cjs');
/* before this bake the set pieces kit could draw the docks; the houses could not load and the yard props had no rig */
sheets(Object.assign({}, CFG, { review: path.resolve(process.argv[2] || path.join(__dirname, 'review')), before: (s) => /^NmcSetPieces/.test(s.kit) ? 'rig' : 'none' }));

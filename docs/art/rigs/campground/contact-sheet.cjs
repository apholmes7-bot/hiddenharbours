'use strict';
/* contact-sheet.cjs: the campground's review sheets.   node docs/art/rigs/campground/contact-sheet.cjs [outDir] */
const path = require('path'), { CFG } = require('./bake.cjs'), { sheets } = require('../north-creek-bake/sheets.cjs');
/* before this bake the set pieces kit and the camper kit could draw their pieces; the campground kit did not exist */
sheets(Object.assign({}, CFG, { review: path.resolve(process.argv[2] || path.join(__dirname, 'review')), before: (s) => /^(NmcSetPieces|"?CamperIso)/.test(s.kit) ? 'rig' : 'none' }));

/* Nine Mile Creek people 1: which clips each person is shown in. Their walk, their two idle moves, and one clip with something in the hands
   for those who have one. The sheets draw these and the checks look at every frame of them. */
'use strict';
const L = require('./load.cjs');
const OBJECT = { colette_vidal: 'displayIdle', maureen_keating: 'carryParcelWalk', delphine_thibodeau: 'carryBucketWalk', pauline_cormier: 'stackShelf', effie_campbell: 'wipeDown', georgina_denny: 'tallyBook', toby_denny: 'carryCrateWalk', hughie_campbell: 'lineMakeFast', innis_beaton: 'lineCatch', duncan_macphee: 'wipeDown', gerard_muise: 'sweep' };
/* a stooped person walks stooped, in the game as here */
const walkOf = (p) => p.person.stance === 'stooped' ? 'walkStooped' : 'walk';
const clipsOf = (p) => ['idle', walkOf(p)].concat(p.fidgets, OBJECT[p.key] || []);
module.exports = { OBJECT, walkOf, clipsOf, ROWS: L.PEOPLE.filter((p) => L.NEW.includes(p.key)) };

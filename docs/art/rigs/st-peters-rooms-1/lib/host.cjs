'use strict';
/* host.cjs: the room rig and the plan rig in one context; the furniture kit's drawing beside it. Node 18+, built-ins only. */
const fs = require('fs'), path = require('path'), vm = require('vm'), FH = require('../../home-furniture-1/lib/host.cjs'), D = require('../../home-furniture-1/lib/draw.cjs'), CV = require('../../home-furniture-1/review/canvas.cjs');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..'), ROOM = 'village-return/houses-kit/Art/interiorIsoRig.js'; let _r = null;
function rooms() { if (_r) return _r; const c = vm.createContext({ console }); for (const f of [ROOM, 'st-peters-rooms-1/roomPlanRig.js']) vm.runInContext(fs.readFileSync(path.join(RIGS, f), 'utf8'), c, { filename: f }); return (_r = c.RoomPlan); }
const shells = JSON.parse(fs.readFileSync(path.join(KIT, 'data/shells.json'), 'utf8'));
module.exports = { KIT, RIGS, ROOT: FH.ROOT, ROOM, FH, D, CV, rooms, shells };

'use strict';
/* host.cjs: one vm context holding the sky, the shared light pass, the stores kit's builders, the tavern furniture kit and this
   kit's pieces. Node 18+, built-ins only. The furniture kit's own lib (its PNG reader and writer, its look pass and its
   eight-facing draw) is required as it is, so a piece here goes through exactly the passes a piece there does. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..');
const FURN = path.join(RIGS, 'tavern-flat-and-bar-kit');
const FH = require(path.join(FURN, 'lib/host.cjs')), D = require(path.join(FURN, 'lib/draw.cjs')), LOOK = require(path.join(FURN, 'lib/look.cjs'));
const FILES = FH.FILES.concat(['tavern-stage-and-kitchen-kit/tavernStageKitchen.js']);
/* the furniture kit's lib files this kit runs through, and its rig (for sources.json) */
const BORROWED = ['tavern-flat-and-bar-kit/lib/host.cjs', 'tavern-flat-and-bar-kit/lib/draw.cjs', 'tavern-flat-and-bar-kit/lib/look.cjs'];
function load() { const ctx = vm.createContext({ console }); for (const f of FILES) vm.runInContext(FH.lf(path.join(RIGS, f)), ctx, { filename: f }); return ctx; }
/* the furniture kit's draw reads its pieces from ctx.TavernFurniture: hand it this kit's table in that place */
const view = (ctx) => ({ TavernFurniture: ctx.TavernStageKitchen, WeatherSky: ctx.WeatherSky, NmcStores: ctx.NmcStores });
module.exports = { KIT, RIGS, ROOT, FURN, FILES, BORROWED, load, view, D, LOOK, png: FH.png, unpng: FH.unpng, lf: FH.lf, shaText: FH.shaText, shaBytes: FH.shaBytes };

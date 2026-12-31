'use strict';
/* host.cjs: one context holding the shop fittings kit (which loads the stores kit's builders and the tavern furniture), the village kit's
   paints and roofs, the main street kit's glass painter and room shell, and this kit's own files. The others are loaded as they are, never edited.
   Node 18 or newer, built-ins only. */
const path = require('path'), vm = require('vm'), F = require('../../shop-fittings-1/lib/host.cjs');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..');
const BORROWED = ['st-peters-village-1/parts/common.js', 'nine-mile-creek-1/nineMileCreek1.js', 'nmc-rooms-1/rooms.js'];
const OWN = ['shopsYouFitOut.js', 'parts/bigPot.js', 'parts/bigPotThings.js', 'parts/bigPotRoom.js'];
let ctx = null;
function load() {
  if (ctx) return ctx; ctx = F.load();
  for (const f of BORROWED) vm.runInContext(F.lf(path.join(RIGS, f)), ctx, { filename: f });
  for (const f of OWN) vm.runInContext(F.lf(path.join(KIT, f)), ctx, { filename: f });
  return ctx;
}
module.exports = { KIT, RIGS, ROOT, OWN, BORROWED, load, png: F.png, unpng: F.unpng, lf: F.lf, shaText: F.shaText, shaBytes: F.shaBytes };

'use strict';
/* host.cjs: one vm context holding the renderer files and the tavern kit (loaded, never edited), then this kit's own files on top of
   them. The tavern kit's host gives the PNG reader and writer. Node 18+, built-ins only. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const T = require('../../../../tavern-flat-and-bar-kit/lib/host.cjs');
const KIT = path.resolve(__dirname, '..');
const HOME = ['homeFurniture.js', 'parts/house.js', 'parts/living.js', 'parts/work.js'].map((f) => 'borrowed/home-furniture-1/' + f);   // a copy, see its NOTE.md
const OWN = ['shopFittings.js', 'parts/goods.js', 'parts/bones.js', 'parts/goods2.js', 'parts/trades.js', 'parts/shops1.js', 'parts/shops2.js', 'parts/work.js', 'parts/closing.js'];
function load(extra) {
  const ctx = T.load();
  for (const f of HOME.concat(OWN)) { const p = path.join(KIT, f); if (fs.existsSync(p)) vm.runInContext(T.lf(p), ctx, { filename: f }); }
  for (const p of extra || []) vm.runInContext(T.lf(p), ctx, { filename: path.basename(p) });
  return ctx;
}
module.exports = { KIT, RIGS: T.RIGS, ROOT: T.ROOT, OWN, load, png: T.png, unpng: T.unpng, lf: T.lf, shaText: T.shaText, shaBytes: T.shaBytes };

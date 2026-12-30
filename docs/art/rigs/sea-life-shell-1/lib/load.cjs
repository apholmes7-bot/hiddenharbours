'use strict';
/* Loads the rigs in the order the game needs.  load() -> a fresh global with the old rigs and ours in front; load({ old: true })
   stops before ours, for the pictures of today. */
const fs = require('fs'), path = require('path'), vm = require('vm'), { KIT, ROOT } = require('./util.cjs');
const RIGS = path.join(ROOT, 'docs/art/rigs');
const OLD = ['deck-loop-kit/Art/isoSolid.js', 'catch-pass-2-kit/Art/fishIsoRig2.js', 'catch-pass-2-kit/Art/shellfishRig2.js', 'catch-pass-2-kit/Art/crustaceanRig2.js', '#shim',
  'catch-pass-2-kit/Art/catchKit2.js', 'coast-species-kit/Art/coastSpeciesRig.js', 'carry-shellfish-kit/shellfishBeds.js', 'notebook-kit/Art/dialogueBubbleRig.js', 'notebook-kit/Art/notebookRig3.js', 'catch-pass-2-kit/Art/fieldGuidePlateRig.js'];
const OURS = ['seaLifeColours.js', 'crustBodies.js', 'pixelDraw.js', 'crustPixels.js', 'seaLifeCrust.js', 'seaLifePlates.js', 'seaLifeBeds.js', 'seaLifeShells.js', 'seaLifeDen.js', 'seaLifeBehaviour.js'];
const SHIM = `if (typeof ImageData === 'undefined') globalThis.ImageData = function (d, w, h) { this.data = d; this.width = w; this.height = h; };
if (typeof document === 'undefined') globalThis.document = { createElement: function () { var c = { width: 0, height: 0, __img: null }; c.getContext = function () { return { putImageData: function (i) { c.__img = i; } }; }; return c; } };`;
function load(o) {
  o = o || {}; const g = { console }; g.globalThis = g; vm.createContext(g);
  for (const f of OLD) vm.runInContext(f === '#shim' ? SHIM : fs.readFileSync(path.join(RIGS, f), 'utf8'), g, { filename: f });
  if (!o.old) for (const f of OURS) { const p = path.join(KIT, 'Art', f); if (fs.existsSync(p)) vm.runInContext(fs.readFileSync(p, 'utf8'), g, { filename: f }); }
  return g;
}
module.exports = { load, OLD, OURS };

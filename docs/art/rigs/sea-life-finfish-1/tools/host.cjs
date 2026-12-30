'use strict';
// Loads the fish rigs in their order in a clean context. host(false) leaves this folder's rig out.
const fs = require('fs'), path = require('path'), vm = require('vm');
const HERE = path.resolve(__dirname, '..'), ROOT = path.resolve(HERE, '..', '..', '..', '..');
const CHAIN = ['docs/art/rigs/catch-pass-2-kit/Art/fishIsoRig2.js', 'docs/art/rigs/coast-species-kit/Art/coastSpeciesRig.js'];
function host(withMine = true) {
  const ctx = { console }; ctx.globalThis = ctx; vm.createContext(ctx);
  for (const f of CHAIN) vm.runInContext(fs.readFileSync(path.join(ROOT, f), 'utf8'), ctx, { filename: f });
  if (withMine) vm.runInContext(fs.readFileSync(path.join(HERE, 'Art/finfishRig1.js'), 'utf8'), ctx, { filename: 'finfishRig1.js' });
  return ctx;
}
module.exports = { host, HERE, ROOT, ISO: path.join(ROOT, 'Assets/_Project/Art/Fishing/Iso') };

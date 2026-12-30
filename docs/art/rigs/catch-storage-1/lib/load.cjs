'use strict';
/* Loads the animals, then this folder's rigs in their order, all into one global.  load() -> { A, g }. */
const fs = require('fs'), path = require('path'), vm = require('vm'), animals = require('./animals.cjs');
const ART = path.join(__dirname, '..', 'Art'), ORDER = ['storageFaces.js', 'catchFill.js', 'catchSeeds.js', 'catchLooks.js', 'storagePail.js', 'storageHod.js', 'storageCarry.js', 'storageCrate.js', 'storageLaid.js', 'storageHeld.js', 'storageDeck.js', 'storageWater.js'];
let G = null;
function load() { if (G) return G; const A = animals.load(), g = { console }; g.globalThis = g; vm.createContext(g); g.StorageAnimals = A;
  for (const f of ['carry-shellfish-kit/solid.js', 'carry-shellfish-kit/containers.js', 'deck-loop-kit/Art/isoSolid.js', 'catch-pass-2-kit/Art/clamHodRig.js', 'deck-crate-kit/deckCrateRig.js']) vm.runInContext(fs.readFileSync(path.join(animals.RIGS, f), 'utf8'), g, { filename: f });
  for (const f of ORDER) { const p = path.join(ART, f); if (fs.existsSync(p)) vm.runInContext(fs.readFileSync(p, 'utf8'), g, { filename: f }); } return (G = { A, g }); }
module.exports = { load, ORDER };

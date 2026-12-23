'use strict';
// Loads the painter, the shared body and the animals; Node 18+, no packages.
const fs = require('fs'), path = require('path'), KIT = path.join(__dirname, '..'), RIGS = path.join(KIT, '..'), ROOT = path.join(RIGS, '..', '..', '..');
const run = (f) => (0, eval)(fs.readFileSync(f, 'utf8') + '\n//# sourceURL=' + path.basename(f));
const ANIMALS = [['fox', 'redFoxIsoRig.js', 'RedFoxIso'], ['hare', 'snowshoeHareIsoRig.js', 'SnowshoeHareIso'], ['raccoon', 'raccoonIsoRig.js', 'RaccoonIso'], ['beaver', 'beaverIsoRig.js', 'BeaverIso'], ['coyote', 'coyoteIsoRig.js', 'CoyoteIso']];
for (const f of ['animalPainter.js', 'quadruped.js', 'props.js', 'openBins.js']) run(path.join(KIT, f));
const A = {}; for (const [k, f, g] of ANIMALS) if (fs.existsSync(path.join(KIT, f))) { run(path.join(KIT, f)); A[k] = globalThis[g]; A[k].file = f; A[k].global = g; }
const old = () => { run(path.join(RIGS, 'foxRig.js')); run(path.join(RIGS, 'seagullIsoRig.js')); run(path.join(RIGS, 'cormorantIsoRig.js')); return { fox: globalThis.Fox, gull: globalThis.SeagullIso, cormorant: globalThis.CormorantIso }; };
module.exports = { A, KIT, RIGS, ROOT, run, old, L: require('./img.cjs') };

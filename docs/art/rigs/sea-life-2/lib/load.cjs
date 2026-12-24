'use strict';
/* The rigs in their order: the shell kit's chain, the fish rigs, then this folder's.  Nothing older is edited. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..');
const shell = require(path.join(RIGS, 'sea-life-shell-1/lib/load.cjs')), U = require(path.join(RIGS, 'sea-life-shell-1/lib/util.cjs'));
const OURS = ['solidParts.js', 'lobster2.js', 'crab2.js', 'placed2.js', 'crustDraw2.js', 'den2.js', 'beds2.js', 'fish2.js', 'plates2.js'];
function load() { const g = shell.load(); for (const f of [path.join(RIGS, 'sea-life-finfish-1/Art/finfishRig1.js'), ...OURS.map((n) => path.join(KIT, 'Art', n))]) if (fs.existsSync(f)) vm.runInContext(fs.readFileSync(f, 'utf8'), g, { filename: path.basename(f) }); return g; }
module.exports = { load, loadOld: () => shell.load(), U, KIT, RIGS, ROOT, OURS };

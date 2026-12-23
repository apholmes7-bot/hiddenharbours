'use strict';
/* host.cjs: one vm context with the renderer files and the tavern kit (loaded, never edited), then this kit's own files. Node 18+, built-ins only. */
const fs = require('fs'), path = require('path'), vm = require('vm'), T = require('../../tavern-flat-and-bar-kit/lib/host.cjs'), KIT = path.resolve(__dirname, '..');
const OWN = ['fittings.js'].concat(fs.readdirSync(path.join(KIT, 'parts')).filter(f => f.endsWith('.js')).sort().map(f => 'parts/' + f));
function load() { const c = T.load(); for (const f of OWN) vm.runInContext(T.lf(path.join(KIT, f)), c, { filename: f }); return c; }
module.exports = { KIT, RIGS: T.RIGS, ROOT: T.ROOT, OWN, load, png: T.png, unpng: T.unpng, lf: T.lf, shaText: T.shaText, shaBytes: T.shaBytes };

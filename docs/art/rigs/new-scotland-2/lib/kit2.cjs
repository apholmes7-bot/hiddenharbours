'use strict';
/* the same ground kits as new-scotland-1/lib/kit.cjs, from the same files and in the same order, unedited. There they run in a sandbox of their own, where every Math is a slow question to the outside; here each file is
   a plain function that is handed its own world, `c`. Same pixels, a fraction of the time. */
const fs = require('fs'), path = require('path'), vm = require('vm'), RIGS = path.resolve(__dirname, '../..'), c = {};
c.globalThis = c; c.window = c; c.self = c;
const run = c.run = (src, name) => vm.runInThisContext('(function (globalThis, window, self) {' + src + '\n})', { filename: name }).call(c, c, c, c), L = (f) => run(fs.readFileSync(path.join(RIGS, f), 'utf8'), f);
for (const f of ['pixelLanguage', 'pxKit', 'pxKit2', 'weatherSky', 'terrainLight4', 'pxKit8', 'terrainLight5']) L('road-path-kit-v4/lib/' + f + '.js'); L('terrain/pass9/terrainLight6.js'); L('road-path-kit-v4/roadPathRig4.js'); L('ground-10/groundRig10.js');
module.exports = c;

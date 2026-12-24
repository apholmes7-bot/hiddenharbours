'use strict';
/* the ground kits, loaded once, unedited: pass 9's tiles and light, ground-10's kinds, road kit v4 */
const fs = require('fs'), path = require('path'), vm = require('vm'), RIGS = path.resolve(__dirname, '../..'), c = vm.createContext({ console, Math, Date }); c.globalThis = c; c.window = c;
const L = (f) => vm.runInContext(fs.readFileSync(path.join(RIGS, f), 'utf8'), c, { filename: f });
for (const f of ['pixelLanguage', 'pxKit', 'pxKit2', 'weatherSky', 'terrainLight4', 'pxKit8', 'terrainLight5']) L('road-path-kit-v4/lib/' + f + '.js'); L('terrain/pass9/terrainLight6.js'); L('road-path-kit-v4/roadPathRig4.js'); L('ground-10/groundRig10.js');
module.exports = c;

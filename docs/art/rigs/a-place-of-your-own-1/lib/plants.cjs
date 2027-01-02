'use strict';
/* plants.cjs: what grows on the lot before it is cleared, drawn by the land plant kit (plants-land-6), untouched. */
const fs = require('fs'), path = require('path'), vm = require('vm'), K = require('./kit.cjs');
const c = vm.createContext({ console }); vm.runInContext(fs.readFileSync(path.join(K.H.RIGS, 'plants-land-6/landPlantRig6.js'), 'utf8'), c, { filename: 'landPlantRig6.js' }); const L = c.LandPlantRig6, mem = new Map();
function plant(key, variant, season, stage, snow) { const k = [key, variant, season, stage, snow || 0].join('|'); if (!mem.has(k)) { const fr = L.frame(key, { variant: variant || 0, season: season || 'summer', stage: stage || 'mature' }); mem.set(k, K.D.crop({ w: fr.v.w, h: fr.v.h, px: fr.mdl.pivot.x, py: fr.mdl.pivot.y, rgba: new Uint8Array(L.relight(fr, snow ? Object.assign({}, K.Y.WeatherSky.at(K.D.SKY), { snow }) : K.Y.WeatherSky.at(K.D.SKY))) })); } return mem.get(k); }
module.exports = { plant, L };

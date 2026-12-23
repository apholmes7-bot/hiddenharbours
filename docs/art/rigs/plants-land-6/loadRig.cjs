'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const file = path.join(__dirname, 'landPlantRig6.js'), bytes = fs.readFileSync(file);
vm.runInThisContext(bytes.toString('utf8'), { filename: file });
vm.runInThisContext(fs.readFileSync(path.join(__dirname, 'bakeLandPlants.js'), 'utf8'), { filename: 'bakeLandPlants.js' });
module.exports = { rig: globalThis.LandPlantRig6, bake: globalThis.LandPlantBake6, sha256: crypto.createHash('sha256').update(bytes).digest('hex') };

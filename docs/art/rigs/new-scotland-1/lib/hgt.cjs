'use strict';
const png = require('./png.cjs'), path = require('path'); let H = null;
module.exports.hgt = (X, Y) => { if (!H) H = png.read(path.join(__dirname, '../ground/NewScotlandSeabed_HeightTex_plan.png')).codes; const i = Math.max(0, Math.min(1919, Math.floor(X * 2))), j = Math.max(0, Math.min(1119, Math.floor(Y * 2))); return -24 + 48 * H[j * 1920 + i] / 65535; };

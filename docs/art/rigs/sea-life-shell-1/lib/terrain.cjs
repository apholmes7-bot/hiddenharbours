'use strict';
/* The ground at St Peters, read from the game's own maps: height in metres (0 = mean water) and which paint is strongest. */
const path = require('path'), { ROOT, readPng, readGrey16 } = require('./util.cjs'), T = path.join(ROOT, 'Assets/_Project/Data/Terrain');
const H = readGrey16(path.join(T, 'StPetersSeabed_HeightTex.png')), S = 'ABCDEF'.split('').map((l) => readPng(path.join(T, `StPetersSplat${l}.png`)));
const ROCK = new Set(['Bg', 'Dr', 'Dg', 'Eg']), SOFT = new Set(['Bb', 'Ea']);
const index = (x, y) => Math.floor((260 - y) / 0.5) * H.w + Math.floor((x + 380) / 0.5);
const height = (x, y) => -13 + 25 * H.v[index(x, y)] / 65535;
function paint(x, y) { const i = index(x, y); let b = -1, n = ''; S.forEach((s, k) => { for (let q = 0; q < 4; q++) { const v = s.rgba[i * 4 + q]; if (v > b) { b = v; n = 'ABCDEF'[k] + 'rgba'[q]; } } }); return n; }
module.exports = { height, paint, ROCK, SOFT };

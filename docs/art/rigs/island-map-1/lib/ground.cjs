'use strict';
/* ground.cjs: the game's painted heights. One world unit is one metre both ways, row 0 of a picture is its north edge. */
const path = require('path'), { ROOT, png } = require('./kit.cjs');
const T = path.join(ROOT, 'Assets/_Project/Data/Terrain/');
/* file, size in metres, lowest and highest height, where the region's middle stands in the shared frame */
const REGIONS = {
  st_peters: { name: 'St Peters Island', file: 'StPetersSeabed_HeightTex.png', size: [760, 520], range: [-13, 12], origin: [760, -200], record: 'StPeters' },
  st_peters_pass9: { file: 'StPetersGround/GroundBase_StPetersSeabed_HeightTex_pass9.png', size: [760, 520], range: [-4, 7], origin: [760, -200], record: 'StPeters' },
  nine_mile_creek: { name: 'Nine Mile Creek', file: 'NineMileCreekGround/NineMileCreekGround_Height.png', size: [760, 560], range: [-6, 6], origin: [0, 0], record: 'NineMileCreek' },
  cumberland: { name: 'Cumberland', file: 'CumberlandGround/CumberlandSeabed_HeightTex_plan.png', size: [760, 560], range: [-6, 6], origin: [0, 560], record: 'Cumberland' },
  rice_point: { name: 'Rice Point', file: 'RicePointGround/RicePointSeabed_HeightTex_plan.png', size: [760, 360], range: [-10, 6], origin: [-760, -100], record: 'RicePoint' },
};
const HIGH = 2.2, LOW = -2.2;   // TideMeanLevel 0, TideAmplitude 2.2 in every region record
const cache = {};
function ground(id) { if (cache[id]) return cache[id]; const r = REGIONS[id], p = png.read(T + r.file), k = p.w / r.size[0], top = p.deep ? 65535 : 255;
  const cell = (i, j) => { i = Math.max(0, Math.min(p.w - 1, i)); j = Math.max(0, Math.min(p.h - 1, j)); return r.range[0] + p.v[(j * p.w + i) * p.n] / top * (r.range[1] - r.range[0]); };
  const inside = (x, y) => Math.abs(x) <= r.size[0] / 2 && Math.abs(y) <= r.size[1] / 2;
  const height = (x, y) => cell(Math.floor((x + r.size[0] / 2) * k), Math.floor((r.size[1] / 2 - y) * k));
  /** the middle height of a square m metres wide: what one dot of paper stands for */
  const mean = (x, y, m) => { let s = 0, c = 0; const q = 1 / k; for (let v = y - m / 2 + q / 2; v < y + m / 2; v += q) for (let u = x - m / 2 + q / 2; u < x + m / 2; u += q) { s += height(u, v); c++; } return c ? s / c : height(x, y); };
  return (cache[id] = Object.assign({ id, inside, height, mean }, r)); }
module.exports = { REGIONS, HIGH, LOW, ground, TERRAIN: T };
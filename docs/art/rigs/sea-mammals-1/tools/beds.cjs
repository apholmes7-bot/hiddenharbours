'use strict';
/* How deep the ground is. St Peters: the painted height picture. South Water: SouthWaterPlan.cs zones, composed as
   RectTidalTerrain.ElevationAtZones does. Copied in, not linked: if those files change, change these numbers. */
const fs = require('fs'), path = require('path'), zlib = require('zlib');
const REPO = path.resolve(__dirname, '../../../../..');
let H = null;
function heights() { if (H) return H; const b = fs.readFileSync(path.join(REPO, 'Assets/_Project/Data/Terrain/StPetersSeabed_HeightTex.png')); if (b[0] !== 137) throw new Error('StPetersSeabed_HeightTex.png is an LFS pointer: git lfs pull --include Assets/_Project/Data/Terrain/StPetersSeabed_HeightTex.png');
  let p = 8, w = 0, h = 0; const id = []; while (p < b.length) { const n = b.readUInt32BE(p), t = b.toString('ascii', p + 4, p + 8), d = b.subarray(p + 8, p + 8 + n); p += 12 + n; if (t === 'IHDR') { w = d.readUInt32BE(0); h = d.readUInt32BE(4); if (d[8] !== 16 || d[9] !== 0) throw new Error('expected 16 bit grey'); } else if (t === 'IDAT') id.push(d); }
  const raw = zlib.inflateSync(Buffer.concat(id)), bpl = w * 2, px = Buffer.alloc(bpl * h);
  for (let y = 0; y < h; y++) { const f = raw[y * (bpl + 1)]; for (let x = 0; x < bpl; x++) { const o = y * bpl + x, a = x >= 2 ? px[o - 2] : 0, u = y ? px[o - bpl] : 0, c = x >= 2 && y ? px[o - bpl - 2] : 0; let v = raw[y * (bpl + 1) + 1 + x]; if (f === 1) v += a; else if (f === 2) v += u; else if (f === 3) v += (a + u) >> 1; else if (f === 4) { const q = a + u - c, A = Math.abs(q - a), U = Math.abs(q - u), K = Math.abs(q - c); v += A <= U && A <= K ? a : U <= K ? u : c; } px[o] = v & 255; } }
  return (H = { w, h, at: (x, y) => { x = Math.max(0, Math.min(w - 1, x)); y = Math.max(0, Math.min(h - 1, y)); return -13 + 25 * px.readUInt16BE(y * bpl + x * 2) / 65535; } }); }
const stPeters = (x, y) => { const g = heights(), u = (x + 380) / 0.5 - 0.5, v = (260 - y) / 0.5 - 0.5, i = Math.floor(u), j = Math.floor(v), a = u - i, b = v - j; return (g.at(i, j) * (1 - a) + g.at(i + 1, j) * a) * (1 - b) + (g.at(i, j + 1) * (1 - a) + g.at(i + 1, j + 1) * a) * b; };
const DEEP = -70, ZONES = [[0, 600, 1200, 120, -20, 320], [-500, -150, 160, 90, -35, 150], [-900, 600, 130, 40, -7, 90], [250, 600, 130, 40, -4, 90], [950, 600, 130, 40, -4, 90]];
const southWater = (x, y) => { let e = DEEP; for (const [cx, cy, hx, hy, top, fall] of ZONES) { const d = Math.hypot(Math.max(Math.abs(x - cx) - hx, 0), Math.max(Math.abs(y - cy) - hy, 0)), u = Math.min(1, d / fall), s = u * u * (3 - 2 * u); e = Math.max(e, top + (DEEP - top) * s); } return e; };
module.exports = { 'region.st_peters': stPeters, 'region.south_water': southWater };

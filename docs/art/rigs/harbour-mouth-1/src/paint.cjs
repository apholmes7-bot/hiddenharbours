'use strict';
/* The ground and the water as a picture, from the region's own sheets. ground({x0, y1, w, h, ppm, tide, ...}) -> image; (x0, y1) is the north-west corner in local metres.
   The materials stand behind one switch: SET 'today' reads the tiles the game uses now; 'next' takes a folder of tiles by the same names (ground-10, coast-11) once they are baked:
     HBM_GROUND=/folder node scenes/...    A name the folder lacks falls back to today's. */
const path = require('path'), fs = require('fs'), P = require('../lib/png.cjs'), L = require('./lines.cjs');
const ROOT = path.resolve(__dirname, '../../../../..'), TODAY = path.join(ROOT, 'Assets/_Project/Art/Terrain'), NEXT = process.env.HBM_GROUND || '', G = path.join(__dirname, '../ground');
const NAME = { grass: 'Grass', marram: 'Marram', sand: 'Sand', shingle: 'Shingle', ripple: 'Ripple', shelf: 'Shelf', silt: 'Silt', dirt: 'Dirt', marsh: 'Marsh', sedge: 'Sedge', foreshore: 'Foreshore', talus: 'Talus', ledge: 'Ledge', rockweed: 'Rockweed', musselbed: 'Musselbed', oysterreef: 'Oysterreef', eelgrass: 'Eelgrass', irishmoss: 'Irishmoss', lawn: 'Lawn', mud: 'Mud', path: 'Path' }, KIND = Object.keys(NAME);
const { clamp, soft, hash } = L, tiles = {};
const tile = (k, step) => { const key = k + step; if (tiles[key]) return tiles[key]; const n = NAME[k] + ['_Lo', '', '_Hi'][step] + '.png', f = NEXT && fs.existsSync(path.join(NEXT, n)) ? path.join(NEXT, n) : path.join(TODAY, n), t = P.read(f); /* the one-tenth picture reads the same tile, eight pixels to one */
  const m = new Uint8ClampedArray(32 * 32 * 4); for (let y = 0; y < 32; y++) for (let x = 0; x < 32; x++) { let r = 0, g = 0, b = 0; for (let j = 0; j < 8; j++) for (let i = 0; i < 8; i++) { const q = ((y * 8 + j) * t.w + x * 8 + i) * 4; r += t.d[q]; g += t.d[q + 1]; b += t.d[q + 2]; } const q = (y * 32 + x) * 4; m[q] = r / 64; m[q + 1] = g / 64; m[q + 2] = b / 64; } t.m = m; return tiles[key] = t; };
let sheets = null;
function load() { if (sheets) return sheets; const hh = P.read(path.join(G, 'HarbourMouthSeabed_HeightTex_plan.png')), sp = 'ABCDEF'.split('').map(s => P.read(path.join(G, `HarbourMouthSplat${s}.png`))), n = hh.w * hh.h, kind = new Uint8Array(n); sp.forEach((s, k) => { for (let i = 0; i < n * 4; i++) if (s.d[i] > 127) kind[i >> 2] = k * 4 + (i & 3); }); return sheets = { hh, kind }; }
const height = (x, y) => { const { hh } = load(), c = clamp((x + 950) * 2 - .5, 0, hh.w - 1.001), r = clamp((219 - y) * 2 - .5, 0, hh.h - 1.001), i = Math.floor(c), j = Math.floor(r), f = c - i, g = r - j, v = (a, b) => hh.c[b * hh.w + a] * 25 / 65535 - 13; return (v(i, j) * (1 - f) + v(i + 1, j) * f) * (1 - g) + (v(i, j + 1) * (1 - f) + v(i + 1, j + 1) * f) * g; };
const kindAt = (x, y) => { const { hh, kind } = load(); return KIND[kind[clamp(Math.floor((219 - y) * 2), 0, hh.h - 1) * hh.w + clamp(Math.floor((x + 950) * 2), 0, hh.w - 1)]]; };
/* the sea in flat steps by the water over the bed; the shallowest let the bottom through */
const SEA = [[.35, [104, 134, 128], .42], [.9, [92, 126, 126], .62], [1.8, [80, 116, 120], .8], [3.2, [70, 106, 114], .92], [6.5, [61, 96, 106], 1], [99, [57, 91, 102], 1]];
/* metres to a line, held on a half-metre grid out to `reach`: cheap to ask for every pixel */
const field = (S, reach) => { const B = [Math.min(...S.map(p => p[0])) - reach, Math.min(...S.map(p => p[1])) - reach, Math.max(...S.map(p => p[0])) + reach, Math.max(...S.map(p => p[1])) + reach], w = Math.ceil((B[2] - B[0]) * 2) + 2, h = Math.ceil((B[3] - B[1]) * 2) + 2, g = new Float32Array(w * h).fill(1e3), at = new Float32Array(w * h); let s = 0;
  for (let i = 0; i + 1 < S.length; i++) { const [ax, ay] = S[i], [bx, by] = S[i + 1], vx = bx - ax, vy = by - ay, l = Math.hypot(vx, vy) || 1e-9; for (let r = Math.max(0, Math.floor((Math.min(ay, by) - reach - B[1]) * 2)); r <= Math.min(h - 1, (Math.max(ay, by) + reach - B[1]) * 2); r++) for (let c = Math.max(0, Math.floor((Math.min(ax, bx) - reach - B[0]) * 2)); c <= Math.min(w - 1, (Math.max(ax, bx) + reach - B[0]) * 2); c++) { const x = B[0] + c / 2, y = B[1] + r / 2, t = clamp(((x - ax) * vx + (y - ay) * vy) / (l * l), 0, 1), d = Math.hypot(x - ax - t * vx, y - ay - t * vy), q = r * w + c; if (d < g[q]) { g[q] = d; at[q] = s + t * l; } } s += l; }
  const f = (x, y) => { if (x <= B[0] || y <= B[1] || x >= B[2] || y >= B[3]) return 1e3; const u = (x - B[0]) * 2, v = (y - B[1]) * 2, i = Math.floor(u), j = Math.floor(v), a = u - i, b = v - j, q = j * w + i; return (g[q] * (1 - a) + g[q + 1] * a) * (1 - b) + (g[q + w] * (1 - a) + g[q + w + 1] * a) * b; };
  f.at = (x, y) => at[clamp(Math.round((y - B[1]) * 2), 0, h - 1) * w + clamp(Math.round((x - B[0]) * 2), 0, w - 1)]; return f; };
/* o: x0, y1 the north-west corner; w, h pixels; ppm 32 or 3.2; tide; over(x, y, z) -> [r, g, b] a road or a floor laid over the ground */
function ground(o) {
  const { x0, y1, w, h, ppm = 32, tide = 0, over, waves = true } = o, im = P.image(w, h, [0, 0, 0]), D = im.d, small = ppm < 8, S = load(), HH = S.hh, T = KIND.map(() => [null, null, null]), get = (k, s) => T[k][s] || (T[k][s] = tile(KIND[k], s));
  for (let py = 0; py < h; py++) { const y = y1 - (py + .5) / ppm, Y = Math.round(-y * 32); for (let px = 0; px < w; px++) { const x = x0 + (px + .5) / ppm, X = Math.round(x * 32);
    /* the edge between two kinds wanders at full size, so the sheet's 16 px squares never show */
    const ux = small ? 0 : (soft(X / 5, Y / 4, 71) - .5) * .9, uy = small ? 0 : (soft(X / 5, Y / 4, 72) - .5) * .9, z = height(x + ux * .5, y + uy * .5), wet = z < tide, q = (py * w + px) * 4; let d = 0, s = null, c0, c1, c2;
    if (wet) { d = tide - z + (soft(x / 6, y / 4, 75) - .5) * .5; for (s of SEA) if (d < s[0]) break; }
    const o_ = !wet && over ? over(x, y, z, X, Y) : null;
    if (o_) { c0 = o_[0]; c1 = o_[1]; c2 = o_[2]; } else if (s && s[2] === 1) { c0 = s[1][0]; c1 = s[1][1]; c2 = s[1][2]; } else {
      const k = S.kind[clamp(Math.floor((219 - y - uy) * 2), 0, HH.h - 1) * HH.w + clamp(Math.floor((x + ux + 950) * 2), 0, HH.w - 1)], v = soft(x / 9, y / 7, 73) + (soft(x / 2.3, y / 1.9, 74) - .5) * .3, t = get(k, v < .34 ? 0 : v > .68 ? 2 : 1);
      if (small) { const i = ((Y >> 3 & 31) * 32 + (X >> 3 & 31)) * 4; c0 = t.m[i]; c1 = t.m[i + 1]; c2 = t.m[i + 2]; } else { const i = ((Y & 255) * t.w + (X & 255)) * 4; c0 = t.d[i]; c1 = t.d[i + 1]; c2 = t.d[i + 2]; } }
    if (wet) { let up = 0; if (waves && !small) { const row = Math.floor(Y / 11), X2 = X + Math.floor(hash(row, 0, 76) * 900), cell = Math.floor(X2 / 90), u = X2 - cell * 90, len = 10 + hash(cell, row, 77) * 26; if (hash(cell, row, 78) > .72 && u < len && Y - row * 11 === 4 + (u > len * .3 && u < len * .7 ? 0 : 1)) up = d < .9 ? 14 : 9; } const a = s[2], b = s[1]; c0 = c0 * (1 - a) + (b[0] + up) * a; c1 = c1 * (1 - a) + (b[1] + up) * a; c2 = c2 * (1 - a) + (b[2] + up) * a; }
    D[q] = c0; D[q + 1] = c1; D[q + 2] = c2; } }
  return im; }
module.exports = { ground, field, height, kindAt, tile, SEA, KIND, load, TODAY, ROOT };

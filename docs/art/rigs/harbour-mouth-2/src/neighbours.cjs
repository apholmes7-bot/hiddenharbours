'use strict';
/* The regions round this one, read from the files the game uses today, never copied. Every place is given in THIS region's metres.
   of(id) -> {h(x, y), kind(x, y), box, row/col readers}; at(x, y) -> the neighbour that holds the point, or null */
const fs = require('fs'), path = require('path'), P = require('../lib/png.cjs');
const ROOT = path.resolve(__dirname, '../../../../..'), TER = path.join(ROOT, 'Assets/_Project/Data/Terrain'), ORIGIN = [1330, 279];
const KIND = ['grass', 'marram', 'sand', 'shingle', 'ripple', 'shelf', 'silt', 'dirt', 'marsh', 'sedge', 'foreshore', 'talus', 'ledge', 'rockweed', 'musselbed', 'oysterreef', 'eelgrass', 'irishmoss', 'lawn', 'mud', 'path', 'woodsfloor', 'heath', 'tilled'];
/* HBM_NEIGHBOURS=<folder> holds newer sheets by the same names (the new St Peters shoreline, before it is merged) */
const NEW = process.env.HBM_NEIGHBOURS, file = f => { const n = NEW && path.join(NEW, path.basename(f)); return n && fs.existsSync(n) ? n : path.join(TER, f); };
const SPEC = {
  city: { name: "Finnigan's Landing", region: 'FinnigansLanding', h: 'FinnigansLandingGround/FinnigansLandingSeabed_HeightTex_plan.png', s: 'FinnigansLandingGround/FinnigansLandingSplat' },
  cumberland: { name: 'Cumberland', region: 'Cumberland', h: 'CumberlandGround/CumberlandSeabed_HeightTex_plan.png', s: 'CumberlandGround/CumberlandSplat' },
  creek: { name: 'Nine Mile Creek', region: 'NineMileCreek', h: 'NineMileCreekGround/NineMileCreekGround_Height.png', s: 'NineMileCreekSplat', seabed: 'NineMileCreekGround/NineMileCreekGround.asset' },
  stpeters: { name: 'St Peters', region: 'StPeters', h: 'StPetersSeabed_HeightTex.png', s: 'StPetersSplat', seabed: 'StPetersSeabed.asset' },
  eastwater: { name: 'The East Water', region: 'EastWater', flat: -4 } };
const fileOf = id => SPEC[id].h ? file(SPEC[id].h) : '';
const num = (t, k) => { const m = new RegExp(k + ': \\{x: (-?[\\d.]+), y: (-?[\\d.]+)\\}').exec(t); return [+m[1], +m[2]]; }, memo = {};
const RANGE = { city: [-13, 12], cumberland: [-6, 6], creek: [-6, 6], stpeters: [-13, 12] };
function of(id) { if (memo[id]) return memo[id]; const q = SPEC[id], def = fs.readFileSync(path.join(ROOT, 'Assets/_Project/Data/Regions', q.region + '.asset'), 'utf8'), o = num(def, 'WorldOrigin'), c = num(def, 'WorldCenter'), s = num(def, 'WorldSizeMeters');
  const X0 = o[0] + c[0] - s[0] / 2 - ORIGIN[0], Y1 = o[1] + c[1] + s[1] / 2 - ORIGIN[1], r = { id, name: q.name, origin: o, size: s, box: [X0, Y1 - s[1], X0 + s[0], Y1] };
  if (q.flat != null) { r.h = () => q.flat; r.kind = () => 'silt'; r.painted = false; return memo[id] = r; }
  const H = P.read(file(q.h)), [lo, hi] = RANGE[id], ppm = H.w / s[0]; let K = null; const kinds = () => { if (K) return K; K = new Uint8Array(H.w * H.h).fill(255); 'ABCDEF'.split('').forEach((l, n) => { const f = file(q.s + l + '.png'); if (!fs.existsSync(f)) return; const t = P.read(f); if (t.w !== H.w || t.h !== H.h) throw new Error(f + ' is another size'); const best = r._b || (r._b = new Uint8Array(H.w * H.h)); for (let i = 0; i < t.d.length; i++) if (t.d[i] > best[i >> 2]) { best[i >> 2] = t.d[i]; K[i >> 2] = n * 4 + (i & 3); } }); return K; };
  const z = (a, b) => lo + (hi - lo) * H.c[Math.max(0, Math.min(H.h - 1, b)) * H.w + Math.max(0, Math.min(H.w - 1, a))] / 65535;
  Object.assign(r, { w: H.w, hgt: H.h, ppm, z, painted: true, h: (x, y) => { const u = Math.max(0, Math.min(H.w - 1.001, (x - X0) * ppm - .5)), v = Math.max(0, Math.min(H.h - 1.001, (Y1 - y) * ppm - .5)), i = Math.floor(u), j = Math.floor(v), f = u - i, g = v - j; return (z(i, j) * (1 - f) + z(i + 1, j) * f) * (1 - g) + (z(i, j + 1) * (1 - f) + z(i + 1, j + 1) * f) * g; },
    kind: (x, y) => KIND[kinds()[Math.max(0, Math.min(H.h - 1, Math.floor((Y1 - y) * ppm))) * H.w + Math.max(0, Math.min(H.w - 1, Math.floor((x - X0) * ppm)))]] || 'silt' }); return memo[id] = r; }
const ALL = Object.keys(SPEC), at = (x, y) => { for (const id of ALL) { const b = of(id).box; if (x >= b[0] && x <= b[2] && y >= b[1] && y <= b[3]) return of(id); } return null; };
module.exports = { fileOf, of, at, ALL, KIND, ORIGIN, ROOT, TER };

/* Nine Mile Creek people 1: one figure, drawn as the game would draw it. shoot(key, set, asks) dresses one person, draws everything asked for,
   copies the pixels and undresses them again: the weather add-on pads one body at a time, so the next person must never be dressed in between.
     asks: [[clip, frame, dir], ...]    set: 'day', 'winter' or 'rain'
   Every picture is { W, H, rgba, part, group, mat } (part, group, mat: the piece, face mark and cloth each pixel belongs to, '' where there is none), feet at (40, 90). */
'use strict';
const L = require('./load.cjs'), D = require('./draw.cjs'), C = L.C, NAMES = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];
const copy = (r) => { const part = new Array(r.W * r.H).fill(''), group = part.slice(), mat = part.slice(); for (let i = 0; i < part.length; i++) if (r.rgba[i * 4 + 3]) { const f = r.faces[r.face[i]]; if (f) { part[i] = f.part; group[i] = f.group || ''; mat[i] = f.mat; } } return { W: r.W, H: r.H, rgba: r.rgba.slice(), part, group, mat }; };
function shoot(key, set, asks, as) { const b = as || L.dress(key); if (!set || set === 'day') return asks.map(([clip, frame, dir]) => copy(C.render({ build: b, clip, frame, dir })));
  const had = C.BUILDS[key]; C.BUILDS[key] = b; try { C.dressForWeather(key, set); return asks.map(([clip, frame, dir]) => copy(C.render({ build: key, clip, frame, dir }))); } finally { if (had) C.BUILDS[key] = had; else delete C.BUILDS[key]; C.clearCache(); } }
const box = (im) => { let x0 = im.W, x1 = -1, y0 = im.H, y1 = -1; for (let i = 0; i < im.W * im.H; i++) if (im.rgba[i * 4 + 3]) { const x = i % im.W, y = (i / im.W) | 0; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } return { x0, x1, y0, y1, w: x1 - x0 + 1, h: y1 - y0 + 1 }; };
const NIGHT = [0.25, 0.30, 0.47], night = (c) => c.map((v, i) => v * NIGHT[i % 3]);
const GROUND = { brick: '#8b6353', planks: '#7a7265', snow: '#dfe5e6' }, rgb = (k) => D.hex(GROUND[k]);
module.exports = { L, D, C, NAMES, shoot, copy, box, NIGHT, night, GROUND, rgb };

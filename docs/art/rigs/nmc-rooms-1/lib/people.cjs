'use strict';
/* people.cjs: figures for the review sheets only, from character/rig13 (loaded, never edited) */
const { C } = require('../../character/rig13/tools/load.cjs'), D = require('../../shop-fittings-1/lib/draw.cjs');
const DIR = { N: 0, NE: 1, E: 2, SE: 3, S: 4, SW: 5, W: 6, NW: 7 }, cache = new Map();
/* the game's stand: a figure's feet are its cell's pivot */
function figure(key, face, clip, frame) { const k = [key, face, clip, frame].join(); if (cache.has(k)) return cache.get(k); const r = C.render({ build: key, clip: clip || 'idle', frame: frame || 0, dir: DIR[face] }), p = r.pivot || C.PIVOT || C.pivot || {}; const im = { w: r.W, h: r.H, rgba: new Uint8Array(r.rgba), px: p.x != null ? p.x : r.W / 2, py: p.y != null ? p.y : null };
  if (im.py == null) { let b = 0; for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.rgba[(y * im.w + x) * 4 + 3]) b = y; im.py = b - 3; } const t = D.trim(im); cache.set(k, t); return t; }
module.exports = { figure, C };

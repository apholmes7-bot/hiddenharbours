'use strict';
/* pallets.cjs: the bait herring in the top totes of the sixteen pallet pictures.  Only the pixels that were ice and dashes change. */
const path = require('path'), I = require('./img.cjs'), { load } = require('./load.cjs'), DIR = 'Assets/_Project/Art/Sprites/Wharf/Pallets/', ROOT = path.resolve(__dirname, '../../../../..');
const FACE = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'], OLD = ['#d3dddd', '#8ea2ac', '#4a606d'].map((h) => I.hex(h).join()), ICE = I.hex('#d3dddd');
const today = (n) => I.read(path.join(ROOT, DIR, n + '.png'));
function picture(state, k) {
  const im = today(`PalletGmaFishTotes_${state}_${FACE[k]}`), { A } = load(), w = im.w, h = im.h, on = new Uint8Array(w * h), rgba = new Uint8ClampedArray(im.rgba), own = new Int16Array(w * h).fill(-1), laid = [];
  for (let i = 0; i < w * h; i++) if (im.rgba[i * 4 + 3] && OLD.includes([im.rgba[i * 4], im.rgba[i * 4 + 1], im.rgba[i * 4 + 2]].join())) { on[i] = 1; rgba.set(ICE, i * 4); }
  // the totes lie across the pallet: their fish run the way the totes do; head to tail in turn
  const ways = [[2, 6], [3, 7], [4, 0], [5, 1]][k % 4], free = (p, x, y) => { let n = 0; for (let b = 0; b < p.h; b++) for (let a = 0; a < p.w; a++) { if (!p.rgba[(b * p.w + a) * 4 + 3]) continue; const i = (y + b) * w + x + a; if (x + a < 0 || x + a >= w || y + b < 0 || y + b >= h || !on[i] || own[i] >= 0) return -1; for (const j of [i - w, i + w, i - 1, i + 1]) if (own[j] >= 0) n++; } return n; };
  for (const most of [0, 1, 3]) for (const z of [1, 0]) for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const p = A.fish('herring', z, 'deck', ways[(laid.length + k) % 2]), n = free(p, x, y); if (n < 0 || n > most) continue; for (let b = 0; b < p.h; b++) for (let a = 0; a < p.w; a++) if (p.rgba[(b * p.w + a) * 4 + 3]) { const i = (y + b) * w + x + a; own[i] = laid.length; rgba.set(p.rgba.subarray((b * p.w + a) * 4, (b * p.w + a) * 4 + 4), i * 4); } laid.push({ k: 'herring', pic: p, x, y }); }
  return { w, h, rgba, on, own, laid }; }
function plan() { return ['Half', 'Full'].flatMap((s) => FACE.map((f, k) => { const n = `PalletGmaFishTotes_${s}_${f}`, im = today(n); return { group: 'pallet', file: n + '.png', replaces: true, target: DIR + n + '.png', cell: [im.w, im.h], layout: 'one picture; its ground point is today\'s', facing: f, look: 'herring', step: s.toLowerCase(), make: () => picture(s, k) }; })); }
module.exports = { picture, plan, today, FACE };

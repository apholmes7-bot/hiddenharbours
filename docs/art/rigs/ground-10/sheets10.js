/* Hidden Harbours: ground pass 10's review sheets, all at 1x (32 px to the metre) unless a label says otherwise.

     node docs/art/rigs/ground-10/sheets10.js [outDir] [--only name,name] [--jobs 4]      outDir defaults to ./review

   TODAY is the ground the game ships (pass 9's tiles, and the lawn that came before them). NEW is this pass. */
'use strict';
const fs = require('fs'), path = require('path'), { Worker, isMainThread, workerData } = require('worker_threads');
const L = require('./lib/load10.js'), png = require('./lib/png10.js'); L.kit(['groundRig10.js']);
const S = require('./lib/scene10.js'), G10 = globalThis.GroundRig10, FW = 768, HOURS = ['noon', 'sunset', 'night'], STEP = [.1, .5, .95];
const cap = (s) => s[0].toUpperCase() + s.slice(1), KIND = (k) => G10.MATS[k].name;
/* a field of one tile: w x h texels of it, laid as the game lays it, under one sky */
function field(set, key, step, hour, season, w, h) { const fl = S.floor(w || FW, h || FW, () => [key, STEP[step]], { set, season }); return S.render(fl, S.sky(hour), []); }
const SHEETS = {};
/* one step beside today's, at three hours: 24 x 24 m each */
for (const key of ['grass', 'lawn', 'woodsfloor', 'heath', 'tilled', 'marsh', 'ripple', 'foreshore']) for (let step = 0; step < 3; step++) {
  const was = { woodsfloor: 'grass', heath: 'grass', tilled: 'dirt' }[key] || key, name = `${key}-${step}-beside-today`;
  SHEETS[name] = () => {
    const sh = new png.Sheet(FW * 2 + 6, (FW + 24) * 3); HOURS.forEach((hr, r) => { const y = r * (FW + 24);
      sh.text(`today: ${cap(was)}, step ${step + 1}, ${hr}`, 4, y + 5).put(field(9, was, step, hr), FW, FW, 0, y + 24); sh.text(`new: ${KIND(key)}, ${G10.MATS[key].steps[step].split(':')[0].split(',')[0]}, ${hr}`, FW + 10, y + 5).put(field(10, key, step, hr), FW, FW, FW + 6, y + 24); }); return sh; };
}
/* the year: every step in four seasons at noon, 12 x 12 m each */
for (const key of ['grass', 'lawn', 'woodsfloor', 'heath', 'tilled', 'marsh']) SHEETS[`${key}-year`] = () => { const w = 384, sh = new png.Sheet((w + 6) * 4 - 6, (w + 24) * 3); G10.SEASONS.forEach((q, c) => { for (let r = 0; r < 3; r++) sh.text(`${q}, step ${r + 1}`, c * (w + 6) + 4, r * (w + 24) + 5).put(field(10, key, r, 'noon', q, w, w), w, w, c * (w + 6), r * (w + 24) + 24); }); return sh; };
/* the village, from one layout */
const village = (rows) => () => { S.props(); const V = require('./lib/village10.js'), sh = new png.Sheet(V.W * 2 + 6, (V.H + 24) * rows.length); rows.forEach(([q, hr], r) => { const y = r * (V.H + 24); sh.text(`today, ${q}, ${hr}`, 4, y + 5).put(V.scene(9, q, hr), V.W, V.H, 0, y + 24); sh.text(`new, ${q}, ${hr}`, V.W + 10, y + 5).put(V.scene(10, q, hr), V.W, V.H, V.W + 6, y + 24); }); return sh; };
SHEETS['village-summer-autumn'] = village([['summer', 'noon'], ['autumn', 'noon']]);
SHEETS['village-spring-winter'] = village([['spring', 'noon'], ['winter', 'noon']]);
SHEETS['village-sunset-night'] = village([['summer', 'sunset'], ['summer', 'night']]);
/* the village paths: seven pavings side by side, one village scene, and how a path arrives, at 3x */
SHEETS['paths-kinds'] = () => { const X = require('./lib/paths10.js'), rows = [['summer', 'noon'], ['summer', 'sunset'], ['autumn', 'noon']], sh = new png.Sheet(X.W, (X.STRIP_H + 24) * rows.length); rows.forEach(([q, hr], r) => { const y = r * (X.STRIP_H + 24); X.STRIPS.forEach(([, n], k) => { const s = n.split(' ').pop(); sh.text(s, Math.round(X.W / 7 * (k + .5) - s.length * 6), y + 5); }); sh.put(X.strips({ season: q, hour: hr }), X.W, X.STRIP_H, 0, y + 24); }); return sh; };
const paths = (rows) => () => { const X = require('./lib/paths10.js'), sh = new png.Sheet(X.W * 2 + 6, (X.H + 24) * rows.length); rows.forEach(([q, hr], r) => { const y = r * (X.H + 24); sh.text(`today: one strip of earth, ${q}, ${hr}`, 4, y + 5).put(X.scene({ set: 9, season: q, hour: hr }), X.W, X.H, 0, y + 24); sh.text(`new, ${q}, ${hr}`, X.W + 10, y + 5).put(X.scene({ season: q, hour: hr }), X.W, X.H, X.W + 6, y + 24); }); return sh; };
SHEETS['paths-village'] = paths([['summer', 'noon'], ['autumn', 'sunset']]);
SHEETS['paths-arrive'] = () => { const X = require('./lib/paths10.js'), a = X.scene({ hour: 'noon', bare: 1 }), w = 176, h = 112, z = 3, sh = new png.Sheet((w * z + 6) * 2 - 6, (h * z + 24) * 2);
  [['at a doorstep', 476, 262], ['at a gate, and into the street', 476, 330], ['cobble runs out into earth', 200, 366], ['where people cut the corner', 140, 284]].forEach(([n, x0, y0], k) => { const c = new Uint8ClampedArray(w * h * 4); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) for (let q = 0; q < 4; q++) c[(y * w + x) * 4 + q] = a[((y + y0) * X.W + x + x0) * 4 + q]; const X0 = (k & 1) * (w * z + 6), Y0 = (k >> 1) * (h * z + 24); sh.text(n + ', 3x', X0 + 4, Y0 + 5).put(c, w, h, X0, Y0 + 24, { z }); }); return sh; };

if (!isMainThread && workerData && workerData.sheet) { const { sheet, dir } = workerData; SHEETS[sheet]().save(path.join(dir, sheet + '.png')); }
else if (require.main === module) {
  const a = process.argv.slice(2), opt = (k) => a.includes(k) ? a[a.indexOf(k) + 1] : null, dir = a[0] && !a[0].startsWith('--') ? a[0] : path.join(__dirname, 'review'), only = opt('--only');
  const list = Object.keys(SHEETS).filter(n => !only || only.split(',').some(o => n === o || n.startsWith(o + '-'))), n = list.length; fs.mkdirSync(dir, { recursive: true });
  const next = () => { const s = list.shift(); if (!s) return; new Worker(__filename, { workerData: { sheet: s, dir } }).on('error', e => { console.error(s, e); process.exitCode = 1; }).on('exit', () => { console.log(s + '.png'); next(); }); };
  if (!n) { console.error('sheets: ' + Object.keys(SHEETS).join(' ')); process.exit(2); } for (let i = 0; i < (+opt('--jobs') || 4); i++) next();
}
module.exports = { SHEETS };

'use strict';
/* review.cjs: the sheets laid over a picture of the game, at the two screen sizes, and each sheet at 1 and 4 times.
     node docs/art/rigs/island-map-1/review.cjs */
const fs = require('fs'), path = require('path'), { KIT, ROOT, Leaf, LIGHTS, png } = require('./lib/kit.cjs'), P = require('./lib/pictures.cjs'), { bake, stack } = require('./bake.cjs');
const R = path.join(KIT, 'review'); fs.mkdirSync(R, { recursive: true });
const big = (im, z) => { const o = { w: im.w * z, h: im.h * z, rgba: new Uint8Array(im.w * im.h * 4 * z * z) }; for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) { const i = ((y / z | 0) * im.w + (x / z | 0)) * 4, j = (y * o.w + x) * 4; for (let c = 0; c < 4; c++) o.rgba[j + c] = im.rgba[i + c]; } return o; };
const cut = (im, X, Y, w, h) => { const o = { w, h, rgba: new Uint8Array(w * h * 4) }; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = ((y + Y) * im.w + x + X) * 4; o.rgba.set(im.rgba.subarray(i, i + 4), (y * w + x) * 4); } return o; };
const lay = (a, b, X, Y) => { for (let y = 0; y < b.h; y++) for (let x = 0; x < b.w; x++) { const i = (y * b.w + x) * 4, u = x + X, v = y + Y; if (b.rgba[i + 3] && u >= 0 && v >= 0 && u < a.w && v < a.h) a.rgba.set(b.rgba.subarray(i, i + 4), (v * a.w + u) * 4); } return a; };
/* the game behind an open sheet: a village scene at noon and at night, darkened as a menu does */
const scene = png.rgba(path.join(ROOT, 'docs/art/rigs/st-peters-village-1/review/scene-1-square.png'));
const behind = (light, w, h) => { const c = big(cut(scene, 822, light === 'day' ? 26 : 974, 786, 440), 2), o = cut(c, (c.w - w) >> 1, (c.h - h) >> 1, w, h); for (let i = 0; i < o.rgba.length; i += 4) for (let k = 0; k < 3; k++) o.rgba[i + k] = Math.round(o.rgba[i + k] * 0.62); return o; };
const save = (n, im) => fs.writeFileSync(path.join(R, n), png.encode(im));
const { sheets } = bake(), places = require('./lib/places.cjs').places().places;
/* a morning in the first week: he stands at the wharf's end and looks west */
function marked(name, tide) { const L = stack(sheets[name], tide), k = name === 'island' ? 'island' : 'village'; for (const p of places) if (p.mark && p[k] && !['general_store', 'neds_letter', 'wharf_end', 'ginny_cottage'].includes(p.id)) P.mark(L, p.mark, ...p[k]); const g = places.find(p => p.id === 'ginny_cottage')[k]; P.mark(L, 'home', g[0], g[1]); const w = places.find(p => p.id === 'wharf_end')[k]; P.you(L, w[0], w[1], 6); return L; }
const show = (file, leaf, light) => { for (const [w, h, z] of [[1280, 720, 2], [844, 390, 1]]) { const im = big(leaf.lit(light), z); save(file + '_' + light + '_' + w + 'x' + h + '.png', lay(behind(light, w, h), im, (w - im.w) >> 1, (h - im.h) >> 1)); } };
for (const n of ['island', 'village']) { show(n + '_low', marked(n, 'low'), 'day'); show(n + '_low', marked(n, 'low'), 'lamp'); show(n + '_high', marked(n, 'high'), 'day'); save(n + '_1x.png', stack(sheets[n], 'low').lit('day')); save(n + '_4x.png', big(stack(sheets[n], 'low').lit('day'), 4)); save(n + '_high_lamp_1x.png', stack(sheets[n], 'high').lit('lamp')); }
if (sheets.coast) { const c = stack(sheets.coast, 'low'); show('coast', c, 'day'); show('coast', c, 'lamp'); save('coast_1x.png', c.lit('day')); save('coast_4x.png', big(c.lit('day'), 4)); }
if (fs.existsSync(path.join(KIT, 'calendar.cjs'))) require('./calendar.cjs').review({ show, save, big, lay, cut, behind, scene, LIGHTS });
{ const m = png.rgba(path.join(KIT, 'sheets/marks_day.png')), g = new Leaf(m.w, m.h); g.fill(0, 0, m.w, m.h, 'land'); save('marks_4x.png', big(lay(g.lit('day'), m, 0, 0), 4)); }
console.log(fs.readdirSync(R).length + ' pictures in review');
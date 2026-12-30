#!/usr/bin/env node
/* Rig 13 kit: the look, in sheets, each at 1x and 4x under renders/look/: the ten bodies beside rig 12's, the eighteen haircuts, hair under
   every hat, the nine skins, the three face steppers, footwear, and six bodies in black. */
'use strict';
const path = require('path'), L = require('./load.cjs'), D = require('./draw.cjs'), C = L.C, OUT = path.join(L.KIT, 'renders', 'look');
const GRASS = [0x5a, 0x72, 0x3e], WHARF = [0x7a, 0x72, 0x65];
const sheet = (rows, cr, bg, sil) => { const cols = Math.max(...rows.map((r) => r.length)), im = D.mk(cols * cr.cw, rows.length * cr.ch, bg); rows.forEach((r, j) => r.forEach((c, i) => { if (!c) return; if (sil) { c = Object.assign({}, c, { rgba: c.rgba.slice() }); for (let p = 0; p < c.rgba.length; p += 4) if (c.rgba[p + 3]) c.rgba[p] = c.rgba[p + 1] = c.rgba[p + 2] = 0; } D.blit(im, c, i * cr.cw, j * cr.ch, cr); })); return im; };
const both = (im, n) => { D.png(im, path.join(OUT, n + '.1x.png')); D.png(D.scale(im, 4), path.join(OUT, n + '.4x.png')); };
const HEAD = { cw: 26, ch: 30, ox: 27, oy: 32 }, FULL = { cw: 34, ch: 70, ox: 23, oy: 26 }, FEET = { cw: 26, ch: 20, ox: 27, oy: 76 };
const b = (k, o, p) => Object.assign(C.normBuild(Object.assign({}, C.BUILDS[k], o || {}), Object.assign({ headSize: 'big', stance: 'plain' }, p || {})), { preset: null });
const at = (bd, d) => { const r = C.render({ build: bd, clip: 'idle', frame: 0, dir: d }); return Object.assign({}, r, { rgba: r.rgba.slice() }); };
const st = C.OPTIONS.hairStyle, hats = C.OPTIONS.hat.filter((h) => h !== 'none'), R12 = L.rig12();
both(sheet([].concat(...C.CAST10.map((k) => [R12, C].map((R) => [4, 3, 2, 1, 0, 7].map((d) => { const r = R.render({ build: L.person(R, k), clip: 'idle', frame: 0, dir: d }); return Object.assign({}, r, { rgba: r.rgba.slice() }); })))), FULL, GRASS), 'ten-bodies.rig12-over-rig13');
both(sheet([4, 3, 2, 0].map((d) => st.map((s) => at(b('hand', { hat: 'none', hair: 'auburn', skin: 'fair', garment: 'sweater', shirt: 'navy', hairStyle: s }), d))), HEAD, GRASS), 'hair');
both(sheet([].concat(...['crop', 'bob', 'long', 'bun', 'ponytail', 'perm', 'braids', 'mullet'].map((s) => [3, 0].map((d) => hats.map((h) => at(b('hand', { hat: h, hatCol: 'navy', hair: 'auburn', skin: 'fair', garment: 'sweater', shirt: 'cream', hairStyle: s }), d))))), HEAD, GRASS), 'hair-under-hats');
const SK = ['porcelain', 'fair', 'rose', 'olive', 'tan', 'bronze', 'umber', 'deep', 'ebony'];
both(sheet([4, 3, 2].map((d) => SK.map((s) => at(b('hand', { hat: 'none', skin: s, hairStyle: 'crop', garment: 'sweater', shirt: 'cream' }), d))), HEAD, WHARF), 'skins');
both(sheet([['eyeHeight', ['low', 'mid', 'high']], ['eyeSpacing', ['close', 'mid', 'wide']], ['mouthHeight', ['low', 'mid', 'high']]].map(([f, v]) => [].concat(...v.map((x) => [4, 3].map((d) => at(b('hand', { hat: 'none', skin: 'fair', hairStyle: 'crop' }, { [f]: x }), d))))), HEAD, WHARF), 'steppers');
both(sheet([4, 3].map((d) => ['rubber', 'work', 'shoes', 'sneakers', 'redboots', 'yellowboots'].map((f) => at(b(/boots/.test(f) || f === 'sneakers' ? 'boy' : 'fisher', {}, { footwear: f }), d))), FEET, WHARF), 'footwear');
both(sheet([4, 3, 2, 0].map((d) => ['fisher', 'ginny', 'skipper', 'nan', 'boy', 'girl'].map((k) => at(b(k, { hat: 'none', garment: 'workshirt', bottom: 'trousers', beard: 'none', weight: 0, height: 0 }), d))), FULL, GRASS, true), 'silhouettes');
console.log('look sheets written to renders/look');

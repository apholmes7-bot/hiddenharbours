#!/usr/bin/env node
/* Rig 13 kit: the cast, by place, at 1x and 4x: S, SE, N of each person; the four pupils in their own, winter and rain clothes. */
'use strict';
const path = require('path'), L = require('./load.cjs'), D = require('./draw.cjs'), C = L.C, OUT = path.join(L.KIT, 'renders', 'people');
const CR = { cw: 32, ch: 70, ox: 24, oy: 26 }, cell = (b, d) => C.render({ build: b, clip: 'idle', frame: 0, dir: d });
const sheet = (rows, bg) => { const cols = Math.max(...rows.map((r) => r.length)), im = D.mk(cols * CR.cw, rows.length * CR.ch, bg); rows.forEach((r, j) => r.forEach((c, i) => c && D.blit(im, c, i * CR.cw, j * CR.ch, CR))); return im; };
const both = (im, n) => { D.png(im, path.join(OUT, n + '.1x.png')); D.png(D.scale(im, 4), path.join(OUT, n + '.4x.png')); };
const G = (k) => D.hex ? D.hex(D.GROUND[k][D.GROUND[k].length >> 1]) : D.GROUND[k];
const chunk = (a, n) => { const o = []; for (let i = 0; i < a.length; i += n) o.push(a.slice(i, i + n)); return o; };
for (const [name, re] of [['st-peters', /^St Peters/], ['nine-mile-creek', /Nine Mile/], ['heron-view', /golf/i]]) { const ps = L.PEOPLE.filter((p) => re.test(p.where) && !p.years); both(sheet(chunk(ps, 4).map((g) => [].concat(...g.map((p) => { const b = L.dress(p.key); return [cell(b, 4), cell(b, 3), cell(b, 0)]; }))), [0x7a, 0x72, 0x65]), name); }
const kids = L.PEOPLE.filter((p) => p.years); both(sheet([null, 'winter', 'rain'].map((s) => [].concat(...kids.map((p) => { const b = L.dress(p.key, s); return [cell(b, 4), cell(b, 3), cell(b, 0)]; }))), [0x4c, 0x78, 0x2c]), 'pupils');
/* the grown cast in the weather add-on's winter and rain clothes: S and N of each, dressed one after another because the add-on works on the preset table */
{ const ps = L.PEOPLE.filter((p) => !p.years), out = { winter: [], rain: [] };
  for (const set of ['winter', 'rain']) for (const p of ps) { const b = L.dress(p.key), had = C.BUILDS[p.key]; C.BUILDS[p.key] = b; C.dressForWeather(p.key, set); out[set].push([4, 0].map((d) => { const r = C.render({ build: p.key, clip: 'idle', frame: 0, dir: d }); return Object.assign({}, r, { rgba: r.rgba.slice() }); })); if (had) C.BUILDS[p.key] = had; else delete C.BUILDS[p.key]; C.clearCache(); }
  for (const set of ['winter', 'rain']) both(sheet(chunk(out[set], 8).map((g) => [].concat(...g)), set === 'winter' ? [0xdc, 0xe2, 0xe6] : [0x7a, 0x72, 0x65]), 'cast-' + set); }

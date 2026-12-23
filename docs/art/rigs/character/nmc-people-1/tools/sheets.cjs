#!/usr/bin/env node
/* Nine Mile Creek people 1: the review sheets in renders/, each at 1x and 4x.
     node tools/sheets.cjs            all of them, four at a time
     node tools/sheets.cjs gate ...   only those named */
'use strict';
const CAST = require('./cast.cjs'), path = require('path'), cp = require('child_process'), F = require('./figures.cjs'), { L, D, shoot, box, NIGHT } = F, FONT = require('../../../villager-outfits-kit/lib/font.cjs');
const OUT = process.env.NMC_OUT || path.join(L.HERE, 'renders');
const A1 = ['colette_vidal', 'alphonse_doiron', 'maureen_keating', 'samir_haddad', 'vera_whalen', 'delphine_thibodeau', 'pauline_cormier', 'effie_campbell', 'claudette_boudreau'];
const B1 = ['georgina_denny', 'toby_denny', 'clarence_penney', 'hughie_campbell', 'ana_magsino', 'innis_beaton', 'duncan_macphee', 'gerard_muise', 'celeste_bernard', 'dan_peters', 'alma_boudreau'];
const CW = 36, CH = 66, OX = 22, OY = 32, TAB = 66, ALL = [0, 1, 2, 3, 4, 5, 6, 7];
const word = (im, x, y, s, c) => FONT.text(s, x, y, (X, Y) => D.rect(im, X, Y, 1, 1, c));
const first = (k) => L.PEOPLE.find((p) => p.key === k).name.split(' ')[0].toUpperCase();
const inkOn = (bg) => bg[0] * 0.3 + bg[1] * 0.59 + bg[2] * 0.11 > 140 ? [40, 44, 48] : [236, 232, 220];
/* rows: [{ key, set, asks }]; one band of ground, a name to the left of each row */
function band(rows, bg, o) { o = o || {}; const n = Math.max(...rows.map((r) => r.asks.length)), cw = o.cw || CW, im = D.mk(TAB + n * cw, rows.length * CH, bg);
  rows.forEach((r, j) => { shoot(r.key, r.set, r.asks).forEach((p, i) => D.blit(im, p, TAB + i * cw + ((cw - CW) >> 1), j * CH, { ox: OX, oy: OY, cw: CW, ch: CH })); });
  if (o.night) for (let i = 0; i < im.rgba.length; i += 4) for (let c = 0; c < 3; c++) im.rgba[i + c] = Math.round(im.rgba[i + c] * NIGHT[c]);
  rows.forEach((r, j) => { if (r.tab !== '') word(im, 3, j * CH + 30, r.tab || first(r.key), o.night ? [150, 156, 176] : inkOn(bg)); }); return im; }
const grid = (ims, cols) => { const w = Math.max(...ims.map((i) => i.W)), rows = []; for (let i = 0; i < ims.length; i += cols) rows.push(ims.slice(i, i + cols)); const o = D.mk(cols * w + (cols - 1) * 4, rows.reduce((a, r) => a + Math.max(...r.map((i) => i.H)) + 4, -4), [28, 30, 34]); let y = 0; for (const r of rows) { r.forEach((im, i) => D.blit(o, im, i * (w + 4), y)); y += Math.max(...r.map((i) => i.H)) + 4; } return o; };
const both = (im, n) => { D.png(im, path.join(OUT, n + '.1x.png')); D.png(D.scale(im, 4), path.join(OUT, n + '.4x.png')); console.log(n + ' ' + im.W + 'x' + im.H); };
const stand = (dirs) => dirs.map((d) => ['idle', 0, d]), walk = (k, dirs) => dirs.map((d) => [CAST.walkOf(person(k)), 2, d]), idle = (k, c, f, dirs) => dirs.map((d) => [c, f, d]);
const person = (k) => L.PEOPLE.find((p) => p.key === k);
/* the frame of a clip that is furthest from standing still, seen from ahead */
const peak = (k, clip) => { const n = L.C.ANIMS[clip].frames, [a, ...r] = shoot(k, 'day', [['idle', 0, 3]].concat(Array.from({ length: n }, (_, f) => [clip, f, 3]))); let best = [0, -1]; r.forEach((p, f) => { let m = 0; for (let i = 3; i < p.rgba.length; i += 4) if (p.rgba[i] !== a.rgba[i]) m++; if (m > best[1]) best = [f, m]; }); return best[0]; };
const four = (rows) => [band(rows.map((r) => Object.assign({ set: 'day' }, r)), F.rgb('brick')), band(rows.map((r) => Object.assign({ set: 'day' }, r)), F.rgb('planks')), band(rows.map((r) => Object.assign({}, r, { set: 'winter' })), F.rgb('snow')), band(rows.map((r) => Object.assign({ set: 'day' }, r)), F.rgb('brick'), { night: true })];
const both8 = (k) => ({ key: k, asks: stand(ALL).concat(walk(k, ALL)) });
const TOWN = () => ['hector_bernard', 'wendell_arsenault', 'lionel_cormier', 'bernadette_pitre', 'leo_arsenault', 'yvette_doiron', 'marie_gallant', 'ross_macdonald'].concat(A1, B1);
const SHEETS = {
  gate: () => { const ks = ['colette_vidal', 'yvette_doiron', 'alphonse_doiron', 'lionel_cormier', 'claudette_boudreau', 'bernadette_pitre']; for (const k of ks) { const b = shoot(k, 'day', stand([4, 0])).map(box); console.log('  ' + k + ' ' + b[0].h + ' px from ahead, ' + b[1].h + ' from behind'); } both(grid(four(ks.map(both8)), 2), 'gate'); },
};
module.exports = { SHEETS, A1, B1, TOWN, band, grid, both };
if (process.argv[2] === '--one') SHEETS[process.argv[3]]();
else if (require.main === module) { const Q = process.argv.slice(2).length ? process.argv.slice(2) : Object.keys(SHEETS); const lane = async () => { while (Q.length) { const n = Q.shift(); await new Promise((ok, no) => cp.spawn(process.execPath, [__filename, '--one', n], { stdio: 'inherit' }).on('exit', (c) => c ? no(Error(n)) : ok())); } }; Promise.all([lane(), lane(), lane(), lane()]).catch((e) => { console.error(e); process.exit(1); }); }

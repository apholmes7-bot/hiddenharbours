'use strict';
/* The gate: the pail old and new, in the hand, on wet sand and on wet planks, at 1x and 4x.   node tools/gate.cjs */
const path = require('path'), { load } = require('../lib/load.cjs'), PG = require('../lib/page.cjs'), { I } = PG, { g } = load(), C = g.CatchFill, pail = g.CatchContainers.pail;
const LOOKS = ['ground', 'silver', 'lobster', 'mussel'], OLD = { ground: 'fish', silver: 'fish', lobster: 'crust', mussel: 'shell' }, STEPS = ['empty', 'few', 'half', 'full', 'brim'];
const old = (l, s, d) => I.sub(I.read(path.join(PG.ART, 'Fishing/Storage', s === 'empty' ? 'Bucket_pail_empty.png' : `Bucket_pail_${s}_${OLD[l]}.png`)), 0, d * 52, 48, 52);
const neu = (l, s, d) => { const c = pail; if (s === 'empty') return { w: 48, h: 52, rgba: c.view(d).rgba }; return C.compose(c, C.settle(c, l, d), s, d); };
// S and SE as the pail's own sheet counts them
const DIRS = [4, 5];
function block(l) { const w = 4 + 5 * 26 * 2 + 4 + 110, h = 148, o = I.make(w, h); I.over(o, PG.sand(w, 74), 0, 0); I.over(o, PG.planks(w, 74, true), 0, 74);
  [old, neu, old, neu].forEach((f, r) => DIRS.forEach((d, q) => STEPS.forEach((s, k) => { const im = f(l, s, d); I.over(o, im, 4 + (q * 5 + k) * 26 - 11, r * 37 - 17); })));
  return o; }
function hand(l, wood) { const o = I.make(150, 74); I.over(o, wood ? PG.planks(150, 74, true) : PG.sand(150, 74), 0, 0); const f = PG.figure('fisher', 'S'), put = (x, s) => { PG.at(o, f, x, 66); const im = neu(l, s, 4); I.over(o, im, x + 11 - 24, 66 - 6 - 42); for (const [a, b] of [[-5, -12], [-4, -14], [-3, -16], [-2, -17], [-1, -17], [0, -17], [1, -17], [2, -16], [3, -14], [4, -12], [-5, -11], [4, -11], [-4, -13], [-3, -15], [3, -15], [4, -13]]) { const X = x + 11 + a, Y = 60 + b + 1; o.rgba.set([96, 106, 114, 255], (Y * 150 + X) * 4); } };
  put(22, wood ? 'half' : 'few'); put(62, wood ? 'brim' : 'full'); return o; }
const rows = LOOKS.map((l) => { const a = block(l), b = hand(l), o = I.make(a.w - 110 + 100, 148); I.over(o, a, 0, 0); I.over(o, I.sub(b, 0, 0, 100, 74), a.w - 110, 0); I.over(o, hand(l, true), a.w - 110, 74); return o; });
const T = g.CatchContainers.tray, tr = I.make(rows[0].w, 74); I.over(tr, PG.planks(tr.w, 74, true), 0, 0); PG.at(tr, PG.figure('fisher', 'S'), 24, 66);
[['part', 0], ['full', 0], ['part', 1], ['full', 1], ['part', 2], ['full', 2]].forEach(([s, d], i) => I.over(tr, C.compose(T, C.settle(T, 'ground', d), s, d), 58 + i * 40 - 36, 62 - 50));
rows.push(tr);
const one = PG.beside(rows, 4), four = I.zoom(one, 4), page = I.make(four.w + 8, one.h + four.h + 40, '#d9d4c8');
PG.text(page, 'the gate, 1x: today above, new below. empty few half full brim, two facings, wet sand and wet planks, in the hand', 4, 4, 1); I.over(page, one, 4, 14); PG.text(page, '4x: cod, herring, lobster, mussel, a tray of cod', 4, one.h + 20, 2); I.over(page, four, 4, one.h + 34);
I.write(path.join(__dirname, '../review/gate-pail.png'), page); if (process.env.ONE) { I.write(process.env.ONE + '1.png', one); I.write(process.env.ONE + '3.png', I.zoom(one, 3)); }

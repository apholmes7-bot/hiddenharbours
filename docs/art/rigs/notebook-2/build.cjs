'use strict';
/* node build.cjs            layouts.json and pieces/
   node build.cjs review     the pictures in review/ too */
const fs = require('fs'), path = require('path'), { K, P, SIZES, PHONE, tabs } = require('./pages.cjs'), { sheet } = require('./sheet.cjs');
const PX = K.PX, HERE = __dirname;

function layouts() {
  const PAGES = ['animal', 'index', 'seenIndex', 'tide', 'albumLarge', 'albumSmall', 'howto', 'map'], size = {};
  for (const [C, L] of SIZES) { const phone = C === PHONE[0] && L === PHONE[1], q = {}; for (const p of PAGES) { const a = K.plan(p, C, L); delete a.page; delete a.cols; delete a.lines; delete a.pagePx; delete a.spreadPx; q[p] = a; }
    size[C + 'x' + L] = { pagePx: [K.N.pageW(C), K.N.pageH(L)], spreadPx: [K.N.totalW(C), K.N.totalH(L)], touch: phone, turnCornerPx: phone ? [22, 22] : [11, 11], tabs: Object.fromEntries(['fold', 'top', 'both'].map((s) => [s, K.tabPlan(s, 'CATCH', C, L, phone)])), pages: q }; }
  const line = (o, d) => { const pad = '  '.repeat(d); if (d >= 6 || typeof o !== 'object' || o === null || (Array.isArray(o) && o.every((v) => typeof v !== 'object')) || (!Array.isArray(o) && ('name' in o || 'look' in o))) return JSON.stringify(o).replace(/,(?=")/g, ', ').replace(/":/g, '": ');
    const e = Array.isArray(o) ? o.map((v) => pad + '  ' + line(v, d + 1)) : Object.entries(o).map(([k, v]) => pad + '  ' + JSON.stringify(k) + ': ' + line(v, d + 1)); return (Array.isArray(o) ? '[' : '{') + '\n' + e.join(',\n') + '\n' + pad + (Array.isArray(o) ? ']' : '}'); };
  return line({ note: 'at = [letters, lines] from the first letter of the title on the first ruled line; a letter is 5 px, a line 10. Line -1 is the head strip. size = [letters, lines]. leaf 0 is the left. px = the exact size of a picture. Tabs are in px from the top left corner of the cover. Written by build.cjs.',
    rules: {
      picture: 'Of the pictures of an animal, take the largest whose drawn part is no wider than the picture place less 2 px and no taller than its lines less two. Draw it at its own size, never shrunk. It stands two lines above the end: one for the stick, one for the length.',
      stick: 'Starts at the nose, red mark at the tail (span in data/animals.json). Divisions are the smallest of 0.5 1 2 5 10 20 50 100 200 500 cm that come out at least 5 px apart; every fifth is long.',
      curve: 'Column c of 24 x pxAnHour is the hour (c + 0.5) / pxAnHour. Its row from the top is (hi - height) / (hi - lo) x (H - 1) to the nearest px, hi and lo = mean +/- 1.05 x amplitude, H = ten px a line. Join each row to the last one, one px a step. Between the curve and the level of the flats fill water; under that level fill sand, light where the height is below it, dark where it is not.',
      height: 'mean + amplitude x (neap + (1 - neap) x (0.5 + 0.5 cos(2 pi h / (12 x lunar days)))) x sin(2 pi (h + phase) / period), h in hours from the start of day 1. This is the sum the game already makes; ask the game, keep no second copy.',
      bare: 'The minutes in which the height is under the level of the flats: 0 m at St Peters, the clam\'s own highest tide.',
    },
    origin: { fromLeafLeftPx: 16, fromLeafTopPx: 16, headTextFromLeafTopPx: 3 }, sizes: size }, 0) + '\n';
}
function pieces() {
  const out = {};
  for (const h of K.HOWTO) h.steps.forEach((_, i) => { out['HowTo_' + h.key + '_' + (i + 1) + '.png'] = PX.encode(K.HOWART.draw(h.key, i)); });
  const small = (w, h, fn) => { const img = PX.image(w, h), c = PX.context(img); fn({ rect(x, y, a, b, col) { c.fillStyle = col; c.fillRect(x, y, a, b); } }); return PX.encode(img); };
  out['Tape.png'] = small(17, 6, (A) => K.tape(A, 1, 0, 15, 6));
  out['PhotoCorner.png'] = small(6, 6, (A) => { for (let j = 0; j < 6; j++) A.rect(0, j, 6 - j, 1, K.P.tabInk); });
  out['AskedFor.png'] = small(6, 16, (A) => K.asked(A, 0, 0));
  out['Now.png'] = small(5, 2, (A) => { A.rect(0, 0, 5, 1, K.P.stamp); A.rect(1, 1, 3, 1, K.P.stamp); });
  const seal = require('../sea-mammals-1/tools/plates.cjs').renderPlate('greySeal', 40, 110, 60), im = PX.image(110, 60); im.d.set(seal.rgba); out['GreySeal_plate_middle.png'] = PX.encode(im);
  const own = require('./lib/animals.cjs').pictures(); for (const f in own) out[f] = PX.encode(own[f]);
  return out;
}
/* the book over a scene drawn with the game's own ground, water and boat */
function over(B, W, H, ground, s) {
  const G = K.picture('harbour-mouth-1/proofs/mini-landing-day.png').img, out = PX.image(W, H), L = B.lay;
  PX.put(out, G, 0, 0, ground, [1380, 1640, Math.ceil(W / ground), Math.ceil(H / ground)]);
  PX.put(out, B.img, Math.floor((W - L.w * s) / 2) - K.MARGIN * s, Math.floor((H - L.h * s) / 2) - K.MARGIN * s, s); return out;
}
function review() {
  const dir = path.join(HERE, 'review'), save = (n, img) => fs.writeFileSync(path.join(dir, n + '.png'), PX.encode(img)), names = { gate: ['Cod', 'Clam', 'Grey seal'] };
  const set = (page, sizes) => sizes.flatMap(([C, L]) => P[page](C, L).map((B, i) => [C + 'x' + L + (names[page] && !K.single(C, L) ? ' ' + names[page][i] : ''), B]));
  const both = (n, items, w1, w4) => { save(n + '-1x', sheet(items, 1, w1 || 1400)); save(n + '-4x', sheet(items, 4, w4 || 3400)); };
  const ends = [[16, 6], [17, 12], [40, 22]];
  both('1-gate-catch', set('gate', [[17, 12], [26, 13], [40, 22]]), 1200, 3400);
  both('2-catch-smallest', set('gate', [[16, 6]]), 900);
  both('3-index', set('index', [[17, 12], [26, 13]]).concat(set('seen', [[17, 12], [26, 13]])), 1300, 3400);
  both('4-tide', set('tide', [[16, 6], [17, 12], [26, 13], [40, 22]]), 1100, 3400);
  both('5-album', set('albumLarge', ends).concat(set('albumSmall', ends)), 1200, 3400);
  both('6-how-to', set('howto', [[17, 12]]).concat(set('howto', [[40, 22]]).slice(0, 1), set('howto', [[16, 6]]).slice(0, 2)), 1000, 3400);
  both('9-with-what-is-saved-today', set('today', [[17, 12], [40, 22], [16, 6]]), 1100, 3400);
  const t = (C, L) => tabs(C, L).map((B, i) => [['A fold', 'B top', 'C both sides'][Math.floor(i / 3)], B]);
  both('7-tabs', t(17, 12).concat(t(26, 13).filter((_, i) => i % 3 === 1)), 1130, 4400);
  both('8-not-met', [['left out: the guide ends', K.indexPages([{ id: 'fish.atlantic_cod', count: 1 }], 17, 12)[0]], ['a taped corner kept', P.unmet(17, 12)[0]]].concat(set('nothing', [[17, 12]])), 1200, 2400);
  save('worst-every-animal-2x', sheet(set('animals', [[17, 12]]), 2, 2400)); save('worst-every-animal-smallest-2x', sheet(set('animals', [[16, 6]]), 2, 2400)); save('worst-every-animal-largest-1x', sheet(set('animals', [[40, 22]]), 1, 2200));
  save('worst-forty-photographs-2x', sheet(set('forty', [[17, 12]]), 2, 1800)); save('worst-index-largest-1x', sheet(set('index', [[16, 6], [40, 22]]).concat(set('seen', [[16, 6], [40, 22]])), 1, 1700)); save('worst-tide-day-999-2x', sheet(set('tideWorst', [[17, 12], [16, 6]]), 2, 1800));
  const show = { catch: [(C, L) => P.gate(C, L)[0]], seal: [(C, L) => P.gate(C, L)[2]], tide: [(C, L) => P.tide(C, L)[0]], album: [(C, L) => P.albumSmall(C, L)[0]], 'how-to': [(C, L) => P.howto(C, L)[0]] };
  for (const n in show) { save('game-1280x720-' + n, over(show[n][0](17, 12), 1280, 720, 2, 4)); save('game-phone-844x390-' + n, over(show[n][0](26, 13), 844, 390, 2, 2)); }
  save('game-1920x1080-catch', over(show.catch[0](17, 12), 1920, 1080, 3, 6)); save('game-1920x1080-tide', over(show.tide[0](17, 12), 1920, 1080, 3, 6));
}
module.exports = { layouts, pieces };
if (require.main === module) {
  const pc = pieces(); for (const n in pc) fs.writeFileSync(path.join(HERE, 'pieces', n), pc[n]);
  fs.writeFileSync(path.join(HERE, 'layouts.json'), layouts());
  if (process.argv[2] === 'review') review();
  console.log('written: layouts.json, ' + Object.keys(pc).length + ' pieces' + (process.argv[2] === 'review' ? ', review' : ''));
}

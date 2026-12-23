/* goods.js: what stands on the bones. Each set answers three questions: shelf(C, e0, e1, n, z, h, i) fills one board seen from the
   front, top(C, e0, e1, n0, n1, z, i) dresses a table or a counter seen from above, and side(...) is shelf for a unit turned end on. */
(function (root) {
  'use strict';
  const SF = root.ShopFittings, { stampDef: D, stamp, stampRaw, stampW, S, PE, PZ, L } = SF, { box, cyl } = L, G = SF.GOODS;
  // ---- the bakery ---------------------------------------------------------------------------------------------------------------------
  D('loaf', 'sfCrust', '..44444444../.4455445544./443344334433/333333333333/.2222222222.');
  D('boule', 'sfCrust', '..4444../.445544./44544544/33444433/.222222.');
  D('bun', 'sfCrust', '.4444./445544/333333/.2222.');
  D('croissant', 'sfCrust', '...4444.../.44334433./4433443344/333....333/22......22');
  D('baguettes', 'sfCrust tvRush', '.55.44..55./.44.55.44../.44.44.44../.33.44.33../aaaaaaaaaa./bbbbbbbbbb./cccccccccc./.bbbbbbbb..');
  D('pie', 'sfCrust sfRed', '..444444../.44dd44dd./4444dd4444/3333333333/.22222222.');
  D('tart', 'sfCrust sfRed', '.dddd./dceedc/444444/.3333.');
  D('cakePink', 'sfPink sfRed sfTile', '....cc..../....cc..../.55555555./5544554455/4444444444/3333333333/3333333333/DDDDDDDDDD/....CC..../....CC..../..BBBBBB..');
  D('cakeChoc', 'sfChoc sfCream sfTile', '..ff..ff../.44444444./4444444444/3333333333/eeeeeeeeee/3333333333/DDDDDDDDDD/....CC..../....CC..../..BBBBBB..');
  D('cakeWhite', 'tvWhite sfRed sfTile', '..dd..dd../.55555555./5555555555/4444444444/4444444444/DDDDDDDDDD/....CC..../....CC..../..BBBBBB..');
  D('slice', 'sfCream sfPink', '....ee/..eeee/554455/443344/554455');
  D('jar', 'sfRed sfSteel sfGlass', '.cccc./.cccc./FFFFFF/F4343F/F3434F/F4343F/F3434F/EEEEEE');
  D('basketBread', 'sfCrust tvRush', '..444..444../.45544.45544/.44444.44444/bbbbbbbbbbbb/dddddddddddd/ccddccddccdd/cccccccccccc/.bbbbbbbbbb.');
  D('cup', 'tvWhite', '.4444../444444./4444.4./444444./.333...');
  D('teapot', 'sfBlue', '...33..../..4444..3/4.44444.3/444444433/.4444443./..33333..');
  D('flour', 'tvCloth sfBlue', '..5555../.444444./44444444/44cccc44/44cccc44/44444444/33333333/.333333.');
  // ---- jars, bottles, tins -------------------------------------------------------------------------------------------------------------
  D('sweetJar', 'sfRed sfSteel sfGlass', '..cccc../.dddddd./.FFFFFF./F433443F/F443344F/F334433F/F443344F/F433443F/.EEEEEE.');
  D('bottle', 'tvGlassG tvLabel', '.11./.33./.33./3333/eeee/eeee/3333/2222');
  D('bottleTall', 'tvGlassG tvLabel sfRed', '.CC./.33./.33./.33./3433/3433/eeee/eeee/3333/2222');
  D('bottleRound', 'tvGlassA tvLabel', '..11../..33../.3333./344333/eeeeee/eeeeee/333333/.2222.');
  D('pharmBottle', 'sfBlue tvLabel sfSteel', '.CC./.CC./3333/3433/eeee/eeee/3333/2222');
  D('carboy', 'sfRed sfSteel tvGilt', '...DD.../...DD.../..DDDD../...44.../..4444../.445544./44544444/44444444/43444434/33333333/.333333./..CCCC../.CCCCCC.');
  D('tin', 'sfGreen tvLabel', '444444/eeeeee/eeeeee/333333');
  D('boxS', 'sfKraft tvLabel', '444444/33ee33/33ee33/222222');
  D('boxL', 'sfKraft tvLabel', '4444444444/3333333333/33eeee3333/33eeee3333/3333333333/2222222222');
  D('mortar', 'tvGilt tvGilt', '.....cc./....cc../444444../444444../.4444.../.3333.../..33..../.4444...');
  D('wineLying', 'sfDark sfRed', '.33./3443/3443/.33.');
  D('cask', 'tvOak tvIron sfDark', '....444444..../..4444444444../.bb33333333bb./.433333333334./44333333333344/43333333333334/43333333333334/43333AA3333334/43333AA3333334/44333333333344/.433333333334./.bb33333333bb./..3333333333../....222222....');
  // ---- books ---------------------------------------------------------------------------------------------------------------------------
  D('openBook', 'tvPaper sfRed', '.5555..5555./555554455555/544454454445/555554455555/544454454445/555554455555/dddddccddddd');
  D('stackBooks', 'sfRed sfBlue tvLabel', '..CCCCCC../..DDDDDD../.dddddddd./.cccccccc./4444444444/3333333333');
  D('stackBooks2', 'sfGreen sfOrange tvLabel', '.cccccc.../.dddddd.../..44444444/..33333333/EEEEEEEEE./DDDDDDDDD./.cccccccc./.dddddddd.');
  D('faceBook', 'sfRed tvGilt', '444444/3eeee3/333333/33ee33/33ee33/333333/222222');
  D('openBookBig', 'tvPaper sfRed', '..555555....555555../.55555555..55555555./555555555555555555555/554444455555544444555/555555555555555555555/554444455555544444555/555555555555555555555/554444455555544444555/555555555555555555555/.4444444444444444444./..ddddddddddddddddd..'.replace(/5{21}/g, '55555555554555555555').replace(/554444455555544444555/g, '55444444554554444455').replace('.4444444444444444444.', '.444444444344444444.').replace('..ddddddddddddddddd..', 'dddddddddcccdddddddd'));
  D('stackTall', 'sfRed sfGreen sfYel', '..CCCCCCCC../..DDDDDDDD../.dddddddddd./.cccccccccc./444444444444/333333333333/..DDDDDDDDD./..CCCCCCCCC./.dddddddddd./.cccccccccc.');
  const CLOTH = ['sfRed', 'sfBlue', 'sfGreen', 'tvGold', 'tvCloth', 'sfPlum', 'tvTan', 'sfNavy', 'sfTeal', 'sfOrange'];
  /* a run of spines, w pixels wide on a board with room for hMax rows: spines two and three pixels wide, two tones, a band on some */
  function spines(C, e0, e1, n, z, hMax, i, set) { if (C.o && (C.o.face === 'E' || C.o.face === 'W')) return; const w = Math.round((e1 - e0) * S), px = Array(w * hMax).fill(null), pal = set || CLOTH; let x = 0, k = 0, last = -1;
    while (x < w - 1) { const r = C.rnd(x * 5 + i * 97, 21), bw = Math.min(w - x, r < 0.55 ? 2 : 3); if (C.rnd(x, i * 13 + 5) < 0.06 && x > 4) { x += 2; continue; }
      let m = Math.floor(C.rnd(x * 3 + 1, i * 17 + 2) * pal.length); if (m === last) m = (m + 1) % pal.length; last = m; const h = hMax - 1 - Math.floor(C.rnd(x + 9, i * 5 + 1) * Math.min(4, hMax - 4)), t = 2 + (k % 2), band = C.rnd(x, i + 77) < 0.4 && bw > 2 - 1;
      for (let r2 = 0; r2 < h; r2++) for (let c = 0; c < bw; c++) { const y = hMax - 1 - r2; px[y * w + x + c] = band && r2 >= h - 4 && r2 < h - 2 ? ['tvGilt', 4] : [pal[m], r2 === h - 1 ? Math.min(5, t + 1) : t]; } x += bw; k++; }
    stampRaw(C, (e0 + e1) / 2, n, z, w, hMax, px, 'books'); }
  /* the same stamp, or a round of them, spaced along a board */
  function row(C, e0, e1, n, z, list, gap, i, mats) { let e = e0, k = 0; const total = []; while (true) { const it = list[(k + i) % list.length], nm = Array.isArray(it) ? it[0] : it, w = stampW(nm) / S; if (e + w > e1 + 0.001) break; total.push([nm, w, Array.isArray(it) ? it[1] : mats]); e += w + gap; k++; }
    const used = total.reduce((a, t) => a + t[1], 0) + gap * Math.max(0, total.length - 1), pad = (e1 - e0 - used) / 2; e = e0 + pad; for (const [nm, w, m] of total) { stamp(C, nm, e + w / 2, n, z, m); e += w + gap; } }
  /* rows of stamps over a tabletop, back rows first */
  function rows(C, e0, e1, n0, n1, z, list, gap, step, i, mats) { const d = n1 - n0, k = Math.max(1, Math.floor(d / (step * 0.8))), off = (d - (k - 1) * step) / 2; for (let r = 0; r < k; r++) row(C, e0, e1, n1 - off - r * step, z, list, gap, i + r, mats); }
  const set = (key, meta, shelf, top) => { G[key] = Object.assign({ key, shelf, top: top || ((C, e0, e1, n0, n1, z, i) => { const it = meta.list || ['boxS']; rows(C, e0 + 0.05, e1 - 0.05, n0 + 0.05, n1 - 0.05, z, it, 0.06, 0.34, i); }) }, meta); };
  const listed = (list, gap) => (C, e0, e1, n, z, h, i) => row(C, e0 + 0.02, e1 - 0.02, n, z, list[i % list.length], gap == null ? 0.06 : gap, i);
  set('bread', { trade: 'bakery', list: ['loaf', 'boule', 'croissant'] }, listed([['baguettes', 'baguettes'], ['loaf', 'boule'], ['boule', 'bun', 'bun'], ['croissant', 'croissant', 'bun'], ['loaf']]), (C, e0, e1, n0, n1, z, i) => rows(C, e0 + 0.04, e1 - 0.04, n0, n1, z, [['basketBread'], ['croissant'], ['loaf'], ['pie']], 0.08, 0.36, i));
  set('cakes', { trade: 'bakery', list: ['cakePink', 'cakeChoc', 'cakeWhite'] }, listed([['cakePink', 'cakeChoc', 'cakeWhite'], ['tart', 'tart', 'pie'], ['slice', 'tart', 'slice']]), (C, e0, e1, n0, n1, z, i) => rows(C, e0 + 0.04, e1 - 0.04, n0, n1, z, ['cakePink', 'pie', 'cakeChoc', 'tart', 'cakeWhite'], 0.1, 0.4, i));
  set('pastry', { trade: 'bakery', list: ['croissant', 'tart', 'bun'] }, listed([['croissant', 'tart'], ['slice', 'bun', 'tart'], ['pie', 'tart']]), (C, e0, e1, n0, n1, z, i) => rows(C, e0 + 0.04, e1 - 0.04, n0, n1, z, ['croissant', 'tart', 'pie', 'bun'], 0.06, 0.3, i));
  set('bakestore', { trade: 'bakery', list: ['flour'] }, listed([['flour', 'flour', 'tin'], ['tin', ['jar', ['sfCrust']], ['jar', ['sfCream']]], ['boxL', 'flour']]));
  set('cups', { trade: 'cafe', list: ['cup'] }, listed([['cup'], ['teapot', 'cup', 'cup'], [['jar', ['sfChoc']], ['jar', ['sfCrust']]]]), (C, e0, e1, n0, n1, z, i) => rows(C, e0 + 0.1, e1 - 0.1, n0, n1, z, ['cup', 'teapot'], 0.2, 0.4, i));
  set('books', { trade: 'books', list: ['stackBooks', 'faceBook', 'stackBooks2'] }, (C, e0, e1, n, z, h, i) => spines(C, e0, e1, n, z, Math.max(5, Math.floor(h / PZ) - 1), i), (C, e0, e1, n0, n1, z, i) => rows(C, e0 + 0.03, e1 - 0.03, n0, n1, z, ['stackBooks', ['faceBook', ['sfBlue']], 'stackBooks2', 'openBook', ['faceBook', ['sfPlum']], ['stackBooks', ['sfNavy', 'tvGold']]], 0.07, 0.36, i));
  set('oldbooks', { trade: 'books', list: ['stackBooks', 'stackBooks2'] }, (C, e0, e1, n, z, h, i) => spines(C, e0, e1, n, z, Math.max(5, Math.floor(h / PZ) - 1), i + 40, ['tvTan', 'tvLeather', 'tvBark', 'tvGold', 'tvBaize', 'tvLabel']));
  SF.goods = { spines, row, rows, set, listed, CLOTH };
})(typeof globalThis !== 'undefined' ? globalThis : this);

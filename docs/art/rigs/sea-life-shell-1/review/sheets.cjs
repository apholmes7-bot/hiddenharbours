'use strict';
/* The review sheets, all drawn from the rigs:   node review/sheets.cjs
     today.png          every state of the nine as the game has it today, 2x
     outlines.png       all nine as black shapes at world, icon and plate size
     colour-card.png    the card: five tones and the mark colours, on dry ground and in the water */
const fs = require('fs'), path = require('path'), U = require('../lib/util.cjs'), { load } = require('../lib/load.cjs'), { LEAF, PLATE_P } = require('../bake.cjs'), { ROOT, KIT } = U;
const A = (f) => U.readPng(path.join(ROOT, 'Assets/_Project/Art/Fishing', f)), g = load(), INK = '#2b2620', PAPER = '#ebe2cc', K9 = Object.keys(LEAF).slice(6).concat(Object.keys(LEAF).slice(0, 6)), CARD = g.SeaLifeColours.CARD, save = (n, im) => { U.writePng(path.join(KIT, 'review', n), im); console.log(n, im.w, im.h); };
{ // today
  const im = U.image(1500, 1290, '#a89a7c'); let y = 10; U.text(im, 10, y, 'today: every state of the nine, 2x', INK, 2); y += 20;
  for (const k of ['lobster', 'crab']) for (const p of ['walk', 'rear', 'defend', 'flip', 'sidle', 'burrow']) { const f = path.join(ROOT, 'Assets/_Project/Art/Fishing/Storage', `Crust2_${k}_${p}.png`); if (!fs.existsSync(f)) continue; const s = U.readPng(f), n = s.w / 64; U.text(im, 10, y + 14, `${CARD[k].name} ${p}`, INK, 1);
    for (let d = 0; d < 8; d++) for (let c = 0; c < n; c++) U.blit(im, s, 130 + d * 172 + c * 42, y, 2, { sx: c * 64 + 21, sy: d * 64 + 25, sw: 21, sh: 21 }); y += 44; }
  for (const k of ['lobster', 'crab']) { const s = A(`Storage/Crust2Held_${k}.png`); U.text(im, 10, y + 14, `${CARD[k].name} held`, INK, 1); for (let d = 0; d < 8; d++) U.blit(im, s, 130 + d * 60, y, 2, { sx: 18, sy: d * 64 + 2, sw: 28, sh: 28 }); y += 60; }
  ['LobsterDeck', 'RockCrabDeck', 'GreenCrabDeck'].forEach((n) => { U.blit(im, A(n + '.png'), 130, y, 2); U.text(im, 10, y + 40, n, INK, 1); y += 98; });
  let x = 10; for (const k of K9) { const f = path.join(ROOT, 'Assets/_Project/Art/Fishing/Storage'); let x0 = x; for (const [n, w] of [[`CatchItem2_${k}`, 0], [`Shell2Hand_${k}`, 0]]) if (fs.existsSync(path.join(f, n + '.png'))) { const s = U.readPng(path.join(f, n + '.png')); U.blit(im, s, x0, y, s.h > 8 ? 1 : 3, s.h > 8 ? { sx: 16, sy: 24, sw: 96, sh: 28 } : {}); x0 += s.h > 8 ? 0 : 0; if (s.h <= 8) y += 30; } y = 1030; const i = A(`Icons/ShellIcon_${LEAF[k]}.png`); U.blit(im, i, x, 1140, 3); U.text(im, x, 1260, CARD[k].name, INK, 1); x += 162; y = 1030; }
  save('today.png', im); }
{ // outlines
  const im = U.image(1560, 9 * 200 + 40, PAPER); U.text(im, 10, 10, 'outlines: world 1x and 6x, lay 6x, icon 4x, plate 2x', INK, 2); const B = [20, 18, 16];
  K9.forEach((k, r) => { const y = 36 + r * 200, cr = g.Crustacean2.KINDS.includes(k); U.text(im, 10, y + 4, CARD[k].name, INK, 2);
    const world = cr ? { w: 64, h: 64, rgba: g.Crustacean2.render(k, { pose: 'walk', dir: 4 }) } : { w: 8, h: 8, rgba: (g.Shellfish2.renderItem)(k, 0) }, lay = cr ? { w: 64, h: 64, rgba: g.Crustacean2.render(k, { pose: 'lay', frame: 3 }) } : { w: 8, h: 8, rgba: g.Shellfish2.renderItem(k, 1) }, p = cr ? { sx: 22, sy: 28, sw: 20, sh: 20 } : {};
    U.blit(im, world, 20, y + 40, 1, Object.assign({ solid: B }, p)); U.blit(im, world, 60, y + 30, 6, Object.assign({ solid: B }, p)); U.blit(im, lay, 200, y + 30, 6, Object.assign({ solid: B }, p)); U.blit(im, g.SeaLifePlates.icon(LEAF[k]), 360, y + 24, 4, { solid: B });
    [0, 1].forEach((i) => U.blit(im, { w: 160, h: 96, rgba: (cr ? g.Crustacean2 : g.Shellfish2).renderPlate(k, PLATE_P[k][i] / 32) }, 580 + i * 330 - (i ? 0 : 0), y, 2, { solid: B })); });
  save('outlines.png', im); }
{ // colour card
  const im = U.image(900, 9 * 78 + 50, PAPER); U.text(im, 10, 10, 'colour card: five tones, marks, and the same in the water', INK, 2);
  K9.forEach((k, r) => { const C = CARD[k], y = 36 + r * 78; U.text(im, 10, y, C.name, INK, 2); const row = (R, M, x) => { let j = 0; for (const p in R) { R[p].forEach((c, i) => U.rect(im, x + i * 26, y + 16 + j * 13, 26, 12, c)); j++; } Object.values(M).forEach((c, i) => U.rect(im, x + 150 + i * 26, y + 16, 24, 24, c)); };
    row(C.ramps, C.marks, 10); row(C.water, C.waterMarks, 330); if (C.cooked) { U.text(im, 680, y, 'cooked', INK, 2); Object.values(C.cooked).forEach((q, j) => q.forEach((c, i) => U.rect(im, 680 + i * 26, y + 16 + j * 13, 26, 12, c))); } });
  save('colour-card.png', im); }

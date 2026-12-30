'use strict';
/* The gate: lobster and both crabs, today's pictures beside the new ones, at 4x and at 1x.   node review/gate.cjs */
const path = require('path'), U = require('../lib/util.cjs'), { load } = require('../lib/load.cjs'), { ROOT, KIT } = U;
const A = (f) => U.readPng(path.join(ROOT, 'Assets/_Project/Art', f)), N = (f) => U.readPng(path.join(KIT, 'sheets', f));
const g = load(), old = load({ old: true }), H8 = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'], INK = '#2b2620', Z = 4, D = 26, WET = '#6a5743', SEAM = '#54442f';
function tile(im, t, x, y, w, h, z, sea) { for (let j = 0; j < h * z; j++) for (let i = 0; i < w * z; i++) { const a = (((j / z) | 0) % t.h * t.w + ((i / z) | 0) % t.w) * 4, o = ((y + j) * im.w + x + i) * 4; if (x + i >= im.w || y + j >= im.h) continue;
  for (let k = 0; k < 3; k++) im.rgba[o + k] = sea ? U.unlin(U.LIN[t.rgba[a + k]] * 0.45 + U.LIN[sea[k]] * 0.55) : t.rgba[a + k]; im.rgba[o + 3] = 255; } }
const planks = (im, x, y, w, h, z) => { U.rect(im, x, y, w, h, WET); for (let j = 0; j < h; j += 7 * z) U.rect(im, x, y + j, w, z, SEAM); };
const man = (() => { const s = A('Characters/Iso/hand/Hand_idle.png'), W = 64; let b = null; for (const w of [48, 64, 96]) if (s.w % w === 0 && !b) b = w; const c = U.cell(s, 48, s.h / 8, 4, 0), q = U.bounds(c); return { im: c, q }; })();
const RIM = '#b7ab8e';
const im = U.image(1900, 2230, '#a89a7c'); let y = 12;
U.text(im, 12, y, 'the gate: lobster, rock crab, green crab. today left, new right. 4x, and 1x beside', INK, 3); y += 30;
const KIND = [['lobster', 'lobster'], ['crab', 'rock crab'], ['greencrab', 'green crab']];
H8.forEach((h, d) => { U.text(im, 110 + d * D * 3 + 30, y, h, INK, 2); U.text(im, 110 + 8 * D * 3 + 40 + d * D * Z + 40, y, h, INK, 2); }); y += 16;
const oldR = (k, o) => (k === 'greencrab' ? old.CoastSpecies.greenCrab(o) : old.Crustacean2.render(k, o));
for (const [k, name] of KIND) for (const pose of ['walk', 'rest', 'defend']) {
  U.text(im, 12, y + 30, name, INK, 2); U.text(im, 12, y + 46, pose, INK, 2);
  for (let d = 0; d < 8; d++) { const part = { sx: 32 - D / 2, sy: 38 - D / 2, sw: D, sh: D };
    if (pose !== 'rest') U.blit(im, { w: 64, h: 64, rgba: oldR(k, { pose, dir: d, frame: 0 }) }, 110 + d * D * 3, y, 3, part); else if (!d) U.text(im, 130, y + 40, 'no picture today', INK, 2);
    const a = { w: 64, h: 64, rgba: g.Crustacean2.render(k, { pose, dir: d, frame: 0 }) }; U.blit(im, a, 110 + 8 * D * 3 + 40 + d * D * Z, y, Z, part); U.blit(im, a, 110 + 8 * D * 3 + 40 + 8 * D * Z + 20 + (d % 8) * 24, y + 40, 1, part); }
  y += D * Z - 6; }
y += 8; U.text(im, 12, y, 'hand, lay, icon', INK, 2); y += 18;
KIND.forEach(([k], i) => { const x = 12 + i * 630, hp = (k === 'lobster' ? 16 : 12);
  const oh = (d) => ({ w: 64, h: 64, rgba: oldR(k, { pose: 'held', dir: d, frame: 0 }) }), nh = (d) => ({ w: 64, h: 64, rgba: g.Crustacean2.render(k, { pose: 'held', dir: d }) }), hs = { sx: 20, sy: hp - 8, sw: 24, sh: 24 };
  [6, 4, 0].forEach((d, j) => { U.blit(im, oh(d), x + j * 98, y, Z, hs); U.blit(im, nh(d), x + j * 98, y + 100, Z, hs); });
  const lay = k === 'greencrab' ? null : A(`Fishing/Storage/CatchItem2_${k}.png`), nl = N(`CatchItem2_${k}.png`), ls = (v) => ({ sx: v * 64 + 21, sy: 27, sw: 22, sh: 22 });
  [0, 2].forEach((v, j) => { if (lay) U.blit(im, lay, x + 300 + j * 80, y, Z - 1, ls(v)); U.blit(im, nl, x + 300 + j * 80, y + 100, Z - 1, ls(v)); });
  const leaf = { lobster: 'lobster', crab: 'rock_crab', greencrab: 'green_crab' }[k], a = A(`Fishing/Icons/ShellIcon_${leaf}.png`), b = N(`ShellIcon_${leaf}.png`); U.rect(im, x + 462, y, 150, 196, '#ebe2cc'); U.blit(im, a, x + 465, y + 2, 3); U.blit(im, b, x + 465, y + 102, 3); }); y += 210;
U.text(im, 12, y, 'the pot deck, wet wood: today above, true size below. the figure is 1.8 m', INK, 2); y += 16;
const deck = (sheets, y0, z) => { planks(im, 12, y0, 1560, 48 * 3 + 40, 3); U.blit(im, A('Fishing/PotWoodWet.png'), 20, y0 + 40, 3); U.blit(im, man.im, 150 - man.q.x0 * 3, y0 + 6 - man.q.y0 * 3, 3); };
const DK = ['Lobster', 'RockCrab', 'GreenCrab'].map((f) => [A(`Fishing/${f}Deck.png`), N(`${f}Deck.png`)]);
[0, 1].forEach((v) => { deck(0, y, 3); DK.forEach((p, i) => [0, 6, 7].forEach((f, j) => U.blit(im, p[v], 300 + i * 425 + j * 138, y + 20, 3, { sx: f * 48, sy: 0, sw: 48, sh: 48 })));
  planks(im, 1590, y, 290, 184, 1); U.blit(im, A('Fishing/PotWoodWet.png'), 1600, y + 60, 1); U.blit(im, man.im, 1650 - man.q.x0, y + 40 - man.q.y0, 1); DK.forEach((p, i) => [0, 6].forEach((f, j) => U.blit(im, p[v], 1690 + j * 60, y + 10 + i * 50, 1, { sx: f * 48, sy: 0, sw: 48, sh: 48 }))); y += 192; });
U.text(im, 12, y, 'in the water: lobster over rockweed, crabs over mud, at the four depths (0.5, 1.3, 2.1, 2.8 m)', INK, 2); y += 16;
const weed = A('Terrain/Rockweed.png'), mud = A('Terrain/Mud.png');
g.SeaLifeColours.WATER.sea.forEach(([n, s], i) => { const sea = g.SeaLifeColours.rgb(s), x = 12 + i * 395; tile(im, weed, x, y, 32, 40, Z, sea); tile(im, mud, x + 128, y, 60, 40, Z, sea);
  const L = (k, X, dir, z, yy) => U.blit(im, { w: 64, h: 64, rgba: g.Crustacean2.render(k, { pose: 'walk', dir, water: true }) }, X, yy, z, { linear: true, sx: 19, sy: 26, sw: 26, sh: 26 });
  L('lobster', x + 12, 5, Z, y + 28); L('crab', x + 140, 4, Z, y + 20); L('greencrab', x + 250, 4, Z, y + 40);
  tile(im, weed, 1600, y + i * 40, 60, 38, 1, sea); tile(im, mud, 1660, y + i * 40, 120, 38, 1, sea); L('lobster', 1615, 6, 1, y + i * 40 + 6); L('crab', 1675, 4, 1, y + i * 40 + 6); L('greencrab', 1725, 4, 1, y + i * 40 + 6); });
y += 170; U.writePng(path.join(KIT, 'review/gate.png'), { w: im.w, h: Math.min(y, im.h), rgba: im.rgba.subarray(0, im.w * Math.min(y, im.h) * 4) }); console.log('gate.png', im.w, y);

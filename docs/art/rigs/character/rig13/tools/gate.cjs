#!/usr/bin/env node
/* node tools/gate.cjs: the three gate people (a man in work clothes, a child, an old woman in a skirt), rig 12 above rig 13, at 1x and 4x on the
   game's ground colours: idle at 8 headings on grass, the walk at S, SE, E and N on the wharf, rig 13's quarter turn on sand. renders/gate/. */
'use strict';
const path = require('path'), { C, rig12, person, KIT } = require('./load.cjs'), D = require('./draw.cjs'), A = rig12();
const CW = 40, CH = 66, OX = 20, OY = 32, crop = { ox: OX, oy: OY, cw: CW, ch: CH }, GAP = 4;
function sheet(k) { const a = person(A, k), c = person(C, k), rows = [];
  const add = (g, R, b, list) => rows.push({ g, R, b, list });
  const dirs = [4, 3, 2, 1, 0, 7, 6, 5]; add('grass', A, a, dirs.map((d) => ({ clip: 'idle', frame: 0, dir: d }))); add('grass', C, c, dirs.map((d) => ({ clip: 'idle', frame: 0, dir: d })));
  for (const d of [4, 3, 2, 0]) for (const [R, b] of [[A, a], [C, c]]) add('wharf', R, b, [0, 1, 2, 3, 4, 5, 6, 7].map((f) => ({ clip: k === 'nan' ? 'walkStooped' : 'walk', frame: f, dir: d })));
  add('sand', C, c, [0, 1, 2, 3, 4, 5, 6, 7, 8, 9].map((f) => ({ clip: 'turnRight', frame: f, dir: 4 })));
  const W = CW * 10, H = rows.length * CH + GAP * rows.length, img = D.mk(W, H, D.hex('#3a3d40')); let y = 0;
  for (const r of rows) { D.ground(img, y, CH, r.g); r.list.forEach((o, i) => D.blit(img, r.R.render(Object.assign({ build: r.b }, o)), i * CW, y, crop)); y += CH + GAP; }
  return img; }
const out = path.join(KIT, 'renders', 'gate');
for (const k of ['fisher', 'girl', 'nan']) { const s = sheet(k); D.png(s, path.join(out, k + '.1x.png')); D.png(D.scale(s, 4), path.join(out, k + '.4x.png')); }
/* the three side by side, walking: rig 12 on the left, rig 13 on the right, over ground marks that move at the clip's own speed */
{ const ks = ['fisher', 'girl', 'nan'], n = 8, W = 2 * (CW + 8), frames = []; for (let f = 0; f < n; f++) { const img = D.mk(W, ks.length * CH, [0, 0, 0]);
  ks.forEach((k, ki) => [A, C].forEach((R, ri) => { const clip = k === 'nan' ? 'walkStooped' : 'walk', b = person(R, k), r = R.render({ build: b, clip, frame: f, dir: 2 }), sp = r.S.I.meta.speed; const [g0, g1] = D.GROUND.wharf.map(D.hex), x0 = ri * W / 2; D.rect(img, x0, ki * CH, W / 2, CH, g0);
    const shift = sp * 0.110 * f * 32, period = sp * 0.88 * 32 / 2; for (let x = -shift; x < W / 2; x += period) if (x >= 0) D.rect(img, x0 + Math.round(x), ki * CH + 52, 1, 10, g1); D.blit(img, r, x0 + 4, ki * CH, crop); })); frames.push(D.scale(img, 4)); }
  D.gif(frames, 110, path.join(out, 'walk.4x.gif')); }
console.log('gate sheets written to ' + path.relative(process.cwd(), out));

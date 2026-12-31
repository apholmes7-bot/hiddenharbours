/* The review sheets of tools/ride.cjs: `sheets(folder)`. sheet.<1x|3x>.png is the one to judge: today above, new below. */
'use strict';
const path = require('path');
const MOMENTS = [
  { name: 'rest', new: ['sit', 0], m: {} },
  { name: 'speeding up', new: ['pace', 3], m: {} },
  { name: 'braking', new: ['pace', 0], m: {} },
  { name: 'bend', new: ['bend', 7], m: (R, M) => { const q = R.bend(M, 0.75); return { steer: q.steer, lean: q.lean }; } },
  { name: 'hard slide', new: ['slide', 9], m: (R, M) => { const q = R.slide(M, 1); return { steer: q.steer, lean: q.lean }; } },
  { name: 'in the air', new: ['air', 5], m: () => ({ z: 0.75, nose: 12 }) },
  { name: 'landing', new: ['air', 10], m: () => ({ nose: -3 }) }];
const W = 96, H = 116, gap = 2;
function grid(T, rows) { const { D } = T, g = D.mk(rows[0].length * (W + gap) - gap, rows.length * (H + gap) - gap, [34, 38, 40]); rows.forEach((r, j) => r.forEach((c, i) => D.blit(g, c, i * (W + gap), j * (H + gap)))); return g; }
function sheets(out) { const T = require('./ride.cjs'), { D, R, C, HEAD, cell } = T, save = (g, n) => { for (const s of [1, 3]) D.png(D.scale(g, s), path.join(out, n + '.' + s + 'x.png')); };
  const one = (m, who, mo, h) => { const M = R.MACHINES[m], o = mo.m.call ? mo.m(R, M) : mo.m; return cell(Object.assign({ m, h, who, clip: 'ride_' + m + '_' + mo.new[0], frame: mo.new[1] }, o, who === 'today' ? { lean: 0 } : {}), W, H); };
  /* a row a heading, a column a moment; today's five, then the new five below */
  for (const m of ['bike', 'quad', 'trike']) for (const who of ['today', 'new']) save(grid(T, HEAD.map(([, h]) => MOMENTS.map((mo) => one(m, who, mo, h)))), 'part.' + m + '.' + who);
  /* the one to judge: the bike left, the quad right, today above, new below; the words are laid on afterwards */
  for (const s of [1, 3]) { const L = 64, top = 56, mid = 56, bw = MOMENTS.length * (W + gap) * s, bh = 4 * (H + gap) * s, g = D.mk(L + bw * 2 + 24, top + bh * 2 + mid + 10, [34, 38, 40]);
    ['bike', 'quad'].forEach((m, i) => ['today', 'new'].forEach((who, j) => D.blit(g, D.scale(grid(T, HEAD.map(([, h]) => MOMENTS.map((mo) => one(m, who, mo, h)))), s), L + i * (bw + 16), top + j * (bh + mid)))); D.png(g, path.join(out, 'sheet.' + s + 'x.png')); }
  /* every frame of every axis, one heading */
  for (const m of ['bike', 'quad', 'trike']) { const M = R.MACHINES[m], show = { bend: (k) => R.bend(M, (k - 4) / 4), slide: (k) => R.AXES.slide.q(M, k), sit: () => ({}), pace: () => ({}), back: () => ({}), on: () => ({}),
      air: (k) => ({ nose: [5, 8, 10, 12, 12, 8, 0, -6][k] || 0, z: [0, 0, 0.1, 0.2, 0.5, 0.8, 0.6, 0.1][k] || 0 }) };
    for (const h of [135, 45]) save(grid(T, Object.keys(show).map((a) => Array.from({ length: 33 }, (_, k) => { const n = 'ride_' + m + '_' + a; if (k >= C.ANIMS[n].frames) return D.mk(W, H, [34, 38, 40]); const q = show[a](k); return cell({ m, h, who: 'new', clip: n, frame: k, steer: q.steer, lean: q.lean, nose: q.nose, z: q.z }, W, H); }))), 'frames.' + m + '.' + h); }
  /* other people on them: a skirt, a hood, a broad back, long hair, a child */
  const who = ['nan', 'ginny', 'deckboss', 'packer', 'cutter', 'skipper', 'girl'];
  save(grid(T, [['bike', 'slide', 9, 90], ['bike', 'sit', 0, 45], ['quad', 'bend', 7, 135], ['trike', 'air', 4, 180]].map(([m, a, k, h]) => who.map((b) => { const M = R.MACHINES[m], q = a === 'slide' ? R.slide(M, 1) : a === 'bend' ? R.bend(M, 0.75) : {}; return cell({ m, h, who: 'new', clip: 'ride_' + m + '_' + a, frame: k, steer: q.steer, lean: q.lean, z: a === 'air' ? 0.6 : 0, build: C.BUILDS[b] }, W, H); }))), 'people');
  /* things in the hand and on the back */
  const things = [['rod', 'hand'], ['shovel', 'hand'], ['bucket', 'hand'], ['rod', 'back'], ['shovel', 'back']];
  save(grid(T, [['bike', 135], ['bike', 45], ['quad', 135], ['quad', 45]].map(([m, h]) => things.map(([what, where]) => cell({ m, h, who: 'new', clip: 'ride_' + m + '_sit', frame: 0, carry: { what, where } }, W, H)))), 'things');
  return out; }
module.exports = { sheets, MOMENTS, W, H };

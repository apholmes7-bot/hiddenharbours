'use strict';
/* campers.cjs: the roofs of the camp's eight painted trailers, drawn again and laid over the trailers' own pictures. Everything below the
   eave is today's. Two close tones by the sheet, two seams, square gear and a clean gutter where the dotted line was; the family's old
   trailer (a22) has gone a little green along its low edge.
   r: the roof as measured on today's picture, x0 y0 x1 y1. gear: [x, kind], kind a (the cooler) or v (a vent), from the roof's top. */
const fs = require('fs'), path = require('path'), K = require('./lib/core.cjs'), F = require('./lib/finish.cjs'), { c, rng } = K;
const CAMPERS = {
  a5: { today: 'NmcCamp_boxCamper_d4_fbfac3b9', r: [4, 0, 266, 46], gear: [[39, 'v'], [110, 'a']] }, a7: { today: 'NmcCamp_fifthWheel_d4_3ac31768', r: [3, 4, 320, 53], gear: [[79, 'a'], [188, 'a']] },
  a8: { today: 'NmcCamp_boxCamper_d4_b8500090', r: [4, 0, 202, 46], gear: [[39, 'v'], [78, 'a']] }, a11: { today: 'NmcCamp_boxCamper_d4_0d38b101', r: [3, 0, 305, 46], gear: [[39, 'v'], [129, 'a']] },
  a20: { today: 'NmcCamp_boxCamper_d0_9d1949f0', r: [45, 22, 243, 68], gear: [[141, 'a'], [195, 'v']] }, a21: { today: 'NmcCamp_fifthWheel_d0_dcf43fc1', r: [17, 25, 334, 74], gear: [[121, 'a'], [230, 'a']] },
  a22: { today: 'NmcCamp_boxCamper_d0_1e444e7d', r: [45, 22, 307, 68], gear: [[173, 'a'], [258, 'v']], green: true }, a25: { today: 'NmcCamp_boxCamper_d0_936b638e', r: [73, 22, 296, 68], gear: [[181, 'a'], [247, 'v']] },
};
function draw(key, T) { const q = CAMPERS[key], t = T[q.today], L = new K.Layers(t.w, t.h), d = L.day, [x0, y0, x1, y1] = q.r, W = x1 - x0, R = rng('cr' + key), cut = [x0, x0 + Math.round(W * R.r(0.28, 0.38)), x0 + Math.round(W * R.r(0.62, 0.72)), x1], A = c('white', 5), B = c('white', 4);
  for (let k = 0; k < 3; k++) d.rect(cut[k], y0, cut[k + 1] - cut[k], y1 - y0, k === (key.length + W) % 3 ? B : A);
  for (let k = 0; k < 3; k++) for (let x = cut[k]; x < cut[k + 1];) { const w = Math.min(cut[k + 1] - x, R.i(18, 44)), h = R.i(3, 9); d.rect(x, y1 - h, w, h, B); x += w; } // the low edge, a tone down, in square steps
  for (const x of [cut[1], cut[2]]) { d.rect(x, y0, 1, y1 - y0, c('white', 3)); d.rect(x + 1, y0, 1, y1 - y0, c('white', 6)); }
  if (q.green) for (const [a, b] of [[x0, cut[1]], [cut[1] + 2, cut[2]], [cut[2] + 2, x1]]) for (let x = a, k = 0; x < b; k++) { const w = Math.min(b - x, R.i(14, 30)); if (k % 3 !== 1) d.rect(x, y1 - R.i(3, 6), w, 6, c('green', 6)); x += w; }
  for (const [x, kind] of q.gear) { const w = kind === 'a' ? 28 : 14, up = kind === 'a' ? 8 : 5, back = kind === 'a' ? 16 : 8, y = y0 + (kind === 'a' ? 33 : 28); d.shade([[x + w, y - up - back + 4], [x + w + 5, y - back + 3], [x + w + 5, y + 2], [x + 3, y + 2], [x + 3, y], [x + w, y]], -1); d.rect(x, y - up - back, w, back, c('galv', 6)); d.rect(x, y - up, w, up, c('galv', 3)); d.rect(x, y - up - back, w, 1, c('white', 6)); d.rect(x, y - 1, w, 1, c('galv', 1)); if (kind === 'a') d.rect(x + 4, y - 5, w - 8, 2, c('galv', 2)); }
  d.rect(x0, y1, W, 3, c('white', 6)); d.rect(x0, y1 + 3, W, 2, c('white', 1)); d.rect(x0, y0, 1, y1 - y0, c('white', 6)); d.rect(x1 - 1, y0, 1, y1 - y0, c('white', 3)); 
  // the trailer's own rounded corners
  const im = K.unpng(fs.readFileSync(path.join(__dirname, 'today', q.today + '.png'))); for (let i = 0; i < d.d.length; i++) if (!im.rgba[i * 4 + 3]) d.d[i] = 0; return { L, px: t.pivotPx, q }; }
module.exports = { CAMPERS, draw };

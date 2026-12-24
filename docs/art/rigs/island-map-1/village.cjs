'use strict';
/* village.cjs: the village, fold two, four times larger, with the wharf let in at the corner at the same size. */
const { Leaf, textW, paper } = require('./lib/kit.cjs'), { ground } = require('./lib/ground.cjs'), F = require('./lib/fold.cjs'), FR = require('./lib/frames.cjs');
const A = require('./data/st-peters.json'), NAMES = require('./data/names.json').names, W = 632, H = 356, dot = FR.village, IN = { x: 380, y: 228, w: 240, h: 116 };
function sheet() { const G = ground('st_peters'), S = F.survey(W, H, dot, G), T = F.survey(W, H, FR.wharf, G);
  const isIn = (x, y) => x >= IN.x && y >= IN.y && x < IN.x + IN.w && y < IN.y + IN.h, both = (a, b) => { for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (x < 12 || y < 12 || x > W - 13 || y > H - 13) a.d[i] = 0; else if (isIn(x, y)) a.d[i] = b.d[i]; } return a; };
  const layers = { paper: paper(W, H, { x: [210, 421], y: [178] }), water_low: both(F.barWalk(F.water(S, true, 3.2), S, dot, A), F.water(T, true, 3.2)), water_high: both(F.water(S, false, 3.2), F.water(T, false, 3.2)), land: both(F.land(S, dot, A), F.land(T, FR.wharf, A)) }, words = [];
  const f = layers.frame = new Leaf(W, H); f.frame(9, 9, W - 18, H - 18, 'ink'); f.frame(11, 11, W - 22, H - 22, 'inkLo'); f.frame(IN.x - 2, IN.y - 2, IN.w + 2, IN.h + 2, 'ink'); f.frame(IN.x - 1, IN.y - 1, IN.w, IN.h, 'pageHi');
  const N = layers.names = new Leaf(W, H), say = (t, x, y, c, id, clear) => words.push(Object.assign(N.text(t, x, y, c, clear), { t, id }));
  for (const n of NAMES) { const p = n.village || n.inset; if (!p) continue; if (n.lead && n.lead.village) F.lead(N, n.text, p, dot(...n.at)); if (n.lead && n.lead.inset) F.lead(N, n.text, p, FR.wharf(...n.at)); say(n.text, p[0], p[1], n.tone, n.id, n.clear); }
  N.frame(24, 24, 118, 34, 'ink'); N.frame(26, 26, 114, 30, 'inkLo'); say('THE VILLAGE', 24 + (118 - textW('THE VILLAGE')) / 2, 32, 'ink', 'title'); say('four times larger', 24 + (118 - textW('four times larger')) / 2, 43, 'inkLo', 'title2');
  /* the ways off the sheet */
  N.line(20, 199, 34, 199, 'ink'); N.poly([[15, 199], [22, 195], [22, 203]], 'ink');
  F.compass(N, 40, 138, 16); F.scaleBar(N, 184, 332, 3.2, 10, 3);
  for (const d of F.depths(N, FR.wharf, G, [[208, -8], [221, -8], [234, -4], [234, 9]])) words.push(Object.assign(d, { id: 'depth' }));
  return { w: W, h: H, dot, layers, words, S, inset: IN }; }
module.exports = { sheet, W, H, dot };
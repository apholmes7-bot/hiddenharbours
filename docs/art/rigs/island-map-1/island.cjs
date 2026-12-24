'use strict';
/* island.cjs: the whole island, fold one. Returns the loose layers and where every word and dot was set. */
const { Leaf, textW, paper } = require('./lib/kit.cjs'), { ground } = require('./lib/ground.cjs'), F = require('./lib/fold.cjs'), P = require('./lib/pictures.cjs');
const A = require('./data/st-peters.json'), NAMES = require('./data/names.json').names;
const W = 632, H = 356, dot = F.sum(316, 178, 0.8), V = require('./lib/frames.cjs').village;
function sheet() { const G = ground('st_peters'), S = F.survey(W, H, dot, G), inside = (L) => { for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (x < 12 || y < 12 || x > W - 13 || y > H - 13) L.d[y * W + x] = 0; return L; };
  const layers = { paper: paper(W, H, { x: [210, 421], y: [178] }), water_low: inside(F.barWalk(F.water(S, true, dot.k), S, dot, A)), water_high: inside(F.water(S, false, dot.k)), land: inside(F.land(S, dot, A)) }, words = [];
  const f = layers.frame = new Leaf(W, H); f.frame(9, 9, W - 18, H - 18, 'ink'); f.frame(11, 11, W - 22, H - 22, 'inkLo');
  const N = layers.names = new Leaf(W, H), say = (t, x, y, c, id) => words.push(Object.assign(N.text(t, x, y, c), { t, id }));
  /* lead lines first, words over them */
  for (const n of NAMES) if (n.island && n.lead && n.lead.island) F.lead(N, n.text, n.island, dot(...n.at));
  for (const n of NAMES) if (n.island) say(n.text, n.island[0], n.island[1], n.tone, n.id);
  /* title */
  N.frame(24, 24, 150, 34, 'ink'); N.frame(26, 26, 146, 30, 'inkLo'); say('ST PETERS ISLAND', 24 + (150 - textW('ST PETERS ISLAND')) / 2, 32, 'ink', 'title'); say('and the tidal bar', 24 + (150 - textW('and the tidal bar')) / 2, 43, 'inkLo', 'title2');
  /* the village's fold, corner ticks */
  const [a, b] = [V.back(12, 12), V.back(619, 343)], [x0, y0] = dot(...a).map(Math.round), [x1, y1] = dot(...b).map(Math.round); for (const [x, y, u, v] of [[x0, y0, 1, 1], [x1, y0, -1, 1], [x0, y1, 1, -1], [x1, y1, -1, -1]]) { N.line(x, y, x + u * 7, y, 'red'); N.line(x, y, x, y + v * 7, 'red'); }
  /* little drawings */
  P.PICS.school(N, 254, 54); P.PICS.store(N, 328, 41); P.PICS.ginny(N, 413, 54); P.PICS.clam(N, 192, 114); P.PICS.light(N, 572, 100); P.PICS.boat(N, 574, 207);
  /* where he digs: a small tick at the real clam holes on the flats nearest the village */
  A.clamHoles.filter(q => q[0] > -82 && q[1] > 14).forEach(q => { const [X, Y] = dot(...q).map(Math.round); N.dot(X - 1, Y - 1, 'ink'); N.dot(X, Y, 'ink'); N.dot(X + 1, Y - 1, 'ink'); });
  /* the arrow west */
  N.line(30, 178, 60, 178, 'ink'); N.poly([[22, 178], [30, 174], [30, 182]], 'ink');
  F.buoys(N, dot, A, false);
  const depth = F.depths(N, dot, G, [[264, -5], [306, 4], [346, 12], [262, 42], [310, 40], [352, -30], [232, -78], [290, -62], [330, -84]]); for (const d of depth) words.push(Object.assign(d, { id: 'depth' }));
  /* key */
  const k = [22, 226]; N.frame(k[0], k[1], 150, 108, 'inkLo'); const key = [['shore at high water', l => { l.fill(0, 0, 14, 7, 'land'); l.fill(0, 6, 14, 1, 'ink'); }], ['bares at low water', l => { l.fill(0, 0, 14, 7, 'flat'); l.fill(0, 6, 14, 1, 'blue'); l.dot(3, 2, 'tape'); l.dot(8, 4, 'tape'); l.dot(11, 1, 'cloth'); }], ['shoal', l => l.fill(0, 0, 14, 7, 'shoal')], ['cliff', l => { l.fill(0, 0, 14, 7, 'land'); l.fill(0, 6, 14, 1, 'ink'); for (const x of [1, 4, 7, 10, 13]) l.fill(x, 3, 1, 3, 'inkLo'); }], ['woods', l => { l.fill(0, 0, 14, 7, 'square'); F.small(l, 4, 5, true); F.small(l, 10, 5, false); }], ['brook', l => l.line(0, 5, 13, 2, 'blue')], ['road, footpath', l => { l.fill(0, 0, 14, 7, 'land'); l.fill(0, 1, 7, 3, 'earth'); l.fill(0, 2, 7, 1, 'flat'); l.line(8, 5, 13, 3, 'earth', [2, 1]); }], ['building', l => { l.fill(1, 1, 5, 5, 'inkLo'); l.fill(8, 1, 5, 5, 'ribbon'); }], ['metres at low water', null]];
  key.forEach(([t, d], i) => { const y = k[1] + 6 + i * 11; if (d) { const l = new Leaf(14, 7); d(l); N.over(l, k[0] + 6, y); } else N.text('1.8', k[0] + 6, y, 'inkLo'); say(t, k[0] + 28, y, 'ink', 'key'); });
  F.compass(N, 580, 296, 22); F.scaleBar(N, 420, 332, dot.k, 50, 3);
  return { w: W, h: H, dot, layers, words, S }; }
module.exports = { sheet, W, H, dot };
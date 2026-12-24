'use strict';
/* pictures.cjs: the little drawings of the places, flat stepped tones and no outlines, and the small marks. */
/** a house with its gable to us, seen from above: the front wall, and the roof running back. X = middle, Y = foot of the wall. */
function house(L, X, Y, o) { const w = o.w, h = o.h, g = o.gable, back = o.back, x0 = X - (w >> 1), roofA = o.roof[0], roofB = o.roof[1];
  for (let t = back; t >= 0; t--) for (let i = -1; i <= w; i++) { const up = Math.round(g * (1 - Math.abs(i - (w - 1) / 2) / ((w + 1) / 2))); L.dot(x0 + i, Y - h - up - t, i < w / 2 ? roofA : roofB); L.dot(x0 + i, Y - h - up - t + 1, i < w / 2 ? roofA : roofB); }
  for (let i = 0; i < w; i++) { const up = Math.round(g * (1 - Math.abs(i - (w - 1) / 2) / ((w + 1) / 2))); for (let y = Y - h - up + 2; y <= Y; y++) L.dot(x0 + i, y, o.wall[0]); }
  L.fill(x0 + w - 2, Y - h + 2, 2, h - 1, o.wall[1]);
  if (o.door) L.fill(x0 + o.door, Y - 5, 3, 6, o.doorC || 'stampLo'); for (const [i, j] of o.win || []) { L.fill(x0 + i, Y - j, 2, 3, 'teal3'); }
  if (o.chim) L.fill(x0 + o.chim, Y - h - g - back + 1, 3, 5, 'stamp'); }
/** a house with its long side to us */
function long(L, X, Y, o) { const w = o.w, h = o.h, x0 = X - (w >> 1), r = o.back; for (let j = 0; j < r; j++) L.fill(x0 - 1, Y - h - j, w + 2, 1, j > r * 0.6 ? o.roof[1] : o.roof[0]); L.fill(x0, Y - h + 1, w, h, o.wall[0]); L.fill(x0 + w - 2, Y - h + 1, 2, h, o.wall[1]); L.fill(x0, Y - h + 1, w, 1, o.wall[1]);
  if (o.chim) L.fill(x0 + o.chim, Y - h - r - 2, 3, 5, 'stamp'); if (o.door) L.fill(x0 + o.door, Y - 5, 3, 6, o.doorC || 'stampLo'); for (const [i, j] of o.win || []) L.fill(x0 + i, Y - j, 2, 3, 'teal3'); }
const grass = (L, X, Y, w) => { L.fill(X - (w >> 1), Y + 1, w, 1, 'earth'); };
const white = ['pageHi', 'pageLo'];
const PICS = {
  school(L, X, Y) { grass(L, X, Y, 30); house(L, X, Y, { w: 21, h: 9, gable: 7, back: 9, wall: white, roof: ['stamp', 'ribbon'], door: 9, win: [[3, 6], [15, 6]] }); L.fill(X - 2, Y - 29, 5, 7, 'pageHi'); L.fill(X + 1, Y - 29, 2, 7, 'pageLo'); L.fill(X - 1, Y - 27, 3, 3, 'gold'); L.fill(X - 3, Y - 31, 7, 2, 'ribbon'); L.fill(X - 1, Y - 33, 3, 2, 'ribbon'); },
  store(L, X, Y) { grass(L, X, Y, 32); house(L, X, Y, { w: 24, h: 12, gable: 6, back: 9, wall: ['tape', 'cloth'], roof: ['teal3', 'teal1'], door: 10, win: [] }); L.fill(X - 10, Y - 6, 7, 5, 'teal3'); L.fill(X + 3, Y - 6, 7, 5, 'teal3'); L.fill(X - 11, Y - 9, 22, 2, 'ribbon'); L.fill(X - 8, Y - 13, 16, 3, 'pageHi'); for (let i = 0; i < 5; i++) L.fill(X - 6 + i * 3, Y - 12, 2, 1, 'ink'); L.fill(X - 12, Y, 24, 1, 'edgeLo'); },
  ginny(L, X, Y) { grass(L, X, Y, 32); long(L, X, Y, { w: 24, h: 9, back: 9, wall: ['shoal', 'rule'], roof: ['edgeLo', 'gutter'], door: 11, doorC: 'ribbon', win: [[3, 6], [6, 6], [17, 6], [20, 6]], chim: 17 }); L.fill(X - 18, Y - 2, 5, 1, 'pageHi'); for (const i of [-18, -16, -14]) L.fill(X + i, Y - 3, 1, 4, 'pageHi'); for (const i of [13, 15, 17]) L.fill(X + i, Y - 3, 1, 4, 'pageHi'); L.fill(X + 13, Y - 2, 5, 1, 'pageHi'); for (const [a, b] of [[0, 0], [1, -2], [3, -4], [4, -6]]) L.fill(X + 7 + a, Y - 24 + b, 2, 2, 'pageLo'); },
  tavern(L, X, Y) { grass(L, X, Y, 30); long(L, X, Y, { w: 24, h: 9, back: 8, wall: ['stamp', 'stampLo'], roof: ['teal3', 'teal1'], door: 6, doorC: 'pageHi', win: [[2, 6], [12, 6], [16, 6], [20, 6]], chim: 4 }); L.fill(X + 11, Y - 12, 5, 4, 'gold'); },
  light(L, X, Y) { grass(L, X, Y, 24); long(L, X + 10, Y, { w: 12, h: 6, back: 6, wall: white, roof: ['stamp', 'ribbon'], door: 0, win: [[3, 5], [7, 5]] }); for (let j = 0; j < 26; j++) { const r = j < 18 ? 5 - Math.floor(j / 7) : 3; const c = j >= 18 && j < 22 ? 'gold' : j >= 22 ? 'red' : j > 8 && j < 14 ? 'red' : 'pageHi'; L.fill(X - 3 - r, Y - j, r * 2, 1, c); L.fill(X - 3 + r - 2, Y - j, 2, 1, c === 'pageHi' ? 'pageLo' : c === 'red' ? 'ribbon' : c); } L.fill(X - 8, Y - 18, 10, 1, 'teal1'); L.fill(X - 4, Y - 28, 2, 2, 'ribbon'); },
  dory(L, X, Y) { const r = ['..........LL....', 'P..........L...P', 'PPP.........LPPp', '.TTPPPPPPPPPPpp.', '..TTTTTTTTTTTt..', '...tttttttttt...']; L.art(r, { P: 'pageHi', p: 'pageLo', T: 'teal3', t: 'teal1', L: 'earth' }, X - 8, Y - 5); },
  boat(L, X, Y) { const r = ['......M.........', '......M.WWW.....', '......M.WGWw....', '....M.M.WWWw....', 'R...MMM.WWWwoo.R', 'RRR.....WWWwoRRr', '.RRRRRRRRRRRRRr.', '..RRRRRRRRRRRr..', '...rrrrrrrrrr...']; L.art(r, { M: 'earth', W: 'pageHi', w: 'pageLo', G: 'teal3', o: 'tape', R: 'ribbon', r: 'ribbonLo' }, X - 8, Y - 8); },
  clam(L, X, Y) { const r = ['...HHH..................', '....h...................', '....h.........BBBBBB....', '....h........B......B...', '....h.......B........B..', '....h.......BpPPSpPPpB..', '....h......CPpPPPSPpPPC.', '..TTTTT....CCcCCCcCCCcC.', '..TTTTt....cCCCcCCCcCCc.', '..TTTTt....CCcCCCcCCCcC.', '..TTTtt....cCCCcCCCcCCc.', '...TTt.....cccccccccccc.', '.eeeeeee................', 'eEEEEEEEe...SSSS........', '...........SPPPPS..SSS..', '............SPPS..SPPPS.', '.............SS....SSS..']; L.art(r, { H: 'earth', h: 'earth', T: 'teal3', t: 'teal1', B: 'earth', C: 'land', c: 'earth', p: 'rule', P: 'pageHi', S: 'gutter', e: 'edgeLo', E: 'gutter' }, X - 12, Y - 16); },
};
/* the small marks, eleven dots square, each on a disc of paper so it reads on land, sand and water */
const K = { P: 'pageHi', I: 'ink', R: 'red', B: 'blue', T: 'teal2', G: 'goldLo', S: 'stamp', E: 'earth', W: 'page' };
const D = ['...PPPPP...', '.PPPPPPPPP.', '.PPPPPPPPP.', 'PPPPPPPPPPP', 'PPPPPPPPPPP', 'PPPPPPPPPPP', 'PPPPPPPPPPP', 'PPPPPPPPPPP', '.PPPPPPPPP.', '.PPPPPPPPP.', '...PPPPP...'];
const MARKS = {
  home: ['...........', '...........', '.....S.....', '....SSS....', '...SSSSS...', '..SSSSSSS..', '...IIIII...', '...IIPII...', '...IIPII...', '...........', '...........'],
  shop: ['...........', '...........', '....III....', '...I...I...', '..TTTTTTT..', '..TTTTTTT..', '..TTPPPTT..', '..TTTTTTT..', '...TTTTT...', '...........', '...........'],
  dig: ['...........', '.....E.....', '....EEE....', '.....E.....', '.....E.....', '.....E.....', '...IIIII...', '...IIIII...', '...IIIII...', '....III....', '...........'],
  fish: ['...........', '...........', '...........', '....BBB..B.', '..BBBBBBBB.', '.BPBBBBBB..', '..BBBBBBBB.', '....BBB..B.', '...........', '...........', '...........'],
  boat: ['...........', '.....I.....', '.....II....', '.....III...', '.....IIII..', '.....I.....', '.SSSSSSSSS.', '..SSSSSSS..', '...SSSSS...', '...........', '...........'],
  letter: ['...........', '...........', '.IIIIIIIII.', '.IIWWWWWII.', '.IWIWWWIWI.', '.IWWIIIWWI.', '.IWWWWWWWI.', '.IWWWWWWWI.', '.IIIIIIIII.', '...........', '...........'],
};
/* you are here: a red arrow head on a paper halo, turned to each of eight headings (0 = north, clockwise) */
function you(L, X, Y, k) { const a = k * Math.PI / 4, s = Math.sin(a), c = Math.cos(a), shape = m => [[0, -5 - m], [4 + m, 4 + m], [0, 1.6 + m], [-4 - m, 4 + m]].map(([x, y]) => [X + x * c - y * s, Y + x * s + y * c]); L.poly(shape(1.6), 'pageHi'); L.poly(shape(0), 'red'); }
function mark(L, name, X, Y) { L.art(D, K, X - 5, Y - 5); L.art(MARKS[name], K, X - 5, Y - 5); }
const HEADINGS = ['n', 'ne', 'e', 'se', 's', 'sw', 'w', 'nw'];
module.exports = { house, long, PICS, MARKS, HEADINGS, mark, you };
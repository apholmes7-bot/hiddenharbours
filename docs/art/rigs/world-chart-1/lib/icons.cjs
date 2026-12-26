'use strict';
/* icons.cjs: the small marks of the paper chart, a letter to a colour; the foot or the middle stands on the place. */
const K = { I: 'ink', i: 'inkLo', R: 'red', r: 'ribbon', P: 'pageHi', p: 'pageLo', B: 'blue', G: 'gold', g: 'goldLo', T: 'teal3', t: 'teal1', E: 'earth', S: 'stamp', s: 'stampLo', C: 'pencil', c: 'pencilLo', N: 'green', W: 'shoal' };
const A = {
  fairway: ['..RRR..', '..RRR..', '...I...', '..RPR..', '..RPR..', '..RPR..', '.RRPRR.', 'IIIIIII'],
  bell: ['...I...', '..III..', '..IGI..', '.I.G.I.', '.IGGGI.', 'RRRRRRR', '.RRRRR.', '.IIIII.'],
  whistle: ['...I...', '..III..', '.RR.RR.', '..RRR..', '..RPR..', '..RRR..', '.RRRRR.', 'IIIIIII'],
  gauge: ['.......I.......', '..I...III...I..', '.III..III..III.', '.III.IIIII.III.', 'IIIIIIIIIIIIIII', 'BB..BBB..BBB.BB'],
  spindle: ['..III..', '..III..', '...I...', '...I...', '...I...', '...I...', '..III..', '.IIIII.'],
  lightship: ['.......G.......', '......GGG......', '.......I.......', '...I..III..I...', '...I...I...I...', '..IIIIIIIII.I..', 'RRRRRRRRRRRRRRR', '.RRPPRRRRRPPRR.', '.RRRRRRRRRRRRR.', '..RRRRRRRRRRR..'],
  light: ['...G...', 'G..G..G', '.GGGGG.', '..RRR..', '..PPP..', '..PPP..', '..RRR..', '..PPP..', '.PPPPP.', '.IIIII.'],
  leading: ['..G...G..', '.GGG.GGG.', '..I...I..', '..I...I..', '.III.III.'],
  wreck: ['..........I..', 'I...I.I.I.I..', 'II..I.I.I.I.I', '.IIIIIIIIIII.', '..IIIIIIIII..', 'BB.BBB.BBB.BB'],
  birds: ['II..II......', '..II........', '......II..II', '........II..', '.II.II......', '...I........'],
  whales: ['B...B......', '.BBB.......', '..B........', '..II....III', '...IIIIIIII', 'BBB.BBB.BBB'],
  seals: ['..II.....', '.IIII....', '.III.....', '..IIIIII.', 'BB.BBB.BB'],
  fleet: ['.....I.........I....', '.....II.....I..II...', '..RRRRRRR..TTTTTTT..', '...RRRRR....TTTTT...', '..........I.........', '.........III........', '......PPPPPPPPP.....', '.......IIIIIII......'],
  ice: ['...PPPP......', '..PPPPPP..PP.', '.PPPWWPP.PPPP', 'BPPWWWPB.BPPB', '.BBBBBB...BB.', '.....PPPP....', '....PPPWWP...', '....BBBBBB...'],
  race: ['..II...II...II', '.I..I.I..I.I..', 'I....I....I...', '..II...II...II', '.I..I.I..I.I..', 'I....I....I...'],
  weir: ['I.I.I.I.I', 'IIIIIIIII', 'I.I.I.I.I'],
  logs: ['EEEEEE....', '...EEEEEE.', '.EEEEEE...', '....EEEEEE'],
  kelp: ['.N...N...', '..N.N..N.', '.N..N.N..', '..N..N...', '.N..N.N..'],
  cairn: ['...I...', '..PPP..', '.PPPPP.', '.PPPPP.', 'PPPPPPP', 'IIIIIII'],
  cottage: ['.....I...', '...RRI...', '..RRRR...', '.RRRRRR..', 'RRRRRRRR.', '.PPIPPI..', '.PPIPPP..', '.IIIIII..'],
  spruce: ['..T..', '..T..', '.TTt.', '.TTt.', 'TTTtt', '..E..'], leaf: ['.TT..', 'TTTt.', 'TTtt.', '.tt..', '.E...'],
  rock: ['+'],
};
const put = (S, name, X, Y, k) => { const a = A[name]; k = k || 1; const w = a[0].length, h = a.length, x0 = Math.round(X) - (w * k >> 1), y0 = Math.round(Y) - h * k + k; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const c = K[a[y][x]]; if (c) S.fill(x0 + x * k, y0 + y * k, k, k, c); } };
/** a drying rock: a cross with four dots */
const rock = (S, X, Y) => { X = Math.round(X); Y = Math.round(Y); for (let i = -2; i <= 2; i++) { S.dot(X + i, Y, 'ink'); S.dot(X, Y + i, 'ink'); } };
module.exports = { A, K, put, rock };

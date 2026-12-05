'use strict';
/* fonts.cjs: the sign faces, every one drawn at its own size, one art pixel per pixel (never a smaller face grown). Strokes are one
   pixel wide, in the shapes of NmcStores' 5 x 7 face so every board in town letters alike.
     small  NmcStores' own 5 x 7 face (FONT), a gap of 1: the door plates (MEN, WOMEN)
     mid    7 x 11, a gap of 2: the restaurant's boards (BAR, and its name THE TIDE TABLE)
     tall   up to 11 x 19, a gap of 3: the cannery's name in its parapet (CANNERY)
   A glyph is its rows top to bottom, '#' inked. Only the letters a board here uses are drawn; letters() refuses any other. */
const MID = {
  B: ['######.', '#.....#', '#.....#', '#.....#', '#.....#', '######.', '#.....#', '#.....#', '#.....#', '#.....#', '######.'],
  A: ['.#####.', '#.....#', '#.....#', '#.....#', '#.....#', '#######', '#.....#', '#.....#', '#.....#', '#.....#', '#.....#'],
  R: ['######.', '#.....#', '#.....#', '#.....#', '#.....#', '######.', '#..#...', '#...#..', '#....#.', '#....#.', '#.....#'],
  T: ['#######', ...Array(10).fill('...#...')],
  H: [...Array(5).fill('#.....#'), '#######', ...Array(5).fill('#.....#')],
  E: ['#######', ...Array(4).fill('#......'), '######.', ...Array(4).fill('#......'), '#######'],
  I: ['.#####.', ...Array(9).fill('...#...'), '.#####.'],
  D: ['######.', ...Array(9).fill('#.....#'), '######.'],
  L: [...Array(10).fill('#......'), '#######'],
};
const col = (n, c) => '#' + '.'.repeat(n - 2) + c; // a left stem, n wide, ending in c
const TALL = {
  C: ['...#####...', '.##.....##.', '.#.......#.', '#.........#', ...Array(11).fill('#..........'), '#.........#', '.#.......#.', '.##.....##.', '...#####...'],
  A: ['...#####...', '.##.....##.', '.#.......#.', ...Array(6).fill(col(11, '#')), '###########', ...Array(9).fill(col(11, '#'))],
  N: ['#.........#', '##........#', '#.#.......#', '#.#.......#', '#..#......#', '#..#......#', '#...#.....#', '#...#.....#', '#....#....#', '#....#....#',
      '#.....#...#', '#.....#...#', '#......#..#', '#......#..#', '#.......#.#', '#.......#.#', '#........##', '#........##', '#.........#'],
  E: ['##########', ...Array(8).fill('#.........'), '########..', ...Array(8).fill('#.........'), '##########'],
  R: ['#########..', '#........#.', ...Array(5).fill(col(11, '#')), '#........#.', '#########..', '#....#.....', '#.....#....', '#.....#....', '#......#...', '#......#...',
      '#.......#..', '#.......#..', '#........#.', '#........#.', '#.........#'],
  Y: ['#.........#', '#.........#', '.#.......#.', '.#.......#.', '..#.....#..', '..#.....#..', '...#...#...', '...#...#...', '....#.#....', ...Array(10).fill('.....#.....')],
};
/** The faces: { glyph(ch) -> rows or null, h, gap }. small reads NmcStores' FONT (rows as 5-bit numbers). */
function faces(FONT) {
  const small = (ch) => FONT[ch] ? FONT[ch].map(b => [4, 3, 2, 1, 0].map(k => (b >> k) & 1 ? '#' : '.').join('')) : null;
  return { small: { glyph: small, h: 7, gap: 1 }, mid: { glyph: (ch) => MID[ch] || null, h: 11, gap: 2 }, tall: { glyph: (ch) => TALL[ch] || null, h: 19, gap: 3 } };
}
/* every glyph is a rectangle of its face's height */
for (const [name, set, h] of [['mid', MID, 11], ['tall', TALL, 19]]) for (const [ch, g] of Object.entries(set)) {
  if (g.length !== h || g.some(r => r.length !== g[0].length || /[^#.]/.test(r))) throw new Error('fonts: ' + name + ' ' + ch + ' is not a ' + h + '-row rectangle'); }
module.exports = { faces, MID, TALL };

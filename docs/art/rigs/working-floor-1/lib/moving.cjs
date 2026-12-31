'use strict';
/* moving.cjs: what shows while the clipboard is in the hand. Chalk on the floor, a ghost of the piece, where to push, which way it runs.
   Two answers, told apart by shape first and colour second: FITS is whole, blue, a tick; DOES NOT FIT is cut into stripes, orange, a cross. */
const D = require('./draw.cjs'), { bag, face, stamp } = D, RAMP = require('./ramps.cjs');
const md = (a, b) => ((a % b) + b) % b, solo = (f) => { const C = bag(); f(C); return C; };
const flat = (C, r, paint) => face(C, [[-r, -r, 0], [r, -r, 0], [r, r, 0], [-r, r, 0]], 'tvChalk', { paint }), seg = (x, y, ax, ay, bx, by) => { const dx = bx - ax, dy = by - ay, t = Math.max(0, Math.min(1, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy))); return Math.hypot(x - ax - t * dx, y - ay - t * dy); };
const C1 = ['tvChalk', 2];
/* one floor square, its lines a hand's breadth inside, so neighbours never double up */
const square = (state) => solo((C) => flat(C, 0.47, (e, n) => { const a = Math.abs(e), b = Math.abs(n), m = Math.max(a, b); if (state === 'free') return m > 0.375 && m < 0.46 && Math.min(a, b) > 0.27 ? ['tvChalk', 1] : null;
  if (state === 'fits') return m > 0.36 && m < 0.46 ? ['wfFit', 3] : m <= 0.28 ? ['wfFit', 2] : null; if (m > 0.36 && m < 0.46) return ['wfNo', 3]; return m < 0.34 && Math.min(Math.abs(e - n), Math.abs(e + n)) < 0.09 ? ['wfNo', 2] : null; }));
/* two boot soles: stand here. The show face looks the way the person looks */
const soles = () => solo((C) => flat(C, 0.3, (e, n) => { const x = Math.abs(e) - 0.12, y = -n; return (x / 0.075) ** 2 + ((y - 0.05) / 0.13) ** 2 < 1 || ((x + 0.01) / 0.065) ** 2 + ((y + 0.15) / 0.085) ** 2 < 1 ? C1 : null; }));
/* the way the goods run: a broad arrow on the square after the piece. It points to the piece's right hand, as the belts do */
const way = () => solo((C) => flat(C, 0.47, (e, n) => (e > -0.40 && e <= 0.06 && Math.abs(n) < 0.13) || (e > 0.06 && e < 0.42 && Math.abs(n) < (0.42 - e) * 0.98) ? ['tvChalk', 3] : null));
/* turn it: a bent arrow round the near right corner; right is clockwise seen from above. r: how far from the middle */
const bend = (r, s) => solo((C) => flat(C, r + 0.3, (e, n) => { const q = Math.hypot(e, n), a = Math.atan2(-n, e * s) * 180 / Math.PI, a0 = r > 1.3 ? 15 : 25, tip = r > 1.3 ? 70 : 68, hd = r > 1.3 ? 17 : 20, d = (a - (tip - hd)) / hd; if (a > a0 && a < tip - hd + 2 && Math.abs(q - r) < 0.085) return C1; return d >= 0 && d < 1 && Math.abs(q - r) < 0.24 * (1 - d) ? C1 : null; }));
/* a sign over the ghost, always facing us */
const TICK = ['..3333333..', '.333333333.', '33333333443', '33333334443', '34433344433', '34443444333', '33444443333', '33344433333', '.333333333.', '..3333333..'], CROSS = ['22222222222', '24422222442', '24442224442', '22444244422', '22244444222', '22224442222', '22244444222', '22444244422', '24442224442', '24422222442', '22222222222'];
const sign = (ok) => solo((C) => stamp(C, 0, 0, 0, ok ? TICK.map((r) => r.replace(/3/g, '1')) : CROSS, ok ? 'wfFit' : 'wfNo'));
const mk = (name, states, note, size) => ({ name, group: 'mark', size, states, note, solid: 'none' });
const MARKS = {
  chalkSquare: mk('Chalk square', ['free', 'fits', 'blocked'].map((k) => ({ key: k, make: () => square(k) })), 'one floor square; free squares while the clipboard is in the hand, the other two under the ghost', [1, 1, 0]),
  pushPlace: mk('Where to stand to push', [{ key: 'mark', make: soles }], 'the column is the way the person looks', [0.6, 0.6, 0]),
  wayArrow: mk('Which way it runs', [{ key: 'arrow', make: way }], 'on the square after the piece, turned with it', [1, 1, 0]),
  turnSmall: mk('Turn it, round a 1 x 1 piece', [['left', -1], ['right', 1]].map(([k, s]) => ({ key: k, make: () => bend(1.06, s) })), 'one picture for each way; lies under the piece', [2.7, 2.7, 0]),
  turnLarge: mk('Turn it, round a 2 x 1 piece', [['left', -1], ['right', 1]].map(([k, s]) => ({ key: k, make: () => bend(1.55, s) })), 'one picture for each way; lies under the piece', [3.7, 3.7, 0]),
  answerSign: mk('Tick or cross over the ghost', [{ key: 'fits', make: () => sign(true) }, { key: 'blocked', make: () => sign(false) }], 'the same in every column; its foot goes 0.35 m above the piece', [0.34, 0, 0.45]),
};
/* a ghost keeps the piece's outline and its light and dark, in three tones. The refused one has every third stripe cut clean out: see-through or solid, nothing between */
function ghost(im, ok) { const { w, h, rgba } = im, ink = new Array(w * h).fill(0), m = ok ? 'wfFit' : 'wfNo'; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = y * w + x; if (!rgba[i * 4 + 3] || (!ok && md(x + y, 7) < 3)) continue; const l = rgba[i * 4] * 0.3 + rgba[i * 4 + 1] * 0.59 + rgba[i * 4 + 2] * 0.11; ink[i] = RAMP[m][l > 150 ? 3 : l > 88 ? 2 : 1]; }
  D.tidy(ink, w, h, 4); const o = new Uint8Array(w * h * 4); ink.forEach((c, i) => { if (c) o.set([c >> 16 & 255, c >> 8 & 255, c & 255, 255], i * 4); }); return Object.assign({}, im, { rgba: o }); }
const GHOST_OF = { beltStraight: 'run0', beltLeft: 'run0', beltRight: 'run0', beltEnd: 'run0', washTrough: 'empty', packingTable: 'empty', crateStand: 'none', crank: 'wound1', nailPost: 'hung' };
Object.assign(GHOST_OF, require('./lines.cjs').GHOSTS, require('./marks.cjs').GHOSTS3, require('./power.cjs').GHOSTS6);
/* a place to push from, on each side of a piece: the feet, the way one looks, the two hands on it, the way it goes */
const REACH = 0.36;
function pushes(sq, top, notch) { const a = sq[0] / 2, b = sq[1] / 2, z = Math.min(0.9, top), go = { S: 'N', N: 'S', E: 'W', W: 'E' }; return [['S', 0, -1], ['E', 1, 0], ['N', 0, 1], ['W', -1, 0]].map(([side, x, y]) => side === 'S' && notch ? { side, e: 0, n: -(notch + REACH), z: 0, face: 'N', hands: [[-0.2, -notch, z], [0.2, -notch, z]] } : ({ side, e: +(x * (a + REACH)).toFixed(2), n: +(y * (b + REACH)).toFixed(2), z: 0, face: go[side], hands: [-0.2, 0.2].map((t) => [+(x * a + (y ? t : 0)).toFixed(2), +(y * b + (x ? t : 0)).toFixed(2), z]) })); }
module.exports = { MARKS, ghost, GHOST_OF, pushes, REACH };

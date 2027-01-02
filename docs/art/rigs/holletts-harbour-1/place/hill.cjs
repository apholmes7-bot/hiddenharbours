'use strict';
/* What stands on the hill, laid out: the graveyard and its pickets, four gardens with a fence each and what grows there by season, three root cellars, and the goats' field.
   A fence follows the edges of its plot in P: whole sections, never a gap, a post at every corner. Where a path goes through there is a gate. Rows are map metres, so a true metre north counts as P.DEPTH. */
const P = require('../ground/places.cjs'), H = require('../pieces/hill.cjs'), { rng } = require('../lib/painter.cjs'), list = [], D = P.DEPTH, r2 = (v) => +v.toFixed(2), R = rng('hill');
const put = (c, x, y, o) => list.push(Object.assign({ c, x: r2(x), y: r2(y) }, o)), LEN = { goat: 2.6 };
/* a run of fence from a to b, west to east or south to north. gates: { at: metres of the way along, piece, w, open: hours it stands open } */
function run(kind, a, b, gates = []) { const T = Math.hypot(b[0] - a[0], (b[1] - a[1]) / D), deg = Math.atan2((b[1] - a[1]) / D, b[0] - a[0]) * 180 / Math.PI, turn = H.RUNS[kind].reduce((u, v) => Math.abs(v - deg) < Math.abs(u - deg) ? v : u), at = (s) => [a[0] + (b[0] - a[0]) * s / T, a[1] + (b[1] - a[1]) * s / T], L = LEN[kind] || 2;
  let from = 0; for (const g of [...gates.slice().sort((p, q) => p.at - q.at), null]) { const to = g ? g.at - g.w / 2 : T, span = to - from; if (span > .3) { const n = Math.max(1, Math.ceil(span / L - .06)), step = n > 1 ? (span - L) / (n - 1) : 0; for (let i = 0; i < n; i++) { const m = at(n > 1 ? from + L / 2 + step * i : (from + to) / 2); put(`fence_${kind}_${H.turnName(turn)}${R.ok(.5) ? 'a' : 'b'}`, m[0], m[1]); } }
    if (!g) break; const m = at(g.at); if (g.open) { put(g.piece, m[0], m[1], { t: g.open.map((v, i, q) => [v[1], q[(i + 1) % q.length][0]]) }); put(g.piece + '_open', m[0], m[1], { t: g.open }); } else put(g.piece, m[0], m[1]); from = g.at + g.w / 2; } }
const post = (kind, q) => put(`fence_${kind}_post`, q[0], q[1]);
const along = (a, b, x, y) => { const T = Math.hypot(b[0] - a[0], (b[1] - a[1]) / D), k = Math.abs(b[0] - a[0]) > Math.abs(b[1] - a[1]) ? (x - a[0]) / (b[0] - a[0]) : (y - a[1]) / (b[1] - a[1]); return k * T; };

/* ---- the graveyard. The path comes in on the south side and leaves by the east, for the gull pond */
{ const [sw, se, ne, nw] = P.graveyard.poly, DAY = [[7, 21]]; run('picket', sw, se, [{ at: along(sw, se, 23.9, 0), piece: 'gate_picket_0', w: 1.3, open: DAY }]); run('picket', nw, ne); run('picket', sw, nw); run('picket', se, ne, [{ at: along(se, ne, 0, 230), piece: 'gate_picket_90', w: 1.3, open: DAY }]); for (const q of [sw, se, ne, nw]) post('picket', q);
  /* five rows that were straight once. Three boards of wood among them; two plots ringed with white stones from the beach */
  const rows = [[239.3, ['shoulder', 'worn', 0, 'square', 'round', 'small', 'board_cap']], [237, ['round', 'lean_west', 'square', 0, 'worn', 'shoulder', 'round']], [234.7, ['board_white', 'square', 'small', 'round', 'lean_east', 0, 'shoulder']], [232.4, ['round', 0, 'shoulder', 'square', 'worn', 'board_lean', 'small']], [230.2, ['square', 'round', 'small', 0, 0, 0, 0]]];
  for (const [j, [y, row]] of rows.entries()) for (const [i, k] of row.entries()) { if (!k) continue; const x = 15.9 + i * 2.18 + (j % 2 ? .55 : 0) + R.r(-.28, .28), n = y + .34 * Math.sin(i * 1.3 + j * 2) + R.r(-.14, .14); put('grave_' + k, x, n); if ((j === 1 && i === 2) || (j === 3 && i === 0)) put('grave_kerb', x, n - .06, { q: { flat: true } }); } }

/* ---- gardens: rows of beds with room to walk between, one crop to a row */
const BED = { a: 2.9, b: 1.9 }, ROW = { P: 'potatoes', C: 'cabbages', T: 'turnips' };
/* what a bed looks like after the lifting goes by its place, and never like the bed beside it or the one before it */
const AUTUMN = ['', '_plain', '_dressed', '_plain'], WINTER = ['_plain', '_few', '_plain', '_blown', '_plain', ''], WORN = [];
function dress(x, y, l) { const near = WORN.filter(q => q.l === l && Math.abs(q.x - x) < 3.2 && Math.abs(q.y - y) < 1.5), k = Math.floor(rng(`bed${x.toFixed(1)},${y.toFixed(1)}`)() * l.length); let v = l[k]; for (let i = 1; i < l.length && near.some(q => q.v === v && (v !== '_plain' || Math.abs(q.y - y) < .7)); i++) v = l[(k + i) % l.length]; WORN.push({ l, x, y, v }); return v; }
/* beds: rows of [y at the first bed, crop]; x0: west end of the rows; slope: how far a row climbs for each metre east */
function beds(x0, make, rows, slope = 0) { for (const [y, crop, own] of rows) { const row = own || make, full = [...make].reduce((s, k) => s + BED[k] + .16, 0), mine = [...row].reduce((s, k) => s + BED[k] + .16, 0); let x = x0 + R.r(0, .2) + Math.max(0, full - mine) * R.r(.2, .8); for (const k of row) { const w = BED[k], X = x + w / 2, Y = y + (X - x0) * slope + R.r(-.07, .07); put('garden_spring_' + k, X, Y, { season: 'spring' }); put(`garden_${ROW[crop]}_${k}`, X, Y, { season: 'summer' }); put('garden_autumn_' + k + dress(X, Y, AUTUMN), X, Y, { season: 'autumn' }); put('garden_winter_' + k + dress(X, Y, WINTER), X, Y, { season: 'winter' }); x += w + R.r(.12, .22); } } }
function plot(i, kind, gate) { const [sw, se, ne, nw] = P.gardens[i].poly; run(kind, sw, se, [{ at: along(sw, se, gate.x, 0), piece: gate.piece, w: 1.1 }]); run(kind, nw, ne); run(kind, sw, nw); run(kind, se, ne); for (const q of [sw, se, ne, nw]) post(kind, q); }
plot(0, 'longers', { x: -183.4, piece: 'gate_longers_7' }); beds(-192.9, 'aaab', [[142.3, 'P', 'abaa'], [141, 'P'], [139.7, 'P', 'baaa'], [138.4, 'P', 'aaba'], [137.1, 'T', 'abab'], [135.8, 'C', 'aaa']]);
plot(1, 'boards', { x: -169, piece: 'gate_boards_m6' }); beds(-171.5, 'ab', [[165.05, 'T'], [164.1, 'P', 'ba'], [163.15, 'C']]);
plot(2, 'longers', { x: -70, piece: 'gate_longers_27' }); beds(-75.3, 'abb', [[203.5, 'P'], [202.2, 'P', 'bab'], [200.9, 'C']], .24);
plot(3, 'net', { x: 25.6, piece: 'gate_net_3' }); beds(18.5, 'aaa', [[216.3, 'P'], [215.2, 'P', 'aba'], [214.1, 'T'], [213, 'C', 'baa']], .02);
put('garden_barrow', -181.9, 137, { season: 'autumn' }); put('garden_sacks', -182, 139.4, { season: 'autumn' }); put('garden_sacks', -69.2, 205, { season: 'autumn' });

/* ---- root cellars, each with the bank it is dug into: two of sod, one in the rock. The sod turns with the heath */
for (const [i, c] of ['cellar_sod', 'cellar_stone', 'cellar_sod_b'].entries()) { put(c, ...P.cellars[i].at, { season: '!autumn', w: 9.6 }); put(c + '_fall', ...P.cellars[i].at, { season: 'autumn', w: 9.6 }); }

/* ---- the goats' field. Their own path comes in on the south; the berry path goes through it from east to west. Shut, or they are in the gardens */
{ const [sw, se, e, ne, nw] = P.goats.poly, KEEP = [[6.5, 6.8], [18.7, 19]]; run('goat', sw, se, [{ at: along(sw, se, -160.26, 0), piece: 'gate_goat_m7', w: 1.5, open: KEEP }]); run('goat', se, e); run('goat', e, ne, [{ at: along(e, ne, 0, 223.9), piece: 'gate_goat_108', w: 1.5 }]); run('goat', nw, ne); run('goat', sw, nw, [{ at: along(sw, nw, 0, 216.07), piece: 'gate_goat_95', w: 1.5 }]); for (const q of [sw, se, e, ne, nw]) post('goat', q);
  put('goat_house', -156, 226); put('goat_hay', -151.6, 226.6, { season: 'autumn|winter|spring' }); put('goat_tub', -158.6, 224.6);
  /* by day they are where the grass is; in a gale and at night the most of them are indoors */
  const FAIR = { wx: '!storm', t: [[6.5, 19]], season: '!winter' }, COLD = { wx: '!storm', t: [[8, 16]], season: 'winter' }, NIGHT = { wx: '!storm', t: [[19, 6.5]], season: '!winter' };
  for (const [n, x, y] of [['white', -146.4, 212.6], ['brown', -153.4, 210.2], ['pied', -148.6, 226.4], ['grey', -161.9, 211], ['lying', -152.6, 223.6], ['climbing', -145.6, 226.9], ['kid', -144.2, 211.6]]) put('goat_' + n, x, y, FAIR);
  for (const [n, x, y] of [['white', -149.2, 226], ['brown', -154.1, 226.9], ['pied', -149.2, 224.8], ['grey', -153.4, 224.4], ['lying', -157.9, 223.2], ['climbing', -145.6, 226.9], ['kid', -151.4, 224.4]]) put('goat_' + n, x, y, COLD);
  for (const [n, x, y] of [['lying', -152.7, 225], ['white', -158.4, 226.8], ['climbing', -145.6, 226.9]]) put('goat_' + n, x, y, NIGHT); }
module.exports = { list };

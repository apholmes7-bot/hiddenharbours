'use strict';
/* calendar.cjs: a wall calendar, a leaf to a month, built from data/calendar.json so either count of the year works. */
const { Leaf, textW, paper } = require('./lib/kit.cjs'), SE = require('./lib/seasons.cjs'), C = require('./data/calendar.json'), W = 248, H = 304, CW = 32;
const mod = (a, n) => ((a % n) + n) % n;
/** what falls on a day of a leaf: the tide and the market come from the count of days since a new game began */
function dayOf(kind, leaf, day) { const c = C.counts[kind], per = c.daysPerLeaf, first = c.leaves.findIndex(l => l.season === C.start.season), n = (leaf - first) * per + day - (C.start.day - 1), t = mod(n, C.tide.cycleDays), half = C.tide.cycleDays / 2; return { day: day + 1, weekday: mod(n, 7), tide: t % half === 0 ? 'big_tide' : t % half === half / 2 ? 'small_tide' : null, market: mod(n, 7) === C.market.weekday }; }
/** where each part of a leaf stands; more rows of days take their room from the picture */
function plan(kind) { const rows = Math.ceil(C.counts[kind].daysPerLeaf / 7), rh = rows > 1 ? 32 : 44, pic = 240 - rows * rh; return { rows, rh, pic, top: 14 + pic + 28, square: d => [12 + (d % 7) * CW, 14 + pic + 28 + Math.floor(d / 7) * rh] }; }
/* the six marks, each a 32 by 32 cell laid with its corner on the day's corner */
const M = {
  today(L, X, Y) { for (let a = 0; a < 200; a++) { const u = a / 200 * Math.PI * 2.12 - 0.5, r = 1 + (a > 180 ? 0.09 : 0); L.dot(X + 8 + Math.cos(u) * 8.4 * r, Y + 7 + Math.sin(u) * 6.6 * r, 'red'); L.dot(X + 9 + Math.cos(u) * 8.4 * r, Y + 7 + Math.sin(u) * 6.6 * r, 'red'); } },
  gone(L, X, Y) { L.line(X + 6, Y + 13, X + 27, Y + 27, 'pencil'); L.line(X + 7, Y + 13, X + 28, Y + 27, 'pencil'); L.line(X + 27, Y + 12, X + 5, Y + 28, 'pencil'); L.line(X + 26, Y + 12, X + 4, Y + 28, 'pencil'); },
  big_tide(L, X, Y) { L.art(['...bb....', '.bbbbb...', 'bbb.bbb..', 'bb...bb.b', 'b.....bbb', '.........', '.bb...bb.', 'b..bbb..b'], { b: 'blue' }, X + 2, Y + 20); },
  small_tide(L, X, Y) { L.art(['.bb...bb.', 'b..bbb..b'], { b: 'blue' }, X + 2, Y + 25); },
  market(L, X, Y) { L.art(['..eeee...', '.e....e..', '.e....e..', 'gggggggg.', 'gGGGGGGg.', '.gGGGGg..', '.gggggg..'], { e: 'earth', g: 'goldLo', G: 'gold' }, X + 12, Y + 22); },
  letter(L, X, Y) { L.art(['rrrrrrrrr', 'rpr...rpr', 'rpprrrppr', 'rpppppppr', 'rpppppppr', 'rrrrrrrrr'], { r: 'ribbon', p: 'pageHi', '.': 'page' }, X + 22, Y + 23); },
};
const CELLS = ['today', 'gone', 'big_tide', 'small_tide', 'market', 'letter'];
/** one leaf; tide and market are printed on it, the rest is laid over by the state of the game */
function leaf(kind, i) { const c = C.counts[kind], l = c.leaves[i], p = plan(kind), L = paper(W, H), words = [], say = (t, x, y, k, id) => words.push(Object.assign(L.text(t, x, y, k), { t, id })), season = C.seasons[l.season];
  L.fill(1, 1, W - 2, 8, 'cloth'); L.fill(1, 8, W - 2, 1, 'edgeLo'); L.fill(121, 3, 5, 4, 'ink'); L.dot(121, 3, 'cloth'); L.dot(125, 3, 'cloth');
  const s = SE.picture(l.season, l.part), cut = SE.H - p.pic; for (let y = 0; y < p.pic; y++) for (let x = 0; x < SE.W; x++) { const v = s.d[(y + cut) * SE.W + x]; if (v) L.d[(y + 14) * W + x + 12] = v; } L.frame(11, 13, SE.W + 2, p.pic + 2, 'ink');
  const y = 14 + p.pic + 4, name = (l.name || season).toUpperCase(); say(name, (W - textW(name)) / 2, y, 'ink', 'name'); if (l.name) say(season, 236 - textW(season), y, 'inkLo', 'season'); say(c.daysPerLeaf + ' days', 13, y, 'inkLo', 'count');
  for (let d = 0; d < 7; d++) { const t = C.weekday[mod(dayOf(kind, i, d).weekday, 7)]; say(t, 12 + d * CW + (CW - textW(t)) / 2, y + 13, d > 4 ? 'ribbonLo' : 'inkLo', 'weekday' + d); }
  const days = []; for (let d = 0; d < c.daysPerLeaf; d++) { const [X, Y] = p.square(d), q = dayOf(kind, i, d); L.frame(X, Y, CW + 1, p.rh + 1, 'inkLo'); if (q.market) L.fill(X + 1, Y + 1, CW - 1, p.rh - 1, 'pageHi'); say(String(q.day), X + (q.day > 9 ? 4 : 7), Y + 4, 'ink', 'day' + q.day); if (q.tide) M[q.tide](L, X, Y); if (q.market) M.market(L, X, Y); days.push({ day: q.day, square: [X, Y], tide: q.tide, market: q.market }); }
  /* the key */
  const ky = p.top + p.rows * p.rh + 5; [['big_tide', 'big tide', 2, 20], ['small_tide', 'small tide', 2, 22], ['market', 'market', 12, 22], ['letter', 'letter', 22, 23]].reduce((x, [k, t, dx, dy]) => { M[k](L, x - dx, ky - dy); say(t, x + 12, ky, 'inkLo', k); return x + 12 + textW(t) + 8; }, 14);
  return { L, words, days, name: l.name || season, season, plan: p }; }
/** lays the state of the game over a leaf: today 1 to n or 0, letters = days */
function live(kind, i, today, letters) { const q = leaf(kind, i), L = q.L.copy(); for (const d of q.days) { const [X, Y] = d.square; if (letters.includes(d.day)) M.letter(L, X, Y); if (d.day < today) M.gone(L, X, Y); if (d.day === today) M.today(L, X, Y); } return L; }
/** the calendar on a wall, front on, 32 dots a metre: 13 by 17 dots, 0.41 by 0.53 metres, on a nail */
function prop(season) { const L = new Leaf(15, 20), sky = [['shoal', 'pageHi'], ['shoal', 'flat'], ['tape', 'gold'], ['teal2', 'teal1']][season], sea = ['shoal', 'blue', 'shoal', 'teal2'][season], land = ['tape', 'teal2', 'earth', 'pageHi'][season];
  L.dot(7, 0, 'ink'); L.dot(6, 1, 'edgeLo'); L.dot(8, 1, 'edgeLo'); L.fill(1, 2, 13, 1, 'cloth'); L.fill(1, 3, 13, 15, 'page'); L.fill(13, 3, 1, 15, 'pageLo'); L.fill(1, 17, 13, 1, 'pageLo'); L.fill(2, 4, 11, 3, sky[0]); L.fill(2, 7, 11, 1, sky[1]); L.fill(2, 8, 11, 2, sea); L.fill(2, 10, 11, 1, land); L.fill(8, 6, 3, 2, 'ribbon'); L.fill(8, 8, 3, 1, 'pageHi'); L.fill(5, 12, 5, 1, 'ink'); for (let i = 0; i < 6; i++) L.fill(2 + i * 2, 14, 1, 1, 'inkLo'); L.fill(6, 14, 1, 1, 'red'); for (let i = 0; i < 6; i++) L.fill(2 + i * 2, 16, 1, 1, 'inkLo'); L.fill(2, 18, 12, 1, 'shadow'); return L; }
function bake(files, put) { const info = { leaf: [W, H], cell: [32, 32], cells: CELLS, use: 'Show the leaf, then lay a cell with its corner on a day\'s square: gone on every day before today, today on today, letter on days a letter came. Tide and market are already on the leaf.', prop: { size: [15, 20], seasons: C.seasons, pivot: [7, 0], stands: 'pivot is the nail; hang it 1.6 metres up' }, counts: {} };
  for (const k in C.counts) { const c = C.counts[k]; info.counts[k] = { daysPerLeaf: c.daysPerLeaf, leaves: c.leaves.map((l, i) => { const q = leaf(k, i), f = 'sheets/calendar/' + c.file + '_' + String(i + 1).padStart(2, '0'); put(files, f.slice(7), q.L); return { file: f, name: q.name, season: q.season, days: q.days }; }) }; }
  const m = new Leaf(CELLS.length * 32, 32); CELLS.forEach((c, i) => M[c](m, i * 32, 0)); put(files, 'calendar/marks', m); const w = new Leaf(60, 20); for (let s = 0; s < 4; s++) w.over(prop(s), s * 15, 0); put(files, 'calendar/on_the_wall', w);
  files['calendar.json'] = Buffer.from(JSON.stringify(info).replace(/(\{"day":|\{"file":|"counts":)/g, '\n$1') + '\n'); return { file: 'calendar.json', leaf: [W, H] }; }
function review({ show, save, big, lay, cut }) { const R = require('path').join(require('./lib/kit.cjs').ROOT, 'docs/art/rigs/st-peters-rooms-1/review/rooms-2-homes.png'), room = require('./lib/kit.cjs').png.rgba(R); lay(room, prop(1).lit('day'), 565, 88); save('calendar_on_the_wall_4x.png', big(cut(room, 472, 62, 250, 160), 4));
  const all = new Leaf(6 * (W + 8) + 8, 2 * (H + 8) + 8); all.fill(0, 0, all.w, all.h, 'teal2'); for (let i = 0; i < 12; i++) all.over(live('ruled', i, i === 3 ? 4 : 0, i === 3 ? [1, 3] : []), 8 + (i % 6) * (W + 8), 8 + (i / 6 | 0) * (H + 8)); save('calendar_twelve_1x.png', all.lit('day'));
  for (const l of ['day', 'lamp']) show('calendar_june', live('ruled', 3, 4, [1, 3]), l); show('calendar_28_days', live('file', 1, 11, [1, 9]), 'day'); save('calendar_june_1x.png', live('ruled', 3, 4, [1, 3]).lit('day')); save('calendar_june_4x.png', big(live('ruled', 3, 4, [1, 3]).lit('day'), 4)); }
module.exports = { leaf, live, dayOf, prop, bake, review, plan, CELLS };
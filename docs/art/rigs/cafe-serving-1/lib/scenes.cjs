'use strict';
/* scenes.cjs: the room of The Big Pot set out as the game has it (the pot by the west wall, the server east of it), and the strips of the movements in it. */
const R = require('./room.cjs'), { Room, B, C, D, TH } = R, ex = require('./fromBigPot.cjs'), fs = require('fs'), path = require('path'), vm = require('vm');
const TP = path.join(__dirname, '../../character/rig13/Art/tavernProps.js'); if (!globalThis.TavernProps) vm.runInThisContext(fs.readFileSync(TP, 'utf8'), { filename: TP });
let own = null; const extra = () => own || (own = ex.make()), SINK = [0.02, 3.2], POT = [-2.55, -0.12], AT = { pot: [-1.85, -0.12, 6], wash: [0.02, 2.4, 4] }, FEET = 0.355, STACK = [0.50, 3.05];
/* o { ladleOut, stack, tables: [[e, [seat west, seat east], things]], who, hour } */
function room(o) { const v = new Room(234, 264, 110, 168), P = v.piece.bind(v); v.floor(); P('bigPot_stepShelf', -2.22, 3.2, 0, [[-0.7, 0.7, -0.33, 0.33, 0, 1.3]]); P('bigPot_BackWindow', -0.05, 3.55, 0, [[-0.6, 0.6, 0, 0.05, 0, 2.5]]); P(extra().Sink_clear, ...SINK, 0, B.sink); P('bigPot_stoveRange', 1.95, 3.12, 0, [[-0.75, 0.75, -0.37, 0.37, 0, 0.9]]);
  P('bigPot_glassCounter', -0.6, 1.02, 0, B.glass); P('bigPot_counter', 1.4, 1.02, 0, B.counter); P(o.ladleOut ? extra().BigPot_ladleOut : 'bigPot_BigPot', ...POT, 0, B.pot); if (o.stack) v.on('Bowls_' + o.stack, ...STACK, 0.9);
  for (const t of o.tables || [[-1.35, []], [0.65, []]]) { const e = t[0], n = -3; P('bigPot_tableTwo', e, n, 0, B.tableTwo); [[-0.56, 2, 1], [0.56, 6, -1]].forEach(([x, h, s], i) => { P('bigPot_chair', e + x, n, h, B.chair); const q = t[1][i]; if (!q) return; if (q.bowl) v.on(q.bowl, e + x + 0.42 * s, n, 0.75); if (q.coins) v.on(Object.assign({}, R.pic('bigPot_Coins_1')), e + x + 0.40 * s, n - 0.2 * s, 0.75); if (q.clip) v.who(Object.assign({ h }, q), e + x + FEET * s, n); }); for (const [k, x, y] of t[2] || []) v.on(k, e + x, n + y, 0.75); }
  for (const q of o.who || []) v.who(q, q.at[0], q.at[1]); if (o.lamps !== false) { v.lamp(-0.35, -3, 0.75, o.hour === 'night'); v.lamp(0.5, 1.1, 0.95, o.hour === 'night'); } return v.done(o.hour || 'day'); }
const cut = (img, x, y, w, h) => { const o = D.mk(w, h, [0, 0, 0]); D.blit(o, img, 0, 0, { ox: x, oy: y, cw: w, ch: h }); return o; };
const row = (cells, gap) => { const w = cells.reduce((s, c) => s + c.W + gap, -gap), h = Math.max(...cells.map((c) => c.H)), o = D.mk(w, h, D.hex('#e6dfcc')); let x = 0; for (const c of cells) { D.blit(o, c, x, 0); x += c.W + gap; } return o; };
const col = (rows, gap, bg) => { const o = D.mk(Math.max(...rows.map((r) => r.W)), rows.reduce((s, r) => s + r.H + gap, -gap), D.hex(bg || '#e6dfcc')); let y = 0; for (const r of rows) { D.blit(o, r, 0, y); y += r.H + gap; } return o; };
/* the movements where they happen: a cut of the room round the one who moves */
const strips = {
  ladle: (b, fr) => row(fr.map((f) => cut(room({ lamps: false, ladleOut: 1, who: [{ build: b, clip: 'ladleBowl', frame: f, at: AT.pot, h: 6 }] }), 14, 108, 58, 68)), 3),
  wash: (b, fr) => row(fr.map((f) => cut(room({ lamps: false, stack: f >= 27 ? 3 : 2, who: [{ build: b, clip: 'washBowl', frame: f, at: AT.wash, h: 4, skip: f >= 27 ? ['bowl'] : [] }] }), 82, 60, 58, 68)), 3),
  take: (b, fr) => row(fr.map((f) => cut(room({ lamps: false, stack: f >= 7 ? 1 : 2, who: [{ build: b, clip: 'bowlTake', frame: f, at: AT.wash, h: 4, skip: f < 7 ? ['bowl'] : [] }] }), 82, 60, 58, 68)), 3),
  seat: (b, list) => row(list.map(([clip, f, bowl, o]) => cut(room({ lamps: false, tables: [[-1.35, [Object.assign({ build: b, clip, frame: f, bowl }, o)]], [0.65, []]] }), 38, 184, 64, 58)), 3),
};
module.exports = { R, room, cut, row, col, strips, AT, SINK, POT, STACK, FEET, extra };

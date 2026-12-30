'use strict';
// pieces: every loose piece this kit adds, in the form of docs/art/helm-instruments (hh.helm-piece/1):
// the thirty shared instruments on a bare back, the wheels, the levers, the phone's switch keys and the
// few new kinds that are proposals. Nothing here changes a shared sheet.
const fs = require('fs'), path = require('path');
const { P, M, Canvas, NIGHT, LAMP1, CLS, rs, step, readCanvas, lcg } = require('./px.cjs');
const { at, plate, well, screw, blob, crack } = require('./mat.cjs');
const W = require('./wheels.cjs');
const SHARED = path.resolve(__dirname, '../../../../helm-instruments');
const STATES = ['day', 'night', 'off', 'broken'], H = 144;
// a lighter line round what is drawn, for a dark lever on a dark panel at night
function edge(c, col) { const out = []; for (let i = 0; i < c.a.length; i++) { if (c.a[i] < 0) continue; const x = i % c.w, y = (i / c.w) | 0; if (x === 0 || y === 0 || x === c.w - 1 || y === c.h - 1 || c.a[i - 1] < 0 || c.a[i + 1] < 0 || c.a[i - c.w] < 0 || c.a[i + c.w] < 0) out.push(i); } for (const i of out) c.a[i] = col; return c; }
const night = (c) => c.map((q) => NIGHT.has(q) ? NIGHT.get(q) : q);

// ---- icons: the shared 9 x 9 pictograms, read out of the shared switch sheet's own source ----------------
const ICONS = (() => { const s = fs.readFileSync(path.join(SHARED, 'helmpx.py'), 'utf8'), a = s.indexOf('ICONS = {'), b = s.indexOf('\n}\n', a), o = {}; const re = /'(\w+)': \[([^\]]*)\]/g; let m; const t = s.slice(a, b).replace(/#[^'\n]*\n/g, '\n'); while ((m = re.exec(t))) o[m[1]] = [...m[2].matchAll(/'([.#]+)'/g)].map((q) => q[1]); return o; })();
function icon(c, name, cx, cy, col, k) { const g = ICONS[name]; k = k || 1; const x0 = cx - ((g[0].length * k) >> 1), y0 = cy - ((g.length * k) >> 1); g.forEach((r, j) => { for (let i = 0; i < r.length; i++) if (r[i] === '#') c.rect(x0 + i * k, y0 + j * k, k, k, col); }); }

class Piece {
  constructor(id, name, w, o) { this.id = id; this.name = name; this.w = w; this.h = (o && o.h) || H; this.o = o || {}; this.body = {}; this.over = {}; for (const s of STATES) { this.body[s] = new Canvas(w, this.h); this.over[s] = new Canvas(w, this.h); } this.parts = []; this.hits = {}; this.meta = {}; }
  // draw the day body once; night, off and broken follow unless drawn apart
  face(f) { for (const s of STATES) { let c = new Canvas(this.w, this.h); f(c, s); if (s === 'night') { c = night(c); if (this.o.nightEdge) edge(c, this.o.nightEdge); } this.body[s] = c.clean(); } return this; }
  glow(f) { for (const s of STATES) { f(this.body[s], s); this.body[s].clean(); } return this; }
  part(name, frames, cell, o) { this.parts.push(Object.assign({ name, frames, cell }, o)); return this; }
  hit(name, x, y, w, h) { this.hits[name] = { x, y, w, h }; return this; }
}
function strip(frames, cell, rows) { const n = frames.length, cols = Math.min(n, Math.floor(2048 / cell[0])), lines = Math.ceil(n / cols), S = new Canvas(cols * cell[0], lines * rows * cell[1]); for (let r = 0; r < rows; r++) frames.forEach((f, i) => { const c = (Array.isArray(f) ? f[r] : r ? night(f) : f); S.blit(c, (i % cols) * cell[0], (r * lines + Math.floor(i / cols)) * cell[1]); }); return { S, cols, lines }; }
function record(p, emit) {
  for (const s of STATES) p.over[s].clean();
  const row = (t) => { const S = new Canvas(p.w * 4, p.h); STATES.forEach((s, i) => S.blit(t[s], i * p.w, 0)); return S; };
  const J = { schema: 'hh.helm-piece/1', id: 'helm_piece.' + p.id, name: p.name, size: [p.w, p.h], scale: 'drawn at 1 art px; shown at the strip\'s whole-number scale on a desktop, three art px to two on a phone; never rotated', kind: p.o.kind || 'band piece, no plate of its own', proposal: !!p.o.proposal, class: p.o.cls || 'housing', stack: 'body, then each part in the order listed, then overlay', frame_at: 'frame i of state row r (0 day, 1 night) is the cell at x = (i % columns) * cell.w, y = (r * lines_per_state + i // columns) * cell.h' };
  J.body = { sheet: emit(p.id + '_body', row(p.body)), cell: [p.w, p.h], cells: STATES }; J.overlay = { sheet: emit(p.id + '_overlay', row(p.over)), cell: [p.w, p.h], cells: STATES };
  J.parts = p.parts.map((q) => { let S, cols, lines, rows = q.rows || 2, n; if (q.sheet) { S = q.sheet; cols = q.cols; lines = q.lines; n = q.n; } else { n = q.frames.length; ({ S, cols, lines } = strip(q.frames, q.cell, rows)); }
    const o = { name: q.name, at: q.at || [0, 0], cell: q.cell, drive: q.drive, value: q.value, sheet: emit(p.id + '_' + q.name, S), frames: n, columns: cols, lines_per_state: lines, rows: rows === 2 ? ['day', 'night'] : ['both'] }; if (q.each) o.at_each = q.each; if (q.index) o.index = q.index; if (q.sockets) o.sockets = q.sockets; return o; });
  J.hits = p.hits; return Object.assign(J, p.meta);
}

// ---- the thirty, bare -------------------------------------------------------------------------------------
const PLATES = new Set(P.PLATE.filter((c, i) => i !== 2 && i !== 3));
const IDS = fs.readdirSync(path.join(SHARED, 'pieces')).filter((f) => f.endsWith('.json')).map((f) => f.slice(0, -5)).sort();
const CLASSOF = (id) => ({ wheel: 'wheel', lever: 'lever', twin_levers: 'lever', telegraph: 'lever', switches: 'switch', cap: 'cheek', dory_tiller: 'lever', punt_tiller: 'lever', gear: 'lever' })[id] || 'housing';
// the plate is every plate-coloured pixel joined to the clear ground round the housing; a tone of the
// same value inside a face stays. Marks that sat on the plate (chevrons, port and starboard lights) stay too.
function bareCell(b, ov) {
  const { w, h } = b, seen = new Uint8Array(w * h), q = [];
  for (let i = 0; i < w * h; i++) if (b.a[i] < 0) { seen[i] = 1; q.push(i); }
  while (q.length) { const i = q.pop(), x = i % w, y = (i / w) | 0; for (const [u, v] of [[x - 1, y], [x + 1, y], [x, y - 1], [x, y + 1]]) { if (u < 0 || v < 0 || u >= w || v >= h) continue; const j = v * w + u; if (!seen[j] && PLATES.has(b.a[j])) { seen[j] = 1; q.push(j); } } }
  const o = b.copy(); for (let i = 0; i < w * h; i++) if (PLATES.has(b.a[i]) && seen[i]) o.a[i] = -1;
  if (ov) for (let i = 0; i < w * h; i++) if (PLATES.has(ov.a[i])) { ov.a[i] = -1; o.a[i] = -1; }
  return o;
}
function bare(id, emit) {
  const J = JSON.parse(fs.readFileSync(path.join(SHARED, 'pieces', id + '.json'), 'utf8')), up = '../../../helm-instruments/';
  const [w, h] = J.body.cell, B = readCanvas(path.join(SHARED, J.body.sheet)), O = readCanvas(path.join(SHARED, J.overlay.sheet)), S = new Canvas(B.w, B.h), SO = new Canvas(B.w, B.h);
  for (let i = 0; i < 4; i++) { const ov = O.crop(i * w, 0, w, h), b = bareCell(B.crop(i * w, 0, w, h), ov); S.blit(b, i * w, 0); SO.blit(ov, i * w, 0); }
  delete J.period; delete J.source_note; J.name = J.name.replace(/ \([^)]*\d0s[^)]*\)/, ''); J.id += '_bare'; J.name += ', on a bare back'; J.class = CLASSOF(id); J.kind = 'as the shared piece, without the plate: her own dash shows round it'; J.bare_of = 'helm_piece.' + id;
  J.body.sheet = emit(id + '_bare_body', S); let same = true; for (let i = 0; i < O.a.length; i++) if (O.a[i] !== SO.a[i]) same = false;
  J.overlay.sheet = same ? up + J.overlay.sheet : emit(id + '_bare_overlay', SO);
  for (const p of J.parts || []) p.sheet = up + p.sheet; return J;
}

// ---- wheels -------------------------------------------------------------------------------------------------
function wheelPiece(id, emit) {
  const g = W.sheets(id), p = new Piece('wheel_' + id, g.w.what, 256, { cls: 'wheel', kind: 'the centre piece: the top half, hub on the bottom edge, nothing behind it' });
  if (g.rim) for (const s of STATES) p.body[s].blit(s === 'night' ? night(g.rim) : g.rim, g.full.ox, g.full.oy);
  p.part('spokes', null, [g.cell.w, g.cell.h], { sheet: g.S, n: g.nf, cols: g.cols, lines: g.lines, at: [g.cell.ox, g.cell.oy], drive: `frame = round(deg / ${g.st}) % ${g.nf}: rim, spokes and hub drawn at each angle; ${g.w.n} spokes repeat every ${360 / g.w.n} degrees`, value: 'the wheel angle' });
  p.part('king', null, [g.K, g.K], { sheet: g.KS, n: g.turn, cols: g.kc, lines: g.kl, each: g.each, drive: `stamp j = round(deg / ${g.st}) % ${g.turn} at at_each[j], over spokes frame j % ${g.nf}: the king spoke's mark`, value: 'the wheel angle' });
  p.hit('wheel', g.full.ox, g.full.oy, g.full.w, g.full.h); p.meta.spokes = g.w.n; p.meta.stamps = g.turn; p.meta.half_angle_note = 'the shared eight-spoke keeps its own 24 and 192'; return record(p, emit);
}

// ---- levers -------------------------------------------------------------------------------------------------
// one lever seen from the helm, at its throw: the knob rides up for ahead, down for astern, the shaft
// shortens with it. style: ball (a ball knob), tee (a flat palm grip), stick (tall, slim, small knob)
const LC = [36, 116], LB = 102;
function leverFrame(sig, o) { const c = new Canvas(LC[0], LC[1]), x = 18, ky = rs(56 - sig * (o.reach || 36)), sw = o.shaft || 6, r = o.r || 10, sh = o.sr || P.CHR;
  c.rect(x - (sw >> 1), ky, sw, LB - ky, sh[2]); c.rect(x - (sw >> 1), ky, 2, LB - ky, sh[4]); c.rect(x - (sw >> 1) + sw - 2, ky, 2, LB - ky, sh[1]);
  c.rrect(x - sw, LB - 4, sw * 2, 9, 3, P.RUBBER[3]); c.rrect(x - sw, LB - 4, sw * 2 - 2, 4, 2, P.RUBBER[5]);
  if (o.style === 'tee') { c.rrect(x - 15, ky - 9, 30, 18, 7, at(o.ramp, 1)); c.rrect(x - 15, ky - 9, 28, 14, 7, at(o.ramp, 2)); c.rrect(x - 12, ky - 9, 22, 6, 3, at(o.ramp, 4)); }
  else { c.disc(x, ky, r, o.ramp, { lo: 0.12, hi: 1 }); c.rect(x - 4, ky - (r >> 1) - 1, 4, 2, at(o.ramp, 4)); }
  return c.clean(); }
const throwOf = (n, o) => Array.from({ length: n }, (_, i) => leverFrame(-1 + 2 * i / (n - 1), o));
// levers: [name, centre x, style]; base(c) draws her quadrant under them
function leverPiece(id, name, w, levers, base, o) {
  const p = new Piece(id, name, w, Object.assign({ cls: 'lever' }, o)); p.face((c, s) => { base(c, s); for (const [, x, st] of levers) { well(c, x - 5, 12, 10, 92, 4, P.GRAPH, 1); } });
  for (const [n, x, st] of levers) p.part(n, throwOf(9, st).map((f) => (p.o.nightEdge ? [f, edge(night(f), p.o.nightEdge)] : f)), LC, { at: [x - 18, 4], drive: 'frame = round((drive + 1) * 4): 0 full astern, 4 stopped, 8 full ahead', value: st.value || 'the engine order' });
  if ((o || {}).lamps) { for (const [n, x] of o.lamps) p.part(n, ['up', 'minus', 'down'].map((ic, k) => { const f = new Canvas(16, 16); f.rrect(0, 0, 16, 16, 3, [P.GREEN[3], P.AMB[6], P.RED[3]][k]); icon(f, ic, 8, 8, [P.GREEN[0], P.AMB[1], P.RED[0]][k]); return f; }), [16, 16], { at: [x - 8, 116], rows: 1, drive: 'frame 0 ahead, 1 neutral, 2 astern', value: 'the gear' }); }
  p.hit('levers', Math.round((w - Math.min(w, o && o.hitW || w)) / 2), 8, Math.min(w, o && o.hitW || w), 128);
  p.over.broken = (() => { const c = new Canvas(w, H); const x = levers[levers.length - 1][1]; c.line(x - 9, 98, x + 11, 106, 3, P.RED[2]); c.line(x + 11, 106, x + 9, 126, 2, P.BRASS[2]); return c.clean(); })();
  return p; }
const redK = { ramp: P.RED.slice(1), style: 'ball', r: 10 }, blackK = { ramp: P.RUBBER.slice(1), style: 'ball', r: 10 };
const quadrant = (ramp, b, w) => (c) => { plate(c, 6, 88, w - 12, 46, 5, ramp, b, { edge: 3 }); c.rect(10, 92, w - 23, 2, at(ramp, b + 2)); screw(c, 13, 128); screw(c, w - 15, 128); };
const LEVERS = [
  () => leverPiece('levers_red2', 'two red-knobbed engine levers on a steel quadrant', 88, [['lever_a', 28, redK], ['lever_b', 60, redK]], quadrant(M.ALLOY, 2, 88), { lamps: [['gear', 44]] }),
  () => leverPiece('levers_red3', 'three red-knobbed levers on a steel quadrant, one to each end and one for both', 112, [['lever_a', 24, redK], ['lever_b', 56, redK], ['lever_c', 88, redK]], quadrant(M.ALLOY, 2, 112), { lamps: [['gear', 40], ['gear_b', 72]] }),
  () => leverPiece('lever_side', 'one side-mounted lever with a palm grip, black box', 72, [['lever_a', 36, { ramp: P.RUBBER.slice(1), style: 'tee', shaft: 8, sr: P.GRAPH }]], (c) => { plate(c, 10, 84, 52, 52, 8, P.GRAPH, 3, { edge: 3 }); c.rect(16, 90, 38, 2, P.GRAPH[5]); screw(c, 18, 130); screw(c, 52, 130); }, { nightEdge: P.GRAPH[4], lamps: [['gear', 36]] }),
  () => leverPiece('lever_brass1', 'one old brass lever with a wooden knob', 72, [['lever_a', 36, { ramp: M.KNOBW, style: 'ball', r: 11, sr: [P.BRASS[0], P.BRASS[0], P.BRASS[2], P.BRASS[3], P.BRASS[4]] }]], (c) => { plate(c, 12, 86, 48, 48, 4, P.BRASS, 2, { edge: 2 }); screw(c, 18, 92, P.BRASS.concat(P.BRASS[4])); screw(c, 52, 92, P.BRASS.concat(P.BRASS[4])); screw(c, 18, 128, P.BRASS.concat(P.BRASS[4])); screw(c, 52, 128, P.BRASS.concat(P.BRASS[4])); }, { lamps: [['gear', 36]] }),
  () => leverPiece('lever_red1', 'one steel lever with a red ball, on a grey box', 72, [['lever_a', 36, { ramp: M.RUSTR, style: 'ball', r: 11 }]], (c) => { plate(c, 10, 86, 52, 48, 5, M.STEELG, 2, { edge: 3 }); c.rect(16, 90, 38, 2, M.STEELG[4]); screw(c, 18, 128); screw(c, 52, 128); }, { lamps: [['gear', 36]] }),
  () => leverPiece('lever_cord1', 'one galvanised lever, its grip served in line', 72, [['lever_a', 36, { ramp: M.ROPE, style: 'ball', r: 12, sr: [P.STEEL[0], P.STEEL[1], P.STEEL[2], P.STEEL[3], P.STEEL[4]] }]], (c) => { plate(c, 10, 88, 52, 46, 2, M.OILED, 3, { edge: 2 }); screw(c, 17, 95); screw(c, 53, 95); screw(c, 17, 128); screw(c, 53, 128); }, { nightEdge: P.GRAPH[4], lamps: [['gear', 36]] }),
  () => leverPiece('lever_white1', 'one chrome lever with a white ball, on a white box', 72, [['lever_a', 36, { ramp: P.WHT, style: 'ball', r: 11 }]], (c) => { plate(c, 10, 86, 52, 48, 12, M.GEL, 3, { edge: 3 }); c.rect(18, 90, 34, 2, M.GEL[6]); }, { lamps: [['gear', 36]] }),
  () => leverPiece('levers_sticks4', 'four tall sticks: two throttles, two shifts', 120, [['shift_a', 20, { ramp: P.RED.slice(1), r: 7, shaft: 4, reach: 30 }], ['shift_b', 46, { ramp: P.RED.slice(1), r: 7, shaft: 4, reach: 30 }], ['throttle_a', 74, { ramp: P.CHR, r: 8, shaft: 5, reach: 40 }], ['throttle_b', 100, { ramp: P.CHR, r: 8, shaft: 5, reach: 40 }]], (c) => { plate(c, 4, 90, 112, 44, 6, M.BLACKG, 2, { edge: 2 }); c.rect(8, 93, 102, 2, M.BLACKG[5]); screw(c, 12, 128); screw(c, 106, 128); c.rect(58, 96, 3, 34, M.BLACKG[0]); }),
  () => leverPiece('levers_chrome2', 'two chrome levers with black palm grips', 88, [['lever_a', 26, { ramp: P.RUBBER.slice(1), style: 'tee', shaft: 7 }], ['lever_b', 62, { ramp: P.RUBBER.slice(1), style: 'tee', shaft: 7 }]], (c) => { plate(c, 6, 90, 76, 44, 10, P.CHR, 3, { edge: 3 }); c.rect(14, 94, 58, 2, P.CHR[5]); }, { lamps: [['gear', 44]] }),
];

// ---- a small rev counter: the speed log's case and ticks, the rev counter's own sign and red zone --------------------
function smallTach(emit) {
  let S0; const J = bare('speed', (n, q) => { S0 = q; return emit(n, q); }), rd = (n) => readCanvas(path.join(SHARED, 'sheets', n + '_body.png')), T = rd('tach'), c = S0.copy(); J.id = 'helm_piece.tach_small'; J.name = 'a small rev counter'; J.kind = 'the speed log with the rev counter sign and red zone'; J.reads = 'needle against the ticks, red zone at the top end, engine symbol on the face'; delete J.bare_of;
  for (let s = 0; s < 4; s++) { const o = s * 88, t = s * 112, face = T.get(t + 56, 105), red = T.get(t + 97, 68); c.rect(o + 36, 80, 16, 11, face);
    for (let y = 0; y < 11; y++) for (let x = 0; x < 14; x++) { const q = T.get(t + 49 + x, 85 + y); if (q >= 0) c.rect(o + 37 + x, 80 + y, 1, 1, q); }
    for (let y = -31; y <= 31; y++) for (let x = -31; x <= 31; x++) { const d = Math.sqrt(x * x + y * y), a = Math.atan2(x, -y) * 180 / Math.PI; if (d >= 27.5 && d < 30.5 && a >= 82 && a <= 121) c.rect(o + 44 + x, 70 + y, 1, 1, red); } }
  J.body.sheet = emit('tach_small_body', c.clean()); return J; }

// ---- the old hull's red breakers: the shared rockers, their caps red ------------------------------------------
function breakers(emit) {
  const J = bare('switches', emit), up = (s) => path.join(SHARED, s.replace('../../../helm-instruments/', '')); J.id = 'helm_piece.breakers_red'; J.name = 'eight red breakers in a painted box'; J.bare_of = undefined; delete J.bare_of; J.kind = 'as the shared switches, sockets and frames alike, the rocker caps red';
  const q = J.parts[0], src = readCanvas(up(q.sheet)), t = new Map([[P.RUBBER[4], M.RUSTR[2]], [P.RUBBER[3], M.RUSTR[1]], [P.RUBBER[1], M.RUSTR[0]], [P.RUBBER[5], P.RED[3]], [P.GRAPH[3], P.RED[3]]]);
  const o = src.map((c, x) => ((x % q.cell[0]) >= 20 && t.has(c) ? t.get(c) : c)); q.sheet = emit('breakers_red_rocker', o.clean()); return J; }

// ---- the phone's switch keys: four keys, each a whole 72 px touch target ---------------------------------------
const KEYS = ['anchor', 'nav', 'deck', 'spot', 'cabin', 'bilge', 'horn', 'wipe'];
function phoneSwitches() {
  const p = new Piece('switches_phone', 'four large rocker keys for a phone', 144, { cls: 'switch', kind: 'phone only: four 72 x 72 keys in place of the eight rockers' });
  p.face((c) => { for (const [x, y] of [[0, 0], [72, 0], [0, 72], [72, 72]]) { well(c, x + 3, y + 3, 66, 66, 8, P.GRAPH, 1); } });
  const fr = [], idx = {}; for (const k of KEYS) for (const on of [0, 1]) { idx[k + ':' + (on ? 'on' : 'off')] = fr.length; const d = [0, 1].map((n) => { const c = new Canvas(72, 72), g = P.GRAPH, up = on ? 0 : 1; c.rrect(8, 8, 56, 56, 6, g[1]); c.rrect(8, 8 + (on ? 2 : 0), 56, 52, 6, g[on ? 2 : 3]); c.rect(12, on ? 58 : 8, 48, 2, g[on ? 3 : 5]); const lens = on ? (n ? P.AMB[6] : P.CHR[4]) : (n ? P.AMB[2] : g[1]), ink = on ? P.GRAPH[0] : (n ? P.AMB[4] : P.CHR[2]); c.rrect(17, 15, 38, 38, 5, lens); icon(c, k, 36, 34, ink, 3); return c.clean(); }); fr.push(d); }
  p.part('key', fr, [72, 72], { index: idx, sockets: [[0, 0], [72, 0], [0, 72], [72, 72]], drive: 'the frame named <switch>:off or :on at sockets[i]; the hand never lands on a smaller target', value: 'switch state' });
  for (let i = 0; i < 4; i++) p.hit('key_' + i, (i & 1) * 72, (i >> 1) * 72, 72, 72); p.over.broken = (() => { const c = new Canvas(144, 144); crack(c, 20, 80, 66, 130, 5, P.GRAPH[0], P.GRAPH[5]); return c; })(); p.meta.note = 'the pictograms are the shared nine-pixel ones at three times, whole numbers only'; return p;
}

// ---- proposals: new kinds the hulls carry and the game does not place yet -----------------------------------------
const lampFrames = (r, on, dark, ic) => { const f = new Canvas(2 * r + 1, 2 * r + 1); f.circle(r, r, r, on); if (ic) icon(f, ic, r, r, dark); return f; };
function lampBank(id, name, w, cols, rows, icons, o) {
  const p = new Piece(id, name, w, Object.assign({ proposal: true }, o)), ramp = o.ramp || P.GRAPH, r = 9, X = (i) => rs(8 + (w - 16) * (i + 0.5) / cols), Y = (j) => rs(18 + (108) * (j + 0.5) / rows), pos = [];
  p.face((c) => { plate(c, 4, 10, w - 8, 124, 5, ramp, o.b || 2, { edge: 2 }); for (let j = 0; j < rows; j++) for (let i = 0; i < cols; i++) { c.disc(X(i), Y(j), r + 2, P.CHR, { ri: r, lo: 0.2, hi: 0.9 }); c.circle(X(i), Y(j), r, P.GREEN[1]); icon(c, icons[(j * cols + i) % icons.length], X(i), Y(j), P.GREEN[0]); pos.push([X(i) - r, Y(j) - r]); } screw(c, 11, 16); screw(c, w - 13, 128); });
  p.part('lit', [...new Set(icons)].map((ic) => lampFrames(r, o.on || P.GREEN[3], P.GREEN[0], ic)), [19, 19], { rows: 1, sockets: pos.slice(0, cols * rows), drive: 'one lit lens a socket', value: o.value }); p.hit('bank', 4, 10, w - 8, 124);
  p.over.broken = (() => { const c = new Canvas(w, H); crack(c, 10, 30, w - 12, 90, 9, P.RUBBER[0], P.CHR[2]); return c; })(); return p;
}
function sonar() {
  const p = new Piece('sonar', 'fish sonar: a ring picture of the water round her', 112, { proposal: true }), cx = 56, cy = 60;
  const face = (c, n) => { c.circle(cx, cy, 40, P.SEA[0]); c.ring(cx, cy, 28, 26, P.SEA[2]); c.ring(cx, cy, 15, 13, P.SEA[2]); c.poly([[cx, cy - 6], [cx + 4, cy + 5], [cx - 4, cy + 5]], P.ECHO[3]); };
  p.face((c) => { plate(c, 4, 8, 104, 128, 6, P.GRAPH, 2); well(c, 12, 16, 88, 88, 8, P.GRAPH, 1); face(c); c.disc(28, 120, 9, P.RUBBER.slice(1)); c.rect(27, 112, 3, 8, P.CHR[5]); c.disc(54, 120, 9, P.RUBBER.slice(1)); c.rect(53, 112, 3, 8, P.CHR[5]); for (let i = 0; i < 3; i++) c.rrect(72 + i * 11, 115, 8, 10, 2, P.GRAPH[4]); });
  p.glow((c, s) => { if (s === 'night') face(c); });
  const fr = [], N = 24; for (let i = 0; i < N; i++) { const f = new Canvas(81, 81), a = i * 15 * Math.PI / 180; for (let y = 0; y < 81; y++) for (let x = 0; x < 81; x++) { const dx = x - 40, dy = y - 40, d = Math.hypot(dx, dy); if (d > 38 || d < 8) continue; let b = (Math.atan2(dx, -dy) - a) / Math.PI * 180; b = ((b % 360) + 360) % 360; if (b > 345) f.a[y * 81 + x] = P.SEA[2]; const s1 = Math.hypot(dx - 17, (dy + 14) * 1.5), s2 = Math.hypot(dx + 20, (dy - 12) * 1.3); if (s1 < 9) f.a[y * 81 + x] = s1 < 4 ? P.ECHO[5] : s1 < 7 ? P.ECHO[3] : P.ECHO[2]; if (s2 < 6) f.a[y * 81 + x] = s2 < 3 ? P.ECHO[3] : P.ECHO[1]; } fr.push(f.clean()); }
  p.part('sweep', fr, [81, 81], { at: [16, 20], rows: 1, drive: 'frame = the sweep, 15 degrees each', value: 'the sonar beam; the schools are samples, the game would draw its own' }); p.hit('screen', 12, 16, 88, 88); p.over.broken = (() => { const c = new Canvas(112, H); c.circle(cx, cy, 40, P.SEA[0]); crack(c, 24, 34, 90, 88, 21, P.RUBBER[0], P.POP[9]); return c; })(); return p;
}
function roundRadar() {
  const p = new Piece('radar_round', 'a round sealed radar under a hood', 112, { proposal: true }), cx = 56, cy = 58;
  const tube = (c) => { c.circle(cx, cy, 40, P.PHO[1]); c.ring(cx, cy, 27, 25, P.PHO[2]); c.ring(cx, cy, 14, 12, P.PHO[2]); };
  p.face((c) => { c.disc(cx, cy, 50, M.STONE, { lo: 0.1, hi: 1 }); c.disc(cx, cy, 45, P.RUBBER.slice(1), { ri: 40, bowl: true }); tube(c); plate(c, 22, 108, 68, 26, 8, M.STONE, 2); for (const x of [36, 56, 76]) { c.disc(x, 121, 8, P.RUBBER.slice(1)); c.rect(x - 1, 114, 3, 7, P.CHR[5]); } });
  p.glow((c, s) => { if (s === 'night') tube(c); });
  const fr = []; for (let i = 0; i < 24; i++) { const f = new Canvas(81, 81), a = i * 15 * Math.PI / 180; f.line(40, 40, 40 + Math.sin(a) * 37, 40 - Math.cos(a) * 37, 2, P.PHO[5]); f.rrect(56, 20, 6, 5, 2, P.PHO[5]); f.rrect(20, 50, 8, 5, 2, P.PHO[4]); fr.push(f.clean()); }
  p.part('sweep', fr, [81, 81], { at: [16, 18], rows: 1, drive: 'frame = the sweep, 15 degrees each', value: 'the radar' }); p.hit('screen', 12, 12, 88, 92); p.over.broken = (() => { const c = new Canvas(112, H); c.circle(cx, cy, 40, P.PHO[0]); crack(c, 28, 30, 84, 84, 4, P.RUBBER[0], P.POP[9]); return c; })(); return p;
}
function orangeRadio() {
  const p = new Piece('radio_orange', 'the waterproof orange radio, mic on its hook', 88, { proposal: true });
  p.face((c) => { plate(c, 8, 14, 72, 70, 8, M.SAFE, 2, { edge: 3 }); c.rect(14, 18, 58, 2, M.SAFE[4]); for (let i = 0; i < 5; i++) c.rect(16, 28 + i * 7, 26, 3, M.SAFE[0]); c.disc(60, 42, 11, P.RUBBER.slice(1)); c.rect(59, 32, 3, 9, P.CHR[5]); c.circle(60, 66, 4, P.RED[1]); c.circle(48, 66, 4, P.GREEN[1]); c.rrect(16, 92, 20, 34, 5, P.RUBBER[3]); c.rrect(16, 92, 17, 30, 5, P.RUBBER[4]); c.rect(20, 98, 9, 2, P.RUBBER[1]); c.rect(20, 103, 9, 2, P.RUBBER[1]); for (let i = 0; i < 6; i++) { c.rect(40 + (i & 1) * 4, 96 + i * 5, 12, 3, P.RUBBER[4]); } });
  p.part('lamps', [lampFrames(4, P.RED[3]), lampFrames(4, P.GREEN[3])], [9, 9], { rows: 1, sockets: [[56, 62], [44, 62]], drive: '0 sending, 1 hearing', value: 'radio state' }); p.hit('radio', 8, 14, 72, 112); p.over.broken = (() => { const c = new Canvas(88, H); crack(c, 14, 24, 70, 74, 3, M.SAFE[0], M.SAFE[4]); return c; })(); return p;
}
function control(id, name, ic, o) {   // a deck machine's box: one red-ball handle, a pressure gauge, a lamp
  const p = new Piece(id, name, 88, { proposal: true, cls: 'lever' }), R = o.ramp, b = o.b;
  p.face((c) => { plate(c, 6, 10, 76, 126, 5, R, b, { edge: 3 }); well(c, 22, 20, 12, 88, 5, P.GRAPH, 1); c.disc(60, 34, 16, P.CHR, { ri: 13, lo: 0.2, hi: 0.9 }); c.circle(60, 34, 13, P.RUBBER[1]); for (const a of [-120, -60, 0, 60, 120]) { const s = a * Math.PI / 180; c.line(60 + Math.sin(s) * 9, 34 - Math.cos(s) * 9, 60 + Math.sin(s) * 12, 34 - Math.cos(s) * 12, 2, a > 90 ? P.RED[3] : P.CHR[4]); } icon(c, ic, 60, 76, at(R, b > 2 ? 0 : 5), 2); c.disc(60, 108, 9, P.CHR, { ri: 7, lo: 0.2, hi: 0.9 }); c.circle(60, 108, 7, P.AMB[2]); screw(c, 13, 17); screw(c, 74, 129); });
  p.part('lever_a', throwOf(9, redK).map((f) => f.crop(0, 0, 36, 116)), LC, { at: [10, 8], drive: 'frame = round((order + 1) * 4)', value: o.value }); p.part('lamp', [lampFrames(7, P.AMB[6])], [15, 15], { at: [53, 101], rows: 1, drive: 'lit while the pump runs', value: o.value });
  p.part('needle', Array.from({ length: 9 }, (_, i) => { const f = new Canvas(27, 27), a = (-120 + 30 * i) * Math.PI / 180; f.line(13, 13, 13 + Math.sin(a) * 9, 13 - Math.cos(a) * 9, 3, P.POP[0]); f.circle(13, 13, 2, P.CHR[3]); return f; }), [27, 27], { at: [47, 21], drive: 'frame = round(pressure * 8)', value: o.value });
  p.hit('lever', 6, 10, 76, 126); p.over.broken = (() => { const c = new Canvas(88, H); crack(c, 48, 26, 74, 46, 3, P.RUBBER[0], P.POP[9]); c.rect(44, 118, 3, 16, P.BRASS[0]); return c; })(); return p;
}
const EXTRA = [phoneSwitches, sonar, roundRadar, orangeRadio,
  () => control('dredge_winch', 'the dredge winch: haul, hold and let go', 'winch', { ramp: M.STEELG, b: 2, value: 'the dredge winch' }),
  () => control('tow_hook', 'the towing winch and hook release', 'hauler', { ramp: M.OCHRE, b: 3, value: 'the tow line' }),
  () => control('bow_ramp', 'the bow ramp: up, hold and down', 'down', { ramp: M.OCHRE, b: 4, value: 'the bow ramp' }),
  () => lampBank('cargo_lamps', 'the cargo tanks: one lamp a tank, port and starboard', 112, 4, 4, ['water'], { ramp: M.ALLOY, b: 2, value: 'which tanks are open or full' }),
  () => lampBank('panel_lamps', 'the light panel: navigation, deck and hold lights', 88, 3, 4, ['nav', 'deck', 'cabin'], { ramp: M.JOIN, b: 3, on: P.AMB[6], value: 'which lights burn' }),
  () => lampBank('tank_pumps', 'the live tanks: a lamp for each pump', 64, 2, 4, ['water'], { ramp: M.ALLOY, b: 3, value: 'the live-tank pumps' }),
];
module.exports = { STATES, H, IDS, SHARED, ICONS, icon, Piece, record, bare, bareCell, PLATES, wheelPiece, LEVERS, EXTRA, breakers, smallTach, night, leverFrame, CLASSOF };

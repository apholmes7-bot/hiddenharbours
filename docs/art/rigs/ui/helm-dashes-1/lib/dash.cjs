'use strict';
// dash: turns one dash's drawing (dashes/*.cjs) into its sheets and its JSON record.
const { P, M, Canvas, NIGHT, LAMP1, LAMP2, WETMAP, admit, hx, hex, lcg } = require('./px.cjs');
const { at } = require('./mat.cjs');
const H = 144, PAD = 64;
const TODAY = ['Cap', 'Switches', 'Tach', 'SounderPlate', 'RadarPlate', 'Wheel', 'Compass', 'GpsPlate', 'Fuel', 'Drive', 'WindDial', 'WindSpeed', 'SpeedLog'];

// ---- slots ------------------------------------------------------------------------------------------------
const slot = (kind, piece, w, plate, touch) => (o) => Object.assign({ kind, piece, w, plate, touch: !!touch }, o || {});
const S = {
  sw: slot('Switches', 'switches_bare', 112, 112, 0), tach: slot('Tach', 'tach_bare', 112, 112), tach2: slot('Tach', 'tach_twin_bare', 88, 88), fuel: slot('Fuel', 'fuel_bare', 88, 88),
  sound: slot('SounderPlate', 'sounder_bare', 112, 112, 1), radar: slot('RadarPlate', 'radar_bare', 112, 112, 1), plot: slot('GpsPlate', 'plotter_bare', 120, 120, 1),
  comp: slot('Compass', 'compass_bare', 112, 112, 1), compw: slot('Compass', 'compass_white_bare', 112, 112, 1),
  lever: slot('Drive', 'lever_bare', 120, 120, 1), wind: slot('WindDial', 'wind_bare', 112, 112), winds: slot('WindSpeed', 'wind_speed_bare', 88, 88), speed: slot('SpeedLog', 'speed_bare', 88, 88),
  loran: slot('new:Loran', 'loran_bare', 120, 120, 1), chart: slot('new:PaperChart', 'paper_chart_bare', 112, 112), auto: slot('new:Autopilot', 'autopilot_bare', 112, 112, 1), vhf: slot('new:Radio', 'vhf_bare', 112, 112, 1), temp: slot('new:TempOil', 'temp_oil_bare', 64, 64), warn: slot('new:WarnLamps', 'warn_lamps_bare', 64, 64), tanks: slot('new:Tanks', 'tanks_bare', 64, 64), haul: slot('new:Hauler', 'hauler_bare', 88, 88, 1), winch: slot('new:Winch', 'winch_bare', 112, 112, 1), tele: slot('new:Telegraph', 'telegraph_bare', 88, 88, 1),
  keys: slot('Switches', 'switches_phone', 144, 0, 1),
};
const drive = (piece, w, o) => Object.assign({ kind: 'Drive', piece, w, plate: w >= 120 ? 120 : w >= 112 ? 112 : w >= 88 ? 88 : 64, touch: true }, o || {});
const lever = (o) => S.lever(Object.assign({ gear: 'gear_bare' }, o || {}));
const neu = (kind, piece, w, o) => Object.assign({ kind: 'new:' + kind, piece, w, plate: w, touch: true, proposal: true }, o || {});
const gap = (w) => ({ kind: 'Gap', w, plate: 0 });
const none = (s) => Object.assign({}, s, { piece: null });

// ---- lamps --------------------------------------------------------------------------------------------------
// a lamp is a small shaded fitting: hood (under the brow), stalk (a bent arm), strip (a shaded tube)
function lampBody(c, l, on) {
  const x = l.x, y = l.y, r = l.ramp || P.BRASS, g = on ? P.AMB[8] : P.AMB[3], w = l.w || 26;
  if (l.k === 'strip') { c.rrect(x - (w >> 1), y, w, 6, 2, at(r, 2)); c.rect(x - (w >> 1) + 2, y, w - 4, 2, at(r, 4)); c.rect(x - (w >> 1) + 3, y + 4, w - 6, 2, g); return; }
  if (l.k === 'stalk') { c.line(x + 14, y + 20, x + 14, y + 6, 3, at(r, 1)); c.line(x + 14, y + 6, x + 4, y + 2, 3, at(r, 2)); }
  c.poly([[x - 7, y], [x + 7, y], [x + 13, y + 9], [x - 13, y + 9]], at(r, 2)); c.poly([[x - 7, y], [x - 1, y], [x - 5, y + 9], [x - 13, y + 9]], at(r, 4)); c.poly([[x + 4, y], [x + 7, y], [x + 13, y + 9], [x + 8, y + 9]], at(r, 0)); c.rect(x - 10, y + 9, 20, 3, g); if (on) c.rect(x - 7, y + 9, 14, 2, P.AMB[7]);
}
function dark(c, lamps, all) {   // the board after dark, warm where a lamp reaches, in two flat steps
  const E = lamps.map((l) => ({ x: l.x + (c.ox || 0), y: l.y + 8, a: l.rx || 110, b: l.ry || 84 }));
  return c.map((q, x, y) => { let t = all ? 1 : 2; for (const e of E) { const yy = y - e.y; if (yy < 0) continue; const u = (Math.floor(x / 2) * 2 + 1 - e.x) / e.a, v = (Math.floor(yy / 2) * 2) / e.b, d = u * u + v * v; if (d <= 0.36) t = 0; else if (d <= 1 && t > 1) t = 1; } const T = t === 0 ? LAMP1 : t === 1 ? LAMP2 : NIGHT; const n = T.get(q); if (n == null) throw new Error('no night tone for ' + hex(q)); return n; });
}
function wet(c, seed, y0) {   // spray: the board one step down its own ramp, with a few flat runs of water on it
  const r = lcg(seed || 77), o = c.map((q) => (WETMAP.has(q) ? WETMAP.get(q) : q)), n = Math.round(c.w / 46), s = o.ox; o.ox = 0;
  for (let i = 0; i < n; i++) { const x = Math.floor((i + r()) * c.w / n), y = Math.floor((y0 || 10) + r() * (c.h - 40)), h = 9 + Math.floor(r() * 5) * 4, w = 4 + Math.floor(r() * 2) * 2; if (o.get(x, y) < 0 || o.get(x + w, y + h + 3) < 0 || o.get(x + w, y) < 0) continue; o.rect(x + 1, y, w - 2, h, P.WATER[1]); o.rrect(x, y + h - 5, w, 7, 2, P.WATER[1]); o.rect(x + 1, y + h - 3, 2, 3, P.WATER[3]); }
  o.ox = s; return o;
}

// ---- trim: the paint's own colours -----------------------------------------------------------------------------
const four = (r) => { const q = r.map((h) => (typeof h === 'string' ? hx(h) : h)), n = q.length; return n >= 5 ? [q[Math.floor(n * 0.2)], q[Math.floor(n * 0.42)], q[Math.floor(n * 0.62)], q[Math.floor(n * 0.82)]] : [q[0], q[Math.min(1, n - 1)], q[Math.min(1, n - 1)], q[n - 1]]; };

function render(spec, emit, forget) {
  const n = spec.no, id = spec.file || String(n).replace('.5', 'b').padStart(n % 1 ? 3 : 2, '0') + '_' + spec.id, sts = ['day', 'night', 'off', 'broken'].concat(spec.open && !spec.dry ? ['wet', 'wet_night'] : []), kind = spec.kind || 'band';
  const J = { schema: 'hh.helm-dash/1', id: 'helm_dash.' + spec.id, no: n, name: spec.name, kind, hulls: spec.hulls, places: spec.places || null, open: !!spec.open, facts: spec.facts || {}, tells: spec.tells };
  if (spec.paint) J.paint = spec.paint;
  // the paints
  const table = {}; let T = null; if (spec.paints) { for (const [k, r] of Object.entries(spec.paints())) { const f = four(r); f.forEach(admit); table[k] = { day: f.map(hex), night: f.map((c) => hex(NIGHT.get(c))), lamp1: f.map((c) => hex(LAMP1.get(c))), lamp2: f.map((c) => hex(LAMP2.get(c))) }; } T = four(Object.values(spec.paints())[0]); }
  const cv = (w, h, ox) => { const c = new Canvas(w, h); c.ox = ox || 0; return c; };
  const inState = (s, w, h, ox, paint, broken, lamps, warm) => { let c = cv(w, h, ox); paint(c); if (s === 'broken' && broken) broken(c); if (s.startsWith('wet')) { c = wet(c, n * 101 + w, 10); c.ox = ox || 0; } c.clean(); const nt = s === 'night' || s === 'wet_night'; if (nt) { c = dark(c, lamps, warm); c.ox = ox || 0; } for (const l of lamps) lampBody(c, l, nt); return c.clean(); };
  const stack = (name, w, h, ox, paint, broken, lamps) => { const S0 = new Canvas(w, h * sts.length); sts.forEach((s, i) => S0.blit(inState(s, w, h, ox, paint, broken, lamps || []), 0, i * h)); return { sheet: emit(id + '_' + name, S0), cell: [w, h], states: sts }; };
  const trimOf = (name, w, h, draw, lamps) => { const c = cv(w, h, 0); draw(c, T); c.clean(); let y0 = h, y1 = 0, x0 = w, x1 = 0; for (let i = 0; i < c.a.length; i++) if (c.a[i] >= 0) { const y = (i / w) | 0, x = i % w; y0 = Math.min(y0, y); y1 = Math.max(y1, y + 1); x0 = Math.min(x0, x); x1 = Math.max(x1, x + 1); } const cw = x1 - x0, ch = y1 - y0, nt = dark(c, lamps), S1 = new Canvas(cw, ch * 2); S1.blit(c, 0, 0, x0, y0, cw, ch); S1.blit(nt, 0, ch, x0, y0, cw, ch); return { sheet: emit(id + '_' + name, S1), cell: [cw, ch], at: [x0, y0], states: ['day', 'night'] }; };
  // a layer of its own over the panel, day and night: the things on the ledge (warm: a lamp's far reach at least)
  const layerOf = (name, draw, lamps, warm) => { const c = cv(1280, 144, 0); draw(c); c.clean(); const nt = dark(c, lamps, warm).clean(), w = c.w; let x0 = w, x1 = 0, y0 = 144, y1 = 0; for (let i = 0; i < c.a.length; i++) if (c.a[i] >= 0) { const y = (i / w) | 0, x = i % w; x0 = Math.min(x0, x); x1 = Math.max(x1, x + 1); y0 = Math.min(y0, y); y1 = Math.max(y1, y + 1); } const cw = x1 - x0, ch = y1 - y0, o = new Canvas(cw, ch * 2); o.blit(c, 0, 0, x0, y0, cw, ch); o.blit(nt, 0, ch, x0, y0, cw, ch); return { sheet: emit(id + '_' + name, o), cell: [cw, ch], at: [x0, y0], states: ['day', 'night'] }; };
  if (spec.paints) J.trim = { default: Object.keys(table)[0], note: 'the sheet wears the default paint; for another, swap the four colours of each row for hers, step for step', paints: table };
  if (kind === 'stern') {
    J.tiller = spec.tiller; J.stern = stack('stern', 384, 96, 0, spec.stern, spec.broken, []); J.stern.at = [0, 160]; J.stern.pivot = spec.pivot; J.stern.canvas = [384, 256]; if (spec.trim) J.stern.trim = trimOf('trim', 384, 96, spec.trim, []); J.lists = spec.lists; return finish(); }
  if (kind === 'card') { const [w, h] = spec.size; J.card = stack('card', w, h, 0, spec.card, spec.broken, spec.lamps || []); if (spec.trim) J.card.trim = trimOf('trim', w, h, spec.trim, spec.lamps || []); if (spec.front) J.card.front = stack('front', w, h, 0, spec.front, null, []).sheet; J.proposal = !!spec.proposal; J.lists = spec.lists; return finish(); }
  const base = (c) => { for (let x = -64; x < 0; x += 64) spec.side(c, x, 64, -1); for (let x = 0; x < 640; x += 64) spec.side(c, x, 64, -1); for (let x = 640; x < 1344; x += 64) spec.side(c, x, 64, 1); };
  const lampsOf = (v) => (typeof spec.lamps === 'function' ? spec.lamps(v) : spec.lamps || []);
  const doPanel = (name, v) => { const lm = lampsOf(v), full = new Canvas(1280, 144 * sts.length); let cls = null;
    sts.forEach((s, i) => { const c = inState(s, 1280, 144, 0, (c) => { base(c); spec.panel(c, v || {}); }, spec.broken && ((c) => spec.broken(c, v || {})), lm); if (i === 0) cls = c; full.blit(c, 0, i * 144); });
    const o = { sheet: emit(id + '_' + name, full), cell: [1280, 144], states: sts }; forget.classes[id + '_' + name] = cls; if (spec.trim) o.trim = trimOf(name.replace('panel', 'trim'), 1280, 144, (c, t) => spec.trim(c, t, v || {}), lm); return o; };
  if (spec.variants) { const by = {}; J.variants = []; const sills = [], SK = {}; 
    for (const v of spec.variants) { const key = v.len || 'panel'; if (!by[key]) by[key] = doPanel(v.len ? 'panel_' + v.len : 'panel', v); let si; if (spec.sill) { const sk = v.sillKey; if (SK[sk] == null) { SK[sk] = sills.length; sills.push(v); } si = SK[sk] + 1; } J.variants.push({ id: v.id, hulls: v.hulls, length: v.len, panes: v.panes, panel: by[key], sill: si, lists: v.lists ? v.lists : undefined }); }
    J.panel = Object.values(by)[0]; if (spec.sill) { J.sills = {}; for (const v of sills) J.sills[v.sillKey] = { sheet: emit(id + '_sill_' + v.sillKey, stackSill(v)), cell: [1280, 8], states: sts }; for (const v of J.variants) v.sill = J.sills[sills[v.sill - 1].sillKey]; }
  } else J.panel = doPanel('panel', null);
  // the line in her hull's own colour: drawn in white and greys, multiplied by the hull's stripe when shown
  if (spec.line) J.line = Object.assign(layerOf('line', spec.line, lampsOf(), false), { ramp: spec.lineRamp, shows: spec.lineShows });
  // what stands on the ledge: the neutral things, and a neighbour's own on his boat alone
  if (spec.ledge) { const lm = spec.ledgeLamps || lampsOf(); J.ledge = layerOf('ledge', (c) => spec.ledge(c, null), lm, true); if (spec.owner) J.owned = Object.assign({ owner: spec.owner }, layerOf('ledge_own', (c) => spec.ledge(c, spec.owner), lm, true)); }
  function stackSill(v) { const o = new Canvas(1280, 8 * sts.length); sts.forEach((s, i) => { let c = cv(1280, 8, 0); spec.sill(c, v); if (s.startsWith('wet')) c = c.map((q) => WETMAP.get(q)); c.clean(); if (s === 'night' || s === 'wet_night') c = dark(c, []); o.blit(c, 0, i * 8); if (i === 0) forget.classes[id + '_sill_' + v.sillKey] = c; }); return o; }
  
  // side tile: left then right; caps: left then right
  { const c = new Canvas(128, 144 * sts.length); sts.forEach((s, i) => { for (const [k, d] of [[0, -1], [1, 1]]) c.blit(inState(s === 'broken' ? 'off' : s, 64, 144, 0, (q) => spec.side(q, 0, 64, d), null, []), k * 64, i * 144); }); J.tile = { sheet: emit(id + '_tile', c), cell: [64, 144], states: sts, note: 'left cell repeats to port of the panel, right cell to starboard' }; }
  { const c = new Canvas(32, 144 * sts.length); sts.forEach((s, i) => { for (const [k, d] of [[0, -1], [1, 1]]) c.blit(inState(s === 'broken' ? 'off' : s, 16, 144, 0, (q) => { q.as('cheek', () => spec.cap(q, d)); }, null, []), k * 16, i * 144); }); J.caps = { sheet: emit(id + '_caps', c), cell: [16, 144], states: sts }; }
  { // plates: seat (behind a fitted instrument) and blank (in its place), 64, 88, 112 and 120 wide
    const ws = [64, 88, 112, 120], cells = {}, c = new Canvas(ws.reduce((a, b) => a + b, 0) * 2, 144 * 3); let x = 0; for (const t of ['blank', 'seat']) for (const w of ws) { cells[t + '_' + w] = [x, 0]; ['day', 'night', 'broken'].forEach((s, i) => c.blit(inState(s, w, 144, 0, (q) => spec.plate(q, w, t), (q) => (t === 'blank' && spec.plateBroken ? spec.plateBroken(q, w) : null), [], true), x, i * 144)); x += w; }
    J.plates = { sheet: emit(id + '_plates', c), cells, height: 144, states: ['day', 'night', 'broken'], note: 'off shows the day cell. blank_<w>: nothing fitted there. seat_<w>: drawn under a fitted instrument whose slot says seat' }; }
  J.wheel = spec.wheel; if (spec.proposal) J.proposal = true; J.lists = spec.lists || (J.variants && J.variants[0].lists); return finish();
  function finish() { J.phone_drops = spec.drops || []; J.damage = spec.damage; if (spec.note) J.note = spec.note; return J; }
}
module.exports = { render, S, slot, drive, lever, neu, gap, none, TODAY, four, lampBody, H };

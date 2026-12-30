// compose: one drawing order for a dash, shared by the page, the contact sheets and the checks.
// It returns a list of cells to copy: { sheet, sx, sy, w, h, dx, dy, cls }. Nothing is scaled or turned.
(function (root) {
  'use strict';
  var ROW = { day: 0, night: 1, off: 2, broken: 3, wet: 4, wet_night: 5 };
  var LEAN = 4;
  function pieceState(s) { return s === 'wet' ? 'day' : s === 'wet_night' ? 'night' : s; }
  function mod(a, n) { return ((a % n) + n) % n; }
  // which frame each part shows; v: {rpm, fuel, speed, wind, windDeg, heading, deg, drive, clock, lowFuel}
  function frames(p, st, v, slot) {
    var out = [], night = st === 'night', live = st === 'day' || night, id = p.id.replace('helm_piece.', '').replace('_bare', '');
    var put = function (part, i, at) { out.push([part, i, at]); };
    (p.parts || []).forEach(function (q) {
      var n = q.name, N = q.frames, f = function (t) { return Math.max(0, Math.min(N - 1, Math.floor(t * (N - 1) + 0.5))); };
      if (n === 'spokes') { var turn = p.parts[1].frames; put(q, mod(Math.round(v.deg * turn / 360), turn) % N); return; }
      if (n === 'king') { var j = mod(Math.round(v.deg * N / 360), N); put(q, j, q.at_each[j]); return; }
      if (n === 'rocker' || n === 'key') { var bank = (slot && slot.switches) || (n === 'key' ? ['anchor', 'nav', 'deck', 'bilge'] : ['anchor', 'deck', 'nav', 'inst', 'bilge', 'wipe', 'cabin', 'horn']); q.sockets.forEach(function (s, i) { var k = bank[i] || 'cap', on = live && (v.on || {})[k]; var ix = k === 'cap' ? q.index.cap : q.index[k + ':' + (on ? 'on' : 'off')]; if (ix != null) put(q, ix, n === 'key' ? s : [s[0] + 1, s[1] + 1]); }); return; }
      if (/^needle/.test(n)) { if (st === 'broken' && (id === 'tach' || id === 'fuel' || id === 'speed' || id === 'wind_speed' || id === 'wind' || n === 'needle_stbd' || n === 'needle_temp')) return;
        if (id === 'wind') { put(q, live ? mod(Math.round(v.windDeg / 5), 72) : 36); return; } var t = !live ? (id === 'portable_tank' ? 0.7 : 0) : id === 'fuel' || id === 'portable_tank' ? v.fuel : id === 'speed' ? v.speed : id === 'wind_speed' ? v.wind : n === 'needle_temp' ? 0.5 : n === 'needle_oil' ? 0.62 : /winch|hauler|dredge|tow|ramp/.test(id) ? 0.6 : v.rpm; put(q, f(t)); return; }
      if (n === 'card') { if (st !== 'off') put(q, mod(Math.round(v.heading / 5), 72)); return; } if (n === 'card_unlit') { if (st === 'off') put(q, mod(Math.round(v.heading / 5), 72)); return; }
      if (n === 'lever_chrome' || n === 'lever_graphite') { if (n === 'lever_' + ((slot && slot.finish) || 'chrome')) put(q, f((live ? v.drive : 0) / 2 + 0.5)); return; }
      if (/^(lever|throttle|shift)_/.test(n)) { var d = live ? v.drive : 0; if (/hauler|winch|tow|ramp/.test(id)) d = live ? -1 : 0; if (n.indexOf('shift') === 0) d = d > 0.05 ? 0.8 : d < -0.05 ? -0.8 : 0; if (st === 'broken' && /_b$|_stbd$/.test(n)) d = 1; put(q, f(d / 2 + 0.5)); return; }
      if (n === 'lever') { put(q, live ? 0 : 4); return; }
      if (n === 'gear' || n === 'gear_b' || n === 'gear_lamp') { if (!live) return; var g = v.drive > 0.05 ? 0 : v.drive < -0.05 ? 2 : 1; if (n === 'gear_lamp') { put(q, g, [41, [31, 59, 87][g]]); put(q, g, [95, [31, 59, 87][g]]); } else put(q, g); return; }
      if (id === 'gear' && n === 'lit') { if (!live) return; var h = v.drive > 0.05 ? 0 : v.drive < -0.05 ? 2 : 1; put(q, h, [5, [31, 62, 93][h]]); return; }
      if (id === 'fuel' && n === 'lamp') { if (live && v.fuel < 0.13) put(q, 0); return; }
      if (id === 'warn_lamps') { if (live && v.fuel < 0.13) put(q, 5, [35, 101]); return; }
      if (id === 'tanks') { if (live) put(q, f(n === 'bar_2' ? 0.8 : v.fuel)); return; }
      if (id === 'sounder') { if (n === 'range_knob') put(q, 1); else if (n === 'screen' && live) put(q, night ? 6 : 1); else if (n === 'range_lamp' && live) put(q, 0, [91, 35]); return; }
      if (id === 'radar') { if (n === 'range_knob') put(q, 2); if (!live) return; if (n === 'sweep') put(q, mod(v.clock || 6, 48)); if (n === 'echo') { put(q, 0, [70, 30]); put(q, 2, [36, 70]); put(q, 1, [60, 46]); } if (n === 'power_lamp') put(q, 0); return; }
      if (n === 'sweep') { if (live) put(q, mod(Math.floor((v.clock || 6) / 2) + 2, N)); return; }
      if (id === 'plotter') { if (st !== 'off' && n === 'sample_chart') put(q, 0); if (live && n === 'range_pips') put(q, 3); return; }
      if (id === 'loran') { if (!live) return; if (n === 'steer_bar') put(q, 4); if (n === 'closing_bar') put(q, 5); if (n === 'memory_pip') { put(q, 0, [22, 52]); put(q, 0, [30, 52]); put(q, 1, [38, 52]); } if (n === 'fix_lamp' || n === 'power_lamp') put(q, 0); return; }
      if (id === 'autopilot') { if (n === 'course_knob') put(q, 4); if (n === 'rudder_needle') put(q, live ? f(0.5 + v.deg / 720) : 7); if (n === 'mode_lever') put(q, live ? 0 : 1); if (n === 'mode_lamp' && live) put(q, night ? 1 : 0); return; }
      if (id === 'vhf') { if (n === 'channel_knob') put(q, 9); if (n === 'mic') put(q, st === 'broken' ? 1 : 0); if (n === 'lamps' && live) { put(q, 1, [67, 79]); put(q, 2, [93, 17]); } return; }
      if (id === 'telegraph') { var o = Math.round(3 - (live ? v.drive : 0) * 3); if (n === 'handle') put(q, o); if (n === 'order_lamp' && live) { put(q, o, [15, 20 + 15 * o]); put(q, o, [55, 20 + 15 * o]); } return; }
      if (n === 'pto_lamp' || n === 'lamp') { if (live) put(q, 0); return; }
      if (n === 'lit' && q.sockets) { if (live) q.sockets.forEach(function (s, i) { if (i % 3 !== 1) put(q, i % N, s); }); return; }
      if (n === 'lamps' && q.sockets) { if (live) put(q, 1, q.sockets[1]); return; }
    }); return out;
  }
  function cell(q, i, row) { var r = (q.rows && q.rows.length === 2) ? row : 0; return [(i % q.columns) * q.cell[0], (r * q.lines_per_state + Math.floor(i / q.columns)) * q.cell[1]]; }
  function drawPiece(L, p, st, dx, dy, v, slot) {
    var k = pieceState(st), w = p.size[0], h = p.size[1], c = ROW[k], cls = p.class || 'housing';
    L.push({ sheet: p.body.sheet, sx: c * w, sy: 0, w: w, h: h, dx: dx, dy: dy, cls: cls });
    frames(p, k, v, slot).forEach(function (f) { var q = f[0], s = cell(q, f[1], k === 'night' ? 1 : 0), at = f[2] || q.at; L.push({ sheet: q.sheet, sx: s[0], sy: s[1], w: q.cell[0], h: q.cell[1], dx: dx + at[0], dy: dy + at[1], cls: cls }); });
    L.push({ sheet: p.overlay.sheet, sx: c * w, sy: 0, w: w, h: h, dx: dx, dy: dy, cls: cls });
  }
  // the slots of a list, packed outward from the wheel; x is in strip px, the strip 1280 wide
  function layout(list) {
    var out = [], x = 512, i; for (i = list.left.length - 1; i >= 0; i--) { x -= list.left[i].w; out.unshift(Object.assign({ x: x, side: 'left' }, list.left[i])); }
    x = 768; for (i = 0; i < list.right.length; i++) { out.push(Object.assign({ x: x, side: 'right' }, list.right[i])); x += list.right[i].w; } return out;
  }
  var VALUES = { rpm: 0.52, fuel: 0.7, speed: 0.55, wind: 0.35, windDeg: 220, heading: 45, deg: 15, drive: 0.5, clock: 6, on: { nav: 1, inst: 1, bilge: 1 } };
  // a tiller card: the arm at a lean, placed by its own pivot at (px, py)
  function tiller(L, p, st, px, py, v) {
    var k = pieceState(st), lean = v.lean == null ? LEAN : v.lean, arm = p.parts.filter(function (q) { return q.name === (k === 'broken' ? 'arm_broken' : 'arm'); })[0], pv = arm.pivot_each[lean], ox = px - pv[0], oy = py - pv[1], row = k === 'night' ? 1 : 0;
    var add = function (q, i, at) { var s = cell(q, i, row); L.push({ sheet: q.sheet, sx: s[0], sy: s[1], w: q.cell[0], h: q.cell[1], dx: ox + at[0], dy: oy + at[1], cls: 'lever' }); }; add(arm, lean, [0, 0]);
    if (k === 'day' || k === 'night') { var seg = p.parts.filter(function (q) { return q.name === 'throttle_seg'; })[0], n = Math.round(Math.max(0, v.drive) * 8), j; for (j = 0; j < n; j++) add(seg, lean * 8 + j, seg.at_each[lean * 8 + j]); var lam = p.parts.filter(function (q) { return q.name === 'run_lamps'; })[0]; add(lam, lean, lam.at_each[lean]); }
  }
  function trim(L, t, nt, dx, dy) { if (t) L.push({ sheet: t.sheet, sx: 0, sy: nt * t.cell[1], w: t.cell[0], h: t.cell[1], dx: dx + t.at[0], dy: dy + t.at[1], own: 1, trim: 1 }); }
  // o: { state, list, width, values, blanks, variant, caps }
  function dash(d, Q, o) {
    var P = new Proxy({}, { get: function (t, k) { return Q['helm_piece.' + k]; } });
    var L = [], st = o.state || 'day', W = o.width || 1280, v = Object.assign({}, VALUES, o.values || {}), x0 = Math.floor(W / 2) - 640, rows = d.panel ? d.panel.states.length : 9, row = ROW[st] < rows ? ROW[st] : ROW[pieceState(st)], nt = st === 'night' || st === 'wet_night' ? 1 : 0, i;
    if (d.kind === 'card') { var cd = d.card; L.push({ sheet: cd.sheet, sx: 0, sy: row * cd.cell[1], w: cd.cell[0], h: cd.cell[1], dx: 0, dy: 0, own: 1 }); trim(L, cd.trim, nt, 0, 0); (d.lists[o.list || 'now'].pieces || []).forEach(function (s) { drawPiece(L, P[s.piece], st, s.at[0], s.at[1], v, s); }); if (cd.front) L.push({ sheet: cd.front, sx: 0, sy: row * cd.cell[1], w: cd.cell[0], h: cd.cell[1], dx: 0, dy: 0, own: 1 }); return L; }
    if (d.kind === 'stern') { var b = d.stern; if (b.behind !== false) { L.push({ sheet: b.sheet, sx: 0, sy: row * b.cell[1], w: b.cell[0], h: b.cell[1], dx: 0, dy: b.at[1], own: 1 }); trim(L, b.trim, nt, 0, b.at[1]); } (d.lists[o.list || 'now'].pieces || []).forEach(function (s) { if (!o.blanks) drawPiece(L, P[s.piece], st, s.at[0], s.at[1], v, s); }); tiller(L, P[d.tiller], st, b.pivot[0], b.pivot[1], v); return L; }
    var va = d.variants && d.variants[o.variant || 0], pn = va && va.panel ? va.panel : d.panel;
    if (W > 1280) for (i = 64; i <= x0 + 63; i += 64) { L.push({ sheet: d.tile.sheet, sx: 0, sy: row * 144, w: 64, h: 144, dx: x0 - i, dy: 0, own: 1 }); L.push({ sheet: d.tile.sheet, sx: 64, sy: row * 144, w: 64, h: 144, dx: x0 + 1280 + i - 64, dy: 0, own: 1 }); }
    L.push({ sheet: pn.sheet, sx: 0, sy: row * 144, w: 1280, h: 144, dx: x0, dy: 0, own: 1 });
    if (va && va.sill) L.push({ sheet: va.sill.sheet, sx: 0, sy: row * 8, w: 1280, h: 8, dx: x0, dy: 0, own: 1 });
    trim(L, pn.trim, nt, x0, 0);
    if (d.line) { trim(L, d.line, nt, x0, 0); L[L.length - 1].trim = 0; L[L.length - 1].tint = o.hull || d.line.shows; }
    if (d.ledge) { trim(L, o.neutral || !d.owned ? d.ledge : d.owned, nt, x0, 0); L[L.length - 1].trim = 0; }
    if (o.caps !== false) { L.push({ sheet: d.caps.sheet, sx: 0, sy: row * 144, w: 16, h: 144, dx: 0, dy: 0, own: 1 }); L.push({ sheet: d.caps.sheet, sx: 16, sy: row * 144, w: 16, h: 144, dx: W - 16, dy: 0, own: 1 }); }
    var list = (va && va.lists && va.lists[o.list || 'now']) || d.lists[o.list || 'now'];
    layout(list).forEach(function (s) {
      if (s.kind === 'Cap') return; var pw = s.plate || 0, bl = !s.piece || o.blanks, px = s.x + ((s.w - pw) >> 1);
      if (pw && (bl || s.seat)) { var c = d.plates.cells[(bl ? 'blank_' : 'seat_') + pw]; if (c != null) L.push({ sheet: d.plates.sheet, sx: c[0], sy: c[1] + [0, 1, 0, 2][ROW[pieceState(st)]] * 144, w: pw, h: 144, dx: x0 + px, dy: 0, cls: bl ? 'blank' : 'housing' }); }
      if (bl) return; var p = P[s.piece], q = s.gear && P[s.gear], tw = p.size[0] + (q ? q.size[0] : 0), ax = x0 + s.x + ((s.w - tw) >> 1); drawPiece(L, p, st, ax, 0, v, s); if (q) drawPiece(L, q, st, ax + p.size[0], 0, v, s);
    });
    if (d.wheel) drawPiece(L, P[d.wheel], st, x0 + 512, 0, v, null); return L;
  }
  var api = { dash: dash, layout: layout, frames: frames, drawPiece: drawPiece, tiller: tiller, ROW: ROW, VALUES: VALUES };
  if (typeof module !== 'undefined' && module.exports) module.exports = api; else root.HelmCompose = api;
})(typeof globalThis !== 'undefined' ? globalThis : this);

/* SEA LIFE, SHELLFISH: loads after shellfishRig2.js (and seaLifePlates.js) and stands in front of Shellfish2.renderItem and
   renderHandful for the six: clam, mussel, oyster, scallop, quahog, surfclam.  Any other kind (the periwinkle) passes through
   to the old rig.  Every shell is placed by hand at 32 pixels to the metre, 2 to 5 pixels long: one clean shape, two or three
   tones, no pixel alone.
     Shellfish2.renderItem(kind, lay)       8 x 8, the ground at (4,6); four ways of lying
     Shellfish2.renderHandful(kind, v)      8 x 8, the grip at (4,4); two clutches
     SeaLifeShells.clump(kind, frame)       32 x 32, a live clump under water; two or three shells part and shut
     SeaLifeShells.sink(frame)              32 x 32, a clam's two holes narrow, become one, then nothing
     SeaLifeShells.hole(), squirt(frame)    32 x 32, the clam sign and its jet
     SeaLifeShells.sheets()                 every sheet, for the bake
   Exposes globalThis.SeaLifeShells. */
(function (root) {
  'use strict';
  const S = root.Shellfish2, K = root.SeaLifeColours, D = root.PixelDraw, CARD = K.CARD, old = { item: S.renderItem, hand: S.renderHandful };
  const KINDS = ['clam', 'mussel', 'oyster', 'scallop', 'quahog', 'surfclam'];
  // 0 to 4: the card's tones.  w, s: the scallop's white under valve and its shade.  x: the dark line of a parted shell
  const LAY = {
    clam: [['33', '11'], ['31', '31'], ['.33', '11.'], ['33.', '.11']],
    mussel: [['33', '00'], ['03', '03'], ['.33', '00.'], ['33.', '.00']],
    oyster: [['333', '.00'], ['33.', '333', '.00'], ['.33', '33.', '00.'], ['33', '33', '00']],
    scallop: [['33.', '222', '.22'], ['.33', '222', '22.'], ['ww.', 'www', '.ss'], ['333', '222', '.2.']],
    quahog: [['33.', '333', '.11'], ['.33', '333', '11.'], ['333', '111'], ['33', '33', '11']],
    surfclam: [['..33.', '.3333', '22222', '.000.'], ['.33..', '3333.', '22222', '.000.'], ['33...', '3333.', '22222', '...00'], ['..33', '3333', '2222', '000.']],
  };
  const HAND = {                                                    // [lay, x, y] from the cell's corner, back to front
    clam: [[[0, 2, 1], [1, 4, 1], [2, 1, 3], [0, 4, 3], [0, 2, 5]], [[1, 2, 1], [0, 4, 1], [0, 1, 3], [3, 3, 3], [0, 3, 5]]],
    mussel: [[[0, 1, 1], [1, 3, 1], [0, 5, 1], [1, 1, 3], [0, 3, 3], [1, 5, 3], [0, 2, 5]], [[1, 2, 1], [0, 4, 1], [0, 1, 3], [1, 3, 3], [0, 5, 3], [0, 3, 5]]],
    oyster: [[[0, 1, 1], [3, 4, 1], [1, 2, 3], [2, 4, 4]], [[3, 2, 0], [0, 4, 2], [2, 1, 3], [1, 4, 4]]],
    scallop: [[[1, 2, 0], [0, 1, 3], [2, 4, 3]], [[0, 3, 0], [2, 1, 2], [1, 3, 4]]],
    quahog: [[[1, 2, 0], [0, 1, 3], [1, 4, 3]], [[0, 3, 0], [1, 1, 2], [0, 3, 4]]],
    surfclam: [[[1, 2, 0], [0, 1, 3]], [[2, 2, 0], [1, 1, 3]]],
  };
  const tone = (kind, c, water) => { const C = CARD[kind], R = (water ? C.water : C.ramps).shell, M = water ? C.waterMarks : C.marks; return c === 'w' ? M.under : c === 's' ? M.underShade : c === 'x' ? '#0b0d0f' : R[+c]; };
  function put(c, W, rows, x, y, f) { rows.forEach((r, j) => r.split('').forEach((ch, i) => { if (ch !== '.') c[(y + j) * W + x + i] = f(ch); })); }
  const rgba = (c, alpha) => { const o = new Uint8ClampedArray(c.length * 4); c.forEach((h, i) => { if (!h) return; const q = K.rgb(h); o[i * 4] = q[0]; o[i * 4 + 1] = q[1]; o[i * 4 + 2] = q[2]; o[i * 4 + 3] = alpha || 255; }); return o; };
  const blank = (w, h) => new Array(w * h).fill(null);
  function item(kind, v) { const c = blank(8, 8), r = LAY[kind][((v || 0) % 4 + 4) % 4], w = r[0].length; put(c, 8, r, 4 - Math.ceil(w / 2), 7 - r.length, (ch) => tone(kind, ch)); return D.tidy(c, 8, 8); }
  function handful(kind, v) { const c = blank(8, 8); for (const [l, x, y] of HAND[kind][(v || 0) % 2]) put(c, 8, LAY[kind][l].map((r) => r.slice(0, 8 - x)).slice(0, 8 - y), x, y, (ch) => tone(kind, ch)); return D.tidy(c, 8, 8); }
  S.renderItem = (kind, v, scale) => (LAY[kind] ? rgba(item(kind, v)) : old.item.call(S, kind, v, scale));
  S.renderHandful = (kind, v) => (LAY[kind] ? rgba(handful(kind, v)) : old.hand.call(S, kind, v));

  // ---- a live clump: eight mussels or five oysters, 16 pixels wide, dark between them ---------------------------------
  // a shell that parts lifts its upper valve one pixel and shows a dark line, one pixel thick, between the two
  const CLUMP = {
    mussel: { h: 9, shells: [['.334', '222.'], ['433.', '.222']], at: [[0, 4, 1], [1, 9, 1], [0, 0, 4], [1, 5, 4], [0, 10, 4], [1, 2, 7], [0, 7, 7], [1, 12, 7]], open: [3, 6, 2] },
    oyster: { h: 9, shells: [['.334', '3333', '222.'], ['433.', '3333', '.222']], at: [[0, 3, 1], [1, 8, 1], [1, 0, 5], [0, 6, 5], [1, 12, 5]], open: [3, 2, 1] },
  };
  const GAP = { mussel: '#1a1b1f', oyster: '#3a3029' };
  const PART = [[], [[0, 2], [1, 2]], [[0, 3], [1, 3], [2, 2]], [[1, 2], [2, 2]]];             // by frame: which shells part, and how long the line is
  function clump(kind, frame) {
    const C = CLUMP[kind], c = blank(32, 32), ox = 8, oy = 11, gap = K.inWater(GAP[kind]), at = (x, y) => (oy + y) * 32 + ox + x;
    for (const [s, x, y] of C.at) C.shells[s].forEach((r, j) => r.split('').forEach((ch, i) => { for (const [a, b] of [[0, 0], [1, 0], [0, 1], [-1, 0]]) { const X = x + i + a, Y = y + j + b; if ((ch !== '.' || (y > 1 && a === 0)) && X >= 0 && X < 16 && Y < C.h + 1) c[at(X, Y)] = gap; } }));
    for (const [s, x, y] of C.at) put(c, 32, C.shells[s], ox + x, oy + y, (ch) => tone(kind, ch, true));
    for (const [n, len] of PART[frame % 4]) { const [s, x, y] = C.at[C.open[n]], S0 = C.shells[s], last = S0.length - 1, i0 = S0[last].indexOf('2');
      S0.slice(0, last).forEach((r, j) => r.split('').forEach((ch, i) => { if (ch !== '.') c[at(x + i, y + j - 1)] = tone(kind, '4', true); }));
      for (let i = 0; i < 4; i++) if (S0[last - 1][i] !== '.') c[at(x + i, y + last - 1)] = i >= i0 && i < i0 + len ? K.inWater('#0b0d0f') : tone(kind, '3', true); }
    return D.tidy(c, 32, 32);
  }
  // ---- the clam's sign ------------------------------------------------------------------------------------------------
  const DEEP = '#120e0a', LIP = '#2c231a';
  const SIGN = [[['dd', -4, -1], ['dd', -4, 0], ['ddd', 0, -1], ['ddd', 0, 0]]];
  function marks(l) { const c = blank(32, 32); for (const [r, x, y] of l) r.split('').forEach((ch, i) => { if (ch !== '.') c[(16 + y) * 32 + 16 + x + i] = ch === 'd' ? DEEP : LIP; }); return c; }
  const HOLES = [['ddd', -4, -2], ['ddd', -4, -1], ['lll', -4, 0], ['dd', 1, -1], ['dd', 1, 0], ['ll', 1, 1]];
  const hole = () => marks(HOLES);
  const sink = (f) => marks([HOLES, [['dd', -3, -1], ['ll', -3, 0], ['dd', 1, -1], ['ll', 1, 0]], [['dddd', -2, -1], ['llll', -2, 0]], [['dd', -1, 0]], []][f]);
  /* the jet: clear water, two pixels thick, its foot on the cell's bottom row in every frame.  It leaves the lip, stands half
     up, crests with its head turning over, and falls back as one piece.  W lit, m body, s shade */
  const JET = [
    [['W.', 0], ['Wm', 0], ['Wm', 0], ['WmS'.toLowerCase().replace('w', 'W'), 0]],
    [['WW', 0], ['WWm', 0], ['Wmm', 0]].concat(Array.from({ length: 9 }, () => ['Wm', 0])),
    [['WWW', 0], ['WWWmm', -1], ['WWmmmm', -2], ['WWWm.ms', -2], ['W.Wm.ss', -2], ['W.Wm..s', -2]].concat(Array.from({ length: 18 }, () => ['Wm', 0])),
    [['WW', 0], ['WWWm', -1], ['WWWmmm', -2], ['WWWmmms', -2], ['WmWmms', -2], ['WWmWmmss', -3], ['Wm.Wm.ss', -3], ['Wm.Wm.ss', -3]],
  ], CLEAR = { W: '#eaf4f4', m: '#b9d5da', s: '#8fb3bb' };
  function squirt(f) { const c = blank(32, 32), r = JET[f]; r.forEach(([s, dx], j) => s.split('').forEach((ch, i) => { if (ch !== '.') c[(32 - r.length + j) * 32 + 15 + dx + i] = CLEAR[ch]; })); return D.tidy(c, 32, 32); }

  function sheets() {
    const out = [], join = (n, w, h, cell) => () => { const im = { w: n * w, h, rgba: new Uint8ClampedArray(n * w * h * 4) }; for (let k = 0; k < n; k++) { const a = cell(k); for (let y = 0; y < h; y++) im.rgba.set(a.subarray(y * w * 4, (y + 1) * w * 4), (y * n + k) * w * 4); } return im; };
    const add = (file, w, h, n, cell) => out.push({ file, w, h, rows: 1, cols: n, make: join(n, w, h, cell) });
    for (const k of KINDS) { add(`Shell2_${k}.png`, 8, 8, 4, (v) => rgba(item(k, v))); add(`CatchItem2_${k}.png`, 8, 8, 4, (v) => rgba(item(k, v))); add(`Shell2Hand_${k}.png`, 8, 8, 2, (v) => rgba(handful(k, v))); }
    for (const k of ['mussel', 'oyster']) add(`ShellLive_${k}_open.png`, 32, 32, 4, (f) => rgba(clump(k, f), K.WATER.alpha));
    add('ShellLive_clam_sink.png', 32, 32, 5, (f) => rgba(sink(f))); add('ClamHole.png', 32, 32, 1, () => rgba(hole())); add('ClamSquirt.png', 32, 32, 4, (f) => rgba(squirt(f)));
    if (root.SeaLifeBeds) out.push(...root.SeaLifeBeds.sheets()); return out;
  }
  root.SeaLifeShells = { KINDS, clump, sink, hole, squirt, sheets, LAY, CLUMP };
})(typeof globalThis !== 'undefined' ? globalThis : this);

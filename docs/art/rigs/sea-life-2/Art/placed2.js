/* AT TRUE SIZE an animal is 5 to 16 pixels long, so its shell and its claws are placed pixel by pixel, one map for each size and heading.
   Legs and feelers come from the measured solids, so all sizes step alike.  W, NW and SW are E, NE and SE turned over, but the two claws
   change places and the light stays at the upper left: no row is another's mirror.
     Placed2.lobster(size, pose, frame, heading, hen) and Placed2.crab(kind, size, pose, frame, heading) -> Map "x,y" -> { t, part }
   x right, y down, from the pivot.  Exposes globalThis.Placed2. */
(function (root) {
  'use strict';
  const D = root.PixelDraw, H8 = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'], FLIP = { W: 'E', NW: 'NE', SW: 'SE' }, TURN = { N: 'N', S: 'S', E: 'W', W: 'E', NE: 'NW', NW: 'NE', SE: 'SW', SW: 'SE' };
  const parse = (rows, ox, oy) => { const o = []; rows.forEach((r, y) => r.split('').forEach((c, x) => { if (c !== '.') o.push([x - ox, y - oy, c]); })); return o; };
  const set8 = (o) => { for (const k in FLIP) o[k] = o[FLIP[k]].map(([x, y, c]) => [-x, y, c]); return o; };
  const ways = (N, NE, E, SE, S) => set8({ N: parse(...N), NE: parse(...NE), E: parse(...E), SE: parse(...SE), S: parse(...S) });
  const LETTER = { B: ['shell', 3], b: ['shell', 2], d: ['shell', 1], T: ['fan', 3], F: ['fan', 2], t: ['tail', 3], v: ['tail', 3], u: ['tail', 2], P: ['patch', 2] };

  // ---- the lobster's claws, the wrist at 0,0.  big the crusher, fine the cutter -------------------------------------------
  const BLOB = (w, h) => Array(h).fill('X'.repeat(w));
  const CLAW = {
    62: { big: ways([BLOB(2, 2), 0, 1], [BLOB(2, 2), 0, 1], [BLOB(2, 2), 0, 0], [BLOB(2, 2), 0, 0], [BLOB(2, 2), 0, 0]), fine: ways([['X', 'X'], 0, 1], [['.X', 'X.'], 0, 1], [['XX'], 0, 0], [['X.', '.X'], 0, 0], [['X', 'X'], 0, 0]) },
    83: { big: ways([BLOB(2, 3).slice(0, 2), 0, 1], [['.XX', 'XXX'], 0, 1], [['XXX', 'XXX'], 0, 0], [['XX.', 'XXX', '.X.'], 0, 0], [BLOB(2, 2), 0, 0]),
      bigOpen: ways([['X.X', 'XX.'], 0, 1], [['.X.', 'XXX', 'XX.'], 0, 2], [['.XX', 'XX.', '.XX'], 0, 1], [['XX.', 'XXX', 'X..'], 0, 0], [['XX.', 'X.X'], 0, 0]), fine: ways([['X', 'X', 'X'], 0, 2], [['.XX', 'X..'], 0, 1], [['XXX'], 0, 0], [['XX.', '..X'], 0, 0], [['X', 'X', 'X'], 0, 0]) },
    105: { big: ways([['XX.', 'XXX', '.XX'], 0, 2], [['.XXX', 'XXXX', 'XX..'], 0, 1], [['.XX.', 'XXXX', '.XXX'], 0, 1], [['XX..', 'XXXX', '.XXX'], 0, 0], [['.XX', 'XXX', 'XX.'], 0, 0]),
      bigOpen: ways([['X.X', 'XXX', '.XX'], 0, 2], [['.XX.', 'XX..', 'XXXX'], 0, 1], [['.XXX', 'XXX.', '.XXX'], 0, 1], [['XX..', 'XXXX', 'X...', 'XX..'], 0, 0], [['.XX', 'XXX', 'X.X'], 0, 0]),
      fine: ways([['X.', 'XX', '.X'], 1, 2], [['..XX', 'XXX.'], 0, 1], [['XXXX', '.X..'], 0, 0], [['XX..', '.XXX'], 0, 0], [['.X', 'XX', 'X.'], 1, 0]), fineOpen: ways([['X.X', 'XX.', '.X.'], 1, 2], [['.XX.', 'XX..', '..XX'], 0, 1], [['.XXX', 'XX..', '..XX'], 0, 1], [['XX..', '.XXX', '.X..'], 0, 0], [['.X.', 'XX.', 'X.X'], 1, 0]) },
    140: { big: ways([['.XX.', 'XXXX', 'XXXX', '.XX.'], 0, 3], [['..XXX', '.XXXX', 'XXXX.', 'XX...'], 0, 2], [['.XXXX', 'XXXXX', '.XXX.'], 0, 1], [['XX...', 'XXXX.', '.XXXX', '..XX.'], 0, 0], [['.XX.', 'XXXX', 'XXXX', '.XX.'], 1, 0]),
      bigOpen: ways([['X..X', 'XX.X', 'XXXX', '.XX.'], 0, 3], [['.XX..', 'XXX..', 'XXXXX', '..XXX'], 0, 2], [['.XXXX', 'XXX..', 'XXXXX', '..XX.'], 0, 1], [['XXXX.', 'XXXXX', 'XX...', 'XXX..'], 0, 0], [['.XX.', 'XXXX', 'X.XX', 'X..X'], 1, 0]),
      fine: ways([['X.', 'XX', 'XX', '.X'], 1, 3], [['...XX', '.XXX.', 'XX...'], 0, 1], [['XXXXX', '.XXX.'], 0, 0], [['XX...', '.XXX.', '...XX'], 0, 0], [['.X', 'XX', 'XX', 'X.'], 1, 0]), fineOpen: ways([['X.X', 'X.X', 'XX.', '.X.'], 1, 3], [['..XX.', '.XX..', 'XXXXX'], 0, 1], [['..XXX', 'XXX..', '..XXX'], 0, 1], [['XX...', '.XXXX', '.XX..', '..X..'], 0, 0], [['.X.', 'XX.', 'X.X', 'X.X'], 1, 0]) },
  };
  for (const s in CLAW) { CLAW[s].bigOpen = CLAW[s].bigOpen || CLAW[s].big; CLAW[s].fineOpen = CLAW[s].fineOpen || CLAW[s].fine; }
  /* map: the body; R L: shoulder, wrist and the way the claw points; back: one step along the tail */
  const BACK = { N: [0, 1], NE: [-1, 0.64], E: [-1, 0], SE: [-1, -0.64], S: [0, -1] };
  const LOB = {
    62: { N: [['.B.', '.t.', 'TTT'], 1, 1, [0, -1], [1, -2], 'N', [0, -1], [-1, -2], 'N'], NE: [['..bB', '.tb.', 'TF..'], 2, 2, [1, -2], [2, -1], 'E', [1, -2], [1, -3], 'NE'], E: [['T..BB', 'TttbB'], 3, 1, [1, 0], [2, 0], 'E', [1, -1], [2, -2], 'E'],
      SE: [['TT..', '.tb.', '..bB'], 2, 2, [1, 0], [1, 1], 'SE', [1, 0], [2, -1], 'E'], S: [['TTT', '.t.', '.b.'], 1, 2, [0, 0], [-2, 1], 'S', [0, 0], [1, 1], 'S'] },
    83: { N: [['.B.', 'Bbd', '.t.', '.t.', 'TTT'], 1, 3, [1, -3], [1, -4], 'N', [-1, -3], [-2, -4], 'N'], NE: [['..bBB', '.tbbd', 'TTu..', '.F...'], 3, 3, [1, -2], [2, -1], 'E', [0, -3], [1, -4], 'NE'], E: [['T...BB.', 'TtttbbB'], 4, 1, [2, 0], [3, 0], 'E', [2, -1], [3, -2], 'E'],
      SE: [['.T...', 'TTtB.', '..tbb', '...bB'], 3, 3, [0, 0], [0, 1], 'SE', [1, -1], [2, -2], 'E'], S: [['TTT', '.t.', '.t.', 'Bbd', '.b.'], 1, 3, [-1, 1], [-3, 2], 'S', [1, 1], [2, 2], 'S'] },
    105: { N: [['..B..', '.Bbd.', '.Bbd.', '.vtu.', '..t..', '.TTT.'], 2, 4, [1, -4], [2, -4], 'N', [-1, -4], [-2, -4], 'N'], NE: [['....bB.', '...bBBb', '..ttbbd', 'TTtuud.', 'TTF....', '.F.....'], 5, 4, [2, -2], [2, -1], 'E', [1, -4], [0, -5], 'NE'],
      E: [['T...BBB.', 'TTtttbbB', 'F..uudd.'], 5, 1, [2, 1], [3, 2], 'E', [2, -1], [3, -2], 'E'], SE: [['.T.....', 'TTvt...', 'FTuttB.', '...ubbB', '....bbb', '.....bd'], 5, 4, [0, 1], [0, 2], 'SE', [1, -1], [2, -2], 'E'],
      S: [['.TTT.', '..t..', '.vtu.', '.Bbd.', '.Bbd.', '..b..'], 2, 4, [-1, 1], [-4, 2], 'S', [1, 1], [3, 2], 'S'] },
    140: { N: [['..B..', '.BBb.', '.Bbd.', '.Bbd.', '.vtu.', '.uuu.', '.vtu.', '..t..', 'TTTTF'], 2, 6, [1, -5], [2, -6], 'N', [-1, -5], [-2, -6], 'N'], NE: [['......bB..', '....bBBBb.', '...vtbbbbd', '.Tuvttdbd.', 'TTTtuu....', 'TTTF......', '.TF.......'], 6, 4, [3, -2], [4, -1], 'E', [1, -4], [1, -5], 'NE'],
      E: [['T....BBBB..', 'TTvuvuBBBBb', 'TTTututbbbbb'.slice(0, 11), 'F..uuudddd.'], 7, 2, [3, 1], [4, 2], 'E', [3, -1], [4, -3], 'E'], SE: [['.TT.......', 'TTTv......', 'FTTuvt....', '..tuutbB..', '....ubbBB.', '.....dbbbb', '......ddb.'], 6, 4, [1, 2], [1, 3], 'SE', [2, -1], [3, -2], 'E'],
      S: [['TTTTF', '..t..', '.vtu.', '.uuu.', '.vtu.', '.Bbd.', '.Bbd.', '.Bbd.', '..b..'], 2, 6, [-1, 2], [-3, 3], 'S', [1, 2], [3, 3], 'S'] },
  };
  /* what each state does with the claws, right then left, for N NE E SE S: a move of the wrist and the way it points */
  const ACT = {
    rear: { open: 1, up: 1, N: [[0, 0, 'N'], [0, 0, 'N']], NE: [[1, -2, 'NE'], [-1, 0, 'N']], E: [[1, -2, 'NE'], [-1, -1, 'NE']], SE: [[1, -1, 'E'], [0, -1, 'NE']], S: [[-2, -2, 'N'], [1, -2, 'N']] },
    defend: { open: 1, N: [[1, 1, 'NE'], [-1, 1, 'NW']], NE: [[1, 1, 'E'], [-1, 0, 'N']], E: [[0, 1, 'SE'], [0, -1, 'NE']], SE: [[0, 0, 'S'], [1, -1, 'NE']], S: [[-1, 0, 'SW'], [1, 0, 'SE']] },
    rest: { open: 0, N: [[0, 1, 'N'], [0, 1, 'N']], NE: [[0, 0, 'E'], [0, 1, 'NE']], E: [[0, 0, 'E'], [0, 0, 'E']], SE: [[0, 0, 'SE'], [0, 0, 'E']], S: [[0, 0, 'S'], [0, 0, 'S']] },
  };
  const act = (A, h) => { if (!A) return null; if (!FLIP[h]) return A[h]; const [r, l] = A[FLIP[h]], X = ([x, y, w]) => [-x, y, TURN[w]]; return [X(l), X(r)]; };
  function facing(tab, h) { const [rows, ox, oy, rs, rw, ra, ls, lw, la] = tab[FLIP[h] || h], m = parse(rows, ox, oy), b = BACK[FLIP[h] || h]; if (!FLIP[h]) return { map: m, back: b, right: { sh: rs, wr: rw, way: ra }, left: { sh: ls, wr: lw, way: la } };
    const X = (p) => [-p[0], p[1]]; return { map: m.map(([x, y, c]) => [-x, y, c]), back: [-b[0], b[1]], right: { sh: X(ls), wr: X(lw), way: TURN[la] }, left: { sh: X(rs), wr: X(rw), way: TURN[ra] } }; }
  function sheet() { const px = new Map(); return { px, put(x, y, t, part, over) { const k = x + ',' + y; if (over || !px.has(k)) px.set(k, { t, part }); } }; }
  function stamp(P, st, x, y, part, lit) { const set = new Set(st.map(([a, b]) => a + ',' + b)), top = Math.min(...st.map((q) => q[1])), low = Math.max(...st.map((q) => q[1])); for (const [a, b] of st) P.put(x + a, y + b, low - top > 1 && b === low && set.has(a + ',' + (b - 1)) ? 2 : 3, part, true);
    if (lit) { const l = st.filter(([, b]) => b === top + 1).sort((a, b) => a[0] - b[0]).slice(0, 2); if (l.length === 2) for (const [a, b] of l) P.put(x + a, y + b, 4, part, true); } }
  function arm(P, a, b) { const n = Math.max(Math.abs(b[0] - a[0]), Math.abs(b[1] - a[1])); for (let i = 0; i <= n; i++) P.put(Math.round(a[0] + (b[0] - a[0]) * i / n), Math.round(a[1] + (b[1] - a[1]) * i / n), 2, 'arm', false); }
  /* four legs a side, two of them out in each frame: from the shell's edge outward, the front ones reaching ahead, the others back.
     Below 100 mm a leg is one pixel, above it two.  Feelers come from the measured solid. */
  const GAIT = [[0, 2], [1, 3]];
  function limbs(P, b, M, size, pose, f, dir, feel) { const cam = D.camera(dir), at = (p) => D.project(p, cam, 0.5, 0.35), px = size * 0.032, k = M.back, diag = k[0] && k[1], up = k[0] === 0, two = size >= 100, pick = GAIT[STEP[pose] ? f & 1 : 0];
    if (pose !== 'flip' && pose !== 'rest') for (const s of [1, -1]) for (const i of (s > 0 ? pick : GAIT[1 - (STEP[pose] ? f & 1 : 0)])) { const y = (up ? 0.30 : 0.42) - i * 0.24, out = up ? [s * (k[1] > 0 ? 1 : -1), 0] : [0, s * (k[0] < 0 ? 1 : -1)]; let x0 = Math.round(-k[0] * y * px * (diag ? 0.8 : 1)), y0 = Math.round(-k[1] * y * px * (up ? 0.64 : 0.8)) - (up ? 0 : 0); let n = 0, claw = false; while (P.px.has(x0 + ',' + y0) && n++ < 6) { claw = claw || /^(claw|arm)/.test(P.px.get(x0 + ',' + y0).part); x0 += out[0]; y0 += out[1]; } if (!n || claw) continue; P.put(x0, y0, 1, 'leg', false);
        if (two) { const fw = i < 2 ? 1 : -1, x1 = x0 + out[0] + (up ? 0 : -Math.sign(k[0]) * fw * (i === 1 || i === 2 ? 0 : 1)), y1 = y0 + out[1] + (up ? -Math.sign(k[1]) * fw * (i === 1 || i === 2 ? 0 : 1) : 0); P.put(x1, y1, 1, 'leg', false); } }
    for (const q0 of b.feelers) { const q = []; D.line(q0.map(at), (x, y) => q.push([x, y])); D.thin(q).filter(([x, y]) => !P.px.has(x + ',' + y)).slice(0, feel).forEach(([x, y]) => P.put(x, y, 2, 'feeler', false)); } }  const STEP = { walk: 1, crawl: 1, sidle: 1 };
  function lobster(size, pose, frame, h, hen) {
    let f = frame || 0; const lay = pose === 'lay'; if (lay) { pose = 'rest'; f = 0; } const P = sheet(), M = facing(LOB[size], h), flip = pose === 'flip', A = ACT[flip ? 'rest' : pose], aa = act(A, h), C = CLAW[size], n = size / 105;
    const cut = flip ? Math.round([1, 3, 2, 0][f] * n) : 0, lift = flip ? Math.round([0, 2, 3, 1][f] * n) : 0, bl = Math.hypot(...M.back), far = (x, y) => (x * M.back[0] + y * M.back[1]) / bl;
    const ends = M.map.filter((q) => LETTER[q[2]][0] === 'fan').map(([x, y]) => far(x, y)), lim = Math.min(...ends) - cut; const tail = [];
    for (const [x, y, c] of M.map) { const [part, t] = LETTER[c]; if (part === 'fan') { P.put(Math.round(x - M.back[0] * cut), Math.round(y - M.back[1] * cut), cut > 1 ? 1 : t, 'fan', !cut); continue; } if (part === 'tail' && cut && far(x, y) > lim) continue; P.put(x, y, t, part, true); if (part === 'tail') tail.push([x, y]); }
    if (hen) { const has = (x, y) => { const v = P.px.get(x + ',' + y); return !!v && v.part !== 'eggs'; }, side = h === 'N' || h === 'S', egg = (x, y, t) => { if (!has(x, y)) P.put(x, y, t, 'eggs', false); }, tl = tail.length ? tail : [];
      for (const [x, y] of tl) { if (side) { if (!has(x - 1, y)) egg(x - 1, y, 1); if (!has(x + 1, y)) egg(x + 1, y, 1); if (size === 62) { egg(x - 1, y - M.back[1], 1); egg(x + 1, y - M.back[1], 1); if (pose === 'rest' && h === 'N') P.put(x, y, 1, 'eggs', true); } } else if (!has(x, y + 1)) { egg(x, y + 1, 1); if (size >= 105 && has(x, y - 1)) P.put(x, y, 2, 'eggs', true); if (h.length === 2 || (size >= 140 && tl.some((q) => q[0] === x + Math.sign(M.back[0]) && q[1] === y))) egg(x, y + 2, 1); if (size === 62) egg(x - Math.sign(M.back[0]), y + 1, 1); } else if (size === 62 && h.length === 2) { egg(x, y + 2, 1); egg(x - Math.sign(M.back[0]), y + 1, 1); } } }
    if (A && A.up) { const s = [...P.px].filter(([, v]) => v.part === 'shell').map(([k, v]) => [...k.split(',').map(Number), v.t]); for (const [x, y] of s) P.put(x, y, 1, 'shell', true); for (const [x, y, t] of s) P.put(x, y - 1, t, 'shell', true); }
    const claws = [['right', 'big', 'claw+'], ['left', 'fine', 'claw-']].map(([side, z, part], i) => { const c = M[side], m = aa ? aa[i] : [0, 0, c.way]; let wr = [c.wr[0] + m[0], c.wr[1] + m[1]], st = C[z + ((A ? A.open : 0) ? 'Open' : '')][m[2]];
      if (pose === 'feed' && i === 1 && f) { const q = f === 2 ? 1 : 0.5, nose = [Math.round(-M.back[0] * 1.35 * size / 33), Math.round(-M.back[1] * 0.75 * size / 33)]; wr = [Math.round(wr[0] + (nose[0] - wr[0]) * q), Math.round(wr[1] + (nose[1] - wr[1]) * q)]; st = f === 2 ? CLAW[62].big[m[2]] : C.fine[m[2]]; }
      if (h === 'W' && !i) wr[1] -= 1;                              // turned over, the thick claw is the far one: a row higher, so that the two stay apart
      return [c.sh, wr, st, part]; });
    for (const [sh, wr, st, part] of claws) { arm(P, sh, wr); stamp(P, st, wr[0], wr[1], part, part === 'claw+' && size >= 105); }
    limbs(P, root.Lobster2.build(size, pose, f, {}), M, size, pose, f, H8.indexOf(h), flip ? 0 : [0, 0, 3, 4][[62, 83, 105, 140].indexOf(size)]);
    return lift ? new Map([...P.px].map(([k, v]) => { const [x, y] = k.split(',').map(Number); return [x + ',' + (y - lift), v]; })) : P.px;
  }

  // ---- the crabs --------------------------------------------------------------------------------------------------------
  /* drawn whole, one picture for each heading.  B b d: the shell, light to dark.  R the crusher, K the cutter.  L: the thigh of a leg,
     always there; l and m: its foot in even and in odd frames.  Four legs of the eight have room.  o: the pivot's place. */
  const CRAB = {
    130: { o: { N: [4, 5], NE: [4, 5], E: [3, 6], SE: [4, 5], S: [4, 4] },
      N: ['..KK.RR..', 'l.KBBBR.m', 'mLBBBBBLl', '..bbbbb..', 'lL.ddd.Lm', 'm.......l'], S: ['m.......l', 'lL.BBB.Lm', '..BBBBB..', 'mLbbbbbLl', 'l.RdddK.m', '..RR.KK..'],
      E: ['l..m....', '.L..L...', '..BBBKK.', '.BBBBBK.', '.bbbbbR.', '..bbbRR.', '.L..L...', 'm..l....'], NE: ['..l.KK...', 'l.BBK....', 'mLBBBB.RR', '..bBBBBR.', '...bbbb..', '..L.dd.L.', '.lm....ml'], SE: ['.....l.m.', '...BBBL..', 'l.BBBBB.K', 'mLbbbbbKK', '...bbR...', '.L...RR..', 'lm.......'] },
    102: { o: { N: [3, 4], NE: [3, 4], E: [2, 4], SE: [3, 4], S: [3, 4] },
      N: ['.KK.RR.', 'lLBBBLm', 'm.bbb.l', 'lL...Lm', 'm.....l'], S: ['m.....l', 'lL...Lm', 'm.BBB.l', 'lLbbbLm', '.RR.KK.'],
      E: ['llmm..', '.BBKK.', 'BBB...', '.bbRR.', 'mmll..'], NE: ['l..KK..', 'mLBB...', '..BBBRR', '..bbb.R', '.L...L.', 'lm...ml'], SE: ['....l.m', '..BBBL.', 'mLBBBKK', 'l.bbb.K', '.L.RR..', 'lm.....'] },
    70: { o: { N: [2, 3], NE: [2, 3], E: [1, 3], SE: [2, 3], S: [2, 2] },
      N: ['.K..RR', 'lLBBLm', 'm.bb.l'], S: ['m.BB.l', 'lLbbLm', 'RR..K.'], E: ['l.m..', '.BBKK', 'bbb..', 'm.lRR'], NE: ['l..KK.', 'mLBB..', '..bbRR', '..lLm.'], SE: ['...lm.', '..BBL.', 'mLbbKK', 'l..RR.'] },
    80: { o: { N: [3, 4], NE: [3, 4], E: [2, 4], SE: [3, 4], S: [3, 3] },
      N: ['.K...R.', '.KBBBR.', 'lLBBBLm', 'm.LbL.l', '.l...m.'], S: ['.m...l.', 'l.LbL.m', 'mLBBBLl', '.RBBBK.', '.R...K.'],
      E: ['.ll.mm.', '..BBKK.', 'bbBB...', '..BBRR.', '.mm.ll.'], NE: ['...KK..', 'lLBB...', 'm.BBBRR', '..bBB.R', '.L.L...', 'lm.lm..'], SE: ['lm.lm..', '.L.L...', '..bBB.K', 'l.BBBKK', 'mLBB...', '...RR..'] },
  };  const CACT = {                                                    // how the claws move, right then left
    rear: { up: 1, N: [[0, -1], [0, -1]], NE: [[0, -1], [0, -1]], E: [[0, -2], [0, -2]], SE: [[1, -3], [0, -2]], S: [[-1, -4], [1, -4]] },
    defend: { N: [[1, 0], [-1, 0]], NE: [[1, 1], [-1, -1]], E: [[0, 1], [0, -1]], SE: [[-1, 1], [1, -1]], S: [[-1, 0], [1, 0]] },
  };
  function crab(kind, size, pose, frame, h) {
    let f = frame || 0; if (pose === 'lay') { pose = 'rest'; f = 0; } const src = FLIP[h] || h, T = CRAB[size], [ox, oy] = T.o[src], raw = parse(T[src], ox, oy), xs = raw.filter(([, , c]) => 'BbdP'.includes(c)).map((q) => q[0]), w = FLIP[h] ? Math.min(...xs) + Math.max(...xs) : 0, X = (x) => (FLIP[h] ? w - x : x), P = sheet();
    const claws = { R: [], K: [] }, legs = [], A = CACT[pose], aa = A ? (FLIP[h] ? [A[src][1], A[src][0]].map(([x, y]) => [-x, y]) : A[src]) : null, step = STEP[pose];
    // turned over, the picture's crusher is the animal's cutter: the two change their thickness as they change their side
    for (const [x, y, c] of raw) { const x2 = X(x); if (c === 'R' || c === 'K') claws[FLIP[h] ? (c === 'R' ? 'K' : 'R') : c].push([x2, y]); else if ('Llm'.includes(c)) legs.push([x2, y, c]); else P.put(x2, y, LETTER[c][1], LETTER[c][0], true); }
    if (pose === 'burrow' && f) return sink(P.px, f, size);
    if (A && A.up) { const s = [...P.px].map(([k, v]) => [...k.split(',').map(Number), v]); for (const [x, y] of s) P.put(x, y, 1, 'shell', true); for (const [x, y, v] of s) P.put(x, y - 1, v.t, v.part, true); }
    [['R', 'claw+'], ['K', 'claw-']].forEach(([n, part], i) => { let l = claws[n], m = aa ? aa[i] : [0, 0]; const top = Math.min(...l.map((q) => q[1]));
      if (pose === 'feed' && i && f) { const o = claws.R, mx = (l.reduce((a, q) => a + q[0], 0) / l.length + o.reduce((a, q) => a + q[0], 0) / o.length) / 2, my = (l.reduce((a, q) => a + q[1], 0) / l.length + o.reduce((a, q) => a + q[1], 0) / o.length) / 2, cx = l.reduce((a, q) => a + q[0], 0) / l.length, cy = l.reduce((a, q) => a + q[1], 0) / l.length, q = f === 2 ? 0.9 : 0.5; m = [Math.round((mx - cx) * q), Math.round((my - cy) * q)]; }
      if (pose === 'rest' && f && i && l.length > 1) { const last = l[l.length - 1]; l = l.filter((q) => q !== last); }
      l = l.map(([x, y]) => [x + m[0], y + m[1]]); for (const [x, y] of l) P.put(x, y, 3, part, true);
      // a claw that has moved off the shell keeps its arm
      let near = null; for (const [q, v] of P.px) if (v.part === 'shell') { const [a, b] = q.split(',').map(Number); for (const [x, y] of l) { const d = Math.max(Math.abs(a - x), Math.abs(b - y)); if (!near || d < near[0]) near = [d, [a, b], [x, y]]; } } if (near && near[0] > 1) arm(P, near[1], near[2]); });
    const g = step ? f & 1 : 0; for (const [x, y, c] of legs) { if (pose === 'rest' && size < 95 && c !== 'l') continue; if (c === 'L' || (c === 'l') === !g || !step) { const lead = pose === 'sidle' ? [1, 0, -1, 0][f] : 0; P.put(x + (Math.abs(lead) && (x > 0) === (lead > 0) ? Math.sign(x) * 0 : 0), y, 1, 'leg', false); } }
    return P.px;
  }  // digging in: legs and claws go first, then the shell from its edges, down to the top of the back
  function sink(px, f, size) { let q = [...px].map(([k, v]) => { const [x, y] = k.split(',').map(Number); return [x, y + (f > 1 ? 1 : 0), v]; }); if (f > 1) { const y1 = Math.max(...q.map((p) => p[1])); q = q.filter((p) => p[1] < y1); }
    if (f > 2) { const y0 = Math.min(...q.map((p) => p[1])), a = Math.min(...q.map((p) => p[0])), n = size < 95 ? 2 : size < 120 ? 3 : 4; q = Array.from({ length: n }, (_, i) => [a + i, y0 + 1, { t: 2, part: 'shell' }]); } return new Map(q.map(([x, y, v]) => [x + ',' + y, v])); }
  root.Placed2 = { lobster, crab, H8, LOB, CRAB };
})(typeof globalThis !== 'undefined' ? globalThis : this);

/* CRUSTACEAN PIXELS: the lobster, the rock crab and the green crab at their true size, 32 pixels to the metre, placed by hand.
   At 5 to 13 pixels an animal is a pixel decision, not a render.  Each heading has its own shell map; claws, legs and feelers
   are parts set on it, so every state is the same animal moving its parts.  The CRUSHER is on the animal's right and the
   cutter on its left, so no heading is the mirror of another: for W, NW and SW the maps of E, NE and SE are turned over, but
   the two claws change places and the light stays at the upper left.

   draw(kind, state, frame, dir) -> Map "x,y" -> { t, part }   x right, y down, from the pivot (the ground under the middle)
     t     tone 0 to 4 on the part's ramp
     part  shell, tail, patch, claw+ (the crusher), claw- (the cutter), arm, leg, feeler
   dir 0 to 7 clockwise from north.  Exposes globalThis.CrustPixels. */
(function (root) {
  'use strict';
  const H8 = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'], FLIP = { W: 'E', NW: 'NE', SW: 'SE' };
  const TURN = { N: 'N', S: 'S', E: 'W', W: 'E', NE: 'NW', NW: 'NE', SE: 'SW', SW: 'SE' };
  const parse = (rows, ox, oy) => { const o = []; rows.forEach((r, y) => r.split('').forEach((c, x) => { if (c !== '.' && c !== ' ') o.push([x - ox, y - oy, c]); })); return o; };
  const mirror = (l) => l.map(([x, y, c]) => [-x, y, c]);
  const LETTER = { B: ['shell', 3], b: ['shell', 2], d: ['shell', 1], T: ['fan', 3], t: ['tail', 2], u: ['tail', 1], P: ['patch', 2] };

  /* CLAW STAMPS, the wrist at 0,0, one for each way a claw can point on the screen.  open: the jaw parted; shut: closed.
     big, the crusher: thick and blunt.  fine, the cutter: slim.  W, NW and SW are E, NE and SE turned over. */
  const set8 = (o) => { for (const k in FLIP) o[k] = mirror(o[FLIP[k]]); return o; };
  const LOB_CLAW = {
    big: {
      open: set8({ N: parse(['X..X', 'XXXX', '.XX.'], 1, 2), NE: parse(['.XX.', 'XX..', 'XXXX', '.XXX'], 0, 2).filter(([x, y]) => !(x === 1 && y === 1)), E: parse(['.XXX', 'XXX.', '.XXX'], 0, 1),
        SE: parse(['.XXX', 'XXXX', 'XX..', '.XX.'], 0, 1), S: parse(['.XX.', 'XXXX', 'X..X'], 1, 0) }),
      shut: set8({ N: parse(['.XX', 'XXX', '.XX'], 1, 2), NE: parse(['.XXX', '.XXX', 'XXX.'], 0, 2), E: parse(['.XX.', 'XXXX', '.XXX'], 0, 1),
        SE: parse(['XXX.', '.XXX', '.XXX'], 0, 0), S: parse(['.XX', 'XXX', '.XX'], 1, 0) }),
    },
    fine: {
      open: set8({ N: parse(['X.X', 'XX.', '.X.'], 1, 2), NE: parse(['.XX.', '.X..', 'XXX.'], 0, 2), E: parse(['.XXX', 'XX..', '..XX'], 0, 1),
        SE: parse(['XXX', '.X.', '.XX'], 0, 0), S: parse(['.X.', 'XX.', 'X.X'], 1, 0) }),
      shut: set8({ N: parse(['.X.', 'XX.', '.X.'], 1, 2), NE: parse(['..XX', '.XX.', 'X...'], 0, 2), E: parse(['.XXX', 'XXX.'], 0, 1),
        SE: parse(['XX..', '.XXX', '..X.'], 0, 0), S: parse(['.X.', 'XX.', '.X.'], 1, 0) }),
    },
  };
  const BLOB = { big: parse(['XXX', 'XXX'], 1, 1), fine: parse(['XX', 'XX'], 0, 1) };

  /* THE LOBSTER, by heading.  shell, tail, fan: maps with the pivot's place in them.  back: one pixel along the tail.
     right, left: where each claw's shoulder and wrist are.  legs: four places a side; feel: the two feelers, root first. */
  const LOB = {
    N: { map: parse(['..b..', '.bbb.', '.Bbd.', '.Bbd.', '.ttu.', '.ttu.', '.ttu.', 'TTTTT'], 2, 5), back: [0, 1],
      right: { sh: [1, -4], wr: [3, -4], way: 'N' }, left: { sh: [-1, -4], wr: [-3, -4], way: 'N' },
      legsR: [[2, -3], [2, -2], [2, -1], [2, 0]], legsL: [[-2, -3], [-2, -2], [-2, -1], [-2, 0]], feelR: [[3, -3], [4, -3], [5, -4]], feelL: [[-3, -3], [-4, -3], [-5, -4]] },
    NE: { map: parse(['......BB.', '....BBbbb', '...ttbbbd', '.Ttttddd', 'TTuuud...', 'TTTu.....', '.TT......'], 6, 4), back: [-1, 0.7],
      right: { sh: [2, -2], wr: [3, -1], way: 'E' }, left: { sh: [0, -4], wr: [1, -5], way: 'NE' },
      legsR: [[1, 0], [0, 1], [-1, 1], [-2, 2]], legsL: [[0, -4], [-1, -4], [-2, -3], [-3, -3]], feelR: [[2, 0], [3, 1], [4, 1]], feelL: [[-1, -4], [-1, -5], [0, -6]] },
    E: { map: parse(['T...BBBB.', 'TTttttbbbb', 'T.uuuddd.'], 6, 1), back: [-1, 0],
      right: { sh: [2, 1], wr: [3, 2], way: 'E' }, left: { sh: [2, -1], wr: [3, -2], way: 'E' },
      legsR: [[1, 2], [0, 2], [-1, 2], [-2, 2]], legsL: [[1, -2], [0, -2], [-1, -2], [-2, -2]], feelR: [[2, 3], [2, 4], [3, 5]], feelL: [[2, -3], [2, -4], [3, -5]] },
    SE: { map: parse(['.TT......', 'TTTt.....', 'TTttttB..', '..uutBBB', '...uubbbb', '.....dbbb', '......dd.'], 6, 4), back: [-1, -0.7],
      right: { sh: [0, 1], wr: [0, 3], way: 'SE' }, left: { sh: [2, -1], wr: [3, -1], way: 'E' },
      legsR: [[-1, 2], [-2, 1], [-3, 1], [-4, 0]], legsL: [[1, -2], [0, -2], [-1, -3], [-2, -3]], feelR: [[-2, 2], [-2, 3], [-1, 4]], feelL: [[2, -2], [3, -3], [4, -3]] },
    S: { map: parse(['TTTTT', '.ttu.', '.ttu.', '.ttu.', '.Bbd.', '.Bbd.', '.bbb.', '..b..'], 2, 4), back: [0, -1],
      right: { sh: [-1, 2], wr: [-3, 2], way: 'S' }, left: { sh: [1, 2], wr: [3, 2], way: 'S' },
      legsR: [[-2, 1], [-2, 0], [-2, -1], [-2, -2]], legsL: [[2, 1], [2, 0], [2, -1], [2, -2]], feelR: [[-3, 1], [-4, 1], [-5, 2]], feelL: [[3, 1], [4, 1], [5, 2]] },
  };
  /* THE CLAWS BY STATE: the wrist's move from its walking place and the way it points, [right, left] for N NE E SE S.
     A raised claw stands up on the screen; a folded one lies in front of the head. */
  const ACT = {
    rear: { jaw: 'open', up: 1, N: [[0, -1, 'N'], [0, -1, 'N']], NE: [[1, -1, 'NE'], [-1, -1, 'N']], E: [[0, -2, 'NE'], [-1, -1, 'NE']], SE: [[-1, -1, 'E'], [0, -2, 'NE']], S: [[-1, -1, 'N'], [1, -1, 'N']] },
    defend: { jaw: 'open', up: 0, N: [[1, 1, 'NE'], [-1, 1, 'NW']], NE: [[1, 1, 'E'], [-1, 0, 'N']], E: [[0, 0, 'SE'], [0, 0, 'NE']], SE: [[-1, 0, 'S'], [1, -1, 'NE']], S: [[0, 0, 'SW'], [0, 0, 'SE']] },
    rest: { jaw: 'shut', up: 0, N: [[-1, 0, 'N'], [1, 0, 'N']], NE: [[0, 0, 'NE'], [0, 0, 'NE']], E: [[0, 0, 'E'], [0, 0, 'E']], SE: [[0, 0, 'SE'], [0, 0, 'SE']], S: [[1, 0, 'S'], [-1, 0, 'S']] },
  };
  const GAIT = [[0, 2], [0, 3], [1, 3], [0, 3]];                  // which two of a side's four legs are out, by frame

  function make() { const px = new Map(); return { px, put(x, y, t, part, over) { const k = x + ',' + y; if (over || !px.has(k)) px.set(k, { t, part }); } }; }
  function stamp(P, st, x, y, part, dy) { const set = new Set(st.map(([a, b]) => a + ',' + b));
    for (const [a, b] of st) P.put(x + a, y + b + (dy || 0), set.has(a + ',' + (b - 1)) ? 2 : 3, part, true); }
  function arm(P, a, b, part) { const n = Math.max(Math.abs(b[0] - a[0]), Math.abs(b[1] - a[1])); for (let i = 1; i <= n; i++) P.put(Math.round(a[0] + (b[0] - a[0]) * i / n), Math.round(a[1] + (b[1] - a[1]) * i / n), 2, 'arm', false); }
  // one heading's numbers, turned over for W, NW and SW: the right side of the turned map is the left side of its source
  function facing(tab, h) { if (!FLIP[h]) return tab[h]; const m = tab[FLIP[h]], X = (p) => p.map(([x, y]) => [-x, y]), C = (c) => c && ({ sh: [-c.sh[0], c.sh[1]], wr: [-c.wr[0], c.wr[1]], way: TURN[c.way] });
    return { map: mirror(m.map), back: [-m.back[0], m.back[1]], right: C(m.left), left: C(m.right), legsR: X(m.legsL), legsL: X(m.legsR), feelR: m.feelL && X(m.feelL), feelL: m.feelR && X(m.feelR) }; }
  function act(A, h) { if (!A) return null; if (!FLIP[h]) return A[h]; const [r, l] = A[FLIP[h]], X = ([x, y, w]) => [-x, y, TURN[w]]; return [X(l), X(r)]; }

  /* THE CRAWL on the pot deck: six frames, a pair of legs changing in every one. */
  const CRAWL = [[0, 2], [1, 2], [2, 3], [2, 0], [3, 0], [0, 1]];
  const gait = (state, f, o, still) => GAIT[(state === 'crawl' ? CRAWL[f % 6][o] : state === 'walk' ? f + o : still) % 4];
  function lobster(state, f, h) {
    const lay = state === 'lay'; if (lay) { state = 'rest'; f = 0; }
    const P = make(), D = facing(LOB, h), flip = state === 'flip', A = ACT[flip ? 'rest' : state] || null, aa = act(A, h), jaw = A ? A.jaw : 'open';
    // the tail flip: the tail folds under (its end is drawn nearer the shell) and the whole animal hops
    const cut = flip ? [2, 4, 3, 1][f] : 0, lift = flip ? [0, 2, 3, 1][f] : 0;
    const far = (x, y) => (x * D.back[0] + y * D.back[1]) / Math.hypot(...D.back);
    const ends = D.map.filter((q) => q[2] === 'T').map(([x, y]) => far(x, y)), lim = Math.min(...ends) - cut * (Math.abs(D.back[0]) ? 1 : 0.7);
    for (const [x, y, c] of D.map) { const [part, t] = LETTER[c];
      if (part === 'fan') { const X = Math.round(x - D.back[0] * cut), Y = Math.round(y - D.back[1] * cut); P.put(X, Y, cut > 2 ? 1 : 3, 'tail', false); continue; }
      if (part === 'tail' && cut && far(x, y) > lim) continue;
      P.put(x, y, t, part, true); }
    if (A && A.up) { const s = [...P.px].filter(([, v]) => v.part === 'shell').map(([k, v]) => [...k.split(',').map(Number), v.t]);
      for (const [x, y] of s) P.put(x, y, 1, 'shell', true); for (const [x, y, t] of s) P.put(x, y - 1, t, 'shell', true); }
    const legs = state === 'walk' || state === 'crawl' || state === 'feed' || state === 'defend' || state === 'rear';
    if (legs) for (const [L, o] of [[D.legsR, 0], [D.legsL, 1]]) for (const i of gait(state, f, o, o * 2)) P.put(L[i][0], L[i][1], 1, 'leg', false);
    // feelers first, then the claws over them
    if (!flip) for (const q of [D.feelR, D.feelL]) { const [p, m, t] = q, tip = state === 'rest' && f ? [2 * m[0] - p[0], 2 * m[1] - p[1]] : t;   // at rest only the tips stir
      for (const [x, y] of lay ? [p, m] : [p, m, tip]) P.put(x, y, 0, 'feeler', false); }
    [['right', 'big', 'claw+'], ['left', 'fine', 'claw-']].forEach(([side, size, part], i) => {
      const c = D[side], m = aa ? aa[i] : [0, 0, c.way], fold = lay ? 1 : 0; let wr = [c.wr[0] + m[0] + Math.round(D.back[0] * 0.8) * fold, c.wr[1] + m[1] + Math.round(D.back[1] * 0.8) * fold], st = LOB_CLAW[size][jaw][m[2]];
      if (state === 'feed' && i === 1 && f) { const mouth = [Math.round(-D.back[0] * 4) - (D.back[0] > 0 ? 0 : D.back[0] < 0 ? 0 : 1), Math.round(-D.back[1] * 5)], k = f === 2 ? 1 : 0.5;
        wr = [Math.round(wr[0] + (mouth[0] - wr[0]) * k), Math.round(wr[1] + (mouth[1] - wr[1]) * k)]; st = BLOB.fine; if (f === 3) st = st.filter(([x, y]) => !(x === 1 && y === -1)); }
      arm(P, c.sh, wr, part); stamp(P, st, wr[0], wr[1], part);
    });
    return lift ? new Map([...P.px].map(([k, v]) => { const [x, y] = k.split(',').map(Number); return [x + ',' + (y - lift), v]; })) : P.px;
  }
  /* THE CRABS.  The rock crab: a wide oval, twice as wide as it is long, short thick claws, stout legs; ten pixels across its
     legs.  The green crab: a five-sided shell, widest at the front and running in to a narrow back, one pale patch, thin
     short legs; five pixels.  legs: four a side, each a line of pixels from the shell out. */
  const CRAB_CLAW = {
    crab: {
      big: { shut: set8({ N: parse(['XX.', 'XXX'], 1, 1), NE: parse(['XX', 'XX', 'X.'], 0, 2), E: parse(['XX.', 'XXX'], 0, 1), SE: parse(['XX.', 'XXX'], 0, 0), S: parse(['XXX', '.XX'], 1, 0) }),
        open: set8({ N: parse(['X.X', 'XXX', '.X.'], 1, 2), NE: parse(['X..', 'XX.', 'XXX'], 0, 2), E: parse(['.XX', 'XX.', '.XX'], 0, 1), SE: parse(['XXX', 'XX.', 'X..'], 0, 0), S: parse(['.X.', 'XXX', 'X.X'], 1, 0) }) },
      fine: { shut: set8({ N: parse(['XX', '.X'], 0, 1), NE: parse(['XX', 'X.'], 0, 1), E: parse(['XX', 'X.'], 0, 1), SE: parse(['XX', '.X'], 0, 0), S: parse(['.X', 'XX'], 0, 0) }),
        open: set8({ N: parse(['X.X', '.X.'], 1, 1), NE: parse(['X.', 'XX'], 0, 1), E: parse(['.X', 'X.', '.X'], 0, 1), SE: parse(['XX', 'X.'], 0, 0), S: parse(['.X.', 'X.X'], 1, 0) }) },
    },
    greencrab: {
      big: { shut: set8({ N: parse(['XX'], 0, 0), NE: parse(['X.', 'XX'], 0, 1), E: parse(['X', 'X'], 0, 1), SE: parse(['XX', 'X.'], 0, 0), S: parse(['XX'], 0, 0) }),
        open: set8({ N: parse(['X.', 'XX'], 0, 1), NE: parse(['.X', 'XX'], 0, 1), E: parse(['.X', 'XX'], 0, 1), SE: parse(['XX', '.X'], 0, 0), S: parse(['XX', 'X.'], 0, 0) }) },
      fine: { shut: set8({ N: parse(['X'], 0, 0), NE: parse(['X'], 0, 0), E: parse(['X'], 0, 0), SE: parse(['X'], 0, 0), S: parse(['X'], 0, 0) }),
        open: set8({ N: parse(['X', 'X'], 0, 1), NE: parse(['.X', 'X.'], 0, 1), E: parse(['XX'], 0, 0), SE: parse(['X.', '.X'], 0, 0), S: parse(['X', 'X'], 0, 0) }) },
    },
  };
  const CRAB = {
    crab: {
      N: { map: parse(['.BBBB.', 'bbbbbb', 'bbbbbd', '.dddd.'], 3, 4), back: [0, 1], right: { sh: [2, -4], wr: [2, -5], way: 'N' }, left: { sh: [-2, -4], wr: [-3, -5], way: 'N' },
        legsR: [[[3, -4], [4, -5], [5, -5]], [[3, -3], [4, -3], [5, -4]], [[3, -2], [4, -2], [5, -1]], [[2, -1], [3, 0], [4, 0]]],
        legsL: [[[-4, -4], [-5, -5], [-6, -5]], [[-4, -3], [-5, -3], [-6, -4]], [[-4, -2], [-5, -2], [-6, -1]], [[-3, -1], [-4, 0], [-5, 0]]] },
      NE: { map: parse(['BBB..', 'bbbbb', 'bbbbb', '.dddd'], 3, 4), back: [-1, 0.7], right: { sh: [1, -3], wr: [2, -4], way: 'E' }, left: { sh: [-1, -4], wr: [-1, -5], way: 'N' },
        legsR: [[[2, -2], [3, -2], [4, -2]], [[2, -1], [3, -1], [4, 0]], [[1, 0], [2, 1], [3, 1]], [[-1, 0], [-1, 1], [0, 2]]],
        legsL: [[[-3, -5], [-4, -6], [-4, -7]], [[-4, -4], [-5, -5], [-6, -5]], [[-4, -3], [-5, -3], [-6, -3]], [[-4, -2], [-5, -1], [-6, -1]]] },
      E: { map: parse(['.BB.', 'bbbb', 'bbbb', 'bbbd', '.dd.'], 2, 4), back: [-1, 0], right: { sh: [1, 0], wr: [2, 0], way: 'E' }, left: { sh: [1, -4], wr: [2, -3], way: 'E' },
        legsR: [[[1, 1], [2, 2], [2, 3]], [[0, 1], [0, 2], [1, 3]], [[-1, 1], [-1, 2], [-2, 3]], [[-2, 0], [-3, 1], [-3, 2]]],
        legsL: [[[1, -5], [2, -6], [2, -7]], [[0, -5], [0, -6], [1, -7]], [[-1, -5], [-1, -6], [-2, -7]], [[-2, -4], [-3, -5], [-3, -6]]] },
      SE: { map: parse(['..BBB', 'bbbbb', 'bbbbb', 'dddd.'], 3, 4), back: [-1, -0.7], right: { sh: [0, -1], wr: [0, 0], way: 'S' }, left: { sh: [1, -2], wr: [2, -2], way: 'E' },
        legsR: [[[-2, 0], [-2, 1], [-2, 2]], [[-3, 0], [-4, 1], [-4, 2]], [[-4, -1], [-5, 0], [-6, 0]], [[-4, -2], [-5, -2], [-6, -2]]],
        legsL: [[[2, -4], [3, -4], [4, -4]], [[2, -5], [3, -6], [4, -6]], [[1, -5], [1, -6], [2, -7]], [[-1, -5], [-1, -6], [-1, -7]]] },
      S: { map: parse(['.BBBB.', 'bbbbbb', 'bbbbbd', '.dddd.'], 3, 4), back: [0, -1], right: { sh: [-2, -1], wr: [-3, 0], way: 'S' }, left: { sh: [1, -1], wr: [1, 0], way: 'S' },
        legsR: [[[-4, -1], [-5, 0], [-6, 0]], [[-4, -2], [-5, -2], [-6, -1]], [[-4, -3], [-5, -3], [-6, -4]], [[-3, -4], [-4, -5], [-5, -5]]],
        legsL: [[[3, -1], [4, 0], [5, 0]], [[3, -2], [4, -2], [5, -1]], [[3, -3], [4, -3], [5, -4]], [[2, -4], [3, -5], [4, -5]]] },
    },
    greencrab: {
      N: { map: parse(['PPb', 'bbb', '.d.'], 1, 2), back: [0, 1], right: { sh: [1, -2], wr: [1, -3], way: 'N' }, left: { sh: [-1, -2], wr: [-1, -3], way: 'N' },
        legsR: [[[2, -2]], [[2, -1]], [[1, 0]], [[2, 0]]].map((l, i) => (i === 2 ? [[1, 0], [2, 1]] : l)), legsL: [[[-2, -2]], [[-2, -1]], [[-1, 0], [-2, 1]], [[-2, 0]]] },
      NE: { map: parse(['PPb', 'bbb', '.db'], 1, 2), back: [-1, 0.7], right: { sh: [1, -1], wr: [2, -2], way: 'E' }, left: { sh: [-1, -2], wr: [0, -3], way: 'N' },
        legsR: [[[2, -1]], [[2, 0]], [[1, 1]], [[0, 1]]], legsL: [[[-1, -3]], [[-2, -2]], [[-2, -1]], [[-1, 0]]] },
      E: { map: parse(['.PP', 'bbb', '.db'], 1, 2), back: [-1, 0], right: { sh: [1, 0], wr: [2, 0], way: 'E' }, left: { sh: [1, -2], wr: [2, -2], way: 'E' },
        legsR: [[[1, 1]], [[0, 1]], [[0, 1], [-1, 1]], [[-1, 0]]], legsL: [[[1, -3]], [[0, -3]], [[0, -3], [-1, -3]], [[-1, -2]]] },
      SE: { map: parse(['.PP', 'bbb', 'dbb'], 1, 2), back: [-1, -0.7], right: { sh: [0, 0], wr: [0, 1], way: 'S' }, left: { sh: [1, -1], wr: [2, -1], way: 'E' },
        legsR: [[[-1, 1]], [[-2, 0]], [[-2, 0], [-2, 1]], [[-2, -1]]], legsL: [[[2, -2]], [[1, -3]], [[0, -3]], [[-1, -2]]] },
      S: { map: parse(['.PP', 'bbb', 'bbd'], 1, 2), back: [0, -1], right: { sh: [-1, 0], wr: [-1, 1], way: 'S' }, left: { sh: [1, 0], wr: [1, 1], way: 'S' },
        legsR: [[[-2, 0]], [[-2, -1]], [[-1, -2], [-2, -3]], [[-2, -2]]], legsL: [[[2, 0]], [[2, -1]], [[1, -2], [2, -3]], [[2, -2]]] },
    },
  };
  const CACT = {
    rear: { jaw: 'open', up: 1, N: [[0, -1, 'N'], [0, -1, 'N']], NE: [[0, -1, 'NE'], [0, -1, 'N']], E: [[0, -1, 'NE'], [0, -2, 'NE']], SE: [[-1, 0, 'S'], [0, -2, 'NE']], S: [[-1, -3, 'N'], [1, -3, 'N']] },
    defend: { jaw: 'open', up: 0, N: [[1, 0, 'NE'], [0, 0, 'NW']], NE: [[0, 1, 'E'], [-1, 0, 'N']], E: [[0, 1, 'SE'], [0, -1, 'NE']], SE: [[-1, 0, 'S'], [0, -1, 'NE']], S: [[0, 0, 'SW'], [1, 0, 'SE']] },
    rest: { jaw: 'shut', up: 0, N: [[-1, 0, 'N'], [1, 0, 'N']], NE: [[0, 0, 'E'], [0, 0, 'N']], E: [[0, 0, 'E'], [0, 0, 'E']], SE: [[0, 0, 'S'], [0, 0, 'E']], S: [[1, 0, 'S'], [0, 0, 'S']] },
  };
  CACT.walk = CACT.crawl = CACT.feed = CACT.sidle = { jaw: 'shut', up: 0 }; CACT.burrow = CACT.rest;
  const REACH = [3, 2, 1, 2];                                     // the sidle: how far out the leading feet stand, by frame; the others are 4 less that
  function facingCrab(tab, h) { if (!FLIP[h]) return tab[h]; const m = tab[FLIP[h]], w = Math.min(...m.map.map((q) => q[0])) + Math.max(...m.map.map((q) => q[0])), X = ([x, y]) => [w - x, y];
    const C = (c) => ({ sh: X(c.sh), wr: X(c.wr), way: TURN[c.way] });
    return { map: m.map.map(([x, y, c]) => [w - x, y, c]), back: [-m.back[0], m.back[1]], right: C(m.left), left: C(m.right), legsR: m.legsL.map((l) => l.map(X)), legsL: m.legsR.map((l) => l.map(X)) }; }
  function crab(kind, state, f, h) {
    if (state === 'lay') { state = 'rest'; f = 0; }
    const P = make(), D = facingCrab(CRAB[kind], h), A = CACT[state], aa = A[FLIP[h] || h] ? act(A, h) : null, small = kind === 'greencrab';
    for (const [x, y, c] of D.map) { const [part, t] = LETTER[c]; P.put(x, y, t, part, true); }
    if (state === 'burrow' && f) return sink(P.px, f, small);
    if (A.up) { const s = [...P.px].map(([k, v]) => [...k.split(',').map(Number), v]); for (const [x, y] of s) P.put(x, y, 1, 'shell', true); for (const [x, y, v] of s) P.put(x, y - 1, v.t, v.part, true); }
    const n = f || 0;
    for (const [L, o, lead] of [[D.legsR, 0, 1], [D.legsL, 1, 0]]) gait(state, n, o, state === 'sidle' ? (n & 1) * 2 : o * 2).forEach((i) => {
      let reach = small ? 9 : state === 'sidle' ? (lead ? REACH[n] : 4 - REACH[n]) : state === 'rest' ? 1 : 2; if (small && state === 'sidle' && (lead ? n === 2 : n === 0) && i !== 0) return;
      if (state === 'burrow') reach = 3; if (small && state === 'rest' && i > 0) return;
      L[i].slice(0, reach).forEach(([x, y]) => P.put(x, y, 1, 'leg', false)); });
    [['right', 'big', 'claw+'], ['left', 'fine', 'claw-']].forEach(([side, size, part], i) => {
      const c = D[side], m = aa ? aa[i] : [0, 0, c.way]; let wr = [c.wr[0] + (small ? 0 : m[0]), c.wr[1] + (small ? (state === 'rear' ? -1 : 0) : m[1])], st = CRAB_CLAW[kind][size][A.jaw][m[2]];
      if (state === 'rest' && n && i) st = st.slice(0, -1).concat([]);
      if (state === 'feed' && i && n) { const k = n === 2 ? 1 : 0.5, r = D.right.wr, l = c.wr, mid = [(r[0] + l[0]) / 2, (r[1] + l[1]) / 2]; wr = [Math.round(l[0] + (mid[0] - l[0]) * k), Math.round(l[1] + (mid[1] - l[1]) * k)]; if (n === 3) st = CRAB_CLAW[kind].fine.open[m[2]]; }
      if (!small) arm(P, c.sh, wr, part); stamp(P, st, wr[0], wr[1], part);
    });
    return P.px;
  }
  // digging in: the legs and claws go first, then the shell from its edges, down to the top of the back
  function sink(px, f, small) {
    let q = [...px].map(([k, v]) => { const [x, y] = k.split(',').map(Number); return [x, y + (f > 1 ? 1 : 0), v]; });
    const rows = () => { const y = q.map((p) => p[1]); return [Math.min(...y), Math.max(...y)]; };
    if (f > 1) { const [, y1] = rows(); q = q.filter((p) => p[1] < y1); }
    if (f > 2) { const [y0] = rows(), top = q.filter((p) => p[1] === y0).map((p) => p[0]), a = Math.min(...top), n = small ? 2 : Math.min(4, Math.max(3, top.length));
      const v = { t: small ? 2 : 3, part: small ? 'patch' : 'shell' }; q = []; for (let i = 0; i < n; i++) q.push([a + i, y0 + 1, v]); }
    return new Map(q.map(([x, y, v]) => [x + ',' + y, v]));
  }
  const draw = (kind, state, frame, dir) => { const h = H8[((dir % 8) + 8) % 8]; return kind === 'lobster' ? lobster(state, frame || 0, h) : crab(kind, state, frame || 0, h); };
  root.CrustPixels = { draw, H8 };
})(typeof globalThis !== 'undefined' ? globalThis : this);

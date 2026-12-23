/* Hidden Harbours: PEOPLE FROM PARTS, the pieces: the face.
   Every piece a player can choose is one row, under its slot. Keys are append-only: a saved look holds them. The id is part.<slot>.<key>.
   label  what the player reads          size  what it shows at game size: 'yes', 'some' (a pixel or two, or from one side only), 'close' (only in the creator's close view)
   The face is drawn in whole pixels: column 0 is the nose, 1 the eye, counted outward; row 0 is the eye row, counted down. The upper half of the eye is row -1, a brow stands in row -2, the mouth is row 2, and on a grown head that is the chin too. */
(function (root) {
  'use strict';
  const C = root.CharacterIso13, S = root.CharacterPartsPieces = root.CharacterPartsPieces || {};
  /* a mark's cell for brows and eyes names a rig row: 1 is row -2, 2 row -1, 3 row 0. Two rows more over them, so a brow can stand clear of the eye with skin between: 0 is row -3 and -1 is row -4 (nothing in the rig asks for them) */
  if (C.ROWP[-1] == null) { C.ROWP[-1] = -3; C.ROWP[-2] = -4; }

  /* ============================ NOSES ============================ */
  /* a nose is the rig's four planes with other numbers: low, high and tip are face heights, wide and bridge shares of its width, out how far the tip stands (m, at the rig's own head size) */
  const nose = (o) => Object.assign({ low: 1.226, high: 1.284, wide: 1, bridge: 1, tip: 1.236, out: 0.040 }, o);
  /* none of them reaches the eye row from ahead: a nose that does stands in the far eye's pixel from the diagonal on a narrow face, and the rig then moves the pair or loses the eye. So a nose is told by three pixels under the eyes (its tip and one each side, lit or in shadow) and by its reach in profile */
  const NOSES = {
    plain: { label: 'Plain', size: 'some', gm: nose({}) },
    button: { label: 'Small', size: 'some', gm: nose({ low: 1.181, high: 1.246, wide: 0.837, bridge: 1.078, tip: 1.194, out: 0.015 }) },
    broad: { label: 'Broad', size: 'some', gm: nose({ low: 1.218, high: 1.258, wide: 3.393, bridge: 1.346, tip: 1.218, out: 0.031 }) },
    long: { label: 'Long', size: 'some', gm: nose({ low: 1.188, high: 1.277, wide: 1.679, bridge: 1.341, tip: 1.248, out: 0.06 }) },
    hooked: { label: 'Hooked', size: 'some', gm: nose({ low: 1.229, high: 1.29, wide: 1.974, bridge: 1.201, tip: 1.301, out: 0.056 }) },
    round: { label: 'Round', size: 'some', gm: nose({ low: 1.201, high: 1.272, wide: 2.251, bridge: 1.043, tip: 1.248, out: 0.046 }) },
    upturned: { label: 'Turned up', size: 'some', gm: nose({ low: 1.221, high: 1.287, wide: 1.763, bridge: 0.914, tip: 1.315, out: 0.043 }) },
    flat: { label: 'Flat', size: 'some', gm: nose({ low: 1.213, high: 1.283, wide: 1.821, bridge: 1.495, tip: 1.175, out: 0.034 }) }
  };

  /* ============================ BROWS ============================ */
  /* cells: [from column, to column, row, row, tone]. A near-black tone never touches the eye (it ran into it and made a black T): it stands a row clear, over the hair if the fringe is there. A tone let toward the skin (browsoft) may touch.
     up lifts the brow a row; knit brings it down a row and draws it in over the nose. */
  const shift = (cells, d, lo, hi) => cells.map(([a, b, r0, r1, m]) => [a, b, Math.max(lo, Math.min(hi, r0 + d)), Math.max(lo, Math.min(hi, r1 + d)), m]);
  const brow = (flat, knit) => ({ flat, up: shift(flat, -1, -1, 3), knit: knit || shift(flat, 1, -1, Math.max(1, ...flat.map((c) => c[3]))).concat([[0, 0, 1, 1, flat[0][4]]]) });
  const RIGBROW = { flat: [], up: [[1, 2, 1, 1, 'brow']], knit: [[1, 1, 1, 1, 'brow']] };
  const BROWS = {
    none: { label: 'Hidden by the hair', size: 'close', cells: RIGBROW },
    light: { label: 'Light', size: 'yes', cells: brow([[1, 2, 0, 0, 'browsoft']]) },
    dark: { label: 'Heavy', size: 'yes', cells: brow([[1, 2, 0, 0, 'brow']]) },
    outer: { label: 'Raised outside', size: 'yes', cells: brow([[1, 1, 1, 1, 'browsoft'], [2, 3, 0, 0, 'browsoft']]) },
    low: { label: 'Low outside', size: 'yes', cells: brow([[2, 2, 1, 1, 'browsoft'], [3, 3, 2, 2, 'browsoft']]), wide: brow([[1, 1, 1, 1, 'browsoft'], [2, 2, 2, 2, 'browsoft']]), wideLow: brow([[1, 1, 0, 0, 'browsoft'], [2, 2, 1, 1, 'browsoft']]) }, /* on wide-set eyes a column further in, or it falls off the side of a narrow head; and when they are low as well a row higher, or they cover it */
    arched: { label: 'Arched', size: 'yes', cells: brow([[2, 2, 0, 0, 'browsoft'], [1, 1, 1, 1, 'browsoft'], [3, 3, 1, 1, 'browsoft']]) },
    straight: { label: 'Low and straight', size: 'yes', cells: brow([[1, 2, 1, 1, 'browsoft']]), wideLow: brow([[1, 2, 0, 0, 'browsoft']]) }, /* it touches the eye; a row lower it lay over the dark pixel of it */
    bushy: { label: 'Bushy', size: 'yes', cells: brow([[1, 3, 0, 0, 'hairD'], [3, 3, 1, 1, 'hairD']]) },
    joined: { label: 'Joined', size: 'yes', cells: brow([[0, 2, 0, 0, 'brow']]) },
    worried: { label: 'Worried', size: 'yes', cells: brow([[1, 1, 0, 0, 'browsoft'], [2, 2, 1, 1, 'browsoft']]) }
  };

  /* ============================ EYES ============================ */
  /* the rig's shapes, and more in the same form: a list of cells for every state, and for a gaze the eye turned out (near, side, far) and the eye turned in (near, side). The pupil is always column 1; what stands beside it is always on the outside, the same on both eyes. */
  const RIG_EYES = { round: { label: 'Round', size: 'yes' }, narrow: { label: 'Narrow', size: 'yes' }, lidded: { label: 'Heavy lids', size: 'yes' } }, NEW_EYES = {
    wide: { label: 'Wide open', size: 'some', open: [[1, 1, 2, 3, 'ink'], [2, 2, 2, 2, 'glint']], half: [[1, 1, 3, 3, 'ink'], [2, 2, 3, 3, 'glint'], [1, 2, 2, 2, 'lid']], shut: [[1, 2, 3, 3, 'lid']], wide: [[1, 1, 2, 3, 'ink'], [2, 2, 2, 3, 'white']],
      gaze: { out: { near: [[2, 2, 2, 3, 'ink'], [1, 1, 2, 3, 'glint']], side: [[1, 1, 2, 3, 'ink'], [2, 2, 2, 3, 'glint']], far: [[1, 1, 2, 3, 'glint']] }, in: { near: 'open', side: [[1, 1, 3, 3, 'ink2'], [2, 2, 2, 3, 'glint']] } } },
    bright: { label: 'Bright', size: 'yes', open: [[1, 1, 2, 2, 'ink'], [1, 1, 3, 3, 'iris'], [2, 2, 3, 3, 'glint']], half: [[1, 1, 3, 3, 'iris'], [1, 1, 2, 2, 'lid']], shut: [[1, 2, 3, 3, 'lid']], wide: [[1, 1, 2, 2, 'ink'], [1, 1, 3, 3, 'iris'], [2, 2, 2, 3, 'white']],
      gaze: { out: { near: [[2, 2, 2, 2, 'ink'], [2, 2, 3, 3, 'iris'], [1, 1, 3, 3, 'glint']], side: [[1, 1, 2, 2, 'ink'], [1, 1, 3, 3, 'iris']], far: [[1, 1, 2, 3, 'glint']] }, in: { near: 'open', side: [[1, 1, 3, 3, 'ink2']] } } },
    lashes: { label: 'Long lashes', size: 'yes', open: [[1, 1, 2, 3, 'ink'], [2, 2, 2, 2, 'ink'], [2, 2, 3, 3, 'glint']], half: [[1, 1, 3, 3, 'ink'], [2, 2, 3, 3, 'ink'], [1, 1, 2, 2, 'lid']], shut: [[1, 2, 3, 3, 'ink']], wide: [[1, 1, 2, 3, 'ink'], [2, 2, 2, 2, 'ink'], [2, 2, 3, 3, 'white']],
      gaze: { out: { near: [[2, 2, 2, 3, 'ink'], [1, 1, 2, 2, 'ink'], [1, 1, 3, 3, 'glint']], side: [[1, 1, 2, 3, 'ink'], [2, 2, 2, 2, 'ink']], far: [[1, 1, 2, 2, 'ink'], [1, 1, 3, 3, 'glint']] }, in: { near: 'open', side: [[1, 1, 3, 3, 'ink2'], [2, 2, 2, 2, 'ink']] } } },
    almond: { label: 'Almond', size: 'some', open: [[1, 1, 2, 3, 'ink'], [2, 2, 3, 3, 'lid']], half: [[1, 1, 3, 3, 'ink'], [2, 2, 3, 3, 'lid'], [1, 1, 2, 2, 'lid']], shut: [[1, 2, 3, 3, 'lid']], wide: [[1, 1, 2, 3, 'ink'], [2, 2, 2, 3, 'white']],
      gaze: { out: { near: [[2, 2, 2, 3, 'ink'], [1, 1, 3, 3, 'lid']], side: [[1, 1, 2, 3, 'ink']], far: [[1, 1, 2, 3, 'white']] }, in: { near: 'open', side: [[1, 1, 3, 3, 'ink2']] } } },
    sleepy: { label: 'Sleepy', size: 'yes', open: [[1, 2, 3, 3, 'ink'], [1, 2, 2, 2, 'line']], half: [[1, 2, 3, 3, 'ink2'], [1, 2, 2, 2, 'lid']], shut: [[1, 2, 3, 3, 'lid']], wide: [[1, 1, 2, 3, 'ink'], [2, 2, 3, 3, 'white']],
      gaze: { out: { near: [[2, 2, 3, 3, 'ink'], [1, 2, 2, 2, 'lid']], side: [[1, 1, 3, 3, 'ink'], [1, 1, 2, 2, 'lid']], far: [[1, 1, 3, 3, 'white'], [1, 1, 2, 2, 'lid']] }, in: { near: 'open', side: [[1, 1, 3, 3, 'lid']] } } },
    small: { label: 'Small', size: 'yes', open: [[1, 1, 3, 3, 'ink']], half: [[1, 1, 3, 3, 'ink2']], shut: [[1, 1, 3, 3, 'lid']], wide: [[1, 1, 2, 3, 'ink']],
      gaze: { out: { near: [[2, 2, 3, 3, 'ink']], side: [[1, 1, 3, 3, 'ink']], far: [[1, 1, 3, 3, 'white']] }, in: { near: 'open', side: [[1, 1, 3, 3, 'ink2']] } } }
  };
  for (const [k, r] of Object.entries(NEW_EYES)) { if (!C.EYE_SHAPES[k]) C.EYE_SHAPES[k] = { open: r.open, half: r.half, shut: r.shut, wide: r.wide, gaze: r.gaze }; if (C.OPTIONS.eyeShape.indexOf(k) < 0) C.OPTIONS.eyeShape.push(k); }
  const EYES = {}; for (const [k, r] of Object.entries(Object.assign({}, RIG_EYES, NEW_EYES))) EYES[k] = Object.assign({}, C.EYE_SHAPES[k], { label: r.label, size: r.size });

  /* ============================ MOUTHS ============================ */
  /* cells: [column, + to the figure's right, row counted from the mouth's own, tone]; 'paint' is the lip colour chosen, or a rosy lip when none is. narrow is what is drawn on a chin with room for one pixel only.
     The mouth never comes up to the eyes: with low eyes or a high mouth it stops a row under them. */
  const eyeRow = (b) => b.eyeHeight === 'low' ? 1 : b.eyeHeight === 'high' ? -1 : 0;
  const mouth = (cells, narrow) => (X, b) => { const E = eyeRow(b), R = X.ROLES, see = (c, r) => X.seenB(180, -c, r); let base = Math.max(X.rowPx(6) + X.MH, E + 1); if (!see(0, base)) base = Math.max(base - 1, E + 1);
    const top = Math.min(...cells.map((c) => c[1])); if (base + top <= E && see(0, base + 1)) base++;
    for (const [c, r, m] of narrow && !(see(1, base) && see(-1, base)) ? narrow : cells) { const dy = base + r, g = Math.sign(c), a = Math.abs(c), mat = m !== 'paint' ? m : b.parts.lipCol === 'own' ? 'blush' : 'lips'; if (dy <= E) continue;
      const put = (role, yaw, dx) => { if (X.seenB(yaw, dx, dy)) X.markAt('mouth.flat', mat, role, yaw, dx, dy, g, 0.045); };
      put('front', 180, -c); if (!g) { put('diag', 135, -X.diagS); put('diag', 225, X.diagS); } else { put('diag', R.diag.yaw(g), R.diag.dx(g, a, X.diagS)); if (a < 2) put('far', R.far.yaw(g), R.far.dx(g, a, X.diagS)); } } };
  const MOUTHS = {
    plain: { label: 'Plain', size: 'some', draw: mouth([[0, 0, 'lip']]) },
    wide: { label: 'Wide', size: 'some', draw: mouth([[-1, 0, 'lip'], [0, 0, 'lip'], [1, 0, 'lip']], [[0, 0, 'mouth']]) },
    smile: { label: 'Smiling', size: 'some', draw: mouth([[-1, -1, 'lip'], [0, 0, 'lip'], [1, -1, 'lip']]) },
    painted: { label: 'Painted', size: 'some', draw: mouth([[0, 0, 'paint']]) },
    full: { label: 'Painted wide', size: 'yes', draw: mouth([[-1, 0, 'paint'], [0, 0, 'paint'], [1, 0, 'paint']], [[-1, -1, 'lip'], [0, 0, 'paint'], [1, -1, 'lip']]) },
    lopsided: { label: 'Lopsided smile', size: 'some', draw: mouth([[-1, 0, 'lip'], [0, 0, 'lip'], [1, -1, 'lip']], [[0, 0, 'lip'], [1, -1, 'lip']]) },
    frown: { label: 'Small frown', size: 'some', draw: mouth([[-1, 0, 'lip'], [0, -1, 'lip'], [1, 0, 'lip']], [[0, -1, 'lip']]) },
    grin: { label: 'Open smile', size: 'yes', draw: mouth([[-1, -1, 'lip'], [0, -1, 'white'], [1, -1, 'lip'], [0, 0, 'mouth']]) },
    paintedsmile: { label: 'Painted smile', size: 'yes', draw: mouth([[-1, -1, 'paint'], [0, 0, 'paint'], [1, -1, 'paint']]) }
  };

  /* ============================ DETAILS ============================ */
  /* cells: [column, row, tone, depth, 1 if it goes with the eyes when they are set higher, lower or wider]. A detail lies under the eyes, the mouth and the glasses, and never on a beard: where the beard is, that pixel is the beard's.
     two: the same on both sides; else the column's sign is the side (+ the figure's right). A face too narrow for the first of the cells takes the ones in narrow. */
  const HAIRY = /^(beard|hair|buzz)/, mid = (v) => { const c = [0, 0, 0]; for (const p of v) for (let i = 0; i < 3; i++) c[i] += p[i] / v.length; return c; };
  const onFace = (p, v) => { const a = v[0], b = v[1], c = v[2], u = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], w = [c[0] - a[0], c[1] - a[1], c[2] - a[2]], n = [u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0]], l = Math.hypot(...n) || 1; if (Math.abs((p[0] - a[0]) * n[0] + (p[1] - a[1]) * n[1] + (p[2] - a[2]) * n[2]) / l > 0.008) return false;
    for (let i = 0; i < v.length; i++) { const s = v[i], t = v[(i + 1) % v.length], e = [t[0] - s[0], t[1] - s[1], t[2] - s[2]], q = [p[0] - s[0], p[1] - s[1], p[2] - s[2]], x = [e[1] * q[2] - e[2] * q[1], e[2] * q[0] - e[0] * q[2], e[0] * q[1] - e[1] * q[0]]; if (x[0] * n[0] + x[1] * n[1] + x[2] * n[2] < -1e-9) return false; } return true; };
  const detail = (cells, two, narrow) => (X) => { const px = 1 / (C.PX * X.D.kH), [a, h] = cells[0], fits = [-1, 1].every((g) => X.seenB(180, g * a, h));
    for (const [c, r, m, db, eye] of narrow && !fits ? narrow : cells) for (const g of !c ? [0] : two ? [-1, 1] : [Math.sign(c)]) { const n = X.F.length; X.dot(m, g, Math.abs(c), r, { db: db || 0.0195, eye });
      for (let i = X.F.length - 1; i >= n; i--) { const p = mid(X.F[i].v); let hairy = false; for (let j = 0; j < n && !hairy; j++) { const f = X.F[j]; if (!HAIRY.test(f.mat)) continue; if (f.pt) { const q = mid(f.v); hairy = f.az === X.F[i].az && Math.hypot(p[0] - q[0], p[1] - q[1], p[2] - q[2]) < 0.3 * px; } else if (f.part === 'head') hairy = onFace(p, f.v) || X.F[i].v.some((c) => onFace(c, f.v)); } if (hairy) X.F.splice(i, 1); } } };
  const DETAILS = {
    freckles: { label: 'Freckles', size: 'yes', draw: detail([[2, 1, 'lid'], [3, 0, 'lid'], [0, 1, 'freckle', 0.075]], true, [[1, 1, 'freckle'], [0, 1, 'freckle', 0.075]]) },
    blush: { label: 'Rosy cheeks', size: 'yes', draw: detail([[2, 1, 'blush'], [3, 0, 'blush']], true, [[1, 1, 'blush'], [2, 0, 'blush']]) },
    moleleft: { label: 'Mole, left cheek', size: 'some', draw: detail([[-2, 1, 'mole', 0.0205]], false, [[-1, 1, 'lid', 0.0205]]) },
    moleright: { label: 'Mole, right cheek', size: 'some', draw: detail([[2, 1, 'mole', 0.0205]], false, [[1, 1, 'lid', 0.0205]]) },
    molelip: { label: 'Mole by the mouth', size: 'close', draw: detail([[-1, 2, 'mole', 0.0205]]) },
    scarbrow: { label: 'Scar through the brow', size: 'some', draw: detail([[-2, -2, 'scar', 0.06, 1], [-3, -1, 'scar', 0.06, 1]]) },
    scarcheek: { label: 'Scar on the cheek', size: 'some', draw: detail([[-2, 1, 'scar', 0.021], [-3, 0, 'scar', 0.021]], false, [[-1, 1, 'scar', 0.021], [-2, 1, 'scar', 0.021]]) },
    lines: { label: 'Laughter lines', size: 'some', draw: detail([[2, 1, 'lid', 0.0200], [1, 2, 'lid', 0.0200]], true, [[1, 1, 'lid', 0.0200]]) },
    rednose: { label: 'Sunburnt nose', size: 'some', draw: detail([[0, 1, 'blush', 0.085]]) }
  };

  /* ============================ GLASSES ============================ */
  /* before the glasses, whichever they are, the eyes are made level. A pixel of the eye that stands on the very edge of the face (a wide or low eye on a narrow one) shows on one side and not on the other when the head rolls.
     From ahead such a pixel is taken off both eyes; if it is the pupil's own, the pair stands a row higher or a column in, whichever is on the face. From the diagonals the pair stands a row higher if the far eye's foot is off the face. Returns where the pair stands, and the test for a pixel that holds on both sides (onF). */
  const EDGE = [[0.1, 0], [-0.1, 0], [0.08, 0.15], [-0.08, 0.15]], EYE_STATES = ['open', 'half', 'shut', 'wide', 'left', 'right'];
  const level = (X) => { const D = X.D, R = X.ROLES, A = C.ELEV * Math.PI / 180, ce = Math.cos(A), se = Math.sin(A), px = 1 / (C.PX * D.kH), y0 = D.HR[2][2], E = C.EYE_SHAPES[X.b.eyeShape], cosOf = (role) => Math.cos(R[role].az * Math.PI / 180);
    const hold = (role, yaw, dx, dy) => { const n = X.F.length, ok = EDGE.every(([a, h]) => X.markAt(null, 'lid', role, yaw, dx + a, dy + h, 0)); X.F.length = n; return ok; }, both = (f) => f(-1) && f(1), onF = (c, r) => both((g) => hold('front', 180, g * c, r)), farOn = (r) => both((g) => hold('far', R.far.yaw(g), R.far.dx(g, 1, X.diagS), r));
    const marksOf = (role) => X.FG.filter((f) => f.pt && /^eyes/.test(f.group) && Math.abs(f.az - cosOf(role)) < 1e-9 && (role !== 'front' || Math.abs(f.v[0][0] - f.v[1][0]) > Math.abs(f.v[0][1] - f.v[1][1]))), drop = (f) => X.FG.splice(X.FG.indexOf(f), 1);
    const each = (key, put) => { for (const st of EYE_STATES) for (const g of [-1, 1]) { const t = E[st] || E.gaze[(st === 'right') === (g > 0) ? 'out' : 'in'][key] || E.open; for (const [c0, c1, r0, r1, m] of t === 'open' ? E.open : t) for (let c = c0; c <= c1; c++) for (let r = r0; r <= r1; r++) put('eyes.' + st, m, g, c, X.rowPx(r)); } };
    const [up, inn] = [[0, 0], [1, 0], [0, 1], [1, 1]].find(([u, i]) => i <= X.ESP && onF(1 + X.ESP - i, X.EH - u)) || [0, 0];
    if (up || inn) { marksOf('front').forEach(drop); each('near', (k, m, g, c, r) => { const h = c + X.ESP - inn, v = r + X.EH - up; if (onF(h, v)) X.markAt(k, m, 'front', 180, -g * h, v, g, 0.06, 1); }); }
    else for (const f of marksOf('front')) { const p = mid(f.v); if (!onF(Math.round(Math.abs(p[0]) / px), Math.round(-((p[2] - D.eyeZ) * ce - (p[1] - y0) * se) / px))) drop(f); }
    const foot = X.EH + X.diagUp, lift = !farOn(foot) && farOn(foot - 1) ? 1 : 0;
    if (lift) { marksOf('diag').forEach(drop); each('near', (k, m, g, c, r) => { if (m !== 'ink3') X.markAt(k, m, 'diag', R.diag.yaw(g), R.diag.dx(g, c, X.diagS), r + foot - 1, g, 0.06, 1); }); each('far', (k, m, g, c, r) => { if (c < 2) X.markAt(k, m, 'far', R.far.yaw(g), R.far.dx(g, c, X.diagS), r + foot - 1, g, 0.06, 1); }); }
    return { up, wide: X.ESP - inn, lift, onF }; };
  /* a pair is a drawing of one side in five columns: B the bridge, P the pupil's, L the lens beside the pupil, R the outer rim; rows from the eye row. ahead is seen from the front and the diagonals, side in profile (F is the front of the rim there, L and R the arm).
     The lens is light beside the pupil, so the pupil always shows and a dark rim never makes one black shape with it. Wide-set eyes have their lens on the inside. Where the head is too narrow to carry the outer rim, the rim stands out beside it as a thin plate. */
  const specs = (ahead, side) => (X, eyes) => { const D = X.D, R = X.ROLES, px = 1 / (C.PX * D.kH), ce = Math.cos(C.ELEV * Math.PI / 180), se = Math.sin(C.ELEV * Math.PI / 180), FR = eyes.wide ? { B: 0, P: 2, L: 1, R: 3 } : { B: 0, P: 1, L: 2, R: 3 }, DG = { B: 0, P: 1, L: 2, R: 3 }, SD = { F: 0, P: 1, L: 2, R: 3 };
    for (const [k, r, m, d] of ahead) for (const g of k === 'B' ? [0] : [-1, 1]) { const db = d || 0.09, cf = FR[k], cd = DG[k], ry = r + X.EH - eyes.up, rd = r + X.EH + X.diagUp - eyes.lift;
      if (!g || eyes.onF(cf, ry)) X.markAt(null, m, 'front', 180, -g * cf, ry, g, db, 1); else if (k === 'R' && eyes.onF(cf - 1, ry) && X.seenB(180, cf - 1, ry) && X.seenB(180, 1 - cf, ry)) { const y = D.HR[2][2] - 0.02, x = g * cf * px, z = D.eyeZ + ((y - D.HR[2][2]) * se - ry * px) / ce, w = 0.49 * px, h = 0.49 * px / ce; X.put([[x - w, y, z - h], [x + w, y, z - h], [x + w, y, z + h], [x - w, y, z + h]], X.same(4, X.HD), m, 'face', { inside: [x, y - 0.1, z], minT: 0.66, db: 0.03 }); }
      if (!g) { X.markAt(null, m, 'diag', 135, -X.diagS, rd, 0, db, 1); X.markAt(null, m, 'diag', 225, X.diagS, rd, 0, db, 1); } else { X.markAt(null, m, 'diag', R.diag.yaw(g), R.diag.dx(g, cd, X.diagS), rd, g, db, 1); if (cd < 2) X.markAt(null, m, 'far', R.far.yaw(g), R.far.dx(g, cd, X.diagS), rd, g, db, 1); } }
    for (const [k, r, m] of side) for (const g of [-1, 1]) X.markAt(null, m, 'side', R.side.yaw(g), R.side.dx(g, SD[k], X.sideS), r + X.EH + X.sideDy, g, 0.09, 1); };
  /* goggles pushed up: a band round the head over whatever is on it (skin, hair or a hat), with two light windows. The band's edges are found where they show, seen from ahead: its foot a clear row over the brow row or, on a hat with a brim, on the crown just over it; the windows are the two rows over the first (one row when the eyes are set high: the crown is near). */
  const pushedUp = (X, eyes) => { const D = X.D, A = C.ELEV * Math.PI / 180, ce = Math.cos(A), se = Math.sin(A), px = 1 / (C.PX * D.kH), y0 = D.HR[2][2], hat = X.F.some((f) => f.part === 'hat' || f.part === 'hood'), on = hat ? /^(hat|hood)$/ : /^(head|hair)$/, room = /^(quiff|crest|natural)$/.test(X.b.parts.hairFront) ? 0.10 : 0.036 /* a front that stands up is pressed down only so far */, list = X.F.filter((f) => on.test(f.part) && !f.pt), top = Math.min(Math.max(...list.map((f) => Math.max(...f.v.map((p) => p[2])))), D.eyeZ + 0.40);
    const skull = (z, i) => { const H = D.HR, zc = 1.31 + (z - D.eyeZ) / D.zs; for (let k = 0; k + 1 < H.length; k++) if (zc <= H[k + 1][0]) return H[k][i] + (H[k + 1][i] - H[k][i]) * (zc - H[k][0]) / (H[k + 1][0] - H[k][0]); return H[5][i]; };
    const slice = (z) => { let w = 0, f = 0, k = 0; for (const q of list) for (let i = 0; i < q.v.length; i++) { const a = q.v[i], b = q.v[(i + 1) % q.v.length]; if (a[2] === b[2] || (a[2] - z) * (b[2] - z) > 0) continue; const t = (z - a[2]) / (b[2] - a[2]), x = a[0] + (b[0] - a[0]) * t, y = a[1] + (b[1] - a[1]) * t; if (!isFinite(x + y)) continue; w = Math.max(w, Math.abs(x)); f = Math.max(f, y); k = Math.max(k, -y); } if (hat) return [w, f, k]; return [Math.min(w, skull(z, 1) + room), Math.min(f, skull(z, 2) + room), Math.min(k, skull(z, 3) + room)]; };
    const row = (z, f) => -((z - D.eyeZ) * ce - (f + 0.012 - y0) * se) / px, step = 0.006; let z = top - 0.012, s = slice(z), foot = Math.max(X.EH, -0.9) - Math.max(eyes.up, eyes.lift - X.diagUp) - 2.68, brim = -9;
    if (hat) for (const q of list) { const v = q.v, n = [0, 0, 0]; v.forEach((a, i) => { const b = v[(i + 1) % v.length]; n[0] += (a[1] - b[1]) * (a[2] + b[2]); n[1] += (a[2] - b[2]) * (a[0] + b[0]); n[2] += (a[0] - b[0]) * (a[1] + b[1]); }); const h = Math.max(...v.map((a) => a[2])), y = Math.max(...v.map((a) => a[1])); if (Math.abs(n[2]) > 0.8 * Math.hypot(...n) && y > 0 && h < top - 0.04 && y > slice(h + 0.012)[1] + 0.012) brim = Math.max(brim, h); }
    while (row(z, s[1]) < foot && z - step > brim) { const t = slice(z - step); if (hat && t[1] - s[1] > 0.022) break; z -= step; s = t; }
    const zs = [z], fs = [s], low = Math.min(foot, row(z, s[1])), r0 = hat ? Math.floor(low + 0.65) - 0.65 : low; for (const r of [r0 - 1, r0 - (X.EH < 0 ? 2.4 : 2.7)]) { let u = zs[zs.length - 1], v = fs[fs.length - 1]; while (row(u, v[1]) > r && u < z + 0.4) { u += step; if (u < top - 0.006) { const n = slice(u); v = [Math.max(n[0], v[0] - 0.012), Math.max(n[1], v[1] - 0.03), Math.max(n[2], v[2] - 0.012)]; } } zs.push(u); fs.push(v); } for (const i of [0, 2]) fs[0][i] = Math.min(fs[0][i], fs[1][i] + 0.04);
    const drop = !hat && X.EH < 0 ? 0.02 : 0, ring = zs.map((h, i) => { const w = (Math.ceil(Math.max(fs[i][0], (i === 2 ? 2.4 : 2.6) * px) / px - 0.5) + 0.5) * px, f = fs[i][1] + (X.EH < 0 ? 0.0095 : 0.012), k = fs[i][2] + 0.010, c = 0.95 * px; const o = i === 2 ? h - drop : h; return [[w, f - c, o], [w - c, f, h], [c - w, f, h], [-w, f - c, o], [-w, c - k, h], [c - w, -k, h], [w - c, -k, h], [w, c - k, h]]; });
    const quad = (q, m, db) => X.put(q, X.same(4, X.HD), m, 'hat', { inside: [0, 0, q[0][2]], db }); for (let t = 0; t < 2; t++) for (let i = 0; i < 8; i++) if (!t || (hat || X.EH < 0 ? i === 1 : i < 3)) quad([ring[t][i], ring[t][(i + 1) % 8], ring[t + 1][(i + 1) % 8], ring[t + 1][i]], 'frame', 0.006);
    if (!hat) { const z0 = zs[0], z2 = ring[2][1][2], at = (h) => { const k = h < zs[1] ? 0 : 1, u = Math.max(0, Math.min(1, (h - zs[k]) / Math.max(1e-6, zs[k + 1] - zs[k]))); return fs[k][1] + (fs[k + 1][1] - fs[k][1]) * u; }; for (const q of X.F) if (q.part === 'hair') { if (q.db > 0.003 && q.v.some((p) => p[1] > 0 && p[2] > z0 && p[2] < z2)) q.db = 0; q.v = q.v.map((p) => p[1] > 0 && p[2] > z0 - 0.004 && p[2] < z2 + 0.012 && p[1] > at(p[2]) + 0.002 ? [p[0], at(p[2]) + 0.002, p[2]] : p); } } /* the band presses down the hair that would stand in front of it */
    const a = ring[1][1], b = ring[2][1]; for (const g of [-1, 1]) quad([[g * 0.5 * px, a[1] + 0.003, a[2]], [g * 2.5 * px, a[1] + 0.003, a[2]], [g * 2.1 * px, b[1] + 0.003, b[2] - (hat || X.EH >= 0 ? 0 : 0.02)], [g * 0.5 * px, b[1] + 0.003, b[2]]], 'glint', 0.012); };
  const F = 'frame', L = 'glint', ARM = [['F', -1, F], ['F', 0, F], ['L', -1, F], ['R', -1, F]], LENS = [['L', -1, 'pane'], ['L', 0, 'pane']];
  const GLASSES = {
    none: { label: 'None' },
    round: { label: 'Round', size: 'yes', draw: specs([['B', -1, F], ...LENS, ['L', -2, F], ['R', -1, F], ['R', 0, F], ['L', 1, F]], ARM) },
    square: { label: 'Square', size: 'yes', draw: specs([['B', -1, F], ...LENS, ['P', -2, F], ['L', -2, F], ['R', -2, F], ['R', -1, F], ['R', 0, F]], [['P', -2, F], ...ARM]) },
    big: { label: 'Big and round', size: 'yes', draw: specs([['B', -1, F], ...LENS, ['P', -2, F], ['L', -2, F], ['R', -1, F], ['R', 0, F], ['P', 1, F], ['L', 1, F]], [['P', -2, F], ['P', 1, F], ...ARM]) },
    toprim: { label: 'Top rim only', size: 'yes', draw: specs([['B', -2, F], ['P', -2, F], ['L', -2, F], ...LENS], [['P', -2, F], ['F', -1, F], ['F', 0, 'pane'], ['L', -1, F], ['R', -1, F]]) },
    dark: { label: 'Dark glasses', size: 'yes', draw: specs([['B', -1, F], ['P', -1, 'lens', 0.2], ['P', 0, 'lens', 0.2], ['L', -1, 'lens'], ['L', 0, 'lens'], ['R', -1, F]], [['F', -1, F], ['F', 0, 'lens'], ['P', -1, 'lens'], ['P', 0, 'lens'], ['L', -1, F], ['R', -1, F]]) },
    goggles: { label: 'Goggles, pushed up', size: 'yes', notOn: ['hood', 'captain', 'beret', 'bobble', 'headwrap', 'earflaps'], draw: (X, eyes) => { if (GLASSES.goggles.notOn.indexOf(X.b.hat) < 0) pushedUp(X, eyes); } } /* a hat with no level wall to sit on: they stay in the pocket */
  };
  /* a brow is painted on the forehead, over whatever hair or hat lies there. On the edge of a fringe, with skin under it, it reads as a brow; with hair above and below it read as a second pair of eyes. So a brow all of whose pixels lie deeper than the edge, seen from the heading it is drawn for, is left out; a joined one when more than half of them do. 'none' keeps the rig's own, which are the fringe's edge */
  const underHair = (X) => { if (X.b.parts.brows === 'none') return; const A = C.ELEV * Math.PI / 180, ce = Math.cos(A), se = Math.sin(A), TRI = []; for (const f of X.F) if (/^(hair|hat|hood|head)$/.test(f.part)) for (let i = 1; i + 1 < f.v.length; i++) TRI.push([f.v[0], f.v[i], f.v[i + 1], f.part !== 'head' || /^(hair|buzz)/.test(f.mat), (f.db || 0) / X.D.kH]);
    const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], x3 = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], dot3 = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
    /* is it hair that is seen at this pixel? the nearest face to the camera on the line through p says */
    const hid = (p, v) => { let near = -1e9, is = false; for (const T of TRI) { const e1 = sub(T[1], T[0]), e2 = sub(T[2], T[0]), h = x3(v, e2), d = dot3(e1, h); if (Math.abs(d) < 1e-12) continue; const s = sub(p, T[0]), u = dot3(s, h) / d; if (!(u >= 0 && u <= 1)) continue; const q = x3(s, e1), w = dot3(v, q) / d; if (!(w >= 0 && u + w <= 1)) continue; const at = dot3(e2, q) / d + T[4]; if (at > near) { near = at; is = T[3]; } } return is; };
    const step = 1 / (C.PX * X.D.kH * ce), seen = new Set(), ahead = {}, view = (f) => { const a = sub(f.v[1], f.v[0]), l = Math.hypot(a[0], a[1]); return [a[1] / l * ce, -a[0] / l * ce, se]; }, idOf = (f) => { const v = view(f); return Math.abs(v[0]) < 0.1 ? 'front ' + f.group : [f.group, f.side, v[0].toFixed(1), v[1].toFixed(1)].join(); }, list = X.FG.filter((f) => f.pt && /^brows/.test(f.group));
    const joined = X.b.parts.brows === 'joined', front = (f) => Math.abs(view(f)[0]) < 0.1, deep = new Map(list.map((f) => { const v = view(f), p = mid(f.v); const low = (n) => hid([p[0], p[1], p[2] - n * step], v); return [f, joined && front(f) ? low(0.6) || low(1) || low(1.4) : hid(p, v) && low(1)]; })); for (const f of list) { if (!deep.get(f)) seen.add(idOf(f)); if (front(f)) { const a = ahead[f.group] = ahead[f.group] || [0, 0]; a[0]++; if (deep.get(f)) a[1]++; } } for (const k in ahead) if (joined && ahead[k][1] * 2 > ahead[k][0]) seen.delete('front ' + k);
    /* and a pixel of a kept brow that lies in the hair is left out by itself, from a diagonal always, from ahead when the brow is a joined one: it lay across a fringe like a slot */
    const inHair = (f) => deep.get(f) && (!front(f) || joined);
    for (const f of list) if (!seen.has('front ' + f.group) || !seen.has(idOf(f)) || inHair(f)) X.FG.splice(X.FG.indexOf(f), 1); };
  /* a parting is drawn a little forward of the hair it lies in. Where the eyes stand high under a low hairline it would run down over one of them: it ends above them */
  const partingEnds = (X) => { const A = C.ELEV * Math.PI / 180, ce = Math.cos(A), se = Math.sin(A), up = (p) => p[2] * ce - p[1] * se, eyes = X.FG.filter((f) => f.pt && /^eyes/.test(f.group) && Math.abs(f.v[1][1] - f.v[0][1]) < 1e-4 && mid(f.v)[1] > 0); if (!eyes.length) return; const top = Math.max(...eyes.flatMap((f) => f.v.map(up))) + 0.002;
    for (const f of X.F) if (f.slot === 'hair_front' && f.db > 0.012 && f.v.some((p) => p[1] > 0 && up(p) < top)) f.v = f.v.map((p) => p[1] > 0 && up(p) < top ? [p[0], p[1], p[2] + (top - up(p)) / ce] : p); };
  for (const g of Object.values(GLASSES)) { const d = g.draw; g.draw = (X) => { partingEnds(X); underHair(X); const eyes = level(X); if (d) d(X, eyes); }; }
  const FRAMES = { black: '#23282d', brown: '#6b4326', gold: '#c39a3f', red: '#a83226', blue: '#3b5c92', clear: '#c9d3d3', silver: '#87939b', green: '#3d6b4c', plum: '#6c3b5e', orange: '#cc6f2c' };
  const LIPS = { own: '#000000', red: '#b5322b', rose: '#c4606a', plum: '#6f2f4a', coral: '#d0694a' };

  /* ============================ HEADS ============================ */
  /* the rig's seven, and three more in the same numbers: w the width at six heights (chin, jaw, cheek, temple, crown, cap), chin how far it stands forward, z the height, c how much the corners are cut */
  const HEADS = { round: { label: 'Round', size: 'yes' }, oval: { label: 'Oval', size: 'yes' }, square: { label: 'Square', size: 'yes' }, long: { label: 'Long', size: 'yes' }, heart: { label: 'Heart', size: 'yes' }, wide: { label: 'Wide jaw', size: 'yes' }, pear: { label: 'Pear', size: 'yes' },
    chinny: { label: 'Long jaw', size: 'yes', shape: { w: [1.30, 1.14, 0.98, 0.94, 0.96, 1.0], chin: 1.14, z: 1.16, c: 0.7 } }, narrow: { label: 'Narrow', size: 'yes', shape: { w: [0.90, 0.88, 0.88, 0.88, 0.88, 0.90], chin: 1, z: 1.04, c: 0.7 } }, short: { label: 'Short', size: 'yes', lowBrow: true, shape: { w: [1.12, 1.12, 1.12, 1.10, 1.10, 1.10], chin: 1, z: 0.86, c: 1 } } };
  for (const [k, r] of Object.entries(HEADS)) { if (r.shape) C.HEADS[k] = r.shape; if (C.OPTIONS.head.indexOf(k) < 0) C.OPTIONS.head.push(k); }

  Object.assign(S, { NOSES, BROWS, EYES, MOUTHS, DETAILS, GLASSES, FRAMES, LIPS, HEADS });
})(typeof globalThis !== 'undefined' ? globalThis : window);

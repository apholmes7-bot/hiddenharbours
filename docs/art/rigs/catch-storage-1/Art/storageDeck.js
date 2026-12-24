/* CATCH STORAGE, ON DECK: the small boats' fish tray (dry, on ice, or lidded) and the neighbours' crate with its lid off.
     StorageDeck.lid(dir), .stack(k)           pictures without a catch
     CatchContainers.deck, .deckIce, .open     containers for CatchFill
     StorageDeck.trayFaces(step, look, ice), .lidFaces(), .openFaces(step), .stackFaces()     the same as faces
   The tray is the carry kit's: 0.80 x 0.50 x 0.20 m, its blue, its hand holes; here every facing is at the true 40 degrees.  The crate
   is deck-crate-kit/deckCrateRig.js (loaded, never edited): 0.72 x 0.56 x 0.40 m, its sides pixel for pixel, its lid's light wood kept as the rim.
   dir turns counter-clockwise; both sheets run clockwise, so cell k is dir (8 - k) % 8.
   Loads after storageHeld.js.  Exposes globalThis.StorageDeck. */
(function (root) {
  'use strict';
  const F = root.StorageFaces, HE = root.StorageHeld, CR = root.DeckCrate, IS = root.IsoSolid, q = F.quad;
  const MATS = { PLASTIC: ['#1f3345', '#2b4861', '#3a5f7d', '#4d7898', '#6992b0'], ICE: ['#b9cbd1', '#b9cbd1', '#b9cbd1', '#d3e0e2', '#e9f0ef'], LIDPLASTIC: ['#6d818d', '#8da0aa', '#a9b9c1', '#c0cdd2', '#d6dfe1'] };
  const L = 0.80, W = 0.50, H = 0.20, T = 0.03, N = 48, CX = 24, CY = 30, FILL = [0.055, 0.085, 0.125, 0.165];
  const rect = (x, y, z) => [[-x, -y, z], [x, -y, z], [x, y, z], [-x, y, z]];
  // four walls between two rectangles, outward (or inward)
  const walls = (a, b, mat, tone, part, inn) => a.map((p, i) => { const j = (i + 1) % 4; return inn ? q(p, b[i], b[j], a[j], mat, tone, part) : q(p, a[j], b[j], b[i], mat, tone, part); });
  function tub() {
    const o0 = rect(L / 2, W / 2, 0), o1 = rect(L / 2, W / 2, H), i1 = rect(L / 2 - T, W / 2 - T, H), i0 = rect(L / 2 - T, W / 2 - T, 0.02), f = walls(o0, o1, 'PLASTIC', -0.45, 'wall');
    o1.forEach((p, i) => { const j = (i + 1) % 4; f.push(q(p, o1[j], i1[j], i1[i], 'PLASTIC', 0, 'rim')); });
    f.push(...walls(i0, i1, 'PLASTIC', -1.5, 'in', true), q(...i0, 'PLASTIC', -3.4, 'in'));
    for (const s of [-1, 1]) { const x = s * (L / 2 + 0.002), P = [[x, -0.07, 0.125], [x, 0.07, 0.125], [x, 0.07, 0.175], [x, -0.07, 0.175]]; f.push(q(...(s > 0 ? P : P.reverse()), 'PLASTIC', -4, 'wall', { edge: 0.01 })); }
    for (const s of [-1, 1]) { const y = s * (W / 2 + 0.002), P = [[-L / 2 + 0.03, y, 0.07], [L / 2 - 0.03, y, 0.07], [L / 2 - 0.03, y, 0.10], [-L / 2 + 0.03, y, 0.10]]; f.push(q(...(s < 0 ? P : P.reverse()), 'PLASTIC', -1.45, 'wall', { edge: 0.01 })); }
    return f;
  }
  // ice: flat patches, one tone each, 0.18 m and more across
  const PATCH = [[-0.37, -0.12, [-3.4, -2, -1]], [-0.12, 0.16, [-1, -3.4, -2]], [0.16, 0.37, [-2, -1, -3.4]]], ROWS = [[-0.22, -0.07], [-0.07, 0.09], [0.09, 0.22]];
  const ice = (z) => PATCH.flatMap(([a, b, t]) => ROWS.map(([c, d], j) => q([a, c, z], [b, c, z], [b, d, z], [a, d, z], 'ICE', t[j], 'ice')));
  const memo = {}, once = (k, f) => memo[k] || (memo[k] = f());
  const paint = (faces, d, mats) => F.paint(faces, mats || MATS, { w: N, h: N, cx: CX, cy: CY, dir: d });
  const top = (z, d) => once('top' + z + '|' + d, () => paint(tub().concat([q(...rect(L / 2 - T, W / 2 - T, z), 'ICE', 0, 'surface')]), d).part);
  function tray(id, iced) {
    const c = { id, W: N, H: N, cx: CX, cy: CY, steps: ['few', 'half', 'full', 'brim'], half: [L / 2 - T - 0.02, W / 2 - T - 0.02], floor: 0.02, loose: 3, turnCost: 5, apart: 0.25, gap: 0.075, share: [1, 1, 1, 1], target: [0.28, 0.5, 0.78, 0.95], looks: ['fish', 'silver', 'ground', 'flat', 'shell', 'crust'], iced,
      view: (d) => once('view' + d, () => { const v = paint(tub(), d); return { w: N, h: N, rgba: v.rgba, part: v.part }; }), surface: (s) => FILL[Math.max(0, s)], mound: (d) => c.lowest(d) - 3,
      lowest: (d) => once('low' + d, () => { const p = c.view(d).part; return Math.floor(p.findIndex((k) => k === 'in' || k === 'rim') / N); }),
      zone: (s, d, small) => { const t = top(FILL[Math.min(s, 3)], d); if (s < 3 && !small) return (x, y) => t[y * N + x] === 'surface'; const cut = small ? [0.38, 0.56, 0.78, 1][s] : 1, B = F.cam(d);
        // loose shells: a heap that grows out from the middle; at brim it rounds over the rim
        return (x, y) => { const z = FILL[s], sy = (CY - y - 0.5) / 32, sx = (x + 0.5 - CX) / 32, gy = (sy - (z + (s === 3 ? 0.055 : 0)) * F.CE) / F.SE, X = sx * B.c + gy * B.s, Y = -sx * B.s + gy * B.c, r = Math.hypot(X / 0.37, Y / 0.22) / 1.42; return s === 3 ? r <= 0.8 || t[y * N + x] === 'surface' : t[y * N + x] === 'surface' && r <= cut; }; },
      wall: (p) => { const x = Math.max(-L / 2 + T, Math.min(L / 2 - T, p[0])), y = Math.max(-W / 2 + T, Math.min(W / 2 - T, p[1])); return (x === p[0] && y === p[1]) || p[2] >= H + 0.004 ? p : Math.abs(p[0] - x) + Math.abs(p[1] - y) > 0.012 ? [p[0], p[1], H + 0.006] : [x, y, p[2]]; } };
    if (iced) c.bed = (rgba, v, d, n) => { const p = once('ice' + n + '|' + d, () => paint(tub().concat(ice(FILL[Math.max(0, n)])), d)); for (let i = 0; i < N * N; i++) if (p.part[i] === 'ice') rgba.set(p.rgba.subarray(i * 4, i * 4 + 4), i * 4); };
    c.plan = (look, rnd) => trayPlan(look, rnd, iced); return c;
  }
  const PLAN = {
    ground: [[['cod', 1]], [['cod', 0]], [['cod', 0], ['cod', 1]], [['cod', 1], ['cod', 0], ['cod', 1]]],
    silver: [[['herring', 1], ['herring', 2], ['herring', 1]], [['herring', 1], ['herring', 2], ['herring', 1]], [['herring', 1], ['herring', 2], ['herring', 1], ['herring', 2]], [['herring', 2], ['herring', 1], ['herring', 2], ['herring', 1], ['herring', 2]]],
    flat: [[['flounder', 1]], [['flounder', 1], ['flounder', 0]], [['flounder', 1], ['flounder', 1]], [['flounder', 1], ['flounder', 1], ['flounder', 0], ['flounder', 1]]],
    fish: [[['cod', 0]], [['herring', 1], ['herring', 2], ['herring', 1]], [['cod', 1], ['herring', 1]], [['cod', 0], ['cod', 1], ['herring', 2], ['cod', 0]]],
    crust: [[['lobster', 0], ['crab', 0]], [['lobster', 0]], [['lobster', 0], ['crab', 0], ['lobster', 0]], [['lobster', 0], ['crab', 0], ['lobster', 0]]],
  };
  // blue herring sink into dry blue plastic: there the first two and every other one lie pale belly up; on white ice they show their backs
  function trayPlan(look, rnd, iced) { if (!PLAN[look]) return null; const out = [], crust = look === 'crust'; PLAN[look].forEach((list, step) => list.forEach(([k, z], i) => { const a = (i + rnd()) / list.length; out.push({ step, k, z, s: crust ? 'lay' : k === 'herring' && !iced && (step + i) % 5 < 3 && !(step === 0 && i === 2) ? 'belly' : 'deck', h: crust ? Math.floor(rnd() * 8) : rnd() < 0.5 ? 2 : 6, turn: crust ? [0] : [0, 1, -1], x: (rnd() * 2 - 1) * 0.35 * (k === 'cod' ? 0.25 : 0.75), y: (1 - 2 * a) * 0.2 * (step === 3 ? 0.7 : 0.9), up: 0, back: step === 1 && (k === 'cod' || k === 'flounder' || crust) }); })); return out; }

  // ---- the lid ----------------------------------------------------------------------------------------------------------------
  function lidFaces() { const l0 = rect(L / 2 + 0.012, W / 2 + 0.012, H - 0.03), l1 = rect(L / 2 + 0.012, W / 2 + 0.012, H + 0.02), p1 = rect(L / 2 - 0.05, W / 2 - 0.05, H + 0.021), M = 'LIDPLASTIC', f = walls(rect(L / 2, W / 2, 0), rect(L / 2, W / 2, H - 0.03), 'PLASTIC', -0.45, 'wall').concat(tub().filter((g) => g.part === 'wall' && g.edge), walls(l0, l1, M, -0.8, 'lid'));
    f.push(q(...l1, M, -0.5, 'lid'), q(...p1, M, -2, 'lid', { edge: 0.004 })); return f; }
  const lid = (d) => paint(lidFaces(), d);

  // ---- the neighbours' crate ----------------------------------------------------------------------------------------------------
  const CL = 0.72, CW = 0.56, CH = 0.40, CT = 0.045, CN = 36, OX = 18, OY = 24, R = CR.RAMPS, LIDWOOD = Object.values(R.LID).concat(R.SEAM);
  const CMATS = { INNER: ['#17100b', '#211810', '#2e2319', '#433325', '#5a4632'], RIM: R.LID };
  const inner = () => { const i1 = rect(CL / 2 - CT, CW / 2 - CT, CH), i0 = rect(CL / 2 - CT, CW / 2 - CT, 0.03), o1 = rect(CL / 2, CW / 2, CH), f = walls(i0, i1, 'INNER', -0.4, 'in', true); f.push(q(...i0, 'INNER', -4.4, 'in')); o1.forEach((p, i) => { const j = (i + 1) % 4; f.push(q(p, o1[j], i1[j], i1[i], 'RIM', -2, 'rim')); }); return f; };
  function open() {
    const c = { id: 'open', W: CN, H: CN, cx: OX, cy: OY, steps: ['part', 'full'], brim: 1, half: [CL / 2 - CT - 0.03, CW / 2 - CT - 0.03], floor: 0.03, loose: 3, apart: 0.5, target: [0.55, 0.95], looks: ['lobster'], surface: (s) => [0.22, 0.36][s], mound: (d) => c.lowest(d) - 3,
      view: (d) => once('open' + d, () => { const rgba = new Uint8ClampedArray(CR.render((8 - d) % 8)), m = F.paint(inner(), CMATS, { w: CN, h: CN, cx: OX, cy: OY, dir: d }), part = new Array(CN * CN).fill(null); for (let i = 0; i < CN * CN; i++) { if (!rgba[i * 4 + 3]) continue; const h = '#' + [0, 1, 2].map((k) => rgba[i * 4 + k].toString(16).padStart(2, '0')).join(''); part[i] = 'wall'; if (!LIDWOOD.includes(h)) continue; part[i] = 'rim'; if (m.part[i] === 'in') { rgba.set(m.rgba.subarray(i * 4, i * 4 + 4), i * 4); part[i] = 'in'; } else F.put(rgba, i, R.LID[3]); } return { w: CN, h: CN, rgba, part }; }),
      lowest: (d) => once('olow' + d, () => Math.floor(c.view(d).part.findIndex((k) => k === 'in' || k === 'rim') / CN)),
      zone: (s, d) => { if (s) return () => true; const m = once('ofill' + d, () => F.paint(inner().concat([q(...rect(CL / 2 - CT, CW / 2 - CT, 0.22), 'RIM', 0, 'surface')]), CMATS, { w: CN, h: CN, cx: OX, cy: OY, dir: d }).part); return (x, y) => m[y * CN + x] === 'surface'; },
      plan: (look, rnd) => [3, 4].flatMap((n, step) => Array.from({ length: n }, (_, i) => ({ step, k: 'lobster', s: 'lay', h: Math.floor(rnd() * 8), turn: [0], x: ((i + 0.5) / n * 2 - 1) * 0.24 + (rnd() - 0.5) * 0.1, y: (rnd() * 2 - 1) * 0.16, up: 0 }))),
      wall: (p) => { const x = Math.max(-CL / 2 + CT, Math.min(CL / 2 - CT, p[0])), y = Math.max(-CW / 2 + CT, Math.min(CW / 2 - CT, p[1])); return (x === p[0] && y === p[1]) || p[2] >= CH + 0.004 ? p : Math.abs(p[0] - x) + Math.abs(p[1] - y) > 0.015 ? [p[0], p[1], CH + 0.006] : [x, y, p[2]]; } };
    return c;
  }
  // two shut crates, one on the other: today's own picture twice, the upper one 0.40 m up
  const UP = Math.round(CH * F.CE * 32), SH = CN + UP;
  function stack(k) { const c = CR.render(k), o = new Uint8ClampedArray(CN * SH * 4); for (const dy of [UP, 0]) for (let i = 0; i < CN * CN; i++) if (c[i * 4 + 3]) o.set(c.subarray(i * 4, i * 4 + 4), (i + dy * CN) * 4);
    // the lower lid is hidden: where a rounding lets a pixel of it through, the board above it goes on
    for (let i = 0; i < CN * CN; i++) { const j = i + UP * CN, up = j < CN * CN && c[j * 4 + 3]; if (up || !c[i * 4 + 3]) continue; const h = '#' + [0, 1, 2].map((q) => c[i * 4 + q].toString(16).padStart(2, '0')).join(''); if (LIDWOOD.includes(h)) o.copyWithin(j * 4, (j - CN) * 4, (j - CN) * 4 + 4); } return { w: CN, h: SH, rgba: o }; }

  // ---- faces --------------------------------------------------------------------------------------------------------------------
  const r5 = (c) => +(+c).toFixed(5), tidy = (id, extra, mats, faces) => Object.assign({ id, units: 'metres', grip: null, ground: [0, 0, 0], light: 'tone step = round(light x 3 + 2.7 + tone), 0 to 4', keyline: false }, extra, { materials: mats, faces: faces.map((f) => { const v = f.v.length === 3 ? f.v.concat([f.v[2]]) : f.v, o = { v: v.map((p) => p.map(r5)), n: (f.n || F.normal(f.v)).map(r5), mat: f.mat, tone: r5(f.tone || 0), part: f.part || 'crate' }; if (f.edge) o.edge = r5(f.edge); if (f.twoSided) o.twoSided = true; return o; }) });
  function trayFaces(step, look, iced) { const c = root.CatchContainers.deck, n = c.steps.indexOf(step), base = tub().concat(iced ? ice(FILL[Math.max(0, n)]) : []), got = n < 0 ? { faces: [], mats: {}, animals: 0 } : HE.lay(iced ? root.CatchContainers.deckIce : c, look, step, 400 - base.length, iced ? FILL[n] : 0); return tidy('deck_tray', { step, look: look || null, ice: !!iced, animals: got.animals }, Object.assign({ PLASTIC: MATS.PLASTIC }, iced ? { ICE: MATS.ICE } : {}, got.mats), base.concat(got.faces)); }
  // today's crate faces: its own bias b is the tone, its own depth nudge db the edge
  const crateFaces = (dz) => CR.faces().map((f) => ({ v: f.v.map((p) => [p[0], p[1], p[2] + (dz || 0)]), mat: f.mat, tone: f.b || 0, edge: f.db || 0, part: 'crate' }));
  function openFaces(step) { const c = root.CatchContainers.open, side = crateFaces().filter((f) => f.mat !== 'SEAM' && f.mat !== 'LID'), base = side.concat(inner()), got = step === 'empty' ? { faces: [], mats: {}, animals: 0 } : HE.lay(c, 'lobster', step, 400 - base.length); return tidy('open_crate', { step, look: step === 'empty' ? null : 'lobster', animals: got.animals }, Object.assign({}, R, CMATS, got.mats), base.concat(got.faces)); }
  const stackFaces = () => tidy('crate_stack', { step: 'shut' }, R, crateFaces().concat(crateFaces(CH)));
  void IS;
  Object.assign(root.CatchContainers, { deck: tray('deck', false), deckIce: tray('deckIce', true), open: open() });
  root.StorageDeck = { lid, stack, trayFaces, lidFaces: () => tidy('deck_tray_lid', { step: 'lid' }, { PLASTIC: MATS.PLASTIC, LIDPLASTIC: MATS.LIDPLASTIC }, lidFaces()), openFaces, stackFaces, FILL, dims: { tray: [L, W, H], crate: [CL, CW, CH] }, stackCell: { w: CN, h: SH, px: OX, py: OY + UP } };
})(typeof globalThis !== 'undefined' ? globalThis : this);

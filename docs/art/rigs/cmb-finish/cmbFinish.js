/* cmbFinish.js: one finish for every Cumberland building (globalThis.CmbFinish): roofs, walls, windows, corners and foundations that look laid by
   hand, weathered by salt and lived in. A kit builds its house as before, then calls apply(C, from, opt): the faces laid since `from` are read back
   by their tags and dressed. Nothing here moves a wall, a door or a floor. Load after plaza-stores/nmcStores.js and nmc-shore-kit/lib/shoreLaneLib.js.
   Plan metres (e east, n north, z up). No dots, no dither, no outline: texture is whole shingles, sheets, boards and patches of two pixels or more.

   apply(C, from, {
     seed,                     the building's own number; the same seed always draws the same thing
     age    kept | tired | old
     roof   cedar | asphalt | slate | seam | tin | tar, or (face) => { kind, mat }
     roofMat                   the ramp of the roof (default: the kind's own)
     patch  how many mended areas the whole roof gets, 0 to 2 (default 1), on its widest slopes   . patchMat   . mendAt  [[e, n]]: one more on the slope nearest there
     sag    metres the ridge drops in its middle (default: 0.1 when old)
     moss   0..1               how much grows along the eaves
     walls  false to leave them
     wear   0..1               paint worn off at the foot and at the weather end (default by age)   . bare the ramp under the paint
     half   { from, to, mat }  a stretch of wall, 0..1 of its length, not painted yet
     win    { cur: [curtain ramps], bare, blind, plant, half (weights), dark: 0..1 rooms without a light, lamp, shop, stained, shut }
   })
   night(fr, m, night): paints the lit glass of a finished window into the night picture, by room. */
(function (root) {
  'use strict';
  const NS = root.NmcStores; if (!NS || !root.NmcShoreLane) throw new Error('cmbFinish.js: load nmcStores.js and shoreLaneLib.js first');
  const { TEX, F, box, stick, md, hsh } = NS.lib, fl = Math.floor, SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180), S = 32;

  // ---- ramps, dark to light. The fourth is the fill; close steps, so a shingle reads beside its neighbour without shouting -------------------------
  Object.assign(NS.RAMP, {
    rfCedar: ['#3d3b38', '#4b4945', '#5a5752', '#69665f', '#78746c', '#87837a', '#969188'], rfCedarN: ['#443c33', '#534a3f', '#63584c', '#736759', '#837667', '#938576', '#a29485'],
    rfCedarD: ['#2f2c29', '#3b3733', '#48433e', '#55504a', '#625c55', '#706961', '#7e776e'],
    rfAsphK: ['#212428', '#2b2f33', '#363a3f', '#41464b', '#4c5257', '#585e63', '#646a6f'], rfAsphG: ['#28302d', '#333c38', '#3e4844', '#4a5550', '#56625c', '#636f68', '#707c75'],
    rfAsphB: ['#312a27', '#3d3531', '#4a413c', '#574d47', '#645952', '#72665e', '#80736a'], rfAsphW: ['#4a4742', '#59554f', '#68645d', '#77736b', '#868179', '#959087', '#a39e95'],
    rfSlate: ['#232933', '#2d3540', '#38414d', '#434d5a', '#4f5967', '#5b6674', '#687381'], rfSlateP: ['#2a2631', '#36313e', '#433c4b', '#504858', '#5d5565', '#6b6272', '#79707f'],
    rfSlateG: ['#24302f', '#2f3c3b', '#3a4947', '#465653', '#526360', '#5f706c', '#6d7e79'],
    rfSeamR: ['#371b19', '#472421', '#582d29', '#683731', '#78423b', '#884e46', '#975c53'], rfSeamG: ['#1d2d28', '#273a33', '#31473f', '#3c554b', '#476358', '#547165', '#617f73'],
    rfSeamS: ['#33393d', '#40474b', '#4d555a', '#5b6368', '#697277', '#788186', '#879095'], rfTin: ['#434a4c', '#52595b', '#61696b', '#70797a', '#80888a', '#90989a', '#a0a8a9'],
    rfRust: ['#3f2c24', '#4e382d', '#5e4537', '#6e5241', '#7e604d', '#8d6e5a', '#9c7d69'], rfTar: ['#1e2021', '#282b2c', '#333637', '#3e4142', '#494d4d', '#555959', '#626665'],
    rfMoss: ['#2b3226', '#363f2f', '#424c39', '#4e5943', '#5b664e', '#687459', '#768266'], rfLead: ['#363c40', '#434a4e', '#51585d', '#5f676c', '#6d757a', '#7c848a', '#8b9398'],
    wSilver: ['#4d4a43', '#5d5951', '#6e6960', '#7f7a6f', '#908a7e', '#a19b8e'], wBrown: ['#3f3126', '#4f3e30', '#604c3b', '#715a47', '#826954', '#937962'], wCream: ['#78715d', '#8e866f', '#a49b82', '#b9b096', '#ccc3aa', '#dcd4bd'],
    wChalk: ['#74756f', '#8a8b84', '#a09f98', '#b4b4ac', '#c6c6bd', '#d6d6cd'], bareW: ['#4b463e', '#5b564c', '#6c665b', '#7d776a', '#8e887a', '#9f998b'], primer: ['#6d6a62', '#807d74', '#939087', '#a6a399', '#b8b5ab', '#c8c6bc'],
    trimO: ['#7c7a72', '#918f86', '#a6a49a', '#b9b7ad', '#cac8be', '#d8d6cd'], trimC: ['#857a5e', '#9c9072', '#b2a687', '#c6ba9c', '#d6ccb0', '#e4dbc3'],
    trimK: ['#1c2322', '#252e2c', '#2f3937', '#3a4543', '#46524f', '#53605c'], trimG: ['#1d2f26', '#263d32', '#304b3e', '#3b5a4b', '#476958', '#547866'], trimR: ['#3d1a17', '#4f221e', '#612b26', '#74352f', '#864139', '#974f46'],
    glassU: ['#141c22', '#1a242b', '#212d35', '#29363f', '#323f49', '#3b4a54'], glassL: ['#26353d', '#304149', '#3b4e57', '#475b65', '#546973', '#627882'],
    glassM: ['#35484f', '#41565e', '#4e646c', '#5c737b', '#6a828a', '#789199'],
    glassS: ['#0e1418', '#13191e', '#181f25', '#1d262c', '#232d34', '#2a353c'], glint: ['#6e8a92', '#7f9aa1', '#92abb1', '#a6bbc1', '#b9cbd0', '#ccdadd'],
    cuW: ['#62645f', '#747670', '#868881', '#989a92', '#a9aba2', '#b9bbb2'], cuR: ['#4a2324', '#5b2d2d', '#6c3837', '#7d4442', '#8e514e', '#9e605c'], cuB: ['#273646', '#324457', '#3e5267', '#4b6077', '#596f87', '#687e96'],
    cuY: ['#6b5a33', '#7d6b3f', '#8f7c4c', '#a18d5a', '#b19e6a', '#c0ae7b'], cuG: ['#2f4032', '#3b4e3e', '#485c4a', '#556a57', '#637864', '#728773'], blindW: ['#6c6a5e', '#7e7c6f', '#908e80', '#a2a092', '#b2b0a2', '#c1bfb2'],
    lampS: ['#8d7a4f', '#a08c5d', '#b39e6c', '#c5b07c', '#d5c18e', '#e3d1a2'], lampB: ['#2a1d14', '#35261b', '#413023', '#4e3b2c', '#5b4736', '#695441'], winLeaf: ['#1c2a1c', '#253624', '#2f432d', '#3a5037', '#465e42', '#536c4e'],
    goodA: ['#4c2620', '#61322a', '#763f35', '#8a4d41', '#9c5d50', '#ad6e60'], goodB: ['#2b3f4c', '#374e5d', '#445d6e', '#526d7f', '#617d8f', '#718d9e'], goodC: ['#6a5a2f', '#7f6d3c', '#93804a', '#a69259', '#b7a46a', '#c7b57d'],
    stR: ['#3c1a20', '#50232b', '#642d37', '#773844', '#894552', '#9a5461'], stB: ['#1c2c4a', '#25395c', '#30476e', '#3c5680', '#4a6691', '#5976a1'], stG: ['#1d3a2c', '#274a39', '#325a47', '#3e6a55', '#4c7a64', '#5b8a74'], stY: ['#66521f', '#7b642b', '#907738', '#a48a47', '#b69c58', '#c7ae6b'],
    lattice: ['#5f5f59', '#73736c', '#87877f', '#9a9a92', '#acaca3', '#bdbdb4'], brickO: ['#3f1e17', '#51281f', '#633328', '#754033', '#864e3f', '#965d4d'],
  });

  // ramps the house builder brings (north-creek/nmcCreekHouses.js), the same values, for the kits that load without it
  const LENT = { signG: ['#0e3a24', '#134a2e', '#195b39', '#216d45', '#2b7f52', '#378f5f'], cedarN: ['#5c3d22', '#724d2c', '#8a5f37', '#a07244', '#b48654', '#c69b68'], stoneW: ['#4a3f33', '#5e5142', '#736452', '#887863', '#9c8c76', '#b0a08a'], aqua: ['#173f4a', '#1f5462', '#28697a', '#348092', '#4596a8', '#5cadbd'], hydB: ['#2b3868', '#364787', '#4357a3', '#566aba', '#6e82cd', '#8d9edb'], tarpB: ['#23384a', '#2d475c', '#38566d', '#44667f', '#517690', '#6087a1'], char: ['#222528', '#2b2f33', '#353a3f', '#40464c', '#4c535a', '#5a6269'] };
  for (const k in LENT) if (!NS.RAMP[k]) NS.RAMP[k] = LENT[k];
  if (!TEX.vboard) TEX.vboard = (u) => { const i = fl(u / 0.15); if (md(u, 0.15) < 0.013) return -1; const h = hsh(i, 7, 101); return h < 0.28 ? -1 : h > 0.82 ? 1 : 0; };
  /* a face in a ramp nobody has named would be drawn in the table's first one, brick: stop instead */
  const known = (C, from) => { for (let i = from; i < C.out.length; i++) if (!NS.RAMP[C.out[i].mat]) throw new Error('CmbFinish: no ramp ' + C.out[i].mat + ' (' + C.out[i].tag + ')'); };

  // ---- vectors, and a convex shape in a plane's own (u, v) -------------------------------------------------------------------------------------
  const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], crs = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  const nrm = (a) => { const m = Math.hypot(a[0], a[1], a[2]) || 1; return [a[0] / m, a[1] / m, a[2] / m]; }, dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]);
  const plan = (f) => f.v.map(p => [-p[0], -p[1], p[2]]);
  /* keep the part of a convex polygon where ax >= v (or <= v) */
  function clip(Q, ax, v, ge) { const out = []; for (let i = 0; i < Q.length; i++) { const a = Q[i], b = Q[(i + 1) % Q.length], ia = ge ? a[ax] >= v - 1e-9 : a[ax] <= v + 1e-9, ib = ge ? b[ax] >= v - 1e-9 : b[ax] <= v + 1e-9;
    if (ia) out.push(a); if (ia !== ib) { const t = (v - a[ax]) / (b[ax] - a[ax]), q = [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t]; q[ax] = v; out.push(q); } } return out; }
  const cell = (Q, u0, u1, v0, v1) => { const R = clip(clip(clip(clip(Q, 0, u0, true), 0, u1, false), 1, v0, true), 1, v1, false); if (R.length < 3) return null; let a = 0; for (let i = 0; i < R.length; i++) { const p = R[i], q = R[(i + 1) % R.length]; a += p[0] * q[1] - q[0] * p[1]; } return Math.abs(a) > 2e-3 ? R : null; };
  /* a direction in the plan as the picture sees it: pixels right and up a metre along it, at the piece's facing */
  function onScreen(v, dir) { const th = dir * Math.PI / 4, ct = Math.cos(th), st = Math.sin(th), p0 = -v[0], p1 = -v[1]; return [(p0 * ct - p1 * st) * S, ((p0 * st + p1 * ct) * SE + v[2] * CE) * S]; }
  /* the map's west in the piece's frame: the weather comes from there */
  const WEST = { 4: [-1, 0], 6: [0, 1], 2: [0, -1], 0: [1, 0] };
  const pick = (list, h) => list[Math.min(list.length - 1, fl(h * list.length))];
  const lay = (C, pts, mat, tag, x) => { const f = F(C, pts, mat, { tag }); if (x) { f.uv = x.uv || null; f.tex = x.tex || null; f.b = x.b || 0; if (x.em) f.em = x.em; f.db = x.db || 0; } return f; };

  // ---- roofs -------------------------------------------------------------------------------------------------------------------------------------
  /* the six kinds. px: a course's height, w: a shingle's width, in the picture's pixels, so a slope reads the same whichever way it is turned */
  const ROOFS = {
    cedar: { mat: 'rfCedar', px: 5, w: 8, mend: 'rfCedarN', tones: [0.46, 0.94] }, asphalt: { mat: 'rfAsphK', px: 5, w: 10, mend: 'rfAsphG', tones: [0.46, 0.94] },
    slate: { mat: 'rfSlate', px: 6, w: 8, mend: 'rfSlateP', tones: [0.47, 0.93] }, seam: { mat: 'rfSeamS', panel: 14, sheet: 74, mend: 'rfRust' },
    tin: { mat: 'rfTin', panel: 24, sheet: 56, rib: 8, mend: 'rfRust' }, tar: { mat: 'rfTar', px: 26, w: 150, mend: 'rfAsphG', tones: [0.5, 0.9] } };
  /* a slope's own frame: u along its eave (its lowest level edge), v up it; per: metres to a pixel each way */
  function slopeOf(C, Q) { let k = -1, zl = 1e9; for (let i = 0; i < Q.length; i++) { const p = Q[i], q = Q[(i + 1) % Q.length]; if (Math.abs(p[2] - q[2]) < 0.02 && Math.hypot(q[0] - p[0], q[1] - p[1]) > 0.05 && p[2] < zl) { zl = p[2]; k = i; } }
    if (k < 0) return null; const p = Q[k], q = Q[(k + 1) % Q.length], ua = nrm([q[0] - p[0], q[1] - p[1], 0]); let va = null, far = 0;
    for (const r of Q) { const w = sub(r, p), u = dot(w, ua), v = [w[0] - u * ua[0], w[1] - u * ua[1], w[2] - u * ua[2]], l = Math.hypot(v[0], v[1], v[2]); if (l > far) { far = l; va = nrm(v); } }
    if (!va) return null; const U = onScreen(ua, C.dir), V = onScreen(va, C.dir), lu = Math.hypot(U[0], U[1]) || 1, across = Math.abs(U[0] * V[1] - U[1] * V[0]) / lu;
    const uv = Q.map(r => { const w = sub(r, p); return [dot(w, ua), dot(w, va)]; }); let n = nrm(crs(ua, va)); if (n[2] < 0) n = [-n[0], -n[1], -n[2]];
    return { O: p, ua, va, uv, n, L: dist(p, q), H: far, seen: across > 0.8, pu: 1 / lu, pv: 1 / Math.max(3, across), steep: Math.abs(U[1]) > Math.abs(U[0]), at: (u, v) => [p[0] + ua[0] * u + va[0] * v, p[1] + ua[1] * u + va[1] * v, p[2] + ua[2] * u + va[2] * v] }; }
  function roofTex(G, kind, seed, age) { const R = ROOFS[kind], old = age === 'old' ? 1 : age === 'tired' ? 0.5 : 0;
    if (R.rib || R.panel) { const pw = R.panel * G.pu, sh = R.sheet * G.pv, rib = 1.6 * G.pu;
      if (kind === 'seam') return (u, v) => { const i = fl(u / pw), m = md(u, pw); if (m < rib) return 1; if (m < rib * 2) return -2; const j = fl((v + (hsh(i, 1, seed) - 0.5) * sh * 0.7) / sh), h = hsh(i, j, seed + 3), g = hsh(fl(i / 5), fl(v / sh * 0.8), seed + 5) < 0.3 ? -1 : 0; return Math.max(-2, (h < 0.36 ? -1 : h > 0.84 ? 1 : 0) + g); };
      const rw = R.rib * G.pu; return (u, v) => { const j = fl(v / sh), i = fl((u + (j & 1) * pw / 2) / pw), m = md(u, rw), h = hsh(i, j, seed + 7), t = h < 0.34 ? -1 : h > 0.8 ? 1 : 0; if (md(v, sh) < 1.7 * G.pv) return -2; return Math.max(-2, Math.min(1, (m < rw * 0.5 ? -1 : 0) + t)); }; }
    const cv = R.px * G.pv, cw = R.w * G.pu, [b, c] = R.tones;
    return (u, v) => { const j = fl(v / cv), uo = u / cw + hsh(j, 1, seed) * 3, i0 = fl(uo), i = hsh(i0 >> 1, j, seed + 1) < 0.45 ? (i0 >> 1) * 2 : i0, h = hsh(i, j, seed + 2);
      const zone = hsh(fl((u / cw + hsh(j >> 1, 9, seed) * 4) / 11), fl(j / 5), seed + 4), g = zone < 0.22 ? 0.1 + 0.08 * old : zone > 0.84 ? -0.1 : 0, q = h - g; return q < b ? -1 : q < c ? 0 : 1; }; }   // two close tones and a rare third, as on the garden cape
  function roofSlope(C, f, o, k) { const Q0 = plan(f), G = slopeOf(C, Q0); if (!G) return; const kind = o.kind, R = ROOFS[kind], seed = o.seed * 31 + k * 7, tex = roofTex(G, kind, seed, o.age), mat = o.mat || R.mat, tag = f.tag === 'roof.plane' ? 'roof' : f.tag;
    const cv = (R.px || 8) * G.pv, cw = (R.w || R.panel) * G.pu, drop = (u, v) => { if (!G.sag) return 0; const t = Math.max(0, Math.min(1, (u - G.s0) / (G.s1 - G.s0))); return G.sag * 4 * t * (1 - t) * v / G.H; };
    const cuts = [-1e6, 1e6];
    // the ridge of an old roof hangs a little in its middle: the slope in strips, their tops on the hanging line
    const tops = G.uv.filter(q => q[1] > G.H - 0.02).map(q => q[0]); if (o.sag && o.top !== false && tops.length === 2 && Math.abs(tops[0] - tops[1]) > 6 && G.uv.length === 4) { G.sag = o.sag; G.s0 = Math.min(...tops); G.s1 = Math.max(...tops); }
    if (G.sag) { const ne = Math.ceil((G.s1 - G.s0) / 1.3); cuts.splice(1, 0, ...Array.from({ length: ne - 1 }, (_, i) => G.s0 + (G.s1 - G.s0) * (i + 1) / ne)); }
    // every piece laid on a hanging slope is cut at the strips' joints and lies on the strip's own flat, so nothing pokes through
    let over = 0; const put = (P, m, t, x) => { const db = x.db ? x.db + 0.0008 * (over++ % 60) : 0; for (let i = 0; i + 1 < cuts.length; i++) { const Q = cuts.length > 2 ? cell(P, cuts[i], cuts[i + 1], -1e6, 1e6) : P; if (Q) lay(C, Q.map(q => { const p = G.at(q[0], q[1]); if (G.sag) { const a = Math.max(G.s0, cuts[i]), b = Math.min(G.s1, cuts[i + 1]), h = Math.max(0, Math.min(1, (q[0] - a) / (b - a))); p[2] -= (drop(a, G.H) * (1 - h) + drop(b, G.H) * h) * q[1] / G.H; } return p; }), m, t, Object.assign({}, x, { uv: Q, db })); } };
    if (G.sag) put(G.uv, mat, tag, { tex, b: f.b });
    else lay(C, Q0, mat, tag, { uv: G.uv, tex, b: f.b });
    G.f = f; G.cap = tops.length === 2 ? tops : null; G.hang = (u) => drop(u, G.H); G.kind = kind; G.mat = mat; G.what = []; if (!G.seen) return G;
    // a stretch of courses in another material: each course its own ragged run, the shingles carrying on under it
    const mend = (u0, u1, j0, j1, m, t, rag, dt) => { for (let j = j0; j < j1; j++) { const a = u0 + fl(hsh(j, 1, seed + 40) * rag) * cw, b = u1 - fl(hsh(j, 2, seed + 41) * rag) * cw; if (b - a < cw) continue; const P = cell(G.uv, a, b, j * cv, (j + 1) * cv); if (P) put(P, m, t, { tex: dt ? (u, v) => Math.max(-2, Math.min(1, tex(u, v) + dt)) : tex, b: f.b, db: 0.015 }); } };
    const rows = fl(G.H / cv), aged = o.age === 'old' ? 1 : o.age === 'tired' ? 0.6 : 0.2;
    if (R.px) { // the starter course at the eave stands a tone down; mended areas; moss where the water sits
      mend(-1, G.L + 1, 0, 1, mat, 'roof.eave', 0, -1);
      const np = o.patches || 0;
      for (let p = 0; p < np; p++) { const w = Math.min(G.L * 0.4, 1.4 + 2.2 * hsh(p, 3, seed)), hr = Math.max(3, Math.min(rows - 2, 4 + fl(6 * hsh(p, 4, seed)))), seg = G.L / np, u0 = seg * p + (seg - w) * hsh(p, 5, seed), j0 = 1 + fl((rows - hr - 2) * hsh(p, 6, seed));
        mend(u0, u0 + w, j0, j0 + hr, o.patchMat || R.mend, 'roof.patch', 0, 0); G.what.push('a mended area'); }
      const ms = o.moss != null ? o.moss : aged * 0.5; if (ms > 0 && G.H > 1) { const step = 9 * cw; for (let u = 0, q = 0; u < G.L; u += step, q++) { if (hsh(q, 7, seed) > ms * 0.8) continue; const hm = 1 + fl(hsh(q, 8, seed) * (1 + 3 * ms)); for (let j = 0; j < hm; j++) { const a = u + j * cw * 1.2 + hsh(q, 9 + j, seed) * 2 * cw, b = u + step * (0.5 + 0.6 * hsh(q, 20 + j, seed)) - j * cw * 0.8; if (b - a > cw) { const P = cell(G.uv, a, b, j * cv, (j + 1) * cv); if (P) put(P, 'rfMoss', 'roof.moss', { tex, b: f.b, db: 0.02 }); } } } } }
    else { // metal: sheets put back in another colour, and a few wide runs of rust, each from a lap and none as long as its sheet
      const pw = R.panel * G.pu, sh = R.sheet * G.pv, np = o.patches || 0;
      for (let p = 0; p < np; p++) { const i = fl(hsh(p, 3, seed) * G.L / pw), j = fl(hsh(p, 4, seed) * G.H / sh), P = cell(G.uv, i * pw, (i + 1 + (hsh(p, 5, seed) > 0.6 ? 1 : 0)) * pw, j * sh, (j + 1) * sh); if (P) { put(P, o.patchMat || 'rfLead', 'roof.patch', { tex, b: f.b, db: 0.015 }); G.what.push('a sheet put back'); } }
      const ns = Math.min(4, Math.round(aged * (o.rust != null ? o.rust : 1) * G.L * 0.22)); for (let p = 0; p < ns; p++) { const u = fl(hsh(p, 11, seed) * G.L / (2 * G.pu)) * 2 * G.pu, j = Math.ceil(hsh(p, 12, seed) * G.H / sh), l = sh * (0.24 + 0.24 * hsh(p, 13, seed)), w = (9 + 2 * fl(hsh(p, 14, seed) * 3)) * G.pu;
        for (const [a, b, z] of [[u, u + w, 1], [u, u + Math.max(3 * G.pu, w * 0.5), 1.7]]) { const P = cell(G.uv, a, b, j * sh - l * z, j * sh); if (P) put(P, R.mend, 'roof.rust', { tex: (x, y) => Math.min(0, tex(x, y)), b: f.b, db: 0.02 }); } } }
    return G; }
  /* where two slopes cross, the lead of the valley; where they share an edge at the top, the ridge's own row of caps */
  function edges(C, L, o) { const seen = [];
    for (const G of L) if (G.cap) { const [a, b] = G.cap.map(u => G.at(u, G.H)), same = ([p, q]) => (dist(p, a) < 0.25 && dist(q, b) < 0.25) || (dist(p, b) < 0.25 && dist(q, a) < 0.25); if (seen.some(same) || dist(a, b) < 0.8) continue; seen.push([a, b]);
      if (!L.some(q => q !== G && q.cap && [a, b].every(p => q.cap.some(u => dist(q.at(u, q.H), p) < 0.2)))) continue;   // a shed roof has no ridge
      const metal = !ROOFS[G.kind].px, le = dist(a, b), step = metal ? 2.4 : 0.42, k = Math.max(1, Math.round(le / step)), d = nrm(sub(b, a)), t0 = Math.min(...G.cap), sg = G.cap[1] > G.cap[0] ? 1 : -1;
      for (let i = 0; i < k; i++) { const s0 = le * i / k, s1 = le * (i + 1) / k, h = hsh(i, k, o.seed + 60), p = (s) => { const u = G.cap[0] + sg * s, q = G.at(u, G.H); q[2] += 0.03 - G.hang(u) + (o.age === 'old' && h > 0.7 ? 0.03 : 0); return q; }; void d; void t0; stick(C, p(s0), p(s1), metal ? 0.13 : 0.15, G.mat, { tag: 'roof.ridgeCap', b: metal ? 0 : h < 0.22 ? -1 : h > 0.9 ? 1 : 0 }); } }
    for (let i = 0; i < L.length; i++) for (let j = i + 1; j < L.length; j++) { const A = L[i], B = L[j], dn = crs(A.n, B.n), l2 = dot(dn, dn); if (l2 < 0.02) continue; const d = nrm(dn), ca = dot(A.n, A.O), cb = dot(B.n, B.O), t1 = crs(B.n, dn), t2 = crs(dn, A.n), P = [0, 1, 2].map(x => (ca * t1[x] + cb * t2[x]) / l2);
      let lo = -1e6, hi = 1e6; for (const G of [A, B]) { const p = [dot(sub(P, G.O), G.ua), dot(sub(P, G.O), G.va)], q = [dot(d, G.ua), dot(d, G.va)], U = G.uv; let ar = 0; for (let a = 0; a < U.length; a++) { const r = U[a], s = U[(a + 1) % U.length]; ar += r[0] * s[1] - s[0] * r[1]; } const sg = Math.sign(ar);
        for (let a = 0; a < U.length; a++) { const r = U[a], s = U[(a + 1) % U.length], ex = s[0] - r[0], ey = s[1] - r[1], c0 = sg * (ex * (p[1] - r[1]) - ey * (p[0] - r[0])), c1 = sg * (ex * q[1] - ey * q[0]); if (Math.abs(c1) < 1e-9) { if (c0 < -1e-6) hi = -1e6; } else if (c1 > 0) lo = Math.max(lo, -c0 / c1); else hi = Math.min(hi, -c0 / c1); } }
      if (hi - lo < 0.5) continue; const a = [0, 1, 2].map(x => P[x] + d[x] * lo), b = [0, 1, 2].map(x => P[x] + d[x] * hi); if (Math.abs(a[2] - b[2]) < 0.12) continue;   // a ridge or a break, not a valley
      const share = (G, p) => { const u = dot(sub(p, G.O), G.ua), v = dot(sub(p, G.O), G.va); return G.uv.some((r, k) => { const s = G.uv[(k + 1) % G.uv.length], e = Math.hypot(s[0] - r[0], s[1] - r[1]); return Math.abs((s[0] - r[0]) * (v - r[1]) - (s[1] - r[1]) * (u - r[0])) / e < 0.05; }); }, m = [0, 1, 2].map(x => (a[x] + b[x]) / 2); if (share(A, m) && share(B, m)) continue;   // a hip: both slopes end there
      for (const [G, N] of [[A, B.n], [B, A.n]]) { let w = crs(G.n, d); if (dot(w, N) < 0) w = [-w[0], -w[1], -w[2]]; const q = (p, k) => [0, 1, 2].map(x => p[x] + w[x] * k + G.n[x] * 0.012); lay(C, [q(a, 0), q(b, 0), q(b, 0.09), q(a, 0.09)], 'rfLead', 'roof.valley', { b: -1, db: 0.03 }); } } }

  // ---- walls -------------------------------------------------------------------------------------------------------------------------------------
  /* boards and shingles: each its own length and tone, one plain step of shade under every sill. v is the height, in courses the camera draws three or four pixels tall */
  function wallTex(kind, seed, sills, foot) { const under = (u, v) => { for (const s of sills) { const d = s.z - v; if (d >= 0 && d < 0.2 && Math.abs(u - s.u) < s.w * 0.5) return true; } return false; };
    if (kind === 'vboard') return (u, v) => { const w = 0.2, i = fl(u / w), h = hsh(i, fl((v + hsh(i, 2, seed) * 3) / 2.6), seed), t = h < 0.34 ? -1 : h > 0.84 ? 1 : 0; return under(u, v) ? t - 1 : t; };
    if (kind === 'shingle') return (u, v) => { const c = 0.163, j = fl(v / c), uo = u / 0.2 + hsh(j, 3, seed) * 3, i0 = fl(uo), i = hsh(i0 >> 1, j, seed + 1) < 0.4 ? (i0 >> 1) * 2 : i0, h = hsh(i, j, seed + 2), t = h < 0.12 ? -2 : h < 0.4 ? -1 : h > 0.8 ? 1 : 0; return under(u, v) ? Math.max(-3, t - 1) : t; };
    return (u, v) => { const c = 0.163, j = fl((v - foot) / c), i = fl((u + hsh(j, 4, seed) * 4) / 2.3), h = hsh(i, j, seed + 5), t = j & 1 ? (h < 0.16 ? 0 : -1) : (h < 0.2 ? -1 : h > 0.86 ? 1 : 0); return under(u, v) ? Math.max(-2, t - 1) : t; }; }
  function walls(C, faces, o, glass) { const groups = new Map(), W = WEST[C.dir] || [-1, 0];
    for (const f of faces) { const kind = f.tex === TEX.clap ? 'clap' : f.tex === TEX.shingle ? 'shingle' : f.tex === TEX.vboard ? 'vboard' : null; if (!kind || !f.uv || !/^(house|wall|dormer|porch\.knee)/.test(f.tag || '') && !o.wallTag) continue; const P = plan(f); let n = [0, 0, 0]; for (let i = 1; i + 1 < P.length && Math.hypot(...n) < 1e-6; i++) n = crs(sub(P[i], P[0]), sub(P[i + 1], P[0])); n = nrm(n); if (Math.abs(n[2]) > 0.2) continue;
      if (n[0] < -1e-6 || (Math.abs(n[0]) < 1e-6 && n[1] < 0)) n = [-n[0], -n[1], -n[2]]; const key = n.map(v => v.toFixed(2)).join() + '|' + dot(n, P[0]).toFixed(2) + '|' + kind + '|' + f.mat; if (!groups.has(key)) groups.set(key, { kind, n, fs: [], d: dot(n, P[0]) }); groups.get(key).fs.push({ f, P }); }
    let g = 0; for (const G of groups.values()) { g++; const seed = o.seed * 17 + g * 5; let u0 = 1e9, u1 = -1e9, foot = 1e9; for (const { f } of G.fs) for (const q of f.uv) { u0 = Math.min(u0, q[0]); u1 = Math.max(u1, q[0]); foot = Math.min(foot, q[1]); }
      // the wall's own frame from one of its faces, so the sills over it are found in it
      const { f: f0, P: P0 } = G.fs[0]; let ia = 0, ib = 1; for (let i = 0; i < P0.length; i++) for (let j = 0; j < P0.length; j++) if (Math.abs(f0.uv[i][0] - f0.uv[j][0]) > Math.abs(f0.uv[ia][0] - f0.uv[ib][0])) { ia = i; ib = j; } const du = f0.uv[ib][0] - f0.uv[ia][0]; if (Math.abs(du) < 0.02) continue;
      const ua = [(P0[ib][0] - P0[ia][0]) / du, (P0[ib][1] - P0[ia][1]) / du, 0], uOf = (p) => f0.uv[ia][0] + (p[0] - P0[ia][0]) * ua[0] + (p[1] - P0[ia][1]) * ua[1], dz = P0[ia][2] - f0.uv[ia][1], O = [P0[ia][0] - ua[0] * f0.uv[ia][0], P0[ia][1] - ua[1] * f0.uv[ia][0]], at = (u, v) => [O[0] + ua[0] * u, O[1] + ua[1] * u, v + dz];
      const sills = glass.filter(q => Math.abs(dot(G.n, q.c) - G.d) < 0.2).map(q => ({ u: uOf(q.c), z: q.z0 - dz - 0.05, w: q.w + 0.1 }));
      const tex = wallTex(G.kind, seed, o.wear > 0.05 ? sills : [], foot), westEnd = ua[0] * W[0] + ua[1] * W[1], c = 0.163;
      for (const { f, P } of G.fs) { f.tex = tex;
        let over = 0; const run = (a, b, j, mat, t, dt) => { over++; const Q = cell(f.uv, a, b, foot + j * c, foot + (j + 1) * c); if (Q) lay(C, Q.map(q => at(q[0], q[1])), mat, t, { uv: Q, tex: dt || tex, b: f.b, db: 0.012 + 0.0004 * (over % 400) }); }; void P;
        if (o.half) { const a = u0 + (u1 - u0) * o.half.from, b = u0 + (u1 - u0) * o.half.to, top = Math.ceil((Math.max(...f.uv.map(q => q[1])) - foot) / c); for (let j = 0; j < top; j++) run(a + 0.5 * hsh(j, 1, seed), b - 0.7 * hsh(j, 2, seed), j, o.half.mat, 'wall.unpainted'); }
        if (o.wear <= 0.05 || G.kind === 'shingle' && !o.bareShingle) continue;
        // paint gone thin: at the foot, and at the end the weather reaches, course by course (boards that stand upright wear in tall runs)
        if (G.kind === 'vboard') { for (let u = fl(u0 / 0.2) * 0.2, i = 0; u < u1; u += 0.2, i++) { const h = hsh(i, 5, seed); if (h > 0.25 + o.wear * 0.5) continue; const Q = cell(f.uv, u, u + 0.2, foot, foot + 0.16 + o.wear * 0.8 * hsh(i, 6, seed)); if (Q) lay(C, Q.map(q => at(q[0], q[1])), o.bare, 'wall.worn', { uv: Q, tex, b: f.b, db: 0.012 }); } continue; }
        for (let j = 0; j < 5; j++) { const p = o.wear * [0.8, 0.5, 0.28, 0.14, 0.07][j]; for (let u = u0, i = 0; u < u1; i++) { const l = 0.45 + 1.1 * hsh(i, j, seed + 21); if (hsh(i, j, seed + 22) < p) run(u, u + l, j, o.bare, 'wall.worn'); u += l; } }
        const top = Math.ceil((Math.max(...f.uv.map(q => q[1])) - foot) / c); if (Math.abs(westEnd) > 0.5) for (let j = 2; j < top; j++) { const l = o.wear * 1.5 * hsh(j, 7, seed + 23) - 0.25; if (l > 0.2) run(westEnd > 0 ? u1 - l : u0, westEnd > 0 ? u1 : u0 + l, j, o.bare, 'wall.worn'); } } } }

  // ---- windows -----------------------------------------------------------------------------------------------------------------------------------
  /* every pane of glass as a room behind a frame: the frame's shadow at its head and side, the upper sash darker, one glint, and what the owner hung in
     it. The same parts light after dark by room: em 'win:<n>|<room>', the room A amber, B pale, C low; a dark room has no em, so the night picture leaves it */
  function readGlass(faces, mat) { const out = []; for (const f of faces) { if (f.mat !== (mat || 'glass') || f.v.length !== 4 || !/^(win|door|show|garage)\./.test(f.tag || '')) continue; const P = plan(f), zs = P.map(p => p[2]), z0 = Math.min(...zs), z1 = Math.max(...zs), lo = P.filter(p => p[2] < (z0 + z1) / 2); if (lo.length !== 2) continue; if (Math.abs(P[0][2] - P[1][2]) > 1e-6) continue; const a = P[0][2] === z0 ? P[0] : P[3], b = P[0][2] === z0 ? P[1] : P[2], w = Math.hypot(b[0] - a[0], b[1] - a[1]); if (w < 0.1) continue;
    const d = [(b[0] - a[0]) / w, (b[1] - a[1]) / w], out0 = [d[1], -d[0]]; out.push({ f, a, d, o: out0, w, z0, z1, c: [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2, z0] }); } return out; }
  function windows(C, glass, o, faces) { const W = Object.assign({ cur: ['cuW', 'cuY', 'cuB'], drapes: 4, half: 2, blind: 2, plant: 1.4, bare: 2, lamp: 0.3, dark: 0.25 }, o.win || {}), hung = pick(W.cur, hsh(o.seed, 1, 80)), gone = new Set(), done = new Map();
    const byEm = new Map(); for (const f of faces) if (f.mat === 'glassHi' && f.em && /^win/.test(f.em)) { if (!byEm.has(f.em)) byEm.set(f.em, []); byEm.get(f.em).push(f); }
    glass.forEach((q, k) => { const id = q.f.em || '', s = hsh(k, 2, o.seed + 81), s2 = hsh(k, 3, o.seed + 82), s3 = hsh(k, 4, o.seed + 83), side = byEm.get(id) || []; for (const f of side) gone.add(f); gone.add(q.f);
      if (side.length) { const p = plan(side[0])[0]; if ((p[0] - q.a[0]) * q.o[0] + (p[1] - q.a[1]) * q.o[1] < 0) q.o = [-q.o[0], -q.o[1]]; }
      const h = q.z1 - q.z0, w = q.w, big = w > 1.45, door = /^door|^garage/.test(q.f.tag), mode = o.winMode ? o.winMode(q, k) : null;
      let room = done.get(id); if (!room) { room = s3 < W.dark ? '-' : pick(['A', 'A', 'B', 'C'], s); done.set(id, room); } if (mode && mode.room) room = mode.room; const em = room === '-' || !id ? null : id + '|' + room, tag = q.f.tag;
      const M = (u, z, d) => [q.a[0] + q.d[0] * u + q.o[0] * d, q.a[1] + q.d[1] * u + q.o[1] * d, q.z0 + z], T = (u0, u1, z0, z1, d, mat, tex) => lay(C, [M(u0, z0, d), M(u1, z0, d), M(u1, z1, d), M(u0, z1, d)], mat, tag, { em, tex, uv: tex ? [[u0, z0], [u1, z0], [u1, z1], [u0, z1]] : null });
      const poly = (pts, d, mat) => lay(C, pts.map(p => M(p[0], p[1], d)), mat, tag, { em });
      if (h < 0.4 || w < 0.24) { const gu = w * (s < 0.5 ? 0.12 : 0.5); T(0, w, 0, h, 0, 'glassL'); T(0, w, h * 0.45, h, 0.001, 'glassU'); T(0, w, h - 0.09, h, 0.002, 'glassS'); poly([[gu, 0.02], [gu + 0.13, 0.02], [gu + 0.2, h - 0.1], [gu + 0.07, h - 0.1]], 0.003, 'glint'); return; }
      const zm = big || door ? h * 0.62 : h / 2; T(0, w, 0, zm, 0, 'glassL'); T(0, w, zm, h, 0, 'glassU'); T(0, w, 0, Math.min(0.13, h * 0.16), 0.002, 'glassM');   // the sill thrown back in the foot of the glass
      const what = (mode && mode.what) || (W.shop && big ? 'shop' : W.stained ? 'stained' : door ? 'bare' : (() => { const list = ['drapes', 'half', 'blind', 'plant', 'bare'], tot = list.reduce((a, x) => a + W[x], 0); let r = s2 * tot; for (const x of list) { r -= W[x]; if (r <= 0) return x; } return 'bare'; })());
      const cm = hsh(k, 5, o.seed + 84) < 0.75 ? hung : pick(W.cur, s), fold = (u, z) => z < 0.1 ? 1 : md(u, 0.19) < 0.085 ? -1 : 0;   // the hem catches the light
      if (what === 'drapes' || what === 'plant') { const cw = Math.min(w * 0.27, 0.5), t = 0.12 * w; for (const sg of [0, 1]) { const u = (x) => sg ? w - x : x, pts = [[u(0), 0], [u(cw * 0.75), 0], [u(cw + t * 0.3), h], [u(0), h]]; const f = poly(sg ? pts.reverse() : pts, 0.004, cm); f.tex = fold; f.uv = (sg ? pts : pts).map(p => [p[0], p[1]]); } T(0, w, h - 0.17, h, 0.0045, cm, fold); }
      if (what === 'half') { T(0, w, 0, zm * 0.92, 0.004, cm, fold); T(0, w, h - 0.15, h, 0.004, cm, fold); }
      if (what === 'blind') { const d = h * (0.3 + 0.45 * s); T(0, w, h - d, h, 0.004, 'blindW', (u, z) => z > h - 0.2 ? 1 : md(z, 0.17) < 0.085 ? -1 : 0); T(0, w, h - d, h - d + 0.05, 0.005, 'lampB'); }
      if (what === 'bare') { const bu = w * (s < 0.5 ? 0.5 : 0.1), bw = w * 0.3; poly([[bu, 0.02], [bu + bw, 0.02], [Math.min(w, bu + bw * 1.6), h - 0.08], [bu + bw * 0.6, h - 0.08]], 0.003, 'glassM'); }
      if (what === 'plant') { const u = w * (0.35 + 0.3 * s); T(u - 0.1, u + 0.1, 0, 0.16, 0.006, 'goodA'); poly([[u - 0.2, 0.2], [u - 0.06, 0.13], [u + 0.1, 0.13], [u + 0.22, 0.24], [u + 0.12, 0.44], [u - 0.02, 0.5], [u - 0.16, 0.4]], 0.007, 'winLeaf'); }
      if (what === 'shut') { T(0, w, 0, h, 0.004, 'bareW', (u, z) => { const i = fl(u / 0.2), q = hsh(i, k, o.seed + 95); return md(z - 0.3, h - 0.62) < 0.1 ? 1 : q < 0.4 ? -2 : q < 0.75 ? -1 : 0; }); T(0, w, h - 0.09, h, 0.006, 'glassS'); T(0, w, h * 0.42, h * 0.42 + 0.17, 0.006, 'cedarN'); T(0, w, h * 0.42 - 0.07, h * 0.42, 0.006, 'glassS'); }
      if (what === 'stained') { const nc = Math.max(2, Math.round(w / 0.22)), nr = Math.max(3, Math.round(h / 0.26)); for (let i = 0; i < nc; i++) for (let j = 0; j < nr; j++) { const mir = Math.min(i, nc - 1 - i); T(w * i / nc, w * (i + 1) / nc, h * j / nr, h * (j + 1) / nr, 0.004, pick(['stB', 'stY', 'stR', 'stG', 'stB', 'stY'], hsh(mir, j, o.seed + 90))); } }
      if (what === 'shop') { const nr = h > 1.5 ? 3 : 2; for (let r = 0; r < nr; r++) { const zb = h * 0.06 + r * (h * 0.78 / nr); T(0, w, zb - 0.06, zb, 0.003, 'lampB'); for (let u = 0.08, i = 0; u < w - 0.16; i++) { const gw = 0.12 + 0.2 * hsh(i, r, o.seed + k * 9 + 91), gh = Math.min(h * 0.78 / nr - 0.1, 0.16 + 0.3 * hsh(i, r + 5, o.seed + k * 9 + 92)); if (hsh(i, r, o.seed + k + 93) > 0.14) T(u, Math.min(w - 0.05, u + gw), zb, zb + gh, 0.0035, pick(['goodA', 'goodB', 'goodC', 'cuW', 'cuG', 'blindW'], hsh(i, r, o.seed + k * 9 + 94))); u += gw + 0.045; } } }
      if ((mode && mode.lamp) || (room !== '-' && what !== 'shop' && what !== 'stained' && !door && what !== 'shut' && s > 1 - W.lamp)) { const u = w * (s2 < 0.5 ? 0.38 : 0.62), z = 0.02; T(u - 0.03, u + 0.03, z, z + 0.26, 0.008, 'lampB'); poly([[u - 0.17, z + 0.24], [u + 0.17, z + 0.24], [u + 0.09, z + 0.5], [u - 0.09, z + 0.5]], 0.009, 'lampS'); }
      // the frame's shadow on the glass, at the head and down one side; then one glint of sky, in the pane the seed gives it
      if (what !== 'shut') { T(0, w, h - 0.075, h, 0.011, 'glassS'); T(0, 0.055, 0, h, 0.011, 'glassS'); const gu = w * (s < 0.5 ? 0.14 : 0.58), gz = (what === 'half' || s2 < 0.35 ? zm + 0.08 : 0.12), gh = Math.max(0.26, Math.min(0.42, h * 0.34)), gw = Math.max(0.12, Math.min(0.2, w * 0.2)); poly([[gu, gz], [gu + gw, gz], [gu + gw * 1.7, gz + gh], [gu + gw * 0.7, gz + gh]], 0.012, 'glint'); } });
    // a frosted light: reeded, shaded at its head, pale at its foot; it lights by room like the others
    readGlass(faces, 'frost').forEach((q, k) => { const f = q.f, id = f.em || '', side = byEm.get(id) || []; for (const g of side) gone.add(g); const mode = o.winMode ? o.winMode(q, k) : null, room = (mode && mode.room) || pick(['A', 'C', 'B'], hsh(k, 6, o.seed + 96)), P = plan(f), h = q.z1 - q.z0;
      f.em = room === '-' || !id ? null : id + '|' + room; f.uv = P.map(p => [(p[0] - q.a[0]) * q.d[0] + (p[1] - q.a[1]) * q.d[1], p[2] - q.z0]); f.tex = (u, z) => z > h - 0.09 ? -3 : z < h * 0.3 ? 1 : md(u, 0.26) < 0.13 ? -1 : 0; });
    return gone; }

  /* lit glass, by room, in flat steps: { the fill, the glint, the lower third, cloth, its folds, dark things } */
  const ROOM = { A: ['#f0b863', '#f7cd80', '#d49a4a', '#d9964f', '#bd7e40', '#5e3c24'], B: ['#f6dca0', '#fbeabb', '#dcbb7c', '#dcb079', '#c09463', '#66482e'], C: ['#c98a4a', '#d99e5c', '#a86f3a', '#a96a3a', '#8e562f', '#432b1c'] };
  const h2r = (h) => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16)), RGB = {}; for (const k in ROOM) RGB[k] = ROOM[k].map(h2r);
  const GOODS = { goodA: h2r('#a85f3c'), goodB: h2r('#8a8f7c'), goodC: h2r('#c79a4c'), stR: h2r('#d0606a'), stB: h2r('#7f9fd6'), stG: h2r('#7fb98a'), stY: h2r('#f0cd78'), lampS: h2r('#fff3cc') };
  function night(fr, m, px) { const W = fr.W, N = W * fr.H, gb = fr.gb, room = m.EM.map(n => { const q = /^win.*\|(\w)$/.exec(n || ''); return q ? q[1] : null; }); if (!room.some(Boolean)) return null; const span = new Map(), mine = new Uint8Array(N);
    for (let i = 0; i < N; i++) { const e = gb.a[i] ? gb.em[i] : 0; if (!room[e]) continue; const y = (i / W) | 0, s = span.get(e) || [1e9, -1e9]; s[0] = Math.min(s[0], y); s[1] = Math.max(s[1], y); span.set(e, s); }
    for (let i = 0; i < N; i++) { const e = gb.a[i] ? gb.em[i] : 0, r = room[e]; if (!r) continue; mine[i] = 1; const key = m.MA[gb.mi[i]].key, C = RGB[r] || RGB.A, s = span.get(e), low = ((i / W) | 0) > s[0] + (s[1] - s[0]) * 0.66; let c = GOODS[key];
      if (!c) c = /^cu|^blind/.test(key) ? (gb.sb[i] < 0 ? C[4] : C[3]) : key === 'frost' ? (gb.sb[i] < -2 ? C[2] : gb.sb[i] < 0 ? C[0] : C[1]) : key === 'lampB' || key === 'winLeaf' ? C[5] : key === 'glint' ? C[1] : key === 'glassS' ? C[2] : low ? C[2] : C[0];
      px[i * 4] = c[0]; px[i * 4 + 1] = c[1]; px[i * 4 + 2] = c[2]; }
    return mine; }

  // ---- the whole building -------------------------------------------------------------------------------------------------------------------------
  const WEAR = { kept: 0.06, tired: 0.42, old: 0.75 };
  function apply(C, from, opt) { const o = Object.assign({ seed: 1, age: 'tired', roof: 'asphalt', bare: 'bareW' }, opt || {}); if (o.wear == null) o.wear = WEAR[o.age]; const sag = o.sag != null ? o.sag : o.age === 'old' ? 0.1 : 0;
    const faces = C.out.splice(from), glass = readGlass(faces), roofs = [], rest = [];
    for (const f of faces) { if (f.tag === 'roof.ridge' && o.roof) continue; if (o.roof && f.tex !== TEX.membrane && (o.roofTag || /^roof(\.plane)?$/).test(f.tag || '') && plan(f).some((p, i, a) => Math.abs(p[2] - a[0][2]) > 0.02)) roofs.push(f); else rest.push(f); }
    // corner boards stop under the eave: standing to the wall's head they came through the overhang as a white nub
    { const tops = new Map(), id = (f) => f.v.map(p => Math.round(p[0] * 2) + ',' + Math.round(p[1] * 2)).sort()[0], cb = rest.filter(f => f.tag === 'wall.corner'); for (const f of cb) tops.set(id(f), Math.max(tops.get(id(f)) || -1e9, ...f.v.map(p => p[2]))); const zt = [...tops.values()]; for (const f of cb) for (const p of f.v) if (zt.some(z => Math.abs(z - p[2]) < 0.01)) p[2] -= o.cornerDrop != null ? o.cornerDrop : 0.3; }
    for (const f of rest) C.out.push(f);
    // only a slope that ends at a ridge may hang: a gambrel's lower slope carries the upper one
    const isTop = (f) => { const P = plan(f), zt = Math.max(...P.map(p => p[2])), T = P.filter(p => p[2] > zt - 0.02); return !roofs.some(q => { if (q === f) return false; const R = plan(q), zb = Math.min(...R.map(p => p[2])); return Math.abs(zb - zt) < 0.05 && T.every(t => R.some(r => dist(r, t) < 0.1)); }); };
    // one or two mended places on a whole roof, on its widest slopes, and none on some roofs
    const room = roofs.map(f => { const G = slopeOf(C, plan(f)); return G && G.seen && !f.dormer ? G.L * G.H : 0; }), order = room.map((a, i) => i).filter(i => room[i] > 14).sort((a, b) => room[b] - room[a]), want = Math.min(2, o.patch != null ? o.patch : 1), patches = new Map(); for (let p = 0; p < want && order.length; p++) { const i = order[p % order.length]; patches.set(i, (patches.get(i) || 0) + 1); }
    for (const [e, n] of o.mendAt || []) { let at = -1, near = 1e9; roofs.forEach((f, i) => { const P = plan(f), d = Math.hypot(P.reduce((a, p) => a + p[0], 0) / P.length - e, P.reduce((a, p) => a + p[1], 0) / P.length - n); if (d < near) { near = d; at = i; } }); if (at >= 0 && !patches.has(at)) patches.set(at, 1); }   // a lower roof's own repair, placed by hand
    // of a dormer's two slopes the one turned from the light stands a step down
    for (const f of roofs) if (f.dormer) { const G = slopeOf(C, plan(f)); if (!G) continue; const n = onScreen([G.n[0], G.n[1], 0], C.dir); if (n[1] - n[0] < -1) f.b = (f.b || 0) - 1; }
    const L = []; roofs.forEach((f, k) => { const sp = typeof o.roof === 'function' ? o.roof(f, plan(f)) : { kind: o.roof, mat: o.roofMat }; if (!sp) { C.out.push(f); return; } const G = roofSlope(C, f, Object.assign({ seed: o.seed, age: o.age, sag, patches: patches.get(k) || 0, patchMat: o.patchMat, moss: o.moss, rust: o.rust, top: isTop(f) }, sp), k + 1); if (G) L.push(G); });
    edges(C, L, o);
    if (L.length) { const big = L.reduce((m, G) => G.L * G.H > m.L * m.H ? G : m); for (const f of rest) if (f.tag === 'roof.dormerShade') { f.mat = big.mat; f.b = -2; } }   // the shade a dormer throws at its foot
    if (o.walls !== false) walls(C, rest, o, glass);
    if (o.win !== false) { const gone = windows(C, glass, o, rest); for (let i = C.out.length - 1; i >= from; i--) if (gone.has(C.out[i])) C.out.splice(i, 1); }
    if (o.trim) for (let i = from; i < C.out.length; i++) if (C.out[i].mat === 'trimW' && !/^(win|door|sign|[a-z]+\.letter)/.test(C.out[i].tag || '')) C.out[i].mat = o.trim;
    if (o.sash) for (let i = from; i < C.out.length; i++) if (C.out[i].mat === 'trimW' && /^(win|door)/.test(C.out[i].tag || '')) C.out[i].mat = o.sash;
    return { slopes: L }; }

  /* dress a kind that lays its own faces: fn(C) says how: { before: (C, from), finish: options or [{ when: (centre [e, n, z], face) => bool, ...options }], extras: (C, from) } */
  function dress(kind, fn) { const base = NS.B[kind]; NS.B[kind] = function (C) { const from = C.out.length; base(C); const sp = fn(C); if (!sp) return; if (sp.before) sp.before(C, from);
      if (Array.isArray(sp.finish)) { let rest = C.out.splice(from); for (const o of sp.finish) { const mine = [], next = []; for (const f of rest) { const P = plan(f), c = [0, 1, 2].map(k => P.reduce((a, p) => a + p[k], 0) / P.length); (!o.when || o.when(c, f) ? mine : next).push(f); } rest = next; const at = C.out.length; for (const f of mine) C.out.push(f); apply(C, at, o); } for (const f of rest) C.out.push(f); }
      else if (sp.finish) apply(C, from, sp.finish); if (sp.extras) sp.extras(C, from); known(C, from); }; }
  /* cut every face laid since `from` that test() names along a line across the plan (axis 0: e, 1: n), its texture running on */
  function split(C, from, axis, at, test) { const faces = C.out.splice(from); for (const f of faces) { const P = plan(f), lo = Math.min(...P.map(p => p[axis])), hi = Math.max(...P.map(p => p[axis])); if (!(lo < at - 0.02 && hi > at + 0.02) || !test(f)) { C.out.push(f); continue; }
      for (const ge of [false, true]) { const V = [], T = []; for (let i = 0; i < P.length; i++) { const j = (i + 1) % P.length, a = P[i], b = P[j], ia = ge ? a[axis] >= at : a[axis] <= at, ib = ge ? b[axis] >= at : b[axis] <= at; if (ia) { V.push(a); if (f.uv) T.push(f.uv[i]); } if (ia !== ib) { const t = (at - a[axis]) / (b[axis] - a[axis]); V.push(a.map((v, k) => v + (b[k] - v) * t)); if (f.uv) T.push(f.uv[i].map((v, k) => v + (f.uv[j][k] - v) * t)); } } if (V.length > 2) C.out.push(Object.assign({}, f, { v: V.map(p => [-p[0], -p[1], p[2]]), uv: f.uv ? T : null })); } } }

  // ---- surfaces a recipe may ask for by name --------------------------------------------------------------------------------------------------------
  Object.assign(TEX, {
    cmbStone: (u, v) => { const j = fl(v / 0.21), uo = u + hsh(j, 6, 407) * 0.7, w = 0.26 + 0.34 * hsh(fl(uo / 0.45), j, 408), h = hsh(fl(uo / w), j, 409); return h < 0.18 ? -2 : h < 0.45 ? -1 : h > 0.78 ? 1 : 0; },
    cmbBrick: (u, v) => { const j = fl(v / 0.125), i = fl((u + (j & 1) * 0.14) / 0.28), h = hsh(i, j, 411); return h < 0.16 ? -2 : h < 0.42 ? -1 : h > 0.84 ? 1 : 0; },
    cmbLattice: (u, v) => { const a = md(u + v, 0.3) < 0.1, b = md(u - v, 0.3) < 0.1; return a || b ? 0 : -3; },
    cmbConc: (u, v) => { const h = hsh(fl(u / 1.1), fl(v / 0.24), 413); return h < 0.3 ? -1 : h > 0.85 ? 1 : 0; },
    cmbPlank: (u, v) => { const j = fl(v / 0.2), h = hsh(fl(u / 2.2 + hsh(j, 1, 415) * 3), j, 416); return h < 0.32 ? -1 : h > 0.8 ? 1 : h < 0.4 ? -2 : 0; },
  });
  root.CmbFinish = { revision: '1.0', ROOFS, WEAR, apply, known, dress, split, night, slopeOf, lay, plan, pick, hsh };
})(typeof globalThis !== 'undefined' ? globalThis : this);

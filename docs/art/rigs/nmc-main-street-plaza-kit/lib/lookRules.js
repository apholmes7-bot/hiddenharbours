/* NINE MILE CREEK, MAIN STREET AND THE PLAZA: THE SETTLED LOOK RULES, APPLIED TO THE BUILDERS THESE TWO SCENES DRAW FROM (globalThis.NmcLookRules).
   Load straight after plaza-stores/nmcStores.js, so every kit that takes its builders from NmcStores.lib takes these.

   1. Sign letters are one art pixel per pixel. The builder's letters grew a 5 x 7 font to 2, 3 and 5 px texels. Here a word at a larger
      size is drawn at that size: each glyph is a few strokes, rasterised straight onto the pixel grid in the same box the grown glyph
      filled (so no board, lamp or fascia moves). Size 1 is the 5 x 7 font as it was.
   2. Flat tones: no dots. flatTones() replaces every texture these scenes use that put single texels on a face (hashed speckle, and
      joints thinner than a screen pixel that broke into dots) with courses and patches two pixels or larger. Call it after the last
      kit has loaded, because each kit adds its own textures as it loads.
   The delivered kit files are not edited; they stay as pinned. */
(function (root) {
  'use strict';
  const NS = root.NmcStores; if (!NS) throw new Error('lookRules.js: load plaza-stores/nmcStores.js first');
  const L = NS.lib, S = L.S, CE40 = L.CE40, FONT = L.FONT, md = L.md, hsh = L.hsh, fl = Math.floor;

  // ---- lettering -------------------------------------------------------------------------------------------------------------------
  /* strokes in a unit box (x right, y up). A glyph is drawn from these at whatever pixel size is asked. */
  const O = [[0.25, 0], [0, 0.25], [0, 0.75], [0.25, 1], [0.75, 1], [1, 0.75], [1, 0.25], [0.75, 0], [0.25, 0]];
  const Pp = [[0, 0], [0, 1], [0.75, 1], [1, 0.85], [1, 0.6], [0.75, 0.45], [0, 0.45]];
  const STROKES = {
    A: [[[0, 0], [0.5, 1], [1, 0]], [[0.2, 0.36], [0.8, 0.36]]],
    B: [[[0, 0], [0, 1], [0.75, 1], [1, 0.85], [1, 0.65], [0.75, 0.5], [0, 0.5]], [[0.75, 0.5], [1, 0.35], [1, 0.15], [0.75, 0], [0, 0]]],
    C: [[[1, 0.8], [0.75, 1], [0.25, 1], [0, 0.75], [0, 0.25], [0.25, 0], [0.75, 0], [1, 0.2]]],
    D: [[[0, 0], [0, 1], [0.7, 1], [1, 0.75], [1, 0.25], [0.7, 0], [0, 0]]],
    E: [[[1, 1], [0, 1], [0, 0], [1, 0]], [[0, 0.5], [0.8, 0.5]]],
    F: [[[1, 1], [0, 1], [0, 0]], [[0, 0.5], [0.8, 0.5]]],
    G: [[[1, 0.8], [0.75, 1], [0.25, 1], [0, 0.75], [0, 0.25], [0.25, 0], [0.75, 0], [1, 0.2], [1, 0.45], [0.55, 0.45]]],
    H: [[[0, 0], [0, 1]], [[1, 0], [1, 1]], [[0, 0.5], [1, 0.5]]],
    I: [[[0.5, 0], [0.5, 1]], [[0.2, 0], [0.8, 0]], [[0.2, 1], [0.8, 1]]],
    J: [[[1, 1], [1, 0.25], [0.75, 0], [0.25, 0], [0, 0.25]]],
    K: [[[0, 0], [0, 1]], [[1, 1], [0, 0.45]], [[0.3, 0.6], [1, 0]]],
    L: [[[0, 1], [0, 0], [1, 0]]],
    M: [[[0, 0], [0, 1], [0.5, 0.4], [1, 1], [1, 0]]],
    N: [[[0, 0], [0, 1], [1, 0], [1, 1]]],
    O: [O],
    P: [Pp],
    Q: [O, [[0.6, 0.3], [1, 0]]],
    R: [Pp, [[0.55, 0.45], [1, 0]]],
    S: [[[1, 0.82], [0.75, 1], [0.25, 1], [0, 0.82], [0, 0.65], [0.25, 0.5], [0.75, 0.5], [1, 0.35], [1, 0.18], [0.75, 0], [0.25, 0], [0, 0.18]]],
    T: [[[0, 1], [1, 1]], [[0.5, 1], [0.5, 0]]],
    U: [[[0, 1], [0, 0.25], [0.25, 0], [0.75, 0], [1, 0.25], [1, 1]]],
    V: [[[0, 1], [0.5, 0], [1, 1]]],
    W: [[[0, 1], [0.25, 0], [0.5, 0.6], [0.75, 0], [1, 1]]],
    X: [[[0, 0], [1, 1]], [[0, 1], [1, 0]]],
    Y: [[[0, 1], [0.5, 0.5], [1, 1]], [[0.5, 0.5], [0.5, 0]]],
    Z: [[[0, 1], [1, 1], [0, 0], [1, 0]]],
    0: [O],
    1: [[[0.25, 0.75], [0.5, 1], [0.5, 0]], [[0.2, 0], [0.8, 0]]],
    2: [[[0, 0.8], [0.25, 1], [0.75, 1], [1, 0.8], [1, 0.6], [0, 0], [1, 0]]],
    3: [[[0, 0.85], [0.25, 1], [0.75, 1], [1, 0.85], [1, 0.65], [0.75, 0.5], [0.4, 0.5]], [[0.75, 0.5], [1, 0.35], [1, 0.15], [0.75, 0], [0.25, 0], [0, 0.15]]],
    4: [[[0.75, 0], [0.75, 1], [0, 0.35], [1, 0.35]]],
    5: [[[1, 1], [0, 1], [0, 0.55], [0.75, 0.55], [1, 0.4], [1, 0.15], [0.75, 0], [0.25, 0], [0, 0.15]]],
    6: [[[1, 0.85], [0.75, 1], [0.25, 1], [0, 0.75], [0, 0.25], [0.25, 0], [0.75, 0], [1, 0.2], [1, 0.4], [0.75, 0.55], [0, 0.55]]],
    7: [[[0, 1], [1, 1], [0.4, 0]]],
    8: [[[0.25, 0.5], [0, 0.65], [0, 0.85], [0.25, 1], [0.75, 1], [1, 0.85], [1, 0.65], [0.75, 0.5], [0.25, 0.5], [0, 0.35], [0, 0.15], [0.25, 0], [0.75, 0], [1, 0.15], [1, 0.35], [0.75, 0.5]]],
    9: [[[0, 0.15], [0.25, 0], [0.75, 0], [1, 0.25], [1, 0.75], [0.75, 1], [0.25, 1], [0, 0.8], [0, 0.6], [0.25, 0.45], [1, 0.45]]],
    '&': [[[1, 0], [0.2, 0.75], [0.2, 0.9], [0.4, 1], [0.6, 0.9], [0.6, 0.75], [0, 0.3], [0, 0.15], [0.2, 0], [0.55, 0], [1, 0.4]]],
    '-': [[[0.15, 0.45], [0.85, 0.45]]], "'": [[[0.5, 1], [0.5, 0.75]]], '.': [[[0.5, 0], [0.5, 0.02]]], ':': [[[0.5, 0.2], [0.5, 0.22]], [[0.5, 0.7], [0.5, 0.72]]],
  };
  /* the stroke a size is drawn with: thin enough that a letter is drawn, not a small letter blown up */
  const strokeOf = (scale) => scale <= 2 ? 1 : scale === 3 ? 2 : Math.max(2, Math.round(scale * 0.6));
  const CACHE = {};
  /* -> rows (top first) of 0/1, 5 * scale wide and 7 * scale high */
  function glyph(ch, scale) { const key = ch + '|' + scale; if (CACHE[key]) return CACHE[key];
    const W = 5 * scale, H = 7 * scale, rows = [];
    if (scale === 1 || !STROKES[ch]) { const g = FONT[ch]; for (let r = 0; r < H; r++) { const row = new Uint8Array(W); if (g) for (let c = 0; c < W; c++) row[c] = (g[fl(r / scale)] >> (4 - fl(c / scale))) & 1; rows.push(row); } return (CACHE[key] = rows); }
    const t = strokeOf(scale), half = t / 2, snap = (v) => t % 2 ? fl(v) + 0.5 : Math.round(v);
    const segs = []; for (const line of STROKES[ch]) { const P = line.map(([x, y]) => [snap(half + x * (W - t)), snap(half + (1 - y) * (H - t))]); for (let i = 0; i + 1 < P.length; i++) segs.push([P[i], P[i + 1]]); }
    for (let r = 0; r < H; r++) { const row = new Uint8Array(W); for (let c = 0; c < W; c++) { const px = c + 0.5, py = r + 0.5;
      for (const [a, b] of segs) { const dx = b[0] - a[0], dy = b[1] - a[1], l2 = dx * dx + dy * dy, q = l2 ? Math.max(0, Math.min(1, ((px - a[0]) * dx + (py - a[1]) * dy) / l2)) : 0;
        if (Math.max(Math.abs(px - a[0] - q * dx), Math.abs(py - a[1] - q * dy)) <= half + 1e-6 && Math.hypot(px - a[0] - q * dx, py - a[1] - q * dy) <= half * 1.25 + 1e-6) { row[c] = 1; break; } } } rows.push(row); }
    return (CACHE[key] = rows); }
  const textW = (str, scale) => (str.length * 6 - 1) * scale / S, textH = (scale) => 7 * scale / (S * CE40);
  /* text on a face whose uv is (e along it, z up it), as NmcStores.textTex: +1 on a letter pixel, -1 between */
  function textTex(str, uC, v0, scale) { const n = str.length, cell = 6 * scale, us = uC - (n * cell - scale) / (2 * S), ph = 1 / (S * CE40), H = 7 * scale;
    const f = (u, v) => { const c = fl((u - us) * S), r = H - 1 - fl((v - v0) / ph); if (c < 0 || r < 0 || r >= H || c >= n * cell) return -1;
      const k = fl(c / cell), cc = c - k * cell; if (cc >= 5 * scale) return -1; return glyph(str[k], scale)[r][cc] ? 1 : -1; };
    f.isText = true; return f; }
  /* channel letters, as NmcStores.letters: each run of lit pixels one box, proud of the face at n by o.d, centred on eC, its foot at z0 */
  function letters(C, str, eC, n, z0, scale, mat, o) { o = o || {}; const pw = 1 / S, ph = 1 / (S * CE40), d = o.d || 0.1, e0 = eC - textW(str, scale) / 2, W = 5 * scale, H = 7 * scale;
    for (let k = 0; k < str.length; k++) { if (str[k] === ' ') continue; const g = glyph(str[k], scale);
      for (let r = 0; r < H; r++) { let c = 0; while (c < W) { if (!g[r][c]) { c++; continue; } let c1 = c; while (c1 < W && g[r][c1]) c1++;
        const ea = e0 + (k * 6 * scale + c) * pw, eb = e0 + (k * 6 * scale + c1) * pw, z = z0 + (H - 1 - r) * ph; L.box(C, ea, eb, n - d, n, z, z + ph, mat, { tag: o.tag || 'sign.letter', em: o.em, noN: true, b: o.b || 0 }); c = c1; } } } }
  L.letters = letters; L.textTex = textTex; L.textW = textW; L.textH = textH; NS.textTex = textTex;

  // ---- flat tones ------------------------------------------------------------------------------------------------------------------
  /* On screen one pixel is 1/32 m along a face, about 0.041 m up a wall and 0.049 m back along the ground, so a joint is drawn at
     LINE (two texture pixels) or wider and never breaks into dots. Tone patches are whole bricks, boards or blobs. */
  const LINE = 0.0625, THIN = 0.04;
  const blobs = (cell, lo, hi, seed) => (u, v) => { const k = hsh(fl(u / cell), fl(v / cell), seed); return k < lo ? -1 : k > hi ? 1 : 0; };
  const FLAT = {
    brick: (u, v) => { const ch = 0.25, cw = 0.5, row = fl(v / ch), uu = u + (row & 1) * cw / 2; if (md(v, ch) < LINE) return -1; const k = hsh(fl(uu / cw), row, 7); return k < 0.14 ? -1 : k > 0.93 ? 1 : 0; },
    band: (u) => md(u, 1.5) < LINE ? -1 : 0,
    seam: (u) => md(u, 0.5) < LINE ? -1 : 0,
    /* a standing-seam ROOF: its seams run from eave to ridge, so at this view they lie on a slant. At the wall seam's two-texel joint and
       half-metre pitch a slanted seam came out under two screen pixels thick and broke into dashes that read as rain; here each seam
       is four texels (over two screen pixels on the slant, one unbroken stepped line) at a metre's pitch. shoreLaneLib's roofQ uses it
       wherever a roof asks for seam. */
    seamRoof: (u) => md(u, 1.0) < 0.125 ? -1 : 0,
    rib: (u) => md(u, 0.3125) < LINE ? -1 : 0,
    split: (u, v) => { const row = fl(v / 0.25), uu = u + (row & 1) * 0.25; if (md(v, 0.25) < LINE) return -1; return hsh(fl(uu / 0.5), row, 13) < 0.15 ? -1 : 0; },
    stucco: () => 0,
    concF: (u, v) => (md(u, 4) < LINE || md(v, 4) < LINE) ? -1 : 0,
    walk: (u, v) => (md(u, 1.5) < LINE || md(v, 1.5) < LINE) ? -1 : 0,
    membrane: (u) => md(u, 1.25) < LINE ? -1 : 0,
    grille: (u) => md(u, 0.1875) < LINE ? 0 : -3,
    boards: (u) => { const i = fl(u / 0.21875); if (md(u, 0.21875) < THIN) return -1; return hsh(i, 3, 11) < 0.22 ? -1 : 0; },
    slats: (u) => md(u, 0.125) < THIN ? -1 : 0,
    dock: (u, v) => md(v, 0.625) < LINE ? -1 : 0,
    doors: (u, v) => md(u, 0.75) < LINE ? -3 : (md(v, 0.375) < LINE ? -1 : 0),
    tile: (u, v) => (md(u, 0.625) < THIN || md(v, 0.625) < LINE) ? -1 : 0,
    chips: blobs(0.25, 0.22, 0.88, 113),
    hatch: (u, v) => md(u + v, 0.5) < 0.25 ? 0 : -3,
    dentil: (u) => md(u, 0.1875) < 0.09375 ? 0 : -2,
    tarG: () => 0,
    grate: (u) => md(u, 0.1875) < 0.09375 ? 0 : -3,
    slats2: (u, v) => md(v, 0.125) < LINE ? -1 : 0,
    clap: (u, v) => md(v, 0.1875) < LINE ? -1 : 0,
    shingle: (u, v) => { const row = fl(v / 0.1875), uu = u + (row & 1) * 0.1875; if (md(v, 0.1875) < LINE) return -1; return hsh(fl(uu / 0.375), row, 71) < 0.14 ? 1 : 0; },
    roofSh: (u, v) => { const row = fl(v / 0.3125), uu = u + (row & 1) * 0.3125; if (md(v, 0.3125) < 0.125) return -1; return hsh(fl(uu / 0.625), row, 73) < 0.12 ? 1 : 0; },
    louvre: (u, v) => md(v, 0.125) < LINE ? -1 : 0,
    boardsE: (u, v) => { const i = fl(v / 0.1875); if (md(v, 0.1875) < LINE) return -1; return hsh(i, 5, 83) < 0.25 ? -1 : 0; },
    vboard: (u) => { const i = fl(u / 0.15625); if (md(u, 0.15625) < THIN) return -1; return hsh(i, 9, 89) < 0.25 ? -1 : 0; },
    stoneC: (u, v) => { const row = fl(v / 0.25), uu = u + hsh(row, 1, 97) * 0.5; if (md(v, 0.25) < LINE) return -1; const k = hsh(fl(uu / 0.5), row, 101); return k < 0.22 ? -1 : k > 0.85 ? 1 : 0; },
    hedge: blobs(0.25, 0.18, 0.9, 103),
    mesh: (u, v) => md(u + v, 0.25) < LINE ? 0 : -3,
    bark: blobs(0.25, 0.2, 0.92, 107),
    pavers: (u, v) => { const row = fl(v / 0.3125), uu = u + (row & 1) * 0.3125; return md(v, 0.3125) < LINE ? -1 : (hsh(fl(uu / 0.625), row, 109) < 0.18 ? 1 : 0); },
  };
  FLAT.stucco.plain = true; // a face that carries it has no drawn texture: the bake holds it to one tone
  function flatTones() { const T = L.TEX; for (const k in FLAT) T[k] = FLAT[k]; return Object.keys(FLAT); }
  root.NmcLookRules = { revision: '1.0 (12-05: one-pixel lettering, flat tones)', glyph, strokeOf, textTex, textW, textH, letters, flatTones, FLAT, LINE };
})(typeof globalThis !== 'undefined' ? globalThis : this);

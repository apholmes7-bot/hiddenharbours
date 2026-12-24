/* Hidden Harbours: the small things the land animals live in and leave behind.  Drawn by animalPainter.js, so they share its camera,
   light and flat steps.  x east, y north, z up, metres; one view (they do not turn).  AnimalProps.draw(name, { snow }) gives
   { w, h, pivot:{x,y}, rgba }, cut to its pixels.  Nothing is drawn below the ground. */
(function (root) {
  const P = root.AnimalPainter, c = P.cone, Z = [0, 0, 1], Y = [0, 1, 0], X = [1, 0, 0];
  const SNOW = ['#8f9db0', '#b1bdca', '#d1d9e1', '#e8edf0', '#f8f9f6'];
  const MATS = {
    turf: ['#2c3b25', '#394c2d', '#475d36', '#556c40', '#647b4c'], earth: ['#4b3429', '#664737', '#86614b', '#9e765c', '#b58d70'], trod: ['#5d4133', '#775441', '#93694f', '#a97f63', '#bd9678'], hole: ['#17110f', '#1d1613', '#241b17', '#2d221d', '#382b24'],
    snow: SNOW, wood: ['#4a3b2e', '#655241', '#836c55', '#9c856b', '#b39c80'], grey: ['#4d4a45', '#66625b', '#817c73', '#99948a', '#b0aba0'], mud: ['#3d2f26', '#523f33', '#6b5443', '#826955', '#997f69'], pale: ['#947a4e', '#b39764', '#d0b57e', '#e0ca99', '#ecdcb4'], chip: ['#a88d5c', '#c4a873', '#dac08a', '#e7d3a4', '#f1e3bf'], leaf: ['#2c4426', '#3c5b31', '#50753e', '#698f4f', '#86a965'], bark: ['#3f3229', '#56463a', '#70604f', '#8a7865', '#a4917c'],
    dark: ['#141414', '#1a1b1b', '#232424', '#2c2e2e', '#373939'],
  };
  const above = (m) => (h) => h.p[2] < -0.004 ? null : typeof m === 'function' ? m(h) : m;
  const lay = (m, snow, up) => (h) => snow && h.n[2] > (up || 0.62) ? 'snow' : typeof m === 'function' ? m(h) : m;
  const PIECES = {
    /* a low bank with an oval mouth to the south, earth thrown out before it.  No bones, no scraps. */
    foxDen(o) { const s = o.snow, mouth = (h) => { const x = h.p[0] / 0.20, z = (h.p[2] - 0.13) / 0.15; return h.n[1] < -0.10 && x * x + z * z < 1; }, lip = (h) => { const x = h.p[0] / 0.33, z = (h.p[2] - 0.13) / 0.26; return h.n[1] < 0 && x * x + z * z < 1; };
      const top = above((h) => mouth(h) ? 'hole' : lip(h) ? 'earth' : lay('turf', s, 0.45)(h)), q = [c([-0.42, 0.16, 0], [0.40, 0.18, 0], 0.40, 0.36, top), c([-0.05, 0.02, 0.02], [0.06, 0.02, 0.02], 0.40, 0.39, top), c([0.62, 0.22, -0.05], [0.70, 0.25, -0.06], 0.24, 0.20, above(lay('turf', s, 0.45)))];
      q.push(c([-0.06, -0.52, 0], [0.08, -0.50, 0], 0.34, 0.30, above(lay('trod', s, 2)), { squash: [Z, 0.10], tone: -1 }), c([0.05, -0.80, 0], [0.12, -0.92, 0], 0.17, 0.12, above('trod'), { squash: [Z, 0.10], tone: -1 }), c([-0.40, -0.34, 0], [-0.36, -0.36, 0], 0.15, 0.12, above(lay('earth', s, 0.8)), { squash: [Z, 0.55] }), c([0.40, -0.32, 0], [0.37, -0.36, 0], 0.13, 0.10, above(lay('earth', s, 0.8)), { squash: [Z, 0.55] })); return q; },
    /* a heap of peeled and grey sticks, plastered with mud low down, about 4 m across, its south foot in the water */
    beaverLodge(o) { const s = o.snow, q = [], R = 2.0, H = 1.25, body = above(lay('mud', s, 0.80)); q.push(c([-0.15, 0.10, -0.30], [0.15, 0.05, -0.30], 1.72, 1.66, body, { squash: [Z, 0.88], tone: -0.8 }), c([0.75, -0.25, -0.15], [0.95, -0.30, -0.15], 0.95, 0.85, body, { squash: [Z, 0.75] }), c([-0.95, -0.20, -0.15], [-0.80, -0.25, -0.15], 0.95, 0.90, body, { squash: [Z, 0.75] }));
      const dome = (x, y, cx, cy, cz, r, k) => { const d = r * r - (x - cx) * (x - cx) - (y - cy) * (y - cy); return d > 0 ? cz + k * Math.sqrt(d) : -1; }, top = (x, y) => Math.max(0.03, dome(x, y, Math.max(-0.15, Math.min(0.15, x)), 0.075, -0.30, 1.69, 0.88), dome(x, y, 0.85, -0.28, -0.15, 0.90, 0.75), dome(x, y, -0.87, -0.22, -0.15, 0.92, 0.75)), f = (i, k) => (i * k) % 1, N = 170;
      for (let i = 0; i < N; i++) { const a = -3.0 + 6.0 * f(i, 0.61803), r = 1.72 * Math.sqrt(0.02 + 0.98 * f(i, 0.75488)), x = Math.sin(a) * r * 1.02, y = 0.02 - Math.cos(a) * r * 0.92, t = a + (i % 4 === 0 ? 0.1 : 1.35) + 0.9 * (f(i, 0.3247) - 0.5), l = 0.34 + 0.40 * f(i, 0.4142), m = i % 6 === 0 ? 'pale' : i % 2 ? 'grey' : 'wood', P0 = [-1, 0, 1].map(k => { const X = x + Math.sin(t) * l * k, Y = y - Math.cos(t) * l * k; return [X, Y, top(X, Y) + 0.02 + 0.03 * f(i, 0.2361)]; });
        if (P0[1][2] < 0.05) continue; const cap = s && P0[1][2] > 0.62 && i % 4; for (const k of [0, 1]) q.push(c(P0[k], P0[k + 1], 0.044 - 0.008 * k, 0.036 - 0.008 * k, cap ? above('snow') : above(m), { thin: 1, db: 0.01 })); }
      for (const [x, y, dx, dy, z] of [[-0.3, 0.2, -0.45, 0.25, 0.35], [0.25, 0.1, 0.50, 0.20, 0.30], [0.0, 0.0, 0.12, -0.30, 0.42]]) q.push(c([x, y, 1.12], [x + dx, y + dy, 1.12 + z], 0.040, 0.026, 'grey', { thin: 1 })); return q; },
    stumpLarge(o) { return stump(0.17, 0.42, o.snow, 1); },
    stumpSmall(o) { return stump(0.10, 0.28, o.snow, 0); },
    /* a cut branch, 0.8 m, to lie on the bank */
    cutBranch(o) { const s = o.snow, w = 'wood', q = [c([-0.40, -0.06, 0.03], [-0.35, -0.055, 0.03], 0.027, 0.027, 'pale', { thin: 1 }), c([-0.35, -0.055, 0.03], [0.24, 0.05, 0.03], 0.026, 0.017, w, { thin: 1 })]; for (const [x, k, l] of [[0.0, 1, 0.16], [0.10, -1, 0.16], [0.20, 1, 0.13], [0.26, -1, 0.10], [0.28, 0.2, 0.10]]) { const y = x * 0.17; q.push(c([x, y, 0.03], [x + 0.11, y + k * l, 0.045], 0.014, 0.012, w, { thin: 1 })); if (!s) q.push(c([x + 0.09, y + k * l * 0.8, 0.05], [x + 0.14, y + k * l * 1.1, 0.05], 0.045, 0.040, 'leaf', { squash: [Z, 0.6], thin: 1 })); } return q; },
  };
  /* gnawed through: bark below, a pale cone above, chips round the foot */
  function stump(r, h, snow, big) { const q = [c([0, 0, 0], [0, 0, h * 0.42], r * 1.12, r, above('bark')), c([0, 0, h * 0.42], [0.01, 0.01, h], r * 0.98, r * 0.20, above((g) => snow && g.n[2] > 0.80 ? 'snow' : 'pale'))]; const n = big ? 9 : 6; for (let i = 0; i < n; i++) { const a = i * 2.4, d = r + 0.09 + 0.12 * ((i * 0.618) % 1); if (snow && i % 3) continue; q.push(c([Math.cos(a) * d * 1.2, Math.sin(a) * d, 0.015], [Math.cos(a) * d * 1.2 + 0.05, Math.sin(a) * d + 0.02, 0.015], 0.024, 0.020, 'chip', { squash: [Z, 0.6], thin: 1, fix: 1 + (i % 2) * 2 })); } return q; }
  function draw(name, o) {
    const W = 200, H = 200, pv = [100, 120], px = P.paint({ W, H, pivot: pv, mats: MATS }, PIECES[name](o || {}), [], 0, {}); let a = W, b = -1, t = H, u = -1; for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (px[(y * W + x) * 4 + 3]) { a = Math.min(a, x); b = Math.max(b, x); t = Math.min(t, y); u = Math.max(u, y); }
    a--; t--; b++; u++; const w = b - a + 1, h = u - t + 1, rgba = new Uint8ClampedArray(w * h * 4); for (let y = 0; y < h; y++) rgba.set(px.subarray(((y + t) * W + a) * 4, ((y + t) * W + a + w) * 4), y * w * 4); return { w, h, pivot: { x: pv[0] - a, y: pv[1] - t }, rgba };
  }
  root.AnimalProps = { PIECES, MATS, draw, above, lay };
})(globalThis);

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
  };
  function draw(name, o) {
    const W = 200, H = 200, pv = [100, 120], px = P.paint({ W, H, pivot: pv, mats: MATS }, PIECES[name](o || {}), [], 0, {}); let a = W, b = -1, t = H, u = -1; for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (px[(y * W + x) * 4 + 3]) { a = Math.min(a, x); b = Math.max(b, x); t = Math.min(t, y); u = Math.max(u, y); }
    a--; t--; b++; u++; const w = b - a + 1, h = u - t + 1, rgba = new Uint8ClampedArray(w * h * 4); for (let y = 0; y < h; y++) rgba.set(px.subarray(((y + t) * W + a) * 4, ((y + t) * W + a + w) * 4), y * w * 4); return { w, h, pivot: { x: pv[0] - a, y: pv[1] - t }, rgba };
  }
  root.AnimalProps = { PIECES, MATS, draw, above, lay };
})(globalThis);

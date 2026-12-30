/* Hidden Harbours: the small things the land animals live in and leave behind.  Drawn by animalPainter.js, so they share its camera,
   light and flat steps.  x east, y north, z up, metres; one view (they do not turn).  AnimalProps.draw(name, { snow }) gives
   { w, h, pivot:{x,y}, rgba }, cut to its pixels.  Nothing is drawn below the ground. */
(function (root) {
  const P = root.AnimalPainter, c = P.cone, Z = [0, 0, 1], Y = [0, 1, 0], X = [1, 0, 0];
  const SNOW = ['#8f9db0', '#b1bdca', '#d1d9e1', '#e8edf0', '#f8f9f6'];
  const MATS = {
    turf: ['#2c3b25', '#394c2d', '#475d36', '#556c40', '#647b4c'], earth: ['#4b3429', '#664737', '#86614b', '#9e765c', '#b58d70'], trod: ['#5d4133', '#775441', '#93694f', '#a97f63', '#bd9678'], hole: ['#17110f', '#1d1613', '#241b17', '#2d221d', '#382b24'],
    snow: SNOW, wood: ['#4a3b2e', '#655241', '#836c55', '#9c856b', '#b39c80'], grey: ['#46423d', '#5b564f', '#736d64', '#8a8479', '#a09a8e'], peeled: ['#6b573f', '#887054', '#a5896a', '#bb9f7e', '#cdb393'], mud: ['#3d2f26', '#523f33', '#6b5443', '#826955', '#997f69'], pale: ['#947a4e', '#b39764', '#d0b57e', '#e0ca99', '#ecdcb4'], chip: ['#a88d5c', '#c4a873', '#dac08a', '#e7d3a4', '#f1e3bf'], leaf: ['#2c4426', '#3c5b31', '#50753e', '#698f4f', '#86a965'], bark: ['#3f3229', '#56463a', '#70604f', '#8a7865', '#a4917c'],
    dark: ['#141414', '#1a1b1b', '#232424', '#2c2e2e', '#373939'],
  };
  /* The ground keeps its pixel texture, and so does what is made of ground: turf, thrown-out earth, mud and snow get the grain of the tiles round
     them (docs/art/rigs/terrain, step 1: about 7 pixels in 100 darker, 8 lighter, now and then a tuft).  The turf has the tone of the grass in
     each season.  Wood and animals stay flat. */
  const TURF = { spring: '#63743b', summer: '#566d43', autumn: '#736a42', winter: '#77704f' }, hash = (x, y, k) => { let n = Math.imul(x * 374761393 + y * 668265263 + k * 1274126177, 1103515245); n ^= n >>> 15; n = Math.imul(n, 2246822519); return ((n ^ n >>> 13) >>> 0) / 4294967296; };
  const shade = (h, f) => [1, 3, 5].map(i => Math.max(0, Math.min(255, Math.round(parseInt(h.slice(i, i + 2), 16) * f)))), STEP = [0.58, 0.74, 0.90, 1.05, 1.17];
  const above = (m) => (h) => h.p[2] < -0.004 ? null : typeof m === 'function' ? m(h) : m;
  const lay = (m, snow, up) => (h) => snow && h.n[2] > (up || 0.62) ? 'snow' : typeof m === 'function' ? m(h) : m;
  const PIECES = {
    /* a low bank with an oval mouth to the south, earth thrown out before it.  No bones, no scraps. */
    foxDen(o) { const s = o.snow, mouth = (h) => { const x = h.p[0] / 0.20, z = (h.p[2] - 0.13) / 0.15; return h.n[1] < -0.10 && x * x + z * z < 1; }, lip = (h) => { const x = h.p[0] / (0.29 + 0.05 * Math.sin(h.p[2] * 31)), z = (h.p[2] - 0.13) / (0.215 + 0.025 * Math.sin(h.p[0] * 23)); return h.n[1] < 0 && x * x + z * z < 1; };
      const top = above((h) => mouth(h) ? 'hole' : lip(h) ? 'earth' : lay('turf', s, 0.45)(h)), T = above(lay('turf', s, 0.45)), q = [c([-0.36, 0.16, 0], [0.34, 0.18, 0], 0.36, 0.33, top), c([-0.05, 0.02, 0.02], [0.06, 0.02, 0.02], 0.38, 0.37, top), c([0.56, 0.22, -0.05], [0.66, 0.25, -0.06], 0.22, 0.17, T), c([-0.62, 0.10, -0.06], [-0.55, 0.12, -0.06], 0.17, 0.20, T), c([-0.30, 0.36, 0.02], [-0.16, 0.40, 0.02], 0.22, 0.20, T)];
      q.push(c([-0.06, -0.52, 0], [0.08, -0.50, 0], 0.34, 0.30, above(lay('trod', s, 2)), { squash: [Z, 0.10], tone: -1 }), c([0.05, -0.80, 0], [0.12, -0.92, 0], 0.17, 0.12, above('trod'), { squash: [Z, 0.10], tone: -1 }), c([-0.40, -0.34, 0], [-0.36, -0.36, 0], 0.15, 0.12, above(lay('earth', s, 0.8)), { squash: [Z, 0.55] }), c([0.40, -0.32, 0], [0.37, -0.36, 0], 0.13, 0.10, above(lay('earth', s, 0.8)), { squash: [Z, 0.55] })); return q; },
    /* a low uneven heap of mud with some big sticks laid up its sides, about 4 m across, its south foot in the water */
    beaverLodge(o) { const s = o.snow, q = [], LUMP = [[-0.05, 0.10, -0.25, 1.62, 0.66], [0.02, 0.16, -0.05, 1.32, 0.80], [0.10, 0.22, 0.12, 0.98, 0.98], [0.95, -0.22, -0.12, 0.88, 0.70], [-0.96, -0.10, -0.12, 0.84, 0.66], [-0.45, -0.62, -0.12, 0.80, 0.62], [0.52, 0.72, -0.10, 0.80, 0.70]], top = (x, y) => LUMP.reduce((z, [a, b, h, r, k]) => { const d = r * r - (x - a) * (x - a) - (y - b) * (y - b); return d > 0 ? Math.max(z, h + k * Math.sqrt(d)) : z; }, 0.02);
      for (const [x, y, z, r, k] of LUMP) q.push(c([x, y, z], [x + 0.01, y, z], r, r, above((h) => s && h.n[2] > 0.50 + 0.16 * Math.sin(h.p[0] * 5.1 + 1) * Math.sin(h.p[1] * 6.3) && h.p[2] > 0.16 ? 'snow' : 'mud'), { squash: [Z, k], tone: -0.35 }));
      /* sticks in three rings, counted out by the golden angle: the low ones lie nearly along the bank, the middle ones lean up it, the top ones lie across.  Each is
         sunk a little, so that the mud covers parts of it.  Half of them wood, half weathered grey; every sixth has its bark off */
      const f = (i, k) => (i * k + 0.37) % 1, RING = [[19, 0.96, 1.10, 0.40], [18, 0.68, 0.55, 0.42], [8, 0.28, 1.25, 0.36]]; let i = 0;
      for (const [n, r0, lean, l0] of RING) for (let k = 0; k < n; k++, i++) { const a = (k + 0.7 * f(i, 0.618)) / n * 2 * Math.PI - Math.PI, r = 1.64 * (r0 - 0.14 * f(i, 0.755)), t = a + (f(i, 0.414) < 0.5 ? -1 : 1) * lean * (0.55 + 0.6 * f(i, 0.324)), l = l0 * (0.8 + 0.5 * f(i, 0.236)), reach = Math.abs(Math.sin(t)) * l, x = Math.max(-1.74 + reach, Math.min(1.86 - reach, Math.sin(a) * r * 1.05)), y = 0.05 - Math.cos(a) * r * 0.93, m = i % 6 === 2 ? 'peeled' : i % 2 ? 'grey' : 'wood', w = 0.046 + 0.014 * f(i, 0.9);
        const P0 = [-1, 0, 1].map(k => { const X = x + Math.sin(t) * l * k, Y = y - Math.cos(t) * l * k; return [X, Y, Math.max(0.03, top(X, Y) + 0.012 + 0.03 * f(i + k, 0.55))]; }), cap = s && P0[1][2] > 0.45 && i % 3; if (P0[1][1] > 1.1 || top(x, y) < 0.14) continue; for (const k of [0, 1]) q.push(c(P0[k], P0[k + 1], w * [0.85, 1][k], w * [1, 1.12][k], cap ? above('snow') : above(m), { db: 0.01, thin: 1, tone: i % 3 ? -0.7 : 0 })); }
      for (const [x, y, dx, dy, z] of [[-0.12, 0.25, -0.42, 0.22, 0.34], [0.30, 0.20, 0.46, 0.10, 0.30]]) q.push(c([x, y, 1.02], [x + dx, y + dy, 1.02 + z], 0.046, 0.034, 'grey', { thin: 1 })); return q; },
    stumpLarge(o) { return stump(0.17, 0.42, o.snow, 1); },
    stumpSmall(o) { return stump(0.10, 0.28, o.snow, 0); },
    /* a cut branch, 0.8 m, to lie on the bank */
    cutBranch(o) { const s = o.snow, w = 'wood', q = [c([-0.40, -0.06, 0.03], [-0.35, -0.055, 0.03], 0.027, 0.027, 'pale', { thin: 1 }), c([-0.35, -0.055, 0.03], [0.24, 0.05, 0.03], 0.026, 0.017, w, { thin: 1 })]; for (const [x, k, l] of [[0.0, 1, 0.16], [0.10, -1, 0.16], [0.20, 1, 0.13], [0.26, -1, 0.10], [0.28, 0.2, 0.10]]) { const y = x * 0.17; q.push(c([x, y, 0.03], [x + 0.11, y + k * l, 0.045], 0.014, 0.012, w, { thin: 1 })); if (!s) q.push(c([x + 0.09, y + k * l * 0.8, 0.05], [x + 0.14, y + k * l * 1.1, 0.05], 0.045, 0.040, 'leaf', { squash: [Z, 0.6], thin: 1 })); } return q; },
  };
  /* gnawed through: bark below, a pale cone above, chips round the foot */
  function stump(r, h, snow, big) { const q = [c([0, 0, 0], [0, 0, h * 0.42], r * 1.12, r, above('bark')), c([0, 0, h * 0.42], [0.01, 0.01, h], r * 0.98, r * 0.20, above((g) => snow && g.n[2] > 0.80 ? 'snow' : 'pale'))]; const n = big ? 9 : 6; for (let i = 0; i < n; i++) { const a = i * 2.4, d = r + 0.09 + 0.12 * ((i * 0.618) % 1); if (snow && i % 3) continue; q.push(c([Math.cos(a) * d * 1.2, Math.sin(a) * d, 0.015], [Math.cos(a) * d * 1.2 + 0.05, Math.sin(a) * d + 0.02, 0.015], 0.024, 0.020, 'chip', { squash: [Z, 0.6], thin: 1, fix: 1 + (i % 2) * 2 })); } return q; }
  /* the cut of a sheet that is already placed in the game's books: width, height and pivot stay what they were, whatever is drawn inside */
  const BOX = { foxDen: [57, 39, 27, 17], beaverLodge: [129, 90, 62, 48] }, FAM = {}; for (const m of ['turf', 'earth', 'trod', 'mud', 'snow']) MATS[m].forEach((h, i) => { FAM[parseInt(h.slice(1), 16)] = [m, i]; });
  /* the grain, on the finished picture; the season is the turf's */
  function texture(px, W, H, name, o) {
    const id = new Array(W * H).fill(null), at = (x, y) => x >= 0 && y >= 0 && x < W && y < H ? id[y * W + x] : null, set = (x, y, rgb) => { const i = (y * W + x) * 4; px[i] = rgb[0]; px[i + 1] = rgb[1]; px[i + 2] = rgb[2]; px[i + 3] = 255; }, turf = TURF[o.season || (o.snow ? 'winter' : 'summer')];
    for (let i = 0; i < W * H; i++) if (px[i * 4 + 3]) id[i] = FAM[px[i * 4] * 65536 + px[i * 4 + 1] * 256 + px[i * 4 + 2]] || ['other', 0];
    const tone = (m, st, d) => { const k = Math.max(0, Math.min(4, st)); return m === 'turf' ? shade(turf, STEP[k] * (1 + d * 0.17)) : shade(MATS[m][k], m === 'snow' ? 1 + d * 0.045 : 1 + d * 0.13); };
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const c0 = at(x, y); if (!c0 || c0[0] === 'other') continue; const h = hash(x, y, 1), run = hash(x >> 1, y, 2), d = h < 0.075 || run < 0.035 ? -1 : h > 0.915 ? 1 : 0; set(x, y, tone(c0[0], c0[0] === 'mud' ? Math.min(3, c0[1]) : c0[1], d)); }
    if (name === 'foxDen') { // tufts as on the ground, a ragged foot and crown, blades that hang over the mouth
      for (let y = 2; y < H - 1; y++) for (let x = 2; x < W - 4; x++) { const c0 = at(x, y); if (!c0 || c0[0] !== 'turf' && !(o.snow && c0[0] === 'snow')) continue; if (hash(x, y, 3) < (o.snow ? 0.010 : 0.016)) for (let k = 0; k < 7; k++) for (let j = 0; j < (k === 0 || k === 6 ? 1 : 1 + ((k + x) % 2) * (1 + (hash(x + k, y, 4) > 0.6))); j++) if (at(x + k, y - j) && at(x + k, y - j)[0] !== 'hole' && at(x + k, y - j)[0] === c0[0]) set(x + k, y - j, shade(turf, j ? 0.76 : 0.64)); }
      for (let x = 1; x < W - 1; x++) for (let y = 1; y < H - 1; y++) { const c0 = at(x, y); if (!c0 || (c0[0] !== 'turf' && c0[0] !== 'snow')) continue; const u = at(x, y - 1), b = at(x, y + 1), t = c0[0] === 'snow' ? 0.9 : STEP[Math.min(4, c0[1])]; if (!u && hash(x, 7, 5) < 0.42 && c0[0] === 'turf') set(x, y - 1, shade(turf, t * 1.10)); if (!b && c0[0] === 'turf') { if (hash(x, 9, 6) < 0.5) set(x, y + 1, shade(turf, 0.74)); } if (b && b[0] === 'earth' && hash(x, 3, 7) < 0.55) for (let j = 1; j <= 1 + (hash(x, 4, 8) < 0.4 ? 1 : 0); j++) if (at(x, y + j) && at(x, y + j)[0] === 'earth') set(x, y + j, shade(turf, 0.74)); }
    } else { // the water line: wet mud, broken into pieces, with short ripples lying off it
      const foot = []; for (let x = 0; x < W; x++) { let y = H - 2; while (y > 0 && !at(x, y)) y--; foot.push(y); }
      for (let x = 1; x < W - 1; x++) { const y = foot[x], c0 = at(x, y); if (!c0 || y < 122 || c0[0] === 'other') continue; const k = nzz(x / 6, 1), cutBy = k < 0.42 ? 0 : k < 0.62 ? 1 : k < 0.80 ? 3 : 4; for (let j = 0; j < cutBy; j++) if (at(x, y - j) && at(x, y - j)[0] !== 'other') px[((y - j) * W + x) * 4 + 3] = 0; if (k < 0.42) set(x, y, shade(MATS.mud[0], 0.72)); if (k < 0.30) set(x, y - 1, shade(MATS.mud[0], 0.90)); }
      for (const [x0, l, dy] of [[52, 6, 2], [66, 9, 3], [84, 5, 2], [97, 10, 3], [118, 6, 2], [134, 8, 3], [150, 5, 3]]) for (let x = x0; x < x0 + l; x++) { const y = foot[x0 + (l >> 1)] + dy + (x > x0 + l - 3 ? -1 : 0); if (!at(x, y) && foot[x0] > 118) set(x, y, shade('#84a6a5', 1)); }
    }
  }
  const nzz = (x, k) => { const i = Math.floor(x), u = x - i, e = u * u * (3 - 2 * u); return hash(i, k, 9) * (1 - e) + hash(i + 1, k, 9) * e; };
  function draw(name, o) {
    o = o || {}; const W = 200, H = 200, pv = [100, 120], px = P.paint({ W, H, pivot: pv, mats: MATS }, PIECES[name](o), [], 0, {}); if (BOX[name]) texture(px, W, H, name, o); let a = W, b = -1, t = H, u = -1; for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (px[(y * W + x) * 4 + 3]) { a = Math.min(a, x); b = Math.max(b, x); t = Math.min(t, y); u = Math.max(u, y); }
    a--; t--; b++; u++; const B = BOX[name]; if (B) { const A = pv[0] - B[2], T = pv[1] - B[3]; if (A > a + 1 || T > t + 1 || A + B[0] - 1 < b - 1 || T + B[1] - 1 < u - 1) throw new Error(name + ' leaves its cell: ' + [A - a, T - t, b - A - B[0] + 1, u - T - B[1] + 1]); a = A; t = T; b = A + B[0] - 1; u = T + B[1] - 1; }
    const w = b - a + 1, h = u - t + 1, rgba = new Uint8ClampedArray(w * h * 4); for (let y = 0; y < h; y++) rgba.set(px.subarray(((y + t) * W + a) * 4, ((y + t) * W + a + w) * 4), y * w * 4); return { w, h, pivot: { x: pv[0] - a, y: pv[1] - t }, rgba };
  }
  /* every sheet of a piece: [file name, what to ask of draw].  The den also has the tones of spring and autumn; its plain sheet is summer */
  const sheets = (n) => [[n, { snow: false }], [n + '_snow', { snow: true }], ...(n === 'foxDen' ? [[n + '_spring', { season: 'spring' }], [n + '_autumn', { season: 'autumn' }]] : [])];
  root.AnimalProps = { PIECES, MATS, TURF, draw, sheets, above, lay };
})(globalThis);

/* COAST RIG 11, part 5: THE ROCKS. Ten forms, sandstone and granite, on the rock kit's own shapes.

     b = CoastRig11.rock('block', {variant: 0..3, stone: 'sandstone' | 'granite', tide: 'dry' | 'wet' | 'awash', dress: 0 | 1 | 2, mirror})
     -> {w, h, pivot, albedo, unlit, mask, normal}

   The kit's shapes are good, its surface is not: beds, joints, sockets, flecks and lichen on a thing forty pixels wide.
   So PxRockIso2 still builds every rock (cell, outline, foot point, which way each part of it faces, where the water
   stands) and only the paint is new. Pinholes inside the kit's outline are closed; nothing of it is taken away. A rock has a lit top, a front, a shaded side to the right, a thin broken light along
   the edge of the top, and one or two cracks. In a heap, each stone has its own tone and its shade on the next.
   dress 1 is a band of barnacle at the tide line, dress 2 a skirt of rockweed, both in one piece and not in dots. */
(function (root) {
  'use strict';
  const C = root.CoastRig11 = root.CoastRig11 || {}, P = root.PxLang, R = root.PxRockIso2;
  if (!R) throw new Error('rocks11.js: load pxRockIso2.js first');
  const { hash2, clamp } = P, FL = Math.floor, RD = Math.round;
  const FORMS = ['block', 'cobbles', 'erratic', 'knuckle', 'wedge', 'skerry', 'cloven', 'slab', 'fin', 'scree'], STONES = ['sandstone', 'granite'], NAME = {}; FORMS.forEach(f => NAME[f] = f[0].toUpperCase() + f.slice(1));
  const hex = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)], mix = (a, b, t) => a.map((v, i) => v + (b[i] - v) * t);
  /* five tones: crack, shaded side, front, lit top, edge of the top. Three neighbours of each, so stones differ a little */
  const RAMP = {
    sandstone: [['#38302d', '#6b4031', '#955a3d', '#ad7856', '#be8a66'], ['#3a312d', '#74452f', '#a6583b', '#c2805a', '#cf946d'], ['#3d332e', '#7c4c36', '#b36b4b', '#c98c64', '#d49f7a']].map(r => r.map(hex)),
    granite: [['#30363a', '#4c5455', '#6b716c', '#8b8f86', '#a1a399'], ['#33393c', '#535b5b', '#757b75', '#969a90', '#abada2'], ['#363c3e', '#5a615f', '#7f847d', '#a0a398', '#b4b5a9']].map(r => r.map(hex)) };
  const SHELL = ['#61615e', '#8a837c', '#a8a298'].map(hex), WEED = ['#2f2c1e', '#463d20', '#5e5122', '#7d6a3a'].map(hex), WATER = [40, 62, 74];
  const TOP = 3, FRONT = 2, SIDE = 1, CRACK = 0, RIM = 4;

  function rock(form, o) {
    o = Object.assign({ variant: 0, stone: 'sandstone', tide: 'dry', dress: 0, mirror: false }, o || {});
    const b = R.build(form, o), { w: W, h: H } = b, N = W * H, a = new Uint8Array(b.tile.a), g = {}, km = new Uint8ClampedArray(R.mask(b)), seed = 9100 + FORMS.indexOf(form) * 97 + o.variant * 31, ramp = RAMP[o.stone]; if (!ramp) throw new Error('coast-11: no rock colours for ' + o.stone);
    for (const k of ['f', 'nx', 'ny', 'cap', 'wz', 'zb']) g[k] = b.geo[k].slice();
    /* the kit's shapes have pinholes and combed edges its grain used to hide: a gap with rock on most sides is closed */
    for (let r = 0; r < 6; r++) { const was = new Uint8Array(a); for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) { const i = y * W + x; if (was[i]) continue; let n = 0, j = -1; for (const d of [-1, 1, -W, W, -W - 1, -W + 1, W - 1, W + 1]) if (was[i + d]) { n++; if (j < 0) j = i + d; } if (n < 5 || !(was[i - 1] && was[i + 1] || was[i - W] && was[i + W])) continue; a[i] = 1; for (const k of Object.keys(g)) g[k][i] = g[k][j]; km[i * 4 + 1] = km[j * 4 + 1]; km[i * 4 + 2] = km[j * 4 + 2]; } }
    const ms = new Int16Array(N).fill(-1); let t = new Int8Array(N).fill(-1), many = 0; for (let i = 0; i < N; i++) if (a[i]) { ms[i] = g.f[i] >> 6; many = Math.max(many, ms[i]); const nx = g.nx[i], lf = g.f[i] & 63; t[i] = g.cap[i] ? (nx > .34 ? SIDE : nx > .12 || g.ny[i] > .25 ? FRONT : TOP) : nx > .30 ? SIDE : FRONT; }
    /* every stone has a lit top: where the kit tips all of a top away, the parts of it that look up most still take the light */
    const tops = {}; for (let i = 0; i < N; i++) if (t[i] >= 0) { const q = tops[ms[i]] || (tops[ms[i]] = { n: 0, top: 0, cap: {} }); q.n++; if (t[i] === TOP) q.top++; if (g.cap[i] && t[i] !== TOP) q.cap[g.f[i]] = g.nx[i]; }
    for (let i = 0; i < N; i++) if (t[i] >= 0 && t[i] !== TOP && g.cap[i]) { const q = tops[ms[i]]; if (q.top > q.n * .10) continue; const least = Math.min(...Object.values(q.cap)); if (g.nx[i] <= least + .02) t[i] = TOP; }
    /* small facets go into the plane beside them, stone by stone */
    for (const r of [2, 2, 1]) { const q = new Int8Array(t); for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (t[i] < 0) continue; const c = [0, 0, 0, 0]; for (let e = -r; e <= r; e++) for (let d = -r; d <= r; d++) { const X = x + d, Y = y + e; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const j = Y * W + X; if (t[j] > 0 && ms[j] === ms[i]) c[t[j]]++; } let m = t[i]; for (let k = 1; k < 4; k++) if (c[k] > c[m]) m = k; q[i] = m; } t = q; }
    /* a rock with no shaded side at all gets one, down its right */
    const box = {}; for (let i = 0; i < N; i++) if (t[i] >= 0) { const x = i % W, y = FL(i / W), q = box[ms[i]] || (box[ms[i]] = { x0: x, x1: x, y0: y, y1: y, n: 0, s: 0 }); q.x0 = Math.min(q.x0, x); q.x1 = Math.max(q.x1, x); q.y1 = y; q.n++; if (t[i] === SIDE) q.s++; }
    for (let i = 0; i < N; i++) { if (t[i] !== FRONT) continue; const q = box[ms[i]], x = i % W, y = FL(i / W), wd = q.x1 - q.x0 + 1; if (q.s > q.n * .12) continue; if (x > q.x0 + wd * (.66 + .12 * hash2(ms[i], 1, seed)) + (hash2(FL(y / 3), ms[i], seed + 2) - .5) * 2) t[i] = SIDE; }
    const at = (x, y) => x < 0 || y < 0 || x >= W || y >= H ? -1 : t[y * W + x], m0 = (x, y) => x < 0 || y < 0 || x >= W || y >= H ? -1 : ms[y * W + x], out = new Int8Array(t);
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (t[i] < 0) continue; const m = ms[i], big = box[m].n > 90;
      if (big && t[i] === TOP && at(x, y + 1) === FRONT && m0(x, y + 1) === m && hash2(FL(x / 6), m, seed + 3) < .62) out[i] = RIM;
      if (big && t[i] === TOP && at(x, y + 1) === RIM) out[i] = TOP;
      /* the shade one stone throws on the next, down and to the right of it */
      const l = m0(x - 1, y), u = m0(x, y - 1); if (l >= 0 && l !== m && g.zb[i - 1] > g.zb[i] + 1 || u >= 0 && u !== m && g.zb[i - W] > g.zb[i] + 1) out[i] = CRACK;
      if (at(x, y + 1) < 0 && t[i] !== TOP) out[i] = CRACK; }
    /* one or two cracks in what is big enough to have them */
    let cr = 0; for (const [m, q] of Object.entries(box).sort((p, r) => r[1].n - p[1].n)) { if (q.n < 260 || cr > 1) break; const n = q.n > 700 && hash2(+m, 5, seed) < .6 ? 2 : 1;
      for (let k = 0; k < n && cr < 2; k++) { let x = RD(q.x0 + (q.x1 - q.x0) * (k ? .56 + .1 * hash2(+m, 8, seed) : .20 + .22 * hash2(+m, 6, seed))), y = q.y0; while (y < q.y1 && !(at(x, y) === FRONT && m0(x, y) === +m)) y++; if (k) y += RD((q.y1 - y) * .45); const len = RD((q.y1 - y) * (k ? .5 : .30 + .30 * hash2(k, 7, seed))); if (len < 5) continue; cr++; for (let e = 0; e < len; e++, y++) { if (at(x, y) < 0 || m0(x, y) !== +m) break; out[y * W + x] = CRACK; if (e % 4 === 3) { x += (hash2(e, k, seed + 8) < .75) === !k ? 1 : -1; if (at(x, y) >= 0) out[y * W + x] = CRACK; } } } }
    /* no crumbs: a pixel like none round it takes the tone most of them have */
    for (let r = 0; r < 2; r++) { const q = new Int8Array(out); for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (q[i] < 0) continue; const c = [0, 0, 0, 0, 0]; let same = 0; for (let e = -1; e < 2; e++) for (let d = -1; d < 2; d++) { const X = x + d, Y = y + e; if (!d && !e || X < 0 || Y < 0 || X >= W || Y >= H) continue; const v = q[Y * W + X]; if (v < 0) continue; c[v]++; if (v === q[i]) same++; } if (same > 1) continue; let m = q[i]; for (let k = 0; k < 5; k++) if (c[k] > c[m]) m = k; out[i] = m; } }
    const mk = () => new Uint8ClampedArray(N * 4), res = { albedo: mk(), unlit: mk(), mask: mk(), normal: mk() }, NR = { [TOP]: [-.12, -.62], [RIM]: [-.2, -.7], [FRONT]: [-.06, .02], [SIDE]: [.44, .08], [CRACK]: [.3, .2] };
    let top = 1; for (let i = 0; i < N; i++) if (a[i]) top = Math.max(top, g.wz[i]);
    const tide = b.tideZ, sea = b.waterZ, awash = o.tide === 'awash' || R.FORMS[form].role === 'water';
    for (let i = 0; i < N; i++) {
      if (t[i] < 0) continue; const x = i % W, y = FL(i / W), z = g.wz[i], p = i * 4, k = out[i]; let c = ramp[many ? FL(hash2(ms[i], 9, seed) * 3) : (o.variant + 1) % 3][k], b3 = k >= TOP ? 1.24 : k === FRONT ? 1 : .76, hang = 0;
      const jag = (n, s, m) => RD((hash2(FL(x / n), 1, seed + s) - .5) * m);
      if (o.dress === 1 && k > CRACK && z > tide * .35 + jag(5, 20, 3) && z < tide * 1.25 + 2 + jag(4, 21, 4) && hash2(FL(x / 9), 2, seed + 22) < .7) c = SHELL[k === SIDE ? 0 : k === FRONT ? 1 : 2];
      if (o.dress === 2) { const u = x + RD((hash2(FL(z / 3), 6, seed + 26) - .5) * 1.4), lock = FL(u / 5), len = tide * (1.0 + 1.0 * hash2(lock, 3, seed + 23)) + 3; if (z < len && hash2(FL(x / 11), 4, seed + 24) < .8) { hang = 1; c = WEED[(u + 50) % 5 === 4 && z < len - 3 && hash2(lock, 7, seed + 27) < .55 ? 0 : k === SIDE || k === CRACK ? 1 : z > len - 2.4 ? 3 : 2]; } }
      const wet = o.tide !== 'dry' && z < Math.max(tide, top * .30) * (o.tide === 'awash' ? 1.5 : 1.15) + 2 + jag(6, 25, 3); if (wet && !hang) c = mix(mix(c, [58, 74, 82], .24), [0, 0, 0], .16); else if (wet) c = mix(c, [0, 0, 0], .12);
      if (awash && sea > 0) { if (z < sea - 1) c = mix(c, WATER, .50); else if (z < sea + .6) c = mix(c, WATER, .72); }
      const [nx, ny] = NR[k], L = Math.hypot(nx, ny, 1); for (let q = 0; q < 3; q++) { res.albedo[p + q] = c[q]; res.unlit[p + q] = c[q] / b3; }
      res.mask[p] = b3 > 1 ? 224 : b3 < 1 ? 56 : 144; res.mask[p + 1] = km[p + 1]; res.mask[p + 2] = km[p + 2];   /* back rim and relief stay the kit's */
      res.normal[p] = RD(127.5 + nx / L * 127.5); res.normal[p + 1] = RD(127.5 - ny / L * 127.5); res.normal[p + 2] = RD(127.5 + 127.5 / L);
      for (const q of ['albedo', 'unlit', 'mask', 'normal']) res[q][p + 3] = 255;
    }
    return Object.assign({ form, w: W, h: H, pivot: [W / 2, b.baseY] }, res);
  }
  C.ROCKS = { FORMS, STONES, NAME, RAMP }; C.rock = rock;
})(typeof globalThis !== 'undefined' ? globalThis : window);

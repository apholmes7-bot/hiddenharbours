/* Hidden Harbours: the painter the land animals share.
   The turntable, camera, light and ramp steps are cormorantIsoRig.js's (8 headings, 45 degrees CLOCKWISE from north,
   elevation 40, 32 px = 1 m, light from the upper left).  What differs, and why:
   - Solids are round cones and ellipsoids, met exactly by each pixel's rays, not facets.  There are no faces, so none can be
     inside out, and a leg cannot fall between two pixel centres.
   - A pixel asks 16 rays; it is drawn when enough of them hit, in the material most of them hit, at the nearest ramp step.
     Flat tones: no dither, no outline, no ground shadow.
   - The clean-up runs until no pixel stands alone and no checker cell is left.  Only a drawn eye may be one pixel.
   Rig space: +x right, +y nose, +z up, metres; z = 0 is the ground (or the water) under the feet. */
(function (root) {
  const S = 32, ELEV = 40 * Math.PI / 180, SE = Math.sin(ELEV), CE = Math.cos(ELEV), N = 4;
  const LN = (() => { const v = [-0.42, 0.72, 0.52], m = Math.hypot(...v); return v.map(c => c / m); })();
  const T = { gain: 3.0, bias: 1.62, edge: 0.075, cover: 0.5, coverThin: 0.36, water: [41, 88, 104], waterStep: 0.14, murk: 0.24 };
  const rgb = (h) => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16));
  const mod = (a, n) => ((a % n) + n) % n;

  function basis(dir) { const th = -dir * Math.PI / 4; return { c: Math.cos(th), s: Math.sin(th) }; }
  const toView = (p, B) => { const x = p[0] * B.c - p[1] * B.s, y = p[0] * B.s + p[1] * B.c; return [x, y * SE + p[2] * CE, y * CE - p[2] * SE]; };
  const fromView = (v, B) => { const y = v[1] * SE + v[2] * CE, z = v[1] * CE - v[2] * SE; return [v[0] * B.c + y * B.s, -v[0] * B.s + y * B.c, z]; };
  const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];

  /* a round cone from a to b.  o.squash [u, k]: the solid is k times as wide along the unit direction u. */
  function cone(a, b, ra, rb, mat, o) { return Object.assign({ a, b, ra, rb, mat, db: 0, tone: 0 }, o || {}); }

  function prep(q, B) {
    let a = toView(q.a, B), b = toView(q.b, B), u = null, k = 1;
    if (q.squash) { u = toView(q.squash[0], B); k = 1 / q.squash[1]; }
    const sq = (p) => { if (!u) return p; const d = dot(p, u) * (k - 1); return [p[0] + u[0] * d, p[1] + u[1] * d, p[2] + u[2] * d]; };
    const A = sq(a), C = sq(b); let rd = sq([0, 0, 1]); const L = Math.hypot(...rd); rd = rd.map(c => c / L);
    const ba = [C[0] - A[0], C[1] - A[1], C[2] - A[2]], rr = q.ra - q.rb, m0 = dot(ba, ba), m2 = dot(ba, rd), d2 = m0 - rr * rr;
    const R = Math.max(q.ra, q.rb) * (k < 1 ? 1 / k : 1) + 0.01;
    return { q, A, C, u, k, sq, rd, L, ba, rr, m0, m2, d2, x0: Math.min(a[0], b[0]) - R, x1: Math.max(a[0], b[0]) + R, y0: Math.min(a[1], b[1]) - R, y1: Math.max(a[1], b[1]) + R };
  }
  /* the nearest hit on the ray x, y (view space) toward +depth: [depth, normal, share along the axis] or null */
  function hit(g, x, y) {
    const ro = g.sq([x, y, -4]), oa = [ro[0] - g.A[0], ro[1] - g.A[1], ro[2] - g.A[2]], { rd, ba, rr, m0, m2, d2 } = g, ra = g.q.ra, rb = g.q.rb;
    const m1 = dot(ba, oa), m3 = dot(rd, oa), m5 = dot(oa, oa); let t = Infinity, n = null, s = 0;
    if (d2 > 1e-9) {
      const k2 = d2 - m2 * m2, k1 = d2 * m3 - m1 * m2 + m2 * rr * ra, k0 = d2 * m5 - m1 * m1 + m1 * rr * ra * 2 - m0 * ra * ra, h = k1 * k1 - k0 * k2;
      if (h >= 0 && Math.abs(k2) > 1e-9) { const tt = (-Math.sqrt(h) - k1) / k2, w = m1 - ra * rr + tt * m2; if (w > 0 && w < d2) { t = tt; s = w / d2; n = [0, 1, 2].map(i => d2 * (oa[i] + tt * rd[i]) - ba[i] * w); } }
    }
    if (!n) {
      const ob = [ro[0] - g.C[0], ro[1] - g.C[1], ro[2] - g.C[2]], m6 = dot(ob, rd), h1 = m3 * m3 - m5 + ra * ra, h2 = m6 * m6 - dot(ob, ob) + rb * rb;
      if (h1 > 0) { t = -m3 - Math.sqrt(h1); s = 0; n = [0, 1, 2].map(i => oa[i] + t * rd[i]); }
      if (h2 > 0) { const t2 = -m6 - Math.sqrt(h2); if (t2 < t) { t = t2; s = 1; n = [0, 1, 2].map(i => ob[i] + t2 * rd[i]); } }
      if (!n) return null;
    }
    if (g.u) { const d = dot(n, g.u) * (g.k - 1); n = [n[0] + g.u[0] * d, n[1] + g.u[1] * d, n[2] + g.u[2] * d]; }
    const l = Math.hypot(...n) || 1; return [t / g.L - 4, [n[0] / l, n[1] / l, n[2] / l], s];
  }

  /* M: { W, H, pivot:[x, y], mats:{ name:[five colours] } }.  A solid marked `thin` (leg, ear, twig) needs less of a pixel to show.  solids: cone()s.  eyes: [{ p, n, c }]: a point, the way it looks, a colour. */
  function paint(M, solids, eyes, dir, o) {
    o = o || {}; const { W, H } = M, [cx, cy] = M.pivot, B = basis(dir), G = solids.map(q => prep(q, B));
    const nS = N * N; let back = -1; const zb = new Float32Array(W * H * nS).fill(1e9), who = new Array(W * H * nS).fill(null), sh = new Float32Array(W * H * nS), hz = new Float32Array(W * H * nS), tn = new Uint8Array(W * H * nS);
    for (const g of G) {
      const X0 = Math.max(0, Math.floor(cx + g.x0 * S)), X1 = Math.min(W - 1, Math.ceil(cx + g.x1 * S)), Y0 = Math.max(0, Math.floor(cy - g.y1 * S)), Y1 = Math.min(H - 1, Math.ceil(cy - g.y0 * S)), q = g.q;
      for (let y = Y0; y <= Y1; y++) for (let x = X0; x <= X1; x++) for (let k = 0; k < nS; k++) {
        const vx = (x + ((k % N) + 0.5) / N - cx) / S, vy = (cy - y - (((k / N) | 0) + 0.5) / N) / S, r = hit(g, vx, vy); if (!r) continue;
        const i = (y * W + x) * nS + k, d = r[0] - q.db; if (d >= zb[i]) continue;
        const p = fromView([vx, vy, r[0]], B); if (o.waterZ != null && p[2] < o.waterZ - T.murk) continue; const m = typeof q.mat === 'function' ? q.mat({ t: r[2], p, n: fromView(r[1], B) }) : q.mat; if (!m) continue;
        zb[i] = d; who[i] = m; if (r[1][2] > back) back = r[1][2]; hz[i] = p[2]; sh[i] = q.fix != null ? q.fix : (r[1][0] * LN[0] + r[1][1] * LN[1] - r[1][2] * LN[2]) * T.gain + T.bias + q.tone;
        tn[i] = q.thin ? 1 : 0;
      }
    }
    const col = new Array(W * H).fill(null), dep = new Float32Array(W * H), zz = new Float32Array(W * H), keep = new Uint8Array(W * H), eyeAt = [];
    for (let i = 0; i < W * H; i++) {
      const c = {}; let n = 0; for (let k = 0; k < nS; k++) { const m = who[i * nS + k]; if (m) { n++; (c[m] || (c[m] = [0, 0, 0, 0, 0])); const e = c[m]; e[0]++; e[1] += sh[i * nS + k]; e[2] += zb[i * nS + k]; e[3] += hz[i * nS + k]; e[4] += tn[i * nS + k]; } }
      if (!n) continue; let best = null; for (const m of Object.keys(c)) if (!best || c[m][0] > c[best][0]) best = m;
      if (n / nS < (c[best][4] * 2 > c[best][0] ? T.coverThin : T.cover)) continue;
      const e = c[best]; col[i] = [best, Math.max(0, Math.min(4, Math.round(e[1] / e[0])))]; dep[i] = e[2] / e[0]; zz[i] = e[3] / e[0];
    }
    // heads drawn by hand, pixel by pixel, for the way they face the camera; each stands at the depth of its head
    for (const g of (o.stamps || [])) { const v = toView(g.p, B), X = Math.floor(cx + v[0] * S), Y = Math.floor(cy - v[1] * S); for (const [dx, dy, m, st, dz] of g.px) { const x = X + dx, y = Y + dy, i = y * W + x; if (x < 0 || y < 0 || x >= W || y >= H || (col[i] && dep[i] < v[2] - g.r - 0.10 + dz)) continue; col[i] = [m, st]; dep[i] = v[2] - g.r * 0.5 + dz; zz[i] = g.p[2]; if (m === 'eye') { keep[i] = 1; eyeAt.push([x, y]); } else keep[i] = 0; } }
    // a part that stands behind another goes one step down where they meet: form, not an outline
    const cut = []; for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (!col[i]) continue; for (const [dx, dy] of [[1, 0], [0, 1]]) { if (x + dx >= W || y + dy >= H) continue; const j = i + dy * W + dx; if (col[j] && Math.abs(dep[i] - dep[j]) > T.edge) cut.push(dep[i] > dep[j] ? i : j); } }
    for (const i of new Set(cut)) col[i][1] = Math.max(0, col[i][1] - 1);
    /* M.edge: found in the grass.  The upper edge of the shape, where the sky falls on it, goes one step up (a ramp may keep a sixth tone for
       that alone); the lowest part near the ground goes down.  Both stay inside the shape and both are single flat steps, so it is no outline. */
    if (M.edge) { const E = M.edge, up = [], dn = [], at = (x, y) => x >= 0 && y >= 0 && x < W && y < H && col[y * W + x], skip = new Set(E.skip || []); let low = -1; for (let i = 0; i < W * H; i++) if (col[i]) low = Math.max(low, i / W | 0);
      for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x, c = col[i]; if (!c || skip.has(c[0])) continue; if (!at(x, y - 1) && zz[i] > E.foot) up.push(i); else if (E.second && !at(x, y - 2) && zz[i] > E.foot) c[1] = Math.max(c[1], E.second); else if (o.waterZ == null && y > low - E.rows && zz[i] < E.foot && c[1] <= 4) dn.push(i); }
      for (const i of up) { const c = col[i]; c[1] = Math.min(M.mats[c[0]].length - 1, Math.max(E.least, c[1] + 1)); } for (const i of dn) col[i][1] = Math.max(0, col[i][1] - 1); }
    const ramp = new Map(); for (const m of Object.keys(M.mats)) for (const c of M.mats[m]) if (!ramp.has(c)) ramp.set(c, m);
    const out = col.map(c => c ? M.mats[c[0]][c[1]] : null);
    for (const e of eyes || []) { const v = toView(e.p, B), n = toView(e.n, B); if (n[2] > 0.12) continue; const x = Math.floor(cx + v[0] * S), y = Math.floor(cy - v[1] * S), i = y * W + x; if (x < 0 || y < 0 || x >= W || y >= H || !out[i] || v[2] - 0.035 > dep[i] || eyeAt.some(q => Math.abs(q[0] - x) < 2 && Math.abs(q[1] - y) < 2)) continue; out[i] = e.c; keep[i] = 1; eyeAt.push([x, y]); }
    clean(out, keep, W, H, (c) => ramp.get(c));
    const px = new Uint8ClampedArray(W * H * 4);
    for (let i = 0; i < W * H; i++) { if (!out[i]) continue; let c = rgb(out[i]), a = 255; if (o.waterZ != null && zz[i] < o.waterZ - 0.004) { const m0 = Math.min(0.72, 0.30 + (o.waterZ - zz[i]) * 0.9), m = 0.30 + Math.round((m0 - 0.30) / T.waterStep) * T.waterStep; c = c.map((v, k) => v * (1 - m) + T.water[k] * m); a = 160; } px[i * 4] = Math.round(c[0]); px[i * 4 + 1] = Math.round(c[1]); px[i * 4 + 2] = Math.round(c[2]); px[i * 4 + 3] = a; }
    if (o.waterZ != null) clearLonely(px, keep, W, H);
    px.eyes = eyeAt; px.back = back; return px;
  }

  const N8 = [[-1, -1], [0, -1], [1, -1], [-1, 0], [1, 0], [-1, 1], [0, 1], [1, 1]];
  /* flat tones: loose bits of the shape go, then a pixel alone in its colour takes a tone beside it, of its own coat if it can, then checker cells */
  function clean(out, keep, W, H, fam) {
    const at = (x, y) => x < 0 || y < 0 || x >= W || y >= H ? null : out[y * W + x];
    const seen = new Uint8Array(W * H), parts = []; for (let i = 0; i < W * H; i++) { if (!out[i] || seen[i]) continue; const p = [i]; seen[i] = 1; for (let k = 0; k < p.length; k++) for (const [dx, dy] of N8) { const x = p[k] % W + dx, y = (p[k] / W | 0) + dy, j = y * W + x; if (at(x, y) && !seen[j]) { seen[j] = 1; p.push(j); } } parts.push(p); }
    parts.sort((a, b) => b.length - a.length); for (const p of parts.slice(1)) if (p.length < 5) for (const i of p) { out[i] = null; keep[i] = 0; }
    const most = (list) => { const c = new Map(); let b = null, n = 0; for (const v of list) { const k = (c.get(v) || 0) + 1; c.set(v, k); if (k > n) { n = k; b = v; } } return b; };
    for (let pass = 0; pass < 24; pass++) { let changed = 0;
      const done = new Uint8Array(W * H);
      for (let i = 0; i < W * H; i++) { const c = out[i]; if (!c || keep[i] || done[i]) continue; const p = [i]; done[i] = 1; for (let k = 0; k < p.length && p.length < 4; k++) for (const [dx, dy] of N8) { const x = p[k] % W + dx, y = (p[k] / W | 0) + dy, j = y * W + x; if (at(x, y) === c && !keep[j] && !p.includes(j)) { p.push(j); done[j] = 1; } }
        const min = 2; if (p.length >= min) continue; const wall = []; for (const q of p) for (const [dx, dy] of N8) { const x = q % W + dx, y = (q / W | 0) + dy, v = at(x, y); if (v && !keep[y * W + x] && v !== c) { wall.push(v); if (!dx || !dy) wall.push(v); } }
        if (!wall.length) { if (p.length === 1) { out[p[0]] = null; changed++; } continue; } const kin = wall.filter(v => fam(v) === fam(c)), b = most(kin.length ? kin : wall); for (const q of p) out[q] = b; changed++; }
      for (let y = 0; y + 1 < H; y++) for (let x = 0; x + 1 < W; x++) { const a = at(x, y), b = at(x + 1, y), c = at(x, y + 1), d = at(x + 1, y + 1); if (!a || a !== d || !b || b !== c || a === b) continue; const f = keep[y * W + x] || keep[(y + 1) * W + x + 1] ? [y * W + x + 1, a] : [(y + 1) * W + x + 1, b]; out[f[0]] = f[1]; changed++; }
      if (!changed) break; }
  }
  function clearLonely(px, keep, W, H) { // the wet line can cut a patch: same rule on the final colours
    for (let pass = 0; pass < 8; pass++) { let ch = 0; for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (!px[i * 4 + 3] || keep[i]) continue; let alone = true, j0 = -1; for (const [dx, dy] of N8) { const X = x + dx, Y = y + dy, j = Y * W + X; if (X < 0 || Y < 0 || X >= W || Y >= H || !px[j * 4 + 3] || keep[j]) continue; if (j0 < 0 || (!dx || !dy)) j0 = j; if (px[j * 4] === px[i * 4] && px[j * 4 + 1] === px[i * 4 + 1] && px[j * 4 + 2] === px[i * 4 + 2]) alone = false; } if (alone && j0 >= 0) { for (let k = 0; k < 4; k++) px[i * 4 + k] = px[j0 * 4 + k]; ch++; } }
      const same = (a, b) => px[a * 4 + 3] && px[b * 4 + 3] && px[a * 4] === px[b * 4] && px[a * 4 + 1] === px[b * 4 + 1] && px[a * 4 + 2] === px[b * 4 + 2];
      for (let y = 0; y + 1 < H; y++) for (let x = 0; x + 1 < W; x++) { const a = y * W + x, b = a + 1, c = a + W, d = c + 1; if (same(a, d) && same(b, c) && !same(a, b)) { const [t, s] = keep[d] ? [b, a] : [d, b]; for (let k = 0; k < 4; k++) px[t * 4 + k] = px[s * 4 + k]; ch++; } }
      if (!ch) break; } }

  root.AnimalPainter = { S, ELEV, LN, T, basis, toView, cone, paint, mod };
})(globalThis);

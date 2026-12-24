/* Hidden Harbours: SEA MAMMAL CORE. The turntable, skeleton, closed body and flat painter the five sea
   mammal rigs share. Plain script, no packages, no engine calls: it hangs one global, MammalCore.

   THE CAMERA is the birds' (cormorantIsoRig.js): 8 headings in 45 degree steps, row 0 north, CLOCKWISE,
   elevation 40, 32 px = 1 m. A metre of height is 0.766 m up the picture, a metre going away is 0.643 m.
   Animal space: +x right side, +y nose, +z up; origin = the pivot (ground under the belly / still water line).

   THE BODY is a set of closed shells (loft, fins, flippers, flukes) skinned to named bones. Every shell is
   watertight by itself; they sit inside each other where they meet. bodyMesh() hands out points, triangles
   and bone weights in the rest pose; clips() hands out numbers per bone and frame.

   THE PAINTER is not the birds' facet painter. It shades every sample from the smooth normal, snaps it to
   the nearest ramp step, takes the most common tone of 4 x 4 samples for each pixel, then folds every patch
   under MIN_PATCH pixels into its neighbour. So: hard edges, flat steps, no dots, no line round the shape. */
(function (root) {
  'use strict';
  const S = 32, DEG = Math.PI / 180, ELEV = 40, SS = 4;
  const SE = Math.sin(ELEV * DEG), CE = Math.cos(ELEV * DEG);
  const WATER = '#123034', DEEP = '#101a19', DEEP_A = 160;
  const UNDER = { base: 0.30, perMetre: 0.9, step: 0.14, max: 0.72 };
  const MIN_PATCH = 5;
  const unit = (v) => { const m = Math.hypot(v[0], v[1], v[2]) || 1; return [v[0] / m, v[1] / m, v[2] / m]; };
  const LN = unit([-0.52, 0.78, 0.34]);          // the birds' key light, upper left, fixed to the screen, but lower: it grazes the edge,
                                                 // so the brightest step starts ON the upper left edge and no dark rim is left there
  const LN_TOP = unit([0, 0.90, 0.40]);          // sheet A only: straight above, since the game mirrors that sheet
  const hex2rgb = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];
  const mod = (a, n) => ((a % n) + n) % n;
  const clamp = (v, a, b) => v < a ? a : v > b ? b : v;
  const smooth = (a, b, x) => { const t = clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
  const lerp = (a, b, t) => a + (b - a) * t;

  /* ---- 3x3 maths, row major ---- */
  const mul = (a, b) => { const o = new Array(9); for (let r = 0; r < 3; r++) for (let c = 0; c < 3; c++) o[r * 3 + c] = a[r * 3] * b[c] + a[r * 3 + 1] * b[c + 3] + a[r * 3 + 2] * b[c + 6]; return o; };
  const app = (m, v) => [m[0] * v[0] + m[1] * v[1] + m[2] * v[2], m[3] * v[0] + m[4] * v[1] + m[5] * v[2], m[6] * v[0] + m[7] * v[1] + m[8] * v[2]];
  const RX = (a) => { const c = Math.cos(a), s = Math.sin(a); return [1, 0, 0, 0, c, -s, 0, s, c]; };       // + = nose up
  const RY = (a) => { const c = Math.cos(a), s = Math.sin(a); return [c, 0, s, 0, 1, 0, -s, 0, c]; };       // + = right side down
  const RZ = (a) => { const c = Math.cos(a), s = Math.sin(a); return [c, -s, 0, s, c, 0, 0, 0, 1]; };       // + = nose to the left

  /* ---- smooth station tables: monotone cubic, so a loft never overshoots its numbers ---- */
  function curve(xs, ys) {
    const n = xs.length, d = [], m = new Array(n);
    for (let i = 0; i < n - 1; i++) d.push((ys[i + 1] - ys[i]) / (xs[i + 1] - xs[i]));
    m[0] = d[0]; m[n - 1] = d[n - 2];
    for (let i = 1; i < n - 1; i++) m[i] = d[i - 1] * d[i] <= 0 ? 0 : 2 / (1 / d[i - 1] + 1 / d[i]);
    return (x) => {
      if (x <= xs[0]) return ys[0]; if (x >= xs[n - 1]) return ys[n - 1];
      let i = 0; while (x > xs[i + 1]) i++;
      const h = xs[i + 1] - xs[i], t = (x - xs[i]) / h, a = 1 - t;
      return ys[i] * (1 + 2 * t) * a * a + h * m[i] * t * a * a + ys[i + 1] * t * t * (3 - 2 * t) - h * m[i + 1] * t * t * a;
    };
  }

  /* ---- closed shells ----------------------------------------------------------------------------- */
  // loft: stations [y, z centre, half width, half height up, half height down], tail first or nose first
  function loft(name, st, rings, segs, opts) {
    const s = st.slice().sort((a, b) => a[0] - b[0]), ys = s.map((r) => r[0]);
    const zc = curve(ys, s.map((r) => r[1])), hw = curve(ys, s.map((r) => r[2])), hu = curve(ys, s.map((r) => r[3])), hd = curve(ys, s.map((r) => r[4]));
    const y0 = ys[0], y1 = ys[ys.length - 1], P = [], T = [], e = (opts && opts.power) || 1;
    const pw = (v) => Math.sign(v) * Math.pow(Math.abs(v), e);
    P.push([0, y0, zc(y0)]);
    for (let i = 1; i < rings; i++) {
      const t = i / rings, y = lerp(y0, y1, 0.5 - 0.5 * Math.cos(Math.PI * t) * (0.55 + 0.45 * Math.abs(Math.cos(Math.PI * t))));
      for (let j = 0; j < segs; j++) { const a = j / segs * 2 * Math.PI, c = Math.cos(a), q = Math.sin(a);
        P.push([pw(c) * hw(y), y, zc(y) + pw(q) * (q > 0 ? hu(y) : hd(y))]); }
    }
    P.push([0, y1, zc(y1)]);
    const id = (i, j) => 1 + (i - 1) * segs + (j % segs), last = P.length - 1;
    for (let j = 0; j < segs; j++) T.push([0, id(1, j), id(1, j + 1)]);
    for (let i = 1; i < rings - 1; i++) for (let j = 0; j < segs; j++) { T.push([id(i, j), id(i + 1, j), id(i + 1, j + 1)]); T.push([id(i, j), id(i + 1, j + 1), id(i, j + 1)]); }
    for (let j = 0; j < segs; j++) T.push([last, id(rings - 1, j + 1), id(rings - 1, j)]);
    return orient({ name, P, T });
  }
  // fin: sections root to tip, each {a:[leading edge], b:[trailing edge], t: half thickness}; n = thickness direction
  function fin(name, secs, n, steps, extra) {
    const N = unit(n), P = [], T = [], K = 10, us = secs.map((_, i) => i / (secs.length - 1));
    const cv = (f) => curve(us, secs.map(f)), A = [0, 1, 2].map((k) => cv((s) => s.a[k])), B = [0, 1, 2].map((k) => cv((s) => s.b[k])), th = cv((s) => s.t);
    for (let i = 0; i <= steps; i++) { const u = i / steps, a = A.map((f) => f(u)), b = B.map((f) => f(u)), t = th(u);
      for (let j = 0; j < K; j++) { const w = j / K * 2 * Math.PI, c = 0.5 - 0.5 * Math.cos(w), h = Math.sin(w) * t * (c < 0.35 ? 1 : 1 - 0.45 * (c - 0.35) / 0.65);
        P.push([0, 1, 2].map((k) => lerp(a[k], b[k], c) + N[k] * h)); } }
    const id = (i, j) => i * K + (j % K);
    for (let i = 0; i < steps; i++) for (let j = 0; j < K; j++) { T.push([id(i, j), id(i + 1, j), id(i + 1, j + 1)]); T.push([id(i, j), id(i + 1, j + 1), id(i, j + 1)]); }
    for (const i of [0, steps]) { const c = P.length, m = [0, 0, 0]; for (let j = 0; j < K; j++) for (let k = 0; k < 3; k++) m[k] += P[id(i, j)][k] / K; P.push(m);
      for (let j = 0; j < K; j++) T.push(i ? [c, id(i, j), id(i, j + 1)] : [c, id(i, j + 1), id(i, j)]); }
    return orient(Object.assign({ name, P, T, thin: true }, extra || {}));
  }
  // outward facing whichever way the sections were written
  function orient(p) {
    let vol = 0; for (const [a, b, c] of p.T) { const A = p.P[a], B = p.P[b], C = p.P[c];
      vol += A[0] * (B[1] * C[2] - B[2] * C[1]) + A[1] * (B[2] * C[0] - B[0] * C[2]) + A[2] * (B[0] * C[1] - B[1] * C[0]); }
    if (vol < 0) p.T = p.T.map(([a, b, c]) => [a, c, b]);
    return p;
  }
  const mirrorX = (secs) => secs.map((s) => ({ a: [-s.a[0], s.a[1], s.a[2]], b: [-s.b[0], s.b[1], s.b[2]], t: s.t }));

  /* ---- the rig: skeleton + shells + clips + paint --------------------------------------------------- */
  function makeRig(spec) {
    const bones = spec.bones, bi = {}; bones.forEach((b, i) => { bi[b.name] = i; });
    // spine joints from tail to nose: a point's weights fade across each joint
    const spine = spec.spine.map((n) => bones[bi[n]]).map((b) => ({ i: bi[b.name], y0: b.span[0], y1: b.span[1], f: b.fade || 0.1 }));
    const spineW = (y) => { const w = []; let sum = 0;
      for (const s of spine) { const lo = s.y0 === -Infinity ? 1 : smooth(s.y0 - s.f, s.y0 + s.f, y), hi = s.y1 === Infinity ? 1 : 1 - smooth(s.y1 - s.f, s.y1 + s.f, y);
        const v = lo * hi; if (v > 1e-4) { w.push([s.i, v]); sum += v; } }
      return w.map(([i, v]) => [i, v / sum]); };
    const shells = spec.shells(), P = [], W = [], T = [], part = [];
    shells.forEach((sh, k) => { const base = P.length;
      sh.P.forEach((p) => { P.push(p); W.push(sh.weights ? sh.weights(p, bi, spineW) : sh.bone ? [[bi[sh.bone], 1]] : spineW(p[1])); });
      sh.T.forEach((t) => { T.push([t[0] + base, t[1] + base, t[2] + base]); part.push(k); }); });
    const vpart = []; shells.forEach((sh, k) => sh.P.forEach(() => vpart.push(k)));

    const ANIMS = spec.anims;
    function poseOf(o) { if (o && o.pose) return o.pose; const a = ANIMS[(o && o.anim)] ? o.anim : Object.keys(ANIMS)[0], fr = ANIMS[a].frames; return fr[mod((o && o.frame) || 0, fr.length)]; }
    function skeleton(pose) {
      const M = [];
      bones.forEach((b, i) => { const k = pose[b.name] || {}, r = mul(mul(RZ(k.yaw || 0), RX(k.pitch || 0)), RY(k.roll || 0));
        if (b.parent == null) { const t = pose.at || [0, 0, 0]; M[i] = { R: r, p: [b.at[0] + t[0], b.at[1] + t[1], b.at[2] + t[2]] }; }
        else { const q = M[bi[b.parent]], pb = bones[bi[b.parent]], d = app(q.R, [b.at[0] - pb.at[0], b.at[1] - pb.at[1], b.at[2] - pb.at[2]]); M[i] = { R: mul(q.R, r), p: [q.p[0] + d[0], q.p[1] + d[1], q.p[2] + d[2]] }; } });
      return M;
    }
    const skinPoint = (M, p, w, pose) => { const o = [0, 0, 0];
      for (const [i, v] of w) { const b = bones[i].at, q = app(M[i].R, [p[0] - b[0], p[1] - b[1], p[2] - b[2]]); o[0] += v * (q[0] + M[i].p[0]); o[1] += v * (q[1] + M[i].p[1]); o[2] += v * (q[2] + M[i].p[2]); }
      if (pose.ground != null && o[2] < pose.ground) o[2] = pose.ground + (o[2] - pose.ground) * 0.02;      // a belly flattens on the rock
      return o; };
    function posed(pose) {
      const M = skeleton(pose), V = P.map((p, i) => skinPoint(M, p, W[i], pose)), N = V.map(() => [0, 0, 0]);
      for (const [a, b, c] of T) { const A = V[a], B = V[b], C = V[c], u = [B[0] - A[0], B[1] - A[1], B[2] - A[2]], v = [C[0] - A[0], C[1] - A[1], C[2] - A[2]];
        const n = [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]];
        for (const q of [a, b, c]) for (let k = 0; k < 3; k++) N[q][k] += n[k]; }
      return { M, V, N: N.map(unit) };
    }
    const cam = (dir) => { const th = -dir * Math.PI / 4; return { c: Math.cos(th), s: Math.sin(th) }; };
    // metres on the picture (x right, y up) and depth away from the eye
    const view = (p, B) => { const xr = p[0] * B.c - p[1] * B.s, yr = p[0] * B.s + p[1] * B.c; return [xr, yr * SE + p[2] * CE, yr * CE - p[2] * SE]; };

    /* paint one picture. opts: anim, frame, look ('above' | 'under' | 'deep'), coat, light, cell {w,h,px,py}, px (scale), cut (drop below z) */
    function render(dir, opts) {
      opts = opts || {}; const pose = poseOf(opts), B = cam(mod(dir, 8)), px = opts.px || S, side = !!opts.side;
      const { M, V, N } = posed(pose), L = opts.light === 'top' ? LN_TOP : LN;
      const pr = side ? (p) => [-p[1], p[2], p[0]] : (p) => view(p, B);                                    // side: the plate, nose left, seen level from its left
      const Q = V.map(pr), NV = N.map((n) => side ? [-n[1], n[2], -n[0]] : (() => { const v = view(n, B); return [v[0], v[1], -v[2]]; })());
      let cell = opts.cell;
      if (!cell) { let x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9; for (const q of Q) { x0 = Math.min(x0, q[0]); x1 = Math.max(x1, q[0]); y0 = Math.min(y0, -q[1]); y1 = Math.max(y1, -q[1]); }
        const l = Math.floor(x0 * px) - 3, t = Math.floor(y0 * px) - 3; cell = { px: -l, py: -t, w: Math.ceil(x1 * px) + 3 - l, h: Math.ceil(y1 * px) + 3 - t }; }
      const w = cell.w, h = cell.h, sw = w * SS, sh = h * SS, zb = new Float32Array(sw * sh).fill(Infinity), key = new Int16Array(sw * sh).fill(-1), hz = new Float32Array(sw * sh), pt = new Uint8Array(sw * sh);
      const pal = [], palI = {}, tone = (m, i) => { const k = m + '/' + i; if (palI[k] == null) { palI[k] = pal.length; pal.push({ m, i, thin: false }); } return palI[k]; };
      const coat = opts.coat || spec.coat, MATS = spec.coats[coat], g = px * SS;
      const HV = unit([L[0], L[1], 0.08]);
      const wt = new Int32Array(sw * sh).fill(-1), wu = new Float32Array(sw * sh), wv = new Float32Array(sw * sh), sx = new Float64Array(V.length), sy = new Float64Array(V.length);
      for (let i = 0; i < V.length; i++) { sx[i] = Q[i][0] * g + cell.px * SS; sy[i] = cell.py * SS - Q[i][1] * g; }
      for (let ti = 0; ti < T.length; ti++) {                                                            // who is in front, sample by sample
        const [a, b, c] = T[ti], ax = sx[a], ay = sy[a], bx = sx[b], by = sy[b], cx = sx[c], cy = sy[c];
        const area = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay); if (area >= -1e-9) continue;          // turned away, or edge on
        const X0 = Math.max(0, Math.ceil(Math.min(ax, bx, cx) - 0.5)), X1 = Math.min(sw - 1, Math.floor(Math.max(ax, bx, cx) - 0.5));
        const Y0 = Math.max(0, Math.ceil(Math.min(ay, by, cy) - 0.5)), Y1 = Math.min(sh - 1, Math.floor(Math.max(ay, by, cy) - 0.5));
        const da = Q[a][2], db = Q[b][2], dc = Q[c][2], za = V[a][2], zc = V[c][2], zbb = V[b][2];
        for (let y = Y0; y <= Y1; y++) for (let x = X0; x <= X1; x++) {
          const X = x + 0.5, Y = y + 0.5, u = ((bx - X) * (cy - Y) - (cx - X) * (by - Y)) / area, v = ((cx - X) * (ay - Y) - (ax - X) * (cy - Y)) / area, t = 1 - u - v;
          if (u < -1e-6 || v < -1e-6 || t < -1e-6) continue;
          const d = u * da + v * db + t * dc, i = y * sw + x; if (d >= zb[i]) continue;
          const z = u * za + v * zbb + t * zc; if (opts.cut != null && z < opts.cut) continue;
          zb[i] = d; hz[i] = z; wt[i] = ti; wu[i] = u; wv[i] = v;
        }
      }
      const r = [0, 0, 0];
      for (let i = 0; i < sw * sh; i++) { const ti = wt[i]; if (ti < 0) continue;                         // then colour what is seen, once
        const [a, b, c] = T[ti], u = wu[i], v = wv[i], t = 1 - u - v, pk = part[ti], A = NV[a], B2 = NV[b], C2 = NV[c]; pt[i] = pk + 1;
        for (let k = 0; k < 3; k++) r[k] = u * P[a][k] + v * P[b][k] + t * P[c][k];
        let nx = u * A[0] + v * B2[0] + t * C2[0], ny = u * A[1] + v * B2[1] + t * C2[1], nz = u * A[2] + v * B2[2] + t * C2[2]; const nm = Math.sqrt(nx * nx + ny * ny + nz * nz) || 1; nx /= nm; ny /= nm; nz /= nm;
        const mat = spec.paint(shells[pk].name, r, coat), m = MATS[mat] || MATS[spec.fallback], th = m.steps || spec.steps, sd = nx * L[0] + ny * L[1] + nz * L[2];
        let q = 0; while (q < th.length && sd > th[q]) q++;
        if (m.sheen) { const sp = nx * HV[0] + ny * HV[1] + nz * HV[2]; for (let s = 0; s < (opts.light === 'top' ? 1 : m.sheen.length); s++) if (sp > m.sheen[s]) q = th.length + 1 + s; }
        key[i] = tone(mat, q); }
      /* 4 x 4 samples to one pixel: solid when half covered (a thin fin when a quarter is) */
      const out = new Int16Array(w * h).fill(-1), Z = new Float32Array(w * h), dep = new Float32Array(w * h).fill(Infinity), pid = new Uint8Array(w * h), kn = new Int16Array(4096), ks = new Int16Array(16);
      for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { let n = 0, thin = 0, nk = 0, best = -1;
        for (let j = 0; j < SS; j++) for (let i = 0, q = (y * SS + j) * sw + x * SS; i < SS; i++, q++) { const k = key[q]; if (k < 0) continue; n++; if (shells[pt[q] - 1].thin) thin++; if (!kn[k]++) ks[nk++] = k; }
        for (let i = 0; i < nk; i++) if (best < 0 || kn[ks[i]] > kn[best]) best = ks[i];
        for (let i = 0; i < nk; i++) if (ks[i] !== best) kn[ks[i]] = 0;
        const c = best < 0 ? 0 : kn[best]; if (best >= 0) kn[best] = 0;
        if (n < 8 && !(thin >= 4)) continue;
        let zs = 0, ds = 0, first = -1; for (let j = 0; j < SS; j++) for (let i = 0, q = (y * SS + j) * sw + x * SS; i < SS; i++, q++) if (key[q] === best) { zs += hz[q]; ds += zb[q]; if (first < 0) first = q; }
        const p = y * w + x; out[p] = best; Z[p] = zs / c; dep[p] = ds / c; pid[p] = pt[first]; }
      /* a near part over a far one: the far side drops one step, on its right and below only */
      const edge = opts.edge != null ? opts.edge : (spec.edge || 0.12), src = out.slice();
      for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const p = y * w + x; if (src[p] < 0) continue;
        for (const [dx, dy] of [[-1, 0], [0, -1]]) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0) continue; const q = Y * w + X; if (src[q] < 0 || pid[q] === pid[p]) continue;
          if (dep[p] - dep[q] > edge) { const k = pal[src[p]]; if (k.i > 0) out[p] = tone(k.m, k.i - 1); } } }
      const hexOf = (k) => { const m = MATS[k.m] || MATS[spec.fallback]; return m.ramp[Math.min(k.i, m.ramp.length - 1)]; }, same = {}, one = (i) => { const c = hexOf(pal[i]); return same[c] == null ? (same[c] = i) : same[c]; };
      for (let p = 0; p < w * h; p++) if (out[p] >= 0) out[p] = one(out[p]);                             // two materials may share a colour
      const keep = new Uint8Array(w * h);
      tidy(out, w, h, keep);
      /* the drawn marks: an eye, set on the skin, seen only from its own side */
      const listed = [];
      if (opts.marks !== false && opts.look !== 'deep') for (const mk of spec.marks || []) { if (mk.when && !mk.when(pose)) continue;
        const mw = mk.bone ? [[bi[mk.bone], 1]] : spineW(mk.at[1]), p = pr(skinPoint(M, mk.at, mw, pose)), n0 = pr(app(M[mw[0][0]].R, unit(mk.n))), sees = -n0[2];
        if (sees < (mk.min || 0.25)) continue;
        const mx = Math.floor(p[0] * px + cell.px), my = Math.floor(cell.py - p[1] * px), sz = opts.px && opts.px > 64 && mk.big ? mk.big : mk.size || [1, 1];
        for (let j = 0; j < sz[1]; j++) for (let i = 0; i < sz[0]; i++) { const X = mx + i, Y = my + j, q = Y * w + X; if (X < 0 || Y < 0 || X >= w || Y >= h || out[q] < 0 || p[2] - 0.05 > dep[q]) continue; out[q] = one(tone(mk.mat, mk.tone || 0)); keep[q] = 1; listed.push([X, Y]); } }
      if (listed.length) tidy(out, w, h, keep);
      /* colours */
      const wr = hex2rgb(WATER), dr = hex2rgb(DEEP), still = pose.water || 0;
      const lut = pal.map((k) => { const m = MATS[k.m] || MATS[spec.fallback]; return hex2rgb(m.ramp[Math.min(k.i, m.ramp.length - 1)]); });
      const paintLook = (look) => { const rgba = new Uint8ClampedArray(w * h * 4);
        if (look === 'under') { // the depth steps are drawn as patches too: a mixed pixel of its own would be a dot
          const st = new Int16Array(w * h).fill(-1); for (let p = 0; p < w * h; p++) if (out[p] >= 0) st[p] = Math.round((Math.min(UNDER.max, UNDER.base + Math.max(0, still - Z[p]) * UNDER.perMetre) - UNDER.base) / UNDER.step);
          tidy(st, w, h, null); const pair = new Int16Array(w * h).fill(-1), cols = [];
          const ix = {}; for (let p = 0; p < w * h; p++) if (out[p] >= 0) { const mix = Math.min(UNDER.max, UNDER.base + st[p] * UNDER.step), c = lut[out[p]].map((v, k) => Math.round(v * (1 - mix) + wr[k] * mix)), s = c.join(); if (ix[s] == null) { ix[s] = cols.length; cols.push(c); } pair[p] = ix[s]; }
          tidy(pair, w, h, null); for (let p = 0; p < w * h; p++) if (pair[p] >= 0) { const c = cols[pair[p]]; rgba[p * 4] = c[0]; rgba[p * 4 + 1] = c[1]; rgba[p * 4 + 2] = c[2]; rgba[p * 4 + 3] = 255; }
        } else for (let p = 0; p < w * h; p++) if (out[p] >= 0) { const c = look === 'deep' ? dr : lut[out[p]]; rgba[p * 4] = c[0]; rgba[p * 4 + 1] = c[1]; rgba[p * 4 + 2] = c[2]; rgba[p * 4 + 3] = look === 'deep' ? DEEP_A : 255; }
        return rgba; };
      const rgba = paintLook(opts.look || 'above');
      return { w, h, px: cell.px, py: cell.py, rgba, z: Z, solid: out, listed, paintLook };
    }
    /* screen offset (pixels from the pivot, x right, y down) and height of a named point */
    function anchor(dir, opts, name) { const pose = poseOf(opts), a = spec.anchors[name], M = skeleton(pose), p = skinPoint(M, a.at, a.bone ? [[bi[a.bone], 1]] : spineW(a.at[1]), pose), v = view(p, cam(mod(dir, 8)));
      return { dx: Math.round(v[0] * S), dy: Math.round(-v[1] * S), z: +p[2].toFixed(3), local: p.map((q) => +q.toFixed(3)) }; }
    const r4 = (v) => +v.toFixed(4);
    function bodyMesh() { return { label: spec.label, units: 'metres', axes: '+x right, +y nose, +z up', bones: bones.map((b) => ({ name: b.name, parent: b.parent || null, at: b.at })), parts: shells.map((s) => s.name),
      points: P.map((p) => p.map(r4)), weights: W.map((l) => l.map(([i, v]) => [i, r4(v)])), pointPart: vpart, faces: T, facePart: part, material: P.map((p, i) => spec.paint(shells[vpart[i]].name, p, spec.coat)) }; }
    function clips() { const o = {}; for (const a in ANIMS) { const A = ANIMS[a]; o[a] = { ms: A.ms, loop: !!A.loop, frames: A.frames.map((f) => { const q = { at: (f.at || [0, 0, 0]).map(r4) }; for (const b of bones) if (f[b.name]) q[b.name] = { pitch: r4(f[b.name].pitch || 0), yaw: r4(f[b.name].yaw || 0), roll: r4(f[b.name].roll || 0) }; return q; }) }; } return o; }
    function measure() { let lo = 1e9, hi = -1e9; for (const p of P) { lo = Math.min(lo, p[1]); hi = Math.max(hi, p[1]); } return { length: hi - lo, nose: hi, tail: lo }; }
    return { label: spec.label, id: spec.id, BODY: spec.body, ANIMS, COATS: Object.keys(spec.coats), ANCHORS: Object.keys(spec.anchors), S, ELEV, render, anchor, bodyMesh, clips, measure, spec };
  }

  /* fold small patches into the neighbour they touch most, then break the two shapes the ruling forbids: a pixel unlike
     all eight neighbours, and a 2 x 2 chequer. Works on indices (-1 = clear). keep = drawn marks, never touched. */
  function tidy(a, w, h, keep) {
    const N4 = [1, -1, w, -w], at = (p, d) => { const x = p % w; if (d === 1 && x === w - 1 || d === -1 && x === 0) return -1; const q = p + d; return q < 0 || q >= w * h ? -1 : q; };
    for (let pass = 0; pass < 8; pass++) { let changed = 0; const seen = new Uint8Array(w * h);
      // a crumb of the shape itself, cut off from the rest: gone
      for (let i = 0; i < w * h; i++) { if (a[i] < 0 || seen[i] || keep && keep[i]) continue; const l = [i]; seen[i] = 1;
        for (let k = 0; k < l.length; k++) for (const d of N4) { const q = at(l[k], d); if (q >= 0 && !seen[q] && a[q] === a[i] && !(keep && keep[q])) { seen[q] = 1; l.push(q); } }
        if (l.length >= MIN_PATCH) continue;
        const cnt = {}; for (const p of l) for (const d of N4) { const q = at(p, d); if (q >= 0 && a[q] >= 0 && a[q] !== a[i] && !(keep && keep[q])) cnt[a[q]] = (cnt[a[q]] || 0) + 1; }
        let b = null; for (const k in cnt) if (b == null || cnt[k] > cnt[b]) b = k;
        if (b == null) { if (l.length < 3) { for (const p of l) a[p] = -1; changed++; } continue; }
        for (const p of l) a[p] = +b; changed++; }
      for (let y = 0; y < h - 1; y++) for (let x = 0; x < w - 1; x++) { const p = y * w + x, q = p + 1, r = p + w, s = r + 1; if (a[p] < 0 || a[q] < 0 || a[r] < 0 || a[s] < 0) continue;
        if (a[p] === a[s] && a[q] === a[r] && a[p] !== a[q]) { const t = keep && keep[r] ? q : r; if (!(keep && keep[t])) { a[t] = a[p]; changed++; } } }
      if (!changed) break; }
    return a;
  }

  /* one body passing through one arch: every joint takes the slope of the path where it is, so the nose, the back
     and the tail rise at the same place one after another. h(X) = height of the path, X = metres along the line. */
  function along(bones, spine, h, X, extra) {
    const pose = Object.assign({}, extra || {}), rootB = bones.find((b) => b.parent == null), slope = {};
    for (const n of spine) { const b = bones.find((q) => q.name === n), lo = b.span[0] === -Infinity ? b.end : b.span[0], hi = b.span[1] === Infinity ? b.end : b.span[1];
      slope[n] = Math.atan2(h(X + hi) - h(X + lo), hi - lo); }
    for (const n of spine) { const b = bones.find((q) => q.name === n), par = b.parent, base = par == null ? 0 : slope[par]; pose[n] = Object.assign({}, pose[n], { pitch: slope[n] - base + ((pose[n] && pose[n].pitch) || 0) }); }
    pose.at = [0, 0, h(X + rootB.at[1])]; return pose;
  }

  root.MammalCore = { S, ELEV, SE, CE, DEG, WATER, DEEP, DEEP_A, UNDER, curve, loft, fin, mirrorX, makeRig, along, smooth, clamp, lerp, hex2rgb, tidy, mod };
  if (typeof module !== 'undefined' && module.exports) module.exports = root.MammalCore;
})(typeof globalThis !== 'undefined' ? globalThis : this);

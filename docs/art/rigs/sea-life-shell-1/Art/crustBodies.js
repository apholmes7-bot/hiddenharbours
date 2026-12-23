/* CRUSTACEAN BODIES: one low-poly body each for the American lobster, the rock crab and the green crab.
   Every picture of an animal (water, deck, hand, lay) and the mesh held in the hand come from the faces built here.
   Metres; +y is forward, +x is the animal's own right, z up, the ground at 0.  The CRUSHER claw is on the right, the
   cutter on the left, so no heading is the mirror of another.

   build(kind, pose, frame) -> { F, legs, feelers, eyes, grip }
     F        faces { v:[p,p,p,p], mat, part, off, db } wound so the normal points outward; a triangle repeats its last point
     legs     [{ side, slot, a, k, f }]  root, knee and foot of each walking leg (drawn as one-pixel lines at world size)
     feelers  [[p, p, ...], ...]
     eyes     [p, p]
   The world pictures leave the leg and feeler faces out and draw the lines; the held mesh keeps the faces.

   Parts: shell, tail, fan, arm, claw, leg, feeler.  Exposes globalThis.CrustBodies. */
(function (root) {
  'use strict';
  const DEG = Math.PI / 180;
  // ---- small transforms ---------------------------------------------------------------------------------------------
  const rotX = (a) => { const c = Math.cos(a), s = Math.sin(a); return (p) => [p[0], p[1] * c - p[2] * s, p[1] * s + p[2] * c]; };
  const rotY = (a) => { const c = Math.cos(a), s = Math.sin(a); return (p) => [p[0] * c + p[2] * s, p[1], -p[0] * s + p[2] * c]; };
  const rotZ = (a) => { const c = Math.cos(a), s = Math.sin(a); return (p) => [p[0] * c - p[1] * s, p[0] * s + p[1] * c, p[2]]; };
  const mv = (x, y, z) => (p) => [p[0] + x, p[1] + y, p[2] + z];
  const chain = (...f) => (p) => f.reduce((q, g) => g(q), p);
  const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
  const add = (a, b, k) => [a[0] + b[0] * (k == null ? 1 : k), a[1] + b[1] * (k == null ? 1 : k), a[2] + b[2] * (k == null ? 1 : k)];
  const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  const unit = (a) => { const m = Math.hypot(a[0], a[1], a[2]) || 1; return [a[0] / m, a[1] / m, a[2] / m]; };
  const lerp = (a, b, t) => [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t];
  function normal(v) {                                     // Newell: right for a quad whose last point repeats
    let x = 0, y = 0, z = 0;
    for (let i = 0; i < v.length; i++) { const a = v[i], b = v[(i + 1) % v.length];
      x += (a[1] - b[1]) * (a[2] + b[2]); y += (a[2] - b[2]) * (a[0] + b[0]); z += (a[0] - b[0]) * (a[1] + b[1]); }
    return unit([x, y, z]);
  }
  const centre = (v) => { const c = [0, 0, 0]; for (const p of v) { c[0] += p[0]; c[1] += p[1]; c[2] += p[2]; } return c.map((k) => k / v.length); };
  function face(F, v, ref, mat, part, off, db) {           // wound away from ref
    if (v.length === 3) v = [v[0], v[1], v[2], v[2]];
    const n = normal(v), c = centre(v); if (!(Math.hypot(...n) > 0.5)) return;            // three points in a line: no face
    if (dot(n, sub(c, ref)) < 0) v = v[2] === v[3] ? [v[0], v[2], v[1], v[1]] : [v[0], v[3], v[2], v[1]];
    F.push({ v, mat, part, off: off || 0, db: db || 0 });
  }
  // a tube through stations [{ c:[x,y,z], rx, rz }] with an n-sided ring across each; caps: a fan of quads
  function tube(F, st, n, mat, part, o) {
    o = o || {}; const xf = o.xf || ((p) => p), ph = o.phase || 0, offOf = o.off || (() => 0);
    const rings = st.map((s, i) => {
      const a = st[Math.max(0, i - 1)].c, b = st[Math.min(st.length - 1, i + 1)].c, d = unit(sub(b, a));
      let side = cross(d, [0, 0, 1]); side = Math.hypot(...side) < 0.2 ? [1, 0, 0] : unit(side); const up = cross(side, d), out = [];
      for (let k = 0; k < n; k++) { const t = (k + ph) / n * 2 * Math.PI; out.push(xf(add(add(s.c, side, Math.cos(t) * s.rx), up, Math.sin(t) * s.rz))); }
      return out;
    });
    const mids = st.map((s) => xf(s.c));
    for (let i = 0; i + 1 < rings.length; i++) for (let k = 0; k < n; k++) { const k2 = (k + 1) % n, r = lerp(mids[i], mids[i + 1], 0.5);
      face(F, [rings[i][k], rings[i][k2], rings[i + 1][k2], rings[i + 1][k]], r, mat, part, offOf(i, (k + 0.5 + ph) / n), o.db); }
    const cap = (ring, inner, i) => { if (n === 3) return face(F, ring.slice(), inner, mat, part, offOf(i, 0.25), o.db);
      for (let k = 1; k + 1 < n; k += 2) face(F, k + 2 < n ? [ring[0], ring[k], ring[k + 1], ring[k + 2]] : [ring[0], ring[k], ring[k + 1]], inner, mat, part, offOf(i, 0.25), o.db); };
    if (o.cap0) cap(rings[0], mids[1], 0);
    if (o.cap1) cap(rings[rings.length - 1], mids[mids.length - 2], rings.length - 2);
  }
  const plate = (F, q, up, mat, part, off) => {            // a thin plate: a top and an under face
    const t = up || 0.002, top = q.map((p) => [p[0], p[1], p[2] + t]), c = centre(q);
    face(F, top, [c[0], c[1], c[2] - 1], mat, part, off); face(F, q, [c[0], c[1], c[2] + 1], mat, part, (off || 0) - 1);
  };

  // ---- the numbers, in one place ------------------------------------------------------------------------------------
  const SPEC = {
    lobster: { walk: { speed: 0.07, frames: 4, ms: 140, duty: 0.75 } },
    crab: { walk: { speed: 0.05, frames: 4, ms: 140, duty: 0.75 }, sidle: { speed: 0.16, frames: 4, ms: 120, duty: 0.75 } },
    greencrab: { walk: { speed: 0.05, frames: 4, ms: 140, duty: 0.75 }, sidle: { speed: 0.16, frames: 4, ms: 120, duty: 0.75 } },
  };
  // the ground a planted foot covers in one stance: speed x cycle x the share of the cycle that it stands
  const stance = (kind, gait) => { const g = SPEC[kind][gait]; return g.speed * g.frames * g.ms / 1000 * g.duty; };
  // where a foot is in its stride, -0.5 (behind) to 0.5 (ahead): it slides back while planted, then swings forward
  const stride = (phase) => { const t = ((phase % 1) + 1) % 1; return t < 0.75 ? 0.5 - t / 0.75 : (t - 0.75) / 0.25 - 0.5; };

  // ---- one claw: arm, palm, fixed finger, thumb.  Drawn along its own +y from the elbow, the thumb on the inner edge --
  function claw(F, sd, spec, elbow, yaw, pitch, gape, xf, n) {
    const { len, w, h, crusher } = spec, L = chain(rotX(pitch), rotZ(-sd * yaw), mv(...elbow), xf);
    const palm = len * 0.60;
    tube(F, [{ c: [0, 0, 0], rx: w * 0.42, rz: h * 0.55 }, { c: [0, palm * 0.45, 0], rx: w, rz: h }, { c: [0, palm, 0], rx: w * 0.86, rz: h * 0.82 }],
      n, 'CLAW', 'claw', { xf: L, off: (i, t) => (t > 0.5 ? -1 : 0) });
    // the fixed finger, on the outer edge, and the thumb, on the inner edge, opened by gape
    const F0 = [{ c: [sd * w * 0.38, palm * 0.92, 0], rx: w * 0.46, rz: h * 0.62 }, { c: [sd * w * 0.30, len, 0], rx: w * (crusher ? 0.20 : 0.14), rz: h * 0.25 }];
    tube(F, F0, 4, 'CLAW', 'claw', { xf: L, cap1: true, phase: 0.5, off: () => 1 });
    const T = chain(rotZ(sd * gape), mv(-sd * w * 0.48, palm * 0.86, 0), L);
    tube(F, [{ c: [0, 0, 0], rx: w * 0.36, rz: h * 0.52 }, { c: [sd * w * 0.12, len * 0.36, 0], rx: w * (crusher ? 0.17 : 0.12), rz: h * 0.22 }], 4, 'CLAW', 'claw',
      { xf: T, cap1: true, phase: 0.5, off: () => 0 });
    return L([0, len, 0]);
  }
  const legFaces = (F, L, r, xf) => { tube(F, [{ c: L.a, rx: r, rz: r }, { c: L.k, rx: r * 0.9, rz: r * 0.9 }, { c: L.f, rx: r * 0.35, rz: r * 0.35 }], 3, 'LEG', 'leg', { xf, off: (i) => -i }); };

  // ---- the American lobster -----------------------------------------------------------------------------------------
  const CR = { len: 0.128, w: 0.030, h: 0.019, crusher: true }, CU = { len: 0.130, w: 0.0215, h: 0.015, crusher: false };
  function lobster(pose, f) {
    const F = [], legs = [], feelers = [], P = pose, flip = P === 'flip', held = P === 'held', rest = P === 'rest', lay = P === 'lay', feed = P === 'feed';
    const curl = flip ? [0.35, 1.25, 0.80, 0.20][f] : held ? 0.55 : rest ? 0.12 : 0;
    const pitch = flip ? [0.05, 0.30, 0.20, 0][f] : P === 'rear' ? 0.42 : P === 'defend' ? 0.22 : 0;
    const lift = flip ? [0.02, 0.06, 0.10, 0.04][f] : 0;
    const swing = P === 'walk' ? [0.05, 0, -0.05, 0][f] : 0, tuck = rest || lay || held;
    const B = chain(mv(0, 0.03, 0), rotX(pitch), mv(0, -0.03, lift));
    // the back shell, 110 mm: the beak, the hump, the rear edge
    tube(F, [{ c: [0, 0.098, 0.036], rx: 0.006, rz: 0.006 }, { c: [0, 0.070, 0.034], rx: 0.024, rz: 0.022 }, { c: [0, 0.030, 0.033], rx: 0.033, rz: 0.029 },
      { c: [0, -0.012, 0.031], rx: 0.029, rz: 0.025 }], 6, 'SHELL', 'shell', { xf: B, cap0: true, cap1: true, off: (i, t) => (t > 0.5 ? -2 : 0) });
    // the tail: five joints and the fan, turned under by curl
    let o = [0, -0.010, 0.030], a = 0; const seg = [0.025, 0.024, 0.023, 0.022, 0.021], rr = [0.0285, 0.0275, 0.026, 0.024, 0.0215, 0.019], hh = [0.023, 0.021, 0.019, 0.017, 0.015, 0.013];
    let lf = null; const st = [{ c: o, rx: rr[0], rz: hh[0] }]; let yaw = 0;
    for (let k = 0; k < 5; k++) { a += curl / 5; yaw += swing / 5; const d = [Math.sin(yaw), -Math.cos(a) * Math.cos(yaw), -Math.sin(a)];
      o = add(o, d, seg[k]); if (!flip && !held && o[2] < 0.014) o[2] = 0.014; st.push({ c: o, rx: rr[k + 1], rz: hh[k + 1] }); lf = d; }
    tube(F, st, 6, 'SHELL', 'tail', { xf: B, off: (i, t) => (t > 0.5 ? -2 : i % 2 ? -1 : 0) });
    const D = unit(lf), S = unit(cross(D, [0, 0, 1])), U = cross(S, D), at = (s, l, u) => B(add(add(add(o, S, s), D, l), U, u || 0));
    const spread = flip ? 1.25 : tuck ? 0.92 : 1.0;
    plate(F, [at(-0.012, -0.004), at(0.012, -0.004), at(0.013, 0.046), at(-0.013, 0.046)], 0.003, 'SHELL', 'fan', 0);
    for (const s of [-1, 1]) plate(F, [at(s * 0.010, 0), at(s * 0.024 * spread, 0.004), at(s * 0.046 * spread, 0.036), at(s * 0.016, 0.044)], 0.002, 'SHELL', 'fan', -1);
    // the claws, held forward, clear of each other and of the shell
    const step = P === 'walk' ? [0, 0.004, 0, -0.004][f] : 0;
    for (const s of [-1, 1]) {
      const C = s > 0 ? CR : CU; let e = [s * 0.062, 0.098 + s * step, 0.030], yw = 0.10, pt = -0.05, gp = 0.16;
      if (P === 'rear') { e = [s * 0.066, 0.092, 0.050]; yw = 0.22; pt = 0.55; gp = 0.30; }
      else if (P === 'defend') { e = [s * 0.078, 0.084, 0.050]; yw = 0.62; pt = 0.42; gp = 0.72; }
      else if (rest) { e = [s * 0.056, 0.094, 0.018]; yw = -0.10; pt = -0.02; gp = 0.10; }
      else if (lay) { e = [s * 0.060, 0.088, 0.018]; yw = -0.26; pt = 0; gp = 0.05; }
      else if (held) { e = [s * 0.060, 0.080, 0.004]; yw = 0.30; pt = f ? -1.25 : -1.05; gp = 0.20; }
      else if (flip) { e = [s * 0.050, 0.104, 0.034]; yw = -0.12; pt = 0.02; gp = 0.05; }
      else if (feed && s < 0) { const k = [0, 0.55, 1, 0.55][f]; e = [s * (0.062 - 0.004 * k), 0.098 - 0.006 * k, 0.026 + 0.012 * k]; yw = 0.10 - 1.35 * k; pt = -0.05 + 0.16 * k; gp = k === 1 ? 0.10 : 0.35; }
      tube(F, [{ c: B([s * 0.022, 0.066, 0.026]), rx: 0.009, rz: 0.009 }, { c: B(e), rx: 0.0115, rz: 0.0105 }], 4, 'CLAW', 'arm', { off: () => -1, phase: 0.5 });
      claw(F, s, C, e, yw, pt, gp, B, 6);
    }
    // eight walking legs: four slots a side
    const amp = P === 'walk' ? stance('lobster', 'walk') : 0;
    for (const s of [-1, 1]) for (let i = 0; i < 4; i++) {
      const y = 0.062 - i * 0.028, ph = (f + i + (s > 0 ? 0 : 2)) / 4, sw = P === 'walk' ? stride(ph) : 0, up = P === 'walk' && ((ph % 1) + 1) % 1 > 0.74;
      const r = tuck ? 0.046 : flip ? 0.050 : 0.070;
      const L = { side: s, slot: i, up, a: [s * 0.022, y, 0.020], k: [s * r * 0.80, y + sw * amp * 0.5 + (held ? -0.004 : 0), held ? 0.006 : 0.030],
        f: [s * r, y + sw * amp - (tuck ? 0.006 : 0), flip || held ? -0.014 : up ? 0.010 : 0] };
      legs.push(L); legFaces(F, L, 0.0042, B); L.a = B(L.a); L.k = B(L.k); L.f = B(L.f);
      if (!flip && !held) L.f[2] = Math.max(0, L.f[2]);
    }
    // two long feelers, out to the front and the side, never over the shell
    for (const s of [-1, 1]) {
      const w = rest ? (f ? 0.045 : -0.010) * s : P === 'walk' ? [0, 0.012, 0, -0.012][f] : 0;
      let q = [[s * 0.010, 0.094, 0.044], [s * 0.052, 0.118, 0.062], [s * 0.118, 0.112 + w, 0.052], [s * 0.176, 0.080 + w * 1.6, 0.036]];
      if (held) q = [[s * 0.010, 0.092, 0.040], [s * 0.050, 0.122, 0.044], [s * 0.086, 0.150, 0.030]];
      if (flip) q = [[s * 0.010, 0.094, 0.044], [s * 0.030, 0.150, 0.050], [s * 0.034, 0.215, 0.044]];
      if (lay) q = [[s * 0.010, 0.094, 0.044], [s * 0.056, 0.106, 0.040], [s * 0.110, 0.088, 0.020]];
      q = q.map(B); feelers.push(q);
      tube(F, [q[0], q[Math.max(1, q.length - 2)], q[q.length - 1]].map((c, i) => ({ c, rx: 0.0028 - i * 0.0009, rz: 0.0028 - i * 0.0009 })), 3, 'FEEL', 'feeler', {});
    }
    return { F, legs, feelers, eyes: [B([-0.013, 0.086, 0.054]), B([0.013, 0.086, 0.054])], grip: B([0, 0.026, 0.062]) };
  }

  // ---- the crabs ----------------------------------------------------------------------------------------------------
  // outline: the right half of the shell seen from above, front to back, in half-widths; hw, the half-width in metres
  const CRAB = {
    // a wide smooth oval, wider than it is long by half; short thick claws; stout legs
    crab: { hw: 0.065, out: [[0, 0.62], [0.40, 0.60], [0.78, 0.40], [1.0, 0.06], [0.86, -0.36], [0.44, -0.62], [0, -0.66]], h: 0.038, z: 0.020, leg: 0.147, legR: 0.0058,
      crusher: { len: 0.074, w: 0.0215, h: 0.017, crusher: true }, cutter: { len: 0.068, w: 0.0175, h: 0.014, crusher: false }, elbow: [0.058, 0.040], arm: 0.011, legY: [0.030, -0.030] },
    // five-sided: a straight front, the widest point well forward, then straight sides running in to a narrow back; thin legs
    greencrab: { hw: 0.0335, out: [[0, 0.72], [0.46, 0.68], [1.0, 0.30], [0.74, -0.30], [0.40, -0.78], [0.18, -0.84], [0, -0.84]], h: 0.024, z: 0.014, leg: 0.076, legR: 0.0028,
      crusher: { len: 0.046, w: 0.0115, h: 0.010, crusher: true }, cutter: { len: 0.044, w: 0.0082, h: 0.008, crusher: false }, elbow: [0.031, 0.026], arm: 0.006, legY: [0.012, -0.022] },
  };
  function crabBody(kind, pose, f) {
    const K = CRAB[kind], F = [], legs = [], P = pose, held = P === 'held', lay = P === 'lay', rest = P === 'rest', feed = P === 'feed', burrow = P === 'burrow', sid = P === 'sidle';
    const w = K.hw, sink = burrow ? [0.10, 0.36, 0.66, 0.90][f] * (K.z + K.h * 0.8) : 0;
    const pitch = P === 'rear' ? 0.45 : P === 'defend' ? 0.24 : 0, tuck = rest || lay || held || burrow;
    const B = chain(rotX(pitch), mv(0, 0, (P === 'rear' ? w * 0.18 : 0) - sink - (rest || lay ? K.z * 0.35 : 0)));
    const ring = (k, z, dy) => { const r = K.out.map(([x, y]) => [x * w * k, (y * k + (dy || 0)) * w, z]); return r.concat(r.slice(1, -1).reverse().map((p) => [-p[0], p[1], p[2]])).map(B); };
    const rim = ring(1, K.z + K.h * 0.46), top = ring(0.56, K.z + K.h, 0.02), low = ring(0.70, K.z), N = rim.length, inC = B([0, 0, K.z + K.h * 0.4]);
    for (let i = 0; i < N; i++) { const j = (i + 1) % N; face(F, [rim[i], rim[j], top[j], top[i]], inC, 'SHELL', 'shell', 0); face(F, [rim[i], rim[j], low[j], low[i]], inC, 'SHELL', 'shell', -2); }
    const lid = (r, off) => { for (let i = 1; i <= N / 2 - 1; i++) { const a = r[i], b = r[i + 1], c = r[N - i - 1], d = r[N - i]; face(F, i === N / 2 - 1 ? [a, b, d] : [a, b, c, d], inC, 'SHELL', 'shell', off); }
      face(F, [r[0], r[1], r[N - 1]], inC, 'SHELL', 'shell', off); };
    lid(top, 0); lid(low, -2);
    for (const s of [-1, 1]) {
      const C = s > 0 ? K.crusher : K.cutter, z = K.z + K.h * 0.25; let e = [s * K.elbow[0], K.elbow[1], z], yw = -0.62, pt = -0.04, gp = 0.14;
      if (P === 'rear') { yw = 0.10; pt = 0.75; gp = 0.35; e[2] += w * 0.12; }
      else if (P === 'defend') { yw = 0.72; pt = 0.62; gp = 0.80; e = [s * K.elbow[0] * 1.10, K.elbow[1], z + w * 0.16]; }
      else if (rest || burrow) { yw = -1.05; e[1] -= w * 0.10; gp = 0.06; }
      else if (lay) { yw = -1.15; e[1] -= w * 0.10; gp = 0.05; }
      else if (held) { yw = 0.10; pt = f ? -1.25 : -0.95; gp = 0.16; e[2] -= K.h * 0.25; }
      else if (sid) { yw = -0.80; }
      else if (feed && s < 0) { const k = [0, 0.5, 1, 0.5][f]; yw = -0.62 - 0.75 * k; pt = -0.04 + 0.35 * k; gp = k === 1 ? 0.06 : 0.35; }
      tube(F, [{ c: B([s * w * 0.62, w * 0.34, z]), rx: K.arm, rz: K.arm * 0.9 }, { c: B(e), rx: K.arm * 1.1, rz: K.arm }], 4, 'CLAW', 'arm', { off: () => -1, phase: 0.5 });
      claw(F, s, C, e, yw, pt, gp, B, 6);
    }
    const gait = P === 'walk' ? stance(kind, 'walk') : sid ? stance(kind, 'sidle') : 0, k0 = kind === 'crab' ? 1 : 0.62;
    for (const s of [-1, 1]) for (let i = 0; i < 4; i++) {
      const ph = (f + i + (s > 0 ? 0 : 2)) / 4, sw = gait ? stride(ph) : 0, up = !!gait && ((ph % 1) + 1) % 1 > 0.74;
      const fan = [0.52, 0.12, -0.28, -0.72][i], R = K.leg * (tuck ? 0.66 : 1) * [0.94, 1, 1, 0.88][i], y0 = K.legY[0] + (K.legY[1] - K.legY[0]) * i / 3;
      const dig = burrow ? (((f + i) & 1) ? 0.10 : -0.06) : 0, dx = sid ? sw * gait * k0 : 0, dy = sid ? 0 : sw * gait;
      const ft = [s * R * Math.cos(fan + dig) + dx, y0 + R * 0.62 * Math.sin(fan + dig) + dy, held ? -K.z * 0.4 : up ? K.z * 0.5 : 0];
      const a = [s * w * 0.72, y0 * 0.9, K.z * 0.9], kn = [s * R * 0.70 * Math.cos(fan + dig) + dx * 0.5, y0 + R * 0.46 * Math.sin(fan + dig) + dy * 0.5, K.z * (tuck ? 1.0 : 1.55)];
      const L = { side: s, slot: i, up, a, k: kn, f: ft }; legs.push(L); legFaces(F, L, K.legR, B); L.a = B(L.a); L.k = B(L.k); L.f = B(L.f);
      if (!burrow && !held) L.f[2] = Math.max(0, L.f[2]);
    }
    const ey = K.out[1][1] * w, ez = K.z + K.h * 0.62;
    return { F, legs, feelers: [], eyes: [B([-w * 0.24, ey, ez]), B([w * 0.24, ey, ez])], grip: B([0, -w * 0.10, K.z + K.h]), sink };
  }
  const build = (kind, pose, f) => (kind === 'lobster' ? lobster(pose, f || 0) : crabBody(kind, pose, f || 0));
  root.CrustBodies = { build, SPEC, CRAB, stance, normal, centre, rotX, rotY, rotZ, mv, chain, dot, sub, add, unit, cross, lerp };
})(typeof globalThis !== 'undefined' ? globalThis : this);

/* THE LOBSTER, MEASURED.  size is the back shell in millimetres, as the gauge reads it: 62, 83 (the least that may be kept), 105, 140.
   Every other measure is a share of it: the whole animal, claws and all, is 3.55 times as long.  hen: she carries eggs, a dark mass
   bulging out under the tail.  The CRUSHER, short and thick, is on her right; the CUTTER, long and slim, on her left.
     Lobster2.build(size, pose, frame, { hen, zoom })  -> { F, legs, feelers }   Exposes globalThis.Lobster2. */
(function (root) {
  'use strict';
  const P = root.SolidParts, R = root.CrustBodies, SIZES = [62, 83, 105, 140], KEEP = 83, LENGTH = 3.55;
  const POSES = { walk: 4, rear: 1, defend: 1, rest: 2, feed: 4, flip: 4, held: 2, lay: 4, crawl: 6, plate: 1 };
  const stride = (p) => { const t = ((p % 1) + 1) % 1; return t < 0.75 ? 0.5 - t / 0.75 : (t - 0.75) / 0.25 - 0.5; };
  // in shell lengths.  The claws are drawn a little thicker on a very small picture, never longer
  const CRUSHER = { len: 1.10, w: 0.30, h: 0.26 }, CUTTER = { len: 1.18, w: 0.185, h: 0.18 };
  function claw(F, s, c, at, yaw, pitch, gape, xf, fat, part) { const L = R.chain(R.rotX(pitch), R.rotZ(-s * yaw), R.mv(...at), xf), w = c.w * fat, l = c.len, h = c.h * Math.sqrt(fat);
    P.dome(F, [[-w * 0.45, 0], [w * 0.45, 0], [w, l * 0.24], [w * 0.98, l * 0.46], [w * 0.62, l * 0.60], [-w * 0.62, l * 0.60], [-w * 0.98, l * 0.46], [-w, l * 0.24]], -h, h, L, part, { w: 1.35, in: 0.5 });
    // the fixed finger outside, the thumb inside, a gap between them
    P.dome(F, [[s * w * 0.02, l * 0.52], [s * w * 0.98, l * 0.46], [s * w * 0.86, l * 0.80], [s * w * 0.38, l], [s * w * 0.20, l * 0.86]], -h * 0.7, h * 0.7, L, part, { w: 1.35, in: 0.5 });
    const T = R.chain(R.mv(s * w * 0.55, -l * 0.52, 0), R.rotZ(s * gape), R.mv(-s * w * 0.55, l * 0.52, 0), L);
    P.dome(F, [[-s * w * 0.10, l * 0.52], [-s * w * 0.95, l * 0.46], [-s * w * 0.88, l * 0.72], [-s * w * 0.42, l * 0.92], [-s * w * 0.26, l * 0.78]], -h * 0.6, h * 0.6, T, part, { w: 1.35, in: 0.5, off: -0.5 }); }
  function build(size, pose, frame, o) {
    o = o || {}; const f = frame || 0, C = size / 1000, px = C * 32 * (o.zoom || 1), F = [], legs = [], feelers = [], S = R.chain((p) => p.map((v) => v * C)), fat = px < 4 ? 1.22 : px < 6 ? 1.1 : 1, held = pose === 'held', flip = pose === 'flip', rest = pose === 'rest' || pose === 'lay', walk = pose === 'walk' || pose === 'crawl';
    const pitch = pose === 'rear' ? 0.50 : pose === 'defend' ? 0.18 : flip ? [0.05, 0.25, 0.18, 0][f] : 0, lift = flip ? [0.2, 0.65, 0.95, 0.35][f] : 0, shift = flip ? 0 : 0, n = POSES[pose] || 4;
    const B = R.chain(R.mv(0, 0.2, 0), R.rotX(pitch), R.mv(0, -0.2 - 0.25 + shift, lift), S);
    // the back shell: a beak in front, widest behind the middle
    const bw = px < 4 ? 1.2 : px < 5 ? 1.12 : 1;
    P.dome(F, P.both([[0, 1.0], [0.05, 0.86], [0.17, 0.74], [0.25, 0.50], [0.285, 0.22], [0.25, 0.02], [0, 0]]).map(([x, y]) => [x * bw, y]), 0.10, 0.52, B, 'shell', { in: 0.5 });
    // six tail joints, each a step lower and narrower, then the fan
    const curl = flip ? [0.5, 2.1, 1.3, 0.3][f] : held ? 1.15 : rest ? 0.15 : 0, sw = walk ? 0.10 * Math.sin(f / n * 2 * Math.PI) : 0; let at = [0, 0.03, 0.29], a = 0, yaw = 0;
    const hw = [0.255, 0.25, 0.24, 0.225, 0.205, 0.185]; let last = null; const mids = [];
    for (let i = 0; i < 6; i++) { a += curl / 6; yaw += sw / 6; const L = R.chain(R.rotX(a), R.rotZ(yaw), R.mv(...at), B); mids.push(L); P.dome(F, [[hw[i] * bw, 0.03], [hw[Math.min(5, i + 1)] * bw, -0.21], [-hw[Math.min(5, i + 1)] * bw, -0.21], [-hw[i] * bw, 0.03]], -0.19 + i * 0.012, 0.17 - i * 0.02, L, 'tail', { in: 0.6, off: px > 6 && i % 2 ? -0.9 : -0.25 });
      const d = R.chain(R.rotX(a), R.rotZ(yaw))([0, -0.178, 0]); at = at.map((v, k) => v + d[k]); if (!held && !flip) at[2] = Math.max(0.17, at[2] - 0.012); last = R.chain(R.rotX(a * 1.08), R.rotZ(yaw), R.mv(...at), B); }
    const sp = flip ? 1.15 : 1; P.dome(F, [[0.10, 0.02], [0.13, -0.40], [0, -0.45], [-0.13, -0.40], [-0.10, 0.02]], -0.05, 0.06, last, 'fan', { in: 0.7, w: 1.1 }); for (const s of [-1, 1]) P.dome(F, [[s * 0.08, 0.02], [s * 0.24 * sp, -0.05], [s * 0.42 * sp, -0.30], [s * 0.34 * sp, -0.42], [s * 0.15, -0.38]], -0.05, 0.04, last, 'fan', { in: 0.7, off: -0.4, w: 1.1 });
    // the eggs: packed under the first five joints, wider than the tail and hanging below it
    if (o.hen) for (let i = 0; i < 5; i++) { const w = [0.32, 0.37, 0.38, 0.35, 0.28][i], z = [0.38, 0.46, 0.47, 0.42, 0.34][i] * (held ? 1.15 : 1); P.dome(F, [[w, 0.05], [w, -0.21], [-w, -0.21], [-w, 0.05]], held || flip ? -z : -0.29, -0.02, mids[i], 'eggs', { in: 0.8, w: 1.5 }); }
    // the claws, held clear of each other in front
    const wob = walk ? 0.04 * Math.sin(f / n * 2 * Math.PI) : 0;
    for (const s of [-1, 1]) { const c = s > 0 ? CRUSHER : CUTTER; let e = [s * 0.50, 0.94 + s * wob, 0.24], y = 0.14, p = 0, g = 0.12;
      if (pose === 'rear') { e = [s * 0.56, 0.86, 0.42]; y = 0.28; p = 0.62; g = 0.42; } else if (pose === 'defend') { e = [s * 0.66, 0.80, 0.42]; y = 0.72; p = 0.34; g = 0.55; }
      else if (rest) { e = [s * 0.46, 0.92, 0.16]; y = -0.04; g = 0.02; } else if (flip) { e = [s * 0.36, 1.0, 0.26]; y = -0.06; g = 0; }
      else if (held) { e = [s * 0.52, 0.80, 0.10]; y = 0.24; p = f ? -1.05 : -0.85; g = f ? 0.36 : 0.12; }
      else if (pose === 'feed' && s < 0) { const k = [0, 0.55, 1, 0.55][f]; e = [s * (0.50 + 0.12 * k), 0.94 + 0.04 * k, 0.24 + 0.12 * k]; y = 0.14 - 1.5 * k; g = 0.12 + (k < 1 ? 0.2 : 0); }
      P.bar(F, B([s * 0.18, 0.62, 0.24]), B(e), 0.075 * C, 0.095 * C, 'arm', { off: -0.6 }); claw(F, s, c, e, y, p, g, B, fat, s > 0 ? 'claw+' : 'claw-'); }
    // four walking legs a side, fanned out
    for (const s of [-1, 1]) for (let i = 0; i < 4; i++) { const y = 0.62 - i * 0.16, sw2 = walk ? stride((f / n) + i / 4 + (s > 0 ? 0 : 0.5)) * 0.32 : 0, r = held || flip ? 0.52 : rest ? 0.60 : 0.80, z = held || flip ? -0.10 : 0;
      legs.push({ side: s, slot: i, a: B([s * 0.22, y, 0.22]), k: B([s * r * 0.75, y + (0.24 - i * 0.18) + sw2 * 0.5, held ? 0.02 : 0.24]), f: B([s * r, y + (0.36 - i * 0.27) + sw2, z]) }); }
    for (const s of [-1, 1]) { const w = rest ? (f ? 0.22 : -0.08) : walk ? 0.08 * Math.sin(f / n * 2 * Math.PI) : 0; let q = [[s * 0.08, 0.88, 0.40], [s * 0.42, 1.12, 0.62], [s * 1.0, 0.86 + w, 0.54]]; if (px > 5) q.push([s * 1.42, 0.40 + w * 1.6, 0.42]); if (held) q = [[s * 0.08, 0.86, 0.4], [s * 0.40, 1.15, 0.40], [s * 0.72, 1.40, 0.22]]; if (flip) q = [[s * 0.08, 0.88, 0.4], [s * 0.30, 1.5, 0.5], [s * 0.34, 2.0, 0.44]]; feelers.push(q.map(B)); }
    const grip = B([0, 0.35, 0.52]); return { F, legs, feelers, grip, eyes: [B([-0.11, 0.80, 0.50]), B([0.11, 0.80, 0.50])], px };
  }
  root.Lobster2 = { SIZES, KEEP, LENGTH, POSES, build, stride };
})(typeof globalThis !== 'undefined' ? globalThis : this);

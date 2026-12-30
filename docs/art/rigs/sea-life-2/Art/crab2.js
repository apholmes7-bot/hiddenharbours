/* THE CRABS, MEASURED across the back shell in millimetres.  Rock crab: 70, 102 (the least that may be kept), 130; a wide smooth oval,
   short thick claws folded before its face, stout legs.  Green crab: 80; a fan, broad in front and run in to a narrow back, slim claws reaching
   forward, thin legs well out to both sides.  Both have four walking legs a side.   Crab2.build(kind, size, pose, frame, { zoom }).
   Exposes globalThis.Crab2. */
(function (root) {
  'use strict';
  const P = root.SolidParts, R = root.CrustBodies, SIZES = { crab: [70, 102, 130], greencrab: [80] }, KEEP = { crab: 102 }, POSES = { walk: 4, rear: 1, defend: 1, rest: 2, feed: 4, sidle: 4, burrow: 4, held: 2, lay: 4, crawl: 6 };
  const K = {
    crab: { out: [[0, 0.34], [0.22, 0.33], [0.40, 0.22], [0.50, 0.02], [0.43, -0.17], [0.22, -0.30], [0, -0.32]], z0: 0.10, z1: 0.42, big: { len: 0.60, w: 0.19, h: 0.16 }, small: { len: 0.54, w: 0.145, h: 0.13 }, elbow: [0.46, 0.38], yaw: -0.72, arm: 0.08, reach: 1.06 },
    greencrab: { out: [[0, 0.38], [0.24, 0.37], [0.50, 0.18], [0.40, -0.08], [0.20, -0.36], [0, -0.38]], z0: 0.12, z1: 0.44, big: { len: 0.66, w: 0.16, h: 0.14 }, small: { len: 0.64, w: 0.12, h: 0.12 }, elbow: [0.42, 0.48], yaw: -0.22, arm: 0.06, reach: 1.12 },
  };
  const stride = root.Lobster2.stride;
  function claw(F, s, c, at, yaw, pitch, gape, xf, fat, part) { const L = R.chain(R.rotX(pitch), R.rotZ(-s * yaw), R.mv(...at), xf), w = c.w * fat, l = c.len, h = c.h;
    P.dome(F, [[-w * 0.5, 0], [w * 0.5, 0], [w, l * 0.28], [w * 0.8, l * 0.58], [-w * 0.8, l * 0.58], [-w, l * 0.28]], -h, h, L, part, { w: 1.3, in: 0.5 });
    P.dome(F, [[s * w * 0.05, l * 0.5], [s * w * 0.9, l * 0.5], [s * w * 0.42, l], [s * w * 0.12, l * 0.9]], -h * 0.7, h * 0.7, L, part, { w: 1.3, in: 0.5 });
    const T = R.chain(R.mv(s * w * 0.5, -l * 0.5, 0), R.rotZ(s * gape), R.mv(-s * w * 0.5, l * 0.5, 0), L); P.dome(F, [[-s * w * 0.05, l * 0.5], [-s * w * 0.9, l * 0.5], [-s * w * 0.5, l * 0.9], [-s * w * 0.2, l * 0.8]], -h * 0.6, h * 0.6, T, part, { w: 1.3, in: 0.5, off: -0.6 }); }
  function build(kind, size, pose, frame, o) {
    o = o || {}; const k = K[kind], f = frame || 0, C = size / 1000, px = C * 32 * (o.zoom || 1), F = [], legs = [], S = (p) => p.map((v) => v * C), fat = px < 4 ? 1.2 : 1, n = POSES[pose] || 4, held = pose === 'held', rest = pose === 'rest' || pose === 'lay' || pose === 'burrow', walk = pose === 'walk' || pose === 'crawl', sid = pose === 'sidle';
    const pitch = pose === 'rear' ? 0.18 : pose === 'defend' ? 0.08 : 0, B = R.chain(R.rotX(pitch), R.mv(0, 0, pose === 'rear' ? 0.10 : 0), S);
    P.dome(F, P.both(k.out), k.z0, k.z1, B, 'shell', { in: 0.62, rim: 0.5, off: kind === 'crab' ? 0 : 0.2 });
    if (kind === 'greencrab' && px > 4) P.dome(F, [[-0.30, 0.10], [-0.10, 0.16], [-0.10, 0.02], [-0.26, -0.02]], k.z1 - 0.04, k.z1 + 0.015, B, 'patch', { in: 0.9 });
    for (const s of [-1, 1]) { const c = s > 0 ? k.big : k.small; let e = [s * k.elbow[0], k.elbow[1], 0.22], y = k.yaw, p = 0, g = 0.10;
      if (pose === 'rear') { y = 0.10; p = 1.25; g = 0.45; e = [s * (k.elbow[0] + 0.06), k.elbow[1] - 0.04, 0.42]; } else if (pose === 'defend') { y = 0.55; p = 0.45; g = 0.5; e = [s * k.elbow[0] * 1.2, k.elbow[1], 0.36]; } else if (rest) { y = k.yaw - 0.45; e[1] -= 0.05; g = 0; } else if (held) { y = 0.10; p = f ? -1.2 : -0.9; g = 0.2; e[2] = 0.14; } else if (pose === 'feed' && s < 0) { const q = [0, 0.5, 1, 0.5][f]; y -= 0.65 * q; g = q < 1 ? 0.3 : 0; }
      P.bar(F, B([s * 0.26, 0.20, 0.22]), B(e), k.arm * C, k.arm * 1.15 * C, 'arm', { off: -0.6 }); claw(F, s, c, e, y, p, g, B, fat, s > 0 ? 'claw+' : 'claw-'); }
    for (const s of [-1, 1]) for (let i = 0; i < 4; i++) { const ph = f / n + i / 4 + (s > 0 ? 0 : 0.5), st = walk || sid ? stride(ph) * 0.30 : 0, a = [0.52, 0.10, -0.32, -0.74][i], r = k.reach * [0.92, 1, 0.98, 0.86][i] * (rest || held ? 0.76 : 1) + (sid ? st * s : 0), y0 = 0.10 - i * 0.10, dy = walk ? st : 0;
      legs.push({ side: s, slot: i, a: B([s * 0.36, y0, 0.24]), k: B([s * r * 0.74 * Math.cos(a), y0 + r * 0.60 * Math.sin(a) + dy * 0.5, held ? 0.1 : 0.34]), f: B([s * r * Math.cos(a), y0 + r * 0.80 * Math.sin(a) + dy, held ? -0.15 : 0]) }); }
    return { F, legs, feelers: [], grip: B([0, -0.05, k.z1]), eyes: [B([-0.12, 0.33, 0.36]), B([0.12, 0.33, 0.36])], px };
  }
  root.Crab2 = { SIZES, KEEP, POSES, build, K };
})(typeof globalThis !== 'undefined' ? globalThis : this);

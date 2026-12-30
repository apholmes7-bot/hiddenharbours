/* SEA LIFE, THE FIELD GUIDE PLATES AND THE ICONS.  Loads after fieldGuidePlateRig.js and seaLifeCrust.js.
   Adds the six missing species to FieldGuidePlate.VIEWS and ORDER, and draws all nine in the colours of the card, in the
   plates' own style: flat steps down one ramp, light from the upper left, growth lines and joints as darker lines, no outline.
     Crustacean2.renderPlate(kind, scale)    lobster, crab: the old plate, recoloured.  greencrab: drawn here
     Shellfish2.renderPlate(kind, scale)     clam: the old plate, recoloured, its siphon longer.  The other five drawn here
     SeaLifePlates.icon(leaf)                a picture of today's size, centred
   A plate is 160 x 96, 32 x scale pixels to the metre.  Exposes globalThis.SeaLifePlates. */
(function (root) {
  'use strict';
  const C = root.Crustacean2, S = root.Shellfish2, G = root.FieldGuidePlate, K = root.SeaLifeColours, D = root.PixelDraw, OLD = root.SeaLifeCrust.old;
  const W = 160, H = 96, DEG = Math.PI / 180, CARD = K.CARD, oldShell = S.renderPlate;
  const hsh = (x, y, s) => { let h = (Math.imul(x, 374761393) + Math.imul(y, 668265263) + Math.imul(s, 1274126177)) | 0; h = Math.imul(h ^ (h >>> 13), 1103515245); return ((h ^ (h >>> 16)) >>> 0) / 4294967296; };
  const cl = (v, a, b) => Math.max(a, Math.min(b, v));
  const toRgba = (c) => { const o = new Uint8ClampedArray(W * H * 4); c.forEach((h, i) => { if (!h) return; const q = K.rgb(h); o[i * 4] = q[0]; o[i * 4 + 1] = q[1]; o[i * 4 + 2] = q[2]; o[i * 4 + 3] = 255; }); return o; };
  const toCells = (a) => Array.from({ length: W * H }, (_, i) => (a[i * 4 + 3] ? K.hex([a[i * 4], a[i * 4 + 1], a[i * 4 + 2]]) : null));
  const light = (h, f) => K.hex(K.rgb(h).map((v) => v + (255 - v) * f));

  // ---- the two old crustacean plates, colour for colour ---------------------------------------------------------------
  const five = (dp, sh, mid, hi, top) => [dp, sh, mid, hi, top || light(hi, 0.22)];
  const FROM = {
    lobster: [[five('#1f2410', '#323a1a', '#454e24', '#5a6430', '#717b3d'), 'shell'], [five('#22280f', '#373f1b', '#4b5626', '#616d32', '#78843f'), 'claw'], [five('#39371b', '#39371b', '#565427', '#6e6b39'), 'leg'],
      [five('#a85c22', '#a85c22', '#e08a3e', '#f4ab62'), 'feeler']],
    crab: [[five('#5a281d', '#5a281d', '#8f4630', '#ad5a3c'), 'leg'], [five('#5f2c20', '#8a4530', '#b25e3e', '#cf7a52'), 'shell']],
  };
  const PALE = { lobster: five('#c2a877', '#c2a877', '#f0e2c4', '#fbf1da'), crab: five('#9c7f57', '#9c7f57', '#cdb890', '#ece0c8') }, EYE = { lobster: '#1a0705', crab: '#241512' };
  function recoloured(kind, scale) {
    const card = CARD[kind], map = {}; for (const [from, part] of FROM[kind]) from.forEach((h, i) => { map[h] = card.ramps[part][part === 'feeler' ? i : Math.max(0, i - 1)]; });   // seen from above the old plate is lit a step too high
    const pale = kind === 'lobster' ? [card.ramps.claw[3], card.marks.clawEdge] : [card.marks.clawTip, card.marks.tooth]; PALE[kind].forEach((h, i) => { map[h] = pale[i < 3 ? 0 : 1]; });
    map[EYE[kind]] = map[light(EYE[kind], 0.22)] = card.marks.eye; map[light(FROM[kind][kind === 'crab' ? 1 : 0][0][3], 0.5)] = card.ramps.shell[3];
    const keys = Object.keys(map).map((h) => [h, K.rgb(h)]);
    const c = toCells(OLD.renderPlate.call(C, kind, scale)).map((h) => { if (!h) return null; if (map[h]) return map[h]; const q = K.rgb(h); let b = 1e9, to = null;
      for (const [k, r] of keys) { const d = (r[0] - q[0]) ** 2 + (r[1] - q[1]) ** 2 + (r[2] - q[2]) ** 2; if (d < b) { b = d; to = map[k]; } } return to; });
    calm(D.tidy(c, W, H), card.ramps, Math.max(6, scale * 1.7));
    if (kind === 'crab' && scale >= 8) nineTeeth(c, card.ramps, scale);
    return D.tidy(c, W, H);
  }
  // nine blunt teeth a side, from the eye to the widest point: a short dark notch between each two, on the shell's own edge
  function nineTeeth(c, R, scale) { const own = new Set(R.shell), k = 32 * scale, xs = c.map((h, i) => (h ? i % W : -1)).filter((x) => x >= 0), cx = (Math.min(...xs) + Math.max(...xs) + 1) / 2;
    let low = 0; for (let y = 0; y < H; y++) if (c[y * W + Math.floor(cx)]) low = y + 1; const cy = low - 0.045 * k;           // the shell is an oval, 65 x 45 mm in half-lengths, its lower edge the lowest pixel in the middle
    for (const s of [-1, 1]) for (let i = 1; i <= 9; i++) { const f = (74 - 70 * i / 9) * DEG; for (let q = 0; q < 3; q++) { const r = 1.0 - q * 0.05, x = Math.floor(cx + s * Math.cos(f) * 0.065 * k * r), y = Math.floor(cy - Math.sin(f) * 0.045 * k * r); if (own.has(c[y * W + x])) c[y * W + x] = R.shell[1]; } } }
  // the old plate's mottle and speckle taken off: a small patch of a shell or claw tone, wholly inside the animal, takes the tone round it
  function calm(c, R, min) { const own = new Set(R.shell.concat(R.claw)), seen = new Uint8Array(W * H);
    for (let i = 0; i < W * H; i++) { if (!c[i] || seen[i]) continue; const q = [i], cnt = {}; let edge = false; seen[i] = 1;
      for (let k = 0; k < q.length; k++) for (const d of [1, -1, W, -W]) { const j = q[k] + d; if (!c[j]) { edge = true; continue; } if (c[j] === c[i]) { if (!seen[j]) { seen[j] = 1; q.push(j); } } else cnt[c[j]] = (cnt[c[j]] || 0) + 1; }
      if (!own.has(c[i]) || edge || q.length >= min) continue; let b = null; for (const h in cnt) if (own.has(h) && (!b || cnt[h] > cnt[b])) b = h; if (b) for (const j of q) c[j] = b; }
    return c; }

  // ---- the green crab from above --------------------------------------------------------------------------------------
  /* half its shell, in half-widths (33.5 mm), the front up: three low lobes between the eyes, the eye's notch, five sharp
     teeth a side, then a straight side running in to a narrow back.  Legs thin; claws slim, the right one the heavier. */
  const HW = 0.0325, HALF = (() => { const p = [[0, 0.74], [0.07, 0.67], [0.15, 0.73], [0.25, 0.68], [0.30, 0.57], [0.38, 0.66]], A = [0.40, 0.62], B = [0.94, 0.13], n = [0.67, 0.74];
    for (let i = 0; i < 5; i++) { const at = (t, r) => [A[0] + (B[0] - A[0]) * t + n[0] * r, A[1] + (B[1] - A[1]) * t + n[1] * r]; p.push(at((i + 0.42) / 5, 0.105), at((i + 1) / 5, -0.035)); }
    return p.concat([[0.86, -0.02], [0.60, -0.48], [0.40, -0.68], [0, -0.72]]); })();
  const POLY = HALF.concat(HALF.slice(1, -1).reverse().map(([x, y]) => [-x, y]));
  const inside = (p, x, y) => { let r = false; for (let i = 0, j = p.length - 1; i < p.length; j = i++) { const a = p[i], b = p[j]; if ((a[1] > y) !== (b[1] > y) && x < (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1]) + a[0]) r = !r; } return r; };
  function greenCrab(scale) {
    const k = 32 * scale, R = CARD.greencrab.ramps, M = CARD.greencrab.marks, c = new Array(W * H).fill(null), cx = W / 2, cy = H / 2 + 0.006 * k, lw = 0.55;
    const paint = (f, ramp) => { for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const t = f((x + 0.5 - cx) / k, (cy - y - 0.5) / k); if (t != null) c[y * W + x] = typeof t === 'string' ? t : ramp[cl(Math.round(t), 0, 4)]; } };
    // a tapering limb from a to b: lit on its upper left, a dark line where it joins the one before
    const limb = (a, b, ra, rb, ramp, base, joint) => { const dx = b[0] - a[0], dy = b[1] - a[1], l = Math.hypot(dx, dy), ux = dx / l, uy = dy / l;
      paint((x, y) => { const s = ((x - a[0]) * ux + (y - a[1]) * uy) / l, t = cl(s, 0, 1), r = Math.max(lw / k, ra + (rb - ra) * t), ox = x - a[0] - dx * t, oy = y - a[1] - dy * t, d = Math.hypot(ox, oy); if (d > r) return null;
        if (joint && s * l < 1.1 / k && s > -0.2) return 0; return base + (r > 1.4 / k ? (oy - ox) / r * 0.75 : 0); }, ramp); };
    for (const s of [-1, 1]) for (const [y0, h, l] of [[0.008, [24, 38, 46], [0.032, 0.015, 0.010]], [0.001, [4, 18, 26], [0.035, 0.016, 0.011]], [-0.006, [-16, -32, -40], [0.034, 0.016, 0.011]], [-0.013, [-40, -56, -62], [0.027, 0.014, 0.011]]]) {
      let p = [s * 0.018, y0]; [[0.0024, 0.0021], [0.0019, 0.0016], [0.0014, 0.0004]].forEach(([ra, rb], i) => { const q = [p[0] + s * Math.cos(h[i] * DEG) * l[i], p[1] + Math.sin(h[i] * DEG) * l[i]]; limb(p, q, ra, rb, R.leg, 2.2 - i * 0.2, i > 0); p = q; }); }
    for (const s of [-1, 1]) { const big = s > 0, w = big ? 0.0074 : 0.0055, e = [s * 0.031, 0.026], a = [s * 0.0265, 0.0375], t = [s * 0.0115, 0.0475];
      limb([s * 0.022, 0.014], e, 0.0036, 0.0042, R.claw, 1.6, false); limb(e, a, 0.0045, w, R.claw, 2.2, true); limb(a, [(a[0] + t[0]) / 2, (a[1] + t[1]) / 2], w, w * 0.92, R.claw, 2.5, false);
      limb([(a[0] + t[0]) / 2, (a[1] + t[1]) / 2 + w * 0.42], t, w * 0.52, w * 0.22, R.claw, 3.2, false); limb([(a[0] + t[0]) / 2, (a[1] + t[1]) / 2 - w * 0.52], [t[0] + s * 0.001, t[1] - w * 1.0], w * 0.42, w * 0.18, R.claw, 1.6, false); }
    paint((x, y) => { const u = x / HW, v = y / HW; if (!inside(POLY, u, v)) return null; const dv = v - 0.02;
      if (!inside(POLY, u * 1.08, 0.02 + dv * 1.09)) return v > 0.05 && u < 0.45 ? 3 : 1;                    // the rim: lit in front, shaded behind
      if (Math.abs(Math.abs(u) - (0.28 - 0.18 * Math.abs(dv))) < 0.7 / (HW * k) && v < 0.18 && v > -0.42) return 1;       // the two grooves beside the heart
      if (((u + 0.40) / Math.max(0.21, 1.7 / (HW * k))) ** 2 + ((v - 0.17) / Math.max(0.14, 1.2 / (HW * k))) ** 2 < 1) return M.patch;
      return 2.35 - 0.75 * u * 0.8 + 0.75 * dv - 0.5 * (u * u + dv * dv); }, R.shell);
    const e = Math.max(1, Math.round(0.0016 * k)); for (const s of [-1, 1]) { const x0 = Math.round(cx + s * 0.30 * HW * k - e / 2), y0 = Math.round(cy - 0.66 * HW * k - e / 2);
      for (let y = 0; y < Math.max(2, e); y++) for (let x = 0; x < e; x++) c[(y0 + y) * W + x0 + x] = M.eye; }
    return D.tidy(c, W, H);
  }

  // ---- the shells -----------------------------------------------------------------------------------------------------
  /* out: the outline, in half-lengths, clockwise from the beak, joined by a smooth curve ('|' points are corners).
     rings: growth lines, the outline drawn smaller about the beak.  tone(u, v, g, a): a step or two added. */
  function smooth(pts, n) { const o = [], N = pts.length; for (let i = 0; i < N; i++) { const p1 = pts[i], p2 = pts[(i + 1) % N], c1 = p1[2], c2 = p2[2], p0 = c1 ? p1 : pts[(i + N - 1) % N], p3 = c2 ? p2 : pts[(i + 2) % N];
    for (let j = 0; j < n; j++) { const t = j / n, f = (a) => 0.5 * (2 * p1[a] + (p2[a] - p0[a]) * t + (2 * p0[a] - 5 * p1[a] + 4 * p2[a] - p3[a]) * t * t + (3 * p1[a] - p0[a] - 3 * p2[a] + p3[a]) * t * t * t); o.push([f(0), f(1)]); } } return o; }
  const SHELL = {
    // thick and round, the beak well forward, the rings close all the way
    quahog: { file: 'northern_quahog', len: 0.100, beak: [-0.46, 0.74], out: [[-0.46, 0.80, 1], [-0.12, 0.79], [0.42, 0.66], [0.86, 0.26], [0.99, -0.14], [0.80, -0.56], [0.30, -0.83], [-0.24, -0.86], [-0.70, -0.66], [-0.96, -0.24], [-0.94, 0.14], [-0.74, 0.44]],
      rings: 0.075, lip: true },
    // big, smooth, three-cornered: the beak in the middle, two straight slopes, a long low belly; a line or two, no more
    surfclam: { file: 'atlantic_surf_clam', len: 0.160, beak: [-0.04, 0.68], out: [[-0.04, 0.73, 1], [0.16, 0.62], [0.56, 0.24], [0.92, -0.20], [1.0, -0.40], [0.88, -0.56], [0.44, -0.68], [-0.04, -0.71], [-0.50, -0.67], [-0.90, -0.54], [-1.0, -0.38], [-0.90, -0.16], [-0.52, 0.28], [-0.20, 0.62]],
      rings: 0.24, skin: true },
    // long and crooked, thin at the beak, bent like a foot, its edge frilled
    oyster: { file: 'american_oyster', len: 0.100, beak: [-0.90, 0.36], out: [[-0.97, 0.50], [-0.72, 0.58], [-0.40, 0.46], [-0.10, 0.42], [0.24, 0.46], [0.62, 0.34], [0.94, 0.02], [0.98, -0.32], [0.74, -0.56], [0.34, -0.60], [-0.04, -0.50], [-0.36, -0.24], [-0.70, -0.02], [-0.98, 0.20]],
      rings: 0.15, frill: 0.055 },
    // a teardrop: the beak a point, the lower edge straight, the back arched
    mussel: { file: 'blue_mussel', len: 0.060, beak: [-0.96, -0.10], out: [[-0.99, -0.14, 1], [-0.72, 0.12], [-0.30, 0.38], [0.14, 0.47], [0.58, 0.40], [0.90, 0.16], [0.99, -0.12], [0.84, -0.36], [0.46, -0.42], [-0.10, -0.34], [-0.60, -0.28]],
      rings: 0.17, sheen: true },
    // round, seen from above, two small ears either side of the beak, fine ribs
    scallop: { file: 'sea_scallop', len: 0.100, beak: [0, 0.84], out: [[-0.38, 0.92, 1], [0.38, 0.92, 1], [0.34, 0.76, 1], [0.60, 0.62], [0.90, 0.28], [0.99, -0.10], [0.86, -0.52], [0.50, -0.83], [0, -0.94], [-0.50, -0.83], [-0.86, -0.52], [-0.99, -0.10], [-0.90, 0.28], [-0.60, 0.62], [-0.34, 0.76, 1]],
      rings: 0.30, ribs: true },
  };
  for (const k in SHELL) SHELL[k].poly = smooth(SHELL[k].out, 6);
  function shell(kind, scale, o) {
    o = o || {}; const s = SHELL[kind], card = CARD[kind], R = card.ramps.shell, M = card.marks, r = s.len / 2 * 32 * scale, sy = o.squash || 1, c = new Array(W * H).fill(null), g = new Float32Array(W * H).fill(9), P = s.poly;
    const ys = P.map((p) => p[1]), xs = P.map((p) => p[0]), mx = (Math.min(...xs) + Math.max(...xs)) / 2, my = (Math.min(...ys) + Math.max(...ys)) / 2, B = s.beak;
    const uv = (x, y) => [(x + 0.5 - W / 2) / r + mx, (H / 2 - y - 0.5) / (r * sy) + my];
    const frill = (u, v) => (s.frill ? s.frill * (Math.floor((Math.atan2(v + 0.05, u + 0.1) + 4) * 4.2) % 2 ? -1 : 0.4) * (u > -0.75 ? 1 : 0) : 0);
    const has = (u, v) => { if (!s.frill) return inside(P, u, v); const f = 1 + frill(u, v); return inside(P, u / f, v / f); };
    const n = Math.max(1, Math.floor(1 / s.rings)), step = Math.max(s.rings, 3 / (r * sy * 1.5)), lines = []; for (let t = 1 - step * 0.8; t > 0.22; t -= step) lines.push(t);
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const [u, v] = uv(x, y); if (!has(u, v)) continue;
      let lo = 0, hi = 1; for (let i = 0; i < 16; i++) { const t = (lo + hi) / 2; if (has(B[0] + (u - B[0]) / t, B[1] + (v - B[1]) / t)) hi = t; else lo = t; } g[y * W + x] = hi; }
    const G = (x, y) => (x < 0 || y < 0 || x >= W || y >= H ? 9 : g[y * W + x]);
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const q = G(x, y); if (q > 1) continue; const [u, v] = uv(x, y); let t = 2.35 - 0.95 * u + 1.0 * v - 0.45 * (u * u + v * v), mark = null;
      const line = lines.find((L) => q >= L && [[-1, 0], [0, -1], [1, 0], [0, 1]].some(([a, b]) => G(x + a, y + b) < L)), low = G(x, y + 1) > 1 || G(x + 1, y) > 1;
      if (s.sheen) { t = 1.5 - 0.5 * u + 1.3 * v; const back = v - (0.30 - 0.55 * (u - 0.1) ** 2); if (Math.abs(back + 0.04) < 0.085 && u > -0.72 && u < 0.62) mark = M.light; else if (u < -0.86) mark = M.beak; }
      if (s.ribs) { const ear = v > 0.74 && Math.abs(u) > 0.10; if (ear) t = u < 0 ? 2.2 : 1.4; else { const a = Math.atan2(u, 1.06 - v), w = (1.06 - v) * r, cnt = Math.max(5, Math.round(r / (o.icon ? 4 : 3))), z = (a / 1.25 + 1) * cnt, wide = 1.15 / (w * 1.25 / cnt);   // a smooth shell: fine lines, only toward its edge
        t = 2.5 - 0.6 * u + 0.8 * v; if (q > (o.icon ? 0.80 : 0.74) && z - Math.floor(z) < wide) t = Math.round(t) - 1; } }
      if (s.frill) { const nx = lines.findIndex((L) => q >= L); t = 2.5 - 0.6 * u + 0.8 * v + (nx % 2 ? 0.5 : -0.35); const rim = Math.max(0.05, 2.2 / r), wide = u > -0.55; if (wide && q > 1 - rim && v < 0.30 - 0.5 * (u < 0 ? 0 : u)) mark = M.edge; else if (wide && q > 1 - 2.4 * rim) mark = M.frill; }
      if (line && !mark) t = Math.round(t) - 1; if (low && !mark) t -= 1;
      if (s.skin && q > 1 - Math.max(0.045, 1.6 / (r * 1.4)) && v < -0.1) mark = M.edge; if (s.skin && !mark && q > 0.90 && v < 0) t = Math.min(t, 1);
      if (s.lip && !o.icon && q > 1 - Math.max(0.03, 1.5 / (r * 1.6)) && v < -0.35) mark = M.lip;
      c[y * W + x] = mark || R[cl(Math.round(t), s.sheen ? 0 : 0, s.sheen ? 3 : 4)]; }
    return D.tidy(c, W, H);
  }
  // the clam: the old plate with a longer siphon, chalk white, its edge grey, the siphon brown and dark at its tip
  function clam(scale, out) {
    const p = S.PLATE_SIPHON, keep = p.out; let a; try { p.out = out; a = toCells(oldShell.call(S, 'clam', scale)); } finally { p.out = keep; }
    const R = CARD.clam.ramps.shell, M = CARD.clam.marks, from = ['#8a6a48', '#9c7f57', '#c9b083', '#e7d8b0', '#f3ead0'], k = 32 * scale, xe = W / 2 - out * k / 2 + S.SIZES.clam.len / 2 * k, x1 = Math.max(...a.map((h, i) => (h ? i % W : 0)));
    const c = a.map((h, i) => { if (!h) return null; const x = i % W, t = from.indexOf(h); if (x + 0.5 > xe) return x > x1 - Math.max(2, 0.06 * out * k * 2) ? M.tip : t >= 2 ? M.siphonLight : t === 1 ? M.siphon : M.tip; return R[t]; });
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (!c[i] || x + 0.5 > xe) continue; const open = !c[i + W] || !c[i + 1] || !c[i + W + 1]; if (open || (x + 1.5 > xe && c[i + 1])) c[i] = x + 2 > xe && c[i + 1] ? M.tip : M.edge; }
    return D.tidy(c, W, H);
  }

  const crustPlate = (kind, scale) => (kind === 'greencrab' ? greenCrab(scale) : recoloured(kind, scale));
  const shellPlate = (kind, scale) => (kind === 'clam' ? clam(scale, 0.045) : shell(kind, scale));
  C.renderPlate = (kind, scale) => { if (C.KINDS.indexOf(kind) < 0) throw new Error(`renderPlate: no animal '${kind}'`); return toRgba(crustPlate(kind, scale || 1)); };
  S.renderPlate = (kind, scale, o) => (kind === 'clam' || SHELL[kind] ? toRgba(shellPlate(kind, scale || 1)) : oldShell.call(S, kind, scale, o));
  const NEW = { 'fish.green_crab': ['Crustacean2', 'greencrab', 'from above, legs across, at rest'], 'fish.blue_mussel': ['Shellfish2', 'mussel', 'side-on, the left valve, beak left'], 'fish.american_oyster': ['Shellfish2', 'oyster', 'from above, beak left'],
    'fish.northern_quahog': ['Shellfish2', 'quahog', 'side-on, the left valve'], 'fish.atlantic_surf_clam': ['Shellfish2', 'surfclam', 'side-on, the left valve'], 'fish.sea_scallop': ['Shellfish2', 'scallop', 'from above, hinge up'] };
  if (G) for (const id in NEW) if (!G.VIEWS[id]) { const [rig, species, view] = NEW[id]; G.VIEWS[id] = { rig, species, view }; G.ORDER.push(id); }

  // ---- the icons, at today's sizes ------------------------------------------------------------------------------------
  const ICONS = { lobster: [48, 30, () => recoloured('lobster', 3.4)], rock_crab: [46, 30, () => recoloured('crab', 5.0)], green_crab: [46, 30, (z) => greenCrab(z), 9], soft_shell_clam: [32, 18, () => clam(9.6, 0.030)],
    blue_mussel: [33, 14, (z) => shell('mussel', z, { icon: true, squash: 0.86 }), 18], american_oyster: [37, 26, (z) => shell('oyster', z, { icon: true }), 13], sea_scallop: [36, 34, (z) => shell('scallop', z, { icon: true }), 13],
    northern_quahog: [32, 28, (z) => shell('quahog', z, { icon: true }), 13], atlantic_surf_clam: [40, 30, (z) => shell('surfclam', z, { icon: true }), 13] };
  function icon(leaf) {                                            // the largest drawing that fits today's picture, one pixel clear
    const [w, h, f, from] = ICONS[leaf]; let c, x0, y0, iw, ih;
    for (let z = from || 0; ; z -= 0.1) { c = f(z); let x1 = 0, y1 = 0; x0 = W; y0 = H; c.forEach((v, i) => { if (!v) return; const x = i % W, y = (i / W) | 0; x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); });
      iw = x1 - x0 + 1; ih = y1 - y0 + 1; if (iw <= w - 2 && ih <= h - 2) break; if (!from || z < 1) throw new Error(`icon ${leaf}: ${iw}x${ih} does not fit ${w}x${h}`); }
    const ox = Math.floor((w - iw) / 2), oy = Math.floor((h - ih) / 2), a = toRgba(c), out = new Uint8ClampedArray(w * h * 4);
    for (let y = 0; y < ih; y++) out.set(a.subarray(((y0 + y) * W + x0) * 4, ((y0 + y) * W + x0 + iw) * 4), ((y + oy) * w + ox) * 4);
    return { w, h, rgba: out }; }
  root.SeaLifePlates = { icon, ICONS, NEW, SHELL, plate: (id, scale) => { const v = (G ? G.VIEWS : {})[id]; return { crust: crustPlate, shell: shellPlate }[v.rig === 'Crustacean2' ? 'crust' : 'shell'](v.species, scale); } };
})(typeof globalThis !== 'undefined' ? globalThis : this);

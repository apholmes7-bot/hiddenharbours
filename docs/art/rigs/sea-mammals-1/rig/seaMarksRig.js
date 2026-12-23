/* Hidden Harbours: SEA MARKS, the small separate sheets an animal leaves on the water. Global SeaMarks.
   Load mammalCore.js first. Every mark is flat steps with hard edges: the blows and splashes use up to three
   flat steps of opacity, everything else is solid. Pivot = the still water line at the point named in `at`. */
(function (root) {
  'use strict';
  const C = root.MammalCore, FOAM = ['#9fbac4', '#c8dce1', '#edf5f7'], RIM = ['#7e9aa6', '#a9c2ca'];
  const h1 = (n) => { let x = Math.imul(n ^ 0x9E3779B9, 0x85ebca6b) >>> 0; x ^= x >>> 13; x = Math.imul(x, 0xc2b2ae35) >>> 0; x ^= x >>> 16; return (x >>> 0) / 4294967296; };
  const TAU = Math.PI * 2;
  function finish(ix, w, h, px, py, cols, alphas) { C.tidy(ix, w, h, null); const rgba = new Uint8ClampedArray(w * h * 4);
    for (let i = 0; i < w * h; i++) if (ix[i] >= 0) { const c = C.hex2rgb(cols[ix[i]]); rgba[i * 4] = c[0]; rgba[i * 4 + 1] = c[1]; rgba[i * 4 + 2] = c[2]; rgba[i * 4 + 3] = alphas ? alphas[ix[i]] : 255; } return { w, h, px, py, rgba }; }
  /* a blow: puffs thrown up from one hole, spreading, hanging, thinning from the edges */
  const noise = (x, y, s) => { const X = Math.floor(x), Y = Math.floor(y), u = C.smooth(0, 1, x - X), v = C.smooth(0, 1, y - Y), q = (a, b) => h1(a * 57 + b * 131 + s); return C.lerp(C.lerp(q(X, Y), q(X + 1, Y), u), C.lerp(q(X, Y + 1), q(X + 1, Y + 1), u), v); };
  function blow(o, i) { const S = 32, H = o.height * S * 0.766, w = Math.ceil(o.width * S * 1.5) | 1, h = Math.ceil(H * 1.12) + 6, px = w >> 1, py = h - 3, ix = new Int16Array(w * h).fill(-1), t = i / (o.frames - 1), up = Math.max(0.16, 1 - Math.pow(1 - Math.min(1, t / o.burst), 2)), old = C.clamp((t - o.burst) / (1 - o.burst), 0, 1), top = H * up, half = o.width * S * 0.5, g = o.grain * S;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const v = (py - y) / top; if (v < 0 || v > 1.06) continue; const bend = old * o.drift * S * v, X = x - px - bend;
      // a narrow foot, a full head, a rounded top: the outline of a balloon
      const wide = half * (0.16 + 0.84 * Math.pow(Math.sin(Math.PI * Math.min(1, Math.pow(Math.min(1, v), 0.62) * 0.5 + 0.06)), 1.7)) * (0.45 + 0.55 * up) * (v > 0.72 ? Math.sqrt(Math.max(0, 1 - Math.pow((v - 0.72) / 0.34, 2))) : 1), e = 1 - Math.abs(X) / Math.max(1, wide);
      const n = noise((X + 90) / g, (y + 60 + old * 9) / (g * 0.8), o.seed) * 0.65 + noise((X + 90) / (g * 0.45), (y + 60 + old * 9) / (g * 0.4), o.seed + 9) * 0.35;
      const d = e * 0.95 + (n - 0.5) * 1.5 - old * o.thin * (0.55 + 0.75 * (1 - v)); if (e > -0.15 && d > 0.05) ix[y * w + x] = d > 0.78 + 0.25 * old && !o.faint ? 2 : d > 0.40 ? 1 : 0; }
    return finish(ix, w, h, px, py, FOAM, o.faint ? [70, 110, 150] : [95, 150, 205]); }
  /* the splash of a roll: a low lip of foam either side that opens and breaks */
  function splash(o, i) { const S = 32, w = Math.ceil(o.size * S * 1.7) | 1, h = Math.ceil(o.size * S * 1.25) | 1, px = w >> 1, py = Math.round(h * 0.62), ix = new Int16Array(w * h).fill(-1), t = i / (o.frames - 1), R = o.size * S * (0.30 + 0.42 * t), lip = o.size * S * 0.17 * Math.sin(Math.PI * Math.min(1, 0.25 + t * 0.85));
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const dx = x - px, dy = (y - py) / 0.643, a = Math.atan2(dy, dx), n = Math.sin(a * 3 + o.seed) * 0.5 + Math.sin(a * 7 + o.seed * 2 + t * 2) * 0.32, r = Math.hypot(dx, dy), th = o.size * S * (0.075 - 0.05 * t) * (1 + n * 0.9);
      if (Math.abs(r - R) < th && n > -0.55 + t * 0.95) ix[y * w + x] = Math.abs(r - R) < th * 0.55 ? 2 : 1; }
    for (let k = 0; k < o.drops; k++) { const a = h1(k * 3 + o.seed) * TAU, X = px + Math.cos(a) * R, Y = py + Math.sin(a) * R * 0.643 - lip * (0.5 + 0.9 * h1(k + 40)), r = o.size * S * 0.024 * (1.5 - t) * (0.8 + h1(k + 9)); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (Math.hypot(x - X, (y - Y) * 1.1) < Math.max(1.3, r) && t < 0.85) ix[y * w + x] = 2; }
    return finish(ix, w, h, px, py, FOAM, [120, 185, 235]); }
  /* rings: 2 pixel arcs, solid, opening and breaking up */
  function rings(o, i) { const S = 32, w = Math.ceil(o.size * S * 1.08) | 1, h = Math.ceil(o.size * S * 0.643 * 1.12) | 1, px = w >> 1, py = h >> 1, ix = new Int16Array(w * h).fill(-1), t = i / (o.frames - 1);
    for (const q of o.rings) { const R = o.size * S * 0.5 * C.lerp(q[0], q[1], t); if (R < 3) continue; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const dx = x - px, dy = (y - py) / 0.643, a = Math.atan2(dy, dx), r = Math.hypot(dx, dy), n = Math.sin(a * 3 + q[2]) * 0.6 + Math.sin(a * 5 + q[2] * 3) * 0.4, th = 0.9 + 0.5 * Math.abs(Math.sin(a));
        if (Math.abs(r - R) < th * (o.wide || 1) && n > C.lerp(o.open[0], o.open[1], t)) ix[y * w + x] = o.pale ? (n > 0.55 ? 1 : 0) : (n > 0.5 && t < 0.6 ? 2 : 1); } }
    return finish(ix, w, h, px, py, o.pale ? RIM : FOAM, null); }
  /* a fin's wake: two short arms and a broken tail behind it, drawn in eight headings */
  function wake(o, i, dir) { const S = 32, n = Math.ceil(o.size * S * 2.1) | 1, w = n, h = Math.ceil(n * 0.72) | 1, px = w >> 1, py = h >> 1, ix = new Int16Array(w * h).fill(-1), th = -dir * Math.PI / 4, c = Math.cos(th), s = Math.sin(th), L = o.size * S;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const X = x - px, Y = (py - y) / 0.643, ax = X * c + Y * s, ay = -X * s + Y * c, b = -ay; if (b < -1 || b > L * 0.72) continue; const u = b / L, arm = 1.6 + b * 0.34, k = Math.sin(b * 0.42 * 16 / L * 2 - i * TAU / o.frames);
      if (Math.abs(Math.abs(ax) - arm) < (o.arm || 1.35) + 0.5 * (1 - u) && b > (o.gap || 0) && (u < 0.5 || k > -0.2 + u * 0.7)) ix[y * w + x] = u < (o.bright || 0.35) ? 2 : u < 0.62 ? 1 : 0; }
    return finish(ix, w, h, px, py, FOAM, null); }
  const M = {
    blow_pilot: { draw: blow, frames: 7, ms: 150, height: 1.0, width: 0.8, grain: 0.20, burst: 0.30, drift: 0.12, thin: 1.0, seed: 3, at: 'blowhole', who: 'pilot whale: low, round, soon gone' },
    blow_minke: { draw: blow, frames: 8, ms: 170, height: 2.0, width: 0.95, grain: 0.26, burst: 0.28, drift: 0.20, thin: 1.0, seed: 11, faint: true, at: 'blowhole', who: 'minke: thin and faint, easy to miss' },
    blow_humpback: { draw: blow, frames: 12, ms: 340, height: 2.8, width: 2.3, grain: 0.42, burst: 0.17, drift: 0.6, thin: 1.0, seed: 23, at: 'blowhole', who: 'humpback: wide and bushy, hangs about 4 s' },
    splash_small: { draw: splash, frames: 5, ms: 110, size: 0.9, drops: 0, seed: 1, at: 'fin_foot', who: 'porpoise: hardly a splash at all; a hasty roll only' },
    splash_middle: { draw: splash, frames: 6, ms: 130, size: 2.0, drops: 5, seed: 2, at: 'fin_foot', who: 'pilot whale, minke, a seal slipping in' },
    splash_large: { draw: splash, frames: 7, ms: 170, size: 4.2, drops: 9, seed: 4, at: 'tail_root', who: 'humpback: as the tail goes under' },
    ring_small: { draw: rings, frames: 6, ms: 200, size: 1.8, rings: [[0.25, 0.95, 1], [0.05, 0.6, 4]], open: [-0.7, 0.35], at: 'pivot', who: 'seal head, porpoise roll' },
    ring_large: { draw: rings, frames: 7, ms: 260, size: 5.0, rings: [[0.30, 0.96, 2], [0.12, 0.68, 5]], open: [-0.7, 0.35], wide: 1.4, at: 'pivot', who: 'a whale\'s back' },
    footprint: { draw: rings, frames: 8, ms: 1500, size: 5.6, rings: [[0.62, 0.96, 2], [0.42, 0.72, 0.6], [0.2, 0.44, 5]], open: [-0.25, 0.45], wide: 1.3, pale: true, at: 'flukes', who: 'the smooth patch a tail leaves: humpback; at the minke\'s dive use ring_large' },
    wake_small: { draw: wake, frames: 4, ms: 130, size: 0.8, arm: 0.75, gap: 4, bright: 0, turns: true, at: 'fin_foot', who: 'porpoise fin' },
    wake_large: { draw: wake, frames: 4, ms: 170, size: 2.4, arm: 1.0, gap: 5, bright: 0.25, turns: true, at: 'fin_foot', who: 'a whale\'s fin' },
  };
  root.SeaMarks = { MARKS: M, FOAM, render: (name, frame, dir) => M[name].draw(M[name], frame, dir || 0) };
  if (typeof module !== 'undefined' && module.exports) module.exports = root.SeaMarks;
})(typeof globalThis !== 'undefined' ? globalThis : this);

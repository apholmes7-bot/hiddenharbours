/* Hidden Harbours: SEA MARKS, the small separate sheets an animal leaves on the water. Global SeaMarks.
   Load mammalCore.js first. Every mark is flat steps with hard edges: the blows and splashes use up to three
   flat steps of opacity, everything else is solid. Pivot = the still water line at the point named in `at`. */
(function (root) {
  'use strict';
  const C = root.MammalCore, FOAM = ['#9fbac4', '#c8dce1', '#edf5f7'], SOFT = ['#4c6675', '#648190', '#84a0ac'], SLICK = ['#1d3648'];
  const h1 = (n) => { let x = Math.imul(n ^ 0x9E3779B9, 0x85ebca6b) >>> 0; x ^= x >>> 13; x = Math.imul(x, 0xc2b2ae35) >>> 0; x ^= x >>> 16; return (x >>> 0) / 4294967296; };
  const TAU = Math.PI * 2;
  // bits of foam under `least` pixels are taken away
  function crumbs(ix, w, h, least) { const seen = new Uint8Array(w * h); for (let i = 0; i < w * h; i++) { if (seen[i] || ix[i] < 0) continue; const l = [i]; seen[i] = 1; for (let k = 0; k < l.length; k++) { const x = l[k] % w; for (const d of [x ? -1 : 0, x < w - 1 ? 1 : 0, -w, w]) { const q = l[k] + d; if (d && q >= 0 && q < w * h && !seen[q] && ix[q] >= 0) { seen[q] = 1; l.push(q); } } } if (l.length < least) for (const p of l) ix[p] = -1; } }
  function finish(ix, w, h, px, py, cols, alphas, least) { if (least) crumbs(ix, w, h, least); C.tidy(ix, w, h, null); const rgba = new Uint8ClampedArray(w * h * 4);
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
  /* a splash: a ragged curtain of water thrown up higher on one side than the other, falling back into torn foam */
  function splash(o, i) { const S = 32, z = o.size * S, w = Math.ceil(z * 2.1) | 1, h = Math.ceil(z * 1.75) | 1, px = w >> 1, py = Math.round(h * 0.66), ix = new Int16Array(w * h).fill(-1), t = i / (o.frames - 1), sd = o.seed * 17, g = Math.max(2.6, z * 0.10);
    const up = Math.sin(Math.PI * Math.min(1, 0.22 + t * 0.95)), wob = (a, k) => noise(Math.cos(a) * 1.5 + 9, Math.sin(a) * 1.5 + 9, sd + k), base = z * (0.22 + 0.24 * Math.sqrt(t));
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const dx = x - px, dy = (y - py) / 0.643, a = Math.atan2(dy, dx), r = Math.hypot(dx, dy), R = base * (0.35 + 1.25 * wob(a, 1)), n = noise(x / g + 50, y / (g * 0.72) + 50 - t * 1.5, sd + 2) * 0.62 + noise(x / (g * 0.42) + 50, y / (g * 0.34) + 50, sd + 3) * 0.38;
      // torn foam lying on the water: wide where the water was thrown, thin or missing elsewhere
      const th = z * (0.02 + 0.52 * Math.pow(wob(a, 4), 1.7)) * (1 - 0.30 * t); let d = 1 - Math.abs(r - R) / th + (n - 0.5) * 2.1 - 0.15 - 0.95 * t * t;
      // the curtain: rises off the same ragged ring, leaning out, highest on one side
      const lift = o.lift * z * up * (0.15 + 1.25 * Math.pow(noise(dx / (z * 0.15) + 30, 3, sd + 5), 1.6)) * (1 - 0.55 * Math.min(1, Math.abs(dx - z * 0.10) / (z * 0.55))), foot = Math.abs(dx) < R ? Math.sqrt(R * R - dx * dx) * 0.643 : 0, v = (py - foot * 0.55 - y) / Math.max(1, lift);
      if (Math.abs(dx) < R && v > -0.8 && v < 1) d = Math.max(d, 0.85 - 0.75 * Math.max(0, v) - 1.5 * Math.max(0, -v) + (n - 0.5) * 2.3 - 0.95 * t - 0.5 * t * t);
      if (d > 0.12) ix[y * w + x] = d > 0.95 ? 2 : d > 0.52 ? 1 : 0; }
    return finish(ix, w, h, px, py, FOAM, [95, 150, 205], o.size > 3 ? 14 : 6); }
  /* rings: 2 pixel arcs, solid, opening and breaking up */
  function rings(o, i) { const S = 32, w = Math.ceil(o.size * S * 1.08) | 1, h = Math.ceil(o.size * S * 0.643 * 1.12) | 1, px = w >> 1, py = h >> 1, ix = new Int16Array(w * h).fill(-1), t = i / (o.frames - 1);
    for (const q of o.rings) { const R = o.size * S * 0.5 * C.lerp(q[0], q[1], t); if (R < 3) continue; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const dx = x - px, dy = (y - py) / 0.643, a = Math.atan2(dy, dx), r = Math.hypot(dx, dy), n = Math.sin(a * 3 + q[2]) * 0.6 + Math.sin(a * 5 + q[2] * 3) * 0.4, th = 0.9 + 0.5 * Math.abs(Math.sin(a));
        if (Math.abs(r - R) < th * (o.wide || 1) && n > C.lerp(o.open[0], o.open[1], t)) ix[y * w + x] = n > 0.5 && t < 0.6 ? 2 : 1; } }
    return finish(ix, w, h, px, py, FOAM, null); }
  /* the slick a tail leaves: water pressed smooth, one low patch with a soft-lobed edge that spreads, then draws in */
  function slick(o, i) { const S = 32, w = Math.ceil(o.size * S * 1.12) | 1, h = Math.ceil(o.size * S * 0.643 * 1.14) | 1, px = w >> 1, py = h >> 1, ix = new Int16Array(w * h).fill(-1), t = i / (o.frames - 1), R = o.size * S * 0.5 * (0.60 + 0.34 * C.smooth(0, 0.45, t)) * (1 - 0.42 * C.smooth(0.55, 1, t));
    const edge = (a, k) => 1 - 0.24 * noise(Math.cos(a) * 1.6 + 7, Math.sin(a) * 1.6 + 7 + t * 0.5, 61 + k) - 0.10 * (1 + Math.sin(3 * a + 1.1 + t)) - 0.05 * (1 + Math.sin(5 * a + 0.4 - t)) - 0.10 * Math.pow(Math.cos(a - 0.5), 2);
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const dx = x - px, dy = (y - py) / 0.643, r = Math.hypot(dx, dy) / R; const q = r / edge(Math.atan2(dy, dx), 0); if (q < 1) ix[y * w + x] = 0; }
    return finish(ix, w, h, px, py, SLICK, null); }
  /* a fin's wake, in eight headings: water curls off both sides of the fin and is left behind as short torn bits of
     foam, never two straight lines. The bits drift back from frame to frame and the last frame runs into the first. */
  function wake(o, i, dir) { const S = 32, n = Math.ceil(o.size * S * 2.1) | 1, w = n, h = Math.ceil(n * 0.72) | 1, px = w >> 1, py = h >> 1, ix = new Int16Array(w * h).fill(-1), th = -dir * Math.PI / 4, c = Math.cos(th), s = Math.sin(th), L = o.size * S, ph = i * TAU / o.frames;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const X = x - px, Y = (py - y) / 0.643, ax = X * c + Y * s, b = X * s - Y * c, u = b / (L * 0.86); if (u < 0 || u > 1) continue; const e = ax < 0 ? 0 : 1;
      // two or three long shreds a side, each thick in the middle and drawn out thin at both ends; the far side is the weaker
      const at = L * (0.03 + 0.27 * (1 - Math.exp(-u * 2.4))) + L * 0.03 * Math.sin(u * 6 + e * 2.3), k = ((u * o.bits * (e ? 1 : 0.84) - i / o.frames + e * 0.45) % 1 + 1) % 1, len = 0.80 - 0.42 * u, v = k / len; if (v > 1) continue;
      const fat = o.arm * (1.15 - 0.6 * u) * Math.pow(Math.sin(Math.PI * v), 0.7), off = Math.abs(Math.abs(ax) - at - L * 0.02 * Math.sin(v * Math.PI)) * 0.92;
      if (off < fat) ix[y * w + x] = u < 0.30 && off < fat * 0.5 ? 2 : u < 0.62 ? 1 : 0; }
    return finish(ix, w, h, px, py, SOFT, null, 4); }
  const M = {
    blow_pilot: { draw: blow, frames: 7, ms: 150, height: 1.0, width: 0.8, grain: 0.20, burst: 0.30, drift: 0.12, thin: 1.0, seed: 3, at: 'blowhole', who: 'pilot whale: low, round, soon gone' },
    blow_minke: { draw: blow, frames: 8, ms: 170, height: 2.0, width: 0.95, grain: 0.26, burst: 0.28, drift: 0.20, thin: 1.0, seed: 11, faint: true, at: 'blowhole', who: 'minke: thin and faint, easy to miss' },
    blow_humpback: { draw: blow, frames: 12, ms: 340, height: 2.8, width: 2.3, grain: 0.42, burst: 0.17, drift: 0.6, thin: 1.0, seed: 23, at: 'blowhole', who: 'humpback: wide and bushy, hangs about 4 s' },
    splash_small: { draw: splash, frames: 5, ms: 110, size: 0.9, lift: 0.28, seed: 1, at: 'fin_foot', who: 'porpoise: hardly a splash at all; a hasty roll only' },
    splash_middle: { draw: splash, frames: 6, ms: 130, size: 2.0, lift: 0.40, seed: 2, at: 'fin_foot', who: 'pilot whale, minke, a seal slipping in' },
    splash_large: { draw: splash, frames: 7, ms: 170, size: 4.2, lift: 0.50, seed: 4, at: 'tail_root', who: 'humpback: as the tail goes under' },
    ring_small: { draw: rings, frames: 6, ms: 200, size: 1.8, rings: [[0.25, 0.95, 1], [0.05, 0.6, 4]], open: [-0.7, 0.35], at: 'pivot', who: 'seal head, porpoise roll' },
    ring_large: { draw: rings, frames: 7, ms: 260, size: 5.0, rings: [[0.30, 0.96, 2], [0.12, 0.68, 5]], open: [-0.7, 0.35], wide: 1.4, at: 'pivot', who: 'a whale\'s back' },
    footprint: { draw: slick, frames: 8, ms: 1500, size: 5.6, at: 'flukes', who: 'the smooth patch a tail leaves: humpback; at the minke\'s dive use ring_large' },
    wake_small: { draw: wake, frames: 4, ms: 130, size: 0.8, arm: 1.25, bits: 1.6, turns: true, at: 'fin_foot', who: 'porpoise fin' },
    wake_large: { draw: wake, frames: 4, ms: 170, size: 2.2, arm: 2.3, bits: 2.2, turns: true, at: 'fin_foot', who: 'a whale\'s fin' },
  };
  root.SeaMarks = { MARKS: M, FOAM, render: (name, frame, dir) => M[name].draw(M[name], frame, dir || 0) };
  if (typeof module !== 'undefined' && module.exports) module.exports = root.SeaMarks;
})(typeof globalThis !== 'undefined' ? globalThis : this);

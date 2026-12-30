/* FINFISH rig 1: ten fish with a body, a tail and a fin list of their own.
   Load order: fishIsoRig2.js, coastSpeciesRig.js, this file. It edits neither: it wraps FishIso2.render,
   FishIso2.renderPlate and FishIso2.mouth for the ten species below and leaves every other call, and every other
   species, to the rigs before it. render(dir, {look:'world'}) still draws the old fish.

   A FISH IS A LIST. Everything is a fraction of T, the drawn length from the snout to the tail's tip:
     s   0 at the snout, 1 at the tail's tip          v   +1 the back's edge, 0 the middle, -1 the belly's edge
     top / bot / wf   the outline above and below the axis, and the body's thickness as a share of its depth
     root, tail       where the tail fin starts, and its trailing edge from the upper tip to the lower one
     fins             [name, from s, to s, [heights], lean back]
     pec / pel        the two pairs: side fins behind the gill cover, lower fins
     mark(s,v,c)      what is painted where: a material's name, or null for the plain bands
   T is today's own length (SPECIES.len and .girth, which stay untouched), so no fish changes size.

   A flatfish is built like the others and lies on its blind side: the pose rolls it a quarter turn, right side up.
   Winter flounder is right-eyed, so with its head to the left its back edge is at the bottom of the picture.

   Tones: the fish rig's own law. step = round(light * GAIN + BIAS + tone) + off, on a five-step ramp.
   No dither, no speckle, no keyline. A pixel is covered when enough of its 4 x 4 samples are, and takes the
   commonest tone among them, so thin tails hold together at 32 px = 1 m and no picture is ever scaled. */
(function (root) {
  const F0 = root.FishIso2;
  if (!F0) throw new Error('finfishRig1: fishIsoRig2.js must load first');
  if (!F0.SPECIES.cunner) throw new Error('finfishRig1: coastSpeciesRig.js must load first');
  const DEG = Math.PI / 180, S0 = 32, W0 = F0.W, H0 = F0.H, CX0 = F0.pivot.x, CY0 = F0.pivot.y, HPI = Math.PI / 2;
  const GAIN = 3.0, BIAS = 2.7, OFF = -2, EDGE = 1.0;      // EDGE 1 m: no inner edge line is ever drawn
  const LN = (() => { const v = [-0.42, 0.72, 0.52], m = Math.hypot(...v); return v.map(c => c / m); })();
  const clamp = (v, a, b) => Math.max(a, Math.min(b, v)), mod = (a, n) => ((a % n) + n) % n;
  const rgb = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];
  const hex = (c) => '#' + c.map(v => clamp(Math.round(v), 0, 255).toString(16).padStart(2, '0')).join('');
  // a ramp: two steps down (cooler), the base, two steps up (warmer)
  const ramp = (h, soft) => { const c = rgb(h), k = soft || 1;
    const dn = (f, t) => hex([c[0] * (1 - f * k), c[1] * (1 - f * k * 0.93), c[2] * (1 - f * k * 0.82)]);
    const up = (f) => hex([c[0] + (255 - c[0]) * f * k, c[1] + (250 - c[1]) * f * k, c[2] + (235 - c[2]) * f * k * 0.9]);
    return [dn(0.34), dn(0.17), h, up(0.12), up(0.24)]; };

  // smooth curve through points (monotone cubic: it never overshoots a point)
  const curve = (P) => { const n = P.length, d = [], m = [];
    for (let i = 0; i < n - 1; i++) d.push((P[i + 1][1] - P[i][1]) / (P[i + 1][0] - P[i][0]));
    for (let i = 0; i < n; i++) m.push(i === 0 ? d[0] : i === n - 1 ? d[n - 2] : d[i - 1] * d[i] <= 0 ? 0 : 2 * d[i - 1] * d[i] / (d[i - 1] + d[i]));
    return (x) => { if (x <= P[0][0]) return P[0][1]; if (x >= P[n - 1][0]) return P[n - 1][1];
      let k = 0; while (x > P[k + 1][0]) k++; const h = P[k + 1][0] - P[k][0], t = (x - P[k][0]) / h, u = t * t, w = u * t;
      return (2 * w - 3 * u + 1) * P[k][1] + (w - 2 * u + t) * h * m[k] + (3 * u - 2 * w) * P[k + 1][1] + (w - u) * h * m[k + 1]; }; };
  const inBlob = (L, n, s, v, c, min) => { if (c.TP < 14 && !c.flat && v > 0) return false; /* a very small fish keeps its back plain */ for (let i = 0; i < Math.min(n, L.length); i++) { const b = L[i], rs = Math.max(b[2], min / c.TP);
      const rv = Math.max(b[3], min / c.hp(b[0])), a = (s - b[0]) / rs, e = (v - b[1]) / rv; if (a * a + e * e <= 1) return true; } return false; };
  // a line along the body at height f(s), at least one pixel wide
  const onLine = (f, s, v, c, w) => Math.abs(v - f(s)) <= Math.max(w, 0.52 / c.hp(s));

  // ---- the ten ----------------------------------------------------------------------------------------------
  // wet: the same fish under water, cooler, its back and its side held apart (chosen against the six sea colours)
  const FISH = {
    cod: {
      top: [[0, 0.004], [0.02, 0.030], [0.06, 0.052], [0.12, 0.076], [0.20, 0.100], [0.29, 0.116], [0.40, 0.110], [0.52, 0.088], [0.66, 0.056], [0.78, 0.032], [0.87, 0.024]],
      bot: [[0, 0.022], [0.02, 0.040], [0.06, 0.058], [0.12, 0.078], [0.20, 0.098], [0.30, 0.114], [0.40, 0.112], [0.52, 0.088], [0.66, 0.054], [0.78, 0.030], [0.87, 0.023]],
      wf: 0.74, root: 0.87, tail: [[0.915, 0.056], [0.965, 0.088], [0.993, 0.092], [0.999, 0.046], [0.994, 0], [0.999, -0.046], [0.993, -0.092], [0.965, -0.088], [0.915, -0.056]],
      fins: [['dorsal1', 0.27, 0.41, [0.010, 0.074, 0.058, 0.006], 0.55], ['dorsal2', 0.43, 0.62, [0.010, 0.062, 0.044, 0.008], 0.55], ['dorsal3', 0.64, 0.80, [0.010, 0.056, 0.042, 0.010], 0.55],
             ['anal1', 0.47, 0.62, [0.010, 0.056, 0.042, 0.008], 0.5], ['anal2', 0.645, 0.80, [0.010, 0.050, 0.038, 0.010], 0.5]],
      pec: { s: 0.265, v: -0.12, len: 0.115, w: 0.046, dip: 0.10 }, pel: { s: 0.215, v: -0.86, len: 0.085, w: 0.026, dip: 0.62 },
      barbel: { s: 0.045, len: 0.040 }, eye: [0.085, 0.42, 0.0165], gill: 0.215, mouth: [0.002, -0.10, 0.078, -0.42],
      col: { back: '#695f36', side: '#97895a', belly: '#d8d0ac', fin: '#4f4526', spot: '#5a4c28', line: '#d3c995', gill: '#7a6d42', mouth: '#4c4024', pec: '#6a5e36', barbel: '#d9cfa4', iris: '#cdb769' },
      wet: { back: '#403a22', side: '#aeb18e', belly: '#d6dcc8', fin: '#4c4326', pec: '#6d6440', spot: '#3a321a', line: '#dbe0c4' },
      bk: 0.50, bl: -0.52,
      line: curve([[0.21, 0.62], [0.32, 0.66], [0.42, 0.52], [0.54, 0.16], [0.66, 0.02], [0.87, 0]]),
      spots: [[0.36, 0.20, 0.019, 0.13], [0.50, -0.10, 0.017, 0.15], [0.28, 0.24, 0.016, 0.12], [0.43, -0.14, 0.016, 0.13], [0.60, -0.26, 0.015, 0.18], [0.57, 0.40, 0.016, 0.18],
              [0.37, -0.22, 0.014, 0.11], [0.68, 0.34, 0.013, 0.22], [0.47, 0.18, 0.014, 0.12], [0.30, -0.02, 0.013, 0.10], [0.74, -0.34, 0.012, 0.22], [0.14, 0.02, 0.013, 0.13], [0.17, 0.40, 0.014, 0.13], [0.33, 0.86, 0.022, 0.09], [0.52, 0.82, 0.022, 0.10], [0.70, 0.78, 0.018, 0.14], [0.21, 0.80, 0.018, 0.10]],
      mark(s, v, c) { if (s > 0.21 && s < 0.87 && c.hp(s) > 1.5 && onLine(this.line, s, v, c, 0.05)) return 'line';
        const n = c.TP < 16 ? 0 : c.TP < 24 ? 1 : c.TP < 60 ? 2 : c.TP < 100 ? 6 : 17; return inBlob(this.spots, n, s, v, c, 1.05) ? 'spot' : null; },
    },
    flounder: {
      flat: true,                                             // top = the back's edge, bot = the belly's edge
      top: [[0, 0.014], [0.02, 0.046], [0.06, 0.088], [0.12, 0.132], [0.21, 0.172], [0.33, 0.196], [0.46, 0.194], [0.58, 0.168], [0.70, 0.114], [0.79, 0.058], [0.85, 0.042]],
      bot: [[0, 0.016], [0.02, 0.040], [0.06, 0.076], [0.12, 0.124], [0.21, 0.170], [0.33, 0.196], [0.46, 0.194], [0.58, 0.168], [0.70, 0.114], [0.79, 0.058], [0.85, 0.042]],
      wf: 0.20, root: 0.85, tail: [[0.90, 0.066], [0.955, 0.088], [0.988, 0.060], [1.0, 0], [0.988, -0.060], [0.955, -0.088], [0.90, -0.066]],
      fins: [['dorsal', 0.055, 0.815, [0.010, 0.034, 0.050, 0.060, 0.066, 0.066, 0.056, 0.022], 0.35], ['anal', 0.26, 0.815, [0.016, 0.052, 0.066, 0.068, 0.058, 0.022], 0.35]],
      pec: { s: 0.265, v: 0.02, len: 0.090, w: 0.030, dip: 0.05 }, pel: { s: 0.205, v: -0.93, len: 0.060, w: 0.024, dip: 0.55 },
      eyes: [[0.098, 0.60, 0.018], [0.088, 0.10, 0.018]], gill: 0.215, mouth: [0.000, -0.20, 0.040, -0.46],
      col: { back: '#64502f', side: '#806a42', belly: '#e2dac6', fin: '#a08a5c', spot: '#463619', line: '#5a4727', gill: '#5a4727', mouth: '#38290f', iris: '#c9a95c', pec: '#b59f6c' },
      wet: { back: '#443c24', side: '#85784c', belly: '#d6dcc8', fin: '#b4ad84', spot: '#332a14', line: '#332a14', pec: '#443c24' },
      bk: 2, bl: -2,
      line: curve([[0.215, 0.20], [0.27, 0.10], [0.36, 0], [0.84, 0]]),
      spots: [[0.33, 0.52, 0.036, 0.19], [0.52, -0.46, 0.036, 0.21], [0.56, 0.52, 0.030, 0.20], [0.35, -0.52, 0.032, 0.18], [0.69, 0.02, 0.022, 0.24], [0.44, 0.24, 0.022, 0.12], [0.45, -0.18, 0.020, 0.11],
              [0.22, 0.66, 0.022, 0.15], [0.24, -0.60, 0.022, 0.15], [0.66, -0.58, 0.022, 0.24], [0.44, 0.78, 0.026, 0.12], [0.44, -0.78, 0.026, 0.12], [0.61, 0.16, 0.018, 0.13], [0.30, 0.16, 0.016, 0.10], [0.28, -0.24, 0.018, 0.11], [0.74, 0.52, 0.018, 0.30], [0.58, -0.14, 0.016, 0.12]],
      mark(s, v, c, side) { if (side < 0) return 'belly';
        if (c.TP > 60 && s > 0.215 && s < 0.85 && onLine(this.line, s, v, c, 0.02)) return 'line';
        const n = c.TP < 12 ? 2 : c.TP < 24 ? 3 : c.TP < 60 ? 6 : 17; return inBlob(this.spots, n, s, v, c, 1.05) ? 'spot' : Math.abs(v) > 0.80 ? 'back' : 'side'; },
    },
    haddock: {
      top: [[0, 0.004], [0.02, 0.024], [0.06, 0.046], [0.12, 0.072], [0.20, 0.098], [0.27, 0.108], [0.38, 0.100], [0.52, 0.076], [0.66, 0.048], [0.78, 0.026], [0.87, 0.019]],
      bot: [[0, 0.020], [0.02, 0.034], [0.06, 0.050], [0.12, 0.068], [0.20, 0.086], [0.30, 0.100], [0.40, 0.098], [0.52, 0.074], [0.66, 0.045], [0.78, 0.025], [0.87, 0.018]],
      wf: 0.68, root: 0.87, tail: [[0.985, 0.104], [1.0, 0.108], [0.975, 0.050], [0.955, 0], [0.975, -0.050], [1.0, -0.108], [0.985, -0.104]],
      fins: [['dorsal1', 0.27, 0.40, [0.020, 0.138, 0.048, 0.006], 0.42], ['dorsal2', 0.425, 0.62, [0.012, 0.064, 0.040, 0.008], 0.55], ['dorsal3', 0.64, 0.80, [0.010, 0.050, 0.034, 0.008], 0.55],
             ['anal1', 0.46, 0.62, [0.010, 0.054, 0.036, 0.008], 0.5], ['anal2', 0.645, 0.80, [0.010, 0.046, 0.032, 0.008], 0.5]],
      pec: { s: 0.255, v: -0.26, len: 0.105, w: 0.040, dip: 0.08 }, pel: { s: 0.205, v: -0.86, len: 0.075, w: 0.024, dip: 0.62 },
      barbel: { s: 0.045, len: 0.018 }, eye: [0.085, 0.40, 0.0185], gill: 0.205, mouth: [0.004, -0.14, 0.060, -0.44],
      col: { back: '#5b5568', side: '#a3a3ad', belly: '#dfdfda', fin: '#3d3946', pec: '#6f6b7c', spot: '#25222c', line: '#25222c', gill: '#7f7e8a', mouth: '#45414e', barbel: '#cfcfca', iris: '#c9c6b0' },
      wet: { back: '#68566e', side: '#cfd3d6', belly: '#e2e6e2', fin: '#5c4a60', pec: '#8d8398', spot: '#43323f', line: '#43323f' },
      bk: 0.48, bl: -0.50,
      line: curve([[0.21, 0.60], [0.32, 0.56], [0.48, 0.34], [0.64, 0.10], [0.87, 0]]),
      spots: [[0.325, 0.10, 0.027, 0.24]],
      mark(s, v, c) { if (inBlob(this.spots, 1, s, v, c, 1.15)) return 'spot';
        return s > 0.21 && s < 0.87 && c.hp(s) > 1.2 && onLine(this.line, s, v, c, 0.045) ? 'line' : null; },
    },
    mackerel: {
      top: [[0, 0.002], [0.03, 0.022], [0.08, 0.042], [0.16, 0.062], [0.28, 0.080], [0.40, 0.084], [0.54, 0.074], [0.68, 0.048], [0.80, 0.022], [0.89, 0.010]],
      bot: [[0, 0.006], [0.03, 0.026], [0.08, 0.044], [0.16, 0.062], [0.28, 0.080], [0.40, 0.084], [0.54, 0.074], [0.68, 0.046], [0.80, 0.020], [0.89, 0.010]],
      wf: 0.78, root: 0.89, tail: [[0.985, 0.100], [1.0, 0.106], [0.950, 0.046], [0.918, 0], [0.950, -0.046], [1.0, -0.106], [0.985, -0.100]],
      fins: [['dorsal1', 0.29, 0.42, [0.010, 0.064, 0.036, 0.004], 0.45], ['dorsal2', 0.60, 0.69, [0.006, 0.042, 0.018, 0.006], 0.45], ['anal1', 0.62, 0.70, [0.006, 0.040, 0.016, 0.006], 0.45]],
      finlets: { from: 0.715, to: 0.865, n: 5, h: 0.026 },
      pec: { s: 0.235, v: -0.06, len: 0.080, w: 0.030, dip: 0.02 }, pel: { s: 0.275, v: -0.90, len: 0.060, w: 0.022, dip: 0.40 },
      eye: [0.075, 0.22, 0.0150], gill: 0.200, mouth: [0.000, 0.02, 0.070, -0.24],
      col: { back: '#3c7f78', side: '#b9ccc8', belly: '#e6ebe6', fin: '#7c8f92', pec: '#3a4d50', tail: '#3a4d50', spot: '#17302e', line: '#7f9d9a', gill: '#8ea9a5', mouth: '#33514e', iris: '#d8d3a8' },
      wet: { back: '#6db9b6', side: '#cbdcda', belly: '#e2ece8', fin: '#1c2c22', spot: '#16281f', line: '#cbdcda' },
      bk: 0.22, bl: -0.45,
      mark(s, v, c) { if (s < 0.17 || s > 0.885 || v < 0.16) return null;
        const n = clamp(Math.floor(c.TP * 0.70 / (c.TP > 60 ? 4.6 : 4.0)), 2, 24), p = (s - 0.17) / 0.715 * n + 0.30 * Math.sin(v * 5.2) * (c.TP > 60 ? 1 : 0.4);
        return p - Math.floor(p) < 0.50 ? 'spot' : null; },
    },
    pollock: {
      top: [[0, -0.010], [0.02, 0.012], [0.06, 0.034], [0.12, 0.062], [0.20, 0.090], [0.30, 0.108], [0.40, 0.106], [0.54, 0.080], [0.68, 0.048], [0.79, 0.026], [0.87, 0.019]],
      bot: [[0, 0.018], [0.02, 0.034], [0.06, 0.054], [0.12, 0.076], [0.20, 0.098], [0.30, 0.114], [0.40, 0.112], [0.54, 0.084], [0.68, 0.048], [0.79, 0.026], [0.87, 0.019]],
      wf: 0.70, root: 0.87, tail: [[0.980, 0.108], [1.0, 0.116], [0.962, 0.052], [0.930, 0], [0.962, -0.052], [1.0, -0.116], [0.980, -0.108]],
      fins: [['dorsal1', 0.30, 0.42, [0.010, 0.060, 0.032, 0.006], 0.5], ['dorsal2', 0.435, 0.64, [0.010, 0.058, 0.034, 0.008], 0.5], ['dorsal3', 0.655, 0.80, [0.010, 0.044, 0.028, 0.008], 0.5],
             ['anal1', 0.42, 0.64, [0.010, 0.056, 0.036, 0.008], 0.5], ['anal2', 0.655, 0.80, [0.010, 0.044, 0.028, 0.008], 0.5]],
      pec: { s: 0.250, v: 0.02, len: 0.100, w: 0.034, dip: 0.02 }, pel: { s: 0.215, v: -0.90, len: 0.050, w: 0.020, dip: 0.55 },
      eye: [0.085, 0.36, 0.0160], gill: 0.215, mouth: [-0.002, 0.30, 0.074, -0.16],
      col: { back: '#36472f', side: '#87937a', belly: '#d5d9ca', fin: '#29331f', pec: '#4c593d', spot: '#2a3824', line: '#d9dcc6', gill: '#66735b', mouth: '#2b3626', iris: '#c8c49a' },
      wet: { back: '#1a2b14', side: '#aebb98', belly: '#dce2d2', fin: '#2a3517', spot: '#1a2b14', line: '#e6ecd4' },
      bk: 0.34, bl: -0.55,
      line: curve([[0.21, 0.30], [0.40, 0.22], [0.64, 0.08], [0.87, 0]]),
      mark(s, v, c) { return s > 0.21 && s < 0.87 && c.hp(s) > 1.2 && onLine(this.line, s, v, c, 0.05) ? 'line' : null; },
    },
    bass: {
      top: [[0, -0.004], [0.02, 0.014], [0.06, 0.032], [0.12, 0.058], [0.20, 0.090], [0.30, 0.118], [0.40, 0.124], [0.54, 0.104], [0.68, 0.068], [0.79, 0.042], [0.875, 0.036]],
      bot: [[0, 0.016], [0.02, 0.034], [0.06, 0.054], [0.12, 0.078], [0.20, 0.102], [0.30, 0.118], [0.42, 0.122], [0.54, 0.106], [0.68, 0.068], [0.79, 0.040], [0.875, 0.034]],
      wf: 0.66, root: 0.875, tail: [[0.975, 0.112], [1.0, 0.118], [0.976, 0.055], [0.960, 0], [0.976, -0.055], [1.0, -0.118], [0.975, -0.112]],
      fins: [['dorsal1', 0.32, 0.50, [0.016, 0.074, 0.062, 0.006], 0.35], ['dorsal2', 0.535, 0.69, [0.020, 0.076, 0.044, 0.014], 0.45], ['anal1', 0.60, 0.72, [0.018, 0.070, 0.038, 0.012], 0.45]],
      pec: { s: 0.255, v: -0.28, len: 0.095, w: 0.040, dip: 0.10 }, pel: { s: 0.300, v: -0.90, len: 0.080, w: 0.030, dip: 0.42 },
      eye: [0.085, 0.36, 0.0140], gill: 0.235, mouth: [-0.002, 0.18, 0.090, -0.22],
      col: { back: '#46584c', side: '#b4c0ba', belly: '#e4e9e2', fin: '#33413b', pec: '#d2d6bf', spot: '#2c3835', line: '#2c3835', gill: '#8a9891', mouth: '#36433e', iris: '#d9cd92' },
      wet: { back: '#28391d', side: '#ced8ce', belly: '#e4ebe2', fin: '#39402a', spot: '#1f2a18', line: '#1f2a18' },
      bk: 0.62, bl: -0.80,
      mark(s, v, c) { if (s < 0.235 || s > 0.872) return null;
        // seven stripes; where the body narrows and two would touch, every other one ends, so those left stay apart
        const pitch = 0.200, h = c.hp(s); let step = 1; while (pitch * step * h < 2.7 && step < 8) step *= 2;
        if (c.TP < 60) { const gap = c.TP > 36 && c.TP < 43 ? 2.95 : 2.12, m = Math.round((v * h - 0.15) / gap), at = (0.15 + m * gap) / h; return Math.abs(at) < 0.72 && Math.abs(v - at) * h < 0.52 ? 'line' : null; }     // small: whole pixels apart (the icon, 40 px, wider)
        for (let k = 0; k < 7; k++) if ((k - 3) % step === 0 && Math.abs(v - (0.64 - pitch * k)) < Math.max(0.05, 0.50 / h)) return 'line';
        return null; },
    },
    herring: {
      top: [[0, -0.004], [0.02, 0.012], [0.06, 0.030], [0.14, 0.056], [0.26, 0.078], [0.40, 0.086], [0.54, 0.074], [0.68, 0.050], [0.79, 0.030], [0.865, 0.024]],
      bot: [[0, 0.014], [0.02, 0.030], [0.06, 0.052], [0.14, 0.082], [0.26, 0.112], [0.40, 0.124], [0.54, 0.106], [0.68, 0.066], [0.79, 0.032], [0.865, 0.024]],
      wf: 0.50, root: 0.865, tail: [[0.980, 0.098], [1.0, 0.106], [0.944, 0.046], [0.902, 0], [0.944, -0.046], [1.0, -0.106], [0.980, -0.098]],
      fins: [['dorsal1', 0.43, 0.55, [0.010, 0.066, 0.034, 0.010], 0.45], ['anal1', 0.685, 0.80, [0.008, 0.030, 0.020, 0.010], 0.4]],
      pec: { s: 0.220, v: -0.62, len: 0.080, w: 0.028, dip: 0.10 }, pel: { s: 0.480, v: -0.94, len: 0.050, w: 0.022, dip: 0.45 },
      eye: [0.080, 0.22, 0.0200], gill: 0.195, mouth: [-0.002, 0.42, 0.045, -0.08],
      col: { back: '#3a6480', side: '#b9cad0', belly: '#e9efee', fin: '#71868f', spot: '#2e4d61', line: '#d6e2e4', gill: '#8fa5ad', mouth: '#3f5662', iris: '#e4e2c0' },
      wet: { back: '#3a86b4', side: '#cfe0e4', belly: '#e6f0f0', fin: '#bfd8de', spot: '#3a86b4', line: '#cfe0e4' },
      bk: 0.42, bl: -0.45, flash: true,
      mark() { return null; },
    },
    smelt: {
      top: [[0, -0.004], [0.03, 0.014], [0.08, 0.030], [0.16, 0.046], [0.30, 0.060], [0.44, 0.064], [0.58, 0.054], [0.70, 0.040], [0.80, 0.028], [0.87, 0.023]],
      bot: [[0, 0.012], [0.03, 0.030], [0.08, 0.046], [0.16, 0.058], [0.30, 0.070], [0.44, 0.074], [0.58, 0.064], [0.70, 0.044], [0.80, 0.028], [0.87, 0.022]],
      wf: 0.62, root: 0.87, tail: [[0.980, 0.084], [1.0, 0.092], [0.950, 0.042], [0.915, 0], [0.950, -0.042], [1.0, -0.092], [0.980, -0.084]],
      fins: [['dorsal1', 0.44, 0.54, [0.010, 0.070, 0.030, 0.006], 0.45], ['adipose', 0.735, 0.765, [0.006, 0.022, 0.016], 0.9], ['anal1', 0.625, 0.765, [0.010, 0.046, 0.024, 0.008], 0.4]],
      pec: { s: 0.225, v: -0.55, len: 0.080, w: 0.026, dip: 0.12 }, pel: { s: 0.455, v: -0.92, len: 0.062, w: 0.022, dip: 0.42 },
      eye: [0.085, 0.26, 0.0165], gill: 0.205, mouth: [-0.002, 0.40, 0.085, -0.16],
      col: { back: '#7c9468', side: '#c9d6d2', belly: '#ecefe8', fin: '#768a6c', spot: '#5d7650', line: '#f1f6f8', gill: '#a3b4ac', mouth: '#5a6e54', iris: '#e2e0bd' },
      wet: { back: '#253c10', side: '#d5e2de', belly: '#e6eeea', fin: '#cfe0d2', spot: '#253c10', line: '#eef6f6' },
      bk: 0.46, bl: -0.50, flash: true,
      mark(s, v, c) { return c.TP > 30 && s > 0.20 && s < 0.88 && v > 0.02 && v < 0.32 ? 'line' : null; },
    },
    tomcod: {
      top: [[0, 0.004], [0.02, 0.024], [0.06, 0.044], [0.12, 0.064], [0.20, 0.082], [0.30, 0.092], [0.42, 0.088], [0.56, 0.068], [0.68, 0.046], [0.78, 0.032], [0.86, 0.028]],
      bot: [[0, 0.018], [0.02, 0.032], [0.06, 0.048], [0.12, 0.066], [0.20, 0.084], [0.32, 0.100], [0.44, 0.096], [0.56, 0.072], [0.68, 0.046], [0.78, 0.031], [0.86, 0.027]],
      wf: 0.74, root: 0.86, tail: [[0.930, 0.070], [0.970, 0.066], [0.992, 0.040], [1.0, 0], [0.992, -0.040], [0.970, -0.066], [0.930, -0.070]],
      fins: [['dorsal1', 0.29, 0.41, [0.010, 0.066, 0.046, 0.006], 0.5], ['dorsal2', 0.44, 0.62, [0.010, 0.052, 0.046, 0.010], 0.45], ['dorsal3', 0.645, 0.80, [0.010, 0.048, 0.044, 0.012], 0.45],
             ['anal1', 0.45, 0.62, [0.010, 0.050, 0.044, 0.010], 0.45], ['anal2', 0.645, 0.80, [0.010, 0.044, 0.040, 0.012], 0.45]],
      pec: { s: 0.255, v: -0.14, len: 0.105, w: 0.040, dip: 0.08 }, pel: { s: 0.200, v: -0.88, len: 0.125, w: 0.016, dip: 0.46 },
      barbel: { s: 0.045, len: 0.026 }, eye: [0.085, 0.42, 0.0150], gill: 0.205, mouth: [0.004, -0.10, 0.068, -0.42],
      col: { back: '#54482a', side: '#8f7f4c', belly: '#d3c792', fin: '#3a2e16', spot: '#3d3119', line: '#bfb07a', gill: '#6d5f38', mouth: '#3f3419', barbel: '#d9cc98', iris: '#c9b36a' },
      wet: { back: '#4b371a', side: '#c2ad72', belly: '#e0d8b4', fin: '#5a4322', spot: '#402c12', line: '#d8cc98' },
      bk: 0.36, bl: -0.52,
      spots: [[0.30, 0.16, 0.026, 0.24], [0.52, 0.02, 0.026, 0.26], [0.42, -0.22, 0.022, 0.20], [0.64, 0.14, 0.020, 0.28], [0.40, 0.30, 0.020, 0.18], [0.74, -0.12, 0.018, 0.34], [0.32, -0.28, 0.016, 0.16], [0.55, -0.36, 0.016, 0.22], [0.15, 0.10, 0.018, 0.18], [0.58, 0.36, 0.018, 0.22], [0.47, 0.44, 0.016, 0.16], [0.68, -0.24, 0.014, 0.24]],
      mark(s, v, c) { const n = c.TP < 7.6 ? 0 : c.TP < 9 ? 1 : c.TP < 14 ? 2 : c.TP < 60 ? 5 : 12; return inBlob(this.spots, n, s, v, c, 1.1) ? 'spot' : null; },
    },
    cunner: {
      top: [[0, 0.018], [0.015, 0.042], [0.05, 0.070], [0.11, 0.102], [0.20, 0.132], [0.32, 0.146], [0.46, 0.136], [0.60, 0.108], [0.72, 0.076], [0.80, 0.062], [0.85, 0.060]],
      bot: [[0, 0.020], [0.015, 0.044], [0.05, 0.066], [0.11, 0.090], [0.20, 0.116], [0.32, 0.134], [0.46, 0.134], [0.60, 0.108], [0.72, 0.074], [0.80, 0.060], [0.85, 0.058]],
      wf: 0.50, root: 0.85, tail: [[0.930, 0.086], [0.972, 0.084], [0.992, 0.048], [1.0, 0], [0.992, -0.048], [0.972, -0.084], [0.930, -0.086]],
      fins: [['dorsal', 0.225, 0.79, [0.016, 0.040, 0.046, 0.046, 0.050, 0.072, 0.066, 0.020], 0.35], ['anal1', 0.565, 0.79, [0.016, 0.046, 0.064, 0.056, 0.018], 0.4]],
      pec: { s: 0.250, v: -0.22, len: 0.105, w: 0.054, dip: 0.04 }, pel: { s: 0.290, v: -0.90, len: 0.075, w: 0.026, dip: 0.42 },
      eye: [0.105, 0.42, 0.0150], gill: 0.235, mouth: [0.000, -0.04, 0.046, -0.18],
      col: { back: '#4a3a22', side: '#8a5a32', belly: '#c49a68', fin: '#6d4526', pec: '#c98d58', spot: '#5c3a1e', line: '#8a5a32', gill: '#6a4425', mouth: '#33200f', lip: '#c79a6e', iris: '#d2a24e' },
      wet: { back: '#4a2d16', side: '#b87848', belly: '#d8b088', fin: '#7a4522', spot: '#5e3115', line: '#b87848', lip: '#d8b088' },
      bk: 0.42, bl: -0.62,
      spots: [[0.36, 0.10, 0.034, 0.22], [0.56, -0.12, 0.032, 0.24], [0.46, 0.28, 0.026, 0.16], [0.68, 0.12, 0.024, 0.28], [0.44, -0.34, 0.024, 0.16], [0.30, -0.36, 0.018, 0.15], [0.60, 0.34, 0.022, 0.18], [0.76, -0.24, 0.020, 0.30], [0.17, 0.02, 0.018, 0.14], [0.34, 0.38, 0.020, 0.12]],
      mark(s, v, c) { if (s < 0.020 && Math.abs(v + 0.05) < 0.95) return c.TP > 30 ? 'lip' : null;
        const n = c.TP < 7.6 ? 0 : c.TP < 9 ? 1 : c.TP < 14 ? 2 : c.TP < 60 ? 4 : 10; return inBlob(this.spots, n, s, v, c, 1.1) ? 'spot' : null; },
    },
  };
  const ORDER = ['cod', 'flounder', 'haddock', 'mackerel', 'pollock', 'bass', 'herring', 'smelt', 'tomcod', 'cunner'];
  const DARTS_UP = { mackerel: 1, pollock: 1, bass: 1, herring: 1, smelt: 1 };
  for (const k of ORDER) { const f = FISH[k];
    f.Top = curve(f.top); f.Bot = curve(f.bot);
    f.mats = {}; f.wets = {};
    const C = Object.assign({}, f.col); C.pec = C.pec || C.fin; C.lip = C.lip || C.belly; C.barbel = C.barbel || C.belly;
    for (const m of ['back', 'side', 'belly', 'fin', 'pec', 'spot', 'line', 'gill', 'mouth', 'barbel', 'lip']) {
      const soft = m === 'belly' || m === 'line' ? 0.55 : m === 'spot' || m === 'mouth' ? 0.6 : 0.8;
      f.mats[m] = { ramp: ramp(C[m], soft), off: OFF };
      const w = f.wet[m] || (m === 'pec' ? f.wet.fin : m === 'gill' ? f.wet.back : m === 'mouth' ? f.wet.spot : m === 'barbel' || m === 'lip' ? f.wet.belly : C[m]);
      f.wets[m] = { ramp: ramp(w, m === 'side' || m === 'belly' || m === 'line' ? 0.34 : 0.30), off: OFF };
    }
  }
  const PUPIL = '#14181c', FLASH = '#f2f8f8';
  const SWIM_A = 204, KEY = rgb(F0.KEY), SHADOW_A = 160, SPOIL = rgb(F0.SPOIL);
  const FLASH_FRAMES = { swim: [0, 1, 2, 3, 4, 5], dart: [0, 2], thrash: [0, 2], roll: [1, 3], jump: [2, 3], turn: [1, 4], feed: [1, 2] };

  // ---- poses --------------------------------------------------------------------------------------------------
  // states the ten add to the rig's own (the old lists are not touched: AORDER and sheetOrder read as before)
  const STATES = { swim: { n: 6, ms: 120 }, dart: { n: 3, ms: 80 }, thrash: { n: 4, ms: 110 }, shadow: { n: 2, ms: 280 }, roll: { n: 4, ms: 130 }, jump: { n: 6, ms: 95 },
    turn: { n: 6, ms: 100 }, feed: { n: 4, ms: 150 }, deck: { n: 4 }, gill: { n: 2 }, tail: { n: 2 }, cradle: { n: 2 } };
  const REST = { deck: 1, gill: 1, tail: 1, cradle: 1 };
  const size = (key, scale) => { const sp = F0.SPECIES[key], L = sp.len * scale, g = sp.girth * scale; return { L, g, nose: 0.39 * L + 0.36 * g, T: 1.025 * L + 0.36 * g }; };
  function swimBend(key, T, f, ph0) {
    const flat = !!FISH[key].flat, px = T * S0, ph = ph0 != null ? ph0 : Math.PI / 6 + f / 6 * 2 * Math.PI;
    const amp = flat ? Math.max(0.055 * T, 0.042) : Math.min(0.27 * T, Math.max(0.095 * T, px >= 11.5 ? 0.069 : 0.047)), k = (flat ? 1.25 : 0.95) * 2 * Math.PI;
    const A = (s) => amp * (0.05 + 0.95 * Math.pow(Math.max(0, s), 1.9)), h = (s) => A(s) * Math.sin(ph - k * s);
    return { th: (s) => -Math.atan((h(s + 0.01) - h(s - 0.01)) / 0.02 / T), x0: h };
  }
  // the old rig's bend: a curve of the whole body and a sweep of the tail
  function oldBend(L, cv, sw) {
    const body = 0.78 * L;
    return { th: (u) => { const q = Math.min(u, 1.0), d = cv * 8 * (q - 0.5) * L * 0.18 + sw * (q > 0.45 ? 2 * (q - 0.45) / 0.3025 * L * 0.22 : 0); return -Math.atan(d / body); }, x: -0.5 * cv * L * 0.18 };
  }
  function pose(key, dir, opts) {
    const f = FISH[key], scale = opts.scale || 1, z = size(key, scale), flat = !!f.flat;
    const state = opts.rest && REST[opts.rest] ? opts.rest : STATES[opts.anim] && !REST[opts.anim] ? opts.anim : 'swim', fr = mod(opts.frame || 0, STATES[state].n);
    const p = { key, state, frame: fr, scale, size: z, roll: 0, pitch: 0, yaw: 0, z: 0, stretch: 1, grip: null, ground: false, th: () => 0, tv: () => 0, x0: 0,
      waterZ: opts.waterZ === undefined ? (REST[state] ? null : 0) : opts.waterZ, spoil: clamp(opts.spoil || 0, 0, 1), open: 0 };
    if (p.waterZ != null && (state === 'swim' || state === 'dart' || state === 'turn' || state === 'feed')) p.waterZ = Math.max(p.waterZ, 9);   // these stay under, a lifted tail too
    const uOf = (s) => 0.5 - (z.nose - s * z.T) / (0.78 * z.L);
    const old = (cv, sw) => { const b = oldBend(z.L, cv, sw); p.th = (s) => b.th(uOf(s)); p.x0 = b.x; };
    const up = (a) => { if (flat) p.th = (s) => a * (1 - 2 * s); else p.tv = (s) => a * (1 - 2 * s); };        // both ends lift
    if (state === 'swim' || state === 'turn' || state === 'feed') {
      const b = swimBend(key, z.T, state === 'swim' ? fr : 0), s0 = z.nose / z.T;
      p.z = -0.15; p.th = b.th; p.x0 = b.x0(s0);
      if (flat) { const ph = Math.PI / 6 + (state === 'swim' ? fr : 0) / 6 * 2 * Math.PI; p.ripple = (s) => Math.sin(ph - 1.5 * 2 * Math.PI * s); }     // the fringe's own wave
      if (state === 'swim' && !flat) p.shimmer = (s) => Math.sin(Math.PI / 6 + fr / 6 * 2 * Math.PI - 2 * Math.PI * s);      // light running along a very small fish
      if (state === 'swim') p.z += 0.006 * Math.sin(fr / 6 * 4 * Math.PI);
      if (state === 'turn') { const sg = fr < 3 ? 1 : -1, i = fr % 3, yaw = [0.24, 0.62, 1][i] * Math.PI / 4;
        p.yaw = sg * yaw;
        if (flat) p.roll = sg * [0.42, 0.50, 0.10][i];
        else { const c = [0.95, 1.05, 0.10][i] * sg, k = [0.35, 0.30, 0.96][i]; p.th = (s) => b.th(s) * k + c * (0.5 - s) * 1.25; p.x0 *= k; } }
      if (state === 'feed') {
        if (flat) { const a = [0.35, 1.05, 0.70, 0.15][fr]; p.th = (s) => b.th(s) * 0.4 + (s < 0.5 ? a * (1 - s / 0.5) : 0); p.x0 = [0, 0.01, 0.01, 0][fr]; p.open = [1, 1, 0, 0][fr]; }
        else if (DARTS_UP[key]) { p.pitch = [0.30, 0.62, 0.50, 0.14][fr]; p.z += [0.01, 0.05, 0.07, 0.02][fr]; p.stretch = [1.03, 1.06, 1.0, 1.0][fr]; const w = [0.6, -0.6, 0.8, -0.4][fr]; p.th = (s) => b.th(s) * w; p.x0 *= w; p.open = [1, 1, 0, 0][fr]; }
        else { p.pitch = [-0.34, -0.74, -0.80, -0.36][fr]; p.z += [-0.01, -0.03, -0.03, -0.01][fr]; const w = [0.7, -0.7, 0.7, -0.7][fr]; p.th = (s) => b.th(s) * w; p.x0 *= w; p.open = [0, 1, 1, 0][fr]; }
      }
    } else if (state === 'deck') {
      p.ground = true;
      if (flat) up([0.07, 0.42, 0.24, 0.14][fr]);
      else { const side = dir === 0 || dir === 4 ? 1.05 : (dir % 2 ? 0.20 : 0.5) * (dir < 4 ? 1 : -1); p.roll = dir > 4 ? side - 0.04 : side; p.yaw = dir > 4 ? 0.07 : 0; up([0.07, 0.40, 0.25, 0.15][fr]); }
    } else if (state === 'gill' || state === 'tail') {
      p.pitch = state === 'gill' ? 1.48 : -1.48; p.grip = state === 'gill' ? 0.13 : 0.95;
      const c = (state === 'gill' ? [0.12, -0.15] : [0.10, -0.12])[fr]; old(c, 0);
      if (flat) { p.spin = Math.PI / 8; p.cup = 1.0; }       // hung, a flatfish turns a little and its edges curl, so no heading sees a line
    } else if (state === 'cradle') {
      p.grip = 0.5; const c = [0.10, -0.10][fr];
      if (flat) p.th = (s) => -[0.16, 0.24][fr] * (1 - 2 * s);
      else { p.roll = dir === 0 || dir === 4 ? 1.0 : dir < 4 ? 0.42 : -0.47; p.yaw = dir > 4 ? 0.09 : 0; p.tv = (s) => -[0.14, 0.20][fr] * (1 - 2 * s); p.th = (s) => -c * (s - 0.5); }
    } else {
      const q = F0.POSE[state][fr]; p.z = q.z || 0; p.stretch = q.stretch || 1;
      p.roll = q.roll || 0; p.pitch = q.pitch || 0;
      if (flat && q.wph != null) { const b = swimBend(key, z.T, 0, q.wph); p.th = b.th; p.x0 = b.x0(z.nose / z.T); }
      else old((q.curve || 0) * (flat ? 0.8 : 1), (q.sweep || 0) * (flat ? 0.6 : 1));
    }
    if (opts.z != null) p.z = opts.z; if (opts.roll != null) p.roll = opts.roll; if (opts.pitch != null) p.pitch = opts.pitch;
    if (opts.curve != null || opts.sweep != null) old(opts.curve || 0, opts.sweep || 0);
    return p;
  }
  // the pose made solid: a frame at every station along the body, and T(), from the fish's own axes to the world's
  function rig(p) {
    const f = FISH[p.key], z = p.size, T = z.T * p.stretch, N = 64, C = [], s0 = z.nose / z.T;
    const dirAt = (s) => { const a = p.th(s), b = p.tv(s), cb = Math.cos(b), fw = [Math.sin(a) * cb, Math.cos(a) * cb, Math.sin(b)], r = [Math.cos(a), -Math.sin(a), 0];
      return { fw, r, up: [r[1] * fw[2] - r[2] * fw[1], r[2] * fw[0] - r[0] * fw[2], r[0] * fw[1] - r[1] * fw[0]] }; };
    let q = [0, 0, 0]; const pts = [q];
    for (let i = 0; i < N; i++) { const d = dirAt((i + 0.5) / N).fw; q = q.map((v, k) => v - d[k] * T / N); pts.push(q); }
    const lerp = (s) => { const x = clamp(s, 0, 1) * N, i = Math.min(N - 1, Math.floor(x)), t = x - i; const a = pts[i], b = pts[i + 1]; const o = a.map((v, k) => v + (b[k] - v) * t);
      if (s < 0) { const d = dirAt(0).fw; return o.map((v, k) => v - d[k] * T * s); } return o; };
    const an = lerp(s0), sh = [p.x0 - an[0], -an[1], -an[2]];
    const baseRoll = f.flat ? HPI : 0, rl = p.roll + baseRoll, cR = Math.cos(rl), sR = Math.sin(rl), cP = Math.cos(p.pitch), sP = Math.sin(p.pitch), cY = Math.cos(p.yaw), sY = Math.sin(p.yaw);
    const cS = Math.cos(p.spin || 0), sS = Math.sin(p.spin || 0);
    const R = (v) => { let x = v[0] * cR - v[2] * sR, zz = v[0] * sR + v[2] * cR, y = v[1]; if (p.spin) { const a = x * cS - zz * sS; zz = x * sS + zz * cS; x = a; }
      const y2 = y * cP - zz * sP, z2 = y * sP + zz * cP; return [x * cY + y2 * sY, -x * sY + y2 * cY, z2]; };
    // a point at station s, x to the fish's right, h toward its back; a cupped flatfish curls its two edges to the eyed side
    let ls = NaN, c = null, d = null;                          // the last station's frame, kept: a ring asks for it many times
    const raw = (s, x, h, back) => { if (s !== ls) { ls = s; c = lerp(s); d = dirAt(clamp(s, 0, 1)); } let X = x, Z = h; if (p.cup) { const k = p.cup * Math.abs(h) / z.T * 1.6; X = x + Math.abs(h) * k * 1.6; Z = h * (1 - k * 0.25); }
      const v = [0, 1, 2].map(k => c[k] + sh[k] + d.r[k] * X + d.up[k] * Z - (back ? d.fw[k] * back : 0)); return R(v); };
    let o = [0, 0, p.z];
    if (p.grip != null) { const g = raw(p.grip * f.root, 0, 0); o = g.map(v => -v); }
    return { raw, o, P: (s, x, h, back) => { const v = raw(s, x, h, back); return [v[0] + o[0], v[1] + o[1], v[2] + o[2]]; } };
  }

  // ---- faces ---------------------------------------------------------------------------------------------------
  // fine: the picture's body, small facets, painted by mark(); else the held mesh's coarse one (heldFaces).
  function build(p, P32, fine) {
    const f = FISH[p.key], z = p.size, T = z.T, TP = T * P32, K = rig(p), F = [], minH = fine ? 0.80 / P32 : 0.0165 * p.scale, least = (s) => minH * (s < 0.55 ? 1 : s > 0.75 ? 0.6 : 1 - 2 * (s - 0.55));   // at least two rows of pixels deep, the wrist one
    const top = (s) => f.Top(s) * T, bot = (s) => f.Bot(s) * T;
    const half = (s) => Math.max(least(s), (top(s) + bot(s)) / 2), mid = (s) => (top(s) - bot(s)) / 2, wid = (s) => Math.max(least(s) * 0.75, half(s) * f.wf);
    const c = { TP, flat: !!f.flat, hp: (s) => Math.max(0.3, half(s) * P32), P: P32 };
    let ls = NaN, lw = 0, lm = 0, lh = 0;
    const at = (s, a, k) => { if (s !== ls) { ls = s; lw = wid(s); lm = mid(s); lh = half(s); } return K.P(s, Math.cos(a) * lw * (k || 1), lm + Math.sin(a) * lh * (k || 1)); };
    const bk = fine && TP < 14 ? Math.min(f.bk, 0) : f.bk, band = (v) => v > bk || (bk === 0 && f.bk < 2 && v > 0) ? 'back' : v < (bk === 0 ? Math.min(f.bl, -0.72) : f.bl) ? 'belly' : 'side';     // a very small fish: a dark back over a pale side
    const add = (v, mat, o) => F.push(Object.assign({ v, mat, b: 0, db: 0 }, o));
    if (fine) {
      const NS = Math.max(36, Math.min(170, Math.round(TP * 1.15))), NR = TP > 60 ? 160 : 40, rings = [];
      for (let i = 0; i <= NS; i++) { const s = f.root * Math.pow(i / NS, 1.12), r = []; for (let k = 0; k < NR; k++) r.push(at(s, (k + 0.5) / NR * 2 * Math.PI - HPI)); r.s = s; rings.push(r); }
      for (let i = 0; i < NS; i++) for (let k = 0; k < NR; k++) { const k2 = (k + 1) % NR, a = (k + 1) / NR * 2 * Math.PI - HPI, v = Math.sin(a), s = (rings[i].s + rings[i + 1].s) / 2, sd = Math.cos(a) >= 0 ? 1 : -1;
        let m = f.mark(s, v, c, sd); const mk = m === 'spot' || m === 'line' || m === 'lip';
        if (!m) m = band(v);
        if (TP > 60 && (!f.flat || sd > 0)) { const w = (v + 0.02) / 0.80, gs = f.gill - 0.035 + 0.035 * Math.sqrt(Math.max(0, 1 - w * w)); if (Math.abs(w) < 1 && Math.abs(s - gs) < 1.05 / TP) m = 'gill'; }
        else if (TP > 26 && !f.flat && c.hp(f.gill) > 3 && m === 'side' && Math.abs(s - f.gill) < 0.55 / TP) m = 'gill';
        add([rings[i][k], rings[i][k2], rings[i + 1][k2], rings[i + 1][k]], m, { body: 1, w: mk ? 1.25 : 1, vv: v, b: p.ripple ? 0.7 * p.ripple(s + 0.12) : p.shimmer && TP < 13 ? (TP < 7.8 ? 2.4 : 1.5) * p.shimmer(s) : 0 }); }
      const n = K.P(0, 0, mid(0)); for (let k = 0; k < NR; k++) { const a = (k + 1) / NR * 2 * Math.PI - HPI, k2 = (k + 1) % NR; add([n, rings[0][k2], rings[0][k], rings[0][k]], f.mark(0.005, Math.sin(a), c, Math.cos(a) >= 0 ? 1 : -1) || band(Math.sin(a)), { body: 1, w: 1, vv: Math.sin(a) }); }
    } else meshBody(p.key, at, add, K, mid, T);
    // the tail fin
    const ext = fine && TP < 22 && !f.flat ? 0.55 / TP : 0, tl = f.tail.map(([a, b]) => [a + ext, b]), rs = f.root - 0.006, hr = half(f.root), fat = fine ? Math.max(0, 0.95 - f.tail[0][1] * TP) / TP : 0, grow = (h) => h + Math.sign(h) * fat;
    const nT = tl.length;
    const seg = (a, b, i, sub) => { for (let j = 0; j < sub; j++) { const t0 = (i + j / sub) / (nT - 1), t1 = (i + (j + 1) / sub) / (nT - 1), q = (t) => { const x = t * (nT - 1) - i; return K.P(a[0] + (b[0] - a[0]) * x, 0, grow(a[1] + (b[1] - a[1]) * x) * T); }, r = (t) => K.P(rs, 0, mid(f.root) + hr * (1 - 2 * t));
      const ray = fine && TP > 60 && Math.floor(((t0 + t1) / 2) * 13) % 2 === 1;
      add([r(t0), r(t1), q(t1), q(t0)], f.col.tail ? 'pec' : 'fin', { ds: 1, b: ray ? -0.9 : 0, db: -0.002, tag: 'tail', w: 1.15 }); } };
    for (let i = 0; i < nT - 1; i++) seg(tl[i], tl[i + 1], i, fine && TP > 60 ? 8 : 1);
    // the fins on the back and behind the vent
    for (const [tag, a, b, hs, lean] of f.fins) {
      if (fine && Math.max(...hs) * TP < 0.55) continue;
      const dn = tag.slice(0, 4) === 'anal', n = fine ? Math.max(hs.length * 2, Math.round((b - a) * TP / (TP > 60 ? 1 : 0.5))) : hs.length - 1, H = curve(hs.map((h, i) => [i / (hs.length - 1), h]));
      const sg = dn ? -1 : 1, edge = (s) => mid(s) + sg * half(s) * 0.96, base = (t) => K.P(a + (b - a) * t, 0, edge(a + (b - a) * t)), tip = (t) => { const s = a + (b - a) * t, h = H(t) * T; return K.P(s, p.ripple ? p.ripple(s) * 0.035 * T : 0, mid(s) + sg * (half(s) + h), h * lean); };
      const nr = Math.max(3, Math.round((b - a) * TP / 6));
      for (let i = 0; i < n; i++) { const t0 = i / n, t1 = (i + 1) / n, ray = fine && TP > 60 && ((t0 + t1) / 2 * nr) % 1 < 0.42;
        add([base(t0), base(t1), tip(t1), tip(t0)], 'fin', { ds: 1, b: p.ripple ? -1.1 * (p.ripple((a + (b - a) * (t0 + t1) / 2)) > 0.15) : ray ? -0.9 : 0, db: -0.002, tag, w: 1.1 }); } }
    if (f.finlets) { const q = f.finlets; for (const sg of [1, -1]) for (let i = 0; i < q.n; i++) { const s = q.from + (q.to - q.from) * i / (q.n - 1), e = mid(s) + sg * half(s) * 0.9;
      add([K.P(s, 0, e), K.P(s + 0.023, 0, e), K.P(s + 0.028, 0, e + sg * q.h * T), K.P(s + 0.012, 0, e + sg * q.h * T)], 'fin', { ds: 1, db: -0.002, tag: sg > 0 ? 'finletD' + i : 'finletA' + i, w: 1 }); } }
    // the two pairs
    const pair = (q, tag, mat) => { for (const sd of [1, -1]) { const a = Math.asin(clamp(q.v, -1, 1)), s = q.s, x = sd * Math.cos(a) * wid(s) * 1.02, h = mid(s) + Math.sin(a) * half(s), l = q.len * T, w = q.w * T, out = l * (tag === 'pec' ? 0.16 : 0.10);
        if (f.flat && tag === 'pec' && sd < 0) continue;
        const A = K.P(s, x, h + w * 0.28), B = K.P(s, x, h - w * 0.28), M1 = K.P(s, x + sd * out * 0.6, h + w * 0.5 - q.dip * l * 0.5, l * 0.6), M2 = K.P(s, x + sd * out * 0.6, h - w * 0.5 - q.dip * l * 0.6, l * 0.55),
          T1 = K.P(s, x + sd * out, h + w * 0.10 - q.dip * l, l), T2 = K.P(s, x + sd * out, h - w * 0.25 - q.dip * l, l * 0.92);
        const o = { ds: 1, db: 0.004 * p.scale, tag: tag + (sd > 0 ? 'R' : 'L'), w: 1.1 };
        add([A, B, M2, M1], mat, o); add([M1, M2, T2, T1], mat, Object.assign({}, o, { b: fine && TP > 60 ? -0.9 : 0 })); } };
    if (!fine || TP >= 12) { pair(f.pec, 'pec', f.col.pec && f.col.pec !== f.col.fin ? 'pec' : 'fin'); pair(f.pel, 'pel', 'fin'); }      // a pair that cannot hold two pixels is left out
    if (f.barbel) { const q = f.barbel, big = fine && TP > 26 && TP < 60, l = big ? Math.max(q.len, 2.3 / TP) : q.len, w = fine ? Math.max(0.007, (TP > 60 ? 1.7 : 1.05) / TP) : 0.010, h = mid(q.s) - half(q.s) * 0.92;
      if (!fine || TP > 60 || (big && p.key === 'cod')) add([K.P(q.s - w / 2, 0, h), K.P(q.s + w / 2, 0, h), K.P(q.s + w / 2 + l * 0.22, 0, h - l * T), K.P(q.s - w / 2 + l * 0.22, 0, h - l * T)], 'barbel', { ds: 1, tag: 'barbel', db: 0.001, w: 1.6 }); }
    // eyes, and the mouth's line
    const eyeAt = ([s, v, r], sd) => { const a = Math.asin(v), u = [Math.cos(a), Math.sin(a)], x = sd * Math.cos(a) * wid(s), h = mid(s) + v * half(s), o = K.P(s, x * 1.03, h * 1.0), n2 = K.P(s, x * 1.03 + sd * u[0] * 0.01, h + u[1] * 0.01); return { p: o, n: [n2[0] - o[0], n2[1] - o[1], n2[2] - o[2]], r: r * T, sd }; };
    const eyes = f.eyes ? f.eyes.map(e => eyeAt(e, 1)) : [eyeAt(f.eye, 1), eyeAt(f.eye, -1)];
    const mo = [[], []]; for (const [i, sd] of [[0, 1], [1, -1]]) for (let k = 0; k <= 6; k++) { const s = f.mouth[0] + (f.mouth[2] - f.mouth[0]) * k / 6, v = f.mouth[1] + (f.mouth[3] - f.mouth[1]) * (k / 6), a = Math.asin(clamp(v, -1, 1)), q = Math.max(0, s); mo[i].push(K.P(s, sd * Math.cos(a) * wid(q) * 1.02, mid(q) + v * half(q))); }
    if (p.ground) { let m = Infinity; for (const q of F) if (q.body || !fine && q.shell) for (const v of q.v) m = Math.min(m, v[2]); const lift = (v) => { v[2] -= m; }; const done = new Set(); const go = (v) => { if (!done.has(v)) { done.add(v); lift(v); } };
      for (const q of F) q.v.forEach(go); eyes.forEach(e => go(e.p)); mo.forEach(L => L.forEach(go)); }
    return { F, eyes, mouth: mo, nose: K.P(0, 0, mid(0)), tip: K.P((f.tail[(nT - 1) / 2][0]), 0, 0), c, K };
  }

  // the held mesh's body: few facets, every mark a run of whole facets in a material of its own
  const MESH = {
    seg: [0.004, 0.05, 0.12, 0.20, 0.29, 0.38, 0.48, 0.58, 0.68, 0.78], ang: [-90, -38, 0, 32, 58, 90],
    cod: { ang: [-90, -34, 0, 30, 90], over: { line: 1, spots: 5 } },
    haddock: { ang: [-90, -34, 0, 30, 90], over: { line: 1, spots: 1 } },
    pollock: { ang: [-90, -36, -8, 21, 90], over: { line: 1 } },
    tomcod: { ang: [-90, -34, -4, 23, 90], over: { spots: 5 } }, cunner: { ang: [-90, -40, -6, 26, 90], over: { spots: 5 } },
    herring: { ang: [-90, -30, 0, 26, 90] }, smelt: { ang: [-90, -32, 0, 18, 30, 90], paint: { 2: 'line' } },
    mackerel: { seg: [0.004, 0.08, 0.17, 0.215, 0.26, 0.305, 0.35, 0.395, 0.44, 0.485, 0.53, 0.575, 0.62, 0.665, 0.71, 0.755, 0.80, 0.845], ang: [-90, -26, 12, 90], bars: 2 },
    bass: { seg: [0.004, 0.08, 0.235, 0.33, 0.44, 0.55, 0.66, 0.77], ang: [-90, -46, -32, -26, -12, -6, 7, 13, 28, 35, 90], stripes: [2, 4, 6, 8] },
    flounder: { ang: [-90, -50, 0, 50, 90], over: { spots: 6, right: 1 } },
  };
  function meshBody(key, at, add, K, mid, T) {
    const f = FISH[key], M = MESH[key], seg = (M.seg || MESH.seg).concat([f.root]), ang = M.ang.map(a => a * DEG), band = (v) => v > f.bk ? 'back' : v < f.bl ? 'belly' : 'side', n = ang.length - 1;
    for (const sd of [1, -1]) { const A = (a) => sd > 0 ? a : Math.PI - a;
      for (let i = 0; i < seg.length - 1; i++) for (let k = 0; k < n; k++) {
        let m = f.flat ? (sd < 0 ? 'belly' : Math.abs(Math.sin((ang[k] + ang[k + 1]) / 2)) > 0.86 ? 'back' : 'side') : band(Math.sin((ang[k] + ang[k + 1]) / 2));
        if (M.paint && M.paint[k] && i > 1) m = M.paint[k];
        if (M.bars === k && i >= 2 && i % 2 === 0) m = 'spot';
        if (M.stripes && i >= 2 && M.stripes.indexOf(k + 1) >= 0) m = 'line';
        add([at(seg[i], A(ang[k])), at(seg[i], A(ang[k + 1])), at(seg[i + 1], A(ang[k + 1])), at(seg[i + 1], A(ang[k]))], m, { shell: 1 }); }
      const nose = K.P(0, 0, mid(0)); for (let k = 0; k < n; k += 2) { const e = Math.min(n, k + 2), m = f.flat ? (sd < 0 ? 'belly' : 'side') : band(Math.sin((ang[k] + ang[e]) / 2)); add([nose, at(seg[0], A(ang[k])), at(seg[0], A(ang[e])), at(seg[0], A(ang[e]))], key === 'cunner' ? 'lip' : m, { shell: 1 }); }
      const O = M.over; if (!O || (O.right && sd < 0)) continue;
      const put = (s0, s1, v0, v1, e0, e1, m) => add([at(s0, A(Math.asin(v0)), 1.05), at(s0, A(Math.asin(v1)), 1.05), at(s1, A(Math.asin(e1)), 1.05), at(s1, A(Math.asin(e0)), 1.05)], m, { db: 0.010, mark: 1 });
      if (O.line) { const w = key === 'haddock' ? 0.075 : 0.085, S = [0.21, 0.29, 0.38, 0.48, 0.58, 0.68, 0.78, 0.87], cl = (v) => clamp(v, -0.98, 0.98); for (let i = 0; i < S.length - 1; i++) { const a = f.line(S[i]), b = f.line(S[i + 1]); put(S[i], S[i + 1], cl(a - w), cl(a + w), cl(b - w * 1.3), cl(b + w * 1.3), 'line'); } }
      if (O.spots) for (let i = 0; i < O.spots; i++) { const b = f.spots[i], q = key === 'haddock' ? 1.15 : 1.0; put(b[0] - b[2] * q, b[0] + b[2] * q, clamp(b[1] - b[3], -0.95, 0.95), clamp(b[1] + b[3], -0.95, 0.95), clamp(b[1] - b[3] * 0.8, -0.95, 0.95), clamp(b[1] + b[3] * 0.8, -0.95, 0.95), 'spot'); }
    }
  }

  // ---- paint -----------------------------------------------------------------------------------------------------
  const WET = 256, SS = 4, NAMES = ['back', 'side', 'belly', 'fin', 'pec', 'spot', 'line', 'gill', 'mouth', 'barbel', 'lip', 'eye', 'iris', 'flash', 'glint'], NI = {}; NAMES.forEach((n, i) => { NI[n] = i; });
  function camera(dir, elev) { const th = -dir * Math.PI / 4, e = (elev != null ? elev : F0.defaultElev) * DEG; return { ct: Math.cos(th), st: Math.sin(th), se: Math.sin(e), ce: Math.cos(e) }; }
  // a point on the picture (px) and its depth away from the eye
  const proj = (v, B, V) => { const x = v[0] * B.ct - v[1] * B.st, y = v[0] * B.st + v[1] * B.ct; return [V.cx + x * V.S, V.cy - (y * B.se + v[2] * B.ce) * V.S, y * B.ce - v[2] * B.se, v[2]]; };
  const step = (n, B, b) => { const x = n[0] * B.ct - n[1] * B.st, y = n[0] * B.st + n[1] * B.ct; return (x * LN[0] + (y * B.se + n[2] * B.ce) * LN[1] + (-y * B.ce + n[2] * B.se) * LN[2]) * GAIN + BIAS + b; };
  // one set of sample buffers, cleared where the last picture was drawn; read before the next one starts
  let BUF = null;
  function buffers(n) { if (!BUF || BUF.n < n) BUF = { n, zb: new Float32Array(n).fill(Infinity), id: new Int16Array(n).fill(-1), wt: new Float32Array(n), zw: new Float32Array(n), fi: new Int32Array(n), used: null };
    else if (BUF.used) { const { w, box } = BUF.used; for (let y = box[2]; y <= box[3]; y++) { const a = y * w + box[0], b = y * w + box[1] + 1; BUF.zb.fill(Infinity, a, b); BUF.id.fill(-1, a, b); } }
    return BUF; }
  function raster(F, B, V) {
    const W = V.W, H = V.H, w = W * SS, h = H * SS, { zb, id, wt, zw, fi } = buffers(w * h), box = [w, -1, h, -1];
    F.forEach((f, fn) => {
      const r = f.v.map(v => proj(v, B, V)); let a = f.v[0], b = f.v[1], c = f.v[2]; if (f.v[0] === f.v[1]) { b = f.v[2]; c = f.v[3]; }
      const ux = b[0] - a[0], uy = b[1] - a[1], uz = b[2] - a[2], q = f.v[3] === c ? c : f.v[3], vx = (c[0] + q[0]) / 2 - a[0], vy = (c[1] + q[1]) / 2 - a[1], vz = (c[2] + q[2]) / 2 - a[2];
      let n = [uy * vz - uz * vy, uz * vx - ux * vz, ux * vy - uy * vx]; const m = Math.hypot(...n) || 1; n = n.map(k => k / m);
      const view = [B.st * 0, 0, 0]; const yv = -(n[0] * B.st + n[1] * B.ct) * B.ce + n[2] * B.se; if (yv < 0) n = n.map(k => -k);
      const t = clamp(Math.round(step(n, B, f.b || 0)) + OFF, 0, 4), code = NI[f.mat] * 8 + t;
      for (const [i, j, k] of [[0, 1, 2], [0, 2, 3]]) { const A = r[i], Q = r[j], C = r[k], ar = (Q[0] - A[0]) * (C[1] - A[1]) - (C[0] - A[0]) * (Q[1] - A[1]); if (Math.abs(ar) < 1e-7) continue;
        const x0 = Math.max(0, Math.ceil(Math.min(A[0], Q[0], C[0]) * SS - 0.51)), x1 = Math.min(w - 1, Math.floor(Math.max(A[0], Q[0], C[0]) * SS - 0.49)), y0 = Math.max(0, Math.ceil(Math.min(A[1], Q[1], C[1]) * SS - 0.51)), y1 = Math.min(h - 1, Math.floor(Math.max(A[1], Q[1], C[1]) * SS - 0.49)); if (x1 < x0 || y1 < y0) continue;
        if (x0 < box[0]) box[0] = x0; if (x1 > box[1]) box[1] = x1; if (y0 < box[2]) box[2] = y0; if (y1 > box[3]) box[3] = y1;
        for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const px = (x + 0.5) / SS, py = (y + 0.5) / SS, w0 = ((Q[0] - px) * (C[1] - py) - (C[0] - px) * (Q[1] - py)) / ar, w1 = ((C[0] - px) * (A[1] - py) - (A[0] - px) * (C[1] - py)) / ar, w2 = 1 - w0 - w1;
          if (w0 < -1e-4 || w1 < -1e-4 || w2 < -1e-4) continue; const d = w0 * A[2] + w1 * Q[2] + w2 * C[2] - (f.db || 0), o = y * w + x;
          if (d < zb[o]) { zb[o] = d; id[o] = code; wt[o] = f.w || 1; zw[o] = w0 * A[3] + w1 * Q[3] + w2 * C[3]; fi[o] = fn; } } }
    });
    BUF.used = { w, box }; return { zb, id, wt, zw, fi, w, h, box };
  }
  function resolvePx(R, V) {
    const W = V.W, H = V.H, code = new Int16Array(W * H).fill(-1), zw = new Float32Array(W * H), dep = new Float32Array(W * H).fill(Infinity), who = new Int32Array(W * H).fill(-1);
    const need = V.S > 60 ? 8 : 6;
    const bx = R.box.map(v => Math.floor(v / SS));
    for (let y = bx[2]; y <= bx[3]; y++) for (let x = bx[0]; x <= bx[1]; x++) { let n = 0, z = 0, d = Infinity; const m = {}, g = {};
      for (let j = 0; j < SS; j++) for (let i = 0; i < SS; i++) { const o = (y * SS + j) * R.w + x * SS + i, c = R.id[o]; if (c < 0) continue; n++; z += R.zw[o]; d = Math.min(d, R.zb[o]); const mt = c >> 3; g[mt] = (g[mt] || 0) + R.wt[o]; m[c] = (m[c] || 0) + 1; if (who[y * W + x] < 0 || R.wt[o] > 1) who[y * W + x] = R.fi[o]; }
      if (n < need) { who[y * W + x] = -1; continue; }
      let bm = -1, bn = -1; for (const k in g) if (g[k] > bn + 1e-9) { bn = g[k]; bm = +k; }
      let bc = -1; bn = -1; for (const k in m) if ((+k >> 3) === bm && m[k] > bn) { bn = m[k]; bc = +k; }
      const o = y * W + x; zw[o] = z / n; code[o] = bc + (V.waterZ != null && zw[o] < V.waterZ - 0.004 ? WET : 0); dep[o] = d; }
    return { code, zw, dep, who };
  }
  // no lone pixel, no checker: a pixel unlike its eight neighbours takes their commonest tone; of a crossed pair one gives way
  const MT = (c) => (c >> 3) & 31;
  // two materials of one colour count as one (canon: a code's first twin)
  function canon(f) { if (f.canon) return f.canon; const m = {}, out = {}; for (const w of [0, 1]) for (let n = 0; n < 11; n++) for (let k = 0; k < 5; k++) { const c = (w ? f.wets : f.mats)[NAMES[n]].ramp[k], q = w + c, v = n * 8 + k + w * WET; if (m[q] == null) m[q] = v; out[v] = m[q]; } return f.canon = out; }
  function tidy(code, W, H, keep, CN) {
    const ok = (i) => code[i] >= 0;
    if (CN) for (let i = 0; i < W * H; i++) if (code[i] >= 0 && CN[code[i]] != null) code[i] = CN[code[i]];
    for (let pass = 0; pass < 12; pass++) { let ch = 0;
      for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) { const i = y * W + x; if (!ok(i) || keep[i]) continue; const nb = [i - W, i + W, i - 1, i + 1, i - W - 1, i - W + 1, i + W - 1, i + W + 1].filter(j => ok(j) && !keep[j]); if (!nb.length || nb.some(j => code[j] === code[i])) continue;
        let b = -1, bn = 0; for (const j of nb) { let n = 0; for (const k of nb) if (code[k] === code[j]) n++; if (n > bn) { bn = n; b = code[j]; } } code[i] = b; ch++; }
      for (let y = 0; y < H - 1; y++) for (let x = 0; x < W - 1; x++) { const a = y * W + x, b = a + 1, c = a + W, d = c + 1; if (!ok(a) || !ok(b) || !ok(c) || !ok(d)) continue;
        if (code[a] === code[d] && code[b] === code[c] && code[a] !== code[b]) { const put = [[b, code[a]], [c, code[a]], [a, code[b]], [d, code[b]]].filter(q => !keep[q[0]]); if (!put.length) continue;
          const mk = (v) => MT(v) >= 5 && MT(v) <= 8, pref = put.filter(q => mk(q[1])), q = (pref.length ? pref : put)[(pass >> 1) % (pref.length || put.length)]; code[q[0]] = q[1]; ch++; } }
      if (!ch) break; }
  }
  function paint(p, dir, V, elev, mesh) {
    const f = FISH[p.key], B = camera(dir, elev), G = build(p, V.S, !mesh); V = Object.assign({}, V, { waterZ: p.waterZ }); const R = raster(G.F, B, V), X = resolvePx(R, V), W = V.W, H = V.H, code = X.code, keep = new Uint8Array(W * H), big = V.S > 60 || G.c.TP > 60;
    const facing = (n) => { const m = Math.hypot(...n) || 1; return (-(n[0] * B.st + n[1] * B.ct) * B.ce + n[2] * B.se) / m; };
    tidy(code, W, H, keep, canon(f));
    // the mouth
    if (big) for (const L of G.mouth) { const q = L.map(v => proj(v, B, V)); const seen = [];
      for (let k = 0; k < q.length - 1; k++) for (let j = 0; j <= 8; j++) { const x = q[k][0] + (q[k + 1][0] - q[k][0]) * j / 8, y = q[k][1] + (q[k + 1][1] - q[k][1]) * j / 8, d = q[k][2] + (q[k + 1][2] - q[k][2]) * j / 8, o = Math.floor(y) * W + Math.floor(x); if (code[o] >= 0 && d < X.dep[o] + 0.012 * p.scale && MT(code[o]) !== NI.lip) seen.push(o); }
      for (const o of seen) code[o] = (code[o] & WET) + NI.mouth * 8 + 2; }
    if (big) tidy(code, W, H, keep, canon(f));
    // the eyes: a round one where there is room, else the one dark pixel
    let seenEyes = 0; for (const e of G.eyes) { if (facing(e.n) < 0.10) continue; const q = proj(e.p, B, V), r = big ? Math.max(1.72, e.r * V.S) : e.r * V.S;
      if (r >= 1.7) { const R1 = Math.ceil(r + 1); for (let y = Math.floor(q[1] - R1); y <= q[1] + R1; y++) for (let x = Math.floor(q[0] - R1); x <= q[0] + R1; x++) { const o = y * W + x; if (x < 0 || y < 0 || x >= W || y >= H || code[o] < 0) continue; const d = Math.hypot(x + 0.5 - q[0], y + 0.5 - q[1]);
          if (d <= r * 0.60) { code[o] = (code[o] & WET) + NI.eye * 8; keep[o] = 1; } else if (d <= r) { code[o] = (code[o] & WET) + NI.iris * 8 + 2; keep[o] = 1; } }
        if (r >= 2.4) { const o = Math.floor(q[1] - r * 0.24) * W + Math.floor(q[0] - r * 0.24); if (code[o] >= 0) code[o] = (code[o] & WET) + NI.flash * 8; } }
      else if (G.c.TP >= EYE_FROM) { const o = Math.floor(q[1]) * W + Math.floor(q[0]); if (code[o] >= 0 && q[2] - 0.03 * p.scale < X.dep[o]) { code[o] = (code[o] & WET) + NI.eye * 8; keep[o] = 1; seenEyes++; } } }
    // an open mouth: one dark pixel at the snout
    if (p.open && G.c.TP >= 12 && seenEyes < 2) { const q = proj(G.nose, B, V); let best = -1, bd = 9; for (let y = Math.floor(q[1]) - 1; y <= q[1] + 1; y++) for (let x = Math.floor(q[0]) - 1; x <= q[0] + 1; x++) { const o = y * W + x, d = Math.hypot(x + 0.5 - q[0], y + 0.5 - q[1]); if (code[o] >= 0 && !keep[o] && d < bd) { bd = d; best = o; } } if (best >= 0) { code[best] = (code[best] & WET) + NI.mouth * 8; keep[best] = 1; } }
    tidy(code, W, H, keep, canon(f));
    // the flash: two pixels side by side catch the light; swimming, the pair runs along the fish, so a school glints
    const wetAt = (o) => !!(code[o] & WET), FF = f.flash && !mesh && FLASH_FRAMES[p.state], fl = [];
    if (FF && p.waterZ != null && p.state !== 'shadow' && FF.indexOf(p.frame) >= 0) { const c = [];
      for (let o = 0; o < W * H; o++) if (code[o] >= 0 && !keep[o] && (MT(code[o]) === NI.side || MT(code[o]) === NI.belly || MT(code[o]) === NI.line || MT(code[o]) === NI.back)) c.push(o);
      const s = [0.30, 0.52, 0.72, 0.42, 0.62, 0.24][p.frame % 6], q = proj(G.K.P(s, 0, 0), B, V); c.sort((a, b) => Math.hypot(a % W + 0.5 - q[0], Math.floor(a / W) + 0.5 - q[1]) - Math.hypot(b % W + 0.5 - q[0], Math.floor(b / W) + 0.5 - q[1]) || a - b);
      if (c.length > 5) { const a = c[0], b = c.find(o => o !== a && Math.max(Math.abs(o % W - a % W), Math.abs(Math.floor(o / W) - Math.floor(a / W))) === 1); fl.push(a); if (b != null) { fl.push(b); for (const o of fl) { code[o] = (code[o] & WET) + NI.glint * 8; keep[o] = 1; } tidy(code, W, H, keep, canon(f)); } } }
    const out = new Uint8ClampedArray(W * H * 4);
    for (let o = 0; o < W * H; o++) { if (code[o] < 0) continue; const m = NAMES[MT(code[o])], t = code[o] & 7, wet = wetAt(o); let c, a = 255;
      if (m === 'eye') c = rgb(PUPIL); else if (m === 'iris') c = rgb(f.col.iris); else if (m === 'flash') c = rgb('#f4f4ea'); else if (m === 'glint') c = rgb(FLASH); else c = rgb((wet ? f.wets : f.mats)[m].ramp[t]);
            if (p.spoil > 0) { const k = p.spoil * (0.40 + p.spoil * 0.154); c = c.map((v, i) => v * (1 - k) + SPOIL[i] * k); }
      if (wet) { if (p.state === 'shadow') { c = KEY; a = SHADOW_A; } else a = SWIM_A; }
      out[o * 4] = Math.round(c[0]); out[o * 4 + 1] = Math.round(c[1]); out[o * 4 + 2] = Math.round(c[2]); out[o * 4 + 3] = a; }
    return { rgba: out, G, X, code, B, V };
  }
  const EYE_FROM = 9;                                              // px: a shorter fish has no room for an eye
  const CELL = { W: W0, H: H0, cx: CX0, cy: CY0, S: S0 };
  const has = (k) => Object.prototype.hasOwnProperty.call(FISH, k);
  const mine = (o) => o && has(o.species) && (o.look == null || o.look === 'plate');
  const meshState = (o) => o.rest === 'tail' && mod(o.frame || 0, 2) === 0;      // the held mesh's own pose is drawn from the held mesh's own faces
  function detail(dir, o) { return paint(pose(o.species, mod(dir, 8), o), mod(dir, 8), CELL, o.elev, o.mesh != null ? o.mesh : o.rest === 'tail'); }

  const render0 = F0.render, plate0 = F0.renderPlate, mouth0 = F0.mouth;
  F0.render = function (dir, opts) { return mine(opts) ? detail(dir, opts).rgba : render0(dir, opts); };
  F0.mouth = function (dir, opts) { if (!mine(opts)) return mouth0(dir, opts); const p = pose(opts.species, mod(dir, 8), opts), K = rig(p), f = FISH[opts.species], z = p.size.T, q = proj(K.P(0, 0, (f.Top(0) - f.Bot(0)) / 2 * z), camera(mod(dir, 8), opts.elev), CELL); return { dx: Math.round(q[0] - CX0), dy: Math.round(q[1] - CY0) }; };
  // ---- the plate: side on, head left (a flatfish from above), at P pixels per metre
  function plateDetail(key, scale) {
    const f = FISH[key], P = S0 * (scale || 1), p = pose(key, 6, { species: key, anim: 'swim', waterZ: null }); p.th = () => 0; p.tv = () => 0; p.x0 = 0; p.z = 0; p.ripple = null;
    const el = f.flat ? 90 : 0, B = camera(6, el), O = { cx: 0, cy: 0, S: P }, b = [Infinity, -Infinity, Infinity, -Infinity];
    for (const q of build(p, P, true).F) for (const v of q.v) { const r = proj(v, B, O); b[0] = Math.min(b[0], r[0]); b[1] = Math.max(b[1], r[0]); b[2] = Math.min(b[2], r[1]); b[3] = Math.max(b[3], r[1]); }
    return paint(p, 6, { W: F0.PW, H: F0.PH, cx: Math.round(F0.PW / 2 - (b[0] + b[1]) / 2), cy: Math.round(F0.PH / 2 - (b[2] + b[3]) / 2), S: P }, el, false);
  }
  F0.renderPlate = function (key, scale) { return has(key) ? plateDetail(key, scale).rgba : plate0(key, scale); };
  // pixels per metre, small page and large
  const PLATE_P = { cod: [100, 200], flounder: [200, 380], haddock: [120, 240], mackerel: [160, 300], pollock: [120, 220], bass: [100, 180], herring: [300, 560], smelt: [380, 720], tomcod: [320, 580], cunner: [340, 620] };

  // ---- the icon's cell: row E's still pose, drawn large by the rig --------------------------------------------------
  const ICON_PX = 40;
  function iconDetail(key) {
    const measure = (s) => { const d = detail(2, { species: key, rest: 'deck', frame: 0, scale: s }); let a = 99, b = -1; for (let o = 0; o < d.code.length; o++) if (d.code[o] >= 0) { a = Math.min(a, o % W0); b = Math.max(b, o % W0); } return { d, w: b - a + 1 }; };
    let s = ICON_PX / S0 / size(key, 1).T, best = null; for (let k = 0; k < 24; k++) { const m = measure(s); if (!best || Math.abs(m.w - ICON_PX) < Math.abs(best.w - ICON_PX)) best = Object.assign(m, { scale: s }); if (m.w === ICON_PX) break; s *= 1 + (ICON_PX - m.w) / 80; }
    return best;
  }
  const iconCell = (key) => ({ W: W0, H: H0, scale: iconDetail(key).scale, rgba: iconDetail(key).d.rgba });

  // ---- held: the fish by its tail, as faces ------------------------------------------------------------------------
  // scale 1, metres, the grip at 0,0,0. x to the right, y ahead, z up; dir 0 looks north. v: four points a face.
  function heldFaces(key) {
    if (!has(key)) return null;
    const p = pose(key, 0, { species: key, rest: 'tail', frame: 0, scale: 1 }), G = build(p, S0, false), f = FISH[key], used = {};
    const r6 = (n) => Math.round(n * 1e6) / 1e6 + 0;
    const own = (q) => /^(pec|pel)/.test(q.tag || '') ? q.tag.slice(0, 3) : /^finlet/.test(q.tag || '') ? 'finlets' : q.tag || q.mat;      // the tail and every fin in a material of its own
    const faces = G.F.map(q => { used[own(q)] = q.mat; return { v: q.v.map(v => v.map(r6)), mat: own(q), tone: q.b || 0, edge: r6(q.db || 0), twoSided: !!q.ds, part: q.tag || (q.mark ? 'mark' : 'body'), weight: q.w || 1 }; });
    const mats = {}; for (const m of Object.keys(used).sort((a, b) => NI[used[a]] - NI[used[b]])) mats[m] = { tones: f.mats[used[m]].ramp.slice(), off: OFF };
    return { species: key, pose: 'tail, frame 0, scale 1', units: 'metres', length: r6(p.size.T), eyesFromPx: EYE_FROM, grip: [0, 0, 0], light: { dir: LN.slice(), gain: GAIN, bias: BIAS }, edge: EDGE, materials: mats, eyes: G.eyes.map(e => ({ p: e.p.map(r6), n: (() => { const m = Math.hypot(...e.n); return e.n.map(v => r6(v / m)); })(), r: r6(e.r), tone: PUPIL })), faces };
  }

  root.Finfish1 = { ORDER, FISH, STATES, STATE_ORDER: ['swim', 'dart', 'thrash', 'shadow', 'roll', 'jump', 'deck', 'gill', 'tail', 'cradle', 'turn', 'feed'], REST, PLATE_P, ICON_PX, GAIN, BIAS, LN, EDGE, NAMES, SWIM_A, EYE_FROM,
    detail, plateDetail, iconDetail, iconCell, heldFaces, pose, build, rig, size, camera, proj, CELL, silhouette };
  // a fish as a black shape of one length, side on (a flatfish from above), on a W x H field
  function silhouette(key, len, W, H) { const f = FISH[key], T = size(key, 1).T, p = pose(key, 2, { species: key, anim: 'swim', waterZ: null }); p.th = () => 0; p.x0 = 0; p.z = 0; p.ripple = null; const V = { W, H, S: len / T, cx: W / 2 - (0.5 - size(key, 1).nose / T) * len * -1 * -1, cy: H / 2 }; V.cx = W / 2 + (0.5 * T - size(key, 1).nose) * V.S;
    const d = paint(p, 2, V, f.flat ? 90 : 0, false), m = new Uint8Array(W * H); for (let o = 0; o < W * H; o++) m[o] = d.code[o] >= 0 ? 1 : 0; return m; }
})(typeof globalThis !== 'undefined' ? globalThis : window);

/* FOUR DEN STONES, each in two pictures: the back piece (the dark hollow and its cheeks) goes behind her, the front piece (the stone
   itself, with a lip hanging over the mouth) goes over her.  Eight pixels behind her own point she is out of sight; from there she
   walks south from behind the lip.  Darker than any lobster, in cooled greys, with the rock's own pixel grain left in.
   64 x 64, the pivot (32,40).   Exposes globalThis.DenStones2 { KINDS, draw(kind, 'front' | 'back') }. */
(function (root) {
  'use strict';
  const K = root.SeaLifeColours, W = 64, STONE = ['#0d1213', '#181e1f', '#23292a', '#2f3635', '#3e4441'], HOLE = '#080b0d';
  // big flat faces, pixels from the pivot; a later face lies over an earlier one.  The last list of each front is the lip
  const KINDS = {
    A: { front: [[[[-15, 0], [-17, -6], [-13, -15], [-6, -20], [5, -21], [13, -16], [17, -8], [16, 0]], 2], [[[-13, -15], [-6, -20], [5, -21], [9, -17], [2, -13], [-8, -12]], 4], [[[9, -17], [13, -16], [17, -8], [11, -7], [2, -13]], 3], [[[11, -7], [17, -8], [16, 0], [10, 0]], 1]],
      lip: [[-16, -4], [-9, -6], [-2, -5], [6, -6], [16, -4], [16, 1], [11, 2], [7, 0], [2, 1], [-4, 0], [-8, 1], [-12, 3], [-16, 1]],
      back: [[-15, -5], [15, -5], [15, 3], [12, 5], [8, 5], [7, 3], [-7, 3], [-8, 5], [-13, 6], [-16, 2]] },
    B: { front: [[[[-20, -2], [-18, -9], [-8, -16], [6, -18], [17, -13], [20, -5], [18, 0], [-17, 1]], 2], [[[-18, -9], [-8, -16], [6, -18], [17, -13], [8, -10], [-6, -8]], 4], [[[8, -10], [17, -13], [20, -5], [10, -4]], 3], [[[-20, -2], [-18, -9], [-6, -8], [-9, -2]], 1]],
      lip: [[-20, -3], [-9, -5], [1, -4], [11, -5], [20, -4], [18, 1], [12, 1], [8, 0], [0, 1], [-6, 1], [-12, 2], [-18, 1]],
      back: [[-18, -4], [18, -4], [17, 3], [12, 4], [9, 2], [-9, 2], [-11, 5], [-17, 4]] },
    C: { front: [[[[-14, 1], [-15, -9], [-11, -20], [-4, -24], [1, -19], [1, 0]], 2], [[[-15, -9], [-11, -20], [-4, -24], [-1, -20], [-7, -14]], 4], [[[1, -1], [0, -14], [5, -19], [12, -16], [15, -6], [14, 1]], 1], [[[0, -14], [5, -19], [12, -16], [9, -11], [3, -10]], 3], [[[-1, -20], [1, -19], [1, -8], [-1, -8]], 0]],
      lip: [[-15, -5], [-8, -7], [0, -5], [7, -6], [15, -4], [14, 2], [10, 1], [6, 0], [1, 1], [-3, 0], [-7, 1], [-14, 3]],
      back: [[-14, -5], [14, -5], [15, 3], [11, 5], [7, 3], [-6, 3], [-8, 6], [-14, 6]] },
    D: { front: [[[[-18, 1], [-19, -5], [-14, -12], [-6, -14], [-2, -9], [-1, 0]], 1], [[[-19, -5], [-14, -12], [-6, -14], [-3, -10], [-10, -7]], 3], [[[-9, 0], [-8, -13], [-1, -20], [9, -19], [15, -11], [16, 0]], 2], [[[-8, -13], [-1, -20], [9, -19], [11, -15], [1, -11]], 4], [[[11, -15], [15, -11], [16, 0], [10, -1]], 1]],
      lip: [[-18, -2], [-10, -4], [-4, -6], [5, -5], [16, -5], [16, 1], [11, 3], [7, 1], [3, 0], [-3, 1], [-7, 0], [-12, 1], [-18, 2]],
      back: [[-17, -4], [15, -4], [16, 3], [11, 6], [7, 4], [6, 2], [-6, 2], [-9, 4], [-17, 4]] },
  };
  const hash = (a, b, c) => { let n = (Math.imul(a, 73856093) ^ Math.imul(b, 19349663) ^ Math.imul(c, 83492791)) >>> 0; n = Math.imul(n ^ (n >>> 13), 1274126177) >>> 0; return ((n ^ (n >>> 16)) >>> 0) / 4294967296; };
  const inside = (p, X, Y) => { let r = false; for (let i = 0, j = p.length - 1; i < p.length; j = i++) if ((p[i][1] > Y) !== (p[j][1] > Y) && X < (p[j][0] - p[i][0]) * (Y - p[i][1]) / (p[j][1] - p[i][1]) + p[i][0]) r = !r; return r; };
  function draw(kind, side) { const k = KINDS[kind], t = new Array(W * W).fill(null), seed = kind.charCodeAt(0), each = (f) => { for (let y = 0; y < W; y++) for (let x = 0; x < W; x++) f(x, y, x + 0.5 - 32, y + 0.5 - 40); };
    if (side === 'back') each((x, y, X, Y) => { if (!inside(k.back, X, Y)) return; t[y * W + x] = Math.abs(X + 0.5) < 8 && Y < 3 ? -1 : inside(k.back, X - Math.sign(X) * 1.2, Y + 1.2) ? 2 : 1; });
    else { for (const [p, v] of k.front) each((x, y, X, Y) => { if (inside(p, X, Y)) t[y * W + x] = v; });
      // the lip: a lit edge along its top, its face, and a dark row where it hangs over the hollow
      each((x, y, X, Y) => { if (inside(k.lip, X, Y)) t[y * W + x] = !inside(k.lip, X, Y - 1) ? 4 : !inside(k.lip, X, Y + 1) ? 0 : !inside(k.lip, X, Y + 2) ? 1 : X > 9 ? 2 : 3; }); }
    // the grain: short strokes, two or three pixels, one tone up or down, thickest on the lit faces
    const g = t.slice(); for (let y = 0; y < W; y++) for (let x = 0; x < W; x++) { const v = t[y * W + x]; if (v == null || v < 1) continue; const h = hash(x, y, seed + (side === 'back' ? 50 : 0)); if (h > 0.10) continue; const d = h < 0.062 ? -1 : 1, n = 2 + (hash(x, y, 9) < 0.4 ? 1 : 0); let ok = true; for (let i = 0; i < n; i++) if (t[y * W + x + i] !== v || g[y * W + x + i] !== v) ok = false; if (ok) for (let i = 0; i < n; i++) g[y * W + x + i] = Math.max(0, Math.min(4, v + d)); }
    const o = new Uint8ClampedArray(W * W * 4); g.forEach((v, i) => { if (v != null) o.set([...K.rgb(K.inWater(v < 0 ? HOLE : STONE[v])), 255], i * 4); }); return o; }
  root.DenStones2 = { KINDS: Object.keys(KINDS), draw, STONE, HOLE };
})(typeof globalThis !== 'undefined' ? globalThis : this);
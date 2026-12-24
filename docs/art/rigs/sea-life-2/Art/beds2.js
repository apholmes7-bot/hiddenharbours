/* THE BEDS AND THE CLAM'S JET.
   Beds2.render(kind, state, variant): the old cover, pixel for pixel, so every piece still joins its neighbours.  Inside it the MUSSELS sit
   in uneven clumps, heaped in the middle, thin at the edge, bare mud and a stray shell between; the OYSTERS are broad flat shells laid
   over one another like dropped plates, each with a pale frilled edge above and its own shade below.  No shell is cut by a piece's edge.
   Beds2.squirt(frame): 32 x 32, its foot on the bottom row at the lip of the hole: a thin arc that rises, leans over and breaks up.
   Exposes globalThis.Beds2. */
(function (root) {
  'use strict';
  const B = root.ShellfishBeds, K = root.SeaLifeColours, D = root.PixelDraw, W = 64, H = 40;
  const hash = (a, b, c) => { let n = (Math.imul(a, 73856093) ^ Math.imul(b, 19349663) ^ Math.imul(c, 83492791)) >>> 0; n = Math.imul(n ^ (n >>> 13), 1274126177) >>> 0; return ((n ^ (n >>> 16)) >>> 0) / 4294967296; };
  // 0 dark edge, 1 shade, 2 body, 3 lit, 4 rim
  const SHELLS = {
    mussel: [['.33.', '3221', '.00.'], ['.33', '321', '20.'], ['33.', '123', '.02'], ['33', '22', '20', '.0'], ['332', '100']],
    oyster: [['.4444.', '433334', '333332', '.22200'], ['.444..', '433344', '333332', '222200', '.000..'], ['..4444', '.43333', '433332', '333220', '.0000.'], ['4444.', '33334', '33332', '22200'], ['.444.', '43334', '33332', '32220', '.000.']],
  };
  const COL = { mussel: { ink: ['#121318', '#1d1f26', '#2b2e39', '#4b5162', '#4b5162'], gap: ['#3b342c', '#463d33', '#51473b'] }, oyster: { ink: ['#3b332c', '#6a6053', '#8b806f', '#a39884', '#c0b69f'], gap: ['#332c26', '#3f362e', '#4a4037'] } };
  function render(kind, state, variant) {
    const cover = B.render(kind, state, variant).rgba, P = COL[kind], seed = 97 * B.KINDS.indexOf(kind) + 31 * B.VARIANTS.indexOf(variant) + 7, c = new Array(W * H).fill(null), own = new Int32Array(W * H).fill(-1), free = new Uint8Array(W * H), hexOf = (i) => K.hex([cover[i * 4], cover[i * 4 + 1], cover[i * 4 + 2]]);
    for (let i = 0; i < W * H; i++) if (cover[i * 4 + 3]) free[i] = state === 'bare' && hexOf(i) === B.PAL[kind].scuff ? 2 : 1;
    // the ground between: mud with a short stroke of lighter or darker here and there
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (free[y * W + x]) { const h = hash(x >> 1, y, seed + 40); c[y * W + x] = P.gap[free[y * W + x] === 2 ? 2 : h < 0.22 ? 0 : h > 0.86 ? 2 : 1]; }
    const heaps = []; if (kind === 'mussel') for (let gy = 0; gy < 5; gy++) for (let gx = 0; gx < 7; gx++) if (hash(gx, gy, seed + 11) > 0.16) heaps.push([gx * 10 + hash(gx, gy, seed + 12) * 8, gy * 9 + hash(gx, gy, seed + 13) * 7, (state === 'full' ? 4.5 : 3.6) + hash(gx, gy, seed + 14) * 4.5]);
    const heap = (x, y) => { let b = 0; for (const [a, d, r] of heaps) b = Math.max(b, 1 - Math.hypot(x - a, (y - d) * 1.25) / r); return b; };
    const S = SHELLS[kind]; let shells = 0;
    const lay = (x, y, s, up) => { const px = []; s.forEach((r, j) => r.split('').forEach((ch, i) => { if (ch !== '.') px.push([x + i, y + j, +ch]); }));
      for (const [a, b] of px) if (a < 0 || b < 0 || a >= W || b >= H || free[b * W + a] !== 1) return; const id = shells++;
      for (const [a, b, t] of px) { c[b * W + a] = P.ink[Math.max(0, Math.min(4, t + up))]; own[b * W + a] = id; } };
    for (let y = 0; y < H; y++) { const xs = Array.from({ length: W }, (_, x) => x).sort((a, b) => hash(a, y, seed + 1) - hash(b, y, seed + 1));
      for (const x of xs) { const h = hash(x, y, seed + 2), s = S[Math.floor(hash(x, y, seed + 3) * S.length)];
        if (kind === 'mussel') { const e = heap(x + 1.5, y + 1); if (e <= 0 ? h < (state === 'full' ? 0.035 : 0.012) : h < 0.16 + 0.12 * e) lay(x, y, s, e > 0.45 ? 0 : -(hash(x, y, seed + 5) < 0.5 ? 1 : 0)); }
        else if (h < 0.060) lay(x, y, s, hash(x, y, seed + 5) < 0.35 ? -1 : 0); else if (h > 0.97) lay(x, y, h > 0.985 ? ['.44', '433', '220'] : ['44.', '333', '022'], -1); } }
    return { w: W, h: H, rgba: paint(D.tidy(c, W, H), W, H), shells };
  }
  function paint(c) { const o = new Uint8ClampedArray(c.length * 4); c.forEach((h, i) => { if (h) o.set([...K.rgb(h), 255], i * 4); }); return o; }
  const cap = (s) => s[0].toUpperCase() + s.slice(1), pieces = () => B.KINDS.flatMap((k) => B.STATES.flatMap((s) => B.VARIANTS.map((v) => ({ file: `${cap(k)}Bed_${cap(s)}_${cap(v)}.png`, k, s, v }))));
  /* the jet, as strokes [x, y] from its foot (16, 31): every stroke is one run of pixels, two or more long, one tone; W lit, m body, s far shade */
  const WET = { W: '#dbe9ea', m: '#b4d0d5', s: '#8fb3bb' };
  const JET = [
    { m: [[0, 0], [1, 0], [0, -1], [0, -2]], W: [[0, -3], [0, -4]] },
    { m: [[0, 0], [1, 0], [0, -1], [0, -2], [0, -3], [0, -4], [0, -5], [0, -6]], W: [[-1, -7], [-1, -8], [-1, -9], [-1, -10], [-1, -11], [-2, -12], [-2, -13], [-2, -14]] },
    { m: [[0, 0], [1, 0], [0, -1], [0, -2], [0, -3], [0, -4], [0, -5], [-1, -6], [-1, -7], [-1, -8], [-1, -9], [-1, -10], [-1, -11]], W: [[-2, -12], [-2, -13], [-2, -14], [-2, -15], [-3, -16], [-3, -17], [-3, -18], [-4, -19], [-4, -20], [-5, -21], [-6, -22], [-7, -22], [-8, -22]], s: [[-10, -21], [-11, -20], [-11, -19], [-13, -16], [-13, -15], [-14, -11], [-14, -10]] },
    { m: [[0, 0], [1, 0], [0, -1], [-1, -5], [-1, -6], [-2, -11], [-2, -12], [-2, -13]], W: [[-4, -17], [-4, -18], [-7, -20], [-8, -20], [-11, -18], [-11, -17]], s: [[-13, -12], [-13, -11], [-14, -6], [-14, -5], [-12, -1], [-13, -1]] },
  ];
  function squirt(f) { const c = new Array(32 * 32).fill(null); for (const t in JET[f]) for (const [x, y] of JET[f][t]) c[(31 + y) * 32 + 16 + x] = WET[t]; return paint(c); }
  root.Beds2 = { render, pieces, squirt, WET, COL };
})(typeof globalThis !== 'undefined' ? globalThis : this);
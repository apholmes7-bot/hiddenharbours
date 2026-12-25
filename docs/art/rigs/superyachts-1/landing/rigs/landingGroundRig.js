/* Hidden Harbours: the ground of a helicopter landing place, 16 x 16 m, in three kinds: a mown field, raked gravel, a quay corner.
   Plain script, no packages: installs LandingGround.

     LandingGround.ground(kind, { season, corner })   -> { w, h, px, py, rgba }     the place as it lies
     LandingGround.blown(kind, frame, { season })     -> the same: what the rotor's wind does, frame 0..5
     LandingGround.snow(kind, { corner })             -> the same: snow swept off the circle

   32 px to the metre both ways: flat ground is drawn square on the map. (px, py) is the middle of the circle.
   Marks, not dots: a blade, a stone, a rake's stroke, a lobe, each in one flat tone. A pixel is solid or it is not there.
   No light, no shade and no lamp is painted in. The same call always gives the same picture. */
(function (root) {
  'use strict';
  const M = 32, HALF = 8, KINDS = ['field', 'gravel', 'quay'], SEASONS = ['spring', 'summer', 'autumn', 'winter'], CORNERS = ['se', 'sw', 'inland'], FRAMES = 6;
  // the mark, in metres from the middle, the same on every kind: one ring and three short bars that point at the middle.
  // One of the bars always lies due north. No letter, no number, no cross.
  const MARK = { ringIn: 5.18, ringOut: 5.62, barIn: 3.45, barOut: 4.75, barWidth: 0.52, bars: 3 };
  const CLEAR = 6.6, CUT = 7.05;                         // the clear circle; where the mowing, the rake or the paving's own field ends
  const GATE = { field: -90, gravel: 180, quay: 90 };    // the way from the middle to the gate, in degrees, 0 east, 90 north

  // ---- colours. Five tones from dark to light, each list as the game's own ground has it ------------------------------------
  // grass: ground pass 10's season rows (Lawn_Hi cutA..C, Lawn_Lo letC, Grass_Hi rankA..D and straw, Grass_Lo thinA..B)
  const G = {
    cutA: { spring: '#425731 #576d38 #6d873f #798b43 #8d9652', summer: '#394f31 #496337 #5c793e #6a7e42 #808b52', autumn: '#3e5032 #516438 #667b40 #738044 #878d53', winter: '#545645 #6e6c52 #8c8562 #958963 #a4946d' },
    cutB: { spring: '#475a32 #5c7139 #748c41 #809045 #929a54', summer: '#3e5333 #4f683a #648042 #718546 #869055', autumn: '#425433 #576a3b #6d8243 #798747 #8d9256', winter: '#565747 #716e55 #8f8865 #988c65 #a6976f' },
    cutC: { spring: '#3e5331 #516837 #66803e #738542 #879052', summer: '#364b2f #465e35 #57733c #657941 #7c8651', autumn: '#3b4c31 #4c5f37 #5f743e #6d7a42 #828752', winter: '#525343 #6b6950 #88815f #928660 #a1916b' },
    let: { spring: '#35462c #455730 #566a35 #64713a #7c804b', summer: '#30412e #3d5033 #4b6038 #5b683d #73794e', autumn: '#35422f #445134 #55613b #646940 #7b7950', winter: '#494b3e #605d48 #797255 #847857 #968663' },
    rankA: { spring: '#2f3e28 #3e4d2c #4e5e2f #5e6735 #787948', summer: '#243728 #2e432c #39512f #4b5b35 #686f48', autumn: '#414231 #565338 #6f6640 #7c6e44 #907e54', winter: '#434234 #58533b #716644 #7e6e48 #917e58' },
    rankB: { spring: '#37442a #48552d #5b6832 #6a7038 #81804a', summer: '#2a3c2a #35492e #435933 #546239 #70754b', autumn: '#4a4935 #635c3d #7f7247 #8a794b #9c875a', winter: '#4a4938 #635d42 #7f734d #8a7950 #9c885e' },
    rankC: { spring: '#2b3a27 #36472a #44562d #556033 #717247', summer: '#213426 #2a3e29 #334a2c #465533 #646946', autumn: '#373e2e #494d34 #5d5e3a #6c673f #837950', winter: '#3a3b30 #4c4835 #61583d #6f6142 #867452' },
    rankD: { spring: '#3f472d #535933 #6a6f39 #77763e #8d8550', summer: '#2f3f29 #3d4f2c #4d6031 #5d6837 #777a49', autumn: '#504f38 #6c6443 #8b7d4e #958251 #a58f5f', winter: '#504f3d #6b6549 #8a7e57 #948359 #a49065' },
    straw: { spring: '#515237 #68653f #837c49 #8d814c #9d8d5a', summer: '#36432c #455330 #556335 #636a3a #797a4b', autumn: '#5b583c #766e45 #948651 #9c8a53 #aa9560', winter: '#5b5a47 #767155 #968b64 #9e8f65 #ab986e' },
    thin: { spring: '#465034 #5a643b #717a43 #7c7f47 #8f8c56', summer: '#455036 #5a643d #707946 #7c7e49 #8e8b57', autumn: '#4e4f3a #656244 #7f774e #897c51 #99895e', winter: '#565546 #706a54 #8d8263 #968664 #a4926d' },
  };
  // stone, gravel, shell and wood: road kit 4's own five tones of the same names. limed: conc3 with a coat of lime on it
  const C = {
    conc: '#565c5b #777a74 #9c9c92 #a59e8e #b2a791', conc2: '#4f5655 #6c706c #8e8f87 #989384 #a89d89', granite: '#434b4d #646867 #8b8b87 #989083 #ac9d89', granite2: '#3c4448 #595e60 #7b7c7c #8a837a #a09381',
    fines: '#4f5049 #716b5c #978a74 #a18f73 #b09b7c', gravel: '#444846 #66635c #8e8477 #9a8a75 #ae997e', shell: '#817f72 #a59e8c #c4b9a0 #cdc2a8 #d8cfb8', stone: '#3a4243 #585b5a #7d7b76 #8c8374 #a4947e', gravel2: '#585952 #807b6e #b0a38e #b7a589 #c4ad8e', plank: '#414442 #5d5b54 #7e776b #8c7e6b #a18f75', plank3: '#4d493e #70614d #9a8061 #a48662 #b4956f', pile: '#282a28 #39322d #4d3e33 #624e3a #826a51',
    limed: '#6e716a #92938a #b7b5a8 #c8c5b7 #d6d3c5', paint: '#8c928e #a9aca4 #c3c4ba #cfcec3 #d9d6c9', iron: '#0e1114 #171b21 #232a32 #333c46 #4a555f', snow: '#8fa3b0 #b3c4cd #d3dfe3 #e6eef0 #f5f9f8', spray: '#7f979c #a3b8ba #c4d3d2 #dbe5e2 #eff4f0', wet: '#3a4446 #4f5a5b #6a7373 #7f8683 #97998f',
  };
  const hexInt = (h) => { const n = parseInt(h.slice(1), 16); return (0xff000000 | (n & 255) << 16 | (n >> 8 & 255) << 8 | n >> 16) >>> 0; };
  const ramp = (s) => s.split(' ').map(hexInt), RC = {}; for (const k in C) RC[k] = ramp(C[k]);
  const pals = (season) => { const o = Object.assign({}, RC); for (const k in G) o[k] = ramp(G[k][season] || G[k].summer); return o; };

  // ---- numbers out of a place, never out of a clock ----------------------------------------------------------------------------
  const imul = Math.imul, floor = Math.floor;
  const hash = (x, y, s) => { let h = imul(x | 0, 374761393) ^ imul(y | 0, 668265263) ^ imul((s | 0) + 11, 1274126177); h = imul(h ^ h >>> 13, 1103515245); h = imul(h ^ h >>> 16, 1597334677); return ((h ^ h >>> 15) >>> 0) / 4294967296; };
  const vn = (x, y, s) => { const i = floor(x), j = floor(y), u = x - i, v = y - j, a = u * u * (3 - 2 * u), b = v * v * (3 - 2 * v), t = hash(i, j, s), q = hash(i + 1, j, s), r = hash(i, j + 1, s), w = hash(i + 1, j + 1, s); return (t + (q - t) * a) * (1 - b) + (r + (w - r) * a) * b; };
  const lerp = (a, b, t) => a + (b - a) * t, clamp = (v, a, b) => v < a ? a : v > b ? b : v, R8 = Math.PI / 180;

  // ---- a sheet to draw on. Metres from the middle, x east, y north ----------------------------------------------------------------
  function sheet(half) {
    const w = Math.round(half * 2 * M), h = w, d = new Uint32Array(w * h), S = { w, h, px: w / 2, py: h / 2, d };
    S.put = (X, Y, c) => { if (X >= 0 && Y >= 0 && X < w && Y < h) d[Y * w + X] = c; };
    S.at = (X, Y) => X >= 0 && Y >= 0 && X < w && Y < h ? d[Y * w + X] : 0;
    S.each = (fn) => { for (let Y = 0, j = 0; Y < h; Y++) for (let X = 0; X < w; X++, j++) { const x = (X + 0.5 - S.px) / M, y = (S.py - Y - 0.5) / M, c = fn(x, y, X, Y, d[j]); if (c !== undefined) d[j] = c; } };
    S.box = (x0, y0, x1, y1, fn) => { const X0 = Math.max(0, Math.floor(S.px + x0 * M)), X1 = Math.min(w, Math.ceil(S.px + x1 * M)), Y0 = Math.max(0, Math.floor(S.py - y1 * M)), Y1 = Math.min(h, Math.ceil(S.py - y0 * M)); for (let Y = Y0; Y < Y1; Y++) for (let X = X0; X < X1; X++) { const c = fn((X + 0.5 - S.px) / M, (S.py - Y - 0.5) / M, X, Y, d[Y * w + X]); if (c !== undefined) d[Y * w + X] = c; } };
    // no dots: a patch of one tone smaller than `least` pixels goes over to the tone that touches it most
    S.calm = (least) => { const lab = new Int32Array(w * h).fill(-1), Q = new Int32Array(w * h); for (let s0 = 0; s0 < w * h; s0++) { if (lab[s0] >= 0 || !d[s0]) continue; const c = d[s0]; let n = 0, e = 0; Q[e++] = s0; lab[s0] = s0; while (n < e) { const j = Q[n++], x = j % w; for (const q of [x ? j - 1 : -1, x < w - 1 ? j + 1 : -1, j - w, j + w]) if (q >= 0 && q < w * h && lab[q] < 0 && d[q] === c) { lab[q] = s0; Q[e++] = q; } } if (e >= least) continue; const T = new Map(); for (let k = 0; k < e; k++) { const j = Q[k], x = j % w; for (const q of [x ? j - 1 : -1, x < w - 1 ? j + 1 : -1, j - w, j + w]) if (q >= 0 && q < w * h && d[q] !== c) T.set(d[q], (T.get(d[q]) || 0) + 1); } let b = c, m = 0; for (const [t, v] of T) if (v > m || (v === m && t > b)) { m = v; b = t; } for (let k = 0; k < e; k++) d[Q[k]] = b; } };
    S.done = () => ({ w, h, px: w / 2, py: h / 2, rgba: new Uint8ClampedArray(d.buffer.slice(0)) });
    return S; }
  const inside = (P, x, y) => { let c = false; for (let i = 0, j = P.length - 1; i < P.length; j = i++) { const a = P[i], b = P[j]; if ((a[1] > y) !== (b[1] > y) && x < (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1]) + a[0]) c = !c; } return c; };
  const bounds = (P) => P.reduce((o, p) => [Math.min(o[0], p[0]), Math.min(o[1], p[1]), Math.max(o[2], p[0]), Math.max(o[3], p[1])], [1e9, 1e9, -1e9, -1e9]);
  const shape = (S, P, fn) => { const b = bounds(P); S.box(b[0], b[1], b[2], b[3], (x, y, X, Y, was) => inside(P, x, y) ? (typeof fn === 'function' ? fn(x, y, X, Y, was) : fn) : undefined); };
  // a flat stone: one tone, a lighter lip toward the upper left, a darker one toward the lower right
  function stone(S, P, tone, creep) { const e = 1.15 / M, b = bounds(P); S.box(b[0], b[1], b[2], b[3], (x, y, X, Y) => { if (!inside(P, x, y)) return undefined; if (creep) { const g = 3.6 / M * Math.max(0, vn(X / 5, Y / 4, creep) - 0.46) * 1.9; if (g > 0.012 && !(inside(P, x + g, y) && inside(P, x - g, y) && inside(P, x, y + g) && inside(P, x, y - g))) return undefined; } return !inside(P, x + e, y - e) ? tone[0] : !inside(P, x - e, y + e) ? tone[2] : tone[1]; }); }
  // a block with worn corners: middle, half length along a, half width, its angle
  function slabAt(cx, cy, hl, hw, a, seed, wear) { const c = Math.min(hl, hw) * 0.34 * (wear == null ? 1 : wear), ca = Math.cos(a), sa = Math.sin(a), j = (k) => (hash(k, seed, 5) - 0.5) * 0.05 * (wear == null ? 1 : wear), P = [[-hl + c, -hw], [hl - c, -hw], [hl, -hw + c], [hl, hw - c], [hl - c, hw], [-hl + c, hw], [-hl, hw - c], [-hl, -hw + c]]; return P.map(([u, v], k) => { u += j(k); v += j(k + 9); return [cx + u * ca - v * sa, cy + u * sa + v * ca]; }); }

  // ---- the mark's own shape: how far outside it a place lies, 0 or less inside --------------------------------------------------
  const BARS = [90, 210, 330].map((a) => a * R8);
  function markAt(x, y) { const r = Math.hypot(x, y); let d = Math.max(MARK.ringIn - r, r - MARK.ringOut), id = 0; BARS.forEach((a, k) => { const u = x * Math.cos(a) + y * Math.sin(a), v = -x * Math.sin(a) + y * Math.cos(a), e = Math.max(MARK.barIn - u, u - MARK.barOut, Math.abs(v) - MARK.barWidth / 2); if (e < d) { d = e; id = k + 1; } }); return [d, id]; }

  // ---- grass ----------------------------------------------------------------------------------------------------------------------
  // short turf: two mowings that lie the other way, a tone apart, and clumps a few blades wide
  function turf(P, x, y, X, Y) { const r = Math.hypot(x, y) + (vn(X / 21, Y / 17, 3) - 0.5) * 0.09, band = Math.floor((CUT - r) / 0.62), K = band & 1 ? P.cutB : P.cutA, n = vn(X / 4.6, Y / 2.6, 21), m = vn(X / 26, Y / 20, 22); return n > 0.80 ? K[3] : n < 0.16 ? K[1] : m > 0.60 && n < 0.42 ? P.cutC[2] : K[2]; }
  // one blade: h pixels tall from its foot, bent by lean at the tip
  function blade(S, X, Y, h, lean, K, wide) { for (let t = 0; t < h; t++) { const u = t / h, x = Math.round(X + lean * u * u), c = u < 0.34 ? K[1] : u < 0.78 ? K[2] : K[3]; S.put(x, Y - t, c); if (wide && u < 0.62) S.put(x + 1, Y - t, u < 0.3 ? K[0] : K[1]); } }
  function tuft(S, X, Y, size, K, seed, out) { const n = 4 + Math.floor(hash(X, Y, seed) * 4); S.put(X - 2, Y, K[0]); for (let k = -3; k <= 3; k++) { S.put(X + k, Y, K[0]); if (Math.abs(k) < 3) S.put(X + k, Y - 1, K[1]); } for (let k = 0; k < n; k++) { const s = (k - (n - 1) / 2) / n * 2; blade(S, X + Math.round(s * 3), Y, Math.round(size * (1 - Math.abs(s) * 0.35) * (0.8 + hash(X + k, Y, seed + 1) * 0.35)), s * size * 0.42 + (out || 0), K, k % 2 === 0); } }
  // tufts standing along the edge of a circle, back ones first, so the near ones stand in front
  function rim(S, P, o) { const T = [], names = ['rankA', 'rankB', 'rankC', 'rankD', 'rankA', 'rankB', 'straw']; for (let k = 0; k < o.n; k++) { const a = (k + hash(k, 1, o.seed) * 0.9) / o.n * Math.PI * 2, u = Math.pow(hash(k, 2, o.seed), o.p || 1.5), r = lerp(o.r0, o.r1, u); if (o.keep && !o.keep(a, r, k)) continue; T.push([Math.round(S.px + Math.cos(a) * r * M), Math.round(S.py - Math.sin(a) * r * M), Math.round(lerp(o.big, o.small, u) * (0.85 + hash(k, 3, o.seed) * 0.3)), names[Math.floor(hash(k, 4, o.seed) * names.length)], Math.cos(a) * 1.5]); }
    T.sort((a, b) => a[1] - b[1] || a[0] - b[0]); for (const [X, Y, s, n, l] of T) tuft(S, X, Y, s, P[n], o.seed + 7, l); }

  // ==== 1. the mown field =============================================================================================================
  function field(S, P) {
    const edge = (x, y, X, Y) => Math.hypot(x, y) - CUT + (vn(X / 9, Y / 7, 41) - 0.5) * 0.16;
    // the longer grass's own floor, laid in lobes that end where they like
    S.each((x, y, X, Y) => { const r = Math.hypot(x, y), a = Math.atan2(y, x), lob = 7.34 + (vn(a * 9 + 40, 2, 42) - 0.5) * 0.7 + (vn(X / 6, Y / 5, 43) - 0.5) * 0.40; if (r > lob) return undefined; const e = edge(x, y, X, Y); if (e <= 0) return turf(P, x, y, X, Y); const n = vn(X / 5, Y / 3, 44); return n > 0.60 ? P.rankB[2] : n < 0.34 ? P.rankA[1] : P.rankA[2]; });
    // where feet go: a thin way in from the gate, and a worn patch in the middle where skids have stood
    const g = GATE.field * R8, wx = Math.cos(g), wy = Math.sin(g);
    S.each((x, y, X, Y, was) => { if (!was) return undefined; const u = x * wx + y * wy, v = -x * wy + y * wx, n = (vn(X / 7, Y / 6, 51) - 0.5) * 0.5 + (vn(X / 3, Y / 2.4, 52) - 0.5) * 0.3, way = u > 1.6 && u < 7.55 ? Math.abs(v + Math.sin(u * 1.1) * 0.14) - 0.30 + n * 0.62 : 9, mid = Math.hypot(x, y * 1.1) - 1.30 + (vn(X / 15, Y / 11, 54) - 0.5) * 2.3 + n * 0.5, d = Math.min(way, mid); if (d > 0) return undefined; const m = vn(X / 4.4, Y / 2.6, 53); return m > 0.74 ? P.thin[3] : m < 0.24 ? P.cutC[2] : P.thin[2]; }); S.calm(5);
    // the mark in flush stones, limed; turf creeps over their edges
    const tones = [[RC.limed[1], RC.limed[2], RC.limed[3]], [RC.limed[1], RC.limed[3], RC.limed[4]], [RC.conc[1], RC.limed[2], RC.limed[3]], [RC.limed[1], RC.conc[4], RC.limed[3]]];
    const mid = (MARK.ringIn + MARK.ringOut) / 2, hw = (MARK.ringOut - MARK.ringIn) / 2;
    let a = 0.02, k = 0; const N = []; while (a < Math.PI * 2 - 0.05) { const l = 0.40 + hash(k, 7, 62) * 0.34; N.push([a, l]); a += (l + 0.07) / mid; k++; } const slack = (Math.PI * 2 - a + 0.02) / N.length; N.forEach(([q, l], i) => { const at = q + i * slack + l / 2 / mid; stone(S, slabAt(Math.cos(at) * mid, Math.sin(at) * mid, l / 2, hw * (0.92 + hash(i, 8, 62) * 0.16), at + Math.PI / 2, i + 100), tones[Math.floor(hash(i, 9, 62) * 4)], 61); });
    BARS.forEach((b, i) => { let u = MARK.barIn, j = 0; while (u < MARK.barOut - 0.1) { const l = Math.min(MARK.barOut - u, 0.36 + hash(i, j, 63) * 0.16), ll = MARK.barOut - u - l < 0.2 ? MARK.barOut - u : l, c = u + ll / 2; stone(S, slabAt(Math.cos(b) * c, Math.sin(b) * c, ll / 2 - 0.03, MARK.barWidth / 2, b, i * 10 + j + 300), tones[Math.floor(hash(i, j, 64) * 4)], 61); u += ll; j++; } });
    rim(S, P, { n: 430, r0: 7.10, r1: 7.80, big: 12, small: 6, seed: 70, p: 1.1, keep: (q, r) => Math.abs(Math.atan2(Math.sin(q - g), Math.cos(q - g))) * r > 0.62 });
  }

  // ==== 2. gravel, raked, with a flush timber edge ==================================================================================
  function bed(x, y, X, Y) { const n = vn(X / 11, Y / 8, 81), m = vn(X / 5, Y / 3.6, 82); return m > 0.80 ? RC.gravel2[1] : m < 0.17 ? RC.stone[2] : n > 0.62 ? RC.fines[2] : RC.gravel[2]; }
  function gravel(S, P) {
    const E = 7.06, W = 0.24, n = 16, corner = (k, r) => { const a = (k + 0.5) / n * Math.PI * 2; return [Math.cos(a) * r, Math.sin(a) * r]; }, poly = (r) => Array.from({ length: n }, (_, k) => corner(k, r)), ci = 1 / Math.cos(Math.PI / n), inP = poly(E * ci), outP = poly((E + W) * ci);
    // a little gravel that has walked over the edge, then the bed itself
    S.each((x, y, X, Y) => { const a = Math.atan2(y, x), m = Math.PI * 2 / n, q = ((a % m) + m) % m - m / 2, flat = Math.hypot(x, y) * Math.cos(q), over = flat - E - W; if (over < 0) return bed(x, y, X, Y); return over < Math.pow(Math.max(0, vn(a * 7 + 40, 5, 83) - 0.42), 1.2) * 0.85 + (vn(X / 5, Y / 4, 84) - 0.62) * 0.3 ? (vn(X / 6, Y / 4, 85) > 0.6 ? RC.stone[2] : RC.gravel[2]) : undefined; });
    S.calm(6);
    // the rake: straight pulls side by side, five teeth to a pull, each line broken where the rake was lifted
    const T = -0.30, ca = Math.cos(T), sa = Math.sin(T); for (let v = -7.4, row = 0; v < 7.4; v += 0.17, row++) { const pull = Math.floor(row / 5); if (row % 5 === 4) continue; let u = -7.6 + hash(pull, 0, 86) * 1.4, k = 0; while (u < 7.6) { const l = 1.0 + hash(row, k, 87) * 2.6, gap = 0.12 + hash(pull, k, 88) * 0.7, c = hash(row, k, 89); for (let q = u; q < u + l; q += 0.7 / M) { const w = v + Math.sin(q * 1.3 + pull * 2.1) * 0.05, x = q * ca - w * sa, y = q * sa + w * ca; if (!inside(inP, x, y)) continue; const X = Math.floor(S.px + x * M), Y = Math.floor(S.py - y * M); S.put(X, Y, c > 0.30 ? RC.gravel2[1] : RC.gravel[3]); if (c > 0.75) S.put(X, Y - 1, RC.fines[3]); } u += l + gap; k++; } }
    // stones big enough to see one by one
    for (let k = 0; k < 900; k++) { const a = hash(k, 1, 90) * Math.PI * 2, r = Math.sqrt(hash(k, 2, 90)) * 7.0, X = Math.round(S.px + Math.cos(a) * r * M), Y = Math.round(S.py - Math.sin(a) * r * M), w = 3 + Math.floor(hash(k, 3, 90) * 2), t = hash(k, 4, 90), K = t > 0.6 ? RC.gravel2 : t > 0.25 ? RC.conc2 : RC.stone; for (let i = 0; i < w; i++) { S.put(X + i, Y, K[3]); S.put(X + i, Y + 1, K[2]); if (i > 0) S.put(X + i, Y + 2, K[0 + 1]); } }
    // the mark in white shell between flush laths
    const L = 0.075;
    S.each((x, y, X, Y, was) => { if (!was) return undefined; const [d, id] = markAt(x, y), e = d + (vn(X / 5, Y / 4, 91) - 0.5) * 0.03; if (d > L) return undefined; if (e > 0) { const r = Math.hypot(x, y), a = id ? 0 : Math.atan2(y, x) * r / 1.35, cut = !id && a - Math.floor(a) < 0.035; return cut ? RC.pile[1] : d > L * 0.5 ? RC.pile[3] : RC.plank3[1]; } const m = vn(X / 3.2, Y / 2.6, 92), q = vn(X / 9, Y / 8, 93); return m > 0.80 ? RC.shell[4] : m < 0.16 ? RC.shell[1] : q > 0.55 ? RC.shell[3] : RC.shell[2]; });
    // where feet go, the shell is trodden thin and the rake's lines are lost
    S.each((x, y, X, Y, was) => { if (!was) return undefined; const n0 = (vn(X / 7, Y / 6, 94) - 0.5) * 0.7 + (vn(X / 3, Y / 2.4, 95) - 0.5) * 0.3, way = x < -1.7 && x > -7.05 ? Math.abs(y + Math.sin(x * 1.2) * 0.12) - 0.27 + n0 * 0.7 : 9, mid = Math.hypot(x, y * 1.1) - 1.25 + (vn(X / 15, Y / 11, 98) - 0.5) * 2.3 + n0 * 0.5; if (Math.min(way, mid) > 0) return undefined; const [d] = markAt(x, y); if (d <= 0) return vn(X / 6, Y / 4, 96) > 0.55 ? RC.shell[1] : undefined; if (d <= L) return undefined; return vn(X / 8, Y / 5, 97) > 0.66 ? RC.fines[1] : RC.gravel2[1]; }); S.calm(4);
    // the edge: boards let in flush, a peg inside each joint
    for (let k = 0; k < n; k++) { const a = inP[k], b = inP[(k + 1) % n], c = outP[(k + 1) % n], d = outP[k], K = hash(k, 1, 98) > 0.42 ? RC.plank3 : RC.plank, m = [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2], l = Math.hypot(...m), nx = m[0] / l, ny = m[1] / l, tx = -ny, ty = nx, up = ny - nx > 0;
      shape(S, [a, b, c, d], (x, y, X, Y) => { const v = x * nx + y * ny - E, u = x * tx + y * ty; if (Math.abs(u) > Math.hypot(b[0] - a[0], b[1] - a[1]) / 2 - 0.03) return RC.pile[0]; if (up ? v < 0.035 : v > W - 0.035) return RC.pile[1]; if (up ? v > W - 0.045 : v < 0.045) return K[3]; return vn(u * 2.4 + k * 9, v * 11, 99) > 0.68 ? K[1] : K[2]; });
      for (const s of [-1, 1]) { const q = [m[0] * (1 - 0.05 / l) + tx * s * 1.12, m[1] * (1 - 0.05 / l) + ty * s * 1.12]; const X = Math.floor(S.px + (q[0] + nx * 0.17) * M), Y = Math.floor(S.py - (q[1] + ny * 0.17) * M); S.put(X, Y, RC.iron[2]); S.put(X + 1, Y, RC.iron[3]); S.put(X, Y + 1, RC.iron[1]); S.put(X + 1, Y + 1, RC.iron[2]); } }
    rim(S, P, { n: 300, r0: 7.40, r1: 7.80, big: 9, small: 6, seed: 170, p: 1.2, keep: (q, r, k) => vn(q * 3.2 + 30, 1, 171) > 0.32 && Math.abs(Math.atan2(Math.sin(q - Math.PI), Math.cos(q - Math.PI))) * r > 0.7 });
  }

  // ==== 3. the corner of a quay: stone flags, a timber cap where the water is, a painted ring worn quiet =================================
  function quay(S, P, corner) {
    const wx = corner === 'se' ? 1 : corner === 'sw' ? -1 : 0, south = corner !== 'inland', CAP = 0.36, rows = 14, rh = 16 / rows;
    // courses of flags, each course broken at other places; landward the last flags stand in and out
    for (let r = 0; r < rows; r++) { const y0 = -HALF + r * rh, y1 = y0 + rh; let x = wx === -1 ? -HALF - hash(r, 0, 111) * 0.9 : -HALF + ((r * 0.53 + hash(r, 0, 111) * 0.45) % 1) * 1.5, k = 0; while (x < (wx === 1 ? HALF : HALF - 0.7)) { let l = 1.12 + hash(r, k, 112) * 0.86; if (wx !== 1 && x + l > HALF) l = HALF - x; const x0 = x, x1 = x + l, cx = (x0 + x1) / 2, cy = (y0 + y1) / 2, q = hash(r, k, 113);
        const nn = HALF - y1, dw = cx + HALF, de = HALF - cx, ds = cy + HALF, land = Math.min(nn + 0.5, wx === -1 ? 9 : dw, wx === 1 ? 9 : de, south ? 9 : ds), out = (r === rows - 1 && q > 0.52) || (land < 1.0 && r < rows - 1 && q > 0.60) || (!south && r === 0 && q < 0.48);
        const byCap = wx === 1 ? x1 > HALF - 1.2 : wx === -1 ? x0 < 1.2 - HALF : false;
        if (!out || byCap) { const t = hash(r, k, 114), K = t < 0.44 ? RC.conc2 : t < 0.70 ? RC.granite : t < 0.90 ? RC.conc : RC.granite2, g = 0.5 / M; S.box(x0 + g, y0 + g, x1 - g, y1 - g, (px, py, X, Y) => { const e = 1.1 / M, hx = px - x0 < x1 - px ? 0 : 1, hy = py - y0 < y1 - py ? 0 : 1, ch = hash(r * 4 + hx, k * 4 + hy, 116), chip = Math.min(px - x0, x1 - px) + Math.min(py - y0, y1 - py) < (ch > 0.86 ? 0.22 : ch > 0.5 ? 0.09 : 0.05); if (chip) return RC.granite2[1]; if (px + e > x1 - g || py - e < y0 + g) return K[1]; if (px - e < x0 + g || py + e > y1 - g) return K[3]; const m = vn(X / 27 + k * 3, Y / 15 + r * 5, 115); return m > 0.84 ? K[3] : m < 0.11 ? RC.granite2[2] : K[2]; });
          S.box(x0, y0, x1, y1, (px, py, X, Y, was) => was ? undefined : RC.granite2[0]); }
        x = x1; k++; } }
    // the ring: a broad coat of old paint, gone at the joints and where wheels and feet have been
    const g = GATE.quay * R8;
    S.each((x, y, X, Y, was) => { if (!was || was === RC.granite2[0]) return undefined; const [d] = markAt(x, y); if (d + (vn(X / 4, Y / 3.4, 121) - 0.5) * 0.05 > 0) return undefined; const joint = was === RC.conc2[1] || was === RC.granite[1] || was === RC.conc[1] || was === RC.granite2[1], a = Math.atan2(y, x), foot = Math.max(0, 1 - Math.abs(Math.atan2(Math.sin(a - g), Math.cos(a - g))) * 3.2), wear = vn(X / 11, Y / 8, 122) * 0.62 + vn(X / 4.2, Y / 3.2, 123) * 0.38 + foot * 0.10; if (wear > (joint ? 0.44 : 0.63)) return undefined; const m = vn(X / 13, Y / 9, 124); return joint ? RC.paint[1] : wear > 0.55 ? RC.paint[1] : m > 0.55 ? RC.paint[3] : RC.paint[2]; });
    S.calm(5);
    // two drains let in the stone, clear of the ring
    for (const [dx, dy] of [[-2.1, 6.35], [wx === -1 ? 6.35 : -6.35, -2.1]]) { S.box(dx - 0.28, dy - 0.28, dx + 0.28, dy + 0.28, (x, y) => { const u = Math.max(Math.abs(x - dx), Math.abs(y - dy)); return u > 0.235 ? RC.granite[1] : u > 0.19 ? RC.iron[3] : Math.floor((x - dx + 0.2) * M / 3) % 2 ? RC.iron[1] : RC.iron[4]; }); }
    // the cap along the water: long balks, dark joints, an iron strap over each scarf
    if (south) { const cap = (al, x, y) => { const v = al ? wx * x : -y; return HALF - v; }, len = 3.2;
      S.each((x, y, X, Y) => { const dS = cap(0, x, y), dE = wx ? cap(1, x, y) : 9, d = Math.min(dS, dE); if (d > CAP + 0.05) return undefined; if (d > CAP) return RC.granite2[0]; const al = dE < dS, u = (al ? y : x * (wx || 1)) + HALF, j = Math.floor(u / len), f = u - j * len, K = hash(j, al ? 1 : 0, 131) > 0.45 ? RC.plank : RC.pile; if (Math.abs(dS - dE) < 0.03 || f < 0.05) return RC.pile[0]; if (Math.abs(f - 0.34) < 0.05) return d > CAP - 0.08 || d < 0.08 ? RC.iron[2] : RC.iron[4]; if (d < 0.05) return K[1]; if (d > CAP - 0.05) return K[3]; return vn(u * 2.1 + j * 7, d * 13, 132 + al) > 0.66 ? K[1] : K[2]; }); }
  }

  // ==== what the rotor's wind does: six frames. 0 it reaches the ground, 1 it spreads, 2 3 4 it holds (a loop), 5 it lets go ================
  const HALFB = 9;                                       // these sheets are 18 m across: what is swept leaves the place
  const REACH = [[1.5, 3.6], [1.9, 6.0], [2.3, 8.4], [2.3, 8.4], [2.3, 8.4], [5.6, 8.7]], THICK = [0.75, 0.95, 1, 1, 1, 0.45];
  const swirl = (r) => 0.10 * Math.log(1 + r);           // the wind leaves the circle a little on the skew
  // a stroke lying along the wind: thin at its start, full past the middle, blunt at the end
  function streak(S, a, r0, r1, w, c, c2) { const n = 7, L = [], R = []; for (let k = 0; k <= n; k++) { const u = k / n, r = lerp(r0, r1, u), q = a + swirl(r), h = w * Math.sin(Math.PI * Math.min(1, 0.06 + u * 0.80)) / 2, x = Math.cos(q) * r, y = Math.sin(q) * r; L.push([x - Math.sin(q) * h, y + Math.cos(q) * h]); R.push([x + Math.sin(q) * h, y - Math.cos(q) * h]); } const P = L.concat(R.reverse()); shape(S, P, c); if (c2) shape(S, L.concat(L.map((p, k) => { const q = R[n - k]; return [lerp(p[0], q[0], 0.42), lerp(p[1], q[1], 0.42)]; }).reverse()), c2); }
  // strokes that travel outward one third of their spacing a frame, so frames 2, 3 and 4 run on into each other
  function gust(f, seed, n, len, draw) { const [r0, r1] = REACH[f], ph = (f % 3) / 3; for (let i = 0; i < n; i++) { const a = (i + hash(i, 1, seed) * 0.8) / n * Math.PI * 2, step = 1.9 + hash(i, 2, seed) * 0.6, off = hash(i, 3, seed) * step; for (let j = -1; j < 6; j++) { const r = off + (j + ph) * step, s = hash(i * 7 + j + 3, 4, seed); if (hash(i, j + 9, seed + 1) > THICK[f] * 0.82) continue; const l = len * (0.7 + s * 0.6), a0 = r, a1 = r + l; if (a0 < r0 || a1 > r1) continue; draw(a + (s - 0.5) * 0.05, a0, a1, s, i * 11 + j); } } }
  function blownField(S, P, f) {
    // the short turf lies over and shows its pale side; the long grass at the rim is pressed flat, tips outward
    gust(f, 201, 74, 0.70, (a, r0, r1, s) => { if (r0 > 6.6) return; const K = s > 0.5 ? P.cutB : P.cutA; streak(S, a, r0, r1, 0.17 + s * 0.14, K[3], s > 0.35 ? K[4] : 0); });
    S.each((x, y, X, Y, was) => was && markAt(x, y)[0] < 0.03 ? 0 : undefined);
    if (f > 0 && f < 5) { const n = 210, R = REACH[f][1]; for (let i = 0; i < n; i++) { const a = (i + hash(i, 5, 203) * 0.9) / n * Math.PI * 2, r = 7.0 + hash(i, 6, 203) * 0.45, l = 0.42 + hash((i + f * 5) % n, 7, 203) * 0.36; if (r + l > R + 0.2) continue; const K = P[['rankA', 'rankB', 'rankD', 'straw'][i & 3]]; streak(S, a, r - 0.12, r + l, 0.15, K[2], K[3]); } }
  }
  // a bank of dust rolling outward: lobes side by side along the circle, flat tones, the light ones to the upper left
  function bank(S, a, r, size, wide, K, seed) { const n = 3 + Math.round(wide / 0.34), L = []; for (let k = 0; k < n; k++) { const t = n > 1 ? k / (n - 1) * 2 - 1 : 0, q = a + t * wide / 2 / r, e = size * (1 - 0.62 * t * t) * (0.78 + hash(k, seed, 211) * 0.5), w = r + (hash(k, seed, 212) - 0.5) * size * 0.9 - t * t * size * 0.8; L.push([Math.cos(q) * w, Math.sin(q) * w, e]); }
    const b = L.reduce((o, p) => [Math.min(o[0], p[0] - p[2]), Math.min(o[1], p[1] - p[2]), Math.max(o[2], p[0] + p[2]), Math.max(o[3], p[1] + p[2])], [99, 99, -99, -99]), hit = (px, py, k) => L.some(([u, v, q]) => { const c = u - px, d = v - py; return c * c + d * d < q * q * k * k; });
    S.box(b[0], b[1], b[2], b[3], (px, py) => !hit(px, py, 1) ? undefined : hit(px + size * 0.34, py - size * 0.40, 0.72) ? K[2] : hit(px + size * 0.12, py - size * 0.16, 0.96) ? K[1] : K[0]); }
  function blownGravel(S, P, f) {
    gust(f, 221, 44, 0.70, (a, r0, r1, s) => streak(S, a, r0, r1 - 0.22, 0.075 + s * 0.035, s > 0.6 ? RC.shell[1] : RC.fines[3]));
    const dust = [[RC.gravel2[1], RC.fines[3], RC.gravel2[2]], [RC.fines[2], RC.gravel2[2], RC.gravel2[4]]], n = 15, T = []; const [, R] = REACH[f], ph = (f % 3) / 3;
    for (let i = 0; i < n; i++) { if (hash(i, 5, 223) > THICK[f] * 0.86) continue; const a = (i + hash(i, 1, 222) * 0.6) / n * Math.PI * 2; for (let j = 0; j < 3; j++) { const u = (hash(i, 2, 222) + ph + j) / 3 % 1, r = lerp(R * 0.44, R - 0.35, u), life = Math.sin(Math.PI * clamp(u * 0.90 + 0.05, 0, 1)), q = a + swirl(r) * 1.6, size = (0.09 + 0.27 * life) * (f === 0 ? 0.62 : f === 5 ? 0.74 : 1); if (size < 0.12) continue; T.push([Math.cos(q) * r, Math.sin(q) * r, size, i, q, r, (0.6 + hash(i, 4, 224) * 1.5) * (0.4 + 0.7 * life) * (f === 0 ? 0.6 : 1)]); } }
    T.sort((a, b) => b[1] - a[1] || a[0] - b[0]); for (const [, , z, s, q, r, w] of T) bank(S, q, r, z, w, dust[s & 1], s);
  }
  // the same stone, wet: every tone one step down
  const WET = new Map(); for (const k of ['conc', 'conc2', 'granite', 'granite2', 'paint', 'pile', 'plank']) RC[k].forEach((c, i) => { if (i && !WET.has(c)) WET.set(c, RC[k][i - 1]); });
  function blownQuay(S, P, f, dry) {
    // fronts of wet driven outward over the stone. Behind each the flags are dark in fingers; along each a thin torn lip of spray; before it a few thrown drops
    const [r0, R] = REACH[f], ph = (f % 3) / 3, n = 15, off = S.px - dry.px, stoneAt = (X, Y) => { const u = X - off, v = Y - off; return u >= 0 && v >= 0 && u < dry.w && v < dry.h ? dry.d[v * dry.w + u] : 0; }, T = [];
    // one ray's fronts are all of one shape, so that each takes the next one's place when the loop comes round
    for (let i = 0; i < n; i++) { if (hash(i, 6, 236) > THICK[f] * 0.90) continue; for (let j = 0; j < 4; j++) { if ((f === 0 || f === 5) && j & 1) continue; const u = (hash(i, 1, 232) + ph + j) / 4 % 1, r = lerp(Math.max(1.9, r0), R - 0.25, u), life = Math.sin(Math.PI * clamp(u, 0.06, 0.94)); T.push({ i, j: 0, r, a: (i + hash(i, 2, 233) * 0.8) / n * Math.PI * 2 + swirl(r) * 1.6, len: (0.9 + hash(i, 3, 234) * 1.3) * (0.40 + 0.80 * life), deep: (0.50 + hash(i, 4, 237) * 0.60) * (0.40 + 0.70 * life) }); } }
    const lip = (q, t) => q.r - t * t * 0.10 * q.len + (vn(t * 3.2 + q.i * 9, q.j * 5, 235) - 0.5) * 0.17, W = (q, x, y) => { const e = Math.atan2(y, x) - q.a, t = Math.atan2(Math.sin(e), Math.cos(e)) * q.r * 2 / q.len; return Math.abs(t) > 1 ? null : [t, lip(q, t) - Math.hypot(x, y)]; };
    for (const q of T) { const m = q.len / 2 + q.deep + 0.3, cx = Math.cos(q.a) * q.r, cy = Math.sin(q.a) * q.r; S.box(cx - m, cy - m, cx + m, cy + m, (x, y, X, Y) => { const g = W(q, x, y); if (!g) return undefined; const [t, d] = g, full = Math.sqrt(1 - t * t), back = q.deep * full * (0.45 + 1.1 * vn(t * q.len * 3.4 + q.i * 5, q.j * 3 + 20, 242)); return d > 0 && d < back ? WET.get(stoneAt(X, Y)) : undefined; }); }
    S.calm(5);
    for (const q of T) { const m = q.len / 2 + 0.4, cx = Math.cos(q.a) * q.r, cy = Math.sin(q.a) * q.r; S.box(cx - m, cy - m, cx + m, cy + m, (x, y) => { const g = W(q, x, y); if (!g) return undefined; const [t, d] = g, w = 0.115 * (1 - t * t) * (0.35 + 1.0 * vn(t * q.len * 2.2 + q.i * 3, q.j * 7 + 2, 243)); return d > -w * 0.5 && d < w ? (d < w * 0.35 ? RC.spray[3] : RC.spray[1]) : undefined; });
      for (let k = 0; k < 3; k++) { if (hash(q.i * 9 + q.j, k, 238) > 0.60) continue; const a = q.a + (hash(q.i * 9 + q.j, k, 241) - 0.5) * q.len * 0.8 / q.r, o = q.r + 0.12 + hash(q.i * 9 + q.j, k, 239) * 0.26, l = 0.10 + hash(q.i * 9 + q.j, k, 240) * 0.10; streak(S, a - swirl(o), o, o + l, 0.10, RC.spray[2]); } }
    S.calm(4);
  }

  // ==== snow: swept off the circle, thrown up round it. Whole tones, the ring always bare ===================================================
  function snowOn(S, kind, corner, base) { S.each((x, y, X, Y) => { const r = Math.hypot(x, y), a = Math.atan2(y, x), g = GATE[kind] * R8, way = Math.abs(Math.atan2(Math.sin(a - g), Math.cos(a - g))) * r; if (way < 0.85 + (vn(X / 7, Y / 6, 301) - 0.5) * 0.4) return undefined; const inn = 6.72 + (vn(a * 7 + 40, 1, 302) - 0.5) * 0.30, out = kind === 'quay' ? 99 : 7.75 + (vn(a * 8 + 40, 2, 303) - 0.5) * 0.5 + (vn(X / 7, Y / 6, 304) - 0.5) * 0.2; if (kind === 'quay' && !base(X, Y)) return undefined; if (r < inn) { const left = vn(X / 15, Y / 9, 305); return left > 0.86 && markAt(x, y)[0] > 0.2 ? RC.snow[2] : undefined; } if (r > Math.min(out, 11.4)) return undefined; const u = r - inn, lump = (vn(X / 10, Y / 8, 306) - 0.5) * 0.24, s = Math.sin(a) - Math.cos(a) * 0.6; const t = u + lump; return t < 0.13 ? RC.snow[s > 0 ? 1 : 3] : t < 0.42 ? RC.snow[4] : t < 0.62 ? RC.snow[s > 0 ? 4 : 2] : vn(X / 18, Y / 12, 307) > 0.6 ? RC.snow[4] : RC.snow[3]; }); }

  const cache = new Map(), memo = (k, fn) => { if (!cache.has(k)) cache.set(k, fn()); return cache.get(k); };
  const check = (kind) => { if (!KINDS.includes(kind)) throw new Error('no such landing place: ' + kind); };
  const cornerOf = (o) => o && CORNERS.includes(o.corner) ? o.corner : 'se', seasonOf = (o) => o && SEASONS.includes(o.season) ? o.season : 'summer';
  function ground(kind, o) { check(kind); const season = kind === 'quay' ? 'summer' : seasonOf(o), corner = kind === 'quay' ? cornerOf(o) : ''; return memo(['g', kind, season, corner].join(), () => { const S = sheet(HALF), P = pals(season); if (kind === 'field') field(S, P); else if (kind === 'gravel') gravel(S, P); else quay(S, P, corner); return S.done(); }); }
  function blown(kind, f, o) { check(kind); f = ((f | 0) % FRAMES + FRAMES) % FRAMES; const season = kind === 'field' ? seasonOf(o) : 'summer', corner = kind === 'quay' ? cornerOf(o) : ''; return memo(['b', kind, season, corner, f].join(), () => { const S = sheet(HALFB), P = pals(season); if (kind === 'field') blownField(S, P, f); else if (kind === 'gravel') blownGravel(S, P, f); else { const g = ground('quay', { corner }); blownQuay(S, P, f, { w: g.w, h: g.h, px: g.px, d: new Uint32Array(g.rgba.buffer) }); } return S.done(); }); }
  function snow(kind, o) { check(kind); const corner = kind === 'quay' ? cornerOf(o) : ''; return memo(['s', kind, corner].join(), () => { const S = sheet(HALF), b = kind === 'quay' ? ground('quay', { corner }) : null; snowOn(S, kind, corner, (X, Y) => b && b.rgba[(Y * b.w + X) * 4 + 3]); S.calm(8); return S.done(); }); }
  root.LandingGround = { M, KINDS, SEASONS, CORNERS, FRAMES, MARK, CLEAR, CUT, GATE, markAt, ground, blown, snow };
})(typeof globalThis !== 'undefined' ? globalThis : this);

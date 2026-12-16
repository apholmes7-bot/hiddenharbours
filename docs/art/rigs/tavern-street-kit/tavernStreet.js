/* St Peters tavern street. Pixel rigs at 32 px/m, elevation 40 degrees, camera looking north.
   Every picture is drawn from integer hashes of fixed seeds: the same call gives the same bytes on every run.
   Flat stepped tones only: no outline, no dither, no painted key light or cast shadow (the game lights the
   picture and casts its shadow). Coordinates are cell corners from the top left, +x right, +y down. */
(function (root) {
  'use strict';
  const VERSION = '1.1.0', PPU = 32, ELEVATION = 40;
  const UP = PPU * Math.cos(ELEVATION * Math.PI / 180);     // 24.51 px per metre of height
  const NORTH = PPU * Math.sin(ELEVATION * Math.PI / 180);  // 20.57 px per metre of depth

  /* ---------------------------------------------------------------- tones, by material (3 to 5 each) */
  const MATERIALS = {
    // grey-brown beach stone with a few red island sandstones among them
    stone: { s1: '#715840', s2: '#7f654a', s3: '#8d7253', s4: '#9b7f5c', red: '#875e3e' },
    // the joints: packed earth, the island's red-brown dirt
    joint: { earth: '#654837', worn: '#74523a' },
    // turf in the joints
    turf: { mid: '#485d2f', tip: '#53683e' },
    // hedge leaves (the island's shrub greens, one step warmer)
    hedge: { hollow: '#18241f', deep: '#233629', mid: '#314a33', light: '#4a663f', tip: '#71824f' },
    // apple tree
    leaf: { hollow: '#20342a', deep: '#2d4832', mid: '#416338', light: '#5c7d45', tip: '#7f9256' },
    bark: { dark: '#352b25', mid: '#4d4036' },
    blossom: { pink: '#d99aa6', white: '#eedfd8' },
    autumn: { rust: '#8a5a33', ochre: '#a88343', gold: '#c4a253', olive: '#6d7040' },
    fruit: { red: '#a8403a' },
    // flower beds
    daisy: { white: '#e9e7dc', cream: '#cfcab8', eye: '#d8b542' },
    lupin: { pale: '#a58ec4', mid: '#8a72ad', deep: '#654f8a' },
    rose: { pale: '#e7aabb', mid: '#c97b91' },
    bedleaf: { deep: '#24392b', mid: '#365436', light: '#4e6d40' },
    soil: { dark: '#3f2f26', mid: '#563f30' },
    // the outbuilding
    shingle: { dark: '#544d47', mid: '#5f5852', light: '#6a625a', pale: '#746b62' },
    wall: { seam: '#5d554c', dark: '#675f55', mid: '#72695e', light: '#7e7468' },
    trim: { dark: '#7d7a6e', light: '#a19d8c' },
    door: { seam: '#3e3128', plank: '#5b4636', worn: '#6d5643' },
    iron: { dark: '#2b2c2e', mid: '#45474a' },
    sill: { dark: '#5a5048', mid: '#6e6359' },
    brick: { dark: '#5e3a30', mid: '#7a4a3b', light: '#8f5a48' }
  };
  const TONES = {};
  for (const m of Object.keys(MATERIALS)) for (const k of Object.keys(MATERIALS[m])) TONES[m + '.' + k] = MATERIALS[m][k];
  const RGB = {};
  for (const k of Object.keys(TONES)) { const v = parseInt(TONES[k].slice(1), 16); RGB[k] = [v >> 16, (v >> 8) & 255, v & 255]; }

  /* ---------------------------------------------------------------- integer hashing (no Math.random) */
  function h32(a, b, c, d) {
    let h = Math.imul((a | 0) ^ 0x9e3779b9, 0x85ebca6b);
    h = Math.imul(h ^ (h >>> 13) ^ (b | 0), 0xc2b2ae35);
    h = Math.imul(h ^ (h >>> 16) ^ (c | 0), 0x27d4eb2f);
    h = Math.imul(h ^ (h >>> 15) ^ (d | 0), 0x165667b1);
    h ^= h >>> 16;
    return h >>> 0;
  }
  const u01 = (a, b, c, d) => h32(a, b, c, d) / 4294967296;
  const mod = (a, n) => ((a % n) + n) % n;
  const smooth = t => t * t * (3 - 2 * t);
  // value noise on a lattice that wraps every `cells` cells (period = cells * scale px)
  function vnoise(x, y, scale, cellsX, cellsY, seed) {
    const fx = x / scale, fy = y / scale, ix = Math.floor(fx), iy = Math.floor(fy), tx = smooth(fx - ix), ty = smooth(fy - iy);
    const g = (i, j) => u01(seed, cellsX ? mod(i, cellsX) : i, cellsY ? mod(j, cellsY) : j, 7);
    const a = g(ix, iy), b = g(ix + 1, iy), c = g(ix, iy + 1), d = g(ix + 1, iy + 1);
    return (a + (b - a) * tx) + ((c + (d - c) * tx) - (a + (b - a) * tx)) * ty;
  }

  /* ---------------------------------------------------------------- grids of tone keys */
  function grid(w, h) { return { w, h, k: new Array(w * h).fill(null) }; }
  const at = (G, x, y) => (x < 0 || y < 0 || x >= G.w || y >= G.h) ? null : G.k[y * G.w + x];
  const atWrap = (G, x, y) => G.k[mod(y, G.h) * G.w + mod(x, G.w)];
  // A pixel no same-tone 4-neighbour touches takes its neighbours' commonest tone (transparent counts as a tone).
  // `wrap` treats the grid as a torus (ground tiles). Runs until nothing is left alone, then breaks 2 x 2 checks.
  function despeckle(G, wrap, keep) {
    const get = wrap === 'x' ? (g, x, y) => (y < 0 || y >= g.h) ? null : g.k[y * g.w + mod(x, g.w)] : wrap ? atWrap : at;
    for (let pass = 0; pass < 12; pass++) {
      let changed = 0;
      for (let y = 0; y < G.h; y++) for (let x = 0; x < G.w; x++) {
        const c = G.k[y * G.w + x];
        if (c === null && !wrap) continue;
        if (keep && keep(c)) continue;
        const n = [get(G, x - 1, y), get(G, x + 1, y), get(G, x, y - 1), get(G, x, y + 1)];
        if (n.some(v => v === c)) continue;
        const count = new Map();
        for (const v of n) count.set(v, (count.get(v) || 0) + 1);
        let best = null, bc = -1;
        for (const v of n) { const k = count.get(v); if (k > bc) { bc = k; best = v; } }
        G.k[y * G.w + x] = best; changed++;
      }
      for (let y = 0; y < G.h; y++) for (let x = 0; x < G.w; x++) {
        if (!wrap && (x + 1 >= G.w || y + 1 >= G.h)) continue;
        const a = get(G, x, y), b = get(G, x + 1, y), c = get(G, x, y + 1), d = get(G, x + 1, y + 1);
        if (a !== b && a === d && b === c && (wrap !== 'x' || y + 1 < G.h)) { G.k[mod(y, G.h) * G.w + mod(x + 1, G.w)] = a; changed++; }
      }
      if (!changed) return;
    }
  }
  function toRGBA(G) {
    const rgba = new Uint8ClampedArray(G.w * G.h * 4);
    for (let i = 0; i < G.w * G.h; i++) { const k = G.k[i]; if (k === null) continue; const c = RGB[k]; rgba[i * 4] = c[0]; rgba[i * 4 + 1] = c[1]; rgba[i * 4 + 2] = c[2]; rgba[i * 4 + 3] = 255; }
    return rgba;
  }

  /* ================================================================ 1. worn stone path (ground surface)
     A 256 px (8 m) square that repeats exactly, like the island's other ground tiles. Rounded beach stones
     on a jittered staggered grid, wider than tall because the ground is seen at 40 degrees. The joints are
     packed earth with turf in the older ones. Three ladder steps: _Lo grassed and settled, base worn,
     _Hi trodden hardest (more lost stones, bare earth). A keep map ranks every texel: each stone has ONE
     value, joints rank lowest, so an edge that thins the path drops whole stones, never pixels of one. */
  const PATH = { size: 256, cols: 26, rows: 36, seed: 4471 };
  const PATH_STEPS = { Lo: { lost: 0.03, turf: 0.62, wide: 0.0 }, Base: { lost: 0.08, turf: 0.40, wide: 0.5 }, Hi: { lost: 0.15, turf: 0.20, wide: 1.0 } };
  function pathStones(seed, W, H, cols, rows) {
    const sx = W / cols, sy = H / rows, st = [];
    for (let j = 0; j < rows; j++) for (let i = 0; i < cols; i++) {
      const off = (j & 1) ? 0.5 : 0;
      const jx = (u01(seed, i, j, 1) - 0.5) * 0.5, jy = (u01(seed, i, j, 2) - 0.5) * 0.45;
      const size = 0.74 + u01(seed, i, j, 3) * 0.36;
      st.push({ id: st.length, x: (i + off + jx) * sx, y: (j + 0.5 + jy) * sy, r: size, tone: u01(seed, i, j, 4), lostRoll: u01(seed, i, j, 5),
        keep: u01(seed, i, j, 6), lobe: [u01(seed, i, j, 8), u01(seed, i, j, 9), u01(seed, i, j, 10)] });
    }
    // tones, stratified: the stones alternate between a darker pair of greys and a lighter pair (a quarter of
    // them swap), so every few stones hold both and no patch of the tile runs darker than another; a patch
    // that did would show the repeat. A red island stone now and then stands in for a darker grey.
    for (let j = 0; j < rows; j++) for (let i = 0; i < cols; i++) {
      const s = st[j * cols + i];
      let light = ((i + (j >> 1)) & 1) === 1;
      if (u01(seed, i, j, 21) < 0.25) light = !light;
      const r = u01(seed, i, j, 22);
      s.tk = light ? (r < 0.5 ? 'stone.s3' : 'stone.s4') : (r < 0.16 ? 'stone.red' : r < 0.5 ? 'stone.s1' : 'stone.s2');
    }
    return { st, sx, sy };
  }
  // owner of every texel: nearest stone in the stone metric (aspect 0.70), with a lumpy rounded rim
  function pathField(W, H, wrapY, seed, cols, rows) {
    const { st, sx, sy } = pathStones(seed, W, H, cols, rows);
    const own = new Int32Array(W * H).fill(-1), d1s = new Float32Array(W * H), gaps = new Float32Array(W * H);
    const bucket = new Map();
    for (const s of st) { const key = Math.floor(s.x / sx) + ',' + Math.floor(s.y / sy); if (!bucket.has(key)) bucket.set(key, []); bucket.get(key).push(s); }
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
      let b1 = 1e9, b2 = 1e9, o = -1;
      const ci = Math.floor(x / sx), cj = Math.floor(y / sy);
      for (let dj = -2; dj <= 2; dj++) for (let di = -2; di <= 2; di++) {
        const ii = mod(ci + di, cols), jj = wrapY ? mod(cj + dj, rows) : cj + dj;
        const list = bucket.get(ii + ',' + jj); if (!list) continue;
        for (const s of list) {
          let dx = x + 0.5 - s.x, dy = y + 0.5 - s.y;
          dx -= Math.round(dx / W) * W; if (wrapY) dy -= Math.round(dy / H) * H;
          const ang = Math.atan2(dy, dx);
          const lump = 1 + 0.10 * Math.sin(2 * ang + s.lobe[0] * 6.283) + 0.07 * Math.sin(3 * ang + s.lobe[1] * 6.283);
          const d = Math.sqrt((dx / sx) ** 2 + (dy / (sy * 1.0)) ** 2) / (s.r * lump);
          if (d < b1) { b2 = b1; b1 = d; o = s.id; } else if (d < b2) b2 = d;
        }
      }
      own[y * W + x] = o; d1s[y * W + x] = b1; gaps[y * W + x] = b2 - b1;
    }
    return { st, own, d1s, gaps };
  }
  function pathTile(step) {
    const P = PATH_STEPS[step], W = PATH.size, H = PATH.size, seed = PATH.seed;
    const F = pathField(W, H, true, seed, PATH.cols, PATH.rows), G = grid(W, H), keep = new Uint8Array(W * H);
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
      const i = y * W + x, s = F.st[F.own[i]];
      // wear: a broad trodden band plus patches (both wrap with the tile)
      const wear = vnoise(x, y, 32, 8, 8, seed + 11) * 0.5 + vnoise(x, y, 16, 16, 16, seed + 12) * 0.5;
      const green = vnoise(x, y, 32, 8, 8, seed + 21) * 0.4 + vnoise(x, y, 8, 32, 32, seed + 22) * 0.6;
      const lost = s.lostRoll < P.lost * (0.85 + wear * 0.3);   // evenly: a broad worn patch would show as the tile repeats
      const loose = vnoise(x, y, 8, 32, 32, seed + 31);
      const rim = 0.74 + 0.10 * (1 - loose) - 0.02 * P.wide;
      const isStone = !lost && F.d1s[i] < rim && F.gaps[i] > 0.08 + 0.30 * loose * loose + 0.03 * P.wide;
      if (isStone) {
        G.k[i] = s.tk;
        keep[i] = 64 + Math.floor(s.keep * 191);
      } else {
        const open = lost || F.d1s[i] > 0.86 || F.gaps[i] > 0.30;
        const turf = open && green > 1 - P.turf + (lost ? 0.10 : 0);
        G.k[i] = turf ? (green > 1 - P.turf * 0.55 ? 'turf.tip' : 'turf.mid') : (open && vnoise(x, y, 8, 32, 32, seed + 13) > 0.5 ? 'joint.worn' : 'joint.earth');
        keep[i] = turf ? 8 : 24 + Math.floor(wear * 24);
      }
    }
    despeckle(G, true);
    // keep follows the final tones: any texel that ended up a joint tone keeps the joint rank
    for (let i = 0; i < W * H; i++) {
      if (!G.k[i].startsWith('stone')) keep[i] = Math.min(keep[i], 48);
      else keep[i] = 64 + Math.floor(F.st[F.own[i]].keep * 191);
    }
    return { G, keep, F };
  }
  /* The path's edge strips, 256 x 128 like the terrain's other edges (Terrain/Edges): row 0 lies inside the
     path, the bottom row outside it; across the strip whole stones drop out by their keep rank, so the edge
     is a line of loose stones, never a cut one. Into turf the joints go first (the grass shows between the
     last stones); into the dirt road the earth joints run on further and the stones thin out in the dirt.
     Wraps across, clamped down, binary alpha. */
  function pathEdge(step, kind) {
    const { G, keep, F } = pathTile(step), W = PATH.size, H = 128, seed = PATH.seed;
    const ys = new Float64Array(F.st.length), n = new Float64Array(F.st.length);
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (G.k[i].startsWith('stone')) { ys[F.own[i]] += y; n[F.own[i]]++; } }
    const T = (y, x) => (y - 10) / 56 + 0.18 * (vnoise(x, 0, 32, 8, 0, seed + 41) - 0.5) + 0.08 * (vnoise(x, 0, 8, 32, 0, seed + 42) - 0.5);
    const E = grid(W, H), lim = kind === 'Turf' ? 0.19 : 0.52;
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
      const i = y * W + x, k = G.k[i];
      if (k.startsWith('stone')) { const s = F.st[F.own[i]]; if (keep[i] / 255 > T(ys[s.id] / n[s.id], mod(Math.round(s.x), W))) E.k[i] = k; }
      else if (T(y, x) < lim) E.k[i] = kind === 'Dirt' && k.startsWith('turf') ? 'joint.earth' : k;
    }
    despeckle(E, 'x');
    return E;
  }

  /* ================================================================ raised pieces: clumps seen by a ray
     A raised piece is a set of ellipsoid lobes (leaf clumps, wood, flowers). Every pixel casts one ray
     along the 40 degree view and keeps the nearest lobe it meets. Tones come from the lobe (its material
     and its own step), never from a light direction. Where a lobe sits in front of another one well
     behind it, the farther lobe's pixel beside the edge takes the material's hollow tone: the gap between
     clumps, the same all round, not a shadow. */
  const SIN = Math.sin(ELEVATION * Math.PI / 180), COS = Math.cos(ELEVATION * Math.PI / 180);
  // ground metres -> picture px about the pivot: u right, v down
  const projU = X => X * PPU, projV = (Y, Z) => -(Y * SIN + Z * COS) * PPU;
  function raycast(lobes, W, H, px, py) {
    const hit = new Int32Array(W * H).fill(-1), depth = new Float32Array(W * H).fill(1e9), hx = new Float32Array(W * H), hy = new Float32Array(W * H), hz = new Float32Array(W * H);
    for (let li = 0; li < lobes.length; li++) {
      const L = lobes[li];
      const u0 = Math.floor(projU(L.x - L.rx) + px) - 1, u1 = Math.ceil(projU(L.x + L.rx) + px) + 1;
      const reach = Math.max(L.ry, L.rz);
      const v0 = Math.floor(projV(L.y + reach, L.z + reach) + py) - 1, v1 = Math.ceil(projV(L.y - reach, L.z - reach) + py) + 1;
      for (let v = Math.max(0, v0); v < Math.min(H, v1); v++) for (let u = Math.max(0, u0); u < Math.min(W, u1); u++) {
        const X = (u + 0.5 - px) / PPU, q = -(v + 0.5 - py) / PPU;   // q = Y sin + Z cos
        // P(t) = (X, q sin + t cos, q cos - t sin); depth = t
        const ox = (X - L.x) / L.rx, oy0 = (q * SIN - L.y) / L.ry, oz0 = (q * COS - L.z) / L.rz;
        const dy = COS / L.ry, dz = -SIN / L.rz;
        const a = dy * dy + dz * dz, b = 2 * (oy0 * dy + oz0 * dz), c = ox * ox + oy0 * oy0 + oz0 * oz0 - 1;
        const disc = b * b - 4 * a * c; if (disc < 0) continue;
        let t = (-b - Math.sqrt(disc)) / (2 * a);
        const Zt = q * COS - t * SIN;
        if (Zt < -0.001) { // the lobe is cut by the ground: the visible point is where the ray meets the ground inside it
          t = q * COS / SIN; const Yg = q * SIN + t * COS;
          if (((Yg - L.y) / L.ry) ** 2 + ox * ox + ((0 - L.z) / L.rz) ** 2 > 1) continue;
        }
        const i = v * W + u;
        if (t < depth[i]) { depth[i] = t; hit[i] = li; hx[i] = X; hy[i] = q * SIN + t * COS; hz[i] = q * COS - t * SIN; }
      }
    }
    return { hit, depth, hx, hy, hz };
  }
  function shadeLobes(lobes, R, W, H, own, px, py) {
    const G = grid(W, H);
    for (const L of lobes) { L.su = Math.round(projU(L.x) + px); L.sv = Math.round(projV(L.y, L.z) + py); }
    for (let i = 0; i < W * H; i++) {
      const li = R.hit[i]; if (li < 0 || (own && !own(i, lobes[li]))) continue;
      const L = lobes[li];
      let tone = L.tone;
      if (L.speck) { // leaf clusters: irregular cells about 5 x 4 px fixed to the lobe on screen, one step up or down
        const u = (i % W) - L.su, v = Math.floor(i / W) - L.sv, cw = L.cell ? L.cell[0] : 5, ch = L.cell ? L.cell[1] : 4;
        const gi = Math.floor(u / cw), gj = Math.floor(v / ch);
        let best = 1e9, pick = 0;
        for (let dj = -1; dj <= 1; dj++) for (let di = -1; di <= 1; di++) {
          const a = gi + di, b = gj + dj, cx = (a + u01(L.seed, a + 99, b + 99, 1)) * cw, cy = (b + u01(L.seed, a + 99, b + 99, 2)) * ch;
          const d = (u + 0.5 - cx) ** 2 + ((v + 0.5 - cy) * 1.2) ** 2;
          if (d < best) { best = d; pick = u01(L.seed, a + 99, b + 99, 3); }
        }
        const step = L.ramp.indexOf(tone);
        if (L.bloom && pick > 1 - L.bloom) tone = pick > 1 - L.bloom * 0.45 ? 'blossom.white' : 'blossom.pink';
        else if (pick < L.speck[0]) tone = L.ramp[Math.max(1, step - 1)];
        else if (pick > 1 - L.speck[1]) tone = L.ramp[Math.min(L.ramp.length - 1, step + 1)];
      }
      if (L.cap) { // a cluster's own growth: the upturned leaves a step younger, the underside a step older
        const nz = (R.hz[i] - L.z) / L.rz, step = L.ramp.indexOf(tone);
        if (nz > L.cap[0]) tone = L.ramp[Math.min(L.ramp.length - 1, step + 1)];
        else if (nz < L.cap[1]) tone = L.ramp[Math.max(1, step - 1)];
      }
      G.k[i] = tone;
    }
    // the hollow between clumps
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
      const i = y * W + x, li = R.hit[i]; if (li < 0 || G.k[i] === null || !lobes[li].hollow) continue;
      for (const [dx, dy] of [[-1, 0], [1, 0], [0, -1], [0, 1]]) {
        const j = (y + dy) * W + (x + dx); if (x + dx < 0 || x + dx >= W || y + dy < 0 || y + dy >= H) continue;
        const lj = R.hit[j]; if (lj < 0 || lj === li || G.k[j] === null) continue;
        if (lobes[lj].group !== lobes[li].group && R.depth[i] - R.depth[j] > lobes[li].hollowGap) { G.k[i] = lobes[li].hollow; break; }
      }
    }
    return G;
  }
  function crop(G, px, py) { // trim empty rows and columns, keep the pivot
    let x0 = G.w, y0 = G.h, x1 = -1, y1 = -1;
    for (let y = 0; y < G.h; y++) for (let x = 0; x < G.w; x++) if (G.k[y * G.w + x] !== null) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
    x0 = Math.min(x0, px); y0 = Math.min(y0, py); x1 = Math.max(x1, px); y1 = Math.max(y1, py);
    const N = grid(x1 - x0 + 1, y1 - y0 + 1);
    for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) N.k[(y - y0) * N.w + (x - x0)] = G.k[y * G.w + x];
    return { G: N, px: px - x0, py: py - y0 };
  }

  /* ================================================================ 2. rounded hedge
     Modular on the world grid: a piece is one cell, 1 m east by 1.556 m north (32 x 32 px of ground on
     screen). A piece names the sides the hedge leaves by (N, E, S, W). The hedge is a rounded body (a dark
     core) wrapped in small leaf clusters, 6 to 8 px across like the island's own shrubs, set on a lattice
     fixed to the world. A cluster's colour is its own step of the leaf ramp: the young growth on the top
     of the hedge is a step lighter, the old growth at the foot a step darker; the core shows dark through
     the gaps between clusters. Near a side the hedge leaves by, the clusters come from the join set of that
     side, so two pieces that meet draw the same leaves across the join; away from the sides they come from
     the piece's own variant, whose top also rises and falls a little. Each piece keeps only the leaves
     whose visible point lies in its own cell. The pivot is the centre of the cell's ground. */
  const CELL_X = 1, CELL_Y = 1 / SIN;                 // metres east and north of one 32 x 32 ground cell
  // A run's two joins each come in two sets, 0 and 1: run A joins (0, 0), B (0, 1), C (1, 0), D (1, 1), listed
  // as (W, E) or (S, N). Ends and corners always join with set 0. A placer picks a set for every join between
  // two runs and takes the run piece that has it, so the leaves across a join never repeat in step.
  const JOIN_SETS = { A: [0, 0], B: [0, 1], C: [1, 0], D: [1, 1] };
  const HEDGE = { seed: 9157, ramp: ['hedge.hollow', 'hedge.deep', 'hedge.mid', 'hedge.light', 'hedge.tip'], band: 0.22, lat: 0.11 };
  const HEDGE_PIECES = {
    RunEW_A: 'EW', RunEW_B: 'EW', RunEW_C: 'EW', RunEW_D: 'EW', RunNS_A: 'NS', RunNS_B: 'NS', RunNS_C: 'NS', RunNS_D: 'NS',
    EndE: 'W', EndW: 'E', EndN: 'S', EndS: 'N', CornerNE: 'NE', CornerNW: 'NW', CornerSE: 'SE', CornerSW: 'SW'
  };
  // the hedge body as a signed distance: each arm is a segment from the cell centre out past its side, the
  // section a box T wide each way and Ht high with a rounded top. `rise` lifts the top away from the sides.
  function hedgeSdf(arms, T, Ht, rise) {
    const cx = CELL_X / 2, cy = CELL_Y / 2, over = 0.6;
    const segs = arms.split('').map(sd => [cx, cy, sd === 'E' ? CELL_X + over : sd === 'W' ? -over : cx, sd === 'N' ? CELL_Y + over : sd === 'S' ? -over : cy]);
    return (x, y, z) => {
      let dp = 1e9;
      for (const [ax, ay, bx, by] of segs) {
        const vx = bx - ax, vy = by - ay, t = Math.max(0, Math.min(1, ((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy)));
        dp = Math.min(dp, Math.hypot(x - ax - vx * t, y - ay - vy * t));
      }
      const H = Ht * (1 + rise(x, y)), rr = Math.min(T, H) * 0.55;            // rounded top corners
      const qx = dp - (T - rr), qz = z - (H - rr);
      const top = (qx > 0 && qz > 0) ? Math.hypot(qx, qz) - rr : Math.max(qx - rr, qz - rr, -z);
      return Math.max(top, -z);
    };
  }
  function hedgePiece(key, Ht) {
    const arms = HEDGE_PIECES[key], tall = Ht > 0.75, T = tall ? 0.36 : 0.27;
    const base = HEDGE.seed + (tall ? 0 : 500), variant = h32(base, key.length, key.charCodeAt(key.length - 1), key.charCodeAt(0));
    const sets = key.startsWith('Run') ? JOIN_SETS[key.slice(-1)] : [0, 0];
    const cx = CELL_X / 2, cy = CELL_Y / 2;
    // which side's band a point is in (and its offset across that side), or null in the body
    const sideOf = (x, y) => {
      if (arms.includes('E') && Math.abs(x - CELL_X) < HEDGE.band) return ['E', x - CELL_X, sets[1], 1];
      if (arms.includes('W') && Math.abs(x) < HEDGE.band) return ['W', x, sets[0], 1];
      if (arms.includes('N') && Math.abs(y - CELL_Y) < HEDGE.band) return ['N', y - CELL_Y, sets[1], 2];
      if (arms.includes('S') && Math.abs(y) < HEDGE.band) return ['S', y, sets[0], 2];
      return null;
    };
    // the variant's top rises and falls along the hedge, zero across the join bands
    const rise = (x, y) => {
      const sd = sideOf(x, y); if (sd) return 0;
      const s = arms.includes('E') || arms.includes('W') ? x : y;
      const fade = Math.min(1, Math.max(0, (Math.min(...['E', 'W', 'N', 'S'].filter(a => arms.includes(a)).map(a => a === 'E' ? CELL_X - x : a === 'W' ? x : a === 'N' ? CELL_Y - y : y)) - HEDGE.band) / 0.15));
      return fade * 0.10 * (Math.sin(s * 5.1 + u01(variant, 1, 1, 1) * 6.283) * 0.6 + (u01(variant, 1, 1, 2) - 0.5) * 0.8);
    };
    const sdf = hedgeSdf(arms, T, Ht, rise), lobes = [];
    // the core: dark, a little inside the surface, so gaps between clusters read as depth
    for (const sd of arms) for (let f = 0; f <= 10; f++) {
      const ex = sd === 'E' ? CELL_X + 0.3 : sd === 'W' ? -0.3 : cx, ey = sd === 'N' ? CELL_Y + 0.3 : sd === 'S' ? -0.3 : cy;
      const x = cx + (ex - cx) * f / 10, y = cy + (ey - cy) * f / 10;
      lobes.push({ x, y, z: Ht * 0.42, rx: T - 0.07, ry: T - 0.07, rz: Ht * 0.48, tone: 'hedge.hollow', group: 'core' });
    }
    // the leaf clusters: a world lattice, kept where it lies on the body's skin
    const L = HEDGE.lat, nY = Math.round(CELL_Y / L), Ly = CELL_Y / nY, lz = L * 0.9;   // 8 x 12 lattice steps per cell
    for (let ix = -4; ix <= Math.round(CELL_X / L) + 4; ix++)
      for (let iy = -4; iy <= nY + 4; iy++)
        for (let iz = 0; iz <= Math.ceil(Ht * 1.3 / lz); iz++) {
          // hash key: in a join band, the band's set and the lattice step counted from that side (the same
          // numbers in both pieces that meet there); in the body, the piece's variant and the lattice index
          const gx = ix * L, gy = iy * Ly, gz = iz * lz + 0.04;
          const sd = sideOf(gx, gy);
          let hs;
          if (!sd) hs = h32(variant, ix, iy, iz);
          else if (sd[3] === 1) hs = h32(base + 7010 + sd[2], Math.round(sd[1] / L), iy, iz);
          else hs = h32(base + 7020 + sd[2], ix, Math.round(sd[1] / Ly), iz);
          const r = (n) => ((h32(hs, n, 3, 7) >>> 0) / 4294967296);
          const x = gx + (r(1) - 0.5) * L * 1.1, y = gy + (r(2) - 0.5) * Ly * 1.1, z = gz + (r(3) - 0.5) * lz * 0.9;
          const d = sdf(x, y, z);
          if (d < -L * 0.55 || d > L * 0.45) continue;
          const H = Ht * (1 + rise(x, y));
          const foot = z < 0.16, topSkin = z > H - 0.16;
          if (foot && r(4) < 0.35) continue;                     // a broken foot: the core shows dark
          if (!foot && !topSkin && r(4) < 0.2) continue;         // darker gaps in the face
          if (topSkin && r(4) < 0.1) continue;
          const push = 0.09 * r(5) * r(5) + (topSkin && r(6) < 0.3 ? 0.05 + 0.07 * r(10) : 0);   // a loose skin, sprigs above the top
          const rad = 0.06 + 0.06 * r(7);
          // the step of the ramp: top growth young (light), foot old (deep)
          const roll = r(8);
          let tone = roll < 0.65 ? 'hedge.deep' : 'hedge.mid';
          if (topSkin) tone = roll < 0.6 ? 'hedge.mid' : 'hedge.light';
          if (foot) tone = 'hedge.deep';
          // a cluster is two or three leaf lobes of one colour, so its outline is never a plain ellipse
          const zc = z + push * (z > H * 0.5 ? 1 : 0.3), nSub = 1 + (h32(hs, 9, 9, 9) % 3);
          for (let q = 0; q < nSub; q++) {
            const a = r(20 + q) * 6.283, dd = q ? rad * (0.5 + 0.3 * r(30 + q)) : 0, rr = q ? rad * (0.55 + 0.25 * r(40 + q)) : rad;
            lobes.push({ x: x + Math.cos(a) * dd, y: y + Math.sin(a) * dd * 0.8, z: zc + (r(50 + q) - 0.3) * dd, rx: rr, ry: rr * 0.95, rz: rr * 0.8, tone, ramp: HEDGE.ramp,
              cap: [0.72, -0.15], group: 'k' + hs });
          }
        }
    // picture: wide enough for the cell and its leaves
    const W = 64, Hp = 96, ox = 16, oy = 80;          // ground (0, 0) of the cell at picture (16, 80)
    const pivotX = ox + 16, pivotY = oy - 16;          // the cell's ground centre
    const Rr = raycast(lobes, W, Hp, ox, oy);
    const own = (i) => {
      const X = Rr.hx[i], Y = Rr.hy[i];
      if (arms.includes('E') && X >= CELL_X) return false;
      if (arms.includes('W') && X < 0) return false;
      if (arms.includes('N') && Y >= CELL_Y) return false;
      if (arms.includes('S') && Y < 0) return false;
      return true;
    };
    const G = shadeLobes(lobes, Rr, W, Hp, own, ox, oy);
    despeckle(G, false);
    return crop(G, pivotX, pivotY);
  }

  /* ================================================================ 3. small garden tree (apple)
     About 3.2 m high with one connected crown about 2.8 m across. The trunk splits low (0.75 m) into three
     limbs that rise into the crown. The crown is built the way the island's broadleaf trees are: a dozen
     big leaf masses, each with a scalloped rim of smaller lobes, one flat tone to a mass (upper masses a
     step younger), a few small gaps where the sky or the ground shows through. Blossom and autumn are the
     same crown in other colours. The bare tree is the same limbs carrying thin, forked, uneven twigs.
     Wood is drawn as whole-pixel strokes, four-connected, so a twig one pixel wide never breaks into dots.
     Pivot = the foot of the trunk. */
  const TREE = { seed: 6113, split: 0.75, crown: [0, 0.10, 2.32], radii: [1.38, 1.05, 0.82] };
  const TREE_STATES = ['Summer', 'Blossom', 'Autumn', 'Bare'];
  function limb(list, a, b, r0, r1, tone, group) { // a chain of small lobes (flower stems)
    const len = Math.hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]), n = Math.max(2, Math.ceil(len / (Math.min(r0, r1) * 0.9)));
    for (let k = 0; k <= n; k++) {
      const f = k / n, r = r0 + (r1 - r0) * f;
      list.push({ x: a[0] + (b[0] - a[0]) * f, y: a[1] + (b[1] - a[1]) * f, z: a[2] + (b[2] - a[2]) * f, rx: r, ry: r, rz: r, tone, group, wood: true });
    }
  }
  // a whole-pixel stroke from a to b (picture px), square brush w wide; w = 1 steps four-connected
  function stroke(G, a, b, w, tone, onlyEmpty) {
    const n = Math.max(1, Math.ceil(Math.max(Math.abs(b[0] - a[0]), Math.abs(b[1] - a[1])) * 2));
    let px = null, py = null;
    const put = (x, y) => {
      const lo = -Math.floor((w - 1) / 2), hi = Math.ceil((w - 1) / 2);
      for (let yy = y + lo; yy <= y + hi; yy++) for (let xx = x + lo; xx <= x + hi; xx++) {
        if (xx < 0 || yy < 0 || xx >= G.w || yy >= G.h) continue;
        const i = yy * G.w + xx; if (onlyEmpty && G.k[i] !== null && !String(G.k[i]).startsWith('bark')) continue;
        G.k[i] = tone;
      }
    };
    for (let k = 0; k <= n; k++) {
      const x = Math.round(a[0] + (b[0] - a[0]) * k / n), y = Math.round(a[1] + (b[1] - a[1]) * k / n);
      if (px !== null && x !== px && y !== py) put(x, py);
      if (x !== px || y !== py) put(x, y);
      px = x; py = y;
    }
  }
  const TREE_PIC = { W: 120, H: 128, ox: 60, oy: 122 };
  const tp = p => [TREE_PIC.ox + p[0] * PPU, TREE_PIC.oy - (p[1] * SIN + p[2] * COS) * PPU];
  function treeWood() {
    const s = TREE.seed, segs = [];          // [a, b, width px, tone, front]
    const foot = [0, 0, 0], split = [0.03, 0.02, TREE.split];
    segs.push([foot, [0.02, 0.01, 0.4], 5, 'bark.mid', true], [[0.02, 0.01, 0.4], split, 4, 'bark.mid', true]);
    const ends = [];
    const ang = [3.55, 5.95, 1.75];           // west and a little south, east and a little south, north (behind)
    for (let k = 0; k < 3; k++) {
      const a = ang[k] + (u01(s, k, 1, 0) - 0.5) * 0.3, reach = 0.50 + 0.16 * u01(s, k, 2, 0);
      const mid = [split[0] + Math.cos(a) * reach, split[1] + Math.sin(a) * reach * 0.8, 1.55 + 0.25 * u01(s, k, 3, 0)];
      const a2 = a + (u01(s, k, 4, 0) - 0.5) * 0.5;
      const end = [mid[0] + Math.cos(a2) * 0.45, mid[1] + Math.sin(a2) * 0.35, mid[2] + 0.55 + 0.2 * u01(s, k, 5, 0)];
      const front = Math.sin(a) < 0.3;
      segs.push([split, mid, 3, 'bark.mid', front], [mid, end, 2, 'bark.dark', false]);
      ends.push({ p: end, a: a2, k }, { p: mid, a: a + 0.9, k: k + 10 });
    }
    return { segs, ends };
  }
  // twigs for the bare tree: forks of uneven length and angle, each a kinked pair of strokes
  function treeTwigs(ends) {
    const s = TREE.seed, segs = [], C = TREE.crown, Rr = TREE.radii;
    const inside = p => ((p[0] - C[0]) / Rr[0]) ** 2 + ((p[1] - C[1]) / Rr[1]) ** 2 + ((p[2] - C[2]) / Rr[2]) ** 2 < 1.05;
    function grow(p, yaw, pitch, len, depth, id) {
      if (depth > 5 || len < 0.06) return;
      const kink = (u01(s, id, 1, depth) - 0.5) * 0.5;
      const dir = (yw, pt) => [Math.cos(yw) * Math.cos(pt), Math.sin(yw) * Math.cos(pt) * 0.8, Math.sin(pt)];
      const d1 = dir(yaw + kink, pitch), d2 = dir(yaw - kink * 0.6, pitch + 0.15);
      const m = [p[0] + d1[0] * len * 0.5, p[1] + d1[1] * len * 0.5, p[2] + d1[2] * len * 0.5];
      let e = [m[0] + d2[0] * len * 0.5, m[1] + d2[1] * len * 0.5, m[2] + d2[2] * len * 0.5];
      if (!inside(e)) { e = [m[0] + d2[0] * len * 0.2, m[1] + d2[1] * len * 0.2, m[2] + d2[2] * len * 0.2]; depth = 9; }
      segs.push([p, m, 1, 'bark.dark', false], [m, e, 1, 'bark.dark', false]);
      const forks = u01(s, id, 2, depth) < 0.2 ? 1 : u01(s, id, 3, depth) < 0.12 ? 3 : 2;
      for (let f = 0; f < forks; f++) {
        const spread = (0.3 + 0.5 * u01(s, id, 10 + f, depth)) * (f % 2 ? 1 : -1) * (forks === 1 ? 0.3 : 1) + (f === 2 ? 0.9 : 0);
        const lift = (u01(s, id, 20 + f, depth) - 0.35) * 0.6;
        grow(f === 2 ? m : e, yaw + spread, Math.max(-0.2, Math.min(1.3, pitch + lift)), len * (0.58 + 0.28 * u01(s, id, 30 + f, depth)), depth + 1, h32(id, f, depth, 77) % 100000);
      }
    }
    for (const t of ends) { grow(t.p, t.a, t.k >= 10 ? 0.35 : 0.75, t.k >= 10 ? 0.36 : 0.42, 0, t.k * 31 + 5);
      grow(t.p, t.a + 1.3, 0.9, 0.3, 1, t.k * 31 + 6); grow(t.p, t.a - 1.2, 0.5, 0.3, 1, t.k * 31 + 7); }
    grow([0.05, 0.1, 2.0], 1.4, 1.2, 0.5, 1, 999);       // a leader up the middle
    return segs;
  }
  function crownMasses(state) {
    const s = TREE.seed, C = TREE.crown, Rr = TREE.radii, lobes = [];
    const n = 19, golden = Math.PI * (3 - Math.sqrt(5));
    for (let k = 0; k < n; k++) {
      const e = -0.45 + 1.35 * (k + 0.5) / n, az = 0.9 + k * golden + u01(s, k, 1, 3) * 0.5;   // elevation -0.45 .. 0.9
      const ce = Math.cos(Math.asin(Math.max(-1, Math.min(1, e))));
      const d = 0.56 + 0.26 * u01(s, k, 2, 3);
      const m = { x: C[0] + Math.cos(az) * ce * Rr[0] * d, y: C[1] + Math.sin(az) * ce * Rr[1] * d, z: C[2] + e * Rr[2] * d, r: 0.36 + 0.12 * u01(s, k, 3, 3) };
      const roll = u01(s, k, 4, 3) - 0.15 + e * 0.5;   // upper masses a step younger
      let tone = roll > 0.62 ? 'leaf.light' : roll > 0.12 ? 'leaf.mid' : 'leaf.deep';
      let ramp = ['leaf.hollow', 'leaf.deep', 'leaf.mid', 'leaf.light', 'leaf.tip'];
      if (state === 'Autumn') { tone = { 'leaf.light': u01(s, k, 5, 3) < 0.5 ? 'autumn.gold' : 'autumn.ochre', 'leaf.mid': u01(s, k, 5, 3) < 0.55 ? 'autumn.ochre' : 'autumn.rust', 'leaf.deep': u01(s, k, 5, 3) < 0.5 ? 'autumn.olive' : 'autumn.rust' }[tone]; ramp = ['autumn.olive', 'autumn.rust', 'autumn.ochre', 'autumn.gold']; }
      const common = { tone, ramp, group: 'm' + k, hollow: state === 'Autumn' ? 'autumn.olive' : 'leaf.deep', hollowGap: 0.32 };
      // leaf cells: the same small clusters as the island's broadleaves, a step up or down inside a mass
      Object.assign(common, { speck: [0.16, 0.2], cell: [4, 3], seed: h32(s, k, 6, 3) });
      if (state === 'Blossom') Object.assign(common, { speck: [0.1, 0.1], bloom: e > 0.2 ? 0.42 : 0.28, cell: [5, 4] });
      lobes.push(Object.assign({ x: m.x, y: m.y, z: m.z, rx: m.r, ry: m.r * 0.92, rz: m.r * 0.82 }, common));
      for (let q = 0; q < 9; q++) { // the scalloped rim
        const qa = u01(s, k, 10 + q, 4) * 6.283, qe = (u01(s, k, 30 + q, 4) - 0.35) * 1.6, rr = 0.11 + 0.07 * u01(s, k, 50 + q, 4), dd = m.r * 0.9;
        lobes.push(Object.assign({ x: m.x + Math.cos(qa) * Math.cos(qe) * dd, y: m.y + Math.sin(qa) * Math.cos(qe) * dd * 0.9, z: m.z + Math.sin(qe) * dd * 0.85, rx: rr, ry: rr, rz: rr * 0.9 }, common));
      }
      if (state === 'Autumn' && e < 0.35 && u01(s, k, 7, 3) < 0.8) for (let f = 0; f < 2; f++) // apples on the lower masses' fronts
        lobes.push({ x: m.x + (u01(s, k, 60 + f, 3) - 0.5) * m.r, y: m.y - m.r * 0.95, z: m.z - 0.12 + (u01(s, k, 70 + f, 3) - 0.5) * 0.25, rx: 0.05, ry: 0.05, rz: 0.05, tone: 'fruit.red', group: 'f' + k + f });
    }
    return lobes;
  }
  function treePiece(state) {
    const { W, H, ox, oy } = TREE_PIC, s = TREE.seed;
    const wood = treeWood();
    let G;
    if (state === 'Bare') {
      G = grid(W, H);
      for (const [a, b, w, tone] of treeTwigs(wood.ends)) stroke(G, tp(a), tp(b), w, tone, false);
      for (const [a, b, w, tone] of wood.segs) stroke(G, tp(a), tp(b), w, tone, false);
    } else {
      const lobes = crownMasses(state), R = raycast(lobes, W, H, ox, oy);
      G = shadeLobes(lobes, R, W, H, null, ox, oy);
      // small gaps through the crown, well inside it, the same in every leafy state
      let made = 0;
      for (let t = 0; t < 400 && made < 4; t++) {
        const x = Math.floor(u01(s, t, 1, 8) * W), y = Math.floor(u01(s, t, 2, 8) * H);
        let ok = true;
        for (let dy = -5; dy <= 5 && ok; dy++) for (let dx = -6; dx <= 6 && ok; dx++) { const c = at(G, x + dx, y + dy); if (c === null || String(c).startsWith('fruit')) ok = false; }
        if (!ok) continue;
        const hw = 2 + (h32(s, t, 3, 8) % 2), sk = (h32(s, t, 4, 8) % 3) - 1;   // a ragged hole about 4 x 3 px
        for (let dy = -1; dy <= 1; dy++) for (let dx = -hw; dx <= hw; dx++) {
          if (dy === -1 && (dx < -hw + 1 || dx > hw - 2 + sk)) continue;
          if (dy === 1 && (dx < -hw + 1 + Math.max(0, sk) || dx > hw - 1)) continue;
          G.k[(y + dy) * W + x + dx] = null;
        }
        made++;
      }
      // the wood: drawn behind the leaves (and through the gaps); the front limbs below the crown in front
      for (const [a, b, w, tone, front] of wood.segs) stroke(G, tp(a), tp(b), w, tone, !front);
    }
    despeckle(G, false);
    return crop(G, ox, oy);
  }

  /* ================================================================ 4. flower clumps and a bed
     Three clumps about 0.5 m across (oxeye daisy, lupin, wild rose) and a 2 m bed to stand against a wall,
     0.5 m deep, with its soil edge showing. Leaves in clumps like the hedge, flowers as small solid heads
     (never a lone pixel). Pivot = the centre of the clump's ground, or the middle of the bed's front edge. */
  const FLOWER = { seed: 3331 };
  const FLOWER_KEYS = ['FlowerClump_Daisy', 'FlowerClump_Lupin', 'FlowerClump_Rose', 'FlowerBed_Wall'];
  const LEAF_RAMP = ['bedleaf.deep', 'bedleaf.mid', 'bedleaf.light'];
  function leafMound(list, seed, cx, cy, w, d, h, salt) {
    const n = Math.max(4, Math.round(w * d / 0.014));
    for (let k = 0; k < n; k++) {
      const x = cx + (u01(seed, salt, k, 1) - 0.5) * w * 0.85, y = cy + (u01(seed, salt, k, 2) - 0.5) * d * 0.8;
      const r = 0.08 + 0.05 * u01(seed, salt, k, 3), roll = u01(seed, salt, k, 4);
      list.push({ x, y, z: h * (0.3 + 0.5 * u01(seed, salt, k, 5)), rx: r, ry: r, rz: r * 0.9, tone: roll < 0.35 ? 'bedleaf.deep' : roll < 0.8 ? 'bedleaf.mid' : 'bedleaf.light',
        ramp: LEAF_RAMP, speck: [0.15, 0.15], seed: h32(seed, salt, k, 9), hollow: 'bedleaf.deep', hollowGap: 0.12, group: 'l' + salt + ':' + k });
    }
  }
  function daisies(list, seed, cx, cy, w, d, h, salt) {
    leafMound(list, seed, cx, cy, w, d, h * 0.55, salt);
    const heads = [];
    for (let k = 0; k < 200 && heads.length < Math.round(w * d / 0.013); k++) { // heads kept apart so each reads alone
      const x = cx + (u01(seed, salt, k, 11) - 0.5) * w * 0.9, y = cy + (u01(seed, salt, k, 12) - 0.5) * d * 0.9;
      if (heads.some(q => Math.hypot(q[0] - x, (q[1] - y) * 1.4) < 0.11)) continue;
      heads.push([x, y, h * (0.72 + 0.28 * u01(seed, salt, k, 13)), k]);
    }
    for (const [x, y, z, k] of heads) {
      limb(list, [x, y, z * 0.5], [x, y, z - 0.03], 0.016, 0.016, 'bedleaf.light', 'st' + salt + k);
      list.push({ x, y, z, rx: 0.06, ry: 0.045, rz: 0.03, tone: u01(seed, salt, k, 14) < 0.75 ? 'daisy.white' : 'daisy.cream', group: 'd' + salt + k });
      list.push({ x, y: y - 0.03, z: z + 0.015, rx: 0.032, ry: 0.02, rz: 0.02, tone: 'daisy.eye', group: 'd' + salt + k });
    }
  }
  function lupins(list, seed, cx, cy, w, d, h, salt) {
    leafMound(list, seed, cx, cy, w, d, h * 0.4, salt);
    const n = Math.max(3, Math.round(w * d / 0.045)), tones = ['lupin.deep', 'lupin.mid', 'lupin.pale'];
    for (let k = 0; k < n; k++) {
      const x = cx + (u01(seed, salt, k, 11) - 0.5) * w * 0.85, y = cy + (u01(seed, salt, k, 12) - 0.5) * d * 0.8, top = h * (0.55 + 0.45 * u01(seed, salt, k, 13));
      const base = h * 0.38, pick = Math.floor(u01(seed, salt, k, 14) * 3);
      const lean = (u01(seed, salt, k, 15) - 0.5) * 0.16, bend = (u01(seed, salt, k, 16) - 0.5) * 0.05;   // spikes lean and bow
      const nf = Math.max(4, Math.ceil((top - base) / 0.045) + 1);   // florets close enough to make one spike
      // a spike: lower florets open (deeper), the tip still in bud (paler) and thinner; one hue family per spike
      for (let f = 0; f < nf; f++) {
        const t = f / (nf - 1), z = base + (top - base) * t, r = 0.044 - t * 0.016;
        list.push({ x: x + lean * t + bend * t * t, y, z, rx: r, ry: r, rz: 0.045, tone: tones[Math.min(2, Math.max(0, pick + (t > 0.6 ? 1 : 0) - (t < 0.3 ? 1 : 0)))], group: 'p' + salt + k });
      }
    }
  }
  function roses(list, seed, cx, cy, w, d, h, salt) {
    leafMound(list, seed, cx, cy, w, d, h * 0.85, salt);
    const n = Math.round(w * d / 0.012);
    for (let k = 0; k < n; k++) {
      const x = cx + (u01(seed, salt, k, 11) - 0.5) * w * 0.85, y = cy - d * 0.15 + (u01(seed, salt, k, 12) - 0.5) * d * 0.7, z = h * (0.45 + 0.45 * u01(seed, salt, k, 13));
      list.push({ x, y, z, rx: 0.05, ry: 0.04, rz: 0.04, tone: u01(seed, salt, k, 14) < 0.55 ? 'rose.mid' : 'rose.pale', group: 'r' + salt + k });
    }
  }
  function flowerPiece(key) {
    const s = FLOWER.seed + key.length * 13 + key.charCodeAt(12), lobes = [];
    let W = 40, Hp = 48, ox = 20, oy = 40, soil = false;
    if (key === 'FlowerClump_Daisy') daisies(lobes, s, 0, 0, 0.5, 0.45, 0.55, 1);
    else if (key === 'FlowerClump_Lupin') lupins(lobes, s, 0, 0, 0.5, 0.45, 0.95, 2);
    else if (key === 'FlowerClump_Rose') roses(lobes, s, 0, 0, 0.55, 0.5, 0.6, 3);
    else { // the wall bed: 2 m by 0.5 m, roses at the back, lupins between, daisies in front, soil edge
      W = 80; Hp = 56; ox = 40; oy = 48; soil = true;
      roses(lobes, s, -0.55, 0.36, 0.9, 0.26, 0.62, 11); roses(lobes, s, 0.5, 0.36, 0.9, 0.26, 0.58, 12);
      lupins(lobes, s, -0.05, 0.30, 0.6, 0.24, 0.95, 13); lupins(lobes, s, 0.82, 0.30, 0.34, 0.22, 0.85, 14); lupins(lobes, s, -0.85, 0.30, 0.25, 0.2, 0.9, 17);
      daisies(lobes, s, -0.5, 0.15, 0.95, 0.24, 0.45, 15); daisies(lobes, s, 0.48, 0.15, 0.95, 0.24, 0.45, 16);
      // leaves spilling over the front edge, so the soil shows only here and there
      for (let k = 0; k < 26; k++) {
        if (u01(s, k, 90, 1) < 0.25) continue;
        const x = -0.98 + k * 0.078 + (u01(s, k, 91, 1) - 0.5) * 0.05, r = 0.065 + 0.04 * u01(s, k, 92, 1), roll = u01(s, k, 93, 1);
        lobes.push({ x, y: 0.03 + 0.05 * u01(s, k, 94, 1), z: 0.04 + 0.05 * u01(s, k, 95, 1), rx: r, ry: r, rz: r * 0.8, tone: roll < 0.5 ? 'bedleaf.deep' : 'bedleaf.mid',
          ramp: LEAF_RAMP, speck: [0.15, 0.15], seed: h32(s, k, 96, 1), hollow: 'bedleaf.deep', hollowGap: 0.12, group: 'e' + k });
      }
    }
    const R = raycast(lobes, W, Hp, ox, oy);
    const G = shadeLobes(lobes, R, W, Hp, null, ox, oy);
    if (soil) { // the bed's turned earth, a flat strip 2 m by 0.5 m, where no leaf covers it
      for (let y = 0; y < Hp; y++) for (let x = 0; x < W; x++) {
        const X = (x + 0.5 - ox) / PPU, Y = -(y + 0.5 - oy) / (PPU * SIN);
        if (Math.abs(X) <= 1.0 && Y >= 0 && Y <= 0.5 && G.k[y * W + x] === null) G.k[y * W + x] = (Y < 0.08 || vnoise(x, y, 4, 0, 0, s) < 0.4) ? 'soil.dark' : 'soil.mid';
      }
    }
    despeckle(G, false);
    return crop(G, ox, oy);
  }

  /* ================================================================ 5. tidy outbuilding (smokehouse)
     4 m along the street by 3 m deep, square to the screen, ridge running east to west, the long side and
     its door facing the street. Walls of weathered cedar shingle in kept courses, a cedar shingle roof,
     a closed plank door with iron straps, a louvred vent and a small brick chimney. Drawn straight onto
     the grid: every course, board and seam is a whole pixel. Pivot = the middle of the front wall's foot. */
  const SHED = { seed: 2207, wide: 4.0, deep: 3.0, wall: 2.1, pitch: 34, eave: 0.18, verge: 0.16 };
  function shedPiece() {
    const s = SHED.seed;
    const wallW = Math.round(SHED.wide * PPU), wallH = Math.round(SHED.wall * UP);            // 128 x 51
    const rise = (SHED.deep / 2) * Math.tan(SHED.pitch * Math.PI / 180);                       // ridge above the eave
    const roofH = Math.round(((SHED.deep / 2) * SIN + rise * COS) * PPU);                      // front slope on screen
    const eaveDrop = Math.round(SHED.eave * Math.sin(SHED.pitch * Math.PI / 180) * COS * PPU) + 1;
    const ov = Math.round(SHED.verge * PPU), chimH = 14, W = wallW + 2 * ov, H = 4 + wallH + roofH + chimH;
    const G = grid(W, H), x0 = ov, base = H - 1;                                                 // base: the ground row
    const set = (x, y, k) => { if (x >= 0 && y >= 0 && x < W && y < H) G.k[y * W + x] = k; };
    const wallTop = base - wallH + 1;
    // walls: small shingles, courses 4 px high (three of face over a butt line), 3 to 6 px wide, staggered;
    // a shingle is told from its neighbour by its own grey more than by a seam, and a butt line runs on
    // under most of a course but breaks where a shingle hangs a pixel lower, so they never read as brick
    for (let row = 0; wallTop + row * 4 <= base; row++) {
      let x = x0 - ((row * 3) % 5), n = 0, last = null;
      while (x < x0 + wallW) {
        const w = 3 + (h32(s, row, n, 1) % 4), r = u01(s, row, n, 2), long = h32(s, row, n, 3) % 4 === 0;
        let tone = r < 0.22 ? 'wall.dark' : r < 0.74 ? 'wall.mid' : 'wall.light';
        if (tone === last) tone = tone === 'wall.mid' ? (r < 0.5 ? 'wall.dark' : 'wall.light') : 'wall.mid';
        for (let yy = 0; yy < 4; yy++) for (let xx = 0; xx < w; xx++) {
          const X = x + xx, Y = wallTop + row * 4 + yy;
          if (X < x0 || X >= x0 + wallW || Y > base) continue;
          set(X, Y, yy === 3 && !long ? 'wall.seam' : tone);
        }
        last = tone; x += w; n++;
      }
    }
    // sill stones along the foot, 4 px
    for (let x = x0; x < x0 + wallW; x++) for (let y = base - 3; y <= base; y++) set(x, y, ((Math.floor((x - x0) / 11) + (y > base - 2 ? 1 : 0)) % 2) ? 'sill.mid' : 'sill.dark');
    // corner boards
    for (let y = wallTop; y <= base - 4; y++) for (const x of [x0, x0 + 1, x0 + 2, x0 + wallW - 3, x0 + wallW - 2, x0 + wallW - 1]) set(x, y, (x === x0 + 2 || x === x0 + wallW - 3) ? 'trim.dark' : 'trim.light');
    // the door: 0.9 m by 1.9 m, west of centre, vertical planks, two iron straps and a latch
    const dW = 30, dH = Math.round(1.9 * UP), dx = x0 + 30, dy = base - 3 - dH;
    for (let y = dy - 2; y < base - 3; y++) for (let x = dx - 2; x < dx + dW + 2; x++) set(x, y, (x < dx || x >= dx + dW || y < dy) ? 'trim.light' : 'door.plank');
    for (let y = dy; y < base - 3; y++) for (let x = dx; x < dx + dW; x++) {
      const p = Math.floor((x - dx) / 6), edge = (x - dx) % 6 === 5;
      set(x, y, edge ? 'door.seam' : (p % 2 ? 'door.worn' : 'door.plank'));
    }
    for (const sy of [dy + 6, dy + dH - 9]) for (let y = sy; y < sy + 2; y++) for (let x = dx + 1; x < dx + 18; x++) set(x, y, 'iron.dark');
    for (let y = dy + 22; y < dy + 26; y++) for (let x = dx + dW - 6; x < dx + dW - 3; x++) set(x, y, y < dy + 24 ? 'iron.mid' : 'iron.dark');
    // a louvred vent high on the east half: slats of trim and dark gaps
    const vx = x0 + 84, vy = wallTop + 8, vw = 16, vh = 12;
    for (let y = vy; y < vy + vh; y++) for (let x = vx; x < vx + vw; x++) {
      const frame = x < vx + 2 || x >= vx + vw - 2 || y < vy + 2 || y >= vy + vh - 2;
      set(x, y, frame ? 'trim.light' : ((y - vy) % 3 === 2 ? 'trim.dark' : 'shingle.dark'));
    }
    // roof: the front slope, shingle courses 4 px, eave fascia, overhang on both ends
    const eaveY = wallTop - 1 + eaveDrop, ridgeY = eaveY - roofH;
    for (let y = ridgeY; y <= eaveY; y++) {
      const course = Math.floor((eaveY - y) / 4), inC = (eaveY - y) % 4;
      let x = -((course * 5) % 9), n = 0;
      while (x < W) {
        const w = 6 + (h32(s, 500 + course, n, 1) % 5), r = u01(s, 500 + course, n, 2);
        const tone = r < 0.08 ? 'shingle.dark' : r < 0.62 ? 'shingle.mid' : r < 0.96 ? 'shingle.light' : 'shingle.pale';
        for (let xx = 0; xx < w; xx++) { const X = x + xx; if (X < 0 || X >= W) continue;
          set(X, y, inC === 0 ? 'shingle.dark' : (xx === w - 1 && inC > 1 && (n % 2 === 0)) ? 'shingle.dark' : tone); }
        x += w; n++;
      }
    }
    for (let x = 0; x < W; x++) { set(x, eaveY + 1, 'trim.dark'); set(x, eaveY + 2, 'trim.dark'); }   // fascia board
    for (let y = ridgeY - 2; y < ridgeY; y++) for (let x = 0; x < W; x++) set(x, y, 'shingle.light'); // ridge cap
    for (let y = ridgeY - 2; y <= eaveY + 2; y++) for (const x of [0, 1, W - 2, W - 1]) set(x, y, 'trim.dark');     // bargeboards
    // brick chimney through the front slope near the west end, rising past the ridge
    const cx0 = 18, cw = 12, cTop = ridgeY - 2 - chimH + 2, cBot = ridgeY + 16;
    for (let y = cTop; y < cBot; y++) for (let x = cx0; x < cx0 + cw; x++) {
      const cap = y < cTop + 2;
      const course = Math.floor((y - cTop - 2) / 3), mortar = (y - cTop - 2) % 3 === 2;
      const brick = Math.floor((x - cx0 + (course % 2) * 3) / 6);
      set(x, y, cap ? 'sill.mid' : mortar ? 'brick.dark' : ((brick + course) % 3 === 0 ? 'brick.light' : 'brick.mid'));
    }
    despeckle(G, false);
    return { G, px: x0 + Math.round(wallW / 2), py: base };
  }

  /* ---------------------------------------------------------------- render entry points */
  const HEDGE_KEYS = [];
  for (const h of ['Hedge100', 'Hedge50']) for (const k of Object.keys(HEDGE_PIECES)) HEDGE_KEYS.push(h + '_' + k);
  const EDGE_KEYS = [];
  for (const k of ['Turf', 'Dirt']) for (const st of ['_Lo', '', '_Hi']) EDGE_KEYS.push('StonePath' + k + st);
  const KEYS = ['StonePath_Lo', 'StonePath', 'StonePath_Hi'].concat(EDGE_KEYS, HEDGE_KEYS, TREE_STATES.map(t => 'AppleTree_' + t), FLOWER_KEYS, ['Smokehouse']);
  const cache = new Map();
  function build(key) {
    if (cache.has(key)) return cache.get(key);
    let out;
    if (EDGE_KEYS.includes(key)) {
      const kind = key.includes('Turf') ? 'Turf' : 'Dirt', step = key.endsWith('_Lo') ? 'Lo' : key.endsWith('_Hi') ? 'Hi' : 'Base';
      const E = pathEdge(step, kind);
      out = { w: E.w, h: E.h, rgba: toRGBA(E), tones: E.k.slice(), kind: 'edge' };
    } else if (key.startsWith('StonePath')) {
      const step = key.endsWith('_Lo') ? 'Lo' : key.endsWith('_Hi') ? 'Hi' : 'Base';
      const { G, keep } = pathTile(step);
      out = { w: G.w, h: G.h, rgba: toRGBA(G), keep, tones: G.k.slice(), kind: 'ground' };
    } else if (key.startsWith('Hedge')) {
      const H = key.startsWith('Hedge100') ? 1.0 : 0.5, r = hedgePiece(key.slice(key.indexOf('_') + 1), H);
      out = { w: r.G.w, h: r.G.h, rgba: toRGBA(r.G), tones: r.G.k.slice(), px: r.px, py: r.py, kind: 'raised' };
    } else if (key.startsWith('AppleTree_')) {
      const r = treePiece(key.slice(10));
      out = { w: r.G.w, h: r.G.h, rgba: toRGBA(r.G), tones: r.G.k.slice(), px: r.px, py: r.py, kind: 'raised' };
    } else if (key.startsWith('Flower')) {
      const r = flowerPiece(key);
      out = { w: r.G.w, h: r.G.h, rgba: toRGBA(r.G), tones: r.G.k.slice(), px: r.px, py: r.py, kind: 'raised' };
    } else if (key === 'Smokehouse') {
      const r = shedPiece();
      out = { w: r.G.w, h: r.G.h, rgba: toRGBA(r.G), tones: r.G.k.slice(), px: r.px, py: r.py, kind: 'raised' };
    } else throw new Error('unknown piece ' + key);
    cache.set(key, out); return out;
  }
  function render(key) { const b = build(key); return { w: b.w, h: b.h, rgba: b.rgba, px: b.px, py: b.py }; }
  function keepMap(key) { const b = build(key); return b.keep; }
  function toneKeys(key) { return build(key).tones; }

  const api = { VERSION, PPU, ELEVATION, UP, NORTH, MATERIALS, TONES, KEYS, render, keepMap, toneKeys, h32 };
  root.TavernStreet = api;
  if (typeof module !== 'undefined' && module.exports) module.exports = api;
})(typeof globalThis !== 'undefined' ? globalThis : this);

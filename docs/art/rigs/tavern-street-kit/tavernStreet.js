/* St Peters tavern street. Pixel rigs at 32 px/m, elevation 40 degrees, camera looking north.
   Every picture is drawn from integer hashes of fixed seeds: the same call gives the same bytes on every run.
   Flat stepped tones only: no outline, no dither, no painted key light or cast shadow (the game lights the
   picture and casts its shadow). Coordinates are cell corners from the top left, +x right, +y down. */
(function (root) {
  'use strict';
  const VERSION = '1.0.0', PPU = 32, ELEVATION = 40;
  const UP = PPU * Math.cos(ELEVATION * Math.PI / 180);     // 24.51 px per metre of height
  const NORTH = PPU * Math.sin(ELEVATION * Math.PI / 180);  // 20.57 px per metre of depth

  /* ---------------------------------------------------------------- tones, by material (3 to 5 each) */
  const MATERIALS = {
    // grey-brown beach stone with a few red island sandstones among them
    stone: { s1: '#6c5a43', s2: '#7a6749', s3: '#887453', s4: '#96815d', red: '#82603f' },
    // the joints: packed earth, the island's red-brown dirt
    joint: { earth: '#5f4632', worn: '#715339' },
    // turf in the joints
    turf: { mid: '#485d2f', tip: '#53683e' },
    // hedge leaves (the island's shrub greens, one step warmer)
    hedge: { hollow: '#1a2b25', deep: '#263b2f', mid: '#355238', light: '#4c6a40', tip: '#6c8150' },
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
    shingle: { dark: '#4a4440', mid: '#5f5852', light: '#736b63', pale: '#857c71' },
    wall: { seam: '#4f4841', dark: '#625a51', mid: '#746b60', light: '#867c6f' },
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
    const get = wrap ? atWrap : at;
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
        if (a !== b && a === d && b === c) { G.k[mod(y, G.h) * G.w + mod(x + 1, G.w)] = a; changed++; }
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
      const size = 0.62 + u01(seed, i, j, 3) * 0.52;
      st.push({ id: st.length, x: (i + off + jx) * sx, y: (j + 0.5 + jy) * sy, r: size, tone: u01(seed, i, j, 4), lostRoll: u01(seed, i, j, 5),
        keep: u01(seed, i, j, 6), lobe: [u01(seed, i, j, 8), u01(seed, i, j, 9), u01(seed, i, j, 10)] });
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
      const lost = s.lostRoll < P.lost * (0.4 + wear * 1.4);
      const loose = vnoise(x, y, 8, 32, 32, seed + 31);
      const rim = 0.74 + 0.10 * (1 - loose) - 0.05 * P.wide * wear;
      const isStone = !lost && F.d1s[i] < rim && F.gaps[i] > 0.08 + 0.30 * loose * loose + 0.06 * P.wide * wear;
      if (isStone) {
        const t = s.tone;
        G.k[i] = t < 0.08 ? 'stone.red' : t < 0.30 ? 'stone.s1' : t < 0.58 ? 'stone.s2' : t < 0.84 ? 'stone.s3' : 'stone.s4';
        keep[i] = 64 + Math.floor(s.keep * 191);
      } else {
        const open = lost || F.d1s[i] > 0.86 || F.gaps[i] > 0.30;
        const turf = open && green > 1 - P.turf + (lost ? 0.10 : 0);
        G.k[i] = turf ? (green > 1 - P.turf * 0.55 ? 'turf.tip' : 'turf.mid') : (open && wear > 0.55 ? 'joint.worn' : 'joint.earth');
        keep[i] = turf ? 8 : 24 + Math.floor(wear * 24);
      }
    }
    despeckle(G, true);
    // keep follows the final tones: any texel that ended up a joint tone keeps the joint rank
    for (let i = 0; i < W * H; i++) {
      if (!G.k[i].startsWith('stone')) keep[i] = Math.min(keep[i], 48);
      else keep[i] = 64 + Math.floor(F.st[F.own[i]].keep * 191);
    }
    return { G, keep };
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
        const u = (i % W) - L.su, v = Math.floor(i / W) - L.sv, cw = 5, ch = 4;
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

  /* ================================================================ 2. rounded hedge and shrub row
     Modular on the world grid: a piece is one cell, 1 m east by 1.556 m north (32 x 32 px of ground on
     screen). A piece names the sides the hedge leaves by (N, E, S, W). Clumps that sit on a shared side are
     the SAME set for every piece with that side, so any two pieces that meet draw the same leaves across
     the join; each piece keeps only the leaves whose visible point lies in its own cell. The pivot is the
     centre of the cell's ground, the sort point. Heights: 1.0 m and 0.5 m. */
  const CELL_X = 1, CELL_Y = 1 / SIN;                 // metres east and north of one 32 x 32 ground cell
  // A run's two joins each come in two sets, 0 and 1: run A joins (0, 0), B (0, 1), C (1, 0), D (1, 1), listed
  // as (W, E) or (S, N). Ends, corners and shrubs always join with set 0. A placer picks a set for every join
  // between two runs and takes the run piece that has it, so the leaves across a join never repeat in step.
  const JOIN_SETS = { A: [0, 0], B: [0, 1], C: [1, 0], D: [1, 1] };
  const HEDGE = { seed: 9157, thick: 0.78, ramp: ['hedge.hollow', 'hedge.deep', 'hedge.mid', 'hedge.light', 'hedge.tip'] };
  const HEDGE_PIECES = {
    RunEW_A: 'EW', RunEW_B: 'EW', RunEW_C: 'EW', RunEW_D: 'EW', RunNS_A: 'NS', RunNS_B: 'NS', RunNS_C: 'NS', RunNS_D: 'NS',
    EndE: 'W', EndW: 'E', EndN: 'S', EndS: 'N', CornerNE: 'NE', CornerNW: 'NW', CornerSE: 'SE', CornerSW: 'SW', ShrubA: '', ShrubB: ''
  };
  function hedgeClump(list, seed, x, y, z, r, H, salt, group) {
    // one clump = a few lobes round its centre; lumpier at the top
    const n = 3 + (h32(seed, salt, 1, 0) % 3);
    const roll = u01(seed, salt, 2, 0);
    const base = (!String(group).startsWith('c') && roll < 0.30) ? 'hedge.deep' : roll < 0.74 ? 'hedge.mid' : 'hedge.light';
    for (let k = 0; k < n; k++) {
      const a = u01(seed, salt, 10 + k, 1) * 6.283, e = (u01(seed, salt, 10 + k, 2) - 0.3) * 1.2;
      const d = r * (k === 0 ? 0 : 0.45 + 0.25 * u01(seed, salt, 10 + k, 3));
      const rr = r * (k === 0 ? 0.92 : 0.55 + 0.2 * u01(seed, salt, 10 + k, 4));
      const zz = Math.min(z + Math.sin(e) * d, H - rr * 0.82);
      list.push({ x: x + Math.cos(a) * Math.cos(e) * d, y: y + Math.sin(a) * Math.cos(e) * d * 0.8, z: zz, rx: rr, ry: rr * 0.95, rz: rr * 0.9,
        tone: base, ramp: HEDGE.ramp, speck: [0.12, 0.22], seed: h32(seed, salt, k, 99), hollow: 'hedge.hollow', hollowGap: 0.22, group });
    }
  }
  // the clumps of one straight stretch from a to b (ground metres) at the hedge's height H
  function hedgeStretch(list, seed, a, b, H, tag, canonical) {
    const len = Math.hypot(b[0] - a[0], b[1] - a[1]), ux = (b[0] - a[0]) / len, uy = (b[1] - a[1]) / len, nx = -uy, ny = ux;
    const rows = H > 0.75 ? [[-0.24, 0.20, 0.25], [0.20, 0.22, 0.27], [-0.05, 0.56, 0.30], [0.12, 0.70, 0.28], [-0.18, 0.74, 0.26]]
                          : [[-0.20, 0.30, 0.21], [0.18, 0.32, 0.22], [-0.02, 0.62, 0.22]];
    const step = 0.27, n = Math.max(1, Math.round(len / step));
    for (let k = 0; k < n; k++) for (let r = 0; r < rows.length; r++) {
      const salt = h32(tag, k, r, 5), f = (k + 0.5) / n;
      const [lat, zf, rad] = rows[r];
      const jl = (u01(seed, salt, 1, 1) - 0.5) * 0.10, ja = (u01(seed, salt, 1, 2) - 0.5) * 0.10, jz = (u01(seed, salt, 1, 3) - 0.5) * (zf > 0.5 ? 0.22 : 0.10) * H;
      const sc = 1;
      const x = a[0] + ux * (f * len + ja) + nx * (lat * sc + jl), y = a[1] + uy * (f * len + ja) + ny * (lat * sc + jl);
      hedgeClump(list, seed, x, y, zf * H + jz, rad * sc * (0.85 + 0.3 * u01(seed, salt, 1, 4)), H, salt, canonical ? 'c' + tag + ':' + k + ':' + r : tag + ':' + k + ':' + r);
    }
  }
  function hedgePiece(key, H) {
    const arms = HEDGE_PIECES[key], seed = HEDGE.seed + (H > 0.75 ? 0 : 500) + h32(key.length, key.charCodeAt(key.length - 1), 3, 3) % 97;
    const cx = CELL_X / 2, cy = CELL_Y / 2, lobes = [];
    // the shared sets on each side: centred on the side, 0.30 m long, identical for every piece with that side
    const sideSeed = HEDGE.seed + (H > 0.75 ? 0 : 500);
    const sets = key.startsWith('Run') ? JOIN_SETS[key.slice(-1)] : [0, 0];
    for (const sd of arms) {
      const tag = sd === 'E' || sd === 'W' ? 1 : 2, local = [];
      const set = (sd === 'W' || sd === 'S') ? sets[0] : sets[1];
      hedgeStretch(local, sideSeed, tag === 1 ? [-0.15, cy] : [cx, -0.15], tag === 1 ? [0.15, cy] : [cx, 0.15], H, 7000 + tag * 10 + set, true);
      const ox = sd === 'E' ? CELL_X : 0, oy = sd === 'N' ? CELL_Y : 0;
      for (const L of local) lobes.push(Object.assign({}, L, { x: L.x + ox, y: L.y + oy }));
    }
    // the body: from the centre to each side the hedge leaves by, stopping short of the shared set
    const reachX = CELL_X / 2 - 0.15, reachY = CELL_Y / 2 - 0.15;
    const ends = { E: [cx + reachX, cy], W: [cx - reachX, cy], N: [cx, cy + reachY], S: [cx, cy - reachY] };
    if (!arms.length) { // a lone shrub: one rounded mass a little narrower than the hedge is thick
      hedgeStretch(lobes, seed, [cx - 0.16, cy], [cx + 0.16, cy], H, 300, false);
    } else {
      for (const sd of arms) hedgeStretch(lobes, seed, [cx, cy], ends[sd], H, 100 + 'NESW'.indexOf(sd) * 10, false);
      if (arms.length === 1) hedgeStretch(lobes, seed, [cx - 0.02, cy], [cx + 0.02, cy], H, 200, false); // the rounded end
    }
    // picture: wide enough for the cell and its leaves
    const W = 64, Hp = 96, ox = 16, oy = 80;          // ground (0, 0) of the cell at picture (16, 80)
    const pivotX = ox + 16, pivotY = oy - 16;          // the cell's ground centre
    const Rr = raycast(lobes, W, Hp, ox, oy);
    const own = (i, L) => {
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
     3.3 m high, crown about 2.7 m across on a 1.2 m clear trunk, so a person shows past it. The limbs are
     chains of small lobes; the crown is leaf clumps set on the limb tips. Four states share one skeleton:
     summer, blossom, autumn (whole clumps gone, fruit), bare. Pivot = the foot of the trunk. */
  const TREE = { seed: 6113, height: 3.3, clear: 1.2 };
  const TREE_STATES = ['Summer', 'Blossom', 'Autumn', 'Bare'];
  function limb(list, a, b, r0, r1, tone, group) {
    const len = Math.hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]), n = Math.max(2, Math.ceil(len / (Math.min(r0, r1) * 0.9)));
    for (let k = 0; k <= n; k++) {
      const f = k / n, r = r0 + (r1 - r0) * f;
      list.push({ x: a[0] + (b[0] - a[0]) * f, y: a[1] + (b[1] - a[1]) * f, z: a[2] + (b[2] - a[2]) * f, rx: r, ry: r, rz: r, tone, group, wood: true });
    }
  }
  function treeSkeleton() {
    const s = TREE.seed, wood = [], tips = [];
    const top = [0.06, 0.04, TREE.clear];
    limb(wood, [0, 0, 0], [0.0, 0.0, 0.12], 0.15, 0.11, 'bark.mid', 'trunk');
    limb(wood, [0.0, 0.0, 0.12], top, 0.11, 0.085, 'bark.mid', 'trunk');
    const nLimb = 6;
    for (let k = 0; k < nLimb; k++) {
      const a = (k / nLimb + u01(s, k, 1, 0) * 0.12) * 6.283, rise = 0.55 + u01(s, k, 2, 0) * 0.35, reach = 0.75 + u01(s, k, 3, 0) * 0.45;
      const base = [top[0], top[1], top[2] - 0.08 + 0.12 * u01(s, k, 4, 0)];
      const mid = [base[0] + Math.cos(a) * reach * 0.55, base[1] + Math.sin(a) * reach * 0.45, base[2] + rise * 0.6];
      const end = [base[0] + Math.cos(a) * reach, base[1] + Math.sin(a) * reach * 0.8, base[2] + rise + 0.35 * u01(s, k, 5, 0)];
      const tone = u01(s, k, 6, 0) < 0.5 ? 'bark.mid' : 'bark.dark';
      limb(wood, base, mid, 0.07, 0.055, tone, 'limb' + k);
      limb(wood, mid, end, 0.055, 0.035, tone, 'limb' + k);
      tips.push({ p: end, k });
      tips.push({ p: mid, k: k + 10 });
      for (let t = 0; t < 4; t++) { // forks and twigs, up and out, two steps each
        const ta = a + (u01(s, k, 20 + t, 0) - 0.5) * 1.8, tl = 0.22 + 0.22 * u01(s, k, 30 + t, 0);
        const from = t >= 2 ? mid : end;
        const knee = [from[0] + Math.cos(ta) * tl * 0.5, from[1] + Math.sin(ta) * tl * 0.4, from[2] + 0.10 + 0.08 * u01(s, k, 45 + t, 0)];
        const to = [from[0] + Math.cos(ta + 0.3) * tl, from[1] + Math.sin(ta + 0.3) * tl * 0.8, from[2] + 0.20 + 0.25 * u01(s, k, 40 + t, 0)];
        limb(wood, from, knee, 0.035, 0.03, 'bark.dark', 'twig' + k + t);
        limb(wood, knee, to, 0.03, 0.022, 'bark.dark', 'twig' + k + t);
        tips.push({ p: to, k: 100 + k * 4 + t });
        if (t < 2) { const sp = [knee[0] + Math.cos(ta - 0.9) * 0.2, knee[1] + Math.sin(ta - 0.9) * 0.16, knee[2] + 0.16];
          limb(wood, knee, sp, 0.022, 0.02, 'bark.dark', 'spur' + k + t); tips.push({ p: sp, k: 500 + k * 4 + t }); }
      }
    }
    limb(wood, top, [0.0, 0.12, TREE.height - 0.75], 0.06, 0.04, 'bark.mid', 'leader');
    tips.push({ p: [0.0, 0.12, TREE.height - 0.6], k: 900 });
    for (let f = 0; f < 6; f++) { // fill the top of the dome round the leader
      const a = f / 6 * 6.283 + u01(s, f, 70, 0), d = 0.25 + 0.3 * u01(s, f, 71, 0);
      tips.push({ p: [Math.cos(a) * d, 0.12 + Math.sin(a) * d * 0.8, TREE.height - 0.55 - 0.3 * u01(s, f, 72, 0)], k: 910 + f });
    }
    return { wood, tips };
  }
  function treePiece(state) {
    const s = TREE.seed, { wood, tips } = treeSkeleton(), lobes = wood.slice();
    const ramps = {
      Summer: ['leaf.hollow', 'leaf.deep', 'leaf.mid', 'leaf.light', 'leaf.tip'],
      Autumn: ['leaf.hollow', 'autumn.olive', 'autumn.rust', 'autumn.ochre', 'autumn.gold']
    };
    if (state !== 'Bare') {
      for (const t of tips) {
        const n = 1;
        for (let c = 0; c < n; c++) {
          const salt = t.k * 7 + c;
          if (state === 'Autumn' && u01(s, salt, 77, 0) < 0.34) continue;   // a third of the clumps have fallen, whole
          const r = (t.k >= 100 ? 0.21 : t.k >= 10 ? 0.22 : 0.29) * (0.85 + 0.3 * u01(s, salt, 1, 1));
          const p = [t.p[0] + (u01(s, salt, 2, 1) - 0.5) * 0.25, t.p[1] + (u01(s, salt, 3, 1) - 0.5) * 0.2, Math.min(TREE.height - r * 0.85, t.p[2] + 0.08 + (u01(s, salt, 4, 1) - 0.5) * 0.2)];
          const roll = u01(s, salt, 5, 1);
          let base, ramp = ramps[state];
          if (state === 'Blossom') { base = roll < 0.5 ? 'leaf.mid' : 'leaf.light'; ramp = ramps.Summer; }
          else if (state === 'Autumn') base = roll < 0.25 ? 'autumn.olive' : roll < 0.6 ? 'autumn.ochre' : 'autumn.rust';
          else base = roll < 0.3 ? 'leaf.deep' : roll < 0.75 ? 'leaf.mid' : 'leaf.light';
          const m = 3 + (h32(s, salt, 6, 1) % 3);
          for (let q = 0; q < m; q++) {
            const a = u01(s, salt, 10 + q, 2) * 6.283, e = (u01(s, salt, 10 + q, 3) - 0.3) * 1.2, d = q === 0 ? 0 : r * (0.45 + 0.25 * u01(s, salt, 10 + q, 4));
            const rr = r * (q === 0 ? 0.9 : 0.55 + 0.2 * u01(s, salt, 10 + q, 5));
            lobes.push({ x: p[0] + Math.cos(a) * Math.cos(e) * d, y: p[1] + Math.sin(a) * Math.cos(e) * d * 0.8, z: p[2] + Math.sin(e) * d, rx: rr, ry: rr * 0.95, rz: rr * 0.88,
              tone: base, ramp, speck: [0.10, 0.22], bloom: state === 'Blossom' ? 0.42 : 0, seed: h32(s, salt, q, 9), hollow: 'leaf.hollow', hollowGap: 0.45, group: 'c' + salt });
          }
          if (state === 'Autumn' && u01(s, salt, 8, 1) < 0.6) // apples hanging under the clump
            for (let f = 0; f < 2; f++) lobes.push({ x: p[0] + (u01(s, salt, 50 + f, 1) - 0.5) * r * 1.4, y: p[1] - r * 0.55, z: p[2] - r * 0.45 + (u01(s, salt, 60 + f, 1) - 0.5) * 0.15, rx: 0.045, ry: 0.045, rz: 0.045, tone: 'fruit.red', group: 'f' + salt + f });
        }
      }
    }
    const W = 112, Hp = 120, ox = 56, oy = 112;
    const R = raycast(lobes, W, Hp, ox, oy);
    const G = shadeLobes(lobes, R, W, Hp, null, ox, oy);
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
    const n = Math.max(3, Math.round(w * d / 0.035)), tones = ['lupin.deep', 'lupin.mid', 'lupin.pale'];
    for (let k = 0; k < n; k++) {
      const x = cx + (u01(seed, salt, k, 11) - 0.5) * w * 0.8, y = cy + (u01(seed, salt, k, 12) - 0.5) * d * 0.8, top = h * (0.8 + 0.2 * u01(seed, salt, k, 13));
      const base = h * 0.4, pick = Math.floor(u01(seed, salt, k, 14) * 3);
      // a spike: lower florets open (deeper), the tip still in bud (paler); one hue family per spike
      for (let f = 0; f < 6; f++) {
        const z = base + (top - base) * (f / 5), r = 0.045 - f * 0.004;
        list.push({ x, y, z, rx: r, ry: r, rz: 0.05, tone: tones[Math.min(2, Math.max(0, pick + (f > 3 ? 1 : 0) - (f < 2 ? 1 : 0)))], group: 'p' + salt + k });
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
    // walls: shingle courses 5 px high (a seam row and four of face), shingles 6 to 11 px wide, staggered;
    // only every other joint opens a seam, so the courses read as long rows, not blocks
    for (let row = 0; wallTop + row * 5 <= base; row++) {
      let x = x0 - ((row * 4) % 9), n = 0;
      while (x < x0 + wallW) {
        const w = 6 + (h32(s, row, n, 1) % 6), r = u01(s, row, n, 2), seam = h32(s, row, n, 3) % 2 === 0;
        const tone = r < 0.18 ? 'wall.dark' : r < 0.80 ? 'wall.mid' : 'wall.light';
        for (let yy = 0; yy < 5; yy++) for (let xx = 0; xx < w; xx++) {
          const X = x + xx, Y = wallTop + row * 5 + yy;
          if (X < x0 || X >= x0 + wallW || Y > base) continue;
          set(X, Y, yy === 4 ? 'wall.seam' : (seam && xx === w - 1 && yy >= 1) ? 'wall.seam' : tone);
        }
        x += w; n++;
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
        const tone = r < 0.12 ? 'shingle.dark' : r < 0.66 ? 'shingle.mid' : r < 0.94 ? 'shingle.light' : 'shingle.pale';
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
  const KEYS = ['StonePath_Lo', 'StonePath', 'StonePath_Hi'].concat(HEDGE_KEYS, TREE_STATES.map(t => 'AppleTree_' + t), FLOWER_KEYS, ['Smokehouse']);
  const cache = new Map();
  function build(key) {
    if (cache.has(key)) return cache.get(key);
    let out;
    if (key.startsWith('StonePath')) {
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

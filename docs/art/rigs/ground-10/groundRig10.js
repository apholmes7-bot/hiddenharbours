/* Hidden Harbours: THE GROUND, PASS 10. Grass, lawn, marsh and the tidal flats redrawn, three new kinds of ground
   (woods floor, heath, tilled soil), and a year for all of them.

   Built on the pass 9 kit (../terrain/pass9), which it loads and never edits: PxLang's tile and band cut, PxKit8's
   registered palettes, TerrainLight6's G-buffer and relight. A tile from here is the same thing a pass 9 tile is: a
   256 texel grid, 32 to the metre, carrying a palette, a band, a height and a mark per texel. Structure only. No sun,
   no shadow, no wet, no snow, no tracks, no mowing stripe is in it; the game does all of those live.

   What is different from pass 9, in one line each:
     CLUMPS     Grass is drawn as clumps: a low dome of ONE flat tone whose top edge is blades, laid like shingles so
                each covers the foot of the one behind. Short strokes break up the faces of the clumps.
     TONES      Clumps use neighbouring palettes. Grain moves a few pixels into the neighbouring bands before
                relighting. Flower heads fade to the colour of dry stems as the meadow dies back.
     EVEN       The field that places tones has everything broader than about a metre taken out of it, so no tile has a
                patch you could point at, and an 8 m repeat has nothing to repeat.
     VARIANTS   Grass comes three to a step. The three share one frame, so any may lie beside any other.
     THE YEAR   Every palette is a ROLE with four sets of five bands. A season is the same tile with another set.

     GroundRig10.MATS                      key -> {name, steps, variants, relief, metres, chunkOffset, note}
     GroundRig10.TILES                     every tile, in bake order: {name, key, step, variant}
     GroundRig10.build(key, step, {variant}) -> {tile, relief, roles}   roles[p] names palette p
     GroundRig10.ramp(role, season)        -> five hex colours, dark to light
     GroundRig10.SEASONS                   ['spring', 'summer', 'autumn', 'winter']                              */
(function (root) {
  'use strict';
  const P = root.PxLang, K8 = root.PxKit8, TL = root.TerrainLight6;
  if (!P || !K8 || !TL) throw new Error('groundRig10: the pass 9 kit must load first (lib/load10.js)');
  const { hash2, clamp } = P, CL = TL.CL, N = 256;
  const sm = (a, b, x) => { const t = clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
  const SEASONS = ['spring', 'summer', 'autumn', 'winter'];

  // ---- the palettes: a role, its surface class, how far its bands spread, and its colour in each season ---------
  /* [class, contrast, spring, summer, autumn, winter]. The five bands are PxLang.bands(base, contrast), the kit's own
     cut (dark bands cooled, light bands warmed). An entry that is an array of five is a ramp given outright: the kit's
     light bands pull toward its warm key, which would DARKEN a colour already paler than the key. */
  const ROLES = {
    // wild grass: worn turf, sward, rank meadow
    thinA: [CL.VEG, .6, '#717a43', '#667041', '#746e49', '#857b5d'], thinB: [CL.VEG, .6, '#7c8149', '#707946', '#7f774e', '#8d8263'], thinC: [CL.VEG, .6, '#66703f', '#5d683d', '#6a6746', '#7b7258'],
    soil: [CL.SOIL, .6, '#7b684b', '#78684b', '#75654b', '#7a6c55'],
    turfA: [CL.VEG, .62, '#5b6d33', '#485d2f', '#69663a', '#80744f'], turfB: [CL.VEG, .62, '#697737', '#546634', '#746f3f', '#8b7f5a'], turfC: [CL.VEG, .62, '#506531', '#3f5936', '#57613a', '#746a4b'],
    turfD: [CL.VEG, .62, '#7c7d43', '#5f703a', '#85794a', '#958a63'],
    rankA: [CL.VEG, .66, '#4e5e2f', '#39512f', '#6f6640', '#716644'], rankB: [CL.VEG, .66, '#5b6832', '#435933', '#7f7247', '#7f734d'], rankC: [CL.VEG, .66, '#44562d', '#334a2c', '#5d5e3a', '#61583d'],
    rankD: [CL.VEG, .66, '#6a6f39', '#4d6031', '#8b7d4e', '#8a7e57'],
    straw: [CL.LITTER, .6, '#837c49', '#556335', '#948651', '#968b64'], seed: [CL.LITTER, .6, '#73723f', '#4a5c2e', '#85784a', '#8c815b'],
    buttercup: [CL.VEG, .5, '#898144', '#d1a339', '#88743e', '#887957'],
    vetch: [CL.VEG, .5, '#757352', '#806c81', '#796241', '#7c7359'],
    flint: [CL.ROCK, .55, '#736e60'],
    // mown grass
    letA: [CL.VEG, .62, '#637636', '#54693a', '#5f693d', '#837c5c'], letB: [CL.VEG, .62, '#727f3b', '#5e7139', '#6b7140', '#8a8363'], letC: [CL.VEG, .62, '#566a35', '#4b6038', '#55613b', '#797255'],
    keptA: [CL.VEG, .62, '#698338', '#58733a', '#5d723c', '#868061'], keptB: [CL.VEG, .62, '#75893c', '#617b3c', '#687a41', '#8b8567'], keptC: [CL.VEG, .62, '#5f7937', '#516b39', '#556a3a', '#807a5c'],
    cutA: [CL.VEG, .62, '#6d873f', '#5c793e', '#667b40', '#8c8562'], cutB: [CL.VEG, .62, '#748c41', '#648042', '#6d8243', '#8f8865'], cutC: [CL.VEG, .62, '#66803e', '#57733c', '#5f743e', '#88815f'],
    clover: [CL.VEG, .62, '#577538', '#4c6a3a', '#50663b', '#7e785b'], moss: [CL.VEG, .62, '#697637', '#5a6d35', '#5b693a', '#777355'],
    head: [CL.VEG, 0, ['#5d7a40', '#6b8544', '#75893c', '#838f45', '#92984f'], ['#546a3f', '#66804a', '#7d9459', '#8da267', '#9bad74'], ['#5c6a47', '#6e7b51', '#848c5e', '#969c6b', '#a5a978'], ['#6b6750', '#7b765c', '#8b8567', '#989170', '#a39b79']],
    // under the trees
    woodA: [CL.VEG, .62, '#5c6236', '#505a35', '#63593a', '#6c6249'], woodB: [CL.VEG, .62, '#676a3b', '#596339', '#6f613d', '#766a4e'], woodC: [CL.VEG, .62, '#50552f', '#464f31', '#574f35', '#605743'],
    duffA: [CL.LITTER, .62, '#5f4d39', '#5b4a37', '#614c36', '#64543f'], duffB: [CL.LITTER, .62, '#6d5840', '#68543d', '#70563a', '#705e47'], duffC: [CL.LITTER, .62, '#51422f', '#4e4030', '#523f2e', '#574a38'],
    deepA: [CL.LITTER, .62, '#4b3d2e', '#483b2d', '#4d3c2c', '#534638'], deepB: [CL.LITTER, .62, '#584735', '#544432', '#5b4632', '#5f5040'], deepC: [CL.LITTER, .62, '#3e3327', '#3c3227', '#3f3226', '#463c31'],
    needle: [CL.LITTER, .6, '#7f6446', '#7b6042', '#83623e', '#7e694f'],
    leaf: [CL.LITTER, .6, '#7b6546', '#745f41', '#95743c', '#7e6b4d'], leafB: [CL.LITTER, .6, '#6e5a40', '#6a553b', '#80613a', '#736149'],
    pad: [CL.VEG, .66, '#4a502d', '#444c2c', '#474e2c', '#4d5036'], padB: [CL.VEG, .66, '#555d31', '#4d572f', '#50582f', '#555939'],
    twig: [CL.LITTER, .7, '#6e5f4d', '#6b5d4b', '#6a5b4a', '#706354'], cone: [CL.LITTER, .7, '#6a4d35', '#674a33', '#684a32', '#695039'],
    // the barrens
    grit: [CL.SOIL, .62, '#7f7461', '#7c715e', '#7b6f5c', '#7c7262'], gritB: [CL.ROCK, .7, '#8d8576', '#8a8273', '#898071', '#8a8377'],
    lichen: [CL.ROCK, .5, '#87856c', '#838268', '#858268', '#898571'], thrift: [CL.VEG, .62, '#6e6a44', '#666343', '#6c5a43', '#726550'],
    matA: [CL.VEG, .62, '#666437', '#5a5a34', '#67503a', '#6d6047'], matB: [CL.VEG, .62, '#73703d', '#66633a', '#74593f', '#786a4f'], matC: [CL.VEG, .62, '#5b5a32', '#525231', '#5c4935', '#625741'], turfy: [CL.VEG, .62, '#77734a', '#6e6b45', '#7a644a', '#7b7056'],
    wine: [CL.VEG, .66, '#6d5a3a', '#5f5535', '#6d3f38', '#685044'], wineB: [CL.VEG, .66, '#7b6440', '#6b5c39', '#7b4a3e', '#735a4a'],
    peat: [CL.MUD, .62, '#493c2d', '#46392c', '#48392c', '#4e4338'], peatB: [CL.MUD, .62, '#524435', '#4f4133', '#524134', '#574b3f'],
    wetA: [CL.VEG, .66, '#575a30', '#4e5430', '#5e5531', '#5b543d'], wetB: [CL.VEG, .66, '#636533', '#596034', '#6c5c35', '#655e44'], wetC: [CL.VEG, .66, '#4d502d', '#474b2d', '#53482e', '#524b38'],
    // the plots
    dryA: [CL.SOIL, .66, '#94694b', '#956a4b', '#916749', '#8a6a52'], dryB: [CL.SOIL, .66, '#a27659', '#a37758', '#9e7355', '#977760'],
    rakeA: [CL.SOIL, .66, '#814c37', '#844f39', '#804b36', '#7c5241'], rakeB: [CL.SOIL, .66, '#8b543d', '#8e573f', '#89523c', '#855948'], rakeC: [CL.SOIL, .66, '#784634', '#7b4935', '#774533', '#734c3c'],
    turnA: [CL.SOIL, .7, '#643a2c', '#653b2d', '#62382b', '#614135'], turnB: [CL.SOIL, .7, '#744634', '#754735', '#724433', '#6f4c3e'], turnC: [CL.SOIL, .7, '#522f25', '#532f26', '#502d24', '#50352c'],
    stubble: [CL.LITTER, .6, '#a98f60', '#a68c5a', '#a98d58', '#a6926d'],
    // the salt marsh
    creek: [CL.MUD, .66, '#5a4b3c', '#59493a', '#584839', '#5a4d41'], creekB: [CL.MUD, .66, '#66564a', '#645446', '#635344', '#665a4e'],
    cordA: [CL.VEG, .66, '#5f6a36', '#4e5d33', '#8a7338', '#7e7050'], cordB: [CL.VEG, .66, '#727640', '#5a6936', '#a08542', '#8b7c59'], cordC: [CL.VEG, .66, '#515c32', '#445331', '#716234', '#6d6248'],
    cordD: [CL.VEG, .66, '#8d8353', '#687540', '#b1954c', '#9a8b66'],
    thatch: [CL.LITTER, .62, '#8c8058', '#7c774d', '#a08c58', '#948763'], thatchB: [CL.LITTER, .62, '#7b7049', '#6d6d42', '#8e7a4c', '#837758'], wrack: [CL.WEED, .8, '#4f4831', '#4c4630', '#4c432e', '#4f4938'],
    // the flats: no season of their own
    flatA: [CL.SAND, .66, '#8a6448'], flatB: [CL.SAND, .66, '#946d50'], flatC: [CL.SAND, .66, '#7c583f'],
    foreA: [CL.SAND, .62, '#ab7f60'], foreB: [CL.SAND, .62, '#b68b6c'], foreC: [CL.SAND, .62, '#9f7558'],
    lag: [CL.ROCK, .8, '#7f6d60'],
  };
  function ramp(role, season) {
    const R = ROLES[role], k = SEASONS.indexOf(season); if (!R || k < 0) throw new Error(`groundRig10: no ${role} in ${season}`);
    const v = R[2 + k] || R[2]; return Array.isArray(v) ? v.slice() : P.bands(v, R[1]);
  }

  /* Every colour of every season is registered with its surface class, as PxKit8 does with its own, so the light knows turf
     from grit whichever set a tile wears. A colour pass 9 already owns under another class is refused: it would change pass 9. */
  for (const role of Object.keys(ROLES)) for (const s of SEASONS) {
    const mid = ramp(role, s)[2].toLowerCase(), cls = ROLES[role][0], was = TL.CLASS_OF.get(mid);
    if (was != null && was !== cls) throw new Error(`groundRig10: ${role} in ${s}, ${mid}, is already registered as class ${was}`);
    TL.CLASS_OF.set(mid, cls);
  }

  // ---- the painter ---------------------------------------------------------------------------------------------
  /* Variants of a tile must lie beside each other with no seam, so they are the same tile near their edges and differ
     inside. A lattice cell far enough in that nothing drawn from it can reach the outer EDGE texels takes the
     variant's own seed; every other cell takes the seed all variants share. Fields blend over the same way. */
  const EDGE = 6, VSEED = 7919;
  function painter(t, step, variant, seed) {
    const key = new Float32Array(N * N).fill(-1e9), pals = {}, fields = {}, roles = [];
    const near = (x, y) => Math.min(x, N - 1 - x, y, N - 1 - y);
    const c = { seed,
      t, step, variant, seed, near, roles,
      pal(role) {
        if (pals[role] != null) return pals[role];
        const R = ROLES[role], b = ramp(role, 'summer'); if (t.pals.length >= 16) throw new Error('groundRig10: a tile holds 16 palettes');
        pals[role] = K8.ramp(t, b, R[0]); roles[pals[role]] = role; return pals[role];
      },
      /* A wrapping field with no grid to see (one noise square to the tile, one on its diagonal) and nothing broader
         than about a metre left in it: its own local mean is taken out. Mean 0, spread 1. */
      field(cells, salt) {
        const id = cells + ':' + salt; if (fields[id]) return fields[id];
        const q = Math.max(1, Math.round(cells * .71)), A = new Float32Array(N * N), T = new Float32Array(N * N), B = new Float32Array(N * N), R = 14, k = 1 / (2 * R + 1);
        const at = (u, v, sd) => P.vnP(u, v, cells, cells, sd) + P.vnP(u + v + 1, u - v + 1, q, q, sd + 61);
        for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
          const u = (x + .5) / N, v = (y + .5) / N; let a = at(u, v, seed + salt);
          if (variant) { const w = sm(EDGE + 30, EDGE + 62, near(x, y)); if (w) a += (at(u, v, seed + salt + variant * VSEED) - a) * w; }
          A[y * N + x] = a;
        }
        for (let y = 0; y < N; y++) { let s = 0; for (let d = -R; d <= R; d++) s += A[y * N + ((d + N) & 255)]; for (let x = 0; x < N; x++) { T[y * N + x] = s * k; s += A[y * N + ((x + R + 1) & 255)] - A[y * N + ((x - R + N) & 255)]; } }
        for (let x = 0; x < N; x++) { let s = 0; for (let d = -R; d <= R; d++) s += T[((d + N) & 255) * N + x]; for (let y = 0; y < N; y++) { B[y * N + x] = s * k; s += T[((y + R + 1) & 255) * N + x] - T[((y - R + N) & 255) * N + x]; } }
        const sd = .27; for (let i = 0; i < N * N; i++) A[i] = (A[i] - B[i]) / sd;
        return (fields[id] = (x, y) => A[(y & 255) * N + (x & 255)]);
      },
      /* a jittered lattice. reach: the furthest any texel drawn from a site can lie from it */
      sites(pitch, jit, salt, reach, fn) {
        const n = Math.max(1, Math.round(N / pitch)), p = N / n, g = reach + EDGE, out = [];
        for (let gy = 0; gy < n; gy++) for (let gx = 0; gx < n; gx++) {
          const inner = gx * p >= g && (gx + 1) * p <= N - g && gy * p >= g && (gy + 1) * p <= N - g, sd = seed + salt * 101 + (inner ? variant * VSEED : 0);
          const h = (k) => hash2(gx, gy, sd + k * 17);
          const s = { inner, x: Math.floor((gx + .5 + (h(1) - .5) * jit) * p) & 255, y: Math.floor((gy + .5 + (h(2) - .5) * jit) * p) & 255, r: h(3), r2: h(4), r3: h(5), h, id: (sd * 31 + gy * n + gx) | 0 };
          if (!fn || fn(s)) out.push(s);
        }
        return out;
      },
      /* one texel. z decides who is on top wherever two marks meet, so nothing depends on the order of painting */
      lay(x, y, p, b, h, z) { const i = t.i(x, y); if (z <= key[i]) return; key[i] = z; t.pal[i] = p; t.band[i] = clamp(b, 0, 4); t.h[i] = h; t.mark[i] = t.mid; },
      top(x, y) { return key[t.i(x, y)]; },
    };
    return c;
  }

  // ---- the marks -------------------------------------------------------------------------------------------------
  /* A clump of grass: a low dome of one flat tone whose top edge is blades, some of the blades a tone lighter. Its z is
     the distance from its foot, so a clump whose foot lies further south covers the one behind it, across a wrap too.
     o: w b (body) L (blade) teeth (share of columns that are blades) lean p blade litP run h */
  function clump(c, s, o) {
    const w = o.w, half = w >> 1, tie = s.r3 * .4;
    for (let k = 0; k < w; k++) {
      const u = (k + .5) / w * 2 - 1, body = Math.max(1, Math.round(o.b * Math.sqrt(1 - u * u * .85))), r1 = hash2(k, s.id, 3), long = r1 < o.teeth;
      const top = body + (long ? Math.max(1, Math.round(o.L * (.5 + .5 * hash2(k, s.id, 5)) * (1 - .45 * Math.abs(u)))) : 0), drop = Math.round(o.b * .35 * Math.sqrt(1 - u * u));
      const lit = o.blade != null && long && r1 < o.teeth * o.litP && k > 0 && k < w - 1;
      for (let r = -drop; r < top; r++) {
        const over = Math.max(0, r - body + 1), dx = Math.round((o.lean || 0) * over * .5 + u * over * .35);
        c.lay(s.x - half + k + dx, s.y - r, lit && r >= top - o.run ? o.blade : o.p, 2, o.h * (r < 0 ? .6 : 1), r + tie + (o.z || 0));
      }
    }
  }
  /* a thin stroke, joined edge to edge so no texel of it stands alone: a straw, a needle, a twig */
  function stroke(c, x, y, a, L, p, band, h, z, bend) {
    let px = x, py = y, X = Math.round(x), Y = Math.round(y);
    for (let k = 0; k < L; k++) {
      c.lay(X, Y, p, band, h, z); a += bend || 0; px += Math.cos(a); py += Math.sin(a);
      const nx = Math.round(px), ny = Math.round(py); if (nx !== X && ny !== Y) c.lay(nx, Y, p, band, h, z); X = nx; Y = ny;
    }
    return [X, Y];
  }
  /* a lobed flat patch: a cushion of moss, a lichen, a bare spot. rx and ry in texels; dome lifts its middle */
  function pad(c, s, rx, ry, p, o) {
    const R = Math.ceil(Math.max(rx, ry) * 1.35), a = s.r3 * 6.283, q = s.r2 * 6.283;
    for (let y = -R; y <= R; y++) for (let x = -R; x <= R; x++) {
      const th = Math.atan2(y / ry, x / rx), d = Math.hypot(x / rx, y / ry) / (1 + .16 * Math.sin(th * 3 + a) + .12 * Math.sin(th * 5 + q)); if (d > 1) continue;
      c.lay(s.x + x, s.y + y, o.rim != null && d > .62 && (x + y) > 0 ? o.rim : o.crown != null && d < .6 && (x + y) < 0 ? o.crown : p, o.band == null ? 2 : o.band, (o.h || 0) + (o.dome || 0) * Math.sqrt(1 - d * d), (o.z || 0) + s.r * .9);
    }
  }
  /* a lump that stands up: a clod, a pebble, a cone. It is a mark, so the live light gives it a seam and a lit tip */
  function lump(c, x, y, w, h, p, o) {
    const st = P.ellipse(w, h), rx = w / 2, ry = h / 2; c.t.beginMark();
    for (const q of st.px) { const u = (q[0] + .5 - rx) / rx, v = (q[1] + .5 - ry) / ry; c.lay(x + q[0] - st.ox, y + q[1] - st.oy, p, o.band == null ? 2 : o.band, (o.base || 0) + o.h * Math.sqrt(Math.max(0, 1 - (u * u + v * v) * .9)), o.z + st.oy - q[1] + (o.tie || 0)); }
    c.t.endMark();
  }
  const LEAF = [['.oo', 'ooo', 'oo.'], ['oo.', 'ooo', '.oo'], ['.oo.', 'oooo', '.oo.'], ['ooo', 'ooo'], ['oo', 'oo', 'o.']];
  const CLOVER = [['oo.oo', 'oo.oo', '..o..', '.ooo.', '.ooo.'], ['.oo..', '.oo.o', '..ooo', 'oo.oo', 'oo...'], ['oo...', 'oo.oo', '..ooo', '.oo..', '.oo..']];
  function stamp(c, x, y, rows, p, band, h, z) { for (let v = 0; v < rows.length; v++) for (let u = 0; u < rows[v].length; u++) if (rows[v][u] === 'o') c.lay(x + u - (rows[v].length >> 1), y + v - (rows.length >> 1), p, band, h, z); }
  /* spots with nothing growing in them: far(x, y) < 1 inside one. The clumps around them make their ragged edge */
  function gaps(spots) { return (x, y) => { let d = 9; for (const q of spots) { let dx = Math.abs(q.x - x), dy = Math.abs(q.y - y); if (dx > N / 2) dx = N - dx; if (dy > N / 2) dy = N - dy; if (dx < 40 && dy < 40) { const e = Math.hypot(dx / q.rx, dy / q.ry); if (e < d) d = e; } } return d; }; }
  /* the sward: clumps on a lattice, their tone from the even field. tones = [low, middle, high], blades = one per tone */
  function sward(c, o) {
    const F = c.field(o.cells, o.salt), [lo, hi] = o.cut;
    for (const s of c.sites(o.pitch, .9, o.salt + 1, o.reach)) {
      if (o.skip && o.skip(s)) continue; const f = F(s.x, s.y) + (s.r - .5) * o.ragged, k = f > hi ? 2 : f < lo ? 0 : 1;
      clump(c, s, { w: o.w[0] + Math.floor(s.r2 * (o.w[1] - o.w[0] + 1)), b: o.b, L: o.L, teeth: o.teeth, lean: (s.r3 - .5) * o.lean, p: o.tones[k], blade: o.alt != null && s.h(9) < o.altP ? o.alt : o.blades[k], litP: o.litP, run: o.run, h: o.h, z: o.z });
    }
  }

  /* The height of a sward, rounded off: a low sun should shade a clump, not every blade of it, or flat grass breaks up into
     dots at dawn and dusk. A wrapping box blur, r texels, passed twice. */
  function round(t, r) {
    const k = 1 / (2 * r + 1);
    for (let pass = 0; pass < 2; pass++) for (const [sx, sy] of [[1, 0], [0, 1]]) {
      const a = Float32Array.from(t.h);
      for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { let s = 0; for (let d = -r; d <= r; d++) s += a[((y + d * sy) & 255) * N + ((x + d * sx) & 255)]; t.h[y * N + x] = s * k; }
    }
  }

  // ---- the materials ---------------------------------------------------------------------------------------------
  const MATS = {
    grass: { name: 'Grass', variants: 3, relief: 2, round: [2, 2, 2], chunkOffset: true, seeds: [1388, 2440, 3948],
      steps: ['thin turf: short, worn, soil showing evenly', 'sward: calm and full', 'rank meadow: deep and coarse, straw and seed heads lying in it'],
      paint(c, st) {
        const t = c.t;
        if (st === 0) {
          const A = c.pal('thinA'), B = c.pal('thinB'), C = c.pal('thinC'), S = c.pal('soil');
          t.fill(A, 2, 0);
          const bare = c.sites(21, .85, 5, 12); for (const q of bare) { q.rx = 3 + q.r * 3; q.ry = 2 + q.r2 * 1.8; pad(c, q, q.rx + 1.5, q.ry + 1.5, S, { z: -20, h: -.02 }); } const G = gaps(bare);
          sward(c, { cells: 21, salt: 10, pitch: 4.2, reach: 8, cut: [-.8, .8], ragged: 1, skip: s => G(s.x, s.y - 1) < 1, w: [5, 8], b: 2.6, L: 1.8, teeth: .5, lean: 0, tones: [C, A, B], blades: [A, B, B], litP: .4, run: 3, h: .07 });
        } else if (st === 1) {
          const A = c.pal('turfA'), B = c.pal('turfB'), C = c.pal('turfC'), D = c.pal('turfD'); t.fill(A, 2, 0);
          sward(c, { cells: 17, salt: 20, pitch: 7, reach: 11, cut: [-.7, .8], ragged: .9, w: [8, 12], b: 4, L: 3, teeth: .55, lean: 1, tones: [C, A, B], blades: [A, B, D], litP: .5, run: 4, h: .11 });
        } else {
          const A = c.pal('rankA'), B = c.pal('rankB'), C = c.pal('rankC'), D = c.pal('rankD'), S = c.pal('straw'), H = c.pal('seed'); t.fill(A, 2, 0);
          sward(c, { cells: 15, salt: 30, pitch: 8, reach: 17, cut: [-.8, .55], ragged: 1.2, w: [10, 16], b: 5, L: 7, teeth: .55, lean: 2, tones: [C, A, B], blades: [A, B, D], alt: H, altP: .14, litP: .5, run: 7, h: .16 });
          /* the long grass that has gone over lies in a few laid patches two or three metres wide, each combed its own way, with
             plain meadow between. They keep clear of the tile's edges, so each of the three tiles has its own */
          const h = (k) => hash2(k, 7, c.seed + 4001 + c.variant * VSEED), laid = [];
          for (let k = 0; k < 400 && laid.length < [3, 2, 3][c.variant]; k += 10) {
            const x = 54 + h(k) * 148, y = 46 + h(k + 5) * 164; if (laid.some(q => Math.hypot(q.x - x, (q.y - y) * 1.3) < 84)) continue;
            laid.push({ x, y, rx: 30 + h(k + 1) * 14, ry: 19 + h(k + 2) * 10, a: (h(k + 3) < .5 ? 0 : Math.PI) + (h(k + 4) - .5) * 1.1 });
          }
          for (const s of c.sites(10, .95, 40, 17)) {
            let on = null, d = 1; if (s.inner) for (const q of laid) { const e = Math.hypot((q.x - s.x) / q.rx, (q.y - s.y) / q.ry) + (s.h(5) - .5) * .4; if (e < d) { d = e; on = q; } }
            if (!on) continue;
            const a = on.a + (s.r2 - .5) * .5, bend = (Math.cos(a) > 0 ? 1 : -1) * (.015 + s.h(6) * .03), n = 4 + Math.floor(s.h(8) * 4), L0 = 9 + s.h(9) * 8, dry = s.r3 < .3 ? Math.floor(s.h(7) * n) : -1;
            for (let q = 0; q < n; q++) {
              const u = (q + .5) / n * 2 - 1, L = L0 * (1 - .4 * u * u) * (.8 + .4 * s.h(40 + q)), edge = s.h(50 + q), p = q === dry ? S : edge > .8 ? H : edge > .6 ? D : B;
              const x = s.x - Math.cos(a) * L0 / 2 + (s.h(20 + q) - .5) * 5, y = s.y - Math.sin(a) * L0 / 2 + (q - n / 2) * 1.1;
              stroke(c, x, y, a - bend * L / 2, L, p, 2, .24, 60 + s.r * .5 + q * .01, bend);
            }
          }
        }
      } },
    lawn: { name: 'Lawn', variants: 1, relief: 2, round: [2, 2, 3], chunkOffset: true, seeds: [2085, 3020, 4085],
      steps: ['neglected: uneven, moss coming in, tufts let go', 'kept: short and even, a little clover', 'crisp: dense, fine and even'],
      paint(c, st) {
        const t = c.t;
        if (st === 0) {
          const A = c.pal('letA'), B = c.pal('letB'), C = c.pal('letC'), M = c.pal('moss'); t.fill(A, 2, 0);
          sward(c, { cells: 19, salt: 10, pitch: 5, reach: 10, cut: [-.7, .8], ragged: 1, w: [6, 9], b: 3, L: 2.2, teeth: .5, lean: .6, tones: [C, A, B], blades: [A, B, B], litP: .45, run: 3, h: .09 });
          for (const s of c.sites(23, .85, 20, 10, s => s.r < .85)) pad(c, s, 3 + s.r2 * 4, 2 + s.r2 * 2, M, { z: 1.6, h: .16 });
        } else if (st === 1) {
          const A = c.pal('keptA'), B = c.pal('keptB'), C = c.pal('keptC'), V = c.pal('clover'), H = c.pal('head'); t.fill(A, 2, 0);
          sward(c, { cells: 24, salt: 30, pitch: 4.4, reach: 8, cut: [-.8, .85], ragged: 1, w: [5, 7], b: 2.4, L: 1.6, teeth: .5, lean: 0, tones: [C, A, B], blades: [A, B, B], litP: .5, run: 2, h: .08 });
          for (const s of c.sites(27, .85, 40, 14, s => s.r < .9)) {
            const n = 3 + Math.floor(s.r2 * 3);
            for (let q = 0; q < n; q++) { const x = s.x + Math.round((s.h(20 + q) - .5) * 15), y = s.y + Math.round((s.h(30 + q) - .5) * 10); stamp(c, x, y, CLOVER[Math.floor(s.h(40 + q) * 3)], V, 2, .2, 20 + q * .1); if (q < 1 && s.h(50 + q) < .5) stamp(c, x + 1, y - 2, ['oo', 'oo'], H, 2, .26, 30); }
          }
        } else {
          const A = c.pal('cutA'), B = c.pal('cutB'), C = c.pal('cutC'); t.fill(A, 2, 0);
          sward(c, { cells: 30, salt: 50, pitch: 3.8, reach: 7, cut: [-.8, .8], ragged: 1, w: [4, 6], b: 2, L: 1.4, teeth: .5, lean: 0, tones: [C, A, B], blades: [A, B, B], litP: .4, run: 2, h: .15 });
        }
      } },
    woodsfloor: { name: 'Woodsfloor', variants: 1, relief: 2, chunkOffset: true, seeds: [3173, 4277, 5134],
      steps: ['a few needles in thin grass', 'needle and leaf litter', 'deep litter: moss, twigs and cones'],
      paint(c, st) {
        const t = c.t;
        /* needles lie every way, two or three together */
        const needles = (pitch, salt, p, L, z, keep) => { for (const s of c.sites(pitch, .95, salt, 12, s => s.r < keep)) { const a = s.r2 * 6.283, n = 1 + Math.floor(s.r3 * 2.6); for (let q = 0; q < n; q++) stroke(c, s.x + (s.h(20 + q) - .5) * 5, s.y + (s.h(30 + q) - .5) * 5, a + (s.h(10 + q) - .5) * 1.1, L + s.h(40 + q) * L * .6, p, 2, .14 + .04 * q, z + s.h(50 + q)); } };
        /* leaves come down in drifts: two to six of them together, never one to a cell */
        const leaves = (pitch, salt, keep, z) => { const X = c.pal('leaf'), Y = c.pal('leafB'); for (const s of c.sites(pitch, .95, salt, 16, s => s.r < keep)) { const n = 2 + Math.floor(s.r3 * s.r3 * 5); for (let q = 0; q < n; q++) stamp(c, s.x + Math.round((s.h(20 + q) - .5) * 15), s.y + Math.round((s.h(30 + q) - .5) * 11), LEAF[Math.floor(s.h(40 + q) * LEAF.length)], s.h(50 + q) < .4 ? X : Y, 2, .26, z + s.h(60 + q)); } };
        if (st === 0) {
          const A = c.pal('woodA'), B = c.pal('woodB'), C = c.pal('woodC'), D = c.pal('duffA'), E = c.pal('duffB'), Q = c.pal('needle'); t.fill(D, 2, 0);
          needles(5, 3, E, 4, -40, .8);
          const bare = c.sites(19, .85, 5, 12); for (const q of bare) { q.rx = 4 + q.r * 4; q.ry = 2.6 + q.r2 * 2.4; } const G = gaps(bare);
          sward(c, { cells: 19, salt: 10, pitch: 5, reach: 13, cut: [-.7, .75], ragged: 1, skip: s => G(s.x, s.y - 1) < 1, w: [6, 9], b: 2.8, L: 2.4, teeth: .5, lean: .8, tones: [C, A, B], blades: [A, B, B], litP: .45, run: 3, h: .18 });
          needles(14, 30, Q, 4, 40, .75); leaves(40, 31, .8, 42);
        } else if (st === 1) {
          const A = c.pal('duffA'), B = c.pal('duffB'), C = c.pal('duffC'), Q = c.pal('needle'); t.fill(A, 2, 0);
          needles(4.4, 10, C, 5, 1, .9); needles(4.8, 11, B, 5, 1.4, .85); needles(4.6, 12, A, 5, 1.8, .8); needles(13, 13, Q, 5, 4, .7);
          leaves(20, 14, .85, 6);
        } else {
          const A = c.pal('deepA'), B = c.pal('deepB'), C = c.pal('deepC'), Q = c.pal('duffB'), M = c.pal('pad'), O = c.pal('padB'), W = c.pal('twig'), K = c.pal('cone'); t.fill(A, 2, 0);
          needles(4.6, 10, C, 5, 1, .9); needles(5, 11, B, 5, 1.4, .8); needles(4.8, 12, A, 5, 1.8, .7); needles(16, 13, Q, 5, 3, .7);
          const F = c.field(15, 20);
          for (const s of c.sites(6.4, .9, 21, 12)) { const f = F(s.x, s.y) + (s.r - .5) * 1.1; if (f < .5) continue; pad(c, s, 2.8 + s.r2 * 2.8, 2.1 + s.r2 * 1.7, M, { z: 2.2, h: .16, dome: .3, crown: f > .8 ? O : M }); }
          leaves(28, 14, .8, 6);
          for (const s of c.sites(32, .9, 30, 18, s => s.r < .85)) { const a = s.r2 * 6.283, L = 9 + s.r3 * 8; stroke(c, s.x, s.y, a, L, W, 2, .5, 20); if (s.h(6) < .7) stroke(c, s.x + Math.cos(a) * L * .5, s.y + Math.sin(a) * L * .5, a + (s.h(7) < .5 ? .8 : -.8), 4, W, 2, .5, 19); }
          for (const s of c.sites(26, .9, 31, 6, s => s.r < .6)) lump(c, s.x, s.y, s.r2 < .5 ? 5 : 3, s.r2 < .5 ? 3 : 5, K, { h: .7, z: 26 });
        }
      } },
    heath: { name: 'Heath', variants: 1, relief: 2, round: [0, 2, 0], chunkOffset: true, seeds: [4118, 5079, 6339],
      steps: ['thin lichen and grit', 'a low brown-green mat', 'dark peat with wet moss'],
      paint(c, st) {
        const t = c.t;
        if (st === 0) {
          const A = c.pal('grit'), B = c.pal('gritB'), L = c.pal('lichen'), M = c.pal('thrift'), D = c.pal('turfy'), W = c.pal('wine'); t.fill(A, 2, 0);
          for (const s of c.sites(26, .9, 3, 6, s => s.r < .6)) pad(c, s, 2 + s.r2 * 1.2, 1.4 + s.r3 * .8, B, { h: .2, dome: .3, z: 3 });
          for (const s of c.sites(10, .9, 4, 14, s => s.r < .8)) pad(c, s, 3.4 + s.r2 * 5, 2.4 + s.r2 * 3, L, { z: 2, h: .1 });
          const F = c.field(23, 9), R = c.field(11, 8);
          for (const s of c.sites(5, .9, 10, 10)) { const f = F(s.x, s.y) + (s.r - .5) * .5; if (f < .72) continue; clump(c, s, { w: 5 + Math.floor(s.r2 * 4), b: 2.6, L: 1.3, teeth: .4, p: R(s.x, s.y) + (s.h(6) - .5) * .8 > .8 ? W : M, blade: D, litP: .4, run: 2, h: .24, z: 10 }); }
        } else if (st === 1) {
          const A = c.pal('matA'), B = c.pal('matB'), C = c.pal('matC'), W = c.pal('wine'), X = c.pal('wineB'); t.fill(A, 2, 0);
          const F = c.field(17, 10), R = c.field(12, 11);
          for (const s of c.sites(5.2, .9, 12, 11)) {
            const f = F(s.x, s.y) + (s.r - .5), k = f > .75 ? 2 : f < -.7 ? 0 : 1, red = R(s.x, s.y) + (s.h(7) - .5) * 1.5 > .7;
            clump(c, s, { w: 6 + Math.floor(s.r2 * 4), b: 3, L: 1.3, teeth: .4, p: red ? (k === 2 ? X : W) : [C, A, B][k], blade: red ? X : [A, B, B][k], litP: .4, run: 2, h: .13 });
          }
        } else {
          const A = c.pal('peat'), B = c.pal('peatB'), M = c.pal('wetA'), O = c.pal('wetB'), Q = c.pal('wetC'), W = c.pal('wine'); t.fill(A, 2, 0);
          for (const s of c.sites(10, .9, 3, 9, s => s.r < .7)) pad(c, s, 3 + s.r2 * 3, 1.8 + s.r2 * 1.4, B, { z: 1, h: .1 });
          const F = c.field(29, 10);
          for (const s of c.sites(5, .9, 11, 9)) { const f = F(s.x, s.y) + (s.r - .5) * 1.5; if (f < .45) continue; pad(c, s, 3 + s.r2 * 2.6, 2.2 + s.r2 * 1.5, s.h(6) < .07 ? W : f > 1.1 ? M : Q, { z: 4, h: .2, dome: .2, crown: f > 1.35 ? O : f > .9 ? M : null }); }
        }
      } },
    tilled: { name: 'Tilled', variants: 1, relief: 2, chunkOffset: true, seeds: [5063, 6193, 7050],
      steps: ['scattered clods and stubble', 'raked red soil', 'fresh dark turned earth'],
      paint(c, st) {
        const t = c.t;
        if (st === 0) {
          const A = c.pal('dryA'), B = c.pal('dryB'), C = c.pal('rakeB'), S = c.pal('stubble'); t.fill(A, 2, 0);
          for (const s of c.sites(13, .9, 3, 10, s => s.r < .8)) pad(c, s, 4 + s.r2 * 4, 2.4 + s.r2 * 2, B, { z: 1, h: .05 });
          for (const s of c.sites(14, .9, 10, 8, s => s.r < .7)) pad(c, s, 1.8 + s.r2 * 1.6, 1.4 + s.r3, C, { z: 4, h: .3, dome: .5 });
          for (const s of c.sites(15, .9, 20, 8, s => s.r < .85)) { const n = 2 + Math.floor(s.r2 * 2.5); for (let q = 0; q < n; q++) { const x = s.x + q * 2 + Math.round((s.h(20 + q) - .5) * 1), y = s.y + Math.round((s.h(30 + q) - .5) * 4), L = 3 + Math.floor(s.h(40 + q) * 2); for (let r = 0; r < L; r++) c.lay(x, y - r, S, 2, .3, 30); } }
        } else if (st === 1) {
          const A = c.pal('rakeA'), B = c.pal('rakeB'), C = c.pal('rakeC'); t.fill(A, 2, 0);
          const F = c.field(27, 9); for (const s of c.sites(4.6, .95, 5, 8)) { const f = F(s.x, s.y) + (s.r - .5) * 1.2; if (Math.abs(f) < .75) continue; pad(c, s, 2.6 + s.r2 * 2, 1.7 + s.r2, f > 0 ? B : C, { z: 1, h: f > 0 ? .1 : -.06 }); }
          for (const s of c.sites(9, .95, 10, 7, s => s.r < .6)) pad(c, s, 1.6 + s.r2 * 1.4, 1.2 + s.r3 * .8, s.h(6) < .5 ? B : A, { z: 6, h: .15, dome: .3 });
        } else {
          const A = c.pal('turnA'), B = c.pal('turnB'), C = c.pal('turnC'); t.fill(A, 2, 0);
          /* slabs the spade has turned, broken-edged, with dark hollows left between them; not lumps, or it reads as cobbles */
          const F = c.field(25, 9);
          for (const s of c.sites(6.4, .95, 10, 12)) { const f = F(s.x, s.y) + (s.r - .5) * 1.6; if (f < -.35) pad(c, s, 2.6 + s.r2 * 3.2, 1.6 + s.r3 * 1.5, C, { z: 1, h: -.24 }); else if (f > .5) pad(c, s, 2.8 + s.r2 * 3.4, 1.9 + s.r3 * 1.5, B, { z: 2, h: .26, dome: .35 }); }
          for (const s of c.sites(15, .95, 12, 9, s => s.r < .7)) pad(c, s, 2.4 + s.r2 * 1.8, 1.8 + s.r3, B, { z: 6, h: .4, dome: .6 });
        }
      } },
    marsh: { name: 'Marsh', variants: 1, relief: 2, round: [0, 1, 1], chunkOffset: true, seeds: [6281, 7255, 8268],
      steps: ['pioneer clumps on open creek mud', 'cordgrass in clumps, gaps between', 'high marsh: closed sod, thatch and wrack in it'],
      paint(c, st) {
        const t = c.t, A = c.pal('cordA'), B = c.pal('cordB'), C = c.pal('cordC'), D = c.pal('cordD'), M = c.pal('creek'), O = c.pal('creekB'); t.fill(M, 2, -.3);
        for (const s of c.sites(12, .9, 3, 12, s => s.r < .7)) pad(c, s, 4 + s.r2 * 4, 2.2 + s.r2 * 1.6, O, { z: -30, h: -.24 });
        const T = c.field(16, 11), blades = (s, f, w, L) => { const k = f > .75 ? 2 : f < -.7 ? 0 : 1; clump(c, s, { w, b: 3.4, L, teeth: .55, lean: (s.r3 - .5) * 1.6, p: [C, A, B][k], blade: [A, B, D][k], litP: .55, run: 5, h: .3 }); };
        if (st === 0) {
          /* the first plants: little stools of three to six clumps, one to every square metre or so */
          for (const s of c.sites(26, .8, 12, 26, s => s.r < .92)) { const n = 2 + Math.floor(s.r2 * 5); for (let q = 0; q < n; q++) blades({ x: s.x + Math.round((s.h(20 + q) - .5) * 15), y: s.y + Math.round((s.h(30 + q) - .5) * 9), r3: s.h(40 + q), id: s.id * 7 + q }, (s.h(50 + q) - .5) * 2.4, 5 + Math.floor(s.h(60 + q) * 4), 4.6); }
        } else {
          /* a closed stand with the creek mud showing through it in gaps of every size but large */
          const bare = c.sites(st === 1 ? 23 : 40, .9, 5, 16, s => s.r3 < (st === 1 ? .9 : .7)); for (const q of bare) { q.rx = 3.5 + q.r * q.r * 7; q.ry = 2.4 + q.r * q.r * 3.4; } const G = gaps(bare);
          for (const s of c.sites(st === 1 ? 6 : 6.6, .9, 12 + st, 20)) if (G(s.x, s.y - 2) >= 1) blades(s, T(s.x, s.y) + (s.r2 - .5), 7 + Math.floor(s.r2 * 5), st === 1 ? 5 : 4.4);
        }
        if (st === 2) {
          const S = c.pal('thatch'), Q = c.pal('thatchB'), W = c.pal('wrack');
          for (const s of c.sites(17, .95, 20, 20, s => s.r < .85)) { const a = s.r2 * 6.283, n = 3 + Math.floor(s.r3 * 3); for (let q = 0; q < n; q++) stroke(c, s.x + (s.h(20 + q) - .5) * 5, s.y + q * 1.6 - n + (s.h(30 + q) - .5), a + (s.h(10 + q) - .5) * .5, 6 + s.h(40 + q) * 6, q & 1 ? Q : S, 2, .5, 40 + q * .1); }
          for (const s of c.sites(34, .85, 21, 9, s => s.r < .7)) pad(c, s, 3.4 + s.r2 * 2, 2, W, { z: 50, h: .55 });
        }
      } },
    ripple: { name: 'Ripple', variants: 1, relief: 2, round: [1, 1, 1], chunkOffset: false, seeds: [10814, 11185, 12111],
      steps: ['nearly planed off, a few low backs left', 'short crescents, calm sand between', 'crescents crowded, gravel in the hollows'],
      paint(c, st) { flats(c, st, { A: 'flatA', B: 'flatB', C: 'flatC', wander: 1.5, lie: .22, cells: 9, pitch: [[30, 15], [26, 9.2], [25, 7.6]], cut: [-.1, -.15, -.7], len: [15, 25, 29], lag: [0, 0, .16] }); } },
    foreshore: { name: 'Foreshore', variants: 1, relief: 2, round: [1, 1, 1], chunkOffset: false, seeds: [12092, 12611, 13685],
      steps: ['planed, firm and quiet', 'low broken crescents, wide calm sand', 'long low crescents, gravel in the hollows'],
      paint(c, st) { flats(c, st, { A: 'foreA', B: 'foreB', C: 'foreC', wander: 1.3, lie: -.2, cells: 9, pitch: [[40, 19], [40, 13], [38, 11]], cut: [-.1, .0, -.5], len: [20, 37, 43], lag: [0, 0, .12] }); } },
  };
  /* The tidal flats. A ripple is one short crest: a low pale back with its hollow close under it, both tapering to nothing. It
     follows the way the water last ran there, which wanders, so neighbours lie nearly alongside one another and no line goes on
     across the beach. Where the water ran smooth there are none, and the sand is calm. */
  function flats(c, st, o) {
    const t = c.t, A = c.pal(o.A), B = c.pal(o.B), C = st ? c.pal(o.C) : null, G = o.lag[st] ? c.pal('lag') : null; t.fill(A, 2, 0);
    const run = (x, y) => ((P.vnP(x / N, y / N, 3, 3, c.seed + 7) - .5) * 1.5 + (P.vnP(x / N, y / N, 7, 7, c.seed + 8) - .5) * .9) * o.wander + o.lie, calm = c.field(o.cells, 9), wrap = (v) => ((v % N) + N) % N;
    const [px, py] = o.pitch[st], nx = Math.round(N / px), ny = Math.round(N / py);
    for (let gy = 0; gy < ny; gy++) for (let gx = 0; gx < nx; gx++) {
      const h = (k) => hash2(gx, gy, c.seed + 300 + k * 13), x0 = (gx + (gy & 1 ? .5 : 0) + .5 + (h(1) - .5) * .9) * N / nx, y0 = (gy + .5 + (h(2) - .5) * .7) * N / ny;
      if (calm(Math.floor(wrap(x0)), Math.floor(wrap(y0))) + (h(3) - .5) * .5 < o.cut[st]) continue;
      const L = o.len[st] * (.55 + .8 * h(4)), bow = (h(5) - .5) * .03, back = L > 20 ? 3 : 2, up = .24 + .12 * h(6);
      for (const way of [-1, 1]) { let x = x0, y = y0; for (let u = 0; u < L / 2; u += .5) {
        const e = 1 - u / (L / 2), a = run(wrap(x), wrap(y)) + way * bow * u, wide = e > .45 ? back : e > .18 ? 2 : 1, dip = C == null || e < .25 ? 0 : 1; x += Math.cos(a) * way * .5; y += Math.sin(a) * way * .5;
        for (let q = 0; q < wide + dip; q++) { const X = Math.floor(x), Y = Math.floor(y) - wide + q + 1; if (q < wide) c.lay(X, Y, B, 2, up * (.5 + .5 * q / wide), 2 + h(7) * .5); else c.lay(X, Y, C, 2, -up * .7, 1 + h(7) * .5); }
      } }
      /* what the tide left: a little fine gravel lying in the hollow */
      if (G != null && h(8) < o.lag[st]) for (let k = 0; k < 2 + (h(9) * 3 | 0); k++) pad(c, { x: Math.floor(x0 + (h(20 + k) - .5) * L * .6), y: Math.floor(y0 + 2 + h(30 + k) * 2), r: h(40 + k), r2: h(50 + k), r3: h(60 + k) }, 1.7 + h(70 + k), 1.3, G, { h: .2, dome: .2, z: 5 });
    }
  }

  // Broken strokes across the clump faces. Hash each possible start independently so the
  // grain can bunch and open out. Match the shared variant frame, including wrapped strokes.
  // Keep the existing relief: a root darkens its own texels without casting a second shadow.
  function grain(c, key) {
    const t = c.t, meadow = key === 'grass', lawn = key === 'lawn';
    const density = lawn ? .105 : meadow ? .098 : .12;
    const flowers = meadow && c.step > 0 ? [c.pal('buttercup'), c.pal('vetch')] : null;
    const stone = lawn ? null : c.pal('flint');
    // Group the full-strength strokes into broader patches, leaving gaps between them.
    const gust = meadow ? c.field(10, 825) : c.field(19, 820);
    for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
      const seed = c.seed + 8042 + (c.near(x, y) > EDGE + 3 ? c.variant * VSEED : 0);
      const g = gust(x, y);
      const weight = meadow ? clamp(1 + 1.85 * g, .08, 3.4) : 1 + .24 * g;
      if (hash2(x, y, seed) > density * weight) continue;
      const i = t.i(x, y), p = t.pal[i], cls = ROLES[c.roles[p]][0];
      if (cls !== CL.VEG && cls !== CL.SOIL) continue;
      const h = k => hash2(x, y, seed + 73 * k);
      const dark = h(1) < .44, band = dark ? 1 : 3;
      const blade = meadow && cls === CL.VEG && h(2) < .32;
      const up = blade || h(3) < (meadow ? .45 : .22);
      const end = t.i(x + (up ? 0 : 1), y - (up ? 1 : 0));
      if (ROLES[c.roles[t.pal[end]]][0] !== cls) continue;
      t.pal[end] = p;
      t.band[i] = t.band[end] = band;
      if (!lawn && h(4) < .42) {
        const tip = t.i(x + (up ? (h(5) < .5 ? -1 : 1) : 2), y - (up ? 2 : 0));
        t.band[tip] = blade ? 3 : band;
      }
      if (stone != null && !up && h(6) > .994) {
        t.pal[i] = t.pal[end] = stone;
        t.band[i] = t.band[end] = 2;
        t.band[t.i(x, y + 1)] = 1;
      }
    }
    // Join singletons left where two strokes crossed to a neighbour of the
    // same material. Keep a few broken tips so the blades don't read as stripes.
    if (lawn && c.step === 1) scatterFlowers(c, [c.pal('buttercup'), c.pal('vetch')], .0008);
    if (!meadow) return;
    const pal = t.pal.slice(), band = t.band.slice();
    for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
      const i = t.i(x, y), near = [t.i(x, y - 1), t.i(x, y + 1), t.i(x + 1, y), t.i(x - 1, y)];
      if (near.some(j => pal[i] === pal[j] && band[i] === band[j])) continue;
      const n = hash2(x, y, c.seed + 301);
      if (n < .5) continue;
      const j = near[Math.floor((n - .5) * 8)];
      if (ROLES[c.roles[pal[i]]][0] !== ROLES[c.roles[pal[j]]][0]) continue;
      t.pal[i] = pal[j];
      t.band[i] = band[j];
    }
    if (flowers) scatterFlowers(c, flowers, .0018);
  }

  // Scatter after the strokes so a crossing blade cannot split a flower.
  // The two pixels share a colour in every season and dry to straw together.
  function scatterFlowers(c, flowers, chance) {
    const t = c.t;
    for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
      const seed = c.seed + 8603 + (c.near(x, y) > EDGE + 3 ? c.variant * VSEED : 0);
      if (hash2(x, y, seed) >= chance) continue;
      const left = t.i(x, y), right = t.i(x + 1, y);
      if (ROLES[c.roles[t.pal[left]]][0] !== CL.VEG || ROLES[c.roles[t.pal[right]]][0] !== CL.VEG) continue;
      t.pal[left] = t.pal[right] = flowers[hash2(x, y, seed + 73) < .8 ? 0 : 1];
      t.band[left] = t.band[right] = 2;
      t.band[t.i(x, y + 1)] = 1;
    }
  }

  // ---- the tiles ---------------------------------------------------------------------------------------------------
  const STEPS = ['_Lo', '', '_Hi'], TILES = [];
  for (const [key, M] of Object.entries(MATS)) { M.metres = 8; for (let step = 0; step < 3; step++) for (let v = 0; v < M.variants; v++) TILES.push({ name: M.name + (v ? '_v' + (v + 1) : '') + STEPS[step], key, step, variant: v }); }
  function build(key, step, o) {
    const M = MATS[key]; if (!M) throw new Error('groundRig10: no material ' + key);
    const t = new P.Tile(N, N), c = painter(t, step, (o && o.variant) | 0, (o && o.seed) || M.seeds[step]);
    M.paint(c, step);
    if (key === 'grass' || key === 'lawn' || key === 'tilled') grain(c, key);
    if (M.round && M.round[step]) round(t, M.round[step]); return { tile: t, relief: M.relief, roles: c.roles, key, step };
  }
  root.GroundRig10 = { N, SEASONS, STEPS, ROLES, MATS, TILES, ramp, build };
})(typeof globalThis !== 'undefined' ? globalThis : window);

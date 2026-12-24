/* Hidden Harbours — LAND PLANT RIG 6: the shrubs, ferns, wildflowers and grasses of the land, and the pieces they
   make when they grow together.  Beside plant rig 5.1 (docs/art/rigs/plants/plantIsoRig5.js), which is untouched.

   Rig 5.1 dotted the land with single sprigs: shrubs were bundles of poles with leaf beads along them, half of every
   shrub was nearly black, six heaths were one sprig, a lupin was three sticks and a grass a firework.  Rig 6 keeps
   rig 5.1's light, contract and sizes and replaces what is drawn:

     A. A SHRUB IS A BODY.  A few leaf masses of clearly different sizes laid out inside the species' own outline, leafy
        to the ground, with real gaps that show a stem.  Leaves are flat clusters laid over each mass like shingles;
        every leaf has one normal, bent toward its mass and its shrub, so the plant has one lit and one shaded side.
     B. ONE SKELETON ALL YEAR.  Stems run from a root crown to every mass, so the winter shrub is the summer shrub
        without its leaves, in fine wood.
     C. LEAVES THAT SAY WHAT IT IS.  Fronds (fern, bracken, sweet fern), long feathered leaves (sumac, elder), arching
        canes (rose, raspberry), up-swept sprays (juniper), whorled tiers (sheep laurel).
     D. FLOWERS WITH A SHAPE.  Spires, plumes, umbels, discs and irises are small drawn shapes of three or four tones,
        never a stick with a dot; berries and blossom come in clusters.
     E. GRASS THAT STANDS IN THE GROUND.  Locks of blades from a wide crown, a shaded foot, a soft uneven top.
     F. GROUP PIECES.  Thickets, mats, drifts, meadow and wet stands: "<Species>.<piece>", full-grown only.
     G. NO DOTS.  A leaf piece that ends smaller than a leaf folds into its neighbour, and no pixel is left alone in
        its own tone (the trees' pass 6 rule).

   THE LIGHT IS RIG 5.1'S: same sky and sun terms, same light through the leaf, same band steps, same grade, same snow
   and wind numbers.  What is new is tone (each species names its mid and its lit green, and a ramp's second step is a
   shade, not a hole) and where the edge marks fall (a seam is a line along a leaf, never a dot).

   PPU 32 · 3/4 from the south at 40 deg · true heights · root pivot at the foot · binary alpha · no outline · no dither.
   globalThis.LandPlantRig6 — rig 5.1's API: model · frame · relight · castShadow · view · sheet · cellOf · SPECIES ·
   byKey · STAGES · SEASONS, and GROUPS · groupByKey for the group pieces (their stage is always "mature").
   Needs nothing else loaded.  Same seed, same plant: no clock, no Math.random.                                      */
(function (root) {
  'use strict';
  const PPU = 32, LOOP = 16, VARIANTS = 4, TAU = Math.PI * 2;
  const ELEV = 40, CE = Math.cos(ELEV * Math.PI / 180), SE = Math.sin(ELEV * Math.PI / 180), D2R = Math.PI / 180;
  const COLD = '#1d3b4a', WARM = '#e8b06a';
  const SEASONS = ['spring', 'summer', 'autumn', 'winter'];
  const STAGES = { seedling: 0.42, young: 0.7, mature: 1.0 }, STAGE_KEYS = Object.keys(STAGES);
  const M = { LEAF: 0, WOOD: 1, BLADE: 2, PETAL: 3, FRUIT: 4, STEM: 5 };
  const clamp = (v, a, b) => v < a ? a : v > b ? b : v, lerp = (a, b, t) => a + (b - a) * t;
  const h2r = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];
  const r2h = (r) => '#' + r.map(v => clamp(Math.round(v), 0, 255).toString(16).padStart(2, '0')).join('');
  const mix = (a, b, t) => { const A = h2r(a), B = h2r(b); return r2h([0, 1, 2].map(i => A[i] + (B[i] - A[i]) * t)); };
  const nrm = (v) => { const L = Math.hypot(v[0], v[1], v[2]) || 1; return [v[0] / L, v[1] / L, v[2] / L]; };
  // world [east, south, up] -> view [x right, y down, z toward the camera], and back
  const toView = (w) => [w[0], -w[2] * CE + w[1] * SE, w[2] * SE + w[1] * CE];
  const toWorld = (v) => [v[0], v[1] * SE + v[2] * CE, -v[1] * CE + v[2] * SE];
  const dirOf = (az, el) => { const c = Math.cos(el * D2R); return [Math.sin(az * D2R) * c, -Math.cos(az * D2R) * c, Math.sin(el * D2R)]; };
  const UPV = toView([0, 0, 1]);
  const hsh = (n, k) => { let h = Math.imul((n | 0) ^ Math.imul((k | 0) + 1, 0x9e3779b9), 0x85ebca6b); h ^= h >>> 13; h = Math.imul(h, 0xc2b2ae35); h ^= h >>> 16; return (h >>> 0) / 4294967296; };
  const strH = (s) => { let h = 2166136261; for (let i = 0; i < s.length; i++) { h ^= s.charCodeAt(i); h = Math.imul(h, 16777619); } return h >>> 0; };
  const rng = (a) => () => { a = (a + 0x6D2B79F5) | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
  /* smooth value noise on a unit lattice, 0..1 */
  const vnoise = (x, y, s) => { const xi = Math.floor(x), yi = Math.floor(y), f = x - xi, g = y - yi, u = f * f * (3 - 2 * f), v = g * g * (3 - 2 * g), c = (a, b) => hsh(a * 7349 + b * 9151 + s * 131, 17); return lerp(lerp(c(xi, yi), c(xi + 1, yi), u), lerp(c(xi, yi + 1), c(xi + 1, yi + 1), u), v); };

  // ---- ramps: five tones, deep · shade · half · lit · tip ------------------------------------------------------
  /* A leaf ramp is named by its mid tone and, if the species has one, its lit tone.  The shade is a cooler, darker
     green that still reads as leaf; only the deep tone is dark, and it is what the light law gives the undersides. */
  const scl = (h, k) => r2h(h2r(h).map(v => v * k));
  const folRamp = (b, lit) => { const L = lit || mix(scl(b, 1.16), '#e6d27a', 0.16); return [mix(scl(b, 0.40), '#17323a', 0.34), mix(scl(b, 0.68), '#24525a', 0.16), b, L, mix(scl(L, 1.10), '#ece29a', 0.16)]; };
  const leafRamp = (b, lit) => { const L = lit || mix(scl(b, 1.16), '#e6d27a', 0.16); return [mix(scl(b, 0.40), '#17323a', 0.34), mix(scl(b, 0.62), '#1f4850', 0.18), scl(b, 0.98), L, mix(scl(L, 1.10), '#ece29a', 0.14)]; };   // shrubs: a deeper shade, to stand beside the trees
  const barkRamp = (b) => [mix(scl(b, 0.38), COLD, 0.26), mix(scl(b, 0.62), COLD, 0.14), scl(b, 0.86), mix(b, WARM, 0.14), mix(scl(b, 1.14), WARM, 0.26)];
  const petalRamp = (b) => [mix(scl(b, 0.52), '#2d4470', 0.22), mix(scl(b, 0.70), '#3a4c80', 0.14), scl(b, 0.87), scl(b, 0.99), mix(b, '#fff6e8', 0.24)];
  const fruitRamp = (b) => [mix(scl(b, 0.42), COLD, 0.18), mix(scl(b, 0.62), COLD, 0.08), scl(b, 0.86), scl(b, 1.0), mix(b, '#ffe8d0', 0.20)];
  const SNOW = ['#5c7180', '#7d93a0', '#a8bcc4', '#cfdde1', '#eef4f4'];
  const DEAD = '#a08a5c', STRAW = '#c4ab6c', SPRING = '#a9c850';

  // ---- drawn shapes --------------------------------------------------------------------------------------------------
  /* rows of characters: '.' nothing · 'o' the ramp's own tone · '+' a tone up · '-' a tone down · 'y' the second ramp */
  const ST = (rows) => { const h = rows.length, w = Math.max(...rows.map(r => r.length)), px = []; for (let y = 0; y < h; y++) for (let x = 0; x < rows[y].length; x++) { const c = rows[y][x]; if (c !== '.' && c !== ' ') px.push([x - (w >> 1), y - (h >> 1), c === '+' ? 1 : c === '-' ? -1 : 0, c === 'y' ? 1 : 0]); } return { w, h, px, r: Math.max(w, h) / 2 }; };
  const flip = (r) => r.map(q => q.split('').reverse().join(''));
  const SET = (list) => { const out = []; for (const r of list) { out.push(ST(r)); out.push(ST(flip(r))); } return out; };
  /* the leaves: flat clusters, none smaller than 2 x 2.  sx, sy = how far apart they are laid, px */
  const GRAIN = {
    tiny: { S: SET([['oo', 'oo'], ['ooo', '.oo'], ['oo.', 'ooo']]), sx: 2.3, sy: 1.8 },
    small: { S: SET([['ooo', 'ooo'], ['.oo', 'ooo'], ['oo.', 'ooo', '.oo']]), sx: 2.8, sy: 2.0 },
    round: { S: SET([['.oo.', 'oooo', '.oo.'], ['ooo', 'ooo', '.oo'], ['.ooo', 'oooo', 'oo..']]), sx: 3.4, sy: 2.5 },
    oval: { S: SET([['.ooo', 'oooo'], ['oooo', '.ooo'], ['..oo', 'oooo', 'oo..'], ['.oo', 'ooo', 'oo.']]), sx: 3.5, sy: 2.2 },
    broad: { S: SET([['.ooo.', 'ooooo', '.ooo.'], ['oooo', 'oooo', '.oo.'], ['..oo', 'oooo', 'oooo', 'oo..']]), sx: 4.2, sy: 3.0 },
    lance: { S: SET([['...oo', '.ooo.', 'oo...'], ['..oo', 'oooo', 'o...'], ['.oo', 'oo.', 'oo.'], ['..o', '.oo', 'oo.', 'o..']]), sx: 3.4, sy: 2.6 },
    wand: { S: SET([['.o', 'oo', 'oo'], ['.oo', '.oo', 'oo.'], ['oo', 'oo', 'o.']]), sx: 2.4, sy: 2.6 },
    spike: { S: SET([['..o', '.oo', 'oo.', 'oo.'], ['.o', 'oo', 'oo', 'o.'], ['..oo', '.oo.', 'oo..']]), sx: 2.7, sy: 2.5 },
    droop: { S: SET([['.oo.', 'oooo', 'o..o'], ['ooo.', '.ooo', '..oo'], ['.ooo', 'ooo.', 'oo..']]), sx: 3.2, sy: 2.3 },
  };
  const F = {   // flowers, fruit and heads
    rose: SET([['.oo.', 'oyyo', '.oo.'], ['+oo', 'oyyo', '.oo-']]), rosebud: SET([['+o', 'oo']]),
    bellS: SET([['oo', 'oo'], ['oo', 'o.']]), bells: SET([['oo.oo', 'oo.oo'], ['.oo', 'ooo', 'o..']]), whorl: SET([['+oo+oo', 'oooooo', '.o-.o-'], ['+oooo', 'oooo-']]),
    puff: SET([['.+oo.', 'ooooo', '.oo-.'], ['+oo.', 'oooo', '.oo-'], ['.oo', '+oo', 'oo-']]),
    umbel: SET([['..++oo..', 'ooooooo-', '.oo-oo-.'], ['.++oo.', 'oooooo', '.-oo-.']]), umbelS: SET([['.+oo.', 'ooooo', '.-o-.'], ['+oo.', 'oooo']]),
    lace: SET([['..++oo..', '+oooooo.', '.oo-ooo-'], ['.++oo..', 'ooooooo', '.o-oo-.']]), laceS: SET([['.+oo.', 'ooooo', '.-oo.'], ['+oo.', 'oooo']]),
    nest: SET([['o...o', 'oo.oo', '.ooo.', '..o..'], ['o..o', 'oooo', '.oo.']]),
    disc: SET([['.+oo.', 'ooyyo', '.ooo.'], ['.oo.', 'oyyo', '.oo.'], ['.++.', 'oyyo', 'ooo.']]), discSide: SET([['.yy.', 'oooo'], ['yy.', 'ooo']]), eye: SET([['oo', 'oo']]),
    cup: SET([['+oo', 'ooo'], ['+o', 'oo'], ['.+o', 'ooo', '.o.']]), clover: SET([['+oo', 'ooo', '.o.'], ['+o', 'oo']]),
    iris: SET([['..++..', '.+oo..', 'ooyyoo', 'oo..oo', '.o..o.'], ['..+o.', '.+oo.', 'ooyyo', 'oo.oo']]), irisbud: SET([['.+', '+o', 'oo', 'o.']]), pod: SET([['.oo', 'ooo', 'oo.']]),
    slipper: SET([['.++.', '+ooo', 'oooo', 'ooo-', '.o-.']]), sepals: ST(['o....o', 'oo..oo', '.oooo.']),
    berries: SET([['+o.', 'ooo', '.oo'], ['.+o', 'ooo', 'oo.'], ['+o', 'oo']]), berriesB: SET([['.+oo.', '+oooo', 'oooo-', '.oo-.'], ['.+o.', 'oooo', 'ooo-', '.o-.']]), hips: SET([['+o', 'oo'], ['+o.oo', 'oo.oo'], ['+oo', 'ooo']]),
    cone: SET([['..o.', '.+o.', '.+oo', '+ooo', '+ooo', 'ooo-', '.oo-'], ['.+.', '+o.', '+oo', 'ooo', 'oo-', '.o-']]),
    catkin: SET([['+o', '+o', 'oo', 'o.'], ['.+', '+o', 'oo', 'oo']]), conelets: SET([['oo', 'oo'], ['oo.', 'ooo', '.oo']]), puss: SET([['.+', '+o', 'oo'], ['+o', '+o', 'oo']]),
    spire: SET([['..o.', '.+o.', '.+o.', '+ooo', '+oo-', 'oooo', '.oo-'], ['.o', '+o', '+oo', 'ooo', 'oo-']]), spireB: SET([['..+..', '.+oo.', '.+oo.', '+oooo', '+ooo-', 'ooooo', 'ooo--', '.oo-.'], ['.+.', '.+o', '+oo.', '+ooo', 'oooo', 'oo--', '.oo.']]),
    timothy: ST(['+o', '+o', '+o', 'oo', 'oo', 'oo']), rush: SET([['.oo', 'ooo', 'oo.'], ['oo', 'oo']]), sedge: SET([['.o', 'oo', 'oo', 'o.'], ['oo', 'oo', 'oo']]), panicle: SET([['..o', '.oo', 'oo.', '.o.'], ['.o.', 'oo.', '.oo', '.o.'], ['..oo', '.oo.', '.o..']]),
    fluff: SET([['.++.', '+ooo', '.oo.'], ['++.', 'ooo']]), star: SET([['..o.o..', '.ooooo.', 'ooooooo', '.ooooo.', 'oo.o.oo'], ['.oo.oo.', 'ooooooo', '.oooooo', '..ooo..'], ['.o.oo.', 'oooooo', '.ooooo', 'oo.oo.']]), starS: SET([['.o.o.', 'ooooo', '.ooo.', 'o.o..'], ['.oo.', 'oooo', '.ooo']]),
    pad: SET([['.ooooo.', 'ooooooo', 'ooooooo', '.oo.oo.'], ['.oooo.', 'oooooo', 'ooo.oo']]), padS: SET([['.ooo.', 'ooooo', 'oo.oo'], ['oooo', 'oooo', '.oo.']]),
    pleat: ST(['...ooo...', '.ooooooo.', 'ooooooooo', '.ooooooo.', '..oooo...']), whorlL: SET([['..oo...', '.ooo+oo', 'ooo+ooo', '.oo.oo.', '..o.o..'], ['...oo..', 'oo+ooo.', 'ooo+ooo', '.oo.oo.'], ['.oo.oo.', 'ooo+oo.', '.oooooo', '..oo.o.']]), whirl: SET([['..oo..', '.oooo.', 'oooooo', '.o..o.'], ['.oo.', 'oooo', 'o.oo']]), dogw: SET([['.oo.', 'oyyo', '.oo.'], ['+oo', 'oyo', '.o.']]),
  };

  // ---- the builder ------------------------------------------------------------------------------------------------------
  const sNrm = (x, y, z) => nrm(toView([x, y, z]));
  const UPN = sNrm(-0.18, 0.35, 0.9);
  function Builder(sp, o) {
    this.sp = sp; this.o = o; this.prims = []; this.part = 0; this.nS = 0; this.nG = 0; this.sd = o.seed;
    this.H = sp.h * o.size; this.W = sp.w * (0.55 + 0.45 * o.size);
    this.rnd = rng((o.seed ^ 0x5bd1e995) | 0);              // the skeleton's own numbers: the same in every season
    this.rs = rng((o.seed ^ 0x2f6b91c3) | 0);               // the season's: leaves dropped, flowers, fruit
    this.ramps = [SNOW.map(h2r)]; this.rmap = new Map(); this.masses = [];
    this.org = [0, 0, 0];
  }
  Builder.prototype.ramp = function (kind, hex, lit) {
    const key = kind + hex + (lit || ''); if (this.rmap.has(key)) return this.rmap.get(key);
    const R = (kind === 'bark' ? barkRamp : kind === 'petal' ? petalRamp : kind === 'fruit' ? fruitRamp : kind === 'leaf' ? leafRamp : folRamp)(hex, lit).map(h2r);
    this.ramps.push(R); this.rmap.set(key, this.ramps.length - 1); return this.ramps.length - 1;
  };
  const pick = (S, r) => Array.isArray(S) ? S[Math.floor(r * S.length) % S.length] : S;
  /* a drawn shape at a world point, one normal, one stamp.  o.out = how far out of the leaf body its light is read, px */
  Builder.prototype.stamp = function (p, st, rid, part, o) {
    o = o || {};
    this.prims.push({ k: 0, p, st, rid, ridB: o.ridB == null ? rid : o.ridB, mat: o.mat == null ? M.LEAF : o.mat, part, gp: o.gp || 0, tone: o.tone || 0, n: o.n || UPN, id: this.nS++, zb: o.zb || 0, fl: o.fl == null ? 1 : o.fl, ng: o.ng || 0, out: o.out == null ? 1.8 : o.out });
  };
  Builder.prototype.petal = function (p, S, rid, part, o) { this.stamp(p, pick(S, this.rs()), rid, part, Object.assign({ mat: M.PETAL, zb: 1, ng: 1, out: 3 }, o)); };
  Builder.prototype.berry = function (p, S, rid, part, o) { this.stamp(p, pick(S, this.rs()), rid, part, Object.assign({ mat: M.FRUIT, zb: 1, ng: 1, out: 3 }, o)); };
  Builder.prototype.seg = function (a, b, r0, r1, rid, mat, part) { this.prims.push({ k: 1, a, b, r0, r1, rid, mat: mat == null ? M.WOOD : mat, part, gp: 0, zb: mat == null || mat === M.WOOD ? this.woodZ || 0 : 0 }); };
  Builder.prototype.chain = function (pts, r0, r1, rid, mat, part) { const n = pts.length - 1; for (let q = 0; q < n; q++) this.seg(pts[q], pts[q + 1], r0 + (r1 - r0) * q / n, r0 + (r1 - r0) * (q + 1) / n, rid, mat, part); };
  /* a strap: short pieces that share one stamp id and one normal; rid may be a function of (piece, pieces) */
  Builder.prototype.blade = function (pts, w0, w1, rid, part, o) {
    o = o || {}; const id = o.id == null ? this.nS++ : o.id, n = pts.length - 1, nV = o.n || UPN;
    for (let q = 0; q < n; q++) this.prims.push({ k: 2, a: pts[q], b: pts[q + 1], w0: w0 + (w1 - w0) * q / n, w1: w0 + (w1 - w0) * (q + 1) / n, rid: typeof rid === 'function' ? rid(q, n) : rid, mat: o.mat == null ? M.BLADE : o.mat, part, gp: o.gp || 0, n: nV, id, tone: o.tone || 0, zb: o.zb || 0 });
    return id;
  };
  /* a leaf mass: an ellipsoid (world radii r = [x, y depth, z up]).  It is the dark between the leaves; leaves are laid over it */
  Builder.prototype.mass = function (p, r, part, o) {
    o = o || {}; const q = Object.assign({ k: 4, p, r, rid: 1, part, mat: M.LEAF, tone: -1, id: this.nS++, gp: ++this.nG, sd: this.rnd() * 7, core: 0.8, zb: -0.6, c0: this.crown }, o);
    q.rs = [r[0], Math.hypot(r[2] * CE, r[1] * SE), Math.hypot(r[2] * SE, r[1] * CE)]; this.masses.push(q); return q;
  };
  /* leaves over a mass's front in shingled rows; each leaf is one flat cluster with one normal, bent toward the mass (0.62)
     and the whole plant (0.38).  o.keep = share of leaves (in patches), o.turn = share of the mass in the second ramp */
  Builder.prototype.lay = function (q, grain, rid, o) {
    o = o || {}; const G = GRAIN[grain], [rx, ry, rz] = q.rs, C = q.c0 || this.crown, R = this.rnd, jag = o.jag == null ? 0.22 : o.jag, keep = o.keep == null ? 1 : o.keep, seed = (q.sd * 1000) | 0;
    const k = o.pack || 1, sx = G.sx * k, sy = G.sy * k, bend = o.bend == null ? 0.38 : o.bend;
    for (let y = -ry; y <= ry + sy * 0.5; y += sy) {
      const hw = rx * Math.sqrt(Math.max(0, 1 - (y / ry) * (y / ry))), n = Math.max(1, Math.round(2 * hw / sx));
      for (let j = 0; j <= n; j++) {
        const a = R(), b = R(), c = R(), d = R(), e = R(), f = R();
        let X = -hw + 2 * hw * (j + (a - 0.5) * 0.8) / n, Y = y + (b - 0.5) * sy * 0.9;
        const rr = Math.hypot(X / rx, Y / ry); if (rr > 0.8) { const g = 1 + (c - 0.35) * jag; X *= g; Y *= g; }
        const u = X / rx, v = Y / ry, t = Math.sqrt(Math.max(0, 1 - u * u - v * v)), Z = t * rz;
        if (keep < 1 && vnoise(X / 5 + seed, Y / 4 + 3, 5) * 0.7 + d * 0.3 > keep * 0.86 + 0.07) continue;
        const w = toWorld([X, Y, Z]), p = [q.p[0] + w[0], q.p[1] + w[1], Math.max(0.6, q.p[2] + w[2])];
        let nv = nrm([u / rx * ry, v, t * ry / rz + 0.12]);
        if (C) { const g = nrm(toView([(p[0] - C.c[0]) / (C.r[0] * C.r[0]), (p[1] - C.c[1]) / (C.r[1] * C.r[1]), (p[2] - C.c[2]) / (C.r[2] * C.r[2])])); nv = nrm([nv[0] * (1 - bend) + g[0] * bend, nv[1] * (1 - bend) + g[1] * bend, nv[2] * (1 - bend) + Math.max(0, g[2]) * bend]); }
        nv = nrm([nv[0] + (e - 0.5) * 0.16, nv[1] + (f - 0.5) * 0.16, nv[2]]);
        const second = o.rid2 && vnoise(X / 6 + seed + 40, Y / 5, 9) < (o.turn == null ? 0.3 : o.turn);
        this.stamp(p, G.S[Math.floor(c * 977 + d * 61) % G.S.length], second ? o.rid2 : rid, q.part, { tone: o.under && v > 1 - o.under ? -1 : 0, n: nv, zb: 0.6 + a * 0.3, ng: 1, gp: q.gp, mat: o.mat });
      }
    }
  };
  const bez = (p0, p1, p2, t) => { const u = 1 - t; return [u * u * p0[0] + 2 * u * t * p1[0] + t * t * p2[0], u * u * p0[1] + 2 * u * t * p1[1] + t * t * p2[1], u * u * p0[2] + 2 * u * t * p1[2] + t * t * p2[2]]; };
  const curve = (p0, p1, p2, n) => { const out = []; for (let q = 0; q <= n; q++) out.push(bez(p0, p1, p2, q / n)); return out; };
  const along = (cp, u) => { const f = clamp(u, 0, 1) * (cp.length - 1), i = Math.min(cp.length - 2, Math.floor(f)), t = f - i, a = cp[i], b = cp[i + 1]; return [lerp(a[0], b[0], t), lerp(a[1], b[1], t), lerp(a[2], b[2], t)]; };
  /* a blade from a root: rises at el0 (radians above the ground), arches over by `fall`, turns by `bow` */
  function bladePts(r, th, len, el0, fall, bow, n) {
    const pts = [r.slice()]; let p = r.slice(); n = n || Math.max(3, Math.round(len / 4));
    for (let q = 1; q <= n; q++) { const s = q / n, el = el0 - fall * Math.pow(s, 1.5), a = th + bow * s, st = len / n; p = [p[0] + Math.cos(el) * Math.cos(a) * st, p[1] + Math.cos(el) * Math.sin(a) * st * 0.8, Math.max(0.2, p[2] + Math.sin(el) * st)]; pts.push(p); }
    return pts;
  }
  /* a feathered leaf: a midrib and leaflets on both sides, wide in the middle.  Each half is one flat piece with one normal,
     the upper half catching the light and the lower half a tone down, so it reads as a frond and not as speckle */
  Builder.prototype.frond = function (pts, wide, rid, part, o) {
    o = o || {}; const n = pts.length - 1, ids = [this.nS++, this.nS++], sc = pts.map(p => [p[0], p[1] * SE - p[2] * CE]);
    const a0 = sc[0], a1 = sc[n], dx = a1[0] - a0[0], dy = a1[1] - a0[1], L = Math.hypot(dx, dy) || 1, gap = o.gap || 2, tot = pts.slice(1).reduce((s, p, i) => s + Math.hypot(p[0] - pts[i][0], (p[1] - pts[i][1]) * SE - (p[2] - pts[i][2]) * CE), 0), m = Math.max(3, Math.round(tot / gap));
    if (o.rib !== false) this.blade(pts, 1, 0.8, o.ribRid == null ? rid : o.ribRid, part, { mat: M.STEM, n: o.nA || UPN, zb: 0.2, gp: o.gp });
    for (const sg of [-1, 1]) {
      let nx = -dy / L * sg, ny = dx / L * sg; const top = ny < 0 || (Math.abs(ny) < 0.05 && nx < 0), nn = o.n || (top ? sNrm(-0.35 + (o.tilt || 0), 0.1, 0.95) : sNrm(0.35 + (o.tilt || 0), 0.75, 0.5));
      for (let j = o.from == null ? 1 : Math.round(o.from * m); j <= m; j++) {
        const u = j / m, p = along(pts, u), q = along(pts, Math.min(1, u + 0.06)), wu = wide * (o.shape ? o.shape(u) : Math.pow(Math.sin(Math.PI * Math.min(1, 0.12 + u * 0.86)), 0.8)) * (o.notch && j % 2 ? o.notch : 1); if (wu < 0.8) continue;
        const tx = q[0] - p[0], ts = (q[1] - p[1]) * SE - (q[2] - p[2]) * CE, tl = Math.hypot(tx, ts) || 1, sw = o.sweep == null ? 0.5 : o.sweep;
        const v = toWorld([(nx + tx / tl * sw) * wu, (ny + ts / tl * sw) * wu + (o.droop || 0) * wu, 0]), e = [p[0] + v[0], p[1] + v[1], p[2] + v[2]];
        this.prims.push({ k: 2, a: p, b: e, w0: o.lw || 1.7, w1: 1, rid, mat: o.mat == null ? M.LEAF : o.mat, part, gp: o.gp || 0, n: nn, id: ids[sg < 0 ? 0 : 1], tone: top ? o.tone || 0 : -1, zb: 0 });
      }
    }
  };

  // ---- species ----------------------------------------------------------------------------------------------------------------
  /* key, names, family, habitat, habit, h and w (TRUE size, px at 32 px/m) and wind are rig 5.1's.  fol · lit = the summer mid
     and lit green · spr = spring · fall · fall2 (the clumps that turn first or last) · winter = evergreen winter leaf · bark ·
     winterBark.  p = the body: env = half width at each tenth of the height, R = largest mass radius over the half width,
     fill = how much of the outline the masses cover, flat = mass height over width, grain = the leaf, stems, depth. */
  const WSHRUB = [0.05, 1.4, 0.35, 0.6], WMAT = [0.03, 0.6, 0.25, 0.3], WHERB = [0.14, 0.9, 0.5, 0.4], WGRASS = [0.17, 1.2, 0.3, 0.3];
  const ENV = {
    column: [0.60, 0.74, 0.84, 0.92, 0.98, 1.00, 0.97, 0.88, 0.72, 0.50, 0.26],
    multi: [0.62, 0.68, 0.76, 0.86, 0.95, 1.00, 1.00, 0.92, 0.76, 0.52, 0.24],
    vase: [0.44, 0.52, 0.62, 0.74, 0.86, 0.96, 1.00, 0.97, 0.86, 0.64, 0.34],
    dome: [0.90, 0.97, 1.00, 1.00, 0.97, 0.91, 0.82, 0.70, 0.54, 0.36, 0.16],
    mound: [0.96, 1.00, 1.00, 0.96, 0.89, 0.80, 0.68, 0.54, 0.40, 0.26, 0.12],
    broom: [0.52, 0.60, 0.68, 0.76, 0.84, 0.91, 0.96, 1.00, 0.98, 0.88, 0.60],
    round: [0.62, 0.80, 0.92, 0.99, 1.00, 0.99, 0.94, 0.84, 0.70, 0.50, 0.24],
    fan:   [0.40, 0.44, 0.52, 0.62, 0.73, 0.84, 0.93, 1.00, 1.00, 0.86, 0.50],
    tree:  [0.30, 0.34, 0.50, 0.76, 0.94, 1.00, 1.00, 0.94, 0.80, 0.58, 0.28],
    skirt: [0.88, 0.96, 1.00, 1.00, 0.97, 0.93, 0.87, 0.78, 0.64, 0.46, 0.24],
    wedge: [0.40, 0.50, 0.60, 0.70, 0.79, 0.87, 0.94, 0.99, 1.00, 0.90, 0.62],
  };
  const envAt = (E, u) => { const f = clamp(u, 0, 1) * 10, i = Math.min(9, Math.floor(f)); return lerp(E[i], E[i + 1], f - i); };
  const SPECIES = [
    // shrubs
    { key: 'LowbushBlueberry', name: 'Lowbush Blueberry', latin: 'Vaccinium angustifolium', fam: 'shrub', hab: 'barren', habit: 'woody', h: 12, w: 46, fol: '#497246', lit: '#6e9551', spr: '#86a455', spr2: '#b0805a', fall: '#a83226', fallLit: '#d5532f', fall2: '#7c2430', bark: '#8a4a38', winterBark: '#9a4f42', wind: WMAT,
      p: { env: 'mound', R: 0.40, fill: 1.25, flat: 0.60, grain: 'tiny', stems: 9, depth: 0.60, stemR: 0.5, lumpy: 0.5, rMin: 3.2 } },
    { key: 'SheepLaurel', name: 'Sheep Laurel', latin: 'Kalmia angustifolia', fam: 'shrub', hab: 'barren', habit: 'woody', h: 26, w: 34, fol: '#406956', lit: '#668d6c', spr: '#669169', winter: '#6b5f50', winterLit: '#8f7d62', evergreen: true, bark: '#7a5a44', wind: WSHRUB, p: { form: 'tiers', grain: 'wand', stems: 6 } },
    { key: 'Rhodora', name: 'Rhodora', latin: 'Rhododendron canadense', fam: 'shrub', hab: 'barren', habit: 'woody', h: 32, w: 40, fol: '#4d7a6c', lit: '#7da692', spr: '#86a471', fall: '#9a6a44', fallLit: '#c08e56', fall2: '#7c5470', bark: '#7a6250', wind: WSHRUB,
      p: { env: 'wedge', R: 0.40, fill: 0.86, flat: 0.72, grain: 'wand', stems: 5, depth: 0.5, stemR: 0.7 } },
    { key: 'BlackHuckleberry', name: 'Black Huckleberry', latin: 'Gaylussacia baccata', fam: 'shrub', hab: 'barren', habit: 'woody', h: 29, w: 36, fol: '#5a7c2f', lit: '#85a13d', spr: '#999e46', fall: '#b8401f', fallLit: '#e07230', fall2: '#8f2c24', bark: '#6f4f3a', wind: WSHRUB,
      p: { env: 'round', R: 0.50, fill: 1.25, flat: 0.8, grain: 'small', stems: 6, depth: 0.55, stemR: 0.6 } },
    { key: 'CommonJuniper', name: 'Common Juniper', latin: 'Juniperus communis', fam: 'shrub', hab: 'barren', habit: 'woody', h: 20, w: 52, fol: '#3f6e5f', lit: '#6f947e', spr: '#598769', winter: '#527264', winterLit: '#80988a', evergreen: true, bark: '#7a6248', wind: WMAT, p: { form: 'juniper', grain: 'spike', stems: 9 } },
    { key: 'Leatherleaf', name: 'Leatherleaf', latin: 'Chamaedaphne calyculata', fam: 'shrub', hab: 'bog', habit: 'woody', h: 27, w: 44, fol: '#687a36', lit: '#94a04c', spr: '#859147', winter: '#875a3e', winterLit: '#ab7d52', evergreen: true, bark: '#75553c', wind: WSHRUB, p: { form: 'arches', grain: 'wand', stems: 11 } },
    { key: 'SweetGale', name: 'Sweet Gale', latin: 'Myrica gale', fam: 'shrub', hab: 'bog', habit: 'woody', h: 34, w: 46, fol: '#738570', lit: '#acb898', spr: '#7ba178', fall: '#a88c3e', fallLit: '#d0b45c', fall2: '#8a7a4a', bark: '#7a5038', wind: WSHRUB,
      p: { env: 'broom', R: 0.32, fill: 1.15, flat: 1.15, grain: 'lance', stems: 11, depth: 0.5, stemR: 0.6, upright: true } },
    { key: 'WinterberryHolly', name: 'Winterberry', latin: 'Ilex verticillata', fam: 'shrub', hab: 'bog', habit: 'woody', h: 78, w: 44, fol: '#396e41', lit: '#5e944e', spr: '#6f9c51', fall: '#9c8a34', fallLit: '#c4b04c', fall2: '#7a7a3c', bark: '#6a5c4e', winterBark: '#7a6c60', wind: WSHRUB,
      p: { env: 'column', R: 0.52, fill: 1.12, flat: 0.84, grain: 'oval', stems: 5, depth: 0.55, stemR: 0.95 } },
    { key: 'SpeckledAlder', name: 'Speckled Alder', latin: 'Alnus incana rugosa', fam: 'shrub', hab: 'swale', habit: 'woody', h: 128, w: 62, fol: '#34603c', lit: '#547f48', spr: '#7f9c48', fall: '#8d8436', fallLit: '#b2a24a', fall2: '#7a6a38', bark: '#75665a', winterBark: '#7d6e62', wind: WSHRUB,
      p: { env: 'multi', R: 0.54, fill: 1.04, flat: 0.84, grain: 'round', stems: 6, depth: 0.6, stemR: 1.05, apart: 0.84, upright: true, under: 0.62 } },
    { key: 'PussyWillow', name: 'Pussy Willow', latin: 'Salix discolor', fam: 'shrub', hab: 'swale', habit: 'woody', h: 108, w: 58, fol: '#668650', lit: '#9bb07a', spr: '#99b066', fall: '#bfa23c', fallLit: '#e2c858', fall2: '#96904a', bark: '#8a7050', winterBark: '#96784c', wind: WSHRUB,
      p: { env: 'fan', R: 0.40, fill: 1.08, flat: 1.05, grain: 'lance', stems: 7, depth: 0.55, stemR: 0.9, upright: true } },
    { key: 'RedOsierDogwood', name: 'Red Osier Dogwood', latin: 'Cornus sericea', fam: 'shrub', hab: 'swale', habit: 'woody', h: 70, w: 52, fol: '#528b48', lit: '#84ad5b', spr: '#93b456', fall: '#76383c', fallLit: '#96544e', fall2: '#5c3840', bark: '#a04a38', winterBark: '#d03a2a', wind: WSHRUB,
      p: { env: 'round', R: 0.48, fill: 1.15, flat: 0.78, grain: 'oval', stems: 9, depth: 0.6, stemR: 0.75, feet: 0.8 } },
    { key: 'Meadowsweet', name: 'Meadowsweet', latin: 'Spiraea alba', fam: 'shrub', hab: 'swale', habit: 'woody', h: 40, w: 34, fol: '#618c3b', lit: '#93b053', spr: '#9ab453', fall: '#c09030', fallLit: '#e2b84c', fall2: '#9c7434', bark: '#8f6440', wind: WSHRUB,
      p: { env: 'broom', R: 0.44, fill: 1.15, flat: 0.95, grain: 'small', stems: 8, depth: 0.55, stemR: 0.6, top: 0.84, upright: true } },
    { key: 'Steeplebush', name: 'Steeplebush', latin: 'Spiraea tomentosa', fam: 'shrub', hab: 'swale', habit: 'woody', h: 34, w: 32, fol: '#74803a', lit: '#a6ab60', spr: '#84984e', fall: '#b0713a', fallLit: '#d69a54', fall2: '#8e5a3a', bark: '#80583c', wind: WSHRUB,
      p: { env: 'column', R: 0.44, fill: 1.10, flat: 1.0, grain: 'wand', stems: 7, depth: 0.5, stemR: 0.55, top: 0.80, upright: true } },
    { key: 'Raspberry', name: 'Wild Raspberry', latin: 'Rubus idaeus', fam: 'shrub', hab: 'edge', habit: 'woody', h: 46, w: 54, fol: '#5a9448', lit: '#93c070', spr: '#96b45a', fall: '#b8703a', fallLit: '#dca04c', fall2: '#94485a', bark: '#94705c', winterBark: '#8e6a86', wind: WSHRUB,
      p: { form: 'canes', env: 'mound', R: 0.36, fill: 0.95, flat: 0.72, grain: 'oval', stems: 8, depth: 0.6, stemR: 0.6, top: 0.72, arcs: 7, leaflet: 3 } },
    { key: 'WildRose', name: 'Wild Rose', latin: 'Rosa virginiana', fam: 'shrub', hab: 'edge', habit: 'woody', h: 42, w: 40, fol: '#447c4f', lit: '#76a158', spr: '#87a955', fall: '#c25a2c', fallLit: '#e8903c', fall2: '#a03038', bark: '#94493a', winterBark: '#806052', wind: WSHRUB,
      p: { form: 'canes', env: 'dome', R: 0.42, fill: 1.10, flat: 0.78, grain: 'small', stems: 8, depth: 0.6, stemR: 0.6, top: 0.86, arcs: 5, leaflet: 2.6 } },
    { key: 'StaghornSumac', name: 'Staghorn Sumac', latin: 'Rhus typhina', fam: 'shrub', hab: 'edge', habit: 'woody', h: 110, w: 62, fol: '#437a3a', lit: '#74a64c', spr: '#96b455', fall: '#c23420', fallLit: '#ec6a30', fall2: '#d88a2c', bark: '#8a705a', wind: WSHRUB, p: { form: 'antler', stems: 3 } },
    { key: 'Serviceberry', name: 'Serviceberry', latin: 'Amelanchier canadensis', fam: 'shrub', hab: 'edge', habit: 'woody', h: 118, w: 56, fol: '#688b65', lit: '#97b282', spr: '#9ead71', fall: '#c86a26', fallLit: '#eea040', fall2: '#a8402c', bark: '#8b8074', winterBark: '#8b8074', wind: WSHRUB,
      p: { env: 'tree', R: 0.50, fill: 0.95, flat: 0.74, grain: 'small', stems: 4, depth: 0.55, stemR: 1.35, clear: 0.20 } },
    { key: 'BeakedHazelnut', name: 'Beaked Hazelnut', latin: 'Corylus cornuta', fam: 'shrub', hab: 'woods', habit: 'woody', h: 92, w: 60, fol: '#708c36', lit: '#9eb04f', spr: '#a5b856', fall: '#c89a30', fallLit: '#ecc850', fall2: '#a87a34', bark: '#80684e', wind: WSHRUB,
      p: { env: 'skirt', R: 0.50, fill: 1.12, flat: 0.70, grain: 'broad', stems: 7, depth: 0.6, stemR: 1.1 } },
    { key: 'WildRaisin', name: 'Wild Raisin', latin: 'Viburnum nudum cassinoides', fam: 'shrub', hab: 'woods', habit: 'woody', h: 84, w: 50, fol: '#347058', lit: '#5f9770', spr: '#75a46d', fall: '#8c3a5c', fallLit: '#ba5c70', fall2: '#a8543c', bark: '#7a6a5c', wind: WSHRUB,
      p: { env: 'broom', R: 0.44, fill: 1.12, flat: 0.74, grain: 'oval', stems: 5, depth: 0.55, stemR: 1.0 } },
    { key: 'RedElderberry', name: 'Red Elderberry', latin: 'Sambucus racemosa', fam: 'shrub', hab: 'woods', habit: 'woody', h: 96, w: 56, fol: '#56832f', lit: '#8ca946', spr: '#8fb14b', fall: '#a4a03c', fallLit: '#ccc45c', fall2: '#7e8a40', bark: '#8b7860', wind: WSHRUB,
      p: { env: 'round', R: 0.58, fill: 1.0, flat: 0.66, grain: 'droop', stems: 5, depth: 0.6, stemR: 1.15, feather: true } },
    { key: 'Bayberry', name: 'Bayberry', latin: 'Morella pensylvanica', fam: 'shore', hab: 'upland', habit: 'woody', h: 58, w: 74, fol: '#5a7a43', lit: '#89a061', spr: '#84a256', fall: '#7f8a4c', fallLit: '#a8a866', fall2: '#94704c', winter: '#7f7a54', winterLit: '#a49a72', semi: true, bark: '#80746a', wind: WSHRUB,
      p: { env: 'dome', R: 0.42, fill: 1.28, flat: 0.82, grain: 'oval', stems: 9, depth: 0.62, stemR: 0.9 } },
    { key: 'SweetFern', name: 'Sweet Fern', latin: 'Comptonia peregrina', fam: 'shore', hab: 'upland', habit: 'woody', h: 37, w: 56, fol: '#707c2b', lit: '#a0a243', spr: '#93a240', fall: '#a0592c', fallLit: '#c98448', fall2: '#7c4a30', bark: '#855a40', wind: WSHRUB, p: { form: 'sweetfern', stems: 8 } },
    // flowers
    { key: 'Lupin', name: 'Lupin', latin: 'Lupinus polyphyllus', fam: 'flower', hab: 'roadside', habit: 'herb', h: 40, w: 26, fol: '#4f8a4c', lit: '#7fb060', morphs: ['#7a5cc0', '#d9739f', '#5a78cc', '#eceef2'], morphTips: ['#b8a4ea', '#f6c0d2', '#a6bcf2', '#d8e4c0'], morphNames: ['purple', 'pink', 'blue', 'white'], wind: WHERB, p: { kind: 'lupin' } },
    { key: 'LadySlipper', name: "Lady's Slipper", latin: 'Cypripedium acaule', fam: 'flower', hab: 'woods', habit: 'herb', h: 24, w: 18, fol: '#4c8a4e', lit: '#80b45e', bloomC: '#e283aa', wind: WHERB, p: { kind: 'slipper' } },
    { key: 'Fireweed', name: 'Fireweed', latin: 'Chamaenerion angustifolium', fam: 'flower', hab: 'roadside', habit: 'herb', h: 42, w: 22, fol: '#46805a', lit: '#78a864', bloomC: '#d2559c', wind: WHERB, p: { kind: 'fireweed' } },
    { key: 'QueenAnne', name: "Queen Anne's Lace", latin: 'Daucus carota', fam: 'flower', hab: 'roadside', habit: 'herb', h: 38, w: 24, fol: '#588a4a', lit: '#8cb462', bloomC: '#f0f0e6', wind: WHERB, p: { kind: 'lace' } },
    { key: 'Goldenrod', name: 'Goldenrod', latin: 'Solidago canadensis', fam: 'flower', hab: 'roadside', habit: 'herb', h: 40, w: 24, fol: '#5a8442', lit: '#8cae52', bloomC: '#e4b32c', wind: WHERB, p: { kind: 'goldenrod' } },
    { key: 'OxeyeDaisy', name: 'Oxeye Daisy', latin: 'Leucanthemum vulgare', fam: 'flower', hab: 'meadow', habit: 'herb', h: 32, w: 20, fol: '#4f8a48', lit: '#82b45a', bloomC: '#f2f3ee', eye: '#e9b82e', wind: WHERB, p: { kind: 'daisy' } },
    { key: 'BlueFlag', name: 'Blue Flag Iris', latin: 'Iris versicolor', fam: 'flower', hab: 'wet', habit: 'herb', h: 38, w: 22, fol: '#458a62', lit: '#7cb47a', bloomC: '#6272ca', eye: '#f0d060', wind: WHERB, p: { kind: 'iris' } },
    { key: 'Buttercup', name: 'Buttercup & Clover', latin: 'Ranunculus acris · Trifolium', fam: 'flower', hab: 'meadow', habit: 'herb', h: 22, w: 30, fol: '#548e44', lit: '#86b654', bloomC: '#f4cb28', clover: '#d79cc0', wind: WHERB, p: { kind: 'buttercup' } },
    // grasses
    { key: 'MeadowGrass', name: 'Meadow Grass', latin: 'Poa pratensis', fam: 'grass', hab: 'meadow', habit: 'grass', h: 30, w: 26, fol: '#3a5933', lit: '#526d3a', spr: '#4c7035', fall: '#6f683a', fallLit: '#8c824c', head: '#8a8652', wind: WGRASS, p: { kind: 'panicle' } },
    { key: 'Timothy', name: 'Timothy', latin: 'Phleum pratense', fam: 'grass', hab: 'meadow', habit: 'grass', h: 44, w: 24, fol: '#3e5833', lit: '#586e3d', spr: '#4f7236', fall: '#6f6038', fallLit: '#8e7a48', head: '#7c8a4a', wind: WGRASS, p: { kind: 'timothy' } },
    { key: 'SoftRush', name: 'Soft Rush', latin: 'Juncus effusus', fam: 'grass', hab: 'wet', habit: 'grass', h: 40, w: 28, fol: '#457242', lit: '#6d964e', spr: '#548044', fall: '#8c8a4a', fallLit: '#b0a860', head: '#8a6840', wind: WGRASS, p: { kind: 'rush' } },
    { key: 'TussockSedge', name: 'Tussock Sedge', latin: 'Carex stricta', fam: 'grass', hab: 'wet', habit: 'grass', h: 42, w: 34, fol: '#667f36', lit: '#94a64a', spr: '#789a40', fall: '#b8984c', fallLit: '#dabe70', head: '#7c5a3a', wind: WGRASS, p: { kind: 'sedge' } },
    // the two plants of rig 5's codes 49 and 50
    { key: 'OstrichFern', name: 'Ostrich Fern', latin: 'Matteuccia struthiopteris', fam: 'shrub', hab: 'swale', habit: 'woody', h: 36, w: 50, fol: '#568e34', lit: '#85b248', spr: '#8fbc47', fall: '#b08a3c', fallLit: '#d4b25c', bark: '#5a4a34', wind: WSHRUB, trans: 0.9, p: { form: 'fern', fronds: 12, wide: 6.4, el: 1.32 } },
    { key: 'MarshMarigold', name: 'Marsh Marigold', latin: 'Caltha palustris', fam: 'flower', hab: 'wet', habit: 'herb', h: 15, w: 30, fol: '#478c3e', lit: '#7eba50', bloomC: '#f6c61e', wind: WHERB, p: { kind: 'marigold' } },
    // new in rig 6 (added: true).  Their codes are the game side's to give: see docs/art/land-plants-6-intake.md
    { key: 'Bracken', name: 'Bracken', latin: 'Pteridium aquilinum', fam: 'shrub', hab: 'edge', habit: 'woody', added: true, h: 32, w: 54, fol: '#4f7c30', lit: '#7da042', spr: '#86a444', fall: '#8a5a2e', fallLit: '#b98444', fall2: '#a87434', bark: '#7a5a34', wind: WSHRUB, trans: 0.7, p: { form: 'bracken', fronds: 8, wide: 9 } },
    { key: 'Bunchberry', name: 'Bunchberry', latin: 'Cornus canadensis', fam: 'flower', hab: 'woods', habit: 'herb', added: true, h: 6, w: 44, fol: '#3f7a40', lit: '#6fa252', bloomC: '#f2f1e6', wind: WMAT, p: { kind: 'bunchberry' } },
    { key: 'BogCranberry', name: 'Bog Cranberry', latin: 'Vaccinium oxycoccos', fam: 'shrub', hab: 'bog', habit: 'woody', added: true, h: 6, w: 48, fol: '#54703c', lit: '#7f9450', spr: '#6f7e48', fall: '#6b4436', fallLit: '#8a6046', fall2: '#596238', winter: '#6c3a3a', winterLit: '#935a4e', evergreen: true, bark: '#8a4a3a', wind: WMAT,
      p: { env: 'mound', R: 0.36, fill: 1.15, flat: 0.34, grain: 'tiny', stems: 7, depth: 0.62, stemR: 0.45, lumpy: 0.4, rMin: 3.4, dry: true, anchors: [[-0.5, 0.3], [0.45, 0.5], [0, 0.7]] } },
  ];
  const byKey = {}; SPECIES.forEach(s => { byKey[s.key] = s; s.trans = s.trans == null ? (s.habit === 'woody' ? 0.30 : s.habit === 'grass' ? 0.6 : 0.7) : s.trans; });
  const FAMILIES = [['shrub', 'Shrubs'], ['shore', 'Shore'], ['flower', 'Flowers'], ['grass', 'Grasses']];
  const HABITATS = { barren: 'Blueberry barren', bog: 'Bog & fen', swale: 'Alder swale', edge: 'Field edge', woods: 'Woods edge', upland: 'Dune & upland', roadside: 'Roadside', meadow: 'Meadow', wet: 'Wet ground' };

  // ---- phenology: the ramps a season gives a species ----------------------------------------------------------------------------
  function phen(B, sp) {
    const s = B.o.season, green = sp.evergreen || sp.semi;
    const P = { s, bare: s === 'winter' && !green, keep: s === 'spring' ? 0.74 : s === 'autumn' ? 0.94 : s === 'winter' ? (sp.semi ? 0.62 : 1) : 1 };
    const lit = (hex, l) => B.ramp(sp.habit === 'woody' ? 'leaf' : 'fol', hex, l);
    if (s === 'spring') { P.r = lit(sp.spr || mix(sp.fol, SPRING, 0.4), sp.sprLit || mix(sp.spr || sp.fol, '#e2ec9c', 0.3)); P.r2 = lit(sp.spr2 || mix(sp.fol, SPRING, 0.2)); }
    else if (s === 'autumn' && sp.fall) { P.r = lit(sp.fall, sp.fallLit); P.r2 = lit(sp.fall2 || mix(sp.fall, sp.fol, 0.5)); }
    else if (s === 'winter' && sp.winter) { P.r = lit(sp.winter, sp.winterLit); P.r2 = lit(mix(sp.winter, sp.fol, 0.35)); }
    else { P.r = lit(sp.fol, sp.lit); P.r2 = lit(mix(sp.fol, sp.lit || sp.fol, 0.42), sp.lit); }
    P.bark = B.ramp('bark', s === 'winter' && sp.winterBark ? sp.winterBark : sp.bark || '#7a6450');
    P.twig = B.ramp('bark', s === 'winter' && sp.winterBark ? mix(sp.winterBark, '#ffffff', 0.05) : mix(sp.bark || '#7a6450', '#a08068', 0.25));
    P.stem = B.ramp('fol', s === 'winter' ? DEAD : s === 'autumn' ? mix(sp.fol, DEAD, 0.5) : mix(sp.fol, sp.lit || sp.fol, 0.3));
    return P;
  }

  // ---- the body of a shrub ------------------------------------------------------------------------------------------------------------
  const scr = (p) => [p[0], p[1] * SE - p[2] * CE];
  /* leaf masses inside an outline: three big ones set by hand (low on one side, middle on the other, high), a skirt at the
     foot, then smaller and smaller ones where they touch what is there without burying it */
  function layMasses(B, a) {
    const { W, H, env } = a, hw = W / 2, R = a.R * hw, out = [], rnd = B.rnd, ox = a.x || 0, oy = a.y || 0, top = H * (a.top || 1), flat = a.flat, D = hw * a.depth;
    let area = 0; for (let i = 0; i < 10; i++) area += 2 * hw * envAt(env, (i + 0.5) / 10) * top / 10 * CE; area += Math.PI * hw * D * SE * 0.35;
    const rMin = Math.max(a.rMin || 2.6, R * 0.30), mir = a.mir, rs = [];
    let sum = 0; for (let k = 0; k < 80 && sum < area * a.fill; k++) { const f = k < 3 ? 1 - k * 0.09 : Math.max(0, 0.72 - (k - 3) * 0.055); const r = Math.max(rMin, R * Math.max(0.30, f) * (0.94 + rnd() * 0.12)); rs.push(r); sum += Math.PI * r * r * flat * 0.9; }
    const anchors = a.anchors || [[-0.42, 0.24], [0.42, 0.44], [-0.10, 0.80]];
    const put = (x, y, z, r) => { const o = { c: [ox + x, oy + y, z], r: [r, r * 0.85, r * flat], s: scr([x, y, z]), R: r }; out.push(o); };
    rs.forEach((r, i) => {
      const rz = r * flat, z0 = a.clear ? top * a.clear + rz * 0.8 : Math.min(top * 0.5, rz * 0.82 + top * 0.02), z1 = Math.max(z0, (top - rz * 0.92) * (a.lumpy ? 1 - a.lumpy * rnd() : 1));
      if (i < 3 && rs.length > 3) { const A = anchors[i], u = clamp(A[1] + (rnd() - 0.5) * 0.14, 0, 1), z = i === 0 ? z0 : i === 2 ? z1 : lerp(z0, z1, u), e = envAt(env, z / top) * hw; put(mir * (A[0] + (rnd() - 0.5) * 0.2) * Math.max(0, e - r * 0.4) * (i === 2 ? 0.8 : 1.2), (rnd() - 0.4) * D * 0.7, z, r); return; }
      let best = null;
      for (let t = 0; t < 26; t++) {
        const skirt = i < 6, u = skirt ? rnd() * 0.14 : Math.pow(rnd(), 0.9), z = lerp(z0, z1, u), e = Math.max(0, envAt(env, z / top) * hw - r * 0.72), x = (rnd() * 2 - 1) * e, y = (rnd() * 2 - 1) * D * (0.4 + 0.6 * envAt(env, z / top)) * (a.lumpy ? Math.sqrt(Math.max(0.05, 1 - Math.pow(x / (e + 0.1), 2) * 0.9)) : 1), s = scr([x, y, z]);
        let near = 9, over = 0; for (const o of out) { const d = Math.hypot(o.s[0] - s[0], (o.s[1] - s[1]) / Math.max(0.7, flat)) / (o.R + r); if (d < near) near = d; if (d < 0.45) over += 0.45 - d; }
        const score = -Math.abs(near - (a.apart || 0.78)) - over * 1.2 + (skirt ? Math.abs(x) / hw * (i % 2 === (x * mir > 0 ? 1 : 0) ? 0.5 : -0.2) : Math.abs(x) / hw * 0.12 + z / top * 0.10);
        if (!best || score > best.score) best = { x, y, z, score };
      }
      put(best.x, best.y, best.z, r);
    });
    return out;
  }
  /* stems from a root crown to every mass: the first ones from the ground, the rest off the nearest stem below them */
  function layStems(B, ms, a, rid) {
    const rnd = B.rnd, ox = a.x || 0, oy = a.y || 0, hw = a.W / 2, foot = Math.min(hw * (a.foot || 0.42), 13 + hw * 0.08), chains = [], nM = Math.min(ms.length, Math.max(2, Math.round(a.stems * (0.5 + 0.5 * B.o.size))));
    const order = ms.map((m, i) => i).sort((i, j) => ms[j].c[2] + ms[j].R - ms[i].c[2] - ms[i].R), first = order.slice(0, nM).sort((i, j) => ms[i].c[0] - ms[j].c[0]), rank = new Map(first.map((i, r) => [i, nM > 1 ? r / (nM - 1) * 2 - 1 : 0]));
    order.forEach((i, k) => {
      const m = ms[i], c = m.c; let from = null, r0 = a.stemR;
      if (k < nM) from = [ox + rank.get(i) * foot * (a.feet || 0.50) + (rnd() - 0.5) * 2, oy + (c[1] - oy) * 0.3 + (rnd() - 0.5) * 5, 0];
      else { let bd = 1e9; for (const ch of chains) ch.pts.forEach((p, q) => { if (p[2] > c[2] - Math.max(m.R * 0.3, Math.abs(p[0] - c[0]) * 0.8) || q === 0) return; const d = Math.hypot(p[0] - c[0], p[1] - c[1], (p[2] - c[2]) * 0.6); if (d < bd) { bd = d; from = p; r0 = ch.r0 * (1 - 0.6 * q / ch.pts.length); } }); if (!from) from = [ox + (c[0] - ox) * 0.4, oy + (c[1] - oy) * 0.4, 0]; r0 = Math.max(0.5, r0 * 0.7); }
      const L = Math.hypot(c[0] - from[0], c[1] - from[1], c[2] - from[2]), kink = (rnd() - 0.5) * L * 0.16, bow = a.upright ? 0.25 : 0.12;
      const md = [lerp(from[0], c[0], 0.5 - bow) + kink, lerp(from[1], c[1], 0.4), lerp(from[2], c[2], 0.5 + bow * 0.5)], pts = curve(from, md, c, Math.max(3, Math.round(L / 6))), part = m.part = B.part++;
      B.chain(pts, Math.max(0.5, r0), Math.max(0.45, r0 * 0.42), rid, M.WOOD, part); m.chain = pts; chains.push({ pts, part, r0, m });
    });
    return chains;
  }
  /* the fine wood of a mass: shoots leave its stem on both sides and turn up, and the stem's own tip runs on to the edge */
  function twigCrown(B, m, a, rid, dense) {
    const rnd = B.rnd, cp = m.chain, c = m.c, n = Math.max(3, Math.round((2.6 + m.R * 0.30) * (dense || 1))), up = a.upright ? 0.55 : 0.32, end = cp[cp.length - 1], pre = cp[cp.length - 2];
    const shoot = (p, th, L, dep, fork) => { const e = [p[0] + Math.cos(th) * L, p[1] + dep, Math.max(1.5, p[2] + Math.sin(th) * L)], md = [lerp(p[0], e[0], 0.56), lerp(p[1], e[1], 0.5), lerp(p[2], e[2], 0.42)], pts = curve(p, md, e, 3); B.chain(pts, 0.55, 0.45, rid, M.WOOD, m.part); if (fork && L > 5) { const f = along(pts, 0.5), s = rnd() < 0.5 ? -1 : 1, t2 = clamp(th + s * (0.45 + rnd() * 0.3), 0.6, Math.PI - 0.6); B.seg(f, [f[0] + Math.cos(t2) * L * 0.42, f[1] + dep * 0.3, Math.max(1.5, f[2] + Math.sin(t2) * L * 0.42)], 0.45, 0.4, rid, M.WOOD, m.part); } };
    const ta = Math.atan2(end[2] - pre[2], end[0] - pre[0]); shoot(end, lerp(ta, Math.PI / 2, 0.3), m.r[2] * (0.8 + rnd() * 0.25), 0, true);
    for (let k = 0; k < n; k++) {
      const u = 0.38 + 0.62 * (k + rnd() * 0.6) / n, p = along(cp, u), q2 = along(cp, Math.min(1, u + 0.12)), sg = k % 2 ? 1 : -1, ta2 = Math.atan2(q2[2] - p[2], q2[0] - p[0]), th = clamp(lerp(ta2, Math.PI / 2, 0.6) - sg * (0.72 - up * 0.6 + (rnd() - 0.5) * 0.4), 0.72, Math.PI - 0.72), L = m.R * (0.62 + rnd() * 0.60) * (0.75 + 0.5 * Math.sin(Math.PI * clamp(u, 0, 1)));
      shoot(p, th, L, (rnd() - 0.4) * m.r[1] * 0.8, k % 3 !== 2);
    }
  }
  /* a point on the front of a mass that nothing else covers, for a flower or a berry.  hi = how high up the mass, 0..1 */
  function siteOn(B, ms, o) {
    o = o || {}; const rs = B.rs; let last = null;
    for (let t = 0; t < 14; t++) {
      let q = ms[Math.floor(rs() * ms.length)], q2 = ms[Math.floor(rs() * ms.length)]; if (q2.R > q.R) q = q2;
      const X = (rs() * 1.7 - 0.85), Y = lerp(-0.92, 0.55, Math.pow(rs(), o.low ? 0.6 : 1.1)); if (X * X + Y * Y > 0.92) continue;
      const v = [X * q.rs[0], Y * q.rs[1], Math.sqrt(1 - X * X - Y * Y) * q.rs[2]], w = toWorld(v), p = [q.c[0] + w[0], q.c[1] + w[1], Math.max(1.5, q.c[2] + w[2])], P = toView(p); last = { p, q };
      let ok = true; for (const m of ms) { if (m === q) continue; const C = toView(m.c), a = (P[0] - C[0]) / m.rs[0], b = (P[1] - C[1]) / m.rs[1], g = 1 - a * a - b * b; if (g > 0 && C[2] + Math.sqrt(g) * m.rs[2] > P[2] - 0.5) { ok = false; break; } }
      if (ok && o.far) for (const p2 of o.far) { const d = Math.hypot(P[0] - p2[0], P[1] - p2[1]); if (d < o.gap) { ok = false; break; } }
      if (ok) { if (o.far) o.far.push([P[0], P[1]]); return { p, q }; }
    }
    return o.far ? null : last;
  }
  const bigger = (grain, W) => grain;                        // the leaf is the species' own at every size it is drawn full-grown
  const SMALLER = { broad: 'round', round: 'small', oval: 'small', lance: 'wand', droop: 'small', small: 'tiny', wand: 'tiny', spike: 'spike', tiny: 'tiny' };
  /* one shrub (or one thicket: a wide outline with many masses).  Returns what the flowers and fruit hang on */
  function bush(B, sp, P, a) {
    a = Object.assign({ depth: 0.55, stemR: 0.7, flat: 0.8, fill: 1.1, stems: 5, mir: (B.o.variant & 1) ? 1 : -1 }, a); if (typeof a.env === 'string') a.env = ENV[a.env];
    const size = B.o.size, s = P.s; a.stemR *= 0.55 + 0.45 * size; let grain = a.grain; if (size < 0.5 || (size < 0.8 && a.H < 40)) grain = SMALLER[grain];
    B.crown = { c: [a.x || 0, a.y || 0, a.H * 0.42], r: [a.W * 0.52, a.W * 0.42, a.H * 0.62] };
    B.woodZ = P.bare ? 0 : P.keep < 0.8 ? -2 : -a.R * a.W * 0.5 * 0.5;
    const ms = layMasses(B, a), chains = layStems(B, ms, a, P.bark);
    ms.forEach((m, i) => { m.rs = [m.r[0], Math.hypot(m.r[2] * CE, m.r[1] * SE), Math.hypot(m.r[2] * SE, m.r[1] * CE)]; m.i = i; });
    const keep = a.keep == null ? P.keep : a.keep, late = s === 'autumn' ? 0.30 : 0.22;
    const main = B.rnd;                                   // each mass has its own numbers, so a season that skips a step moves nothing else
    for (const m of ms) {
      const tw = main();
      if (P.bare || keep < 0.8) { B.rnd = rng((B.sd + m.i * 977 + 11) | 0); twigCrown(B, m, a, P.twig, P.bare ? 1.15 * (a.twigs || 1) : 0.6); }
      if (!P.bare) {
        const rA = tw < late ? P.r2 : P.r, rB = tw < late ? P.r : P.r2; B.rnd = rng((B.sd * 3 + m.i * 7717) | 0);
        m.q = B.mass(m.c, m.r, m.part, { rid: rA, core: keep < 0.8 ? 0.45 : 0.82, mat: a.dry && s === 'winter' ? M.STEM : M.LEAF }); B.lay(m.q, grain, rA, { mat: a.dry && s === 'winter' ? M.STEM : M.LEAF, rid2: rB, turn: s === 'autumn' ? 0.24 : 0.12, keep, bend: a.bend, under: a.under });
      }
    }
    B.rnd = main;
    return { ms, chains, a, grain };
  }
  function cluster(B, st, S, rid, n, spread, o) { for (let j = 0; j < n; j++) { const a = B.rs() * TAU, r = j ? spread * (0.6 + 0.4 * B.rs()) : 0, v = toWorld([Math.cos(a) * r * 1.2, Math.sin(a) * r * 0.8, 1.2 + j * 0.05]); B[o && o.fruit ? 'berry' : 'petal']([st.p[0] + v[0], st.p[1] + v[1], st.p[2] + v[2]], S, rid, st.q.part, o); } }
  function scatter(B, ms, n, gap, fn, o) { const far = []; for (let j = 0; j < n; j++) { const st = siteOn(B, ms, Object.assign({ far, gap }, o)); if (st) fn(st, j); } }

  /* what each shrub bears, by season.  k = how many, scaled by the size of the plant or thicket */
  const BEARS = {
    LowbushBlueberry(B, P, b, k) { if (P.s === 'spring') scatter(B, b.ms, 9 * k, 6, st => cluster(B, st, F.bells, B.ramp('petal', '#ecdcd6'), 1, 0)); if (P.s === 'summer') scatter(B, b.ms, 5 * k, 9, st => cluster(B, st, F.berries, B.ramp('fruit', '#5470b4'), 3, 2.3, { fruit: 1 })); },
    Rhodora(B, P, b, k) { if (P.s === 'spring') scatter(B, b.ms, 16 * k, 4.4, st => cluster(B, st, F.puff, B.ramp('petal', '#cc5ca0'), 1, 0)); },
    BogCranberry(B, P, b, k) { if (P.s === 'summer') scatter(B, b.ms, 5 * k, 9, st => cluster(B, st, F.cup, B.ramp('petal', '#dc94ac'), 1, 0)); if (P.s === 'autumn' || P.s === 'winter') scatter(B, b.ms, (P.s === 'autumn' ? 9 : 4) * k, 6.5, st => cluster(B, st, F.berries, B.ramp('fruit', P.s === 'autumn' ? '#a8342e' : '#c8262c'), 2, 2.4, { fruit: 1 })); },
    BlackHuckleberry(B, P, b, k) { if (P.s === 'spring') scatter(B, b.ms, 6 * k, 6, st => cluster(B, st, F.bells, B.ramp('petal', '#d98a78'), 1, 0)); if (P.s === 'summer') scatter(B, b.ms, 5 * k, 9, st => cluster(B, st, F.berries, B.ramp('fruit', '#30365e'), 2, 2.2, { fruit: 1 })); },
    SweetGale(B, P, b, k) { if (P.s === 'spring') scatter(B, b.ms, 13 * k, 4, st => cluster(B, st, F.catkin, B.ramp('petal', '#c08040'), 1, 0)); if (P.s === 'winter') tipsOf(B, b, 12 * k, F.catkin, B.ramp('petal', '#9a6236')); },
    WinterberryHolly(B, P, b, k) { if (P.s === 'summer') scatter(B, b.ms, 7 * k, 9, st => cluster(B, st, F.bells, B.ramp('petal', '#e6ecd2'), 1, 0)); if (P.s === 'autumn' || P.s === 'winter') { const r = B.ramp('fruit', '#d42e22'); if (P.bare) { scatter(B, b.ms, 30 * k, 4.2, (st, j) => cluster(B, st, F.berries, r, 1, 0, { fruit: 1 })); } else scatter(B, b.ms, 16 * k, 6.5, st => cluster(B, st, F.berries, r, 2, 2.4, { fruit: 1 })); } },
    SpeckledAlder(B, P, b, k) { const cone = B.ramp('fol', '#6e4f36', '#8a6846'), green = B.ramp('fol', '#5d6430', '#7f8440'); if (P.s === 'spring') scatter(B, b.ms, 12 * k, 8, st => cluster(B, st, F.catkin, B.ramp('petal', '#b08a44'), 2, 2)); else if (P.s === 'winter') { tipsOf(B, b, 14 * k, F.conelets, cone); tipsOf(B, b, 10 * k, F.catkin, B.ramp('petal', '#8c5c44')); } else scatter(B, b.ms, 6 * k, 14, st => cluster(B, st, F.conelets, P.s === 'autumn' ? cone : green, 2, 2.2, { fruit: 1 })); },
    PussyWillow(B, P, b, k) { if (P.s === 'spring') scatter(B, b.ms, 34 * k, 4.6, st => cluster(B, st, F.puss, B.ramp('petal', '#dcdcd0'), 1, 0)); },
    RedOsierDogwood(B, P, b, k) { if (P.s === 'summer') scatter(B, b.ms, 8 * k, 10, st => cluster(B, st, F.umbelS, B.ramp('petal', '#eeeedc'), 1, 0)); if (P.s === 'autumn') scatter(B, b.ms, 8 * k, 9, st => cluster(B, st, F.berries, B.ramp('fruit', '#dfe4e4'), 1, 0, { fruit: 1 })); },
    Meadowsweet(B, P, b, k) { plumes(B, P, b, 9 * k, F.spireB, P.s === 'summer' ? B.ramp('petal', '#f0ece2') : null); },
    Steeplebush(B, P, b, k) { plumes(B, P, b, 8 * k, F.spire, P.s === 'summer' ? B.ramp('petal', '#d8688e') : null); },
    Raspberry(B, P, b, k) { if (P.s === 'spring') scatter(B, b.ms, 7 * k, 8, st => cluster(B, st, F.cup, B.ramp('petal', '#f0f0e8'), 2, 3)); if (P.s === 'summer') scatter(B, b.ms, 8 * k, 9, st => cluster(B, st, F.berries, B.ramp('fruit', '#cc3440'), 2, 2.4, { fruit: 1 }), { low: 1 }); },
    WildRose(B, P, b, k) { if (P.s === 'summer') scatter(B, b.ms, 8 * k, 7.5, (st, j) => { cluster(B, st, F.rose, B.ramp('petal', '#ea86a8'), 1, 0, { ridB: B.ramp('petal', '#f2cf5a') }); if (j % 2) cluster(B, { p: [st.p[0] + 3.4, st.p[1], st.p[2] - 1.6], q: st.q }, F.rosebud, B.ramp('petal', '#d4608c'), 1, 0); }); if (P.s === 'autumn' || P.s === 'winter') scatter(B, b.ms, (P.s === 'winter' ? 11 : 9) * k, 6, st => cluster(B, st, F.hips, B.ramp('fruit', '#cc3420'), 1, 0, { fruit: 1 })); },
    Serviceberry(B, P, b, k) { if (P.s === 'spring') scatter(B, b.ms, 60 * k, 3.9, st => cluster(B, st, F.puff, B.ramp('petal', '#f2efe6'), 1, 0)); if (P.s === 'summer') scatter(B, b.ms, 10 * k, 9, st => cluster(B, st, F.berries, B.ramp('fruit', '#8a3a68'), 2, 2.4, { fruit: 1 })); },
    BeakedHazelnut(B, P, b, k) { if (P.s === 'spring') scatter(B, b.ms, 16 * k, 7, st => cluster(B, st, F.catkin, B.ramp('petal', '#d8b85c'), 2, 2)); if (P.s === 'winter') tipsOf(B, b, 14 * k, F.catkin, B.ramp('petal', '#a88a58')); if (P.s === 'autumn') scatter(B, b.ms, 6 * k, 12, st => cluster(B, st, F.conelets, B.ramp('fruit', '#8a9a44'), 2, 2.2, { fruit: 1 })); },
    WildRaisin(B, P, b, k) { if (P.s === 'summer') scatter(B, b.ms, 9 * k, 9.5, st => cluster(B, st, F.umbel, B.ramp('petal', '#f0ecda'), 1, 0)); if (P.s === 'autumn') scatter(B, b.ms, 11 * k, 8, (st, j) => cluster(B, st, F.berriesB, B.ramp('fruit', j % 3 ? '#4c5c9c' : '#d47a92'), 1, 0, { fruit: 1 })); },
    RedElderberry(B, P, b, k) { if (P.s === 'spring') scatter(B, b.ms, 9 * k, 9, st => cluster(B, st, F.berriesB, B.ramp('petal', '#f0ead0'), 2, 2.6)); if (P.s === 'summer') scatter(B, b.ms, 9 * k, 10, st => cluster(B, st, F.berriesB, B.ramp('fruit', '#d8332a'), 2, 2.8, { fruit: 1 })); },
    Bayberry(B, P, b, k) { if (P.s === 'autumn' || P.s === 'winter') scatter(B, b.ms, 13 * k, 8, st => cluster(B, st, F.berries, B.ramp('fruit', '#b4bcb4'), 1, 0, { fruit: 1 }), { low: 1 }); },
  };
  /* catkins and cones on bare twigs: they hang from the ends of the fine wood */
  function tipsOf(B, b, n, S, rid) { scatter(B, b.ms, Math.round(n), 5, st => { B.petal([st.p[0], st.p[1], st.p[2] - 1], S, rid, st.q.part, { mat: M.PETAL }); }); }
  /* the spires of the two spiraeas: a plume on its own wand over the top of the bush; brown seed heads after summer */
  function plumes(B, P, b, n, S, rid) {
    if (P.s === 'spring' || B.o.stage === 'seedling') return; const dry = B.ramp('bark', P.s === 'winter' ? '#8c6a48' : '#a07a50'), top = b.ms.slice().sort((p, q) => q.c[2] + q.r[2] - p.c[2] - p.r[2]).slice(0, Math.max(3, Math.round(b.ms.length * 0.6))), used = [];
    for (let j = 0, t = 0; j < n && t < n * 6; t++) {
      const m = top[Math.floor(B.rs() * top.length)], x = m.c[0] + (B.rs() * 1.5 - 0.75) * m.r[0], y = m.c[1] + (B.rs() - 0.4) * m.r[1], z = m.c[2] + m.r[2] * (0.6 + 0.3 * B.rs()), h = 2 + B.rs() * 4;
      const sy = y * SE - z * CE; if (used.some(u => Math.abs(u[0] - x) < 3.6 && Math.abs(u[1] - sy) < 6)) continue; used.push([x, sy]); j++;
      const zt = Math.min(B.H * 1.02 - 3, z + h); B.chain([[x, y, z - 2], [x + 0.4, y, zt]], 0.5, 0.45, P.s === 'winter' ? P.bark : P.stem, M.STEM, m.part);
      B.petal([x + 0.4, y + 0.6, zt + 2], S, rid == null ? dry : rid, m.part, rid == null ? { mat: M.STEM } : null);
    }
  }

  // ---- the shrubs with a form of their own ------------------------------------------------------------------------------------------------
  const FORMS = {
    /* sheep laurel: a few upright stems, each with leaves in flat whorls one over the other; the flowers ring the stem under
       the newest whorl */
    tiers(B, sp, P, a) {
      const { W, H } = a, n = Math.max(3, Math.round(sp.p.stems * (0.5 + 0.5 * B.o.size) * (W / sp.w))), ms = [], rnd = B.rnd; B.crown = { c: [a.x || 0, a.y || 0, H * 0.4], r: [W * 0.52, W * 0.4, H * 0.62] };
      for (let k = 0; k < n; k++) {
        const u = n > 1 ? k / (n - 1) * 2 - 1 : 0, x = (a.x || 0) + u * W * 0.33 + (rnd() - 0.5) * 3, y = (a.y || 0) + ((k % 2) - 0.5) * W * 0.24 + (rnd() - 0.5) * 2, h = H * (1 - 0.34 * u * u) * (0.80 + rnd() * 0.2), lean = u * 2.2, part = B.part++;
        const cp = curve([x * 0.8, y, 0], [x + lean * 0.3, y, h * 0.5], [x + lean, y, h * 0.94], 5); B.chain(cp, 0.6, 0.5, P.bark, M.WOOD, part);
        const tiers = H < 14 ? [0.30, 0.86] : [0.14, 0.48, 0.86];
        tiers.forEach((f, t) => { const p = along(cp, f), r = (t === tiers.length - 1 ? 4.6 : 5.6 - t * 0.2) * (0.6 + 0.4 * B.o.size) * (0.9 + rnd() * 0.2), rz = Math.max(1.6, r * 0.42), c = [p[0], p[1], Math.max(rz, h * f)], rid = P.s === 'spring' && t === tiers.length - 1 ? P.r : t === 0 ? P.r2 : P.r;
          const q = B.mass(c, [r, r * 0.85, rz], part, { rid, core: 0.7 }); q.R = r; q.c = c; q.top = t === tiers.length - 1; ms.push(q); B.lay(q, 'wand', rid, { jag: 0.34, keep: P.keep < 1 ? 0.9 : 1 }); });
        if (P.s === 'summer' && B.o.stage !== 'seedling') { const f = tiers.length > 2 ? 0.68 : 0.6, p = along(cp, f); B.petal([p[0], p[1] + 4, h * f + 1.2], F.whorl, B.ramp('petal', '#dc5c84'), part); if (k % 2) B.petal([p[0] + 1, p[1] + 4, h * f - 1.4], F.puff, B.ramp('petal', '#dc5c84'), part); }
      }
      return { ms };
    },
    /* juniper: low and spreading, every branch ending in a sharp up-swept spray */
    juniper(B, sp, P, a) {
      const b = bush(B, sp, P, Object.assign({ env: 'mound', R: 0.34, fill: 1.15, flat: 0.55, grain: 'spike', stems: 9, depth: 0.55, stemR: 0.7, top: 0.74, keep: 1 }, a)), { W, H } = a, rnd = B.rnd, n = Math.round((B.o.size < 0.6 ? 9 : 17) * (a.k || 1));
      for (let k = 0; k < n; k++) { const m = b.ms[Math.floor(rnd() * b.ms.length)], u = clamp((m.c[0] - (a.x || 0)) / (W / 2) + (rnd() - 0.5) * 0.4, -1, 1), th = Math.PI / 2 - u * 1.05 + (rnd() - 0.5) * 0.3, L = (4 + rnd() * 5) * (0.6 + 0.4 * B.o.size), p0 = [m.c[0] + u * m.r[0] * 0.6, m.c[1] + m.r[1] * 0.3 * rnd(), m.c[2] + m.r[2] * 0.4], e = [p0[0] + Math.cos(th) * L, p0[1], p0[2] + Math.sin(th) * L * 0.9], md = [lerp(p0[0], e[0], 0.6), p0[1], lerp(p0[2], e[2], 0.35)], pts = curve(p0, md, e, 3);
        B.blade(pts, 3.4, 1, rnd() < 0.25 ? P.r2 : P.r, m.part, { mat: M.LEAF, n: sNrm(u * 0.4 - 0.2, 0.3, 0.85), gp: m.q.gp }); }
      if (B.o.stage !== 'seedling') scatter(B, b.ms, 4 * (a.k || 1), 10, st => cluster(B, st, F.berries, B.ramp('fruit', '#5f7cae'), 2, 2.2, { fruit: 1 }), { low: 1 });
      return b;
    },
    /* leatherleaf: one-sided arching sprays over a low body, white bells in a row under each */
    arches(B, sp, P, a) {
      const b = bush(B, sp, P, Object.assign({ env: 'mound', R: 0.32, fill: 0.95, flat: 0.72, grain: 'wand', stems: 7, depth: 0.5, stemR: 0.6, top: 0.72 }, a)), { W, H } = a, rnd = B.rnd, n = Math.max(4, Math.round(sp.p.stems * (0.45 + 0.55 * B.o.size))), bell = B.ramp('petal', '#f0eee2');
      for (let k = 0; k < n; k++) { const u = n > 1 ? k / (n - 1) * 2 - 1 : 0.4, sg = u < 0 ? -1 : 1, L = W * (0.26 + rnd() * 0.12), x0 = u * W * 0.12, y0 = (rnd() - 0.3) * W * 0.18, h = H * (0.98 - 0.30 * Math.abs(u) - rnd() * 0.1), ex = x0 + sg * (W * 0.10 + L * (0.25 + 0.75 * Math.abs(u))), pts = curve([x0, y0, H * 0.25], [lerp(x0, ex, 0.35), y0 + 1, h * 1.18], [ex, y0 + 3, h * 0.66], 6), part = B.part++;
        B.frond(pts, 3.0 * (0.7 + 0.3 * B.o.size), k % 4 === 1 ? P.r2 : P.r, part, { gap: 2.4, sweep: 0.9, lw: 1.8, from: 0.2, droop: -0.35, ribRid: P.stem });
        if (P.s === 'spring' && B.o.stage !== 'seedling') for (const f of [0.50, 0.70, 0.90]) { const p = along(pts, f); B.petal([p[0], p[1] + 2.4, p[2] - 1.6], F.bellS, bell, part); } }
      return b;
    },
    /* rose and raspberry: a low body with long canes arching out over it, feathered with leaflets to their tips */
    canes(B, sp, P, a) {
      const b = bush(B, sp, P, a), { W, H } = a, rnd = B.rnd, big = B.o.size, n = Math.max(3, Math.round(sp.p.arcs * (0.5 + 0.5 * big) * (a.k || 1)));
      for (let k = 0; k < n; k++) {
        const u = n > 1 ? k / (n - 1) * 2 - 1 : 0.5, sg = u + (rnd() - 0.5) * 0.5 < 0 ? -1 : 1, x0 = (a.x || 0) + u * W * 0.30, y0 = (a.y || 0) + (rnd() - 0.4) * W * 0.24, reach = W * 0.16 / Math.sqrt(a.k || 1) + 6 + rnd() * 5, h = H * (0.99 - 0.22 * u * u - rnd() * 0.12), ex = clamp(x0 + sg * reach, (a.x || 0) - W * 0.56, (a.x || 0) + W * 0.56), part = B.part++, mir = b.ms[k % b.ms.length];
        const pts = curve([x0, y0, H * 0.3], [lerp(x0, ex, 0.30), y0 + 1, h * 1.22], [ex, y0 + 3, h * 0.60], 7);
        if (P.bare) { B.chain(curve([x0 * 0.8, y0, 0], [lerp(x0, ex, 0.2), y0 + 1, h * 1.3], [ex, y0 + 3, h * 0.45], 7), 0.6, 0.45, P.bark, M.WOOD, part); continue; }
        B.chain(pts, 0.5, 0.45, P.bark, M.WOOD, part);
        const lf = sp.p.leaflet * (0.7 + 0.3 * big), rid = rnd() < 0.3 ? P.r2 : P.r; for (let q = 1; q <= 5; q++) { const p = along(pts, 0.18 + q * 0.164), t = q % 2 ? 1 : -1, L = lf * 2.1, e = [p[0] + t * L * 0.75 + sg * 1.6, p[1] + 1.2, p[2] + (t > 0 === sg > 0 ? 0.4 : 1.2) - L * 0.22]; if (P.keep < 1 && B.rs() > P.keep + 0.12) continue; B.frond(curve(p, [lerp(p[0], e[0], 0.5), p[1] + 0.6, Math.max(p[2], e[2]) + 1], e, 3), lf, rid, part, { gap: 2, sweep: 0.55, lw: 1.8, from: 0.2, rib: false, shape: v => v > 0.9 ? 0.5 : 1, tilt: -u * 0.3 }); }
      }
      return b;
    },
    /* sumac: bare forked trunks, spread at the foot, each tip under a parasol of long feathered leaves.  The tips stand at
       different heights, highest in the middle, so the crown is a stepped dome; a sucker or two leafs out at the foot */
    antler(B, sp, P, a) {
      const { W, H } = a, rnd = B.rnd, big = B.o.size, hw = W / 2, tips = [], nT = big < 0.5 ? 1 : big < 0.8 ? 2 : 3, mir = (B.o.variant & 1) ? 1 : -1; B.crown = { c: [0, 0, H * 0.55], r: [W * 0.55, W * 0.45, H * 0.5] };
      const tip = (from, x, y, r, part) => { x = clamp(x, -hw * 0.76, hw * 0.76); const z = H * (0.88 - 0.36 * Math.pow(Math.abs(x) / hw, 1.5) + (rnd() - 0.5) * 0.08 - (y > 3 ? 0.10 : 0)), t = [x, y, Math.max(from[2] + H * 0.10, z)], pts = curve(from, [lerp(from[0], x, 0.78), y, lerp(from[2], t[2], 0.35)], t, 4); B.chain(pts, r, Math.max(0.6, r * 0.6), P.bark, M.WOOD, part); tips.push({ p: t, part, k: 1 }); return pts; };
      for (let k = 0; k < nT; k++) {
        const u = nT > 1 ? (k / (nT - 1) * 2 - 1) * mir : 0, y0 = nT > 1 ? [3, -4, 5][k] : 0, fork = [u * hw * 0.42 + (rnd() - 0.5) * 5, y0, H * ([0.34, 0.50, 0.26][k] + rnd() * 0.06)], part = B.part++, r0 = [1.7, 1.9, 1.4][k] * (0.45 + 0.55 * big), bend = (rnd() - 0.5) * 7;
        B.chain(curve([u * 9 + (rnd() - 0.5) * 2, y0 * 0.6, 0], [u * hw * 0.22 + bend, y0 * 0.8, fork[2] * 0.55], fork, 5), r0, r0 * 0.74, P.bark, M.WOOD, part);
        const p1 = tip(fork, fork[0] - hw * (0.22 + rnd() * 0.16), y0 - 3, r0 * 0.66, B.part++), p2 = tip(fork, fork[0] + hw * (0.22 + rnd() * 0.16), y0 + 3, r0 * 0.66, B.part++);
        if (big > 0.8) { const pp = k === 1 ? p1 : u < 0 ? p1 : p2, f = along(pp, 0.4); tip(f, f[0] + (u || mir) * hw * 0.30, y0 + 6, 0.8, B.part++); }
      }
      if (big > 0.6) for (let j = 0; j < (big > 0.8 ? 2 : 1); j++) { const x = mir * (j ? -0.52 : 0.40) * hw, h = H * (j ? 0.16 : 0.24), part = B.part++; B.chain([[x * 0.8, 6, 0], [x, 7, h]], 0.7, 0.5, P.bark, M.WOOD, part); tips.push({ p: [x, 7, h], part, k: j ? 0.50 : 0.68, low: 1 }); }
      const L0 = (12 + 5 * big) * (big < 0.5 ? 0.8 : 1), ms = [];
      tips.sort((p, q) => p.p[1] - q.p[1]).forEach((t, i) => {
        const gp = ++B.nG; if (!P.bare) { const nL = big < 0.5 ? 6 : t.low ? 6 : 8, rid0 = rnd() < 0.3 ? P.r2 : P.r;
          for (let j = 0; j < nL; j++) {
            const th = (j + rnd() * 0.5) / nL * TAU, L = L0 * t.k * (0.80 + rnd() * 0.3) * (P.keep < 0.8 ? 0.72 : 1), ex = t.p[0] + Math.cos(th) * L, ey = t.p[1] + Math.sin(th) * L * 0.62, dz = -L * (0.34 + rnd() * 0.26), front = Math.sin(th) > 0;
            const pts = curve(t.p, [lerp(t.p[0], ex, 0.46), lerp(t.p[1], ey, 0.42), t.p[2] + L * 0.24], [ex, ey, Math.max(1.5, t.p[2] + dz)], 6);
            B.frond(pts, 4.2 * (0.7 + 0.3 * big) * (t.low ? 0.8 : 1), front ? rid0 : P.r2 === rid0 ? P.r : P.r2, t.part, { gap: 2.2, sweep: 0.62, lw: 1.9, from: 0.12, droop: 0.12, gp, ribRid: P.s === 'autumn' ? B.ramp('bark', '#a04038') : P.stem, tilt: Math.cos(th) * 0.3 }); } }
        if (big > 0.5 && !t.low && i % 2 === 0 && P.s !== 'spring') B.berry([t.p[0], t.p[1] + 1, t.p[2] + 4.4], F.cone, B.ramp('fruit', P.s === 'winter' ? '#8c2f2c' : '#a83034'), t.part, { zb: 3 });
        const R = L0 * t.k * 0.9; ms.push({ c: t.p, R, r: [6, 5, 4], rs: [6, 5, 5], q: { part: t.part, gp } }); B.masses.push({ rs: [R, R * 0.55, R], p: t.p, gp });
      });
      return { ms };
    },
    /* sweet fern: a wide mound of narrow crinkled leaves standing out from every twig like small ferns */
    sweetfern(B, sp, P, a) {
      const b = bush(B, sp, P, Object.assign({ env: 'dome', R: 0.34, fill: 0.95, flat: 0.8, grain: 'tiny', stems: 8, depth: 0.55, stemR: 0.6, top: 0.86 }, a)); if (P.bare) { for (const m of b.ms) if (m.R > 5) for (let k = 0; k < 3; k++) curl(B, m, P, k); return b; }
      const rnd = B.rnd, big = 0.7 + 0.3 * B.o.size;
      for (const m of b.ms) { const n = Math.max(4, Math.round(m.R * 0.95)); for (let k = 0; k < n; k++) { const th = (k + rnd() * 0.6) / n * Math.PI * 1.25 - Math.PI * 0.12, p0 = [m.c[0] + Math.cos(th) * m.r[0] * 0.45, m.c[1] + m.r[1] * (0.3 + 0.6 * rnd()), Math.max(1.5, m.c[2] + Math.sin(th) * m.r[2] * 0.45)], L = (7 + rnd() * 4) * big, e = [p0[0] + Math.cos(th) * L, p0[1] + 1, Math.max(1, p0[2] + Math.sin(th) * L * 0.8 - 1)], pts = curve(p0, [lerp(p0[0], e[0], 0.5), p0[1] + 1, lerp(p0[2], e[2], 0.5) + 1.6], e, 3); if (B.rs() > P.keep + 0.1) continue; B.frond(pts, 1.9 * big, rnd() < 0.25 ? P.r2 : P.r, m.part, { gap: 2, sweep: 0.25, lw: 1.7, from: 0.1, rib: false, shape: v => v > 0.92 ? 0.5 : 1, gp: m.q.gp, tilt: -Math.cos(th) * 0.35 }); } }
      return b;
    },
    /* bracken: no crown.  Single stalks come up all over the patch, each with one flat, wide, three-cornered frond held out at
       waist height; in autumn they brown and fold, in winter they lie broken on the ground */
    bracken(B, sp, P, a) {
      const { W, H } = a, rnd = B.rnd, big = B.o.size, s = P.s, hw = W / 2, ox = a.x || 0, oy = a.y || 0, n = Math.max(3, Math.round(sp.p.fronds * (0.4 + 0.6 * big) * (a.k || 1))); B.crown = { c: [ox, oy, H * 0.4], r: [hw * 1.1, hw * 0.8, H * 0.7] };
      const list = []; for (let k = 0; k < n; k++) { const u = n > 1 ? k / (n - 1) * 2 - 1 : 0; list.push([u, (((k * 0.618034 + B.o.variant * 0.23) % 1) - 0.5) * (a.L || W) * 0.44, rnd(), rnd(), rnd(), rnd(), k]); }
      list.sort((p, q) => p[1] - q[1]).forEach(([u, y, r1, r2, r3, r4, k]) => {
        const sg = u + (r1 - 0.5) * 0.7 < 0 ? -1 : 1, x = ox + (a.L ? u * (hw - a.L * 0.30) : u * hw * 0.52), Y = oy + y, up = s === 'spring' ? 0.62 : s === 'autumn' ? 0.84 : 1, h = H * up * (0.98 - 0.26 * u * u - (a.L ? (k * 0.381966 % 1) * 0.26 : 0) - (y > 0 ? 0.30 : 0) - r2 * 0.10), L = (a.L || W) * (0.30 + r3 * 0.07) * (s === 'spring' ? 0.7 : 1), part = k % 7, rid = r4 < 0.3 ? P.r2 : P.r, gp = ++B.nG;
        if (s === 'winter') { B.frond(curve([x, Y, 1], [x + sg * L * 0.4, Y + 1, 4 + r2 * 3], [x + sg * L * 1.05, Y + 2, 0.8], 5), 4.4 * big, B.ramp('fol', r4 < 0.4 ? '#8a5c34' : '#74502f', r4 < 0.4 ? '#b0804c' : '#98683e'), part, { mat: M.STEM, gap: 2.2, from: 0.1, notch: 0.6, shape: v => 1 - v * 0.85 }); if (k % 2) B.chain([[x, Y, 0], [x + sg * 2, Y, H * 0.34 + r2 * 4]], 0.5, 0.45, P.bark, M.STEM, part); return; }
        const nk = [x + sg * 2, Y + 0.5, h * 0.80]; B.chain(curve([x, Y, 0], [x, Y, h * 0.5], nk, 4), 0.6, 0.5, s === 'autumn' ? P.bark : P.stem, M.STEM, part);
        for (const [dir, kk] of [[1, 1], [-1, 0.62]]) B.frond(curve(nk, [nk[0] + dir * sg * L * 0.42 * kk, Y + 1.5, h * 1.06], [nk[0] + dir * sg * L * kk, Y + 3 + r1 * 3, h * (s === 'autumn' ? 0.46 : 0.66)], 6), sp.p.wide * (0.5 + 0.5 * big) * kk * (s === 'spring' ? 0.7 : 1), rid, part, { gap: 2.2, sweep: 0.35, lw: 1.9, from: 0.02, notch: 0.66, droop: 0.12, gp, tone: k % 2 ? -1 : 0, ribRid: s === 'autumn' ? P.bark : P.stem, tilt: -dir * sg * 0.25, shape: v => 1.02 - v * 0.9 });
      });
      return { ms: [] };
    },
    /* a crown of fronds: ostrich fern (a tall vase) and bracken (a flat table on a stalk) */
    fern(B, sp, P, a) { fernCrown(B, sp, P, Object.assign({ x: 0, y: 0, k: 1 }, a)); return { ms: [] }; },
  };
  function curl(B, m, P, k) { const th = 0.5 + k * 1.0, p = [m.c[0] + Math.cos(th) * m.r[0] * 0.7, m.c[1] + 2, Math.max(1.5, m.c[2] + Math.sin(th) * m.r[2] * 0.7)]; B.stamp(p, pick(F.sedge, B.rs()), B.ramp('bark', '#8a5a3a'), m.part, { mat: M.STEM, zb: 1 }); }
  function fernCrown(B, sp, P, a) {
    const { W, H, x, y } = a, rnd = B.rnd, big = B.o.size, s = P.s, n = Math.max(5, Math.round(sp.p.fronds * (0.55 + 0.45 * big) * a.k)), hw = W / 2; B.crown = { c: [x, y, H * 0.4], r: [W * 0.55, W * 0.45, H * 0.7] };
    if (s === 'winter') {                                    // the sterile fronds are down and flat, the brown fertile ones stand
      const dry = B.ramp('fol', '#a07c48', '#c0a066'), br = B.ramp('bark', '#74502f');
      for (let k = 0; k < Math.round(n * 0.6); k++) { const th = (k + rnd() * 0.6) / (n * 0.6) * TAU, L = hw * (0.75 + rnd() * 0.3); B.frond(curve([x, y, 1.5], [x + Math.cos(th) * L * 0.5, y + Math.sin(th) * L * 0.4, 4.5], [x + Math.cos(th) * L, y + Math.sin(th) * L * 0.62, 0.8], 5), 3 * (0.6 + 0.4 * big), dry, k % 5, { mat: M.STEM, gap: 2.2, from: 0.15 }); }
      if (big > 0.5) for (let k = 0; k < Math.round(5 * a.k); k++) { const u = rnd() * 2 - 1, h = H * (0.42 + rnd() * 0.2), pts = curve([x + u * 2.5, y + rnd() * 2, 0], [x + u * 3, y, h * 0.6], [x + u * 6, y, h], 4); B.frond(pts, 1.8, br, 5 + k % 3, { mat: M.STEM, gap: 1.6, from: 0.35, sweep: 1.1, lw: 1.4 }); }
      return;
    }
    const up = s === 'spring' ? 0.62 : 1, order = []; for (let k = 0; k < n; k++) order.push((k + rnd() * 0.45) / n * TAU);
    order.forEach((th, k) => {
      const c = Math.cos(th), si = Math.sin(th), L = (0.86 + rnd() * 0.24), rx = hw * L * (s === 'spring' ? 0.62 : 1), front = si > 0.25, hh = H * up * (front ? 0.60 + rnd() * 0.12 : 0.92 + rnd() * 0.12), part = k % 7, gp = ++B.nG, rid = (s === 'autumn' ? rnd() < 0.3 : k % 4 === 1) ? P.r2 : P.r;
      const p0 = [x + c * 2, y + si * 1.4, 0.5], e = [x + c * rx, y + si * rx * 0.66, hh * (s === 'autumn' ? 0.34 : 0.60)], md = [x + c * rx * 0.40, y + si * rx * 0.3, hh * 1.32];
      B.frond(curve(p0, md, e, 8), sp.p.wide * (0.55 + 0.45 * big) * (s === 'spring' ? 0.7 : 1), rid, part, { gap: 2.2, sweep: 0.55, lw: 1.9, from: 0.14, droop: 0.10, gp, notch: 0.62, tone: k % 2 ? -1 : 0, ribRid: P.stem, tilt: -c * 0.3, shape: v => Math.pow(Math.sin(Math.PI * Math.min(1, 0.10 + v * 0.88)), 0.7) });
    });
    if (s === 'spring') for (let k = 0; k < Math.round(4 * a.k * (0.4 + 0.6 * big)); k++) { const u = rnd() * 2 - 1, h = H * (0.30 + rnd() * 0.2), p = [x + u * hw * 0.35, y + 2 + rnd() * 2, h]; B.seg([x + u * 3, y + 1, 0], p, 0.6, 0.5, P.stem, M.STEM, k); B.stamp([p[0], p[1], p[2] + 1], pick(GRAIN.round.S, rnd()), P.r, k, { zb: 1 }); }
  }

  // ---- herbs: one plant at a time, so a single and a drift are made of the same thing ---------------------------------------------------------
  /* a mound of leaves on the ground: a low body and leaf shapes laid over it */
  function mound(B, x, y, w, d, h, S, rA, rB, part, k) {
    const rnd = B.rnd, q = B.mass([x, y, h * 0.42], [w, d, h * 0.62], part, { rid: rB, core: 0.86, tone: 0 }), n = Math.max(3, Math.round(w * d * 0.11 * (k || 1))), gp = q.gp;
    for (let j = 0; j < n; j++) { const a = rnd() * TAU, r = Math.sqrt(rnd()) * 0.98, X = Math.cos(a) * r, Y = Math.sin(a) * r, z = h * (0.35 + 0.65 * Math.sqrt(Math.max(0, 1 - r * r))) * (0.8 + rnd() * 0.3); B.stamp([x + X * w, y + Y * d, z], pick(S, rnd()), rnd() < 0.26 ? rB : rA, part, { n: sNrm(X * 0.55 - 0.1, 0.25 + Y * 0.4, 0.85), gp, ng: 1, zb: 0.4 + rnd() }); }
    return q;
  }
  const rowsOf = (n, w, f) => { const out = []; for (let r = 0; r < n; r++) out.push(f(r, w)); return ST(out); };
  /* a flower spire drawn tier by tier: width by height, a lit left edge, a shaded right one, tiers set a pixel left and right */
  function spireRows(n, wide, rnd, tipShare) {
    const rows = [], phase = rnd() < 0.5 ? 0 : 1, W2 = wide + 2;
    for (let r = 0; r < n; r++) {                             // r = 0 is the tip
      const u = 1 - r / (n - 1), w = u > 0.93 ? 1 : u > 0.78 ? 2 : u > 0.5 ? Math.max(2, wide - 1) : wide, tier = Math.floor(r / 2) % 2 === phase, off = 1 + ((wide - w) >> 1) + (tier && w > 2 ? 1 : 0), row = Array(W2 + 1).fill('.');
      for (let x = 0; x < w; x++) row[off + x] = u > 1 - tipShare ? 'y' : x === 0 && w > 2 ? '+' : (x === w - 1 && w > 2) || (r % 4 === 3 && x >= w >> 1) ? '-' : 'o';
      rows.push(row.join(''));
    }
    return rows;
  }
  const leafPair = (B, cp, u, L, r, part, sg, w) => { const p = along(cp, u); B.blade([p, [p[0] + sg * L * 0.55, p[1] + 0.6, p[2] + L * 0.42], [p[0] + sg * L, p[1] + 0.9, p[2] + L * 0.22]], w || 1.8, 1, r, part, { mat: M.LEAF, n: sNrm(sg * 0.3 - 0.15, 0.35, 0.85) }); };
  function herbP(B, sp) {
    const P = phen(B, sp), s = P.s, D = { fireweed: ['#b8542c', '#dc8440'], goldenrod: ['#8a8c44', '#b0a852'], lupin: ['#8c8c4c', '#b0a45c'], daisy: ['#7c8a4a', '#a4a45c'], lace: ['#8f9450', '#b4a860'], iris: ['#a08c48', '#c8ac5c'], buttercup: ['#6c8c44', '#98a054'], marigold: ['#6f8440', '#9a9a50'], slipper: ['#8c8c40', '#b8a850'], bunchberry: ['#5f7a3c', '#8c9a50'] }[sp.p.kind];
    if (s === 'autumn') { P.r = B.ramp('fol', D[0], D[1]); P.r2 = B.ramp('fol', mix(D[0], sp.fol, 0.5), mix(D[1], sp.lit, 0.5)); }
    if (s === 'winter') { P.r = B.ramp('fol', '#8a8170', '#a89e89'); P.r2 = B.ramp('fol', '#7a7160', '#988d78'); }
    P.stem = s === 'winter' ? B.ramp('fol', '#807362', '#9a8d79') : s === 'autumn' ? B.ramp('fol', mix(D[0], '#7a5a3a', 0.4)) : B.ramp('fol', mix(sp.fol, sp.lit, 0.35), sp.lit);
    P.dry = B.ramp('bark', s === 'winter' ? '#766756' : '#97754a'); P.dead = s === 'winter';
    P.pet = B.ramp('petal', sp.morphs ? sp.morphs[(B.o.variant || 0) % 4] : sp.bloomC || '#e0e0d0');
    return P;
  }
  const HERB = {
    /* age 0 = in bud, 0.5 = full, 1 = gone to pods at the bottom */
    lupin(B, P, x, y, h, part, o) {
      const rnd = B.rnd, sp = byKey.Lupin, m = o.morph == null ? B.o.variant % 4 : o.morph, lean = (rnd() - 0.5) * 3, big = o.big || 1, age = o.age == null ? 0.4 + rnd() * 0.3 : o.age;
      const L = Math.max(6, Math.round(h * CE * 0.42 * big)), z0 = h - L / CE, w = h > 33 ? 5 : h > 22 ? 4 : 3, cp = curve([x, y, 0], [x + lean * 0.2, y, h * 0.5], [x + lean, y, h], 5), a = rnd(), b = rnd();
      if (P.s === 'spring') return;
      B.chain(curve([x, y, 0], [x + lean * 0.2, y, z0 * 0.5], [x + lean * 0.8, y, z0 + 2], 4), 0.5, 0.45, P.stem, M.STEM, part);
      if (!P.dead && o.leaf !== 0) for (const [u, sg] of [[0.20, -1], [0.34, 1], [0.48, -1]]) { const q = rnd(), k2 = rnd(); if (q < 0.25 && u > 0.4) continue; B.stamp([x + sg * (2.4 + k2 * 2.2), y + 2.6, h * (u + (q - 0.5) * 0.08)], pick(h > 24 && u < 0.4 ? F.star : F.starS, k2), q < 0.35 ? P.r2 : P.r, part, { n: sNrm(sg * 0.35 - 0.1, 0.3, 0.88), zb: 1, ng: 1 }); }
      if (P.s === 'summer') {
        const pet = B.ramp('petal', sp.morphs[m]), tip = B.ramp('petal', sp.morphTips[m]), rows = spireRows(L, w, rnd, age < 0.3 ? 0.45 : 0.22); if (age > 0.7) for (let r = 0; r < 3; r++) { const i = rows.length - 1 - r; rows[i] = rows[i].replace(/[o+\-]/g, (c, q) => (q + r) % 3 ? 'g' : '.'); }
        const st = ST(rows.map(r => r.replace(/g/g, '.'))); B.petal([x + lean * 0.9, y + 0.8, h - L / CE * 0.5], st, pet, part, { ridB: tip, n: sNrm(-0.35, 0.45, 0.72) });
      } else { const rows = []; for (let r = 0; r < Math.round(L * 0.9); r++) rows.push(r < 2 ? '.o..' : r % 3 === 0 ? 'oo..' : r % 3 === 1 ? '.oo.' : '.ooo'); B.stamp([x + lean * 0.9, y + 0.8, h - L / CE * 0.5], ST(b < 0.5 ? rows : flip(rows)), P.dry, part, { mat: M.STEM, zb: 1 }); }
    },
    fireweed(B, P, x, y, h, part, o) {
      const rnd = B.rnd, lean = (rnd() - 0.5) * 3, H0 = P.s === 'spring' ? h * 0.42 : h, cp = curve([x, y, 0], [x + lean * 0.2, y, H0 * 0.5], [x + lean, y, H0], 6), nL = Math.max(3, Math.round(H0 * 0.62 / 3.1)), b = rnd();
      B.chain(cp, 0.5, 0.45, P.dead ? P.stem : B.ramp('bark', '#a05a50'), M.STEM, part);
      if (!P.dead) for (let q = 0; q < nL; q++) leafPair(B, cp, 0.10 + q / nL * (P.s === 'spring' ? 0.85 : 0.52), (6 - q / nL * 2.4) * (0.6 + 0.4 * Math.min(1, h / 36)), q % 3 === 1 ? P.r2 : P.r, part, (q + part) % 2 ? 1 : -1, 1.9);
      else for (const u of [0.3, 0.48]) leafPair(B, cp, u, 3, P.r, part, u > 0.4 ? 1 : -1, 1.6);
      if (P.s === 'spring') { B.stamp(cp[6], pick(F.whirl, rnd()), P.r, part, { zb: 1 }); return; }
      const L = Math.max(6, Math.round(h * CE * 0.40)), top = [x + lean * 0.9, y + 0.8, h - L / CE * 0.46];
      if (P.s === 'summer') { const rows = []; for (let r = 0; r < L; r++) { const u = 1 - r / (L - 1), k = Math.floor(r / 2) % 2; rows.push(u > 0.86 ? '..y..' : u > 0.62 ? (k ? '.yy..' : '..yy.') : u > 0.34 ? (k ? '.+oo.' : '..oo-') : (k ? '+ooo.' : '.ooo-')); } B.petal(top, ST(b < 0.5 ? rows : rows.map(r => r.split('').reverse().join('').replace(/[+-]/g, c => c === '+' ? '-' : '+'))), P.pet, part, { ridB: B.ramp('petal', '#a03c74'), n: sNrm(-0.3, 0.45, 0.75) }); }
      else if (P.s === 'autumn') { const rows = []; for (let r = 0; r < L; r++) rows.push(['..+..', '.+oo.', '+ooo.', '.ooo-', '..oo-', '.+o..'][r % 6]); B.petal(top, ST(b < 0.5 ? rows : flip(rows)), B.ramp('petal', '#e6dcd0'), part); }
      else { const rows = []; for (let r = 0; r < L; r++) rows.push(['..o..', '..oo.', '..o.o', '.oo..', 'o.o..'][r % 5]); B.stamp(top, ST(rows), P.dry, part, { mat: M.STEM, zb: 1 }); }
    },
    goldenrod(B, P, x, y, h, part, o) {
      const rnd = B.rnd, sg = rnd() < 0.5 ? -1 : 1, lean = sg * (1 + rnd() * 2), H0 = P.s === 'spring' ? h * 0.42 : h, cp = curve([x, y, 0], [x + lean * 0.1, y, H0 * 0.6], [x + lean, y, H0 * 0.96], 6), nL = Math.max(3, Math.round(H0 * 0.66 / 2.9)), c = rnd();
      B.chain(cp, 0.5, 0.45, P.stem, M.STEM, part);
      if (!P.dead) for (let q = 0; q < nL; q++) leafPair(B, cp, 0.08 + q / nL * (P.s === 'spring' ? 0.86 : 0.60), 5.4 - q / nL * 2, q % 3 === 1 ? P.r2 : P.r, part, (q + part) % 2 ? 1 : -1, 1.8);
      if (P.s === 'spring') { B.stamp(cp[6], pick(F.whirl, rnd()), P.r, part, { zb: 1 }); return; }
      const big = h > 30, A = big ? [['......+o.', '....+ooo.', '..+ooo-..', '.+oooooo.', '+ooo-.+oo', 'oo-.+ooo-', '..+oooo-.', '.+oo-oo..', '.oo-.oo-.'], ['....+oo..', '..+oooo..', '+ooo-.+oo', 'oo-.+ooo-', '..+oooo..', '.+ooo-oo.', 'oo-..+oo-', '....+o-..']] : [['...+o.', '.+ooo.', '+oo-+o', 'o-+oo-', '.+ooo.', '..oo-.']];
      const rows = A[Math.floor(c * A.length)], S = ST(sg < 0 ? rows : flip(rows).map(r => r)), top = [x + lean * 1.1, y + 0.9, h - (big ? 3.4 : 2.6)];
      if (P.s === 'summer') B.petal(top, S, B.ramp('petal', '#aeb648'), part, { ridB: P.r }); else if (P.s === 'autumn') B.petal(top, S, P.pet, part, { n: sNrm(-0.3, 0.45, 0.8) }); else B.stamp(top, S, B.ramp('bark', '#93856f'), part, { mat: M.STEM, zb: 1 });
    },
    lace(B, P, x, y, h, part, o) {
      const rnd = B.rnd, lean = (rnd() - 0.5) * 4, cp = curve([x, y, 0], [x + lean * 0.2, y, h * 0.55], [x + lean, y, h], 6), side = rnd(), sg = rnd() < 0.5 ? -1 : 1, big = h > 28; if (P.s === 'spring') return;
      B.chain(cp, 0.5, 0.45, P.stem, M.STEM, part);
      const head = (p, S, SS) => { for (const d of [-1.6, 1.6]) B.seg([p[0], p[1], p[2] - 2.6], [p[0] + d, p[1], p[2] - 0.6], 0.45, 0.4, P.stem, M.STEM, part); if (P.s === 'summer') B.petal([p[0], p[1] + 0.8, p[2] + 0.6], S, P.pet, part, { n: sNrm(-0.1, 0.25, 0.96) }); else B.stamp([p[0], p[1] + 0.8, p[2] + 0.8], pick(F.nest, rnd()), P.dry, part, { mat: P.dead ? M.STEM : M.LEAF, zb: 1 }); };
      head([x + lean, y, h], big ? F.lace : F.laceS);
      if (side < 0.75 && big) { const p = along(cp, 0.58), e = [p[0] + sg * 5, p[1] + 0.6, h * 0.84]; B.chain(curve(p, [p[0] + sg * 3, p[1], p[2] + 2], e, 3), 0.45, 0.4, P.stem, M.STEM, part); head(e, F.laceS); }
      if (!P.dead) for (const u of [0.22, 0.42]) { const p = along(cp, u), s2 = u > 0.3 ? sg : -sg; B.frond(curve(p, [p[0] + s2 * 3, p[1] + 0.5, p[2] + 3], [p[0] + s2 * 7, p[1] + 1, p[2] + 1], 3), 1.9, P.r, part, { gap: 2, from: 0.2 }); }
    },
    laceS(B, P, x, y, h, part, o) { HERB.lace(B, P, x, y, Math.min(h, 27.9), part, o); },
    daisy(B, P, x, y, h, part, o) {
      const rnd = B.rnd, lean = (rnd() - 0.5) * 4, cp = curve([x, y, 0], [x + lean * 0.2, y, h * 0.55], [x + lean, y, h], 5), t = rnd(); if (P.s === 'spring') return;
      B.chain(cp, 0.5, 0.45, P.stem, M.STEM, part);
      if (!P.dead) for (const u of [0.24, 0.46]) leafPair(B, cp, u, 2.8, P.r, part, u > 0.3 ? 1 : -1, 1.7);
      if (P.s === 'summer') B.petal([x + lean, y + 0.8, h + 0.6], t < 0.24 ? F.discSide : F.disc, P.pet, part, { ridB: B.ramp('petal', byKey.OxeyeDaisy.eye), n: sNrm(-0.15, 0.4, 0.9) }); else B.stamp([x + lean, y + 0.6, h], pick(F.eye, t), P.dry, part, { mat: P.dead ? M.STEM : M.LEAF, zb: 1 });
    },
    iris(B, P, x, y, h, part, o) {
      const rnd = B.rnd, n = o.n || 7, H0 = P.s === 'spring' ? h * 0.62 : P.dead ? h * 0.62 : h;
      for (let f = 0; f < n; f++) { const u = n > 1 ? f / (n - 1) * 2 - 1 : 0, yo = [0, 3.2, 1.2, 4.4, 0.4, 2.4][f % 6], L = H0 * (0.94 - 0.22 * Math.abs(u) - rnd() * 0.16), e = [x + u * (5 + L * 0.13) + (rnd() - 0.5) * 2, y + (f % 2 ? 1.6 : -0.6), L * (P.dead ? 0.7 : 1)], fold = P.s === 'autumn' || P.dead ? rnd() < 0.5 : rnd() < 0.18;
        const pts = fold ? curve([x + u * 3, y + yo, 0], [x + u * 5, y + yo, L * 1.25], [e[0] + u * 5 + 2, e[1] + 1, L * 0.55], 6) : curve([x + u * 3, y + yo, 0], [x + u * 4, y + yo, L * 0.6], e, 5); B.blade(pts, 2.6, 1, f % 3 === 1 ? P.r2 : P.r, part, { mat: P.dead ? M.STEM : M.BLADE, tone: f % 2 ? -1 : 0, n: sNrm(u * 0.5 - 0.25, 0.6, 0.55) }); }
      const fl = o.fl == null ? 2 : o.fl; if (P.s === 'spring') return;
      for (let j = 0; j < fl; j++) { const X = x + (j - (fl - 1) / 2) * 6 + (rnd() - 0.5) * 2, hh = h * (1.0 - j * 0.12), c = rnd(); B.chain([[x + (X - x) * 0.3, y + 1, 0], [X, y + 1, hh]], 0.5, 0.45, P.stem, M.STEM, part);
        if (P.s === 'summer') { B.petal([X, y + 2, hh + 0.6], F.iris, P.pet, part, { ridB: B.ramp('petal', byKey.BlueFlag.eye) }); if (c < 0.6) B.petal([X + 2.6, y + 1.6, hh - 5], F.irisbud, B.ramp('petal', '#4c54a4'), part); } else B.stamp([X, y + 1.8, hh], pick(F.pod, c), P.dry, part, { mat: P.dead ? M.STEM : M.LEAF, zb: 1 }); }
    },
    buttercup(B, P, x, y, h, part, o) {
      const rnd = B.rnd, lean = (rnd() - 0.5) * 5, cp = curve([x, y, 0], [x + lean * 0.3, y, h * 0.6], [x + lean, y, h], 4), sg = rnd() < 0.5 ? -1 : 1, t = rnd(); if (P.s === 'spring') return;
      B.chain(cp, 0.5, 0.4, P.stem, M.STEM, part); const p = along(cp, 0.55), e = [p[0] + sg * 3.4, p[1] + 0.4, h * 0.80]; B.seg(p, e, 0.45, 0.4, P.stem, M.STEM, part);
      if (P.s === 'summer') { B.petal([x + lean, y + 0.6, h + 0.6], F.cup, P.pet, part, { n: sNrm(-0.1, 0.2, 0.96) }); if (t < 0.7) B.petal([e[0], e[1] + 0.6, e[2] + 0.6], F.cup, P.pet, part, { n: sNrm(-0.1, 0.2, 0.96) }); } else if (t < 0.6) B.stamp([x + lean, y + 0.6, h], pick(F.eye, t), P.dry, part, { mat: P.dead ? M.STEM : M.LEAF, zb: 1 });
    },
  };
  /* the plants of the flower species drawn as one site: a clump, wide at the foot, stems of mixed heights */
  function herbSpots(B, n, w, d) { const out = [], rnd = B.rnd; for (let k = 0; k < n; k++) { let b = null; for (let t = 0; t < 9; t++) { const x = (rnd() * 2 - 1) * w, y = (rnd() * 2 - 1) * d * Math.sqrt(1 - (x / w) * (x / w) * 0.7); let m = 9e9; for (const o of out) m = Math.min(m, Math.hypot(o[0] - x, (o[1] - y) * 1.3)); if (!b || m > b[2]) b = [x, y, m]; } out.push(b); } return out.sort((p, q) => p[1] - q[1]); }
  /* bunchberry: whorls of leaves laid edge to edge, white flowers in early summer, red berries on reddening leaves */
  function bunch(B, sp, P, x, w, d, n) {
    const rnd = B.rnd, s = P.s, seed = B.o.stage === 'seedling', H = B.H, red = B.ramp('fruit', '#cc2e26'), wine = B.ramp('fol', s === 'winter' ? '#6c4448' : '#8a3c40', s === 'winter' ? '#8c6058' : '#b8605a'), ctr = B.ramp('petal', '#a8b060');
    herbSpots(B, n, w * 0.9, d).forEach((p, j) => {
      const h = H * (0.55 + 0.45 * ((j * 0.618) % 1)), a = rnd(), b = rnd(), rid = s === 'winter' ? (j % 3 ? wine : P.r2) : s === 'autumn' && a < 0.45 ? wine : j % 4 === 1 ? P.r2 : P.r; if (P.dead && j % 3 === 2) return;
      B.stamp([p[0] + x, p[1], h], pick(F.whorlL, b), rid, j % 7, { n: sNrm((p[0] / w) * 0.4 - 0.1, 0.3, 0.88), gp: j + 1, ng: 1, tone: j % 2 && !P.dead ? -1 : 0, mat: P.dead ? M.STEM : M.LEAF });
      if (seed) return; if (s === 'summer' && j % 5 < 2) B.petal([p[0] + x, p[1] + 1, h + 1.6], F.dogw, P.pet, j % 7, { n: UPN, ridB: ctr, zb: 2 }); else if (s === 'autumn' && j % 5 < 2) B.berry([p[0] + x, p[1] + 1, h + 1.6], F.berries, red, j % 7, { zb: 2 });
    });
  }
  function herb(B, sp) {
    const P = herbP(B, sp), { H, W } = B, st = B.o.stage, rnd = B.rnd, k = sp.p.kind, s = P.s, big = B.o.size, seed = st === 'seedling';
    const leafH = s === 'spring' ? 0.8 : 1;
    if (k === 'lupin') { const w = W * (seed ? 0.30 : 0.42), mh = H * (seed ? 0.42 : 0.30) * leafH; if (!P.dead) { mound(B, 0, 0, w, w * 0.6, mh, big > 0.6 ? F.star : F.starS, P.r, P.r2, 0); if (!seed) mound(B, -w * 0.5, 2, w * 0.55, w * 0.4, mh * 0.8, F.starS, P.r, P.r2, 1); } else for (let j = 0; j < (seed ? 0 : 5); j++) { const a = rnd() * TAU; B.blade(bladePts([Math.cos(a) * 3, Math.sin(a) * 2, 0.4], a, 7 * big, 0.5, 0.5, 0, 3), 2, 1, P.r, j, { mat: M.STEM }); }
      if (!seed) herbSpots(B, st === 'young' ? 3 : 7, w * 0.92, 5).forEach((p, j) => HERB.lupin(B, P, p[0], p[1], H * (0.70 + 0.34 * ((j * 0.618 + rnd() * 0.3) % 1)), 2 + j, { age: rnd() })); }
    else if (k === 'slipper') { const n = st === 'mature' ? 2 : 1; if (P.dead) { for (let j = 0; j < n && !seed; j++) { const x = (j - (n - 1) / 2) * 8; B.chain([[x, 0, 0], [x + 1, 0, H * 0.7]], 0.55, 0.5, P.dry, M.STEM, j); B.stamp([x + 1, 0.4, H * 0.72], pick(F.pod, rnd()), P.dry, j, { mat: M.STEM }); B.stamp([x - 2, 1.5, 0.8], pick(F.padS, rnd()), P.r, j, { mat: M.STEM }); } return; }
      for (let j = 0; j < n; j++) { const x = (j - (n - 1) / 2) * 9, y = j * 3, h = H * (j ? 0.84 : 1.0); for (const sg of [-1, 1]) B.stamp([x + sg * (seed ? 2.6 : 4), y + 1, 1.6], seed ? pick(F.padS, 0.1) : F.pleat, sg < 0 ? P.r : P.r2, j, { n: sNrm(sg * 0.25 - 0.1, 0.3, 0.92), gp: sg + 2 }); if (seed) continue; if (s === 'spring') { const cp = curve([x, y, 0], [x, y, h * 0.7], [x + 1.4, y, h], 5); B.chain(cp, 0.6, 0.5, P.stem, M.STEM, j); B.petal([x + 1.6, y + 1.2, h - 3.2], F.slipper, P.pet, j); B.petal([x + 1.6, y + 0.6, h - 0.4], F.sepals, B.ramp('fol', '#8a5a48', '#a87858'), j, { mat: M.LEAF }); } else { B.chain([[x, y, 0], [x + 1, y, h * 0.8]], 0.55, 0.5, P.stem, M.STEM, j); B.stamp([x + 1, y + 0.4, h * 0.82], pick(F.pod, rnd()), s === 'autumn' ? P.dry : P.r, j, {}); } } }
    else if (k === 'fireweed' || k === 'goldenrod') { const n = seed ? 2 : st === 'young' ? 5 : 8, w = W * (seed ? 0.2 : 0.42); if (P.dead && seed) return; herbSpots(B, n, w, seed ? 2 : 6).forEach((p, j) => HERB[k](B, seed ? Object.assign({}, P, { s: 'spring' }) : P, p[0], p[1], seed ? H * 1.6 : H * (0.66 + 0.36 * ((j * 0.618 + rnd() * 0.3) % 1)), j, {})); }
    else if (k === 'lace') { const w = W * (seed ? 0.3 : 0.36); if (P.dead && seed) return; if (!P.dead) for (let j = 0; j < (seed ? 6 : 10); j++) { const a = (j + rnd() * 0.5) / (seed ? 6 : 10) * TAU, L = (seed ? 6 : 9) * (0.8 + rnd() * 0.4); B.frond(curve([Math.cos(a) * 2, Math.sin(a) * 1.4, 0.5], [Math.cos(a) * L * 0.5, Math.sin(a) * L * 0.35, L * 0.75], [Math.cos(a) * L, Math.sin(a) * L * 0.62, L * 0.28], 4), 2.6, j % 3 ? P.r : P.r2, 0, { gap: 2, from: 0.2, gp: j + 1 }); }
      if (!seed) herbSpots(B, st === 'young' ? 2 : 5, w, 5).forEach((p, j) => HERB.lace(B, P, p[0], p[1], H * (0.66 + 0.34 * ((j * 0.618 + rnd() * 0.3) % 1)), 1 + j, {})); }
    else if (k === 'daisy') { const w = W * (seed ? 0.3 : 0.44); mound(B, 0, 0, w, w * 0.62, H * (P.dead ? 0.10 : 0.18) + 1.4, P.dead ? GRAIN.small.S : GRAIN.lance.S, P.r, P.r2, 0, 1.5); if (!seed) herbSpots(B, st === 'young' ? 5 : 10, w * 0.95, 6).forEach((p, j) => { if (P.dead && j % 2) return; HERB.daisy(B, P, p[0], p[1], H * (0.56 + 0.44 * ((j * 0.618 + rnd() * 0.3) % 1)) * (P.dead ? 0.8 : 1), 1 + j, {}); }); }
    else if (k === 'iris') { if (P.dead && seed) return; const n = seed ? 1 : st === 'young' ? 2 : 3; for (let j = 0; j < n; j++) HERB.iris(B, P, (j - (n - 1) / 2) * W * 0.26, (j % 2) * 4 - 2, H * (0.86 + 0.14 * rnd()), j, { n: seed ? 4 : 6, fl: seed ? 0 : j === 1 || n < 3 ? 1 : 1 }); }
    else if (k === 'buttercup') { const w = W * (seed ? 0.32 : 0.44); mound(B, 0, 0, w, w * 0.55, H * (P.dead ? 0.14 : 0.28) + 1.2, big > 0.6 ? F.padS : GRAIN.round.S, P.r, P.r2, 0, 1.2); if (P.dead && seed) return; const cl = B.ramp('petal', sp.clover); if (!seed) { herbSpots(B, st === 'young' ? 6 : 11, w * 0.98, 6).forEach((p, j) => { if (P.dead && j % 2) return; HERB.buttercup(B, P, p[0], p[1], H * (0.58 + 0.42 * ((j * 0.618 + rnd() * 0.3) % 1)) * (P.dead ? 0.8 : 1), 1 + j, {}); }); if (s === 'summer') for (let j = 0; j < 4; j++) B.petal([(rnd() * 2 - 1) * w, 4 + rnd() * 3, H * 0.32], F.clover, cl, 0); } }
    else if (k === 'bunchberry') bunch(B, sp, P, 0, W * (seed ? 0.34 : 0.48), W * (seed ? 0.136 : 0.19), seed ? 5 : st === 'young' ? 13 : 26);
    else if (k === 'marigold') { const w = W * (seed ? 0.34 : 0.46), h = H * (P.dead ? 0.35 : 0.72); mound(B, 0, 0, w, w * 0.6, h, seed ? F.padS : F.pad, P.r, P.r2, 0, 0.8); if (!seed) mound(B, w * 0.4, 3, w * 0.5, w * 0.36, h * 0.8, F.padS, P.r, P.r2, 1, 0.9); if (s === 'spring' && !seed) for (const p of herbSpots(B, st === 'young' ? 5 : 9, w * 0.9, w * 0.45)) { B.petal([p[0], p[1] + 1, h * (0.8 + rnd() * 0.35)], F.cup, P.pet, 2, { n: UPN, zb: 2 }); } }
  }

  // ---- grass: locks of blades from a wide crown ------------------------------------------------------------------------------------------------------
  /* the ramps of a grass: foot (shaded), body, second body, tip, dry */
  function grassP(B, sp, cast) {
    if (cast) sp = Object.assign({}, sp, cast); const s = B.o.season, P = { s, dead: s === 'winter' }, fol = s === 'spring' ? sp.spr : s === 'summer' ? sp.fol : s === 'autumn' ? sp.fall : '#87847e', lit = s === 'spring' ? mix(sp.spr, '#d8e08c', 0.15) : s === 'summer' ? sp.lit : s === 'autumn' ? sp.fallLit : '#a4a29e';
    const green = s === 'autumn' ? mix(sp.fall, sp.fol, 0.66) : s === 'winter' ? '#7e776c' : mix(fol, lit, 0.5);
    P.r = B.ramp('fol', fol, lit); P.r2 = B.ramp('fol', green, mix(green, lit, 0.6)); /* in autumn the foot of the stand is still green, so it cannot be taken for winter straw */
    P.foot = s === 'autumn' ? B.ramp('fol', mix(sp.fol, '#2f5236', 0.25), mix(sp.fol, sp.lit, 0.45)) : B.ramp('fol', mix(fol, s === 'winter' ? '#6a6258' : '#2f5236', 0.42), fol); P.tip = B.ramp('fol', mix(fol, lit, 0.7), mix(lit, s === 'winter' ? '#cfc9bf' : s === 'summer' ? '#b4cc7c' : '#e8e09a', 0.16));
    P.stem = B.ramp('fol', s === 'summer' ? mix(lit, '#c8b070', 0.3) : s === 'spring' ? lit : s === 'autumn' ? mix(lit, '#a07840', 0.25) : '#82796b', s === 'winter' ? '#a1998a' : null);
    P.head = B.ramp('fol', s === 'summer' ? sp.head : s === 'autumn' ? mix(sp.head, '#a88c58', 0.50) : '#7d7262', s === 'summer' ? mix(sp.head, '#e8dcb0', 0.12) : null);
    return P;
  }
  /* one lock: a strap that starts dark in the crown and ends pale.  lean = how far the tip goes sideways, over its length */
  function lock(B, P, x, y, len, lean, dy, w, part, o) {
    o = o || {}; const top = Math.max(1.5, len * Math.sqrt(Math.max(0.12, 1 - lean * lean * 0.7))), bend = o.bend == null ? 0.35 : o.bend, e = [x + lean * len, y + dy * len * 0.5, top * (1 - Math.abs(lean) * bend * 0.6)], md = [x + lean * len * 0.22, y + dy * len * 0.1, top * 0.72], n = Math.max(3, Math.min(6, Math.round(len / 5))), pts = curve([x, y, 0], md, e, n);
    const foot = o.foot == null ? 0.26 : o.foot, tip = o.tip == null ? 0.72 : o.tip, body = o.second ? P.r2 : P.r;
    B.blade(pts, w, 1, (q, m) => (q + 0.5) / m < foot ? P.foot : (q + 0.5) / m > tip ? P.tip : body, part, { mat: o.mat == null ? M.BLADE : o.mat, n: o.n || sNrm(lean * 0.7 - 0.2, 0.45 + dy * 0.3, 0.72), tone: o.tone || 0 });
    return pts;
  }
  function culm(B, P, kind, x, y, h, lean, part) {
    const rnd = B.rnd, top = [x + lean * h, y + 0.5, h], cp = curve([x, y, 0], [x + lean * h * 0.15, y, h * 0.55], top, 4), mat = P.dead ? M.STEM : M.BLADE; B.chain(cp, 0.5, 0.45, P.stem, M.STEM, part);
    if (P.s === 'spring') return; const st = (S, dz, dx) => B.stamp([top[0] + (dx || 0), top[1] + 0.6, top[2] - dz], pick(S, rnd()), P.head, part, { mat, zb: 1, n: sNrm(-0.3, 0.5, 0.75), ng: 1, out: 2.5 });
    if (kind === 'panicle') st(F.panicle, 1.5); else if (kind === 'timothy') st(F.timothy, 2.4); else if (kind === 'rush') { const p = along(cp, 0.76); B.stamp([p[0] + (lean < 0 ? -1.4 : 1.4), p[1] + 1, p[2]], pick(F.rush, rnd()), P.head, part, { mat, zb: 1 }); } else if (kind === 'sedge') { st(F.sedge, 1.2); const p = along(cp, 0.78); B.stamp([p[0] + (lean < 0 ? -1.6 : 1.6), p[1] + 0.8, p[2]], pick(F.sedge, rnd()), P.head, part, { mat, zb: 1 }); }
  }
  const TUFT = {
    panicle: { rad: 0.34, n: 34, w: 2.0, lean: 0.62, len: [0.52, 0.86], bend: 0.7, culms: 5 },
    timothy: { rad: 0.32, n: 30, w: 2.2, lean: 0.50, len: [0.44, 0.74], bend: 0.7, culms: 7 },
    rush: { rad: 0.30, n: 40, w: 1.7, lean: 0.34, len: [0.62, 1.0], bend: 0.12, culms: 7 },
    sedge: { rad: 0.28, n: 40, w: 2.0, lean: 0.74, len: [0.62, 1.0], bend: 0.95, culms: 5, mound: 0.16 },
  };
  function tuft(B, sp, P, x, y, W, H, k) {
    const T = TUFT[sp.p.kind], rnd = B.rnd, rad = W * T.rad, hK = P.s === 'spring' ? 0.66 : P.dead ? 0.68 : 1, n = Math.max(9, Math.round(T.n * (0.35 + 0.65 * B.o.size) * (k || 1))), spots = [];
    if (T.mound) { const q = B.mass([x, y, H * T.mound * 0.4], [rad * 1.15, rad * 0.8, H * T.mound * 0.7], 0, { rid: P.foot, mat: M.BLADE, core: 1, tone: -1 }); B.lay(q, 'wand', P.foot, { mat: M.BLADE, jag: 0.1 }); }
    for (let j = 0; j < n; j++) { const a = rnd() * TAU, r = Math.sqrt((j + rnd()) / n); spots.push([Math.cos(a) * r, Math.sin(a) * r, rnd(), rnd(), rnd(), j]); }
    spots.sort((p, q) => p[1] - q[1]).forEach(p => {
      const u = p[0], len = H * hK * lerp(T.len[0], T.len[1], p[2]) * (1 - 0.30 * Math.abs(u)) * (p[1] > 0.3 ? 0.80 : 1), lean = u * T.lean + (p[3] - 0.5) * 0.34, dead = P.dead && p[4] < 0.62;
      lock(B, P, x + u * rad, y + p[1] * rad * 0.62, len, clamp(lean, -0.95, 0.95) * (P.dead ? 1.2 : 1), p[1] * 0.6, T.w * (0.8 + 0.2 * B.o.size), p[5] % 7, { bend: T.bend * (P.dead ? 1.5 : 1), second: p[4] < 0.34, mat: dead ? M.STEM : M.BLADE, foot: 0.24 });
    });
    if (B.o.stage === 'seedling') return; const nc = Math.round(T.culms * (B.o.size > 0.8 ? 1 : 0.6) * (k || 1));
    for (let j = 0; j < nc; j++) { const u = nc > 1 ? (j / (nc - 1) * 2 - 1) * 0.8 : 0, a = rnd(), b = rnd(); if (P.dead && j % 3 === 2) continue; culm(B, P, sp.p.kind, x + u * rad * 0.8, y + (a - 0.5) * 3, H * (0.70 + a * 0.34) * (P.s === 'spring' ? 0.62 : P.dead ? 0.82 : 1), u * T.lean * 0.42 + (b - 0.5) * 0.10, 7 + j % 5); }
  }
  /* standing grass over a footprint: rows of locks, the ends thin and low, the tops moving in soft waves.  The lean and the tone
     come in patches a hand or two wide, so the meadow is combed and not hatched */
  function meadow(B, sp, P, o) {
    const { w, d, h } = o, rnd = B.rnd, hw = w / 2, hd = d / 2, sd = (B.sd & 1023) + 7, cx = o.cx || 0, cy = o.cy || 0, skew = o.skew || 0, bow = o.bow || 0, tilt = o.tilt || 0, sx = o.sx || 2.3, sy = o.sy || 2.5, hK = P.s === 'spring' ? 0.70 : P.dead ? 0.60 : 1, kind = sp.p.kind, spots = [];
    const inside = (x, y) => { const u = (x - cx) / hw, v = (y - u * skew - bow * (u * u - 0.35)) / hd, e = Math.pow(Math.abs(u), 3) + Math.pow(Math.abs(v), 2.4); return 1 - e + (vnoise(x / 6 + sd, y / 5 + 9, 3) - 0.5) * 0.7 + (o.rough ? (vnoise(x / 13 + sd + 4, y / 8 + 2, 5) - 0.60) * o.rough : 0); };
    const fade = o.fade;
    for (let y = -hd - Math.abs(skew) - Math.abs(bow) - 2; y <= hd + Math.abs(skew) + Math.abs(bow) + 2; y += sy) for (let x = cx - hw - 3; x <= cx + hw + 3; x += sx) {
      const X = x + (rnd() - 0.5) * sx * 1.3, Y = y + (rnd() - 0.5) * sy, a = rnd(), b = rnd(), c = rnd(), f = inside(X, Y); if (f <= 0) continue;
      /* the rim is broken grass, never a clean edge: a piece must not show its own outline when the next one wears another tint */
      if (o.rough && f < 0.42 && vnoise(X / 4.5 + sd + 60, Y / 4 + 3, 51) * 0.85 + rnd() * 0.15 > 0.30 + f * 1.4) continue;
      /* an edge piece thins out toward one side: s = 0 where it leans on the meadow, 1 where the ground is bare */
      const s = fade ? clamp(0.5 + 0.5 * (fade[0] * (X - cx) / hw + fade[1] * Y / hd), 0, 1) : 0, broken = vnoise(X / 6 + sd + 9, Y / 5 + 2, 41); if (fade && broken * 0.8 + a * 0.2 < 0.16 + s * 0.62) continue;
      const wave = vnoise(X / 10 + sd, Y / 8, 11), fine = vnoise(X / 4 + 5, Y / 4 + sd, 13), len = h * hK * (0.62 + 0.42 * wave + 0.16 * (fine - 0.5) + (a - 0.5) * 0.16) * Math.min(1, 0.62 + f * 1.1) * (1 + tilt * clamp((X - cx) / hw, -1, 1)) * (1 - 0.55 * s), comb = (vnoise(X / 17 + sd, Y / 13 + 3, 21) - 0.5) * 1.5 + 0.12;
      const t = vnoise(X / 9 + 31, Y / 7 + sd, 23);
      if (P.dead) {                                             /* winter: the grass is beaten down; what is left stands in loose groups.  Two looks of the four are nearly buried, so a field has clear snow a metre or two wide */
        const up = vnoise(X / 7 + sd + 50, Y / 5 + 7, 31) * 0.75 + c * 0.25;
        const buried = B.o.variant & 1; if (up < (buried ? 0.82 : 0.63)) { if (up > (buried ? 0.19 : 0.30) || a > 0.45) continue; const sg = comb > 0.12 ? 1 : -1, L = 4 + a * 5; spots.push([X, Y + cy]); B.blade(curve([X, Y + cy, 0.6], [X + sg * L * 0.5, Y + cy + (b - 0.5) * 2, 2.2], [X + sg * L, Y + cy + (b - 0.5) * 4, 0.8], 3), 2, 1, () => t < 0.5 ? P.r2 : P.r, spots.length % 7, { mat: M.BLADE, n: UPN }); continue; }
      }
      spots.push([X, Y + cy]); lock(B, P, X, Y + cy, len, clamp(comb + (b - 0.5) * 0.5, -0.8, 0.8) * (o.lean || 0.62) * (P.dead ? 1.2 : 1), (a - 0.5) * 0.5, 1.9 + (c < 0.3 ? 0.6 : 0), spots.length % 7, { bend: 0.6 * (P.dead ? 1.3 : 1), second: t < 0.44, foot: o.foot != null ? o.foot : P.s === 'autumn' ? 0.48 : 0.30, tip: 0.70 + (t - 0.5) * 0.3, mat: P.dead ? M.STEM : M.BLADE, n: sNrm(comb * 0.55 - 0.18, 0.42 + (wave - 0.5) * 0.8, 0.72) });
    }
    /* seed heads in loose groups, never in a row */
    const nh = P.s === 'spring' ? 0 : Math.round((o.heads || 0) * (P.dead ? B.o.variant & 1 ? 0.12 : 0.35 : 1));
    for (let j = 0, t = 0; j < nh && t < nh * 8 && spots.length; t++) { const p = spots[Math.floor(rnd() * spots.length)], a = rnd(), b = rnd(), g = vnoise(p[0] / 13 + 3, p[1] / 9 + sd, 27); if (g < 0.42 || Math.abs(p[0] - cx) > hw * 0.86) continue; j++; culm(B, P, o.head || kind, p[0], p[1], (o.hh || h) * (P.dead ? 0.86 : 1) * (0.98 + a * 0.26), (b - 0.5) * 0.24 + 0.05, 7 + j % 5); }
    return spots;
  }

  // ---- the habits ------------------------------------------------------------------------------------------------------------------------------------------------
  const HABITS = {
    woody(B, sp) { const P = phen(B, sp), a = Object.assign({ W: B.W, H: B.H }, sp.p), f = FORMS[sp.p.form] || bush, b = f(B, sp, P, a), size = B.o.size; if (BEARS[sp.key] && B.o.stage !== 'seedling') BEARS[sp.key](B, P, b, 0.35 + 0.65 * size * size); },
    herb,
    grass(B, sp) { const P = grassP(B, sp); tuft(B, sp, P, 0, 0, B.W, B.H, 1); },
  };

  // ---- group pieces: plants that grew together, full-grown ----------------------------------------------------------------------------------------------------------
  /* A piece is named after its main species.  w = widths of the four variants, m; x = how far each sits off its root, m; d = depth, m.
     The root is on the FRONT foot line, so nothing of the piece stands below its root and the game's snow line and wind read
     true heights.  Every edge is ragged and low, so pieces laid over each other show no seam. */
  const part0 = (B) => { B.part += 8; };
  function thicket(B, sp, w, x0, d, o) {
    const P = phen(B, sp), W0 = sp.w * (o.cw || 1), step = W0 * (o.step || 0.56), n = Math.max(2, Math.round((w - W0) / step) + 1), form = FORMS[sp.p.form] || bush, all = [], rnd = B.rnd, hs = o.hs[B.o.variant];
    for (let j = 0; j < n; j++) { const x = x0 + (n > 1 ? (j / (n - 1) - 0.5) * (w - W0 * 0.92) : 0) + (rnd() - 0.5) * 5, y = ((j + B.o.variant) % 2 ? 0.26 : -0.24) * d + (rnd() - 0.5) * 3, k = hs[j % hs.length]; all.push(form(B, sp, P, Object.assign({}, sp.p, { x, y, W: W0 * (0.90 + rnd() * 0.16), H: sp.h * k, stems: Math.max(3, Math.round(sp.p.stems * 0.7)) }))); }
    for (let j = 0; j < n - 1 + (o.skirt || 0); j++) { const x = x0 + ((j + 0.5 + (rnd() - 0.5) * 0.5) / (n - 1 + (o.skirt || 0)) - 0.5) * (w - W0 * 0.3), k = o.low || 0.5; all.push(form(B, sp, P, Object.assign({}, sp.p, { x, y: d * (0.34 + rnd() * 0.12), W: W0 * (0.58 + rnd() * 0.14), H: sp.h * k * (0.8 + rnd() * 0.35), R: Math.min(0.6, sp.p.R * 1.2), stems: 3, arcs: 2, twigs: 0.4, stemR: Math.min(0.6, sp.p.stemR || 0.6) }))); }
    const ms = [].concat(...all.map(b => b.ms)); if (BEARS[sp.key]) BEARS[sp.key](B, P, { ms }, w / sp.w * (o.bears || 0.9));
  }
  const G = (key, name, w, x, d, build, o) => { const [main, piece] = key.split('.'); return Object.assign({ key, main, piece, name, w, x, d, build }, o); };
  const drift = (B, sp, g, n, fn, leaf) => {                // stems over a leafy floor: closer in the middle, looser and lower at the ends
    const v = B.o.variant, w = g.w[v] * PPU, x0 = g.x[v] * PPU, d = g.d * PPU, P = herbP(B, sp); leaf(P, w, x0, d);
    herbSpots(B, n[v], w * 0.46, d * 0.44).forEach((p, j) => { const u = Math.abs(p[0]) / (w * 0.46), k = 1 - 0.36 * u * u; if (P.dead && (j * 0.381966 + 0.1) % 1 < 0.38) return; fn(P, p[0] + x0, p[1], k * (0.62 + 0.40 * ((j * 0.618034 + B.rnd() * 0.25) % 1)) * (1 - 0.14 * p[1] / (d * 0.44)), j, u); });
  };
  const floor = (B, P, w, x0, d, h, S, step, k) => { const n = Math.max(2, Math.round(w / step)); for (let j = 0; j < n; j++) { const u = (j + 0.5) / n * 2 - 1, y = ((j * 0.618 + B.rnd() * 0.3) % 1 - 0.5) * d * 0.66; mound(B, x0 + u * w * 0.42 + (B.rnd() - 0.5) * 4, y, step * (0.72 + B.rnd() * 0.3), d * (0.26 + B.rnd() * 0.10), h * (1 - 0.35 * u * u) * (0.8 + B.rnd() * 0.35), S, P.r, P.r2, j % 7, k); } };
  /* the three heights are three greens, and in autumn three stages of drying: short stays greenish, tall goes tawny */
  const LOW = { fol: '#3e5f36', lit: '#57743d', fall: '#626a38', fallLit: '#7e8249' }, HIGH = { fol: '#385231', lit: '#4f683a', fall: '#6c5835', fallLit: '#8c7447' };
  /* how a meadow piece lies: slanted, bowed, and higher at one end; no two looks the same */
  const LIE = [{ skew: 9, bow: 0, tilt: 0.16 }, { skew: -5, bow: 9, tilt: -0.14 }, { skew: -10, bow: -3, tilt: 0.20 }, { skew: 4, bow: -10, tilt: -0.20 }];
  const RIM = [{ skew: 6, bow: 0 }, { skew: -4, bow: 7 }, { skew: -7, bow: -3 }, { skew: 3, bow: -8 }];
  /* the low grass of a meadow piece spills a hand or two over its root line, toward the viewer.  The game lays its rows further
     apart than a piece is deep, and without the spill every row shows a foot line and stands like a hedge.  A person in front of
     the root is drawn over the spill, so it hides nobody.  Standing grass comes up out of the same low grass. */
  const SPILL = 0.36 * PPU;
  const low = (B, sp, w, x, d, o) => { const wt = B.o.season === 'winter', f = wt ? 0 : SPILL; return meadow(B, sp, grassP(B, sp, LOW), Object.assign({ w, cx: x, d: d + f, cy: f / 2, h: 9.5, heads: 0, rough: wt ? 0 : 0.9 }, o)); };
  function stand(B, sp, cast, w, x, d, o) {
    const wt = B.o.season === 'winter', core = o.core * PPU * (wt ? 1.16 : 1); if (!wt) low(B, sp, w, x, d, { h: 7.5, ...LIE[(B.o.variant + 2) % 4], tilt: 0 });
    return meadow(B, sp, grassP(B, sp, cast), Object.assign({ w: wt ? w : w * 0.94, cx: x, d: core, cy: d / 2 - core / 2, rough: wt ? 0 : 0.7 }, o));
  }
  const rim = (B, sp, w, x, d, fx, fy) => meadow(B, sp, grassP(B, sp, LOW), { w, cx: x, d, h: 9, heads: 0, fade: [fx, fy], ...RIM[(B.o.variant + (fx ? 1 : 0) + (fx + fy > 0 ? 2 : 0)) % 4], tilt: 0 });
  const GROUPS = [
    G('SpeckledAlder.thicket', 'Alder thicket', [2.3, 3.5, 2.7, 3.1], [-0.25, 0, 0.38, -0.44], 1.1, (B, sp, w, x, d) => thicket(B, sp, w, x, d, { hs: [[0.80, 1.0, 0.7], [0.72, 0.94, 0.82, 1.0], [1.0, 0.74, 0.90], [0.86, 0.66, 1.0, 0.78]], low: 0.42, bears: 0.8 })),
    G('RedOsierDogwood.thicket', 'Dogwood thicket', [2.0, 3.5, 2.4, 2.9], [0.19, -0.13, -0.31, 0.44], 1.0, (B, sp, w, x, d) => thicket(B, sp, w, x, d, { hs: [[0.8, 1.0], [0.84, 1.0, 0.76, 0.92], [1.0, 0.78, 0.88], [0.72, 0.96, 0.84]], low: 0.55 })),
    G('WildRose.thicket', 'Wild rose thicket', [1.8, 3.2, 2.2, 2.7], [0.06, -0.13, -0.31, 0.38], 1.0, (B, sp, w, x, d) => thicket(B, sp, w, x, d, { hs: [[0.86, 1.06], [0.80, 1.04, 0.90, 1.0], [1.06, 0.82, 0.94], [0.78, 1.0, 0.9]], low: 0.62, skirt: 1 })),
    G('Raspberry.thicket', 'Raspberry thicket', [2.1, 3.1, 2.5, 2.8], [-0.31, 0.44, 0.06, -0.13], 1.0, (B, sp, w, x, d) => thicket(B, sp, w, x, d, { hs: [[1.0, 0.82], [0.84, 1.0, 0.92], [0.94, 1.05, 0.8], [0.8, 1.04, 0.9]], low: 0.6, step: 0.5 })),
    G('Bayberry.thicket', 'Bayberry thicket', [2.2, 3.4, 2.7, 3.0], [0.06, -0.25, -0.38, 0.44], 1.1, (B, sp, w, x, d) => thicket(B, sp, w, x, d, { hs: [[0.84, 1.0], [0.8, 1.02, 0.88], [1.0, 0.8, 0.92], [0.76, 0.96, 1.02]], low: 0.55, step: 0.5 })),
    G('LowbushBlueberry.mat', 'Blueberry mat', [1.6, 3.0, 2.2, 2.6], [-0.06, -0.06, -0.31, 0.38], 0.9, (B, sp, w, x, d) => cushions(B, sp, w, x, d, { H: 14, W: 46, step: 0.44, k: 0.5 })),
    G('CommonJuniper.mat', 'Juniper mat', [1.8, 3.0, 2.3, 2.7], [-0.13, -0.06, 0.31, -0.38], 0.9, (B, sp, w, x, d) => cushions(B, sp, w, x, d, { H: 21, W: 44, step: 0.62, k: 0.7 })),
    G('OstrichFern.bed', 'Fern bed', [1.7, 2.8, 2.1, 2.5], [-0.13, -0.44, 0.31, -0.06], 0.9, (B, sp, w, x, d) => crowns(B, sp, w, x, d, 0.40)),
    G('Lupin.drift', 'Lupin drift', [1.6, 2.7, 2.1, 2.4], [0.19, -0.38, 0, 0.38], 0.9, (B, sp, w, x, d, g) => drift(B, sp, g, [20, 40, 28, 35], (P, X, y, k, j) => HERB.lupin(B, P, X, y, 42 * k, 2 + j % 9, { morph: MORPHS[(j * 5 + B.o.variant * 7) % MORPHS.length], age: B.rnd() }), (P, W, X, D) => { if (!P.dead) floor(B, P, W, X, D, B.o.season === 'spring' ? 10 : 13, F.star, 15, 1); else litter(B, P, W, X, D); })),
    G('Fireweed.drift', 'Fireweed drift', [1.6, 2.8, 2.1, 2.5], [-0.25, 0.44, 0, -0.38], 0.8, (B, sp, w, x, d, g) => drift(B, sp, g, [18, 36, 25, 31], (P, X, y, k, j) => HERB.fireweed(B, P, X, y, 44 * k, j % 9, {}), (P, W, X, D) => { if (!P.dead) floor(B, P, W, X, D, 9, GRAIN.lance.S, 16, 1.3); else litter(B, P, W, X, D); })),
    G('Goldenrod.drift', 'Goldenrod drift', [1.7, 2.9, 2.2, 2.6], [0.13, -0.44, -0.25, 0.31], 0.8, (B, sp, w, x, d, g) => drift(B, sp, g, [17, 33, 23, 28], (P, X, y, k, j) => HERB.goldenrod(B, P, X, y, 42 * k, j % 9, {}), (P, W, X, D) => { if (!P.dead) floor(B, P, W, X, D, 10, GRAIN.lance.S, 16, 1.3); else litter(B, P, W, X, D); })),
    G('OxeyeDaisy.drift', 'Daisy drift', [1.5, 2.7, 2.0, 2.4], [-0.19, 0.38, 0.06, -0.31], 0.8, (B, sp, w, x, d, g) => drift(B, sp, g, [20, 40, 28, 34], (P, X, y, k, j) => HERB.daisy(B, P, X, y, 31 * k, j % 9, {}), (P, W, X, D) => turf(B, W, X, D, 11))),
    G('Buttercup.drift', 'Buttercup drift', [1.5, 2.6, 1.9, 2.3], [-0.13, 0.38, 0.13, -0.31], 0.8, (B, sp, w, x, d, g) => { const cl = B.ramp('petal', sp.clover); drift(B, sp, g, [20, 38, 27, 33], (P, X, y, k, j) => { HERB.buttercup(B, P, X, y, 23 * k, j % 9, {}); if (P.s === 'summer' && j % 4 === 1) B.petal([X + 4, y + 2, 9], F.clover, cl, j % 9); }, (P, W, X, D) => turf(B, W, X, D, 9)); }),
    G('QueenAnne.drift', "Queen Anne's lace drift", [1.6, 2.8, 2.1, 2.5], [-0.25, 0.44, 0.13, -0.38], 0.8, (B, sp, w, x, d, g) => drift(B, sp, g, [12, 24, 16, 20], (P, X, y, k, j) => HERB.lace(B, P, X, y, 40 * k, j % 9, {}), (P, W, X, D) => turf(B, W, X, D, 13))),
    G('MeadowGrass.short', 'Short meadow', [1.4, 2.35, 1.8, 2.05], [-0.13, -0.38, 0, 0.31], 0.95, (B, sp, w, x, d) => low(B, sp, w, x, d, LIE[B.o.variant])),
    G('MeadowGrass.shortflowers', 'Short meadow in flower', [1.4, 2.25, 1.75, 2.0], [0.13, 0.38, -0.25, 0], 0.95, (B, sp, w, x, d) => { const sp2 = low(B, sp, w, x, d, LIE[(B.o.variant + 2) % 4]); sprinkle(B, sp2, [['Buttercup', 'buttercup', 10], ['OxeyeDaisy', 'daisy', 11]], Math.round(w / 9)); }),
    G('MeadowGrass.middle', 'Middle meadow', [1.4, 2.35, 1.8, 2.05], [0.19, 0.38, -0.25, 0.13], 0.95, (B, sp, w, x, d) => stand(B, sp, null, w, x, d, { core: 0.50, h: 13.5, hh: 18, heads: w / 7, ...LIE[(B.o.variant + 1) % 4] })),
    G('MeadowGrass.middleflowers', 'Middle meadow in flower', [1.4, 2.2, 1.7, 1.95], [0, 0.31, -0.25, 0.06], 0.95, (B, sp, w, x, d) => { const s2 = stand(B, sp, null, w, x, d, { core: 0.50, h: 13, hh: 17, heads: w / 12, ...LIE[(B.o.variant + 3) % 4] }); sprinkle(B, s2, [['OxeyeDaisy', 'daisy', 17], ['OxeyeDaisy', 'daisy', 19], ['Buttercup', 'buttercup', 16], ['QueenAnne', 'laceS', 20]], Math.round(w / 8)); }),
    G('Timothy.tall', 'Tall meadow', [1.4, 2.3, 1.7, 2.0], [0, 0.06, 0.25, -0.31], 0.95, (B, sp, w, x, d) => stand(B, sp, HIGH, w, x, d, { core: 0.36, h: 15, hh: 21.5, heads: w / 7, ...LIE[B.o.variant], lean: 0.5 })),
    G('MeadowGrass.edgeback', 'Meadow running out, far side', [1.4, 2.3, 1.7, 2.0], [0, 0.19, -0.19, 0], 1.0, (B, sp, w, x, d) => rim(B, sp, w, x, d, 0, -1)),
    G('MeadowGrass.edgefront', 'Meadow running out, near side', [1.4, 2.3, 1.7, 2.0], [0.13, 0.31, -0.25, -0.13], 1.0, (B, sp, w, x, d) => rim(B, sp, w, x, d, 0, 1)),
    G('MeadowGrass.edgeleft', 'Meadow running out, left side', [1.4, 2.0, 1.6, 1.8], [0, -0.31, -0.06, 0.25], 1.0, (B, sp, w, x, d) => rim(B, sp, w, x, d, -1, 0)),
    G('MeadowGrass.edgeright', 'Meadow running out, right side', [1.4, 2.0, 1.6, 1.8], [0, -0.06, 0.25, -0.19], 1.0, (B, sp, w, x, d) => rim(B, sp, w, x, d, 1, 0)),
    G('Bracken.bed', 'Bracken bed', [1.7, 2.7, 2.1, 2.4], [-0.06, 0, 0.31, -0.38], 1.0, (B, sp, w, x, d) => FORMS.bracken(B, sp, phen(B, sp), { W: w, H: sp.h, x, y: 0, k: w / sp.w * 1.1, L: sp.w })),
    G('Bunchberry.carpet', 'Bunchberry carpet', [1.4, 2.4, 1.8, 2.1], [-0.19, -0.38, 0, 0.31], 0.9, (B, sp, w, x, d) => bunch(B, sp, herbP(B, sp), x, w * 0.5, d * 0.5, Math.round(w * d / 46))),
    G('BogCranberry.mat', 'Cranberry mat', [1.4, 2.7, 1.8, 2.3], [-0.19, 0, 0, 0.31], 0.9, (B, sp, w, x, d) => cushions(B, sp, w, x, d, { H: 7, W: 46, step: 0.44, k: 0.5 })),
    G('SoftRush.stand', 'Rushes with blue flag', [1.5, 2.6, 2.0, 2.3], [0, -0.38, 0.06, 0.31], 0.9, (B, sp, w, x, d) => { const P = grassP(B, sp), n = Math.round(w / 15); herbSpots(B, n, w * 0.40, d * 0.34).forEach((p, j) => tuft(B, sp, P, p[0] + x, p[1], sp.w * (0.82 + B.rnd() * 0.3), sp.h * (0.66 + 0.36 * ((j * 0.618 + 0.2) % 1)), 0.62)); const I = herbP(B, byKey.BlueFlag); herbSpots(B, Math.max(3, Math.round(w / 17)), w * 0.40, d * 0.34).forEach((p, j) => HERB.iris(B, I, p[0] + x, p[1] + 6, 33 + B.rnd() * 6, j, { n: 6, fl: 1 + (j % 2) })); }),
    G('TussockSedge.stand', 'Sedge with marsh marigold', [1.5, 2.3, 1.8, 2.1], [-0.19, -0.31, 0.13, 0.31], 0.95, (B, sp, w, x, d) => { const P = grassP(B, sp), n = Math.round(w / 17); herbSpots(B, n, w * 0.38, d * 0.32).forEach((p, j) => tuft(B, sp, P, p[0] + x, p[1] - 3, sp.w * (0.85 + B.rnd() * 0.3), sp.h * (0.64 + 0.34 * ((j * 0.618 + 0.4) % 1)), 0.66)); const mg = byKey.MarshMarigold, I = herbP(B, mg); herbSpots(B, Math.max(2, Math.round(w / 22)), w * 0.42, d * 0.12).forEach((p, j) => { const X = p[0] + x, y = d * 0.36 + p[1]; mound(B, X, y, 9 + B.rnd() * 3, 5.5, I.dead ? 3 : 8, F.pad, I.r, I.r2, j % 7, 1); if (I.s === 'spring') herbSpots(B, 4, 8, 4).forEach(q => B.petal([X + q[0], y + q[1] + 1, 8 + B.rnd() * 3], F.cup, I.pet, j % 7, { n: UPN, zb: 2 })); }); }),
  ];
  const MORPHS = [0, 0, 2, 0, 1, 0, 2, 0, 0, 1, 2, 3, 0];     // a drift is mostly purple, with blue and pink, and a white one here and there
  /* a low mat: cushions of different heights grown into one another, lower and thinner at the ends */
  function cushions(B, sp, w, x, d, o) {
    const P = phen(B, sp), f = FORMS[sp.p.form] || bush, n = Math.max(3, Math.round((w - o.W) / (o.W * o.step)) + 1), all = [], rnd = B.rnd, v = B.o.variant;
    for (let j = 0; j < n; j++) { const u = j / (n - 1) * 2 - 1, k = 1 - 0.34 * u * u, X = x + u * (w - o.W * 0.86) / 2 + (rnd() - 0.5) * 6, y = (((j * 0.618034 + v * 0.37) % 1) - 0.5) * d * 0.62; all.push(f(B, sp, P, Object.assign({}, sp.p, { x: X, y, W: o.W * k * (0.86 + rnd() * 0.3), H: o.H * k * (0.70 + 0.40 * ((j * 0.38 + v * 0.27 + 0.4) % 1)), stems: 4, k: o.k, lumpy: 0.3 }))); }
    if (BEARS[sp.key]) BEARS[sp.key](B, P, { ms: [].concat(...all.map(b => b.ms)) }, w / sp.w);
  }
  function crowns(B, sp, w, x, d, step) { const P = phen(B, sp), n = Math.max(2, Math.round(w / (sp.w * step))); herbSpots(B, n, w * 0.5 - sp.w * 0.32, d * 0.42).forEach((p, j) => fernCrown(B, sp, P, { x: p[0] + x, y: p[1], W: sp.w * (0.72 + B.rnd() * 0.24), H: sp.h * (0.66 + 0.36 * ((j * 0.618 + 0.5) % 1)), k: 0.6 })); }
  function turf(B, w, x, d, h) { const sp = byKey.MeadowGrass; meadow(B, sp, grassP(B, sp), { w: w * 0.96, cx: x, d, h, heads: 0, sx: 2.9, sy: 3.0, skew: (B.o.variant % 2 ? 3 : -3) }); }
  function litter(B, P, w, x, d) { const n = Math.round(w / 5); for (let j = 0; j < n; j++) { const X = x + (B.rnd() - 0.5) * w * 0.84, Y = (B.rnd() - 0.5) * d * 0.7, a = B.rnd() * TAU; B.blade(bladePts([X, Y, 0.4], a, 6 + B.rnd() * 3, 0.5, 0.6, 0, 3), 2, 1, j % 3 ? P.r : P.r2, j % 7, { mat: M.STEM }); } }
  function sprinkle(B, spots, list, n) { if (!spots.length) return; const P = {}; for (let j = 0; j < n; j++) { const c = list[Math.floor(B.rnd() * list.length)], a = spots[Math.floor(B.rnd() * spots.length)], h = c[2] * (0.86 + B.rnd() * 0.24), k = c[1] === 'laceS' ? 1 : 1 + Math.floor(B.rnd() * 2.4); P[c[0]] = P[c[0]] || herbP(B, byKey[c[0]]); for (let q = 0; q < k; q++) { const dx = (B.rnd() - 0.5) * 9, dy = (B.rnd() - 0.5) * 5; if (P[c[0]].dead && q) continue; HERB[c[1]](B, P[c[0]], a[0] + dx, a[1] + dy + 1, h * (0.86 + B.rnd() * 0.2), 9 + j % 5, {}); } } }
  const groupByKey = {}; GROUPS.forEach(g => { groupByKey[g.key] = g; });

  // ---- the model: build, bound, pivot, opacity grid, sky visibility (rig 5.1's) ---------------------------------------------------------------------------------------------
  const MODELS = new Map();
  function model(key, o) {
    o = o || {}; const g = groupByKey[key], sp = g ? byKey[g.main] : byKey[key];
    if (!sp || !(g || Object.prototype.hasOwnProperty.call(byKey, key))) throw new Error('LandPlantRig6: unknown plant key "' + String(key) + '"');
    const variant = (((o.variant | 0) % VARIANTS) + VARIANTS) % VARIANTS, season = SEASONS.includes(o.season) ? o.season : 'summer', stage = !g && STAGES[o.stage] ? o.stage : 'mature', mk = [key, variant, season, stage].join('|');
    if (MODELS.has(mk)) return MODELS.get(mk);
    const size = STAGES[stage], B = new Builder(sp, { variant, season, stage, size, seed: (strH(key) + variant * 7919) | 0 });
    if (g) { g.build(B, sp, g.w[variant] * PPU, g.x[variant] * PPU, g.d * PPU, g); const dy = -g.d * PPU / 2; for (const q of B.prims) for (const f of ['p', 'a', 'b']) if (q[f]) q[f] = [q[f][0], q[f][1] + dy, q[f][2]]; } else HABITS[sp.habit](B, sp);
    const prims = B.prims, wv = sp.wind || WSHRUB, S = (p) => [p[0], p[1] * SE - p[2] * CE, p[1] * CE + p[2] * SE];
    let x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9, zmin = 1e9, zmax = -1e9, hmax = 1;
    const ext = (p, r) => { const s = S(p); x0 = Math.min(x0, s[0] - r); x1 = Math.max(x1, s[0] + r); y0 = Math.min(y0, s[1] - r); y1 = Math.max(y1, s[1] + r); zmin = Math.min(zmin, s[2]); zmax = Math.max(zmax, s[2]); hmax = Math.max(hmax, p[2]); };
    for (const q of prims) { if (q.k === 0) { ext(q.p, q.st.r + 1); hmax = Math.max(hmax, q.p[2] + q.st.h * 0.5 / CE); } else if (q.k === 4) ext(q.p, Math.max(q.rs[0], q.rs[1]) + 2); else { ext(q.a, (q.r0 || q.w0 || 1) + 1); ext(q.b, (q.r1 || q.w1 || 1) + 1); } }
    const empty = !prims.length; if (empty) x0 = x1 = y0 = y1 = zmin = zmax = hmax = 0;
    const reach = Math.ceil(wv[0] * hmax * 1.9 + wv[1] * hmax / 60 * 2.6) + 3, padX = reach + 2, padT = 3, padB = 3, w = Math.ceil(x1 - x0) + padX * 2, h = Math.ceil(y1 - y0) + padT + padB, pivot = { x: Math.round(-x0 + padX), y: Math.round(-y0 + padT) };
    const mdl = { key, sp, group: g || null, variant, season, stage, size, prims, ramps: B.ramps, cell: { w, h }, pivot, zmin, zmax, hmax, reach, wv, stampN: B.nS, parts: B.part, masses: B.masses, footR: g ? g.w[variant] * PPU * 0.4 : Math.max(2, B.W * 0.2), R: Math.max(1, (x1 - x0) / 2), cx: (x0 + x1) / 2 };
    if (empty) mdl.empty = true; mdl.leafy = sp.habit === 'woody' && season !== 'winter' && prims.some(q => q.mat === M.LEAF);
    buildGrid(mdl); MODELS.set(mk, mdl); if (MODELS.size > 260) MODELS.delete(MODELS.keys().next().value); return mdl;
  }
  /* the opacity grid, 2 px voxels over the rest pose (rig 5.1's numbers) */
  function buildGrid(mdl) {
    const { w, h } = mdl.cell, P = mdl.pivot, z0 = mdl.zmin - 6, gz = Math.ceil((mdl.zmax - z0 + 8) / 2) + 1, gx = Math.ceil(w / 2) + 1, gy = Math.ceil(h / 2) + 1, sigM = 0.09, d = new Float32Array(gx * gy * gz), sig = mdl.sp.habit === 'grass' ? 0.07 : 0.11, VW = [0, CE, SE];
    for (const q of mdl.prims) if (q.k === 1) {
      const dd = nrm([q.b[0] - q.a[0], q.b[1] - q.a[1], q.b[2] - q.a[2]]), vd = VW[0] * dd[0] + VW[1] * dd[1] + VW[2] * dd[2]; let c = [VW[0] - vd * dd[0], VW[1] - vd * dd[1], VW[2] - vd * dd[2]]; if (Math.hypot(c[0], c[1], c[2]) < 1e-3) c = [0, 1, 0]; c = nrm(c);
      const s = nrm([dd[1] * c[2] - dd[2] * c[1], dd[2] * c[0] - dd[0] * c[2], dd[0] * c[1] - dd[1] * c[0]]); q.nf = toView(c); q.ns = toView(s);
      const sx = q.b[0] - q.a[0], sy = (q.b[1] - q.a[1]) * SE - (q.b[2] - q.a[2]) * CE, sl = Math.hypot(sx, sy) || 1; q.pS = [-sy / sl, sx / sl]; q.sg = q.ns[0] * q.pS[0] + q.ns[1] * q.pS[1] < 0 ? -1 : 1;
    }
    const add = (x, y, z, v) => { const X = Math.floor(x / 2), Y = Math.floor(y / 2), Z = Math.floor((z - z0) / 2); if (X < 0 || Y < 0 || Z < 0 || X >= gx || Y >= gy || Z >= gz) return; d[(Z * gy + Y) * gx + X] += v; }, S = (p) => [P.x + p[0], P.y + p[1] * SE - p[2] * CE, p[1] * CE + p[2] * SE], cen = new Float32Array(mdl.prims.length * 3);
    mdl.prims.forEach((q, i) => { let c;
      if (q.k === 0) { c = S(q.p); if (!q.ng) for (const [dx, dy] of q.st.px) add(c[0] + dx, c[1] + dy, c[2], sig); else c = [c[0] + q.n[0] * q.out, c[1] + q.n[1] * q.out, c[2] + q.n[2] * q.out]; }
      else if (q.k === 4) { c = S(q.p); const a = q.rs[0], b = q.rs[1], e = q.rs[2]; for (let dz = -e; dz <= e; dz += 1.5) for (let dy = -b; dy <= b; dy += 1.5) for (let dx = -a; dx <= a; dx += 1.5) if (dx * dx / (a * a) + dy * dy / (b * b) + dz * dz / (e * e) <= 1) add(c[0] + dx, c[1] + dy, c[2] + dz, sigM * (q.core < 0.6 ? 0.5 : 1)); c = [c[0], c[1] - b * 0.3, c[2] + e * 0.7]; }
      else { const a = S(q.a), b = S(q.b), L = Math.max(1, Math.hypot(b[0] - a[0], b[1] - a[1])), r = q.k === 1 ? (q.r0 + q.r1) / 2 : (q.w0 + q.w1) / 4, v = q.k === 1 ? (q.mat === M.WOOD ? 0.35 : 0.15) : sig * (q.mat === M.LEAF ? 0.45 : 1); for (let s = 0; s <= L; s++) { const f = s / L; add(a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f, a[2] + (b[2] - a[2]) * f, v * Math.max(1, r)); } c = [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2, (a[2] + b[2]) / 2]; if (q.k === 2) c = [c[0] + q.n[0] * 1.6, c[1] + q.n[1] * 1.6, c[2] + q.n[2] * 1.6]; }
      cen[i * 3] = c[0]; cen[i * 3 + 1] = c[1]; cen[i * 3 + 2] = c[2]; });
    mdl.grid = { d, gx, gy, gz, z0 }; mdl.cen = cen;
    const dirs = [UPV, nrm([UPV[0] + 0.55, UPV[1], UPV[2]]), nrm([UPV[0] - 0.55, UPV[1], UPV[2]]), nrm([UPV[0], UPV[1], UPV[2] + 0.5]), nrm([UPV[0], UPV[1] + 0.3, UPV[2] - 0.5])], ao = new Float32Array(mdl.prims.length);
    for (let i = 0; i < ao.length; i++) { let s = 0; for (const dv of dirs) s += march(mdl.grid, cen[i * 3], cen[i * 3 + 1], cen[i * 3 + 2], dv, 12, 2); ao[i] = s / dirs.length; } mdl.ao = ao;
  }
  function march(G, x, y, z, dv, n, st) { let acc = 0; for (let k = 2; k <= n; k++) { const X = Math.floor((x + dv[0] * k * st) / 2), Y = Math.floor((y + dv[1] * k * st) / 2), Z = Math.floor((z + dv[2] * k * st - G.z0) / 2); if (X < 0 || Y < 0 || Z < 0 || X >= G.gx || Y >= G.gy || Z >= G.gz) continue; acc += G.d[(Z * G.gy + Y) * G.gx + X] * st; } return Math.exp(-acc); }
  function sunT(mdl, Lv) { const k = Lv.map(q => Math.round(q * 300)).join(','); if (mdl._tk === k) return mdl._t; const T = new Float32Array(mdl.prims.length); for (let i = 0; i < T.length; i++) T[i] = march(mdl.grid, mdl.cen[i * 3], mdl.cen[i * 3 + 1], mdl.cen[i * 3 + 2], Lv, 36, 1.5); mdl._tk = k; mdl._t = T; return T; }

  // ---- wind (rig 5.1's) ------------------------------------------------------------------------------------------------------------------------------------------------------------
  function windAt(mdl, W, p, part, ph, id, flut) {
    const w = W.w || 0, dir = W.dir < 0 ? -1 : 1, hf = clamp(p[2] / Math.max(4, mdl.hmax), 0, 1); if (!(w > 0)) return [0, 0];
    const wv = mdl.wv, env = 1 + (W.gust || 0) * 0.9 * Math.sin(TAU * ph + 0.7), bend = wv[0] * mdl.hmax, hk = Math.pow(hf, 1.6); let dx = (w * w * bend * (0.8 + 0.2 * env) + w * bend * 0.42 * Math.sin(TAU * ph + 0.3) * (0.55 + 0.45 * env)) * hk;
    const R = Math.max(6, mdl.R), r = Math.min(1.3, Math.hypot(p[0], p[1]) / R + hf * 0.5) * (mdl.group ? hf : 1), pm = -dir * p[0] / R * 0.9 + (((part * 0.618034) % 1) - 0.5) * 0.5, la = wv[1] * mdl.hmax / 60 * w * (0.6 + 0.4 * env); dx += la * Math.pow(r, 1.2) * (Math.sin(2 * TAU * ph + pm) + 0.5);
    const dy = -la * wv[3] * 0.5 * r * Math.sin(2 * TAU * ph + pm + 1.1);
    if (flut && id >= 0 && wv[2] > 0) { const rate = 1 + Math.floor(hsh(id, 5) * 3), slot = Math.floor(ph * LOOP * rate / 4 + hsh(id, 7) * 4) % 4; if (slot === 0 && hsh(id, 9) < wv[2] * (0.3 + w)) dx += 1; }
    return [dx * dir, dy];
  }

  // ---- a frame: rasterise every primitive at its wind pose, then fold what is too small to be a leaf -------------------------------------------------------------------------------------------
  const FRAMES = new Map();
  function frame(key, o) {
    o = o || {}; const mdl = model(key, o), Wn = o.wind || { w: 0, gust: 0, dir: 1 }, fi = (((o.frame | 0) % LOOP) + LOOP) % LOOP, calm = !((Wn.w || 0) > 0), fk = [key, mdl.variant, mdl.season, mdl.stage, Math.round((Wn.w || 0) * 100), Math.round((Wn.gust || 0) * 100), Wn.dir < 0 ? -1 : 1, calm ? 0 : fi].join('|');
    if (FRAMES.has(fk)) return FRAMES.get(fk);
    const { w, h } = mdl.cell, N = w * h, P = mdl.pivot, ph = fi / LOOP;
    const v = { w, h, a: new Uint8Array(N), mat: new Uint8Array(N), rid: new Uint8Array(N), tone: new Int8Array(N), nx: new Float32Array(N), ny: new Float32Array(N), nz: new Float32Array(N), z: new Float32Array(N).fill(-1e9), hg: new Float32Array(N), st: new Int32Array(N).fill(-1), part: new Int16Array(N), pid: new Int32Array(N), gp: new Int32Array(N), fine: new Uint8Array(N) };
    const S = (p, part, id, flut) => { const d = windAt(mdl, Wn, p, part, ph, id, flut); return [P.x + p[0] + d[0], P.y + p[1] * SE - p[2] * CE + d[1], p[1] * CE + p[2] * SE]; };
    const put = (X, Y, z, q, i0, nx, ny, nz, hg, tone, rid) => { if (X < 0 || Y < 0 || X >= w || Y >= h) return; const i = Y * w + X; if (z <= v.z[i]) return; v.z[i] = z; v.a[i] = 1; v.mat[i] = q.mat; v.rid[i] = rid == null ? q.rid : rid; v.tone[i] = (q.tone || 0) + (tone || 0); v.nx[i] = nx; v.ny[i] = ny; v.nz[i] = nz; v.hg[i] = Math.max(0, hg); v.st[i] = q.id == null ? -1 : q.id; v.part[i] = q.part; v.pid[i] = i0; v.gp[i] = q.gp || 0; v.fine[i] = q.k === 0 && q.st.h < 3 ? 1 : 0; };
    const line = (a, b, ra, rb, q, i0, nFlat, ha, hb) => {
      const dx = b[0] - a[0], dy = b[1] - a[1], L2 = dx * dx + dy * dy || 1e-6, R = Math.max(ra, rb), zb = q.zb || 0;
      if (R < 0.8) { const n = Math.max(1, Math.ceil(Math.max(Math.abs(dx), Math.abs(dy)) * 1.5)), nn = nFlat || q.nf || [0, -0.3, 0.95]; for (let s = 0; s <= n; s++) { const f = s / n; put(Math.floor(a[0] + dx * f), Math.floor(a[1] + dy * f), a[2] + (b[2] - a[2]) * f + 0.3 + zb, q, i0, nn[0], nn[1], nn[2], ha + (hb - ha) * f); } return; }
      const ax = Math.floor(Math.min(a[0], b[0]) - R), bx = Math.ceil(Math.max(a[0], b[0]) + R), ay = Math.floor(Math.min(a[1], b[1]) - R), by = Math.ceil(Math.max(a[1], b[1]) + R);
      for (let y = ay; y <= by; y++) for (let x = ax; x <= bx; x++) {
        const t = clamp(((x + 0.5 - a[0]) * dx + (y + 0.5 - a[1]) * dy) / L2, 0, 1), px = a[0] + dx * t, py = a[1] + dy * t, r = Math.max(0.55, ra + (rb - ra) * t), ox = x + 0.5 - px, oy = y + 0.5 - py, d2 = ox * ox + oy * oy; if (d2 > r * r) continue;
        const k = Math.sqrt(r * r - d2), z = a[2] + (b[2] - a[2]) * t + (nFlat ? 0.2 : k) + zb; if (nFlat) { put(x, y, z, q, i0, nFlat[0], nFlat[1], nFlat[2], ha + (hb - ha) * t); continue; }
        const u = clamp((ox * q.pS[0] + oy * q.pS[1]) / r, -1, 1), uq = Math.round(u * 1.6) / 1.6, cu = Math.sqrt(Math.max(0, 1 - uq * uq)), su = uq * q.sg, n = nrm([q.nf[0] * cu + q.ns[0] * su, q.nf[1] * cu + q.ns[1] * su, q.nf[2] * cu + q.ns[2] * su]); put(x, y, z, q, i0, n[0], n[1], n[2], ha + (hb - ha) * t);
      }
    };
    const QN = (n) => { const r = [Math.round(n[0] * 1.5) / 1.5, Math.round(n[1] * 1.5) / 1.5, Math.max(0.3, Math.round(n[2] * 1.5) / 1.5)]; return nrm(r); };
    const blobM = (q, i0) => {                               // the dark between a mass's leaves: a soft-edged body with a stepped normal
      const c = S(q.p, q.part, -1, 0), k0 = q.core, rx = q.rs[0] * k0, ry = q.rs[1] * k0, rz = q.rs[2], sd = q.sd || 0, X0 = Math.floor(c[0] - rx - 2), X1 = Math.ceil(c[0] + rx + 2), Y0 = Math.floor(c[1] - ry - 2), Y1 = Math.ceil(c[1] + ry + 2);
      for (let y = Y0; y <= Y1; y++) for (let x = X0; x <= X1; x++) { let u = (x + 0.5 - c[0]) / rx, wv = (y + 0.5 - c[1]) / ry; const th = Math.atan2(wv, u), kk = 1 + 0.10 * Math.sin(3 * th + sd * 1.7) + 0.08 * Math.sin(5 * th + sd * 3.1) + 0.06 * Math.sin(8 * th + sd * 5.3); u /= kk; wv /= kk; const s2 = u * u + wv * wv; if (s2 > 1) continue; const t = Math.sqrt(1 - s2), n = QN(nrm([u / rx * ry, wv, t * ry / rz])); put(x, y, c[2] + t * rz * 0.9 + q.zb, q, i0, n[0], n[1], n[2], Math.max(0, q.p[2] - (y + 0.5 - c[1]) / CE)); }
    };
    mdl.prims.forEach((q, i0) => {
      if (q.k === 4) blobM(q, i0);
      else if (q.k === 0) { const c = S(q.p, q.part, q.id, q.fl), cx = Math.round(c[0]), cy = Math.round(c[1]), rr = q.st.r * q.st.r + 1; for (const [dx, dy, tn, sl] of q.st.px) put(cx + dx, cy + dy, c[2] + q.zb + 0.4 * (1 - (dx * dx + dy * dy) / rr), q, i0, q.n[0], q.n[1], q.n[2], q.p[2] - dy / CE, tn, sl ? q.ridB : q.rid); }
      else if (q.k === 1) line(S(q.a, q.part, -1, 0), S(q.b, q.part, -1, 0), q.r0, q.r1, q, i0, null, q.a[2], q.b[2]);
      else line(S(q.a, q.part, q.id, 0), S(q.b, q.part, q.id, 0), q.w0 / 2, q.w1 / 2, q, i0, q.n, q.a[2], q.b[2]);
    });
    settle(v, mdl.leafy ? 5 : 2); ragged(v, strH(key)); const fr = { mdl, v, frame: fi, wind: Wn }; FRAMES.set(fk, fr); if (FRAMES.size > 400) FRAMES.delete(FRAMES.keys().next().value); return fr;
  }
  const soft = (m) => m !== M.WOOD && m !== M.STEM;
  /* NO DOTS, in the maps: a piece of leaf that shows less than three pixels takes the leaf beside it, a wood pixel alone in leaves
     goes, and a pixel that touches nothing goes.  Whole fields are copied, so every map agrees */
  function settle(v, minW) {
    const { w, h } = v, N = w * h, lab = new Int32Array(N), stack = [];
    const copy = (i, j) => { for (const f of ['mat', 'rid', 'tone', 'nx', 'ny', 'nz', 'st', 'part', 'pid', 'gp', 'fine']) v[f][i] = v[f][j]; };
    const nb = (i) => { const x = i % w, o = []; for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { if (!dx && !dy) continue; const X = x + dx, j = i + dy * w + dx; if (X >= 0 && X < w && j >= 0 && j < N && v.a[j]) o.push(j); } return o; };
    for (let pass = 0; pass < 3; pass++) {
      let ch = 0; lab.fill(0);
      for (let i = 0; i < N; i++) {
        if (!v.a[i] || lab[i]) continue; const st = v.st[i], m = v.mat[i], sf = soft(m), comp = [i]; lab[i] = 1; stack.length = 0; stack.push(i);
        while (stack.length) { const c = stack.pop(); for (const j of nb(c)) if (!lab[j] && (sf ? v.st[j] === st && v.mat[j] === m : v.mat[j] === m)) { lab[j] = 1; comp.push(j); stack.push(j); } }
        const min = m === M.LEAF ? 4 : m === M.WOOD ? minW : 2; if (comp.length >= min) continue;
        const cnt = new Map(); for (const c of comp) for (const j of nb(c)) { if (comp.includes(j)) continue; const s2 = (v.gp[j] === v.gp[i] ? 1.5 : 1) * (v.mat[j] === m ? 2 : 1), k = v.st[j] * 8 + v.mat[j], e = cnt.get(k); if (e) e[0] += s2; else cnt.set(k, [s2, j]); }
        if (!cnt.size) { if (comp.length < 2) { v.a[i] = 0; v.z[i] = -1e9; ch++; } continue; }
        let best = null; for (const e of cnt.values()) if (!best || e[0] > best[0]) best = e; for (const c of comp) copy(c, best[1]); ch++;
      }
      if (!ch) break;
    }
  }

  /* no ruled edges: a run of leaf along the outline longer than five pixels in one row or column gets a two-pixel nick */
  function ragged(v, seed) {
    const { w, h } = v, on = (x, y) => x >= 0 && y >= 0 && x < w && y < h && v.a[y * w + x], leafy = (x, y) => on(x, y) && (v.mat[y * w + x] === M.LEAF || v.mat[y * w + x] === M.PETAL || v.mat[y * w + x] === M.FRUIT);
    for (let pass = 0; pass < 6; pass++) { const cut = [];
      for (const [ox, oy] of [[0, -1], [0, 1], [-1, 0], [1, 0]]) for (let a = 0; a < (ox ? w : h); a++) for (let b = 0, s = -1; b <= (ox ? h : w); b++) {
        const x = ox ? a : b, y = ox ? b : a, edge = leafy(x, y) && !on(x + ox, y + oy); if (edge && s < 0) s = b; if (edge || s < 0) continue;
        const n = b - s; if (n > 5) for (let q = s + 2 + Math.floor(hsh(seed + a * 131 + s, 77 + pass) * Math.min(4, n - 5)); q < b - 1; q += 6) for (let e = 0; e < 2 && q + e < b - 1; e++) cut.push(ox ? (q + e) * w + a : a * w + q + e); s = -1;
      }
      if (!cut.length) break; for (const i of cut) { v.a[i] = 0; v.z[i] = -1e9; }
    }
  }

  // ---- relight: rig 5.1's law on the G-buffer ------------------------------------------------------------------------------------------------------------------------------------------------------------
  const FSTEPS = [0.06, 0.16, 0.33, 0.74], STEPS = [0.05, 0.145, 0.31, 0.56];
  const bandF = (l) => { for (let i = 0; i < 4; i++) if (l < FSTEPS[i]) return i; return 4; }, bandW = (l) => { for (let i = 0; i < 4; i++) if (l < STEPS[i]) return i; return 4; };
  const REF_SUN = dirOf(290, 55);
  const REF_SKY = { name: 'Afternoon · reference key', sunW: REF_SUN, sunV: toView(REF_SUN), sunI: 1, skyI: 0.60, expo: 1, kc: '#fff0cf', ac: '#1d3b4a', ka: 0.16, aa: 0.30, rc: '#bcd6e2', ra: 0.14, wash: '#fff4dd', wa: 0.03, amb: 0.62, fogC: '#c3cdce', fog: 0, wet: 0, snow: 0, skyC: '#b0c9d8' };
  const UNLIT_SKY = { name: 'unlit', sunW: [0, 0, 1], sunV: UPV, sunI: 0, skyI: 1.25, expo: 1, kc: '#ffffff', ac: '#000000', ka: 0, aa: 0, wash: '#ffffff', wa: 0, amb: 1, fogC: '#ffffff', fog: 0, wet: 0, snow: 0, grade: false };
  function relight(fr, sky) {
    sky = sky || REF_SKY; const mdl = fr.mdl, sp = mdl.sp, v = fr.v, w = v.w, h = v.h, N = w * h, RAMP = mdl.ramps;
    const Lv = sky.sunV || REF_SKY.sunV, sunI = sky.sunI == null ? 1 : sky.sunI, skyI = sky.skyI == null ? 0.6 : sky.skyI, expo = sky.expo || 1, grade = sky.grade !== false, snow = sky.snow || 0, wet = sky.wet || 0, fog = sky.fog || 0, T = sunI > 0.01 ? sunT(mdl, Lv) : new Float32Array(mdl.prims.length), AO = mdl.ao;
    let lx = Lv[0], ly = Lv[1]; const ll = Math.hypot(lx, ly); if (ll < 0.18) { lx = -0.6; ly = -0.8; } else { lx /= ll; ly /= ll; }
    const ax = lx > 0.38 ? -1 : lx < -0.38 ? 1 : 0, ay = ly > 0.38 ? -1 : ly < -0.38 ? 1 : 0, zr = Math.max(1, mdl.zmax - mdl.zmin), kS = 0.36, kD = 1.0, kT = 0.62 * sp.trans, sunW = sky.sunW || REF_SKY.sunW, gB = 0.13 * (sunI * Math.max(0, sunW[2]) + 0.35 * skyI) * (1 + 0.8 * snow);
    const bury = snow > 0.25 ? Math.pow(snow, 1.6) * 0.30 * PPU : 0, backlit = Lv[2] < -0.12 && sunI > 0.05, out = new Uint8ClampedArray(N * 4), BI = new Int8Array(N).fill(-1), RI = new Uint8Array(N), LT = new Uint8Array(N), SP = new Uint8Array(N), WK = new Uint8Array(N);
    const stAt = (x, y) => { if (x < 0 || y < 0 || x >= w || y >= h) return -2; const j = y * w + x; return v.a[j] ? v.st[j] : -2; };
    for (let i = 0; i < N; i++) {
      if (!v.a[i] || (bury && v.hg[i] < bury)) continue;
      const pid = v.pid[i], mat = v.mat[i], s = v.st[i], sf = soft(mat), nx = v.nx[i], ny = v.ny[i], nz = v.nz[i], t = T[pid], ao = AO[pid], zn = clamp((v.z[i] - mdl.zmin) / zr, 0, 1), nl = nx * Lv[0] + ny * Lv[1] + nz * Lv[2], up = nx * UPV[0] + ny * UPV[1] + nz * UPV[2], sun = kD * sunI * (nl > 0 ? Math.pow(nl, 1.25) : 0) * t;
      const L = ((0.74 + 0.26 * zn) * (kS * skyI * (0.30 + 0.70 * ao) * (0.45 + 0.55 * clamp(up, 0, 1)) + sun + (sf && mat !== M.FRUIT ? kT * sunI * (nl < 0 ? Math.pow(-nl, 0.7) : 0) * t : 0)) + gB * (0.5 - 0.5 * up) * (0.5 + 0.5 * ao)) * expo;
      LT[i] = sun > 0.22 ? 1 : 0; RI[i] = v.rid[i]; let b;
      if (sf) { b = clamp(bandF(L + (hsh(s < 0 ? pid : s, 3) - 0.5) * 0.03) + v.tone[i], 0, 4); if (wet > 0.15) WK[i] = 1; }
      else { b = bandW(L); if (wet > 0.4) b = Math.max(0, b - 1); WK[i] = wet > 0.5 ? 2 : wet > 0.15 ? 1 : 0; }
      if (snow > 0.02) { const hs = hsh(s >= 0 ? s : pid, 91), thr = 1.02 - snow * 0.95 + (hs - 0.5) * 0.34 + (mat === M.BLADE ? 0.22 : mat === M.STEM ? 0.5 : mat === M.WOOD ? 0.4 : mat === M.PETAL || mat === M.FRUIT ? 0.3 : 0); if (up > thr && ao > 0.2) { RI[i] = 0; b = clamp(b + 1, 1, 4); WK[i] = 0; } }
      BI[i] = b;
    }
    /* seams, as lines: the side of a leaf away from the sun, where another leaf lies beyond it and this one runs on behind; and the
       foot of one mass against the mass in front of it */
    const B0 = BI.slice();
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
      const i = y * w + x; if (B0[i] < 0 || RI[i] === 0) continue; const s = v.st[i], mat = v.mat[i];
      if (mat === M.LEAF && s >= 0 && B0[i] >= 3 && !v.fine[i]) { const sA = ax ? stAt(x + ax, y) : -2, sB = ay ? stAt(x, y + ay) : -2; if ((sB !== -2 && sB !== s && stAt(x, y - ay) === s) || (sA !== -2 && sA !== s && stAt(x - ax, y) === s && stAt(x - 2 * ax, y) === s)) BI[i] = B0[i] - 1; }
      if (soft(mat) && B0[i] >= 1) { const g = v.gp[i]; for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const j = Y * w + X; if (v.a[j] && v.gp[j] !== g && v.st[j] !== s && v.z[j] > v.z[i] + 2.2) { BI[i] = Math.max(0, B0[i] - 1); break; } } }
      if (backlit && soft(mat) && mat !== M.BLADE && T[v.pid[i]] > 0.5) { const jx = x + Math.round(lx * 1.4), jy = y + Math.round(ly * 1.4), kx = x - Math.round(lx * 2.2), ky = y - Math.round(ly * 2.2); if (stAt(jx, jy) === -2 && stAt(kx, ky) !== -2) { SP[i] = 1; BI[i] = 4; } }
    }
    /* NO DOTS, in the light: a pixel alone in its tone takes the nearest tone beside it, of its own kind first */
    const K = new Int32Array(N).fill(-1), cls = (i) => { const m = v.mat[i]; return RI[i] === 0 ? 3 : m === M.LEAF || m === M.BLADE ? 0 : m === M.PETAL || m === M.FRUIT ? 2 : 1; };
    for (let i = 0; i < N; i++) if (BI[i] >= 0) K[i] = RI[i] * 64 + BI[i] * 4 + LT[i] * 2 + SP[i];
    const D8 = [[0, -1], [-1, 0], [1, 0], [0, 1], [-1, -1], [1, -1], [-1, 1], [1, 1]];
    for (let pass = 0; pass < 9; pass++) { let ch = 0;
      for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = y * w + x; if (K[i] < 0) continue; let same = false, best = -1, bs = 1e9; const c = cls(i);
        for (let q = 0; q < 8; q++) { const X = x + D8[q][0], Y = y + D8[q][1]; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const j = Y * w + X; if (K[j] < 0) continue; if (K[j] === K[i]) { same = true; break; } const sc = (cls(j) === c ? 0 : 20) + (RI[j] === RI[i] ? 0 : 8) + Math.abs(BI[j] - BI[i]) * 2 + (LT[j] === LT[i] ? 0 : 0.5) + (q > 3 ? 1 : 0); if (sc < bs) { bs = sc; best = j; } }
        if (same || best < 0) continue; RI[i] = RI[best]; BI[i] = BI[best]; LT[i] = LT[best]; SP[i] = SP[best]; WK[i] = WK[best]; K[i] = K[best]; ch++; }
      /* NO WEAVE: where two tones cross in a little checker, one of them lets go */
      for (let y = 0; y + 1 < h; y++) for (let x = 0; x + 1 < w; x++) { const i = y * w + x, a = K[i], b = K[i + 1], c = K[i + w], d = K[i + w + 1]; if (a < 0 || b < 0 || a === b || a !== d || b !== c) continue;
        const n = (j, k) => { const X = j % w, Y = (j / w) | 0; let m = 0; for (const [p, q] of D8) if (X + p >= 0 && X + p < w && Y + q >= 0 && Y + q < h && K[(Y + q) * w + X + p] === k) m++; return m; }, opt = [[i, i + 1], [i + 1, i], [i + w, i], [i + w + 1, i + 1]]; let bo = null, bs = 1e9;
        for (const o of opt) { const s = n(o[0], K[o[0]]) - n(o[0], K[o[1]]) + (cls(o[0]) === cls(o[1]) ? 0 : 6); if (s < bs) { bs = s; bo = o; } }
        const [t, f] = bo; RI[t] = RI[f]; BI[t] = BI[f]; LT[t] = LT[f]; SP[t] = SP[f]; WK[t] = WK[f]; K[t] = K[f]; ch++; }
      if (!ch) break; }
    const kc = h2r(sky.kc || '#ffffff'), ac = h2r(sky.ac || '#000000'), wc = h2r(sky.wash || '#ffffff'), fc = h2r(sky.fogC || '#c3cdce'), cache = new Map();
    for (let i = 0; i < N; i++) {
      if (BI[i] < 0) continue; const hf = clamp(v.hg[i] / Math.max(8, mdl.hmax), 0, 1), fq = fog > 0.01 ? Math.round(clamp(fog * (0.62 + 0.38 * (1 - hf)), 0, 1) * 4) : 0, bi = BI[i], key = ((K[i] * 5) + fq) * 3 + WK[i]; let c = cache.get(key);
      if (!c) { const R = RAMP[RI[i]], r = SP[i] ? R[4].map((q, k) => q + (kc[k] - q) * 0.55) : R[bi].slice(); if (grade) { const u = bi / 4, ta = (sky.aa || 0) * (1 - u) * (1 - (sky.amb || 0) * 0.35), tk = (sky.ka || 0) * u * (LT[i] ? 1 : 0.3), wd = WK[i] === 2 ? 0.30 : WK[i] === 1 ? 0.12 : 0; for (let k = 0; k < 3; k++) { r[k] += (ac[k] - r[k]) * ta; r[k] += (kc[k] - r[k]) * tk; r[k] *= 1 - wd; if (sky.wa) r[k] += (wc[k] - r[k]) * sky.wa; if (fq) r[k] += (fc[k] - r[k]) * fq * 0.17; } } c = r.map(q => clamp(Math.round(q), 0, 255)); cache.set(key, c); }
      out[i * 4] = c[0]; out[i * 4 + 1] = c[1]; out[i * 4 + 2] = c[2]; out[i * 4 + 3] = 255;
    }
    return out;
  }

  // ---- cast shadow on the ground (rig 5.1's) --------------------------------------------------------------------------------------------------------------------------------------------------------------------------
  function castShadow(fr, sky) {
    sky = sky || REF_SKY; const mdl = fr.mdl, piv = mdl.pivot, G = mdl.grid, sunI = sky.sunI == null ? 1 : sky.sunI, Lw = sky.sunW || REF_SKY.sunW, Lv = sky.sunV || REF_SKY.sunV; if (mdl.empty) return { x0: 0, y0: 0, w: 0, h: 0, lv: new Uint8Array(0) };
    const sunOK = sunI > 0.04 && Lw[2] > 0.03, R = mdl.R + 3, Hh = mdl.hmax, cx = piv.x + mdl.cx, dp = mdl.group ? mdl.group.d * PPU * SE : 0; let xa = cx - R, xb = cx + R, ya = piv.y - Math.min(R, 40) * SE - 3 - dp, yb = piv.y + Math.min(R, 40) * SE + 4;
    if (sunOK) { const k = 1 / Math.max(Lw[2], 0.14), ex = -Lw[0] * k * Hh, ey = -Lw[1] * k * Hh * SE; xa = Math.min(xa, cx + ex - R); xb = Math.max(xb, cx + ex + R); ya = Math.min(ya, piv.y + ey - R * SE - 3 - dp); yb = Math.max(yb, piv.y + ey + R * SE + 4); }
    const X0 = Math.floor(xa), Y0 = Math.floor(ya), W = Math.ceil(xb) - X0 + 1, H = Math.ceil(yb) - Y0 + 1, lv = new Uint8Array(W * H), strong = sunI > 0.25, n = Math.ceil((Hh * 2.2 + G.gz * 2) / 1.5) + 4;
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const X = X0 + x + 0.5, Y = Y0 + y + 0.5, Z = (Y - piv.y) / SE * CE; let L = 0; if (sunOK) { const T = march(G, X, Y, Z, Lv, n, 1.5); if (T < 0.36) L = strong ? 3 : 2; else if (T < 0.68) L = 2; } if (L < 1 && march(G, X, Y, Z, UPV, 30, 2) < 0.45) L = 1; lv[y * W + x] = L; }
    return { x0: X0, y0: Y0, w: W, h: H, lv };
  }

  // ---- channels, sheets (rig 5.1's encodings) ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
  const MATB = [255, 42, 128, 212, 170, 85];            // _detail B: leaf · wood · blade · petal · fruit · stem
  function view(fr, ch, sky) {
    if (!ch || ch === 'lit') return relight(fr, sky || REF_SKY); if (ch === 'unlit') return relight(fr, UNLIT_SKY);
    const v = fr.v, mdl = fr.mdl, N = v.w * v.h, out = new Uint8ClampedArray(N * 4);
    for (let i = 0; i < N; i++) {
      if (!v.a[i]) continue; let r = 128, g = 128, b = 128; const p = v.pid[i];
      if (ch === 'normal') { r = (v.nx[i] * 0.5 + 0.5) * 255; g = (-v.ny[i] * 0.5 + 0.5) * 255; b = (v.nz[i] * 0.5 + 0.5) * 255; }
      else if (ch === 'light') { r = mdl.ao[p] * 255; g = soft(v.mat[i]) ? clamp(mdl.sp.trans, 0, 1) * 255 : 0; b = clamp(v.hg[i] / Math.max(4, mdl.hmax), 0, 1) * 255; }
      else if (ch === 'detail') { const s = v.st[i] + 1; r = s & 255; g = (s >> 8) & 255; b = MATB[v.mat[i]]; }
      else if (ch === 'masses') { const s = v.gp[i]; r = 60 + 190 * hsh(s, 31); g = 60 + 190 * hsh(s, 32); b = 60 + 190 * hsh(s, 33); }
      else throw new Error('LandPlantRig6: unknown channel ' + ch);
      out[i * 4] = r; out[i * 4 + 1] = g; out[i * 4 + 2] = b; out[i * 4 + 3] = 255;
    }
    return out;
  }
  function sheet(key, o, ch, sky) {
    const f0 = frame(key, Object.assign({}, o, { frame: 0 })), cw = f0.v.w, chh = f0.v.h, W = cw * 4, H = chh * 4, out = new Uint8ClampedArray(W * H * 4);
    for (let f = 0; f < LOOP; f++) { const px = view(frame(key, Object.assign({}, o, { frame: f })), ch || 'lit', sky), ox = (f % 4) * cw, oy = Math.floor(f / 4) * chh; for (let y = 0; y < chh; y++) out.set(px.subarray(y * cw * 4, (y + 1) * cw * 4), ((oy + y) * W + ox) * 4); }
    return { w: W, h: H, rgba: out, cell: [cw, chh], pivot: [f0.mdl.pivot.x, f0.mdl.pivot.y], frames: LOOP };
  }
  function cellOf(key, o) { const m = model(key, o), c = { w: m.cell.w, h: m.cell.h, pivot: m.pivot, stamps: m.stampN, prims: m.prims.length, parts: m.parts, metres: Math.round(m.hmax / PPU * 100) / 100 }; if (m.empty) c.empty = true; return c; }
  function clearCache() { MODELS.clear(); FRAMES.clear(); }

  root.LandPlantRig6 = { PPU, LOOP, VARIANTS, SEASONS, STAGES, STAGE_KEYS, M, SPECIES, byKey, GROUPS, groupByKey, FAMILIES, HABITATS, REF_SKY, UNLIT_SKY, ELEV, CE, SE, UPV, toView, toWorld, model, frame, relight, castShadow, view, sheet, cellOf, clearCache, windAt, folRamp, barkRamp, petalRamp, fruitRamp, SNOW };
})(typeof globalThis !== 'undefined' ? globalThis : window);

/* Hidden Harbours — TREE RIG, PASS 6: clump-built trees with stepped light, a year of states and a ground shadow.
   A NEW pass beside pass 4 (treeIsoRig4.js ships, the game bakes from it, its hashes are pinned) and beside the
   pass 5 proposal (treeIsoRig5.js). Nothing reads this file yet. Species in this pass: RedSpruce, RedMaple, Tamarack.

   What pass 6 changes, in one line each:
     FORM     A crown is a modest number of CLUMPS. Each clump has flat faces (top, three sides, under) and every
              pixel of a face carries the face's one normal, so a moving sun gives three or four flat bands and
              never a gradient. No leaf stencils, no per-pixel grain: the smallest foliage shape is 3 x 3 px.
     LIGHT    Nothing is lit in the albedo. The engine gets, per pixel: a stepped normal, the clump's centre
              (east offset and height above ground, the same value across the whole clump, so a lamp or any
              other positional light bands per clump), a stepped self-shadow (clumps above shade clumps below),
              and a material index into a small ramp table. light() below is the REFERENCE lighter the proof
              sheets are drawn with; it reads only the baked channels.
     SEASONS  One skeleton per tree, the same in every state, so the tree never moves when the season does.
              Shapes: full, thin (leaf-out), fall (half the clumps gone, whole clumps), bare. Colour comes from a
              ramp table per state; a tree turns clump by clump (each clump carries its turn order), so no
              in-between sheet is baked. seasonAt() is the pure function of (species, year fraction, tree number).
     SNOW     One threshold map per shape (pass 4's encoding), in three flat steps, on top faces and limb tops.
     SHADOW   The game's own way (SpriteShadow: the sprite's alpha sheared from the pivot). Each state's silhouette
              is its shadow shape; one cell and one pivot for every state keeps it on the trunk. castShadow().
     WIND     The skeleton is re-posed and re-rasterised; clumps move as whole shapes; the foot never moves.

   Unchanged from pass 4, on purpose (the contract): PPU 32 · bake scale 0.6 of true height · one view, 3/4 from
   the south at 40 deg · trunk-foot pivot · binary alpha, no AA, no keyline (ADR 0031) · species keys · stage keys
   and factors · true heights and crowns · mask order R key, G back rim, B depth, A coverage · view-space normals
   R x, G y-up, B toward camera · snow byte = cover x 254 at which the pixel turns · wind and phase encodings.

   globalThis.TreeRig6
     model(key, o)            skeleton + clumps for o = {variant, stage | size, shape}; cached
     frame(key, o)            G-buffer for one pose; o adds {sway 0-3, wind 0-1, state}
     channel(fr, name)        RGBA: albedo mask normal form snow wind phase            (the baked channels)
     light(fr, sky, o)        RGBA: the reference lighter; o = {state, turn, snow, lamps:[{east, south, up, ...}]}
     castShadow(fr, sky)      {x0, y0, w, h, a}: the frame's silhouette sheared from the foot, px from the pivot
     seasonAt(key, day, u)    {state, shape, from, to, turn, wind}: the season function
     sheetSpec(key, size) · cellOf(key, stage) · rampOf(key, state) · SPECIES · STATES · SHAPES · PALETTE      */
(function (root) {
  'use strict';

  const PPU = 32, SCALE = 0.6, M2PX = SCALE * PPU;
  const ELEV = 40, D2R = Math.PI / 180, CE = Math.cos(ELEV * D2R), SE = Math.sin(ELEV * D2R);
  const VARIANTS = 4, SWAY = 4, KEYLINE_DEFAULT = false;
  const MIN_SHAPE = 3;                                   // the smallest flat-toned foliage shape, px a side
  const STAGES = { sapling: 0.22, young: 0.45, pole: 0.70, mature: 1.00 };
  const STAGE_KEYS = ['sapling', 'young', 'pole', 'mature'];
  const SHAPES = ['full', 'thin', 'fall', 'bare'];
  const BANDS = 4;                                       // light is quantised to this many steps, engine and proof alike
  const HEIGHT_STEP_M = 1 / 8, EAST_STEP_M = 1 / 8;      // form channel units, TRUE metres

  const clamp = (v, a, b) => v < a ? a : v > b ? b : v;
  const lerp = (a, b, t) => a + (b - a) * t;
  const hashKey = (k) => { let h = 2166136261; for (let i = 0; i < k.length; i++) { h ^= k.charCodeAt(i); h = Math.imul(h, 16777619); } return h >>> 0; };
  const rngOf = (a) => function () { a |= 0; a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
  const h2r = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];
  const norm3 = (v) => { const l = Math.hypot(v[0], v[1], v[2]) || 1; return [v[0] / l, v[1] / l, v[2] / l]; };
  // world [east, south, up] -> view [x right, y DOWN, z toward camera]: pass 4's toView, unchanged
  const toView = (w) => [w[0], -w[2] * CE + w[1] * SE, w[2] * SE + w[1] * CE];
  const dirOf = (az, el) => { const c = Math.cos(el * D2R); return [Math.sin(az * D2R) * c, -Math.cos(az * D2R) * c, Math.sin(el * D2R)]; };

  // ---- PALETTE ----------------------------------------------------------------------------------
  // Every tone a ramp may use, and nothing else: the checker refuses any albedo or ramp tone off this list.
  // The first block is the project's 22-colour master ramp (art bible 4.1), the ones a tree uses. The second is
  // the tree EXTENSION: the master ramp has three greens, which cannot carry three species in four bands, and
  // no dark red. e1-e3 are pass 4's own species greens (spruce, maple, tamarack); e4 new leaf, e5 dark red. e6 and e7
  // are the LEAF red and orange: duller and browner than the buoy red and orange, which stay reserved for man-made
  // things so a buoy is still the brightest thing on screen beside an autumn hillside. No ramp uses red or orange.
  const PALETTE = {
    navy: '#16242E', stormG: '#3A4248', fogG: '#6E7A80', mist: '#A7B0B3', haze: '#A9C7D4', foam: '#E8EEF0',
    tar: '#241A14', wood: '#5A4632', drift: '#8A6F4E', sand: '#B49A74', canvas: '#D8C39A',
    kelp: '#243A2E', glass: '#4F8A6B', moss: '#7FA87E',
    red: '#C0392B', orange: '#E07B27', yellow: '#E8B23A', warm: '#F4D58D',
    e1: '#33614A', e2: '#3D6F30', e3: '#638A38', e4: '#A3BF52', e5: '#7E2A20', e6: '#A8432A', e7: '#C8752E',
  };
  const PALETTE_EXTENSION = ['e1', 'e2', 'e3', 'e4', 'e5', 'e6', 'e7'];   // the TREE SET: for trees only, not the master ramp
  const PAL_RGB = {}; for (const k in PALETTE) PAL_RGB[k] = h2r(PALETTE[k]);
  const R4 = (a, b, c, d) => [a, b, c, d];

  // ---- MATERIALS: the ramp table's columns ------------------------------------------------------
  const MAT = { NONE: 0, FOL_A: 1, FOL_B: 2, BARK: 3, TWIG: 4, SNOW: 5 };
  const MAT_KEYS = ['none', 'folA', 'folB', 'bark', 'twig', 'snow'];
  const SNOW_RAMP = R4('fogG', 'haze', 'foam', 'foam');

  // ---- STATES: what a tree can be on a given day ------------------------------------------------
  // shape = which baked shape the state draws; wind = how much of the species' sway it keeps.
  const STATES = {
    bare:    { shape: 'bare', wind: 0.45 },
    bud:     { shape: 'thin', wind: 0.60 },     // red maple: flower clusters before the leaf
    leafout: { shape: 'thin', wind: 0.80 },
    summer:  { shape: 'full', wind: 1.00 },
    flush:   { shape: 'full', wind: 1.00 },     // conifers: pale new tips in early summer
    peak:    { shape: 'full', wind: 1.00 },
    fall:    { shape: 'fall', wind: 0.75 },
  };
  const SNOW_WIND = 0.5;                         // a laden tree keeps this share of its state's sway at full cover

  // ---- SPECIES ----------------------------------------------------------------------------------
  // real / crown / dbh are pass 4's true metres. year = the season table: [state, first day], in days of the game's
  // 112-day year (four 28-day seasons; day 0 = the first day of EarlySpring, 28 HighSummer, 56 TheTurn, 84
  // HardWinter). A state runs to the next start. turnDays and stagger are days too.
  const SPECIES = [
    { key: 'RedSpruce', name: 'Red Spruce', latin: 'Picea rubens', form: 'spire', evergreen: true,
      real: 21, crown: 6.0, dbh: 0.55, wind: [0.040, 2.4],
      cb: 0.20, tiers: 10, taper: 0.80, droop: 0.34, gappy: 0.10, lean: 0.05, dead: 2, collar: true, plate: [0.56, 0.31, 0.21],
      ramps: {
        summer: { folA: R4('navy', 'kelp', 'e1', 'glass'), folB: R4('navy', 'navy', 'kelp', 'e1'), bark: R4('tar', 'tar', 'wood', 'drift'), twig: R4('tar', 'tar', 'wood', 'drift') },
        flush: { folA: R4('kelp', 'e1', 'glass', 'moss'), folB: R4('navy', 'navy', 'kelp', 'e1'), bark: R4('tar', 'tar', 'wood', 'drift'), twig: R4('tar', 'tar', 'wood', 'drift') },
      },
      year: [['summer', 0], ['flush', 24], ['summer', 40]], turnDays: 4, stagger: 3 },
    { key: 'RedMaple', name: 'Red Maple', latin: 'Acer rubrum', form: 'round', evergreen: false,
      real: 20, crown: 9.0, dbh: 0.60, wind: [0.045, 3.0],
      fork: 0.26, nP: 5, depthK: 0.62, trunkK: 1.2,
      ramps: {
        bare: { folA: R4('kelp', 'e1', 'e2', 'e3'), folB: R4('kelp', 'e1', 'e2', 'e3'), bark: R4('tar', 'wood', 'wood', 'drift'), twig: R4('tar', 'wood', 'drift', 'drift') },
        bud: { folA: R4('e5', 'e6', 'e6', 'e7'), folB: R4('e5', 'e5', 'e6', 'e6'), bark: R4('tar', 'wood', 'wood', 'drift'), twig: R4('tar', 'wood', 'drift', 'drift') },
        leafout: { folA: R4('e2', 'e3', 'e4', 'e4'), folB: R4('e2', 'e3', 'e3', 'e4'), bark: R4('tar', 'wood', 'wood', 'drift'), twig: R4('tar', 'wood', 'drift', 'drift') },
        summer: { folA: R4('kelp', 'e1', 'e2', 'e3'), folB: R4('kelp', 'e1', 'e2', 'e2'), bark: R4('tar', 'wood', 'wood', 'drift'), twig: R4('tar', 'wood', 'drift', 'drift') },
        peak: { folA: R4('e5', 'e6', 'e6', 'e7'), folB: R4('e5', 'e5', 'e6', 'e7'), bark: R4('tar', 'wood', 'wood', 'drift'), twig: R4('tar', 'wood', 'drift', 'drift') },
        fall: { folA: R4('tar', 'e5', 'wood', 'drift'), folB: R4('e5', 'e5', 'e6', 'e7'), bark: R4('tar', 'wood', 'wood', 'drift'), twig: R4('tar', 'wood', 'drift', 'drift') },
      },
      year: [['bare', 0], ['bud', 6], ['leafout', 14], ['summer', 21], ['peak', 64], ['fall', 72], ['bare', 78]], turnDays: 8, stagger: 5 },
    { key: 'Tamarack', name: 'Tamarack', latin: 'Larix laricina', form: 'larch', evergreen: false,
      real: 17, crown: 5.2, dbh: 0.40, wind: [0.056, 3.0],
      cb: 0.24, tiers: 9, taper: 0.72, droop: 0.10, gappy: 0.22, lean: 0.07, dead: 1, collar: false,
      ramps: {
        bare: { folA: R4('kelp', 'e2', 'e3', 'moss'), folB: R4('kelp', 'e2', 'e3', 'moss'), bark: R4('tar', 'tar', 'wood', 'drift'), twig: R4('tar', 'tar', 'wood', 'drift') },
        leafout: { folA: R4('e2', 'e3', 'e4', 'e4'), folB: R4('e3', 'e3', 'e4', 'e4'), bark: R4('tar', 'tar', 'wood', 'drift'), twig: R4('tar', 'tar', 'wood', 'drift') },
        summer: { folA: R4('kelp', 'e2', 'e3', 'moss'), folB: R4('kelp', 'e2', 'e3', 'e3'), bark: R4('tar', 'tar', 'wood', 'drift'), twig: R4('tar', 'tar', 'wood', 'drift') },
        peak: { folA: R4('drift', 'e7', 'yellow', 'yellow'), folB: R4('wood', 'drift', 'e7', 'yellow'), bark: R4('tar', 'tar', 'wood', 'drift'), twig: R4('tar', 'tar', 'wood', 'drift') },
        fall: { folA: R4('wood', 'drift', 'yellow', 'yellow'), folB: R4('tar', 'wood', 'drift', 'sand'), bark: R4('tar', 'tar', 'wood', 'drift'), twig: R4('tar', 'tar', 'wood', 'drift') },
      },
      year: [['bare', 0], ['leafout', 14], ['summer', 23], ['peak', 72], ['fall', 79], ['bare', 84]], turnDays: 6, stagger: 4 },
  ];
  const byKey = {}; SPECIES.forEach(s => { byKey[s.key] = s; s.worldH = s.real * M2PX; s.states = Object.keys(s.ramps); s.shapes = s.evergreen ? ['full'] : SHAPES.slice(); });
  const need = (key) => { const sp = byKey[key]; if (!sp) throw new Error('TreeRig6: unknown species key "' + key + '" (pass 6 draws ' + SPECIES.map(s => s.key).join(', ') + ')'); return sp; };
  const sizeOf = (o) => { o = o || {}; if (o.size != null) return +o.size; const st = o.stage || 'mature'; if (!(st in STAGES)) throw new Error('TreeRig6: unknown stage "' + st + '"'); return STAGES[st]; };
  const stageName = (size) => STAGE_KEYS.find(k => Math.abs(STAGES[k] - size) < 1e-6) || null;

  function rampOf(key, state) {
    const sp = need(key), r = sp.ramps[state]; if (!r) throw new Error('TreeRig6: ' + key + ' has no state "' + state + '"');
    return { none: null, folA: r.folA, folB: r.folB, bark: r.bark, twig: r.twig, snow: SNOW_RAMP };
  }

  // ---- THE SEASON FUNCTION ----------------------------------------------------------------------
  // day: day of the year, 0 = the first day of EarlySpring, fractions allowed. u: the per-tree number, 0-1, fixed
  // for the life of the tree (a hash of its placement). Pure: no clock, no random, no state.
  // A tree runs its species table shifted by (u - 0.5) x stagger days, so a hillside turns over days.
  // Colour changes inside one shape run clump by clump over turnDays ENDING on the next state's first day:
  // `turn` 0-1 is how far the tree is from ramp `from` to ramp `to`; a clump whose order byte is at or under
  // turn x 255 already wears `to`. Shape changes are a swap on the day. Snow is not here: it is weather.
  const YEAR_DAYS = 112;
  function seasonAt(key, day, u, yearDays) {
    const sp = need(key), Y = sp.year, D = yearDays || YEAR_DAYS, k = D / YEAR_DAYS;
    const d = (((day - ((u == null ? 0.5 : u) - 0.5) * sp.stagger * k) % D) + D) % D / k;
    let i = Y.length - 1; while (i > 0 && Y[i][1] > d) i--;
    const cur = Y[i][0]; let from = cur, to = cur, turn = 1;
    if (i + 1 < Y.length) {
      const nx = Y[i + 1], until = nx[1] - d;
      if (nx[0] !== cur && STATES[nx[0]].shape === STATES[cur].shape && until < sp.turnDays) { to = nx[0]; turn = clamp(1 - until / sp.turnDays, 0, 1); }
    }
    return { state: cur, shape: STATES[cur].shape, from, to, turn: +turn.toFixed(4), wind: STATES[cur].wind, day: +d.toFixed(3) };
  }

  // ---- GEOMETRY ---------------------------------------------------------------------------------
  // World px from the trunk foot: x east, y south (toward the camera), z up. 19.2 px a true metre.
  const bez = (a, c, b, t) => { const s = 1 - t; return [s * s * a[0] + 2 * s * t * c[0] + t * t * b[0], s * s * a[1] + 2 * s * t * c[1] + t * t * b[1], s * s * a[2] + 2 * s * t * c[2] + t * t * b[2]]; };
  const add = (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]];
  const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
  const mul = (a, k) => [a[0] * k, a[1] * k, a[2] * k];

  function newTree(sp, size, variant) {
    const H = Math.max(26, sp.worldH * size), cw = Math.max(14, sp.crown * M2PX * size);
    return { sp, size, variant, H, cw, limbs: [], clumps: [], tips: [], groups: 0 };
  }
  // a limb: quadratic bezier a-c-b, radius r0 -> r1, wind group g (limbs of one group sway on one phase)
  function limb(T, a, c, b, r0, r1, mat, g, level) { const L = { a, c, b, r0, r1, mat, g, level: level || 0, idx: T.limbs.length }; T.limbs.push(L); return L; }
  // a clump: ellipsoid lobes sharing one id. c centre, r [rx, ry, rz], yaw about z, kind sets its stock face normals
  function clump(T, c, r, yaw, mat, g, o) {
    o = o || {};
    const C = { c, r, yaw: yaw || 0, mat, g, lobes: o.lobes || [], env: o.env || [0, 0, 0], rank: o.rank == null ? 0.5 : o.rank, keep: o.keep == null ? 0.5 : o.keep, kind: o.kind || 'puff', idx: T.clumps.length };
    T.clumps.push(C); return C;
  }
  function puffLobes(rng, r, n, flat) {   // lobes round the upper rim and the front of a puff
    const out = [];
    for (let i = 0; i < n; i++) {
      const a = (i + 0.5 * rng()) / n * Math.PI * 1.5 - Math.PI * 0.25, k = 0.56 + 0.16 * rng(), d = 0.58 + 0.12 * rng();
      out.push({ o: [Math.cos(a) * r[0] * d, (rng() - 0.25) * r[1] * 0.7, Math.sin(a) * r[2] * d * (flat || 1)], r: [Math.max(2.2, r[0] * k), Math.max(2.2, r[1] * k), Math.max(2.0, r[2] * k)] });
    }
    return out;
  }

  // ROUND BROADLEAF (red maple): a short bole, ascending limbs that arch out to a rounded crown, every limb
  // ending in a fan of twigs. The clumps sit on the limb ends; the bare tree is this skeleton with none.
  function buildRound(sp, size, variant) {
    const T = newTree(sp, size, variant), rng = rngOf(hashKey(sp.key) + variant * 7919 + 11), H = T.H, cw = T.cw, dk = sp.depthK;
    const young = size < 0.35, mid = size < 0.6;
    const forkH = H * (sp.fork + (rng() - 0.5) * 0.05), rT = Math.max(1.1, sp.dbh * M2PX * 0.5 * size * sp.trunkK);
    const lean = (rng() - 0.5) * 0.06 * H, F = [lean, 0, forkH];
    limb(T, [0, 0, 0], [lean * 0.3, 0, forkH * 0.5], F, rT * 1.25, rT * 0.86, MAT.BARK, 0, 0);
    const crownH = H - forkH, Cc = [lean, 0, forkH + crownH * 0.50], Rx = cw / 2, Ry = cw / 2 * dk, Rz = crownH * 0.56;
    T.env = { c: Cc, r: [Rx, Ry, Rz] };
    const nP = young ? 3 : mid ? 4 : sp.nP, a0 = rng() * 6.28;
    const rC = clamp(cw * (young ? 0.27 : mid ? 0.22 : 0.185), 5, 34);
    const ends = [];
    const twigFan = (E, dir, g, n, len) => {
      for (let i = 0; i < n; i++) {
        const sp_ = (i - (n - 1) / 2) * 0.62 + (rng() - 0.5) * 0.3, ca = Math.cos(sp_), sa = Math.sin(sp_);
        const d = norm3([dir[0] * ca - dir[2] * sa * 0.8, dir[1] + (rng() - 0.5) * 0.5, dir[2] * ca + dir[0] * sa * 0.8 + 0.35]);
        const L = len * (0.75 + 0.5 * rng()), b = add(E, mul(d, L)), c = add(add(E, mul(d, L * 0.5)), [0, 0, L * 0.12]);
        limb(T, E, c, b, 0.62, 0.5, MAT.TWIG, g, 3);
        T.tips.push({ c: b, g });
        if (!young && rng() < 0.7) { const s2 = rng() < 0.5 ? 1 : -1, m = bez(E, c, b, 0.55), b2 = add(m, [s2 * L * 0.42, (rng() - 0.5) * L * 0.2, L * 0.34]); limb(T, m, add(m, [s2 * L * 0.2, 0, L * 0.22]), b2, 0.5, 0.5, MAT.TWIG, g, 3); T.tips.push({ c: b2, g }); }
      }
    };
    const endClump = (E, g, k, mat) => {
      const r = [rC * k, rC * k * 0.85, rC * k * 0.88];
      const out = norm3([(E[0] - Cc[0]) / Rx, (E[1] - Cc[1]) / Ry, (E[2] - Cc[2]) / Rz]);
      const hN = clamp((E[2] - forkH) / crownH, 0, 1), rN = clamp(Math.hypot((E[0] - Cc[0]) / Rx, (E[1] - Cc[1]) / Ry), 0, 1);
      return clump(T, add(E, [0, 0, r[2] * 0.15]), r, 0, mat, g, { lobes: puffLobes(rng, r, young ? 3 : 4 + (rng() < 0.5 ? 1 : 0)), env: out, rank: 0.55 * hN + 0.45 * rN + (rng() - 0.5) * 0.3 });
    };
    for (let i = 0; i <= nP; i++) {
      const g = ++T.groups, leader = i === nP;
      const az = a0 + i / nP * 6.283 + (rng() - 0.5) * 0.5, ca = Math.cos(az), sa = Math.sin(az);
      const reach = leader ? 0.12 : 0.62 + 0.16 * rng(), top = leader ? 0.74 : -0.10 + 0.62 * rng();
      const E = [Cc[0] + ca * Rx * reach, Cc[1] + sa * Ry * reach, Cc[2] + Rz * top];
      const C = [F[0] + (E[0] - F[0]) * 0.30, F[1] + (E[1] - F[1]) * 0.30, F[2] + (E[2] - F[2]) * 0.62];
      const r0 = rT * (leader ? 0.62 : 0.56), r1 = Math.max(0.7, rT * 0.22);
      limb(T, F, C, E, r0, r1, MAT.BARK, g, 1);
      const dirE = norm3(sub(E, C));
      twigFan(E, dirE, g, young ? 2 : 3, cw * 0.11);
      ends.push(endClump(E, g, leader ? 1.0 : 1.05, i % 2 ? MAT.FOL_A : MAT.FOL_B));
      const nS = young ? 1 : mid ? 2 : 3;
      for (let j = 0; j < nS && !leader; j++) {
        const t = 0.38 + j * 0.2 + rng() * 0.08, S = bez(F, C, E, t), side = (j % 2 ? 1 : -1) * (0.55 + 0.4 * rng());
        const az2 = az + side, rr = 0.80 + 0.16 * rng(), tp = j === 0 ? -0.62 + 0.25 * rng() : j === 1 ? -0.25 + 0.4 * rng() : 0.2 + 0.5 * rng();
        const E2 = [Cc[0] + Math.cos(az2) * Rx * rr, Cc[1] + Math.sin(az2) * Ry * rr, Cc[2] + Rz * tp];
        const C2 = [S[0] + (E2[0] - S[0]) * 0.45, S[1] + (E2[1] - S[1]) * 0.45, S[2] + (E2[2] - S[2]) * 0.62 + Rx * 0.08];
        limb(T, S, C2, E2, Math.max(0.8, r0 * (0.62 - j * 0.1)), 0.6, MAT.BARK, g, 2);
        twigFan(E2, norm3(sub(E2, C2)), g, young ? 2 : 3, cw * 0.10);
        ends.push(endClump(E2, g, 0.86 + 0.2 * rng(), (i + j) % 2 ? MAT.FOL_B : MAT.FOL_A));
      }
    }
    // the heart of the crown: a few clumps across its face so the crown closes and the far limbs do not show through
    const nFill = young ? 2 : mid ? 4 : 7;
    for (let i = 0; i < nFill; i++) {
      const a = rng() * 6.283, rr = 0.15 + 0.3 * rng();
      const E = [Cc[0] + Math.cos(a) * Rx * rr, Cc[1] + Ry * (0.2 + 0.45 * rng()), Cc[2] + Rz * (-0.55 + 1.1 * (i + rng()) / nFill)];
      const c = endClump(E, 1 + (i % T.groups), 1.18, i % 2 ? MAT.FOL_A : MAT.FOL_B); c.fill = true; c.rank -= 0.25;
    }
    rankClumps(T);
    return T;
  }

  // SPIRE (red spruce) and LARCH (tamarack): one straight stem, whorls of boughs. A spruce bough is a
  // drooping plate with a lifted tip and a dark collar of foliage round the stem; a tamarack bough is a
  // thin level limb with a few soft tufts and spur twigs, and the stem shows all the way up.
  function buildSpire(sp, size, variant) {
    const T = newTree(sp, size, variant), rng = rngOf(hashKey(sp.key) + variant * 7919 + 23), H = T.H, cw = T.cw, larch = sp.form === 'larch';
    const rT = Math.max(1.1, sp.dbh * M2PX * 0.5 * size * 1.1), lean = (rng() - 0.5) * 2 * sp.lean * H;
    const top = [lean, 0, H], bow = [lean * 0.25 + (rng() - 0.5) * H * 0.02, 0, H * 0.5];
    limb(T, [0, 0, 0], bow, top, rT * 1.2, 0.55, MAT.BARK, 0, 0);
    const stem = (z) => bez([0, 0, 0], bow, top, clamp(z / H, 0, 1));
    const cbH = H * sp.cb, n = clamp(Math.round(sp.tiers * Math.pow(size, 0.45)), 4, sp.tiers), Rmax = cw / 2;
    T.env = { c: [lean * 0.5, 0, (cbH + H) / 2], r: [Rmax, Rmax, (H - cbH) / 2], cone: true, cbH, H };
    const a0 = rng() * 6.28;
    // stubs of dead lower boughs under the live crown
    for (let d = 0; d < sp.dead && size > 0.3; d++) {
      const z = cbH * (0.45 + 0.5 * (d + rng()) / sp.dead), S = stem(z), az = rng() * 6.283, L = Rmax * (0.25 + 0.2 * rng());
      const E = [S[0] + Math.cos(az) * L, S[1] + Math.sin(az) * L * 0.6, z - L * 0.15];
      limb(T, S, [(S[0] + E[0]) / 2, (S[1] + E[1]) / 2, z + L * 0.05], E, 0.7, 0.5, MAT.TWIG, 0, 2);
    }
    for (let k = 0; k < n; k++) {
      const u = k / n, z = cbH + (H * 0.94 - cbH) * (1 - Math.pow(1 - u, 1.22)) + (larch ? (rng() - 0.5) * H * 0.02 : 0);
      const Rk = Math.max(larch ? 5 : 6, Rmax * Math.pow(1 - u, sp.taper) * (0.9 + 0.2 * rng())), S = stem(z);
      const zNext = cbH + (H * 0.94 - cbH) * (1 - Math.pow(1 - (k + 1) / n, 1.22)), gap = Math.max(5, zNext - z);
      const m = clamp(Math.round(Rk / (larch ? 9 : 7)) + 2, 3, larch ? 5 : 7);
      if (sp.collar && Rk > 9) {
        const r = [Rk * 0.46, Rk * 0.46, Math.max(3.5, gap * 0.52)];
        clump(T, [S[0], S[1], z + gap * 0.1], r, 0, MAT.FOL_B, 0, { env: [0, 0.3, 0.2], rank: 0.2 + 0.6 * u, kind: 'collar', keep: 1 });
      }
      for (let j = 0; j < m; j++) {
        if (rng() < sp.gappy && k > 0) continue;
        const g = ++T.groups, az = a0 + k * 2.1 + (j + (rng() - 0.5) * 0.5) / m * 6.283, ca = Math.cos(az), sa = Math.sin(az);
        const L = Rk * (0.82 + 0.3 * rng()), drop = sp.droop * L * (0.6 + 0.5 * (1 - u));
        const E = [S[0] + ca * L, S[1] + sa * L, z - drop + L * 0.06];
        const C = [S[0] + ca * L * 0.5, S[1] + sa * L * 0.5, z + L * (larch ? 0.10 : 0.16)];
        limb(T, S, C, E, Math.max(0.7, rT * 0.2 * (1 - u) + 0.6), 0.5, larch ? MAT.TWIG : MAT.BARK, g, 1);
        const out = norm3([ca, sa, 0.25]);
        if (larch) {
          // tufts along the bough, and spur twigs that are the bare tree's texture
          const nT = Rk > 18 ? 3 : 2;
          for (let q = 0; q < nT; q++) {
            const t = (q + 0.9) / (nT + 0.4), P = bez(S, C, E, t), r0 = clamp(Rk * (0.24 - 0.03 * q) * (0.9 + 0.3 * rng()), 3.2, 11);
            const r = [r0 * 1.25, r0, r0 * 0.78];
            clump(T, [P[0], P[1], P[2] - r[2] * 0.25], r, az, (q + j) % 2 ? MAT.FOL_A : MAT.FOL_B, g, { lobes: puffLobes(rng, r, 2, 0.8), env: out, rank: 0.5 * u + 0.5 * t + (rng() - 0.5) * 0.3 });
            const sgn = q % 2 ? 1 : -1, tw = [P[0] - sa * sgn * r0 * 0.9, P[1] + ca * sgn * r0 * 0.9, P[2] - r0 * 0.55];
            limb(T, P, [(P[0] + tw[0]) / 2, (P[1] + tw[1]) / 2, P[2] - r0 * 0.1], tw, 0.5, 0.5, MAT.TWIG, g, 3); T.tips.push({ c: tw, g });
          }
          T.tips.push({ c: E, g });
        } else {
          const r = [Math.max(4.5, L * sp.plate[0]), Math.max(4, L * sp.plate[1]), Math.max(3.4, L * sp.plate[2])];
          const P = bez(S, C, E, 0.62), lobes = [];
          lobes.push({ o: [r[0] * 0.72, 0, -r[2] * 0.15 + L * 0.07], r: [Math.max(3, r[0] * 0.5), Math.max(3, r[1] * 0.62), Math.max(2.6, r[2] * 0.7)] });      // the lifted tip
          lobes.push({ o: [r[0] * 0.05, r[1] * 0.45, -r[2] * 0.75], r: [Math.max(3, r[0] * 0.55), Math.max(3, r[1] * 0.5), Math.max(2.6, r[2] * 0.75)] });      // the hang
          if (r[0] > 9) lobes.push({ o: [-r[0] * 0.5, -r[1] * 0.3, -r[2] * 0.6], r: [Math.max(3, r[0] * 0.45), Math.max(3, r[1] * 0.5), Math.max(2.6, r[2] * 0.7)] });
          clump(T, P, r, az, j % 2 ? MAT.FOL_A : MAT.FOL_A, g, { lobes, env: out, rank: 0.5 + 0.4 * u + (rng() - 0.5) * 0.2, kind: 'plate' });
        }
      }
    }
    // the leader
    const g = ++T.groups, zt = H * 0.94;
    if (larch) {
      T.tips.push({ c: top, g });
    } else {
      const r1 = [Math.max(4, Rmax * 0.14), Math.max(4, Rmax * 0.14), Math.max(5, H * 0.035)];
      clump(T, add(stem(zt - r1[2] * 0.6), [0, 0, 0]), r1, 0, MAT.FOL_A, g, { env: [0, 0.2, 1], rank: 0.9, kind: 'collar' });
      const r2 = [3.2, 3.2, Math.max(4.2, H * 0.03)];
      clump(T, add(stem(zt + r1[2] * 0.7), [0, 0, 0]), r2, 0, MAT.FOL_A, g, { env: [0, 0.2, 1], rank: 0.95, kind: 'collar' });
    }
    rankClumps(T);
    return T;
  }
  // order: 0 = the first clump to change (top and outside), 1 = the last. A stable sort, so it is the tree's own.
  function rankClumps(T) {
    const s = T.clumps.slice().sort((a, b) => b.rank - a.rank || a.idx - b.idx), n = Math.max(1, s.length - 1);
    s.forEach((c, i) => { c.order = i / n; c.orderByte = 1 + Math.round(c.order * 253); });
  }

  // a SHAPE of the tree: the same skeleton, a different set of clumps
  function shapeClumps(T, shape) {
    if (shape === 'bare') return [];
    if (shape === 'full') return T.clumps;
    if (shape === 'thin') return T.clumps.map(c => Object.assign({}, c, { r: mul(c.r, c.kind === 'collar' ? 0.7 : 0.56).map(v => Math.max(2.4, v)), lobes: c.lobes.slice(0, 2).map(l => ({ o: mul(l.o, 0.58), r: mul(l.r, 0.58).map(v => Math.max(2.0, v)) })) }));
    if (shape === 'fall') return T.clumps.filter(c => c.order > 0.5).map(c => Object.assign({}, c, { r: mul(c.r, 0.9), lobes: c.lobes.slice(0, 3) }));
    throw new Error('TreeRig6: unknown shape "' + shape + '"');
  }

  const MODELS = new Map();
  function model(key, o) {
    o = o || {}; const sp = need(key), size = sizeOf(o), variant = (o.variant | 0) % VARIANTS, id = key + '|' + size + '|' + variant;
    let T = MODELS.get(id);
    if (!T) { T = sp.form === 'round' ? buildRound(sp, size, variant) : buildSpire(sp, size, variant); T.key = key; MODELS.set(id, T); }
    return T;
  }

  // ---- WIND POSE --------------------------------------------------------------------------------
  // One field for every point of the tree. Zero at the ground (the foot never moves); the trunk term grows
  // as (z / H)^1.8; each limb group adds a sway on its own phase that grows with distance from the stem.
  function poseFn(T, sway, wind, stiff) {
    const sp = T.sp, w = clamp(wind == null ? 0.5 : wind, 0, 1) * (stiff == null ? 1 : stiff), ph = (sway || 0) / SWAY * 6.2832;
    const bend = sp.wind[0] * T.H * w, la = sp.wind[1] * T.H / 300 * w;
    if (w <= 0 || (sway | 0) === 0) return { at: (P) => P, w, id: true };
    return { w, at: (P, g) => {
      const hz = Math.pow(clamp(P[2] / T.H, 0, 1), 1.8), r = Math.hypot(P[0] - (T.env ? T.env.c[0] : 0), P[1]) / (T.cw / 2);
      const gp = ph + (g || 0) * 2.399;
      const dx = bend * hz * (0.35 * w + 0.5 * Math.sin(ph)) + (g ? la * Math.pow(clamp(r, 0, 1.3), 1.2) * Math.sin(gp) : 0);
      const dz = g ? -0.4 * la * clamp(r, 0, 1.3) * Math.sin(gp + 1.1) : 0;
      return [P[0] + dx, P[1], P[2] + dz];
    } };
  }
  function windReach(sp, size) { const H = Math.max(26, sp.worldH * size); return Math.ceil(sp.wind[0] * H * 0.85 + sp.wind[1] * H / 300 * 1.3) + 2; }

  // ---- CELL AND PIVOT ---------------------------------------------------------------------------
  // One cell per species and stage, the union of every shape, variant and sway pose, so a tree keeps its
  // cell and its pivot through the whole year. The pivot is the trunk-foot column, on the foot row.
  function boundsOf(T) {
    let x0 = 0, x1 = 0, y0 = 0, y1 = 0;
    const acc = (P, r) => { const sx = P[0], sy = -P[2] * CE + P[1] * SE; x0 = Math.min(x0, sx - r); x1 = Math.max(x1, sx + r); y0 = Math.min(y0, sy - r); y1 = Math.max(y1, sy + r); };
    for (const L of T.limbs) for (let t = 0; t <= 1; t += 0.125) acc(bez(L.a, L.c, L.b, t), Math.max(1, lerp(L.r0, L.r1, t)));
    for (const C of T.clumps) { const rr = Math.max(C.r[0], C.r[1], C.r[2]); acc(C.c, rr); for (const l of C.lobes) acc(add(C.c, rot(l.o, C.yaw)), Math.max(l.r[0], l.r[1], l.r[2])); }
    return { x0, x1, y0, y1 };
  }
  const rot = (v, yaw) => { const c = Math.cos(yaw), s = Math.sin(yaw); return [v[0] * c - v[1] * s, v[0] * s + v[1] * c, v[2]]; };
  const CELLS = new Map();
  function cellOf(key, stageOrSize) {
    const sp = need(key), size = typeof stageOrSize === 'number' ? stageOrSize : sizeOf({ stage: stageOrSize || 'mature' }), id = key + '|' + size;
    let c = CELLS.get(id); if (c) return c;
    let x0 = 0, x1 = 0, y0 = 0, y1 = 0;
    for (let v = 0; v < VARIANTS; v++) { const b = boundsOf(model(key, { size, variant: v })); x0 = Math.min(x0, b.x0); x1 = Math.max(x1, b.x1); y0 = Math.min(y0, b.y0); y1 = Math.max(y1, b.y1); }
    const reach = windReach(sp, size), left = Math.ceil(-x0) + reach + 2, right = Math.ceil(x1) + reach + 2, up = Math.ceil(-y0) + 3, pad = Math.ceil(y1) + 2;
    c = { w: left + right + 1, h: up + pad + 1, pivot: [left, up], pad, windPad: reach };
    CELLS.set(id, c); return c;
  }
  function sheetSpec(key, size) {
    if (typeof size !== 'number') throw new Error('TreeRig6.sheetSpec takes the stage FACTOR (STAGES.mature = 1), not the stage name');
    const sp = need(key), c = cellOf(key, size);
    const w = c.w * VARIANTS, h = c.h * SWAY;
    return { cell: [c.w, c.h], pivot: c.pivot.slice(), pad: c.pad, windPad: c.windPad, w, h, fits: w <= 2048 && h <= 2048,
      metres: +(sp.real * SCALE * size).toFixed(2), trueMetres: +(sp.real * size).toFixed(2), restSheet: [w, c.h] };
  }

  // ---- RASTER: the G-buffer ---------------------------------------------------------------------
  const FACE = { TOP: 0, LEFT: 1, FRONT: 2, RIGHT: 3, UNDER: 4 };
  const FACE_N = [[0, 0.12, 1], [-0.86, 0.42, 0.12], [0, 1, 0.16], [0.86, 0.42, 0.12], [0, 0.55, -0.84]];
  const LOBE_W = 0.6;                                                   // how much a lobe bends the face boundary
  const ENV_W = 0.55;                                                   // how much of a clump's normal is the crown's
  const WOOD_N = [[0, 0.3, 1], [-0.80, 0.56, 0.16], [0, 1, 0.12], [0.80, 0.56, 0.16], [0, 0.6, -0.8]];

  function frame(key, o) {
    o = o || {};
    const sp = need(key), size = sizeOf(o), T = model(key, o);
    const state = o.state || null, shape = o.shape || (state ? STATES[state].shape : 'full');
    if (sp.shapes.indexOf(shape) < 0) throw new Error('TreeRig6: ' + key + ' has no shape "' + shape + '"');
    const stiff = (state ? STATES[state].wind : shape === 'bare' ? STATES.bare.wind : shape === 'fall' ? STATES.fall.wind : shape === 'thin' ? STATES.leafout.wind : 1) * (1 - (1 - SNOW_WIND) * clamp(o.snow || 0, 0, 1));
    const pose = poseFn(T, o.sway | 0, o.wind, stiff);
    const cell = cellOf(key, size), W = cell.w, Hh = cell.h, px = cell.pivot[0], py = cell.pivot[1], N = W * Hh;
    const depth = new Float32Array(N).fill(-1e9), part = new Int16Array(N).fill(-1), face = new Uint8Array(N), mat = new Uint8Array(N), hz = new Float32Array(N);
    const parts = [];   // {kind, mat, c (centre), n[5] (face normals, world), order, g}

    // limbs first: sampled spheres
    for (const L of T.limbs) {
      const a = L.a, c = L.c, b = L.b, lg = L.level > 0 ? L.g : 0;   // each sampled point is posed, so the foot is exactly still
      const pid = parts.length; parts.push({ kind: 'limb', mat: L.mat, limb: L, n: WOOD_N.map(norm3), c: pose.at(bez(a, c, b, 0.5), lg), orderByte: 0, g: L.g, level: L.level });
      const len = Math.hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]) + Math.hypot(c[0] - (a[0] + b[0]) / 2, c[1] - (a[1] + b[1]) / 2, c[2] - (a[2] + b[2]) / 2);
      const steps = Math.max(2, Math.ceil(len * 2.2)), flat = Math.abs(b[2] - a[2]) < 1.2 * Math.hypot(b[0] - a[0], b[1] - a[1]);
      for (let s = 0; s <= steps; s++) {
        const t = s / steps, P = pose.at(bez(a, c, b, t), lg); let r = lerp(L.r0, L.r1, t);
        if (L.level === 0 && t < 0.06) r *= 1 + (0.06 - t) * 5;            // the root flare
        const sx = px + P[0], sy = py - P[2] * CE + P[1] * SE, dP = P[1] * CE + P[2] * SE;
        if (r < 0.8) {
          const X = Math.round(sx), Y = Math.round(sy); if (X < 0 || Y < 0 || X >= W || Y >= Hh) continue;
          const i = Y * W + X; if (dP > depth[i]) { depth[i] = dP; part[i] = pid; face[i] = FACE.FRONT; mat[i] = L.mat; hz[i] = P[2]; }
          continue;
        }
        const rr = Math.max(r, 1.0), x0 = Math.floor(sx - rr), x1 = Math.ceil(sx + rr), y0 = Math.floor(sy - rr), y1 = Math.ceil(sy + rr);
        for (let Y = y0; Y <= y1; Y++) for (let X = x0; X <= x1; X++) {
          if (X < 0 || Y < 0 || X >= W || Y >= Hh) continue;
          if (L.level === 0 && Y > py + Math.max(1, Math.round(L.r0 * 0.42))) continue;   // the foot is cut flat: the near root flare, no more
          const dx = X + 0.5 - sx - 0.5, dy = Y + 0.5 - sy - 0.5, d2 = dx * dx + dy * dy; if (d2 > rr * rr) continue;
          const i = Y * W + X, dd = dP + Math.sqrt(rr * rr - d2); if (dd <= depth[i]) continue;
          const nx = dx / rr, ny = dy / rr;
          let f = rr < 1.5 ? FACE.FRONT : rr >= 4.5 ? (nx < -0.3 ? FACE.LEFT : nx > 0.3 ? FACE.RIGHT : FACE.FRONT) : (nx < 0 ? FACE.LEFT : FACE.RIGHT);
          if (flat && rr >= 1.0 && ny < -0.35 && L.level > 0) f = FACE.TOP;
          depth[i] = dd; part[i] = pid; face[i] = f; mat[i] = L.mat; hz[i] = P[2];
        }
      }
    }
    // clumps: ray-cast ellipsoid lobes, nearest hit wins, the hit's own normal picks the FACE
    const CL = shapeClumps(T, shape), ell = [];
    for (const C of CL) {
      const cc = pose.at(C.c, C.g), pid = parts.length, e = norm3(C.env);
      const stock = C.kind === 'plate' ? [[0, 0.1, 1], [-0.8, 0.45, 0.25], [0, 1, 0.2], [0.8, 0.45, 0.25], [0, 0.5, -0.86]] : FACE_N;
      const wEnv = C.kind === 'collar' ? 0.3 : ENV_W;
      parts.push({ kind: 'clump', mat: C.mat, clump: C, c: cc, n: stock.map(n => norm3([n[0] + e[0] * wEnv, n[1] + e[1] * wEnv * 0.6, n[2] + e[2] * wEnv * 0.5])), orderByte: C.orderByte, g: C.g });
      const lobes = [{ o: [0, 0, 0], r: C.r }].concat(C.lobes);
      for (const l of lobes) ell.push({ pid, mc: cc, mr: C.r, c: add(cc, rot(l.o, C.yaw)), r: l.r, yaw: C.yaw, main: l.o[0] === 0 && l.o[1] === 0 && l.o[2] === 0 });
    }
    for (const E of ell) {
      const cy = Math.cos(-E.yaw), syw = Math.sin(-E.yaw), rm = Math.max(E.r[0], E.r[1], E.r[2]);
      const sx = px + E.c[0], sy = py - E.c[2] * CE + E.c[1] * SE;
      const x0 = Math.max(0, Math.floor(sx - rm - 1)), x1 = Math.min(W - 1, Math.ceil(sx + rm + 1)), y0 = Math.max(0, Math.floor(sy - rm - 1)), y1 = Math.min(Hh - 1, Math.ceil(sy + rm + 1));
      // view direction (toward the camera) in the lobe's own frame
      const Vx = CE * -syw, Vy = CE * cy, Vz = SE, vx = (0 * cy) + Vx, vyl = Vy;
      const ax = vx / E.r[0], ay = vyl / E.r[1], az = Vz / E.r[2], A = ax * ax + ay * ay + az * az;
      for (let Y = y0; Y <= y1; Y++) for (let X = x0; X <= x1; X++) {
        const u = X + 0.5 - px - 0.5, v = Y + 0.5 - py - 0.5;
        // the point of this pixel's ray at view depth 0: (u, v SE, -v CE)
        const ox = u - E.c[0], oy = v * SE - E.c[1], oz = -v * CE - E.c[2];
        const lx = (ox * cy - oy * syw) / E.r[0], ly = (ox * syw + oy * cy) / E.r[1], lz = oz / E.r[2];
        const B = 2 * (lx * ax + ly * ay + lz * az), Cq = lx * lx + ly * ly + lz * lz - 1, disc = B * B - 4 * A * Cq;
        if (disc < 0) continue;
        const t = (-B + Math.sqrt(disc)) / (2 * A), i = Y * W + X;
        if (t <= depth[i]) continue;
        // the FACE comes from where the hit sits on the CLUMP (not on its lobe), so a clump has one top, one
        // under and three sides however many lobes shape its outline
        const wx = u - E.mc[0], wy = v * SE + t * CE - E.mc[1], wz = -v * CE + t * SE - E.mc[2];
        const qx = (wx * cy - wy * syw) / (E.mr[0] * E.mr[0]), qy = (wx * syw + wy * cy) / (E.mr[1] * E.mr[1]), qz = wz / (E.mr[2] * E.mr[2]);
        const c2 = Math.cos(E.yaw), s2 = Math.sin(E.yaw); let nx = qx * c2 - qy * s2, ny = qx * s2 + qy * c2, nz = qz; const nl = Math.hypot(nx, ny, nz) || 1; nx /= nl; ny /= nl; nz /= nl;
        { const lx2 = (lx + ax * t) / E.r[0], ly2 = (ly + ay * t) / E.r[1], lz2 = (lz + az * t) / E.r[2], ll = Math.hypot(lx2, ly2, lz2) || 1, k = LOBE_W / ll;
          nx += (lx2 * c2 - ly2 * s2) * k; ny += (lx2 * s2 + ly2 * c2) * k; nz += lz2 * k; const n2 = Math.hypot(nx, ny, nz) || 1; nx /= n2; ny /= n2; nz /= n2; }
        const f = nz > 0.62 ? FACE.TOP : nz < -0.3 ? FACE.UNDER : nx < -0.45 ? FACE.LEFT : nx > 0.45 ? FACE.RIGHT : FACE.FRONT;
        depth[i] = t; part[i] = E.pid; face[i] = f; mat[i] = parts[E.pid].mat; hz[i] = -v * CE * 0 + (E.c[2] + (lz + az * t) * E.r[2]);
      }
    }
    // self-shadow: how many clumps stand over this point (0, 1, 2+). A ray straight up, against the main lobes.
    const occ = new Uint8Array(N), mains = ell.filter(e => e.main);
    for (let Y = 0; Y < Hh; Y++) for (let X = 0; X < W; X++) {
      const i = Y * W + X; if (part[i] < 0) continue;
      const d = depth[i], u = X - px, v = Y - py, P = [u, v * SE + d * CE, -v * CE + d * SE]; let n = 0;
      for (const E of mains) {
        if (E.pid === part[i] || E.c[2] + E.r[2] < P[2] + 1) continue;
        const cy = Math.cos(-E.yaw), sw = Math.sin(-E.yaw), ox = P[0] - E.c[0], oy = P[1] - E.c[1];
        const lx = (ox * cy - oy * sw) / (E.r[0] * 0.92), ly = (ox * sw + oy * cy) / (E.r[1] * 0.92); if (lx * lx + ly * ly >= 1) continue;
        if (E.c[2] > P[2] && E.c[2] - E.r[2] - P[2] < 2.2 * E.r[2] + 8) { n++; if (n >= 2) break; }
      }
      occ[i] = n;
    }
    const fr = { key, sp, T, size, stage: stageName(size), shape, state, variant: T.variant, sway: o.sway | 0, w: W, h: Hh, pivot: cell.pivot.slice(), cell, depth, part, face, mat, hz, occ, parts, removed: 0, merged: 0, brk: new Uint8Array(N), leaf: new Int32Array(N), leaves: 0 };
    tidy(fr);
    if (o.leaf !== false) leaves(fr);
    finish(fr);
    return fr;
  }

  // ---- LEAVES: pass 4's leaf read, on the clump form ------------------------------------------------
  // Each clump's surface is laid with leaf stamps (pass 4's stencils and grain, per species) on a jittered lattice
  // that rides the clump, lower stamps over upper. A leaf is FLAT: it takes the one face and self-shadow step
  // under its own centre, and may carry a tone break of one step (darker, or more rarely lighter). What shows
  // between leaves is the clump's base, one step darker. Leaves overhang whatever is behind their clump, so the
  // outline of a crown and of every clump in it is cut by leaf shapes. Nothing here is light: the break is a
  // step offset the lighter applies (form B bits 2-3: 0 none, 1 one step darker, 2 one step lighter).
  const LEAF_ST = {
    needle: [['..o..o.', 'ooooooo', '.oooooo'], ['.o..o..', 'oooooo.', 'ooooooo', '..o.o..'], ['o.o....', 'oooooo.', '.oooooo']],
    tuft:   [['.o.o.', 'ooooo', '.ooo.', '.o.o.'], ['.o.', 'ooo', 'ooo', '.o.'], ['o.o.', '.oo.', 'oooo', '.o.o']],
    maple:  [['o.o.o', 'ooooo', '.ooo.', '..o..'], ['.o.o', 'oooo', 'oooo', '.oo.'], ['o.o.o', 'ooooo', 'ooooo', '.ooo.', '..o..']],
  };
  const LEAF_SH = {};
  for (const k in LEAF_ST) { LEAF_SH[k] = []; for (const rows of LEAF_ST[k]) for (const mir of [false, true]) { const h = rows.length, w = rows[0].length, px = [];
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (rows[y][mir ? w - 1 - x : x] !== '.') px.push([x - (w >> 1), y - (h >> 1)]); LEAF_SH[k].push(px); } }
  const GRAINS = {   // lattice pitch px · rotation · jitter · share of leaves a step darker · share a step lighter
    RedSpruce: { st: 'needle', w: 4.6, h: 2.6, rot: -0.62, jit: 0.60, dark: 0.16, light: 0.05 },
    RedMaple:  { st: 'maple',  w: 4.3, h: 3.2, rot: -0.30, jit: 0.75, dark: 0.24, light: 0.10 },
    Tamarack:  { st: 'tuft',   w: 2.9, h: 2.8, rot:  0.60, jit: 0.80, dark: 0.18, light: 0.06 },
  };
  function lh(a, b, c) { let x = (Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(c | 0, 1274126177)) | 0; x = Math.imul(x ^ (x >>> 13), 1103515245); x ^= x >>> 16; return (x >>> 0) / 4294967296; }
  function leaves(fr) {
    const G = GRAINS[fr.key]; if (!G) return;
    const W = fr.w, Hh = fr.h, N = W * Hh, part = fr.part, face = fr.face, occ = fr.occ, mat = fr.mat, depth = fr.depth, hz = fr.hz, parts = fr.parts, brk = fr.brk, leaf = fr.leaf;
    const part0 = part.slice(), face0 = face.slice(), occ0 = occ.slice(), depth0 = depth.slice(), hz0 = hz.slice(), shapes = LEAF_SH[G.st];
    const box = new Map();
    for (let i = 0; i < N; i++) { const p = part0[i]; if (p < 0 || parts[p].kind !== 'clump') continue; brk[i] = 1;
      let b = box.get(p); if (!b) { b = [1e9, 1e9, -1e9, -1e9]; box.set(p, b); } const x = i % W, y = (i / W) | 0; if (x < b[0]) b[0] = x; if (y < b[1]) b[1] = y; if (x > b[2]) b[2] = x; if (y > b[3]) b[3] = y; }
    const ca = Math.cos(G.rot), sa = Math.sin(G.rot), px = fr.pivot[0], py = fr.pivot[1];
    const order = Array.from(box.keys()).sort((a, b) => (parts[a].c[1] * CE + parts[a].c[2] * SE) - (parts[b].c[1] * CE + parts[b].c[2] * SE));
    let n = 0;
    for (const pid of order) {
      const P = parts[pid], b = box.get(pid), seed = P.clump.idx * 131 + fr.variant * 7 + 3;
      const cx = Math.round(px + P.c[0]), cy = Math.round(py - P.c[2] * CE + P.c[1] * SE), R = Math.hypot(Math.max(cx - b[0], b[2] - cx), Math.max(cy - b[1], b[3] - cy)) + 6;
      const sites = [];
      for (let j = Math.floor(-R / G.h); j <= Math.ceil(R / G.h); j++) for (let i = Math.floor(-R / G.w); i <= Math.ceil(R / G.w); i++) {
        const rx = (i + 0.5 + G.jit * (lh(i, j, seed) - 0.5)) * G.w, ry = (j + 0.5 + G.jit * (lh(i, j, seed + 1) - 0.5)) * G.h;
        const x = Math.round(rx * ca - ry * sa) + cx, y = Math.round(rx * sa + ry * ca) + cy;
        if (x < 1 || y < 1 || x >= W - 1 || y >= Hh - 1) continue;
        let s = -1; for (const d of [0, -1, 1, -W, W]) if (part0[y * W + x + d] === pid) { s = y * W + x + d; break; }
        if (s >= 0) sites.push({ x, y, s, i, j });
      }
      sites.sort((A, B) => A.y - B.y || A.x - B.x);
      for (const S of sites) {
        const sh = shapes[Math.floor(lh(S.i, S.j, seed + 2) * shapes.length) % shapes.length], t = lh(S.i, S.j, seed + 5), d = depth0[S.s], sid = ++n;
        const bk = t < G.dark ? 1 : t > 1 - G.light ? 2 : 0;
        for (const q of sh) { const x = S.x + q[0], y = S.y + q[1]; if (x < 0 || y < 0 || x >= W || y >= Hh) continue; const j = y * W + x;
          if (part0[j] === pid ? part[j] !== pid : !(depth[j] < d - 1.5)) continue;
          if (part0[j] !== pid) { if (y > py - 2) continue; depth[j] = d; hz[j] = hz0[S.s]; }
          part[j] = pid; face[j] = face0[S.s]; occ[j] = occ0[S.s]; mat[j] = P.mat; brk[j] = bk; leaf[j] = sid; }
      }
    }
    fr.leaves = n;
  }

  // ---- TIDY: no shape under 3 x 3 ----------------------------------------------------------------
  // Regions are 4-connected runs of one (part, face, self-shadow). A foliage region that cannot hold a 3 x 3
  // square is folded into the neighbour it shares most edge with; one with no foliage neighbour is removed.
  function tidy(fr) {
    const W = fr.w, Hh = fr.h, N = W * Hh, part = fr.part, face = fr.face, occ = fr.occ, mat = fr.mat, parts = fr.parts;
    const isFol = (i) => part[i] >= 0 && parts[part[i]].kind === 'clump';
    // wood self-shadow: majority over a 5 x 5 of the same limb, so a twig does not flicker along its length
    { const o2 = occ.slice();
      for (let Y = 0; Y < Hh; Y++) for (let X = 0; X < W; X++) { const i = Y * W + X; if (part[i] < 0 || isFol(i)) continue; let c = [0, 0, 0];
        for (let dy = -2; dy <= 2; dy++) for (let dx = -2; dx <= 2; dx++) { const x = X + dx, y = Y + dy; if (x < 0 || y < 0 || x >= W || y >= Hh) continue; const j = y * W + x; if (part[j] === part[i]) c[occ[j]]++; }
        o2[i] = c[2] >= c[1] && c[2] >= c[0] ? 2 : c[1] >= c[0] ? 1 : 0; }
      occ.set(o2); }
    // wood faces by the row: each run of one limb across a row is split left | right (thirds when 9 px or wider), so
    // the edge between a limb's lit and shaded face is a clean line and not a ladder of alternating pixels
    for (let Y = 0; Y < Hh; Y++) for (let X = 0; X < W;) {
      const i = Y * W + X, p = part[i]; if (p < 0 || parts[p].kind !== 'limb') { X++; continue; }
      let e = X; while (e < W && part[Y * W + e] === p) e++;
      const n = e - X;
      for (let x = X; x < e; x++) { const j = Y * W + x; if (face[j] === 0) continue; const t = (x - X + 0.5) / n; face[j] = n < 3 ? 2 : n >= 9 ? (t < 0.34 ? 1 : t > 0.66 ? 3 : 2) : (t < 0.5 ? 1 : 3); }
      X = e;
    }
    for (let pass = 0; pass < 4; pass++) {
      const lab = new Int32Array(N).fill(-1), comps = []; const stack = [];
      const keyOf = (i) => part[i] * 64 + face[i] * 4 + occ[i];
      for (let i0 = 0; i0 < N; i0++) {
        if (part[i0] < 0 || lab[i0] >= 0) continue;
        const k = keyOf(i0), id = comps.length, px_ = []; lab[i0] = id; stack.push(i0);
        while (stack.length) { const i = stack.pop(); px_.push(i); const x = i % W, y = (i / W) | 0;
          if (x > 0 && lab[i - 1] < 0 && part[i - 1] >= 0 && keyOf(i - 1) === k) { lab[i - 1] = id; stack.push(i - 1); }
          if (x < W - 1 && lab[i + 1] < 0 && part[i + 1] >= 0 && keyOf(i + 1) === k) { lab[i + 1] = id; stack.push(i + 1); }
          if (y > 0 && lab[i - W] < 0 && part[i - W] >= 0 && keyOf(i - W) === k) { lab[i - W] = id; stack.push(i - W); }
          if (y < Hh - 1 && lab[i + W] < 0 && part[i + W] >= 0 && keyOf(i + W) === k) { lab[i + W] = id; stack.push(i + W); } }
        comps.push({ px: px_, fol: isFol(i0), ok: false });
      }
      // does the region hold a MIN_SHAPE square?
      for (const c of comps) {
        if (!c.fol) { c.ok = true; continue; }
        if (c.px.length < MIN_SHAPE * MIN_SHAPE) continue;
        const id = lab[c.px[0]];
        for (const i of c.px) { const x = i % W, y = (i / W) | 0; if (x + 2 >= W || y + 2 >= Hh) continue; let all = true;
          for (let dy = 0; dy < 3 && all; dy++) for (let dx = 0; dx < 3; dx++) if (lab[i + dy * W + dx] !== id) { all = false; break; }
          if (all) { c.ok = true; break; } }
      }
      let changed = 0;
      const small = comps.filter(c => !c.ok).sort((a, b) => a.px.length - b.px.length);
      for (const c of small) {
        const id = lab[c.px[0]], tally = new Map();
        for (const i of c.px) { const x = i % W, y = (i / W) | 0;
          for (const j of [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, y > 0 ? i - W : -1, y < Hh - 1 ? i + W : -1]) {
            if (j < 0 || part[j] < 0 || lab[j] === id || !isFol(j)) continue;
            tally.set(lab[j], (tally.get(lab[j]) || 0) + (part[j] === part[i] ? 2 : 1) * (comps[lab[j]].ok ? 3 : 1)); } }
        let best = -1, bv = 0; for (const [k, v] of tally) if (v > bv) { bv = v; best = k; }
        if (best < 0) { for (const i of c.px) { part[i] = -1; mat[i] = 0; fr.depth[i] = -1e9; } fr.removed += c.px.length; changed++; continue; }
        const src = comps[best].px[0], sp_ = part[src], sf = face[src], so = occ[src];
        for (const i of c.px) { part[i] = sp_; face[i] = sf; occ[i] = so; mat[i] = parts[sp_].mat; lab[i] = best; }
        comps[best].px = comps[best].px.concat(c.px); fr.merged += c.px.length; changed++;
      }
      if (!changed) break;
    }
  }

  // ---- FINISH: the per-pixel values the channels are packed from -----------------------------------
  function finish(fr) {
    const W = fr.w, Hh = fr.h, N = W * Hh, part = fr.part, face = fr.face, occ = fr.occ, parts = fr.parts, T = fr.T, px = fr.pivot[0], py = fr.pivot[1];
    // depth range, and the flat depth of each part
    let zmin = 1e9, zmax = -1e9; for (let i = 0; i < N; i++) if (part[i] >= 0) { if (fr.depth[i] < zmin) zmin = fr.depth[i]; if (fr.depth[i] > zmax) zmax = fr.depth[i]; }
    if (zmin > zmax) { zmin = 0; zmax = 1; }
    fr.zmin = zmin; fr.zmax = zmax;
    for (const p of parts) p.depth = p.c[1] * CE + p.c[2] * SE;
    // snow thresholds, three flat steps: 64 the heart of an open top face, 128 the whole open top face and limb tops,
    // 200 the drape (two px down the side under a snowed top) and the half-sheltered tops. 255 never.
    const snow = new Uint8Array(N).fill(255), top = new Uint8Array(N);
    for (let i = 0; i < N; i++) if (part[i] >= 0 && face[i] === FACE.TOP) top[i] = 1;
    for (let Y = 0; Y < Hh; Y++) for (let X = 0; X < W; X++) {
      const i = Y * W + X; if (part[i] < 0) continue; const p = parts[part[i]];
      if (top[i]) {
        if (occ[i] >= 2) continue;
        if (p.kind !== 'clump') { snow[i] = occ[i] ? 200 : 128; continue; }
        if (occ[i] === 1) { snow[i] = 200; continue; }
        let inner = X > 1 && X < W - 2 && Y > 1 && Y < Hh - 2;
        if (inner) for (let dy = -2; dy <= 2 && inner; dy++) for (let dx = -2; dx <= 2; dx++) if (!top[i + dy * W + dx]) { inner = false; break; }
        snow[i] = inner ? 64 : 128;
      } else if (p.kind === 'clump' && face[i] !== FACE.UNDER && occ[i] === 0 && Y > 1) {
        if ((top[i - W] && part[i - W] === part[i] && occ[i - W] === 0) || (top[i - 2 * W] && part[i - 2 * W] === part[i] && part[i - W] === part[i] && occ[i - 2 * W] === 0)) snow[i] = 200;
      }
    }
    // a heart of snow that cannot hold 3 x 3 waits for the whole face
    { const seen = new Uint8Array(N), st = [];
      for (let i0 = 0; i0 < N; i0++) { if (snow[i0] !== 64 || seen[i0]) continue; const pxs = []; seen[i0] = 1; st.push(i0);
        while (st.length) { const i = st.pop(); pxs.push(i); const x = i % W; for (const j of [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, i - W, i + W]) if (j >= 0 && j < N && snow[j] === 64 && !seen[j]) { seen[j] = 1; st.push(j); } }
        let ok = false; for (const i of pxs) { let all = (i % W) + 2 < W && i + 2 * W + 2 < N; for (let dy = 0; dy < 3 && all; dy++) for (let dx = 0; dx < 3; dx++) if (snow[i + dy * W + dx] !== 64) { all = false; break; } if (all) { ok = true; break; } }
        if (!ok) for (const i of pxs) snow[i] = 128; } }
    fr.snow = snow;
  }

  // ---- CHANNELS -----------------------------------------------------------------------------------
  //   albedo  RGBA  local colour only: the `lit` tone of the state's ramp for the pixel's material. Binary alpha.
  //   mask    RGBA  R key light (the reference key's band, 0 85 170 255) · G back rim (255 on faces turned to the
  //                 back light) · B depth (0 far - 255 near, FLAT per clump) · A coverage           [pass 3/4 order]
  //   normal  RGBA  view-space normal, R x · G y-up · B toward camera, ONE value per face · A coverage
  //   form    RGBA  NEW · R east offset of the clump centre from the trunk (128 = on the trunk, 1/8 true m a step)
  //                 · G height of the clump centre above the ground (1/8 true m a step) · B high nibble material
  //                 index (ramp column), low nibble self-shadow 0 1 2 · A the clump's turn order, 1 first - 254 last
  //                 (0 = wood: never turns). Wood writes its own pixel's east and height, in half-metre steps.
  //   snow    RGBA  grey + alpha: the cover x 254 at which the pixel turns to snow: 64, 128 or 200; 255 never
  //   wind    RGBA  R lean (h / H)^1.8 · G sway, reach from the stem / 1.3 · B flutter unit (255 foliage) — FLAT per clump
  //   phase   RGBA  R wave, position across the crown · G play, the clump's own phase · B depth
  const REF_KEY = dirOf(290, 55), REF_RIM = [0.55, -0.55, 0.62];   // pass 4's afternoon key; the back light is its mirror, behind
  const KEY_V = toView(REF_KEY), RIM_V = toView(norm3(REF_RIM));
  function faceNormalView(fr, i) { return toView(fr.parts[fr.part[i]].n[fr.face[i]]); }
  function bandOf(e) { return e < 0.27 ? 0 : e < 0.46 ? 1 : e < 0.90 ? 2 : 3; }
  const SKY_OCC = [1, 0.84, 0.66], SUN_OCC = [1, 0.62, 0.3];
  function exposure(nv, occ, sunV, sunI, skyI) {
    const up = -nv[1] * CE + nv[2] * SE;                                    // how much the face looks at the sky
    const d = Math.max(0, nv[0] * sunV[0] + nv[1] * sunV[1] + nv[2] * sunV[2]);
    return skyI * (0.56 + 0.30 * up) * SKY_OCC[occ] + sunI * d * SUN_OCC[occ] * 0.80;
  }
  function channel(fr, name, o) {
    o = o || {};
    const W = fr.w, Hh = fr.h, N = W * Hh, out = new Uint8ClampedArray(N * 4), parts = fr.parts, T = fr.T, sp = fr.sp;
    const state = o.state || fr.state || (fr.shape === 'bare' ? 'bare' : fr.shape === 'thin' ? 'leafout' : fr.shape === 'fall' ? 'fall' : 'summer');
    const ramp = name === 'albedo' ? rampOf(fr.key, state) : null, zr = Math.max(1, fr.zmax - fr.zmin), M8 = M2PX * HEIGHT_STEP_M;
    for (let i = 0; i < N; i++) {
      if (fr.part[i] < 0) continue;
      const p = parts[fr.part[i]], q = i * 4, fol = p.kind === 'clump';
      let r = 0, g = 0, b = 0, a = 255;
      if (name === 'albedo') { const c = PAL_RGB[ramp[MAT_KEYS[fr.mat[i]]][2]]; r = c[0]; g = c[1]; b = c[2]; }
      else if (name === 'normal') { const n = faceNormalView(fr, i); r = Math.round((n[0] * 0.5 + 0.5) * 255); g = Math.round((-n[1] * 0.5 + 0.5) * 255); b = Math.round((n[2] * 0.5 + 0.5) * 255); }
      else if (name === 'mask') {
        const n = faceNormalView(fr, i);
        r = clamp(bandOf(exposure(n, fr.occ[i], KEY_V, 1, 0.6)) + (fr.brk[i] === 1 ? -1 : fr.brk[i] === 2 ? 1 : 0), 0, 3) * 85;
        g = (n[0] * RIM_V[0] + n[1] * RIM_V[1] + n[2] * RIM_V[2]) > 0.62 && fr.occ[i] === 0 ? 255 : 0;
        b = Math.round(clamp(((fol ? p.depth : fr.depth[i]) - fr.zmin) / zr, 0, 1) * 255);
      }
      else if (name === 'form') {
        const X = (i % W) - fr.pivot[0];
        const east = fol ? p.c[0] : Math.round(X / (M2PX * 0.5)) * (M2PX * 0.5), up = fol ? p.c[2] : Math.round(fr.hz[i] / (M2PX * 0.5)) * (M2PX * 0.5);
        r = clamp(128 + Math.round(east / M8), 0, 255); g = clamp(Math.round(Math.max(0, up) / M8), 0, 255);
        b = (fr.mat[i] << 4) | (fr.brk[i] << 2) | fr.occ[i]; a = fol ? p.orderByte : 0;
        out[q] = r; out[q + 1] = g; out[q + 2] = b; out[q + 3] = a; continue;
      }
      else if (name === 'snow') { r = g = b = fr.snow[i]; }
      else if (name === 'wind') {
        const hh = fol ? p.c[2] : fr.hz[i], rr = fol ? Math.hypot(p.c[0] - T.env.c[0], p.c[1]) / (T.cw / 2) : Math.abs((i % W) - fr.pivot[0] - T.env.c[0]) / (T.cw / 2) * (p.level > 0 ? 1 : 0);
        r = Math.round(Math.pow(clamp(hh / T.H, 0, 1), 1.8) * 255); g = Math.round(clamp(rr / 1.3, 0, 1) * 255); b = fol ? 255 : 0;
      }
      else if (name === 'phase') {
        const X = ((fol ? p.c[0] : (i % W) - fr.pivot[0]) - T.env.c[0]) / (T.cw / 2), J = (((p.g || 0) * 2.399) % 6.2832) / 6.2832;
        r = Math.round(clamp(X / 4 + 0.5, 0, 1) * 255); g = Math.round(J * 255); b = Math.round(clamp(((fol ? p.depth : fr.depth[i]) - fr.zmin) / zr, 0, 1) * 255);
      }
      else throw new Error('TreeRig6.channel: unknown channel "' + name + '"');
      out[q] = r; out[q + 1] = g; out[q + 2] = b; out[q + 3] = a;
    }
    return out;
  }
  const CHANNELS = ['albedo', 'mask', 'normal', 'form', 'snow', 'wind', 'phase'];

  // ---- THE REFERENCE LIGHTER ------------------------------------------------------------------------
  // For proof sheets; the engine's lighter should do the same sums. It reads ONLY what the channels carry:
  // the face normal, the self-shadow step, the material index, the clump's turn order, east offset and height,
  // the flat depth, and the snow byte. Per pixel:
  //   e     = sky x (how much the face sees the sky) x skyShade[self-shadow]  +  sun x max(0, N.L) x sunShade[self-shadow]
  //   band  = e cut at three thresholds -> 0 shade · 1 half · 2 lit · 3 key        (the only quantisation)
  //   tone  = ramp[state][material][band]; a clump at or under the turn wears the `to` ramp, the rest `from`
  //   out   = tone x the sky's light colour for that band (cool ambient in the low bands, the sun's colour in the high)
  //   lamps = the nearest-acting lamp lifts a face one or two steps and pulls its colour toward the lamp's own (warm),
  //           by the CLUMP's distance and facing, so it bands per clump;
  //           a clump more than half a metre beyond the trunk, seen from the lamp, takes none
  // sky: { sunV (view), sunW (world), sunI, skyI, kc (sun colour) ka (its share), ac (shade colour) aa (its share),
  // tgt (brightness, 0.62 = afternoon) } — the fields WeatherSky.at() returns.
  const LAMP_SHARE = [0, 0.4, 0.6], LAMP_GAIN = [0, 1.7, 2.4];   // per lamp step: how far toward the lamp's colour, how bright
  const REF_SKY = { name: 'reference afternoon', sunW: REF_KEY, sunV: KEY_V, sunI: 1, skyI: 0.6, kc: '#fff0cf', ac: '#1d3b4a', ka: 0.16, aa: 0.30, tgt: 0.62 };
  const hex = (c) => typeof c === 'string' ? h2r(c) : c;
  // the four flat multipliers a sky gives the four bands: ambient colour low, sun colour high, times exposure
  function lightColours(sky) {
    sky = sky || REF_SKY; const kc = hex(sky.kc || '#fff0cf'), ac = hex(sky.ac || '#1d3b4a');
    const ka = Math.min(1, (sky.ka == null ? 0.16 : sky.ka) * 1.8), aa = Math.min(1, (sky.aa == null ? 0.30 : sky.aa) * 1.1), ex = (sky.tgt == null ? 0.62 : sky.tgt) / 0.62, LC = [];
    const km = (kc[0] + kc[1] + kc[2]) / 3, am = Math.max(ac[0], ac[1], ac[2]) || 1;
    for (let b = 0; b < BANDS; b++) { const t = b / (BANDS - 1); LC.push([0, 1, 2].map(c => ex * lerp(lerp(1, ac[c] / am, aa) * (1 - 0.35 * aa), lerp(1, kc[c] / km, ka), t))); }
    return LC;
  }
  function light(fr, sky, o) {
    o = o || {}; sky = sky || REF_SKY;
    const W = fr.w, Hh = fr.h, N = W * Hh, out = new Uint8ClampedArray(N * 4), parts = fr.parts, sp = fr.sp;
    const st = o.state || fr.state || (fr.shape === 'bare' ? 'bare' : fr.shape === 'thin' ? 'leafout' : fr.shape === 'fall' ? 'fall' : 'summer');
    const from = rampOf(fr.key, o.from || st), to = rampOf(fr.key, o.to || st), turnByte = Math.round(clamp(o.turn == null ? 1 : o.turn, 0, 1) * 255);
    const sunV = sky.sunV || KEY_V, sunI = sky.sunI == null ? 1 : sky.sunI, skyI = sky.skyI == null ? 0.6 : sky.skyI;
    const snowByte = Math.round(clamp(o.snow == null ? (sky.snow || 0) : o.snow, 0, 1) * 254);
    // light colour by band: the low bands take the ambient colour, the high ones the sun's. Four flat multipliers.
    const dayness = clamp(sunI * 1.2 + skyI * 0.5, 0, 1), LC = lightColours(sky);
    const lamps = (o.lamps || []).map(l => ({ p: [l.east * PPU, l.south * PPU, (l.up == null ? 2.4 : l.up) * PPU], range: (l.range || 6) * PPU, c: hex(l.colour || '#ffb964'), i: l.intensity == null ? 1 : l.intensity }));
    const zr = Math.max(1, fr.zmax - fr.zmin), M8 = M2PX * HEIGHT_STEP_M;
    for (let i = 0; i < N; i++) {
      if (fr.part[i] < 0) continue;
      const p = parts[fr.part[i]], q = i * 4, fol = p.kind === 'clump', nv = faceNormalView(fr, i), oc = fr.occ[i];
      const snowed = snowByte > 0 && fr.snow[i] <= snowByte;
      const ob = fol ? p.orderByte : 0, R = (ob && ob <= turnByte) || !ob ? to : from;
      const tones = snowed ? SNOW_RAMP : R[MAT_KEYS[fr.mat[i]]];
      let band = bandOf((exposure(nv, oc, sunV, sunI, skyI)) / (0.4 + 0.6 * dayness) * (snowed ? 1.25 : 1));
      if (!snowed && fr.brk[i]) band = clamp(band + (fr.brk[i] === 1 ? -1 : 1), 0, 3);
      // lamps: read back from the channels' own quantities — clump east and height (form R, G), flat depth (mask B)
      let lr = 0, lg = 0, lb = 0, lift = 0;
      if (lamps.length) {
        const X = (i % W) - fr.pivot[0];
        const eastPx = (fol ? Math.round(p.c[0] / M8) * M8 : Math.round(X / (M2PX * 0.5)) * (M2PX * 0.5));
        const upPx = (fol ? Math.round(p.c[2] / M8) * M8 : Math.round(fr.hz[i] / (M2PX * 0.5)) * (M2PX * 0.5));
        const dq = Math.round(clamp(((fol ? p.depth : fr.depth[i]) - fr.zmin) / zr, 0, 1) * 255) / 255 * zr + fr.zmin, southPx = (dq - upPx * SE) / CE;
        for (const L of lamps) {
          const v = [L.p[0] - eastPx, L.p[1] - southPx, L.p[2] - upPx], d = Math.hypot(v[0], v[1], v[2]); if (d >= L.range) continue;
          if (eastPx * L.p[0] + southPx * L.p[1] < -0.5 * M2PX * Math.hypot(L.p[0], L.p[1])) continue;   // the far side of the trunk stays dark
          const lv = toView(mul(v, 1 / (d || 1))), f = nv[0] * lv[0] + nv[1] * lv[1] + nv[2] * lv[2]; if (f < 0.12) continue;
          const e = L.i * (1 - d / L.range) * (0.45 + 0.55 * f), s = e > 0.42 ? 2 : e > 0.16 ? 1 : 0; if (!s) continue;
          if (s > lift) { lift = s; lr = L.c[0]; lg = L.c[1]; lb = L.c[2]; }
        }
      }
      // A lamp does not pick a brighter tone of the leaf (that only made lit foliage a brighter green). It lifts
      // the face to at least `half` (one step) or `lit` (two), then moves the colour toward the LAMP's colour at
      // the tone's own brightness, by a flat share per step. So lamp-lit foliage reads warm, in two flat steps.
      const lb2 = lift ? Math.max(band, lift) : band, c = PAL_RGB[tones[lb2]], m = LC[band];
      let r = c[0] * m[0], g = c[1] * m[1], b = c[2] * m[2];
      if (lift) { const lum = (c[0] * 0.3 + c[1] * 0.59 + c[2] * 0.11) / 255 * LAMP_GAIN[lift], w = LAMP_SHARE[lift]; r = lerp(r, lr * lum, w); g = lerp(g, lg * lum, w); b = lerp(b, lb * lum, w); }
      out[q] = r; out[q + 1] = g; out[q + 2] = b; out[q + 3] = 255;
    }
    return out;
  }

  // ---- GROUND SHADOW ----------------------------------------------------------------------------------
  // The game already draws sprite shadows one way (SpriteShadow): the caster's own alpha, one flat tone, sheared
  // and stretched from the PIVOT away from the sun. Pass 6 fits that and adds no second way: the shadow shape of
  // a tree in a state IS that state's silhouette, so a bare maple casts branches and a full one a mass, and
  // because every shape shares one cell and one pivot the shadow never leaves the trunk when the season changes.
  // castShadow() is the same operation for the proof sheets: a pixel h px above the foot row lands h x shear
  // away. shear = [x, y] screen px per px of height (WeatherSky's sky.shear, or from sunW), its length held
  // between the engine profile's noon and cap lengths. A contact ellipse sits on the foot in any light.
  const SHADOW_NOON = 0.35, SHADOW_CAP = 3;
  function shearOf(sky) {
    const Lw = (sky && sky.sunW) || REF_KEY; if (Lw[2] <= 0.02) return null;
    const k = 1 / Math.max(Lw[2], 0.14); let sx = -Lw[0] * k / CE, sy = -Lw[1] * k * SE / CE;
    const L = Math.hypot(sx, sy) || 1, L2 = clamp(L, SHADOW_NOON, SHADOW_CAP); return [sx / L * L2, sy / L * L2];
  }
  function castShadow(fr, sky) {
    const sh = shearOf(sky || REF_SKY), W = fr.w, Hh = fr.h, px = fr.pivot[0], py = fr.pivot[1];
    const tr = Math.max(2, fr.T.limbs[0].r0 * 1.3), ex = Math.round(tr * 2.2 + 2), ey = Math.round(tr * 0.8 + 1.5);
    let x0 = -ex, x1 = ex, y0 = -ey, y1 = ey;
    if (sh) for (const h of [0, py]) for (const x of [-px, W - px]) { const X = x + h * sh[0], Y = h * sh[1]; x0 = Math.min(x0, X); x1 = Math.max(x1, X); y0 = Math.min(y0, Y); y1 = Math.max(y1, Y); }
    x0 = Math.floor(x0) - 1; y0 = Math.floor(y0) - 1; const w = Math.ceil(x1) - x0 + 2, h = Math.ceil(y1) - y0 + 2, a = new Uint8Array(w * h);
    if (sh) {
      const sub = Math.max(1, Math.ceil(Math.abs(sh[1]) * 1.5));
      for (let Y = 0; Y < py; Y++) for (let X = 0; X < W; X++) {
        if (fr.part[Y * W + X] < 0) continue;
        for (let q = 0; q < sub; q++) { const hh = py - Y - q / sub, dx = Math.round(X - px + hh * sh[0]) - x0, dy = Math.round(hh * sh[1]) - y0; if (dx >= 0 && dy >= 0 && dx < w && dy < h) a[dy * w + dx] = 1; }
      }
    }
    for (let Y = -ey; Y <= ey; Y++) for (let X = -ex; X <= ex; X++) if ((X * X) / (ex * ex) + (Y * Y) / (ey * ey) <= 1) a[(Y - y0) * w + (X - x0)] = 1;
    return { x0, y0, w, h, a, shear: sh };
  }

  // ---- REPORT: what the checker reads -------------------------------------------------------------------
  function report(fr) {
    const W = fr.w, N = W * fr.h; let cover = 0, fol = 0, x0 = W, x1 = -1, y0 = fr.h, y1 = -1;
    for (let i = 0; i < N; i++) if (fr.part[i] >= 0) { cover++; if (fr.parts[fr.part[i]].kind === 'clump') fol++; const x = i % W, y = (i / W) | 0; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
    return { cover, foliage: fol, bounds: [x0, y0, x1, y1], removed: fr.removed, merged: fr.merged, clumps: fr.parts.filter(p => p.kind === 'clump').length, limbs: fr.parts.filter(p => p.kind === 'limb').length };
  }
  function clearCache() { MODELS.clear(); CELLS.clear(); }

  root.TreeRig6 = {
    PASS: 6, PPU, SCALE, M2PX, ELEV, CE, SE, VARIANTS, SWAY, KEYLINE_DEFAULT, MIN_SHAPE, BANDS, HEIGHT_STEP_M, EAST_STEP_M,
    STAGES, STAGE_KEYS, SHAPES, STATES, SNOW_WIND, SPECIES, byKey, PALETTE, PALETTE_EXTENSION, YEAR_DAYS, MAT, MAT_KEYS, SNOW_RAMP, FACE, CHANNELS, REF_SKY, REF_KEY,
    sizeOf, stageName, toView, dirOf, rampOf, seasonAt, model, frame, channel, light, lightColours, castShadow, shearOf,
    sheetSpec, cellOf, windReach, report, bandOf, exposure, clearCache,
  };
})(typeof globalThis !== 'undefined' ? globalThis : window);

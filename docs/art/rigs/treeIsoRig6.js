/* Hidden Harbours — TREE RIG, PASS 6: pass 4's trees with light from the game, a year of states and a ground shadow.
   A NEW pass beside pass 4 (treeIsoRig4.js ships, the game bakes from it, its hashes are pinned) and beside the
   pass 5 proposal (treeIsoRig5.js). Nothing reads this file yet. Species in this pass: all ten of pass 4's.

   What pass 6 changes, in one line each:
     FORM     Pass 4's own trees: its skeleton, its leaf masses and its leaves (TreeRig4 and TreeMaps4, read, never
              edited), so silhouettes, forks, sky gaps and true heights are pass 4's. Every leaf is a flat cluster
              of at least 2 x 2 px with one normal; nothing is a single pixel. The trunk tapers and flares.
     LIGHT    Nothing is lit in the albedo. The engine gets, per pixel: a stepped normal (leaves BENT toward their
              mass and crown, so any sun gives one lit side and one shaded side and shade under each tier), the
              clump's centre (east offset and height above ground, the same value across the whole clump, so a
              lamp or any other positional light bands per clump), a stepped self-shadow (pass 4's traced shadow
              averaged over a day of suns), tone steps (seams, contours, bark plates) and a material index into
              a small ramp table. light() below is the REFERENCE lighter the proof sheets are drawn with; it reads
              only the baked channels.
     SEASONS  One skeleton per tree, the same in every state, so the tree never moves when the season does.
              Shapes: full, thin (leaf-out), fall (half the clumps gone, whole clumps), bare. Colour comes from a
              ramp table per state; a tree turns clump by clump (each clump carries its turn order), so no
              in-between sheet is baked. seasonAt() is the pure function of (species, year fraction, tree number).
     SNOW     One threshold map per shape (pass 4's encoding), in three flat steps, leaf by leaf on each leaf's
              2 x 2 core and on limb tops; never on the side of an upright bole.
     SHADOW   The game's own way (SpriteShadow: the sprite's alpha sheared from the pivot). Each state's silhouette
              is its shadow shape; one cell and one pivot for every state keeps it on the trunk. castShadow().
     WIND     The skeleton is re-posed and re-rasterised; leaf masses move as whole shapes; the foot never moves.

   Needs treeIsoRig4.js and treeMaps4.js loaded first (pass 6 reads pass 4's trees from them).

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
  // the TREE SET (PALETTE_EXTENSION): the master ramp has three greens, which cannot carry ten species in four
  // bands, and no dark red. Two-letter tones are a species' greens (pass 4's own; two species share a tone where pass
  // 4's differ by under ~10 a channel), bk the brown bark, pb/pa the birch and aspen bark, or the oak's russet, t0 the
  // deep tone under them all. e6 and
  // e7 are the LEAF red and orange: duller and browner than the buoy red and orange, which stay reserved for man-made
  // things so a buoy is still the brightest thing on screen beside an autumn hillside. No ramp uses red or orange.
  const PALETTE = {
    navy: '#16242E', stormG: '#3A4248', fogG: '#6E7A80', mist: '#A7B0B3', haze: '#A9C7D4', foam: '#E8EEF0',
    tar: '#241A14', wood: '#5A4632', drift: '#8A6F4E', sand: '#B49A74', canvas: '#D8C39A',
    kelp: '#243A2E', glass: '#4F8A6B', moss: '#7FA87E',
    red: '#C0392B', orange: '#E07B27', yellow: '#E8B23A', warm: '#F4D58D',
    // THE TREE SET (trees only). Greens near pass 4's own, shade - mid - high, per species, over one deep tone; the
    // high tones are set so a lit side reads under the game's light without going mint or lime.
    t0: '#13241D',
    sp1: '#19322C', sp2: '#284C3A', sp3: '#506E4F',
    mp1: '#1D3622', mp2: '#305725', mp3: '#587939',
    tm1: '#2C4025', tm2: '#43602A', tm3: '#789040',
    bk1: '#212525', bk2: '#382D24', bk3: '#6F5942',   // bark: pass 4's own shade grey, mid and lit browns
    bs2: '#234237', bs3: '#4B634C',                   // black spruce mid, high (shade: sp1)
    bf2: '#265033', bf3: '#4E7348',                   // balsam fir mid, high (shade: sp1)
    wp1: '#213B2F', wp2: '#375F40', wp3: '#608356',   // white pine
    cb1: '#223824', cb2: '#3A5A29', cb3: '#647E3D',   // white cedar and white birch (pass 4's two greens differ by under 10 a channel)
    ro2: '#2C4A23', ro3: '#556C37',                   // red oak mid, high (shade: mp1)
    or1: '#6D4321', or2: '#9B6434',                   // oak russet, mid and high
    pb2: '#7D7D77', pb3: '#C0BCAE',                   // birch bark, mid and lit (shade: stormG, deep: navy)
    pa2: '#6C7168', pa3: '#A9AB99',                   // aspen bark, mid and lit (shade: stormG, deep: navy)
    e5: '#7E2A20', e6: '#A8432A', e7: '#C8752E', e8: '#C1A040', e9: '#917A2C',   // leaf dark red, red, orange, yellow, gold
  };
  const PALETTE_EXTENSION = ['t0', 'sp1', 'sp2', 'sp3', 'mp1', 'mp2', 'mp3', 'tm1', 'tm2', 'tm3', 'bk1', 'bk2', 'bk3', 'bs2', 'bs3', 'bf2', 'bf3', 'wp1', 'wp2', 'wp3',
    'cb1', 'cb2', 'cb3', 'ro2', 'ro3', 'or1', 'or2', 'pb2', 'pb3', 'pa2', 'pa3', 'e5', 'e6', 'e7', 'e8', 'e9'];   // the TREE SET: for trees only, not the master ramp
  const PAL_RGB = {}; for (const k in PALETTE) PAL_RGB[k] = h2r(PALETTE[k]);
  const R4 = (a, b, c, d) => [a, b, c, d];

  // ---- MATERIALS: the ramp table's columns ------------------------------------------------------
  const MAT = { NONE: 0, FOL_A: 1, FOL_B: 2, BARK: 3, TWIG: 4, SNOW: 5 };
  const MAT_KEYS = ['none', 'folA', 'folB', 'bark', 'twig', 'snow'];
  const SNOW_RAMP = R4('fogG', 'haze', 'foam', 'foam');
  const BARK = R4('t0', 'bk1', 'bk2', 'bk3');                    // pass 4's bark: deep, shade grey, mid and lit browns; twigs alike
  const BIRCH_BARK = R4('navy', 'stormG', 'pb2', 'pb3');          // pass 4's warm white birch bark (its twigs stay brown)
  const ASPEN_BARK = R4('navy', 'stormG', 'pa2', 'pa3');          // pass 4's grey-green aspen bark
  const ev = (folA, flushA) => ({ summer: { folA, folB: folA, bark: BARK, twig: BARK }, flush: { folA: flushA, folB: folA, bark: BARK, twig: BARK } });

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
      ramps: {
        summer: { folA: R4('t0', 'sp1', 'sp2', 'sp3'), folB: R4('t0', 'sp1', 'sp2', 'sp3'), bark: BARK, twig: BARK },
        flush: { folA: R4('sp1', 'sp2', 'sp3', 'sp3'), folB: R4('t0', 'sp1', 'sp2', 'sp3'), bark: BARK, twig: BARK },
      },
      year: [['summer', 0], ['flush', 24], ['summer', 40]], turnDays: 4, stagger: 3 },
    { key: 'RedMaple', name: 'Red Maple', latin: 'Acer rubrum', form: 'round', evergreen: false,
      real: 20, crown: 9.0, dbh: 0.60, wind: [0.045, 3.0],
      ramps: {
        bare: { folA: R4('t0', 'mp1', 'mp2', 'mp3'), folB: R4('t0', 'mp1', 'mp2', 'mp3'), bark: BARK, twig: BARK },
        bud: { folA: R4('e5', 'e6', 'e6', 'e7'), folB: R4('e5', 'e5', 'e6', 'e6'), bark: BARK, twig: BARK },
        leafout: { folA: R4('mp1', 'mp2', 'mp3', 'tm3'), folB: R4('mp1', 'mp2', 'mp3', 'mp3'), bark: BARK, twig: BARK },
        summer: { folA: R4('t0', 'mp1', 'mp2', 'mp3'), folB: R4('t0', 'mp1', 'mp2', 'mp3'), bark: BARK, twig: BARK },
        peak: { folA: R4('e5', 'e6', 'e6', 'e7'), folB: R4('e5', 'e5', 'e6', 'e7'), bark: BARK, twig: BARK },
        fall: { folA: R4('tar', 'e5', 'wood', 'drift'), folB: R4('e5', 'e5', 'e6', 'e7'), bark: BARK, twig: BARK },
      },
      year: [['bare', 0], ['bud', 6], ['leafout', 14], ['summer', 21], ['peak', 64], ['fall', 72], ['bare', 78]], turnDays: 8, stagger: 5 },
    { key: 'Tamarack', name: 'Tamarack', latin: 'Larix laricina', form: 'larch', evergreen: false,
      real: 17, crown: 5.2, dbh: 0.40, wind: [0.056, 3.0],
      ramps: {
        bare: { folA: R4('t0', 'tm1', 'tm2', 'tm3'), folB: R4('t0', 'tm1', 'tm2', 'tm3'), bark: BARK, twig: BARK },
        leafout: { folA: R4('tm1', 'tm2', 'tm3', 'tm3'), folB: R4('tm1', 'tm2', 'tm2', 'tm3'), bark: BARK, twig: BARK },
        summer: { folA: R4('t0', 'tm1', 'tm2', 'tm3'), folB: R4('t0', 'tm1', 'tm2', 'tm3'), bark: BARK, twig: BARK },
        peak: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('wood', 'e9', 'e9', 'e8'), bark: BARK, twig: BARK },
        fall: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('tar', 'wood', 'e9', 'e9'), bark: BARK, twig: BARK },
      },
      year: [['bare', 0], ['leafout', 14], ['summer', 23], ['peak', 72], ['fall', 79], ['bare', 84]], turnDays: 6, stagger: 4 },
    { key: 'BlackSpruce', name: 'Black Spruce', latin: 'Picea mariana', form: 'spire', evergreen: true,
      real: 11, crown: 2.8, dbh: 0.28, wind: [0.050, 2.0],
      ramps: ev(R4('t0', 'sp1', 'bs2', 'bs3'), R4('sp1', 'bs2', 'bs3', 'bs3')),
      year: [['summer', 0], ['flush', 26], ['summer', 42]], turnDays: 4, stagger: 3 },
    { key: 'BalsamFir', name: 'Balsam Fir', latin: 'Abies balsamea', form: 'spire', evergreen: true,
      real: 16, crown: 4.6, dbh: 0.40, wind: [0.034, 2.0],
      ramps: ev(R4('t0', 'sp1', 'bf2', 'bf3'), R4('sp1', 'bf2', 'bf3', 'bf3')),
      year: [['summer', 0], ['flush', 22], ['summer', 38]], turnDays: 4, stagger: 3 },
    { key: 'WhitePine', name: 'E. White Pine', latin: 'Pinus strobus', form: 'pine', evergreen: true,
      real: 27, crown: 11, dbh: 0.90, wind: [0.050, 3.6],
      ramps: ev(R4('t0', 'wp1', 'wp2', 'wp3'), R4('wp1', 'wp2', 'wp3', 'wp3')),   // flush: the pale candles of new growth
      year: [['summer', 0], ['flush', 20], ['summer', 36]], turnDays: 4, stagger: 3 },
    { key: 'WhiteCedar', name: 'E. White Cedar', latin: 'Thuja occidentalis', form: 'cedar', evergreen: true,
      real: 13, crown: 4.2, dbh: 0.45, wind: [0.030, 1.4],
      ramps: { summer: { folA: R4('t0', 'cb1', 'cb2', 'cb3'), folB: R4('t0', 'cb1', 'cb2', 'cb3'), bark: BARK, twig: BARK } },   // no flush that reads at 1x
      year: [['summer', 0]], turnDays: 4, stagger: 3 },
    { key: 'WhiteBirch', name: 'White Birch', latin: 'Betula papyrifera', form: 'oval', evergreen: false,
      real: 17, crown: 7.0, dbh: 0.40, wind: [0.070, 3.6],
      ramps: {
        bare: { folA: R4('t0', 'cb1', 'cb2', 'cb3'), folB: R4('t0', 'cb1', 'cb2', 'cb3'), bark: BIRCH_BARK, twig: BARK },
        leafout: { folA: R4('cb1', 'cb2', 'cb3', 'tm3'), folB: R4('cb1', 'cb2', 'cb3', 'cb3'), bark: BIRCH_BARK, twig: BARK },
        summer: { folA: R4('t0', 'cb1', 'cb2', 'cb3'), folB: R4('t0', 'cb1', 'cb2', 'cb3'), bark: BIRCH_BARK, twig: BARK },
        peak: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('wood', 'e9', 'e9', 'e8'), bark: BIRCH_BARK, twig: BARK },
        fall: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('tar', 'wood', 'e9', 'e9'), bark: BIRCH_BARK, twig: BARK },
      },
      year: [['bare', 0], ['leafout', 12], ['summer', 20], ['peak', 64], ['fall', 72], ['bare', 80]], turnDays: 6, stagger: 4 },
    { key: 'RedOak', name: 'Red Oak', latin: 'Quercus rubra', form: 'round', evergreen: false,
      real: 22, crown: 15, dbh: 0.85, wind: [0.032, 2.4],
      ramps: {
        bare: { folA: R4('t0', 'mp1', 'ro2', 'ro3'), folB: R4('t0', 'mp1', 'ro2', 'ro3'), bark: BARK, twig: BARK },
        leafout: { folA: R4('mp1', 'ro2', 'ro3', 'mp3'), folB: R4('mp1', 'ro2', 'ro3', 'ro3'), bark: BARK, twig: BARK },
        summer: { folA: R4('t0', 'mp1', 'ro2', 'ro3'), folB: R4('t0', 'mp1', 'ro2', 'ro3'), bark: BARK, twig: BARK },
        peak: { folA: R4('tar', 'bk2', 'or1', 'or2'), folB: R4('tar', 'bk2', 'or1', 'or1'), bark: BARK, twig: BARK },
        fall: { folA: R4('tar', 'bk2', 'wood', 'or1'), folB: R4('tar', 'bk2', 'or1', 'or2'), bark: BARK, twig: BARK },
      },
      // late to leaf, late to turn, and slow to drop: an oak holds its brown leaves well into the winter
      year: [['bare', 0], ['leafout', 18], ['summer', 26], ['peak', 70], ['fall', 80], ['bare', 96]], turnDays: 8, stagger: 5 },
    { key: 'TremblingAspen', name: 'Trembling Aspen', latin: 'Populus tremuloides', form: 'oval', evergreen: false,
      real: 18, crown: 5.0, dbh: 0.35, wind: [0.060, 2.8],
      ramps: {
        bare: { folA: R4('t0', 'tm1', 'tm2', 'tm3'), folB: R4('t0', 'tm1', 'tm2', 'tm3'), bark: ASPEN_BARK, twig: BARK },
        leafout: { folA: R4('tm1', 'tm2', 'tm3', 'tm3'), folB: R4('tm1', 'tm2', 'tm2', 'tm3'), bark: ASPEN_BARK, twig: BARK },
        summer: { folA: R4('t0', 'tm1', 'tm2', 'tm3'), folB: R4('t0', 'tm1', 'tm2', 'tm3'), bark: ASPEN_BARK, twig: BARK },
        peak: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('wood', 'e9', 'e9', 'e8'), bark: ASPEN_BARK, twig: BARK },
        fall: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('tar', 'wood', 'e9', 'e9'), bark: ASPEN_BARK, twig: BARK },
      },
      year: [['bare', 0], ['leafout', 13], ['summer', 21], ['peak', 66], ['fall', 74], ['bare', 80]], turnDays: 5, stagger: 4 },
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
  // ---- THE FORM COMES FROM PASS 4 ------------------------------------------------------------------
  // Pass 6 does not grow its own trees. It asks the live rig (TreeRig4, loaded beside it, never edited) for the
  // summer tree of the same species, variant and size and takes its skeleton and leaf masses as they are: every
  // limb, and every leaf mass as ONE clump whose lobes are that mass's ellipsoids. So the silhouette, the fork,
  // the sky gaps, the root flare and the true height are pass 4's by construction, for every variant and stage.
  // Pass 4 space: x across, y down the sheet (baseY the ground), z toward the camera  ->  here: east, south, up.
  function buildFrom4(sp, size, variant) {
    const P4 = globalThis.TreeRig4; if (!P4 || !P4.model) throw new Error('TreeRig6: load treeIsoRig4.js first; pass 6 takes its tree forms from it');
    const g = P4.model(sp.key, { size, season: 'summer', variant }).g, T = newTree(sp, size, variant);
    const W3 = (x, y, z) => [x - g.cx, z, g.baseY - y];
    T.H = g.H; T.trunkR = g.trunkR;
    if (g.env.ell) { const e = g.env.ell; T.env = { c: W3(e.x, e.y, 0), r: [e.rx, e.rz, e.ry] }; }
    else { const e = g.env.cone; T.env = { c: W3(e.x, (e.yb + e.yt) / 2, 0), r: [e.r, e.r, Math.max(4, (e.yb - e.yt) / 2)], cone: true }; }
    T.cw = Math.max(14, T.env.r[0] * 2);
    const stemR = g.trunkR * 1.6 + 2;
    for (const L of g.limbs) {
      const a = W3(L[0], L[1], L[2]), b = W3(L[3], L[4], L[5]), low = Math.max(a[2], b[2]) < T.H * 0.06 || (L[8] === 2 && Math.min(a[2], b[2]) <= 1);
      const onStem = L[8] === 2 && Math.hypot(a[0], a[1]) < stemR && Math.hypot(b[0], b[1]) < stemR;
      limb(T, a, mul(add(a, b), 0.5), b, L[6], L[7], L[8] === 2 ? MAT.BARK : MAT.TWIG, (low || onStem) ? 0 : 1 + L[9], (low || onStem) ? 0 : 1);
    }
    const by = new Map(); for (const c of g.clumps) { if (!by.has(c.m)) by.set(c.m, []); by.get(c.m).push(c); }
    for (const [m, list] of by) {
      const main = list.reduce((A, B) => A.rx * A.ry * A.rz >= B.rx * B.ry * B.rz ? A : B), c = W3(main.x, main.y, main.z);
      const lobes = list.filter(q => q !== main).map(q => ({ o: sub(W3(q.x, q.y, q.z), c), r: [q.rx, q.rz, q.ry] }));
      const e = [(c[0] - T.env.c[0]) / T.env.r[0], (c[1] - T.env.c[1]) / T.env.r[1], (c[2] - T.env.c[2]) / T.env.r[2]];
      const rank = clamp(c[2] / T.H, 0, 1) * 0.6 + clamp(Math.hypot(e[0], e[1]), 0, 1.2) * 0.3 + 0.1 * ((m * 0.618) % 1);
      clump(T, c, [main.rx, main.rz, main.ry], 0, m % 3 === 1 ? MAT.FOL_B : MAT.FOL_A, 1 + m, { lobes, env: e, rank }).m = m;
      // deciduous: a twig to each lobe, so the bare and thin shapes keep the crown's outline in wood
      if (!sp.evergreen) for (const l of lobes) { const b = add(c, mul(l.o, 0.9)); limb(T, c, add(mul(add(c, b), 0.5), [0, 0, -1]), b, 1.0, 0.7, MAT.TWIG, 1 + m, 2).spray = true; }
    }
    rankClumps(T);
    return T;
  }
  // order: 0 = the first clump to change (top and outside), 1 = the last. A stable sort, so it is the tree's own.
  function rankClumps(T) {
    const s = T.clumps.slice().sort((a, b) => b.rank - a.rank || a.idx - b.idx), n = Math.max(1, s.length - 1);
    s.forEach((c, i) => { c.order = i / n; c.orderByte = 1 + Math.round(c.order * 253); });
  }

  const MODELS = new Map();
  function model(key, o) {
    o = o || {}; const sp = need(key), size = sizeOf(o), variant = (o.variant | 0) % VARIANTS, id = key + '|' + size + '|' + variant;
    let T = MODELS.get(id);
    if (!T) { T = buildFrom4(sp, size, variant); T.key = key; MODELS.set(id, T); }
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
      if (P[2] <= Math.max(4, T.H * 0.06)) return P;                                             // the foot rows are rigid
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
    const reach = windReach(sp, size), left = Math.ceil(-x0) + reach + 2 + LEAF_PAD, right = Math.ceil(x1) + reach + 2 + LEAF_PAD, up = Math.ceil(-y0) + 3 + LEAF_PAD, pad = Math.ceil(y1) + 2;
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
  // WOOD is drawn here from the pass 4 skeleton that every shape shares: spheres sampled along each limb, the
  // nearest wins. A pixel's normal is set across the limb's axis (the axis snapped to 16 directions, the place
  // across it to 2 px and to fifths of the radius), so a limb is lit on one side and shaded on the other in flat
  // strips along its length, never a gradient and never a 1 px stripe. Bark grain is pass 4's own rule and noise on
  // pass 4's own pixel grid (plates on maple and tamarack, scales on spruce), keyed to the REST pose so it rides
  // the bark when the tree sways. Wood self-shadow is pass 4's traced crown shadow on its limbs (see SELF-SHADOW);
  // wood seen through a gap in the crown is buried, two steps down.
  // LEAVES are pass 4's own: its summer rest frame (TreeMaps4.rest, wind 0) gives every leaf (stamp), the dark
  // between the leaves, and each pixel's leaf mass. They are placed by the pivot, kept or dropped by shape (whole
  // masses for `fall`, whole leaves for `thin`), and moved with their mass by the wind pose. Each leaf is lit by
  // its one BENT normal (its own facing blended with its mass's and the crown's: see THE LEAF NORMAL) and its one
  // self-shadow step. Pass 4's leaf detail comes with it as structure the lighter applies as tone steps (form B
  // bits 2-3), never as painted light:
  //   a leaf's seam (its bottom row, over another leaf)         its own tone, one step down
  //   a contour where a nearer floret overlaps it                one step down (two on a conifer, across masses)
  //   pass 4's tone break, leaf by leaf                          one step down, or (fewer) one step up
  //   the dark between the leaves                                its MASS's normal, two steps down
  // Then the clean-up (TIDY): every leaf is a cluster holding a 2 x 2 block, and nothing the engine can tell apart
  // is a single pixel (lines are allowed, dots never). Pass 4's single-pixel tip highlight is not carried.
  const FACE = { TOP: 0, LEFT: 1, FRONT: 2, RIGHT: 3, UNDER: 4 };
  const STEP = { NONE: 0, DARK: 1, DEEP: 2, LIGHT: 3 };             // form B bits 2-3: tone steps the lighter applies
  const STEP_OF = [0, -1, -2, 1];
  // a tone step moves the light band. A step UP never lifts a leaf into the key band (the key is only for leaves the
  // sun itself reaches: no pale leaf alone in the shade) and is not applied under snow; a step down always is.
  const stepBand = (band, brk, fol, snowed) => { const s = STEP_OF[brk]; return s > 0 && (snowed || (fol && band + s >= 3)) ? band : clamp(band + s, 0, 3); };
  const THIN_KEEP = 0.42;                                            // share of its leaves a thin (bud, leaf-out) crown keeps
  const TURN_SPREAD = 64;                                            // a leaf turns up to half this many order steps either side of its mass
  const AXIS_STEP = Math.PI / 8;                                     // a limb's axis is snapped to 16 directions, so its faces are flat along it
  const LEAF_PAD = 4;                                                // cell room for leaves overhanging their mass
  const LIGHT_SHARE = 0.35;                                          // a lighter tone break is this share as common as a darker one
  // SELF-SHADOW (form B low bits): how much of a day's sun and sky reaches a leaf, taken from pass 4's own traced
  // shadow (its sun transmission, averaged over a day of suns from east to west) and its sky visibility. It is the
  // same under every sun, so it carries what a sun from above always does: the shade under each tier and in the heart
  // of the crown. Which SIDE is lit comes from the bent normals.
  const DAY_SUNS = [[70, 30], [125, 50], [180, 62], [235, 50], [290, 30]];   // [azimuth, elevation] degrees, averaged
  const VIS_MIX = 0.6, VIS_OCC = [0.62, 0.42];                       // leaf: sun share of the mix; mix -> self-shadow step 0 | 1 | 2
  const WOOD_VIS_OCC = [0.50, 0.26];                                // wood: the same mix, cut lower (limbs live inside the crown)
  const BURY_PX = 6;                                                 // wood with crown within this many px left, right and above is buried: two steps down
  const WOOD_REACH = 24, WOOD_OCC = [0.25, 0.55];                    // wood: px of cone above it, crown share -> self-shadow step 1 | 2
  const LEAF4 = {   // pass 4's per species leaf read: its tone-break share, its bark grain
    RedSpruce: { tone: 0.10, bark: 'scale', conifer: true },
    RedMaple:  { tone: 0.22, bark: 'plate', conifer: false },
    Tamarack:  { tone: 0.13, bark: 'plate', conifer: true },
    BlackSpruce: { tone: 0.10, bark: 'scale', conifer: true },
    BalsamFir: { tone: 0.09, bark: 'smooth', conifer: true },
    WhitePine: { tone: 0.12, bark: 'plate', conifer: true },
    WhiteCedar: { tone: 0.11, bark: 'shred', conifer: true },
    WhiteBirch: { tone: 0.20, bark: 'paper', conifer: false },
    RedOak:    { tone: 0.24, bark: 'furrow', conifer: false },
    TremblingAspen: { tone: 0.20, bark: 'smooth', conifer: false },
  };
  function lh(a, b, c) { let x = (Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(c | 0, 1274126177)) | 0; x = Math.imul(x ^ (x >>> 13), 1103515245); x ^= x >>> 16; return (x >>> 0) / 4294967296; }
  const occOf = (sv, ao) => { const q = VIS_MIX * sv + (1 - VIS_MIX) * ao; return q >= VIS_OCC[0] ? 0 : q >= VIS_OCC[1] ? 1 : 2; };

  // pass 4's leaves for one species, size and variant, read once: per pass 4 pixel its step and whether it wears
  // its mass's normal; per leaf (stamp) and per mass the normal pass 6 lights it by.
  // THE LEAF NORMAL. Pass 4 shades its crown with a shadow map traced for each sun; the channels cannot carry that,
  // so pass 6 bends the normals instead: each leaf's own facing is blended with the facing of the round mass it sits
  // on and the facing of the whole crown at that spot (a dome for a round crown, a cone for a spire). Under any sun
  // the crown then has one lit side and one shaded side, each mass is shaded underneath, and the leaves still break
  // the light up leaf by leaf. A conifer leans hardest on its mass (a bough), so each tier is lit on top and shaded
  // under. One normal per leaf; the dark between the leaves wears its mass's.
  const BEND = { round: { leaf: 0.80, mass: 0.50, crown: 1.0 }, cone: { leaf: 0.30, mass: 1.40, crown: 0.6 } };   // the blend: the leaf's own facing, its mass's, the crown's
  const LEAVES4 = new Map();
  function leaves4(key, size, variant) {
    const id = key + '|' + size + '|' + variant; let L = LEAVES4.get(id); if (L) return L;
    const M4 = root.TreeMaps4, R4 = root.TreeRig4;
    if (!M4 || !R4) throw new Error('TreeRig6: load treeIsoRig4.js and treeMaps4.js first; pass 6 takes its leaves from pass 4');
    const f4 = M4.rest(key, { size, season: 'summer', variant }), v = f4.v, W4 = v.w, H4 = v.h, N4 = W4 * H4, FOL = R4.M.FOLIAGE, info = LEAF4[key];
    const isF = (j) => v.a[j] && v.mat[j] === FOL;
    const step = new Uint8Array(N4), useMass = new Uint8Array(N4), mass = new Map(), stamp = new Map(), sv = new Float32Array(N4);
    const suns = DAY_SUNS.map(([az, el]) => { const V = R4.toView(R4.dirOf(az, el)); return { V, T: R4.sunTrans(f4, { sunV: V, sunI: 1 }) }; });
    for (const S of suns) for (let j = 0; j < N4; j++) sv[j] += S.T[j] / suns.length;
    // a leaf's reach: the day's suns it FACES, weighted by how squarely, and how much of each gets through to it
    const reach = (n, js) => { let a = 0, w = 0; for (const S of suns) { const f = Math.max(0.05, n[0] * S.V[0] + n[1] * S.V[1] + n[2] * S.V[2]); let t = 0; for (const j of js) t += S.T[j]; a += f * t / js.length; w += f; } return a / w; };
    // the crown: per row its foliage extent, smoothed over a band of rows; its overall top and bottom
    const rl = new Float32Array(H4).fill(NaN), rr = new Float32Array(H4).fill(NaN); let cy0 = H4, cy1 = -1;
    for (let j = 0; j < N4; j++) { if (!isF(j)) continue; const x = j % W4, y = (j / W4) | 0;
      if (!(rl[y] <= x)) rl[y] = x; if (!(rr[y] >= x)) rr[y] = x; if (y < cy0) cy0 = y; if (y > cy1) cy1 = y;
      const m = v.mid[j]; let M = mass.get(m); if (!M) { M = { n: [0, 0, 0], ao: 0, k: 0, x0: x, x1: x, y0: y, y1: y, js: [] }; mass.set(m, M); } M.js.push(j);
      M.x0 = Math.min(M.x0, x); M.x1 = Math.max(M.x1, x); M.y0 = Math.min(M.y0, y); M.y1 = Math.max(M.y1, y);
      const s = v.st[j]; if (s < 0) continue;
      M.n[0] += v.nx[j]; M.n[1] += v.ny[j]; M.n[2] += v.nz[j]; M.ao += v.ao[j]; M.k++;
      let S = stamp.get(s); if (!S) { S = { n: [0, 0, 0], x: 0, y: 0, k: 0, m, sv: 0, ao: 0, js: [] }; stamp.set(s, S); } S.js.push(j);
      S.n[0] += v.nx[j]; S.n[1] += v.ny[j]; S.n[2] += v.nz[j]; S.x += x; S.y += y; S.ao += v.ao[j]; S.k++; }
    const SM = Math.max(3, Math.round((cy1 - cy0) / 12)), cxr = new Float32Array(H4), hwr = new Float32Array(H4);
    for (let y = cy0; y <= cy1; y++) { let l = 0, r = 0, k = 0;
      for (let d = -SM; d <= SM; d++) { const q = y + d; if (q < cy0 || q > cy1 || isNaN(rl[q])) continue; l += rl[q]; r += rr[q]; k++; }
      cxr[y] = k ? (l + r) / (2 * k) : W4 / 2; hwr[y] = k ? Math.max(4, (r - l) / (2 * k) + 1) : 4; }
    const cyc = (cy0 + cy1) / 2, ryc = Math.max(4, (cy1 - cy0) / 2), cone = info.conifer;
    const crownN = (x, y) => { const yy = clamp(Math.round(y), cy0, cy1), u = clamp((x - cxr[yy]) / hwr[yy], -1, 1);
      const w = cone ? -0.30 : clamp((y - cyc) / ryc, -1, 1) * 0.45 - 0.20; return norm3([u * 0.95, w, Math.sqrt(Math.max(0.06, 1 - u * u * 0.9 - w * w))]); };
    const massN = (M, x, y) => { const u = clamp((x - M.cx) / M.rx, -1, 1), w = clamp((y - M.cy) / M.ry, -1, 1), d = u * u + w * w, k = d > 1 ? 1 / Math.sqrt(d) : 1;
      return [u * k, w * k, Math.sqrt(Math.max(0, 1 - d * k * k))]; };
    const B = cone ? BEND.cone : BEND.round, bend = (a, b, c) => norm3([0, 1, 2].map(q => a[q] * B.leaf + b[q] * B.mass + c[q] * B.crown));
    for (const M of mass.values()) { M.cx = (M.x0 + M.x1) / 2; M.cy = (M.y0 + M.y1) / 2; M.rx = Math.max(3, (M.x1 - M.x0) / 2 + 1); M.ry = Math.max(3, (M.y1 - M.y0) / 2 + 1);
      M.ao = M.k ? M.ao / M.k : 0.5; M.n = bend(M.k ? norm3(M.n) : [0, 0, 1], [0, 0, 1], crownN(M.cx, M.cy)); M.occ = occOf(reach(M.n, M.js), M.ao); delete M.js; }
    for (const S of stamp.values()) { const x = S.x / S.k, y = S.y / S.k, M = mass.get(S.m); S.n = bend(norm3(S.n), massN(M, x, y), crownN(x, y)); S.occ = occOf(reach(S.n, S.js), S.ao / S.k); delete S.js; }
    for (let y = 0; y < H4; y++) for (let x = 0; x < W4; x++) {
      const j = y * W4 + x; if (!isF(j)) continue; const s = v.st[j];
      if (s < 0) { step[j] = STEP.DEEP; useMass[j] = 1; continue; }
      let crev = 0;
      for (const k of [x > 0 ? j - 1 : -1, x < W4 - 1 ? j + 1 : -1, y > 0 ? j - W4 : -1, y < H4 - 1 ? j + W4 : -1]) {
        if (k < 0 || !v.a[k] || v.id[k] === v.id[j] || !(v.z[k] > v.z[j] + 1.0)) continue;
        crev = Math.max(crev, info.conifer && v.mid[k] !== v.mid[j] && v.z[k] > v.z[j] + 2.5 ? 2 : 1);
      }
      if (crev) { step[j] = crev; continue; }                       // a contact crevice: the leaf's own tone, one or two down
      const b = j + W4; if (y > 0 && y < H4 - 1 && isF(b) && v.st[b] !== s && v.st[j - W4] === s) { step[j] = STEP.DARK; continue; }   // the seam: a leaf's own bottom edge, a step down, where it has a row above
      const hj = lh(s, 19, 77); step[j] = hj < info.tone ? STEP.DARK : hj > 1 - info.tone * LIGHT_SHARE ? STEP.LIGHT : STEP.NONE;   // pass 4's tone break, a leaf at a time
    }
    L = { f4, v, pivot: f4.mdl.pivot, step, useMass, mass, stamp, sv, suns, FOL };
    LEAVES4.set(id, L); return L;
  }

  function frame(key, o) {
    o = o || {};
    const sp = need(key), size = sizeOf(o), T = model(key, o), info = LEAF4[key];
    const state = o.state || null, shape = o.shape || (state ? STATES[state].shape : 'full');
    if (sp.shapes.indexOf(shape) < 0) throw new Error('TreeRig6: ' + key + ' has no shape "' + shape + '"');
    const stiff = (state ? STATES[state].wind : shape === 'bare' ? STATES.bare.wind : shape === 'fall' ? STATES.fall.wind : shape === 'thin' ? STATES.leafout.wind : 1) * (1 - (1 - SNOW_WIND) * clamp(o.snow || 0, 0, 1));
    const pose = poseFn(T, o.sway | 0, o.wind, stiff);
    const cell = cellOf(key, size), W = cell.w, Hh = cell.h, px = cell.pivot[0], py = cell.pivot[1], N = W * Hh;
    const depth = new Float32Array(N).fill(-1e9), part = new Int16Array(N).fill(-1), face = new Uint8Array(N), mat = new Uint8Array(N), hz = new Float32Array(N);
    const nv = new Float32Array(N * 3), occ = new Uint8Array(N), brk = new Uint8Array(N), leaf = new Int32Array(N).fill(-1), order = new Uint8Array(N);
    const wr = new Float32Array(N), gx = new Int16Array(N), gy = new Int16Array(N);
    const parts = [];
    const setN = (i, a, b, c) => { nv[i * 3] = a; nv[i * 3 + 1] = b; nv[i * 3 + 2] = c; };

    // WOOD
    for (const L of T.limbs) {
      if (L.spray && shape === 'full') continue;                       // the twig spray shows only where leaves are thin or gone
      const a = L.a, c = L.c, b = L.b, lg = L.level > 0 ? L.g : 0;   // each sampled point is posed, so the foot is exactly still
      const pid = parts.length; parts.push({ kind: 'limb', mat: L.mat, limb: L, c: pose.at(bez(a, c, b, 0.5), lg), orderByte: 0, g: L.g, level: L.level });
      const len = Math.hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]) + Math.hypot(c[0] - (a[0] + b[0]) / 2, c[1] - (a[1] + b[1]) / 2, c[2] - (a[2] + b[2]) / 2);
      const steps = Math.max(2, Math.ceil(len * 2.2));
      for (let s = 0; s <= steps; s++) {
        const t = s / steps, R0 = bez(a, c, b, t), P = pose.at(R0, lg), r = lerp(L.r0, L.r1, t);
        const sx = px + P[0], sy = py - P[2] * CE + P[1] * SE, dP = P[1] * CE + P[2] * SE;
        const shx = Math.round(sx - (px + R0[0])), shy = Math.round(sy - (py - R0[2] * CE + R0[1] * SE));
        const Tg = [2 * (1 - t) * (c[0] - a[0]) + 2 * t * (b[0] - c[0]), 2 * (1 - t) * (c[1] - a[1]) + 2 * t * (b[1] - c[1]), 2 * (1 - t) * (c[2] - a[2]) + 2 * t * (b[2] - c[2])];
        let tx = Tg[0], ty = -Tg[2] * CE + Tg[1] * SE; { const an = Math.round(Math.atan2(ty, tx) / AXIS_STEP) * AXIS_STEP; tx = Math.cos(an); ty = Math.sin(an); }   // the limb's axis on screen, in 16 directions
        const rr = Math.max(r, 0.6), x0 = Math.floor(sx - rr), x1 = Math.ceil(sx + rr), y0 = Math.floor(sy - rr), y1 = Math.ceil(sy + rr), snap = rr >= 2.5;
        for (let Y = y0; Y <= y1; Y++) for (let X = x0; X <= x1; X++) {
          if (X < 0 || Y < 0 || X >= W || Y >= Hh) continue;
          if (Y > py + 1) continue;                                      // the foot is cut flat, one row under the pivot as in pass 4
          const dx = X - sx, dy = Y - sy, d2 = dx * dx + dy * dy; if (d2 > rr * rr && !(rr < 1 && Math.round(sx) === X && Math.round(sy) === Y)) continue;
          const i = Y * W + X, dd = dP + Math.sqrt(Math.max(0, rr * rr - d2)); if (dd <= depth[i]) continue;
          let nx, ny;
          if (!snap) { nx = 0; ny = -0.45; }                              // a twig is one tone: it faces the camera, a little up
          else { const e = dx * -ty + dy * tx, es = Math.round(clamp(Math.floor(e / 2) * 2 + 1, -rr, rr) / rr * 5) / 5; nx = -ty * es; ny = tx * es; }   // across the axis, in 2 px steps
          const l2 = nx * nx + ny * ny, k = l2 > 0.92 ? Math.sqrt(0.92 / l2) : 1; nx *= k; ny *= k;
          depth[i] = dd; part[i] = pid; face[i] = ny < -0.35 ? FACE.TOP : FACE.FRONT; mat[i] = L.mat; hz[i] = P[2];
          setN(i, nx, ny, Math.sqrt(Math.max(0, 1 - nx * nx - ny * ny))); wr[i] = r; gx[i] = X - shx; gy[i] = Y - shy;
        }
      }
    }
    // bark grain: pass 4's own rule and noise, on pass 4's own pixel grid at the rest pose, so a trunk carries pass 4's
    // plates (or scales) exactly, both ways, and they ride the limb as it sways
    const sd = (key.length * 13 + Math.round(sp.real * 7)) % 97, P4 = leaves4(key, size, T.variant).pivot, gox = px - P4.x, goy = py - P4.y;
    const vn = (x, y, q) => { const n = Math.sin(x * 127.1 + y * 311.7 + q * 74.7) * 43758.5453; return n - Math.floor(n); };
    for (let i = 0; i < N; i++) {
      if (part[i] < 0 || wr[i] < 1.6) continue; const x = gx[i] - gox, y = gy[i] - goy;
      const G = info.bark, md = (a, m) => ((a % m) + m) % m;
      if (G === 'plate') { const col = Math.floor((x + Math.floor(y / 14)) / 3), sn = vn(col, Math.floor(y / 14), sd + 11);
        brk[i] = sn < 0.22 ? STEP.DARK : sn > 0.78 ? STEP.LIGHT : 0; if (md(y + col * 5, 14) === 0 && vn(col, 9, sd) > 0.4) brk[i] = STEP.DARK; }
      else if (G === 'scale') { const sn = vn(Math.floor(x / 2), Math.floor(y / 3), sd + 11); brk[i] = sn < 0.24 ? STEP.DARK : sn > 0.80 ? STEP.LIGHT : 0; }
      else if (G === 'furrow') { const sn = vn(Math.floor((x + Math.floor(y / 11)) / 2), 3, sd + 11); brk[i] = sn < 0.30 ? STEP.DARK : sn > 0.62 ? STEP.LIGHT : 0; }   // oak: long ridges
      else if (G === 'shred') { const sn = vn(Math.floor(x / 1.5), Math.floor(y / 22), sd + 11); brk[i] = sn < 0.18 ? STEP.DARK : sn > 0.84 ? STEP.LIGHT : 0; }   // cedar: strips
      else if (G === 'smooth') { brk[i] = vn(Math.floor(x / 6), Math.floor(y / 9), sd + 11) > 0.93 && md(x, 6) < 2 && md(y, 9) < 2 ? STEP.DEEP : 0; }   // fir, aspen: rare dark knots
      else if (G === 'paper' && mat[i] === MAT.BARK) { const bY = Math.floor(y / 5), seg = Math.floor((x + bY * 3) / 7); brk[i] = vn(seg, bY, sd + 23) > 0.74 && md(y, 5) < 2 ? STEP.DEEP : 0; }   // birch: dark bands on white
    }
    const wood = { depth: depth.slice(), part: part.slice(), face: face.slice(), mat: mat.slice(), hz: hz.slice(), nv: nv.slice(), brk: brk.slice() };

    // LEAVES
    let kept = 0;
    if (shape !== 'bare') {
      const L4 = leaves4(key, size, T.variant), v = L4.v, W4 = v.w, H4 = v.h, ox = px - L4.pivot.x, oy = py - L4.pivot.y, byM = new Map();
      for (const C of T.clumps) {
        if (shape === 'fall' && !(C.order > 0.5)) continue;           // leaf-fall by whole masses
        const M = L4.mass.get(C.m); if (!M) continue;
        const cc = pose.at(C.c, C.g), pid = parts.length;
        parts.push({ kind: 'clump', mat: C.mat, clump: C, c: cc, orderByte: C.orderByte, g: C.g, m: C.m, nm: M.n, occ: M.occ,
          dx: Math.round(cc[0] - C.c[0]), dy: Math.round(-(cc[2] - C.c[2]) * CE + (cc[1] - C.c[1]) * SE), dz: (cc[1] - C.c[1]) * CE + (cc[2] - C.c[2]) * SE });
        byM.set(C.m, pid);
      }
      for (let y = 0; y < H4; y++) for (let x = 0; x < W4; x++) {
        const j = y * W4 + x; if (!v.a[j] || v.mat[j] !== L4.FOL) continue;
        const pid = byM.get(v.mid[j]); if (pid == null) continue;
        const s = v.st[j]; if (shape === 'thin' && (s < 0 || lh(s, 7, 991) >= THIN_KEEP)) continue;
        const P = parts[pid], X = x + ox + P.dx, Y = y + oy + P.dy; if (X < 0 || Y < 0 || X >= W || Y >= Hh) continue;
        const i = Y * W + X, d = v.z[j] + P.dz; if (d <= depth[i]) continue;
        depth[i] = d; part[i] = pid; face[i] = FACE.FRONT; mat[i] = P.mat; hz[i] = P.c[2]; brk[i] = L4.step[j]; wr[i] = 0;
        if (L4.useMass[j]) { setN(i, P.nm[0], P.nm[1], P.nm[2]); occ[i] = P.occ; leaf[i] = -1; order[i] = P.orderByte; }
        else { const S = L4.stamp.get(s), sn = S.n; setN(i, sn[0], sn[1], sn[2]); occ[i] = S.occ; leaf[i] = s; order[i] = clamp(Math.round(P.orderByte + (lh(s, 3, 555) - 0.5) * TURN_SPREAD), 1, 254); }
      }
    }
    // wood self-shadow. A full crown: pass 4's own day-sun reach at the limb's rest position (its crown shadow on its
    // limbs; wood that pass 4 hides under leaves is buried, two steps). Any other shape: the share of a cone above
    // the pixel that is crown, so a limb under what leaves remain is a step or two down and the open trunk is not.
    const L4w = shape === 'full' ? leaves4(key, size, T.variant) : null;
    for (let Y = 0; Y < Hh; Y++) for (let X = 0; X < W; X++) {
      const i = Y * W + X; if (part[i] < 0 || parts[part[i]].kind !== 'limb') continue; let n = 0, t = 0;
      { const fol = (x, y) => x >= 0 && y >= 0 && x < W && y < Hh && part[y * W + x] >= 0 && parts[part[y * W + x]].kind === 'clump'; let l = 0, r = 0, u = 0;   // BURIED: wood seen through a gap in the crown
        for (let d = 1; d <= BURY_PX; d++) { if (fol(X - d, Y)) l = 1; if (fol(X + d, Y)) r = 1; if (fol(X, Y - d)) u = 1; }
        if (l && r && u) { occ[i] = 2; continue; } }
      if (L4w) { const v4 = L4w.v, x4 = gx[i] - (px - L4w.pivot.x), y4 = gy[i] - (py - L4w.pivot.y);
        if (x4 >= 0 && y4 >= 0 && x4 < v4.w && y4 < v4.h) { const j = y4 * v4.w + x4;
          if (v4.a[j]) { if (v4.mat[j] === L4w.FOL) { occ[i] = 2; continue; }
            let a = 0, w = 0; for (const S of L4w.suns) { const f = Math.max(0.05, nv[i * 3] * S.V[0] + nv[i * 3 + 1] * S.V[1] + nv[i * 3 + 2] * S.V[2]); a += f * S.T[j]; w += f; }
            const q = a / w; occ[i] = q >= WOOD_VIS_OCC[0] ? 0 : q >= WOOD_VIS_OCC[1] ? 1 : 2; continue; } } }
      for (let k = 2; k <= WOOD_REACH; k += 2) { const y = Y - k; if (y < 0) break;
        for (const f of [-0.5, 0, 0.5]) { const x = X + Math.round(f * k); if (x < 0 || x >= W) continue; t++; const j = y * W + x; if (part[j] >= 0 && parts[part[j]].kind === 'clump') n++; } }
      const sh = t ? n / t : 0; occ[i] = sh >= WOOD_OCC[1] ? 2 : sh >= WOOD_OCC[0] ? 1 : 0;
    }
    const fr = { key, sp, T, size, stage: stageName(size), shape, state, variant: T.variant, sway: o.sway | 0, w: W, h: Hh, pivot: cell.pivot.slice(), cell,
      depth, part, face, mat, hz, nv, occ, brk, leaf, order, wr, parts, wood, removed: 0, merged: 0, leaves: 0, loose: 0 };
    tidy(fr);
    finish(fr);
    return fr;
  }

  // ---- TIDY: leaves are clusters, nothing is a dot ---------------------------------------------------
  // What decides a pixel's tone under ANY sky is its key: a leaf pixel's is its leaf (one normal, one sky
  // visibility, one turn order) and its step (body, seam, crevice, tone break); the dark between the leaves is
  // its mass's normal and step; wood's is its normal, self-shadow and step. Two rules:
  //   CLUSTER  every connected piece of one leaf holds a 2 x 2 block of that leaf (a leaf is a cluster, its seam
  //            and crevice lines part of it; never a sliver). A piece that fails first grows into the dark of its
  //            own mass beside it; else it joins the neighbouring leaf it shares most border with (taking that
  //            leaf's normal, keeping its own steps); else it becomes the dark between the leaves.
  //   NO DOTS  every run of one key is 2 px or more (lines are allowed, wood's diagonally too; dots never). A lone pixel takes the step
  //            of its own leaf beside it, else the key of its best neighbour; foliage with no foliage beside it
  //            is dropped and the wood under it, if any, shows again.
  function keyOf(fr, i) {
    const p = fr.part[i]; if (p < 0) return -1;
    if (fr.parts[p].kind === 'clump') return fr.leaf[i] >= 0 ? 2 + (fr.leaf[i] * 4 + fr.brk[i]) * 2 : 3 + ((fr.parts[p].m + 1) * 4 + fr.brk[i]) * 2;
    const q = (v) => Math.round((v + 1) * 127.5);                     // the normal channel's own 8-bit step
    return -2 - (((q(fr.nv[i * 3]) * 256 + q(fr.nv[i * 3 + 1])) * 3 + fr.occ[i]) * 4 + fr.brk[i]) * 4 - fr.mat[i];
  }
  function tidy(fr) {
    const W = fr.w, Hh = fr.h, N = W * Hh, part = fr.part, parts = fr.parts, K = new Float64Array(N);
    const isClump = (i) => part[i] >= 0 && parts[part[i]].kind === 'clump';
    // wood self-shadow: majority over a 5 x 5 of the same limb, so a limb does not flicker along its length
    { const o2 = fr.occ.slice();
      for (let Y = 0; Y < Hh; Y++) for (let X = 0; X < W; X++) { const i = Y * W + X; if (part[i] < 0 || parts[part[i]].kind !== 'limb') continue; const c = [0, 0, 0];
        for (let dy = -2; dy <= 2; dy++) for (let dx = -2; dx <= 2; dx++) { const x = X + dx, y = Y + dy; if (x < 0 || y < 0 || x >= W || y >= Hh) continue; const j = y * W + x; if (part[j] === part[i]) c[fr.occ[j]]++; }
        o2[i] = c[2] >= c[1] && c[2] >= c[0] ? 2 : c[1] >= c[0] ? 1 : 0; }
      fr.occ.set(o2); }
    for (let i = 0; i < N; i++) K[i] = keyOf(fr, i);
    const nb = (i) => { const x = i % W; return [i >= W ? i - W : -1, i < N - W ? i + W : -1, x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1]; };
    const copyN = (i, j) => { fr.nv[i * 3] = fr.nv[j * 3]; fr.nv[i * 3 + 1] = fr.nv[j * 3 + 1]; fr.nv[i * 3 + 2] = fr.nv[j * 3 + 2]; };
    const asLeaf = (i, j) => { part[i] = part[j]; fr.mat[i] = fr.mat[j]; fr.hz[i] = fr.hz[j]; fr.leaf[i] = fr.leaf[j]; fr.occ[i] = fr.occ[j]; fr.order[i] = fr.order[j]; copyN(i, j); if (!(fr.depth[i] > fr.depth[j])) fr.depth[i] = fr.depth[j]; fr.merged++; };
    const asDark = (i) => { const P = parts[part[i]]; fr.leaf[i] = -1; fr.brk[i] = STEP.DEEP; fr.occ[i] = P.occ; fr.order[i] = P.orderByte; fr.nv[i * 3] = P.nm[0]; fr.nv[i * 3 + 1] = P.nm[1]; fr.nv[i * 3 + 2] = P.nm[2]; fr.merged++; };
    const take = (i, j) => { asLeaf(i, j); fr.face[i] = fr.face[j]; fr.brk[i] = fr.brk[j]; };
    const drop = (i) => { const w = fr.wood; part[i] = w.part[i]; fr.face[i] = w.face[i]; fr.mat[i] = w.mat[i]; fr.hz[i] = w.hz[i]; fr.brk[i] = w.brk[i]; fr.depth[i] = w.depth[i]; fr.leaf[i] = -1; fr.order[i] = 0;
      fr.nv[i * 3] = w.nv[i * 3]; fr.nv[i * 3 + 1] = w.nv[i * 3 + 1]; fr.nv[i * 3 + 2] = w.nv[i * 3 + 2]; fr.removed++; };
    let left = 0;
    for (let pass = 0; pass < 16; pass++) {
      let bad = 0;
      // CLUSTER
      const lab = new Int32Array(N).fill(-1), st = []; let nl = 0;
      for (let i0 = 0; i0 < N; i0++) {
        if (fr.leaf[i0] < 0 || lab[i0] >= 0 || !isClump(i0)) continue; const L = fr.leaf[i0], id = nl++, pxs = []; lab[i0] = id; st.push(i0);
        while (st.length) { const i = st.pop(); pxs.push(i); for (const j of nb(i)) if (j >= 0 && lab[j] < 0 && fr.leaf[j] === L && isClump(j)) { lab[j] = id; st.push(j); } }
        const has2 = () => pxs.some(i => (i % W) < W - 1 && i < N - W && lab[i + 1] === id && lab[i + W] === id && lab[i + W + 1] === id);
        if (has2()) continue;
        bad++;
        // grow into the dark of its own mass
        const m = parts[part[i0]].m; let grown = false;
        for (const i of pxs) { if (grown) break; const x = i % W;
          for (const q of [[i, i + 1, i + W, i + W + 1], [i - 1, i, i + W - 1, i + W], [i - W, i - W + 1, i, i + 1], [i - W - 1, i - W, i - 1, i]]) {
            if ((x === 0 && (q[0] === i - 1 || q[0] === i - W - 1)) || (x === W - 1 && (q[1] === i + 1 || q[1] === i - W + 1))) continue;
            if (q.some(t => t < 0 || t >= N || !(lab[t] === id || (isClump(t) && fr.leaf[t] < 0 && parts[part[t]].m === m)))) continue;
            for (const t of q) if (lab[t] !== id) { take(t, i); lab[t] = id; }
            grown = true; break; } }
        if (grown) continue;
        // join the neighbouring leaf it shares most border with
        const tally = new Map();
        for (const i of pxs) for (const j of nb(i)) if (j >= 0 && lab[j] !== id && fr.leaf[j] >= 0 && isClump(j)) { const k = fr.leaf[j]; const t = tally.get(k) || [0, j]; t[0] += parts[part[j]].m === m ? 2 : 1; tally.set(k, t); }
        let best = null; for (const t of tally.values()) if (!best || t[0] > best[0]) best = t;
        if (best) { for (const i of pxs) asLeaf(i, best[1]); continue; }
        // else the dark between the leaves, or gone
        const touchesDark = pxs.some(i => nb(i).some(j => j >= 0 && isClump(j) && fr.leaf[j] < 0));
        for (const i of pxs) { if (touchesDark) asDark(i); else drop(i); }
      }
      for (let i = 0; i < N; i++) K[i] = keyOf(fr, i);
      // NO DOTS
      const run = new Int32Array(N).fill(-1), size = []; let nr = 0;
      for (let i0 = 0; i0 < N; i0++) { if (K[i0] === -1 || run[i0] >= 0) continue; const k = K[i0], id = nr++; let n = 0; run[i0] = id; st.push(i0);
        while (st.length) { const i = st.pop(); n++; for (const j of nb(i)) if (j >= 0 && run[j] < 0 && K[j] === k) { run[j] = id; st.push(j); } }
        size.push(n); }
      for (let i = 0; i < N; i++) {
        if (K[i] === -1 || size[run[i]] >= 2) continue;
        if (!isClump(i)) { const x = i % W, d8 = [x > 0 ? i - W - 1 : -1, x < W - 1 ? i - W + 1 : -1, x > 0 ? i + W - 1 : -1, x < W - 1 ? i + W + 1 : -1]; if (d8.some(j => j >= 0 && j < N && K[j] === K[i])) continue; }   // a twig's diagonal stroke is a line
        bad++;
        const ns = nb(i).filter(j => j >= 0 && K[j] !== -1);
        if (fr.leaf[i] >= 0) { const j = ns.find(q => fr.leaf[q] === fr.leaf[i]); if (j != null) { fr.brk[i] = fr.brk[j]; K[i] = keyOf(fr, i); continue; } }
        const fol = isClump(i), cand = ns.filter(j => isClump(j) === fol);
        if (!cand.length) { if (fol) { drop(i); K[i] = keyOf(fr, i); } else if (ns.length) { take(i, ns[0]); K[i] = K[ns[0]]; }
          else { part[i] = -1; fr.mat[i] = MAT.NONE; fr.leaf[i] = -1; fr.depth[i] = -1e9; K[i] = -1; }   // a twig tip cut off by itself: gone
          continue; }
        let j = cand.find(q => size[run[q]] >= 2 && (fr.leaf[q] >= 0) === (fr.leaf[i] >= 0)); if (j == null) j = cand.find(q => size[run[q]] >= 2); if (j == null) j = cand[0];
        take(i, j); K[i] = K[j];
      }
      left = bad;
      if (!bad) break;
    }
    fr.loose = left;
    const seen = new Set(); for (let i = 0; i < N; i++) if (fr.leaf[i] >= 0) seen.add(fr.leaf[i]); fr.leaves = seen.size;
  }

  // ---- FINISH: the per-pixel values the channels are packed from -----------------------------------
  // Snow, three flat steps (pass 4's encoding: the cover x 254 at which the pixel turns): a whole leaf by its own
  // facing and sky visibility, with pass 4's per-leaf jitter, so snow lies leaf by leaf; limb tops by their facing.
  // Seams, gaps and contours never take snow: they stay dark under the snowed leaves.
  const UPV = toView([0, 0, 1]);
  function finish(fr) {
    const W = fr.w, Hh = fr.h, N = W * Hh, part = fr.part, parts = fr.parts;
    let zmin = 1e9, zmax = -1e9; for (let i = 0; i < N; i++) if (part[i] >= 0) { if (fr.depth[i] < zmin) zmin = fr.depth[i]; if (fr.depth[i] > zmax) zmax = fr.depth[i]; }
    if (zmin > zmax) { zmin = 0; zmax = 1; }
    fr.zmin = zmin; fr.zmax = zmax;
    for (const p of parts) p.depth = p.c[1] * CE + p.c[2] * SE;
    const snow = new Uint8Array(N).fill(255);
    // snow lies on a leaf's CORE: the pixels inside a 2 x 2 block of that leaf (its seam and any tail stay dark under it)
    const same = (i, j) => j >= 0 && j < N && fr.leaf[j] === fr.leaf[i] && part[j] === part[i];
    const core = (i) => { const x = i % W; return (x > 0 && same(i, i - 1) && same(i, i - W) && same(i, i - W - 1)) || (x < W - 1 && same(i, i + 1) && same(i, i - W) && same(i, i - W + 1)) ||
      (x > 0 && same(i, i - 1) && same(i, i + W) && same(i, i + W - 1)) || (x < W - 1 && same(i, i + 1) && same(i, i + W) && same(i, i + W + 1)); };
    for (let i = 0; i < N; i++) {
      if (part[i] < 0) continue; const p = parts[part[i]], up = fr.nv[i * 3] * UPV[0] + fr.nv[i * 3 + 1] * UPV[1] + fr.nv[i * 3 + 2] * UPV[2], o = fr.occ[i];
      if (p.kind === 'clump') { if (fr.leaf[i] < 0 || !core(i)) continue; const u = up + (lh(fr.leaf[i], 7, 91) - 0.5) * 0.2;
        snow[i] = o === 0 && u > 0.70 ? 64 : o <= 1 && u > 0.52 ? 128 : o <= 1 && u > 0.34 ? 200 : 255; }
      else if (fr.face[i] === FACE.TOP) snow[i] = o === 0 && up > 0.62 ? 128 : o <= 1 && up > 0.45 ? 200 : 255;   // wood: only a limb's upper face, never the side of an upright bole
    }
    // wood snow keeps the no-dot rule: a snowed wood pixel with no snowed 4-neighbour waits for the next step
    for (const cover of [128, 200]) for (let pass = 0; pass < 3; pass++) { const up = [], s = (j) => j >= 0 && j < N && part[j] >= 0 && snow[j] <= cover;
      for (let i = 0; i < N; i++) { if (snow[i] > cover || part[i] < 0 || parts[part[i]].kind !== 'limb') continue; const x = i % W;
        if (!((x > 0 && s(i - 1)) || (x < W - 1 && s(i + 1)) || s(i - W) || s(i + W))) up.push(i); }
      if (!up.length) break; for (const i of up) snow[i] = cover === 128 ? 200 : 255; }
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
  function faceNormalView(fr, i) { return [fr.nv[i * 3], fr.nv[i * 3 + 1], fr.nv[i * 3 + 2]]; }
  const BAND_CUT = [0.28, 0.64, 0.80];                                 // exposure -> band: shade | half | lit | key
  function bandOf(e) { return e < BAND_CUT[0] ? 0 : e < BAND_CUT[1] ? 1 : e < BAND_CUT[2] ? 2 : 3; }
  const SKY_OCC = [1, 0.80, 0.60], SUN_OCC = [1, 0.70, 0.40];
  const TRANS = 0.40;                                                   // sun through a leaf turned away from it (foliage only)
  function exposure(nv, occ, sunV, sunI, skyI, fol) {
    const up = -nv[1] * CE + nv[2] * SE;                                    // how much the face looks at the sky
    const nl = nv[0] * sunV[0] + nv[1] * sunV[1] + nv[2] * sunV[2], d = Math.max(0, nl);
    return skyI * (0.56 + 0.30 * up) * SKY_OCC[occ] + sunI * d * SUN_OCC[occ] * 0.80 + (fol && nl < 0 ? sunI * TRANS * Math.pow(-nl, 0.7) * SUN_OCC[occ] : 0);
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
        r = stepBand(bandOf(exposure(n, fr.occ[i], KEY_V, 1, 0.6, fol)), fr.brk[i], fol, false) * 85;
        g = (n[0] * RIM_V[0] + n[1] * RIM_V[1] + n[2] * RIM_V[2]) > 0.62 && fr.occ[i] === 0 ? 255 : 0;
        b = Math.round(clamp(((fol ? p.depth : fr.depth[i]) - fr.zmin) / zr, 0, 1) * 255);
      }
      else if (name === 'form') {
        const X = (i % W) - fr.pivot[0];
        const east = fol ? p.c[0] : Math.round(X / (M2PX * 0.5)) * (M2PX * 0.5), up = fol ? p.c[2] : Math.round(fr.hz[i] / (M2PX * 0.5)) * (M2PX * 0.5);
        r = clamp(128 + Math.round(east / M8), 0, 255); g = clamp(Math.round(Math.max(0, up) / M8), 0, 255);
        b = (fr.mat[i] << 4) | (fr.brk[i] << 2) | fr.occ[i]; a = fol ? fr.order[i] : 0;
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
  //           then the tone step (form B bits 2-3), then the leaf edges and tips (LEAF EDGES, in light())
  //   tone  = ramp[state][material][band]; a clump at or under the turn wears the `to` ramp, the rest `from`
  //   out   = pass 4's grade (the game's harmony grade): the tone moves toward the sky's ambient colour by
  //           aa x (1 - u) x (1 - 0.35 amb), then toward the sun's colour by ka x u (x 0.3 in the low bands: the two
  //           lowest on foliage, the three lowest on wood; pass 4's unlit share, so one band is one colour), then toward
  //           the wash by wa. A tip is the key tone then pulled TIP_SHARE toward the sun's colour. u is the tone's place on pass 4's five-step ramp
  //           (deep 0, shade .25, mid .5, lit .75), so a pass 6 tree under a sky takes the colours pass 4 takes.
  //   lamps = the nearest-acting lamp lifts a pixel one or two steps and pulls its colour toward the lamp's own (warm),
  //           by its leaf MASS's distance and facing, so it bands per mass;
  //           a mass more than half a metre beyond the trunk, seen from the lamp, takes none
  // sky: { sunV (view), sunW (world), sunI, skyI, kc (sun colour) ka (its share), ac (shade colour) aa (its share),
  // tgt (brightness, 0.62 = afternoon) } — the fields WeatherSky.at() returns.
  const TIP_SHARE = 0.28;   // a leaf's tip: the key tone this far toward the sun's colour (pass 4's pale tip, as a line, never a dot)
  const LAMP_SHARE = [0, 0.4, 0.6], LAMP_GAIN = [0, 1.7, 2.4], LAMP_CAP = 1.1;   // per lamp step: how far toward the lamp's colour, how bright; never brighter than LAMP_CAP (lamp-lit snow is warm cream, not glare)
  const REF_SKY = { name: 'reference afternoon', sunW: REF_KEY, sunV: KEY_V, sunI: 1, skyI: 0.6, kc: '#fff0cf', ac: '#1d3b4a', ka: 0.16, aa: 0.30, tgt: 0.62 };
  const hex = (c) => typeof c === 'string' ? h2r(c) : c;
  const GRADE_U = [0, 0.25, 0.5, 0.75];   // each band's place on pass 4's ramp (deep, shade, mid, lit; pass 4's pale key is not used)
  function grade(c, band, lit, sky) {
    const ac = hex(sky.ac || '#1d3b4a'), kc = hex(sky.kc || '#fff0cf'), u = GRADE_U[band];
    const ta = (sky.aa || 0) * (1 - u) * (1 - (sky.amb || 0) * 0.35), tk = (sky.ka || 0) * u * (lit ? 1 : 0.3), wc = sky.wa ? hex(sky.wash || '#ffffff') : null, o = [0, 0, 0];
    for (let k = 0; k < 3; k++) { let v = c[k]; v += (ac[k] - v) * ta; v += (kc[k] - v) * tk; if (wc) v += (wc[k] - v) * sky.wa; o[k] = v; }
    return o;
  }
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
    const dayness = clamp(sunI * 1.2 + skyI * 0.5, 0, 1);
    const lamps = (o.lamps || []).map(l => ({ p: [l.east * PPU, l.south * PPU, (l.up == null ? 2.4 : l.up) * PPU], range: (l.range || 6) * PPU, c: hex(l.colour || '#ffb964'), i: l.intensity == null ? 1 : l.intensity }));
    const zr = Math.max(1, fr.zmax - fr.zmin), M8 = M2PX * HEIGHT_STEP_M;
    // LEAF EDGES, as pass 4 shades its leaves, but following the sun the game gives and never leaving a dot. Read
    // from the normal sheet alone: a leaf is one normal, so a change of normal is a leaf's edge.
    //   the side away from the sun: one step down where another leaf lies beyond it (in the lit and key bands)
    //   the top and the side toward the sun, on a leaf in the key band: the TIP, the key tone pulled toward the sun's
    //   colour (pass 4's pale tip)
    // Each only where the leaf runs on at least 2 px behind that edge, so what is left of the leaf is never one pixel,
    // and only as a line: an edge pixel with no edge pixel beside it along the edge is not drawn. No dots either way.
    const nk = new Int32Array(N).fill(-1);
    for (let i = 0; i < N; i++) if (fr.part[i] >= 0 && parts[fr.part[i]].kind === 'clump') { const n = faceNormalView(fr, i), qn = (v) => Math.round((v * 0.5 + 0.5) * 255); nk[i] = (qn(n[0]) << 16) | (qn(n[1]) << 8) | qn(n[2]); }
    let slx = sunV[0], sly = sunV[1]; { const ll = Math.hypot(slx, sly); if (ll < 0.18) { slx = -0.6; sly = -0.8; } else { slx /= ll; sly /= ll; } }
    const rax = slx > 0.38 ? -1 : slx < -0.38 ? 1 : 0, ray = sly > 0.38 ? -1 : sly < -0.38 ? 1 : 0;   // screen side away from the sun
    const kc = hex(sky.kc || '#fff0cf');
    const nkAt = (x, y) => x < 0 || y < 0 || x >= W || y >= Hh ? -1 : nk[y * W + x];
    const BAND = new Int8Array(N).fill(-1), SNOWED = new Uint8Array(N), NV = new Array(N);
    for (let i = 0; i < N; i++) {
      if (fr.part[i] < 0) continue;
      const fol = parts[fr.part[i]].kind === 'clump', nv = NV[i] = faceNormalView(fr, i), snowed = SNOWED[i] = snowByte > 0 && fr.snow[i] <= snowByte ? 1 : 0;
      const band = bandOf((exposure(nv, fr.occ[i], sunV, sunI, skyI, fol)) / (0.4 + 0.6 * dayness) * (snowed ? 1.25 : 1));
      BAND[i] = stepBand(band, fr.brk[i], fol, snowed);   // under snow a seam still shows; a lighter break does not
    }
    const EDGE = new Uint8Array(N);   // 1 = the side away from the sun, 2 = a tip on the top, 3 = a tip on the sun side
    if (sunI > 0.05 && (rax || ray)) {
      for (let i = 0; i < N; i++) {
        if (nk[i] < 0 || SNOWED[i] || BAND[i] < 2) continue;
        const x = i % W, y = (i / W) | 0, me = nk[i];
        const away = (dx) => { const a = nkAt(x + dx, y); return a !== -1 && a !== me && nkAt(x - dx, y) === me && nkAt(x - 2 * dx, y) === me; };
        const top = (dy) => nkAt(x, y - dy) !== me && nkAt(x, y + dy) === me && nkAt(x, y + 2 * dy) === me;
        if (rax && away(rax)) EDGE[i] = 1;
        else if (BAND[i] === 3 && ray && STEP_OF[fr.brk[i]] >= 0 && top(ray)) EDGE[i] = 2;
        else if (BAND[i] === 3 && rax && STEP_OF[fr.brk[i]] >= 0 && nkAt(x - rax, y) !== me && nkAt(x + rax, y) === me && nkAt(x + 2 * rax, y) === me) EDGE[i] = 3;
      }
      const ln = (i, d) => { const j = i + d; return j >= 0 && j < N && EDGE[j] === EDGE[i] && nk[j] === nk[i] && BAND[j] === BAND[i]; };
      for (let i = 0; i < N; i++) if (EDGE[i] && !(EDGE[i] !== 2 ? ln(i, -W) || ln(i, W) : (i % W > 0 && ln(i, -1)) || (i % W < W - 1 && ln(i, 1)))) EDGE[i] |= 8;
      for (let i = 0; i < N; i++) if (EDGE[i] & 8) EDGE[i] = 0;
      // then no foliage pixel may end as a dot of its own tone: an edge that makes one is taken back
      const sel = (i) => { const ob = fr.order[i]; return (ob && ob <= turnByte) || !ob ? 1 : 0; }, fk = (i) => (((BAND[i] * 4 - (EDGE[i] === 1 ? 4 : 0) + (EDGE[i] >= 2 ? 1 : 0)) * 8 + fr.mat[i]) * 2 + SNOWED[i]) * 2 + sel(i);   // the tone a pixel ends in
      for (let pass = 0; pass < 4; pass++) {
        let ch = 0;
        for (let i = 0; i < N; i++) {
          if (nk[i] < 0) continue; const x = i % W, k = fk(i), nb = [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, i - W, i + W].filter(j => j >= 0 && j < N && fr.part[j] >= 0);
          if (nb.some(j => nk[j] >= 0 && fk(j) === k)) continue;
          if (EDGE[i]) { EDGE[i] = 0; ch++; } else for (const j of nb) if (EDGE[j] && nk[j] === nk[i]) { EDGE[j] = 0; ch++; }
        }
        if (!ch) break;
      }
    }
    for (let i = 0; i < N; i++) {
      if (fr.part[i] < 0) continue;
      const p = parts[fr.part[i]], q = i * 4, fol = p.kind === 'clump', nv = NV[i], snowed = SNOWED[i];
      const ob = fol ? fr.order[i] : 0, R = (ob && ob <= turnByte) || !ob ? to : from;
      const tones = snowed ? SNOW_RAMP : R[MAT_KEYS[fr.mat[i]]];
      const band = BAND[i] - (EDGE[i] === 1 ? 1 : 0), tip = EDGE[i] >= 2;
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
      const lb2 = lift ? Math.max(band, lift) : band, c = PAL_RGB[tones[lb2]], gc = grade(c, band, band >= (fol ? 2 : 3), sky);
      let r = gc[0], g = gc[1], b = gc[2];
      if (tip) { r = lerp(r, kc[0], TIP_SHARE); g = lerp(g, kc[1], TIP_SHARE); b = lerp(b, kc[2], TIP_SHARE); }
      if (lift) { const lum = Math.min(LAMP_CAP, (c[0] * 0.3 + c[1] * 0.59 + c[2] * 0.11) / 255 * LAMP_GAIN[lift]), w = LAMP_SHARE[lift]; r = lerp(r, lr * lum, w); g = lerp(g, lg * lum, w); b = lerp(b, lb * lum, w); }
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
    const tr = Math.max(2, (fr.T.trunkR || fr.T.limbs[0].r0) * 1.3), ex = Math.round(tr * 2.2 + 2), ey = Math.round(tr * 0.8 + 1.5);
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
    sizeOf, stageName, toView, dirOf, rampOf, seasonAt, model, frame, channel, light, lightColours, grade, BAND_CUT, castShadow, shearOf,
    sheetSpec, cellOf, windReach, report, bandOf, exposure, clearCache,
  };
})(typeof globalThis !== 'undefined' ? globalThis : window);

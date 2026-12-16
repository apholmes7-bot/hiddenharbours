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
  // bands, and no dark red. Two-letter tones are species' greens (pass 4's own mid and high; tones within ~14 of a
  // master tone are the master tone, kelp as every shade step and tar as the bark's; tones within ~14 of each other
  // are one), bk the brown bark, pg/pa/pb the birch and aspen bark, or the oak's russet, t0 the deep tone under all
  // the foliage (kept off navy: as navy it turned a third of every tree blue). e6 and
  // e7 are the LEAF red and orange: duller and browner than the buoy red and orange, which stay reserved for man-made
  // things so a buoy is still the brightest thing on screen beside an autumn hillside. No ramp uses red or orange.
  const PALETTE = {
    navy: '#16242E', stormG: '#3A4248', fogG: '#6E7A80', mist: '#A7B0B3', haze: '#A9C7D4', foam: '#E8EEF0',
    tar: '#241A14', wood: '#5A4632', drift: '#8A6F4E', sand: '#B49A74', canvas: '#D8C39A',
    kelp: '#243A2E', glass: '#4F8A6B', moss: '#7FA87E',
    red: '#C0392B', orange: '#E07B27', yellow: '#E8B23A', warm: '#F4D58D',
    // THE TREE SET (trees only), 25 tones. Greens are pass 4's own, mid and high per species, over one deep tone
    // (t0) and the master kelp as every species' shade step; tones within ~14 of another are merged (see the README).
    t0: '#13241D',
    sp2: '#284C3A', sp3: '#506E4F',                   // red spruce, balsam fir (and black spruce's mid)
    bs3: '#4B634C',                                   // black spruce high
    mp2: '#305725', mp3: '#587939',                   // red maple, red oak
    tm2: '#43602A', tm3: '#789040',                   // tamarack, trembling aspen
    wp2: '#375F40', wp3: '#608356',                   // white pine
    cb2: '#3A5A29', cb3: '#647E3D',                   // white cedar, white birch
    bk2: '#382D24', bk3: '#6F5942',                   // bark mid and lit browns (pass 4's; deep t0, shade the master tar)
    pg1: '#57524A', pa2: '#6C7168',                   // pale bark: warm shade grey, mid grey (birch and aspen)
    pb3: '#C0BCAE', pa3: '#A9AB99',                   // birch and aspen bark, lit
    or1: '#6D4321', or2: '#9B6434',                   // oak russet, mid and high
    e5: '#7E2A20', e6: '#A8432A', e7: '#C8752E', e8: '#C1A040', e9: '#917A2C',   // leaf dark red, red, orange, yellow, gold
    // the apple's own (APPLE_TONES): each sits between two tones above, so nothing new is out of the set's range
      bl1: '#B98E98', bl2: '#E0C9D0',   // apple blossom: a cool rose for the thin shade step, a light cool pink; the white is the master foam
  };
  const PALETTE_EXTENSION = ['t0', 'sp2', 'sp3', 'bs3', 'mp2', 'mp3', 'tm2', 'tm3', 'wp2', 'wp3', 'cb2', 'cb3', 'bk2', 'bk3', 'pg1', 'pa2', 'pb3', 'pa3',
    'or1', 'or2', 'e5', 'e6', 'e7', 'e8', 'e9', 'bl1', 'bl2'];   // the TREE SET: for trees only, not the master ramp
  const PAL_RGB = {}; for (const k in PALETTE) PAL_RGB[k] = h2r(PALETTE[k]);
  const R4 = (a, b, c, d) => [a, b, c, d];

  // ---- MATERIALS: the ramp table's columns ------------------------------------------------------
  // FRUIT (the apple, the one species that bears): a seventh column, after the six every species has, so the other
  // trees' ramp tables keep their six columns and an old reader's columns are where they were. A species that bears
  // lists it in its own material keys (matKeysOf); its fruit wears its leaves' ramp in every state but the ripe one.
  const MAT = { NONE: 0, FOL_A: 1, FOL_B: 2, BARK: 3, TWIG: 4, SNOW: 5, FRUIT: 6 };
  const MAT_KEYS = ['none', 'folA', 'folB', 'bark', 'twig', 'snow'], MAT_ALL = MAT_KEYS.concat('fruit');
  const SNOW_RAMP = R4('fogG', 'haze', 'foam', 'foam');
  const BARK = R4('t0', 'tar', 'bk2', 'bk3');                    // pass 4's bark: deep, warm shade, mid and lit browns; twigs alike
  const BIRCH_BARK = R4('bk2', 'pg1', 'pa2', 'pb3');             // pass 4's warm white birch bark over warm greys (its twigs stay brown)
  const ASPEN_BARK = R4('bk2', 'pg1', 'pa2', 'pa3');             // pass 4's grey-green aspen bark over the same greys
  const TWIG = R4('t0', 'tar', 'bk2', 'bk2');                    // a bare crown's fine twigs: one step darker than the bark, never its lit brown
  const APPLE_BARK = R4('t0', 'tar', 'pg1', 'bk3'), APPLE_BARK_BARE = R4('t0', 'tar', 'tar', 'bk2');   // bare (and fallen) limbs: a step darker, so the spurs read against the sky              // an old apple's rough bark: grey-brown over the warm shade grey, brown-black under
  const ev = (folA, flushA) => ({ summer: { folA, folB: folA, bark: BARK, twig: TWIG }, flush: { folA: flushA, folB: folA, bark: BARK, twig: TWIG } });

  // ---- STATES: what a tree can be on a given day ------------------------------------------------
  // shape = which baked shape the state draws; wind = how much of the species' sway it keeps.
  const STATES = {
    bare:    { shape: 'bare', wind: 0.45 },
    bud:     { shape: 'thin', wind: 0.60 },     // red maple: flower clusters before the leaf
    leafout: { shape: 'thin', wind: 0.80 },
    summer:  { shape: 'full', wind: 1.00 },
    flush:   { shape: 'full', wind: 1.00 },     // conifers: pale new tips in early summer
    blossom: { shape: 'full', wind: 0.90 },     // the apple: whole leaf masses in pink and white among the green
    fruit:   { shape: 'full', wind: 1.00 },     // the apple: ripe red apples in the summer crown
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
        summer: { folA: R4('t0', 'kelp', 'sp2', 'sp3'), folB: R4('t0', 'kelp', 'sp2', 'sp3'), bark: BARK, twig: TWIG },
        flush: { folA: R4('kelp', 'sp2', 'sp3', 'sp3'), folB: R4('t0', 'kelp', 'sp2', 'sp3'), bark: BARK, twig: TWIG },
      },
      year: [['summer', 0], ['flush', 24], ['summer', 40]], turnDays: 4, stagger: 3 },
    { key: 'RedMaple', name: 'Red Maple', latin: 'Acer rubrum', form: 'round', evergreen: false,
      real: 20, crown: 9.0, dbh: 0.60, wind: [0.045, 3.0],
      ramps: {
        bare: { folA: R4('t0', 'kelp', 'mp2', 'mp3'), folB: R4('t0', 'kelp', 'mp2', 'mp3'), bark: BARK, twig: TWIG },
        bud: { folA: R4('e5', 'e6', 'e6', 'e7'), folB: R4('e5', 'e5', 'e6', 'e6'), bark: BARK, twig: TWIG },
        leafout: { folA: R4('kelp', 'mp2', 'mp3', 'tm3'), folB: R4('kelp', 'mp2', 'mp3', 'mp3'), bark: BARK, twig: TWIG },
        summer: { folA: R4('t0', 'kelp', 'mp2', 'mp3'), folB: R4('t0', 'kelp', 'mp2', 'mp3'), bark: BARK, twig: TWIG },
        peak: { folA: R4('e5', 'e6', 'e6', 'e7'), folB: R4('e5', 'e5', 'e6', 'e7'), bark: BARK, twig: TWIG },
        fall: { folA: R4('tar', 'e5', 'wood', 'drift'), folB: R4('e5', 'e5', 'e6', 'e7'), bark: BARK, twig: TWIG },
      },
      peaks: [   // other red maples: orange-red, and orange with yellow
        { peak: { folA: R4('e5', 'e6', 'e7', 'e7'), folB: R4('e5', 'e6', 'e6', 'e7') }, fall: { folA: R4('tar', 'e5', 'wood', 'e7'), folB: R4('e5', 'e6', 'e7', 'e7') } },
        { peak: { folA: R4('wood', 'e7', 'e7', 'e8'), folB: R4('e5', 'e6', 'e7', 'e8') }, fall: { folA: R4('tar', 'wood', 'e7', 'e8'), folB: R4('wood', 'e6', 'e7', 'e7') } }],
      year: [['bare', 0], ['bud', 6], ['leafout', 14], ['summer', 21], ['peak', 64], ['fall', 72], ['bare', 78]], turnDays: 8, stagger: 5 },
    { key: 'Tamarack', name: 'Tamarack', latin: 'Larix laricina', form: 'larch', evergreen: false,
      real: 17, crown: 5.2, dbh: 0.40, wind: [0.056, 3.0],
      ramps: {
        bare: { folA: R4('t0', 'kelp', 'tm2', 'tm3'), folB: R4('t0', 'kelp', 'tm2', 'tm3'), bark: BARK, twig: TWIG },
        leafout: { folA: R4('kelp', 'tm2', 'tm3', 'tm3'), folB: R4('kelp', 'tm2', 'tm2', 'tm3'), bark: BARK, twig: TWIG },
        summer: { folA: R4('t0', 'kelp', 'tm2', 'tm3'), folB: R4('t0', 'kelp', 'tm2', 'tm3'), bark: BARK, twig: TWIG },
        peak: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('wood', 'e9', 'e9', 'e8'), bark: BARK, twig: TWIG },
        fall: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('tar', 'wood', 'e9', 'e9'), bark: BARK, twig: TWIG },
      },
      year: [['bare', 0], ['leafout', 14], ['summer', 23], ['peak', 72], ['fall', 79], ['bare', 84]], turnDays: 6, stagger: 4 },
    { key: 'BlackSpruce', name: 'Black Spruce', latin: 'Picea mariana', form: 'spire', evergreen: true,
      real: 11, crown: 2.8, dbh: 0.28, wind: [0.050, 2.0],
      ramps: ev(R4('t0', 'kelp', 'sp2', 'bs3'), R4('kelp', 'sp2', 'bs3', 'bs3')),
      year: [['summer', 0], ['flush', 26], ['summer', 42]], turnDays: 4, stagger: 3 },
    { key: 'BalsamFir', name: 'Balsam Fir', latin: 'Abies balsamea', form: 'spire', evergreen: true,
      real: 16, crown: 4.6, dbh: 0.40, wind: [0.034, 2.0],
      ramps: ev(R4('t0', 'kelp', 'sp2', 'sp3'), R4('kelp', 'sp2', 'sp3', 'sp3')),
      year: [['summer', 0], ['flush', 22], ['summer', 38]], turnDays: 4, stagger: 3 },
    { key: 'WhitePine', name: 'E. White Pine', latin: 'Pinus strobus', form: 'pine', evergreen: true,
      real: 27, crown: 11, dbh: 0.90, wind: [0.050, 3.6],
      ramps: ev(R4('t0', 'kelp', 'wp2', 'wp3'), R4('kelp', 'wp2', 'wp3', 'wp3')),   // flush: the pale candles of new growth
      year: [['summer', 0], ['flush', 20], ['summer', 36]], turnDays: 4, stagger: 3 },
    { key: 'WhiteCedar', name: 'E. White Cedar', latin: 'Thuja occidentalis', form: 'cedar', evergreen: true,
      real: 13, crown: 4.2, dbh: 0.45, wind: [0.030, 1.4],
      ramps: { summer: { folA: R4('t0', 'kelp', 'cb2', 'cb3'), folB: R4('t0', 'kelp', 'cb2', 'cb3'), bark: BARK, twig: TWIG } },   // no flush that reads at 1x
      year: [['summer', 0]], turnDays: 4, stagger: 3 },
    { key: 'WhiteBirch', name: 'White Birch', latin: 'Betula papyrifera', form: 'oval', evergreen: false,
      real: 17, crown: 7.0, dbh: 0.40, wind: [0.070, 3.6],
      ramps: {
        bare: { folA: R4('t0', 'kelp', 'cb2', 'cb3'), folB: R4('t0', 'kelp', 'cb2', 'cb3'), bark: BIRCH_BARK, twig: TWIG },
        leafout: { folA: R4('kelp', 'cb2', 'cb3', 'tm3'), folB: R4('kelp', 'cb2', 'cb3', 'cb3'), bark: BIRCH_BARK, twig: TWIG },
        summer: { folA: R4('t0', 'kelp', 'cb2', 'cb3'), folB: R4('t0', 'kelp', 'cb2', 'cb3'), bark: BIRCH_BARK, twig: TWIG },
        peak: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('wood', 'e9', 'e9', 'e8'), bark: BIRCH_BARK, twig: TWIG },
        fall: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('tar', 'wood', 'e9', 'e9'), bark: BIRCH_BARK, twig: TWIG },
      },
      paleBark: true,
      peaks: [   // other birches: deeper gold, and a late one still half green
        { peak: { folA: R4('wood', 'e9', 'e9', 'e8'), folB: R4('tar', 'wood', 'e9', 'e9') }, fall: { folA: R4('wood', 'e9', 'e9', 'e8'), folB: R4('tar', 'wood', 'e9', 'e9') } },
        { peak: { folA: R4('kelp', 'cb2', 'e9', 'e8'), folB: R4('t0', 'kelp', 'cb2', 'cb3') }, fall: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('kelp', 'cb2', 'e9', 'e8') } }],
      year: [['bare', 0], ['leafout', 12], ['summer', 20], ['peak', 64], ['fall', 72], ['bare', 80]], turnDays: 6, stagger: 4 },
    { key: 'RedOak', name: 'Red Oak', latin: 'Quercus rubra', form: 'round', evergreen: false,
      real: 22, crown: 15, dbh: 0.85, wind: [0.032, 2.4],
      ramps: {
        bare: { folA: R4('bk2', 'wood', 'or1', 'or2'), folB: R4('bk2', 'wood', 'wood', 'or1'), bark: BARK, twig: TWIG },   // the held winter leaves: the hillside's one warm note
        leafout: { folA: R4('kelp', 'mp2', 'mp3', 'tm3'), folB: R4('kelp', 'mp2', 'mp3', 'mp3'), bark: BARK, twig: TWIG },
        summer: { folA: R4('t0', 'kelp', 'mp2', 'mp3'), folB: R4('t0', 'kelp', 'mp2', 'mp3'), bark: BARK, twig: TWIG },
        peak: { folA: R4('tar', 'bk2', 'or1', 'or2'), folB: R4('tar', 'bk2', 'or1', 'or1'), bark: BARK, twig: TWIG },
        fall: { folA: R4('tar', 'bk2', 'wood', 'or1'), folB: R4('tar', 'bk2', 'or1', 'or2'), bark: BARK, twig: TWIG },
      },
      // late to leaf, late to turn, and slow to drop: an oak holds its brown leaves well into the winter, and a young or
      // pole oak keeps a few all winter (winterLeaves: that share of its crown, in patches, on the bare shape)
      winterLeaves: { stages: ['young', 'pole'], keep: 0.14 },
      peaks: [   // other oaks: red-brown (russet with no orange high), and dull brown. Browns only: no red, so an oak never reads as a maple
        { peak: { folA: R4('tar', 'bk2', 'or1', 'or1'), folB: R4('tar', 'bk2', 'bk2', 'or1') }, fall: { folA: R4('tar', 'bk2', 'wood', 'or1'), folB: R4('tar', 'bk2', 'or1', 'or1') } },
        { peak: { folA: R4('tar', 'bk2', 'wood', 'drift'), folB: R4('tar', 'bk2', 'wood', 'wood') }, fall: { folA: R4('tar', 'bk2', 'wood', 'wood'), folB: R4('tar', 'bk2', 'bk2', 'wood') } }],
      year: [['bare', 0], ['leafout', 18], ['summer', 26], ['peak', 70], ['fall', 80], ['bare', 96]], turnDays: 8, stagger: 5 },
    { key: 'TremblingAspen', name: 'Trembling Aspen', latin: 'Populus tremuloides', form: 'oval', evergreen: false,
      real: 18, crown: 5.0, dbh: 0.35, wind: [0.060, 2.8],
      ramps: {
        bare: { folA: R4('t0', 'kelp', 'tm2', 'tm3'), folB: R4('t0', 'kelp', 'tm2', 'tm3'), bark: ASPEN_BARK, twig: TWIG },
        leafout: { folA: R4('kelp', 'tm2', 'tm3', 'tm3'), folB: R4('kelp', 'tm2', 'tm2', 'tm3'), bark: ASPEN_BARK, twig: TWIG },
        summer: { folA: R4('t0', 'kelp', 'tm2', 'tm3'), folB: R4('t0', 'kelp', 'tm2', 'tm3'), bark: ASPEN_BARK, twig: TWIG },
        peak: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('wood', 'e9', 'e9', 'e8'), bark: ASPEN_BARK, twig: TWIG },
        fall: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('tar', 'wood', 'e9', 'e9'), bark: ASPEN_BARK, twig: TWIG },
      },
      peaks: [   // other aspens: pale yellow, and gold touched with orange
        { peak: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('wood', 'e8', 'e8', 'e8') }, fall: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('wood', 'e9', 'e8', 'e8') } },
        { peak: { folA: R4('wood', 'e9', 'e7', 'e8'), folB: R4('wood', 'e9', 'e9', 'e7') }, fall: { folA: R4('wood', 'e9', 'e7', 'e8'), folB: R4('tar', 'wood', 'e9', 'e7') } }],
      paleBark: true,
      year: [['bare', 0], ['leafout', 13], ['summer', 21], ['peak', 66], ['fall', 74], ['bare', 80]], turnDays: 5, stagger: 4 },
    // THE APPLE: an old dooryard apple, the one species pass 4 never had. Its form is drawn by pass 4's own broadleaf
    // builder from `form4` below (pass 4's species fields, in its own words), lent to TreeRig4 in memory and never written
    // into its file or its species list (lend4); then pass 6's apple rules (APPLE) and its twig form make it old: low,
    // wide, a short leaning trunk that splits low into crooked limbs, an open crown of separate masses, drooping boughs.
    { key: 'AppleTree', name: 'Apple (old dooryard)', latin: 'Malus domestica', form: 'round', evergreen: false,
      real: 5.2, crown: 6.8, dbh: 0.42, wind: [0.050, 3.0],
      ramps: {
        bare: { folA: R4('t0', 'kelp', 'cb2', 'cb3'), folB: R4('t0', 'kelp', 'cb2', 'cb3'), bark: APPLE_BARK_BARE, twig: TWIG, fruit: R4('t0', 'kelp', 'cb2', 'cb3') },
        leafout: { folA: R4('kelp', 'cb2', 'cb3', 'tm3'), folB: R4('kelp', 'cb2', 'cb3', 'cb3'), bark: APPLE_BARK, twig: TWIG, fruit: R4('kelp', 'cb2', 'cb3', 'tm3') },
        blossom: { folA: R4('kelp', 'bl1', 'bl2', 'foam'), folB: R4('kelp', 'cb2', 'bl2', 'foam'), bark: APPLE_BARK, twig: TWIG, fruit: R4('kelp', 'bl1', 'bl2', 'foam') },
        summer: { folA: R4('t0', 'kelp', 'cb2', 'cb3'), folB: R4('t0', 'kelp', 'cb2', 'cb3'), bark: APPLE_BARK, twig: TWIG, fruit: R4('t0', 'kelp', 'cb2', 'cb3') },
        fruit: { folA: R4('t0', 'kelp', 'cb2', 'cb3'), folB: R4('t0', 'kelp', 'cb2', 'cb3'), bark: APPLE_BARK, twig: TWIG, fruit: R4('e5', 'e6', 'e6', 'e6') },
        peak: { folA: R4('tm2', 'tm3', 'e9', 'e8'), folB: R4('kelp', 'tm2', 'tm3', 'e9'), bark: APPLE_BARK, twig: TWIG, fruit: R4('tm2', 'tm3', 'e9', 'e8') },
        fall: { folA: R4('tm2', 'e9', 'e8', 'e8'), folB: R4('kelp', 'tm2', 'e9', 'e8'), bark: APPLE_BARK_BARE, twig: TWIG, fruit: R4('tm2', 'e9', 'e8', 'e8') },
      },
      fruit: true, fallThin: 0.30,
      year: [['bare', 0], ['leafout', 12], ['blossom', 18], ['summer', 26], ['fruit', 50], ['peak', 66], ['fall', 74], ['bare', 82]], turnDays: 6, stagger: 4,
      form4: { form: 'round', grain: 'broad', barkGrain: 'furrow', fol: '#4c7036', bark: '#5c5246', fall: '#b09a3a', wind: [0.050, 3.0, 0.40, 0.7], sigma: 0.058, trans: 0.8,
        shimmer: [0.40, 0.04], under: '#9aa77c', fork: 0.30, nP: 5, curve: 'oak', kink: 0.30, limbR: [0.85, 0.55, 0.25], cycF: 0.64, chF: 0.30, underOpen: 0.90,
        flor: 0.24, hang: 3, secs: 0, secAt: 0.5, droop: 0.40, fill: 0.8 } },
  ];
  const byKey = {}; SPECIES.forEach(s => { byKey[s.key] = s; s.worldH = s.real * M2PX; s.states = Object.keys(s.ramps); s.shapes = s.evergreen ? ['full'] : SHAPES.slice(); });
  const need = (key) => { const sp = byKey[key]; if (!sp) throw new Error('TreeRig6: unknown species key "' + key + '" (pass 6 draws ' + SPECIES.map(s => s.key).join(', ') + ')'); return sp; };
  const matKeysOf = (key) => need(key).fruit ? MAT_ALL : MAT_KEYS;   // the ramp table's columns for this species
  // LEND4: a species pass 4 never had (the apple) is lent to TreeRig4 in memory, by key only, the first time pass 6
  // needs its form: pass 4's own builder, leaves and traced shadow then draw it from its `form4` fields as they draw
  // any of pass 4's trees. Nothing is written to pass 4's file, its SPECIES list (what the game bakes) is not touched,
  // and the ten trees pass 4 has are never lent (their own entries are used, as before).
  function lend4(sp) {
    const P4 = root.TreeRig4; if (!sp.form4 || !P4 || !P4.byKey || P4.byKey[sp.key]) return;
    const s4 = Object.assign({ key: sp.key, name: sp.name, latin: sp.latin, real: sp.real, crown: sp.crown, dbh: sp.dbh }, sp.form4);
    s4.worldH = s4.real * P4.M2PX; s4.h = s4.worldH; s4.w = s4.crown * P4.M2PX; s4.birch = !!s4.pale; s4.lent = 'TreeRig6';
    P4.byKey[sp.key] = s4;
  }
  const sizeOf = (o) => { o = o || {}; if (o.size != null) return +o.size; const st = o.stage || 'mature'; if (!(st in STAGES)) throw new Error('TreeRig6: unknown stage "' + st + '"'); return STAGES[st]; };
  const stageName = (size) => STAGE_KEYS.find(k => Math.abs(STAGES[k] - size) < 1e-6) || null;

  // PEAK COLOUR PER TREE: a broadleaf has its own peak and fall ramps (variant 0) and up to two more (sp.peaks); a tree
  // picks one by its own number u (the same 0-1 number that staggers its year), so a hillside turns in several reds,
  // oranges, golds or browns. peakOf(key, u) is the pick; the ramp table carries every variant as its own row.
  const peakOf = (key, u) => { const n = 1 + ((need(key).peaks || []).length); return u == null ? 0 : Math.min(n - 1, Math.floor((((u * 4.618) % 1) + 1) % 1 * n)); };
  function rampOf(key, state, u) {
    const sp = need(key), r0 = sp.ramps[state]; if (!r0) throw new Error('TreeRig6: ' + key + ' has no state "' + state + '"');
    const v = u && typeof u === 'object' ? u.variant : peakOf(key, u), alt = v > 0 && sp.peaks && sp.peaks[v - 1] && sp.peaks[v - 1][state], r = alt ? Object.assign({}, r0, alt) : r0;
    const o = { none: null, folA: r.folA, folB: r.folB, bark: r.bark, twig: r.twig, snow: SNOW_RAMP };
    if (sp.fruit) o.fruit = r.fruit; return o;
  }
  // the ramp table's rows: one per state, then one per extra peak variant of each state it changes ([row name, state, variant])
  function rampRows(key) {
    const sp = need(key), rows = sp.states.map(st => [st, st, 0]);
    (sp.peaks || []).forEach((p, i) => Object.keys(p).forEach(st => rows.push([st + '/' + (i + 2), st, i + 1])));
    return rows;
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
  const OPEN_CROWN = { };   // species whose crown keeps no heart mass (see buildFrom4)
  const INWARD_H = 0.08, INWARD_EL = 50 * Math.PI / 180, REROOT_EL = 45 * Math.PI / 180;   // a side limb running back in by 8 % of the height, under 50 deg, re-roots to rise at 45 deg or steeper
  // RISE (the oak): pass 4's oak side limbs leave the fork at 30 to 40 degrees and steepen toward their mass, so bare
  // they sweep out low and turn up, a U. Each chain of segments from the stem to its mass is laid again on one curve
  // from its root, steep at the stem (`rise` or more) and spreading toward the mass; where the mass is too far out for
  // that, the root moves down the trunk (not below RISE_LOW of the height). A branch off a chain keeps its place along it.
  const RISE_LOW = 0.18, RISE_C = [0.4, 0.6];   // the curve's control point: this share of the way out, this share of the way up
  function riseLimbs(LS, rise, H) {
    const eq = (p, q) => Math.abs(p[0] - q[0]) + Math.abs(p[1] - q[1]) + Math.abs(p[2] - q[2]) < 1e-6, ln = (o) => Math.hypot(o.b[0] - o.a[0], o.b[1] - o.a[1], o.b[2] - o.a[2]);
    const stems = LS.filter(o => o.stem), side = LS.filter(o => !o.stem), chains = [];
    for (const o of side) { if (side.some(q => q !== o && eq(q.b, o.a)) || !stems.some(st => eq(st.b, o.a))) continue;
      const ch = [o]; for (let cur = o; ;) { const nx = side.find(q => !ch.includes(q) && eq(q.a, cur.b)); if (!nx) break; ch.push(nx); cur = nx; } chains.push(ch); }
    const segs = chains.flat(), att = [];
    for (const o of LS) { if (o.stem || segs.includes(o)) continue; let best = null, bd = 3;
      for (const sg of segs) { const d = sub(sg.b, sg.a), l2 = d[0] * d[0] + d[1] * d[1] + d[2] * d[2] || 1, q = sub(o.a, sg.a), t = clamp((q[0] * d[0] + q[1] * d[1] + q[2] * d[2]) / l2, 0, 1), e = sub(q, mul(d, t)), dd = Math.hypot(e[0], e[1], e[2]);
        if (dd < bd) { bd = dd; best = { sg, t }; } }
      if (best) att.push({ o, sg: best.sg, t: best.t }); }
    const stemAt = (z) => { for (const st of stems) { const lo = Math.min(st.a[2], st.b[2]), hi = Math.max(st.a[2], st.b[2]); if (z >= lo && z <= hi && hi > lo) return add(st.a, mul(sub(st.b, st.a), (z - st.a[2]) / (st.b[2] - st.a[2]))); } return null; };
    for (const ch of chains) {
      const E = ch[ch.length - 1].b; let root = ch[0].a; const dh = Math.hypot(E[0] - root[0], E[1] - root[1]);
      if (Math.atan2(E[2] - root[2], dh) < rise) { const p = stemAt(Math.max(RISE_LOW * H, E[2] - dh * Math.tan(rise))); if (p && p[2] < root[2]) root = p; }
      const C = [root[0] + (E[0] - root[0]) * RISE_C[0], root[1] + (E[1] - root[1]) * RISE_C[0], root[2] + (E[2] - root[2]) * RISE_C[1]];
      const L = ch.map(ln), tot = L.reduce((x, y) => x + y, 0) || 1; let acc = 0, prev = root;
      ch.forEach((sg, k) => { acc += L[k]; sg.a = prev; sg.b = k === ch.length - 1 ? E : bez(root, C, E, acc / tot); prev = sg.b; });
    }
    for (const A of att) A.o.a = add(A.sg.a, mul(sub(A.sg.b, A.sg.a), A.t));
  }
  // JOINED: every limb starts on wood that leads back to the stem's foot, so no branch floats when the tree is bare or
  // sways. Pass 4 hangs a few limbs a little off their parent (the oak's upper scaffolds, a leader stub at a conifer's
  // top), and the oak's rising limbs can carry a parent away from a branch on it. Nearest first, each limb that starts
  // more than JOIN_GAP px from the joined wood moves its start onto that wood's axis (its control point half as far),
  // its end staying put; a chain's next segment starts where the last ended, so it follows.
  const JOIN_GAP = 1.5, JOIN_SAMPLES = 24;
  function nearestOn(p, Ls) {   // the nearest axis point of any of Ls to p, measured to the limb's surface
    let best = { d: 1e9, P: null, r: 0 };
    for (const M of Ls) for (let s = 0; s <= JOIN_SAMPLES; s++) { const t = s / JOIN_SAMPLES, P = bez(M.a, M.c, M.b, t), r = lerp(M.r0, M.r1, t), d = Math.hypot(P[0] - p[0], P[1] - p[1], P[2] - p[2]) - r;
      if (d < best.d) best = { d, P, r, M }; }
    return best;
  }
  function joinLimbs(T) {
    const Ls = T.limbs, done = Ls.filter(L => L.level === 0 && L.a[2] <= 0.5), left = Ls.filter(L => done.indexOf(L) < 0);
    while (left.length) {
      let bi = -1, bn = null;
      for (let i = 0; i < left.length; i++) { const n = nearestOn(left[i].a, done); if (!bn || n.d < bn.d) { bn = n; bi = i; } if (n.d <= JOIN_GAP) break; }
      const L = left.splice(bi, 1)[0];
      if (bn.d > JOIN_GAP) { const dv = sub(bn.P, L.a); L.a = bn.P; L.c = add(L.c, mul(dv, 0.5)); if (L.r0 > bn.r) L.r0 = Math.max(L.r1, bn.r); }
      done.push(L);
    }
  }
  function buildFrom4(sp, size, variant) {
    const P4 = globalThis.TreeRig4; if (!P4 || !P4.model) throw new Error('TreeRig6: load treeIsoRig4.js first; pass 6 takes its tree forms from it');
    lend4(sp);
    const g =P4.model(sp.key, { size, season: 'summer', variant }).g, T = newTree(sp, size, variant);
    const W3 = (x, y, z) => [x - g.cx, z, g.baseY - y];
    T.H = g.H; T.trunkR = g.trunkR;
    if (g.env.ell) { const e = g.env.ell; T.env = { c: W3(e.x, e.y, 0), r: [e.rx, e.rz, e.ry] }; }
    else { const e = g.env.cone; T.env = { c: W3(e.x, (e.yb + e.yt) / 2, 0), r: [e.r, e.r, Math.max(4, (e.yb - e.yt) / 2)], cone: true }; }
    T.cw = Math.max(14, T.env.r[0] * 2);
    const stemR = g.trunkR * 1.6 + 2;
    const LS = g.limbs.map(L => { const a = W3(L[0], L[1], L[2]), b = W3(L[3], L[4], L[5]), low = Math.max(a[2], b[2]) < T.H * 0.06 || (L[8] === 2 && Math.min(a[2], b[2]) <= 1);
      const onStem = L[8] === 2 && Math.hypot(a[0], a[1]) < stemR && Math.hypot(b[0], b[1]) < stemR, stem = low || onStem;
      const ra = Math.hypot(a[0], a[1]), rb = Math.hypot(b[0], b[1]), dh = Math.hypot(b[0] - a[0], b[1] - a[1]), el = Math.atan2(b[2] - a[2], dh);
      return { L, a, b, r0: L[6], stem, inward: !stem && ra - rb > 0.5 * dh && ra - rb > INWARD_H * T.H && el < INWARD_EL }; });
    if (TWIG_FORM[sp.key] && TWIG_FORM[sp.key].rise) riseLimbs(LS, TWIG_FORM[sp.key].rise * D2R, T.H);
    // a side limb that runs back in across the crown to a mass by the stem reads, bare, as a loop: it rises from the
    // nearest wood below that mass instead (pass 4's oak has two to four of them; no other species has one)
    for (const o of LS) { if (!o.inward) continue; const len = Math.hypot(o.b[0] - o.a[0], o.b[1] - o.a[1], o.b[2] - o.a[2]); let best = null, bd = 1e9;
      for (const h of LS) { if (h === o || h.inward) continue;
        for (const t of [0, 0.25, 0.5, 0.75, 1]) { const p = add(mul(h.a, 1 - t), mul(h.b, t)), d = sub(o.b, p), dh = Math.hypot(d[0], d[1]), dd = Math.hypot(dh, d[2]);
          if (d[2] < 0.25 * len || Math.atan2(d[2], dh) < REROOT_EL || dd >= bd) continue; best = { p, r: h.r0 * (1 - t) + h.L[7] * t }; bd = dd; } }
      if (best) { o.a = best.p; o.r0 = Math.min(o.r0, best.r * 0.8); } }
    for (const o of LS) { const L = o.L;
      limb(T, o.a, bowOf(sp, o.a, o.b, o.stem, T.limbs.length), o.b, o.r0, o.r0 === L[6] ? L[7] : Math.min(L[7], o.r0), L[8] === 2 ? MAT.BARK : MAT.TWIG, o.stem ? 0 : 1 + L[9], o.stem ? 0 : 1);
    }
    joinLimbs(T);
    // an OPEN CROWN (the old apple): pass 4's broadleaf fills its crown's heart with one deep mass (its last), so the
    // crown is one silhouette; the apple leaves it out, so its leaf masses stand apart with sky and limbs between them
    const heartM = OPEN_CROWN[sp.key] && !sp.evergreen ? g.clumps.reduce((a, c) => Math.max(a, c.m), -1) : null;
    const by = new Map(); for (const c of g.clumps) { if (c.m === heartM) continue; if (!by.has(c.m)) by.set(c.m, []); by.get(c.m).push(c); }
    for (const [m, list] of by) {
      const main = list.reduce((A, B) => A.rx * A.ry * A.rz >= B.rx * B.ry * B.rz ? A : B), c = W3(main.x, main.y, main.z);
      const lobes = list.filter(q => q !== main).map(q => ({ o: sub(W3(q.x, q.y, q.z), c), r: [q.rx, q.rz, q.ry] }));
      const e = [(c[0] - T.env.c[0]) / T.env.r[0], (c[1] - T.env.c[1]) / T.env.r[1], (c[2] - T.env.c[2]) / T.env.r[2]];
      const rank = clamp(c[2] / T.H, 0, 1) * 0.6 + clamp(Math.hypot(e[0], e[1]), 0, 1.2) * 0.3 + 0.1 * ((m * 0.618) % 1);
      clump(T, c, [main.rx, main.rz, main.ry], 0, m % 3 === 1 ? MAT.FOL_B : MAT.FOL_A, 1 + m, { lobes, env: e, rank }).m = m;
      // deciduous: the mass's own twig crown, so the bare and thin shapes keep the crown's outline in fine wood
      (T.masses || (T.masses = [])).push({ c, R0: [main.rx, main.rz, main.ry], lobes, m });
    }
    if (!sp.evergreen) bareCrown(T, sp);
    rankClumps(T);
    if (OLD_FORM[sp.key] && sp.form4) oldForm(T, OLD_FORM[sp.key], variant % 2 ? 1 : -1, T.H * sp.form4.fork);
    return T;
  }
  // OLD FORM (the old apple), laid over pass 4's upright tree once it is whole (limbs, masses, twig crowns):
  //   LEAN   the short trunk leans: every point moves east by `lean` px for each px it stands above the ground, up to
  //          the fork's height z1, and by lean x z1 above it, so the crown rides over on the trunk whole. Odd variants
  //          lean east, even west.
  //   DROOP  the outer boughs hang: above the fork, a point `out` of the way from the trunk to the crown's edge or
  //          further drops by droop x H x ((out - from) / (1 - from))^2, blended in over the half fork height above
  //          the fork, never below `floor` x H; the limbs bend down with their masses.
  // A leaf mass carries its move as whole screen px (C.lean east, C.drop down) for its leaves, which come from pass 4's
  // upright tree; its centre moves by exactly that. Each limb keeps its upright points (a0 c0 b0) so the wood can
  // still find itself in pass 4's traced crown.
  const OLD_FORM = { AppleTree: { lean: 0.28, droop: 0.20, from: 0.35, floor: 0.30 } };
  function oldForm(T, F, side, z1) {
    const k = F.lean * side; z1 = Math.round(Math.abs(k) * z1) / Math.abs(k);   // the crown moves a whole number of px
    const R = T.cw / 2, H = T.H, done = new Set();
    const dzOf = (p) => { const f = clamp((p[2] - z1) / (z1 * 0.5), 0, 1); if (!f) return 0; const s = clamp((Math.hypot(p[0], p[1]) / R - F.from) / (1 - F.from), 0, 1.3);
      return -Math.min(F.droop * H * s * s * f, Math.max(0, p[2] - F.floor * H)); };
    const mv = (p) => { if (!p || done.has(p)) return; done.add(p); const dz = dzOf(p); p[0] += Math.round(k * clamp(p[2], 0, z1) * 4) / 4; p[2] += dz; };
    for (const L of T.limbs) { L.a0 = L.a.slice(); L.c0 = L.c.slice(); L.b0 = L.b.slice(); }
    for (const C of T.clumps) { const p = C.c, dx = Math.round(k * clamp(p[2], 0, z1)), dy = Math.round(-dzOf(p) * CE); if (!done.has(p)) { done.add(p); p[0] += dx; p[2] -= dy / CE; } C.lean = dx; C.drop = dy; }
    for (const L of T.limbs) { mv(L.a); mv(L.c); mv(L.b); }
    for (const M of T.masses || []) mv(M.c);
    if (T.env) T.env.c = [T.env.c[0] + k * z1, T.env.c[1], T.env.c[2]];
    T.old = { lean: k, z1 };
  }  // BARE CROWNS. Pass 4's limbs run straight from the trunk to each leaf mass; in leaf they are hidden, bare they read
  // as sticks. So a deciduous limb takes a gentle bow (its ends stay where pass 4 put them), and each leaf mass grows
  // its own TWIG CROWN from its centre, where pass 4's limb ends: a few primaries outward, each forking again and
  // again into shorter, curving twigs, clipped to the mass's own volume. The bare silhouette is the summer crown's,
  // made of fine wood, and each species forks its own way (TWIG_FORM): the oak wide and crooked, the maple curving up
  // into a vase, the birch fine and drooping, the aspen short and upright, the tamarack drooping with upturned tips.
  // Twigs show only in the thin, fall and bare shapes (under full leaf they are inside the masses).
  const TWIG_FORM = {
    //            primaries, forks, angle deg, length x mass size, ratio, depth, up-turn (<0 droop), arc, crook, limb bow, limb crook, reach past the masses
    //            and, for the oak: kinks (each twig drawn as that many crooked pieces), lead (the first fork runs on, the rest
    //            branch off), spread (fork angles from 1 - spread/2 to 1 + spread/2 of `ang`), shoot (px between side shoots on
    //            a limb), rise (side limbs leave the stem at this many degrees or steeper; see RISE)
    RedMaple:       { n: 4, forks: 2, ang: 30, len: 0.62, ratio: 0.74, depth: 4, up: 0.45, arc: 0.10, crook: 0.15, bow: 0.10, lcrook: 0.03, reach: 1.5 },
    RedOak:         { n: 3, forks: 2, ang: 40, len: 0.64, ratio: 0.78, depth: 3, up: 0.35, arc: 0.04, crook: 0.16, bow: 0.03, lcrook: 0.12, kinks: 3, lead: true, spread: 0.9, shoot: 20, rise: 45 },
    WhiteBirch:     { n: 3, forks: 2, ang: 28, len: 0.48, ratio: 0.76, depth: 4, up: -0.55, arc: -0.14, crook: 0.12, bow: -0.06, lcrook: 0.03 },
    TremblingAspen: { n: 4, forks: 2, ang: 24, len: 0.48, ratio: 0.72, depth: 4, up: 0.70, arc: 0.06, crook: 0.10, bow: 0.06, lcrook: 0.02 },
    Tamarack:       { n: 3, forks: 2, ang: 40, len: 0.65, ratio: 0.70, depth: 4, up: -0.30, arc: 0.20, crook: 0.10, bow: -0.08, lcrook: 0.02 },
    AppleTree:      { n: 6, forks: 2, ang: 38, len: 0.50, ratio: 0.68, depth: 4, up: 0.55, arc: 0.10, crook: 0.26, bow: 0.06, lcrook: 0.16, kinks: 3, lead: true, spread: 1.0, shoot: 4, reach: 1.15 },
  };
  function bowOf(sp, a, b, stem, idx) {
    const f = TWIG_FORM[sp.key], mid = mul(add(a, b), 0.5); if (!f || stem) return mid;
    const d = sub(b, a), len = Math.hypot(d[0], d[1], d[2]) || 1, side = norm3([-d[1], d[0], 0]), u = lh(idx, 17, sp.key.length) - 0.5;
    return add(mid, add([0, 0, f.bow * len], mul(side, f.lcrook * len * u * 2)));
  }
  const CROWN_REACH = 1.2, SHOOT_EVERY = 9;   // twigs reach this far past the leaf masses; a side shoot every this many px of limb
  const FEED_UP = 0.5, FEED_R = [0.9, 0.02], FEED_ARC = 0.08;   // a feeder: px of score per px its start sits above the centre; radius 0.9 + 0.02 a px of length (under 0.8 of its parent's); its rise mid-way, a share of its length
  // A FEEDER IS A TWIG, NOT A SPOKE: past FEED_MIN px it runs in pieces with a bend between them (two bends past FEED_BEND2
  // px), each bend set off square to its run by FEED_KINK of its length (times 0.7 to 1.3), the second the other way; at
  // its last bend it forks, a second thinner twig running to a point FEED_FORK of the mass's smallest radius off its
  // centre, square to the bend, so it meets the mass as two crooked twigs from one.
  const FEED_MIN = 6, FEED_BEND2 = 24, FEED_KINK = 0.14, FEED_FORK = 0.35;
  function bareCrown(T, sp) {
    const f = TWIG_FORM[sp.key]; if (!f) return;
    const RE = f.reach || CROWN_REACH, ell = (q, r) => (q[0] / (r[0] * RE)) ** 2 + (q[1] / (r[1] * RE)) ** 2 + (q[2] / (r[2] * RE)) ** 2 <= 1;
    const inMass = (p, M) => { const q = sub(p, M.c); if (ell(q, M.R0)) return true; for (const l of M.lobes) if (ell(sub(q, l.o), l.r)) return true; return false; };
    const inside = (p) => T.masses.some(M => inMass(p, M));
    const near = (p) => { let best = T.masses[0], bd = 1e9; for (const M of T.masses) { const d = Math.hypot(p[0] - M.c[0], p[1] - M.c[1], p[2] - M.c[2]); if (d < bd) { bd = d; best = M; } } return best; };
    const rot = (v, ax, an) => { const k = norm3(ax), cs = Math.cos(an), sn = Math.sin(an), d = v[0] * k[0] + v[1] * k[1] + v[2] * k[2];
      const cr = [k[1] * v[2] - k[2] * v[1], k[2] * v[0] - k[0] * v[2], k[0] * v[1] - k[1] * v[0]]; return [0, 1, 2].map(i => v[i] * cs + cr[i] * sn + k[i] * d * (1 - cs)); };
    const perp = (v) => { const a = Math.abs(v[2]) < 0.9 ? [0, 0, 1] : [1, 0, 0]; return norm3([v[1] * a[2] - v[2] * a[1], v[2] * a[0] - v[0] * a[2], v[0] * a[1] - v[1] * a[0]]); };
    let id = 0; const rnd = (a, b) => lh(a * 131 + 7, b, T.variant * 7 + sp.key.length) - 0.5;
    const grow = (a, dir, len, r, depth, g) => {
      const k = id++, t = (depth + 1) / f.depth, K = f.kinks || 1;
      let d = norm3(add(dir, [0, 0, f.up * t])), b = a, rr = r, cut = false;
      for (let q = 0; q < K; q++) {   // a crooked twig is K pieces, each turned a little from the last
        d = rot(d, perp(d), rnd(k, 1 + q * 11) * f.crook * 2);
        let e = add(b, mul(d, len / K));
        if (!inside(e)) { let lo = 0, hi = 1; for (let s2 = 0; s2 < 6; s2++) { const md = (lo + hi) / 2; if (inside(add(b, mul(d, len / K * md)))) lo = md; else hi = md; } if (lo * len / K < 2) { if (q === 0) return; cut = true; break; } e = add(b, mul(d, len / K * lo)); cut = K > 1; }
        const L = Math.hypot(e[0] - b[0], e[1] - b[1], e[2] - b[2]), cp = add(mul(add(b, e), 0.5), [0, 0, f.arc * L]);
        limb(T, b, cp, e, rr, rr * (K > 1 ? 0.93 : 0.8), MAT.TWIG, g, 2).spray = true; b = e; rr *= K > 1 ? 0.93 : 0.8;
        if (cut) break;
      }
      if (depth + 1 >= f.depth || cut) return;   // a crooked twig that meets the crown's edge ends there: no forks bent back in
      const n = f.forks + (rnd(k, 2) > 0.3 ? 1 : 0), roll = rnd(k, 3) * Math.PI * 2, sp2 = f.spread == null ? 0.5 : f.spread;
      for (let j = 0; j < n; j++) { const ax = rot(perp(d), d, roll + j * Math.PI * 2 / n), an = f.ang * D2R * (f.lead && j === 0 ? 0.25 : 1 - sp2 / 2 + sp2 * (rnd(k, 4 + j) + 0.5)); grow(b, rot(d, ax, an), len * f.ratio, Math.max(0.5, r * 0.75), depth + 1, g); }
    };
    // from each leaf mass's centre, where pass 4's limb ends. Where no limb reaches the centre (pass 4 hangs many masses
    // a little off their limb, the leaves hiding the gap), a FEEDER twig runs to it from the nearest wood, wood below
    // the centre preferred, so the crown is joined to the tree when the leaves are gone.
    const wood = T.limbs.filter(L => !L.spray);
    for (const M of T.masses) {
      const size = Math.cbrt(M.R0[0] * M.R0[1] * M.R0[2]) * (1 + 0.15 * Math.min(4, M.lobes.length)), c = M.c;
      { let fb = null;
        for (const L of wood) { const n = nearestOn(c, [L]), sc = n.d + Math.max(0, n.P[2] - c[2]) * FEED_UP; if (!fb || sc < fb.sc) fb = Object.assign(n, { sc }); }
        if (fb && fb.d > JOIN_GAP) { const P = fb.P, v = sub(c, P), len = Math.hypot(v[0], v[1], v[2]), r0 = Math.max(0.9, Math.min(fb.r * 0.8, FEED_R[0] + len * FEED_R[1]));
          const K = len < FEED_MIN ? 0 : len > FEED_BEND2 ? 2 : 1, d = mul(v, 1 / len), roll = (rnd(M.m * 5 + 1, 21) + 0.5) * Math.PI * 2, ax = rot(perp(d), d, roll), pts = [P];
          for (let q = 1; q <= K; q++) pts.push(add(add(P, mul(v, q / (K + 1))), mul(ax, len * FEED_KINK * (1 + 0.6 * rnd(M.m * 5 + q, 22)) * (q % 2 ? 1 : -1))));
          pts.push(c); const rAt = (t) => r0 + (0.9 - r0) * t;
          for (let q = 0; q <= K; q++) { const a = pts[q], b = pts[q + 1], pl = Math.hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]);
            limb(T, a, add(mul(add(a, b), 0.5), [0, 0, (f.arc + FEED_ARC) * pl]), b, rAt(q / (K + 1)), rAt((q + 1) / (K + 1)), MAT.TWIG, 1 + M.m, 2).spray = true; }
          if (K) { const a = pts[K], e = add(c, mul(rot(ax, d, Math.PI / 2 * (rnd(M.m * 5 + 3, 23) > 0 ? 1 : -1)), Math.min(M.R0[0], M.R0[1], M.R0[2]) * FEED_FORK)), pl = Math.hypot(e[0] - a[0], e[1] - a[1], e[2] - a[2]), rf = rAt(K / (K + 1)) * 0.8;   // the fork
            limb(T, a, add(mul(add(a, e), 0.5), [0, 0, (f.arc + FEED_ARC) * pl]), e, Math.max(0.6, rf), Math.max(0.5, rf * 0.7), MAT.TWIG, 1 + M.m, 2).spray = true; } } }
      const out = norm3([c[0], c[1], Math.max(0.2, 0.6 + f.up * 0.3) * Math.hypot(c[0], c[1]) + 1]);
      for (let j = 0; j < f.n; j++) { const ax = rot(perp(out), out, j * Math.PI * 2 / f.n + rnd(M.m * 3 + j, 9)), dir = rot(out, ax, (0.5 + 0.3 * (rnd(M.m * 3 + j, 8) + 0.5)) * f.ang * 1.6 * D2R); grow(c, dir, size * f.len, 0.9, 0, 1 + M.m); }
    }
    // side shoots along each limb where it runs inside the crown
    const n0 = T.limbs.length;
    for (let li = 0; li < n0; li++) { const L = T.limbs[li]; if (L.spray || L.level < 1) continue;
      const len = Math.hypot(L.b[0] - L.a[0], L.b[1] - L.a[1], L.b[2] - L.a[2]), steps = Math.floor(len / (f.shoot || SHOOT_EVERY));
      for (let q = 1; q <= steps; q++) { const t = q / (steps + 1), P = bez(L.a, L.c, L.b, t); if (!inside(P)) continue;
        const d = norm3(sub(bez(L.a, L.c, L.b, Math.min(1, t + 0.05)), P)), ax = rot(perp(d), d, rnd(li * 37 + q, 5) * Math.PI * 2), M = near(P);
        grow(P, rot(d, ax, f.ang * 1.3 * D2R), Math.cbrt(M.R0[0] * M.R0[1] * M.R0[2]) * f.len * 0.8, 0.7, 1, 1 + M.m); } }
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
  // strips along its length, never a gradient and never a 1 px stripe. Bark grain is quiet (see BARK GRAIN): a few
  // dark streaks along each limb, one step down, keyed to the limb at rest so it rides the bark when the tree sways. Wood self-shadow is pass 4's traced crown shadow on its limbs (see SELF-SHADOW);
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
  const THIN_KEEP = 0.42;                                            // share of its crown a thin (bud, leaf-out) shape keeps
  const THIN_CELL = [9, 7];                                          // ... in patches: whole screen cells of this many px, each a flat cluster of leaves
  // a thin crown keeps whole PATCHES, not scattered leaves (which read as dots at 1x): a leaf stays when the cell its
  // centre falls in is kept, the dark between leaves when its own pixel's cell is, so each patch is one cluster
  function thinKeep(L4, s, x, y, m, keep) {
    let cx = x, cy = y; if (s >= 0) { const S = L4.stamp.get(s); if (S && S.k) { cx = S.x / S.k; cy = S.y / S.k; } }
    return lh(Math.floor(cx / THIN_CELL[0]), Math.floor(cy / THIN_CELL[1]), 991 + m * 3) < keep;
  }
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
    WhitePine: { tone: 0.12, bark: 'seam', conifer: true },
    WhiteCedar: { tone: 0.11, bark: 'shred', conifer: true },
    WhiteBirch: { tone: 0.20, bark: 'paper', conifer: false },
    RedOak:    { tone: 0.24, bark: 'furrow', conifer: false },
    TremblingAspen: { tone: 0.20, bark: 'smooth', conifer: false },
    AppleTree: { tone: 0.24, bark: 'scaly', conifer: false },
  };
  // the quiet bark grain, per pass 4 grain: lane width across the limb, streak length range and cell length along it
  // (px), chance a cell holds a streak. Streaks are one step down, never up; never across the limb.
  const GRAIN = {
    plate:  { lane: 3, len: [5, 12], cell: 24, p: 0.40 },   // maple, tamarack: short plate seams
    seam:   { lane: 2, len: [7, 14], cell: 28, p: 0.30 },   // white pine: short thin seams along the trunk, never a blot
    scale:  { lane: 2, len: [2, 4], cell: 9, p: 0.30 },     // spruces: small scale edges
    furrow: { lane: 2, len: [8, 20], cell: 30, p: 0.36 },   // oak: long furrows
    shred:  { lane: 2, len: [10, 22], cell: 32, p: 0.36 },  // cedar: long strips
    smooth: { lane: 2, len: [2, 3], cell: 20, p: 0.15 },    // fir, aspen: rare knots
    scaly:  { lane: 2, len: [3, 7], cell: 11, p: 0.42 },    // the old apple: short rough scales, close together
  };
  const BIRCH_MARK = { cell: 9, p: 0.5 };                     // birch: a dash in a cell of this many px along the stem, at this chance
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
  const BEND = { round: { leaf: 0.80, mass: 0.50, crown: 1.0 }, cone: { leaf: 0.30, mass: 1.40, crown: 0.6 },
    BalsamFir: { leaf: 0.25, mass: 0.70, crown: 1.3 },                 // a smooth cone: the crown's facing leads
    RedSpruce: { leaf: 0.30, mass: 1.70, crown: 0.5 } };               // looser tiers: each tier's own facing leads   // the blend: the leaf's own facing, its mass's, the crown's
  const LEAVES4 = new Map();
  function leaves4(key, size, variant) {
    const id = key + '|' + size + '|' + variant; let L = LEAVES4.get(id); if (L) return L;
    const M4 = root.TreeMaps4, R4 = root.TreeRig4;
    if (!M4 || !R4) throw new Error('TreeRig6: load treeIsoRig4.js and treeMaps4.js first; pass 6 takes its leaves from pass 4');
    lend4(need(key));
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
    const B = BEND[key] || (cone ? BEND.cone : BEND.round), bend = (a, b, c) => norm3([0, 1, 2].map(q => a[q] * B.leaf + b[q] * B.mass + c[q] * B.crown));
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
    const ga = new Float32Array(N), gc = new Float32Array(N), gch = new Int16Array(N);   // bark grain: px along the limb (from its chain's start), px across it, chain id
    const parts = [];
    const setN = (i, a, b, c) => { nv[i * 3] = a; nv[i * 3 + 1] = b; nv[i * 3 + 2] = c; };

    // WOOD
    // a CHAIN is a run of limbs, each starting where the last ended (the trunk's segments, a scaffold's): the grain runs
    // on along it unbroken. A limb that forks off a point another already continues from starts a chain of its own.
    const chainAt = new Map(), kq = (q) => q.map(v => Math.round(v * 4)).join(','); let li = -1;
    for (const L of T.limbs) {
      li++;
      if (L.spray && shape === 'full') continue;                       // the twig spray shows only where leaves are thin or gone
      const a = L.a, c = L.c, b = L.b, lg = L.level > 0 ? L.g : 0;   // each sampled point is posed, so the foot is exactly still
      const pid = parts.length; parts.push({ kind: 'limb', mat: L.mat, limb: L, c: pose.at(bez(a, c, b, 0.5), lg), orderByte: 0, g: L.g, level: L.level });
      const len = Math.hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]) + Math.hypot(c[0] - (a[0] + b[0]) / 2, c[1] - (a[1] + b[1]) / 2, c[2] - (a[2] + b[2]) / 2);
      const steps = Math.max(2, Math.ceil(len * 2.2));
      const prev = chainAt.get(kq(a)), chain = prev && !prev.used ? prev.chain : li; if (prev) prev.used = true; parts[pid].chain = chain;
      let arc = prev ? prev.arc : 0, prx = 0, pry = 0;
      for (let s = 0; s <= steps; s++) {
        const t = s / steps, R0 = bez(a, c, b, t), P = pose.at(R0, lg), r = lerp(L.r0, L.r1, t);
        { const rx = R0[0], ry = -R0[2] * CE + R0[1] * SE; if (s > 0) arc += Math.hypot(rx - prx, ry - pry); prx = rx; pry = ry; }   // px along the limb, at rest
        const sx = px + P[0], sy = py - P[2] * CE + P[1] * SE, dP = P[1] * CE + P[2] * SE;
        const U0 = L.a0 ? bez(L.a0, L.c0, L.b0, t) : R0;   // where pass 4 had this point (OLD FORM moves it), for its traced crown
        const shx = Math.round(sx - (px + U0[0])), shy = Math.round(sy - (py - U0[2] * CE + U0[1] * SE));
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
          ga[i] = arc + dx * tx + dy * ty; gc[i] = dx * -ty + dy * tx; gch[i] = chain;
        }
      }
      chainAt.set(kq(b), { chain, arc, used: false });
    }
    // BARK GRAIN, quiet (GRAIN): a few dark streaks running ALONG each limb, never across it, one step down and never up,
    // of uneven length and spacing, so a trunk reads first as its lit side and its shaded side and the grain second.
    // Lanes run along the limb (LANE px wide across it); each lane is cut into cells along it, and a cell holds one
    // streak (with chance P, LEN px long, anywhere in the cell) or none. Keyed to the limb's own length and width at
    // rest, so it rides the limb as it sways and runs on unbroken from one trunk segment to the next. The birch keeps
    // its dark marks as a few short flat dashes across the bark (2 px tall, 3 to 5 wide), placed unevenly: no ladder.
    const sd = (key.length * 13 + Math.round(sp.real * 7)) % 97, GR = GRAIN[info.bark];
    for (let i = 0; i < N; i++) {
      if (part[i] < 0 || wr[i] < 1.6) continue; const ch = sd * 131 + gch[i], a = ga[i], c = gc[i];
      if (GR) { const k = Math.floor((c + 64 + lh(ch, 1, 3) * GR.lane) / GR.lane), sh = lh(k, ch, 7) * GR.cell, j = Math.floor((a + sh) / GR.cell), pos = a + sh - j * GR.cell;
        const len = Math.round(GR.len[0] + lh(k, j, ch + 3) * (GR.len[1] - GR.len[0])), st = lh(k, j, ch + 5) * (GR.cell - len);
        brk[i] = lh(k, j, ch + 1) < GR.p && pos >= st && pos < st + len ? STEP.DARK : 0; }
      else if (info.bark === 'paper' && mat[i] === MAT.BARK) { const j = Math.floor(a / BIRCH_MARK.cell), o = Math.floor(lh(j, ch, 32) * (BIRCH_MARK.cell - 2)), at = a - j * BIRCH_MARK.cell;
        const cc = (lh(j, ch, 33) * 2 - 1) * wr[i] * 0.5, hl = 1 + Math.floor(lh(j, ch, 34) * 2);
        brk[i] = lh(j, ch, 31) < BIRCH_MARK.p && at >= o && at < o + 2 && Math.abs(c - cc) <= hl ? STEP.DARK : 0; }
    }
    const wood = { depth: depth.slice(), part: part.slice(), face: face.slice(), mat: mat.slice(), hz: hz.slice(), nv: nv.slice(), brk: brk.slice() };

    // LEAVES
    let kept = 0;
    const held = shape === 'bare' && sp.winterLeaves && sp.winterLeaves.stages.includes(stageName(size));   // a young oak holds a few dead leaves all winter
    if (shape !== 'bare' || held) {
      const L4 = leaves4(key, size, T.variant), v = L4.v, W4 = v.w, H4 = v.h, ox = px - L4.pivot.x, oy = py - L4.pivot.y, byM = new Map();
      for (const C of T.clumps) {
        if (shape === 'fall' && !sp.fallThin && !(C.order > 0.5)) continue;   // leaf-fall by whole masses (the apple: by leaves, below)
        const M = L4.mass.get(C.m); if (!M) continue;
        const cc = pose.at(C.c, C.g), pid = parts.length;
        parts.push({ kind: 'clump', mat: C.mat, clump: C, c: cc, orderByte: C.orderByte, g: C.g, m: C.m, nm: M.n, occ: M.occ,
          dx: Math.round(cc[0] - C.c[0]), dy: Math.round(-(cc[2] - C.c[2]) * CE + (cc[1] - C.c[1]) * SE), dz: (cc[1] - C.c[1]) * CE + (cc[2] - C.c[2]) * SE });
        byM.set(C.m, pid);
      }
      for (let y = 0; y < H4; y++) for (let x = 0; x < W4; x++) {
        const j = y * W4 + x; if (!v.a[j] || v.mat[j] !== L4.FOL) continue;
        const pid = byM.get(v.mid[j]); if (pid == null) continue;
        const s = v.st[j]; if (shape === 'thin' && !thinKeep(L4, s, x, y, v.mid[j], THIN_KEEP)) continue;
        if (shape === 'fall' && sp.fallThin && !thinKeep(L4, s, x, y, v.mid[j], sp.fallThin)) continue;   // FALL THIN (the apple): every mass keeps sp.fallThin of its leaves, so what is left is scattered over the whole crown
        if (held && !thinKeep(L4, s, x, y, v.mid[j], sp.winterLeaves.keep)) continue;
        const P = parts[pid], X = x + ox + P.dx + (P.clump.lean || 0), Y = y + oy + P.dy + (P.clump.drop || 0); if (X < 0 || Y < 0 || X >= W || Y >= Hh) continue;
        const i = Y * W + X, d = v.z[j] + P.dz; if (d <= depth[i]) continue;
        depth[i] = d; part[i] = pid; face[i] = FACE.FRONT; mat[i] = P.mat; hz[i] = P.c[2]; brk[i] = L4.step[j]; wr[i] = 0;
        if (L4.useMass[j]) { setN(i, P.nm[0], P.nm[1], P.nm[2]); occ[i] = P.occ; leaf[i] = -1; order[i] = P.orderByte; }
        else { const S = L4.stamp.get(s), sn = S.n; setN(i, sn[0], sn[1], sn[2]); occ[i] = S.occ; leaf[i] = s; order[i] = clamp(Math.round(P.orderByte + (lh(s, 3, 555) - 0.5) * TURN_SPREAD), 1, 254); }
      }
    }
    if (kept >= 0 && shape !== 'bare' && SILHOUETTE[key]) silhouette(SILHOUETTE[key], { W, Hh, part, parts, depth, face, mat, hz, nv, occ, brk, leaf, order, wood, wr });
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
      depth, part, face, mat, hz, nv, occ, brk, leaf, order, wr, chain: gch, parts, wood, removed: 0, merged: 0, leaves: 0, loose: 0, hung: 0, cutWood: 0 };
    tidy(fr);
    if (sp.fruit && shape === 'full') bearFruit(fr);
    finish(fr);
    return fr;
  }

  // ---- FRUIT (the apple) ------------------------------------------------------------------------------
  // A few apples, placed, never confetti: on each folA leaf mass (whose ramp the fruit wears in every state but the
  // ripe one, so the apples are only there to see when ripe) up to FRUIT_PER mass (one more on a mass on the near half
  // of the crown, south of the trunk), each a flat cluster of the FRUIT material, 3 x 3 where the mass holds it (every
  // other apple tries) and 2 x 2 on one leaf otherwise, inside the crown (every pixel round it is the same mass), in the
  // lower part of the mass (its lowest FRUIT_LOW: apples hang), at least FRUIT_GAP px from the next. It keeps its leaf's
  // normal, self-shadow and turn order, so it is one tone of red under any sun; a placement that would leave any pixel
  // round it a single pixel of its own value is not made.
  const FRUIT_PER = [2, 2, 3, 3], FRUIT_LOW = 0.7, FRUIT_GAP = 5;
  function bearFruit(fr) {
    const W = fr.w, Hh = fr.h, N = W * Hh, part = fr.part, parts = fr.parts, placed = [];
    const isC = (i) => part[i] >= 0 && parts[part[i]].kind === 'clump';
    const kv = (i) => part[i] < 0 ? -1 : keyOf(fr, i) * 8 + fr.mat[i];
    const lone = (i) => { if (part[i] < 0) return false; const x = i % W, k = kv(i); return ![x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, i - W, i + W].some(j => j >= 0 && j < N && kv(j) === k); };
    const holds2 = (j0) => { const L = fr.leaf[j0], seen = new Set([j0]), st = [j0];   // the piece of j0's leaf it sits in holds a 2 x 2 block
      const same = (j) => j >= 0 && j < N && isC(j) && fr.mat[j] !== MAT.FRUIT && fr.leaf[j] === L;
      while (st.length) { const i = st.pop(), x = i % W; if (x < W - 1 && same(i + 1) && same(i + W) && same(i + W + 1)) return true;
        for (const j of [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, i - W, i + W]) if (same(j) && !seen.has(j)) { seen.add(j); st.push(j); } }
      return false; };
    const box = new Map();
    for (let i = 0; i < N; i++) { if (!isC(i)) continue; const p = part[i], y = (i / W) | 0; let b = box.get(p); if (!b) box.set(p, b = [y, y]); if (y < b[0]) b[0] = y; if (y > b[1]) b[1] = y; }
    for (const [pid, b] of box) {
      const P = parts[pid]; if (P.mat !== MAT.FOL_A) continue;
      const want = FRUIT_PER[Math.floor(lh(P.m, fr.variant, 71) * FRUIT_PER.length)] + (P.clump && P.clump.c[1] > 0 ? 1 : 0); if (!want) continue;
      const yLow = b[0] + (b[1] - b[0]) * (1 - FRUIT_LOW), cand = [];
      for (let i = 0; i < N; i++) { if (part[i] !== pid || fr.leaf[i] < 0) continue; const x = i % W, y = (i / W) | 0; if (y < yLow || x < 2 || x > W - 4 || y < 2 || y > Hh - 4) continue;
        const q = [i, i + 1, i + W, i + W + 1]; if (q.some(j => fr.leaf[j] !== fr.leaf[i] || fr.brk[j] !== fr.brk[i] || part[j] !== pid || fr.mat[j] !== P.mat)) continue;
        let inside = true; for (let dy = -1; dy <= 1 && inside; dy++) for (let dx = -1; dx <= 2; dx++) if (part[i + dy * W + dx] !== pid) { inside = false; break; }
        if (inside) cand.push(i); }
      cand.sort((a, c) => lh(a, P.m, 73) - lh(c, P.m, 73));
      let n = 0;
      for (const i of cand) { if (n >= want) break; const x = i % W, y = (i / W) | 0; if (placed.some(([px, py]) => Math.abs(px - x) < FRUIT_GAP && Math.abs(py - y) < FRUIT_GAP)) continue;
        const tryAt = (s) => { if (x + s >= W || y + s >= Hh) return false; const q = [], ring = [];
          for (let dy = 0; dy < s; dy++) for (let dx = 0; dx < s; dx++) q.push(i + dy * W + dx);
          if (q.some(j => part[j] !== pid || fr.mat[j] !== P.mat)) return false;
          for (let dy = -1; dy <= s; dy++) for (let dx = -1; dx <= s; dx++) { const j = i + dy * W + dx; if (dy >= 0 && dy < s && dx >= 0 && dx < s) continue; if (dy < s && part[j] !== pid) return false; ring.push(j); }
          // one apple is one flat shape: every pixel takes the anchor leaf's normal, self-shadow, turn order and leaf
          const was = ring.map(lone), keep = q.map(j => [fr.mat[j], fr.brk[j], fr.leaf[j], fr.occ[j], fr.order[j], fr.nv[j * 3], fr.nv[j * 3 + 1], fr.nv[j * 3 + 2]]);
          for (const j of q) { fr.mat[j] = MAT.FRUIT; fr.brk[j] = STEP.NONE; fr.leaf[j] = fr.leaf[i]; fr.occ[j] = fr.occ[i]; fr.order[j] = fr.order[i]; for (let c = 0; c < 3; c++) fr.nv[j * 3 + c] = fr.nv[i * 3 + c]; }
          const cut = ring.some(j => isC(j) && fr.mat[j] !== MAT.FRUIT && fr.leaf[j] >= 0 && !holds2(j));   // a leaf the apple cuts keeps a 2 x 2 of itself
          if (cut || ring.some((j, k) => lone(j) && !was[k])) { q.forEach((j, k) => { const K = keep[k]; fr.mat[j] = K[0]; fr.brk[j] = K[1]; fr.leaf[j] = K[2]; fr.occ[j] = K[3]; fr.order[j] = K[4]; fr.nv[j * 3] = K[5]; fr.nv[j * 3 + 1] = K[6]; fr.nv[j * 3 + 2] = K[7]; }); return false; }
          return true; };
        if (!((placed.length % 2 === 0 && tryAt(3)) || tryAt(2))) continue;
        placed.push([x, y]); n++; }
    }
    fr.fruit = placed.length;
  }

  // ---- CONIFER SILHOUETTES: pass 4's three spruce-like trees pushed apart, each the way pass 4 already leans --------
  // BalsamFir: a smooth, dense cone with a spire top: the notches between tiers and the holes in the crown are filled
  // (the dark between leaves, one step down), and the top FIR_SPIRE of the crown is cut to a narrow spire.
  // BlackSpruce: narrow with a club top: the top CLUB share of the crown is filled and two pixels fuller each side.
  // RedSpruce keeps pass 4's looser tiers (and its tier facing leads, BEND).
  const SILHOUETTE = { BalsamFir: { fill: 5, smooth: 2, spire: 0.10, soft: true }, BlackSpruce: { club: 0.22 } };
  function silhouette(S, f) {
    const { W, Hh, part, parts } = f, isF = (i) => part[i] >= 0 && parts[part[i]].kind === 'clump';
    let y0 = -1, y1 = -1; const ext = [];
    for (let y = 0; y < Hh; y++) { let l = -1, r = -1; for (let x = 0; x < W; x++) if (isF(y * W + x)) { if (l < 0) l = x; r = x; } ext.push([l, r]); if (l >= 0) { if (y0 < 0) y0 = y; y1 = y; } }
    if (y0 < 0) return; const H = y1 - y0 + 1;
    const dark = (i, j) => { const P = parts[part[j]]; part[i] = part[j]; f.mat[i] = f.mat[j]; f.hz[i] = f.hz[j]; f.depth[i] = f.depth[j] - 0.5; f.face[i] = FACE.FRONT;
      f.leaf[i] = -1; f.brk[i] = S.soft ? STEP.DARK : STEP.DEEP; f.occ[i] = P.occ; f.order[i] = P.orderByte; f.nv[i * 3] = P.nm[0]; f.nv[i * 3 + 1] = P.nm[1]; f.nv[i * 3 + 2] = P.nm[2]; f.wr[i] = 0; };
    const fillRow = (y, l, r, maxGap) => { let last = -1; for (let x = l; x <= r; x++) { const i = y * W + x; if (isF(i)) { if (last >= 0 && x - last - 1 <= maxGap) for (let q = last + 1; q < x; q++) if (!isF(y * W + q)) dark(y * W + q, i); last = x; } } };
    if (S.fill) {
      // smooth the outline: each row reaches as far as its neighbours within `smooth` rows, so the notches between tiers close
      const sm = ext.map((e, y) => { if (y < y0 || y > y1) return e; let l = e[0] < 0 ? 1e9 : e[0], r = e[1]; for (let k = -S.smooth; k <= S.smooth; k++) { const q = ext[y + k]; if (q && q[0] >= 0 && y + k >= y0 + H * (S.spire || 0)) { l = Math.min(l, q[0]); r = Math.max(r, q[1]); } } return [l, r]; });
      for (let y = y0; y <= y1; y++) { const [l, r] = sm[y]; if (l > r || l >= 1e9) continue;
        for (let x = l; x <= r; x++) { const i = y * W + x; if (isF(i)) continue; let j = -1; for (let d = 1; d <= S.fill + S.smooth * 2 && j < 0; d++) for (const q of [i - d, i + d, i - d * W, i + d * W]) if (q >= 0 && q < W * Hh && isF(q)) { j = q; break; } if (j >= 0) dark(i, j); } }
    }
    if (S.spire) {   // the top: a narrow spire, its half-width growing from 1 px to the crown's at the spire's foot
      const yb = Math.round(y0 + H * S.spire), eb = ext[yb], cx = (eb[0] + eb[1]) / 2, hb = Math.max(2, (eb[1] - eb[0]) / 2);
      for (let y = y0; y < yb; y++) { const hw = Math.max(1.5, hb * (y - y0 + 1) / (yb - y0 + 1));
        for (let x = Math.ceil(cx - hw); x <= Math.floor(cx + hw); x++) { const i = y * W + x; if (x < 0 || x >= W || isF(i)) continue; let j = -1;   // filled inside, so the spire is a narrow cone
          for (let d = 1; d <= 4 && j < 0; d++) for (const q of [i + d * W, i - d, i + d, i - d * W]) if (q >= 0 && q < W * Hh && isF(q)) { j = q; break; } if (j >= 0) dark(i, j); }
        for (let x = 0; x < W; x++) { const i = y * W + x; if (!isF(i) || Math.abs(x - cx) <= hw) continue;
        const w = f.wood; part[i] = w.part[i]; f.face[i] = w.face[i]; f.mat[i] = w.mat[i]; f.hz[i] = w.hz[i]; f.brk[i] = w.brk[i]; f.depth[i] = w.depth[i]; f.leaf[i] = -1; f.order[i] = 0; f.nv[i * 3] = w.nv[i * 3]; f.nv[i * 3 + 1] = w.nv[i * 3 + 1]; f.nv[i * 3 + 2] = w.nv[i * 3 + 2]; } }
    }
    if (S.club) {    // the top share: filled, and a pixel fuller each side
      const yb = Math.round(y0 + H * S.club);
      for (let y = y0; y <= yb; y++) { const [l, r] = ext[y]; if (l < 0) continue; fillRow(y, l, r, 6);
        for (const [x, d] of [[l - 1, 1], [r + 1, -1], [l - 2, 2], [r + 2, -2]]) if (x >= 0 && x < W && y > y0 + 2 && !isF(y * W + x) && isF(y * W + x + d)) dark(y * W + x, y * W + x + d); }
    }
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
    // HANG: nothing floats. A patch of leaves that touches nothing joined to the trunk (thin and falling crowns, a young
    // oak's winter leaves, now and then a stray bit of a full crown) falls, the wood behind it coming back; a speck of
    // wood cut off from the tree is gone. Pieces are 8-connected over every tree pixel, from the one nearest the pivot.
    // Once before the clean-up below and once after it, since its merges can cut a patch loose.
    const hang = () => { for (let round = 0; round < 4; round++) {
      const lab = new Uint8Array(N), q = []; let foot = -1, bd = 1e9, cut = 0;
      for (let i = 0; i < N; i++) if (part[i] >= 0) { const d = Math.hypot(i % W - fr.pivot[0], (i / W | 0) - fr.pivot[1]); if (d < bd) { bd = d; foot = i; } }
      if (foot < 0) return; lab[foot] = 1; q.push(foot);
      while (q.length) { const i = q.pop(), x = i % W, y = i / W | 0;
        for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= Hh) continue; const j = Y * W + X; if (part[j] >= 0 && !lab[j]) { lab[j] = 1; q.push(j); } } }
      for (let i = 0; i < N; i++) { if (lab[i] || part[i] < 0) continue; cut++;
        if (isClump(i)) { drop(i); fr.hung++; K[i] = keyOf(fr, i); } else { part[i] = -1; fr.mat[i] = MAT.NONE; fr.leaf[i] = -1; fr.depth[i] = -1e9; K[i] = -1; fr.cutWood++; } }
      if (!cut) return; } };
    hang();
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
        if (!fol && fr.mat[i] === MAT.TWIG && !cand.some(q => part[q] === part[i])) { part[i] = -1; fr.mat[i] = MAT.NONE; fr.leaf[i] = -1; fr.depth[i] = -1e9; K[i] = -1; continue; }   // a lone twig pixel against other wood is cut, not grafted onto it
        let j = cand.find(q => size[run[q]] >= 2 && (fr.leaf[q] >= 0) === (fr.leaf[i] >= 0)); if (j == null) j = cand.find(q => size[run[q]] >= 2); if (j == null) j = cand[0];
        take(i, j); K[i] = K[j];
      }
      left = bad;
      if (!bad) break;
    }
    hang();
    fr.loose = left;
    const seen = new Set(); for (let i = 0; i < N; i++) if (fr.leaf[i] >= 0) seen.add(fr.leaf[i]); fr.leaves = seen.size;
  }

  // ---- FINISH: the per-pixel values the channels are packed from -----------------------------------
  // Snow, three flat steps (pass 4's encoding: the cover x 254 at which the pixel turns).
  //   FOLIAGE: a SHELF along the top edge of each leaf mass, as snow lies on a spruce tier or the crown of a broadleaf:
  //   a pixel takes snow when it is within SHELF_PX[step] px below its mass's upper outline (sky, or a mass behind,
  //   above it), whatever its leaf; under a nearer mass's overhang it takes none. Gaps inside the shelf are bridged, so
  //   the shelf is one flat shape; it is at least 2 x 2 everywhere (what cannot hold a 2 x 2 waits for the next step).
  //   WOOD: only short caps on the upper edge (the top two rows of the wood's outline, three on a limb SNOW_DEEP_PX thick) of a limb at least SNOW_LIMB_PX thick
  //   that leans well out of the upright (3 px of it in a row), broken by a noise into pieces, and the top of a FORK (the
  //   wood between two limbs where they part, a small wedge): small flat shapes. Twigs never take snow: they stay bark.
  //   THE MAIN LIMBS, a bare tree's SNOW_MAIN thickest limbs (chains of level 1 and up, by their thickest radius), hold
  //   more: a cap from 2 px thick, on an edge facing up by SNOW_MAIN_UP or more, broken in SNOW_MAIN_GAP of its 6 px
  //   pieces, one cover step sooner, and as deep ACROSS the limb as a flat limb's cap is down: SNOW_MAIN_DEEP of the
  //   limb's thickness (2 or 3 px), so on a steep limb it is a solid shape and not a 1 px line. A fork is a wedge
  //   FORK_WEDGE px wide at its top row, narrowing a pixel a side each row down, at the first step where open to the
  //   sky. Still caps, never a white limb: at most SNOW_MAIN_DEEP of the limb.
  const UPV = toView([0, 0, 1]);
  const SHELF_PX = [2, 3, 5], SNOW_STEPS = [64, 128, 200], SNOW_LIMB_PX = 3, SNOW_DEEP_PX = 6, FORK_REACH = 4;   // a limb SNOW_DEEP_PX thick takes a cap three rows deep
  const SNOW_MAIN = 3, SNOW_MAIN_UP = 0.2, SNOW_MAIN_GAP = 0.3, SNOW_MAIN_DEEP = 0.4, FORK_WEDGE = 7;
  function finish(fr) {
    const W = fr.w, Hh = fr.h, N = W * Hh, part = fr.part, parts = fr.parts;
    let zmin = 1e9, zmax = -1e9; for (let i = 0; i < N; i++) if (part[i] >= 0) { if (fr.depth[i] < zmin) zmin = fr.depth[i]; if (fr.depth[i] > zmax) zmax = fr.depth[i]; }
    if (zmin > zmax) { zmin = 0; zmax = 1; }
    fr.zmin = zmin; fr.zmax = zmax;
    for (const p of parts) p.depth = p.c[1] * CE + p.c[2] * SE;
    const snow = new Uint8Array(N).fill(255), isF = (i) => part[i] >= 0 && parts[part[i]].kind === 'clump', isW = (i) => part[i] >= 0 && parts[part[i]].kind !== 'clump';
    // foliage: depth below the mass's upper outline
    for (let i = 0; i < N; i++) {
      if (!isF(i)) continue; const m = parts[part[i]].m; let d = 0, j = i - W;
      while (j >= 0 && isF(j) && parts[part[j]].m === m) { d++; j -= W; if (d > SHELF_PX[2]) break; }
      if (d >= SHELF_PX[2]) continue;
      if (j >= 0 && part[j] >= 0 && isF(j) && fr.depth[j] > fr.depth[i] + 1) continue;   // a nearer mass hangs over it
      snow[i] = d < SHELF_PX[0] ? SNOW_STEPS[0] : d < SHELF_PX[1] ? SNOW_STEPS[1] : SNOW_STEPS[2];
    }
    // wood: thick leaning limbs' upper faces, and forks
    const run = (i, dx, dy) => { const p = part[i]; let n = 1; for (const sgn of [1, -1]) { let x = i % W, y = (i / W) | 0; for (;;) { x += dx * sgn; y += dy * sgn; if (x < 0 || y < 0 || x >= W || y >= Hh || part[y * W + x] !== p) break; n++; if (n > 12) return n; } } return n; };
    const thick = (i) => Math.min(run(i, 1, 0), run(i, 0, 1), run(i, 1, 1), run(i, 1, -1));
    const chR = new Map(); for (const p of parts) if (p.kind === 'limb' && p.level >= 1 && !p.limb.spray && p.mat !== MAT.TWIG) chR.set(p.chain, Math.max(chR.get(p.chain) || 0, p.limb.r0));
    const mainCh = new Set([...chR].sort((a, b) => b[1] - a[1] || a[0] - b[0]).slice(0, SNOW_MAIN).map(e => e[0]));   // THE MAIN LIMBS
    for (let i = 0; i < N; i++) {
      if (!isW(i) || fr.mat[i] === MAT.TWIG) continue; const o = fr.occ[i], x = i % W;
      const up = fr.nv[i * 3] * UPV[0] + fr.nv[i * 3 + 1] * UPV[1] + fr.nv[i * 3 + 2] * UPV[2];
      // a limb's upper edge (the top two rows of its outline), where it leans well out of the upright, in short caps
      const ab = (k) => { const j = i - k * W; return j >= 0 && isW(j); };   // wood above (any limb: where two segments of one limb meet is not an edge)
      // the cap is the top rows of the wood under an edge pixel that faces up: each column of it takes its edge pixel's
      // facing, noise and self-shadow, so a cap is one flat shape two or three rows deep, not a 1 px line
      const th = thick(i), mn = mainCh.has(parts[part[i]].chain); let rows = th >= SNOW_DEEP_PX ? 3 : 2;
      if (mn) { const L = parts[part[i]].limb, ax = L.b[0] - L.a[0], ay = -(L.b[2] - L.a[2]) * CE + (L.b[1] - L.a[1]) * SE, hz = Math.abs(ax) / (Math.hypot(ax, ay) || 1);
        rows = Math.min(6, Math.ceil(clamp(Math.round(th * SNOW_MAIN_DEEP), 2, 3) / Math.max(0.4, hz))); }   // as deep across a steep limb as down a flat one
      let d = 0; while (d < rows && ab(d + 1)) d++;
      if (d < rows && th >= (mn ? 2 : SNOW_LIMB_PX) && run(i, 1, 0) >= 3) { const e = i - d * W, oe = fr.occ[e];
        const upE = fr.nv[e * 3] * UPV[0] + fr.nv[e * 3 + 1] * UPV[1] + fr.nv[e * 3 + 2] * UPV[2];
        if (part[e] === part[i] && (mn ? upE > SNOW_MAIN_UP && lh(Math.floor(x / 6), Math.floor(e / W / 6), part[i] * 7 + 5) > SNOW_MAIN_GAP : upE > 0.30 && lh(Math.floor(x / 5), Math.floor(e / W / 7), part[i] * 7 + 3) > 0.45))
          snow[i] = SNOW_STEPS[Math.min(3, oe + (mn ? 0 : 1))] || 255; }
      // a fork: open sky above, and wood up-left and up-right within FORK_REACH, the two limbs it parts into
      if (i >= W && part[i - W] < 0 && thick(i) >= 2) {
        let l = false, r = false; for (let k = 1; k <= FORK_REACH; k++) { if (x - k >= 0 && isW(i - W - k)) l = true; if (x + k < W && isW(i - W + k)) r = true; }
        if (l && r && o <= 1) for (let k = 0, h = FORK_WEDGE >> 1; h >= 0; k++, h--) for (let dx = -h; dx <= h; dx++) { const j = i + k * W + dx;   // a wedge in the crotch
          if (j < N && x + dx >= 0 && x + dx < W && isW(j) && fr.mat[j] !== MAT.TWIG) snow[j] = Math.min(snow[j], SNOW_STEPS[o]); }
      }
    }
    // no dots, at every step (snow lit facing up takes its leaf's self-shadow, so one leaf's snow is one tone): a snowed
    // foliage pixel needs a snowed 4-neighbour of its own leaf (or of its own mass's dark), a snowed wood pixel any
    // snowed 4-neighbour; and what a shelf leaves of a leaf is never one pixel: a bare foliage pixel beside the snow
    // with no bare 4-neighbour of its own leaf joins the shelf at that step
    const mine = (i, j) => isF(j) && fr.leaf[j] === fr.leaf[i] && (fr.leaf[i] >= 0 || parts[part[j]].m === parts[part[i]].m);
    for (const cover of SNOW_STEPS) for (let pass = 0; pass < 6; pass++) {
      const S = (j) => j >= 0 && j < N && part[j] >= 0 && snow[j] <= cover, B = (j) => j >= 0 && j < N && isF(j) && snow[j] > cover;
      const nb = (i) => { const x = i % W; return [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, i - W, i + W]; };
      let ch = 0;
      for (let i = 0; i < N; i++) if (B(i) && nb(i).some(S) && !nb(i).some(j => B(j) && mine(i, j) && fr.brk[j] === fr.brk[i])) {
        if (nb(i).some(j => S(j) && mine(i, j))) { snow[i] = cover; ch++; } }   // a remnant joins its own leaf's snow
      const nx = SNOW_STEPS[SNOW_STEPS.indexOf(cover) + 1] || 255;
      for (let i = 0; i < N; i++) { if (!S(i)) continue;
        const ok = isF(i) ? nb(i).some(j => S(j) && mine(i, j)) : nb(i).some(j => S(j) && isW(j));
        if (!ok) { snow[i] = nx; ch++; } }
      if (!ch) break;
    }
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
      if (name === 'albedo') { const c = PAL_RGB[ramp[MAT_ALL[fr.mat[i]]][2]]; r = c[0]; g = c[1]; b = c[2]; }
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
  //   lamps = the nearest-acting lamp lifts a face one or two steps up its own ramp and warms it a little (LAMP),
  //           by its leaf MASS's distance alone, so it bands per mass and its edge follows the masses;
  //           nothing above the lamp head plus a metre; under a dim sky the colour is the ramp tone dimmed (DIM SKIES)
  // sky: { sunV (view), sunW (world), sunI, skyI, kc (sun colour) ka (its share), ac (shade colour) aa (its share),
  // tgt (brightness, 0.62 = afternoon) } — the fields WeatherSky.at() returns.
  const TIP_SHARE = 0.28;   // a leaf's tip: the key tone this far toward the sun's colour (pass 4's pale tip, as a line, never a dot)
  // LAMP: a lamp lifts what it reaches one or two steps up the tree's OWN ramp (to its lit and key greens on foliage,
  // its lit browns on wood) and warms it a little toward its colour; it never replaces a colour with its own. Reach is
  // by distance alone, mass by mass (the mass's centre less LAMP_MASS_R): two steps nearer than LAMP_REACH[0] of the
  // lamp's range, one step nearer than LAMP_REACH[1], none beyond, so the lit edge follows the masses. Nothing whose
  // bottom is more than LAMP_ABOVE m above the lamp head is lit, and above the head one step at most. A HIGH CROWN
  // (every mass's bottom above that stop: the broadleaves and the white pine when grown) lights instead on the LOWER
  // FACES of its lowest masses, those whose bottom is within LAMP_LOW m above the head: the leaves turned to the lamp
  // by LAMP_UNDER or more, one step, by the same reach. The crown's lowest mass is the lowest mass height in the
  // sprite's form sheet (green), one number a sprite. Wood is lit pixel by pixel on the face toward the lamp
  // (a twig from any side): two steps on a face turned to it by LAMP_FACE or more, else one. A lit twig steps up its
  // tree's BARK tones (the twig ramp stops at the dark mid brown, which a lamp would not show). Lamp-lit snow is the
  // snow tone at LAMP_SNOW, warmed: cream, not glare.
  const LAMP_REACH = [0.14, 0.30], LAMP_MASS_R = 1.0, LAMP_ABOVE = 1.0, LAMP_LOW = 2.0, LAMP_UNDER = 0.2, LAMP_FACE = 0.45, LAMP_WARM = [0, 0.16, 0.24], LAMP_DIM = 1.0, LAMP_SNOW = 0.72;   // LAMP_MASS_R true m; LAMP_ABOVE game m; LAMP_WARM: share toward the lamp's colour per step; LAMP_DIM: the lifted tone's brightness, on top of the dim sky's (so a lit mass is its steps up, not a pale block)
  // DIM SKIES (night, overcast, storm: the sun's direct light under DIM_SUN): each face takes its band from what the sky
  // gives it, so the tops of the masses are the species' own mid tone, the sides kelp and the undersides the deep tone,
  // three flat steps; and the colour is the ramp tone itself, dimmed by DIM_K[0] + DIM_K[1] x the sky's brightness, with
  // no hue from the sky (no grey, no teal, no navy). Between DIM_SUN and DIM_SUN + DIM_SPAN it blends into the day grade.
  // Snow is not dimmed this way: it keeps the sky's grade, grey under the moon.
  const DIM_SUN = 0.25, DIM_SPAN = 0.25, DIM_K = [0.55, 0.75];
  const REF_SKY = { name: 'reference afternoon', sunW: REF_KEY, sunV: KEY_V, sunI: 1, skyI: 0.6, kc: '#fff0cf', ac: '#1d3b4a', ka: 0.16, aa: 0.30, tgt: 0.62 };
  const hex = (c) => typeof c === 'string' ? h2r(c) : c;
  const GRADE_U = [0, 0.25, 0.5, 0.75];   // each band's place on pass 4's ramp (deep, shade, mid, lit; pass 4's pale key is not used)
  // A SKY COLOUR (the ambient, the wash, the sun's) pulls a tone to that colour's brightness but keeps the tone's own
  // hue, and brings only a share of its own hue with it: all of a warm or neutral colour's, SKY_TINT of a blue one's
  // (the night sky, the dawn ambient, the blue shade of day). So shade, dawn, overcast and night stay in each tree's
  // own greens and browns, darker or warmer, never navy or teal. A pale sky lifts a tone by at most SKY_LIFT.
  const SKY_TINT = 0, SKY_LIFT = 1.15, KEY_SUN = 0.30;   // KEY_SUN: the direct sun a face needs for the key band
  // BARK SUN SIDE: by day a trunk or main limb (bark, not twigs) reads round and lit whatever the sun's height. Where
  // the sun falls across the limb's width (from the sun's direction square to the limb's axis), the third of the width
  // nearest it (BARK_SUN[1] either side, in the across position -1..1, slid inward at a rim) takes at least the lit band,
  // and its half nearer the sun the key band: the mid and light bark tones, one step apart. A sun behind the limb or
  // straight along it (the high summer sun on a trunk) lights the rim on its side as seen on screen. The rest
  // keeps its light, grain stays one step down, wood under the crown (self-shadow 2) is left as it is and half-shaded
  // wood (1) takes the lit band at most. Only under a sunlit sky (dim weight under BARK_SUN_DIM) with the sun at least
  // BARK_SUN_UP up (sine of its height, 30 degrees): a low sun (dawn, sunset) already lights a trunk's side.
  const BARK_SUN = [0.35, 0.65], BARK_SUN_DIM = 0.5, BARK_SUN_UP = 0.5;   // half-widths in the across position (-1..1): the key (light) part, about a third of the width; the whole lit part with the mid beside it
  const lumOf = (c) => c[0] * 0.3 + c[1] * 0.59 + c[2] * 0.11;
  const tintOf = (s) => clamp(1 - (s[2] - s[0]) / 40, SKY_TINT, 1);
  function pull(v, s, t, free) {
    if (!(t > 0)) return; const lv = Math.max(6, lumOf(v)), ls = lumOf(s), tn = tintOf(s), k = Math.min(SKY_LIFT, ls / lv);
    const cap = free || ls <= lv * SKY_LIFT ? 1 : lv * SKY_LIFT / ls;   // a pale ambient or wash hazes a tone, it does not whiten it
    for (let q = 0; q < 3; q++) { const tg = lerp(v[q] * k, s[q] * cap, tn); v[q] += (tg - v[q]) * t; }
  }
  function grade(c, band, lit, sky) {
    const ac = hex(sky.ac || '#1d3b4a'), kc = hex(sky.kc || '#fff0cf'), u = GRADE_U[band];
    const ta = (sky.aa || 0) * (1 - u) * (1 - (sky.amb || 0) * 0.35), tk = (sky.ka || 0) * u * (lit ? 1 : 0.3), o = [c[0], c[1], c[2]];
    pull(o, ac, ta); pull(o, kc, tk, true); if (sky.wa) pull(o, hex(sky.wash || '#ffffff'), sky.wa);
    return o;
  }
  // the four flat multipliers a sky gives the four bands: ambient colour low, sun colour high, times exposure; a blue
  // sky colour gives only SKY_TINT of its hue, as in grade()
  function lightColours(sky) {
    sky = sky || REF_SKY; const kc0 = hex(sky.kc || '#fff0cf'), ac0 = hex(sky.ac || '#1d3b4a');
    const soft = (c) => { const m = lumOf(c), t = tintOf(c); return c.map(v => lerp(m, v, t)); }, kc = soft(kc0), ac = soft(ac0);
    const ka = Math.min(1, (sky.ka == null ? 0.16 : sky.ka) * 1.8), aa = Math.min(1, (sky.aa == null ? 0.30 : sky.aa) * 1.1), ex = (sky.tgt == null ? 0.62 : sky.tgt) / 0.62, LC = [];
    const km = (kc[0] + kc[1] + kc[2]) / 3, am = Math.max(ac[0], ac[1], ac[2]) || 1;
    for (let b = 0; b < BANDS; b++) { const t = b / (BANDS - 1); LC.push([0, 1, 2].map(c => ex * lerp(lerp(1, ac[c] / am, aa) * (1 - 0.35 * aa), lerp(1, kc[c] / km, ka), t))); }
    return LC;
  }
  function light(fr, sky, o) {
    o = o || {}; sky = sky || REF_SKY;
    const W = fr.w, Hh = fr.h, N = W * Hh, out = new Uint8ClampedArray(N * 4), parts = fr.parts, sp = fr.sp;
    const st = o.state || fr.state || (fr.shape === 'bare' ? 'bare' : fr.shape === 'thin' ? 'leafout' : fr.shape === 'fall' ? 'fall' : 'summer');
    const from = rampOf(fr.key, o.from || st, o.u), to = rampOf(fr.key, o.to || st, o.u), turnByte = Math.round(clamp(o.turn == null ? 1 : o.turn, 0, 1) * 255);
    const sunV = sky.sunV || KEY_V, sunI = sky.sunI == null ? 1 : sky.sunI, skyI = sky.skyI == null ? 0.6 : sky.skyI;
    const snowByte = Math.round(clamp(o.snow == null ? (sky.snow || 0) : o.snow, 0, 1) * 254);
    const dayness = clamp(sunI * 1.2 + skyI * 0.5, 0, 1), dimW = clamp((DIM_SUN + DIM_SPAN - sunI) / DIM_SPAN, 0, 1);
    const normE = lerp(0.4 + 0.6 * dayness, (skyI * 0.86 + sunI * 0.8) * 1.05, dimW), dimK = DIM_K[0] + DIM_K[1] * (sky.tgt == null ? 0.62 : sky.tgt);   // DIM SKIES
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
    const BAND = new Int8Array(N).fill(-1), BASE = new Int8Array(N).fill(-1), SNOWED = new Uint8Array(N), NV = new Array(N), LIFT = new Uint8Array(N);
    const sunSide = dimW < BARK_SUN_DIM && sunI > 0 && -sunV[1] * CE + sunV[2] * SE >= BARK_SUN_UP;   // BARK SUN SIDE: a sunlit sky, the sun high
    const barkSun = (L, nv) => {   // BARK SUN SIDE: the band the sun side of a limb takes here, or -1 outside it
      const d = sub(L.b, L.a), dl = Math.hypot(d[0], d[1], d[2]) || 1, ax = toView([d[0] / dl, d[1] / dl, d[2] / dl]);
      let cx = -ax[1], cy = ax[0]; const cl = Math.hypot(cx, cy); if (cl < 1e-3) return -1; cx /= cl; cy /= cl;   // across, on screen
      const w = [-ax[0] * ax[2], -ax[1] * ax[2], 1 - ax[2] * ax[2]], wl = Math.hypot(w[0], w[1], w[2]) || 1;   // out of the screen, square to the axis
      const sd = sunV[0] * ax[0] + sunV[1] * ax[1] + sunV[2] * ax[2], sp = [sunV[0] - sd * ax[0], sunV[1] - sd * ax[1], sunV[2] - sd * ax[2]];
      const sx = sp[0] * cx + sp[1] * cy, sz = (sp[0] * w[0] + sp[1] * w[1] + sp[2] * w[2]) / wl;
      // the sun behind the limb or straight along it lights its rim on the side the sun is on, on screen
      const us = sz >= 0 ? Math.sin(Math.atan2(sx, sz)) : Math.abs(sx) > 0.05 ? Math.sign(sx) : Math.sign(slx * cx + sly * cy) || 1;
      const u = nv[0] * cx + nv[1] * cy, w0 = clamp(us - BARK_SUN[1], -1, 1 - 2 * BARK_SUN[1]), lc = clamp(us, w0 + BARK_SUN[0], w0 + 2 * BARK_SUN[1] - BARK_SUN[0]);
      return u < w0 || u > w0 + 2 * BARK_SUN[1] ? -1 : Math.abs(u - lc) <= BARK_SUN[0] ? 3 : 2; };
    for (let i = 0; i < N; i++) {
      if (fr.part[i] < 0) continue;
      const fol = parts[fr.part[i]].kind === 'clump', snowed = SNOWED[i] = snowByte > 0 && fr.snow[i] <= snowByte ? 1 : 0;
      const nv = NV[i] = snowed ? UPV : faceNormalView(fr, i);   // snow lies level: a shelf or a cap faces up, whatever leaf or limb is under it
      const sunPart = sunI * Math.max(0, nv[0] * sunV[0] + nv[1] * sunV[1] + nv[2] * sunV[2]) * SUN_OCC[fr.occ[i]];
      let band = Math.min(sunPart >= KEY_SUN ? 3 : 2, bandOf((exposure(nv, fr.occ[i], sunV, sunI, skyI, fol)) / normE * (snowed ? 1.25 : 1)));   // the key band is the SUN's: no key under a grey sky
      if (sunSide && !snowed && fr.mat[i] === MAT.BARK && fr.occ[i] < 2 && parts[fr.part[i]].limb) { const sb = barkSun(parts[fr.part[i]].limb, nv); if (sb > band) band = Math.min(sb, fr.occ[i] ? 2 : sunI >= KEY_SUN ? 3 : 2); }   // BARK SUN SIDE
      if (!snowed && snowByte > 0 && sp.paleBark && (fr.mat[i] === MAT.BARK || fr.mat[i] === MAT.TWIG)) band = Math.max(Math.min(band, 1), band - 1);   // pale bark reads on snow one step darker, down to its warm dark (never the green-black deep)
      BAND[i] = snowed ? band : stepBand(band, fr.brk[i], fol, snowed); BASE[i] = band;   // snow is flat: a shelf or a cap takes no tone step
    }
    // wood is lit one band at a time: where two neighbouring pixels of one limb differ by two bands or more (a light
    // strip skipping the narrow lit band, or a self-shadow edge), the brighter steps down to one above the darker, so a
    // trunk reads as one lit side and one shaded side with no hard stripe between, and never the lightest by the darkest
    // (bark only: a twig is a line a pixel wide, where one band between two would be a dot).
    // One limb is one chain of segments (fr.chain), so a trunk's segment joins are no edge; a frame without chains (pass
    // 4's own, in the compare sheet) goes by part
    const isWd = (i) => fr.part[i] >= 0 && parts[fr.part[i]].kind !== 'clump';
    const lm = fr.chain ? (i, j) => j >= 0 && j < N && isWd(j) && fr.chain[j] === fr.chain[i] : (i, j) => j >= 0 && j < N && fr.part[j] === fr.part[i];
    const nb4 = (i) => { const x = i % W; return [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, i - W, i + W]; };
    const nb8 = (i) => { const x = i % W, o = []; for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) if ((dx || dy) && x + dx >= 0 && x + dx < W) o.push(i + dy * W + dx); return o; };
    { const wd = (i) => BASE[i] >= 0 && !SNOWED[i] && isWd(i) && fr.mat[i] !== MAT.TWIG;   // twigs, a pixel thick, keep pass 4's step
      for (let pass = 0; pass < 3; pass++) { let ch = 0;
        for (let i = 0; i < N; i++) { if (!wd(i)) continue; for (const j of nb4(i)) if (lm(i, j) && wd(j) && BASE[i] - BASE[j] >= 2) { BASE[i] = BASE[j] + 1; ch++; } }
        if (!ch) break; }
      // and what that leaves is never a dot: a wood pixel with no 8-neighbour of its limb in its band, whose limb
      // 4-neighbours all sit one band to the same side, takes their band
      for (let i = 0; i < N; i++) { if (!wd(i) || nb8(i).some(j => lm(i, j) && wd(j) && BASE[j] === BASE[i])) continue; let lo = 0, hi = 0;
        for (const j of nb4(i)) if (lm(i, j) && wd(j)) { if (BASE[j] < BASE[i]) lo++; else hi++; }
        if (lo && !hi) BASE[i]--; else if (hi && !lo) BASE[i]++; }
      for (let i = 0; i < N; i++) if (wd(i)) BAND[i] = stepBand(BASE[i], fr.brk[i], false, false); }
    // bark grain is one step from what is beside it, never two: a streak pixel beside a brighter light strip of its own
    // limb keeps its strip's tone (so no stripe sits two tones under its neighbour)
    for (let i = 0; i < N; i++) if (BAND[i] >= 0 && BAND[i] !== BASE[i] && isWd(i) && nb4(i).some(j => lm(i, j) && BASE[j] > BASE[i])) BAND[i] = BASE[i];
    // grain is a streak, never a dot: a streak pixel left with no 8-neighbour of its own limb in its tone keeps its base
    // band; and snow is never a dot of its own tone: a snowed pixel with no snowed 4-neighbour of its band takes the band
    // most of its snowed 4-neighbours have (the lighter on a tie)
    for (let pass = 0; pass < 3; pass++) { let ch = 0;
      for (let i = 0; i < N; i++) if (BAND[i] >= 0 && BAND[i] !== BASE[i] && !SNOWED[i] && isWd(i) && !nb8(i).some(j => lm(i, j) && BAND[j] === BAND[i])) { BAND[i] = BASE[i]; ch++; }
      for (let i = 0; i < N; i++) {
        if (!SNOWED[i] || BAND[i] < 0) continue; const cnt = [0, 0, 0, 0]; let same = false, any = false;
        for (const j of nb4(i)) if (j >= 0 && j < N && SNOWED[j] && BAND[j] >= 0) { any = true; if (BAND[j] === BAND[i]) same = true; cnt[BAND[j]]++; }
        if (any && !same) { let b = 3; for (let k = 3; k >= 0; k--) if (cnt[k] > cnt[b]) b = k; BAND[i] = b; ch++; } }
      if (!ch) break; }
    // a snow cap on a limb has a lower edge one snow tone darker (the snow's shade under the white), so the cap reads on
    // snow-covered ground too: a snowed wood pixel over bare wood of its limb, where the edge runs on (an 8-neighbour is
    // edge too), so it is always a flat line along the limb, never a dot and never a rim round the limb
    { const isE = (i) => i >= 0 && i + W < N && SNOWED[i] && isWd(i) && !SNOWED[i + W] && isWd(i + W) && lm(i, i + W);
      const down = (b) => { let d = b - 1; while (d > 0 && SNOW_RAMP[d] === SNOW_RAMP[b]) d--; return Math.max(0, d); }, CAP = [];
      for (let i = 0; i < N; i++) if (isE(i) && nb8(i).some(j => j !== i && isE(j))) CAP.push(i);
      for (const i of CAP) BAND[i] = down(BAND[i]);
      for (let pass = 0; pass < 2; pass++) for (let i = 0; i < N; i++) {   // and what the edge leaves of a cap is never a dot of its own tone
        if (!SNOWED[i] || !isWd(i)) continue; const nb = nb8(i).filter(j => j >= 0 && j < N && SNOWED[j] && BAND[j] >= 0); if (!nb.length || nb.some(j => BAND[j] === BAND[i])) continue;
        const cnt = [0, 0, 0, 0]; for (const j of nb) cnt[BAND[j]]++; let bb = 3; for (let k = 3; k >= 0; k--) if (cnt[k] > cnt[bb]) bb = k; BAND[i] = bb; } }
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
    let lowBot = null;   // the crown's lowest mass bottom, px (LAMP)
    for (let i = 0; i < N; i++) {
      if (fr.part[i] < 0) continue;
      const p = parts[fr.part[i]], q = i * 4, fol = p.kind === 'clump', nv = NV[i], snowed = SNOWED[i];
      const ob = fol ? fr.order[i] : 0, R = (ob && ob <= turnByte) || !ob ? to : from;
      const tones = snowed ? SNOW_RAMP : R[MAT_ALL[fr.mat[i]]];
      const band = BAND[i] - (EDGE[i] === 1 ? 1 : 0), tip = EDGE[i] >= 2;
      // lamps: read back from the channels' own quantities — clump east and height (form R, G), flat depth (mask B)
      let lr = 0, lg = 0, lb = 0, lift = 0;
      if (lamps.length) {
        const X = (i % W) - fr.pivot[0];
        if (lowBot === null) { lowBot = 1e9; for (const P of parts) if (P.kind === 'clump') lowBot = Math.min(lowBot, Math.round(P.c[2] / M8) * M8 - LAMP_MASS_R * M2PX); }
        const eastPx = (fol ? Math.round(p.c[0] / M8) * M8 : Math.round(X / (M2PX * 0.5)) * (M2PX * 0.5));
        const upPx = (fol ? Math.round(p.c[2] / M8) * M8 : Math.round(fr.hz[i] / (M2PX * 0.5)) * (M2PX * 0.5));
        const dq = Math.round(clamp(((fol ? p.depth : fr.depth[i]) - fr.zmin) / zr, 0, 1) * 255) / 255 * zr + fr.zmin, southPx = (dq - upPx * SE) / CE;
        const mr = fol ? LAMP_MASS_R * M2PX : 0;   // a mass is reached at its near side, a nominal radius from its centre
        for (const L of lamps) {
          const above = upPx - mr - L.p[2], high = fol && lowBot - L.p[2] > LAMP_ABOVE * PPU;   // the mass's bottom over the lamp head, px; a high crown
          if (above > (high ? LAMP_LOW : LAMP_ABOVE) * PPU) continue;   // nothing higher
          const v = [L.p[0] - eastPx, L.p[1] - southPx, L.p[2] - upPx], d = Math.max(0, Math.hypot(v[0], v[1], v[2]) - mr) / Math.sqrt(L.i);
          let s = d < LAMP_REACH[0] * L.range ? 2 : d < LAMP_REACH[1] * L.range ? 1 : 0; if (!s) continue;
          if (above > 0) s = 1;   // above the lamp head, one step at most: the light thins out upward
          if (high) { const lv = toView(mul(v, 1 / (Math.hypot(v[0], v[1], v[2]) || 1))); if (nv[0] * lv[0] + nv[1] * lv[1] + nv[2] * lv[2] < LAMP_UNDER) continue; }   // a high crown: its lower faces only
          if (!fol && fr.mat[i] !== MAT.TWIG) { const lv = toView(mul(v, 1 / (Math.hypot(v[0], v[1], v[2]) || 1))), f = nv[0] * lv[0] + nv[1] * lv[1] + nv[2] * lv[2]; if (f < 0.12) continue; s = f < LAMP_FACE ? 1 : 2; }
          if (s > lift) { lift = s; lr = L.c[0]; lg = L.c[1]; lb = L.c[2]; }
        }
      }
      LIFT[i] = lift;
      // the colour: by day pass 4's grade; under a dim sky the ramp tone itself, dimmed (DIM SKIES); a lamp lifts the
      // face up its own ramp and warms it a little (LAMP), whatever the sky
      let r, g, b; const dw = snowed ? 0 : dimW;   // snow keeps the sky's grade (grey under the moon, as it was)
      if (lift) { const lt = !snowed && fr.mat[i] === MAT.TWIG ? R.bark : tones, c = PAL_RGB[lt[Math.min(3, band + lift)]], k = (snowed ? LAMP_SNOW : lerp(1, dimK, dw)) * LAMP_DIM, o2 = [c[0] * k, c[1] * k, c[2] * k]; pull(o2, [lr, lg, lb], LAMP_WARM[lift]); r = o2[0]; g = o2[1]; b = o2[2]; }
      else {
        const c = PAL_RGB[tones[band]], gc = grade(c, band, band >= (fol ? 2 : 3), sky);
        r = lerp(gc[0], c[0] * dimK, dw); g = lerp(gc[1], c[1] * dimK, dw); b = lerp(gc[2], c[2] * dimK, dw);
        if (tip) { const o2 = [r, g, b]; pull(o2, kc, TIP_SHARE, true); r = o2[0]; g = o2[1]; b = o2[2]; }
      }
      out[q] = r; out[q + 1] = g; out[q + 2] = b; out[q + 3] = 255;
    }
    out.band = BAND; out.base = BASE; out.lamp = LIFT;   // each pixel's final band, its band before tone steps (-1 off the tree) and its lamp steps, for the checks
    return out;
  }

  // ---- GROUND SHADOW ----------------------------------------------------------------------------------
  // The game already draws sprite shadows one way (SpriteShadow): the caster's own alpha, one flat tone, sheared
  // and stretched from the PIVOT away from the sun. Pass 6 fits that and adds no second way: the shadow shape of
  // a tree in a state IS that state's silhouette, so a bare maple casts branches and a full one a mass, and
  // because every shape shares one cell and one pivot the shadow never leaves the trunk when the season changes.
  // castShadow() is the same operation for the proof sheets: a pixel h px above the foot row lands h x shear
  // away (the foot rows themselves, h <= 0, land where they are, so the shadow starts at the trunk and meets it).
  // shear = [x, y] screen px per px of height (WeatherSky's sky.shear, or from sunW), its length held between the
  // engine profile's noon and cap lengths. There is no contact disc. The foot is seated by the ROOT-FLARE SHADE:
  // the trunk's own bottom rows shifted one and two px toward the shadow side (straight down and a little east
  // when there is no sun to shear), clipped to FLARE_W trunk widths and lopsided toward that side, in the
  // shadow's one flat tone. It follows the flare's own outline, so it is never an oval.
  const SHADOW_NOON = 0.35, SHADOW_CAP = 3, FLARE_W = 1.5, FLARE_ROWS = 3;
  function shearOf(sky) {
    const Lw = (sky && sky.sunW) || REF_KEY; if (Lw[2] <= 0.02) return null;
    const k = 1 / Math.max(Lw[2], 0.14); let sx = -Lw[0] * k / CE, sy = -Lw[1] * k * SE / CE;
    const L = Math.hypot(sx, sy) || 1, L2 = clamp(L, SHADOW_NOON, SHADOW_CAP); return [sx / L * L2, sy / L * L2];
  }
  // the trunk's foot: its width a few rows up, and its own pixels in the bottom rows (the flare)
  function footOf(fr) {
    const W = fr.w, Hh = fr.h, px = fr.pivot[0], py = fr.pivot[1], wood = (i) => fr.part[i] >= 0 && fr.parts[fr.part[i]].kind !== 'clump';
    let yb = py; while (yb + 1 < Hh && wood((yb + 1) * W + px)) yb++;                    // the trunk's bottom row
    const span = (y) => { if (y < 0 || !wood(y * W + px)) return null; let a = px, b = px; while (a > 0 && wood(y * W + a - 1)) a--; while (b < W - 1 && wood(y * W + b + 1)) b++; return [a, b]; };
    const up = span(yb - 5) || span(yb - 2) || [px, px], tw = up[1] - up[0] + 1, px2 = [];
    for (let y = yb - FLARE_ROWS + 1; y <= yb; y++) { const sp2 = span(y); if (sp2) for (let x = sp2[0]; x <= sp2[1]; x++) px2.push([x - px, y - py]); }
    return { tw, yb: yb - py, px: px2 };
  }
  function castShadow(fr, sky) {
    const sh = shearOf(sky || REF_SKY), W = fr.w, Hh = fr.h, px = fr.pivot[0], py = fr.pivot[1], ft = footOf(fr);
    let x0 = -ft.tw * 2 - 3, x1 = ft.tw * 2 + 3, y0 = -FLARE_ROWS - 2, y1 = ft.yb + 4;
    if (sh) for (const h of [0, py]) for (const x of [-px, W - px]) { const X = x + h * sh[0], Y = h * sh[1]; x0 = Math.min(x0, X); x1 = Math.max(x1, X); y0 = Math.min(y0, Y); y1 = Math.max(y1, Y); }
    x0 = Math.floor(x0) - 1; y0 = Math.floor(y0) - 1; const w = Math.ceil(x1) - x0 + 2, h = Math.ceil(y1) - y0 + 2, a = new Uint8Array(w * h);
    const put = (dx, dy) => { dx -= x0; dy -= y0; if (dx >= 0 && dy >= 0 && dx < w && dy < h) a[dy * w + dx] = 1; };
    if (sh) {
      const sub = Math.max(1, Math.ceil(Math.abs(sh[1]) * 1.5));
      for (let Y = 0; Y < Hh; Y++) for (let X = 0; X < W; X++) {
        if (fr.part[Y * W + X] < 0) continue;
        if (Y >= py) { put(X - px, Y - py); continue; }
        for (let q = 0; q < sub; q++) { const hh = py - Y - q / sub; put(Math.round(X - px + hh * sh[0]), Math.round(hh * sh[1])); }
      }
    }
    // the root-flare shade
    let dx = 0.45, dy = 0.9; if (sh) { const L = Math.hypot(sh[0], sh[1]) || 1; dx = sh[0] / L; dy = sh[1] / L; }
    const side = dx > 0.2 ? 1 : dx < -0.2 ? -1 : 0, half = ft.tw * FLARE_W / 2, cx = side * ft.tw * 0.25;
    for (const [x, y] of ft.px) for (const j of [1, 2]) { const X = Math.round(x + dx * j), Y = Math.round(y + Math.max(dy, 0.35) * j); if (Math.abs(X - cx) <= half) put(X, Y); }
    return { x0, y0, w, h, a, shear: sh, foot: ft };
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
    sizeOf, stageName, toView, dirOf, rampOf, rampRows, peakOf, seasonAt, model, frame, channel, light, lightColours, grade, BAND_CUT, castShadow, shearOf,
    sheetSpec, cellOf, windReach, report, bandOf, exposure, clearCache, MAT_ALL, matKeysOf, OLD_FORM,
  };
})(typeof globalThis !== 'undefined' ? globalThis : window);

/* Hidden Harbours — TREE RIG, PASS 7.  Beside treeIsoRig6.js (pass 6, untouched).  Exports TreeRig7.
     (0,eval)(await readFile('Art/weatherSky.js'));    // only for a sky; the rig itself needs nothing beside it
     (0,eval)(await readFile('Art/treeIsoRig7.js'));

   PASS 6 GAVE THE TREES THEIR LIGHT AND THEIR YEAR.  PASS 7 GIVES THEM THEIR SHAPES.  The leaves, the light rule, the bark
   grain, the snow steps, the season tables, the channels and the ramp table are pass 6's.  What is new is that the rig
   grows its own trees, by species and by HABIT (where the tree stands):

     mature   in a wood     tall and narrow, the leaves in the upper half on a long bare trunk; a conifer with dead twigs
                            under a high skirt.  Keep this key: it is what pass 6 called the full-grown tree.
     yard     by a house    broad and full, low heavy limbs, a short thick trunk with its roots showing; a conifer clothed
                            nearly to the ground
     coast    on a headland low and dense, bent and streaming RIGHT and slightly away.  One wind for every tree; never mirrored
     dead     dead wood     no leaves and no season; takes snow and moss

   frame(key, { habit, variant, state | shape, snow, sway, wind })  → the drawing: per pixel part, material, normal, order
   channel(frame, 'albedo' | 'mask' | 'normal' | 'form' | 'snow')   → the baked sheets (pass 6's meanings, unchanged)
   light(frame, sky, { state, u, snow, lamps })                     → the picture, as the game's shader makes it
   litterAt(key, { step, snow })  → the leaves on the ground, a frame like a tree's · litterOn(key, day, u) → its step that day · leafBit(key, frame) · snowBit(frame)
   castShadow(frame, sky) · seasonAt(key, day, u) · peakOf(key, u) · rampRows(key) · sheetSpec(key, habit)

   A species is a row of data: its size, its colours, its year, and for each habit how it grows (`grow`), with one entry in
   `v` per drawing.  The drawings of a habit differ by what happened to them (EVENTS), not by noise.

   Deterministic: no clock, no unseeded random, nothing awaited.  Plain script, no packages. */
(function (root) {
  'use strict';

  const PPU = 32, SCALE = 0.6, M2PX = SCALE * PPU;
  const ELEV = 40, D2R = Math.PI / 180, CE = Math.cos(ELEV * D2R), SE = Math.sin(ELEV * D2R);
  const SWAY = 4, KEYLINE_DEFAULT = false;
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
    ws2: '#33523F', ws3: '#6F8869',                   // white spruce
    dw3: '#8F897B',                                   // weathered dead wood, lit
      bl1: '#B98E98', bl2: '#E0C9D0',   // apple blossom: a cool rose for the thin shade step, a light cool pink; the white is the master foam
  };
  const PALETTE_EXTENSION = ['t0', 'sp2', 'sp3', 'bs3', 'mp2', 'mp3', 'tm2', 'tm3', 'wp2', 'wp3', 'cb2', 'cb3', 'bk2', 'bk3', 'pg1', 'pa2', 'pb3', 'pa3',
    'or1', 'or2', 'e5', 'e6', 'e7', 'e8', 'e9', 'bl1', 'bl2', 'ws2', 'ws3', 'dw3'];   // the TREE SET: for trees only, not the master ramp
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
  const SUGAR_BARK = R4('t0', 'tar', 'bk2', 'pg1');              // sugar maple: grey-brown, no red in it
  const DEAD_BARK = R4('tar', 'pg1', 'pa2', 'dw3');              // dead wood with its bark gone: weathered grey over the warm shade grey
  const DEAD_TWIG = R4('tar', 'bk2', 'pg1', 'pa2');
  const MOSS = R4('t0', 'kelp', 'cb2', 'cb3');                   // moss on dead wood
  const CUT_NEW = R4('wood', 'drift', 'sand', 'canvas');         // a fresh sawn face
  const SOIL = R4('tar', 'bk2', 'wood', 'bk3');                   // earth held in a root plate
  const CUT_OLD = R4('bk2', 'pg1', 'wood', 'drift');             // an old sawn or broken face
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
  const SPECIES = [
    { key: 'RedMaple', name: 'Red Maple', latin: 'Acer rubrum', form: 'round', evergreen: false,
      real: 20, crown: 9.0, dbh: 0.60, wind: [0.045, 3.0], grain: 'maple', sigma: 0.058,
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
      year: [['bare', 0], ['bud', 6], ['leafout', 14], ['summer', 21], ['peak', 64], ['fall', 72], ['bare', 78]], turnDays: 8, stagger: 5,
      grow: {
        mature: { form: 'broadleaf', grain: 'mapleWood', h: 1.0, w: 0.78, d: 0.90, clear: 0.49, lead: 0.88, wob: 0.010, profile: 'oval', depth: 0.8, hug: 0.6, fill: 0.5, low: 0.80, sizes: [0.48, 0.44, 0.42, 0.38, 0.40, 0.34, 0.30, 0.28, 0.24, 0.22, 0.20, 0.18, 0.16, 0.16], sep: 0.90, belly: 2, flat: 0.64, stretch: 1.35, rise: 38, arch: 0.45, crook: 0.06, limb: 1, roots: { n: 5, reach: 1.0, rise: 1.6 },
          v: [{ h: 1.0 }, { fork: 0.6, h: 0.97, w: 1.05 }, { gap: { at: [0.0, 0.65] }, heavy: 0.15, h: 1.03, lost: 0.8 }, { broken: true, h: 1.0, w: 0.95, dead: 2, clear: 0.42 }] },
        yard: { form: 'broadleaf', h: 0.80, w: 1.5, d: 1.55, clear: 0.24, lead: 0.62, wob: 0.012, front: 0.7, profile: 'round', depth: 0.8, hug: 0.8, fill: 0.5, low: 0.85, sizes: [0.36, 0.33, 0.34, 0.30, 0.31, 0.27, 0.25, 0.24, 0.22, 0.20, 0.19, 0.17, 0.16, 0.15, 0.14, 0.13, 0.12, 0.12, 0.11], sep: 0.95, belly: 2.2, flat: 0.60, stretch: 1.35, rise: 14, arch: -0.10, crook: 0.08, limb: 1.25, roots: { n: 7, reach: 1.15, rise: 1.35, big: true },
          v: [{ h: 1.0 }, { fork: 0.7, h: 0.92, w: 0.96, heavy: 0.18, clear: 0.215 }] } } },
    { key: 'RedSpruce', name: 'Red Spruce', latin: 'Picea rubens', form: 'spire', evergreen: true,
      real: 21, crown: 6.0, dbh: 0.55, wind: [0.040, 2.4], grain: 'spruce', sigma: 0.075,
      ramps: { summer: { folA: R4('t0', 'kelp', 'sp2', 'sp3'), folB: R4('t0', 'kelp', 'sp2', 'sp3'), bark: BARK, twig: TWIG }, flush: { folA: R4('kelp', 'sp2', 'sp3', 'sp3'), folB: R4('t0', 'kelp', 'sp2', 'sp3'), bark: BARK, twig: TWIG } },
      year: [['summer', 0], ['flush', 24], ['summer', 40]], turnDays: 4, stagger: 3,
      grow: {
        mature: { form: 'conifer', h: 1.0, w: 0.96, d: 0.90, skirt: 0.34, taper: 0.72, top: 'spire', gap: 5.4, uneven: 0.42, hole: 0.09, droop: 0.42, tip: 0.24, pad: 0.36, minPad: 5, maxPad: 13, flatb: 0.50, low: 0.62, wob: 0.006, dead: 10, roots: { n: 5, reach: 1.12, rise: 1.5 },
          v: [{}, { fork: 0.62, h: 0.94, skirt: 0.30 }, { gap: { at: [0, 0.28] }, heavy: 0.14, h: 1.03, skirt: 0.38, dead: 12 }, { broken: true, h: 0.99, w: 1.12, skirt: 0.27 }] },
        yard: { form: 'conifer', h: 0.84, w: 1.22, d: 1.15, skirt: 0.085, taper: 0.84, top: 'spire', gap: 4.6, uneven: 0.24, hole: 0.02, droop: 0.34, tip: 0.26, pad: 0.36, minPad: 5, maxPad: 15, flatb: 0.50, low: 1, wob: 0.004, dead: 0, roots: { n: 6, reach: 1.0, rise: 1.3 },
          v: [{}, { h: 0.88, w: 1.12, fork: 0.72, heavy: 0.10, skirt: 0.11 }] } } },
    { key: 'BlackSpruce', name: 'Black Spruce', latin: 'Picea mariana', form: 'spire', evergreen: true,
      real: 11, crown: 2.8, dbh: 0.28, wind: [0.050, 2.0], grain: 'spruce', sigma: 0.070,
      ramps: ev(R4('t0', 'kelp', 'sp2', 'bs3'), R4('kelp', 'sp2', 'bs3', 'bs3')),
      year: [['summer', 0], ['flush', 26], ['summer', 42]], turnDays: 4, stagger: 3,
      grow: {
        mature: { form: 'conifer', h: 1.06, w: 1.0, d: 0.95, skirt: 0.26, taper: 0.52, top: 'club', gap: 3.5, uneven: 0.46, hole: 0.12, droop: 0.55, tip: 0.10, pad: 0.60, minPad: 4.6, maxPad: 8, flatb: 0.62, low: 0.70, wob: 0.012, dead: 7, tipW: 5.4, roots: { n: 6, reach: 1.2, rise: 1.5 },
          v: [{}, { h: 0.86, w: 1.25, skirt: 0.16, lean: 0.05 }, { h: 1.02, skirt: 0.40, dead: 10, w: 0.95, lean: -0.04, gap: { at: [0.1, 0.45] } }, { fork: 0.60, h: 0.92, w: 1.15 }] },
        coast: { form: 'conifer', h: 0.56, w: 1.55, d: 1.0, skirt: 0.12, taper: 0.50, top: 'spire', gap: 3.0, uneven: 0.42, hole: 0.05, droop: 0.24, tip: 0.10, pad: 0.46, minPad: 4.6, maxPad: 8, flatb: 0.58, low: 0.90, wob: 0.014, dead: 2, roots: { n: 4, reach: 1.0, rise: 1.4 }, sweep: { bend: 0.34, pow: 1.3, wind: 0.30, lee: 1.35, shear: 0.3, lift: 0.04, crop: 0.2 },
          v: [{}, { h: 0.72, w: 1.25, skirt: 0.26, dead: 6, bend: 1.4 }] } } },
    { key: 'BalsamFir', name: 'Balsam Fir', latin: 'Abies balsamea', form: 'spire', evergreen: true,
      real: 16, crown: 4.6, dbh: 0.40, wind: [0.034, 2.0], grain: 'firWood', sigma: 0.075,
      ramps: ev(R4('t0', 'kelp', 'wp2', 'sp3'), R4('kelp', 'wp2', 'sp3', 'sp3')),
      year: [['summer', 0], ['flush', 22], ['summer', 38]], turnDays: 4, stagger: 3,
      grow: {
        mature: { form: 'conifer', h: 1.06, w: 0.90, d: 0.90, skirt: 0.24, taper: 0.92, top: 'spire', gap: 4.4, uneven: 0.22, hole: 0.05, droop: 0.10, tip: 0.10, pad: 0.40, minPad: 5, maxPad: 11, flatb: 0.44, low: 0.80, wob: 0.003, dead: 7, roots: { n: 5, reach: 1.0, rise: 1.5 },
          v: [{}, { h: 0.88, w: 1.15, skirt: 0.13, dead: 3 }, { h: 1.04, skirt: 0.36, gap: { at: [0.02, 0.42] }, dead: 10 }, { broken: true, h: 1.0, w: 1.05, skirt: 0.20 }] },
        coast: { form: 'conifer', h: 0.52, w: 1.10, d: 0.95, skirt: 0.13, taper: 0.62, top: 'spire', gap: 3.5, uneven: 0.34, hole: 0.05, droop: 0.12, tip: 0.10, pad: 0.44, minPad: 5, maxPad: 10, flatb: 0.50, low: 0.85, wob: 0.010, dead: 2, roots: { n: 5, reach: 1.0, rise: 1.4 }, sweep: { bend: 0.30, pow: 1.35, wind: 0.32, lee: 1.35, shear: 0.3, lift: 0.05, crop: 0.2 },
          v: [{}, { h: 0.76, w: 1.15, skirt: 0.28, dead: 6, bend: 1.35 }] } } },
    { key: 'WhitePine', name: 'E. White Pine', latin: 'Pinus strobus', form: 'pine', evergreen: true,
      real: 27, crown: 11, dbh: 0.90, wind: [0.050, 3.6], grain: 'pineTuft', sigma: 0.042,
      ramps: ev(R4('t0', 'kelp', 'wp2', 'wp3'), R4('kelp', 'wp2', 'wp3', 'wp3')),   // flush: the pale candles of new growth
      year: [['summer', 0], ['flush', 20], ['summer', 36]], turnDays: 4, stagger: 3,
      grow: {
        mature: { form: 'conifer', arms: true, grain: 'pineWood', h: 1.0, w: 0.86, d: 0.90, skirt: 0.46, taper: 0.55, top: 'flat', gap: 12, uneven: 0.45, hole: 0.12, droop: 0.02, tip: 0.16, pad: 0.36, minPad: 6.5, maxPad: 17, flatb: 0.42, low: 0.55, wob: 0.008, dead: 8, tipW: 7, roots: { n: 6, reach: 1.0, rise: 1.6 },
          v: [{}, { fork: 0.66, h: 0.96, w: 1.05, skirt: 0.42 }, { gap: { at: [0, 0.55] }, heavy: 0.30, h: 1.02, skirt: 0.52, dead: 11 }, { broken: true, h: 0.95, w: 1.10, skirt: 0.38 }] },
        yard: { form: 'conifer', arms: true, h: 0.80, w: 1.10, d: 1.25, skirt: 0.17, taper: 0.62, top: 'flat', gap: 10.5, uneven: 0.36, hole: 0.05, droop: 0.02, tip: 0.18, pad: 0.36, minPad: 6.5, maxPad: 19, flatb: 0.44, low: 0.85, wob: 0.006, dead: 0, tipW: 7, roots: { n: 7, reach: 1.1, rise: 1.4, big: true },
          v: [{}, { fork: 0.45, h: 0.90, w: 1.08, heavy: 0.15, skirt: 0.21 }] } } },
    { key: 'WhiteCedar', name: 'E. White Cedar', latin: 'Thuja occidentalis', form: 'cedar', evergreen: true,
      real: 13, crown: 4.2, dbh: 0.45, wind: [0.030, 1.4], grain: 'scale', sigma: 0.085,
      ramps: { summer: { folA: R4('t0', 'kelp', 'cb2', 'cb3'), folB: R4('t0', 'kelp', 'cb2', 'cb3'), bark: BARK, twig: TWIG } },   // no flush that reads at 1x
      year: [['summer', 0]], turnDays: 4, stagger: 3,
      grow: {
        mature: { form: 'conifer', h: 1.04, w: 0.92, d: 0.95, skirt: 0.24, taper: 0.55, top: 'spire', gap: 4.6, uneven: 0.40, hole: 0.07, droop: 0.10, tip: 0.42, pad: 0.62, minPad: 5, maxPad: 11, flatb: 0.95, low: 0.62, wob: 0.010, dead: 7, roots: { n: 5, reach: 1.3, rise: 1.6 },
          v: [{}, { fork: 0.34, h: 0.94, w: 1.10, skirt: 0.20 }, { h: 1.0, lean: 0.06, skirt: 0.36, gap: { at: [0.05, 0.4] }, dead: 9 }, { broken: true, h: 0.96, w: 1.12, skirt: 0.17 }] },
        yard: { form: 'conifer', h: 0.80, w: 1.16, d: 1.15, skirt: 0.045, taper: 0.62, top: 'spire', gap: 3.9, uneven: 0.20, hole: 0.01, droop: 0.06, tip: 0.46, pad: 0.60, minPad: 5, maxPad: 12, flatb: 1.0, low: 0.88, wob: 0.004, dead: 0, roots: { n: 5, reach: 1.0, rise: 1.3 },
          v: [{}, { fork: 0.12, h: 0.90, w: 1.18, heavy: 0.12 }] } } },
    { key: 'Tamarack', name: 'Tamarack', latin: 'Larix laricina', form: 'larch', evergreen: false,
      real: 17, crown: 5.2, dbh: 0.40, wind: [0.056, 3.0], grain: 'tuft', sigma: 0.040,
      ramps: {
        bare: { folA: R4('t0', 'kelp', 'tm2', 'tm3'), folB: R4('t0', 'kelp', 'tm2', 'tm3'), bark: BARK, twig: TWIG },
        leafout: { folA: R4('kelp', 'tm2', 'tm3', 'tm3'), folB: R4('kelp', 'tm2', 'tm2', 'tm3'), bark: BARK, twig: TWIG },
        summer: { folA: R4('t0', 'kelp', 'tm2', 'tm3'), folB: R4('t0', 'kelp', 'tm2', 'tm3'), bark: BARK, twig: TWIG },
        peak: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('wood', 'e9', 'e9', 'e8'), bark: BARK, twig: TWIG },
        fall: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('tar', 'wood', 'e9', 'e9'), bark: BARK, twig: TWIG },
      },
      year: [['bare', 0], ['leafout', 14], ['summer', 23], ['peak', 72], ['fall', 79], ['bare', 84]], turnDays: 6, stagger: 4,
      grow: {
        mature: { form: 'conifer', h: 1.02, w: 0.96, d: 0.92, skirt: 0.30, taper: 0.74, top: 'spire', gap: 6.4, uneven: 0.52, hole: 0.09, droop: 0.20, tip: 0.18, pad: 0.36, minPad: 5, maxPad: 10, flatb: 0.55, low: 0.66, wob: 0.010, dead: 8, roots: { n: 5, reach: 1.0, rise: 1.5 },
          v: [{}, { h: 0.90, w: 1.12, skirt: 0.22, lean: 0.04 }, { fork: 0.58, h: 0.98, skirt: 0.34 }, { h: 1.04, skirt: 0.42, gap: { at: [0, 0.4] }, dead: 11, lean: -0.03 }] },
        coast: { form: 'conifer', h: 0.50, w: 1.15, d: 1.0, skirt: 0.18, taper: 0.56, top: 'spire', gap: 5.0, uneven: 0.45, hole: 0.08, droop: 0.12, tip: 0.10, pad: 0.42, minPad: 5, maxPad: 9, flatb: 0.55, low: 0.85, wob: 0.014, dead: 3, roots: { n: 5, reach: 1.0, rise: 1.4 }, sweep: { bend: 0.36, pow: 1.3, wind: 0.28, lee: 1.45, shear: 0.3, lift: 0.04, crop: 0.2 },
          v: [{}, { h: 0.78, w: 1.15, skirt: 0.30, dead: 6, bend: 1.3 }] } } },
    { key: 'WhiteBirch', name: 'White Birch', latin: 'Betula papyrifera', form: 'oval', evergreen: false,
      real: 17, crown: 7.0, dbh: 0.40, wind: [0.070, 3.6], grain: 'small', sigma: 0.048,
      ramps: {
        bare: { folA: R4('t0', 'kelp', 'cb2', 'tm3'), folB: R4('t0', 'kelp', 'cb2', 'tm3'), bark: BIRCH_BARK, twig: TWIG },
        leafout: { folA: R4('kelp', 'cb2', 'tm3', 'tm3'), folB: R4('kelp', 'cb2', 'cb3', 'tm3'), bark: BIRCH_BARK, twig: TWIG },
        summer: { folA: R4('t0', 'kelp', 'cb2', 'tm3'), folB: R4('t0', 'kelp', 'cb2', 'tm3'), bark: BIRCH_BARK, twig: TWIG },
        peak: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('wood', 'e9', 'e9', 'e8'), bark: BIRCH_BARK, twig: TWIG },
        fall: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('tar', 'wood', 'e9', 'e9'), bark: BIRCH_BARK, twig: TWIG },
      },
      paleBark: true,
      peaks: [   // other birches: deeper gold, and a late one still half green
        { peak: { folA: R4('wood', 'e9', 'e9', 'e8'), folB: R4('tar', 'wood', 'e9', 'e9') }, fall: { folA: R4('wood', 'e9', 'e9', 'e8'), folB: R4('tar', 'wood', 'e9', 'e9') } },
        { peak: { folA: R4('kelp', 'cb2', 'e9', 'e8'), folB: R4('t0', 'kelp', 'cb2', 'cb3') }, fall: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('kelp', 'cb2', 'e9', 'e8') } }],
      year: [['bare', 0], ['leafout', 12], ['summer', 20], ['peak', 64], ['fall', 72], ['bare', 80]], turnDays: 6, stagger: 4,
      grow: {
        mature: { form: 'broadleaf', h: 1.04, w: 0.86, d: 0.88, clear: 0.50, lead: 0.92, wob: 0.014, profile: 'oval', depth: 0.8, hug: 0.6, fill: 0.5, low: 0.80, sizes: [0.50, 0.44, 0.46, 0.38, 0.40, 0.34, 0.30, 0.28, 0.26, 0.24, 0.20], sep: 0.98, belly: 2, flat: 0.70, stretch: 1.25, rise: 48, arch: 0.50, crook: 0.05, limb: 0.9, roots: { n: 5, reach: 1.05, rise: 1.7 },
          v: [{}, { twin: true, h: 0.96, w: 1.10 }, { gap: { at: [0, 0.6] }, heavy: 0.20, h: 1.03, lean: 0.07, clear: 0.53 }, { broken: true, h: 1.0, dead: 2, w: 0.95, lean: -0.05 }] },
        yard: { form: 'broadleaf', h: 0.86, w: 1.42, d: 1.30, clear: 0.235, lead: 0.80, front: 0.7, wob: 0.014, profile: 'oval', depth: 0.8, hug: 0.55, fill: 0.5, low: 0.85, sizes: [0.40, 0.36, 0.38, 0.32, 0.30, 0.31, 0.27, 0.25, 0.23, 0.21, 0.20, 0.18, 0.17, 0.16, 0.15, 0.14], sep: 1.0, belly: 2.4, flat: 0.72, stretch: 1.25, rise: 30, arch: 0.35, crook: 0.06, limb: 1.05, roots: { n: 6, reach: 1.2, rise: 1.5, big: true },
          v: [{ twin: true }, { h: 0.92, w: 0.95, heavy: 0.14, lean: 0.05 }] },
        coast: { form: 'broadleaf', h: 0.50, w: 1.05, d: 0.90, clear: 0.28, lead: 0.80, wob: 0.03, profile: 'broad', depth: 0.8, hug: 0.5, fill: 0.5, low: 0.85, sizes: [0.42, 0.38, 0.36, 0.33, 0.30, 0.28, 0.26, 0.24, 0.22, 0.20, 0.19], sep: 0.94, belly: 1.8, flat: 0.58, stretch: 1.40, rise: 24, arch: 0.20, crook: 0.14, limb: 1.1, roots: { n: 5, reach: 1.1, rise: 1.5 }, sweep: { bend: 0.32, pow: 1.3, wind: 0.45, lee: 1.35, shear: 0.35, lift: 0.04, crop: 0.2 },
          v: [{ dead: 2 }, { h: 0.76, w: 1.15, twin: true, bend: 1.25, dead: 1, clear: 0.24 }] } } },
    { key: 'RedOak', name: 'Red Oak', latin: 'Quercus rubra', form: 'round', evergreen: false,
      real: 22, crown: 15, dbh: 0.85, wind: [0.032, 2.4], grain: 'broad', sigma: 0.060,
      ramps: {
        bare: { folA: R4('bk2', 'wood', 'or1', 'or2'), folB: R4('bk2', 'wood', 'wood', 'or1'), bark: BARK, twig: TWIG },
        leafout: { folA: R4('kelp', 'mp2', 'cb3', 'tm3'), folB: R4('kelp', 'mp2', 'cb3', 'cb3'), bark: BARK, twig: TWIG },
        summer: { folA: R4('t0', 'kelp', 'mp2', 'cb3'), folB: R4('t0', 'kelp', 'mp2', 'cb3'), bark: BARK, twig: TWIG },
        peak: { folA: R4('tar', 'bk2', 'or1', 'or2'), folB: R4('tar', 'bk2', 'or1', 'or1'), bark: BARK, twig: TWIG },
        fall: { folA: R4('tar', 'bk2', 'wood', 'or1'), folB: R4('tar', 'bk2', 'or1', 'or2'), bark: BARK, twig: TWIG },
      },
      peaks: [   // other oaks: red-brown (russet with no orange high), and dull brown. Browns only: no red, so an oak never reads as a maple
        { peak: { folA: R4('tar', 'bk2', 'or1', 'or1'), folB: R4('tar', 'bk2', 'bk2', 'or1') }, fall: { folA: R4('tar', 'bk2', 'wood', 'or1'), folB: R4('tar', 'bk2', 'or1', 'or1') } },
        { peak: { folA: R4('tar', 'bk2', 'wood', 'drift'), folB: R4('tar', 'bk2', 'wood', 'wood') }, fall: { folA: R4('tar', 'bk2', 'wood', 'wood'), folB: R4('tar', 'bk2', 'bk2', 'wood') } }],
      year: [['bare', 0], ['leafout', 18], ['summer', 26], ['peak', 70], ['fall', 80], ['bare', 96]], turnDays: 8, stagger: 5,
      grow: {
        mature: { form: 'broadleaf', grain: 'oakWood', h: 1.0, w: 0.60, d: 0.80, clear: 0.50, lead: 0.78, wob: 0.012, profile: 'broad', depth: 0.8, hug: 0.6, fill: 0.5, low: 0.78, sizes: [0.46, 0.42, 0.40, 0.36, 0.37, 0.33, 0.30, 0.27, 0.24, 0.22, 0.20, 0.18, 0.16], sep: 0.94, belly: 2, flat: 0.58, stretch: 1.45, rise: 30, arch: 0.25, crook: 0.16, limb: 1.15, roots: { n: 6, reach: 1.05, rise: 1.6 },
          v: [{}, { fork: 0.8, h: 0.96, w: 1.06 }, { gap: { at: [0, 0.6] }, heavy: 0.22, h: 1.03, lost: 0.8, clear: 0.53 }, { broken: true, h: 0.98, dead: 3, w: 1.0 }] },
        yard: { form: 'broadleaf', h: 0.74, w: 1.06, d: 1.35, clear: 0.255, lead: 0.55, front: 0.7, wob: 0.014, profile: 'broad', depth: 0.8, hug: 0.6, fill: 0.5, low: 0.90, sizes: [0.32, 0.29, 0.30, 0.27, 0.28, 0.25, 0.23, 0.22, 0.21, 0.19, 0.18, 0.17, 0.16, 0.15, 0.14, 0.13, 0.12, 0.11, 0.11, 0.10], sep: 1.0, belly: 2, flat: 0.55, stretch: 1.50, rise: 8, arch: -0.16, crook: 0.18, limb: 1.45, roots: { n: 8, reach: 1.2, rise: 1.3, big: true },
          v: [{}, { fork: 0.6, h: 0.96, w: 0.92, heavy: 0.16, lost: 0.6, clear: 0.225 }] } } },
    { key: 'TremblingAspen', name: 'Trembling Aspen', latin: 'Populus tremuloides', form: 'oval', evergreen: false,
      real: 18, crown: 5.0, dbh: 0.35, wind: [0.060, 2.8], grain: 'coin', sigma: 0.044,
      ramps: {
        bare: { folA: R4('t0', 'kelp', 'tm2', 'cb3'), folB: R4('t0', 'kelp', 'tm2', 'cb3'), bark: ASPEN_BARK, twig: TWIG },
        leafout: { folA: R4('kelp', 'tm2', 'tm3', 'tm3'), folB: R4('kelp', 'tm2', 'cb3', 'tm3'), bark: ASPEN_BARK, twig: TWIG },
        summer: { folA: R4('t0', 'kelp', 'tm2', 'cb3'), folB: R4('t0', 'kelp', 'tm2', 'cb3'), bark: ASPEN_BARK, twig: TWIG },
        peak: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('wood', 'e9', 'e9', 'e8'), bark: ASPEN_BARK, twig: TWIG },
        fall: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('tar', 'wood', 'e9', 'e9'), bark: ASPEN_BARK, twig: TWIG },
      },
      peaks: [   // other aspens: pale yellow, and gold touched with orange
        { peak: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('wood', 'e8', 'e8', 'e8') }, fall: { folA: R4('wood', 'e9', 'e8', 'e8'), folB: R4('wood', 'e9', 'e8', 'e8') } },
        { peak: { folA: R4('wood', 'e9', 'e7', 'e8'), folB: R4('wood', 'e9', 'e9', 'e7') }, fall: { folA: R4('wood', 'e9', 'e7', 'e8'), folB: R4('tar', 'wood', 'e9', 'e7') } }],
      paleBark: true,
      year: [['bare', 0], ['leafout', 13], ['summer', 21], ['peak', 66], ['fall', 74], ['bare', 80]], turnDays: 5, stagger: 4,
      grow: {
        mature: { form: 'broadleaf', h: 1.04, w: 1.05, d: 0.92, clear: 0.55, lead: 0.94, wob: 0.008, profile: 'egg', depth: 0.85, hug: 0.6, fill: 0.5, low: 0.80, sizes: [0.56, 0.50, 0.48, 0.42, 0.44, 0.36, 0.32, 0.30, 0.28, 0.24], sep: 0.98, belly: 1.8, flat: 0.72, stretch: 1.15, rise: 46, arch: 0.35, crook: 0.05, limb: 0.9, roots: { n: 5, reach: 1.05, rise: 1.7 },
          v: [{}, { fork: 0.9, h: 0.94, w: 1.06 }, { gap: { at: [0, 0.6] }, heavy: 0.18, h: 1.04, lean: 0.05, clear: 0.60 }, { broken: true, h: 1.0, dead: 2, w: 0.96, clear: 0.50, lean: -0.05 }] },
        yard: { form: 'broadleaf', h: 0.84, w: 1.62, d: 1.45, clear: 0.19, lead: 0.90, front: 0.7, wob: 0.010, profile: 'egg', depth: 0.85, hug: 0.6, fill: 0.5, low: 0.85, sizes: [0.44, 0.40, 0.38, 0.35, 0.33, 0.30, 0.28, 0.26, 0.24, 0.22, 0.20, 0.18, 0.17, 0.16], sep: 1.0, belly: 2.2, flat: 0.74, stretch: 1.18, rise: 40, arch: 0.30, crook: 0.05, limb: 1.0, roots: { n: 6, reach: 1.15, rise: 1.6, big: true },
          v: [{}, { twin: true, h: 0.90, w: 1.08, lean: -0.04 }] } } },
    // THE APPLE: an old dooryard apple: low and wide, a short trunk that splits low into crooked limbs, an open crown of
    // separate masses. It only grows by a house: its drawings are its yard form.
    { key: 'AppleTree', name: 'Apple (old dooryard)', latin: 'Malus domestica', form: 'round', evergreen: false,
      real: 7.2, crown: 9.2, dbh: 0.42, wind: [0.050, 3.0], grain: 'fine', sigma: 0.058,
      ramps: {
        bare: { folA: R4('t0', 'kelp', 'cb2', 'mp3'), folB: R4('t0', 'kelp', 'cb2', 'mp3'), bark: APPLE_BARK_BARE, twig: TWIG, fruit: R4('t0', 'kelp', 'cb2', 'mp3') },
        leafout: { folA: R4('kelp', 'cb2', 'mp3', 'tm3'), folB: R4('kelp', 'cb2', 'mp3', 'mp3'), bark: APPLE_BARK, twig: TWIG, fruit: R4('kelp', 'cb2', 'mp3', 'tm3') },
        blossom: { folA: R4('kelp', 'bl1', 'bl2', 'foam'), folB: R4('kelp', 'cb2', 'bl2', 'foam'), bark: APPLE_BARK, twig: TWIG, fruit: R4('kelp', 'bl1', 'bl2', 'foam') },
        summer: { folA: R4('t0', 'kelp', 'cb2', 'mp3'), folB: R4('t0', 'kelp', 'cb2', 'mp3'), bark: APPLE_BARK, twig: TWIG, fruit: R4('t0', 'kelp', 'cb2', 'mp3') },
        fruit: { folA: R4('t0', 'kelp', 'cb2', 'mp3'), folB: R4('t0', 'kelp', 'cb2', 'mp3'), bark: APPLE_BARK, twig: TWIG, fruit: R4('e5', 'e6', 'e6', 'e6') },
        peak: { folA: R4('tm2', 'tm3', 'e9', 'e8'), folB: R4('kelp', 'tm2', 'tm3', 'e9'), bark: APPLE_BARK, twig: TWIG, fruit: R4('tm2', 'tm3', 'e9', 'e8') },
        fall: { folA: R4('tm2', 'e9', 'e8', 'e8'), folB: R4('kelp', 'tm2', 'e9', 'e8'), bark: APPLE_BARK_BARE, twig: TWIG, fruit: R4('tm2', 'e9', 'e8', 'e8') },
      },
      fruit: true, fallThin: 0.30,
      year: [['bare', 0], ['leafout', 12], ['blossom', 18], ['summer', 26], ['fruit', 50], ['peak', 66], ['fall', 74], ['bare', 82]], turnDays: 6, stagger: 4,
      grow: {
        yard: { form: 'broadleaf', h: 1.08, w: 1.04, d: 1.35, clear: 0.40, lead: 0.50, wob: 0.03, profile: 'round', depth: 0.85, hug: 0.10, fill: 0.3, low: 0.55, apart: 1.0, sizes: [0.36, 0.30, 0.32, 0.27, 0.28, 0.24, 0.20, 0.21, 0.17, 0.16, 0.15], sep: 1.14, belly: 1.0, flat: 0.66, stretch: 1.25, rise: 26, arch: -0.05, crook: 0.26, limb: 1.45, roots: { n: 6, reach: 1.2, rise: 1.2, big: true },
          v: [{ fork: -0.6, lean: 0.06, gap: { at: [0.45, 1], in: 0.1 } }, { fork: -0.3, lean: -0.10, w: 0.92, h: 0.94, heavy: 0.22, lost: 0.6, clear: 0.385 }] } } },
    // MOUNTAIN ASH: the small dooryard tree. White flower heads in early summer, orange-red berries that ripen in the leaf
    // and stay on the bare tree into the winter: both are the FRUIT column, and the berries are in the bare picture too.
    { key: 'MountainAsh', name: 'Mountain Ash (dogberry)', latin: 'Sorbus americana', form: 'oval', evergreen: false,
      real: 7.6, crown: 5.2, dbh: 0.24, wind: [0.055, 2.8], grain: 'fine', sigma: 0.052,
      ramps: {
        bare: { folA: R4('t0', 'kelp', 'mp2', 'wp3'), folB: R4('t0', 'kelp', 'mp2', 'wp3'), bark: APPLE_BARK, twig: TWIG, fruit: R4('e5', 'e6', 'e6', 'e7') },
        leafout: { folA: R4('kelp', 'mp2', 'mp3', 'tm3'), folB: R4('kelp', 'mp2', 'mp3', 'tm3'), bark: APPLE_BARK, twig: TWIG, fruit: R4('kelp', 'mp2', 'mp3', 'tm3') },
        blossom: { folA: R4('t0', 'kelp', 'mp2', 'wp3'), folB: R4('t0', 'kelp', 'mp2', 'wp3'), bark: APPLE_BARK, twig: TWIG, fruit: R4('pa2', 'pa3', 'pb3', 'foam') },
        summer: { folA: R4('t0', 'kelp', 'mp2', 'wp3'), folB: R4('t0', 'kelp', 'mp2', 'wp3'), bark: APPLE_BARK, twig: TWIG, fruit: R4('t0', 'kelp', 'mp2', 'wp3') },
        fruit: { folA: R4('t0', 'kelp', 'mp2', 'wp3'), folB: R4('t0', 'kelp', 'mp2', 'wp3'), bark: APPLE_BARK, twig: TWIG, fruit: R4('e6', 'e6', 'e7', 'e7') },
        peak: { folA: R4('tm2', 'e9', 'e9', 'e8'), folB: R4('kelp', 'tm2', 'tm3', 'e9'), bark: APPLE_BARK, twig: TWIG, fruit: R4('e5', 'e6', 'e6', 'e7') },
        fall: { folA: R4('wood', 'e9', 'e9', 'e8'), folB: R4('tar', 'wood', 'e9', 'e9'), bark: APPLE_BARK, twig: TWIG, fruit: R4('e5', 'e6', 'e6', 'e7') },
      },
      fruit: true, berries: true, fallThin: 0.30,
      year: [['bare', 0], ['leafout', 13], ['blossom', 24], ['summer', 32], ['fruit', 52], ['peak', 64], ['fall', 72], ['bare', 80]], turnDays: 6, stagger: 4,
      grow: {
        yard: { form: 'broadleaf', h: 1.08, w: 1.06, d: 1.0, clear: 0.37, lead: 0.80, wob: 0.02, profile: 'oval', depth: 1.15, hug: 0, fill: 0.2, low: 0.60, front: 1.0, sizes: [0.48, 0.42, 0.42, 0.38, 0.36, 0.33, 0.30, 0.28, 0.26, 0.25], sep: 0.96, belly: 1.6, flat: 0.64, stretch: 1.25, rise: 42, arch: 0.25, crook: 0.10, limb: 1.1, roots: { n: 6, reach: 1.35, rise: 1.6 },
          v: [{ fork: -0.6, clear: 0.35 }, { twin: true, h: 0.90, w: 1.06, heavy: 0.15, clear: 0.42 }] } } },
    // SUGAR MAPLE: the planted lane tree. A dense egg of a crown on a straight trunk, orange and gold in autumn: never the
    // red maple's reds.
    { key: 'SugarMaple', name: 'Sugar Maple', latin: 'Acer saccharum', form: 'egg', evergreen: false,
      real: 22, crown: 11, dbh: 0.75, wind: [0.038, 2.8], grain: 'maple', sigma: 0.060,
      ramps: {
        bare: { folA: R4('t0', 'kelp', 'mp2', 'tm3'), folB: R4('t0', 'kelp', 'mp2', 'tm3'), bark: SUGAR_BARK, twig: TWIG },
        leafout: { folA: R4('kelp', 'mp2', 'tm3', 'tm3'), folB: R4('kelp', 'mp2', 'mp3', 'tm3'), bark: SUGAR_BARK, twig: TWIG },
        summer: { folA: R4('t0', 'kelp', 'mp2', 'tm3'), folB: R4('t0', 'kelp', 'mp2', 'tm3'), bark: SUGAR_BARK, twig: TWIG },
        peak: { folA: R4('or1', 'or2', 'e7', 'e8'), folB: R4('or1', 'e9', 'e7', 'e7'), bark: SUGAR_BARK, twig: TWIG },
        fall: { folA: R4('or1', 'or2', 'e7', 'e8'), folB: R4('bk2', 'or1', 'or2', 'e7'), bark: SUGAR_BARK, twig: TWIG },
      },
      year: [['bare', 0], ['leafout', 15], ['summer', 23], ['peak', 62], ['fall', 71], ['bare', 78]], turnDays: 7, stagger: 5,
      grow: {
        yard: { form: 'broadleaf', h: 0.80, w: 1.06, d: 1.35, clear: 0.20, lead: 0.72, front: 0.7, wob: 0.008, profile: 'egg', depth: 0.85, hug: 0.8, fill: 0.7, low: 0.88, sizes: [0.36, 0.34, 0.33, 0.31, 0.30, 0.29, 0.27, 0.26, 0.24, 0.23, 0.21, 0.20, 0.19, 0.17, 0.16, 0.15, 0.14, 0.13, 0.12, 0.12], sep: 0.82, belly: 1.8, flat: 0.72, stretch: 1.20, rise: 34, arch: 0.10, crook: 0.05, limb: 1.1, roots: { n: 7, reach: 1.15, rise: 1.4, big: true },
          v: [{}, { fork: 0.8, h: 0.92, w: 0.98, heavy: 0.12, clear: 0.185 }] },
        mature: { form: 'broadleaf', grain: 'mapleWood', h: 1.02, w: 0.70, d: 0.86, clear: 0.51, lead: 0.86, wob: 0.006, profile: 'egg', depth: 0.8, hug: 0.6, fill: 0.6, low: 0.80, sizes: [0.48, 0.45, 0.42, 0.40, 0.38, 0.35, 0.32, 0.29, 0.26, 0.24, 0.21, 0.19, 0.17, 0.16], sep: 0.82, belly: 1.8, flat: 0.72, stretch: 1.20, rise: 42, arch: 0.40, crook: 0.05, limb: 1, roots: { n: 5, reach: 1.05, rise: 1.6 },
          v: [{}, { fork: 0.7, h: 0.95, w: 1.08 }, { gap: { at: [0, 0.6] }, heavy: 0.18, h: 1.03, lost: 0.8, clear: 0.54 }, { broken: true, h: 0.99, dead: 2, clear: 0.46 }] } } },
    { key: 'WhiteSpruce', name: 'White Spruce', latin: 'Picea glauca', form: 'spire', evergreen: true,
      real: 19, crown: 6.2, dbh: 0.50, wind: [0.040, 2.2], grain: 'spruce', sigma: 0.075,
      ramps: ev(R4('t0', 'kelp', 'ws2', 'ws3'), R4('kelp', 'ws2', 'ws3', 'ws3')),
      year: [['summer', 0], ['flush', 23], ['summer', 39]], turnDays: 4, stagger: 3,
      grow: {
        mature: { form: 'conifer', h: 1.05, w: 0.92, d: 0.95, skirt: 0.30, taper: 0.66, top: 'spire', gap: 4.6, uneven: 0.36, hole: 0.05, droop: 0.30, tip: 0.12, pad: 0.40, minPad: 5, maxPad: 13, flatb: 0.55, low: 0.70, wob: 0.006, dead: 9, roots: { n: 5, reach: 1.0, rise: 1.5 },
          v: [{}, { fork: 0.74, h: 0.95, skirt: 0.40 }, { gap: { at: [0, 0.4] }, h: 1.04, w: 1.1, skirt: 0.28 }, { broken: true, h: 0.98, w: 1.05 }] },
        yard: { form: 'conifer', h: 0.86, w: 1.12, d: 1.15, skirt: 0.06, taper: 0.62, top: 'spire', gap: 4.4, uneven: 0.24, hole: 0.02, droop: 0.26, tip: 0.16, pad: 0.40, minPad: 5, maxPad: 14, flatb: 0.55, low: 0.94, wob: 0.004, dead: 0, roots: { n: 6, reach: 1.0, rise: 1.3 },
          v: [{}, { h: 0.86, w: 1.14, fork: 0.66, heavy: 0.10, skirt: 0.09 }] },
        coast: { form: 'conifer', h: 0.52, w: 1.0, d: 0.85, skirt: 0.16, taper: 0.55, top: 'spire', gap: 3.6, uneven: 0.42, hole: 0.06, droop: 0.22, tip: 0.10, pad: 0.46, minPad: 5, maxPad: 11, flatb: 0.55, low: 0.85, wob: 0.010, dead: 2, roots: { n: 5, reach: 1.0, rise: 1.4 }, sweep: { bend: 0.26, pow: 1.4, wind: 0.35, lee: 1.35, shear: 0.3, lift: 0.05, crop: 0.2 },
          v: [{}, { h: 0.78, w: 1.15, skirt: 0.30, dead: 7, bend: 1.3 }, { h: 1.16, w: 0.92, skirt: 0.40, dead: 10, bend: 0.55, gap: { at: [-1, 0.45] } }] } } },
    // ---- DEAD WOOD: no season, no leaves. Its own keys, one per piece kind, so each kind keeps a small cell of its own
    { key: 'DeadSpruce', name: 'Dead spruce (standing)', latin: 'Picea, dead', form: 'dead', evergreen: true, dead: true, paleBark: true,
      real: 18, crown: 4.6, dbh: 0.48, wind: [0.010, 0.4],
      ramps: { bare: { folA: MOSS, folB: CUT_OLD, bark: DEAD_BARK, twig: DEAD_TWIG } }, year: [['bare', 0]], turnDays: 1, stagger: 0,
      grow: { dead: { form: 'snag', h: 1, w: 1, d: 1, skirt: 0.20, gap: 5.4, taper: 0.7, wob: 0.008, roots: { n: 5, reach: 1.1, rise: 1.5 },
        v: [{}, { h: 0.86, lean: 0.07, bare: 0.45, sparse: true }] } } },
    // THE REST OF THE DEAD WOOD: one-off pieces (pieces), each with its shape on the ground (footprintOf). What lies down is
    // `lying`: its shadow is not a standing tree's. folA = moss, folB = a cut or broken face, in every one.
    { key: 'BrokenTrunk', name: 'Broken-topped trunk', latin: 'Picea, dead', form: 'dead', evergreen: true, dead: true, paleBark: true, pieces: true,
      real: 19, crown: 4.2, dbh: 0.66, wind: [0.004, 0.2], ramps: { bare: { folA: MOSS, folB: CUT_OLD, bark: DEAD_BARK, twig: DEAD_TWIG } }, year: [['bare', 0]], turnDays: 1, stagger: 0,
      grow: { dead: { form: 'snag', h: 1, w: 0.8, d: 1, skirt: 0.13, gap: 11, taper: 0.7, wob: 0.006, moss: 0.10, roots: { n: 6, reach: 1.15, rise: 1.6 }, v: [{ broken: 0.42, lean: 0.03, bare: 0.4 }] } } },
    { key: 'StumpFresh', name: 'Stump, fresh cut', latin: 'Picea', form: 'dead', evergreen: true, dead: true, pieces: true,
      real: 0.6, crown: 1, dbh: 0.72, wind: [0, 0], ramps: { bare: { folA: MOSS, folB: CUT_NEW, bark: BARK, twig: DEAD_TWIG } }, year: [['bare', 0]], turnDays: 1, stagger: 0,
      grow: { dead: { form: 'stump', h: 1, w: 1, d: 1, tall: 1.55, roots: { n: 7, reach: 1.0, rise: 1.0, big: true }, v: [{}] } } },
    { key: 'StumpOld', name: 'Stump, old', latin: 'Picea, dead', form: 'dead', evergreen: true, dead: true, paleBark: true, pieces: true,
      real: 0.9, crown: 1, dbh: 0.86, wind: [0, 0], ramps: { bare: { folA: MOSS, folB: CUT_OLD, bark: DEAD_BARK, twig: DEAD_TWIG } }, year: [['bare', 0]], turnDays: 1, stagger: 0,
      grow: { dead: { form: 'stump', h: 1, w: 1, d: 1, tall: 1.30, hollow: true, moss: 0.16, roots: { n: 6, reach: 0.95, rise: 0.62 }, v: [{}] } } },
    { key: 'FallenTrunk', name: 'Fallen trunk', latin: 'Picea, dead', form: 'dead', evergreen: true, dead: true, paleBark: true, pieces: true, lying: true,
      real: 12, crown: 1, dbh: 0.60, wind: [0, 0], ramps: { bare: { folA: MOSS, folB: CUT_OLD, bark: DEAD_BARK, twig: DEAD_TWIG } }, year: [['bare', 0]], turnDays: 1, stagger: 0,
      grow: { dead: { form: 'log', h: 1, w: 1, d: 1, v: [{ turn: 13, stubs: 9, moss: 0.10 }, { turn: 38, h: 0.76, stubs: 4, moss: 0.30, sunk: 0.45, sawn: true }] } } },
    { key: 'RootPlate', name: 'Upturned root plate', latin: 'Picea', form: 'dead', evergreen: true, dead: true, pieces: true, lying: true,
      real: 9, crown: 3.9, dbh: 0.58, wind: [0, 0], ramps: { bare: { folA: MOSS, folB: SOIL, bark: BARK, twig: DEAD_TWIG } }, year: [['bare', 0]], turnDays: 1, stagger: 0,
      grow: { dead: { form: 'plate', h: 1, w: 1, d: 1, v: [{ turn: 54, stubs: 6, moss: 0.10 }] } } },
  ];
  const LEAFINFO = {
    RedMaple:  { tone: 0.22, bark: 'plate', conifer: false },
    WhiteSpruce: { tone: 0.10, bark: 'scale', conifer: true },
    WhiteBirch: { tone: 0.20, bark: 'paper', conifer: false }, RedOak: { tone: 0.24, bark: 'furrow', conifer: false }, TremblingAspen: { tone: 0.20, bark: 'smooth', conifer: false },
    AppleTree: { tone: 0.30, bark: 'scaly', conifer: false }, MountainAsh: { tone: 0.24, bark: 'smooth', conifer: false }, SugarMaple: { tone: 0.22, bark: 'furrow', conifer: false },
    RedSpruce: { tone: 0.10, bark: 'scale', conifer: true }, BlackSpruce: { tone: 0.10, bark: 'scale', conifer: true }, BalsamFir: { tone: 0.09, bark: 'smooth', conifer: true },
    WhitePine: { tone: 0.12, bark: 'seam', conifer: true }, WhiteCedar: { tone: 0.11, bark: 'shred', conifer: true }, Tamarack: { tone: 0.13, bark: 'plate', conifer: true },
    DeadSpruce: { tone: 0, bark: 'check', conifer: true },
    BrokenTrunk: { tone: 0, bark: 'check', conifer: true }, StumpFresh: { tone: 0, bark: 'scale', conifer: true }, StumpOld: { tone: 0, bark: 'check', conifer: true }, FallenTrunk: { tone: 0, bark: 'check', conifer: true }, RootPlate: { tone: 0, bark: 'scale', conifer: true },
  };
  const HABITS = ['mature', 'yard', 'coast', 'dead'];
  const byKey = {}; SPECIES.forEach(s => { byKey[s.key] = s; s.worldH = s.real * M2PX; s.states = Object.keys(s.ramps); s.shapes = s.dead ? ['bare'] : s.evergreen ? ['full'] : SHAPES.slice(); s.habits = Object.keys(s.grow); s.conifer = !s.dead && Object.values(s.grow).some(g => g.form === 'conifer'); });
  const need = (key) => { const sp = byKey[key]; if (!sp) throw new Error('TreeRig7: unknown species key "' + key + '" (pass 7 draws ' + SPECIES.map(s => s.key).join(', ') + ')'); return sp; };
  const matKeysOf = (key) => need(key).fruit ? MAT_ALL : MAT_KEYS;   // the ramp table's columns for this species
  // o.habit picks the way of growing; o.stage may name a habit too ('mature' always does); a younger stage is the first habit, smaller
  const habitOf = (sp, o) => { o = o || {}; let h = o.habit || (sp.grow[o.stage] ? o.stage : null) || (sp.grow.mature ? 'mature' : sp.habits[0]); if (!sp.grow[h]) throw new Error('TreeRig7: ' + sp.key + ' does not grow as "' + h + '" (' + sp.habits.join(', ') + ')'); return h; };
  const sizeOf = (o) => { o = o || {}; if (o.size != null) return +o.size; const st = o.stage || 'mature'; if (HABITS.indexOf(st) >= 0) return 1; if (!(st in STAGES)) throw new Error('TreeRig7: unknown stage "' + st + '"'); return STAGES[st]; };
  const variantsOf = (key, habit) => need(key).grow[habit || need(key).habits[0]].v.length;

  // PEAK COLOUR PER TREE: a broadleaf has its own peak and fall ramps (variant 0) and up to two more (sp.peaks); a tree
  // picks one by its own number u (the same 0-1 number that staggers its year), so a hillside turns in several reds,
  // oranges, golds or browns. peakOf(key, u) is the pick; the ramp table carries every variant as its own row.
  const peakOf = (key, u) => { const n = 1 + ((need(key).peaks || []).length); return u == null ? 0 : Math.min(n - 1, Math.floor((((u * 4.618) % 1) + 1) % 1 * n)); };
  function rampOf(key, state, u) {
    const sp = need(key), r0 = sp.ramps[state]; if (!r0) throw new Error('TreeRig7: ' + key + ' has no state "' + state + '"');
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
  const len3 = (a) => Math.hypot(a[0], a[1], a[2]);
  const mix3 = (a, b, t) => [lerp(a[0], b[0], t), lerp(a[1], b[1], t), lerp(a[2], b[2], t)];
  const smooth = (e0, e1, x) => { const t = clamp((x - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t); };

  // a limb: quadratic bezier a-c-b, radius r0 -> r1, wind group g (limbs of one group sway on one phase)
  function limb(T, a, c, b, r0, r1, mat, g, level) { const L = { a, c, b, r0, r1, mat, g, level: level || 0, idx: T.limbs.length }; T.limbs.push(L); return L; }
  // a leaf mass: ellipsoids sharing one id. c centre, r [rx, ry, rz], lobes [{o offset, r}]
  function clump(T, c, r, g, lobes, o) {
    const m = T.clumps.length, C = Object.assign({ c, r, yaw: 0, mat: m % 3 === 1 ? MAT.FOL_B : MAT.FOL_A, g, lobes: lobes || [], m, idx: m }, o || {});
    T.clumps.push(C); return C;
  }

  // ==== GROWTH ===================================================================================
  // Pass 7 grows its own trees. A tree is a STEM (one path, or two where it forks), ROOTS that grip the ground, and a
  // crown: on a broadleaf the leaf masses are set first, big ones before small, inside the habit's crown shape, and a
  // limb then grows to each from the nearest wood it could have come from (so limbs fork, thicken where they carry more,
  // and can be followed to their leaves); on a conifer boughs climb the stem in a loose spiral, each its own length.
  // A drawing's own story (EVENTS: a forked leader, a lost limb, a broken top, a heavy side, a twin trunk, a gap where a
  // neighbour stood) changes how it grows, never adds noise on top. Everything comes from one seeded stream per drawing.
  const MIN_LOBE = 5;                              // the smallest leaf lobe, px of radius (pass 4's: a 10 px mass)
  const FLARE_REACH = 1.15;                        // the bole's own flare dies out over this many trunk radii

  // STEM: a path from `a` to `b`, bowed and a little sinuous. Returns its nodes; its limbs are level 0 (bark, no sway).
  function stem(T, rng, o) {
    const L = len3(sub(o.b, o.a)), n = Math.max(4, Math.round(L / 20)), ts = [0], ground = !!o.ground, r0 = o.r0;
    if (ground) for (const k of [0.7, 1.5, 2.6, 4.2]) if (k * r0 < L * 0.3) ts.push(k * r0 / L);
    for (let i = 1; i <= n; i++) { const t = i / n; if (t > ts[ts.length - 1] + 0.4 / n) ts.push(t); }
    ts[ts.length - 1] = 1;
    const ph = rng() * 6.2832, ph2 = rng() * 6.2832, wob = (o.wob || 0) * L, bow = o.bow || [0, 0], pw = o.pow || 0.85, nodes = [];
    for (const t of ts) {
      const e = o.ease ? Math.pow(t, o.ease) : t, p = [lerp(o.a[0], o.b[0], e), lerp(o.a[1], o.b[1], e), lerp(o.a[2], o.b[2], t)], s = Math.sin(Math.PI * t), k = smooth(0, 0.25, t) * smooth(1.05, 0.8, t);
      p[0] += bow[0] * s + wob * k * Math.sin(t * 7.5 + ph); p[1] += bow[1] * s + wob * 0.6 * k * Math.sin(t * 6.1 + ph2);
      let r = o.r1 + (r0 - o.r1) * Math.pow(1 - t, pw); if (ground) r *= 1 + (o.flare == null ? 0.35 : o.flare) * Math.exp(-(p[2] - o.a[2]) / (r0 * FLARE_REACH));
      nodes.push({ p, r, stem: true, g: 0, t, kids: [] });
    }
    for (let i = 1; i < nodes.length; i++) {
      const A = nodes[i - 1], B = nodes[i], Z = nodes[i + 1] || B, Y = nodes[i - 2] || A;   // the control point carries the bend, so the segments join smoothly
      const c = mul(add(A.p, B.p), 0.5), bend = mul(sub(sub(B.p, A.p), mul(sub(Z.p, Y.p), 1 / 3)), 0.12);
      limb(T, A.p, add(c, bend), B.p, A.r, B.r, MAT.BARK, 0, 0);
    }
    return nodes;
  }
  // ROOTS: buttresses that leave the bole above the ground, sweep out and go under it, uneven in length, height and
  // spacing, so the foot is a grip and not a cut end. `big` of them run on as visible roots (an old yard tree).
  function roots(T, rng, foot, r0, o) {
    const n = o.n, a0 = rng() * 6.2832; let side = [];
    for (let i = 0; i < n; i++) {
      let a = a0 + (i + (rng() - 0.5) * 0.7) / n * 6.2832;
      if (Math.sin(a) < -0.55) a = -a;                                                   // a root behind the bole is never seen: it comes round to the front
      side.push(a); }
    // a tree grips to both sides: at least one root runs well left and one well right
    let iL = 0, iR = 0; side.forEach((a, i) => { if (Math.cos(a) < Math.cos(side[iL])) iL = i; if (Math.cos(a) > Math.cos(side[iR])) iR = i; });
    side[iL] = Math.PI + (rng() - 0.45) * 0.5; side[iR] = -(rng() - 0.45) * 0.5;
    side.forEach((a, i) => {
      const main = i === iL || i === iR, big = o.big && (main || i % 3 === 0), reach = r0 * (1 + (main ? 1 : 0.75) * o.reach * (0.7 + rng() * 0.6) * (big ? 1.3 : 1)), h = r0 * o.rise * (0.7 + rng() * 0.6) * (big ? 1.15 : 1);
      const ca = Math.cos(a), sa = Math.sin(a) * 0.8, kink = (rng() - 0.5) * 0.9, cb = Math.cos(a + kink), sb = Math.sin(a + kink) * 0.8;
      const A = [foot[0] + ca * r0 * 0.40, foot[1] + sa * r0 * 0.40, h], M = [foot[0] + ca * reach * 0.66, foot[1] + sa * reach * 0.66, r0 * 0.10], B = [foot[0] + cb * reach, foot[1] + sb * reach, -r0 * 0.22];
      const rA = r0 * (big ? 0.60 : 0.50), rM = Math.max(1.5, r0 * (big ? 0.36 : 0.28)), rB = Math.max(1, r0 * 0.16);
      limb(T, A, [foot[0] + ca * reach * 0.42, foot[1] + sa * reach * 0.42, r0 * 0.30], M, rA, rM, MAT.BARK, 0, 0).root = true;
      limb(T, M, [M[0] * 0.45 + B[0] * 0.55, M[1] * 0.45 + B[1] * 0.55, r0 * 0.06], B, rM, rB, MAT.BARK, 0, 0).root = true;
    });
  }

  // A PUFF: one leaf mass. A core and lobes on its upper dome and sides, no two alike, wider along its limb than across
  // it and flat underneath, so it reads as leaves on a branch and not as a ball.
  function puff(T, rng, c, R, o) {
    const fl = o.flat * (0.86 + rng() * 0.30), st = o.stretch * (0.90 + rng() * 0.20), hx = Math.abs(o.ax[0]), hy = Math.abs(o.ax[1]), sx = 1 + (st - 1) * hx, sy = 1 + (st - 1) * hy;
    const n = R > 34 ? 10 : R > 25 ? 8 : R > 17 ? 6 : R > 11 ? 4 : 3, a0 = rng() * 6.2832, lobes = [];
    for (let i = 0; i < n; i++) {
      const a = a0 + i * 2.39996 + (rng() - 0.5) * 0.8, el = (i % 3 === 0 ? 0.75 : i % 3 === 1 ? 0.25 : -0.12) + (rng() - 0.5) * 0.35, ce = Math.cos(el);
      const r = Math.max(MIN_LOBE, R * (0.30 + rng() * 0.26) * (el < 0 ? 0.85 : 1)), q = R * (0.60 + rng() * 0.22);
      lobes.push({ o: [Math.cos(a) * ce * q * sx, Math.sin(a) * ce * q * sy * 0.9, Math.sin(el) * q * fl * 1.05], r: [r * (1 + (sx - 1) * 0.5), r * 0.95, Math.max(MIN_LOBE * 0.8, r * Math.min(1, fl * 1.15))] });
    }
    return clump(T, c, [Math.max(MIN_LOBE, R * 0.78 * sx), Math.max(MIN_LOBE, R * 0.74 * sy), Math.max(MIN_LOBE, R * 0.70 * fl)], o.g, lobes, { R });
  }

  // the crown's outline from its bottom (0) to its top (1): how far out it reaches, 0-1
  const PROFILE = {
    round: (h) => h < 0.42 ? lerp(0.66, 1, smooth(0, 0.42, h)) : Math.sqrt(Math.max(0.05, 1 - Math.pow((h - 0.42) / 0.62, 2))),
    broad: (h) => h < 0.35 ? lerp(0.80, 1, smooth(0, 0.35, h)) : Math.pow(Math.max(0.03, 1 - Math.pow((h - 0.35) / 0.68, 2.6)), 0.55),
    oval: (h) => h < 0.36 ? lerp(0.55, 1, smooth(0, 0.36, h)) : Math.pow(Math.max(0.03, 1 - Math.pow((h - 0.36) / 0.70, 1.7)), 0.75),
    egg: (h) => h < 0.30 ? lerp(0.70, 1, smooth(0, 0.30, h)) : Math.pow(Math.max(0.02, 1 - Math.pow((h - 0.30) / 0.72, 1.55)), 0.70),
    vase: (h) => h < 0.62 ? lerp(0.42, 1, smooth(0, 0.62, h)) : Math.sqrt(Math.max(0.05, 1 - Math.pow((h - 0.62) / 0.45, 2))),
  };

  function newTree(sp, habit, size, variant) {
    const F = sp.grow[habit], ev = F.v[variant], hk = ev.h || 1, wk = ev.w || 1;
    const H = Math.max(sp.pieces ? 1 : 26, sp.worldH * F.h * hk * size), R = Math.max(9, sp.crown * F.w * wk * M2PX / 2 * size), r0 = Math.max(1.3, sp.dbh * F.d * (ev.d || 1) * M2PX / 2 * Math.pow(size, 1.3));
    return { sp, key: sp.key, habit, F, ev, size, variant, H, R, cw: R * 2, trunkR: r0, limbs: [], clumps: [], masses: [], discs: [], rng: rngOf(hashKey(sp.key + '|' + habit) + variant * 7717 + Math.round(size * 997)) };
  }

  // ---- BROADLEAF --------------------------------------------------------------------------------------
  // F: h, w, d (shares of the species' true height, crown and trunk), clear (bare trunk, share of the height), lead (how
  // far up the stem stays one stem), profile, sizes (leaf masses, shares of the crown's half width, big first), sep (how
  // far apart they sit: 1 = just touching), flat, stretch, depth (crown depth over its width), rise (the least angle a
  // limb climbs at, degrees), arch (> 0 leaves steep and spreads, < 0 leaves flat and turns up), crook, heart, limb.
  const SNAP_PX = 5;                                     // a broken top stands this far out of the leaves, on screen, so it reads as snapped and not as a hole
  function broadleaf(T) {
    const { F, ev, rng, H, R, trunkR: r0 } = T, side = ev.side || (rng() < 0.5 ? -1 : 1);
    const lean = (ev.lean == null ? (rng() - 0.5) * 0.05 : ev.lean) * H, zc = H * (ev.clear || F.clear), zt = H * (ev.broken ? 0.84 : 1), stems = [], leaders = [];
    // the stem, or stems
    const bend = [(rng() - 0.5) * 0.03 * H, 0], tip = (dx, k) => [lean + dx, 0, zc + (zt - zc) * k];
    if (ev.twin) {
      const d = R * 0.34, f = r0 * 0.75;
      for (const s of [-1, 1]) { const top = tip(s * d, s === side ? F.lead : F.lead * 0.88), S = stem(T, rng, { a: [s * f, s * 1.5, 0], b: top, r0: r0 * (s === side ? 0.80 : 0.68), r1: r0 * 0.26, bow: [s * d * 0.22, 0], wob: F.wob, ground: true }); stems.push(S); leaders.push({ dx: s * d * 1.15, k: s === side ? 1 : 0.86 }); }
    } else if (ev.fork) {
      const zf = lerp(zc * 0.72, zc * 1.12, ev.fork === true ? 0.5 : ev.fork), F0 = [lean * zf / H, 0, zf], S0 = stem(T, rng, { a: [0, 0, 0], b: F0, r0, r1: r0 * 0.84, wob: F.wob * 0.5, bow: bend, ground: true, pow: 1 }); stems.push(S0);
      for (const s of [-1, 1]) { const d = R * (s === side ? 0.26 : 0.40), top = tip(s * d, s === side ? F.lead : F.lead * 0.8); stems.push(stem(T, rng, { a: S0[S0.length - 1].p, b: top, r0: r0 * (s === side ? 0.68 : 0.56), r1: r0 * 0.24, bow: [s * d * 0.30, 0], wob: F.wob })); leaders.push({ dx: s * d * 1.2, k: s === side ? 1 : 0.84 }); }
    } else { stems.push(stem(T, rng, { a: [0, 0, 0], b: tip(0, F.lead), r0, r1: r0 * 0.30, wob: F.wob, bow: bend, ground: true })); leaders.push({ dx: 0, k: 1 }); }
    if (ev.twin) for (const s of [-1, 1]) roots(T, rng, [s * r0 * 0.75, s * 1.5, 0], r0 * 0.75, Object.assign({}, F.roots, { n: Math.max(3, F.roots.n - 2) })); else roots(T, rng, [0, 0, 0], r0, F.roots);
    // the leaf masses: big first, each at the place (of 60 tried) that best sits against those already there
    const prof = PROFILE[F.profile], dep = F.depth, cr = zt - zc, put = [], gaps = ev.gap ? [].concat(ev.gap) : [], multi = leaders.length > 1;
    const sizes = F.sizes.slice(0, ev.n || F.sizes.length).map(s => Math.max(MIN_LOBE * 1.7, s * R)), Rx = (sx) => R * (multi ? 0.78 : 1) * (1 + (ev.heavy || 0) * (sx * side > 0 ? 1 : -1));
    const axisAt = (z, ld) => { const t = clamp((z - zc * 0.8) / (zt - zc * 0.8), 0, 1); return lean * z / H + ld.dx * t; };
    const inGap = (x, h) => gaps.some(g => Math.sign(x) === (g.side || 1) * side && h > g.at[0] && h < g.at[1] && Math.abs(x) > (g.in == null ? 0.25 : g.in) * R);
    // a place for a mass of radius Rm: h up the crown, a round it, rho out from its axis. One toward the viewer is lifted so
    // it stays over the crown's own bottom line on screen (F.hug), and the limbs under the crown can be seen
    const cand = (Rm, ld, h, a, rho) => { const top = zc + cr * ld.k, ca = Math.cos(a), sa = Math.sin(a); let y = sa * R * dep * rho * 0.8; const z0 = zc + Rm * F.flat * 0.9 + Math.max(0, y) * SE / CE * F.hug, z1 = top - Rm * F.flat * 0.75, z = lerp(z0, Math.max(z0, z1), h), hh = clamp((z - zc) / (top - zc), 0, 1), re = Math.max(0, prof(hh) * Rx(ca) - Rm * 0.80) * rho; y = sa * re * dep; return { x: axisAt(z, ld) + ca * re, y, z, h: hh }; };
    const VZ = 0.82 / F.flat;                                  // masses are flat, so they may sit closer one over another than side by side
    const near = (p, Rm) => { let d = 9; for (const q of put) d = Math.min(d, Math.hypot(p.x - q.x, (p.z - q.z) * VZ, (p.y - q.y) * 0.62) / (Rm + q.R)); return d; };
    const apart = (p, Rm) => { let d = 9; for (const q of put) d = Math.min(d, Math.hypot(p.x - q.x, ((p.y - q.y) * SE - (p.z - q.z) * CE) * 1.35) / (Rm + q.R)); return d; };   // how far a mass stands off the others on screen
    sizes.forEach((Rm, i) => {
      let best = null; const ld = leaders[i % leaders.length];
      if (i < leaders.length) { const a = rng() * 6.28; best = Object.assign(cand(Rm, ld, 1, ev.broken ? 1.57 : a, ev.broken ? 0.6 : 0.35), { R: Rm }); }                                   // each leader carries a top
      else if (i < leaders.length + 2 && !multi) { const s = i % 2 ? side : -side; for (let q = 0; q < 12; q++) { const p = cand(Rm, ld, 0.10 + rng() * 0.45, s > 0 ? (rng() - 0.35) * 0.9 : Math.PI + (rng() - 0.35) * 0.9, 1); if (inGap(p.x, p.h)) continue; const e = Math.abs(near(p, Rm) - F.sep); if (!best || e < best.e) best = Object.assign(p, { R: Rm, e }); } }   // then both flanks
      else if (F.front && i === (sizes.length >> 1)) for (let q = 0; q < 16; q++) { const p = cand(Rm, ld, rng() * 0.14, 1.57 + (rng() - 0.5) * 1.2, F.front * (0.5 + 0.5 * rng())), e = Math.abs(apart(p, Rm) - 0.62); if (!best || e < best.e) best = Object.assign(p, { R: Rm, e }); }   // one low bough comes toward the viewer, over the fork, and still belongs to the crown
      if (!best) for (let q = 0; q < 60; q++) {
        const p = cand(Rm, leaders[q % leaders.length], rng(), rng() * 6.2832, lerp(1, 0.25 + 0.75 * Math.sqrt(rng()), F.fill == null ? 0.6 : F.fill)); if (inGap(p.x, p.h)) continue;
        const d = near(p, Rm), e = Math.abs(d - F.sep) * (d < F.sep ? 2.2 : 1) + (p.y < -0.25 * R * dep ? 0.30 : 0) + F.belly * Math.max(0, 0.45 - p.h) * (0.4 + 2 * Rm / R) * (Math.abs(p.x) < 0.4 * R ? 1.5 : 0.8) + (p.h < 0.45 ? 4 * Math.max(0, apart(p, Rm) - (F.apart || 0.85)) : 0) + rng() * 0.06;   // the lowest masses belong to the crown: none hangs off by itself
        if (!best || e < best.e) best = Object.assign(p, { R: Rm, e });
      }
      if (best) put.push(best);
    });
    // LIMBS: from the inside out, each mass takes a limb from the wood that could best have grown to it
    const nodes = [].concat(...stems), RISE = F.rise * D2R, zLow = zc * (F.low == null ? 0.90 : F.low), taken = [], tipAll = [];
    const order = put.map((p, i) => i).sort((a, b) => Math.hypot(put[a].x - axisAt(put[a].z, leaders[0]), put[a].y) + put[a].z * 0.15 - Math.hypot(put[b].x - axisAt(put[b].z, leaders[0]), put[b].y) - put[b].z * 0.15 || a - b);
    let G = 1;
    for (const i of order) {
      const M = put[i], P = [M.x, M.y, M.z - M.R * F.flat * 0.18]; let best = null;
      for (const N of nodes) {
        if (N.p[2] < zLow || N.p[2] > P[2] + 6) continue; const v = sub(P, N.p), hd = Math.hypot(v[0], v[1]), L = len3(v), el = Math.atan2(v[2], hd);
        let c = L * (N.stem ? 1 : 0.82); if (el < RISE) c += (RISE - el) * L * 1.3;
        if (N.stem) for (const z of taken) { const dz = Math.abs(z - N.p[2]); if (dz < 14) c += (14 - dz) * 2.2; }                      // two limbs never leave the stem at one point
        else { const u = N.dir, cs = (u[0] * v[0] + u[1] * v[1] + u[2] * v[2]) / (L || 1), hN = Math.hypot(N.p[0] - axisAt(N.p[2], leaders[0]), N.p[1]), hP = Math.hypot(P[0] - axisAt(P[2], leaders[0]), P[1]);
          if (cs < 0.80) c += (0.80 - cs) * L * 1.9; if (hN > 0.75 * hP) c += (hN - 0.75 * hP) * 1.6; if (!N.kids.length) c += 8; if (N.kids.length > 1) c += 18; }   // a limb runs on outward: it forks off wood nearer the stem, never doubles back or stands up off a level limb's end
        if (!best || c < best.c) best = { N, c, v, L, hd };
      }
      if (!best) { const N = nodes.filter(q => q.stem).reduce((A, B) => Math.abs(B.p[2] - P[2] * 0.8) < Math.abs(A.p[2] - P[2] * 0.8) ? B : A), v = sub(P, N.p); best = { N, v, L: len3(v), hd: Math.hypot(v[0], v[1]) }; }
      const N = best.N, v = best.v, L = best.L, g = N.stem ? G++ : N.g; if (N.stem) taken.push(N.p[2]);
      const lt = L > 1 ? norm3([-v[1], v[0], 0]) : [1, 0, 0], ck = (rng() - 0.5) * 2 * F.crook * L, C = [N.p[0] + v[0] * (0.5 - F.arch * 0.35) + lt[0] * ck, N.p[1] + v[1] * (0.5 - F.arch * 0.35) + lt[1] * ck, N.p[2] + v[2] * (0.5 + F.arch * 0.35)];
      const K = clamp(Math.round(L / 15), 1, 8), ph = rng() * 6.28, wv = F.crook * Math.min(L, 80) * 0.42; let prev = N; const path = [];
      for (let k = 1; k <= K; k++) { const t = k / K, p = bez(N.p, C, P, t), w = k < K ? wv * Math.sin(k * 2.1 + ph) : 0, q = { p: [p[0] + lt[0] * w, p[1] + lt[1] * w, p[2] + w * 0.5], stem: false, g, kids: [], parent: prev, dir: norm3(sub(P, prev.p)), carry: 0 }; prev.kids.push(q); nodes.push(q); path.push(q); prev = q; }
      prev.carry = 0.75 + M.R * 0.012; M.g = g; M.dir = norm3([v[0], v[1], 0]);
      // the mass, and the smaller limbs that hold it out: one to each of its larger lobes, off the limb's last lengths
      const Cm = puff(T, rng, [M.x, M.y, M.z], M.R, { g, flat: F.flat, stretch: F.stretch, ax: M.dir });
      const arms = Cm.lobes.map(l => ({ o: l.o, r: (l.r[0] + l.r[2]) / 2, e: l.o[0] * M.dir[0] + l.o[1] * M.dir[1] })).sort((A, B) => B.r - A.r).slice(0, M.R > 34 ? 5 : M.R > 24 ? 4 : M.R > 15 ? 2 : 0);
      for (const l of arms) { const E = add(Cm.c, mul(l.o, 0.92)), from = path[clamp(path.length - (l.e > 0 ? 2 : 3), 0, path.length - 1)], d = sub(E, from.p), dl = len3(d); if (dl < 7) continue;
        const nk = dl > 26 ? 3 : 2, p2 = rng() * 6.28, sd = norm3([-d[1], d[0], 0.2]), up = F.arch >= 0 ? -0.10 : 0.10; let pv = from;
        for (let k = 1; k <= nk; k++) { const t = k / nk, w = k < nk ? dl * 0.09 * Math.sin(k * 2.4 + p2) : 0, q = { p: [from.p[0] + d[0] * t + sd[0] * w, from.p[1] + d[1] * t + sd[1] * w, from.p[2] + d[2] * t + dl * up * Math.sin(Math.PI * t) + w * 0.4], stem: false, g, kids: [], inner: true, carry: 0 }; pv.kids.push(q); pv = q; }
        pv.carry = 0.62 + l.r * 0.012; pv.r0 = true; }
    }
    // PIPE MODEL: a limb is as thick as what it carries (r^E adds up at each fork), a little thicker with length
    const E = 2.2, rad = (n) => { if (n.r) return n.r; let s = Math.pow(n.carry || 0, E); for (const k of n.kids) s += Math.pow(rad(k) + 0.05, E); return (n.r = Math.pow(s, 1 / E) + 0.17 * (F.limb || 1)); };
    for (const n of nodes) if (!n.stem) rad(n);
    const emit = (n, par, rp) => { const r = Math.min(n.r * (F.limb || 1), rp * 0.92); limb(T, par.p, mix3(par.p, n.p, 0.5), n.p, Math.min(rp, par.stem ? r * 1.35 + 0.5 : rp), r, r >= 1.05 ? MAT.BARK : MAT.TWIG, n.g, 1).inner = !!n.inner;
      const ks = n.kids.slice().sort((a, b) => b.r - a.r); for (const k of ks) emit(k, n, r); };
    for (const n of nodes) if (n.stem) for (const k of n.kids) emit(k, n, n.r * 0.85);
    if (F.heart) { const h = 0.46, z = zc + cr * h, x = axisAt(z, leaders[0]); clump(T, [x, -R * dep * 0.55, z], [R * F.heart, R * dep * 0.4, cr * F.heart * 0.62], 0, [], { heart: true }); }
    // a LOST LIMB: the stub where it tore off; a BROKEN TOP: the splintered stem standing out of the crown
    const st0 = stems[0], onStem = (z) => { let A = st0[0]; for (const n of st0) if (n.p[2] <= z) A = n; return A; };
    if (ev.lost) { const n = onStem(zc * ev.lost), s = side, r = Math.max(1.8, n.r * 0.5), b = add(n.p, [s * (n.r + 9), 3, 8]); limb(T, n.p, add(n.p, [s * (n.r + 4), 2, 1]), b, r * 1.25, r, MAT.BARK, 0, 1).stub = true; }
    if (ev.broken) { const S = stems[stems.length - 1], n = S[S.length - 1], r = Math.max(2.4, r0 * 0.42), leaves = Math.max(...T.clumps.flatMap(C => [{ o: [0, 0, 0], r: C.r }, ...C.lobes].map(l => (C.c[2] + l.o[2]) * CE - (C.c[1] + l.o[1]) * SE + Math.hypot(l.r[2] * CE, l.r[1] * SE)))), top = Math.max(zt + H * 0.035, (leaves + SNAP_PX + n.p[1] * SE) / CE), b = [n.p[0] + side * 4, n.p[1] - 4, top];
      limb(T, n.p, mix3(n.p, b, 0.5), b, Math.max(r * 1.15, n.r), r, MAT.BARK, 0, 0); for (const [dx, up, q] of [[-0.5, 7, 0.55], [0.55, 4, 0.5]]) limb(T, b, add(b, [r * dx, 0, up * 0.5]), add(b, [r * dx * 1.2, 0, up]), r * q, 0.7, MAT.BARK, 0, 0); }
    if (ev.dead) for (let k = 0; k < ev.dead; k++) deadTwig(T, rng, onStem(zc * (0.72 + 0.30 * k / ev.dead)), (k % 2 ? 1 : -1) * side, R * 0.35, 8);
    T.env = { c: [axisAt(zc + cr / 2, leaders[0]), 0, zc + cr / 2], r: [R, R * dep, cr / 2] };
  }
  // a dead twig: bare, thin, drooping a little and turned up at the tip, with a side twig or two
  function deadTwig(T, rng, n, s, reach, drop) {
    const u = rng(), L = reach * (u < 0.3 ? 0.18 + rng() * 0.2 : 0.45 + rng() * 0.75), a = [n.p[0], n.p[1], n.p[2]], dz = -drop * (rng() * 1.5 - 0.25), b = [a[0] + s * L, a[1] + (rng() - 0.3) * L * 0.6, a[2] + dz], c = [lerp(a[0], b[0], 0.5), lerp(a[1], b[1], 0.5), a[2] + (rng() * 3.5 - 0.5)];
    const g = 40 + T.limbs.length % 60, r = Math.min(1.5, n.r * 0.6); limb(T, a, c, b, r, u < 0.3 ? r * 0.8 : 0.6, MAT.TWIG, g, 1).dead = true;   // three in ten are snapped stubs
    if (L > 11) for (const t of [0.42, 0.66, 0.84]) { if (rng() < 0.4) continue; const p = bez(a, c, b, t), q = L * (0.18 + rng() * 0.22), dn = rng() < 0.75 ? -1 : 0.6; limb(T, p, add(p, [s * q * 0.5, 0, dn * q * 0.25]), add(p, [s * q * 0.8, 1, dn * q * (0.35 + rng() * 0.5)]), 0.8, 0.5, MAT.TWIG, g, 1).dead = true; }
  }

  // ---- CONIFERS ---------------------------------------------------------------------------------------
  // F adds: skirt (where the green starts, share of the height), taper (the cone's power), gap (px between boughs at the
  // skirt, true-metre based), droop, tip (how far the tip turns up), pad (a bough's thickness over its length), flatb,
  // uneven (bough length spread), hole (chance a bough is missing), top ('spire' | 'club' | 'flat'), dead (twigs below
  // the skirt), arms (bare limbs with plumes at their ends: the pine).
  function conifer(T) {
    const { F, ev, rng, H, R, trunkR: r0 } = T, side = ev.side || (rng() < 0.5 ? -1 : 1), lean = (ev.lean == null ? (rng() - 0.5) * 0.03 : ev.lean) * H, zs = H * (ev.skirt == null ? F.skirt : ev.skirt);
    const zt = H * (ev.broken ? 0.80 : 1), tops = [], stems = [];
    const main = stem(T, rng, { a: [0, 0, 0], b: [lean, 0, zt], r0, r1: ev.broken ? r0 * 0.38 : 0.7, wob: F.wob, bow: [(rng() - 0.5) * 0.02 * H, 0], ground: true, pow: 0.92, flare: 0.3 }); stems.push({ S: main, z0: 0, z1: zt, k: 1 });
    roots(T, rng, [0, 0, 0], r0, F.roots);
    const at = (S, z) => { let i = 1; while (i < S.length - 1 && S[i].p[2] < z) i++; const A = S[i - 1], B = S[i], t = clamp((z - A.p[2]) / Math.max(1e-6, B.p[2] - A.p[2]), 0, 1); return { p: mix3(A.p, B.p, t), r: lerp(A.r, B.r, t) }; };
    // a FORKED LEADER: at `fork` of the height a second leader turns up beside the first; a BROKEN TOP grows a new one from a side bough
    const second = ev.fork || (ev.broken ? 0.70 : 0);
    if (second) { const n = at(main, H * second), z1 = H * (ev.broken ? 0.95 : ev.fork2 || 0.93), dx = side * (R * 0.20 + 5); const S = stem(T, rng, { a: n.p, b: [n.p[0] + dx + lean * 0.2, 1, z1], r0: n.r * 0.72, r1: 0.7, bow: [side * 4, 0], wob: 0, ease: 0.55 }); stems.push({ S, z0: n.p[2], z1, k: ev.broken ? 0.95 : 0.8, second: true }); }
    const cone = (h) => { let r = Math.pow(Math.max(0, 1 - h), F.taper); if (F.low) r *= lerp(F.low, 1, smooth(0, 0.22, h)); if (F.top === 'club') r = Math.max(r * 0.92, 0.42 * smooth(0.70, 0.86, h) * smooth(1.05, 0.93, h) + r * 0.5); if (F.top === 'flat') r = Math.max(r, 0.5 * smooth(0.5, 0.9, h) * smooth(1.06, 0.97, h)); return r; };
    const gaps = ev.gap ? [].concat(ev.gap) : [];
    for (const st of stems) {
      const zb = st.second ? st.z0 + (st.z1 - st.z0) * 0.12 : zs, span = st.z1 - zb; let z = zb, a = rng() * 6.2832, i = 0;
      while (z < st.z1 - 3) {
        const h = (z - (st.second ? zs : zb)) / ((st.second ? Math.max(st.z1, zt) : st.z1) - (st.second ? zs : zb)), n = at(st.S, z), cw = R * cone(clamp(h, 0, 1)) * (st.second ? 0.72 : (second && z > stems[1].z0) ? 0.80 : 1);
        a += 2.39996 + (rng() - 0.5) * 0.9; let ca = Math.cos(a), sa = Math.sin(a); if (sa < -0.6) { sa = -sa * 0.8; }                       // a bough straight behind is never seen: it comes to the front
        const hv = 1 + (ev.heavy || 0) * (ca * side > 0 ? 1 : -1) * Math.abs(ca), inG = gaps.some(g => ca * (g.side || 1) * side > 0.1 && h > g.at[0] && h < g.at[1]);
        let L = cw * (1 - F.uneven * rng()) * hv * (rng() < 0.12 ? 1.14 : 1); if (sa > 0) L = Math.min(L, Math.max(4, (n.p[2] * CE - r0 * 0.9 - 3) / (sa * 0.86 * SE + 0.12)));   // a low bough toward the viewer stops short of the foot, so the skirt ends in a line over the ground and not in a tail below it
        if (st.second && ca * side < 0) L *= 0.55; if (!st.second && second && z > stems[1].z0 && ca * side > 0) L *= 0.55;
        const miss = inG || (h > 0.04 && h < 0.86 && rng() < F.hole);
        if (!miss && L > 3) bough(T, rng, n, L, ca, sa, h, ++i + (st.second ? 500 : 0)); else if (miss && rng() < 0.6) deadTwig(T, rng, n, ca < 0 ? -1 : 1, cw * 0.5, 5);
        z += Math.max(2.6, F.gap * T.size * lerp(1, 0.42, clamp(h, 0, 1)) * (0.55 + rng() * 0.9)) * (T.H / T.sp.worldH < 0.7 ? 0.85 : 1);
      }
      // the tip
      if (!(ev.broken && !st.second)) { const p = at(st.S, st.z1).p, w = F.tipW || 4.2; clump(T, [p[0], p[1] + 1, st.z1 - w * 1.4], [w, w, w * (F.top === 'club' ? 1.2 : 1.9)], 0, [{ o: [0, 0, -w * 1.9], r: [w * 1.25, w * 1.2, w * 1.3] }], { tip: true }); }
      else { const n = at(main, zt), b = add(n.p, [side * -2, 0, 7]); limb(T, n.p, mix3(n.p, b, 0.5), b, n.r, 0.9, MAT.BARK, 0, 0); }
    }
    for (let k = 0; k < (ev.dead == null ? F.dead : ev.dead); k++) { const z = zs * (1 - 0.62 * Math.pow((k + rng() * 0.8) / F.dead, 0.9)); if (z < r0 * 4) continue; deadTwig(T, rng, at(main, z), rng() < 0.5 ? 1 : -1, Math.min(34, R * 0.62) * (0.6 + 0.6 * z / zs), 9); }
    T.env = { c: [lean * 0.4, 0, (zs + zt) / 2], r: [R, R * 0.8, (zt - zs) / 2], cone: true };
  }
  // a BOUGH: a feeder from the stem, and along it pads of needles that droop by its length and turn up at the tip. It is
  // one leaf mass. Boughs toward the viewer hang lower on screen and are seen from above; those to the side are fans.
  function bough(T, rng, n, L, ca, sa, h, i) {
    const F = T.F, g = 1 + (i % 60), droop = F.droop * lerp(1, 0.25, clamp(h, 0, 1)) * (0.8 + rng() * 0.4), dy = sa * 0.86, tip = F.tip;
    const P = (u) => [n.p[0] + ca * L * u, n.p[1] + dy * L * u, n.p[2] - L * droop * Math.sin(Math.min(1, u * 0.95) * 1.5708) + L * tip * u * u];
    const w = clamp(L * F.pad * (0.85 + rng() * 0.3), F.minPad || 5, F.maxPad || 14), fb = F.flatb;
    if (L > 9 && !F.solid) { const e = P(F.arms ? 0.86 : 0.55), r = Math.min(n.r * 0.55, F.arms ? 1.2 + L * 0.022 : 1.3); limb(T, n.p, P(F.arms ? 0.45 : 0.28), e, r, 0.8, r > 1.4 ? MAT.BARK : MAT.TWIG, g, 1); }
    const us = F.arms ? (L > 34 ? [0.98, 0.78, 0.60, 0.44] : L > 16 ? [0.96, 0.70, 0.45] : [0.8, 0.3]) : L > 30 ? [0.90, 0.68, 0.46, 0.22] : L > 17 ? [0.86, 0.56, 0.24] : L > 9 ? [0.76, 0.30] : [0.5], el = [];
    us.forEach((u, k) => { const p = P(u), tp = k === 0 ? 0.72 : 1 - 0.10 * k, j = (rng() - 0.5) * w * 0.4, rx = Math.max(MIN_LOBE * 0.9, w * tp * (0.72 + Math.abs(ca) * 0.55)), ry = Math.max(MIN_LOBE * 0.9, w * tp * (0.80 + Math.abs(sa) * 0.35));
      el.push({ c: [p[0], p[1] + j * 0.5, p[2] + (F.arms ? w * 0.18 : 0) + j * 0.3], r: [rx, ry, Math.max(MIN_LOBE * 0.62, w * tp * fb)] }); });
    const main = el[Math.min(1, el.length - 1)];
    clump(T, main.c, main.r, g, el.filter(e => e !== main).map(e => ({ o: sub(e.c, main.c), r: e.r })), { L, bh: h });
  }

  // ---- DEAD WOOD --------------------------------------------------------------------------------------
  // A SNAG: a spruce that died standing. Its stem and the boughs it died with, bare: long at the skirt, short at the
  // top, sagging and turned up at the tip, many snapped to stubs, with what is left of their twigs hanging.
  function snag(T) {
    const { F, ev, rng, H, R, trunkR: r0 } = T, lean = (ev.lean == null ? (rng() - 0.5) * 0.03 : ev.lean) * H, zs = H * F.skirt, zt = H * (ev.broken || 1), side = rng() < 0.5 ? -1 : 1;
    const S = stem(T, rng, { a: [0, 0, 0], b: [lean, 0, zt], r0, r1: ev.broken ? r0 * 0.62 : 0.8, wob: F.wob, bow: [(rng() - 0.5) * 0.02 * H, 0], ground: true, pow: 0.92, flare: 0.3 }); roots(T, rng, [0, 0, 0], r0, F.roots);
    const at = (z) => { let i = 1; while (i < S.length - 1 && S[i].p[2] < z) i++; const A = S[i - 1], B = S[i], t = clamp((z - A.p[2]) / Math.max(1e-6, B.p[2] - A.p[2]), 0, 1); return { p: mix3(A.p, B.p, t), r: lerp(A.r, B.r, t) }; };
    let z = zs, a = rng() * 6.28, g = 1;
    while (z < zt - 5) {
      const h = (z - zs) / (H - zs), n = at(z), cw = R * Math.pow(1 - h, F.taper); a += 2.39996 + (rng() - 0.5) * 1.2; const ca = Math.cos(a), sa = Math.sin(a) * 0.8;
      z += F.gap * lerp(1, 0.6, h) * (0.5 + rng()) * (ev.sparse ? 1.35 : 1); g++;
      const u = rng(), gone = ev.bare && ca * side > 0.2 && h < ev.bare, L = cw * (gone || u < 0.28 ? 0.10 + rng() * 0.2 : 0.55 + rng() * 0.5); if (L < 2.5) continue;
      const sag = L * (0.20 + rng() * 0.25), b = [n.p[0] + ca * L, n.p[1] + sa * L, n.p[2] - sag * 0.6 + L * 0.10], c = [n.p[0] + ca * L * 0.55, n.p[1] + sa * L * 0.55, n.p[2] - sag * 0.95], r = clamp(0.7 + L * 0.020, 0.8, Math.max(0.9, n.r * 0.6));
      limb(T, n.p, c, b, r, 0.6, r >= 1.3 ? MAT.BARK : MAT.TWIG, g, 1).dead = true;
      const s = Math.abs(ca) > 0.25 ? Math.sign(ca) : rng() < 0.5 ? -1 : 1; if (L > 9) for (const t of [0.35, 0.52, 0.68, 0.82]) { if (rng() < 0.35) continue; const p = bez(n.p, c, b, t), q = (3 + L * 0.16) * (0.6 + rng() * 0.8); limb(T, p, add(p, [s * q * 0.35, 0, -q * 0.4]), add(p, [s * q * (0.3 + rng() * 0.6), 1, -q * (0.5 + rng() * 0.5)]), 0.7, 0.5, MAT.TWIG, g, 1).dead = true; }
    }
    if (ev.broken) splinters(T, rng, S[S.length - 1].p, [0, 0, 1], S[S.length - 1].r, 5, r0 * 2.6);
    T.env = { c: [lean * 0.4, 0, (zs + zt) / 2], r: [R, R * 0.8, (zt - zs) / 2], cone: true };
  }
  // a broken end: long splinters that run on from the wood round its rim, no two as long
  function splinters(T, rng, c, d, r, n, len) {
    const u = norm3(Math.abs(d[2]) > 0.9 ? [1, 0, 0] : [-d[1], d[0], 0]), w = norm3([d[1] * u[2] - d[2] * u[1], d[2] * u[0] - d[0] * u[2], d[0] * u[1] - d[1] * u[0]]), a0 = rng() * 6.28;
    for (let k = 0; k < n; k++) { const a = a0 + (k + rng() * 0.5) / n * 6.2832, e = r * 0.55, q = add(add(c, mul(u, Math.cos(a) * e)), mul(w, Math.sin(a) * e)), L = len * (k === 0 ? 1 : 0.25 + rng() * 0.5);
      limb(T, add(q, mul(d, -r * 1.2)), add(q, mul(d, L * 0.4)), add(q, add(mul(d, L), mul(u, (rng() - 0.5) * r * 0.5))), r * 0.55, 0.6, MAT.BARK, 0, 1).dead = true; }
  }
  // A STUMP: the foot of a tree and nothing over it. Fresh: sawn level, a pale face with its rings. Old: rotted to a ragged
  // rim round a hollow, with moss.
  function stump(T) {
    const { F, rng, trunkR: r0 } = T, h = r0 * F.tall, zc = F.hollow ? h * 0.80 : h, n = norm3(F.hollow ? [-0.10, 0.16, 1] : [0.05, 0.07, 1]), at0 = T.limbs.length;
    stem(T, rng, { a: [0, 0, 0], b: [0, 0, h], r0, r1: r0 * 0.94, wob: 0, ground: true, pow: 1, flare: F.hollow ? 0.22 : 0.45 }); for (const L of T.limbs.slice(at0)) L.clip = { c: [0, 0, zc], n };
    T.discs.push({ c: [0, 0, zc], n, r: r0 * 0.98, mat: F.hollow ? MAT.BARK : MAT.FOL_B, rings: !F.hollow, heart: F.hollow ? 0.66 : 0, step: STEP.NONE });
    if (F.hollow) for (let k = 0, N = 5; k < N; k++) { const a = Math.PI * (1.10 + 0.62 * k / (N - 1)), x = Math.cos(a) * r0 * 0.80, y = Math.sin(a) * r0 * 0.80, z = zc + h * [0.18, 0.62, 0.40, 0.24, 0.10][k]; limb(T, [x, y, zc - h * 0.3], [x, y, zc], [x * 1.02, y * 1.02, z], r0 * 0.27, r0 * 0.15, MAT.BARK, 0, 1).torn = true; }   // a torn edge left standing at the back
    roots(T, rng, [0, 0, 0], r0, F.roots);
    T.foot = [{ kind: 'circle', at: [0, 0], r: r0 * 1.25, h: zc }]; T.env = { c: [0, 0, h / 2], r: [r0, r0, h / 2], cone: true };
  }
  // A FALLEN TRUNK: it lies turned `turn` degrees off the screen's level, butt toward the viewer at the left, its far end
  // snapped, a few boughs left as stubs. The pivot is the middle of what it covers on the ground.
  function log(T) {
    const { F, ev, rng, H, trunkR: r0 } = T, t = ev.turn * D2R, d = [Math.cos(t), -Math.sin(t), 0], r1 = r0 * 0.52, rest = 1 - (ev.sunk || 0.12), n = mul(d, -1);
    lie(T, mul(d, -H / 2), d, H, r0, r1, rest, ev); const at = mul(d, -H / 2); at[2] = r0 * rest;
    T.discs.push({ c: at, n, r: r0 * 0.97, mat: FOLB, rings: true, step: STEP.NONE });
    T.foot = [{ kind: 'capsule', from: [at[0], at[1]], to: [d[0] * H / 2, d[1] * H / 2], r: r0, h: r0 * (1 + rest) }]; T.env = { c: [0, 0, r0], r: [H / 2, H / 2, r0], cone: true };
  }
  const FOLB = MAT.FOL_B;
  function lie(T, a, d, L, r0, r1, rest, ev) {
    const rng = T.rng, at0 = T.limbs.length, A = [a[0], a[1], r0 * rest], B = [a[0] + d[0] * L, a[1] + d[1] * L, r1 * rest], S = stem(T, rng, { a: A, b: B, r0, r1, wob: 0.006, pow: 1 });
    for (const M of T.limbs.slice(at0)) M.clip = { c: A, n: mul(d, -1) };
    splinters(T, rng, B, d, r1, 4, r0 * 3.2);
    for (let k = 0; k < ev.stubs; k++) { const u = lerp(0.30, 0.95, (k + rng() * 0.7) / ev.stubs), i = Math.min(S.length - 1, Math.max(1, Math.round(u * (S.length - 1)))), N = S[i], a2 = (k % 2 ? 1 : -1) * (0.3 + rng() * 0.9), q = (5 + rng() * rng() * 22) * (ev.sunk ? 0.6 : 1), side = [-d[1], d[0], 0];
      const v = norm3(add(add(mul(side, Math.sin(a2)), [0, 0, Math.cos(a2)]), mul(d, 0.55))), e = add(N.p, mul(v, N.r + q)); limb(T, N.p, add(N.p, mul(v, (N.r + q) * 0.5)), e, 1.5, 0.7, MAT.BARK, 0, 1).dead = true; }
    return S;
  }
  // AN UPTURNED ROOT PLATE: a blown-down tree. The plate of earth and roots stands on its edge, its underside toward the
  // viewer, and the trunk lies away behind it.
  function plate(T) {
    const { ev, rng, H, R, trunkR: r0 } = T, t = ev.turn * D2R, d = [Math.cos(t), -Math.sin(t), 0], n = norm3([-d[0], -d[1], 0.24]), c = [0, 0, R * 0.62], u = norm3([-n[1], n[0], 0]), w = norm3([n[1] * u[2] - n[2] * u[1], n[2] * u[0] - n[0] * u[2], n[0] * u[1] - n[1] * u[0]]);
    const ph = [rng() * 6.28, rng() * 6.28, rng() * 6.28], rim = (a) => R * (0.80 + 0.10 * Math.sin(a * 3 + ph[0]) + 0.07 * Math.sin(a * 5 + ph[1]) + 0.05 * Math.sin(a * 11 + ph[2]));
    lie(T, mul(d, r0), d, H - r0, r0, r0 * 0.62, 1.35, ev);
    for (const k of [5, 4, 3, 2, 1, 0]) T.discs.push({ c: add(c, mul(n, -k * 1.5)), n, r: R, rim, mat: FOLB, step: k ? STEP.DARK : STEP.NONE, clods: !k });
    const N = 13; for (let k = 0; k < N; k++) { const a = (k + (rng() - 0.5) * 0.7) / N * 6.2832, L = rim(a) * (0.92 + rng() * 0.42), kk = (rng() - 0.5) * 0.7, P = (q, b, o) => add(add(c, add(mul(u, Math.cos(b) * q), mul(w, Math.sin(b) * q))), mul(n, o)), A = P(R * 0.05, a, 1.5), M = P(L * 0.55, a + kk * 0.3, 2.6), E = P(L, a + kk, 1 + rng() * 3); if (E[2] < 0.5) continue; const q = 1.7 + rng() * 1.6;
      limb(T, A, mul(add(A, M), 0.5), M, q * 1.25, q, MAT.BARK, 0, 1); limb(T, M, add(mul(add(M, E), 0.5), mul(n, 1.5)), E, q, 0.8, MAT.BARK, 0, 1); if (rng() < 0.6) { const f = P(L * 0.95, a + kk * 0.2 + (rng() < 0.5 ? 0.4 : -0.4), 2); if (f[2] > 1) limb(T, M, mul(add(M, f), 0.5), f, q * 0.7, 0.7, MAT.BARK, 0, 1); } }
    T.foot = [{ kind: 'capsule', from: [u[0] * -R * 0.72, u[1] * -R * 0.72], to: [u[0] * R * 0.72, u[1] * R * 0.72], r: 6, h: R * 1.4 }, { kind: 'capsule', from: [d[0] * r0, d[1] * r0], to: [d[0] * H, d[1] * H], r: r0, h: r0 * 2.35 }]; T.env = { c, r: [R, R, R], cone: true };
  }
  // what a piece of dead wood covers on the ground, in the game's metres from its pivot (east, south): circles, and capsules
  // (a line with a thickness), with how high it stands. A standing trunk: its foot.
  function footprintOf(key, o) {
    const sp = need(key), T = model(key, o), m = (v) => +(v / PPU).toFixed(3), f = T.foot || [{ kind: 'circle', at: [0, 0], r: T.trunkR * 1.2, h: T.H }];
    return f.map(q => q.kind === 'circle' ? { kind: 'circle', at: q.at.map(m), radius: m(q.r), height: m(q.h) } : { kind: 'capsule', from: q.from.map(m), to: q.to.map(m), radius: m(q.r), height: m(q.h) });
  }

  // ---- THE COAST ----------------------------------------------------------------------------------------
  // The wind blows toward the north-east: on screen to the RIGHT and slightly away. A shore tree is grown as its habit
  // says, then the wind has shaped it: the stem bends over more the higher it goes, what grew to windward (left) is
  // short or dead, what grew to leeward streams out, and the top is sheared to a slope that climbs from the windward side.
  // Never mirrored: one wind for every tree.
  const WIND_TO = [0.94, -0.34];                                                    // east, south: right and a little away
  function sweep(T) {
    const W = T.F.sweep, H = T.H, R = T.R, B = W.bend * H * (T.ev.bend || 1), done = new Set();
    const axis = (z) => B * Math.pow(clamp(z / H, 0, 1.1), W.pow || 1.7);
    const mv = (p, c) => { if (!p || done.has(p)) return p; done.add(p); const ax = axis(p[2]), lx = p[0], k = lx < 0 ? W.wind : W.lee, f = clamp(p[2] / (H * 0.12), 0, 1);
      const x = lx * lerp(1, k, f), out = Math.max(0, x) / R; p[0] = x + ax * WIND_TO[0]; p[1] = p[1] * 0.8 + ax * WIND_TO[1] + Math.max(0, x) * WIND_TO[1] * 0.3 * f;
      if (f > 0) p[2] -= Math.max(0, -lx) * W.shear * clamp(p[2] / H, 0, 1) * 0.5 - out * W.lift * H * clamp(p[2] / H, 0, 1) + Math.max(0, (p[2] / H - 0.82)) * H * (W.crop || 0); return p; };
    for (const L of T.limbs) { if (L.root) continue; mv(L.a); mv(L.b); L.c = mv(L.c.slice()); }
    for (const C of T.clumps) { const o = C.c.slice(); for (const l of C.lobes) l._p = add(o, l.o); mv(C.c); const k = o[0] < 0 ? 0.90 : 1.12; C.r = [C.r[0] * k, C.r[1], C.r[2] * 0.92]; for (const l of C.lobes) { mv(l._p); l.o = sub(l._p, C.c); l.r = [l.r[0] * k, l.r[1], l.r[2] * 0.92]; delete l._p; } }
    T.env.c[0] += axis(T.env.c[2]) * WIND_TO[0] + R * 0.2; T.env.r[0] *= 1.05;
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
  // BARE CROWNS (pass 6's): each leaf mass grows its own twig crown.
  const TWIG_FORM = {
    //            primaries, forks, angle deg, length x mass size, ratio, depth, up-turn (<0 droop), arc, crook, limb bow, limb crook, reach past the masses
    //            and, for the oak: kinks (each twig drawn as that many crooked pieces), lead (the first fork runs on, the rest
    //            branch off), spread (fork angles from 1 - spread/2 to 1 + spread/2 of `ang`), shoot (px between side shoots on
    //            a limb), rise (side limbs leave the stem at this many degrees or steeper; see RISE)
    RedMaple:       { n: 3, forks: 2, ang: 30, len: 0.50, ratio: 0.74, depth: 4, shoot: 11, up: 0.45, arc: 0.10, crook: 0.15, bow: 0.10, lcrook: 0.03, reach: 1.5 },
    RedOak:         { n: 3, forks: 2, ang: 40, len: 0.64, ratio: 0.78, depth: 3, up: 0.35, arc: 0.04, crook: 0.16, bow: 0.03, lcrook: 0.12, kinks: 3, lead: true, spread: 0.9, shoot: 20, rise: 45 },
    WhiteBirch:     { n: 3, forks: 2, ang: 28, len: 0.48, ratio: 0.76, depth: 4, up: -0.55, arc: -0.14, crook: 0.12, bow: -0.06, lcrook: 0.03 },
    TremblingAspen: { n: 4, forks: 2, ang: 24, len: 0.48, ratio: 0.72, depth: 4, up: 0.70, arc: 0.06, crook: 0.10, bow: 0.06, lcrook: 0.02 },
    Tamarack:       { n: 3, forks: 2, ang: 40, len: 0.65, ratio: 0.70, depth: 4, up: -0.30, arc: 0.20, crook: 0.10, bow: -0.08, lcrook: 0.02 },
    AppleTree:      { n: 4, forks: 2, ang: 44, len: 0.55, ratio: 0.68, depth: 3, up: 0.55, arc: 0.10, crook: 0.26, bow: 0.06, lcrook: 0.16, kinks: 3, lead: true, spread: 1.0, shoot: 4, reach: 1.15 },
  };
  TWIG_FORM.SugarMaple = { n: 3, forks: 2, ang: 26, len: 0.50, ratio: 0.74, depth: 4, shoot: 11, up: 0.60, arc: 0.08, crook: 0.10, bow: 0.08, lcrook: 0.03, reach: 1.4 };
  TWIG_FORM.MountainAsh = { n: 3, forks: 2, ang: 32, len: 0.52, ratio: 0.72, depth: 3, shoot: 10, up: 0.70, arc: 0.08, crook: 0.14, bow: 0.06, lcrook: 0.05, reach: 1.2 };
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
  const SMALL_PX = 5.4;                                  // a tamarack's bough shorter than this carries a twig or none: its top is a thin spire, not a brush
  const TAPER = [0.7, 0.05];                             // px of radius at a limb's tip, and per px of its run back from there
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
      const few = sp.conifer && size < SMALL_PX; for (let j = 0; j < (few ? (M.m % 3 ? 1 : 0) : f.n); j++) { const ax = rot(perp(out), out, j * Math.PI * 2 / f.n + rnd(M.m * 3 + j, 9)), dir = rot(out, ax, (0.5 + 0.3 * (rnd(M.m * 3 + j, 8) + 0.5)) * f.ang * 1.6 * D2R); grow(c, dir, size * f.len * (few ? 1.25 : 1), 0.9, few ? f.depth - 2 : 0, 1 + M.m); }
    }
    // A LIMB RUNS OUT IN TWIGS, NEVER IN A BLUNT END: a grown limb is no thicker than its run to its own farthest tip allows
    // (TAPER), and each tip carries two twigs more. (The stub of a lost limb, outside the crown, stays blunt.)
    if (T.F.form === 'broadleaf') {
      const G = T.limbs.filter(L => !L.spray && !L.root && !L.dead && L.level >= 1), key3 = (p) => p.map(v => Math.round(v * 4)).join(), at = new Map(); for (const L of G) { const k = key3(L.a); (at.get(k) || at.set(k, []).get(k)).push(L); }
      const reach = new Map(), run = (L) => { if (reach.has(L)) return reach.get(L); reach.set(L, 0); let m = 0; for (const c of at.get(key3(L.b)) || []) m = Math.max(m, run(c)); const v = m + Math.hypot(L.b[0] - L.a[0], L.b[1] - L.a[1], L.b[2] - L.a[2]); reach.set(L, v); L.past = m; return v; };
      for (const L of G) run(L);
      for (const L of G) { if (!L.past && !inside(L.b)) continue; L.r0 = Math.min(L.r0, TAPER[0] + TAPER[1] * reach.get(L)); L.r1 = Math.min(L.r1, L.r0, TAPER[0] + TAPER[1] * L.past); if (L.r0 < 1.2) L.mat = MAT.TWIG; }
      G.forEach((L, i) => { if (L.past || !inside(L.b)) return; const d = norm3(sub(L.b, L.c)), M = near(L.b), q = Math.cbrt(M.R0[0] * M.R0[1] * M.R0[2]) * f.len * 0.6; for (const s of [-1, 1]) grow(L.b, rot(d, perp(d), s * f.ang * 0.6 * D2R * (1 + rnd(i * 29 + s, 31))), q, 0.7, Math.max(1, f.depth - 2), L.g || 1 + M.m); });
    }
    // side shoots along each limb where it runs inside the crown
    const n0 = T.limbs.length;
    for (let li = 0; li < n0; li++) { const L = T.limbs[li]; if (L.spray || L.level < 1) continue;
      const len = Math.hypot(L.b[0] - L.a[0], L.b[1] - L.a[1], L.b[2] - L.a[2]), steps = Math.floor(len / (f.shoot || SHOOT_EVERY));
      for (let q = 1; q <= steps; q++) { const t = q / (steps + 1), P = bez(L.a, L.c, L.b, t); if (!inside(P)) continue;
        const d = norm3(sub(bez(L.a, L.c, L.b, Math.min(1, t + 0.05)), P)), ax = rot(perp(d), d, rnd(li * 37 + q, 5) * Math.PI * 2), M = near(P); if (sp.conifer && (Math.cbrt(M.R0[0] * M.R0[1] * M.R0[2]) < SMALL_PX)) continue;
        grow(P, rot(d, ax, f.ang * 1.3 * D2R), Math.cbrt(M.R0[0] * M.R0[1] * M.R0[2]) * f.len * 0.8, 0.7, 1, 1 + M.m); } }
  }
  // order: 0 = the first mass to change (top and outside), 1 = the last. A stable sort, so it is the tree's own.
  function rankClumps(T) {
    const e = T.env; for (const C of T.clumps) { const q = [(C.c[0] - e.c[0]) / e.r[0], (C.c[1] - e.c[1]) / e.r[1], Math.max(0, (C.c[2] - e.c[2]) / e.r[2])]; C.rank = C.heart ? 2 : clamp(C.c[2] / T.H, 0, 1) * 0.6 + clamp(Math.hypot(q[0], q[1], q[2] * 1.15), 0, 1.2) * 0.3 + 0.1 * ((C.m * 0.618) % 1); }
    const s = T.clumps.slice().sort((a, b) => b.rank - a.rank || a.idx - b.idx), n = Math.max(1, s.length - 1);
    s.forEach((c, i) => { c.order = i / n; c.orderByte = 1 + Math.round(c.order * 253); });
  }

  const MODELS = new Map();
  function model(key, o) {
    o = o || {}; const sp = need(key), habit = habitOf(sp, o), size = sizeOf(o), n = sp.grow[habit].v.length, variant = (((o.variant | 0) % n) + n) % n, id = key + '|' + habit + '|' + size + '|' + variant;
    let T = MODELS.get(id);
    if (!T) {
      T = newTree(sp, habit, size, variant); T.id = id;
      const F = T.F; ({ conifer, broadleaf, snag, stump, log, plate })[F.form](T);
      if (F.sweep) sweep(T);
      if (!sp.lying) joinLimbs(T);
      T.masses = T.clumps.filter(C => !C.heart).map(C => ({ c: C.c, R0: C.r, lobes: C.lobes, m: C.m }));
      if (!sp.evergreen) bareCrown(T, sp);
      rankClumps(T); T.own = workCell(T); MODELS.set(id, T); T.cell = workCellOf(key, habit, size);
    }
    return T;
  }
  // the room a tree is drawn in while it is worked on: its own bounds, and the wind's reach
  function workCell(T) {
    let x0 = -4, x1 = 4, y0 = -4, y1 = 4; const acc = (P, rx, ry) => { const sx = P[0], sy = -P[2] * CE + P[1] * SE; x0 = Math.min(x0, sx - rx); x1 = Math.max(x1, sx + rx); y0 = Math.min(y0, sy - ry); y1 = Math.max(y1, sy + ry); };
    for (const L of T.limbs) for (let t = 0; t <= 1; t += 0.25) { const r = Math.max(1, lerp(L.r0, L.r1, t)); acc(bez(L.a, L.c, L.b, t), r, r); }
    for (const C of T.clumps) for (const e of [{ o: [0, 0, 0], r: C.r }].concat(C.lobes)) acc(add(C.c, e.o), e.r[0] * 1.25 + 3, Math.hypot(e.r[2] * CE, e.r[1] * SE) * 1.25 + 3);
    const reach = windReach(T.sp, T.H) + 3, left = Math.ceil(-x0) + reach, up = Math.ceil(-y0) + 5;
    return { w: left + Math.ceil(x1) + reach + 1, h: up + Math.ceil(y1) + 5, pivot: [left, up] };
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
  function windReach(sp, H) { return Math.ceil(sp.wind[0] * H * 0.85 + sp.wind[1] * H / 300 * 1.3) + 2; }
  // The room a habit's trees are DRAWN in (the union of its drawings, with the skeleton's full wind reach) ...
  const WORK = new Map(), CELLS = new Map();
  function workCellOf(key, habit, size) {
    const id = key + '|' + habit + '|' + size; let c = WORK.get(id); if (c) return c;
    let l = 0, r = 0, u = 0, d = 0; for (let v = 0; v < variantsOf(key, habit); v++) { const b = model(key, { habit, size, variant: v }).own; l = Math.max(l, b.pivot[0]); u = Math.max(u, b.pivot[1]); r = Math.max(r, b.w - b.pivot[0]); d = Math.max(d, b.h - b.pivot[1]); }
    c = { w: l + r, h: u + d, pivot: [l, u] }; WORK.set(id, c); return c;
  }
  // ... and the CELL its sheets keep: what the drawings of the habit fill at rest, in every shape, and the room the
  // game's own wind needs (its shader moves a texel at most WIND_PAD px sideways; below and above, CELL_PAD). One cell
  // and one pivot for a habit, the whole year.
  const WIND_PAD = 6, CELL_PAD = 2;
  function cellOf(key, habit, size) {
    const sp = need(key); habit = habit || habitOf(sp); size = size == null ? 1 : size; const id = key + '|' + habit + '|' + size; let c = CELLS.get(id); if (c) return c;
    let x0 = 0, x1 = 0, y0 = 0, y1 = 0;
    for (let v = 0; v < variantsOf(key, habit); v++) for (const shape of sp.shapes.filter(q => q === 'full' || q === 'bare')) { const fr = frame(key, { habit, size, variant: v, shape }), W = fr.w;
      for (let i = 0; i < W * fr.h; i++) if (fr.part[i] >= 0) { const x = i % W - fr.pivot[0], y = ((i / W) | 0) - fr.pivot[1]; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } }
    const left = -x0 + WIND_PAD, up = -y0 + CELL_PAD; c = { w: left + x1 + WIND_PAD + 1, h: up + y1 + CELL_PAD + 1, pivot: [left, up], pad: y1 + CELL_PAD, windPad: WIND_PAD }; CELLS.set(id, c); return c;
  }
  // a habit's sheet: its drawings side by side, one row, at rest
  function sheetSpec(key, habit) {
    const sp = need(key); habit = habit || habitOf(sp); const c = cellOf(key, habit), n = variantsOf(key, habit), w = c.w * n;
    return { habit, cell: [c.w, c.h], pivot: c.pivot.slice(), pad: c.pad, windPad: c.windPad, variants: n, w, h: c.h, fits: w <= 2048 && c.h <= 2048, trunkAnchor: +((c.h - c.pivot[1]) / c.h).toFixed(4),
      metres: +(sp.real * SCALE * sp.grow[habit].h).toFixed(2), trueMetres: +(sp.real * sp.grow[habit].h).toFixed(2) };
  }
  // one channel of one frame, cut to its habit's cell
  function cellImage(fr, name, o) {
    const c = cellOf(fr.key, fr.habit, fr.size), src = name === 'coverage' ? null : channel(fr, name, o), out = new Uint8ClampedArray(c.w * c.h * 4), ox = fr.pivot[0] - c.pivot[0], oy = fr.pivot[1] - c.pivot[1];
    for (let y = 0; y < c.h; y++) for (let x = 0; x < c.w; x++) { const X = x + ox, Y = y + oy; if (X < 0 || Y < 0 || X >= fr.w || Y >= fr.h) continue; const s = (Y * fr.w + X) * 4, d = (y * c.w + x) * 4; if (src) for (let q = 0; q < 4; q++) out[d + q] = src[s + q]; else if (fr.part[s / 4] >= 0) out[d] = out[d + 1] = out[d + 2] = out[d + 3] = 255; }
    return { w: c.w, h: c.h, rgba: out };
  }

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
  // the quiet bark grain, per pass 4 grain: lane width across the limb, streak length range and cell length along it
  // (px), chance a cell holds a streak. Streaks are one step down, never up; never across the limb.
  const GRAIN = {
    plate:  { lane: 3, len: [5, 12], cell: 24, p: 0.40 },   // maple, tamarack: short plate seams
    seam:   { lane: 2, len: [7, 14], cell: 28, p: 0.30 },   // white pine: short thin seams along the trunk, never a blot
    scale:  { lane: 2, len: [2, 4], cell: 9, p: 0.30 },     // spruces: small scale edges
    furrow: { lane: 2, len: [8, 20], cell: 30, p: 0.36 },   // oak: long furrows
    shred:  { lane: 2, len: [10, 22], cell: 32, p: 0.36 },  // cedar: long strips
    smooth: { lane: 2, len: [2, 3], cell: 20, p: 0.15 },    // fir, aspen: rare knots
    check:  { lane: 2, len: [9, 26], cell: 34, p: 0.38 },   // dead wood: the long splits of dry timber
    scaly:  { lane: 2, len: [3, 7], cell: 11, p: 0.42 },    // the old apple: short rough scales, close together
  };
  const BIRCH_MARK = { cell: 9, p: 0.5 };                     // birch: a dash in a cell of this many px along the stem, at this chance
  function lh(a, b, c) { let x = (Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(c | 0, 1274126177)) | 0; x = Math.imul(x ^ (x >>> 13), 1103515245); x ^= x >>> 16; return (x >>> 0) / 4294967296; }
  const occOf = (sv, ao) => { const q = VIS_MIX * sv + (1 - VIS_MIX) * ao; return q >= VIS_OCC[0] ? 0 : q >= VIS_OCC[1] ? 1 : 2; };
  // ==== LEAVES =====================================================================================
  // Pass 4's leaves, copied in and fed from pass 7's own masses, so pass 4 need not be loaded: each mass is rastered from
  // its ellipsoids with its species' edge (teeth, scallops, needles), leaf stencils are laid over it on a rotated,
  // jittered lattice (the lower leaf over the upper), and a leaf takes one normal. Then pass 6's reading of them, as it
  // was: bent normals, seams, crevices, tone breaks, and the day's traced self-shadow.
  const ST = {
    needle:   [['..o..o.', 'ooooooo', '.oooooo'], ['.o..o..', 'oooooo.', 'ooooooo', '..o.o..'], ['o.o....', 'oooooo.', '.oooooo']],
    fir:      [['.o.o.o.', 'ooooooo', 'ooooooo'], ['o.o.o.o.', 'oooooooo', '.oooooo.'], ['.o.o.', 'ooooo', 'ooooo']],
    // pass 4.1 sizes
    pineTuft: [['o.o.o', '.ooo.', '.ooo.', 'ooooo'], ['o..o.o', '.o.oo.', '..ooo.', 'oooooo'], ['.o.o', 'o.o.', '.oo.', 'oooo']],
    scale:    [['.o.o.', 'ooooo', '.ooo.', '.ooo.', '..o..'], ['o.o.', 'oooo', 'oooo', '.oo.'], ['.o.o', 'oooo', '.oo.', '.o..']],
    tuft:     [['.o.o.', 'ooooo', '.ooo.', '.o.o.'], ['.o.', 'ooo', 'ooo', '.o.'], ['o.o.', '.oo.', 'oooo', '.o.o']],
    broad:    [['.o.oo.', 'oooooo', 'oooooo', '.ooo..'], ['o.oo', 'oooo', 'oooo', '.oo.'], ['.oo.o', 'ooooo', 'ooooo', '..oo.']],
    maple:    [['o.o.o', 'ooooo', '.ooo.', '..o..'], ['.o.o', 'oooo', 'oooo', '.oo.'], ['o.o.o', 'ooooo', 'ooooo', '.ooo.', '..o..']],
    small:    [['.oo.', 'oooo', '.oo.', '.o..'], ['.ooo', 'oooo', '.oo.', '..o.'], ['.ooo.', 'ooooo', '.ooo.', '..o..']],
    coin:     [['.oo.', 'oooo', '.oo.'], ['ooo', 'ooo', '.o.'], ['.oo', 'ooo', 'oo.']],
    fine:     [['.oo', 'ooo', '.o.'], ['oo.', 'ooo', '.oo'], ['oo', 'oo'], ['ooo', 'oo.']],               // pass 7: the smallest leaf, for the small trees (a mountain ash's leaflets, an apple's, a shore birch's)
    spruce:   [['.o..o.', 'oooooo', '.oooo.'], ['o..o.', 'ooooo', '.ooo.'], ['.o.o', 'oooo', 'oooo']],   // pass 7: a shorter, stiffer needle comb (the spruces)
    firWood:  [['.o.o.', 'ooooo', '.ooo.'], ['o.o.', 'oooo', 'oooo'], ['.o.o', 'oooo', '.ooo']],         // pass 7: the fir's flat spray, a needle shorter
    pineWood: [['o.o.', '.oo.', '.ooo', 'oooo'], ['.o.o', '.oo.', 'oooo'], ['o.o', '.oo', 'ooo', 'oo.']],   // pass 7: the forest pine's plume, a needle shorter
  };
  function parseStencil(rows, mirror) {
    const h = rows.length, w = rows[0].length, px = [];
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (rows[y][mirror ? w - 1 - x : x] !== '.') px.push([x - (w >> 1), y - (h >> 1)]);
    return { w, h, px, rows: mirror ? rows.map(r => r.split('').reverse().join('')) : rows };
  }
  const STENCILS = {};
  for (const k in ST) { STENCILS[k] = []; for (const rows of ST[k]) { STENCILS[k].push(parseStencil(rows, false)); STENCILS[k].push(parseStencil(rows, true)); } }

  // ---- leaf grain: PER SPECIES ------------------------------------------------------------------
  //   w,h   lattice pitch in px — sized so the stamps cover ~115% of the surface: what is left
  //         uncovered is the dark between leaves.   rot lattice rotation.   jit site jitter (a needle
  //         row keeps more order than a leaf pile).   warp low-frequency domain warp of the sites.
  //   tone  per-stamp ±1-band tone break.   flip  fraction of stamps two bands brighter (birch/aspen
  //         underside flash).   edge  which outline profile (EDGES) the grain cuts.
  const GRAINS = {
    needle:   { w: 4.6, h: 2.6, rot: -0.62, jit: 0.60, warp: 2.6, tone: 0.10, edge: 'needle' },
    fir:      { w: 5.0, h: 2.8, rot:  0.08, jit: 0.62, warp: 2.2, tone: 0.09, edge: 'fir' },
    pineTuft: { w: 4.3, h: 2.6, rot: -0.50, jit: 0.70, warp: 2.3, tone: 0.12, edge: 'pineTuft' },
    scale:    { w: 2.8, h: 3.6, rot:  0.10, jit: 0.60, warp: 1.6, tone: 0.11, edge: 'scale' },
    tuft:     { w: 2.9, h: 2.8, rot:  0.60, jit: 0.80, warp: 1.8, tone: 0.13, edge: 'tuft' },
    broad:    { w: 4.6, h: 3.5, rot:  0.35, jit: 0.75, warp: 1.8, tone: 0.24, edge: 'broad', corner: 1 },
    maple:    { w: 4.3, h: 3.2, rot: -0.30, jit: 0.75, warp: 1.7, tone: 0.22, edge: 'maple', corner: 1 },
    small:    { w: 3.6, h: 2.9, rot: -0.50, jit: 0.80, warp: 1.6, tone: 0.20, edge: 'small', flip: 0.07 },
    coin:     { w: 2.9, h: 2.4, rot:  0.40, jit: 0.85, warp: 1.4, tone: 0.20, edge: 'coin', flip: 0.10 },
  };
  GRAINS.mapleWood = { w: 3.7, h: 2.9, rot: -0.30, jit: 0.78, warp: 1.6, tone: 0.22, edge: 'maple', corner: 1, leaf: 'small' };   // the forest maple's narrower crown wants a smaller leaf
  GRAINS.firWood = { w: 3.9, h: 2.6, rot: 0.08, jit: 0.62, warp: 2.0, tone: 0.09, edge: 'fir' };
  GRAINS.pineWood = { w: 3.8, h: 2.4, rot: -0.50, jit: 0.70, warp: 2.1, tone: 0.12, edge: 'pineTuft' };
  GRAINS.oakWood = { w: 3.8, h: 3.0, rot: 0.35, jit: 0.78, warp: 1.6, tone: 0.24, edge: 'broad', corner: 1, leaf: 'small' };
  GRAINS.fine = { w: 2.5, h: 2.1, rot: 0.40, jit: 0.85, warp: 1.2, tone: 0.18, edge: 'coin' };
  GRAINS.spruce = { w: 4.0, h: 2.6, rot: -0.50, jit: 0.62, warp: 2.2, tone: 0.10, edge: 'needle' };
  for (const k in GRAINS) GRAINS[k].shapes = STENCILS[GRAINS[k].leaf || k] || STENCILS[GRAINS[k].edge];

  // ---- silhouette edge profile: PER SPECIES ------------------------------------------------------
  // amp in PIXELS against the local radius, teeth spaced along real arc length (pass 2b). NEW: shape —
  // 'spike' narrow needles on a pulled-in edge, 'round' scallops, 'fan' flat-topped cedar sprays,
  // 'tri' pointed lobes. base/under/flank weight where the teeth bite.
  const EDGES = {
    needle:   { shape: 'spike', pitch: 3.2, amp: 1.9, base: 0.30, under: 0.40, flank: 0.75, lobe: [0.085, 0.055] },
    fir:      { shape: 'tri',   pitch: 2.8, amp: 1.3, base: 0.35, under: 0.30, flank: 0.70, lobe: [0.060, 0.040] },
    pineTuft: { shape: 'spike', pitch: 4.2, amp: 2.5, base: 0.32, under: 0.36, flank: 0.80, lobe: [0.095, 0.050] },
    scale:    { shape: 'fan',   pitch: 5.4, amp: 1.4, base: 0.55, under: 0.30, flank: 0.30, lobe: [0.135, 0.075] },
    tuft:     { shape: 'round', pitch: 2.8, amp: 1.4, base: 0.55, under: 0.35, flank: 0.35, lobe: [0.110, 0.080] },
    broad:    { shape: 'round', pitch: 8.6, amp: 2.4, base: 0.60, under: 0.45, flank: 0.15, lobe: [0.150, 0.090], pitch2: 3.2, amp2: 0.6 },
    maple:    { shape: 'tri',   pitch: 6.0, amp: 2.3, base: 0.60, under: 0.40, flank: 0.20, lobe: [0.140, 0.080], pitch2: 2.4, amp2: 0.7 },
    small:    { shape: 'round', pitch: 4.0, amp: 1.3, base: 0.62, under: 0.40, flank: 0.20, lobe: [0.120, 0.075], pitch2: 2.0, amp2: 0.4 },
    coin:     { shape: 'round', pitch: 3.6, amp: 1.1, base: 0.62, under: 0.35, flank: 0.20, lobe: [0.110, 0.070] },
  };
  const grainOf = (sp) => GRAINS[sp.grain] || GRAINS.broad;
  const edgeOf = (sp) => EDGES[grainOf(sp).edge] || EDGES.broad;
  const eMaxOf = (E) => E.amp * (E.base + E.under + (E.flank || 0)) + (E.amp2 || 0) + 1;
  function tooth(shape, f) {
    const tri = Math.abs(f * 2 - 1) - 0.5;
    if (shape === 'round') return 0.5 * Math.cos(2 * Math.PI * f);
    if (shape === 'spike') { const t = 1 - Math.abs(f * 2 - 1); return Math.pow(t, 2.6) - 0.35; }
    if (shape === 'fan') return clamp(tri * 2.4, -0.5, 0.5);
    return tri;
  }

  // ---- vec ------------------------------------------------------------------
  const nrm = (v) => { const L = Math.hypot(v[0], v[1], v[2]) || 1; return [v[0] / L, v[1] / L, v[2] / L]; };
  // the raster of one leaf mass, px relative to its own box: depth, normal, which ellipsoid
  function blob(v, cx, cy, cz, rx, ry, rz, id, seed, E) {
    const p1 = seed * 1.7, p2 = seed * 3.1, p3 = seed * 5.3, NA = 64, TAU = Math.PI * 2, arc = new Float32Array(NA + 1); let ax = rx, ay = 0, tot = 0;
    for (let i = 1; i <= NA; i++) { const a = i / NA * TAU, X = Math.cos(a) * rx, Y = Math.sin(a) * ry; tot += Math.hypot(X - ax, Y - ay); arc[i] = tot; ax = X; ay = Y; }
    if (tot < 1e-3) return;
    const nT = Math.max(4, Math.round(tot / E.pitch)), nT2 = E.pitch2 ? Math.max(6, Math.round(tot / E.pitch2)) : 0, pad = eMaxOf(E) + 1, frac = (q) => ((q % 1) + 1) % 1;
    const x0 = Math.max(0, Math.floor(cx - rx * 1.3 - pad)), x1 = Math.min(v.w - 1, Math.ceil(cx + rx * 1.3 + pad)), y0 = Math.max(0, Math.floor(cy - ry * 1.3 - pad)), y1 = Math.min(v.h - 1, Math.ceil(cy + ry * 1.3 + pad));
    for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) {
      let u = (x + 0.5 - cx) / rx, w = (y + 0.5 - cy) / ry; const th = Math.atan2(w, u), ct = Math.cos(th), sn = Math.sin(th);
      const fi = ((th + TAU) % TAU) / TAU * NA, i0 = Math.min(NA - 1, fi | 0), s = (arc[i0] + (arc[i0 + 1] - arc[i0]) * (fi - i0)) / tot, rEff = Math.hypot(ct * rx, sn * ry) || 1;
      let bite = tooth(E.shape, frac(s * nT + p3)) * E.amp * (E.base + E.under * (0.5 + 0.5 * sn) + (E.flank || 0) * Math.abs(sn)); if (nT2) bite += (Math.abs(frac(s * nT2 + p2) * 2 - 1) - 0.5) * E.amp2;
      const k = 1 + E.lobe[0] * Math.sin(3 * th + p1) + E.lobe[1] * Math.sin(5 * th + p2) + bite / rEff; u /= k; w /= k;
      const sq = u * u + w * w; if (sq > 1) continue; const t = Math.sqrt(1 - sq), z = cz + t * rz, i = y * v.w + x; if (z <= v.z[i]) continue;
      const nx = u / rx, ny = w / ry, nz = t / rz, L = Math.hypot(nx, ny, nz) || 1; v.z[i] = z; v.nx[i] = nx / L; v.ny[i] = ny / L; v.nz[i] = nz / L; v.a[i] = 1; v.id[i] = id;
    }
  }
  function vnoise(x, y, s) { return lh(x, y, s * 7 + 13); }                             // whole-number noise: the same on every engine
  function snoise(x, y, s) { const xi = Math.floor(x), yi = Math.floor(y), fx = x - xi, fy = y - yi, u = fx * fx * (3 - 2 * fx), w = fy * fy * (3 - 2 * fy), a = vnoise(xi, yi, s), b = vnoise(xi + 1, yi, s), c = vnoise(xi, yi + 1, s), d = vnoise(xi + 1, yi + 1, s); return a + (b - a) * u + (c - a) * w + (a - b - c + d) * u * w; }
  const NEAR = [[0, 0], [1, 0], [-1, 0], [0, 1], [0, -1], [1, 1], [-1, -1], [1, -1], [-1, 1]];
  // the leaves of one mass: stencils on the grain's lattice, in sprite coordinates, in paint order (a lower leaf over an upper)
  function stampPart(v, ox, oy, G, s) {
    const w = v.w, h = v.h, LW = G.w, LH = G.h, ca = Math.cos(G.rot), sa = Math.sin(G.rot); let mnx = 1e9, mxx = -1e9, mny = 1e9, mxy = -1e9;
    for (const c of [[ox, oy], [ox + w, oy], [ox, oy + h], [ox + w, oy + h]]) { const rx = c[0] * ca + c[1] * sa, ry = -c[0] * sa + c[1] * ca; mnx = Math.min(mnx, rx); mxx = Math.max(mxx, rx); mny = Math.min(mny, ry); mxy = Math.max(mxy, ry); }
    const pad = G.warp + 6, sites = [];
    for (let j = Math.floor((mny - pad) / LH); j <= Math.ceil((mxy + pad) / LH); j++) for (let i = Math.floor((mnx - pad) / LW); i <= Math.ceil((mxx + pad) / LW); i++) {
      const rx = (i + 0.5 + G.jit * (vnoise(i * 3 + 1, j * 5 + 2, s) - 0.5)) * LW, ry = (j + 0.5 + G.jit * (vnoise(i * 7 + 53, j * 11 + 17, s + 3) - 0.5)) * LH;
      let x = rx * ca - ry * sa, y = rx * sa + ry * ca; x += (snoise(x / 9.3, y / 7.1, s + 11) - 0.5) * 2 * G.warp; y += (snoise(x / 7.7, y / 9.9, s + 29) - 0.5) * 2 * G.warp;
      const xi = Math.round(x) - ox, yi = Math.round(y) - oy; if (xi < -6 || yi < -6 || xi >= w + 6 || yi >= h + 6) continue; sites.push({ x: xi, y: yi, i, j });
    }
    sites.sort((A, B) => A.y - B.y || A.x - B.x || A.i - B.i || A.j - B.j);
    const out = [], shapes = G.shapes;
    for (const S of sites) {
      if (!NEAR.some(([dx, dy]) => { const X = S.x + dx, Y = S.y + dy; return X >= 0 && Y >= 0 && X < w && Y < h && v.a[Y * w + X]; })) continue;
      const sh = shapes[Math.floor(vnoise(S.i, S.j, s + 7) * shapes.length) % shapes.length], px = [];
      for (const p of sh.px) { const X = S.x + p[0], Y = S.y + p[1]; if (X >= 0 && Y >= 0 && X < w && Y < h && v.a[Y * w + X]) px.push(Y * w + X); }
      if (px.length) out.push(px);
    }
    return out;
  }
  // OPACITY MAPS (pass 4's traced crown shadow): the ellipsoids and limbs rasterised along a direction, each chord's
  // opacity laid over the depth slices it spans; opAt reads what lies between a point and the light.
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  const BEND = { round: { leaf: 0.80, mass: 0.50, crown: 1.0 }, cone: { leaf: 0.30, mass: 1.40, crown: 0.6 },
    BalsamFir: { leaf: 0.25, mass: 0.70, crown: 1.3 },                 // a smooth cone: the crown's facing leads
    RedSpruce: { leaf: 0.30, mass: 1.70, crown: 0.5 } };               // looser tiers: each tier's own facing leads   // the blend: the leaf's own facing, its mass's, the crown's
  function limbSpheres(out, x0, y0, z0, x1, y1, z1, r0, r1, sig) {
    const n = Math.max(1, Math.ceil(Math.hypot(x1 - x0, y1 - y0, z1 - z0) / Math.max(1.5, Math.min(r0, r1) * 1.2)));
    for (let k = 0; k <= n; k++) { const t = k / n, r = Math.max(0.8, r0 + (r1 - r0) * t); out.push({ x: x0 + (x1 - x0) * t, y: y0 + (y1 - y0) * t, z: z0 + (z1 - z0) * t, a: r, b: r, c: r, sig }); }
  }

  function opMap(prims, dir, tex, K) {
    const w = nrm(dir), hint = Math.abs(w[1]) < 0.9 ? [0, 1, 0] : [1, 0, 0], u = nrm(cross(hint, w)), v = cross(w, u);
    const n = prims.length, PU = new Float32Array(n), PV = new Float32Array(n), PD = new Float32Array(n), PR = new Float32Array(n);
    let u0 = 1e9, u1 = -1e9, v0 = 1e9, v1 = -1e9, d0 = 1e9, d1 = -1e9;
    for (let k = 0; k < n; k++) {
      const p = prims[k], R = Math.max(p.a, p.b, p.c);
      PU[k] = p.x * u[0] + p.y * u[1] + p.z * u[2]; PV[k] = p.x * v[0] + p.y * v[1] + p.z * v[2]; PD[k] = p.x * w[0] + p.y * w[1] + p.z * w[2]; PR[k] = R;
      if (PU[k] - R < u0) u0 = PU[k] - R; if (PU[k] + R > u1) u1 = PU[k] + R;
      if (PV[k] - R < v0) v0 = PV[k] - R; if (PV[k] + R > v1) v1 = PV[k] + R;
      if (PD[k] - R < d0) d0 = PD[k] - R; if (PD[k] + R > d1) d1 = PD[k] + R;
    }
    if (!n) { u0 = v0 = d0 = 0; u1 = v1 = d1 = 1; }
    u0 -= tex; v0 -= tex;
    const gw = Math.max(1, Math.ceil((u1 - u0) / tex) + 2), gh = Math.max(1, Math.ceil((v1 - v0) / tex) + 2), dz = Math.max(1e-3, (d1 - d0) / K), K1 = K + 1;
    const P = new Float32Array(gw * gh * K1);
    for (let k = 0; k < n; k++) {
      const p = prims[k], ia = 1 / (p.a * p.a), ib = 1 / (p.b * p.b), ic = 1 / (p.c * p.c), A = w[0] * w[0] * ia + w[1] * w[1] * ib + w[2] * w[2] * ic, R = PR[k];
      const iu0 = Math.max(0, Math.floor((PU[k] - R - u0) / tex)), iu1 = Math.min(gw - 1, Math.ceil((PU[k] + R - u0) / tex));
      const iv0 = Math.max(0, Math.floor((PV[k] - R - v0) / tex)), iv1 = Math.min(gh - 1, Math.ceil((PV[k] + R - v0) / tex));
      const dens = p.sig * dz;
      for (let iv = iv0; iv <= iv1; iv++) for (let iu = iu0; iu <= iu1; iu++) {
        const du = u0 + (iu + 0.5) * tex - PU[k], dv = v0 + (iv + 0.5) * tex - PV[k];
        const qx = du * u[0] + dv * v[0], qy = du * u[1] + dv * v[1], qz = du * u[2] + dv * v[2];
        const B = 2 * (qx * w[0] * ia + qy * w[1] * ib + qz * w[2] * ic), C = qx * qx * ia + qy * qy * ib + qz * qz * ic - 1, disc = B * B - 4 * A * C;
        if (disc <= 0) continue;
        const sq = Math.sqrt(disc), s0 = (PD[k] + (-B - sq) / (2 * A) - d0) / dz, s1 = (PD[k] + (-B + sq) / (2 * A) - d0) / dz;
        const b = (iv * gw + iu) * K1, k0 = Math.max(0, Math.floor(s0)), k1 = Math.min(K - 1, Math.floor(s1));
        for (let q = k0; q <= k1; q++) { const ov = Math.min(s1, q + 1) - Math.max(s0, q); if (ov > 0) P[b + q] += dens * ov; }
      }
    }
    for (let c = 0; c < gw * gh; c++) { const b = c * K1; let s = 0; P[b + K] = 0; for (let q = K - 1; q >= 0; q--) { s += P[b + q]; P[b + q] = s; } }
    return { u, v, w, u0, v0, d0, dz, K, K1, gw, gh, tex, P };
  }
  function opAt(M_, x, y, z) {
    const pu = x * M_.u[0] + y * M_.u[1] + z * M_.u[2], pv = x * M_.v[0] + y * M_.v[1] + z * M_.v[2], pd = x * M_.w[0] + y * M_.w[1] + z * M_.w[2];
    let kf = (pd - M_.d0) / M_.dz;
    if (kf >= M_.K) return 0;
    if (kf < 0) kf = 0;
    const k = Math.floor(kf), fk = kf - k, fu = (pu - M_.u0) / M_.tex - 0.5, fv = (pv - M_.v0) / M_.tex - 0.5;
    const iu = Math.floor(fu), iv = Math.floor(fv), au = fu - iu, av = fv - iv;
    let o = 0;
    for (let c = 0; c < 4; c++) {
      const cu = iu + (c & 1), cv = iv + (c >> 1);
      if (cu < 0 || cv < 0 || cu >= M_.gw || cv >= M_.gh) continue;
      const wt = ((c & 1) ? au : 1 - au) * ((c >> 1) ? av : 1 - av), b = (cv * M_.gw + cu) * M_.K1;
      o += wt * (M_.P[b + k] + (M_.P[b + k + 1] - M_.P[b + k]) * fk);
    }
    return o;
  }

  // THE LEAVES OF A TREE at rest, read once per tree. For every px of its cell: which mass and which leaf shows, its tone
  // step, and how much of a day's sun gets through to it; per leaf and per mass the normal and the self-shadow step.
  const LEAVES = new Map();
  const WB_ROUND = [0.42, 0.22, 0.36], WB_CONE = [0.50, 0.14, 0.36];                    // pass 4's blend of a leaf's normal: its own lobe, its mass, the crown
  function leavesOf(T) {
    let L = LEAVES.get(T.id); if (L) return L;
    const sp = T.sp, cell = T.cell, W4 = cell.w, H4 = cell.h, N4 = W4 * H4, px = cell.pivot[0], py = cell.pivot[1], cone = !!T.env.cone, info = LEAFINFO[sp.key];
    const G = GRAINS[(T.F && T.F.grain) || sp.grain], E = EDGES[G.edge], eM = eMaxOf(E), sd = (sp.key.length * 13 + Math.round(sp.real * 7)) % 97;
    const SX = (P) => px + P[0], SY = (P) => py - P[2] * CE + P[1] * SE, SZ = (P) => P[2] * SE + P[1] * CE;
    // the wood, as the frame draws it, stands among the leaves and shades them
    const wd = rasterWood(T, REST, 'full', cell), v = { w: W4, h: H4, z: Float32Array.from(wd.depth), a: new Uint8Array(N4), fol: new Uint8Array(N4), mid: new Int32Array(N4).fill(-1), st: new Int32Array(N4).fill(-1), id: new Int32Array(N4).fill(-1), nx: new Float32Array(N4), ny: new Float32Array(N4), nz: new Float32Array(N4), ao: new Float32Array(N4) };
    for (let i = 0; i < N4; i++) if (wd.part[i] >= 0) { v.a[i] = 1; v.id[i] = -2 - wd.part[i]; v.nx[i] = wd.nv[i * 3]; v.ny[i] = wd.nv[i * 3 + 1]; v.nz[i] = wd.nv[i * 3 + 2]; }
    const e0 = T.env, envC = [SX(e0.c), SY(e0.c), SZ(e0.c)], envR = [e0.r[0], Math.hypot(e0.r[2] * CE, e0.r[1] * SE), Math.hypot(e0.r[2] * SE, e0.r[1] * CE)], UPV0 = toView([0, 0, 1]);
    const envN = (X, Y, Z) => { if (!cone) return norm3([(X - envC[0]) / (envR[0] * envR[0]), (Y - envC[1]) / (envR[1] * envR[1]), (Z - envC[2]) / (envR[2] * envR[2])]);
      const b = [envC[0] - UPV0[0] * e0.r[2], envC[1] - UPV0[1] * e0.r[2], envC[2] - UPV0[2] * e0.r[2]], d = [X - b[0], Y - b[1], Z - b[2]], t = d[0] * UPV0[0] + d[1] * UPV0[1] + d[2] * UPV0[2], r = [d[0] - t * UPV0[0], d[1] - t * UPV0[1], d[2] - t * UPV0[2]], rl = Math.hypot(r[0], r[1], r[2]); if (rl < 1e-3) return UPV0.slice();
      const hc = e0.r[2] * 2; return norm3([r[0] / rl * hc + UPV0[0] * e0.r[0], r[1] / rl * hc + UPV0[1] * e0.r[0], r[2] / rl * hc + UPV0[2] * e0.r[0]]); };
    const parts = [], prims = [], sig = sp.sigma || 0.06, WB = cone ? WB_CONE : WB_ROUND; let nid = 0, nst = 1;
    for (const C of T.clumps) for (const e of [{ o: [0, 0, 0], r: C.r }].concat(C.lobes)) { const q = add(C.c, e.o), p = { m: C.m, id: nid++, x: SX(q), y: SY(q), z: SZ(q), a: e.r[0], b: Math.hypot(e.r[2] * CE, e.r[1] * SE), c: Math.hypot(e.r[2] * SE, e.r[1] * CE), sig }; prims.push(p); }
    const all = prims.slice(); for (const l of T.limbs) { if (l.spray || l.inner) continue; const m = bez(l.a, l.c, l.b, 0.5); for (const [p, q, r, s] of [[l.a, m, l.r0, (l.r0 + l.r1) / 2], [m, l.b, (l.r0 + l.r1) / 2, l.r1]]) limbSpheres(all, SX(p), SY(p), SZ(p), SX(q), SY(q), SZ(q), r, s, 0.35); }
    const SKYD = [[UPV0, 2], [toView(norm3([0.7, 0, 0.7])), 1], [toView(norm3([-0.7, 0, 0.7])), 1], [toView(norm3([0, 0.7, 0.7])), 1], [toView(norm3([0, -0.7, 0.7])), 1]], maps = SKYD.map(([d]) => opMap(all, d, 3, 16));
    const vis = (X, Y, Z, n) => { let s = 0; for (let d = 0; d < 5; d++) s += SKYD[d][1] * Math.exp(-opAt(maps[d], X + n[0] * 1.5, Y + n[1] * 1.5, Z + n[2] * 1.5)); return s / 6; };
    for (const C of T.clumps) {
      const ps = prims.filter(p => p.m === C.m), pd = eM + 2; let x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9, sw = 0; const fc = [0, 0, 0];
      for (const p of ps) { x0 = Math.min(x0, p.x - p.a * 1.3 - pd); x1 = Math.max(x1, p.x + p.a * 1.3 + pd); y0 = Math.min(y0, p.y - p.b * 1.3 - pd); y1 = Math.max(y1, p.y + p.b * 1.3 + pd); const w = p.a * p.b * p.c; sw += w; fc[0] += p.x * w; fc[1] += p.y * w; fc[2] += p.z * w; }
      x0 = Math.floor(x0); y0 = Math.floor(y0); const w = Math.ceil(x1) - x0 + 1, h = Math.ceil(y1) - y0 + 1, n = w * h, b = { w, h, z: new Float32Array(n).fill(-1e9), a: new Uint8Array(n), id: new Int32Array(n).fill(-1), nx: new Float32Array(n), ny: new Float32Array(n), nz: new Float32Array(n) };
      for (const p of ps) blob(b, p.x - x0, p.y - y0, p.z, p.a, p.b, p.c, p.id, p.id % 191 + 1, E);
      for (let q = 0; q < 3; q++) fc[q] /= sw || 1; const f = [1, 1, 1]; for (const p of ps) { f[0] = Math.max(f[0], Math.abs(p.x - fc[0]) + p.a); f[1] = Math.max(f[1], Math.abs(p.y - fc[1]) + p.b); f[2] = Math.max(f[2], Math.abs(p.z - fc[2]) + p.c); }
      const ao = new Float32Array(n);
      for (let i = 0; i < n; i++) { if (!b.a[i]) continue; const X = x0 + (i % w) + 0.5, Y = y0 + ((i / w) | 0) + 0.5, Z = b.z[i], nF = norm3([(X - fc[0]) / (f[0] * f[0]), (Y - fc[1]) / (f[1] * f[1]), (Z - fc[2]) / (f[2] * f[2])]), nC = envN(X, Y, Z);
        const q = norm3([0, 1, 2].map(k => WB[0] * [b.nx[i], b.ny[i], b.nz[i]][k] + WB[1] * nF[k] + WB[2] * nC[k])); b.nx[i] = q[0]; b.ny[i] = q[1]; b.nz[i] = q[2]; ao[i] = vis(X, Y, Z, q);
        const cx = x0 + (i % w), cy = y0 + ((i / w) | 0); if (cx < 0 || cy < 0 || cx >= W4 || cy >= H4) continue; const j = cy * W4 + cx; if (Z <= v.z[j]) continue;
        v.z[j] = Z; v.nx[j] = q[0]; v.ny[j] = q[1]; v.nz[j] = q[2]; v.a[j] = 1; v.fol[j] = 1; v.id[j] = b.id[i]; v.mid[j] = C.m; v.st[j] = -1; v.ao[j] = ao[i]; }
      for (const sp2 of stampPart(b, x0, y0, G, sd)) { const s = nst++; let a = 0, c = 0, d = 0, o = 0; for (const i of sp2) { a += b.nx[i]; c += b.ny[i]; d += b.nz[i]; o += ao[i]; } const nn = norm3([a, c, d]); o /= sp2.length;
        for (const i of sp2) { const cx = x0 + (i % w), cy = y0 + ((i / w) | 0); if (cx < 0 || cy < 0 || cx >= W4 || cy >= H4) continue; const j = cy * W4 + cx, Z = b.z[i];
          if (v.fol[j] && v.mid[j] === C.m) { if (Z > v.z[j]) v.z[j] = Z; } else if (Z > v.z[j]) v.z[j] = Z; else continue;     // over its own mass: paint order; over anything else: depth
          v.nx[j] = nn[0]; v.ny[j] = nn[1]; v.nz[j] = nn[2]; v.a[j] = 1; v.fol[j] = 1; v.id[j] = b.id[i]; v.mid[j] = C.m; v.st[j] = s; v.ao[j] = o; } }
    }
    for (let i = 0; i < N4; i++) if (v.a[i] && !v.fol[i]) v.ao[i] = 0.45 + 0.55 * Math.exp(-opAt(maps[0], (i % W4) + 0.5 + v.nx[i] * 1.5, ((i / W4) | 0) + 0.5 + v.ny[i] * 1.5, v.z[i] + v.nz[i] * 1.5));
    // a day of suns
    const isF = (j) => v.fol[j] === 1, step = new Uint8Array(N4), useMass = new Uint8Array(N4), mass = new Map(), stamp = new Map(), sv = new Float32Array(N4);
    const suns = DAY_SUNS.map(([az, el]) => { const V = toView(dirOf(az, el)), M_ = opMap(all, V, 2, 32), S = new Float32Array(N4); for (let j = 0; j < N4; j++) if (v.a[j]) S[j] = Math.exp(-opAt(M_, (j % W4) + 0.5 + v.nx[j] * 2, ((j / W4) | 0) + 0.5 + v.ny[j] * 2, v.z[j] + v.nz[j] * 2)); return { V, T: S }; });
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
    const cyc = (cy0 + cy1) / 2, ryc = Math.max(4, (cy1 - cy0) / 2);
    const crownN = (x, y) => { const yy = clamp(Math.round(y), cy0, cy1), u = clamp((x - cxr[yy]) / hwr[yy], -1, 1);
      const w = cone ? -0.30 : clamp((y - cyc) / ryc, -1, 1) * 0.45 - 0.20; return norm3([u * 0.95, w, Math.sqrt(Math.max(0.06, 1 - u * u * 0.9 - w * w))]); };
    const massN = (M, x, y) => { const u = clamp((x - M.cx) / M.rx, -1, 1), w = clamp((y - M.cy) / M.ry, -1, 1), d = u * u + w * w, k = d > 1 ? 1 / Math.sqrt(d) : 1;
      return [u * k, w * k, Math.sqrt(Math.max(0, 1 - d * k * k))]; };
    const B = BEND[sp.key] || (cone ? BEND.cone : BEND.round), bend = (a, b, c) => norm3([0, 1, 2].map(q => a[q] * B.leaf + b[q] * B.mass + c[q] * B.crown));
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
    L = { v, pivot: { x: px, y: py }, step, useMass, mass, stamp, sv, suns }; LEAVES.set(T.id, L); if (LEAVES.size > 10) LEAVES.delete(LEAVES.keys().next().value);
    return L;
  }
  // THE WOOD of a tree in one pose, px of its cell: pass 6's raster of its limbs (spheres along each limb, the nearest
  // wins; the normal steps in flat strips across the limb), with the ground new: what lies under it is not drawn, so a
  // root goes into the earth along its own curve and a trunk has no cut end. A FACE is a flat sawn or broken end.
  const REST = { at: (p) => p, id: true };
  function rasterWood(T, pose, shape, cell) {
    const W = cell.w, Hh = cell.h, px = cell.pivot[0], py = cell.pivot[1], N = W * Hh, parts = [];
    const depth = new Float32Array(N).fill(-1e9), part = new Int16Array(N).fill(-1), face = new Uint8Array(N), mat = new Uint8Array(N), hz = new Float32Array(N), nv = new Float32Array(N * 3), wr = new Float32Array(N);
    const ga = new Float32Array(N), gc = new Float32Array(N), gch = new Int16Array(N);   // bark grain: px along the limb (from its chain's start), px across it, chain id
    // a CHAIN is a run of limbs, each starting where the last ended (the trunk's segments, a scaffold's): the grain runs
    // on along it unbroken. A limb that forks off a point another already continues from starts a chain of its own.
    const chainAt = new Map(), kq = (q) => q.map(v => Math.round(v * 4)).join(','); let li = -1;
    for (const L of T.limbs) {
      li++;
      if (L.spray && shape === 'full') continue;                       // the twig spray shows only where leaves are thin or gone
      const a = L.a, c = L.c, b = L.b, lg = L.level > 0 ? L.g : 0;   // each sampled point is posed, so the foot is exactly still
      const pid = parts.length; parts.push({ kind: 'limb', mat: L.mat, limb: L, c: pose.at(bez(a, c, b, 0.5), lg), orderByte: 0, g: L.g, level: L.level });
      const len = len3(sub(b, a)) + len3(sub(c, mul(add(a, b), 0.5))), steps = Math.max(2, Math.ceil(len * 2.2));
      const prev = chainAt.get(kq(a)), chain = prev && !prev.used ? prev.chain : li; if (prev) prev.used = true; parts[pid].chain = chain;
      let arc = prev ? prev.arc : 0, prx = 0, pry = 0;
      for (let s = 0; s <= steps; s++) {
        const t = s / steps, R0 = bez(a, c, b, t), P = pose.at(R0, lg), r = lerp(L.r0, L.r1, t);
        { const rx = R0[0], ry = -R0[2] * CE + R0[1] * SE; if (s > 0) arc += Math.hypot(rx - prx, ry - pry); prx = rx; pry = ry; }   // px along the limb, at rest
        const sx = px + P[0], sy = py - P[2] * CE + P[1] * SE, dP = P[1] * CE + P[2] * SE;
        const Tg = [2 * (1 - t) * (c[0] - a[0]) + 2 * t * (b[0] - c[0]), 2 * (1 - t) * (c[1] - a[1]) + 2 * t * (b[1] - c[1]), 2 * (1 - t) * (c[2] - a[2]) + 2 * t * (b[2] - c[2])];
        let tx = Tg[0], ty = -Tg[2] * CE + Tg[1] * SE; { const an = Math.round(Math.atan2(ty, tx) / AXIS_STEP) * AXIS_STEP; tx = Math.cos(an); ty = Math.sin(an); }   // the limb's axis on screen, in 16 directions
        const rr = Math.max(r, 0.6), x0 = Math.floor(sx - rr), x1 = Math.ceil(sx + rr), y0 = Math.floor(sy - rr), y1 = Math.ceil(sy + rr), snap = rr >= 2.5;
        for (let Y = y0; Y <= y1; Y++) for (let X = x0; X <= x1; X++) {
          if (X < 0 || Y < 0 || X >= W || Y >= Hh) continue;
          const dx = X - sx, dy = Y - sy, d2 = dx * dx + dy * dy; if (d2 > rr * rr && !(rr < 1 && Math.round(sx) === X && Math.round(sy) === Y)) continue;
          const dz = Math.sqrt(Math.max(0, rr * rr - d2)); if (P[2] < rr * 2 && P[2] - dy * CE + dz * SE < -0.01) continue;   // under the ground
          const i = Y * W + X, dd = dP + dz; if (dd <= depth[i]) continue;
          if (L.clip) { const gy = Y - py, q = L.clip, n = q.n; if (n[0] * (X - px - q.c[0]) + n[1] * (gy * SE + dd * CE - q.c[1]) + n[2] * (-gy * CE + dd * SE - q.c[2]) > 0.2) continue; }   // sawn off here
          let nx, ny;
          if (!snap) { nx = 0; ny = -0.45; }                              // a twig is one tone: it faces the camera, a little up
          else { const e = dx * -ty + dy * tx, es = Math.round(clamp(Math.floor(e / 2) * 2 + 1, -rr, rr) / rr * 5) / 5; nx = -ty * es; ny = tx * es; }   // across the axis, in 2 px steps
          const l2 = nx * nx + ny * ny, k = l2 > 0.92 ? Math.sqrt(0.92 / l2) : 1; nx *= k; ny *= k;
          depth[i] = dd; part[i] = pid; face[i] = ny < -0.35 ? FACE.TOP : FACE.FRONT; mat[i] = L.mat; hz[i] = P[2];
          nv[i * 3] = nx; nv[i * 3 + 1] = ny; nv[i * 3 + 2] = Math.sqrt(Math.max(0, 1 - nx * nx - ny * ny)); wr[i] = r;
          ga[i] = arc + dx * tx + dy * ty; gc[i] = dx * -ty + dy * tx; gch[i] = chain;
        }
      }
      chainAt.set(kq(b), { chain, arc, used: false });
    }
    return { parts, depth, part, face, mat, hz, nv, wr, ga, gc, gch };
  }

  function frame(key, o) {
    o = o || {};
    const sp = need(key), T = model(key, o), size = T.size, info = LEAFINFO[key];
    const state = o.state || null, shape = o.shape || (state ? STATES[state].shape : 'full');
    if (sp.shapes.indexOf(shape) < 0) throw new Error('TreeRig7: ' + key + ' has no shape "' + shape + '"');
    const stiff = (state ? STATES[state].wind : shape === 'bare' ? STATES.bare.wind : shape === 'fall' ? STATES.fall.wind : shape === 'thin' ? STATES.leafout.wind : 1) * (1 - (1 - SNOW_WIND) * clamp(o.snow || 0, 0, 1));
    const pose = poseFn(T, o.sway | 0, o.wind, stiff);
    const cell = T.cell, W = cell.w, Hh = cell.h, px = cell.pivot[0], py = cell.pivot[1], N = W * Hh;
    const wd = rasterWood(T, pose, shape, cell), { parts, depth, part, face, mat, hz, nv, wr, ga, gc, gch } = wd;
    const occ = new Uint8Array(N), brk = new Uint8Array(N), leaf = new Int32Array(N).fill(-1), order = new Uint8Array(N);
    const setN = (i, a, b, c) => { nv[i * 3] = a; nv[i * 3 + 1] = b; nv[i * 3 + 2] = c; };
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
    if (shape !== 'bare') {
      const L4 = leavesOf(T), v = L4.v, byM = new Map();
      for (const C of T.clumps) {
        if (shape === 'fall' && !sp.fallThin && !(C.order > 0.5)) continue;   // leaf-fall by whole masses (the apple: by leaves, below)
        const M = L4.mass.get(C.m); if (!M) continue;
        const cc = pose.at(C.c, C.g), pid = parts.length;
        parts.push({ kind: 'clump', mat: C.mat, clump: C, c: cc, orderByte: C.orderByte, g: C.g, m: C.m, nm: M.n, occ: M.occ,
          dx: Math.round(cc[0] - C.c[0]), dy: Math.round(-(cc[2] - C.c[2]) * CE + (cc[1] - C.c[1]) * SE), dz: (cc[1] - C.c[1]) * CE + (cc[2] - C.c[2]) * SE });
        byM.set(C.m, pid);
      }
      for (let y = 0; y < Hh; y++) for (let x = 0; x < W; x++) {
        const j = y * W + x; if (!v.fol[j]) continue;
        const pid = byM.get(v.mid[j]); if (pid == null) continue;
        const s = v.st[j]; if (shape === 'thin' && !thinKeep(L4, s, x, y, v.mid[j], THIN_KEEP)) continue;
        if (shape === 'fall' && sp.fallThin && !thinKeep(L4, s, x, y, v.mid[j], sp.fallThin)) continue;   // FALL THIN (the apple): every mass keeps sp.fallThin of its leaves, so what is left is scattered over the whole crown
        const P = parts[pid], X = x + P.dx, Y = y + P.dy; if (X < 0 || Y < 0 || X >= W || Y >= Hh) continue;
        const i = Y * W + X, d = v.z[j] + P.dz; if (d <= depth[i]) continue;
        depth[i] = d; part[i] = pid; face[i] = FACE.FRONT; mat[i] = P.mat; hz[i] = P.c[2]; brk[i] = L4.step[j]; wr[i] = 0;
        if (L4.useMass[j]) { setN(i, P.nm[0], P.nm[1], P.nm[2]); occ[i] = P.occ; leaf[i] = -1; order[i] = P.orderByte; }
        else { const S = L4.stamp.get(s), sn = S.n; setN(i, sn[0], sn[1], sn[2]); occ[i] = S.occ; leaf[i] = s; order[i] = clamp(Math.round(P.orderByte + (lh(s, 3, 555) - 0.5) * TURN_SPREAD), 1, 254); }
      }
    }
    // wood self-shadow (pass 6's rule). A full crown: the day-sun reach at the limb's own place (the crown's shadow on its
    // limbs; wood hidden under leaves at rest is buried, two steps). Any other shape: the share of a cone above the pixel
    // that is crown, so a limb under what leaves remain is a step or two down and the open trunk is not.
    const L4w = shape === 'full' ? leavesOf(T) : null;
    for (let Y = 0; Y < Hh; Y++) for (let X = 0; X < W; X++) {
      const i = Y * W + X; if (part[i] < 0 || parts[part[i]].kind !== 'limb') continue; let n = 0, t = 0;
      { const fol = (x, y) => x >= 0 && y >= 0 && x < W && y < Hh && part[y * W + x] >= 0 && parts[part[y * W + x]].kind === 'clump'; let l = 0, r = 0, u = 0;   // BURIED: wood seen through a gap in the crown
        for (let d = 1; d <= BURY_PX; d++) { if (fol(X - d, Y)) l = 1; if (fol(X + d, Y)) r = 1; if (fol(X, Y - d)) u = 1; }
        if (l && r && u) { occ[i] = 2; continue; } }
      if (L4w && L4w.v.a[i]) { if (L4w.v.fol[i]) { occ[i] = 2; continue; }
        let a = 0, w = 0; for (const S of L4w.suns) { const f = Math.max(0.05, nv[i * 3] * S.V[0] + nv[i * 3 + 1] * S.V[1] + nv[i * 3 + 2] * S.V[2]); a += f * S.T[i]; w += f; }
        const q = a / w; occ[i] = q >= WOOD_VIS_OCC[0] ? 0 : q >= WOOD_VIS_OCC[1] ? 1 : 2; continue; }
      for (let k = 2; k <= WOOD_REACH; k += 2) { const y = Y - k; if (y < 0) break;
        for (const f of [-0.5, 0, 0.5]) { const x = X + Math.round(f * k); if (x < 0 || x >= W) continue; t++; const j = y * W + x; if (part[j] >= 0 && parts[part[j]].kind === 'clump') n++; } }
      const sh = t ? n / t : 0; occ[i] = sh >= WOOD_OCC[1] ? 2 : sh >= WOOD_OCC[0] ? 1 : 0;
    }
    const fr = { key, sp, T, habit: T.habit, size, shape, state, variant: T.variant, sway: o.sway | 0, w: W, h: Hh, pivot: cell.pivot.slice(), cell,
      depth, part, face, mat, hz, nv, occ, brk, leaf, order, wr, chain: gch, parts, wood, removed: 0, merged: 0, leaves: 0, loose: 0, hung: 0, cutWood: 0 };
    if (sp.dead) dressDead(fr);
    tidy(fr);
    if (shape === 'full' && !sp.evergreen) holdNumbers(fr);
    if (sp.fruit && !o.unripe) { if (sp.berries) { if (shape !== 'thin') bearBerries(fr, pose); } else if (shape === 'full') bearFruit(fr); }
    finish(fr);
    return fr;
  }

  // ---- DEAD WOOD'S FACES AND MOSS ---------------------------------------------------------------------
  // Flat faces (a sawn end, a hollow, a root plate's earth), each one plane with one facing; and moss in flat patches on
  // the upper side of thick wood. Neither is a painted light: they take the ramp's own tones like everything else.
  const FACE_ID = 9000;
  function dressDead(fr) {
    const T = fr.T, W = fr.w, Hh = fr.h, N = W * Hh, px = fr.pivot[0], py = fr.pivot[1], parts = fr.parts, one = (mat, c, m) => { parts.push({ kind: 'clump', mat, clump: { c, r: [1, 1, 1], order: 0, lobes: [], m, dead: true }, c, orderByte: 0, g: 0, m, nm: [0, 0, 1], occ: 0 }); return parts.length - 1; };
    T.discs.forEach((D, di) => {
      const n = D.n, vn = toView(n), k = n[1] * CE + n[2] * SE; if (k < 0.03) return; const u = norm3(Math.abs(n[2]) > 0.9 ? [1, 0, 0] : [-n[1], n[0], 0]), w = [n[1] * u[2] - n[2] * u[1], n[2] * u[0] - n[0] * u[2], n[0] * u[1] - n[1] * u[0]];
      const wood = D.mat === MAT.BARK, pid = wood ? parts.length : one(D.mat, D.c, D.rim ? FACE_ID : FACE_ID + di); if (!wood) parts[pid].clump.shed = D.rim ? 0 : n[2] > 0.8 ? 1 : 2; if (wood) parts.push({ kind: 'limb', mat: D.mat, limb: { a: D.c, b: D.c, c: D.c, r0: 1, r1: 1, level: 0, g: 0, mat: D.mat }, c: D.c, orderByte: 0, g: 0, level: 0, chain: 9000 + di });
      const sx = px + D.c[0], sy = py - D.c[2] * CE + D.c[1] * SE, q = D.r * 1.1 + 2;
      for (let Y = Math.floor(sy - q); Y <= sy + q; Y++) for (let X = Math.floor(sx - q); X <= sx + q; X++) { if (X < 0 || Y < 0 || X >= W || Y >= Hh) continue;
        const gx = X - px, gy = Y - py, d = -(n[0] * (gx - D.c[0]) + n[1] * (gy * SE - D.c[1]) + n[2] * (-gy * CE - D.c[2])) / k, P = [gx, gy * SE + d * CE, -gy * CE + d * SE], v = sub(P, D.c), a = v[0] * u[0] + v[1] * u[1] + v[2] * u[2], b = v[0] * w[0] + v[1] * w[1] + v[2] * w[2], R = Math.hypot(a, b), an = Math.atan2(b, a);
        if (R > (D.rim ? D.rim(an) : D.r) || P[2] < 0) continue; const i = Y * W + X; if (d <= fr.depth[i] - (D.rim ? 0 : 1.5)) continue;
        fr.depth[i] = d; fr.part[i] = pid; fr.mat[i] = D.mat; fr.face[i] = FACE.TOP; fr.hz[i] = P[2]; fr.wr[i] = D.heart && R >= D.r * D.heart ? D.r : 0; fr.occ[i] = 0; fr.leaf[i] = wood ? -1 : FACE_ID + di; fr.order[i] = 0; if (wood) fr.chain[i] = 9000 + di + (fr.wr[i] > 0 ? 500 : 0);
        fr.nv[i * 3] = vn[0]; fr.nv[i * 3 + 1] = vn[1]; fr.nv[i * 3 + 2] = vn[2];
        fr.brk[i] = D.heart ? (R < D.r * D.heart ? STEP.DEEP : STEP.NONE) : D.rings ? (D.r > 5 && ((R > D.r * 0.46 && R < D.r * 0.64) || R < D.r * 0.13) ? STEP.DARK : STEP.NONE) : D.clods && lh(Math.floor((a + 90) / 7), Math.floor((b + 90 + lh(Math.floor((a + 90) / 7), 1, 5) * 5) / 5), 977) < 0.42 ? STEP.DARK : D.step; } });
    // moss: flat patches, wider than deep, on thick wood that faces up; a stump's and a standing trunk's also low on the bole
    const share = T.ev.moss == null ? T.F.moss || 0 : T.ev.moss; if (!share) return; const cand = []; let area = 0;
    for (let i = 0; i < N; i++) { if (fr.part[i] < 0 || parts[fr.part[i]].kind !== 'limb' || fr.wr[i] < 2.4 || (T.F.hollow && (fr.chain[i] >= 9000 || py - ((i / W) | 0) > T.trunkR * T.F.tall * 0.42))) continue; area++; const low = -(((i / W) | 0) - py) < T.trunkR * 2.4; if (fr.nv[i * 3 + 1] < -0.45 || (low && !T.sp.lying && fr.nv[i * 3] < 0.2)) cand.push(i); }
    cand.sort((a, b) => lh(a, T.variant, 811) - lh(b, T.variant, 811)); let done = 0, id = 0; const was = new Uint8Array(N);
    for (const c of cand) { if (done >= area * share) break; if (was[c]) continue; const cx = c % W, cy = (c / W) | 0, rx = 2.5 + lh(c, 5, 821) * 5, ry = 1.4 + lh(c, 6, 821) * 1.6, L = parts[fr.part[c]].limb, sx = L.b[0] - L.a[0], sy = -(L.b[2] - L.a[2]) * CE + (L.b[1] - L.a[1]) * SE, sl = Math.hypot(sx, sy) || 1, ux = sx / sl, uy = sy / sl, px2 = [];
      for (let Y = cy - 8; Y <= cy + 8; Y++) for (let X = cx - 8; X <= cx + 8; X++) { if (X < 0 || Y < 0 || X >= W || Y >= Hh) continue; const i = Y * W + X, dx = X - cx, dy = Y - cy, a = dx * ux + dy * uy, b = dy * ux - dx * uy; if ((a / rx) ** 2 + (b / ry) ** 2 > 1 || was[i] || fr.part[i] < 0 || parts[fr.part[i]].kind !== 'limb' || fr.wr[i] < 2.4 || (T.F.hollow && (fr.chain[i] >= 9000 || py - ((i / W) | 0) > T.trunkR * T.F.tall * 0.42))) continue; px2.push(i); }
      if (px2.length < 6) continue; const z = fr.hz[c], m = FACE_ID + 100 + id, pid = one(MAT.FOL_A, [cx - px, 0, z], m), up = parts[pid].clump.shed = fr.nv[c * 3 + 1] < -0.45 ? 1 : 2, nn = [fr.nv[c * 3], fr.nv[c * 3 + 1], fr.nv[c * 3 + 2]]; id++;
      for (const i of px2) { was[i] = 1; done++; fr.part[i] = pid; fr.mat[i] = MAT.FOL_A; fr.leaf[i] = m; fr.brk[i] = STEP.NONE; fr.order[i] = 0; fr.nv[i * 3] = nn[0]; fr.nv[i * 3 + 1] = nn[1]; fr.nv[i * 3 + 2] = nn[2]; } }
  }

  // ---- FRUIT (the apple) ------------------------------------------------------------------------------
  // A few apples, placed, never confetti: on each folA leaf mass (whose ramp the fruit wears in every state but the
  // ripe one, so the apples are only there to see when ripe) up to FRUIT_PER mass (one more on a mass on the near half
  // of the crown, south of the trunk), each a flat cluster of the FRUIT material, 3 x 3 where the mass holds it (every
  // other apple tries) and 2 x 2 on one leaf otherwise, inside the crown (every pixel round it is the same mass), in the
  // lower part of the mass (its lowest FRUIT_LOW: apples hang), at least FRUIT_GAP px from the next. It keeps its leaf's
  // normal, self-shadow and turn order, so it is one tone of red under any sun; a placement that would leave any pixel
  // round it a single pixel of its own value is not made.
  const FRUIT_PER = [1, 1, 2, 2], FRUIT_LOW = 0.7, FRUIT_GAP = 5;
  function bearFruit(fr) {
    const W = fr.w, Hh = fr.h, N = W * Hh, part = fr.part, parts = fr.parts, placed = [], isC = (i) => part[i] >= 0 && parts[part[i]].kind === 'clump', box = new Map();
    for (let i = 0; i < N; i++) { if (!isC(i)) continue; const p = part[i], y = (i / W) | 0; let b = box.get(p); if (!b) box.set(p, b = [y, y]); if (y < b[0]) b[0] = y; if (y > b[1]) b[1] = y; }
    for (const [pid, b] of box) {
      const P = parts[pid]; if (P.mat !== MAT.FOL_A) continue;
      const want = FRUIT_PER[Math.floor(lh(P.m, fr.variant, 71) * FRUIT_PER.length)] + (P.clump && P.clump.c[1] > 0 ? 1 : 0), yLow = b[0] + (b[1] - b[0]) * (1 - FRUIT_LOW), cand = [];
      for (let i = 0; i < N; i++) { if (part[i] !== pid || fr.leaf[i] < 0) continue; const x = i % W, y = (i / W) | 0; if (y < yLow || x < 2 || x > W - 5 || y < 2 || y > Hh - 5) continue;
        let inside = true; for (let dy = -1; dy <= 2 && inside; dy++) for (let dx = -1; dx <= 2; dx++) if (part[i + dy * W + dx] !== pid) { inside = false; break; }
        if (inside) cand.push(i); }
      cand.sort((a, c) => lh(a, P.m, 73) - lh(c, P.m, 73)); let n = 0;
      for (const i of cand) { if (n >= want) break; const x = i % W, y = (i / W) | 0; if (placed.some(([px, py]) => Math.abs(px - x) < FRUIT_GAP && Math.abs(py - y) < FRUIT_GAP)) continue;
        const tryAt = (s) => { const q = []; for (let dy = 0; dy < s; dy++) for (let dx = 0; dx < s; dx++) q.push(i + dy * W + dx); return q.every(j => part[j] === pid && fr.mat[j] === P.mat) && fruitAt(fr, q, i, [fr.nv[i * 3], fr.nv[i * 3 + 1], fr.nv[i * 3 + 2]]); };   // one apple is one flat shape: every pixel takes the anchor leaf's normal, self-shadow, turn order and leaf
        if (!((placed.length % 2 === 0 && tryAt(3)) || tryAt(2))) continue;
        placed.push([x, y]); n++; }
    }
    fr.fruit = placed.length;
  }
  // BERRIES (the mountain ash): flat-topped heads at the twig ends, the white flowers of early summer and the red berries
  // after them. A head hangs on wood, so it is in the leafy picture and in the bare one at the same place, and nothing
  // jumps when the leaves fall. Each is one flat cluster of the FRUIT material (BERRY: its rows, px), BERRY_PER px of
  // crown apart from the next at the least.
  const BERRY = [[[0, 5], [0, 5], [1, 3]], [[0, 4], [0, 4]], [[0, 4], [0, 4], [1, 2]], [[0, 3], [0, 3]]], BERRY_GAP = [8, 6], BERRY_PER = 190, BERRY_FACE = [-0.2, -0.55, 0.811], HEADS = new Map();
  function berrySpots(T) {
    let H = HEADS.get(T.id); if (H) return H; const q = { habit: T.habit, size: T.size, variant: T.variant, unripe: true }, full = frame(T.key, Object.assign({ shape: 'full' }, q)), bare = frame(T.key, Object.assign({ shape: 'bare' }, q));
    const W = full.w, N = W * full.h, cand = [], put = []; let area = 0;
    for (let i = 0; i < N; i++) { if (full.part[i] < 0 || full.parts[full.part[i]].kind !== 'clump') continue; area++; if (bare.part[i] >= 0 && bare.mat[i] === MAT.TWIG && full.leaf[i] >= 0) cand.push(i); }
    cand.sort((a, b) => lh(a, 7, 733) - lh(b, 7, 733)); H = []; const want = Math.round(area / BERRY_PER);
    for (const i of cand) { if (H.length >= want) break; const x = i % W, y = (i / W) | 0; if (put.some(([a, b]) => Math.abs(a - x) < BERRY_GAP[0] && Math.abs(b - y) < BERRY_GAP[1])) continue;
      const rows = BERRY[Math.floor(lh(i, 3, 739) * BERRY.length)], w = rows[0][1], x0 = x - (w >> 1), px = []; rows.forEach(([a, n], k) => { for (let c = 0; c < n; c++) px.push([x0 + a + c, y + k]); });
      const pid = full.part[i]; if (!px.every(([X, Y]) => X > 1 && Y > 1 && X < W - 2 && Y < full.h - 2 && full.part[Y * W + X] >= 0 && full.parts[full.part[Y * W + X]].kind === 'clump')) continue;
      if (LEAF_STEPS.some(l => { const on = px.filter(([X, Y]) => full.order[Y * W + X] > l.cut).length; return on > 0 && on < px.length; })) continue;   // at every leaf step a head is behind the leaves altogether or out in the open altogether
      put.push([x, y]); H.push({ at: i, px, m: full.parts[pid].m }); }
    HEADS.set(T.id, H); if (HEADS.size > 24) HEADS.delete(HEADS.keys().next().value); return H;
  }
  // ONE FLAT CLUSTER of the FRUIT material over the pixels ix. `at` is the pixel it hangs from (its part, order and depth),
  // nv its facing. A leaf it cuts keeps a 2 x 2 of itself, or what is left of it (CUT_PX at the most) goes into the
  // cluster; a cluster that would leave a pixel alone in its tone, or a bigger scrap, is not made.
  const CUT_PX = 4;
  function fruitAt(fr, ix, at, nv, id) {
    const W = fr.w, N = W * fr.h, isC = (i) => fr.part[i] >= 0 && fr.parts[fr.part[i]].kind === 'clump', kv = (i) => fr.part[i] < 0 ? '' : keyOf(fr, i) + '|' + fr.mat[i] + '|' + fr.order[i];   // (with its place in line: it is not alone at a leaf step either)
    const lone = (i) => { if (fr.part[i] < 0) return false; const x = i % W, k = kv(i); for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { if ((!dx && !dy) || (isC(i) && dx && dy)) continue; const j = i + dy * W + dx; if (x + dx >= 0 && x + dx < W && j >= 0 && j < N && kv(j) === k) return false; } return true; };
    const piece = (j0) => { const l = fr.leaf[j0], seen = new Set([j0]), st = [j0], same = (j) => j >= 0 && j < N && isC(j) && fr.mat[j] !== MAT.FRUIT && fr.leaf[j] === l; let two = false; while (st.length) { const i = st.pop(), x = i % W; if (x < W - 1 && same(i + 1) && same(i + W) && same(i + W + 1)) two = true; for (const j of [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, i - W, i + W]) if (same(j) && !seen.has(j)) { seen.add(j); st.push(j); } } return two ? null : seen; };
    const ringOf = (S) => { const r = new Set(); for (const i of S) for (let b = -1; b <= 1; b++) for (let a = -1; a <= 1; a++) { const j = i + b * W + a; if (j >= 0 && j < N && !S.has(j)) r.add(j); } return r; };
    const P = fr.part[at], lf = isC(at) ? id == null ? fr.leaf[at] : id : -1, od = fr.order[at], dp = fr.depth[at], z = fr.hz[at], fc = isC(at) ? fr.face[at] : FACE.FRONT, oc = isC(at) ? fr.occ[at] : 0, keep = new Map(), was = new Map(), S = new Set(ix);
    const put = (j) => { if (!keep.has(j)) keep.set(j, [fr.part[j], fr.mat[j], fr.brk[j], fr.leaf[j], fr.occ[j], fr.order[j], fr.face[j], fr.depth[j], fr.hz[j], fr.wr[j], fr.nv[j * 3], fr.nv[j * 3 + 1], fr.nv[j * 3 + 2]]);
      fr.part[j] = P; fr.mat[j] = MAT.FRUIT; fr.brk[j] = STEP.NONE; fr.leaf[j] = lf; fr.occ[j] = oc; fr.order[j] = od; fr.face[j] = fc; if (fr.depth[j] < dp) fr.depth[j] = dp; fr.hz[j] = z; fr.wr[j] = 0; for (let c = 0; c < 3; c++) fr.nv[j * 3 + c] = nv[c]; };
    const undo = () => { for (const [j, K] of keep) { fr.part[j] = K[0]; fr.mat[j] = K[1]; fr.brk[j] = K[2]; fr.leaf[j] = K[3]; fr.occ[j] = K[4]; fr.order[j] = K[5]; fr.face[j] = K[6]; fr.depth[j] = K[7]; fr.hz[j] = K[8]; fr.wr[j] = K[9]; for (let c = 0; c < 3; c++) fr.nv[j * 3 + c] = K[10 + c]; } return false; };
    for (const j of ringOf(ringOf(S))) was.set(j, lone(j)); for (const j of ringOf(S)) was.set(j, lone(j));
    ix.forEach(put);
    for (const j of ringOf(new Set(ix))) { if (!isC(j) || fr.leaf[j] < 0 || fr.mat[j] === MAT.FRUIT) continue; const q = piece(j); if (!q) continue; if (q.size > CUT_PX) return undo(); for (const i of q) { put(i); S.add(i); } }
    for (const j of [...S, ...ringOf(S)]) if (lone(j) && was.get(j) !== true) return undo();
    return true;
  }
  function bearBerries(fr, pose) {
    const W = fr.w, T = fr.T, mv = new Map(), isC = (i) => fr.part[i] >= 0 && fr.parts[fr.part[i]].kind === 'clump'; let n = 0;
    for (const C of T.clumps) { const c = pose.at(C.c, C.g); mv.set(C.m, [Math.round(c[0] - C.c[0]), Math.round(-(c[2] - C.c[2]) * CE + (c[1] - C.c[1]) * SE)]); }
    for (const h of berrySpots(T)) { const [dx, dy] = mv.get(h.m), q = h.px.map(([x, y]) => [x + dx, y + dy]); if (q.some(([x, y]) => x < 2 || y < 2 || x >= W - 2 || y >= fr.h - 2)) continue; const ix = q.map(([x, y]) => y * W + x), leafy = ix.filter(isC).length;
      if (fr.shape === 'full' ? leafy < ix.length : leafy && leafy < ix.length) continue;            // on leaves altogether, or on bare wood altogether
      let at = leafy ? ix.find(i => fr.leaf[i] >= 0) : ix.find(i => fr.part[i] >= 0); if (at == null) for (const i of ix) for (const j of [i - W, i - 1, i + 1, i + W]) if (at == null && fr.part[j] >= 0 && !isC(j)) at = j; if (at == null) continue;
      if (!fruitAt(fr, ix, at, BERRY_FACE, 1e6 + h.at)) continue; n++;
      if (!leafy) { const [x, y] = q[0], z = Math.max(0, -(y - fr.pivot[1]) / CE), c = [x - fr.pivot[0], 0, z], pid = fr.parts.length; fr.parts.push({ kind: 'clump', mat: MAT.FRUIT, clump: { c, r: [1, 1, 1], order: 0, lobes: [], m: 5000 + n, head: true }, c, orderByte: 0, g: 0, m: 5000 + n, nm: BERRY_FACE, occ: 0 }); for (const j of ix) { fr.part[j] = pid; fr.leaf[j] = 1e6 + h.at; } } }   // on the bare tree a head is a mass of its own: the light and the game read the FRUIT column as foliage
    fr.fruit = n;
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
  //   wood between two limbs where they part, a small wedge): small flat shapes. Dead limbs and twigs follow the two rules below.
  //   THE MAIN LIMBS, a bare tree's SNOW_MAIN thickest limbs (chains of level 1 and up, by their thickest radius), hold
  //   more: a cap from 2 px thick, on an edge facing up by SNOW_MAIN_UP or more, broken in SNOW_MAIN_GAP of its 6 px
  //   pieces, one cover step sooner, and as deep ACROSS the limb as a flat limb's cap is down: SNOW_MAIN_DEEP of the
  //   limb's thickness (2 or 3 px), so on a steep limb it is a solid shape and not a 1 px line. A fork is a wedge
  //   FORK_WEDGE px wide at its top row, narrowing a pixel a side each row down, at the first step where open to the
  //   sky. Still caps, never a white limb: at most SNOW_MAIN_DEEP of the limb.
  //   THE SNOW LINE, on a tree that drops its leaves: every limb SNOW_LINE_PX or more thick carries a white line along its
  //   upper side, whatever its number in the tree: one row deep on a thin limb, two or three on a thick one (measured
  //   ACROSS the limb, so a steep limb's line is as wide as a level one's), broken by short gaps, more of them the steeper
  //   it stands, none on a limb steeper than SNOW_LINE_STEEP. The thick limbs whiten first. Never over half the limb but on
  //   one 3 px thick, always with dark wood under it, and the forks hold a heap, FORK_HEAP px wide at the top.
  //   SNOW ON THE TWIGS, on the same trees: a twig two pixels deep or more is white along its top (two rows where it is
  //   three deep), but for a twig steeper than TWIG_STEEP and for a scrap of white under TWIG_LEAST px. A twig one pixel deep stays
  //   wood. The twigs whiten after the limbs, a bunch of TWIG_BUNCH px at a time, half at the second step, half at the third.
  //   DEAD LIMBS AND TWIGS, a conifer's under its skirt and a standing dead tree's, wear both: the snow line from
  //   SNOW_LINE_DEAD px of thickness, and the twig snow. A fallen trunk and a root plate keep their caps only: what is left
  //   of their limbs stands too steep to hold a line.
  //   THE WOOD STAYS WHOLE at every step: snow never cuts a dark twig off its tree, for on snowy ground it would hang loose.
  const UPV = toView([0, 0, 1]);
  const SNOW_LINE_PX = 1.9, SNOW_LINE_DEAD = 1.2, SNOW_LINE_STEEP = 0.30, SNOW_LINE_CELL = 9, FORK_HEAP = 9;   // STEEP: the share of level in the limb's run on the screen
  const TWIG_STEEP = 0.2, TWIG_CLEAR = 1, TWIG_LEAST = 6, TWIG_BUNCH = 12;
  const SHELF_PX = [2, 3, 5], SNOW_STEPS = [64, 128, 200], SNOW_LIMB_PX = 3, SNOW_DEEP_PX = 6, FORK_REACH = 4;   // a limb SNOW_DEEP_PX thick takes a cap three rows deep
  const SNOW_MAIN = 9, SNOW_MAIN_UP = 0.2, SNOW_MAIN_GAP = 0.3, SNOW_MAIN_DEEP = 0.4, FORK_WEDGE = 7;
  // the eight pixels round i, and the tree's pixels that pass `on` in pieces (a corner joins)
  const around = (fr, i, f) => { const W = fr.w, x = i % W, N = W * fr.h; for (let dy = -W; dy <= W; dy += W) for (let dx = -1; dx <= 1; dx++) { const k = i + dy + dx; if ((dx || dy) && x + dx >= 0 && x + dx < W && k >= 0 && k < N) f(k); } };
  const piecesOf = (fr, on) => { const N = fr.w * fr.h, seen = new Uint8Array(N), out = []; for (let i = 0; i < N; i++) { if (seen[i] || fr.part[i] < 0 || !on(i)) continue; const p = [i]; seen[i] = 1; for (let n = 0; n < p.length; n++) around(fr, p[n], k => { if (!seen[k] && fr.part[k] >= 0 && on(k)) { seen[k] = 1; p.push(k); } }); out.push(p); } return out; };
  function finish(fr) {
    const W = fr.w, Hh = fr.h, N = W * Hh, part = fr.part, parts = fr.parts;
    let zmin = 1e9, zmax = -1e9; for (let i = 0; i < N; i++) if (part[i] >= 0) { if (fr.depth[i] < zmin) zmin = fr.depth[i]; if (fr.depth[i] > zmax) zmax = fr.depth[i]; }
    if (zmin > zmax) { zmin = 0; zmax = 1; }
    fr.zmin = zmin; fr.zmax = zmax;
    for (const p of parts) p.depth = p.c[1] * CE + p.c[2] * SE;
    const snow = new Uint8Array(N).fill(255), isF = (i) => part[i] >= 0 && parts[part[i]].kind === 'clump', isW = (i) => part[i] >= 0 && parts[part[i]].kind !== 'clump';
    // foliage: depth below the mass's upper outline
    for (let i = 0; i < N; i++) {
      if (!isF(i)) continue; const m = parts[part[i]].m; let d = 0, j = i - W; if (parts[part[i]].clump.head || parts[part[i]].clump.shed === 2) continue; if (parts[part[i]].clump.shed === 1) { snow[i] = SNOW_STEPS[1]; continue; }   // (a level face or moss on top is white all over, an upright one never) berries on a bare tree stay red over the snow
      while (j >= 0 && isF(j) && parts[part[j]].m === m) { d++; j -= W; if (d > SHELF_PX[2]) break; }
      if (d >= SHELF_PX[2]) continue;
      if (parts[part[i]].clump.dead && j >= 0 && part[j] >= 0) continue;                 // a root plate holds snow on its upper edge only
      if (j >= 0 && part[j] >= 0 && isF(j) && fr.depth[j] > fr.depth[i] + 1) continue;   // a nearer mass hangs over it
      snow[i] = d < SHELF_PX[0] ? SNOW_STEPS[0] : d < SHELF_PX[1] ? SNOW_STEPS[1] : SNOW_STEPS[2];
    }
    // wood: thick leaning limbs' upper faces, and forks (a leaf-dropper's limbs wear the snow line below in place of these caps)
    const drops = !!fr.sp && !fr.sp.evergreen && !fr.sp.dead, stands = !!fr.sp && !drops && !fr.sp.lying;
    const held = new Uint8Array(N); let any = false; for (let i = 0; i < N; i++) if (isW(i) && (drops || (stands && parts[part[i]].level >= 1 && parts[part[i]].limb.dead))) { held[i] = 1; any = true; }   // the wood that wears the snow line and twig snow: all of a leaf-dropper's, and the dead limbs and twigs of a conifer or a standing dead tree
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
      if (i + W >= N || !isW(i + W)) continue;   // PASS 7: a cap never takes a limb's last row, so there is always dark wood under the white and a thin limb is not lost on snowy ground
      let d = 0; while (d < rows && ab(d + 1)) d++;
      if (!(held[i] && parts[part[i]].level >= 1) && d < rows && th >= (mn ? 2 : SNOW_LIMB_PX) && run(i, 1, 0) >= 3) { const e = i - d * W, oe = fr.occ[e];
        const upE = fr.nv[e * 3] * UPV[0] + fr.nv[e * 3 + 1] * UPV[1] + fr.nv[e * 3 + 2] * UPV[2];
        if (part[e] === part[i] && (mn ? upE > SNOW_MAIN_UP && lh(Math.floor(x / 6), Math.floor(e / W / 6), part[i] * 7 + 5) > SNOW_MAIN_GAP : upE > 0.30 && lh(Math.floor(x / 5), Math.floor(e / W / 7), part[i] * 7 + 3) > 0.45))
          snow[i] = SNOW_STEPS[Math.min(3, oe + (mn ? 0 : 1))] || 255; }
      // a fork: open sky above, and wood up-left and up-right within FORK_REACH, the two limbs it parts into
      if (i >= W && part[i - W] < 0 && thick(i) >= SNOW_LIMB_PX) {
        let l = false, r = false; for (let k = 1; k <= FORK_REACH; k++) { if (x - k >= 0 && isW(i - W - k) && fr.mat[i - W - k] !== MAT.TWIG) l = true; if (x + k < W && isW(i - W + k) && fr.mat[i - W + k] !== MAT.TWIG) r = true; }
        if (l && r && o <= 1) for (let k = 0, h = (drops ? FORK_HEAP : FORK_WEDGE) >> 1; h >= 0; k++, h--) for (let dx = -h; dx <= h; dx++) { const j = i + k * W + dx;   // a wedge in the crotch
          if (j + 2 * W < N && x + dx >= 0 && x + dx < W && isW(j) && fr.mat[j] !== MAT.TWIG && isW(j + W) && isW(j + 2 * W)) snow[j] = Math.min(snow[j], SNOW_STEPS[o]); }
      }
    }
    if (any) for (let x = 0; x < W; x++) for (let y = 0; y < Hh; y++) {   // THE SNOW LINE
      const e = y * W + x; if (!held[e] || fr.mat[e] === MAT.TWIG) continue; const p = parts[part[e]], ch = p.chain; if (p.level < 1) continue;
      const a = e - W; if (a >= 0 && isW(a) && (fr.chain[a] === fr.chain[e] || fr.depth[a] > fr.depth[e] - 1)) continue;   // not the limb's upper edge, or another limb lies on it
      if (a >= 0 && part[a] >= 0 && !isW(a)) continue;
      let h = 1; while (y + h < Hh && isW(e + h * W) && fr.chain[e + h * W] === fr.chain[e]) h++;
      const L = p.limb, ax = L.b[0] - L.a[0], ay = -(L.b[2] - L.a[2]) * CE + (L.b[1] - L.a[1]) * SE, hz = Math.abs(ax) / (Math.hypot(ax, ay) || 1), t = h * hz;
      if (hz < SNOW_LINE_STEEP || t < (drops ? SNOW_LINE_PX : SNOW_LINE_DEAD) || h < 2) continue;
      const k = Math.floor(x / SNOW_LINE_CELL), q = x - k * SNOW_LINE_CELL, b = lh(k, ch, 11) * (SNOW_LINE_CELL - 3), gone = lh(k, ch, 12) < (1 - hz) * 0.35;
      if (gone || (q >= b && q < b + 1 + Math.round(lh(k, ch, 13)))) continue;
      const D = t >= 6.5 ? 3 : t >= 3.6 ? 2 : 1, rows = Math.max(1, Math.min(Math.round(D / hz), (h + 1) >> 1, h - 1)), first = t >= 5 ? 0 : 1;
      for (let d = 0; d < rows; d++) { const j = e + d * W; if (fr.mat[j] === MAT.TWIG) break; snow[j] = Math.min(snow[j], SNOW_STEPS[Math.min(2, first + (d >= rows / 2 && d ? 1 : 0))]); }
    }
    if (any) for (let x = 0; x < W; x++) for (let y = 0; y < Hh; y++) {   // SNOW ON THE TWIGS
      const e = y * W + x, a = e - W; if (!held[e] || fr.mat[e] !== MAT.TWIG || (a >= 0 && part[a] >= 0 && !(isW(a) && fr.depth[a] < fr.depth[e] - TWIG_CLEAR))) continue;
      let h = 1; while (h < 5 && y + h < Hh && isW(e + h * W) && fr.mat[e + h * W] === MAT.TWIG) h++;
      if (h < 2) continue;   // one pixel of wood stays wood: on snowy ground it would be gone
      const L = parts[part[e]].limb, ax = L.b[0] - L.a[0], ay = -(L.b[2] - L.a[2]) * CE + (L.b[1] - L.a[1]) * SE, hz = Math.abs(ax) / (Math.hypot(ax, ay) || 1);
      if (hz < TWIG_STEEP) continue;
      for (let d = 0; d < Math.min(2, h - 1); d++) snow[e + d * W] = Math.min(snow[e + d * W], SNOW_STEPS[lh(Math.floor(x / TWIG_BUNCH), Math.floor(y / TWIG_BUNCH), 19) < 0.5 ? 1 : 2]);
    }
    if (any) {   // THE WOOD STAYS WHOLE: every dark piece the snow cut off is led back to the tree along the way that costs the least snow
      const all = piecesOf(fr, i => !isW(i) || snow[i] === 255).sort((a, b) => b.length - a.length), dist = new Int32Array(N).fill(1e9), from = new Int32Array(N).fill(-1), Q = [all[0].slice()];
      const own = new Uint8Array(N); for (const p of all) for (const i of p) own[i] = 1; for (const i of all[0]) dist[i] = 0;
      if (all.length > 1) for (let c = 0; c < Q.length; c++) for (let q = 0; Q[c] && q < Q[c].length; q++) { const i = Q[c][q]; if (dist[i] === c) around(fr, i, k => { if (part[k] < 0) return; const d = c + (own[k] ? 0 : !held[k] ? 30 : fr.mat[k] === MAT.TWIG ? 1 : 4); if (d < dist[k]) { dist[k] = d; from[k] = i; (Q[d] = Q[d] || []).push(k); } }); }
      for (const p of all.slice(1)) for (let k = p.reduce((a, b) => dist[b] < dist[a] ? b : a); k >= 0; k = from[k]) if (held[k]) snow[k] = 255;
      for (const p of piecesOf(fr, i => isW(i) && snow[i] < 255)) if (p.length < TWIG_LEAST && p.every(k => held[k] && fr.mat[k] === MAT.TWIG)) for (const k of p) snow[k] = 255;   // no crumbs of white either
    }
    // no dots, at every step (snow lit facing up takes its leaf's self-shadow, so one leaf's snow is one tone): a snowed
    // foliage pixel needs a snowed 4-neighbour of its own leaf (or of its own mass's dark), a snowed wood pixel any
    // snowed 4-neighbour; and what a shelf leaves of a leaf is never one pixel: a bare foliage pixel beside the snow
    // with no bare 4-neighbour of its own leaf joins the shelf at that step
    const mine = (i, j) => isF(j) && fr.leaf[j] === fr.leaf[i] && (fr.leaf[i] >= 0 || parts[part[j]].m === parts[part[i]].m);
    if (fr.T && fr.T.F.hollow) for (let i = 0; i < N; i++) { if (part[i] < 0 || parts[part[i]].kind !== 'limb') continue; const l = parts[part[i]].limb; if (l.torn) snow[i] = 255; else if (fr.chain[i] >= 9000) { let j = i + W; while (j < N && part[j] >= 0 && fr.chain[j] === fr.chain[i]) j += W; snow[i] = fr.wr[i] > 0 && j + 2 * W < N && part[j] >= 0 && part[j + W] >= 0 && parts[part[j]].kind === 'limb' && !(parts[part[j]].limb.torn) ? SNOW_STEPS[1] : 255; } }   // an old stump: white on its rim, none on the torn edge or in the hollow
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
    if (any) for (const q of SNOW_STEPS.slice(0, 2)) for (const p of piecesOf(fr, i => !isW(i) || snow[i] > q).sort((a, b) => b.length - a.length).slice(1)) if (p.every(k => held[k])) for (const k of p) snow[k] = Math.min(snow[k], q);   // under a lighter snow: a scrap between two caps turns with them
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
      else throw new Error('TreeRig7.channel: unknown channel "' + name + '"');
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
    if (fr.sp.lying) {   // what lies down: every pixel drops its shade from its own height over its own place on the ground, and there is no trunk's foot to seat
      if (sh) for (let Y = 0; Y < Hh; Y++) for (let X = 0; X < W; X++) { const i = Y * W + X; if (fr.part[i] < 0) continue; const h2 = Math.max(0, fr.hz[i]) * CE, thin = fr.wr[i] > 0 && fr.wr[i] < 2, n = Math.max(1, Math.ceil(h2)); for (let q = thin ? n - 1 : 0; q <= n; q++) { const hh = h2 * q / n; put(Math.round(X - px + hh * sh[0]), Math.round(Y - py + h2 + hh * sh[1])); } }
      return { x0, y0, w, h, a, shear: sh, foot: { tw: ft.tw, yb: ft.yb, px: [] } };
    }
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

  // ---- THE TWO-PICTURE YEAR ---------------------------------------------------------------------------
  // A leaf-dropping tree needs two pictures, not four: `full` and `bare`. Each leaf carries ONE number, and it is one the
  // sheet already has: the TURN ORDER in _form alpha (1-254, 0 = wood). Its meaning does not change, it is the leaf's place
  // in line; pass 7 lets it stand in one line for the whole year: the leaf that turns first falls first, and the leaf that
  // falls last is out first in spring. A reader at a leaf step shows the full picture's leaf where its number is over the
  // step's cut, and the bare picture everywhere else (every channel of the pixel from the one picture).
  // Leaves go by PATCHES, so what is left are clusters and the holes between them are holes. The numbers are spread by area,
  // so a step's cut is also its share of the crown. And they are settled against the bare tree when they are made: at every
  // step each patch left still touches wood or a patch that does (one that would not goes a step earlier), and no pixel is
  // left alone.
  const LEAF_STEPS = [                                               // share = how much of the crown is out; shadow = which picture casts it
    { name: 'full', cut: 0, share: 1, shadow: 'full' }, { name: 'most', cut: 76, share: 0.70, shadow: 'full' }, { name: 'half', cut: 140, share: 0.45, shadow: 'full' },
    { name: 'few', cut: 205, share: 0.20, shadow: 'bare' }, { name: 'none', cut: 254, share: 0, shadow: 'bare' }];
  const leafStep = (name) => { const q = LEAF_STEPS.find(l => l.name === name); if (!q) throw new Error('TreeRig7: unknown leaf step "' + name + '"'); return q; };
  const HOLD_CELL = [11, 8], HOLD_MIX = [0.42, 0.50, 0.12];           // a patch's screen cell, px; its place in line = its mass's order, its own chance, wood beside it
  const HOLDS = new Map();
  function holdNumbers(fr) {
    const T = fr.T, W = fr.w, N = W * fr.h, isF = (i) => fr.part[i] >= 0 && fr.parts[fr.part[i]].kind === 'clump'; let H = HOLDS.get(T.id);
    if (!H) { H = settleHolds(fr.sway === 0 ? fr : frame(fr.key, { habit: fr.habit, size: fr.size, variant: fr.variant, shape: 'full', unripe: true }), frame(fr.key, { habit: fr.habit, size: fr.size, variant: fr.variant, shape: 'bare', unripe: true })); HOLDS.set(T.id, H); if (HOLDS.size > 24) HOLDS.delete(HOLDS.keys().next().value); }
    if (fr.sway === 0) { for (let i = 0; i < N; i++) if (isF(i)) fr.order[i] = H.px[i]; fr.held = H; return; }
    // a swaying frame: the leaf keeps its number, the dark between leaves takes the leaf's beside it
    const q = []; for (let i = 0; i < N; i++) { if (!isF(i)) continue; const h = fr.leaf[i] >= 0 ? H.leaf.get(fr.leaf[i]) : 0; fr.order[i] = h || 0; if (h) q.push(i); }
    for (let a = 0; a < q.length; a++) { const i = q[a], x = i % W; for (const j of [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, i - W, i + W]) if (j >= 0 && j < N && isF(j) && !fr.order[j]) { fr.order[j] = fr.order[i]; q.push(j); } }
    for (let i = 0; i < N; i++) if (isF(i) && !fr.order[i]) fr.order[i] = fr.parts[fr.part[i]].orderByte;
  }
  function settleHolds(full, bare) {
    const W = full.w, Hh = full.h, N = W * Hh, isF = (i) => full.part[i] >= 0 && full.parts[full.part[i]].kind === 'clump', nb4 = (i) => { const x = i % W; return [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, i >= W ? i - W : -1, i < N - W ? i + W : -1]; };
    // patches: a leaf belongs to the screen cell its centre falls in, inside its own mass; the dark between leaves to the leaf beside it
    const cen = new Map(); for (let i = 0; i < N; i++) { const l = full.leaf[i]; if (l < 0 || !isF(i)) continue; const c = cen.get(l) || [0, 0, 0, full.part[i]]; c[0] += i % W; c[1] += (i / W) | 0; c[2]++; cen.set(l, c); }
    const ids = new Map(), P = [], pt = new Int32Array(N).fill(-1), patchOf = (pid, cx, cy) => { const k = pid + '|' + cx + '|' + cy; let p = ids.get(k); if (p == null) { p = P.length; ids.set(k, p); const C = full.parts[pid]; P.push({ m: C.m, order: C.clump.order, cx, cy, n: 0, wood: 0 }); } return p; };
    const lp = new Map(); for (const [l, c] of cen) { const sh = full.parts[c[3]].m * 5; lp.set(l, patchOf(c[3], Math.floor((c[0] / c[2] + sh) / HOLD_CELL[0]), Math.floor((c[1] / c[2] + sh * 0.6) / HOLD_CELL[1]))); }
    const q = []; for (let i = 0; i < N; i++) if (isF(i) && full.leaf[i] >= 0) { pt[i] = lp.get(full.leaf[i]); q.push(i); }
    for (const same of [true, false]) { for (let a = 0; a < q.length; a++) { const i = q[a]; for (const j of nb4(i)) if (j >= 0 && isF(j) && pt[j] < 0 && (!same || full.part[j] === full.part[i])) { pt[j] = pt[i]; q.push(j); } } }
    for (let i = 0; i < N; i++) if (isF(i) && pt[i] < 0) pt[i] = patchOf(full.part[i], 0, 0);
    const K = new Float64Array(N), KB = new Float64Array(N); for (let i = 0; i < N; i++) { K[i] = keyOf(full, i); KB[i] = keyOf(bare, i); }
    for (let pass = 0; pass < 6; pass++) { let ch = 0; for (let i = 0; i < N; i++) { if (!isF(i) || full.leaf[i] >= 0) continue; const ns = nb4(i).filter(j => j >= 0 && isF(j) && K[j] === K[i]); if (!ns.length || ns.some(j => pt[j] === pt[i])) continue; pt[i] = pt[ns[0]]; ch++; } if (!ch) break; }   // no dark pixel alone in its patch
    const onBare = (i) => bare.part[i] >= 0;
    for (let i = 0; i < N; i++) if (pt[i] >= 0) { P[pt[i]].n++; if (onBare(i) && bare.mat[i] === MAT.BARK) P[pt[i]].wood++; }
    // the line: by rank, spread by area over 1-254
    P.forEach((p, i) => { p.i = i; p.s = HOLD_MIX[0] * p.order + HOLD_MIX[1] * lh(p.cx * 3 + p.m * 17, p.cy, 401) + HOLD_MIX[2] * Math.min(1, p.wood / 12); });
    const line = P.slice().sort((a, b) => a.s - b.s || a.i - b.i), all = line.reduce((n, p) => n + p.n, 0) || 1; let sum = 0; for (const p of line) { p.v = clamp(1 + Math.round((sum + p.n / 2) / all * 253), 1, 254); sum += p.n; }
    // settled, the barest step first, so what is made to go earlier at one step is judged again at the next
    let fixed = 0; const cuts = LEAF_STEPS.filter(l => l.cut > 0 && l.cut < 254).map(l => l.cut).sort((a, b) => b - a);
    cuts.forEach((cut, ci) => { const over = ci ? cuts[ci - 1] : 255;
      for (let round = 0; round < 30; round++) { const show = (i) => pt[i] >= 0 && P[pt[i]].v > cut, on = (i) => show(i) || onBare(i), go = new Set(), come = new Set(), want = LEAF_STEPS.find(l => l.cut === cut).share * all; let now = 0; for (const p of P) if (p.v > cut) now += p.n;
        const lab = new Uint8Array(N), st = []; let foot = -1, bd = 1e9; for (let i = 0; i < N; i++) if (onBare(i)) { const d = Math.hypot(i % W - bare.pivot[0], (i / W | 0) - bare.pivot[1]); if (d < bd) { bd = d; foot = i; } } lab[foot] = 1; st.push(foot);
        while (st.length) { const i = st.pop(), x = i % W, y = i / W | 0; for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= Hh) continue; const j = Y * W + X; if (on(j) && !lab[j]) { lab[j] = 1; st.push(j); } } }
        for (let i = 0; i < N; i++) { if (!on(i) || lab[i]) continue; if (show(i)) go.add(pt[i]); else for (const j of nb4(i)) if (j >= 0 && show(j)) go.add(pt[j]); }            // floating
        for (let i = 0; i < N; i++) { if (show(i) || !onBare(i)) continue; const x = i % W; let ok = false; for (let dy = -1; dy <= 1 && !ok; dy++) for (let dx = -1; dx <= 1; dx++) { if (!dx && !dy) continue; const X = x + dx, j = i + dy * W + dx; if (X < 0 || X >= W || j < 0 || j >= N || show(j) || !onBare(j)) continue; if (KB[j] === KB[i]) { ok = true; break; } }
          if (ok) continue; if (now < want && pt[i] >= 0 && P[pt[i]].v <= cut && !P[pt[i]].put) { if (!come.has(pt[i])) { come.add(pt[i]); now += P[pt[i]].n; } continue; } let best = null; for (const j of nb4(i)) if (j >= 0 && show(j)) { const p = P[pt[j]]; if (p.v <= over && (!best || p.n < best.n)) best = p; } if (best) go.add(best.i); }                                                      // a dot of wood in a hole
        let ch = 0; for (const g of come) { P[g].v = Math.min(over, cut + 1); P[g].put = 1; ch++; fixed++; }   // a hole filled, while the step has less than its share
         for (const g of go) if (P[g].v > cut && (P[g].v <= over || !ci)) { P[g].v = cut; P[g].out = cut; now -= P[g].n; ch++; fixed++; }
        if (round < 24 && now < want - 0.02 * all) for (const p of P.filter(p => p.v <= cut && p.out !== cut).sort((a, b) => b.v - a.v || b.s - a.s || a.i - b.i)) { if (now >= want) break; p.v = Math.min(over, cut + 1); now += p.n; ch++; }   // the next in line come out, to make up the share
        if (!ch) break; } });
    const px = new Uint8Array(N), leaf = new Map(); for (let i = 0; i < N; i++) if (pt[i] >= 0) px[i] = P[pt[i]].v; for (const [l, p] of lp) leaf.set(l, P[p].v);
    return { px, leaf, fixed, patches: P.length, share: LEAF_STEPS.map(l => P.reduce((n, p) => n + (p.v > l.cut ? p.n : 0), 0) / all) };
  }
  // the picture a two-picture reader puts together at a leaf step: the leaf where its number is over the cut, else the bare tree
  function twoPicture(key, o) {
    const step = leafStep(o.step || 'full'), q = { habit: o.habit, variant: o.variant, size: o.size, stage: o.stage, sway: o.sway, wind: o.wind }, full = frame(key, Object.assign({ shape: 'full' }, q)); if (step.name === 'full') return Object.assign(full, { step: 'full' });
    const bare = frame(key, Object.assign({ shape: 'bare' }, q)); bare.step = step.name; if (step.name === 'none') return bare;
    const off = bare.parts.length, N = bare.w * bare.h; bare.parts = bare.parts.concat(full.parts); bare.shape = 'two';
    for (let i = 0; i < N; i++) { if (!(full.order[i] > step.cut)) continue; bare.part[i] = full.part[i] + off; for (const a of ['face', 'mat', 'hz', 'occ', 'brk', 'order', 'snow', 'wr', 'depth', 'chain', 'leaf']) bare[a][i] = full[a][i]; for (let c = 0; c < 3; c++) bare.nv[i * 3 + c] = full.nv[i * 3 + c]; }
    bare.zmin = Math.min(bare.zmin, full.zmin); bare.zmax = Math.max(bare.zmax, full.zmax); return bare;
  }
  // which leaf step a tree is at on a day (its state, its colours and its turn stay seasonAt's): in spring it fills over the
  // thin states' days, in autumn it empties over the fall state's days, a third of them a step
  function leavesAt(key, day, u) {
    const a = seasonAt(key, day, u), Y = need(key).year; let step = 'full';
    if (a.shape === 'bare') step = 'none';
    else if (a.shape !== 'full') { const i = Y.findIndex(y => y[0] === a.state), p = (a.day - Y[i][1]) / ((i + 1 < Y.length ? Y[i + 1][1] : YEAR_DAYS) - Y[i][1]);
      const buds = Y.some(y => y[0] === 'bud');
      step = a.shape === 'fall' ? (p < 1 / 3 ? 'most' : p < 2 / 3 ? 'half' : 'few') : a.state === 'bud' ? (p < 0.5 ? 'few' : 'half') : buds ? (p < 0.4 ? 'half' : 'most') : p < 1 / 3 ? 'few' : p < 2 / 3 ? 'half' : 'most'; }   // a tree that flowers bare starts filling with its flowers
    const l = leafStep(step); return { step, cut: l.cut, shadow: l.shadow, state: a.state, from: a.from, to: a.to, turn: a.turn, wind: a.wind };
  }

  // ---- WHAT FALLS: leaves on the ground, a leaf in the air, a clump of snow ---------------------------------------------
  // A PATCH is a drawing like a tree's, flat on the ground under it: drifts of whole leaves with a ragged edge and the ground
  // showing through. It lies flat (one normal, straight up) and shades nothing, so a leaf is told from the next by its tone. It has the tree's own channels and is lit by the tree's own rule, in
  // the ramp row the tree wears. Form A is the same number as in the crown, read the other way: a leaf LIES once its number
  // is no more than the step's cut, so what leaves the crown is what lands. Snow does not whiten a patch, it hides it.
  //            leaf px (across, down), how far the mat runs (1 = the crown's edge), colour groups px, which single leaf
  const LITTER = {
    RedMaple: { leaf: [8, 5], run: 1.0, group: 26, bit: 'palm' }, SugarMaple: { leaf: [8, 5], run: 1.0, group: 30, bit: 'palm' },
    RedOak: { leaf: [8, 5], run: 0.95, group: 30, bit: 'lobed' }, WhiteBirch: { leaf: [6, 4], run: 1.0, group: 22, bit: 'round' },
    TremblingAspen: { leaf: [6, 4], run: 1.05, group: 22, bit: 'round' }, AppleTree: { leaf: [6, 4], run: 0.9, group: 20, bit: 'round' },
    MountainAsh: { leaf: [6, 3], run: 0.95, group: 16, bit: 'sliver' }, Tamarack: { leaf: [9, 3], run: 1.0, group: 24, bit: 'sliver' },
  };
  const LITTER_OPEN = 0.52, LITTER_FALL = 0.42, LITTER_TONE = 0.46, LITTER_SNOW = [64, 128];   // the share of the crown's ground left bare; how much the mat thins toward the edge; the share of leaves one step down (turned over, or under another); the cover that hides it, edge first
  function smooth2(x, y, k) { const X = Math.floor(x), Y = Math.floor(y), u = x - X, v = y - Y, a = u * u * (3 - 2 * u), b = v * v * (3 - 2 * v); return lerp(lerp(lh(X, Y, k), lh(X + 1, Y, k), a), lerp(lh(X, Y + 1, k), lh(X + 1, Y + 1, k), a), b); }
  function litter(key) {
    const sp = need(key), L = LITTER[key]; if (!L) throw new Error('TreeRig7: ' + key + ' drops no leaves');
    const T = model(key, { variant: 0 }), k0 = hashKey(key) % 9973, rx = Math.round(T.env.r[0] * L.run), ry = Math.round(rx * SE * 0.9), W = rx * 2 + 4, Hh = ry * 2 + 4, N = W * Hh, px = W >> 1, py = Hh >> 1;
    const [lw, ld] = L.leaf, seeds = [], at = new Map();
    for (let gy = -1; gy <= Hh / ld; gy++) for (let gx = -1; gx <= W / lw; gx++) {
      const x = (gx + 0.5 + (lh(gx, gy, k0) - 0.5) * 1.1) * lw, y = (gy + 0.5 + (lh(gx, gy, k0 + 1) - 0.5) * 1.1) * ld, e = Math.hypot((x - px) / rx, (y - py) / ry);
      const mat = smooth2(x / 22, y / 22 / SE, k0 + 2) * 0.55 + smooth2(x / 10, y / 10 / SE, k0 + 3) * 0.45, f = mat - LITTER_FALL * e * e;
      const S = { x, y, e, f, i: seeds.length, a: lh(gx, gy, k0 + 4), b: lh(gx, gy, k0 + 5), t: smooth2(x / 9, y / 9 / SE, k0 + 6) * 0.6 + lh(gx, gy, k0 + 8) * 0.4 }; seeds.push(S); at.set(gx + ',' + gy, S); }
    const inside = seeds.filter(S => S.e < 1).sort((a, b) => b.f - a.f), keep = new Set(inside.slice(0, Math.round(inside.length * (1 - LITTER_OPEN))));
    // every px goes to its nearest leaf; the ground is what the leaves that did not land leave open
    const own = new Int32Array(N).fill(-1), IN = 2;
    for (let y = IN; y < Hh - IN; y++) for (let x = IN; x < W - IN; x++) { const gx = Math.floor(x / lw), gy = Math.floor(y / ld); let b = null, bd = 1e9;
      for (let j = -2; j <= 2; j++) for (let q = -2; q <= 2; q++) { const S = at.get((gx + q) + ',' + (gy + j)); if (!S) continue; const d = Math.hypot((x - S.x) / lw, (y - S.y) / ld); if (d < bd) { bd = d; b = S; } }
      if (b && keep.has(b) && bd < 0.78) own[y * W + x] = b.i; }
    // a leaf is only what a 2 x 2 of its own can cover: no thread and no crumb
    for (let pass = 0; pass < 3; pass++) { const ok = new Uint8Array(N); for (let y = 0; y < Hh - 1; y++) for (let x = 0; x < W - 1; x++) { const i = y * W + x, v = own[i]; if (v >= 0 && own[i + 1] === v && own[i + W] === v && own[i + W + 1] === v) ok[i] = ok[i + 1] = ok[i + W] = ok[i + W + 1] = 1; } for (let i = 0; i < N; i++) if (!ok[i]) own[i] = -1; }
    const down = [...new Set(own)].filter(v => v >= 0).map(v => seeds[v]).sort((a, b) => (b.f + b.a * 0.12) - (a.f + a.a * 0.12)), n = down.length, parts = [], part = new Int32Array(N).fill(-1), idx = new Map();   // the middle fills first
    down.forEach((S, i) => { idx.set(S.i, i); const g = smooth2(S.x / L.group, S.y / L.group / SE, k0 + 7) + (S.b - 0.5) * 0.25;
      parts.push({ kind: 'clump', c: [S.x - px, (S.y - py) / SE, 0], g: 0, depth: S.y, mat: g < 0.5 ? MAT.FOL_A : MAT.FOL_B, nv: UPV,
        brk: S.t < LITTER_TONE ? STEP.DARK : STEP.NONE, order: 1 + Math.round(i / Math.max(1, n - 1) * 253), snow: LITTER_SNOW[S.e > 0.6 ? 0 : 1] }); });
    const fr = { key, sp, T, habit: 'ground', shape: 'fall', state: sp.states.indexOf('fall') >= 0 ? 'fall' : 'peak', w: W, h: Hh, pivot: [px, py], parts, part, depth: new Float32Array(N).fill(-1e9), mat: new Uint8Array(N), brk: new Uint8Array(N), occ: new Uint8Array(N), order: new Uint8Array(N), snow: new Uint8Array(N).fill(255), leaf: new Int32Array(N).fill(-1), hz: new Float32Array(N), wr: new Float32Array(N), nv: new Float32Array(N * 3), face: new Int32Array(N).fill(-1), zmin: 0, zmax: Hh, litter: true };
    for (let i = 0; i < N; i++) { if (own[i] < 0) continue; const q = idx.get(own[i]), p = parts[q]; part[i] = q; fr.leaf[i] = q; fr.depth[i] = p.depth; fr.mat[i] = p.mat; fr.brk[i] = p.brk; fr.order[i] = p.order; fr.snow[i] = p.snow; for (let c = 0; c < 3; c++) fr.nv[i * 3 + c] = p.nv[c]; }
    return fr;
  }
  // the patch as it lies at a leaf step, under this much snow: the leaves still in the crown are not there, nor what snow hides
  function litterAt(key, o) {
    o = o || {}; const fr = litter(key), cut = leafStep(o.step || 'none').cut, sb = Math.round(clamp(o.snow || 0, 0, 1) * 254);
    for (let i = 0; i < fr.part.length; i++) if (fr.part[i] >= 0 && (fr.order[i] > cut || (sb > 0 && fr.snow[i] <= sb))) { fr.part[i] = -1; fr.leaf[i] = -1; fr.mat[i] = MAT.NONE; }
    return fr;
  }
  // the leaf step the ground is at on a day: the crown's own from the first leaf down to the end of winter, and 'full' (nothing
  // lies) from spring on. Leaves come out again in spring by the same steps; the ones on the ground do not climb back.
  function litterOn(key, day, u) { const a = seasonAt(key, day, u), f = need(key).year.find(y => STATES[y[0]].shape === 'fall'); return LITTER[key] && f && a.day >= f[1] ? leavesAt(key, day, u).step : 'full'; }
  // SMALL THINGS IN THE AIR, four frames each, drawn by hand: a leaf turning as it falls (its face, half turned, on edge, its
  // back), and a clump of snow letting go of a bough (it leans, slides, falls in two, breaks up). A digit is a band of
  // the ramp; a frame is one tone, the leaf's face or its back, and snow is white all over: no light is painted on them. Larger than life: a true leaf would be 2 px.
  const BIT_CELL = [8, 8], SNOW_CELL = [16, 16];
  const BITS = {
    palm:   [['..22..', '222222', '222222', '.2222.', '..22..'], ['..22.', '.222.', '2222.', '.222.', '.22..'], ['...22', '..222', '.222.', '22...'], ['..11..', '111111', '111111', '.1111.', '..11..']],
    lobed:  [['..33.', '.3333', '333..', '3333.', '.333.', '33...'], ['...33', '..333', '.333.', '.333.', '33...'], ['...333', '.3333.', '333...'], ['..22.', '.2222', '222..', '2222.', '.222.', '22...']],
    round:  [['.22..', '2222.', '2222.', '.2222', '...22'], ['.22.', '222.', '2222', '..22'], ['22...', '2222.', '..222'], ['.11..', '1111.', '1111.', '.1111', '...11']],
    sliver: [['...22', '..222', '.222.', '222..', '22...'], ['..22', '.222', '.22.', '22..'], ['.2222', '2222.'], ['...11', '..111', '.111.', '111..', '11...']],
  };
  const SNOW_BIT = [
    ['..........', '..333333..', '.33333333.', '3333333333', '.333333333', '...33333..'],
    ['....33....', '..33333...', '.3333333..', '.33333333.', '..3333333.', '..3333333.', '...33333..', '....333...'],
    ['..333.....', '.33333....', '.333333...', '..3333....', '......333.', '.....33333', '.....33333', '......333.'],
    ['..........', '..........', '.33.......', '.333...33.', '..33..3333', '......3333', '.333......', '33333.....', '.3333.....'],
  ];
  function bit(rows, cell, ramp) { const out = new Uint8ClampedArray(cell[0] * cell[1] * 4), w = Math.max(...rows.map(q => q.length)), ox = (cell[0] - w) >> 1, oy = (cell[1] - rows.length) >> 1;
    rows.forEach((row, y) => [...row].forEach((c, x) => { if (c === '.') return; const q = ((y + oy) * cell[0] + x + ox) * 4, t = PAL_RGB[ramp[+c]]; out[q] = t[0]; out[q + 1] = t[1]; out[q + 2] = t[2]; out[q + 3] = 255; })); return { w: cell[0], h: cell[1], rgba: out }; }
  // a species' own leaf, in the colour that tree wears (variant = its peak colour); frame 0-3
  const leafBit = (key, f, o) => { const L = LITTER[key]; if (!L) throw new Error('TreeRig7: ' + key + ' drops no leaves'); return bit(BITS[L.bit][f & 3], BIT_CELL, rampOf(key, 'peak', { variant: (o && o.variant) || 0 }).folA); };
  const snowBit = (f) => bit(SNOW_BIT[f & 3], SNOW_CELL, SNOW_RAMP);

  // ---- REPORT: what the checker reads -------------------------------------------------------------------
  function report(fr) {
    const W = fr.w, N = W * fr.h; let cover = 0, fol = 0, x0 = W, x1 = -1, y0 = fr.h, y1 = -1;
    for (let i = 0; i < N; i++) if (fr.part[i] >= 0) { cover++; if (fr.parts[fr.part[i]].kind === 'clump') fol++; const x = i % W, y = (i / W) | 0; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
    return { cover, foliage: fol, bounds: [x0, y0, x1, y1], removed: fr.removed, merged: fr.merged, clumps: fr.parts.filter(p => p.kind === 'clump').length, limbs: fr.parts.filter(p => p.kind === 'limb').length };
  }
  function clearCache() { MODELS.clear(); CELLS.clear(); WORK.clear(); LEAVES.clear(); HOLDS.clear(); HEADS.clear(); }

  root.TreeRig7 = {
    PASS: 7, PPU, SCALE, M2PX, ELEV, CE, SE, SWAY, KEYLINE_DEFAULT, MIN_SHAPE, BANDS, HEIGHT_STEP_M, EAST_STEP_M,
    STAGES, STAGE_KEYS, HABITS, SHAPES, STATES, SNOW_WIND, SPECIES, byKey, PALETTE, PALETTE_EXTENSION, YEAR_DAYS, MAT, MAT_KEYS, SNOW_RAMP, FACE, CHANNELS, REF_SKY, REF_KEY,
    sizeOf, habitOf, variantsOf, toView, dirOf, rampOf, rampRows, peakOf, seasonAt, model, frame, channel, light, lightColours, grade, BAND_CUT, castShadow, shearOf,
    footprintOf, cellOf, sheetSpec, cellImage, WIND_PAD, windReach, report, LEAF_STEPS, leafStep, leavesAt, twoPicture, bandOf, exposure, clearCache, MAT_ALL, matKeysOf,
    LITTER, litter, litterAt, litterOn, leafBit, snowBit, BITS, SNOW_BIT, BIT_CELL, SNOW_CELL,
  };
})(typeof globalThis !== 'undefined' ? globalThis : window);

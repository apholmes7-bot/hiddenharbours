/* Hidden Harbours: SHORE PLANT RIG 6.  Everything that grows in or beside the sea.

   Starts from plant rig 5.1 (../plants/plantIsoRig5.js, never edited) and keeps its contract: 32 px a metre, a
   three-quarter camera from the south at 40 degrees, the ROOT as the pivot, binary alpha, no outline, true sizes,
   the fourteen shore keys (and three new ones), three stages, four seasons, four variants, five water depths, and the four maps
   (unlit, normal, light, detail) with 5.1's meaning. What is drawn is new:

     A. RIBBONS.  A frond is a flat strap with a direction, a width across it and an edge that folds. It narrows when
        it turns side on, as a strap does; it is not a string of round dabs.
     B. POSES.  Weed has three shapes and the depth picks one: DRY (fallen, heavy, combed one way by the ebb), AWASH
        (stalks half lifted, tips lying flat on the surface) and COVERED (up and streaming, open, whole at every
        depth). Several depths share one picture; poseOf() is the table.
     C. FLAT TONES.  Every pixel's tone is drawn on purpose: dark at the foot of a pile, a lit upper-left edge, a dark
        line where one strap lies over another. unlit gives exactly that tone; relight() moves it up and down with the
        sun by 5.1's law. No dither, no mottle; a pixel left alone in its tone joins its neighbours.
     D. NO BAKED SEA.  A plant wholly under water keeps its own colour: the game's water darkens and blues it. Only a
        plant that stands part out of the water shows its wet part.
     E. PIECES.  Beds, drapes and stands are the same plants grown together in one drawing (KnottedWrack.bed3,
        Cordgrass.stand2). They answer the same calls as a species, by key.
     F. LOOSE WEED.  Floating clumps, washed-up clumps and the wrack line are the same straps, tones and light, lying
        on the water or the sand: ShorePlantRig6.loose.

   globalThis.ShorePlantRig6: model, frame, relight, castShadow, view, sheet, cellOf as in 5.1; poseOf, PIECES, loose.
   Plain JavaScript, no imports. The same call always draws the same pixels: no clock, no unseeded numbers.  */
(function (root) {
  'use strict';
  const PPU = 32, LOOP = 16, VARIANTS = 4, TAU = Math.PI * 2;
  const ELEV = 40, D2R = Math.PI / 180, CE = Math.cos(ELEV * D2R), SE = Math.sin(ELEV * D2R);
  const COLD = '#1d3b4a', WARM = '#e8b06a', WATER = '#27535e';
  const SEASONS = ['spring', 'summer', 'autumn', 'winter'];
  const STAGES = { seedling: 0.42, young: 0.7, mature: 1.0 }, STAGE_KEYS = Object.keys(STAGES);
  const M = { LEAF: 0, WOOD: 1, BLADE: 2, PETAL: 3, FRUIT: 4, STEM: 5 };
  const TIDE = [-0.85, 0, 0.5, 1, 2];                       // the five depths over the root the game looks up
  const clamp = (v, a, b) => v < a ? a : v > b ? b : v;
  const lerp = (a, b, t) => a + (b - a) * t;
  const h2r = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];
  const r2h = (r) => '#' + r.map(v => clamp(Math.round(v), 0, 255).toString(16).padStart(2, '0')).join('');
  const mix = (a, b, t) => { const A = h2r(a), B = h2r(b); return r2h([0, 1, 2].map(i => A[i] + (B[i] - A[i]) * t)); };
  const nrm = (v) => { const L = Math.hypot(v[0], v[1], v[2]) || 1; return [v[0] / L, v[1] / L, v[2] / L]; };
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  /* world: x east, y south, z up, in px. view: x right, y down the screen, z to the camera */
  const toView = (w) => [w[0], -w[2] * CE + w[1] * SE, w[2] * SE + w[1] * CE];
  const dirOf = (az, el) => { const c = Math.cos(el * D2R); return [Math.sin(az * D2R) * c, -Math.cos(az * D2R) * c, Math.sin(el * D2R)]; };
  const UPV = toView([0, 0, 1]);
  const hsh = (n, k) => { let h = Math.imul((n | 0) ^ Math.imul((k | 0) + 1, 0x9e3779b9), 0x85ebca6b); h ^= h >>> 13; h = Math.imul(h, 0xc2b2ae35); h ^= h >>> 16; return (h >>> 0) / 4294967296; };
  const strH = (s) => { let h = 2166136261; for (let i = 0; i < s.length; i++) { h ^= s.charCodeAt(i); h = Math.imul(h, 16777619); } return h >>> 0; };
  /* one smooth noise for patch outlines: value noise on a lattice of `g` px */
  function noise(x, y, g, sd) {
    const X = Math.floor(x / g), Y = Math.floor(y / g), fx = x / g - X, fy = y / g - Y, u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
    const at = (i, j) => hsh(Math.imul(i, 73856093) ^ Math.imul(j, 19349663), sd);
    return lerp(lerp(at(X, Y), at(X + 1, Y), u), lerp(at(X, Y + 1), at(X + 1, Y + 1), u), v);
  }

  // ---- ramps: six tones, dark to lit -----------------------------------------------------------------------------
  /* 5.1's leaf ramp with one more step on top; the marsh and dune plants keep it so they sit with the land plants */
  const folRamp = (b) => [mix(mix(b, '#000000', 0.74), COLD, 0.24), mix(mix(b, '#000000', 0.52), COLD, 0.22), mix(b, '#000000', 0.22), mix(b, WARM, 0.12), mix(mix(b, '#ffffff', 0.10), WARM, 0.30), mix(mix(b, '#ffffff', 0.30), WARM, 0.34)];
  const petalRamp = (b) => [mix(mix(b, '#000000', 0.56), COLD, 0.20), mix(mix(b, '#000000', 0.32), COLD, 0.10), mix(b, '#000000', 0.10), b, mix(b, '#ffffff', 0.22), mix(mix(b, '#ffffff', 0.4), WARM, 0.12)];
  /* The weeds' tones. ROCKWEED is the cliff-foot growth's own six (docs/art/cliff-foot-growth/README.md), so a wrack on the
     flats, afloat, washed up or at the foot of the cliff is one plant. LETTUCE starts from its moss greens. */
  const WEED = {
    KnottedWrack: ['#252920', '#343220', '#463d20', '#5e5122', '#7d6a3a', '#968049'],
    Bladderwrack: ['#252920', '#322d1d', '#40351e', '#544520', '#705b30', '#968049'],
    SugarKelp: ['#262014', '#372b18', '#4c3c1d', '#635026', '#806a35', '#a99257'],
    IrishMoss: ['#231a22', '#38202c', '#522a39', '#6e3a48', '#8d5558', '#b98d74'],
    Eelgrass: ['#1c2f24', '#28452b', '#385c31', '#4f773a', '#719347', '#9bb25e'],
    SeaLettuce: ['#243a2e', '#35522f', '#4b7034', '#64903d', '#86ad4c', '#b0c968'],
    HorsetailKelp: ['#231d14', '#332819', '#46361d', '#5b4522', '#745a2d', '#947a45'],
    Dulse: ['#25141a', '#3a1a21', '#522329', '#6b2e32', '#863f3d', '#a75f53'],
  };
  /* golden and bleached: the drift sheets' other two rows, on the old kit's own hexes */
  const GOLDEN = ['#33250f', '#4a3517', '#63481e', '#7f5f26', '#a37f30', '#e0b13a'], BLEACHED = ['#5a5c4a', '#74765f', '#8f9077', '#aeab90', '#cbc6b2', '#e9e6df'];
  /* the year of a weed: a mix over the whole ramp. Two looks for the big pieces: fresh and worn */
  const YEAR = { spring: ['#b0a24a', 0.10], summer: ['#000000', 0], autumn: ['#3a2f1e', 0.10], winter: ['#23281f', 0.22] };
  const LOOK = { fresh: ['#000000', 0], worn: ['#2a2a1f', 0.18] };
  const SNOW = ['#5c7180', '#7d93a0', '#a8bcc4', '#cfdde1', '#eef4f4', '#f6fafa'];
  const DEAD = '#8e7c58', SPRING = '#a4c24e';

  // ---- species: 5.1's rows, key for key (true size in px, colours, zone, wind) ------------------------------------------
  const WGRASS = [0.17, 1.2, 0.3, 0.3], WALGA = [0.02, 0.4, 0.1, 0.2], WMAT = [0.03, 0.6, 0.25, 0.3];
  const SPECIES = [
    { key: 'SugarKelp', name: 'Sugar Kelp', latin: 'Saccharina latissima', hab: 'fringe', zone: 0.15, h: 88, w: 70, fol: '#5a461c', trans: 1.0, sea: true, wind: WALGA },
    { key: 'IrishMoss', name: 'Irish Moss', latin: 'Chondrus crispus', hab: 'fringe', zone: 0.15, h: 17, w: 46, fol: '#5e2a3e', trans: 0.8, sea: true, wind: WALGA },
    { key: 'Eelgrass', name: 'Eelgrass', latin: 'Zostera marina', hab: 'fringe', zone: 0.15, h: 46, w: 62, fol: '#416b34', trans: 0.9, sea: true, wind: WALGA },
    { key: 'KnottedWrack', name: 'Knotted Wrack', latin: 'Ascophyllum nodosum', hab: 'mid', zone: 1.55, h: 52, w: 60, fol: '#574a1c', trans: 0.8, sea: true, wind: WALGA },
    { key: 'Bladderwrack', name: 'Bladderwrack', latin: 'Fucus vesiculosus', hab: 'mid', zone: 1.55, h: 34, w: 50, fol: '#4c4a22', trans: 0.8, sea: true, wind: WALGA },
    { key: 'SeaLettuce', name: 'Sea Lettuce', latin: 'Ulva lactuca', hab: 'mid', zone: 1.55, h: 15, w: 44, fol: '#5b8f3c', trans: 1.2, sea: true, wind: WALGA },
    { key: 'Cordgrass', name: 'Saltmarsh Cordgrass', latin: 'Spartina alterniflora', hab: 'lowmarsh', zone: 2.55, h: 58, w: 54, fol: '#5c7d3a', fall: '#c2a552', wind: WGRASS },
    { key: 'Glasswort', name: 'Glasswort', latin: 'Salicornia maritima', hab: 'lowmarsh', zone: 2.55, h: 15, w: 40, fol: '#5f8a4e', fall: '#b8382f', wind: WMAT },
    { key: 'SaltmeadowHay', name: 'Saltmeadow Hay', latin: 'Spartina patens', hab: 'highmarsh', zone: 3.35, h: 24, w: 58, fol: '#7d8a4a', fall: '#cbb072', wind: WGRASS },
    { key: 'BlackRush', name: 'Black Rush', latin: 'Juncus gerardii', hab: 'highmarsh', zone: 3.35, h: 21, w: 34, fol: '#3b563e', fall: '#8a7d4a', wind: WGRASS },
    { key: 'Cattail', name: 'Cattail', latin: 'Typha latifolia', hab: 'highmarsh', zone: 3.35, h: 66, w: 46, fol: '#547a3c', fall: '#b8a05a', spike: '#5a3a24', wind: WGRASS },
    { key: 'Threesquare', name: 'Threesquare Bulrush', latin: 'Schoenoplectus pungens', hab: 'highmarsh', zone: 3.35, h: 36, w: 36, fol: '#4c7040', fall: '#a89250', wind: WGRASS },
    { key: 'MarramGrass', name: 'Marram Grass', latin: 'Ammophila breviligulata', hab: 'upland', zone: 4.65, h: 33, w: 50, fol: '#7d9470', fall: '#bcb07a', wind: WGRASS },
    { key: 'BeachPea', name: 'Beach Pea', latin: 'Lathyrus japonicus', hab: 'upland', zone: 4.65, h: 16, w: 78, fol: '#648a5c', fall: '#8a8a4a', bloom: '#8464ad', wind: WMAT },
    /* new with rig 6 */
    { key: 'HorsetailKelp', name: 'Horsetail Kelp', latin: 'Laminaria digitata', hab: 'fringe', zone: 0.05, h: 76, w: 66, fol: '#523a1a', trans: 0.9, sea: true, wind: WALGA },
    { key: 'Dulse', name: 'Dulse', latin: 'Palmaria palmata', hab: 'fringe', zone: 0.15, h: 12, w: 32, fol: '#7a2f36', trans: 1.1, sea: true, wind: WALGA },
    { key: 'SeaLavender', name: 'Sea Lavender', latin: 'Limonium carolinianum', hab: 'highmarsh', zone: 3.35, h: 14, w: 28, fol: '#5f7f4c', fall: '#9c8f86', bloom: '#8d80ae', wind: WGRASS },
  ];
  const byKey = {}; SPECIES.forEach(s => { s.fam = 'shore'; s.trans = s.trans == null ? 0.8 : s.trans; byKey[s.key] = s; });

  /* the pose at each of the five depths. Weed: dry, dry (just bared or in a skim of water), awash, covered, covered; the
     two low ones are a hand high, so at the depths the game asks for they are bared or covered and never between
     (their awash shape can still be asked for by name: pose 'awash'). The marsh: its dry picture, but where the water stands part way up it; one
     too short to stand out of a depth keeps its dry picture there, being wholly covered. */
  const POSES = {
    weed: ['dry', 'dry', 'awash', 'covered', 'covered'],
    low: ['dry', 'dry', 'covered', 'covered', 'covered'],
    marsh: ['dry', 'dry', 'wade1', 'wade2', 'dry'],
    land: ['dry', 'dry', 'dry', 'dry', 'dry'],
  };
  const LADDER = { SugarKelp: 'weed', KnottedWrack: 'weed', Bladderwrack: 'weed', Eelgrass: 'weed', IrishMoss: 'low', SeaLettuce: 'low', HorsetailKelp: 'weed', Dulse: 'low', SeaLavender: 'land',
    Cordgrass: 'marsh', Cattail: 'marsh', Threesquare: 'marsh', BlackRush: 'marsh', SaltmeadowHay: 'land', Glasswort: 'land', MarramGrass: 'land', BeachPea: 'land' };
  const POSE_WATER = { dry: null, awash: 0.5, covered: 2, wade1: 0.5, wade2: 1 };
  const AWASH_LOW = 0.16;                                    // the skim a low plant is awash in, metres
  const COVER_TOP = 30;                                      // how high a covered weed is drawn, px
  /* The height the game is told, metres. It draws a plant under the water when the water is at least this deep, on top of it
     when it is less. Each picture serves a span of depths (up to 0.25 m, to 0.75, to 1.5, and over), so a picture with its wet
     part painted is told a height above its span, and a whole one a height below it: neither is ever drawn the wrong way */
  const SPAN = [0, 0.25, 0.75, 1.5, 9], toldHeight = (pose, hmax, water) => { const h = Math.round(hmax / PPU * 100) / 100, t = water == null ? 0 : tideIndex(water); return pose === 'awash' || pose === 'wade1' || pose === 'wade2' ? Math.max(h, SPAN[t] + 0.01) : t >= 2 ? Math.min(h, SPAN[t - 1] - 0.01) : h; };
  const baseKey = (key) => String(key).split('.')[0];
  const tideIndex = (water) => { let b = 0, d = 1e9; TIDE.forEach((t, i) => { const e = Math.abs(water - t); if (e < d) { d = e; b = i; } }); return b; };
  const TALL = { spring: 0.62, summer: 1, autumn: 1, winter: 0.74 }, WADE = { wade1: 0.35, wade2: 0.95 };   // a grass's height through its year; the least height, metres, that stands out of 0.5 and 1 m
  function poseOf(key, water, stage, season) {
    const k = baseKey(key), l = POSES[(PIECES[key] && PIECES[key].ladder) || LADDER[k]]; if (!l) throw unknown(key); if (water == null) return 'dry';
    const p = l[tideIndex(water)]; return WADE[p] && byKey[k].h / PPU * (STAGES[stage] || 1) * (TALL[season] || 1) < WADE[p] ? 'dry' : p;
  }
  const unknown = (key) => new Error('ShorePlantRig6: unknown plant key "' + String(key) + '"');

  /* which way things go. Everything on one shore is combed the same way, or a bed is only a heap */
  const EBB = 66 * D2R, FLOW = -27 * D2R;                    // ground angles: 0 east, 90 south

  // ---- the builder ------------------------------------------------------------------------------------------------------
  function Builder(sp, o) {
    this.sp = sp; this.o = o; this.prims = []; this.ids = 0; this.sd = o.seed; this.lay = 0;
    this.ramps = [SNOW.map(h2r)]; this.rmap = new Map(); this.part = 0;
    this.sky = sp.sea ? (o.pose === 'dry' ? 0 : 0.45) : 0.58;                 // how far a strap's face is turned to the sky
  }
  Builder.prototype.rnd = function () { let a = (this.rs = ((this.rs == null ? (this.sd ^ 0x5bd1e995) : this.rs) + 0x6D2B79F5) | 0); let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
  Builder.prototype.r = function (a, b) { return a + (b - a) * this.rnd(); };
  Builder.prototype.ramp = function (tones) { const k = tones.join(); if (this.rmap.has(k)) return this.rmap.get(k); this.ramps.push(tones.map(h2r)); this.rmap.set(k, this.ramps.length - 1); return this.ramps.length - 1; };
  /* a weed's ramp in this season or look */
  Builder.prototype.weed = function (key) {
    if (this.o.ramp) return this.ramp(this.o.ramp);
    const y = this.o.look ? LOOK[this.o.look] : YEAR[this.o.season]; return this.ramp(WEED[key].map(h => mix(h, y[0], y[1])));
  };
  /* A RIBBON.  pts: its middle line. w(s): half width in px at s 0..1. across(s, i): the world direction its width lies in
     (or one vector). base(s, u): its tone before edges and shadows, 0..5; u -1..1 across. o.edge: 0 no lit edge, 1 lit edge.
     o.lift: raises it in the pile without moving it on the screen. All its pieces share one stamp. */
  Builder.prototype.ribbon = function (pts, w, across, rid, base, o) {
    o = o || {}; const n = pts.length - 1, id = this.ids++, part = o.part == null ? this.part : o.part, W = typeof w === 'function' ? w : () => w;
    const A = pts.map((p, i) => typeof across === 'function' ? across(i / n, i) : across);
    for (let i = 0; i < n; i++) this.prims.push({ k: 5, a: pts[i], b: pts[i + 1], A: A[i], B: A[i + 1], wa: W(i / n), wb: W((i + 1) / n), s0: i / n, s1: (i + 1) / n,
      rid, mat: o.mat == null ? M.BLADE : o.mat, id, part, base, edge: o.edge == null ? 1 : o.edge, lift: o.lift || 0, sky: o.sky == null ? this.sky : o.sky, tilt: o.tilt || 0 });
    return id;
  };
  /* a low mass: the dark body under a pile or the crown of a tuft. Drawn as an ellipsoid with a ragged rim */
  Builder.prototype.mass = function (p, r, rid, tone, o) {
    o = o || {}; const rs = [r[0], Math.hypot(r[2] * CE, r[1] * SE), Math.hypot(r[2] * SE, r[1] * CE)];
    this.prims.push({ k: 4, p, r, rs, rid, mat: o.mat == null ? M.BLADE : o.mat, id: this.ids++, part: o.part == null ? this.part : o.part, tone, sd: this.rnd() * 7, amp: o.amp == null ? 1 : o.amp, lift: o.lift || 0, dome: o.dome == null ? 1 : o.dome });
  };
  /* a small flat shape set square to the camera: a flower, a seed head, a bladder. rows of characters, '.' clear, a digit its tone */
  Builder.prototype.stamp = function (p, rows, rid, o) {
    o = o || {}; const h = rows.length, w = rows[0].length, px = [];
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (rows[y][x] !== '.') px.push([x - (w >> 1), y - (h >> 1), +rows[y][x]]);
    this.prims.push({ k: 0, p, px, r: Math.max(w, h) / 2, rid, mat: o.mat == null ? M.BLADE : o.mat, id: this.ids++, part: o.part == null ? this.part : o.part, n: o.n || [-0.15, -0.55, 0.82], lift: o.lift == null ? 1 : o.lift });
  };

  const add = (p, v, k) => [p[0] + v[0] * k, p[1] + v[1] * k, p[2] + v[2] * k];
  const flatAcross = (h) => [-Math.sin(h), Math.cos(h), 0];
  const turn = (a, b, t) => { let d = (b - a) % TAU; if (d > Math.PI) d -= TAU; if (d < -Math.PI) d += TAU; return a + d * t; };
  /* a line walked over the ground: heading th turning toward `to` by `comb`, wandering by `wig`; z(s) its height */
  function walk(B, p0, th, to, comb, L, wig, z, step) {
    const n = Math.max(3, Math.round(L / (step || 3))), st = L / n, pts = [p0.slice()], hd = [th], ph = B.rnd() * TAU, fq = B.r(1.0, 1.9); let p = p0.slice();
    for (let i = 1; i <= n; i++) {
      const s = i / n, h = turn(th, to, comb * Math.min(1, s * 1.5)) + Math.sin(ph + s * TAU * fq) * wig;
      p = [p[0] + Math.cos(h) * st, p[1] + Math.sin(h) * st, z(s)]; pts.push(p.slice()); hd.push(h);
    }
    hd[0] = hd[1]; return { pts, hd };
  }
  /* a line rising through the water: starts steep, leans over with the flow, never above `top` */
  function rise(B, p0, th, L, el0, el1, top, wig, step) {
    const n = Math.max(3, Math.round(L / (step || 3))), st = L / n, pts = [p0.slice()], hd = [th], ph = B.rnd() * TAU, fq = B.r(0.8, 1.5); let p = p0.slice();
    for (let i = 1; i <= n; i++) {
      const s = i / n, h = turn(th, FLOW, 0.75 * s) + Math.sin(ph + s * TAU * fq) * wig, el = lerp(el0, el1, Math.pow(s, 0.8)) * clamp((top - p[2]) / (top * 0.3), 0, 1);
      p = [p[0] + Math.cos(h) * Math.cos(el) * st, p[1] + Math.sin(h) * Math.cos(el) * st, Math.min(top, p[2] + Math.sin(el) * st)]; pts.push(p.slice()); hd.push(h);
    }
    hd[0] = hd[1]; return { pts, hd };
  }
  /* the across direction of something standing in the water: square to the camera, so it shows its flat */
  const faceAcross = (pts) => (s, i) => { const a = pts[Math.max(0, i - 1)], b = pts[Math.min(pts.length - 1, i + 1)], t = nrm([b[0] - a[0], b[1] - a[1], b[2] - a[2]]); let c = cross(t, [0, CE, SE]); if (Math.hypot(c[0], c[1], c[2]) < 0.05) c = [1, 0, 0]; return nrm(c); };

  // ---- the weeds ---------------------------------------------------------------------------------------------------------
  /* WRACK.  A holdfast with branching straps. bead: air bladders in the strap itself, one a year (knotted wrack); pair:
     bladders two by two beside the midrib and swollen forked tips (bladderwrack). reach: how far it lies when dry. */
  const WRACK = {
    KnottedWrack: { reach: 0.71, w: 1.25, fork: 0.26, bead: 8, tip: 0.35, under: 7, upper: 10, fronds: 8, shoot: 4 },
    Bladderwrack: { reach: 1.00, w: 1.55, fork: 0.42, bead: 0, tip: 1.10, under: 6, upper: 9, fronds: 7, shoot: 6, stem: 0.52, leaf: 1.10 },   // stem, leaf: when covered, a thin axis with many small blades, or it reads as coral
  };
  const beads = (B, T, L) => { if (!T.bead) return () => 0; const n = Math.max(1, Math.round(L / T.bead)), off = B.rnd(); return (s) => { if (s < 0.14) return 0; const f = (s * n + off) % 1; return f > 0.30 && f < 0.68 ? 1 : 0; }; };
  /* one strap lying down: it runs with the ebb, forks near its end, and shows its lit tips */
  function strapDry(B, T, from, th, to, L, w, rid, o) {
    const hump = o.hump == null ? 1.4 : o.hump, dip = o.dip, z = (s) => 0.4 + from[2] * Math.max(0, 1 - s * 1.6) + hump * Math.sin(Math.PI * Math.min(1, s * 1.1 + 0.05));
    const g = walk(B, from, th, to, 0.75, L, o.wig == null ? 0.22 : o.wig, z), bd = o.under || o.still ? () => 0 : beads(B, T, L), last = !o.fork;
    if (dip) for (const p of g.pts) p[2] += dip(p[0], p[1]);
    B.ribbon(g.pts, (s) => w * (1 - 0.30 * s) * (last && s > 0.72 ? 0.85 + T.tip * 0.5 : 1) + bd(s) * 0.7, (s, i) => flatAcross(g.hd[i]), rid,
      (s) => o.tone + (o.under ? 0 : bd(s) ? 1 : 0) + (last && !o.under && !o.mute && s > 0.62 ? 1 : 0), { lift: o.lift, part: o.part });
    if (last) return; const e = g.pts[g.pts.length - 1], h = g.hd[g.hd.length - 1], base = [e[0], e[1], 0.6];
    for (const sg of [-1, 1]) strapDry(B, T, base, h + sg * T.fork * B.r(0.7, 1.3), turn(h, to, 0.5) + sg * T.fork * 0.6, L * B.r(0.42, 0.75), w * 0.86, rid, Object.assign({}, o, { fork: o.fork - 1, tone: o.still ? o.tone : Math.min(3, o.tone + (o.mute && sg > 0 ? 0 : 1)), lift: o.lift + 0.12 }));
  }
  function wrackDry(B, key, at, size, o) {
    const T = WRACK[key], reach = byKey[key].h * T.reach * size * (o.len || 1), w = T.w * (0.72 + 0.28 * size), fan = o.fan == null ? 1.2 : o.fan, to = o.to == null ? EBB : o.to, dens = (0.4 + 0.6 * size) * (o.dens || 1), lvl = o.lvl || 0;
    /* the under layer: broad and dark, it closes the heap; then the straps on top, those nearest the middle last */
    const nu = Math.max(2, Math.round(T.under * dens)), nt = Math.max(3, Math.round(T.upper * dens)), rx = 4.2 * size, ry = 2.6 * size;
    for (let k = 0; k < nu; k++) { const q = nu < 2 ? 0 : (k + B.r(0.25, 0.75)) / nu - 0.5; strapDry(B, T, [at[0] - q * rx * 1.6, at[1] + B.r(-ry, ry * 0.4), 1.4], to + q * 2.5 * fan, to + q * 1.1 * fan, reach * B.r(0.55, 0.95) * (1 - 0.25 * q * q * 4), w * 1.45, o.rid, { under: 1, fork: 0, tone: o.dark ? 0 : q > 0.1 ? 0 : 1, lift: lvl + k * 0.05, part: o.part == null ? k % 6 : o.part, dip: o.dip }); }
    const ord = []; for (let k = 0; k < nt; k++) ord.push([(k + B.r(0.2, 0.8)) / nt - 0.5, B.rnd()]); ord.sort((a, b) => Math.abs(b[0]) + b[1] * 0.4 - Math.abs(a[0]) - a[1] * 0.4);
    ord.forEach(([q, r], k) => strapDry(B, T, [at[0] - q * rx, at[1] + B.r(-ry, ry * 0.6), 2.2], to + q * 2.3 * fan, to + q * 1.0 * fan, reach * (0.36 + 0.24 * r) * (1 - 0.2 * Math.abs(q)), w, o.rid, { mute: o.calm || (o.mound && r < 0.36), still: o.calm, fork: r > 0.75 ? 2 : 1, tone: o.calm ? (k % 3 === 0 ? 2 : 1) : clamp((o.mound ? (k % 3 === 0 ? 0 : 1) : k % 3 === 0 ? 1 : 2) + (o.mound || 0), 0, 3), lift: lvl + 0.8 + k * 0.45, part: o.part == null ? k % 6 : o.part, dip: o.dip }));
  }
  /* one frond standing in the water: an axis that rises and leans, with side shoots off it. top: where it must lie over */
  function frondUp(B, T, from, lean, side, L, w, top, rid, o) {
    const m = Math.max(4, Math.round(L / 2.6)), st = L / m, pts = [from.slice()], an = [lean], ph = B.rnd() * TAU; let p = from.slice();
    for (let i = 1; i <= m; i++) {
      const s = i / m, room = clamp((top - p[2]) / 7, 0, 1), want = lean * (1 + 0.5 * s) + 0.42 * s + Math.sin(ph + s * 5) * 0.16, a = lerp((want >= 0 ? 1 : -1) * 1.5, want, room);
      p = [p[0] + Math.sin(a) * st, p[1] + side * st * 0.16, Math.min(top, p[2] + Math.max(0, Math.cos(a)) * st)]; pts.push(p.slice()); an.push(a);
    }
    const bd = beads(B, T, L), tn = (s) => o.tone + (s > 0.35 ? 1 : 0) + (s > 0.8 ? 1 : 0);
    const ws = w * (T.stem || 1), wl = w * (T.leaf || 0.8);
    B.ribbon(pts, (s) => ws * (1 - 0.28 * s) * (s > 0.86 ? 0.9 + T.tip * 0.5 : 1) + bd(s) * 0.7, faceAcross(pts), rid, (s) => tn(s) + (bd(s) ? 1 : 0), { part: o.part, lift: o.lift || 0 });
    const ns = Math.max(1, Math.round(T.shoot * (L / 26))); let sg = B.rnd() < 0.5 ? -1 : 1;
    for (let k = 0; k < ns; k++, sg = -sg) {
      const s0 = 0.26 + 0.62 * (k + 0.5 * B.rnd()) / ns, i0 = Math.min(m - 1, Math.round(s0 * m)), l = L * B.r(0.16, 0.28) * (1.1 - 0.5 * s0), mm = Math.max(2, Math.round(l / 2.6)), q = [pts[i0].slice()]; let c = pts[i0].slice(), b = an[i0] + sg * B.r(0.55, 0.85) * (T.tip > 1 ? 1.1 : 0.9);
      for (let i = 1; i <= mm; i++) { const r = l / mm; b += 0.10 - sg * 0.10; c = [c[0] + Math.sin(b) * r, c[1], Math.max(0.6, Math.min(top, c[2] + Math.cos(b) * r))]; q.push(c.slice()); }
      B.ribbon(q, (s) => T.leaf ? wl * (s < 0.25 ? 0.5 : Math.sin(Math.PI * (0.18 + 0.74 * s))) : wl * (s > 0.55 ? 0.8 + T.tip * 0.6 : 0.9), faceAcross(q), rid, (s) => tn(s0) + (s > 0.45 ? 1 : 0), { part: o.part, lift: (o.lift || 0) + 0.3 });
    }
  }
  /* one frond awash: a stalk up through the water, then the strap lies flat on the surface and trails with the flow */
  function frondAfloat(B, T, from, lean, L, w, top, rid, o) {
    const up = Math.hypot(top, top * Math.tan(clamp(lean, -0.7, 0.7))), top2 = [from[0] + top * Math.tan(clamp(lean, -0.7, 0.7)) * 0.8, from[1] + o.side * 2, top - 0.4];
    B.ribbon([from, [lerp(from[0], top2[0], 0.45), lerp(from[1], top2[1], 0.5), top * 0.55], top2], w * 0.8, [1, 0, 0], rid, (s) => s > 0.5 ? 1 : 0, { part: o.part, edge: 0 });
    const lay = (at, th, l, ww, fork, tone, lift) => {
      const g = walk(B, at, th, FLOW + o.drift, 0.7, l, 0.26, () => top), bd = beads(B, T, l);
      B.ribbon(g.pts, (s) => ww * (1 - 0.25 * s) * (!fork && s > 0.72 ? 0.85 + T.tip * 0.5 : 1) + bd(s) * 0.7, (s, i) => flatAcross(g.hd[i]), rid, (s) => tone + (bd(s) ? 1 : 0) + (!fork && s > 0.6 ? 1 : 0), { part: o.part, lift });
      if (!fork) return; const e = g.pts[g.pts.length - 1], h = g.hd[g.hd.length - 1];
      for (const sg of [-1, 1]) lay(e, h + sg * T.fork * B.r(0.9, 1.5), l * B.r(0.45, 0.75), ww * 0.86, fork - 1, tone + (sg < 0 ? 1 : 0), lift + 0.1);
    };
    lay([top2[0], top2[1], top], FLOW + o.drift + clamp(lean, -1, 1) * 1.1 + o.side * 0.3, Math.max(8, L - up) * 0.62, w, 1, o.tone, 0.4 + o.lift);
  }
  function wrackWet(B, key, at, size, o) {
    const T = WRACK[key], sp = byKey[key], awash = o.pose === 'awash', top = awash ? 16 : COVER_TOP - 1, n = Math.max(2, Math.round((awash ? T.fronds + 1 : T.fronds) * (0.45 + 0.55 * size) * (o.dens || 1))), w = T.w * (0.70 + 0.30 * size), LL = (awash ? Math.min(46, sp.h * 1.05) : Math.min(33, sp.h)) * size * (o.len || 1);
    const ks = []; for (let k = 0; k < n; k++) ks.push([(k + B.r(0.3, 0.7)) / n - 0.5, B.rnd()]);
    ks.sort((a, b) => a[1] - b[1]).forEach(([q, r], k) => {
      const back = k < n * 0.5, root = [at[0] + q * 5 * size, at[1] + (back ? -1.6 : 1.4) * size, 0.4], len = LL * B.r(0.66, 1) * (1 - 0.3 * Math.abs(q)), part = o.part == null ? k % 6 : o.part;
      if (awash) frondAfloat(B, T, root, q * 1.5, len, w * 1.15, LL > 22 ? top : LL * 0.6, o.rid, { side: (r - 0.5) * 2.4, drift: (o.to == null ? 0 : o.to - EBB) * 0.6, tone: k % 3 === 0 ? 1 : 2, part, lift: k * 0.15 });
      else frondUp(B, T, root, q * 1.35 - 0.04, back ? -1 : 1, len, w, top - r * 4, o.rid, { tone: back ? 0 : 1, part, lift: 0 });
    });
  }

  /* SUGAR KELP.  A thin stalk, then a long ruffled ribbon with a pale middle. Dry, it folds over itself. */
  function kelpBlade(B, g, across, hw, rid, o) {
    const ph = B.rnd() * TAU, fr = Math.max(1.5, o.L / 10), stalk = o.stalk == null ? 0.12 : o.stalk, lit = o.lit == null ? 0.5 : o.lit;
    /* the ruffle: each edge swells and draws in slowly by itself. No line runs along it: the crests
       catch the light and the rest of the strap is one flat tone, or it reads as rope */
    const ruf = (s, sg) => Math.sin(ph * (sg > 0 ? 1 : 1.7) + s * fr * TAU * (sg > 0 ? 1 : 0.83));
    const body = (s) => { if (s < stalk) return 0.75; const q = (s - stalk) / (1 - stalk); return hw * Math.min(1, 0.34 + q * 2.6) * (q > 0.55 ? 1 - 0.72 * Math.pow((q - 0.55) / 0.45, 1.5) : 1); };
    B.ribbon(g.pts, (s) => Math.max(0.7, body(s) * (s < stalk ? 1 : 1.12)), across, rid, (s, u) => {
      if (s < stalk) return o.tone;
      const a = Math.abs(u), k = o.shade ? o.shade(s) : 0, r = ruf(s, u > 0 ? 1 : -1);
      if (a > 0.78 + 0.25 * r && hw > 2.2) return -1;                                                       // the edge draws in: no pixel
      if (a < 0.40 && Math.abs(s - lit) < 0.27) return o.tone + 4;                                       // the pale middle, along one stretch
      if (a > 0.60 && r > 0.35) return o.tone + 3 + k;                                                       // a crest of the ruffle, in the light
      return o.tone + 2 + k;
    }, { part: o.part, lift: o.lift, tilt: 0.25, edge: 0 });
  }
  function kelpDry(B, at, size, o) {
    const sp = byKey.SugarKelp, n = o.blades || Math.max(2, Math.round(5 * (0.35 + 0.65 * size))), hw = 4.4 * (0.5 + 0.5 * size), to = o.to == null ? EBB : o.to, fan = o.fan == null ? 1 : o.fan;
    for (let k = 0; k < n; k++) {
      /* the long ones lie at the bottom, the short ones on top, all combed downhill. One in three is folded flat back on itself */
      const L = sp.h * size * lerp(0.90, 0.50, n < 2 ? 0 : k / (n - 1)) * B.r(0.88, 1.04) * (o.len || 1), side = ((k * 0.618 + 0.2) % 1 - 0.5) * 2, th = to + side * 0.92 * fan + B.r(-0.12, 0.12), st = 2.6, m = Math.max(6, Math.round(L / st)), ph = B.rnd() * TAU, wv = B.r(0.7, 1.1);
      const f1 = o.folds != null ? (B.rnd() < o.folds ? B.r(0.62, 0.74) : 9) : k % 3 !== 2 ? 9 : B.r(0.58, 0.68), sg = side > 0 ? -1 : 1, pts = [], hd = []; let p = [at[0] + B.r(-2.5, 2.5), at[1] + B.r(-2, 2), 1.6], h = th; pts.push(p.slice()); hd.push(h);
      for (let i = 1; i <= m; i++) {
        const s = i / m, tgt = turn(th, to, Math.min(1, s * 1.5) * 0.62) + Math.sin(ph + s * TAU * wv) * (o.wave || 0.42) * Math.min(1, s * 3) + (s > f1 ? sg * 2.7 : 0);
        h = turn(h, tgt, s > f1 ? 0.92 : 0.5); p = [p[0] + Math.cos(h) * st, p[1] + Math.sin(h) * st, 0.8 + 0.5 * Math.sin(ph + s * 9) + (s > f1 ? 1.2 : 0)]; pts.push(p.slice()); hd.push(h);
      }
      const deep = k < n * 0.5 ? 0 : 1;
      kelpBlade(B, { pts, hd }, (s, i) => flatAcross(hd[i]), hw * lerp(1.05, 0.82, k / Math.max(1, n - 1)), o.rid, { L, tone: deep, lift: (o.lvl || 0) + k * 1.1, part: o.part == null ? k % 6 : o.part, shade: (s) => s > f1 ? 1 : 0, lit: 0.40 + 0.2 * ((k * 0.618) % 1) });
    }
  }
  function kelpWet(B, at, size, o) {
    const sp = byKey.SugarKelp, awash = o.pose === 'awash', top = awash ? 16 : COVER_TOP - 1, n = o.blades || Math.max(2, Math.round(4 * (0.35 + 0.65 * size))), hw = 4.0 * (0.5 + 0.5 * size), room0 = sp.w * 0.86 * size + 8;
    for (let k = 0; k < n; k++) {
      const q = n < 2 ? 0 : k / (n - 1) - 0.5, L = Math.min(room0, sp.h * size * 0.80) * [0.82, 1, 0.68, 0.92, 0.58][k % 5] * B.r(0.92, 1.0), m = Math.max(6, Math.round(L / 2.6)), st = L / m, ph = B.rnd() * TAU, wv = B.r(1.0, 1.5);
      const h0 = FLOW + q * (awash ? 2.0 : 1.5), topK = awash ? top : top - 9 * ((k * 0.618) % 1), pts = [], hd = []; let p = [at[0] + q * 5, at[1] + q * 5, 0.5]; pts.push(p.slice()); hd.push(h0);
      for (let i = 1; i <= m; i++) {
        const s = i / m, up = clamp((topK - p[2]) / (awash ? 4 : 8), 0, 1), el = awash ? 1.3 * up : 1.25 * up * (1 - 0.4 * s) + Math.sin(ph + s * TAU * wv) * 0.55 * Math.min(1, Math.max(0, s - 0.2) * 3), h = turn(h0, FLOW, s * 0.55) + Math.sin(ph * 1.3 + s * TAU * wv) * (awash ? 0.55 : 0.30) * Math.min(1, s * 2);
        p = [p[0] + Math.cos(h) * Math.cos(el) * st, p[1] + Math.sin(h) * Math.cos(el) * st, clamp(p[2] + Math.sin(el) * st, 0.5, topK)]; pts.push(p.slice()); hd.push(h);
      }
      /* in the current a blade shows its flat and, once or twice, turns toward its edge */
      const fa = faceAcross(pts), tw = B.rnd() * TAU, across = (s, i) => { if (awash && pts[i][2] > top - 1.5) return flatAcross(hd[i]); const f = fa(s, i), g2 = flatAcross(hd[i]), c = 0.78 + 0.22 * Math.sin(tw + s * 7); return nrm([f[0] * c + g2[0] * (1 - c), f[1] * c + g2[1] * (1 - c), f[2] * c + g2[2] * (1 - c)]); };
      kelpBlade(B, { pts, hd }, across, hw * B.r(0.88, 1.05), o.rid, { L, tone: k % 2 ? 1 : 0, part: o.part == null ? k % 6 : o.part, lift: q * 2, stalk: 0.15 });
    }
  }

  /* EELGRASS.  Long soft blades, all leaning one way. */
  function eelgrass(B, at, size, o) {
    const sp = byKey.Eelgrass, pose = o.pose, n = Math.max(4, Math.round((o.blades || 15) * (0.45 + 0.55 * size))), rx = (o.rx || 6) * size, L0 = sp.h * size;
    for (let k = 0; k < n; k++) {
      const a = B.rnd() * TAU, q = Math.sqrt(B.rnd()), p = [at[0] + Math.cos(a) * q * rx, at[1] + Math.sin(a) * q * rx * 0.8, 0.3], L = L0 * B.r(0.55, 0.98), wide = 0.95 * (0.7 + 0.3 * size), tone = k % 3 === 0 ? 1 : 2, part = k % 6; let g, ac;
      if (pose === 'dry') { g = walk(B, p, (o.to == null ? EBB : o.to) - 0.35 + B.r(-0.5, 0.5), (o.to == null ? EBB : o.to) - 0.2, 0.7, L, 0.16, (s) => 0.4 + 1.6 * Math.sin(Math.PI * Math.min(1, s * 1.2)) * (k / n), 4); ac = (s, i) => flatAcross(g.hd[i]); }
      else {
        const top = pose === 'awash' ? 16 : COVER_TOP * B.r(0.78, 1), m = Math.max(4, Math.round(L / 4)), st = L / m, pts = [p.slice()], hd = [FLOW]; let c = p.slice(), h0 = FLOW + B.r(-0.35, 0.35);
        for (let i = 1; i <= m; i++) { const s = i / m, up = clamp((top - c[2]) / (pose === 'awash' ? 5 : 12), 0, 1), el = (pose === 'awash' ? 1.25 : lerp(1.32, 0.72, s)) * up, h = h0 + Math.sin(s * 3 + k) * 0.14; c = [c[0] + Math.cos(h) * Math.cos(el) * st, c[1] + Math.sin(h) * Math.cos(el) * st, Math.min(top, c[2] + Math.sin(el) * st)]; pts.push(c.slice()); hd.push(h); }
        g = { pts, hd }; const fa = faceAcross(pts); ac = (s, i) => pose === 'awash' && pts[i][2] > top - 1.5 ? flatAcross(hd[i]) : fa(s, i);
      }
      B.ribbon(g.pts, (s) => wide * (1 - 0.4 * s), ac, o.rid, (s) => s < 0.28 ? tone - 1 : s > 0.72 ? tone + 2 : tone + 1, { part, edge: 0, lift: pose === 'dry' ? k * 0.12 : 0 });
    }
  }

  /* IRISH MOSS.  A cushion of small forked fans. Dry they lie over each other like scales, dark, their ends bleached; covered
     they stand open. */
  function moss(B, at, size, o) {
    if (o.pose === 'dry' && !o.inside) at = [at[0] + 3 * size, at[1] + 11 * size, 0];
    const sp = byKey.IrishMoss, pose = o.pose, dry = pose === 'dry', rx = (o.rx || sp.w * (dry ? 0.36 : 0.25)) * size, ry = rx * (dry ? 0.66 : 0.70), n = o.n || Math.max(6, Math.round((dry ? 34 : 17) * size * size + 5)), list = [];
    for (let k = 0; k < n * 6 && list.length < n; k++) { const a = B.rnd() * TAU, q = Math.sqrt(B.rnd()), x = Math.cos(a) * q * rx, y = Math.sin(a) * q * ry; if (list.every(p => Math.hypot(p[0] - x, p[1] - y) > 3.1)) list.push([x, y, q, a]); }
    if (dry) B.mass([at[0], at[1] + (o.inside ? -1.5 : 0), 0.3], [rx * (o.inside ? 0.72 : 0.74), ry * (o.inside ? 0.6 : 0.66), 1.6], o.rid, 0, { amp: 2.4, part: o.part || 0, lift: (o.lvl || 0) - 1.5 });
    list.sort((p, q) => p[1] - q[1]).forEach(([x, y, q, a], k) => {
      const part = o.part == null ? k % 7 : o.part, sun = -x / rx * 0.7 - y / ry * 0.7, base = sun > 0.20 ? 2 : sun < -0.75 ? 0 : 1, rim = q > 0.68 || k % 5 === 0;
      if (dry) {
        const to = o.to == null ? EBB : o.to, th = turn(a, to, 0.45) + B.r(-0.4, 0.4), L = B.r(5, 8) * (0.6 + 0.4 * size), z = 1.2 + 3.2 * (1 - q * q) * size;
        const go = (p, h, l, w, d, t) => { const e = [p[0] + Math.cos(h) * l, p[1] + Math.sin(h) * l, Math.max(0.4, p[2] - 0.5)]; B.ribbon([p, [(p[0] + e[0]) / 2, (p[1] + e[1]) / 2, p[2] + 0.3], e], (s) => w * (0.75 + 0.45 * s), flatAcross(h), o.rid, (s) => t + (d ? (rim && s > 0.5 ? 3 : 1) : 0), { part, lift: (o.lvl || 0) + (1 - q) * 2 + k * 0.03 + d * 0.2, edge: 0 }); if (!d) for (const sg of [-1, 1]) go(e, h + sg * B.r(0.35, 0.65), l * 0.62, w, 1, t); };
        go([at[0] + x * 0.8, at[1] + y * 0.8, z], th, L * 0.6, 1.0, 0, base);
      } else {
        const top = pose === 'awash' ? AWASH_LOW * PPU : 17, L = B.r(10, 16.5) * (0.55 + 0.45 * size) * (1 - 0.25 * q), lean = x / rx * 0.75 + 0.10 + B.r(-0.15, 0.15);
        const go = (p, b, l, w, d, t) => { const e = [p[0] + Math.sin(b) * l, p[1], Math.min(top, p[2] + Math.cos(b) * l)], flat = pose === 'awash' && e[2] >= top - 0.3; if (flat) e[1] += (d ? 0.5 : 0.2) * l; B.ribbon([p, e], (s) => w * (0.70 + 0.55 * s), flat ? flatAcross(Math.atan2(e[1] - p[1], e[0] - p[0])) : [1, 0, 0], o.rid, (s) => t + d + (d === 2 && rim ? 1 : 0), { part, lift: d * 0.2, edge: 0 }); if (d < 2) for (const sg of [-1, 1]) go(e, b + sg * B.r(0.32, 0.62), l * 0.72, w * 0.95, d + 1, t); };
        go([at[0] + x * 0.75, at[1] + y * 0.75, 0.4], lean, L * 0.42, 0.95, 0, y > ry * 0.2 ? 1 : 0);
      }
    });
  }
  /* SEA LETTUCE.  Thin ruffled sheets from one point: crumpled in a wet heap, or open like a leaf */
  function sheetLeaf(B, pts, across, hw, rid, o) {
    const ph = B.rnd() * TAU, p2 = B.rnd() * TAU, fr = o.fr || 2.2;
    B.ribbon(pts, (s) => hw * Math.pow(Math.sin(Math.PI * clamp(0.08 + 0.74 * s, 0, 0.90)), 0.65) * (1 + (o.wavy || 0.10) * Math.sin(ph + s * (o.wavy ? 15 : 9))), across, rid, (s, u) => {
      const a = Math.abs(u), r = Math.sin(ph + s * fr * TAU + (u > 0 ? 1.8 : 0)), f = Math.sin(p2 + u * 2.6 + s * (o.crease || 4));
      if (a > 0.84 + 0.18 * r) return -1; return o.tone + (a > 0.66 ? (r > 0 ? 2 : 1) : f > 0.55 ? 1 : f < -0.62 ? -1 : 0);
    }, { part: o.part, lift: o.lift, edge: 0, tilt: 0.3 });
  }
  function lettuce(B, at, size, o) {
    const sp = byKey.SeaLettuce, pose = o.pose, half = sp.w / 2 * size, n = Math.max(3, Math.round(7 * (0.4 + 0.6 * size)));
    for (let k = 0; k < n; k++) {
      const q = (k + 0.5) / n, part = o.part == null ? k % 7 : o.part;
      if (pose === 'dry') {
        const to = o.to == null ? EBB : o.to, th = to + ((k * 0.618) % 1 - 0.5) * 3.4, L = half * B.r(0.62, 0.98), g = walk(B, [at[0] + B.r(-3, 3) * size, at[1] + B.r(-2, 2) * size, 1.4], th, to, 0.5, L, 0.35, (s) => 0.6 + 1.4 * Math.abs(Math.sin(s * 5 + k)), 2.5);
        sheetLeaf(B, g.pts, (s, i) => flatAcross(g.hd[i]), 4.4 * (0.45 + 0.55 * size) * B.r(0.8, 1.1), o.rid, { tone: q < 0.5 ? 1 : 2, part, lift: k * 0.8, crease: 9, fr: 3 });
      } else {
        const top = pose === 'awash' ? AWASH_LOW * PPU : 14, a = ((k * 0.618 + B.r(-0.09, 0.09) + 1) % 1) * TAU, L = half * B.r(0.58, 0.94), m = 7, st = L / m, pts = [[at[0] + Math.cos(a) * B.r(0, 3) * size, at[1] + Math.sin(a) * B.r(0, 2.5) * size, 0.4]], back = Math.sin(a) < 0; let p = pts[0]; const el0 = pose === 'awash' ? 0.9 : back ? 1.15 : 0.72;
        for (let i = 1; i <= m; i++) { const s = i / m, el = el0 * (1 - 0.75 * s) * clamp((top - p[2]) / 3, 0, 1) + 0.18 * Math.sin(s * 8 + k), h = turn(a, FLOW, 0.25 * s); p = [p[0] + Math.cos(h) * Math.cos(el) * st, p[1] + Math.sin(h) * Math.cos(el) * st, clamp(p[2] + Math.sin(el) * st, 0.4, top)]; pts.push(p); }
        const fa = faceAcross(pts); sheetLeaf(B, pts, (s, i) => { const h = Math.atan2(pts[Math.min(m, i + 1)][1] - pts[Math.max(0, i - 1)][1], pts[Math.min(m, i + 1)][0] - pts[Math.max(0, i - 1)][0]), f = fa(s, i), g = flatAcross(h), c = pose === 'awash' ? 0 : 0.5, dt = f[0] * g[0] + f[1] * g[1] < 0 ? -1 : 1; return nrm([f[0] * c * dt + g[0] * (1 - c), f[1] * c * dt + g[1] * (1 - c), f[2] * c * dt]); }, 6.6 * (0.45 + 0.55 * size) * B.r(0.80, 1.1), o.rid, { tone: k % 3 === 0 ? 1 : 2, part, lift: back ? 0 : 0.6 + k * 0.2, crease: 7, fr: 3.2, wavy: 0.30 });
      }
    }
  }

  /* HORSETAIL KELP.  A stiff stalk, and at the end of it a hand of long smooth straps. No ruffle and no pale middle: that is how
     it is told from sugar kelp. Dry, the stalk leans down and the hand lies over the rock */
  function horsetail(B, at, size, o) {
    const sp = byKey.HorsetailKelp, pose = o.pose, dry = pose === 'dry', to = o.to == null ? EBB : o.to, n = o.blades || Math.max(3, Math.round(8 * (0.4 + 0.6 * size))), top = pose === 'awash' ? 16 : COVER_TOP - 1, sl = sp.h * 0.24 * size, hw = 2.1 * (0.6 + 0.4 * size), part0 = o.part == null ? 0 : o.part, lvl = o.lvl || 0, lean = B.r(-0.25, 0.25);
    const stem = []; for (let i = 0; i <= 5; i++) { const s = i / 5; stem.push(dry ? [at[0] + Math.cos(to + lean) * sl * s, at[1] + Math.sin(to + lean) * sl * s, 1 + 3.2 * Math.sin(s * Math.PI * 0.8)] : [at[0] + sl * (0.16 * s + 0.22 * s * s) + lean * 5 * s, at[1], 0.4 + Math.min(top - 4, sl * 0.86) * s]); }
    B.ribbon(stem, (s) => 1.25 - 0.25 * s, dry ? flatAcross(to + lean) : [1, 0, 0], o.rid, (s, u) => u < 0 ? 2 : 1, { part: part0, edge: 0, lift: lvl, mat: M.STEM });
    const hand = stem[5], ord = []; for (let k = 0; k < n; k++) ord.push(k); if (dry) ord.sort((a, b) => Math.abs(b - (n - 1) / 2) - Math.abs(a - (n - 1) / 2) || a - b);
    ord.forEach((k, j) => {
      const q = n < 2 ? 0 : k / (n - 1) - 0.5, L = sp.h * size * (dry ? 0.60 : 0.56) * (1 - 0.55 * q * q) * B.r(0.80, 1.02) * (o.len || 1), m = Math.max(6, Math.round(L / 2.6)), st = L / m, ph = B.rnd() * TAU, pts = [hand.slice()], hd = [], far = q < 0 ? 0 : 1; let p = hand.slice(), h = dry ? to + q * 1.7 : FLOW + q * 2.3;
      hd.push(h);
      for (let i = 1; i <= m; i++) {
        const s = i / m; h = dry ? turn(h, turn(to + q * 1.7, to, s * 0.75) + Math.sin(ph + s * 6) * 0.30 * s, 0.5) : turn(FLOW + q * 2.3, FLOW, s * 0.55) + Math.sin(ph + s * 5) * 0.22 * s;
        if (dry) p = [p[0] + Math.cos(h) * st, p[1] + Math.sin(h) * st, Math.max(0.6, p[2] - 0.35 * st) + 0.25 * Math.sin(ph + s * 9)];
        else { const room = clamp((top - 9 * (pose === 'awash' ? 0 : (k * 0.618) % 1) - p[2]) / 6, 0, 1), el = pose === 'awash' ? 1.25 * room : (1.10 - 0.55 * Math.abs(q)) * room * (1 - 0.55 * s) - 0.40 * s * s; p = [p[0] + Math.cos(h) * Math.cos(el) * st, p[1] + Math.sin(h) * Math.cos(el) * st, clamp(p[2] + Math.sin(el) * st, 0.5, top)]; }
        pts.push(p.slice()); hd.push(h);
      }
      const fa = faceAcross(pts), across = (s, i) => { const g = flatAcross(hd[Math.min(m, i)]); if (dry || (pose === 'awash' && pts[i][2] > top - 1.5)) return g; const f = fa(s, i), c = 0.75; return nrm([f[0] * c + g[0] * (1 - c), f[1] * c + g[1] * (1 - c), f[2] * c + g[2] * (1 - c)]); };
      const t0 = dry ? (j < n * 0.45 ? 0 : 1) : (j % 3 === 0 ? 0 : 1);
      B.ribbon(pts, (s) => hw * (0.62 + 0.55 * Math.sin(Math.PI * clamp(s * 1.05, 0, 1))) * (s > 0.86 ? 1 - (s - 0.86) * 4 : 1), across, o.rid, (s) => t0 + 1 + (k % 2 && s > 0.10 ? 1 : 0), { part: o.part == null ? 1 + k % 6 : o.part, lift: lvl + 0.6 + (dry ? j * 0.5 : far * 0.4 + q), edge: 0, tilt: 0.3 });
    });
  }
  /* DULSE.  Small flat hands, deep red, each cut into two or three broad fingers. Flat to the rock when dry, a fan when covered */
  function dulse(B, at, size, o) {
    const sp = byKey.Dulse, pose = o.pose, dry = pose === 'dry', to = o.to == null ? EBB : o.to, n = Math.max(3, Math.round((dry ? 7 : 5) * (0.45 + 0.55 * size))), top = pose === 'awash' ? AWASH_LOW * PPU : 16;
    for (let k = 0; k < n; k++) {
      const q = n < 2 ? 0 : k / (n - 1) - 0.5, j = (k * 0.618 + 0.31) % 1, L = sp.w * (dry ? 0.455 : 0.47) * size * B.r(0.80, 1.05), part = o.part == null ? k % 6 : o.part, tone = dry ? (k < n * 0.4 ? 0 : 1) : (k % 2 ? 3 : 2), w = (dry ? 1.9 : 2.0) * (0.6 + 0.4 * size), th = dry ? to + (j - 0.5) * 3.8 : q * 2.5 + 0.16;
      const base = [at[0] + B.r(-1.5, 1.5), at[1] + B.r(-1, 1), dry ? 1.2 + k * 0.2 : 0.4], step = (p, a, l) => dry ? [p[0] + Math.cos(a) * l, p[1] + Math.sin(a) * l, Math.max(0.5, p[2] - 0.2)] : (() => { const z = p[2] + Math.cos(a) * l * 0.92, over = Math.max(0, z - top); return [p[0] + Math.sin(a) * l + over * 0.4, p[1] + over * 0.8 + (q + 0.5) * 0.5, Math.max(0.5, Math.min(top, z))]; })();
      const palm = step(base, th, L * 0.48), ac = (a, b) => dry ? flatAcross(Math.atan2(b[1] - a[1], b[0] - a[0])) : pose === 'awash' ? [0.8, 0.6, 0] : nrm([b[2] - a[2], 0, -(b[0] - a[0])]);
      B.ribbon([base, [(base[0] + palm[0]) / 2, (base[1] + palm[1]) / 2, (base[2] + palm[2]) / 2 + (dry ? 0.3 : 0)], palm], (s) => w * (0.45 + 0.95 * s), ac(base, palm), o.rid, (s) => tone - (s < 0.35 ? 1 : 0), { part, edge: 0, lift: (o.lvl || 0) + k * 0.5, sky: dry ? 0 : 0.45 });
      const fs = k % 3 === 0 ? [-0.62, 0, 0.62] : [-0.42, 0.42]; fs.forEach((f, i) => { const a = th + f * B.r(0.85, 1.15), e = step(palm, a, L * B.r(0.42, 0.56)); B.ribbon([[palm[0] - (e[0] - palm[0]) * 0.18, palm[1] - (e[1] - palm[1]) * 0.18, palm[2]], [(palm[0] + e[0]) / 2, (palm[1] + e[1]) / 2, (palm[2] + e[2]) / 2], e], (s) => w * (0.80 + 0.35 * Math.sin(s * 2.6)) * (s > 0.8 ? 0.8 : 1), ac(palm, e), o.rid, (s, u) => tone + (s > 0.62 ? 1 : 0) + (u < -0.35 && s > 0.3 ? 1 : 0), { part, edge: 0, lift: (o.lvl || 0) + k * 0.5 + 0.1 + i * 0.05, sky: dry ? 0 : 0.45 }); });
    }
  }

  // ---- the marsh and the dune -----------------------------------------------------------------------------------------------
  /* colours of a grass through its year: green shoots, summer, gold, straw */
  function grassYear(B, sp) {
    const s = B.o.season, live = s === 'winter' ? mix(sp.fall || DEAD, DEAD, 0.55) : s === 'autumn' ? (sp.fall || DEAD) : s === 'spring' ? mix(sp.fol, SPRING, 0.30) : sp.fol;
    return { live: B.ramp(folRamp(live)), old: B.ramp(folRamp(s === 'autumn' ? mix(sp.fol, sp.fall || DEAD, 0.45) : mix(sp.fall || DEAD, DEAD, 0.4))), tall: TALL[s], oldP: s === 'autumn' ? 0.30 : s === 'winter' ? 0 : s === 'spring' ? 0.14 : 0.06, flop: s === 'winter' ? 0.40 : s === 'autumn' ? 0.14 : 0 };
  }
  /* blades: in a full tuft. crown: half width of its foot. w: half width of a blade. fan: how far the outside ones lean from
     upright, radians. bend: how far a tip droops. head: its flower. gap: px between tufts in a stand */
  const GRASS = {
    Cordgrass: { blades: 20, crown: 5.5, w: 1.30, fan: 0.44, bend: 0.62, len: [0.58, 0.98], head: 'cord', culms: 3, gap: 9, inStand: 6 },
    BlackRush: { blades: 22, crown: 5.0, w: 0.62, fan: 0.58, bend: 0.12, len: [0.60, 0.98], head: 'rush', culms: 4, gap: 6, inStand: 6 },
    Cattail: { blades: 11, crown: 4.5, w: 1.45, fan: 0.30, bend: 0.34, len: [0.62, 0.98], head: 'cattail', culms: 3, gap: 11, inStand: 5 },
    Threesquare: { blades: 14, crown: 5.0, w: 0.90, fan: 0.30, bend: 0.06, len: [0.62, 0.98], head: 'three', culms: 5, gap: 8, inStand: 5 },
    MarramGrass: { blades: 24, crown: 5.0, w: 0.85, fan: 0.92, bend: 0.85, len: [0.62, 1.02], head: 'marram', culms: 2, gap: 11, inStand: 9 },
  };
  /* one blade: up from its root, leaning `off` from upright toward side sx (-1 west, 1 east), its tip drooping the same way */
  function blade(B, root, sx, off, L, bend, w, rid, tone, o) {
    const m = Math.max(4, Math.round(L / 4)), st = L / m, pts = [root.slice()], dy = o.dy || 0; let p = root.slice();
    for (let i = 1; i <= m; i++) { const s = i / m, a = off + bend * Math.pow(s, 1.8); p = [p[0] + sx * Math.sin(a) * st, p[1] + dy * Math.sin(a) * st, Math.max(0.2, p[2] + Math.cos(a) * st)]; pts.push(p.slice()); }
    B.ribbon(pts, (s) => w * (s < 0.12 ? 0.85 : 1 - 0.6 * Math.pow(s, 1.6)), faceAcross(pts), rid, (s) => s < (o.foot || 0.2) ? tone - 1 : s > 0.7 ? tone + 1 : tone, { part: o.part, edge: 0, lift: o.lift || 0, mat: o.mat });
    return pts;
  }
  function grassTuft(B, sp, at, size, o) {
    const T = GRASS[sp.key], Y = o.year, H = sp.h * 0.965 * size * Y.tall * (o.tall || 1), rc = T.crown * (0.5 + 0.5 * size) * (o.crown || 1), n = o.blades || Math.max(4, Math.round(T.blades * (0.42 + 0.58 * size))), lean = o.lean == null ? 0.10 : o.lean, half = sp.w / 2 * (0.55 + 0.45 * size), part = (k) => o.part == null ? k % 7 : o.part;
    if (!o.inside) B.mass([at[0], at[1] - 1, 0.8], [rc * 0.92, rc * 0.6, 2.2], Y.live, 0, { part: part(0), amp: 1.2 });
    /* the far blades first and darker, the near ones last; the tallest stand in the middle */
    const list = []; for (let k = 0; k < n; k++) { const q = (k + B.r(0.1, 0.9)) / n * 2 - 1, d = B.rnd() * 2 - 1; list.push([q * (k % 2 ? 1 : 0.55), d]); } list.sort((a, b) => a[1] - b[1]);
    list.forEach(([q, d], k) => {
      const root = [at[0] + q * rc * 0.8, at[1] + d * rc * 0.6, 0.3], dir = q + lean, sx = dir >= 0 ? 1 : -1, off = Math.min(1.25, Math.abs(q) * T.fan + Math.abs(lean) * 0.35 + B.r(0, 0.07) + Y.flop * 0.4 * Math.abs(q)), bend = T.bend * B.r(0.5, 1.35) * (0.45 + 0.75 * Math.abs(q)) + Y.flop * B.r(0.2, 1), old = B.rnd() < Y.oldP;
      let L = H * lerp(T.len[1], T.len[0], Math.min(1, Math.abs(q) * 0.7 + B.rnd() * 0.45)); const run = Math.sin(Math.min(1.5, off + bend * 0.4)); if (run * L + rc > half) L = Math.max(H * 0.4, (half - rc) / run);
      blade(B, root, sx, off, L, bend, T.w * (0.72 + 0.28 * size), old ? Y.old : Y.live, (d < -0.35 ? 1 : 2) + (o.lit || 0), { part: part(k), dy: d * 0.5, foot: o.inside ? 0.12 : 0.24, lift: (d + 1) * 0.6 });
    });
    if (B.o.season !== 'spring' && size > 0.6 && T.head) { const c = o.culms == null ? T.culms : o.culms; for (let k = 0; k < c; k++) head(B, sp, T.head, [at[0] + B.r(-0.7, 0.7) * rc, at[1] + B.r(-0.5, 0.5) * rc, 0.3], H, Y, lean, part(k)); }
  }
  function head(B, sp, kind, root, H, Y, lean, part) {
    const s = B.o.season; if (s === 'winter' && B.rnd() < 0.5) return;
    const L = H * (kind === 'cattail' ? B.r(0.80, 0.96) : kind === 'rush' ? B.r(0.8, 0.98) : B.r(0.94, 1.02)), sx = B.rnd() < 0.5 + lean ? 1 : -1, straw = s === 'summer' ? '#8f8a52' : s === 'autumn' ? (sp.fall || DEAD) : DEAD;
    const pts = blade(B, root, sx, B.r(0.02, 0.20), L, 0.12, 0.55, Y.live, 2, { part, mat: M.STEM, lift: 0.8 }), m = pts.length - 1, up = [1, 0, 0], tip = pts[m];
    if (kind === 'cord') B.ribbon([pts[m - 2], pts[m - 1], tip], (q) => 1.3 * (1 - 0.5 * q), up, B.ramp(folRamp(straw)), (q) => q < 0.4 ? 3 : 4, { part, edge: 0, lift: 1.5 });
    else if (kind === 'marram') B.ribbon([pts[m - 2], pts[m - 1], tip], (q) => 1.15 * (1 - 0.35 * q), up, B.ramp(folRamp(mix(sp.fall, '#ffffff', 0.12))), (q) => q < 0.3 ? 3 : 4, { part, edge: 0, lift: 1.5 });
    else if (kind === 'cattail') { const z = tip[2], c = B.ramp(petalRamp(s === 'winter' ? mix(sp.spike, DEAD, 0.35) : sp.spike)); B.ribbon([[tip[0], tip[1], z - 11], [tip[0], tip[1], z - 3]], 1.55, up, c, (q, u) => u > 0.3 ? 4 : u < -0.3 ? 1 : 3, { part, edge: 0, lift: 2.5 }); B.ribbon([[tip[0], tip[1], z - 3], [tip[0], tip[1], z + 1]], 0.5, up, c, () => 4, { part, edge: 0, lift: 2.5 }); }
    else if (kind === 'three') B.stamp([lerp(tip[0], pts[m - 1][0], 0.7) + sx, tip[1], lerp(tip[2], pts[m - 1][2], 0.7)], ['.43', '432', '32.'], B.ramp(folRamp('#7a5230')), { part, lift: 2.5, mat: M.FRUIT });
    else if (kind === 'rush') B.stamp([tip[0], tip[1], tip[2] - 2.5], ['32', '32', '21'], B.ramp(folRamp('#6a4a30')), { part, lift: 2.5, mat: M.FRUIT });
  }

  /* SALTMEADOW HAY.  Fine blades that rise a little and lie over in a swirl: a cowlick. field(x, y): which way they lie there */
  const SHEEN = -2.2;                                         // blades lying toward this heading take the light
  function hayBlade(B, p0, L, zt, field, w, rid, tone, part, lift, up) {
    const m = Math.max(4, Math.round(L / 3)), st = L / m, pts = [p0.slice()], hd = []; let p = p0.slice(), h = field(p[0], p[1]);
    for (let i = 1; i <= m; i++) { const s = i / m; h = turn(h, field(p[0], p[1]), 0.5); hd.push(h); const rise = s < 0.35 ? up : 0.25 * up * (1 - s); p = [p[0] + Math.cos(h) * st * (s < 0.35 ? 1 - up * 0.6 : 1), p[1] + Math.sin(h) * st * (s < 0.35 ? 1 - up * 0.6 : 1), clamp(p[2] + rise * st - (s > 0.6 ? 0.22 * st : 0), 0.3, zt)]; pts.push(p.slice()); }
    hd.push(h);
    B.ribbon(pts, (s) => w * (1 - 0.5 * s), (s, i) => flatAcross(hd[i]), rid, (s) => { const g = hd[Math.min(m, Math.floor(s * m + 0.01))], c = Math.cos(g - SHEEN); return Math.max(B.o.season === 'winter' ? 2 : 1, tone + (c > 0.45 ? 1 : c < -0.55 ? -1 : 0) + (s < 0.18 ? -1 : 0)); }, { part, edge: 0, lift, sky: 0.75 });
  }
  function hayTuft(B, at, size, o) {
    const sp = byKey.SaltmeadowHay, Y = o.year, n = Math.max(10, Math.round(70 * (0.35 + 0.65 * size))), curl = [1.5, -1.6, 1.1, -1.2][o.v & 3], base = [0.5, 2.4, -0.4, 2.9][o.v & 3], half = sp.w / 2 * size, zt = 10 * size * Y.tall + 1, rx = half * 0.46;
    B.mass([at[0], at[1], 0.4], [rx * 0.9, rx * 0.6, 1.6], Y.live, 1, { amp: 1.6, part: 0 });
    for (let k = 0; k < n; k++) {
      const a = B.rnd() * TAU, q = Math.sqrt(B.rnd()), x = Math.cos(a) * q * rx, y = Math.sin(a) * q * rx * 0.8, sp0 = base + (a - Math.PI) * 0.22 + B.r(-0.2, 0.2), L = half * B.r(0.62, 0.92) * Y.tall;
      hayBlade(B, [at[0] + x, at[1] + y, 0.4], L, zt * B.r(0.7, 1), (X, Yy) => sp0 + curl * Math.min(1.2, Math.hypot(X - at[0], Yy - at[1]) / half), 0.72, B.rnd() < Y.oldP * 1.5 ? Y.old : Y.live, k % 3 === 0 ? 2 : 3, k % 7, (y + rx) * 0.12 + k * 0.02, B.o.season === 'spring' ? 0.9 : 0.62 - Y.flop * 0.6);
    }
  }
  function hayStand(B, P, v) {
    const sp = byKey.SaltmeadowHay, R = P.metres * PPU / 2 * 0.92, sd = strH(P.species + P.metres) % 9973 + v * 131, F = patch(sd, v, R), Y = grassYear(B, sp), roots = rootsOver(B, F, R, 5.2), base = [0.5, 2.6, -0.2, 1.6][v];
    /* one or two cowlicks: the hay turns round each, and lies along the base heading away from them */
    const eyes = [[hsh(sd, 1) - 0.5, hsh(sd, 2) - 0.5, v % 2 ? 1 : -1]]; if (P.metres > 2) eyes.push([-eyes[0][0] - 0.1, 0.35 - eyes[0][1], v % 2 ? -1 : 1]);
    const field = (x, y) => { let cx = Math.cos(base) * 0.8, cy = Math.sin(base) * 0.8; for (const e of eyes) { const dx = x - e[0] * R * 1.1, dy = y - e[1] * R * 0.9, d = Math.hypot(dx, dy) || 1, w = 1.9 * Math.exp(-d / (R * 0.42)); cx += -dy / d * e[2] * w + dx / d * w * 0.4; cy += dx / d * e[2] * w + dy / d * w * 0.4; } return Math.atan2(cy, cx) + (noise(x + 500, y + 500, 30, sd) - 0.5) * 0.9; };
    roots.forEach((q, i) => { if (q[2] > 0.45) B.mass([q[0], q[1], 0.2], [4.2, 3.4, 1.2], Y.live, 1, { amp: 1.4, part: i % 11 }); });
    roots.forEach((q, i) => { for (let k = 0; k < 4; k++) hayBlade(B, [q[0] + B.r(-2.8, 2.8), q[1] + B.r(-2.8, 2.8), 0.8], B.r(13, 25) * Y.tall, 2 + 8 * noise(q[0] + 200, q[1] + 200, 22, sd + 4) * Y.tall * q[2] + k, field, 0.72, B.rnd() < Y.oldP * 1.5 ? Y.old : Y.live, k === 3 ? 3 : 2, i % 11, q[1] * 0.10 + k * 0.9, B.o.season === 'spring' ? 0.85 : 0.5 - Y.flop * 0.5); });
  }
  /* GLASSWORT.  Small jointed candlesticks standing close: a carpet. Green, then red in autumn, then grey straw */
  function glassYear(B) { const s = B.o.season, f = byKey.Glasswort; return { a: B.ramp(folRamp(s === 'autumn' ? f.fall : s === 'winter' ? '#ab9768' : s === 'spring' ? mix(f.fol, SPRING, 0.3) : f.fol)), b: B.ramp(folRamp(s === 'autumn' ? mix(f.fall, '#c98a4a', 0.45) : s === 'winter' ? '#a08c62' : mix(f.fol, SPRING, 0.22))), tall: s === 'spring' ? 0.55 : s === 'winter' ? 0.75 : 1 }; }
  function glassStem(B, x, y, H, rid, tone, part) {
    const lean = B.r(-0.18, 0.22), top = [x + Math.sin(lean) * H, y, H]; B.ribbon([[x, y, 0.2], top], (s) => 0.95 * (1 - 0.3 * s), [1, 0, 0], rid, (s) => s < 0.3 ? tone - 1 : s > 0.7 ? tone + 1 : tone, { part, edge: 0, lift: 0.4 });
    const n = H > 9 ? 2 : H > 5 ? 1 : 0; for (let k = 0; k < n; k++) for (const sg of [-1, 1]) { const s = 0.30 + 0.28 * k + B.r(0, 0.08), l = H * (0.46 - 0.12 * k), a = [x + Math.sin(lean) * H * s, y, H * s]; B.ribbon([a, [a[0] + sg * l * 0.42, y, a[2] + l * 0.38], [a[0] + sg * l * 0.52, y, a[2] + l]], 0.72, [1, 0, 0], rid, (q) => tone + (q > 0.5 ? 1 : 0), { part, edge: 0 }); }
  }
  function glasswort(B, at, size, o) {
    const sp = byKey.Glasswort, Y = glassYear(B), rx = sp.w * 0.40 * size, ry = rx * 0.62, n = Math.max(4, Math.round(20 * size * size + 3)), list = [];
    for (let k = 0; k < n * 8 && list.length < n; k++) { const a = B.rnd() * TAU, q = Math.sqrt(B.rnd()), x = Math.cos(a) * q * rx, y = Math.sin(a) * q * ry; if (list.every(p => Math.hypot(p[0] - x, (p[1] - y) * 1.2) > 4.2)) list.push([x, y, q]); }
    list.sort((a, b) => a[1] - b[1]).forEach(([x, y, q], k) => glassStem(B, at[0] + x, at[1] + y, sp.h * 1.0 * size * Y.tall * B.r(0.62, 0.92) * (1 - 0.35 * q * q), k % 4 === 1 ? Y.b : Y.a, k % 3 === 0 ? 1 : 2, k % 7));
  }
  function glassStand(B, P, v) {
    const sp = byKey.Glasswort, R = P.metres * PPU / 2 * 0.95, sd = strH(P.species + P.metres) % 9973 + v * 131, F = patch(sd, v, R), Y = glassYear(B);
    rootsOver(B, F, R, 5.4).forEach((q, i) => { const h = noise(q[0] + 90, q[1] + 90, 20, sd + 2); if (h > 0.25 && q[2] > 0.4) B.mass([q[0], q[1] - 2.5, 0.2], [3.4, 2.2, 0.8], Y.a, 1, { amp: 1.2, part: i % 11 }); glassStem(B, q[0], q[1], sp.h * Y.tall * lerp(0.42, 0.88, clamp(h * 0.7 + q[2] * 0.4, 0, 1)), h > 0.60 ? Y.b : Y.a, h > 0.5 ? 2 : 1, i % 11); });
  }
  /* BEACH PEA.  Runners over the sand with pairs of grey-green leaflets, purple flowers, then pods */
  function peaRunner(B, p0, th, L, Y, part, lift, dens) {
    const g = walk(B, p0, th, th + B.r(-0.6, 0.6), 0.5, L, 0.30, (s) => 1.0 + 2.2 * Math.sin(Math.PI * Math.min(1, s * 1.1)), 3.6), m = g.pts.length - 1, s0 = B.o.season;
    B.ribbon(g.pts, 0.55, (s, i) => flatAcross(g.hd[i]), Y.stem, () => 1, { part, edge: 0, lift, mat: M.STEM });
    for (let i = 1; i <= m; i++) for (const sg of [-1, 1]) {
      if (B.rnd() > dens) continue; const a = g.pts[i], h = g.hd[i] + sg * B.r(0.9, 1.3), l = B.r(4.2, 6.0) * (1 - 0.3 * i / m), e = [a[0] + Math.cos(h) * l, a[1] + Math.sin(h) * l, a[2] + 1.4], up = Math.sin(h) < -0.2 || Math.cos(h) < -0.5;
      B.ribbon([a, [(a[0] + e[0]) / 2, (a[1] + e[1]) / 2, a[2] + 1.8], e], (s) => 1.75 * Math.pow(Math.sin(Math.PI * clamp(0.15 + 0.75 * s, 0, 1)), 0.6), flatAcross(h), B.rnd() < Y.oldP ? Y.old : Y.leaf, () => up ? 3 : i % 3 ? 2 : 1, { part, edge: 0, lift: lift + 0.6 + i * 0.05, sky: 0.3 });
    }
    if ((s0 === 'summer' || s0 === 'spring') && B.rnd() < Y.fl * (s0 === 'summer' ? 0.62 : 0.25)) { const a = g.pts[Math.max(1, Math.round(m * B.r(0.3, 0.8)))]; B.stamp([a[0], a[1], a[2] + 5], ['.44.', '4433', '.32.'], Y.bloom, { part, lift: lift + 4, mat: M.PETAL }); }
    if (s0 === 'autumn' && B.rnd() < 0.7) { const a = g.pts[Math.max(1, Math.round(m * 0.5))]; B.stamp([a[0], a[1], a[2] + 3], ['33..', '.332', '..21'], Y.old, { part, lift: lift + 4, mat: M.FRUIT }); }
  }
  function peaYear(B) { const s = B.o.season, f = byKey.BeachPea, live = s === 'winter' ? mix(DEAD, '#6a6250', 0.3) : s === 'autumn' ? mix(f.fol, f.fall, 0.7) : s === 'spring' ? mix(f.fol, SPRING, 0.25) : f.fol; return { leaf: B.ramp(folRamp(live)), old: B.ramp(folRamp(DEAD)), stem: B.ramp(folRamp(mix(live, DEAD, 0.45))), bloom: B.ramp(petalRamp(f.bloom)), oldP: s === 'autumn' ? 0.35 : 0.04, fl: B.o.bed ? 0.45 : 1, dens: s === 'winter' ? 0.30 : s === 'spring' ? 0.72 : 0.92, len: s === 'spring' ? 0.72 : 1 }; }
  function beachPea(B, at, size, o) {
    const sp = byKey.BeachPea, Y = peaYear(B), n = Math.max(3, Math.round(8 * (0.4 + 0.6 * size))), L0 = (sp.w / 2 - 6) * size * Y.len;
    for (let k = 0; k < n; k++) { const a = (k + B.r(0.2, 0.8)) / n * TAU; peaRunner(B, [at[0] + Math.cos(a) * 2, at[1] + Math.sin(a) * 2, 0.6], a, L0 * lerp(0.62, 1, Math.abs(Math.cos(a))) * B.r(0.8, 1), Y, o.part == null ? k % 7 : o.part, Math.sin(a) * 1.5 + k * 0.05, Y.dens); }
  }
  function peaStand(B, P, v) {
    const R = P.metres * PPU / 2 * 0.86, sd = strH(P.species + P.metres) % 9973 + v * 131, F = patch(sd, v, R), Y = peaYear(B);
    rootsOver(B, F, R, 15).forEach((q, i) => { for (let k = 0; k < 4; k++) { const a = (k + B.r(0.1, 0.9)) / 4 * TAU; peaRunner(B, [q[0], q[1], 0.6], a, B.r(12, 21) * Y.len, Y, i % 11, q[1] * 0.08 + k * 0.1, Y.dens); } });
  }
  /* MARRAM.  Clumps with bare sand between; line: a row of them along the brow of a dune, bent a little, with gaps in it */
  function marramStand(B, P, v) {
    const sp = byKey.MarramGrass, R = P.metres * PPU / 2 * 0.92, sd = strH(P.species + P.kind + P.metres) % 9973 + v * 131, Y = grassYear(B, sp), roots = [];
    if (P.kind === 'line') { const a = [0.10, -0.16, 0.24, -0.30][v], bow = [7, -8, -5, 9][v]; for (let x = -R + 6; x < R - 6;) { const t = x / R; if (hsh(sd, Math.round(x)) > 0.14) roots.push([x, x * Math.tan(a) + bow * (1 - t * t) + B.r(-4, 4), lerp(1, 0.55, Math.abs(t))]); x += B.r(8, 17); } roots.sort((p, q) => p[1] - q[1]); }
    else { const F = patch(sd, v, R); rootsOver(B, F, R, 17).forEach(q => roots.push(q)); }
    roots.forEach((q, i) => grassTuft(B, sp, [q[0], q[1], 0], lerp(0.62, 1.0, q[2]) * B.r(0.86, 1.04), { year: Y, lean: 0.28 + (noise(q[0] + 300, q[1] + 300, 40, sd) - 0.5) * 0.5, part: i % 11, blades: Math.round(lerp(9, 18, q[2])), crown: 0.8, culms: i % 3 === 0 ? 1 : 0 }));
  }

  // ---- what each key draws ------------------------------------------------------------------------------------------------
  /* SEA LAVENDER.  A flat rosette of leaves and, in late summer, wiry sprays that fork and fork again under small pale purple
     flowers: a haze over the marsh. The flowers sit in clusters of three pixels and more, never one by one */
  function lavYear(B) { const s = B.o.season, f = byKey.SeaLavender; return { s, leaf: B.ramp(folRamp(s === 'autumn' ? mix(f.fol, '#a0603c', 0.55) : s === 'winter' ? mix(f.fall, DEAD, 0.6) : s === 'spring' ? mix(f.fol, SPRING, 0.35) : f.fol)), wire: B.ramp(folRamp(s === 'summer' ? '#74885c' : s === 'spring' ? '#7f9a55' : '#a08e68')), fl: s === 'summer' ? B.ramp(petalRamp(f.bloom)) : B.ramp(petalRamp(s === 'autumn' ? '#8f8190' : '#8f8266')), full: s === 'summer' ? 1 : s === 'autumn' ? 0.75 : 0.42 }; }
  function lavender(B, at, size, o) {
    const sp = byKey.SeaLavender, Y = o.year || lavYear(B), leaves = o.leaves == null ? Math.max(4, Math.round(8 * size)) : o.leaves, pt = (k) => o.part == null ? k % 7 : o.part, n = Y.s === 'spring' ? 0 : o.sprays == null ? Math.max(1, Math.round(6 * size * size + 0.4)) : o.sprays;
    const a0 = B.rnd() * TAU;
    for (let k = 0; k < leaves; k++) { const a = a0 + (k + 0.6 * B.rnd()) / leaves * TAU, L = 7.5 * (0.5 + 0.5 * size) * B.r(0.65, 1.15), e = [at[0] + Math.cos(a) * L, at[1] + Math.sin(a) * L, 1.6]; B.ribbon([[at[0], at[1], 0.6], [(at[0] + e[0]) / 2, (at[1] + e[1]) / 2, 2.6], e], (s) => 0.7 + 1.0 * Math.sin(s * 2.7), flatAcross(a), Y.leaf, (s) => (Math.sin(a) < 0 ? 2 : 1) + (s > 0.5 ? 1 : 0), { part: pt(k), edge: 0, lift: Math.sin(a) * 0.5 }); }
    for (let k = 0; k < n; k++) {
      const q = n < 2 ? 0 : k / (n - 1) - 0.5, H = sp.h * 0.94 * size * B.r(0.62, 1) * (o.tall || 1), y = at[1] + B.r(-2, 2.5) * size, foot = [at[0] + q * 3, y, 0.6], fork = [foot[0] + q * 9.5 * size, y, H * 0.44];
      B.ribbon([foot, fork], () => 0.5, [1, 0, 0], Y.wire, () => 2, { part: pt(k), edge: 0, mat: M.STEM, lift: 0.4 });
      for (const [f, l] of [[-1.15, 0.86], [-0.35, 1.0], [0.40, 0.90], [1.2, 0.80]]) {
        if (B.rnd() > 0.55 + 0.45 * Y.full) continue; const a = f + q * 0.9, len = H * 0.50 * l, e = [fork[0] + Math.sin(a) * len * 1.25, y + B.r(-1, 1), Math.min(H, fork[2] + Math.cos(a) * len)];
        B.ribbon([fork, [(fork[0] + e[0]) / 2 + Math.sin(a), y, (fork[2] + e[2]) / 2], e], () => 0.45, [1, 0, 0], Y.wire, () => 3, { part: pt(k), edge: 0, mat: M.STEM, lift: 0.5 });
        if (B.rnd() < Y.full) B.stamp([e[0], e[1], e[2]], B.rnd() < 0.5 ? ['.43', '433', '32.'] : ['44.', '333'], Y.fl, { part: pt(k), lift: 1.2 + B.rnd() * 0.4, mat: M.PETAL });
        if (B.rnd() < Y.full * 0.7) B.stamp([lerp(fork[0], e[0], 0.55) - 1, e[1], lerp(fork[2], e[2], 0.62)], ['33', '32'], Y.fl, { part: pt(k), lift: 0.9, mat: M.PETAL });
      }
    }
  }
  function lavStand(B, P, v) {
    const R = P.metres * PPU / 2 * 0.90, sd = strH(P.species + P.metres) % 9973 + v * 131, F = patch(sd, v, R), Y = lavYear(B); rootsOver(B, F, R, 9.5).forEach((q, i) => lavender(B, [q[0], q[1], 0], lerp(0.72, 1, q[2]), { year: Y, leaves: 5, sprays: Y.s === 'spring' ? 0 : 2 + (q[2] > 0.55 ? 1 : 0), part: i % 11, tall: lerp(0.75, 1, noise(q[0] + 400, q[1] + 400, 24, sd + 2)) }));
  }

  const PLANT = {
    HorsetailKelp: horsetail,
    Dulse: dulse,
    SeaLavender: lavender,
    KnottedWrack: (B, at, size, o) => (o.pose === 'dry' ? wrackDry : wrackWet)(B, 'KnottedWrack', at, size, o),
    Bladderwrack: (B, at, size, o) => (o.pose === 'dry' ? wrackDry : wrackWet)(B, 'Bladderwrack', at, size, o),
    SugarKelp: (B, at, size, o) => (o.pose === 'dry' ? kelpDry : kelpWet)(B, at, size, o),
    Eelgrass: eelgrass,
    IrishMoss: moss,
    SeaLettuce: lettuce,
    SaltmeadowHay: (B, at, size, o) => hayTuft(B, at, size, Object.assign({ year: grassYear(B, byKey.SaltmeadowHay), v: B.o.variant }, o)),
    Glasswort: glasswort,
    BeachPea: beachPea,
      };

  for (const k of Object.keys(GRASS)) PLANT[k] = (B, at, size, o) => grassTuft(B, byKey[k], at, size, Object.assign({ year: grassYear(B, byKey[k]) }, o));

  // ---- pieces: many plants grown together ------------------------------------------------------------------------------------
  /* key -> species, kind, size class in metres. A bed is a ragged patch with thin places and holes */
  const PIECES = {};
  const bed = (key, list) => list.forEach(m => { PIECES[key + '.bed' + Math.round(m)] = { species: key, kind: 'bed', metres: m, looks: ['fresh', 'worn'] }; });
  bed('KnottedWrack', [1.5, 3, 5]); bed('Bladderwrack', [1.5, 3, 5]); bed('SugarKelp', [1.5, 3, 5]); bed('Eelgrass', [1.5, 3, 5]); bed('IrishMoss', [1.5, 3, 5]);
  bed('HorsetailKelp', [1.5, 3]);
  /* raked: `cut3` is bed3 just after the rake, `half3` the same bed half grown back. The same variant has the same patch, so
     one can take the other's place. The stubs stand the same wet or dry; the half-grown weed is short, so it is bared or covered */
  for (const k of ['KnottedWrack', 'Bladderwrack', 'IrishMoss']) for (const m of [1.5, 3, 5]) { PIECES[k + '.cut' + Math.round(m)] = { species: k, kind: 'bed', metres: m, looks: ['fresh'], rake: 'cut', ladder: 'land' }; PIECES[k + '.half' + Math.round(m)] = { species: k, kind: 'bed', metres: m, looks: ['fresh'], rake: 'half', ladder: 'low' }; }
  /* a drape: rooted along the lip of a rock or ledge, 1.5 and 3 m wide. Dry it hangs down the face below the pivot */
  for (const m of [1.5, 3]) PIECES['KnottedWrack.drape' + Math.round(m)] = { species: 'KnottedWrack', kind: 'drape', metres: m, looks: ['fresh', 'worn'] };
  /* a stand: 1.5 and 3 m of marsh, four seasons */
  const stand = (key, list) => list.forEach(m => { PIECES[key + '.stand' + Math.round(m)] = { species: key, kind: 'stand', metres: m }; });
  for (const k of ['Cordgrass', 'SaltmeadowHay', 'BlackRush', 'Threesquare', 'Cattail', 'Glasswort', 'MarramGrass', 'SeaLavender']) stand(k, [1.5, 3]);
  stand('BeachPea', [3]); PIECES['MarramGrass.line3'] = { species: 'MarramGrass', kind: 'line', metres: 3 };
  const LOOK_OF = { spring: 'fresh', summer: 'fresh', autumn: 'worn', winter: 'worn' };
  /* how full a patch is at (x, y), 0..1: a bent, stretched blob, eaten at the rim and holed. Four outlines a size */
  function patch(sd, v, R) {
    const st = [[1.0, 0.56], [0.66, 0.96], [1.0, 0.46], [0.90, 0.60]][v & 3], rot = [0.10, 0.46, -0.30, 0.74][v & 3], bow = [0.10, 0.0, 0.40, -0.30][v & 3], c = Math.cos(rot), s = Math.sin(rot), g = Math.max(9, R * 0.42);
    /* one or two bare holes in the bigger ones, off the middle */
    const holes = []; if (R > 34) for (let k = 0; k < (R > 60 ? 2 : 1); k++) { const a = hsh(sd, 31 + k) * 2.2 + k * 3.1, d = R * (0.30 + 0.16 * hsh(sd, 41 + k)); holes.push([Math.cos(a) * d, Math.sin(a) * d * 0.7, R * 0.20]); }
    return (x, y) => {
      let a = (x * c + y * s) / (R * st[0]), b = (-x * s + y * c) / (R * st[1]); b -= bow * (a * a - 0.4) * 2;
      const d = Math.hypot(a, b), rim = 1 - d * d, n = noise(x + 500, y + 500, g, sd) * 0.65 + noise(x + 500, y + 500, g * 0.45, sd + 9) * 0.35;
      let f = clamp(rim * 1.25 + (n - 0.52) * 1.9, 0, 1) * (d < 1.12 ? 1 : 0); for (const q of holes) f *= clamp((Math.hypot(x - q[0], y - q[1]) / q[2] - 0.8) * 2, 0, 1); return f;
    };
  }
  /* roots over a patch: evenly spread, thinner where the patch is thin. Far rows first */
  function rootsOver(B, F, R, gap) {
    const out = [], tries = Math.round(R * R * 4 / (gap * gap) * 7);
    for (let i = 0; i < tries; i++) {
      const x = B.r(-R, R), y = B.r(-R, R), f = F(x, y); if (f < 0.16) continue; const g = gap * lerp(1.55, 0.92, f); let ok = true;
      for (const q of out) { const dx = q[0] - x, dy = q[1] - y; if (dx * dx + dy * dy < g * g) { ok = false; break; } }
      if (ok) out.push([x, y, f]);
    }
    return out.sort((a, b) => a[1] - b[1]);
  }
  /* gap: px between roots where the bed is thick (dry, up). back: how far up the ebb a dry plant starts, so it lies on its
     patch. swirl: how much the comb of the whole bed wanders */
  const BED = {
    KnottedWrack: { gap: [13, 13], size: [0.62, 0.92], back: 14, swirl: 1.3, dry: { dens: 0.66, fan: 0.55, len: 1.25 }, up: { dens: 0.55 } },
    Bladderwrack: { gap: [10, 12], size: [0.68, 1.0], back: 10, swirl: 1.2, dry: { dens: 0.62, fan: 0.66 }, up: { dens: 0.55 } },
    SugarKelp: { gap: [15, 19], size: [0.78, 1.0], back: 22, swirl: 1.7, dry: { blades: 3, fan: 0.70, folds: 0.25, wave: 0.42, len: 0.86 }, up: { blades: 3 } },
    Eelgrass: { gap: [10, 10], size: [0.6, 1.0], back: 10, swirl: 0.8, dry: { blades: 8, rx: 7 }, up: { blades: 8, rx: 7 } },
    HorsetailKelp: { gap: [16, 18], size: [0.72, 1.0], back: 24, swirl: 1.4, dry: { blades: 5 }, up: { blades: 5 } },
    IrishMoss: { gap: [9, 11], size: [0.60, 1.0], back: 3, swirl: 1.2, dry: { rx: 9.5, n: 15, inside: true }, up: { rx: 9, n: 8 } },
  };
  /* what a rake leaves: short stiff stumps with a pale cut end, and the bare rock between them */
  function stubs(B, key, q, rid, part) {
    const moss = key === 'IrishMoss', n = moss ? 6 : 6, H = moss ? 3.0 : 4.6; if (q[2] < 0.20) return;
    B.mass([q[0], q[1], 0.2], moss ? [6.0, 3.4, 0.8] : [6.6, 3.8, 0.9], rid, 1, { amp: 2.6, part });
    for (let k = 0; k < n; k++) { const f = n < 2 ? 0 : k / (n - 1) - 0.5, x = q[0] + f * (moss ? 10 : 11) + B.r(-0.8, 0.8), y = q[1] + B.r(-2.6, 2.6), a = f * 1.3 + B.r(-0.25, 0.25), h = H * B.r(0.65, 1.1); B.ribbon([[x, y, 0.3], [x + Math.sin(a) * h * 0.5, y, 0.3 + Math.cos(a) * h * 0.5], [x + Math.sin(a) * h, y, 0.3 + Math.cos(a) * h]], () => moss ? 1.0 : 1.15, [1, 0, 0], rid, (s) => s > 0.6 ? (k % 3 ? 4 : 5) : y > q[1] ? 3 : 2, { part, edge: 0, lift: y - q[1], sky: 0.8 }); }
  }
  function drawBed(B, P, v, pose) {
    const T = BED[P.species], dry = pose === 'dry', R = P.metres * PPU / 2 * 0.94, sd = strH(P.species + P.metres) % 9973 + v * 137, F = patch(sd, v, R), rid = B.weed(P.species), roots = rootsOver(B, F, R, T.gap[dry ? 0 : 1]);
    /* a big bed of wrack lying dry has two or three darker, stiller places in it, where the eye can rest */
    const calm = []; if (dry && P.metres >= 5 && WRACK[P.species]) { const n = 2 + (hsh(sd, 71) < 0.5 ? 1 : 0), ok = roots.filter(q => q[2] > 0.35); for (let k = 0; k < 12 && calm.length < n && ok.length; k++) { const c = ok[Math.floor(hsh(sd, 72 + k) * ok.length)]; if (calm.every(d => Math.hypot(d[0] - c[0], d[1] - c[1]) > 46)) calm.push([c[0], c[1], 17 + 7 * hsh(sd, 90 + k)]); } }
    if (P.rake === 'cut') { roots.forEach((q, i) => stubs(B, P.species, q, rid, i % 11)); return; }
    roots.forEach((q, i) => {
      const slope = F(q[0] + 7, q[1] + 5) - F(q[0] - 7, q[1] - 5), mound = slope > 0.28 ? 1 : slope < -0.28 ? -0.4 : 0.01;
      const size = lerp(T.size[0], T.size[1], q[2]) * B.r(0.88, 1.08) * (P.rake === 'half' ? 0.56 : 1), to = EBB + (noise(q[0] + 900, q[1] + 900, 34, sd + 5) - 0.5) * T.swirl, bk = dry ? T.back * size : 0;
      /* a strap that would lie out over bare ground is cut short by it: the rim and the holes stay ragged */
      const over = dry ? F(q[0] + Math.cos(to) * 16, q[1] + Math.sin(to) * 16) : 1, O = Object.assign({}, dry ? T.dry : T.up); if (over < 0.12) O.len = (O.len || 1) * 0.68;
      if (calm.some(c => Math.hypot(q[0] - c[0], (q[1] - c[1]) * 1.2) < c[2])) O.calm = 1;
      /* dry, the row up the ebb lies over the one below it, like thatch; standing, the near row is in front */
      PLANT[P.species](B, [q[0] - Math.cos(to) * bk, q[1] - Math.sin(to) * bk, 0], size, Object.assign(O, { pose, rid, to, mound, part: i % 11, lvl: dry ? -q[1] * CE - q[1] * 0.25 : 0 }));
    });
  }

  function drawDrape(B, P, v, pose) {
    const R = P.metres * PPU / 2 * 0.94, sd = strH(P.species + 'drape' + P.metres) % 9973 + v * 131, rid = B.weed(P.species), T = WRACK[P.species], n = Math.round(R * 2 / 5.5);
    if (pose !== 'dry') { const m = Math.round(R * 2 / 12); for (let k = 0; k < m; k++) { const x = -R + (k + B.r(0.2, 0.8)) / m * R * 2; if (hsh(sd, k + 60) < 0.12) continue; wrackWet(B, P.species, [x, B.r(-3, 2), 0], B.r(0.7, 0.95), { pose, rid, part: k % 11, dens: 0.55 }); } return; }
    /* over the lip and down: bunches that hang to different depths, with a gap or two */
    const sh = (t) => [0.50 + 0.65 * (1 - t), 0.52 + 0.62 * Math.abs(Math.cos(t * 3.1)), 0.45 + 0.75 * Math.pow(Math.sin(t * Math.PI), 2), 0.45 + 0.72 * t][v]; // where the long ones hang
    const drop = (x) => (12 + 22 * noise(x + 500, 7, 15, sd)) * sh((x / R + 1) / 2) * (hsh(sd, 60 + Math.floor((x + R) / 13)) < 0.12 ? 0.35 : 1) * Math.pow(Math.max(0.08, 1 - Math.pow(Math.abs(x) / R, 3.5)), 0.7);
    const strap = (x, L, w, tone, under, lift, part) => {
      const y0 = -1 - 11 * noise(x + 900, 40, 13, sd + 2) * (0.45 + 0.55 * B.rnd()), m = Math.max(4, Math.round(L / 2.6)), st = L / m, ph = B.rnd() * TAU, bd = under ? () => 0 : beads(B, T, L), sway = B.r(-0.25, 0.3), pts = [[x, y0, 1.2]]; let p = pts[0];
      for (let i = 1; i <= m; i++) { const s = i / m, over = p[1] < 2.5; p = over ? [p[0] + sway * 0.4 * st, p[1] + st * 0.9, p[2] + (p[1] < -3 ? 0.45 : -0.5)] : [p[0] + (sway * 0.5 + Math.sin(ph + s * 6) * 0.22) * st, p[1] + 0.06 * st, p[2] - st]; pts.push(p); }
      B.ribbon(pts, (s) => w * (1 - 0.25 * s) * (s > 0.8 ? 1.1 : 1) + bd(s) * 0.7, [1, 0, 0], rid, (s) => tone + (bd(s) ? 1 : 0) + (!under && s > 0.68 ? 1 : 0), { part, lift, sky: 0.62 });
      if (!under) { const e = pts[m - 1]; for (const sg of [-1, 1]) B.ribbon([e, [e[0] + sg * 1.6, e[1], e[2] - 2.6], [e[0] + sg * 2.1, e[1], e[2] - B.r(4, 6.5)]], w * 0.8, [1, 0, 0], rid, () => tone + 1 + (sg < 0 ? 1 : 0), { part, lift: lift + 0.1, sky: 0.62 }); }
    };
    for (let k = 0; k < n; k++) { const x = -R + (k + B.r(0.1, 0.9)) / n * R * 2; strap(x, drop(x) + 5, T.w * 1.8, k % 2, true, 0, k % 11); }
    for (let k = 0; k < n * 1.5; k++) { const x = -R + (k * 0.618034 % 1) * R * 2, d = drop(x); strap(x, d * B.r(0.5, 1.0) + 6, T.w, noise(x + 200, 3, 11, sd) > 0.5 ? 2 : 1, false, 1 + k * 0.05, k % 11); }
  }
  /* a stand of a tall grass: rows of tufts, all leaning one way, its top rising and falling, dark and close at the foot */
  function drawStand(B, P, v) {
    const T = GRASS[P.species], sp = byKey[P.species], R = P.metres * PPU / 2 * 0.90, sd = strH(P.species + P.metres) % 9973 + v * 131, F0 = patch(sd, v, R), F = (x, y) => F0(x, y * 1.25), roots = rootsOver(B, F, R, T.gap), Y = grassYear(B, sp), ln = [0.16, -0.12, 0.10, -0.18][v];
    /* the foot: one dark ragged mat under the whole of it */
    roots.forEach((q, i) => B.mass([q[0], q[1] - 2.5, 0.3], [T.gap * 0.52, T.gap * 0.34, 1.4], Y.live, 0, { part: i % 11, amp: 1.5 }));
    roots.forEach((q, i) => {
      const hill = noise(q[0] + 700, q[1] + 700, 26, sd + 3), lit = hill > 0.62 ? 1 : 0, front = F(q[0], q[1] + T.gap * 1.6) < 0.10, low = front && hsh(sd, i + 400) < 0.72;
      /* the near rim is low and broken, or the marsh starts as a wall */
      const tall = lerp(0.70, 1.02, clamp(hill * 0.75 + q[2] * 0.35, 0, 1)) * (low ? lerp(0.38, 0.70, hsh(sd, i + 500)) : 1), bent = low ? (hsh(sd, i + 600) - 0.5) * 1.3 : 0;
      PLANT[P.species](B, [q[0], q[1], 0], 1, { inside: true, blades: Math.max(3, Math.round(T.inStand * lerp(0.7, 1.1, q[2]))), crown: 0.9, tall, lit, lean: ln + bent + (noise(q[0] + 300, q[1] + 300, 40, sd + 8) - 0.5) * 0.5, year: Y, part: i % 11, culms: !low && (i * 7 + v) % 5 < T.culms - 1 ? 1 : 0 });
    });
  }

  // ---- loose weed: the same straps, torn off ------------------------------------------------------------------------------------
  /* The floating set keeps the old kit's four kinds, fourteen drawings and cell sizes. The washed-up set keeps its three tiers
     and cells. Everything lies flat: on the water (float) or on the sand (washed, line, scrap). */
  const LOOSE = {
    float: {
      Bladderwrack: { cell: [48, 36], ramp: 'Bladderwrack', size: [0.90, 1.25, 0.62, 1.05], told: [0.9, 1.25, 0.6, 1.05] },   // told: the size the game is told, the old kit's own numbers
      SugarKelp: { cell: [64, 36], ramp: 'SugarKelp', size: [1.6, 1.95, 1.1], told: [1.6, 2, 1.1] },
      Eelgrass: { cell: [32, 24], ramp: 'Eelgrass', size: [0.70, 0.82, 0.48, 0.78], told: [0.7, 0.9, 0.45, 0.8] },
      TornMat: { cell: [64, 48], ramp: 'KnottedWrack', size: [1.4, 1.95, 1.15], told: [1.4, 2, 1.15] },
    },
    washed: { wisp: { cell: [12, 8], n: 4 }, clump: { cell: [20, 14], n: 4 }, mat: { cell: [32, 24], n: 4 } },
    /* the wrack line: len and thick in metres; a, b: the way it heads at its start and end, ground degrees (0 east, 90 south).
       from and to are where the next piece joins on */
    line: [
      { len: 3.0, thick: 0.42, a: 0, b: 4 }, { len: 1.6, thick: 0.26, a: -6, b: -16 }, { len: 3.8, thick: 0.55, a: 10, b: -8 }, { len: 2.2, thick: 0.34, a: 18, b: 34 },
      { len: 2.6, thick: 0.48, a: -22, b: -38 }, { len: 1.8, thick: 0.20, a: 6, b: 20 }, { len: 2.4, thick: 0.38, a: 46, b: 62 }, { len: 3.2, thick: 0.30, a: -14, b: 12 },
    ],
    scrap: 6,
  };
  const FLOAT_ROWS = ['living', 'golden', 'bleached'];
  /* a wrack clump torn loose: straps thrown out all round a knot, the longer ones trailing toward `drag` */
  function raftWrack(B, key, at, R, n, drag, rid, o) {
    const T = WRACK[key], fl = o.z == null ? 0.6 : o.z;
    for (let k = 0; k < n; k++) {
      const under = k < n * 0.4, th = (k * 0.618 + B.r(-0.04, 0.04)) % 1 * TAU, toward = 0.5 + 0.5 * Math.cos(th - drag), L = R * lerp(0.62, 1.0, toward) * B.r(0.8, 1.05);
      strapDry(B, T, [at[0] + Math.cos(th) * 1.6, at[1] + Math.sin(th) * 1.6, 0.6], th, turn(th, drag, 0.35 + 0.25 * B.rnd()), L * (under ? 0.92 : 0.60), T.w * (under ? 1.35 : 1.0) * (o.w || 1), rid, { under: under ? 1 : 0, fork: under ? 0 : 1, tone: under ? (k % 2) : 1 + (k % 2) + (o.lit || 0), lift: (o.lift || 0) + (under ? 0 : 1) + k * 0.12, part: k % 6, hump: fl, wig: 0.30 });
    }
  }
  /* one kelp blade lying loose: stalk first, folded or waving */
  function raftKelp(B, at, L, th, hw, rid, o) {
    const m = Math.max(5, Math.round(L / 2.6)), st = L / m, ph = B.rnd() * TAU, pts = [[at[0], at[1], 0.6]], hd = [th]; let p = pts[0], h = th;
    for (let i = 1; i <= m; i++) { const s = i / m; h = th + Math.sin(ph + s * TAU * (o.wave || 1.1)) * (o.amp == null ? 0.7 : o.amp) + (o.fold && s > o.fold ? 2.3 * Math.min(1, (s - o.fold) * 7) : 0); p = [p[0] + Math.cos(h) * st, p[1] + Math.sin(h) * st, 0.6 + (o.fold && s > o.fold ? 1.2 : 0)]; pts.push(p); hd.push(h); }
    kelpBlade(B, { pts, hd }, (s, i) => flatAcross(hd[i]), hw, rid, { L, tone: o.tone == null ? 1 : o.tone, lift: o.lift || 0, part: o.part || 0, stalk: o.stalk });
    return pts;
  }
  function raftGrass(B, at, R, n, th, rid, o) {
    for (let k = 0; k < n; k++) {
      const h = th + (B.rnd() - 0.5) * (o.mess == null ? 0.9 : o.mess) + (B.rnd() < 0.5 ? Math.PI : 0), L = R * B.r(0.75, 1.25), q = o.wide ? 0.42 : 0.22, g = walk(B, [at[0] + B.r(-0.2, 0.2) * R, at[1] + B.r(-q, q) * R, 0.5], h, h + B.r(-0.6, 0.6), 0.8, L, 0.16, () => 0.5, 3), tone = k % 3 === 0 ? 1 : 2;
      B.ribbon(g.pts, (s) => 0.95 * (1 - 0.35 * s), (s, i) => flatAcross(g.hd[i]), rid, (s) => s > 0.65 ? tone + 1 : tone, { part: k % 6, edge: 0, lift: (o.lift || 0) + k * 0.1 });
    }
  }
  const DRAGS = [2.75, 0.25, 2.2, -0.35];
  function drawFloat(B, kind, v, row) {
    const K = LOOSE.float[kind], R = K.size[v] * PPU / 2, drag = DRAGS[v], tones = (key) => B.ramp(row === 'golden' ? GOLDEN : row === 'bleached' ? BLEACHED : WEED[key]);
    B.mass([0, 0, 0], [Math.min(5, R * 0.34), Math.min(4.4, R * 0.30), 0.8], tones(K.ramp), 0, { amp: 2, part: 0 });
    if (kind === 'Bladderwrack') raftWrack(B, kind, [0, 0], R * 1.16, Math.round(9 + R * 0.28), drag, tones(kind), { w: 0.82, lit: 1 });
    else if (kind === 'SugarKelp') {
      const L = R * 2 * 0.98, th = [0.10, -0.12, 0.2][v], x0 = -R * 0.86; B.prims.length = 0;
      raftKelp(B, [x0, 2.5], L, th, 3.7, tones(kind), { tone: 1, wave: [0.9, 1.25, 1.0][v], amp: 0.62, lift: 0, stalk: 0.10 });
      if (v < 2) raftKelp(B, [x0 + 1, -1], L * 0.56, th - 0.5, 3.0, tones(kind), { tone: 0, wave: 0.9, amp: 0.8, lift: 2, stalk: 0.12, part: 1 });
      for (let k = 0; k < 5; k++) B.ribbon([[x0 + 1, 1, 0.5], [x0 - B.r(1, 3), 1 + B.r(-4, 4), 0.5]], 0.6, [0, 1, 0], tones(kind), () => 0, { part: 2, edge: 0 });
    } else if (kind === 'Eelgrass') { B.prims.length = 0; raftGrass(B, [0, 0], R * 0.88, [17, 22, 11, 20][v], drag, tones(kind), { mess: 1.3, wide: 1 }); }
    else {
      /* a torn mat: two or three wracks, a kelp scrap and strands of eelgrass caught across them */
      const spots = [[[-0.42, -0.10], [0.30, 0.16], [0.02, -0.34]], [[-0.50, 0.08], [0.10, -0.26], [0.44, 0.20]], [[-0.36, 0.22], [0.28, -0.18], [-0.02, 0.10]]][v]; B.prims.length = 0;
      spots.forEach(([x, y], i) => { const rr = R * [0.62, 0.56, 0.48][i], key = i === 1 ? 'Bladderwrack' : 'KnottedWrack'; B.mass([x * R, y * R, 0], [rr * 0.45, rr * 0.40, 0.8], tones(key), 0, { amp: 2.4, part: i }); raftWrack(B, key, [x * R, y * R], rr * 1.15, 11, drag + i, tones(key), { lift: i * 2, w: 0.88, lit: i ? 1 : 0 }); });
      raftKelp(B, [-R * 0.30, R * 0.02], R * 0.95, [0.35, -0.3, 0.1][v], 2.8, tones('SugarKelp'), { tone: 1, lift: 7, amp: 0.6, part: 4 });
      raftGrass(B, [R * 0.05, R * 0.06], R * 0.62, 5, 0.3 - v * 0.35, tones('Eelgrass'), { lift: 8, mess: 0.7 });
    }
  }
  /* washed up: a heap of drained wrack with a little of everything in it, combed by the last wave */
  function drawWashed(B, tier, v) {
    const [w, h] = LOOSE.washed[tier].cell, R = w / 2 - 1, W = B.weed('KnottedWrack'), to = [0.5, 2.5, 1.2, -0.3][v];
    if (tier === 'wisp') { raftWrack(B, v % 2 ? 'Bladderwrack' : 'KnottedWrack', [-1, 0], R * 0.9, 5, to, v % 2 ? B.weed('Bladderwrack') : W, { w: 0.85 }); return; }
    B.mass([0, 0, 0], [R * 0.5, R * 0.5, 1.2], W, 0, { amp: 2 });
    raftWrack(B, 'KnottedWrack', [-R * 0.22, -R * 0.12], R * 0.70, tier === 'mat' ? 15 : 10, to, W, {});
    raftWrack(B, 'Bladderwrack', [R * 0.30, R * 0.14], R * 0.62, tier === 'mat' ? 12 : 7, to + 0.6, B.weed('Bladderwrack'), { lift: 2 });
    if (tier === 'mat' && v < 3) raftKelp(B, [-R * 0.6, R * 0.1], R * 1.3, [0.2, -0.3, 0.5][v], 2.5, B.weed('SugarKelp'), { tone: 1, lift: 7, amp: 0.7, part: 4 });
    if (v !== 1) raftGrass(B, [0, 0], R * 0.6, tier === 'mat' ? 5 : 3, to + 0.9, B.weed('Eelgrass'), { lift: 8, mess: 0.8 });
  }
  /* one length of the wrack line: weed heaped along a path that bends from heading a to heading b, thick and thin, its ends
     run out to nothing so any piece can follow any other */
  function drawLine(B, i) {
    const K = LOOSE.line[i], L = K.len * PPU, T = K.thick * PPU, n = Math.round(L / 2), P = [], a = K.a * D2R, b = K.b * D2R, sd = 3300 + i * 17; let x = 0, y = 0;
    for (let k = 0; k <= n; k++) { const s = k / n, h = lerp(a, b, s) + Math.sin(s * TAU * 1.3 + i) * 0.16; P.push([x, y, h]); x += Math.cos(h) * L / n; y += Math.sin(h) * L / n; }
    const ox = x / 2, oy = y / 2; P.forEach(q => { q[0] -= ox; q[1] -= oy; });
    const at = (s) => P[clamp(Math.round(s * n), 0, n)], fat = (s) => Math.pow(Math.sin(Math.PI * clamp(s, 0.03, 0.97)), 0.6) * lerp(0.45, 1.15, noise(s * L + 400, 40, 17, sd)), m = Math.round(L / 3.1);
    const W = B.weed('KnottedWrack'), BW = B.weed('Bladderwrack'), KE = B.weed('SugarKelp'), EG = B.ramp(WEED.Eelgrass.map((c, q) => mix(c, GOLDEN[q], 0.55))), DRY = B.ramp(BLEACHED.map((c, q) => mix(c, WEED.KnottedWrack[q], 0.45)));
    for (let k = 0; k < m; k++) { const s = (k + 0.5) / m, p = at(s), f = fat(s); if (f < 0.34) continue; B.mass([p[0], p[1], 0], [4.2, T * 0.34 * f + 0.8, 1.4 + f], W, 0, { amp: 2, part: k % 9 }); }
    for (let k = 0; k < m * 2; k++) {
      const s = (k * 0.618034 + B.r(0, 0.03)) % 1, p = at(s), f = fat(s), off = B.r(-0.42, 0.42) * T * f, bl = k % 3 === 0, th = p[2] + (B.rnd() < 0.72 ? 0 : Math.PI) + B.r(-0.8, 0.8);
      strapDry(B, WRACK[bl ? 'Bladderwrack' : 'KnottedWrack'], [p[0] - Math.sin(p[2]) * off, p[1] + Math.cos(p[2]) * off, 1.2], th, p[2] + 0.5, lerp(6, 15, f) * B.r(0.7, 1.2), 1.35, k % 11 === 5 ? DRY : bl ? BW : W, { fork: k % 2, tone: k % 3 ? 1 : 2, under: k % 5 === 0 ? 1 : 0, mute: k % 2 === 0, lift: 0.5 + off * 0.25 + B.r(0, 1.2), part: k % 9, hump: 1.6 });
    }
    const nk = Math.round(K.len * 0.9); for (let k = 0; k < nk; k++) { const s = (k + B.r(0.2, 0.7)) / nk, p = at(s); if (fat(s) > 0.5) raftKelp(B, [p[0] - 6, p[1] - 1], B.r(20, 34), p[2] + B.r(-0.4, 0.4), 2.9, KE, { tone: 1, amp: 0.7, lift: 4 + k * 0.4, part: k % 9, fold: k % 2 ? 0.66 : 0 }); }
    for (let k = 0; k < K.len * 1.3; k++) { const p = at(B.r(0.06, 0.94)); raftGrass(B, [p[0], p[1] + B.r(-0.3, 0.3) * T], 9, 3, p[2] + 0.2, EG, { lift: 6, mess: 0.8 }); }
    return { from: P[0], to: P[n] };
  }
  /* scraps that break the line up: a torn strap or two, a kelp end, a few strands */
  function drawScrap(B, v) {
    const th = [0.2, 1.1, -0.4, 0.7, 2.6, -0.9][v];
    if (v % 3 === 0) raftWrack(B, 'KnottedWrack', [0, 0], 8.5, 5, th, B.weed('KnottedWrack'), {}); else if (v % 3 === 1) raftKelp(B, [-7, 0], 17, th * 0.4, 2.6, B.weed('SugarKelp'), { amp: 0.8, stalk: 0.02 }); else raftGrass(B, [0, 0], 8, 5, th, B.weed('Eelgrass'), { mess: 1.1 });
  }
  /* A loose piece as a frame, so relight() and view() work on it. set: float | washed | line | scrap. name: the kind, tier or
     number. o: variant, row (float), season. The fixed cells are kept; a line and a scrap are cut to their ink */
  function loose(set, name, o) {
    o = o || {}; const v = o.variant | 0, row = o.row || 'living', season = SEASONS.includes(o.season) ? o.season : 'summer', fk = ['loose', set, name, v, set === 'float' ? row : season].join('|'); if (FRAMES.has(fk)) return FRAMES.get(fk);
    const K = LOOSE[set], sp = set === 'float' ? (byKey[K[name] ? K[name].ramp : ''] || null) : byKey.KnottedWrack; if (!K || !sp || (set === 'washed' && !K[name]) || (set === 'line' && !K[name | 0])) throw unknown(set + '.' + name);
    const B = new Builder(sp, { season, seed: strH(set + name) + v * 7919 | 0, look: LOOK_OF[season] }); let ends = null;
    if (set === 'float') drawFloat(B, name, v, row); else if (set === 'washed') drawWashed(B, name, v); else if (set === 'line') ends = drawLine(B, name | 0); else drawScrap(B, name | 0);
    const mdl = finish(B, { key: fk, sp, variant: v, season, stage: 'mature', size: 1, pose: 'dry', look: null, water: null, loose: set });
    if (K[name] && K[name].cell) {                         // set the ink in the middle of the fixed cell
      const [w, h] = K[name].cell; if (mdl.cell.w - 2 > w || mdl.cell.h - 2 > h) mdl.over = [mdl.cell.w - 2, mdl.cell.h - 2];
      const dx = Math.floor((w - mdl.cell.w) / 2), dy = Math.floor((h - mdl.cell.h) / 2); mdl.pivot = { x: mdl.pivot.x + dx, y: mdl.pivot.y + dy }; mdl.cell = { w, h }; for (let i = 0; i < mdl.cen.length; i += 3) { mdl.cen[i] += dx; mdl.cen[i + 1] += dy; } mdl.gridOff = [mdl.gridOff[0] - dx, mdl.gridOff[1] - dy];
    }
    mdl.rest = null; const fr = { mdl, v: raster(mdl, { w: 0 }, 0), frame: 0, wind: { w: 0 } };
    if (ends) { const e = (p) => { const q = toView([p[0], p[1], 0]); return [Math.round(mdl.pivot.x + q[0]), Math.round(mdl.pivot.y + q[1])]; }; fr.from = e(ends.from); fr.to = e(ends.to); }
    if (set === 'float') fr.anchors = anchorsOf(fr, name); FRAMES.set(fk, fr); return fr;
  }
  /* the float point (the middle of the ink, on the ink), two or three snag tips at least 60 degrees apart, and the trailing tip.
     Pixels, and metres on the water from the float point, as DriftWeed.json has them */
  function anchorsOf(fr, kind) {
    const { w, h, a } = fr.v; let sx = 0, sy = 0, n = 0; const ink = []; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (a[y * w + x]) { sx += x; sy += y; n++; ink.push([x, y]); }
    sx /= n; sy /= n; let b = ink[0], bd = 1e9; for (const p of ink) { const d = Math.hypot(p[0] - sx, p[1] - sy); if (d < bd) { bd = d; b = p; } }
    const m = (p) => [Math.round((p[0] - b[0]) / PPU * 1000) / 1000, Math.round((p[1] - b[1]) / (PPU * SE) * 1000) / 1000], far = (p) => { const q = m(p); return Math.hypot(q[0], q[1]); }, ang = (p) => { const q = m(p); return Math.atan2(q[1], q[0]); };
    const tips = ink.slice().sort((p, q) => far(q) - far(p) || p[1] - q[1] || p[0] - q[0]), apart = (p, q) => { let d = Math.abs(ang(p) - ang(q)) % TAU; return d > Math.PI ? TAU - d : d; };
    const tail = kind === 'SugarKelp' ? ink.reduce((t, p) => p[0] > t[0] ? p : t) : tips[0], snags = []; for (const t of tips) { if (snags.length === 3) break; if (far(t) > 0.12 && apart(t, tail) > 0.5 && snags.every(q => apart(t, q) > Math.PI / 3 + 0.03)) snags.push(t); }
    return { buoy: { px: b }, snags: snags.map(p => ({ px: p, m: m(p) })), dragTail: { px: tail, m: m(tail) } };
  }

  // ---- the model: build, bound, pivot, opacity grid, sky visibility ----------------------------------------------------------
  const MODELS = new Map();
  function resolve(key, o) {
    const P = PIECES[key], sp = byKey[baseKey(key)]; if (!sp || (String(key).includes('.') && !P)) throw unknown(key);
    const variant = (((o.variant | 0) % VARIANTS) + VARIANTS) % VARIANTS, season = SEASONS.includes(o.season) ? o.season : 'summer', stage = P ? 'mature' : STAGES[o.stage] ? o.stage : 'mature';
    const pose = o.pose || poseOf(key, o.water == null ? null : o.water, stage, season), look = P && P.looks ? (P.looks.length > 1 ? LOOK_OF[season] : P.looks[0]) : null;
    return { P, sp, variant, season, stage, pose, look };
  }
  /* the one name of a picture: states that give the same name are the same picture */
  function pictureOf(key, o) { const r = resolve(key, o || {}); return [key, r.variant, r.look || r.season, r.stage, r.pose].join('|'); }
  function model(key, o) {
    o = o || {}; const r = resolve(key, o), mk = pictureOf(key, o);
    if (MODELS.has(mk)) return MODELS.get(mk);
    const { P, sp, variant, season, stage, pose, look } = r, size = STAGES[stage], seed = (strH(key) + variant * 7919) | 0;
    const B = new Builder(sp, { variant, season, stage, size, seed, pose, look, bed: !!P });
    if (P) (P.kind === 'bed' ? drawBed : P.kind === 'drape' ? drawDrape : { SaltmeadowHay: hayStand, Glasswort: glassStand, BeachPea: peaStand, MarramGrass: marramStand, SeaLavender: lavStand }[sp.key] || drawStand)(B, P, variant, pose); else PLANT[sp.key](B, [0, 0, 0], size, { pose, rid: WEED[sp.key] ? B.weed(sp.key) : 0 });
    const water = pose === 'covered' ? POSE_WATER.covered : pose === 'awash' ? (LADDER[sp.key] === 'low' ? AWASH_LOW : 0.5) : POSE_WATER[pose];
    const mdl = finish(B, { key, sp, variant, season, stage, size, pose, look, water, piece: !!P });
    MODELS.set(mk, mdl); if (MODELS.size > 300) MODELS.delete(MODELS.keys().next().value);
    return mdl;
  }
  function finish(B, m) {
    const prims = B.prims, wv = m.sp.wind || WALGA, S = (p) => toView(p);
    let x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9, zmin = 1e9, zmax = -1e9, hmax = 1;
    const ext = (p, r) => { const s = S(p); x0 = Math.min(x0, s[0] - r); x1 = Math.max(x1, s[0] + r); y0 = Math.min(y0, s[1] - r); y1 = Math.max(y1, s[1] + r); zmin = Math.min(zmin, s[2]); zmax = Math.max(zmax, s[2]); hmax = Math.max(hmax, p[2]); };
    for (const q of prims) { if (q.k === 0) ext(q.p, q.r + 1); else if (q.k === 4) { ext(q.p, Math.max(q.rs[0], q.rs[1]) + 2); hmax = Math.max(hmax, q.p[2] + q.r[2]); } else { ext(q.a, q.wa + 1); ext(q.b, q.wb + 1); } }
    if (!prims.length) x0 = x1 = y0 = y1 = zmin = zmax = hmax = 0;
    const pivot = { x: Math.ceil(-x0) + 2, y: Math.ceil(-y0) + 2 }, mdl = Object.assign(m, { prims, ramps: B.ramps, cell: { w: pivot.x + Math.ceil(x1) + 3, h: pivot.y + Math.ceil(y1) + 3 }, pivot, zmin, zmax, hmax, wv, stampN: B.ids, parts: B.part, R: (x1 - x0) / 2, footR: Math.max(2, m.sp.w * 0.12) });
    mdl.wetAbove = mdl.sp.sea ? 1 : 0; if (!prims.length) mdl.empty = true;
    buildGrid(mdl); trim(mdl); return mdl;
  }
  /* cut the cell to its ink, one clear pixel all round: the bounds above are loose and memory is the budget */
  function trim(mdl) {
    if (mdl.empty) return; const f = raster(mdl, { w: 0 }, 0), { w, h } = f; let a = w, b = -1, c = h, d = -1;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (f.a[y * w + x]) { if (x < a) a = x; if (x > b) b = x; if (y < c) c = y; if (y > d) d = y; }
    a -= 1; c -= 1; mdl.pivot = { x: mdl.pivot.x - a, y: mdl.pivot.y - c }; mdl.cell = { w: b + 2 - a, h: d + 2 - c };
    const cen = mdl.cen; for (let i = 0; i < cen.length; i += 3) { cen[i] -= a; cen[i + 1] -= c; } mdl.gridOff = [a, c];
    /* the still picture is drawn already: keep it, cut to the same bounds */
    const n = { w: mdl.cell.w, h: mdl.cell.h }; for (const k in f) { if (k === 'w' || k === 'h') continue; const g = n[k] = new f[k].constructor(n.w * n.h); if (k === 'z') g.fill(-1e9); if (k === 'st') g.fill(-1); for (let y = 0; y < n.h; y++) { const Y = y + c; if (Y < 0 || Y >= h) continue; for (let x = 0; x < n.w; x++) { const X = x + a; if (X >= 0 && X < w) g[y * n.w + x] = f[k][Y * w + X]; } } } mdl.rest = n;
  }
  /* 5.1's opacity grid, 2 px voxels over the rest pose, and five marches up for the sky each piece can see */
  function buildGrid(mdl) {
    const { w, h } = mdl.cell, P = mdl.pivot, z0 = mdl.zmin - 6, gz = Math.ceil((mdl.zmax - z0 + 8) / 2) + 1, gx = Math.ceil(w / 2) + 1, gy = Math.ceil(h / 2) + 1, d = new Float32Array(gx * gy * gz), sig = mdl.sp.sea ? 0.08 : 0.032;
    const put = (x, y, z, v) => { const X = Math.floor(x / 2), Y = Math.floor(y / 2), Z = Math.floor((z - z0) / 2); if (X < 0 || Y < 0 || Z < 0 || X >= gx || Y >= gy || Z >= gz) return; d[(Z * gy + Y) * gx + X] += v; };
    const S = (p) => { const v = toView(p); return [P.x + v[0], P.y + v[1], v[2]]; }, cen = new Float32Array(mdl.prims.length * 3);
    mdl.prims.forEach((q, i) => {
      let c;
      if (q.k === 0) { c = S(q.p); for (const [dx, dy] of q.px) put(c[0] + dx, c[1] + dy, c[2], sig); }
      else if (q.k === 4) { c = S(q.p); const [a, b, e] = q.rs; for (let dz = -e; dz <= e; dz += 1.5) for (let dy = -b; dy <= b; dy += 1.5) for (let dx = -a; dx <= a; dx += 1.5) if (dx * dx / (a * a) + dy * dy / (b * b) + dz * dz / (e * e) <= 1) put(c[0] + dx, c[1] + dy, c[2] + dz, mdl.sp.sea ? 0.09 : 0.05); c = [c[0], c[1] - b * 0.3, c[2] + e * 0.7]; }
      else { const a = S(q.a), b = S(q.b), L = Math.max(1, Math.hypot(b[0] - a[0], b[1] - a[1])), r = q.wa + q.wb; for (let s = 0; s <= L; s++) { const f = s / L; put(a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f, a[2] + (b[2] - a[2]) * f, sig * Math.max(1, r * 0.7)); } c = [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2, (a[2] + b[2]) / 2]; }
      cen[i * 3] = c[0]; cen[i * 3 + 1] = c[1]; cen[i * 3 + 2] = c[2];
    });
    mdl.grid = { d, gx, gy, gz, z0 }; mdl.cen = cen; mdl.gridOff = [0, 0];
    const dirs = [UPV, nrm([UPV[0] + 0.55, UPV[1], UPV[2]]), nrm([UPV[0] - 0.55, UPV[1], UPV[2]]), nrm([UPV[0], UPV[1], UPV[2] + 0.5]), nrm([UPV[0], UPV[1] + 0.3, UPV[2] - 0.5])], ao = new Float32Array(mdl.prims.length);
    /* five flat steps of sky, so the light map is flat shapes as the colour is */
    for (let i = 0; i < ao.length; i++) { let s = 0; for (const v of dirs) s += march(mdl.grid, cen[i * 3], cen[i * 3 + 1], cen[i * 3 + 2], v, 12, 2); ao[i] = clamp(Math.round(s / dirs.length * 5) / 5, 0.4, 1); }
    mdl.ao = ao;
  }
  function march(G, x, y, z, dv, n, st) {
    let acc = 0;
    for (let k = 2; k <= n; k++) {
      const X = Math.floor((x + dv[0] * k * st) / 2), Y = Math.floor((y + dv[1] * k * st) / 2), Z = Math.floor((z + dv[2] * k * st - G.z0) / 2);
      if (X < 0 || Y < 0 || Z < 0 || X >= G.gx || Y >= G.gy || Z >= G.gz) continue; acc += G.d[(Z * G.gy + Y) * G.gx + X] * st;
    }
    return Math.exp(-acc);
  }
  function sunT(mdl, Lv) {
    const k = Lv.map(q => Math.round(q * 300)).join(','); if (mdl._tk === k) return mdl._t;
    const T = new Float32Array(mdl.prims.length), [ox, oy] = mdl.gridOff;
    for (let i = 0; i < T.length; i++) T[i] = march(mdl.grid, mdl.cen[i * 3] + ox, mdl.cen[i * 3 + 1] + oy, mdl.cen[i * 3 + 2], Lv, 36, 1.5);
    mdl._tk = k; mdl._t = T; return T;
  }

  // ---- wind (5.1's sway above the water, its surge below; drained weed lies still) ---------------------------------------------
  function windAt(mdl, W, p, part, ph) {
    const w = W.w || 0, dir = W.dir < 0 ? -1 : 1, hf = clamp(p[2] / Math.max(4, mdl.hmax), 0, 1);
    if (mdl.pose === 'covered' || mdl.pose === 'awash') { if (!(w > 0)) return [0, 0]; const s = 2.4 * w * hf * hf * Math.sin(TAU * ph + p[0] * 0.05 + part * 0.35); return [s, 0]; }
    if (mdl.sp.sea || !(w > 0)) return [0, 0];
    const wv = mdl.wv, env = 1 + (W.gust || 0) * 0.9 * Math.sin(TAU * ph + 0.7), bend = wv[0] * mdl.hmax, hk = Math.pow(hf, 1.6);
    let dx = (w * w * bend * (0.8 + 0.2 * env) + w * bend * 0.42 * Math.sin(TAU * ph + 0.3) * (0.55 + 0.45 * env)) * hk;
    const pm = -dir * p[0] / Math.max(6, mdl.R) * 0.9 + (((part * 0.618034) % 1) - 0.5) * 0.5, la = wv[1] * mdl.hmax / 60 * w * (0.6 + 0.4 * env);
    dx += la * hk * (Math.sin(2 * TAU * ph + pm) + 0.5); return [dx * dir, 0];
  }

  // ---- a frame: every primitive drawn at its pose, then the drawn tones ------------------------------------------------------------
  const FRAMES = new Map();
  function frame(key, o) {
    o = o || {}; const mdl = model(key, o), Wn = o.wind || { w: 0, gust: 0, dir: 1 }, fi = (((o.frame | 0) % LOOP) + LOOP) % LOOP;
    const fk = [pictureOf(key, o), Math.round((Wn.w || 0) * 100), Math.round((Wn.gust || 0) * 100), Wn.dir < 0 ? -1 : 1, (Wn.w || 0) > 0 ? fi : 0].join('|');
    if (FRAMES.has(fk)) return FRAMES.get(fk);
    const fr = { mdl, v: !((Wn.w || 0) > 0) && mdl.rest || raster(mdl, Wn, fi), frame: fi, wind: Wn }; mdl.rest = null; FRAMES.set(fk, fr); if (FRAMES.size > 600) FRAMES.delete(FRAMES.keys().next().value); return fr;
  }
  function raster(mdl, Wn, fi) {
    const { w, h } = mdl.cell, N = w * h, P = mdl.pivot, ph = fi / LOOP;
    const v = { w, h, a: new Uint8Array(N), mat: new Uint8Array(N), rid: new Uint8Array(N), band: new Int8Array(N), nx: new Float32Array(N), ny: new Float32Array(N), nz: new Float32Array(N),
      z: new Float32Array(N).fill(-1e9), zt: new Float32Array(N), hg: new Float32Array(N), st: new Int32Array(N).fill(-1), part: new Int16Array(N), pid: new Int32Array(N), ed: new Uint8Array(N), sub: new Uint8Array(N) };
    const S = (p, part) => { const d = windAt(mdl, Wn, p, part, ph), s = toView(p); return [P.x + s[0] + d[0], P.y + s[1] + d[1], s[2]]; };
    const put = (X, Y, z, q, i0, n, hg, band) => {
      if (X < 0 || Y < 0 || X >= w || Y >= h) return; const i = Y * w + X, zz = z + (q.lift || 0); if (zz <= v.z[i]) return;
      v.z[i] = zz; v.zt[i] = z; v.a[i] = 1; v.mat[i] = q.mat; v.rid[i] = q.rid; v.nx[i] = n[0]; v.ny[i] = n[1]; v.nz[i] = n[2]; v.hg[i] = Math.max(0, hg); v.st[i] = q.id; v.part[i] = q.part; v.pid[i] = i0; v.band[i] = clamp(band, 0, 5); v.ed[i] = q.edge ? 1 : 0;
    };
    mdl.prims.forEach((q, i0) => {
      if (q.k === 5) drawRibbon(q, i0, S, put); else if (q.k === 4) drawMass(q, i0, S, put, mdl);
      else { const c = S(q.p, q.part), cx = Math.round(c[0]), cy = Math.round(c[1]); for (const [dx, dy, t] of q.px) put(cx + dx, cy + dy, c[2], q, i0, q.n, q.p[2] - dy / CE, t); }
    });
    tones(v, mdl); if (mdl.piece) ragged(v, strH(mdl.key) % 9999 + mdl.variant * 31, P); return v;
  }
  function drawRibbon(q, i0, S, put) {
    const a = S(q.a, q.part), b = S(q.b, q.part), vA = toView(q.A), vB = toView(q.B), t = toView(nrm([q.b[0] - q.a[0], q.b[1] - q.a[1], q.b[2] - q.a[2]]));
    let n = nrm(cross(t, nrm([vA[0] + vB[0], vA[1] + vB[1], vA[2] + vB[2]]))); if (n[2] < 0) n = [-n[0], -n[1], -n[2]];
    /* a thin strap standing up is lit from both sides, as 5.1's round leaves were: its face is turned part way to the sky */
    const sk = q.sky; if (sk) n = nrm([n[0] * (1 - sk) - 0.22 * sk, n[1] * (1 - sk) + UPV[1] * sk, n[2] * (1 - sk) + UPV[2] * sk]);
    /* the strap is a shallow gutter: three flat faces across it */
    const acV = nrm(vA), side = (u) => { const k = u > 0.34 ? 1 : u < -0.34 ? -1 : 0; return k ? nrm([n[0] + acV[0] * k * (0.35 + q.tilt * 0.4), n[1] + acV[1] * k * (0.35 + q.tilt * 0.4), n[2] + acV[2] * k * (0.35 + q.tilt * 0.4)]) : n; }, N3 = [side(-1), n, side(1)];
    const La = [a[0] + vA[0] * q.wa, a[1] + vA[1] * q.wa, a[2] + vA[2] * q.wa], Ra = [a[0] - vA[0] * q.wa, a[1] - vA[1] * q.wa, a[2] - vA[2] * q.wa], Lb = [b[0] + vB[0] * q.wb, b[1] + vB[1] * q.wb, b[2] + vB[2] * q.wb], Rb = [b[0] - vB[0] * q.wb, b[1] - vB[1] * q.wb, b[2] - vB[2] * q.wb];
    const px = (X, Y, z, s, u) => { const t0 = q.base(s, u); if (t0 < 0) return; put(X, Y, z, q, i0, N3[u > 0.34 ? 2 : u < -0.34 ? 0 : 1], q.a[2] + (q.b[2] - q.a[2]) * (s - q.s0) / Math.max(1e-6, q.s1 - q.s0), t0); };
    const wide = Math.max(Math.hypot(La[0] - Ra[0], La[1] - Ra[1]), Math.hypot(Lb[0] - Rb[0], Lb[1] - Rb[1]));
    /* its middle, stepped one pixel at a time, so the thinnest strap never breaks */
    { const dx = b[0] - a[0], dy = b[1] - a[1], m = Math.max(1, Math.ceil(Math.max(Math.abs(dx), Math.abs(dy)))); for (let i = 0; i <= m; i++) { const f = i / m; px(Math.floor(a[0] + dx * f), Math.floor(a[1] + dy * f), a[2] + (b[2] - a[2]) * f - 0.02, lerp(q.s0, q.s1, f), 0); } }
    if (wide < 1.45) return;
    const tri = (A, B2, C, sa, sb, sc, ua, ub, uc) => {
      const d = (B2[1] - C[1]) * (A[0] - C[0]) + (C[0] - B2[0]) * (A[1] - C[1]); if (Math.abs(d) < 1e-5) return;
      const x0 = Math.floor(Math.min(A[0], B2[0], C[0])), x1 = Math.ceil(Math.max(A[0], B2[0], C[0])), y0 = Math.floor(Math.min(A[1], B2[1], C[1])), y1 = Math.ceil(Math.max(A[1], B2[1], C[1]));
      for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const X = x + 0.5, Y = y + 0.5, l0 = ((B2[1] - C[1]) * (X - C[0]) + (C[0] - B2[0]) * (Y - C[1])) / d, l1 = ((C[1] - A[1]) * (X - C[0]) + (A[0] - C[0]) * (Y - C[1])) / d, l2 = 1 - l0 - l1; if (l0 < -1e-6 || l1 < -1e-6 || l2 < -1e-6) continue; px(x, y, A[2] * l0 + B2[2] * l1 + C[2] * l2, sa * l0 + sb * l1 + sc * l2, ua * l0 + ub * l1 + uc * l2); }
    };
    tri(La, Ra, Lb, q.s0, q.s0, q.s1, 1, -1, 1); tri(Ra, Rb, Lb, q.s0, q.s1, q.s1, -1, -1, 1);
  }
  function drawMass(q, i0, S, put) {
    const c = S(q.p, q.part), [rx, ry, rz] = q.rs, pad = q.amp + 1.5, nT = Math.max(5, Math.round(TAU * Math.sqrt((rx * rx + ry * ry) / 2) / 3.6));
    for (let y = Math.floor(c[1] - ry - pad); y <= Math.ceil(c[1] + ry + pad); y++) for (let x = Math.floor(c[0] - rx - pad); x <= Math.ceil(c[0] + rx + pad); x++) {
      let u = (x + 0.5 - c[0]) / rx, w = (y + 0.5 - c[1]) / ry; const th = Math.atan2(w, u), rE = Math.hypot(Math.cos(th) * rx, Math.sin(th) * ry) || 1, f = (((th / TAU + 1) * nT + q.sd) % 1 + 1) % 1, kk = 1 + 0.10 * Math.sin(3 * th + q.sd * 1.7) + 0.06 * Math.sin(5 * th + q.sd * 3.1) + (Math.abs(f * 2 - 1) - 0.5) * q.amp / rE;
      u /= kk; w /= kk; const s2 = u * u + w * w; if (s2 > 1) continue; const t = Math.sqrt(1 - s2), n = nrm([u / rx, w / ry, t / rz]);
      put(x, y, c[2] + t * rz, q, i0, n, q.p[2] - (y + 0.5 - c[1]) / CE, q.tone + (q.dome > 1 ? (u + w < -0.35 ? 1 : u + w > 0.75 ? -1 : 0) : 0));
    }
  }
  /* the drawn tones: a lit upper-left edge where a strap stands clear, a dark line where another lies over it, then no pixel
     is left alone in its tone */
  function tones(v, mdl) {
    const { w, h } = v, b0 = v.band.slice(), at = (x, y) => x < 0 || y < 0 || x >= w || y >= h ? -1 : y * w + x;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
      const i = y * w + x; if (!v.a[i]) continue; let d = 0;
      for (const [dx, dy] of [[-1, 0], [0, -1]]) { const j = at(x + dx, y + dy); if (j >= 0 && v.a[j] && v.st[j] !== v.st[i] && v.z[j] > v.z[i] + 0.35) { d = -1; break; } }
      if (!d && v.ed[i]) { const j = at(x - 1, y), k = at(x, y - 1), op = (q) => q < 0 || !v.a[q] || (v.st[q] !== v.st[i] && v.z[q] < v.z[i] - 0.2), jr = at(x + 1, y), kd = at(x, y + 1), body = (jr >= 0 && v.a[jr] && v.st[jr] === v.st[i]) || (kd >= 0 && v.a[kd] && v.st[kd] === v.st[i]); if (body && (op(k) || op(j)) && b0[i] >= 2) d = 1; }
      v.band[i] = clamp(b0[i] + d, 0, 5);
    }
    const W = mdl.water; if (W != null && mdl.pose !== 'covered') for (let i = 0; i < w * h; i++) if (v.a[i]) { const dd = W - v.hg[i] / PPU; v.sub[i] = dd <= 0.035 ? 0 : dd < 0.3 ? 1 : 2; }
    for (let pass = 0; pass < 3; pass++) if (!lone(v)) break;
  }
  /* A piece has no straight edge: where its rim runs level or upright for more than six pixels, one or two are taken out of the
     run; where the plant is only one pixel thick one is added beside it instead, so nothing is cut */
  function ragged(v, sd, piv) {
    const { w, h, a } = v, maps = [v.a, v.mat, v.rid, v.band, v.nx, v.ny, v.nz, v.z, v.zt, v.hg, v.st, v.part, v.pid, v.ed, v.sub], at = (x, y) => x >= 0 && y >= 0 && x < w && y < h && a[y * w + x];
    for (let pass = 0; pass < 4; pass++) for (const [dx, dy] of [[0, 1], [0, -1], [1, 0], [-1, 0]]) {
      const n = dy ? w : h, m = dy ? h : w, o0 = dy ? piv.x : piv.y, rim = new Int32Array(n).fill(-1), xy = (i, d) => dy ? [i, dy > 0 ? d : h - 1 - d] : [dx > 0 ? d : w - 1 - d, i];
      for (let i = 0; i < n; i++) for (let d = 0; d < m; d++) { const [x, y] = xy(i, d); if (a[y * w + x]) { rim[i] = d; break; } }
      for (let i = 0; i < n;) { let e = i + 1; while (e < n && rim[e] === rim[i]) e++; if (rim[i] >= 0 && e - i > 6) for (let c = i + 2 + Math.floor(hsh(sd + i - o0, 5 + pass) * 3); c < e - 1; c += 4 + Math.floor(hsh(sd + c - o0, 7) * 2)) for (const q of hsh(sd + c - o0, 9) < 0.5 ? [c, c + 1] : [c]) { if (q >= e - 1) continue; const [x, y] = xy(q, rim[i]), j = y * w + x, X = x - dx, Y = y - dy; if (at(x + dx, y + dy)) a[j] = 0; else if (X >= 0 && Y >= 0 && X < w && Y < h) for (const g of maps) g[Y * w + X] = g[j]; } i = e; }
    }
  }
  const N8 = [[-1, 0], [1, 0], [0, -1], [0, 1], [-1, -1], [1, -1], [-1, 1], [1, 1]];
  function lone(v) {
    const { w, h } = v, key = (i) => (v.rid[i] * 8 + v.band[i]) * 4 + v.sub[i], ch = [];
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
      const i = y * w + x; if (!v.a[i]) continue; let same = 0, four = 0; const nb = [];
      for (let q = 0; q < 8; q++) { const X = x + N8[q][0], Y = y + N8[q][1]; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const j = Y * w + X; if (!v.a[j]) continue; if (key(j) === key(i)) { same++; if (q < 4) four++; } else nb.push(j); }
      if (four || (same && !v.ed[i]) || same > 1 || !nb.length) continue;
      /* take the nearest tone beside it, its own strap's first */
      let best = -1, bs = 1e9; for (const j of nb) { const s = Math.abs(v.band[j] - v.band[i]) * 2 + (v.st[j] === v.st[i] ? 0 : 3) + (v.rid[j] === v.rid[i] ? 0 : 6) + (v.sub[j] === v.sub[i] ? 0 : 4); if (s < bs) { bs = s; best = j; } }
      ch.push([i, v.rid[best], v.band[best], v.sub[best]]);
    }
    for (const [i, r, b, s] of ch) { v.rid[i] = r; v.band[i] = b; v.sub[i] = s; } return ch.length;
  }

  // ---- relight: the drawn tone, moved by 5.1's light -----------------------------------------------------------------------------------
  const FSTEPS = [0.06, 0.16, 0.33, 0.74], bandF = (l) => { for (let i = 0; i < 4; i++) if (l < FSTEPS[i]) return i; return 4; };
  const REF_SUN = dirOf(290, 55);
  const REF_SKY = { name: 'Afternoon, reference key', sunW: REF_SUN, sunV: toView(REF_SUN), sunI: 1, skyI: 0.60, expo: 1, kc: '#fff0cf', ac: '#1d3b4a', ka: 0.16, aa: 0.30, wash: '#fff4dd', wa: 0.03, amb: 0.62, fogC: '#c3cdce', fog: 0, wet: 0, snow: 0, skyC: '#b0c9d8' };
  const UNLIT_SKY = { name: 'unlit', sunW: [0, 0, 1], sunV: UPV, sunI: 0, skyI: 1.25, expo: 1, grade: false, snow: 0, fog: 0 };
  /* the wet part of a plant that stands out of the water. A marsh plant takes 5.1's sea colour. Weed is dark already and in 5.1's
     blue its stalks read as pale wedges on mud: it goes one tone down instead, with only a breath of the sea in it */
  const SUBK = [0, 0.32, 0.50], SUBK_WEED = [0, 0.05, 0.10];
  function relight(fr, sky) {
    sky = sky || REF_SKY; const mdl = fr.mdl, v = fr.v, w = v.w, h = v.h, N = w * h, RAMP = mdl.ramps, Lv = sky.sunV || REF_SKY.sunV, sunI = sky.sunI == null ? 1 : sky.sunI, skyI = sky.skyI == null ? 0.6 : sky.skyI, expo = sky.expo || 1, plain = sky.grade === false && sunI < 0.01, snow = sky.snow || 0, fog = sky.fog || 0;
    const T = sunI > 0.01 ? sunT(mdl, Lv) : null, AO = mdl.ao, zr = Math.max(1, mdl.zmax - mdl.zmin), kS = 0.36, kT = 0.62 * mdl.sp.trans, gB = 0.13 * (sunI * Math.max(0, (sky.sunW || REF_SKY.sunW)[2]) + 0.35 * skyI);
    const hx = (c, d) => h2r(c || d), kc = hx(sky.kc, '#ffffff'), ac = hx(sky.ac, '#000000'), wc = hx(sky.wash, '#ffffff'), fc = hx(sky.fogC, '#c3cdce'), wat = h2r(mix(WATER, '#b0c9d8', 0.18)), out = new Uint8ClampedArray(N * 4);
    const law = (sI, kI, t, ao, zn, nl, up, gb) => (0.74 + 0.26 * zn) * (kS * kI * (0.30 + 0.70 * ao) * (0.45 + 0.55 * clamp(up, 0, 1)) + sI * (nl > 0 ? Math.pow(nl, 1.25) : kT * Math.pow(-nl, 0.7)) * t) + gb * (0.5 - 0.5 * up) * (0.5 + 0.5 * ao);
    for (let i = 0; i < N; i++) {
      if (!v.a[i]) continue; let b = v.band[i], rid = v.rid[i], lit = 0;
      if (!plain) {
        const p = v.pid[i], nx = v.nx[i], ny = v.ny[i], nz = v.nz[i], nl = nx * Lv[0] + ny * Lv[1] + nz * Lv[2], up = nx * UPV[0] + ny * UPV[1] + nz * UPV[2], zn = clamp((v.z[i] - mdl.zmin) / zr, 0, 1), t = T ? T[p] : 0;
        const L = law(sunI * (v.sub[i] ? 0.45 : 1), skyI, t, AO[p], zn, nl, up, gB) * expo; b = clamp(b + bandF(L) - 2, 0, 5); lit = nl > 0.3 && t > 0.4 && sunI > 0.3 ? 1 : 0;
        if (snow > 0.02 && !v.sub[i] && !mdl.sp.sea && up > 1.02 - snow * 0.95 + (hsh(v.st[i], 91) - 0.5) * 0.3 && AO[p] > 0.2) { rid = 0; b = clamp(b + 1, 1, 5); }
      }
      const sub = v.sub[i], weed = sub && mdl.sp.sea, r = RAMP[rid][weed ? Math.max(0, b - 1) : b].slice(); if (sub) for (let k = 0; k < 3; k++) r[k] += (wat[k] - r[k]) * (weed ? SUBK_WEED : SUBK)[sub];
      if (!plain) { const u = b / 5, ta = (sky.aa || 0) * (1 - u) * (1 - (sky.amb || 0) * 0.35), tk = (sky.ka || 0) * u * (lit ? 1 : 0.3), fq = fog > 0.01 ? Math.round(clamp(fog, 0, 1) * 4) * 0.17 : 0; for (let k = 0; k < 3; k++) { r[k] += (ac[k] - r[k]) * ta; r[k] += (kc[k] - r[k]) * tk; if (sky.wa) r[k] += (wc[k] - r[k]) * sky.wa; if (fq) r[k] += (fc[k] - r[k]) * fq; } }
      out[i * 4] = Math.round(r[0]); out[i * 4 + 1] = Math.round(r[1]); out[i * 4 + 2] = Math.round(r[2]); out[i * 4 + 3] = 255;
    }
    return out;
  }

  // ---- cast shadow (5.1's march, on its own grid) --------------------------------------------------------------------------------------
  function castShadow(fr, sky) {
    sky = sky || REF_SKY; const mdl = fr.mdl, G = mdl.grid, [ox, oy] = mdl.gridOff, piv = { x: mdl.pivot.x + ox, y: mdl.pivot.y + oy }, sunI = sky.sunI == null ? 1 : sky.sunI, Lw = sky.sunW || REF_SKY.sunW, Lv = sky.sunV || REF_SKY.sunV;
    if (mdl.empty || mdl.pose === 'covered') return { x0: 0, y0: 0, w: 0, h: 0, lv: new Uint8Array(0) };
    const on = sunI > 0.04 && Lw[2] > 0.03, R = mdl.R + 3, H = mdl.hmax; let xa = piv.x - R, xb = piv.x + R, ya = piv.y - R * SE - 3, yb = piv.y + R * SE + 4;
    if (on) { const k = 1 / Math.max(Lw[2], 0.14), ex = -Lw[0] * k * H, ey = -Lw[1] * k * H * SE; xa = Math.min(xa, piv.x + ex - R); xb = Math.max(xb, piv.x + ex + R); ya = Math.min(ya, piv.y + ey - R * SE - 3); yb = Math.max(yb, piv.y + ey + R * SE + 4); }
    const X0 = Math.floor(xa), Y0 = Math.floor(ya), W = Math.ceil(xb) - X0 + 1, HH = Math.ceil(yb) - Y0 + 1, lv = new Uint8Array(W * HH), n = Math.ceil((H * 2.2 + G.gz * 2) / 1.5) + 4;
    for (let y = 0; y < HH; y++) for (let x = 0; x < W; x++) { const X = X0 + x + 0.5, Y = Y0 + y + 0.5, Z = (Y - piv.y) / SE * CE; let L = 0; if (on) { const T = march(G, X, Y, Z, Lv, n, 1.5); L = T < 0.36 ? (sunI > 0.25 ? 3 : 2) : T < 0.68 ? 2 : 0; } if (L < 1 && march(G, X, Y, Z, UPV, 30, 2) < 0.45) L = 1; lv[y * W + x] = L; }
    return { x0: X0 - ox, y0: Y0 - oy, w: W, h: HH, lv };
  }

  // ---- channels and sheets: 5.1's four maps ----------------------------------------------------------------------------------------------
  const MATB = [255, 42, 128, 212, 170, 85];                 // detail B: leaf, wood, blade, petal, fruit, stem
  function view(fr, ch, sky) {
    if (!ch || ch === 'lit') return relight(fr, sky || REF_SKY); if (ch === 'unlit') return relight(fr, UNLIT_SKY);
    const v = fr.v, mdl = fr.mdl, N = v.w * v.h, out = new Uint8ClampedArray(N * 4);
    for (let i = 0; i < N; i++) {
      /* the wet part of a plant that stands out of the water takes one flat light, as the water over it does */
      if (!v.a[i]) continue; let r = 128, g = 128, b = 128; const p = v.pid[i], wet = v.sub[i] > 0, nx = wet ? UPV[0] : v.nx[i], ny = wet ? UPV[1] : v.ny[i], nz = wet ? UPV[2] : v.nz[i];
      if (ch === 'normal') { r = (nx * 0.5 + 0.5) * 255; g = (-ny * 0.5 + 0.5) * 255; b = (nz * 0.5 + 0.5) * 255; }
      else if (ch === 'light') { const soft = v.mat[i] !== M.WOOD && v.mat[i] !== M.STEM; r = wet ? 204 : mdl.ao[p] * 255; g = soft && !wet ? clamp(mdl.sp.trans, 0, 1) * 255 : 0; b = clamp(v.hg[i] / Math.max(4, mdl.hmax), 0, 1) * 255; }
      else if (ch === 'detail') { const s = v.st[i] + 1; r = s & 255; g = (s >> 8) & 255; b = MATB[v.mat[i]]; }
      else if (ch === 'ao') r = g = b = mdl.ao[p] * 255; else if (ch === 'tone') r = g = b = v.band[i] * 51;
      out[i * 4] = r; out[i * 4 + 1] = g; out[i * 4 + 2] = b; out[i * 4 + 3] = 255;
    }
    return out;
  }
  function sheet(key, o, ch, sky) {
    const f0 = frame(key, Object.assign({}, o, { frame: 0 })), cw = f0.v.w, chh = f0.v.h, W = cw * 4, H = chh * 4, out = new Uint8ClampedArray(W * H * 4);
    for (let f = 0; f < LOOP; f++) { const px = view(frame(key, Object.assign({}, o, { frame: f })), ch || 'lit', sky), ox = (f % 4) * cw, oy = Math.floor(f / 4) * chh; for (let y = 0; y < chh; y++) out.set(px.subarray(y * cw * 4, (y + 1) * cw * 4), ((oy + y) * W + ox) * 4); }
    return { w: W, h: H, rgba: out, cell: [cw, chh], pivot: [f0.mdl.pivot.x, f0.mdl.pivot.y], frames: LOOP };
  }
  function cellOf(key, o) { const m = model(key, o), c = { w: m.cell.w, h: m.cell.h, pivot: m.pivot, stamps: m.stampN, prims: m.prims.length, parts: m.parts, metres: toldHeight(m.pose, m.hmax, o && o.water) }; if (m.empty) c.empty = true; return c; }
  function clearCache() { MODELS.clear(); FRAMES.clear(); }

  root.ShorePlantRig6 = { PPU, LOOP, VARIANTS, SEASONS, STAGES, STAGE_KEYS, TIDE, M, SPECIES, byKey, PIECES, WEED, GOLDEN, BLEACHED, LADDER, POSES, COVER_TOP, REF_SKY, UNLIT_SKY, ELEV, CE, SE, UPV, toView,
    model, frame, relight, castShadow, view, sheet, cellOf, clearCache, LOOSE, FLOAT_ROWS, loose, poseOf, pictureOf, tideIndex, windAt, folRamp, petalRamp };
})(typeof globalThis !== 'undefined' ? globalThis : window);

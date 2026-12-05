/* Hidden Harbours — THE DORY, KEEL-UP (globalThis.DoryKeelUpIso). A static prop for the Whelps cottage yard
   (keyscene.stp_whelps_lookout): the player's own Banks dory turned bottom-up on two timber cribs on the grass, part way
   through a repair, a few planks new and pale against her oiled old wood.

   SHE IS THE SAME BOAT. Nothing of the hull is redrawn here. The rig reads DoryIso.faceList() (doryIsoRig.js, the
   oars build, in the scheme asked for: her default 'pine-tar' unless opts.scheme says otherwise), turns every face over
   about her fore-and-aft axis, and sets her down where her rail meets the cribs. Her length, beam, sheer, strakes,
   frames and rail are the dory rig's own numbers; a change there moves this prop with it, and the sidecar's
   source hash turns that into a loud mismatch.

   WHAT IS LEFT OUT, AND WHY. The loose gear does not ride a boat turned over: the painter and its coil (rope), the
   bailer (tin) and the four thole pins (iron standing proud of the chocks) come off. Everything fixed stays: the
   thwarts, knees, frames, boards, chocks, ring bolts and the stem head.

   THE REST. Two cribs, each a pair of short sleepers on the grass under her gunwales and one long baulk across them;
   her rail lies on both baulks. Where she lies is SOLVED, not placed: the pitch that puts the lowest point of her
   rail over each baulk at the baulk's top, then the lift (rest()). A gate refuses any setting that would put her
   stem head or transom into the grass (TUNABLES.minClear_m).

   THE REPAIR. TUNABLES.fresh names the new planks in the dory's own frame (+x starboard, +y bow, before the turn):
   a strake by index and side over a run of her length, or a strip of the bottom between two half-breadths. Their
   faces take the 'fresh' ramp, new pine, about two steps paler than her wood. The bottom strip is cut out of the
   bottom faces exactly (clipped at its two edges), so its edges are straight.

   THE LOOK (owner, standing): one pixel size on screen (32 px = 1 m, drawn at 1x and never scaled), flat stepped
   tones, no smooth ramps, NO DITHER: every material paints at dith 0 (a clean band edge at the half step), whatever
   the dory rig gives it for her own sheet. Ringless by default (ADR 0031): KEYLINE_DEFAULT = false; render(dir,
   {outline:true}) is the A/B arm and draws the dory's KEY ring. Depth-edge darkening (the interior rule) is kept at
   ONE tone step (TUNABLES.edge.steps), and nothing is near-black: no face tone and no edge step under TUNABLES.minLum
   (the dory's darkest iron and inside-of-hull steps are lifted to the first step of their ramp over it). NO LONE PIXELS (the owner's rulings of 12-05: texture is never single pixels): after the faces and the edge
   pass, a pixel with no neighbour of its own colour (8-neighbour) takes the colour most of its neighbours carry
   (TUNABLES.despeckle), so band edges on her thin rail and strakes leave no dots, and a pixel with no painted neighbour
   at all (a speck of a fitting standing alone in the air) is cleared. Colours stay on the ramps.

   THE GROUND. The shade under her (the grass in her own shadow, inside her rail's footprint) and a few tufts round the
   crib feet and her ends are sprite-only dressing, drawn after the faces through the same depth test. Each tuft is ONE
   flat clump, one tone, at least 2 x 2 art pixels (TUNABLES.grass.clump_px), drawn whole or not at all (a clump the
   hull would cut is left out, so no sliver of one survives). opts.ground === false leaves both out (for a mesh path,
   or for a scene that dresses its own grass).
   Tuft places come from TUNABLES.grass.seed through an integer hash: the same every bake, no Math.random.

   CAMERA. The dory's: ADR-0006 turntable, 40 deg, 32 px = 1 m, upper-left key, the same camBasis/projVert. So the
   facing order is the dory's too: COUNTER-CLOCKWISE (cell i shows her bow at heading -45 deg x i; measured, see
   facings(), which projects her bow and reports it per dir). Bake her with ccw = TRUE, as the dory is.

   CELL. One fixed cell for all eight dirs, sized at load from the solved model (cell.W x cell.H, pivot cell.pivot).
   The pivot is the projection of her own origin set on the ground: amidships, centreline, z = 0 (the grass).

   EXPORT CONTRACT (append-only): VERSION, id, key, W, H, PX, DIRS, pivot, defaultElev, order, CONVENTION,
   KEYLINE_DEFAULT, KEY, TUNABLES, F (the posed faces, prop-local metres, z up from the grass), MATS, GAIN, BIAS, LN,
   matsFor(opts), faceList(opts), rest(), render(dir, opts) -> Uint8ClampedArray RGBA (W x H), renderCell(dir, opts),
   project(p, dir, opts), facings(), anchors(dir, opts), footprint(), gameplay(), cell.
   Load doryIsoRig.js first. Plain script, no build step; node: vm.runInThisContext in the same order. */
(function (root) {
  'use strict';
  const VERSION = '1.1.0';
  const DORY = root.DoryIso;
  if (!DORY || typeof DORY.faceList !== 'function' || !DORY.LN) throw new Error('doryKeelUpRig.js: load doryIsoRig.js (DoryIso) first');
  const ID = 'prop.stp_whelps_dory_keel_up', KEY_NAME = 'doryKeelUp', NAME = 'Upturned dory, mid-repair',
    SCENE = 'keyscene.stp_whelps_lookout', DEF_TYPE = 'SetPieceDef';
  const PX = DORY.PX, S = DORY.PX, DIRS = 8, DEFAULT_ELEV = DORY.defaultElev, DEG = Math.PI / 180;
  const ORDER = DORY.order.slice();
  const GAIN = DORY.GAIN, BIAS = DORY.BIAS, LN = DORY.LN.slice();
  const KEY = DORY.KEY, KEYLINE_DEFAULT = false;

  // ---- every number the prop is tuned by --------------------------------------------------------------------------
  const TUNABLES = {
    // the two cribs, aft then forward; y is the baulk's centre in the dory's frame (m). Both stand clear of her
    // two thole stations (y -1.09 and +0.08), so the rail, not a chock, lies on each baulk.
    cribs: [
      { id: 'aft', y: -0.62, yawDeg: 3.5 },
      { id: 'fwd', y: 0.80, yawDeg: -2.5 },
    ],
    baulk: { len: 1.95, w: 0.22, h: 0.26 },        // athwartships: her rail lies on it
    sleeper: { len: 0.56, w: 0.20, h: 0.22, x: 0.64 }, // fore-and-aft, one under each end of the baulk
    endGrainBias: -0.6,                             // the sawn ends of the timbers, a band under their sides
    minClear_m: 0.02,                               // the lowest point of the hull stays this far above the grass
    restIterations: 48,                             // bisection steps for her pitch (rest())
    restSamples: 9,                                 // planes across each baulk's width the rail is sampled on
    lapBias: -1.0,                                  // the lap strips, turned over: a seam a band under the strake
    // the new planks, in the dory's frame before the turn (+x starboard, +y bow). strake 0 garboard, 1 broad, 2 sheer.
    fresh: [
      { what: 'strake', strake: 0, side: 1, y: [-0.30, 1.00], note: 'a new garboard, starboard, scarfed in amidships' },
      { what: 'strake', strake: 1, side: -1, y: [-1.55, -0.55], note: 'a new length of broad strake, port, aft' },
      { what: 'bottom', x: [0.06, 0.27], y: [-0.80, 0.70], note: 'a new bottom plank, starboard of the centreline' },
    ],
    grass: {
      seed: 0x5eed,
      tuftsPerCribFoot: 1,     // by each sleeper's two ends
      tuftsPerEnd: 2,          // by her stem head and her transom
      tuftsAlongRail: 4,       // under each gunwale, between the cribs and the ends
      clump_px: { w: [2, 3], h: [2, 3] },   // one flat clump per tuft, art pixels; never under 2 x 2
      clumpIdx: 4,             // the clumps' one tone, a step of the grass ramp
      shadeIdx: 1,             // the shade under her, a fixed step of the grass ramp
    },
    edge: { depth_m: 0.30, steps: 1 },   // depth-edge darkening: the farther side of a step over depth_m, this many ramp steps down
    minLum: 40,                // nothing near-black: no tone of the prop, face or edge, under this luminance (0-255); a face
                               // tone under it takes the first step of its ramp at or over it, an edge step under it is not taken
    despeckle: { passes: 3 },  // lone-pixel clean-up passes (stops early once a pass changes nothing)
    pad_px: 2,                 // empty pixels round the model in the cell
  };

  // ---- materials: the dory's own ramps, every one painted flat (dith 0), plus four of the prop's -----------------
  const FRESH = ['#5d4a31', '#7a6343', '#977e59', '#b29870', '#c8b089', '#dac5a2', '#e8d8bb'];   // new pine, unoiled
  const TIMBER = ['#2c2823', '#3d3730', '#524a40', '#6a6153', '#837966', '#9d937e', '#b3aa94'];  // weathered spruce baulks
  const GRASS = ['#1f3320', '#2a4329', '#365430', '#44653a', '#547644', '#67874f'];              // short yard grass
  function matsFor(opts) {
    const base = DORY.matsFor(opts || {}), M = {};
    for (const k of Object.keys(base.MATS)) M[k] = { ramp: base.MATS[k].ramp.slice(), off: base.MATS[k].off || 0, dith: 0 };
    M.fresh = { ramp: FRESH.slice(), off: 0, dith: 0 };
    M.timber = { ramp: TIMBER.slice(), off: 0, dith: 0 };
    M.grass = { ramp: GRASS.slice(), off: 0, dith: 0 };
    M.shade = { ramp: GRASS.slice(), off: 0, dith: 0, idx: TUNABLES.grass.shadeIdx };
    return { MATS: M, scheme: base.scheme };
  }

  // ---- geometry helpers ---------------------------------------------------------------------------------------------
  const kv = (p) => p.map((c) => Math.round(c * 1e6)).join(',');
  const centroid = (v) => { const c = [0, 0, 0]; for (const p of v) { c[0] += p[0]; c[1] += p[1]; c[2] += p[2]; } return c.map((x) => x / v.length); };
  // keep the part of a polygon with s*(p[ax] - at) >= 0, interpolating its cut edges
  function clipHalf(v, ax, at, s) {
    const out = [];
    for (let i = 0; i < v.length; i++) {
      const a = v[i], b = v[(i + 1) % v.length], da = s * (a[ax] - at), db = s * (b[ax] - at);
      if (da >= 0) out.push(a);
      if ((da >= 0) !== (db >= 0)) { const t = da / (da - db); out.push([a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t]); }
    }
    return out.length >= 3 ? out : null;
  }
  function box(out, c, h, yawDeg, mat, b, endB) {     // a timber, its long axis along local x; outward winding
    const cy = Math.cos(yawDeg * DEG), sy = Math.sin(yawDeg * DEG);
    const P = (sx, sy2, sz) => { const x = sx * h[0], y = sy2 * h[1]; return [c[0] + x * cy - y * sy, c[1] + x * sy + y * cy, c[2] + sz * h[2]]; };
    const f = (v, bb) => out.push({ v, mat, b: bb, db: 0, part: 'crib' });
    f([P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1)], b);
    f([P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), P(-1, -1, -1)], b);
    f([P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1)], b);
    f([P(1, -1, 1), P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1)], b);
    f([P(1, 1, 1), P(1, -1, 1), P(1, -1, -1), P(1, 1, -1)], endB);   // the sawn ends
    f([P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1)], endB);
  }

  // ---- the hull, in the dory's frame, with the loose gear off and the repair marked ---------------------------------
  function hullFaces(opts) {
    const all = DORY.faceList({});
    const W = DORY.walk(), tholes = [];
    for (const st of (W.anchors && W.anchors.rowing) || []) for (const t of st.tholes || []) tholes.push([t.x, t.y, t.z]);
    const near = (c, p) => Math.hypot(c[0] - p[0], c[1] - p[1]) < 0.06 && c[2] > p[2] - 0.02;
    const keep = all.filter((f) => f.mat !== 'rope' && f.mat !== 'tin' && !(f.mat === 'iron' && tholes.some((p) => near(centroid(f.v), p))));
    // the strakes: the sheer strake is the b 0.25 face; the garboard is the one that shares its foot with the bottom
    const bottom = keep.filter((f) => f.mat === 'paint' && f.b === -1);
    const bottomV = new Set(); for (const f of bottom) for (const p of f.v) bottomV.add(kv(p));
    const isStrake = (f) => f.mat === 'paint' && f.ro === DORY.RO.shell && (f.b === 0 || f.b === 0.25) && f.v.length === 4;
    // matched by shared corners, never by corner order: the dory winds one side's faces the other way round
    const shares = (f, set) => f.v.reduce((n, p) => n + (set.has(kv(p)) ? 1 : 0), 0);
    const sheerV = new Set(); for (const f of keep) if (isStrake(f) && f.b === 0.25) for (const p of f.v) sheerV.add(kv(p));
    const strakeOf = (f) => f.b === 0.25 ? 2 : shares(f, bottomV) >= 2 ? 0 : 1;
    // a lap strip lies on the strake under the lap: on the broad strake under the sheer strake, else on the garboard
    const lapOn = (f) => shares(f, sheerV) >= 2 ? 1 : 0;
    const inRun = (c, r) => c[1] >= r.y[0] && c[1] <= r.y[1];
    const out = [];
    for (const f of keep) {
      const c = centroid(f.v), g = { v: f.v.map((p) => p.slice()), mat: f.mat, b: f.b, db: f.db, lv: f.lv, ro: f.ro, part: 'hull' };
      if (isStrake(f)) {
        const k = strakeOf(f), side = Math.sign(c[0]);
        const j = TUNABLES.fresh.findIndex((r) => r.what === 'strake' && r.strake === k && r.side === side && inRun(c, r));
        if (j >= 0) { g.mat = 'fresh'; g.part = 'fresh'; g.plank = j; }
        out.push(g); continue;
      }
      if (f.mat === 'paint' && f.b === -2.2) {     // the lap strip: a seam, its tone set for the boat turned over
        const k = lapOn(f), side = Math.sign(c[0]);
        g.b = TUNABLES.lapBias;
        const j = TUNABLES.fresh.findIndex((r) => r.what === 'strake' && r.strake === k && r.side === side && inRun(c, r));
        if (j >= 0) { g.mat = 'fresh'; g.part = 'fresh'; g.plank = j; }
        out.push(g); continue;
      }
      if (f.mat === 'paint' && f.b === -1) {       // the bottom: cut the new plank's strip out of it exactly
        let pieces = [g];
        for (let j = 0; j < TUNABLES.fresh.length; j++) {
          const r = TUNABLES.fresh[j];
          if (r.what !== 'bottom' || !inRun(c, r)) continue;
          const next = [];
          for (const p of pieces) {
            if (p.mat === 'fresh') { next.push(p); continue; }
            const lo = clipHalf(p.v, 0, r.x[0], -1), hi = clipHalf(p.v, 0, r.x[1], 1), mid0 = clipHalf(p.v, 0, r.x[0], 1), mid = mid0 && clipHalf(mid0, 0, r.x[1], -1);
            if (lo) next.push(Object.assign({}, p, { v: lo }));
            if (mid) next.push(Object.assign({}, p, { v: mid, mat: 'fresh', part: 'fresh', plank: j }));
            if (hi) next.push(Object.assign({}, p, { v: hi }));
          }
          pieces = next;
        }
        for (const p of pieces) out.push(p);
        continue;
      }
      out.push(g);
    }
    return out;
  }

  // ---- the turn and the rest ----------------------------------------------------------------------------------------
  const turnOver = (p) => [-p[0], p[1], -p[2]];                 // half a turn about her fore-and-aft axis
  const pitchBy = (p, th) => [p[0], p[1] * Math.cos(th) - p[2] * Math.sin(th), p[1] * Math.sin(th) + p[2] * Math.cos(th)];
  const CRIB_TOP = TUNABLES.sleeper.h + TUNABLES.baulk.h;
  // the lowest z of the hull over the baulk at y (its width sampled on restSamples planes), after the turn and pitch th
  function lowOver(faces, y, th) {
    let lo = Infinity; const n = TUNABLES.restSamples, w = TUNABLES.baulk.w;
    for (let s = 0; s < n; s++) {
      const ys = y - w / 2 + w * s / (n - 1);
      for (const f of faces) {
        const v = f.v.map((p) => pitchBy(turnOver(p), th));
        for (let i = 0; i < v.length; i++) {
          const a = v[i], b = v[(i + 1) % v.length];
          if ((a[1] - ys) * (b[1] - ys) > 0) continue;
          const t = Math.abs(b[1] - a[1]) < 1e-12 ? 0 : (ys - a[1]) / (b[1] - a[1]);
          const z = a[2] + (b[2] - a[2]) * t; if (z < lo) lo = z;
        }
      }
    }
    return lo;
  }
  let REST = null;
  function rest() {
    if (REST) return REST;
    const faces = hullFaces({}), [A, B] = TUNABLES.cribs;
    const gap = (th) => lowOver(faces, A.y, th) - lowOver(faces, B.y, th);
    let lo = -10 * DEG, hi = 10 * DEG, glo = gap(lo);
    if (glo * gap(hi) > 0) throw new Error('doryKeelUpRig: no pitch within 10 deg rests her on both cribs (TUNABLES.cribs)');
    for (let i = 0; i < TUNABLES.restIterations; i++) { const m = (lo + hi) / 2, g = gap(m); if ((g > 0) === (glo > 0)) { lo = m; glo = g; } else hi = m; }
    const th = (lo + hi) / 2, lift = CRIB_TOP - lowOver(faces, A.y, th);
    let minZ = Infinity; for (const f of faces) for (const p of f.v) { const z = pitchBy(turnOver(p), th)[2] + lift; if (z < minZ) minZ = z; }
    if (minZ < TUNABLES.minClear_m) throw new Error('doryKeelUpRig: her lowest point is ' + minZ.toFixed(3) + ' m above the grass, under minClear_m ' + TUNABLES.minClear_m);
    REST = { pitchDeg: +(th / DEG).toFixed(4), lift_m: +lift.toFixed(4), cribTop_m: +CRIB_TOP.toFixed(4), lowestHull_m: +minZ.toFixed(4),
      rail: TUNABLES.cribs.map((c) => ({ crib: c.id, y: c.y, lowestRail_m: +(lowOver(faces, c.y, th) + lift).toFixed(4) })) };
    return REST;
  }
  const place = (p) => { const r = rest(), q = pitchBy(turnOver(p), r.pitchDeg * DEG); return [q[0], q[1], q[2] + r.lift_m]; };

  // ---- the posed model: the hull turned over and set down, the two cribs, the shade under her -----------------------
  function cribFaces() {
    const out = [], Bk = TUNABLES.baulk, Sl = TUNABLES.sleeper;
    for (const c of TUNABLES.cribs) {
      const cy = Math.cos(c.yawDeg * DEG), sy = Math.sin(c.yawDeg * DEG), at = (x, y) => [x * cy - y * sy, c.y + x * sy + y * cy];
      for (const s of [-1, 1]) { const q = at(s * Sl.x, 0); box(out, [q[0], q[1], Sl.h / 2], [Sl.w / 2, Sl.len / 2, Sl.h / 2], c.yawDeg, 'timber', -0.1, TUNABLES.endGrainBias); }
      box(out, [0, c.y, Sl.h + Bk.h / 2], [Bk.len / 2, Bk.w / 2, Bk.h / 2], c.yawDeg, 'timber', 0.1, TUNABLES.endGrainBias);
    }
    return out;
  }
  // her rail's footprint on the grass: the outermost rail points, both sides, stern to stem (convex enough to fill)
  function railFootprint(hull) {
    const pts = []; for (const f of hull) if (f.mat === 'trim' && f.b === 0.55) for (const p of f.v) pts.push(place(p));
    return hull2d(pts.map((p) => [p[0], p[1]]));
  }
  function hull2d(P) {   // convex hull, counter-clockwise from above
    const p = P.slice().sort((a, b) => a[0] - b[0] || a[1] - b[1]), cr = (o, a, b) => (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0]);
    const lo = [], hi = [];
    for (const q of p) { while (lo.length >= 2 && cr(lo[lo.length - 2], lo[lo.length - 1], q) <= 0) lo.pop(); lo.push(q); }
    for (let i = p.length - 1; i >= 0; i--) { const q = p[i]; while (hi.length >= 2 && cr(hi[hi.length - 2], hi[hi.length - 1], q) <= 0) hi.pop(); hi.push(q); }
    return lo.slice(0, -1).concat(hi.slice(0, -1));
  }
  const MODEL = {};
  function faceList(opts) {
    const key = 'm';
    if (!MODEL[key]) {
      const hull = hullFaces({}).map((f) => Object.assign({}, f, { v: f.v.map(place) }));
      const foot = railFootprint(hullFaces({}));
      const shade = { v: foot.map((q) => [q[0], q[1], 0]), mat: 'shade', b: 0, db: 0, part: 'shade' };
      MODEL[key] = { hull, cribs: cribFaces(), shade, foot };
    }
    const m = MODEL[key], ground = !(opts && opts.ground === false);
    return (ground ? [m.shade] : []).concat(m.cribs, m.hull).map((f) => ({ v: f.v.map((p) => p.slice()), mat: f.mat, b: f.b, db: f.db, part: f.part, plank: f.plank, lv: f.lv, ro: f.ro }));
  }

  // ---- the camera: the dory's turntable, byte for byte in its arithmetic ---------------------------------------------
  function camBasis(dir, opts) {
    const th = dir * Math.PI / 4, e = ((opts && opts.elev != null) ? opts.elev : DEFAULT_ELEV) * DEG;
    return { ct: Math.cos(th), stt: Math.sin(th), se: Math.sin(e), ce: Math.cos(e) };
  }
  function projRaw(p, B) {
    const xr = p[0] * B.ct - p[1] * B.stt, yr = p[0] * B.stt + p[1] * B.ct, zr = p[2];
    return { xr, yr, zr, x: xr * S, y: -(yr * B.se + zr * B.ce) * S, d: (yr * B.ce - zr * B.se) };
  }

  // ---- the tufts: places fixed at load from the seed, in prop-local metres on the grass ------------------------------
  function hash(i, s) { let h = (Math.imul(i + 1, 0x9e3779b1) ^ Math.imul(s, 0x85ebca77)) >>> 0; h ^= h >>> 15; h = Math.imul(h, 0x2c1b3c6d) >>> 0; h ^= h >>> 12; h = Math.imul(h, 0x297a2d39) >>> 0; h ^= h >>> 15; return (h >>> 0) / 4294967296; }
  let TUFTS = null;
  function tufts() {
    if (TUFTS) return TUFTS;
    const G = TUNABLES.grass, out = []; let n = 0;
    const add = (x, y) => { const k = n++, r = (j) => hash(k * 7 + j, G.seed), C = G.clump_px;
      const w = C.w[0] + Math.floor(r(0) * (C.w[1] - C.w[0] + 1)), h = C.h[0] + Math.floor(r(1) * (C.h[1] - C.h[0] + 1));
      out.push({ x, y, w, h, top: w > 2 ? (r(2) < 0.5 ? 0 : 1) : 0 }); };
    const Sl = TUNABLES.sleeper;
    for (const c of TUNABLES.cribs) { const cy = Math.cos(c.yawDeg * DEG), sy = Math.sin(c.yawDeg * DEG);
      for (const s of [-1, 1]) for (const e of [-1, 1]) for (let t = 0; t < G.tuftsPerCribFoot; t++) {
        const k = out.length, lx = s * Sl.x + (hash(k, G.seed + 1) - 0.5) * Sl.w * 1.4, ly = e * (Sl.len / 2 + 0.02 + hash(k, G.seed + 2) * 0.05);
        add(lx * cy - ly * sy, c.y + lx * sy + ly * cy); } }
    const m = faceList({}), hull = m.filter((f) => f.part === 'hull' || f.part === 'fresh');
    let yMin = Infinity, yMax = -Infinity; for (const f of hull) for (const p of f.v) { if (p[1] < yMin) yMin = p[1]; if (p[1] > yMax) yMax = p[1]; }
    for (const [y0, sgn] of [[yMax, 1], [yMin, -1]]) for (let t = 0; t < G.tuftsPerEnd; t++) {
      const k = out.length; add((hash(k, G.seed + 3) - 0.5) * 0.30, y0 + sgn * (0.02 + hash(k, G.seed + 4) * 0.08)); }
    const foot = MODEL.m.foot;
    for (let t = 0; t < G.tuftsAlongRail * 2; t++) {   // on the footprint's edge, nudged outward
      const k = out.length, i = Math.floor(hash(k, G.seed + 5) * foot.length), a = foot[i], b = foot[(i + 1) % foot.length], u = hash(k, G.seed + 6);
      const x = a[0] + (b[0] - a[0]) * u, y = a[1] + (b[1] - a[1]) * u, ox = Math.sign(x) || 1;
      add(x + ox * (0.02 + hash(k, G.seed + 7) * 0.05), y); }
    TUFTS = out; return out;
  }

  // a clump's pixels relative to its foot pixel: the bottom row w wide, the rows above it w - 1 wide (never under 2)
  function clumpPixels(t) { const px = [], up = Math.max(2, t.w - 1);
    for (let k = 0; k < t.h; k++) { const wk = k === 0 ? t.w : up, x0 = k === 0 ? 0 : t.top; for (let i = 0; i < wk; i++) px.push([x0 + i, -k]); }
    return px; }

  // ---- the painter: flat bands (no dither), z-buffered, depth-edge darkening, lone-pixel clean-up, optional KEY ring --
  function cellExtents() {
    const pts = []; for (const f of faceList({})) for (const p of f.v) pts.push(p);
    let x0 = Infinity, x1 = -Infinity, y0 = Infinity, y1 = -Infinity;
    const grow = (x, y) => { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; };
    for (let d = 0; d < DIRS; d++) { const B = camBasis(d);
      for (const p of pts) { const q = projRaw(p, B); grow(q.x, q.y); }
      for (const t of tufts()) { const q = projRaw([t.x, t.y, 0], B); grow(q.x - 1, q.y + 1); grow(q.x + t.w + 1, q.y - t.h - 1); } }
    const pad = TUNABLES.pad_px, half = Math.ceil(Math.max(-x0, x1)) + pad, up = Math.ceil(-y0) + pad, down = Math.ceil(y1) + pad;
    return { W: 2 * half, H: up + down, cx: half, cy: up };
  }
  const CELL = cellExtents(), W = CELL.W, H = CELL.H, cx = CELL.cx, cy = CELL.cy;
  function shadeOf(n, se, ce) { return n[0] * LN[0] + (n[1] * se + n[2] * ce) * LN[1] + (-n[1] * ce + n[2] * se) * LN[2]; }
  function normal(a, b, c) {
    const ux = b.xr - a.xr, uy = b.yr - a.yr, uz = b.zr - a.zr, vx = c.xr - a.xr, vy = c.yr - a.yr, vz = c.zr - a.zr;
    const nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx, m = Math.hypot(nx, ny, nz) || 1; return [nx / m, ny / m, nz / m];
  }
  function paint(dir, opts) { opts = opts || {}; return paintFaces(faceList(opts), dir, opts, { W, H, cx, cy }, opts.ground !== false); }
  // paintFaces(faces, dir, opts, cell, tuftsOn): the painter on any face list and cell. The checker paints the dory's
  // own faces, not turned over, in the dory's cell through it and compares the cover with DoryIso.render's.
  function paintFaces(faces, dir, opts, cellIn, tuftsOn) {
    opts = opts || {};
    const W = cellIn.W, H = cellIn.H, cx = cellIn.cx, cy = cellIn.cy;
    const B = camBasis(dir, opts), MAT = matsFor(opts).MATS, RIDX = {};
    for (const k of Object.keys(MAT)) MAT[k].ramp.forEach((c, i) => { if (!RIDX[c]) RIDX[c] = { r: MAT[k].ramp, i }; });
    const N = W * H, zbuf = new Float32Array(N).fill(Infinity), col = new Array(N).fill(null), dep = new Float32Array(N);
    for (const f of faces) {
      const rv = f.v.map((p) => { const q = projRaw(p, B); return { xr: q.xr, yr: q.yr, zr: q.zr, sx: cx + q.x, sy: cy + q.y, d: q.d }; });
      let n = normal(rv[0], rv[1], rv[2]), sh = shadeOf(n, B.se, B.ce);
      if (sh < 0 && (f.b || 0) <= -1) sh = shadeOf([-n[0], -n[1], -n[2]], B.se, B.ce) * 0.9;   // the dory's two-sided rule
      const M = MAT[f.mat] || MAT.paint, ramp = M.ramp, rl = ramp.length - 1;
      const fidx = sh * GAIN * (M.gain || 1) + (M.bias != null ? M.bias : BIAS) + (f.b || 0);
      const base = Math.floor(fidx), idx0 = M.idx != null ? M.idx : base + (fidx - base > 0.5 ? 1 : 0) + (M.off || 0);   // the dory's half step
      let ci = idx0 < 0 ? 0 : idx0 > rl ? rl : idx0; while (ci < rl && lum(ramp[ci]) < TUNABLES.minLum) ci++;
      const c = ramp[ci];
      for (let t = 1; t + 1 < rv.length; t++) tri(rv[0], rv[t], rv[t + 1], c, f.db || 0);
    }
    function tri(a, b, c, colr, db) {
      const minX = Math.max(0, Math.floor(Math.min(a.sx, b.sx, c.sx))), maxX = Math.min(W - 1, Math.ceil(Math.max(a.sx, b.sx, c.sx)));
      const minY = Math.max(0, Math.floor(Math.min(a.sy, b.sy, c.sy))), maxY = Math.min(H - 1, Math.ceil(Math.max(a.sy, b.sy, c.sy)));
      const area = (b.sx - a.sx) * (c.sy - a.sy) - (c.sx - a.sx) * (b.sy - a.sy); if (Math.abs(area) < 1e-6) return;
      for (let y = minY; y <= maxY; y++) for (let x = minX; x <= maxX; x++) {
        const px = x + 0.5, py = y + 0.5;
        const w0 = ((b.sx - px) * (c.sy - py) - (c.sx - px) * (b.sy - py)) / area, w1 = ((c.sx - px) * (a.sy - py) - (a.sx - px) * (c.sy - py)) / area, w2 = 1 - w0 - w1;
        if (w0 < -0.001 || w1 < -0.001 || w2 < -0.001) continue;
        const d = w0 * a.d + w1 * b.d + w2 * c.d, i = y * W + x;
        if (d - db < zbuf[i]) { zbuf[i] = d - db; dep[i] = d; col[i] = colr; }
      }
    }
    const out = col.slice(), E = TUNABLES.edge;
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {   // depth-edge darkening: the farther side of a big step, one band down
      const i = y * W + x; if (!col[i]) continue;
      for (const [dx, dy] of [[1, 0], [0, 1]]) { const nx = x + dx, ny = y + dy; if (nx >= W || ny >= H) continue; const j = ny * W + nx; if (!col[j]) continue;
        if (Math.abs(dep[i] - dep[j]) > E.depth_m) { const far = dep[i] > dep[j] ? i : j, e = RIDX[col[far]];
          if (e && e.i >= E.steps) { const c = e.r[e.i - E.steps]; if (lum(c) >= TUNABLES.minLum) out[far] = c; } } }
    }
    if (tuftsOn) for (const t of tufts()) {        // the tufts: one flat clump each, drawn whole through the depth test or not at all
      const q = projRaw([t.x, t.y, 0], B), x0 = Math.round(cx + q.x - 0.5), y0 = Math.round(cy + q.y - 0.5), d = q.d - 0.02, px = clumpPixels(t);
      if (px.every(([u, v]) => { const x = x0 + u, y = y0 + v; return x >= 0 && y >= 0 && x < W && y < H && d < zbuf[y * W + x]; }))
        for (const [u, v] of px) { const i = (y0 + v) * W + x0 + u; zbuf[i] = d; out[i] = GRASS[TUNABLES.grass.clumpIdx]; }
    }
    if (opts.despeckle !== false) despeckle(out, W, H);   // {despeckle:false}: the checker's view of the edge pass alone
    const ring = opts.outline != null ? !!opts.outline : KEYLINE_DEFAULT;
    if (ring) { const filled = out.slice(); for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (filled[i]) continue;
      for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const nx = x + dx, ny = y + dy; if (nx >= 0 && nx < W && ny >= 0 && ny < H && filled[ny * W + nx]) { out[i] = KEY; break; } } } }
    return out;
  }
  function lum(c) { return 0.2126 * parseInt(c.slice(1, 3), 16) + 0.7152 * parseInt(c.slice(3, 5), 16) + 0.0722 * parseInt(c.slice(5, 7), 16); }
  // despeckle(out, W, H): a pixel with no 8-neighbour of its own colour takes the colour most of its 8 neighbours carry
  // (ties: the 4-neighbours' count, then the first in N, E, S, W order), in place in raster order. Transparent pixels
  // stay transparent and are never copied in; a painted pixel with no painted 8-neighbour is cleared. Runs after the edge pass and the tufts, before
  // the optional ring. Repeats until a pass changes nothing (at most TUNABLES.despeckle.passes).
  function despeckle(out, W, H) {
    const N4 = [[0, -1], [1, 0], [0, 1], [-1, 0]], N8 = N4.concat([[1, -1], [1, 1], [-1, 1], [-1, -1]]);
    for (let pass = 0; pass < TUNABLES.despeckle.passes; pass++) {
      const src = out; let changed = 0;   // in place, in raster order: a pixel sees the ones already cleaned
      for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
        const i = y * W + x, c = src[i]; if (!c) continue;
        const count = {}, count4 = {}, order = []; let same = false;
        for (let k = 0; k < 8; k++) { const nx = x + N8[k][0], ny = y + N8[k][1]; if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
          const q = src[ny * W + nx]; if (!q) continue; if (q === c) { same = true; break; }
          if (!(q in count)) { count[q] = 0; count4[q] = 0; order.push(q); } count[q]++; if (k < 4) count4[q]++; }
        if (same) continue;
        if (!order.length) { out[i] = null; changed++; continue; }   // a speck with no painted neighbour: cleared
        let best = order[0]; for (const q of order) if (count[q] > count[best] || (count[q] === count[best] && count4[q] > count4[best])) best = q;
        out[i] = best; changed++;
      }
      if (!changed) break;
    }
    return out;
  }
  function toRGBA(out) {
    const rgba = new Uint8ClampedArray(out.length * 4);
    for (let i = 0; i < out.length; i++) { const c = out[i]; if (!c) continue; rgba[i * 4] = parseInt(c.slice(1, 3), 16); rgba[i * 4 + 1] = parseInt(c.slice(3, 5), 16); rgba[i * 4 + 2] = parseInt(c.slice(5, 7), 16); rgba[i * 4 + 3] = 255; }
    return rgba;
  }
  function render(dir, opts) { opts = (typeof opts === 'number') ? { elev: opts } : (opts || {}); return toRGBA(paint(((dir % DIRS) + DIRS) % DIRS, opts)); }
  function renderCell(dir, opts) { return { rgba: render(dir, opts), W, H, pivot: { x: cx, y: cy }, dir, facing: facings()[((dir % DIRS) + DIRS) % DIRS] }; }
  function project(p, dir, opts) { const q = projRaw(p, camBasis(dir, opts)); return { x: cx + q.x, y: cy + q.y, d: q.d }; }

  // ---- facings, anchors, footprint, the sidecar ---------------------------------------------------------------------
  function facings() {   // measured: where her bow (+y) points on the ground at each dir
    const out = []; for (let d = 0; d < DIRS; d++) { const B = camBasis(d), wx = 0 * B.ct - 1 * B.stt, wy = 0 * B.stt + 1 * B.ct, deg = ((Math.atan2(wx, wy) / DEG) % 360 + 360) % 360;
      const name = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'][Math.round(deg / 45) % 8];
      out.push({ dir: d, label: ORDER[d], bowFaces: name, bowBearingDeg: +deg.toFixed(3) }); }
    return out;
  }
  function anchors(dir, opts) {
    const r = rest(), P = (p) => { const q = project(p, dir, opts); return [+q.x.toFixed(1), +q.y.toFixed(1)]; };
    const m = faceList({ ground: false }), hull = m.filter((f) => f.part === 'hull' || f.part === 'fresh');
    let stem = null, stern = null; for (const f of hull) for (const p of f.v) { if (!stem || p[1] > stem[1]) stem = p; if (!stern || p[1] < stern[1]) stern = p; }
    return { dir, pivot: [cx, cy], cribs: TUNABLES.cribs.map((c) => ({ id: c.id, top: P([0, c.y, r.cribTop_m]) })), stemHead: P(stem), transom: P(stern), keelMid: P(place([0, 0, 0])) };
  }
  function footprint() { faceList({}); const foot = MODEL.m.foot, Bk = TUNABLES.baulk, pts = foot.slice();
    for (const c of TUNABLES.cribs) { const cy2 = Math.cos(c.yawDeg * DEG), sy = Math.sin(c.yawDeg * DEG);
      for (const sx of [-1, 1]) for (const sy2 of [-1, 1]) { const x = sx * Bk.len / 2, y = sy2 * Bk.w / 2; pts.push([x * cy2 - y * sy, c.y + x * sy + y * cy2]); } }
    return hull2d(pts).map((p) => [+p[0].toFixed(3), +p[1].toFixed(3)]); }
  function gameplay() {
    const r = rest(), m = faceList({ ground: false });
    let x0 = Infinity, x1 = -Infinity, y0 = Infinity, y1 = -Infinity, z1 = 0;
    for (const f of m) for (const p of f.v) { x0 = Math.min(x0, p[0]); x1 = Math.max(x1, p[0]); y0 = Math.min(y0, p[1]); y1 = Math.max(y1, p[1]); z1 = Math.max(z1, p[2]); }
    const fresh = m.filter((f) => f.part === 'fresh').length;
    return {
      schema: 'hidden-harbours/dory-keel-up@1', generatedBy: 'DoryKeelUpIso ' + VERSION, key: KEY_NAME, id: ID, name: NAME, defType: DEF_TYPE, scene: SCENE,
      sourceRig: { file: 'doryIsoRig.js', global: 'DoryIso', hull: DORY.id, build: 'oars', scheme: matsFor({}).scheme },
      units: 'metres, the prop\'s own frame: +x right, +y her bow, +z up from the grass; the origin is amidships on the centreline, on the grass (the pivot)',
      bounds: { x: [+x0.toFixed(3), +x1.toFixed(3)], y: [+y0.toFixed(3), +y1.toFixed(3)], z: [0, +z1.toFixed(3)] },
      layer: 'raised', walk: 'behind', mount: 'ground',
      colliders: [{ type: 'polygon', blocks: 'walk', pts: footprint() }],
      rest: r, repair: { freshFaces: fresh, planks: TUNABLES.fresh.map((p) => Object.assign({}, p)) },
      cell: { w: W, h: H, pivot: [cx, cy], px_per_m: PX, elev_deg: DEFAULT_ELEV, dirs: DIRS, order: ORDER, convention: 'CounterClockwise', bake: 'ccw = TRUE, as the dory' },
      facings: facings(), anchors: anchors(4), look: { dither: false, keyline: KEYLINE_DEFAULT, outlineArm: '{outline:true}', bands: 'flat, dith 0 on every material', groundDressing: 'shade + tufts, sprite only; opts.ground === false drops them' },
      tunables: JSON.parse(JSON.stringify(TUNABLES)),
      notes: 'A yard prop by the Whelps cottage. Not walked on, not interacted with; she is the dory the player owns, turned over to dry and be mended.',
    };
  }

  const F = faceList({});
  const API = { VERSION, id: ID, key: KEY_NAME, name: NAME, scene: SCENE, W, H, PX, DIRS, pivot: { x: cx, y: cy }, defaultElev: DEFAULT_ELEV, order: ORDER,
    CONVENTION: 'CounterClockwise', KEYLINE_DEFAULT, KEY, TUNABLES, F, MATS: matsFor({}).MATS, GAIN, BIAS, LN, RAMPS: { FRESH, TIMBER, GRASS },
    matsFor, faceList, rest, render, renderCell, paintFaces, toRGBA, project, facings, anchors, footprint, gameplay, tufts,
    cell: { W, H, pivot: { x: cx, y: cy }, PX, defaultElev: DEFAULT_ELEV } };
  root.DoryKeelUpIso = API;
  if (typeof module !== 'undefined' && module.exports) module.exports = API;
})(typeof globalThis !== 'undefined' ? globalThis : this);

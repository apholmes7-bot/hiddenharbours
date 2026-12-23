/* SEA LIFE, CRUSTACEANS: loads last, after crustaceanRig2.js and coastSpeciesRig.js, and stands in front of
   Crustacean2.render for the lobster, the rock crab ('crab') and the green crab ('greencrab').

     Crustacean2.render(kind, opts)    64 x 64 RGBA, as before.  opts: dir 0 to 7 clockwise from north, pose, frame,
                                       cooked (lobster: today's red one, drawn by the old rig, untouched), water (cooled, for
                                       under the sea), spoil 0 to 1, ang (radians: a lay turned to the nearest of eight ways)
     poses   walk 4, rear, defend, rest 2, feed 4, lay 4, crawl 6, held 2; lobster also flip 4; crabs also sidle 4, burrow 4
     Any other kind throws, and so does a pose that no animal has (a crab asked for the lobster's flip walks, as before).  scale is taken and not used: small and big sizes come in a later pass.
     Crustacean2.heldFaces(kind)       the mesh in the hand (see held())
     Crustacean2.deckSheet(kind)       eight cells of 48 x 48: crawl 0 to 5, rear, defend
   What was copied: nothing of the old rig's drawing.  Its numbers kept (commit e8646a78): the cell, the pivots, SIZES, the
   frame times.  Changed in MOTION: a crab walks forward at 0.075 m/s (0.05 before) so that its feet do not slide;
   the green crab, whose legs reach one pixel and not two, sidles at 0.085 m/s where the rock crab does 0.16. */
(function (root) {
  'use strict';
  const C = root.Crustacean2, P = root.CrustPixels, B = root.CrustBodies, D = root.PixelDraw, K = root.SeaLifeColours;
  if (!C || !P || !B || !D || !K) throw new Error('seaLifeCrust: load crustaceanRig2, seaLifeColours, crustBodies, pixelDraw and crustPixels first');
  const W = C.W, H = C.H, KINDS = ['lobster', 'crab', 'greencrab'], CELL = 48;
  const COMMON = { walk: { n: 4, ms: 140 }, rear: { n: 1, ms: 400 }, defend: { n: 1, ms: 400 }, held: { n: 2, ms: 420 }, rest: { n: 2, ms: 900 }, feed: { n: 4, ms: 200 }, lay: { n: 4, ms: 0 }, crawl: { n: 6, ms: 125 } };
  const POSES = { lobster: Object.assign({ flip: { n: 4, ms: 70 } }, COMMON), crab: Object.assign({ sidle: { n: 4, ms: 120 }, burrow: { n: 4, ms: 160 } }, COMMON) };
  POSES.greencrab = POSES.crab;
  const LAY = [1, 3, 5, 6];                                        // the four ways of lying: NE, SE, SW, W
  const HPIV = { lobster: C.hpivot.lobster, crab: C.hpivot.crab, greencrab: C.hpivot.crab };
  const old = { render: C.render, renderPlate: C.renderPlate };

  const ramp = (kind, part, water) => { const c = K.CARD[kind], r = water ? c.water : c.ramps, m = water ? c.waterMarks : c.marks;
    return part === 'patch' ? [m.patch, m.patch, m.patch, m.patch, m.patch] : part.startsWith('claw') || part === 'arm' ? r.claw : part === 'leg' ? r.leg : part === 'feeler' ? r.feeler : r.shell; };
  // the placed pixels in colours, on a w x h picture whose pivot is at cx, cy; parts comes back for the checks
  function colours(kind, state, frame, dir, o) {
    const px = P.draw(kind, state, frame, dir), c = new Array(o.w * o.h).fill(null), parts = new Array(o.w * o.h).fill(null);
    for (const [k, v] of px) { const [x, y] = k.split(',').map(Number), X = o.cx + x, Y = o.cy + y; if (X < 0 || Y < 0 || X >= o.w || Y >= o.h) throw new Error(`${kind} ${state}: outside its cell`);
      c[Y * o.w + X] = ramp(kind, v.part, o.water)[v.t]; parts[Y * o.w + X] = v.part; }
    return { c: D.tidy(c, o.w, o.h), parts };
  }

  // ---- in the hand ---------------------------------------------------------------------------------------------------
  /* held(kind, frame): the body gripped by the back shell, the grip at 0,0,0, metres, +y forward, +x its right, z up.
     faces { v: four points (a triangle repeats its last), n: outward, mat, off: tone offset, edge: depth in metres at
     which one face darkens another }; mats: five tones; eyes: points.  tone = round(light x 3 + 2.7 + off), 0 to 4. */
  const EDGE = 0.03;
  function held(kind, frame) {
    const b = B.build(kind, 'held', frame || 0), g = b.grip, mv = (p) => p.map((v, i) => +(v - g[i]).toFixed(5)), R = K.CARD[kind].ramps, m = K.CARD[kind].marks;
    const mats = { SHELL: R.shell, CLAW: R.claw, LEG: R.leg }; if (kind === 'lobster') mats.FEEL = R.feeler; else if (m.patch) mats.PATCH = [R.shell[1], m.patch, m.patch, m.patch, m.patch];
    const faces = b.F.map((f) => { const v = f.v.map(mv); return { v, n: B.normal(v).map((x) => +x.toFixed(4)), mat: f.mat, off: f.off, edge: EDGE, part: f.part }; });
    if (mats.PATCH) { const f = faces.filter((q) => q.part === 'shell' && q.n[2] > 0.9 && q.off === 0)[1]; if (f) for (const q of faces) if (q === f || (q.part === 'shell' && q.off === 0 && q.v[0][0] < 0 && q.v[2][0] <= 0 && q.n[1] > 0.3)) q.mat = 'PATCH'; }
    return { kind, grip: [0, 0, 0], units: 'metres', faces, mats, eyes: b.eyes.map(mv), eye: m.eye, gain: D.GAIN, bias: D.BIAS, light: D.LIGHT, legs: b.legs.map((l) => ({ a: mv(l.a), k: mv(l.k), f: mv(l.f) })), feelers: b.feelers.map((q) => q.map(mv)) };
  }
  function heldPicture(kind, frame, dir, o) {
    const h = held(kind, frame), w = o.w, n = o.w * o.h, S = { lobster: 0.46, crab: 0.42, greencrab: 0.22 }[kind], F = h.faces.map((f) => ({ v: f.v, mat: f.mat, part: f.part, off: f.off, db: 0 }));
    const px = D.faces(F, { w: o.w, h: o.h, cx: o.cx, cy: o.cy, dir, skip: { leg: 1, feeler: 1 }, cover: S }), c = new Array(n).fill(null), parts = new Array(n).fill(null), cam = D.camera(dir);
    const at = (p) => D.project(p, cam, o.cx, o.cy), put = (x, y, v, part) => { if (x < 0 || y < 0 || x >= o.w || y >= o.h || px[y * w + x] || c[y * w + x]) return; c[y * w + x] = v; parts[y * w + x] = part; };
    for (const l of h.legs.filter((_, i) => (kind === 'lobster' ? i % 2 === 0 : kind === 'crab' ? i % 4 !== 2 : i % 4 === 1))) D.line([at(l.a), at(l.k), at(l.f)], (x, y) => put(x, y, h.mats.LEG[kind === 'greencrab' ? 2 : 1], 'leg'));
    for (const q of h.feelers) { const l = []; D.line(q.map(at), (x, y) => l.push([x, y])); D.thin(l).filter(([x, y]) => !px[y * w + x]).slice(0, 4).forEach(([x, y]) => put(x, y, h.mats.FEEL[0], 'feeler')); }
    for (let i = 0; i < n; i++) if (px[i]) { const p = px[i]; c[i] = h.mats[p.mat === 'PATCH' ? 'SHELL' : p.mat][p.mat === 'PATCH' ? 3 : Math.max(1, Math.min(3, Math.round(p.tone + (kind === 'greencrab' ? (p.part === 'shell' ? 1.2 : 0.9) : 0))))]; parts[i] = p.part; }
    return { c: D.tidy(c, o.w, o.h), parts };
  }

  function rgba(c, w, h, o) { const out = new Uint8ClampedArray(w * h * 4), sp = Math.max(0, Math.min(1, o.spoil || 0)), m = sp * (0.40 + sp * 0.154), SP = [125, 154, 70];
    for (let i = 0; i < w * h; i++) { if (!c[i]) continue; const q = K.rgb(c[i]); for (let k = 0; k < 3; k++) out[i * 4 + k] = Math.round(q[k] * (1 - m) + SP[k] * m); out[i * 4 + 3] = o.water ? K.WATER.alpha : 255; }
    return out; }
  function paint(kind, opts) {
    const o = opts || {}, pose = POSES[kind][o.pose] || !(o.pose in C.POSES) ? o.pose || 'walk' : 'walk', T = POSES[kind][pose]; if (!T) throw new Error(`Crustacean2.render: ${kind} has no pose '${pose}'`);
    const f = (((o.frame || 0) % T.n) + T.n) % T.n, water = !!o.water || o.waterZ != null; let dir = (((o.dir || 0) % 8) + 8) % 8;
    if (pose === 'held') return heldPicture(kind, f, dir, { w: W, h: H, cx: HPIV[kind].x, cy: HPIV[kind].y });
    if (o.ang != null) return colours(kind, 'lay', 0, (dir + Math.round(o.ang / (Math.PI / 4))) % 8, { w: W, h: H, cx: C.pivot.x, cy: C.pivot.y, water });
    if (pose === 'lay') dir = LAY[f];
    return colours(kind, pose, f, dir, { w: W, h: H, cx: C.pivot.x, cy: C.pivot.y, water });
  }
  function render(kind, opts) {
    if (KINDS.indexOf(kind) < 0) throw new Error(`Crustacean2.render: no animal '${kind}'`);
    if (kind === 'lobster' && opts && opts.cooked) return old.render(kind, opts);
    const o = opts || {}; return rgba(paint(kind, o).c, W, H, { spoil: o.spoil, water: !!o.water || o.waterZ != null });
  }
  // the pot deck: the lobster with its head to the left, the crabs facing the camera
  const DECK = [['crawl', 0], ['crawl', 1], ['crawl', 2], ['crawl', 3], ['crawl', 4], ['crawl', 5], ['rear', 0], ['defend', 0]];
  function deckSheet(kind) { if (KINDS.indexOf(kind) < 0) throw new Error(`deckSheet: no animal '${kind}'`);
    const w = CELL * DECK.length, out = new Uint8ClampedArray(w * CELL * 4), parts = [];
    DECK.forEach(([pose, f], k) => { const r = colours(kind, pose, f, kind === 'lobster' ? 6 : 4, { w: CELL, h: CELL, cx: CELL / 2, cy: CELL / 2 + 1 }), a = rgba(r.c, CELL, CELL, {}); parts.push(r.parts);
      for (let y = 0; y < CELL; y++) out.set(a.subarray(y * CELL * 4, (y + 1) * CELL * 4), (y * w + k * CELL) * 4); });
    return { W: w, H: CELL, rgba: out, poses: DECK, parts }; }

  Object.assign(C, { render, heldFaces: (kind) => { if (KINDS.indexOf(kind) < 0) throw new Error(`heldFaces: no animal '${kind}'`); return held(kind, 0); }, deckSheet, paintParts: paint, LAY });
  C.KINDS = KINDS.slice(); C.POSES = Object.assign({}, POSES.lobster, POSES.crab); delete C.POSES.lay; delete C.POSES.crawl; C.posesOf = (k) => Object.keys(POSES[k]);
  C.hpivot = HPIV;
  C.MOTION.lobster.rest = C.MOTION.lobster.feed = { v: 0 }; C.MOTION.crab.walk = { v: 0.075 }; C.MOTION.greencrab = Object.assign({}, C.MOTION.crab, { sidle: { v: 0.085, axis: 'x' } });
  root.SeaLifeCrust = { old, KINDS, POSES, LAY, DECK, CELL };
})(typeof globalThis !== 'undefined' ? globalThis : this);

/* RIG 12 ADD-ON: CLOSING UP, CARRYING THE STREET DISPLAY IN (globalThis.CharacterIso13.CLOSING).

   WHAT IT IS. Five clips for the storekeeper bringing the street display in at closing: pick a small crate or stand up off the
   ground with both hands, stand with it, step off, carry it in a walk loop, and set it down. The held piece is one generic two-hand
   slot, a fixed 0.50 m between the two end grips, so one prop size fits every body: the potato crate, the bucket stand and the buoy
   rack are each made to that slot (pins.work below, and the index's slot). Made for the storekeeper (rig 12, body packer) and any
   grown body.

   WHY NOT RIG 12'S OWN CARRY. Rig 12's two-hand carry (twoHandLift, twoHandIdle, twoHandStart, twoHandWalk, twoHandSet) grips the
   load's sides 0.170 m out from the chest, times the body's width: the span changes with the body (0.24 to 0.39 m) and is far under
   0.5 m. Those clips are baked into the villagers already and are not changed. These clips take rig 12's carry for the body (its
   gait, its stand, its first step, its crouch) and put the palms on the fixed slot instead.

   LOAD ORDER. characterIsoRig13.js, THEN this file, THEN characterIsoRig13.poses.js. Like the tavern add-on it wraps
   CharacterIso13.definePoses, so the pose library's POSES and POST tables gain these clips when it registers (nothing in them is
   changed or removed); loaded after the poses it refuses (a thrown error) rather than half-install. It needs no other add-on.

   THE SLOT (pins.work on every frame, the rig 12 load layer's shape, grip 'ends'):
     gripL, gripR  the two end grips (figure frame: x right, y ahead, z up, metres): the solved palms while he holds the piece, else
                   where it rests on the ground (restL, restR).
     mid, span_m, up   the grips' middle, their distance (0.50 m held), the piece's up ([0, 0, 1]: it is carried level).
     slot          the slot as made: span, ahead, the hold height (the body's own hip height), the ground grips' height and ahead.
     want          each palm's target this frame; miss_m: each palm's distance from it on a frame the hand is on the piece.
     contact       { L, R }: null, or { on: 'load', at } while that palm is on the piece.
     holding, hold, phase, progress   as rig 12's load layer.
   Held, the grips are square to the carrier (both at the same y and z, x = mid +- span / 2) and level; the middle rides with his
   chest (it bobs with the walk) at hip height, TUNABLES.slot.ahead in front of the pivot at the stand.

   THE CLIPS. CLIPS below. Every clip is mount 'load' (the piece rides between work.gripL and work.gripR, as rig 12's carry).
   displayLift starts on idle f0 and ends on displayIdle f0; displaySet the reverse; displayStart runs from displayIdle f0 to
   displayCarryWalk f0. displayCarryWalk is rig 12's walk gait (8 x 110 ms), displayIdle rig 12's stand (6 x 170 ms).

   BODIES. Every grown body; TUNABLES.notFor leaves children out (the reason is there). fits(clip, build) says which.

   EXPORTS (append-only): CharacterIso13.CLOSING = { VERSION, of, CLIPS, clips, TUNABLES, fits(clip, build), slotOf(build) }.
   No number below is used anywhere but through TUNABLES. */
(function (root) {
  'use strict';
  const C = root.CharacterIso13;
  if (!C) throw new Error('characterIsoRig13.closing.js: load characterIsoRig13.js first');
  if (C.posesLoaded) throw new Error('characterIsoRig13.closing.js: load it BEFORE characterIsoRig13.poses.js (rig, then closing, then poses)');
  if (!/^13\./.test(C.revision)) throw new Error('characterIsoRig13.closing.js: written for rig 12, found ' + C.revision);
  if (C.CLOSING) return;
  const VERSION = '1.0.0', OF = 'characterIsoRig13 ' + C.revision;

  /* ---- every number the clips are made from (metres, degrees). The slot is metres and does not scale with the body. ---- */
  const TUNABLES = {
    /* the slot: the end grips' distance; how far ahead of the pivot the grips' middle is held at the stand (its height is the body's
       own hip height, the hip joints' height D.hipZ); on the ground, the grips' height and how far ahead of the pivot they rest */
    slot: { span: 0.50, ahead: 0.30, groundZ: 0.26, groundAhead: 0.40, up: [0, 0, 1] },
    /* the hold: the chest's lean back for the weight (rig 12's HOLD2.leanBack) and the elbow pole (chest frame, x out), wider than rig
       12's carry so the forearms open out to the wide grips */
    hold: { leanBack: 2, el: [0.55, -0.80, -0.25] },
    /* the crouch to the ground (rig 12's HOLD2.crouch, read back): sink and back per unit leg, the pelvis tilt, spine and chest lean,
       the neck lifting the face, the chin down */
    crouch: { sink: 0.22, back: 0.05, tilt: 10, lean: 24, chest: 8, neck: 10, chin: 6 },
    /* a grip below the arm's reach is made by bending further, as rig 12's reachDown: up to `lean` degrees (spine 0.6, chest 0.4 of
       it, the head 0.3 back), then the pelvis down up to `drop` per unit leg; the arm kept `margin` short of straight */
    reachDown: { lean: 34, drop: 0.26, margin: 0.006, spine: 0.6, chest: 0.4, head: 0.3 },
    /* a palm in transit is kept this far inside the arm's reach */
    inReach: 0.004,
    /* the pick-up's clock (shares of the clip, rig 12's twoHandLift): the crouch in and out, the hands to the grips, the hands on, the
       rise with the piece */
    lift: { crouch: [0, 0.40], stand: [0.52, 1], reach: [0.04, 0.40], hold: 0.46, rise: [0.50, 1], phases: { reach: 0.40, grip: 0.50, lift: 0.90 }, effort: [0.05, 0.8] },
    /* the set-down's clock (rig 12's twoHandSet): the crouch in and out, the piece down, the hands off, the hands home */
    set: { crouch: [0, 0.48], stand: [0.60, 1], down: [0, 0.46], hold: 0.52, home: [0.56, 1], split: 0.54, phases: { lower: 0.46, release: 0.56 } },
    /* the elbow pole of an arm hanging at idle (rig 12's hangEl) */
    hang: [0.12, -1, -0.1],
    /* the ages a clip is not made for, and why */
    notFor: { grown: { ages: ['child'], why: 'a child\'s arms (0.48 m) do not reach the 0.50 m slot: in the carry walk the palms fall up to 58 mm short of the grips (the boy and the girl, measured), and the piece would ride on the knees; a child needs a smaller slot of its own' } },
  };

  /* ---- the clip table ---- */
  const CLIPS = {
    displayLift:      { frames: 16, ms: 80,  oneShot: true, base: 'stand', from: 'twoHandLift', ends: ['idle f0', 'displayIdle f0'], notFor: 'grown' },
    displayIdle:      { frames: 6,  ms: 170, base: 'stand', from: 'twoHandIdle', notFor: 'grown' },
    displayStart:     { frames: 5,  ms: 90,  oneShot: true, base: 'stand', from: 'twoHandStart', ends: ['displayIdle f0', 'displayCarryWalk f0'], notFor: 'grown' },
    displayCarryWalk: { frames: 8,  ms: 110, base: 'stand', from: 'twoHandWalk', notFor: 'grown' },
    displaySet:       { frames: 16, ms: 80,  oneShot: true, base: 'stand', from: 'twoHandSet', ends: ['displayIdle f0', 'idle f0'], notFor: 'grown' },
  };
  const CLIP_NAMES = Object.keys(CLIPS);
  const fits = (clip, build) => { const c = CLIPS[clip]; if (!c) throw new Error('characterIsoRig13.closing.js: no clip ' + clip); if (!c.notFor) return true;
    const B = C.buildOf(build), age = B.b && B.b.age; return TUNABLES.notFor[c.notFor].ages.indexOf(age) < 0; };

  // ---- install: the names in the rig's tables now (frames and ms from rig 12's own carry clips), the poses when the library registers ----
  for (const n of CLIP_NAMES) { if (C.ANIMS[n]) throw new Error('characterIsoRig13.closing.js: rig 12 already has ' + n);
    const c = CLIPS[n], a = C.ANIMS[c.from];
    if (!a || a.frames !== c.frames || a.ms !== c.ms || !!a.oneShot !== !!c.oneShot) throw new Error('characterIsoRig13.closing.js: ' + n + ' no longer matches rig 12\'s ' + c.from);
    C.ANIMS[n] = c.oneShot ? { frames: c.frames, ms: c.ms, oneShot: true } : { frames: c.frames, ms: c.ms }; C.ANIM_MOUNT[n] = 'load'; }
  let L = null, BASE = null;
  const define = C.definePoses;
  C.definePoses = function (fn) {
    return define.call(C, function (lib) {
      const out = fn(lib); L = lib; BASE = out.POSES;
      for (const b of ['idle'].concat(CLIP_NAMES.map((n) => CLIPS[n].from))) if (!BASE[b]) throw new Error('characterIsoRig13.closing.js: the pose library has no ' + b);
      out.POST = out.POST || {};
      for (const n of CLIP_NAMES) {
        if (out.POSES[n] || out.POST[n]) throw new Error('characterIsoRig13.closing.js: the pose library already has ' + n);
        out.POSES[n] = (u, I, K) => POSE[n](u, I, K); out.POST[n] = post;
      }
      return out;
    });
  };

  // ---- small maths ----
  const add = (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]], sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
  const mulv = (a, s) => [a[0] * s, a[1] * s, a[2] * s], len = (a) => Math.hypot(a[0], a[1], a[2]);
  const lerp3 = (a, b, t) => [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t];
  const clamp01 = (x) => Math.max(0, Math.min(1, x)), sm = (x) => { x = clamp01(x); return x * x * (3 - 2 * x); };
  const seg = (t, a, b) => sm((t - a) / (b - a)), r4 = (v) => v.map((x) => +x.toFixed(4)), G = (s) => s === 'L' ? -1 : 1;
  const tOf = (u, K) => { const n = C.ANIMS[K.anim].frames; return clamp01(u * n / Math.max(1, n - 1)); };

  // ---- the body as the solver will see it (the elder's stoop is added after the pose, so a reach worked out here adds it too) ----
  const stooped = (I, K) => { const so = K.stoop || 0; if (!so) return I; const o = {};
    for (const k of ['pelvis', 'spine', 'chest', 'neck', 'head']) o[k] = Object.assign({}, I[k]);
    o.spine.pitch = (o.spine.pitch || 0) + so * 0.5; o.chest.pitch = (o.chest.pitch || 0) + so * 0.5; return o; };
  const chestW = (I, K) => L.bodyOf(stooped(I, K), K.B).Wc;
  const shoulderOf = (I, K, s) => { const sk = K.B.sk; return L.fkp(chestW(I, K), sk.rest[sk.ix['shoulder_' + s]]); };
  const armLen = (K) => K.D.upper + K.D.fore + K.D.palmLen;
  function inReach(I, K, s, w) { const sh = shoulderOf(I, K, s), arm = armLen(K) - TUNABLES.inReach, d = sub(w, sh), dl = len(d);
    return dl > arm ? add(sh, mulv(d, arm / dl)) : w.slice(); }
  const elOf = (s, e) => [G(s) * e[0], e[1], e[2]];

  /* ---- the slot for a body: the hold's middle in the chest frame of the stand with the piece (so it rides with the chest), and the
     ground grips. Worked out once per body from rig 12's idle f0. ---- */
  const SLOTS = new Map();
  function slotOf(K) { const key = K.B.key; if (SLOTS.has(key)) return SLOTS.get(key);
    const S0 = TUNABLES.slot, J = L.baseIntent(K.D); BASE.idle(0, J, K); J.chest.pitch = (J.chest.pitch || 0) - TUNABLES.hold.leanBack;
    const hipZ = K.D.hipZ, W = chestW(J, K), midW = [0, S0.ahead, hipZ], midC = L.mTV(W.R, sub(midW, W.p));
    const ground = (s) => [G(s) * S0.span / 2, S0.groundAhead, S0.groundZ];
    const o = { hipZ, midC, restL: ground('L'), restR: ground('R') }; SLOTS.set(key, o); return o; }
  /* the held grips this frame: the middle carried by the chest, the grips square and level about it */
  function heldGrips(I, K) { const Z = slotOf(K), mid = L.fkp(chestW(I, K), Z.midC), h = TUNABLES.slot.span / 2;
    return { L: [mid[0] - h, mid[1], mid[2]], R: [mid[0] + h, mid[1], mid[2]] }; }
  const restOf = (K, s) => slotOf(K)['rest' + s];
  /* the held grips at the stand (displayIdle f0), figure frame: the pick-up rises to them and the set-down starts from them, on a
     straight path the body bends to keep in reach */
  const standGrip = (K, s) => [G(s) * TUNABLES.slot.span / 2, TUNABLES.slot.ahead, slotOf(K).hipZ];

  /* ---- rig 12's crouch and its bend for a low grip, with this add-on's numbers ---- */
  function crouchBody(I, K, c) { if (!(c > 0)) return; const T = TUNABLES.crouch;
    I.pelvis.p = [I.pelvis.p[0], I.pelvis.p[1] - T.back * K.k.l * c, I.pelvis.p[2] - T.sink * K.k.l * c]; I.pelvis.pitch = (I.pelvis.pitch || 0) + T.tilt * c;
    I.spine.pitch = (I.spine.pitch || 0) + T.lean * c; I.chest.pitch = (I.chest.pitch || 0) + T.chest * c; I.neck.pitch = (I.neck.pitch || 0) - T.neck * c; I.head.pitch = (I.head.pitch || 0) + T.chin * c; }
  function reachDown(I, K, s, w, k) { if (!(k > 0)) return 0; const R = TUNABLES.reachDown, sk = K.B.sk, arm = armLen(K) - R.margin;
    const at = (q) => { const la = R.lean * Math.min(1, 2 * q), dr = R.drop * K.k.l * Math.max(0, 2 * q - 1);
      return { pelvis: Object.assign({}, I.pelvis, { p: [I.pelvis.p[0], I.pelvis.p[1], I.pelvis.p[2] - dr] }), spine: Object.assign({}, I.spine, { pitch: (I.spine.pitch || 0) + R.spine * la }), chest: Object.assign({}, I.chest, { pitch: (I.chest.pitch || 0) + R.chest * la }), la, dr }; };
    const ok = (q) => { const J = at(q), Wc = L.bodyOf(stooped(J, K), K.B).Wc; return len(sub(w, L.fkp(Wc, sk.rest[sk.ix['shoulder_' + s]]))) <= arm; };
    if (ok(0)) return 0; let lo = 0, hi = 1; if (ok(1)) for (let i = 0; i < 22; i++) { const m = (lo + hi) / 2; if (ok(m)) hi = m; else lo = m; }
    const J = at(hi), kk = clamp01(k); I.pelvis.p = [I.pelvis.p[0], I.pelvis.p[1], I.pelvis.p[2] - J.dr * kk];
    I.spine.pitch = (I.spine.pitch || 0) + R.spine * J.la * kk; I.chest.pitch = (I.chest.pitch || 0) + R.chest * J.la * kk; I.head.pitch = (I.head.pitch || 0) - R.head * J.la * kk; return hi; }
  /* a palm from p0 toward w by k (empty hands), kept in reach on the way; exact at k = 1 (and at k = 0 it is p0). While the piece is in
     the hands its path is made reachable instead: the body bends (reachDown, at full weight) until the path's point this frame is in reach. */
  function armTo(I, K, s, p0, w, k, el) { const kk = clamp01(k), p = lerp3(p0, w, kk); I.arms[s] = { w: kk > 0 && kk < 1 ? inReach(I, K, s, p) : p, el }; return p; }

  /* ---- the pins: the load layer, as rig 12's carry writes it, with the slot, each palm's target and the contacts ---- */
  function pins(I, K, holding, on, want, phase, t, extra) { const Z = slotOf(K), S0 = TUNABLES.slot;
    I.pins.work = Object.assign({ layer: 'load', grip: 'ends', hold: holding ? 1 : 0, holding, phase, progress: +t.toFixed(3), restL: Z.restL.slice(), restR: Z.restR.slice(),
      slot: { span_m: S0.span, ahead_m: S0.ahead, holdZ_m: Z.hipZ, groundZ_m: S0.groundZ, groundAhead_m: S0.groundAhead },
      want: { L: r4(want.L), R: r4(want.R) }, on: { L: !!on.L, R: !!on.R } }, extra || {}); }
  /* POST: the grips are the solved palms while he holds the piece, else where it rests; its middle, span and up; each palm's miss */
  function post(S, P, H) { const w = P.work; if (!w || w.layer !== 'load') return;
    w.gripL = w.holding ? P.handL : w.restL; w.gripR = w.holding ? P.handR : w.restR;
    w.mid = H.r4(H.vlerp(w.gripL, w.gripR, 0.5)); w.span_m = +H.vdist(w.gripL, w.gripR).toFixed(4); w.up = TUNABLES.slot.up.slice();
    w.miss_m = {}; w.contact = { L: null, R: null };
    for (const s of ['L', 'R']) if (w.on[s]) { const palm = P['hand' + s]; w.miss_m[s] = +H.vdist(palm, w.want[s]).toFixed(4); w.contact[s] = { on: 'load', at: palm }; }
    delete w.on; }

  /* ---- the poses ---- */
  const POSE = {};
  /* the hold on whatever rig 12 posed: the palms on the slot's grips, square and level, riding with the chest */
  function hold(I, K) { const g = heldGrips(I, K); for (const s of ['L', 'R']) I.arms[s] = { w: g[s], el: elOf(s, TUNABLES.hold.el) }; return g; }
  /* rig 12's stand with its carry: idle, the chest back for the weight; the palms on the slot */
  POSE.displayIdle = (u, I, K) => { BASE.twoHandIdle(u, I, K); const g = hold(I, K); pins(I, K, true, { L: true, R: true }, g, 'carry', u); };
  /* rig 12's carry walk: its own gait (8 x 110 ms, the walk's); the palms on the slot */
  POSE.displayCarryWalk = (u, I, K) => { BASE.twoHandWalk(u, I, K); const g = hold(I, K); pins(I, K, true, { L: true, R: true }, g, 'carry', u); };
  /* rig 12's first step (its feet, its root motion in work.travel_m); the palms on the slot */
  POSE.displayStart = (u, I, K) => { BASE.twoHandStart(u, I, K); const w0 = I.pins.work || {}, g = hold(I, K);
    pins(I, K, true, { L: true, R: true }, g, 'start', tOf(u, K), { travel_m: w0.travel_m, walk_mps: w0.walk_mps }); I.meta.handoff = { from: 'displayIdle f0', to: 'displayCarryWalk f0' }; };
  /* the pick-up: from idle f0, crouch, the palms to the end grips on the ground ahead, and rise into the hold (displayIdle f0) */
  POSE.displayLift = (u, I, K) => { const T = TUNABLES.lift, t = tOf(u, K); BASE.idle(0, I, K); const I0 = cp(I.arms);
    const c = seg(t, T.crouch[0], T.crouch[1]) * (1 - seg(t, T.stand[0], T.stand[1])), kr = seg(t, T.reach[0], T.reach[1]), up = seg(t, T.rise[0], T.rise[1]);
    crouchBody(I, K, c); I.chest.pitch -= TUNABLES.hold.leanBack * up;
    for (const s of ['L', 'R']) reachDown(I, K, s, restOf(K, s), c);
    const holding = t >= T.hold, want = {};
    for (const s of ['L', 'R']) { const el = elOf(s, TUNABLES.hold.el), hang = elOf(s, TUNABLES.hang);
      if (t < T.rise[0]) { const p0 = hangAt(I, K, I0[s]); want[s] = armTo(I, K, s, p0, restOf(K, s), kr, lerp3(hang, el, kr)); if (kr <= 0) I.arms[s] = cp(I0[s]); }
      else { want[s] = lerp3(restOf(K, s), standGrip(K, s), up); reachDown(I, K, s, want[s], 1); I.arms[s] = { w: inReach(I, K, s, want[s]), el }; } }
    const on = { L: holding || kr >= 1, R: holding || kr >= 1 };
    pins(I, K, holding, on, want, t < T.phases.reach ? 'reach' : t < T.phases.grip ? 'grip' : t < T.phases.lift ? 'lift' : 'carry', t);
    I.meta.handoff = { from: 'idle f0', to: 'displayIdle f0' }; if (up > T.effort[0] && up < T.effort[1]) I.face = { eyes: 'open', brows: 'knit', mouth: 'flat' }; };
  /* the set-down: from displayIdle f0, crouch, the piece down to the ground ahead, let go, and stand (idle f0) */
  POSE.displaySet = (u, I, K) => { const T = TUNABLES.set, t = tOf(u, K); BASE.idle(0, I, K); const I1 = cp(I.arms);
    const c = seg(t, T.crouch[0], T.crouch[1]) * (1 - seg(t, T.stand[0], T.stand[1])), down = seg(t, T.down[0], T.down[1]), home = seg(t, T.home[0], T.home[1]);
    I.chest.pitch -= TUNABLES.hold.leanBack * (1 - down);
    crouchBody(I, K, c); for (const s of ['L', 'R']) reachDown(I, K, s, restOf(K, s), c);
    const holding = t < T.hold, want = {};
    for (const s of ['L', 'R']) { const el = elOf(s, TUNABLES.hold.el), hang = elOf(s, TUNABLES.hang);
      if (t < T.split) { want[s] = lerp3(standGrip(K, s), restOf(K, s), down); reachDown(I, K, s, want[s], 1); I.arms[s] = { w: inReach(I, K, s, want[s]), el }; }
      else { const p1 = hangAt(I, K, I1[s]); want[s] = armTo(I, K, s, restOf(K, s), p1, home, lerp3(el, hang, home)); if (home <= 0) I.arms[s] = { w: restOf(K, s).slice(), el }; else if (home >= 1) I.arms[s] = cp(I1[s]); } }
    const on = { L: holding || home <= 0, R: holding || home <= 0 };
    pins(I, K, holding, on, want, t < T.phases.lower ? 'lower' : t < T.phases.release ? 'release' : 'stand', t);
    I.meta.handoff = { from: 'displayIdle f0', to: 'idle f0' }; };
  /* where an arm in idle's hang has its palm aimed, read through the chest as the intent now stands (idle's arms are chest-frame) */
  const hangAt = (I, K, A) => A.c ? L.fkp(chestW(I, K), A.c) : A.w.slice();
  const cp = (o) => JSON.parse(JSON.stringify(o));

  /* the slot for a build, as the sidecar publishes it (figure frame, the stand with the piece) */
  const slotFor = (build) => { const B = C.buildOf(build), S = C.evalClip('displayIdle', 0, B), P = C.pinsOf(S), w = P.work;
    return { span_m: w.span_m, gripL: w.gripL, gripR: w.gripR, mid: w.mid, up: w.up, holdZ_m: w.slot.holdZ_m, restL: w.restL, restR: w.restR }; };

  C.CLOSING = { VERSION, of: OF, CLIPS, clips: CLIP_NAMES.slice(), TUNABLES, fits, slotOf: slotFor };
})(typeof globalThis !== 'undefined' ? globalThis : window);

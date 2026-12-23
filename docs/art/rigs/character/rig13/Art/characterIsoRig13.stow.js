/* RIG 12 COPY of the rig 10.3 stow add-on (docs/art/rigs/character/rig10-stow, version 1.3.0), unchanged but for the rig it names.
   The clips, their numbers and their gates are that add-on's. The text below is its own and says 10.3 where it describes history. */
/* RIG 10.3 ADD-ON: THE STOW AFTER THE CATCH (globalThis.CharacterIso13.STOW).

   WHAT IT IS. Eight clips, one per facing, that follow rig 10.3's `land` (the catch brought in and shown, a smile on
   frames 9-11) and hand back to its `hold`: the fisher turns from showing the fish and puts it in his bucket, on the side
   of his body that faces the camera, so the fish he has just shown stays in sight the whole way down. In rig 10.3 as
   shipped the next clip after `land` is `hold`, whose first frame puts the free (left) hand back on the rod butt, so
   the hand and the fish travel from the front-left of the chest to the butt in front of the hips: past the body, and
   behind it whenever the camera is on his right or at his back.

   THE CLIPS. landStow_N, landStow_NE, landStow_E, landStow_SE, landStow_S, landStow_SW, landStow_W, landStow_NW. The
   suffix is the facing the clip is made for, in the rig's own order (dir 0..7, 45 deg steps clockwise, dir 0 facing +y):
   play landStow_<F> when the fisher stands at facing F. Each is a whole clip at every dir (the rig renders any clip at
   any dir); only at its own facing is the bucket on the camera's side, and the checker gates it there.
     timing   rig 10.3's `land`, read from its table: 12 frames x 100 ms, played once (oneShot, not settle: u = k / 12).
     joints   rig 10.3's skeleton, untouched; this file adds poses, not bones.
     mount    'rod': the rod stays in the right hand the whole clip (the rig does not draw it; tool track as `land`).
     ends     frame 0 is `land` frame 11 exactly, and frame 11 is `hold` frame 0 exactly (the checker compares every bone,
              both hands, the tool track and the face). meta.handoff says so: land f11 -> landStow_<F> -> hold f0.
     fish     in the LEFT hand (socket tool_L, the free hand) from frame 0 through the frame it reaches the bucket; the pin
              pins.stow.held is true on those frames and false after, and pins.stow.letGo names the frame and the palm.
              The engine draws the fish at the left hand while held is true and in the bucket after: never in the air.
     bucket   the steel bucket (bucketRig.js tier 1: base radius 0.115 m, rim radius 0.150 m, 0.28 m tall), standing on the
              ground in the figure's frame at pins.stow.bucket.base. The sidecar names it per facing.

   LAND AT N, NE, E, W AND NW (the owner's rulings of 12-05). At those five facings `land`'s last frame holds the fish
   where part of it is hidden before the stow starts: in front of his chest with his back to the camera (N, NE, NW), or
   side-on with a few of its pixels behind him (E, W). Five more clips, land_N, land_NE, land_E, land_W and land_NW, are
   `land` itself (its pose function, called) through frame TUNABLES.show.from, then ease the fish out to the camera's
   side over the frames after it: the left hand goes to TUNABLES.show.facings[F] (bearing,
   radius, palm height), the trunk twists toward it, the head follows it, the feet do not move. By frame 11 the fish is
   fully in sight (the checker gates it). Play land_<F> instead of `land` at those five facings; landStow_<F> then starts
   from land_<F> frame 11 exactly (meta.handoff names it). The other three (SE, S, SW) keep `land` as shipped. Rig 10.3's own
   `land` is not changed: it is a different clip.

   FROM THE CARRY: carryStow_N, carryStow_NE, carryStow_E, carryStow_SE, carryStow_S, carryStow_SW, carryStow_W,
   carryStow_NW (the owner's ruling of 12-05, round 15). Main's show-catch beat (ShowCatchBeat: step round on walkCarry,
   show on showCatch, step back) ends, with the player's data, on walkCarry frame 0, the fish at his side, not on
   `land`'s last frame. These eight are the same camera-side stow from that pose (TUNABLES.carry): frame 0 is walkCarry
   f0 exactly, both feet step from its stride into hold's stance in the turn's out windows, one foot off the ground at a
   time, and the rest is landStow_<F>'s path (a facing in TUNABLES.carry.facings has its own swing-out point). Frame 11
   is hold f0 exactly. The beat plays carryStow_<F> at its stow, for the facing he stands at once back round, in place
   of stowCatch; landStow_<F> stays for a landing with the beat off. Main's own clips are not changed.

   THE TURN. Animated, never a spin: the facing (the cell's dir) never changes. Where the bucket is behind or beside him
   (N, NE, W, NW) he turns toward it on his feet, the leading foot first and the other after it, each lifted off the ground
   while it moves and planted again (pins.contact), then turns back the same way, so frame 11 stands as `hold` stands.
   The rest of the turn is the trunk: pelvis, spine and chest share a twist, and the head leads, looking at the fish.
   To reach a rim 0.28 m off the ground he bends at the knees and hips: the least bend that brings the left palm to the
   bucket mouth, solved per build (pins.stow.crouch, and pins.ikShort if a build cannot make it).

   LOAD ORDER. characterIsoRig13.js, THEN this file, THEN characterIsoRig13.poses.js. The pose library is private to the
   rig once registered, so this file wraps CharacterIso13.definePoses: when the library registers, its POSES and POST
   tables gain the twenty-one clips (nothing in them is changed or removed). It adds the twenty-one names to ANIMS and ANIM_MOUNT so
   clipDef, clipNames, clip, render and gameplay know them. Loaded after the poses it refuses (a thrown error) rather
   than half-install. Nothing else in rig 10.3 changes: every one of its own clips poses and renders byte for byte as
   before, with or without this file (the checker renders all of them both ways and compares).
   rig 10.3's own checks (characterIsoRig13.checks.js) compare ANIMS with its frozen ANIMS_SHIPPED string; run them on
   rig 10.3 alone, as its README says. This add-on's gates live in its own tools/check.cjs.

   EXPORTS (append-only): CharacterIso13.STOW = { VERSION, of, clips, facings, clipFor(facing), TUNABLES, bucketAt(facing,
   build), plan(facing, build, src), cameraBearing(facing), frames, ms, showClips, showFacings, landFor(facing), carryClips,
   carryFor(facing) }. landFor(F) names the clip to play before landStow_<F>: land_<F> at N, NE, E, W and NW, `land`
   elsewhere. carryFor(F) names the beat's stow at facing F; plan(F, build, 'carry') is its plan. No number below is used anywhere but through TUNABLES. */
(function (root) {
  'use strict';
  const C = root.CharacterIso13;
  if (!C) throw new Error('characterIsoRig13.stow.js: load characterIsoRig13.js first');
  if (C.posesLoaded) throw new Error('characterIsoRig13.stow.js: load it BEFORE characterIsoRig13.poses.js (rig, then stow, then poses)');
  if (!/^13\./.test(C.revision)) throw new Error('characterIsoRig13.stow.js: written for rig 12, found ' + C.revision);
  if (C.STOW) return;
  const VERSION = '1.3.0', OF = 'characterIsoRig13 ' + C.revision;
  const FACINGS = C.order.slice(), PREFIX = 'landStow_';
  const LAND = C.ANIMS.land, HOLD = C.ANIMS.hold, FRAMES = LAND.frames, MS = LAND.ms, END = FRAMES - 1;
  const clipFor = (f) => PREFIX + f, CLIPS = FACINGS.map(clipFor);
  const CARRY_PREFIX = 'carryStow_', carryFor = (f) => CARRY_PREFIX + f, CARRY_CLIPS = FACINGS.map(carryFor);

  // ---- every number the clip is made from -------------------------------------------------------------------------
  // bearings are degrees clockwise from the figure's forward (+y), seen from above, in the figure frame at frame 0
  const TUNABLES = {
    bucket: { tier: 1, rB: 0.115, rT: 0.150, h: 0.28,      // bucketRig.js tier 1, the steel bucket (the checker reads it there)
      mouthClear_m: 0.10,                                  // the left palm over the rim on the frames it lets go (the fish hangs into the bucket)
      overClear_m: 0.24 },                                 // the palm over the rim on the frame before it goes in
    frames: { out: 2, over: 4, inBucket: 6, letGo: 7, rise: 9 },   // the left hand's keys; frame END is hold f0
    // carryStow_<F>: the same stow, starting from the pose main's show-catch beat leaves him in once he is back round
    // (the player's beat data, TurnSteps 4 over WalkStepsPerCycle 2, ends the step back on walkCarry frame 0). Both feet
    // step from that stride into hold's stance in the turn's out windows (`steps.out`), one foot off the ground at a time.
    // A facing in carry.facings replaces those keys of `facings` below for carryStow_<F> only (the hand starts lower and
    // further back than at the end of the landing, so its path can need another swing-out point).
    carry: { from: 'walkCarry', frame: 0, facings: { NE: { out: { deg: -138, r_m: 0.53, z_m: 1.00 } }, N: { out: { deg: -120, r_m: 0.44, z_m: 0.98 } } } },
    steps: { out: [[1, 3], [2, 4]], back: [[8, 10], [9, 11]], lift_m: 0.05 },   // [leading foot, other foot] windows, frames
    body: [[0, 0], [3, 0.55], [END, 1]],                   // land f11 -> hold f0 for the trunk and the stance
    twist: { keys: [[0, 0], [1.5, 0.4], [4, 1], [7, 1], [10, 0.2], [END, 0]], pelvis: 0.35, spine: 0.35, chest: 0.30 },
    crouch: { keys: [[0, 0], [2, 0.15], [5, 1], [7, 1], [9, 0.35], [END, 0]], leanDeg: 48, drop_m: 0.23, rollDeg: 5, headUp: 0.3,
      margin_m: 0.006, iterations: 24 },
    head: { keys: [[0, 0], [1.5, 1], [8, 1], [10.5, 0]], yawShare: 0.55, neckShare: 0.30, yawMaxDeg: 40, neckMaxDeg: 25, lookDownDeg: 12 },
    rod: { pitch: [[3, 84], [8, 80]], grip: [[0, 0], [4, 0.5], [END, 1]], gripTurn: 0.8, gripDrop: 0.75 },
    leftEl: [-0.8, -0.6, -0.6],                            // the left elbow's hint, as rig 10.3's own butt hand
    // land_<F> at the facings where land's last frame hides the fish: land as shipped through frame `from`, then the
    // left hand eases to the facing's point by frame END (`ease`: the share of the way at each frame, a facing's own if it
    // has one; spread so no frame moves a limb further than rig 10.3's travel gate allows on any build, children
    // included), the trunk twists by twistDeg (shared as `twist`
    // below), the head turns to the fish. Bearing, radius from the stance centre and palm height as in `facings`. `via`,
    // if given, is a point the hand passes through first (at eased time `at`, Catmull-Rom through the three), so the fish
    // swings out to the side before it goes round, instead of passing behind his head.
    show: { from: 8, ease: [[8, 0], [9, 0.22], [10, 0.64], [11, 1]], headShare: 1,
      facings: {
        N:  { deg: -105, r_m: 0.42, z_m: 1.00, twistDeg: -30, via: { deg: -75, r_m: 0.45, z_m: 1.00, at: 0.45 },
              ease: [[8, 0], [9, 0.259], [10, 0.741], [11, 1]] },
        NE: { deg: -118, r_m: 0.44, z_m: 1.02, twistDeg: -28, via: { deg: -80, r_m: 0.42, z_m: 1.04, at: 0.35 } },
        E:  { deg: 18, r_m: 0.42, z_m: 1.00, twistDeg: 15 },
        W:  { deg: -60, r_m: 0.46, z_m: 1.00, twistDeg: -20 },
        NW: { deg: -120, r_m: 0.40, z_m: 0.98, twistDeg: -25 },
      } },
    faceUntil: 9,                                          // land's smile kept through this frame, then hold's face
    // per facing: where the bucket stands, how far he turns on his feet, how much the trunk twists, where the hand
    // swings the fish out to first (bearing, radius from the stance centre, palm height; out.frame, if given, is the frame
    // it is there instead of frames.out), all in frame 0's figure frame
    facings: {
      N:  { bucketDeg: -128, r_m: 0.42, turnDeg: -60, twistDeg: -40, out: { deg: -110, r_m: 0.42, z_m: 0.98 } },
      NE: { bucketDeg: -165, r_m: 0.42, turnDeg: -90, twistDeg: -45, out: { deg: -130, r_m: 0.48, z_m: 1.02 } },
      E:  { bucketDeg: 48, r_m: 0.40, turnDeg: 0, twistDeg: 34, out: { deg: 18, r_m: 0.42, z_m: 0.86 } },
      SE: { bucketDeg: 32, r_m: 0.40, turnDeg: 0, twistDeg: 22, out: { deg: 8, r_m: 0.40, z_m: 0.86 } },
      S:  { bucketDeg: -12, r_m: 0.42, turnDeg: 0, twistDeg: -10, out: { deg: -22, r_m: 0.40, z_m: 0.86 } },
      SW: { bucketDeg: -48, r_m: 0.42, turnDeg: 0, twistDeg: -30, out: { deg: -42, r_m: 0.40, z_m: 0.88 } },
      W:  { bucketDeg: -85, r_m: 0.42, turnDeg: -30, twistDeg: -35, out: { deg: -72, r_m: 0.40, z_m: 0.90 } },
      NW: { bucketDeg: -118, r_m: 0.42, turnDeg: -50, twistDeg: -35, out: { deg: -92, r_m: 0.40, z_m: 0.94 } },
    },
  };

  const DEG = Math.PI / 180;
  const cp = (o) => JSON.parse(JSON.stringify(o));
  const wrap = (a) => ((a % 360) + 540) % 360 - 180;
  // the camera's bearing in the figure frame at facing f: the camera looks from the south, the figure faces 45 deg x dir
  const cameraBearing = (f) => wrap(180 - 45 * FACINGS.indexOf(f));
  const bear = (deg, r, z) => [r * Math.sin(deg * DEG), r * Math.cos(deg * DEG), z];
  function rotZ(p, c, deg) { const a = deg * DEG, ca = Math.cos(a), sa = Math.sin(a), x = p[0] - c[0], y = p[1] - c[1];
    return [c[0] + x * ca + y * sa, c[1] - x * sa + y * ca, p[2]]; }

  const SHOWN = FACINGS.filter((f) => TUNABLES.show.facings[f]), showFor = (f) => 'land_' + f, SHOW_CLIPS = SHOWN.map(showFor);
  const landFor = (f) => TUNABLES.show.facings[f] ? showFor(f) : 'land';

  // ---- install: the twenty-one names in the rig's tables now, the poses when the library registers ------------------
  if (!C.ANIMS[TUNABLES.carry.from]) throw new Error('characterIsoRig13.stow.js: rig 10.3 has no ' + TUNABLES.carry.from + ' (carryStow_<F> starts from it)');
  for (const n of SHOW_CLIPS.concat(CLIPS, CARRY_CLIPS)) { C.ANIMS[n] = { frames: FRAMES, ms: MS, oneShot: true }; C.ANIM_MOUNT[n] = C.ANIM_MOUNT.land; }
  const PLANS = new Map();
  let L = null, LANDPOSE = null, HOLDPOSE = null, CARRYPOSE = null;
  const define = C.definePoses;
  C.definePoses = function (fn) {
    return define.call(C, function (lib) {
      const out = fn(lib); L = lib; LANDPOSE = out.POSES.land; HOLDPOSE = out.POSES.hold; CARRYPOSE = out.POSES[TUNABLES.carry.from];
      if (!LANDPOSE || !HOLDPOSE || !CARRYPOSE) throw new Error('characterIsoRig13.stow.js: the pose library has no land, hold or ' + TUNABLES.carry.from);
      out.POST = out.POST || {};
      for (const f of SHOWN) {
        const n = showFor(f);
        if (out.POSES[n] || out.POST[n]) throw new Error('characterIsoRig13.stow.js: the pose library already has ' + n);
        out.POSES[n] = (u, I, K) => showPose(f, u, I, K);
      }
      for (const f of FACINGS) {
        const n = clipFor(f);
        if (out.POSES[n] || out.POST[n]) throw new Error('characterIsoRig13.stow.js: the pose library already has ' + n);
        out.POSES[n] = (u, I, K) => pose(f, u, I, K);
        out.POST[n] = (S, P, H) => post(f, S, P, H);
      }
      for (const f of FACINGS) {
        const n = carryFor(f);
        if (out.POSES[n] || out.POST[n]) throw new Error('characterIsoRig13.stow.js: the pose library already has ' + n);
        out.POSES[n] = (u, I, K) => pose(f, u, I, K, 'carry');
        out.POST[n] = (S, P, H) => post(f, S, P, H);
      }
      return out;
    });
  };

  // ---- the library's helpers this file needs, as rig 10.3's poses write them --------------------------------------
  const stooped = (I, K) => { const so = K.stoop || 0; return so ? { pelvis: I.pelvis, spine: Object.assign({}, I.spine, { pitch: (I.spine.pitch || 0) + so * 0.5 }),
    chest: Object.assign({}, I.chest, { pitch: (I.chest.pitch || 0) + so * 0.5 }) } : I; };
  const shoulder = (I, K, s) => { const sk = K.B.sk, Bf = L.bodyOf(stooped(I, K), K.B); return L.fkp(Bf.Wc, sk.rest[sk.ix['shoulder_' + s]]); };
  const armOf = (K, margin) => K.D.upper + K.D.fore + K.D.palmLen - margin;
  function inReach(I, K, s, w, margin) { const sh = shoulder(I, K, s), arm = armOf(K, margin == null ? 0.004 : margin), d = L.vsub(w, sh), dl = L.vlen(d);
    return dl > arm ? L.vadd(sh, L.vmul(d, arm / dl)) : w.slice(); }
  const rodDir = (p, y) => [Math.cos(p * DEG) * Math.sin(y * DEG), Math.cos(p * DEG) * Math.cos(y * DEG), Math.sin(p * DEG)];
  function copyAll(I, J) { for (const k of Object.keys(J)) I[k] = cp(J[k]); }

  // ---- the plan: the two ends, the bucket, the waypoints, the crouch, per build and facing --------------------------
  function ctxAs(K, anim) { return Object.assign({}, K, { anim, mode: 'loop' }); }
  // src 'land': frame 0 is the landing's last frame (landStow_<F>); 'carry': walkCarry's frame (carryStow_<F>)
  function plan(f, K, src) {
    src = src || 'land';
    const key = K.B.key + '|' + f + (src === 'land' ? '' : '|' + src); if (PLANS.has(key)) return PLANS.get(key);
    const CF = TUNABLES.carry, F = src === 'carry' && CF.facings[f] ? Object.assign({}, TUNABLES.facings[f], CF.facings[f]) : TUNABLES.facings[f];
    const T = TUNABLES.bucket, k = K.k;
    const I0 = L.baseIntent(K.D);
    if (src === 'carry') CARRYPOSE(C.uOf(CF.from, CF.frame), I0, ctxAs(K, CF.from));
    else if (TUNABLES.show.facings[f]) { showPose(f, C.uOf('land', END), I0, ctxAs(K, showFor(f))); delete I0.pins.show; I0.meta = {}; }
    else LANDPOSE(C.uOf('land', END), I0, ctxAs(K, 'land'));
    const I1 = L.baseIntent(K.D); HOLDPOSE(C.uOf('hold', 0), I1, ctxAs(K, 'hold'));
    const st = src === 'carry' ? I1 : I0;   // the stance the stow stands on: from the carry, the one he steps into
    const c = [(st.legs.L.p[0] + st.legs.R.p[0]) / 2, (st.legs.L.p[1] + st.legs.R.p[1]) / 2, 0];
    const base = L.vadd(c, bear(F.bucketDeg, F.r_m * k.a, 0)), rimZ = T.h;
    const P = { f, src, I0, I1, c, F, bucket: { base, rim: [base[0], base[1], rimZ], rB: T.rB, rT: T.rT, h: T.h, tier: T.tier },
      P0: I0.arms.L.w.slice(), P1: L.vadd(c, bear(F.out.deg, F.out.r_m * k.a, L.zmOf(K.D, F.out.z_m))),
      P2: [base[0], base[1], rimZ + T.overClear_m], P3: [base[0], base[1], rimZ + T.mouthClear_m], q: 0, short_mm: 0 };
    PLANS.set(key, P);
    // the least crouch that brings the palm to the bucket mouth on the frame it goes in
    const fits = (q) => { const J = core(P, TUNABLES.frames.inBucket, K, q); return L.vlen(L.vsub(P.P3, shoulder(J, K, 'L'))) <= armOf(K, TUNABLES.crouch.margin_m); };
    if (!fits(0)) {
      let lo = 0, hi = 1;
      if (fits(1)) { for (let i = 0; i < TUNABLES.crouch.iterations; i++) { const m = (lo + hi) / 2; if (fits(m)) hi = m; else lo = m; } P.q = hi; }
      else { P.q = 1; const J = core(P, TUNABLES.frames.inBucket, K, 1); P.short_mm = Math.round((L.vlen(L.vsub(P.P3, shoulder(J, K, 'L'))) - armOf(K, TUNABLES.crouch.margin_m)) * 1000); }
    }
    return P;
  }
  // the plan for a build by name, through the rig's own context (intentOf builds it exactly as a render does)
  function planFor(f, build, src) { if (!L) throw new Error('characterIsoRig13.stow.js: load characterIsoRig13.poses.js'); const B = C.buildOf(build);
    return plan(f, C.intentOf(src === 'carry' ? carryFor(f) : clipFor(f), 0, B, {}).K, src); }
  const bucketAt = (f, build) => planFor(f, build).bucket;

  // ---- the feet: the leading foot on the side he turns to steps first, out and back ---------------------------------
  const phOf = (t, a, b) => t <= a ? 0 : t >= b ? 1 : L.sm((t - a) / (b - a)), upOf = (t, a, b) => (t > a && t < b) ? Math.sin(Math.PI * (t - a) / (b - a)) : 0;
  function stepOf(t, win, psi) {
    if (!psi) return { ang: 0, lift: 0 };
    return { ang: psi * (phOf(t, win.out[0], win.out[1]) - phOf(t, win.back[0], win.back[1])), lift: upOf(t, win.out[0], win.out[1]) + upOf(t, win.back[0], win.back[1]) };
  }

  // ---- the body at frame t (fractional frames allowed), crouch scale q, before the left hand --------------------------
  function core(P, t, K, q) {
    const F = P.F, T = TUNABLES, k = K.k, J = cp(P.I0);
    L.blendIntent(J, P.I1, L.keys(t, T.body));
    // the turn on the feet: the foot on the turning side leads out; the other foot leads back
    // from the carry, each foot also steps from walkCarry's stride into hold's stance in its out window (the turning
    // side's foot first; with no turn, the foot with further to go); its pitch changes only while it is off the ground
    const psi = F.turnDeg, S = T.steps, carry = P.src === 'carry';
    const far = (s) => L.vlen(L.vsub(P.I1.legs[s].p, P.I0.legs[s].p)), leadL = psi ? psi < 0 : carry && far('L') >= far('R');
    const win = (lead) => lead ? { out: S.out[0], back: S.back[1] } : { out: S.out[1], back: S.back[0] };
    const sL = stepOf(t, win(leadL), psi), sR = stepOf(t, win(!leadL), psi), psiP = (sL.ang + sR.ang) / 2;
    for (const [s, st] of [['L', sL], ['R', sR]]) {
      const g = J.legs[s]; let base = g.p, yaw0 = g.yaw || 0, lift = st.lift, extra = {};
      if (carry) { const w = win(s === 'L' ? leadL : !leadL).out, ph = phOf(t, w[0], w[1]), a = P.I0.legs[s], b = P.I1.legs[s];
        base = L.vlerp(a.p, b.p, ph); yaw0 = L.lerp(a.yaw || 0, b.yaw || 0, ph); lift = Math.max(lift, upOf(t, w[0], w[1]));
        if (a.pitch != null || b.pitch != null) extra = { pitch: L.lerp(a.pitch || 0, b.pitch || 0, ph) }; }
      const p = rotZ(base, P.c, st.ang); p[2] += S.lift_m * k.l * lift;
      J.legs[s] = Object.assign({}, g, extra, { p, yaw: yaw0 + st.ang }); J.plant[s] = lift === 0;
    }
    J.pelvis.p = rotZ(J.pelvis.p, P.c, psiP); J.pelvis.yaw += psiP;
    // the trunk's twist on top of the turn
    const tw = L.keys(t, T.twist.keys) * F.twistDeg;
    J.pelvis.yaw += T.twist.pelvis * tw; J.spine.yaw += T.twist.spine * tw; J.chest.yaw += T.twist.chest * tw;
    // the crouch: knees and hips, a little lean to the bucket side, the head kept up
    const cr = L.keys(t, T.crouch.keys) * q, side = F.bucketDeg - (psiP + tw) < 0 ? -1 : 1;
    J.pelvis.p[2] -= T.crouch.drop_m * k.l * cr;
    J.spine.pitch += 0.6 * T.crouch.leanDeg * cr; J.chest.pitch += 0.4 * T.crouch.leanDeg * cr;
    J.spine.roll += side * T.crouch.rollDeg * cr; J.head.pitch -= T.crouch.headUp * T.crouch.leanDeg * cr;
    J._t = { psiP, tw, cr, side };
    return J;
  }

  // ---- the left hand's path: out, over the bucket, into its mouth, let go, back to the butt ---------------------------
  function catmull(pts, ts, t) {
    let i = 0; while (i < ts.length - 2 && t > ts[i + 1]) i++;
    const p0 = pts[Math.max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Math.min(pts.length - 1, i + 2)];
    const s = Math.max(0, Math.min(1, (t - ts[i]) / (ts[i + 1] - ts[i]))), s2 = s * s, s3 = s2 * s;
    return [0, 1, 2].map((a) => 0.5 * ((2 * p1[a]) + (-p0[a] + p2[a]) * s + (2 * p0[a] - 5 * p1[a] + 4 * p2[a] - p3[a]) * s2 + (-p0[a] + 3 * p1[a] - 3 * p2[a] + p3[a]) * s3));
  }

  // ---- land_<F>: land as shipped, then the fish out to the camera's side by its last frame ---------------------------
  // the share of the way at frame t: exact at each key, smoothstep between keys
  function easeAt(t, keys) { if (t <= keys[0][0]) return keys[0][1]; for (let i = 1; i < keys.length; i++) if (t <= keys[i][0]) {
      const a = keys[i - 1], b = keys[i]; return a[1] + (b[1] - a[1]) * L.sm((t - a[0]) / (b[0] - a[0])); }
    return keys[keys.length - 1][1]; }
  function showPose(f, u, I, K) {
    const S = TUNABLES.show, F = S.facings[f], t = Math.round(u * FRAMES * 1e6) / 1e6;
    LANDPOSE(u, I, Object.assign({}, K, { anim: 'land' }));
    const s = t <= S.from ? 0 : easeAt(t, F.ease || S.ease);
    if (s > 0) {
      const tw = s * F.twistDeg, T = TUNABLES.twist;
      I.pelvis.yaw += T.pelvis * tw; I.spine.yaw += T.spine * tw; I.chest.yaw += T.chest * tw;
      const c = [(I.legs.L.p[0] + I.legs.R.p[0]) / 2, (I.legs.L.p[1] + I.legs.R.p[1]) / 2, 0];
      const goal = L.vadd(c, bear(F.deg, F.r_m * K.k.a, L.zmOf(K.D, F.z_m)));
      const p0 = I.arms.L.w, V = F.via, w = !V ? L.vlerp(p0, goal, s)
        : catmull([p0, L.vadd(c, bear(V.deg, V.r_m * K.k.a, L.zmOf(K.D, V.z_m))), goal], [0, V.at, 1], s);
      I.arms.L = Object.assign({}, I.arms.L, { w: inReach(I, K, 'L', w) });
      const chestYaw = I.pelvis.yaw + I.spine.yaw + I.chest.yaw, hp = I.arms.L.w, pc = I.pelvis.p, H = TUNABLES.head;
      const rel = wrap(Math.atan2(hp[0] - pc[0], hp[1] - pc[1]) / DEG - chestYaw), aim = s * S.headShare, clampD = (v, m) => Math.max(-m, Math.min(m, v));
      I.neck.yaw += aim * clampD(H.neckShare * rel, H.neckMaxDeg); I.head.yaw += aim * clampD(H.yawShare * rel, H.yawMaxDeg);
    }
    I.meta = Object.assign({}, I.meta, { handoff: { from: 'reel', to: clipFor(f), toFrame: 0, exact: true, as: 'land', sameAsLandThroughFrame: S.from,
      chain: 'reel -> ' + showFor(f) + ' -> ' + clipFor(f) + ' -> hold' } });
    I.pins = Object.assign({}, I.pins, { show: { facing: f, dir: FACINGS.indexOf(f), hand: 'L', socket: 'tool_L', as: 'land', eased: +s.toFixed(4),
      cameraBearingDeg: cameraBearing(f), twistDeg: +(s * F.twistDeg).toFixed(4), next: clipFor(f) } });
  }

  function pose(f, u, I, K, src) {
    const P = plan(f, K, src), T = TUNABLES, Fr = T.frames, t = Math.round(u * FRAMES * 1e6) / 1e6;
    const handoff = P.src === 'carry' ? { from: T.carry.from, fromFrame: T.carry.frame, to: 'hold', toFrame: 0, exact: true }
      : { from: landFor(f), fromFrame: LAND.frames - 1, to: 'hold', toFrame: 0, exact: true };
    if (t <= 0 || t >= END) {   // the two ends are the neighbours' own frames, copied whole
      copyAll(I, t <= 0 ? P.I0 : P.I1); I.meta.handoff = handoff; I.pins.stow = pinOf(P, t, { psiP: 0, tw: 0, cr: 0 }, t <= 0); return;
    }
    const J = core(P, t, K, P.q), st = J._t; delete J._t;
    // the rod in the right hand: the grip turns with the trunk and comes down with the crouch; the rod stays high
    const g = L.vlerp(P.I0.arms.R.w, P.I1.arms.R.w, L.keys(t, T.rod.grip)), rho = st.psiP + T.rod.gripTurn * st.tw;
    const gR = rotZ(g, P.c, rho); gR[2] -= T.rod.gripDrop * T.crouch.drop_m * K.k.l * st.cr;
    J.arms.R = { w: inReach(J, K, 'R', gR), el: P.I0.arms.R.el ? P.I0.arms.R.el.slice() : [1, -0.5, -0.9] };
    const pL = P.I0.tool.pitch, pH = P.I1.tool.pitch, pitch = L.keys(t, [[0, pL]].concat(T.rod.pitch, [[END, pH]]));
    const bend = L.lerp(P.I0.tool.bend, P.I1.tool.bend, L.keys(t, T.body));
    J.tool = Object.assign({}, P.I0.tool, { held: true, kind: 'rod', pitch, yaw: P.I0.tool.yaw + rho, bend, len: K.D.rodLen });
    // the left hand
    const butt = L.vsub(J.arms.R.w, L.vmul(rodDir(pitch, J.tool.yaw), 0.15 * K.k.a));
    let w;
    if (t <= Fr.inBucket) w = catmull([P.P0, P.P1, P.P2, P.P3], [0, P.F.out.frame || Fr.out, Fr.over, Fr.inBucket], t);
    else if (t <= Fr.letGo) w = P.P3.slice();
    else { const up = L.vlerp([P.P3[0], P.P3[1], P.P2[2]], butt, 0.35); w = catmull([P.P3, up, butt], [Fr.letGo, Fr.rise, END], t); }
    J.arms.L = { w: inReach(J, K, 'L', w), el: T.leftEl.slice() };
    // the head leads: it looks at the fish while he carries it, then back to the water
    const chestYaw = J.pelvis.yaw + J.spine.yaw + J.chest.yaw, hp = J.arms.L.w, pc = J.pelvis.p;
    const rel = wrap(Math.atan2(hp[0] - pc[0], hp[1] - pc[1]) / DEG - chestYaw), aim = L.keys(t, T.head.keys);
    const clampD = (v, m) => Math.max(-m, Math.min(m, v));
    J.neck.yaw += aim * clampD(T.head.neckShare * rel, T.head.neckMaxDeg); J.head.yaw += aim * clampD(T.head.yawShare * rel, T.head.yawMaxDeg);
    J.head.pitch += aim * T.head.lookDownDeg * st.cr;
    J.face = cp(t <= T.faceUntil ? P.I0.face : P.I1.face);
    J.meta = Object.assign({}, J.meta, { handoff });
    J.pins = Object.assign({}, J.pins, { stow: pinOf(P, t, st, t < Fr.letGo) });
    copyAll(I, J);
  }

  function pinOf(P, t, st, held) {
    const Fr = TUNABLES.frames, r4 = (v) => +v.toFixed(4), v4 = (p) => p.map(r4);
    const phase = t <= 0 ? (P.src === 'carry' ? 'carried' : 'shown') : t < (P.F.out.frame || Fr.out) ? 'swing' : t < Fr.over ? 'carry' : t < Fr.inBucket ? 'lower' : t < Fr.letGo ? 'in' : t === Fr.letGo ? 'letGo' : t < END ? 'return' : 'hold';
    return { facing: P.f, dir: FACINGS.indexOf(P.f), hand: 'L', socket: 'tool_L', held, phase, cameraBearingDeg: cameraBearing(P.f),
      bucket: { kind: 'bucket', tier: P.bucket.tier, base: v4(P.bucket.base), rim: v4(P.bucket.rim), rT: P.bucket.rT, rB: P.bucket.rB, h: P.bucket.h },
      letGo: { frame: Fr.letGo, palm: v4(P.P3) }, turnDeg: r4(st.psiP), twistDeg: r4(st.tw), crouch: r4(st.cr), crouchMax: r4(P.q), short_mm: P.short_mm };
  }

  // ---- after the solve: how far the solved palm is from the bucket mouth, and whether the fish is in the bucket -------
  function post(f, S, P, H) {
    const s = P.stow; if (!s) return;
    const mouth = s.letGo.palm, d = H.vdist(P.handL, mouth), ax = Math.hypot(P.handL[0] - s.bucket.base[0], P.handL[1] - s.bucket.base[1]);
    s.palmToMouth_m = +d.toFixed(4); s.overMouth = ax <= s.bucket.rT && P.handL[2] <= s.bucket.h + TUNABLES.bucket.overClear_m + 1e-6;
    s.fish = s.held ? { at: 'handL', socket: s.socket } : { at: 'bucket', base: s.bucket.base };
  }

  C.STOW = { VERSION, of: OF, clips: CLIPS.slice(), facings: FACINGS.slice(), clipFor, TUNABLES, cameraBearing, bucketAt,
    plan: planFor,
    frames: FRAMES, ms: MS, showClips: SHOW_CLIPS.slice(), showFacings: SHOWN.slice(), landFor,
    carryClips: CARRY_CLIPS.slice(), carryFor };
})(typeof globalThis !== 'undefined' ? globalThis : window);

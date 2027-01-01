/* RIG 13 ADD-ON: TAKING A THING UP AND PUTTING IT DOWN WITH ONE HAND (globalThis.CharacterIso13.PICK).

   WHAT IT IS. Ten short clips: the hand goes to where the thing is, meets it on one frame, and comes home.
     pickGround_R / _L   down to the ground in front of him: knees and back bend, the free hand hangs low by the knee.
     pickHandle_R / _L   to the handle or the rim of a pail, a can or a bag that stands on the ground: a lower lean.
     pickWaist_R  / _L   to a shelf, a counter, a rack or an open freezer at waist height: a lean, no crouch.
     pickAcross_R / _L   to the pail that hangs from his OTHER hand: the free hand crosses to its mouth.
     pickBack_R   / _L   to the grip of a rod or a shovel slung on his back: behind him at the right hip, where the back
                         mount's axis comes down (it runs up over the left shoulder). The mark rides the chest.
   The rig's own `reach` is the model (its crouch, its lean and its free hand). It was not enough by itself: it is
   right-handed, it begins with a tool held out in front of him, and it is baked per rest height.

   ONE CLIP, BOTH WAYS. Each begins and ends on idle frame 0, so the same clip takes a thing up (the hand is empty until
   the contact frame, full after it) and puts it down (full until it, empty after it). The game's own data says when the
   thing changes hands; the pins say which frame the hand is there.
     timing   7 frames x 80 ms, played once; frame 3 is the contact. pickBack: 15 frames x 37 ms, frame 7.
     joints   the rig's skeleton, untouched; this file adds poses, not bones.
     feet     both stay on idle's ground points the whole clip.
   Load after characterIsoRig13.js (and its other add-ons) and before characterIsoRig13.poses.js.

   EXPORTS (append-only): CharacterIso13.PICK = { VERSION, clips, TUNABLES }. */
(function (root) {
  'use strict';
  const C = root.CharacterIso13;
  if (!C) throw new Error('characterIsoRig13.pick.js: load characterIsoRig13.js first');
  const TUNABLES = {
    frames: 7, ms: 80, contact: 3,
    /* how far the hand is on its way at each frame, and the body with it: down fast, met, home a little slower */
    hand: [0, 0.42, 0.90, 1, 0.80, 0.34, 0], body: [0, 0.46, 0.90, 1, 0.74, 0.28, 0], free: [0, 0.62, 1, 1, 1, 0.42, 0],
    /* the palm's mark at contact: out to its own side, ahead (scaled by the arm), and up in world metres;
       the crouch: sink and back (scaled by the leg), then degrees; the elbow's pole; what the free hand does */
    reaches: {
      Ground: { out: 0.10, ahead: 0.40, up: 0.10, sink: 0.27, back: 0.10, tilt: 14, lean: 30, chest: 14, neck: 12, chin: 8, el: [0.7, -0.7, -0.4], free: 'side' },
      Handle: { out: 0.13, ahead: 0.40, up: 0.44, sink: 0.13, back: 0.06, tilt: 9, lean: 22, chest: 10, neck: 8, chin: 9, el: [0.7, -0.7, -0.4], free: 'side' },
      Waist:  { out: 0.10, ahead: 0.40, up: 0.92, sink: 0.02, back: 0.02, tilt: 3, lean: 9, chest: 5, neck: 2, chin: 7, el: [0.6, -0.8, -0.4], free: 'hang' },
      Across: { out: -0.10, ahead: 0.22, up: 0.84, sink: 0.02, back: 0.01, tilt: 2, lean: 8, chest: 6, neck: 0, chin: 12, el: [0.8, -0.5, -0.4], free: 'hang' },
      /* on the chest: the back mount, then this far across, out from the back, and down its axis; the bow keeps the hand clear of the hip */
      Back:   { slung: [0.14, -0.01, -0.374], bow: { R: [0.12, -0.04], L: [-0.10, -0.20] }, sink: 0.01, back: 0, tilt: 0, lean: 5, chest: 3, neck: 0, chin: 6, el: [0.8, -1, -0.1], free: 'hang',
        /* a longer way round him than the others, with a long tool in the hand: more pictures, so that no step is wide */
        frames: 15, contact: 7, ms: 37, hand: { R: [0,0.092,0.2178,0.3934,0.6326,0.798,0.9144,1,0.9144,0.798,0.6326,0.3934,0.2178,0.092,0], L: [0,0.0906,0.2149,0.3898,0.6357,0.8008,0.9159,1,0.9159,0.8008,0.6357,0.3898,0.2149,0.0906,0] }, body: [0,0.16,0.36,0.57,0.76,0.9,0.98,1,0.98,0.9,0.76,0.57,0.36,0.16,0] },
    },
    /* the free hand in the crouch, world metres: low by the knee on its own side, the forearm hanging. High enough that a
       full pail hung from it (0.41 m under the palm) clears the ground, far enough out that the pail clears the leg. */
    side: [0.29, 0.33, 0.46], elSide: [0.15, -0.25, -1],
  };
  const NAMES = Object.keys(TUNABLES.reaches), CLIPS = [];
  for (const r of NAMES) for (const s of ['R', 'L']) CLIPS.push('pick' + r + '_' + s);
  for (const n of CLIPS) {
    if (C.ANIMS[n]) throw new Error('characterIsoRig13.pick.js: the rig already has ' + n);
    const T = TUNABLES.reaches[n.slice(4, -2)];
    C.ANIMS[n] = { frames: T.frames || TUNABLES.frames, ms: T.ms || TUNABLES.ms, oneShot: true };
    C.ANIM_MOUNT[n] = C.ANIM_MOUNT.idle;
  }
  const G = (s) => (s === 'L' ? -1 : 1), cp = (o) => JSON.parse(JSON.stringify(o));
  const define = C.definePoses;
  C.definePoses = function (fn) {
    return define.call(C, function (L) {
      const out = fn(L), IDLE = out.POSES.idle;
      for (const r of NAMES) for (const s of ['R', 'L']) {
        const n = 'pick' + r + '_' + s;
        if (out.POSES[n]) throw new Error('characterIsoRig13.pick.js: the pose library already has ' + n);
        out.POSES[n] = (u, I, K) => pose(L, IDLE, TUNABLES.reaches[r], s, n, u, I, K);
      }
      return out;
    });
  };
  const stooped = (I, K) => { const so = K.stoop || 0; return so ? { pelvis: I.pelvis, spine: Object.assign({}, I.spine, { pitch: (I.spine.pitch || 0) + so * 0.5 }),
    chest: Object.assign({}, I.chest, { pitch: (I.chest.pitch || 0) + so * 0.5 }) } : I; };
  function pose(L, IDLE, T, s, name, u, I, K) {
    const n = T.frames || TUNABLES.frames, f = Math.max(0, Math.min(n - 1, u * n)), at = (a) => { const i = Math.floor(f), j = Math.min(n - 1, i + 1); return a[i] + (a[j] - a[i]) * (f - i); };
    const h = at(T.hand ? T.hand[s] : TUNABLES.hand), b = at(T.body || TUNABLES.body), o = s === 'R' ? 'L' : 'R', k = K.k, D = K.D, sk = K.B.sk;
    const J = L.baseIntent(D); IDLE(0, J, K); for (const q of Object.keys(J)) I[q] = cp(J[q]);
    for (const q of ['pelvis', 'spine', 'chest', 'neck', 'head']) for (const a of ['yaw', 'pitch', 'roll']) if (typeof I[q][a] !== 'number') I[q][a] = 0;
    I.pelvis.p = [I.pelvis.p[0], I.pelvis.p[1] - T.back * k.l * b, I.pelvis.p[2] - T.sink * k.l * b];
    I.pelvis.pitch += T.tilt * b; I.spine.pitch += T.lean * b; I.chest.pitch += T.chest * b; I.neck.pitch -= T.neck * b; I.head.pitch += T.chin * b;
    const chestOf = (X) => L.bodyOf(stooped(X, K), K.B).Wc, shoulder = (q) => L.fkp(chestOf(I), sk.rest[sk.ix['shoulder_' + q]]);
    const arm = D.upper + D.fore + D.palmLen - 0.006;
    const behind = () => { const r = sk.rest[sk.ix.back]; return L.fkp(chestOf(I), [T.slung[0], r[1] + T.slung[1], r[2] + T.slung[2]]); };
    let mark = T.slung ? behind() : [G(s) * T.out * k.x, T.ahead * k.a / 1.33, T.up];
    /* a mark past the arm's length is met by bending further, never by a longer arm (rig 10.1's rule) */
    const on = () => L.vlerp(L.fkp(chestOf(I), J.arms[s].c), mark, h);   /* where the hand is on this frame */
    let short = L.vlen(L.vsub(on(), shoulder(s))) - arm;
    if (h > 0.5 && !T.slung) for (let i = 0; i < 24 && short > 0; i++) { I.spine.pitch += 1.2 * b; I.pelvis.p[2] -= 0.008 * k.l * b; short = L.vlen(L.vsub(on(), shoulder(s))) - arm; }
    const go = (q, w, t, el0, el1) => { const c = J.arms[q].c; if (t <= 0) { I.arms[q] = { c: c.slice() }; return; }
      let p = L.vlerp(L.fkp(chestOf(I), c), w, t); if (T.bow && q === s) { const y = Math.sin(Math.PI * t); p = L.vadd(p, [T.bow[s][0] * y, T.bow[s][1] * y, 0]); } const sh = shoulder(q), d = L.vsub(p, sh), dl = L.vlen(d); if (dl > arm) p = L.vadd(sh, L.vmul(d, arm / dl));
      I.arms[q] = { w: p, el: L.vlerp(el0, el1, t) }; };
    const hang = (q) => [G(q) * 0.12, -1, -0.1];
    go(s, mark, h, hang(s), [G(s) * T.el[0], T.el[1], T.el[2]]);
    if (T.free === 'side') go(o, [G(o) * TUNABLES.side[0] * k.x, TUNABLES.side[1] * k.l / 1.64, TUNABLES.side[2]], at(TUNABLES.free), hang(o), [G(o) * TUNABLES.elSide[0], TUNABLES.elSide[1], TUNABLES.elSide[2]]);
    I.face = { eyes: 'open', brows: 'flat', mouth: 'flat' };
    I.pins.pick = { hand: s, mark: mark.map((x) => +x.toFixed(4)), met: Math.round(f) === (T.contact || TUNABLES.contact), shortMm: Math.round(Math.max(0, short) * 1000) };
    I.meta.handoff = { from: 'idle f0', to: 'idle f0' };
  }
  C.PICK = { VERSION: '1.2.0', clips: CLIPS, TUNABLES };
})(typeof globalThis !== 'undefined' ? globalThis : this);

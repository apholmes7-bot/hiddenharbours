/* RIG 12 ADD-ON: THE CLOSED HOLD (globalThis.CharacterIso13.TAVERN_HOLD), built on the tavern add-on.

   WHAT IT IS. A couple waltzing in closed hold, face to face: his right hand at her back, her left on his upper arm, the joined
   hands out to the side. Twelve clips: the lead's and the follow's loop (six beats, four frames a beat, the tavern's waltz tempo),
   a one-bar step-in and step-out for each, and the same six mirrored (the joined hands out to the other side). The two dancers are
   two sprites on two spots, played together frame for frame from the music's clock.

   WHY A FILE OF ITS OWN. The game takes the tavern add-on (characterIsoRig13.tavern.js) by its version and its clip list, and bakes
   every clip it names into the villagers' skins; a clip added to that file would change what the game has already baked. This file
   adds its clips beside the tavern's instead, so the tavern add-on and its clip index stay as the game took them; the game takes
   these when it loads this file (and re-bakes the skins).

   LOAD ORDER. characterIsoRig13.js, THEN characterIsoRig13.tavern.js, THEN this file, THEN characterIsoRig13.poses.js. Like the
   tavern add-on it wraps CharacterIso13.definePoses, so the pose library's POSES and POST tables gain these clips when it registers;
   loaded after the poses, or without the tavern add-on, it refuses (a thrown error) rather than half-install. It poses with the
   tavern add-on's own helpers (CharacterIso13.TAVERN.lib) and its waltz tempo and step numbers (TAVERN.TUNABLES.tempo, .dance).

   THE CLIPS. CLIPS below, as the tavern's: frames, ms, one-shot or loop, group 'dance', base 'stand', no props, beats per loop for
   the loops, ends for the step-in and step-out, and the partner clip. Every clip is mount 'free'. Every frame writes pins.tavern
   as the tavern clips do (phase, progress, contact, and on the loops beat, feet and turn_deg), plus partner: { role, facing
   'opposite', offset_m, mirrored, clip }.

   BODIES. Every grown-up body; TUNABLES.notFor leaves children out (the reason is there). fits(clip, build) says which.

   EXPORTS (append-only): CharacterIso13.TAVERN_HOLD = { VERSION, of, CLIPS, clips, sides, joined, TUNABLES, fits(clip, build),
   offset_m, mirroredOffset_m, place(facing, mirrored), made, BAR_FRAMES }. No number below is used anywhere but through TUNABLES. */
(function (root) {
  'use strict';
  const C = root.CharacterIso13;
  if (!C) throw new Error('characterIsoRig13.tavernHold.js: load characterIsoRig13.js first');
  if (C.posesLoaded) throw new Error('characterIsoRig13.tavernHold.js: load it BEFORE characterIsoRig13.poses.js (rig, then tavern, then hold, then poses)');
  if (!C.TAVERN || !C.TAVERN.lib) throw new Error('characterIsoRig13.tavernHold.js: load characterIsoRig13.tavern.js (1.2.0, with lib) first');
  if (C.TAVERN_HOLD) return;
  const VERSION = '1.0.0', OF = 'characterIsoRig13 ' + C.revision + ', tavern ' + C.TAVERN.VERSION;
  const X_ = C.TAVERN.lib, { base, copyIntent, cp, pin, reach, blendTo, face, beatPin, post, lerp, seg, r4, tOf } = X_;

  /* ---- every number the hold is made from (metres, degrees) ---- */
  const TUNABLES = {
    /* the closed hold, face to face. offset: the follow's pivot from the lead's in his own frame (to his right, ahead of him); she faces the
       other way, so his pivot is at the same offset in hers. box: the pair's box step (not scaled: both must travel alike), centred on the
       spots. turn: the pair's turn at each step (deg, clockwise seen from above), times turnSteps on the beat the step lands; back to none by
       the loop's end. The hands are places of the pair, at rest, in the lead's frame (heights are metres off the floor and do not scale, so a
       short and a tall partner meet): joined, his left and her right, out to his left side; back, his right palm on her left shoulder
       blade; arm, her left palm on his right upper arm. el: each hand's elbow pole (chest frame). look: the head's turn to the dancer's own
       left, lean: the follow's lean back (deg). step: the step-in's clock (shares of the clip; the step-out is the step-in played back):
       the hands up into the hold, the first foot to its place, the second foot's step onto the loop's frame 0. place: the lead's facing
       (deg, 0 = N, clockwise; the follow faces the other way) each hold is made to be seen at: there the follow's spot is 10 px across
       and 3 px down the screen from the lead's (whole pixels, which is why the offset has five places), she is the southern of the two
       and draws in front, and the two sprites cover each other least wrongly of the eight facings */
    hold: { offset: [0.11784, 0.32411], place: { normal: 225, mirrored: 135 }, box: { fwd: 0.22, side: 0.20 }, turn: 11, turnSteps: [0, 1, 2, 2, 1, 0], sway: 2,
      joined: [-0.44, 0.18, 1.40], back: [0.19, 0.43, 1.10], arm: [0.25, 0.07, 1.24],
      el: { lead: { L: [-0.35, -0.20, -0.90], R: [0.85, -0.10, -0.50] }, follow: { L: [-0.55, -0.45, -0.70], R: [0.70, -0.25, -0.65] } },
      look: { lead: 14, follow: 22 }, lean: { follow: 4 }, step: { hands: [0.0, 0.55], first: [0.12, 0.42], second: [0.58, 0.96], body: [0.05, 1.0] } },
    notFor: {
      hold: { ages: ['child'], why: 'the closed hold is set at grown-up heights (the joined hands at 1.40 m, the hand on the back at 1.10 m, above a child\'s shoulder): a child in hold needs clips of its own' } } };
  const H = TUNABLES.hold, DN = C.TAVERN.TUNABLES.dance, TPO = C.TAVERN.TUNABLES.tempo, BPL = TPO.beatsPerBar * TPO.bars, DEG = Math.PI / 180;
  const WALKW = (K) => C.TAVERN.TUNABLES.walk.width * K.k.f;
  const BEAT_FRAMES = C.TAVERN.BEAT_FRAMES, BEAT_MS = C.TAVERN.BEAT_MS, BPL0 = BPL, BAR_FRAMES = TPO.beatsPerBar * TPO.framesPerBeat;
  const CLIPS = {
    danceHoldLead:  { frames: BEAT_FRAMES, ms: BEAT_MS, group: 'dance', base: 'stand', props: [], beats: BPL0, notFor: 'hold', dance: 'waltz in closed hold, face to face, a turning box step', role: 'lead', partner: 'danceHoldFollow' },
    danceHoldFollow:{ frames: BEAT_FRAMES, ms: BEAT_MS, group: 'dance', base: 'stand', props: [], beats: BPL0, notFor: 'hold', dance: 'waltz in closed hold, face to face, a turning box step', role: 'follow', partner: 'danceHoldLead' },
    danceHoldInLead:   { frames: BAR_FRAMES, ms: BEAT_MS, oneShot: true, group: 'dance', base: 'stand', props: [], ends: ['idle f0', 'danceHoldLead f0'], notFor: 'hold', dance: 'takes the hold', role: 'lead', partner: 'danceHoldInFollow' },
    danceHoldInFollow: { frames: BAR_FRAMES, ms: BEAT_MS, oneShot: true, group: 'dance', base: 'stand', props: [], ends: ['idle f0', 'danceHoldFollow f0'], notFor: 'hold', dance: 'takes the hold', role: 'follow', partner: 'danceHoldInLead' },
    danceHoldOutLead:  { frames: BAR_FRAMES, ms: BEAT_MS, oneShot: true, group: 'dance', base: 'stand', props: [], ends: ['danceHoldLead f0', 'idle f0'], notFor: 'hold', dance: 'lets go of the hold', role: 'lead', partner: 'danceHoldOutFollow' },
    danceHoldOutFollow:{ frames: BAR_FRAMES, ms: BEAT_MS, oneShot: true, group: 'dance', base: 'stand', props: [], ends: ['danceHoldFollow f0', 'idle f0'], notFor: 'hold', dance: 'lets go of the hold', role: 'follow', partner: 'danceHoldOutLead' },
    danceHoldLeadMirrored:  { frames: BEAT_FRAMES, ms: BEAT_MS, group: 'dance', base: 'stand', props: [], beats: BPL0, notFor: 'hold', dance: 'waltz in closed hold, mirrored (the joined hands out to his right, the follow to his left)', role: 'lead', partner: 'danceHoldFollowMirrored' },
    danceHoldFollowMirrored:{ frames: BEAT_FRAMES, ms: BEAT_MS, group: 'dance', base: 'stand', props: [], beats: BPL0, notFor: 'hold', dance: 'waltz in closed hold, mirrored (the joined hands out to his right, the follow to his left)', role: 'follow', partner: 'danceHoldLeadMirrored' },
    danceHoldInLeadMirrored:   { frames: BAR_FRAMES, ms: BEAT_MS, oneShot: true, group: 'dance', base: 'stand', props: [], ends: ['idle f0', 'danceHoldLeadMirrored f0'], notFor: 'hold', dance: 'takes the mirrored hold', role: 'lead', partner: 'danceHoldInFollowMirrored' },
    danceHoldInFollowMirrored: { frames: BAR_FRAMES, ms: BEAT_MS, oneShot: true, group: 'dance', base: 'stand', props: [], ends: ['idle f0', 'danceHoldFollowMirrored f0'], notFor: 'hold', dance: 'takes the mirrored hold', role: 'follow', partner: 'danceHoldInLeadMirrored' },
    danceHoldOutLeadMirrored:  { frames: BAR_FRAMES, ms: BEAT_MS, oneShot: true, group: 'dance', base: 'stand', props: [], ends: ['danceHoldLeadMirrored f0', 'idle f0'], notFor: 'hold', dance: 'lets go of the mirrored hold', role: 'lead', partner: 'danceHoldOutFollowMirrored' },
    danceHoldOutFollowMirrored:{ frames: BAR_FRAMES, ms: BEAT_MS, oneShot: true, group: 'dance', base: 'stand', props: [], ends: ['danceHoldFollowMirrored f0', 'idle f0'], notFor: 'hold', dance: 'lets go of the mirrored hold', role: 'follow', partner: 'danceHoldOutLeadMirrored' },
  };
  const CLIP_NAMES = Object.keys(CLIPS);
  /* whether a clip is made for a build (a preset name, a build object, or the rig's built body) */
  const fits = (clip, build) => { const c = CLIPS[clip]; if (!c) throw new Error('characterIsoRig13.tavernHold.js: no clip ' + clip); if (!c.notFor) return true;
    const B = C.buildOf(build), age = B.b && B.b.age; return TUNABLES.notFor[c.notFor].ages.indexOf(age) < 0; };

  // ---- install: the names in the rig's tables now, the poses when the library registers ----
  for (const n of CLIP_NAMES) { if (C.ANIMS[n]) throw new Error('characterIsoRig13.tavernHold.js: rig 12 already has ' + n);
    const c = CLIPS[n]; C.ANIMS[n] = c.oneShot ? { frames: c.frames, ms: c.ms, oneShot: true } : { frames: c.frames, ms: c.ms }; C.ANIM_MOUNT[n] = 'free'; }
  const define = C.definePoses;
  C.definePoses = function (fn) {
    return define.call(C, function (lib) {
      const out = fn(lib);
      out.POST = out.POST || {};
      for (const n of CLIP_NAMES) {
        if (out.POSES[n] || out.POST[n]) throw new Error('characterIsoRig13.tavernHold.js: the pose library already has ' + n);
        out.POSES[n] = (u, I, K) => POSE[n](u, I, K); out.POST[n] = (S, P, Hh) => post(n, S, P, Hh);
      }
      return out;
    });
  };
  const POSE = {};
  /* a loop's frame 0, posed (the step-in ends on it) */
  const loopAt = (K, name) => { const J = X_.pose().baseIntent(K.D); POSE[name](0, J, K); return J; };

  /* ---------------- the closed hold: face to face, his right hand at her back, the joined hands out to his left ----------------
     One pair frame, the lead's own: his pivot at the origin, hers at H.offset, she faces the other way (so his pivot is at H.offset in her
     frame too). He steps the box forward (L forward, R side, L close; R back, L side, R close) and she the same box backward, foot for foot
     (his left forward is her right back), so the pair moves as one body. It turns clockwise by H.turn x turnSteps as each step lands, about
     the pair's middle (half way between the two pelvises, wherever the box has taken them), and is back where it began, unturned, by the
     loop's end: each dancer stays on a fixed spot. A foot takes the pair's turn, about the pair's middle, of the beat it lands on and keeps it
     while it is down, so no planted foot slides; the body turns with the moving foot. Every hand target is a place of the pair at rest, in
     the lead's frame (the follow takes the same place in hers), carried with the pair, so the joined hands meet and the palms rest where the
     partner is on every frame. The mirrored hold is the whole of it seen in a mirror (x for -x, left for right, the turn the other way):
     the joined hands out to his right, his left hand at her back, the follow to his left. */
  const OTHER = { L: 'R', R: 'L' };
  /* the pair as one side or the other: mx -1 for the mirrored hold */
  const sideOf = (mir) => { const mx = mir ? -1 : 1, off = [mx * H.offset[0], H.offset[1]]; return { mir: !!mir, mx, off, hc: [off[0] / 2, off[1] / 2] }; };
  const turnAt = (X, b) => X.mx * H.turn * H.turnSteps[((b % BPL) + BPL) % BPL];
  /* a point of the pair in the dancer's own frame, unturned, where it is once the pair, moved by its box (m, the dancer's own), has turned by
     th (deg, clockwise from above) about its middle */
  const turnPt = (X, p, th, m) => { const a = th * DEG, c = Math.cos(a), s = Math.sin(a), o = [X.hc[0] + m[0], X.hc[1] + m[1]], x = p[0] - o[0], y = p[1] - o[1];
    const q = [o[0] + x * c + y * s, o[1] - x * s + y * c]; return p.length > 2 ? q.concat([p[2]]) : q; };
  const midOf = (f) => [(f.L[0] + f.R[0]) / 2, (f.L[1] + f.R[1]) / 2];
  /* the feet on each beat: the box centred on the spot (mirrored: x for -x, left for right); the follow's is his, point for point through
     her pivot, left for right */
  function holdFeet(K, lead, X) { const w = WALKW(K), S = H.box.fwd, D = H.box.side, m = [D / 2, S / 2];
    let box = [{ L: [-w, S], R: [w, 0] }, { L: [-w, S], R: [w + D, S] }, { L: [-w + D, S], R: [w + D, S] }, { L: [-w + D, S], R: [w + D, 0] }, { L: [-w, 0], R: [w + D, 0] }, { L: [-w, 0], R: [w, 0] }]
      .map((f) => ({ L: [f.L[0] - m[0], f.L[1] - m[1]], R: [f.R[0] - m[0], f.R[1] - m[1]] }));
    if (X.mir) box = box.map((f) => ({ L: [-f.R[0], f.R[1]], R: [-f.L[0], f.L[1]] }));
    return lead ? box : box.map((f) => ({ L: [-f.R[0], -f.R[1]], R: [-f.L[0], -f.L[1]] })); }
  /* the beat a foot landed on, standing where it is on beat b */
  function landedOn(FT, b, s) { for (let i = 0; i < BPL; i++) { const c = ((b - i) % BPL + BPL) % BPL, p = (c + BPL - 1) % BPL;
      if (Math.hypot(FT[c][s][0] - FT[p][s][0], FT[c][s][1] - FT[p][s][1]) > 1e-9) return c; } return b; }
  /* the feet at u (the moving foot in the half beat before it lands, lifted), each turned with the pair as it landed; Q the feet unturned,
     th the body's turn */
  function holdStep(FT, u, K, X) { const x = u * BPL, n = Math.ceil(x - 1e-9), b1 = n % BPL, b0 = (b1 + BPL - 1) % BPL, frac = 1 - (n - x);
    const P = {}, Q = {}, yaw = {}, moving = { L: 0, R: 0 };
    for (const s of ['L', 'R']) { const a = FT[b0][s], b = FT[b1][s], mv = Math.hypot(b[0] - a[0], b[1] - a[1]) > 1e-6, k = mv ? seg(frac, 0.5, 1) : 0;
      const la = landedOn(FT, b0, s), lb = landedOn(FT, b1, s), ta = turnAt(X, la), tb = turnAt(X, lb), pa = turnPt(X, a, ta, midOf(FT[la])), pb = turnPt(X, b, tb, midOf(FT[lb]));
      Q[s] = [lerp(a[0], b[0], k), lerp(a[1], b[1], k)];
      P[s] = [lerp(pa[0], pb[0], k), lerp(pa[1], pb[1], k), K.D.ankle + (mv ? DN.lift * K.k.l * Math.sin(Math.PI * k) : 0)];
      yaw[s] = lerp(ta, tb, k); moving[s] = mv && k > 0 && k < 1 ? 1 : 0; }
    return { P, Q, yaw, moving, th: lerp(turnAt(X, b0), turnAt(X, b1), seg(frac, 0.5, 1)) }; }
  /* which place of the pair each hand goes to (mirrored: the other hand), and what it is on */
  const HOLD_HANDS = { lead: { L: 'joined', R: 'back' }, follow: { L: 'arm', R: 'joined' } };
  const HOLD_ON = { joined: 'partner\'s hand', back: 'partner\'s back', arm: 'partner\'s arm' };
  const handPlace = (lead, s, X) => HOLD_HANDS[lead ? 'lead' : 'follow'][X.mir ? OTHER[s] : s];
  const handEl = (lead, s, X) => { const e = H.el[lead ? 'lead' : 'follow'][X.mir ? OTHER[s] : s]; return X.mir ? [-e[0], e[1], e[2]] : e.slice(); };
  /* the hold's hands: each palm to its place of the pair, the pair moved by c (the dancer's own box, unturned) and turned by th */
  const holdTarget = (lead, s, c, th, X) => { const v = H[handPlace(lead, s, X)], p = lead ? [X.mx * v[0], v[1], v[2]] : [X.off[0] - X.mx * v[0], X.off[1] - v[1], v[2]];
    return turnPt(X, [p[0] + c[0], p[1] + c[1], p[2]], th, c); };
  /* the trunk in hold: the follow leans back a little; both look over the partner's right shoulder (to their own left; mirrored, right) */
  function holdTrunk(I, lead, X) { const role = lead ? 'lead' : 'follow';
    I.head.yaw -= X.mx * H.look[role]; I.neck.yaw -= X.mx * H.look[role] * 0.3;
    if (!lead) { I.spine.pitch -= H.lean.follow * 0.6; I.chest.pitch -= H.lean.follow * 0.4; I.head.pitch -= H.lean.follow * 0.5; } }
  const holdName = (lead, X, kind) => 'danceHold' + (kind || '') + (lead ? 'Lead' : 'Follow') + (X.mir ? 'Mirrored' : '');
  function holdPin(I, lead, X, extra) { const P = pin(I, extra);
    P.partner = { role: lead ? 'follow' : 'lead', facing: 'opposite', offset_m: r4(X.off), mirrored: X.mir, clip: holdName(!lead, X),
      note: 'the partner\'s pivot is offset_m from this one in this dancer\'s own frame (x right, y ahead); the partner faces the other way' };
    return P; }
  function hold(u, I, K, lead, mir) {
    const X = sideOf(mir); copyIntent(I, base(K, 'idle', 0)); const FT = holdFeet(K, lead, X), F = holdStep(FT, u, K, X), x = u * TPO.bars;
    for (const s of ['L', 'R']) { I.legs[s] = Object.assign({}, I.legs[s], { p: F.P[s], pitch: 0, yaw: (I.legs[s].yaw || 0) + F.yaw[s] }); I.plant[s] = !F.moving[s]; }
    /* the pair's own box, unturned: the middle of the feet; the pelvis is that, turned with the pair, and turns with it */
    const c = [lerp(F.Q.L[0], F.Q.R[0], 0.5), lerp(F.Q.L[1], F.Q.R[1], 0.5)], pc = turnPt(X, c, F.th, c);
    I.pelvis.p[0] = pc[0]; I.pelvis.p[1] = pc[1]; I.pelvis.yaw += F.th;
    I.pelvis.p[2] += -DN.fall * K.k.l * (0.5 + 0.5 * Math.cos(2 * Math.PI * x));
    I.spine.roll += X.mx * H.sway * Math.sin(2 * Math.PI * x); I.head.roll -= X.mx * H.sway * 0.5 * Math.sin(2 * Math.PI * x);
    holdTrunk(I, lead, X);
    I.want = {}; for (const s of ['L', 'R']) reach(I, K, s, holdTarget(lead, s, c, F.th, X), handEl(lead, s, X));
    face(I, 'open', 'up', 'smile');
    const P = holdPin(I, lead, X, { phase: 'hold', progress: +u.toFixed(3), beat: beatPin(u), feet: { L: r4(F.P.L), R: r4(F.P.R) }, turn_deg: +F.th.toFixed(3) });
    for (const s of ['L', 'R']) P.contact[s] = { on: HOLD_ON[handPlace(lead, s, X)], at: r4(I.want[s]) };
    I.meta.handoff = { from: 'idle f0 (by ' + holdName(lead, X, 'In') + ')', to: 'idle f0 (by ' + holdName(lead, X, 'Out') + ')' };
  }
  /* into the hold from idle f0, ending on the loop's frame 0 exactly: the hands come up into the hold, the first foot goes to its place, then the
     second steps onto the loop's downbeat (his left forward, her right back; mirrored, his right and her left); the step-out is the same clip
     played backward. Both partners run the same clock, and the hands' places are the pair's (moved by the pair's own box, which both share),
     so the joined hands meet as one. */
  function holdIn(u, I, K, lead, mir, back) {
    const X = sideOf(mir), name = holdName(lead, X, back ? 'Out' : 'In'), loop = holdName(lead, X);
    const St = H.step; let t = tOf(u, CLIPS[name].frames); if (back) t = 1 - t;
    const J0 = base(K, 'idle', 0), J1 = loopAt(K, loop), T1 = J1.pins.tavern;
    const extra = { phase: t <= 0 ? 'stand' : t >= 1 ? 'hold' : (back ? 'let go' : 'take hold'), progress: +(back ? 1 - t : t).toFixed(3) };
    I.meta.handoff = back ? { from: loop + ' f0', to: 'idle f0' } : { from: 'idle f0', to: loop + ' f0' };
    if (t >= 1) { copyIntent(I, J1); I.want = cp(J1.want || {}); const P = holdPin(I, lead, X, extra); P.contact = cp(T1.contact); P.feet = cp(T1.feet); P.turn_deg = 0; return; }
    copyIntent(I, J0); X_.pose().blendIntent(I, J1, seg(t, St.body[0], St.body[1]));
    /* the feet: the first (his right, her left; mirrored, the other) to its place, then the second steps (lifted) */
    const first = (lead !== X.mir) ? 'R' : 'L', ks = { [first]: seg(t, St.first[0], St.first[1]), [OTHER[first]]: seg(t, St.second[0], St.second[1]) };
    for (const s of ['L', 'R']) { const a = J0.legs[s], b = J1.legs[s], k = ks[s];
      I.legs[s] = Object.assign({}, a, { p: [lerp(a.p[0], b.p[0], k), lerp(a.p[1], b.p[1], k), lerp(a.p[2], b.p[2], k) + DN.lift * K.k.l * Math.sin(Math.PI * k)], yaw: lerp(a.yaw || 0, b.yaw || 0, k), pitch: 0 });
      I.plant[s] = k <= 0 || k >= 1; }
    const kf = (ks.L + ks.R) / 2; I.pelvis.p[0] = lerp(J0.pelvis.p[0], J1.pelvis.p[0], kf); I.pelvis.p[1] = lerp(J0.pelvis.p[1], J1.pelvis.p[1], kf);
    /* the hands: from the hang toward the hold's places, the pair's box taken as far as the feet have gone */
    const kh = seg(t, St.hands[0], St.hands[1]), c1 = midOf(holdFeet(K, lead, X)[0]), c = [c1[0] * kf, c1[1] * kf];
    I.want = {}; for (const s of ['L', 'R']) { blendTo(I, K, s, J0, holdTarget(lead, s, c, 0, X), kh, handEl(lead, s, X)); if (kh < 1) I.want[s] = null; }
    face(I, t < 0.5 ? J0.face.eyes : 'open', t < 0.5 ? J0.face.brows : 'up', t < 0.5 ? J0.face.mouth : 'smile');
    const P = holdPin(I, lead, X, extra);
    if (kh >= 1) for (const s of ['L', 'R']) P.contact[s] = { on: HOLD_ON[handPlace(lead, s, X)], at: r4(I.want[s]) };
  }
  /* where the follow's spot is from the lead's, for a lead facing f (deg, 0 = N, clockwise; the follow faces f + 180): ground metres east and
     north, the offset the game adds to the lead's spot (x east, y north at the ground's depth scale, sin ELEV), screen pixels (x right, y
     down), and which of the two is the southern (it draws in front: two sprites, the nearer one over) */
  function holdPlace(f, mirrored) { const off = sideOf(mirrored).off, a = f * DEG, se = Math.sin(C.ELEV * DEG);
    const east = off[0] * Math.cos(a) + off[1] * Math.sin(a), north = -off[0] * Math.sin(a) + off[1] * Math.cos(a);
    return { leadFacing_deg: f, followFacing_deg: (f + 180) % 360, ground_m: r4([east, north]), world: [+east.toFixed(5), +(north * se).toFixed(5)],
      px: [+(east * C.PX).toFixed(3), +(-north * se * C.PX).toFixed(3)], front: north < 0 ? 'follow' : 'lead' }; }
  for (const mir of [false, true]) for (const lead of [true, false]) { const X = sideOf(mir);
    POSE[holdName(lead, X)] = (u, I, K) => hold(u, I, K, lead, mir);
    POSE[holdName(lead, X, 'In')] = (u, I, K) => holdIn(u, I, K, lead, mir, false);
    POSE[holdName(lead, X, 'Out')] = (u, I, K) => holdIn(u, I, K, lead, mir, true); }

  C.TAVERN_HOLD = { VERSION, of: OF, CLIPS, clips: CLIP_NAMES.slice(), TUNABLES, fits, BAR_FRAMES,
    sides: { normal: ['danceHoldLead', 'danceHoldFollow', 'danceHoldInLead', 'danceHoldInFollow', 'danceHoldOutLead', 'danceHoldOutFollow'],
      mirrored: ['danceHoldLeadMirrored', 'danceHoldFollowMirrored', 'danceHoldInLeadMirrored', 'danceHoldInFollowMirrored', 'danceHoldOutLeadMirrored', 'danceHoldOutFollowMirrored'] },
    joined: { normal: { lead: 'L', follow: 'R' }, mirrored: { lead: 'R', follow: 'L' } },
    offset_m: H.offset.slice(), mirroredOffset_m: sideOf(true).off, place: holdPlace, made: { normal: holdPlace(H.place.normal, false), mirrored: holdPlace(H.place.mirrored, true) } };
})(typeof globalThis !== 'undefined' ? globalThis : window);

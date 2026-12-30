/* RIG 12 ADD-ON: THE STAGE'S BASS AND THE KITCHEN'S POT (globalThis.CharacterIso12.TAVERN_STAGE).

   WHAT IT IS. Three clips beside the tavern-life add-on (rig12-tavern-clips/Art/characterIsoRig12.tavern.js), in its form:
     playBass     standing, an upright bass on its endpin before him, the left hand on the neck, the right plucking: a six-beat loop
                  on the tavern's waltz clock, plucked on beats 1 and 4 (each bar's downbeat)
     stirPot      the keeper at the kitchen range, the right hand stirring a pot with a long wooden spoon, the left at his side:
                  a six-beat loop on the same clock, one turn of the pot a bar
     tasteSpoon   a one-shot out of and back into stirPot's frame 0: the spoon up to the mouth, a sip, a nod, and back in the pot
   Rig 12, its pose library and the tavern add-on are untouched: this file adds three clip names to the rig's tables and three poses
   to its pose library, nothing else. The tavern add-on is not edited (the game takes its 38 clips by count).

   LOAD ORDER. characterIsoRig12.js, characterIsoRig12.tavern.js, THEN this file, THEN characterIsoRig12.poses.js. It needs the
   tavern add-on (the tempo and the 3 x 3 maths are its own, read from CharacterIso12.TAVERN) and refuses to load without it, or
   after the poses.

   PINS. Every frame writes pins.tavern in the tavern add-on's own shape, so whatever draws that add-on's props draws these:
     props    the pieces in play: { piece, hand, held, p, R }. The spoon is held (hand 'R': p is the solved palm). The bass RESTS
              (hand null): it stands on the floor on its endpin, p is its grip point (the left hand's place on the neck) and R its
              attitude, figure frame. The pieces are in Art/tavernStageProps.js.
     contact  the hands on something this frame. surface: what the clip assumes of the room (the bass's endpin on the floor; the
              range's top and the pot on it). beat: as the band's clips write it. phase, progress.
   The pot and the range are furniture (tavern-stage-and-kitchen-kit: kitchenRange, cookPot), not hand props: the clip only says
   where it takes the pot to be (surface.range.pot).

   BODIES. Made for every adult and elder build; not for children (TUNABLES.notFor: the bass's neck and the pot's rim are out of
   a child's reach). fits(clip, build) says which.

   EXPORTS (append-only): CharacterIso12.TAVERN_STAGE = { VERSION, of, CLIPS, clips, groups, TUNABLES, props(clip, k, build),
   fits(clip, build), BEAT_MS, BEAT_FRAMES }. No number below is used anywhere but through TUNABLES. */
(function (root) {
  'use strict';
  const C = root.CharacterIso12;
  if (!C) throw new Error('characterIsoRig12.tavernStage.js: load characterIsoRig12.js first');
  if (!C.TAVERN) throw new Error('characterIsoRig12.tavernStage.js: load characterIsoRig12.tavern.js first (rig, tavern, tavernStage, then poses)');
  if (C.posesLoaded) throw new Error('characterIsoRig12.tavernStage.js: load it BEFORE characterIsoRig12.poses.js (rig, tavern, tavernStage, then poses)');
  if (!/^12\./.test(C.revision)) throw new Error('characterIsoRig12.tavernStage.js: written for rig 12, found ' + C.revision);
  if (C.TAVERN_STAGE) return;
  const VERSION = '1.0.0', OF = 'characterIsoRig12 ' + C.revision + ', tavern add-on ' + C.TAVERN.VERSION;
  const TV = C.TAVERN, TT = TV.TUNABLES, mat3 = TV.mat3;

  /* ---- every number the clips are made from (metres, degrees; heights of things in the room do not scale) ---- */
  const TUNABLES = {
    tempo: TT.tempo,                                                    // the tavern's slow waltz: 66 bpm, 3/4, two bars a loop, four frames a beat
    /* the hand props' sizes this file needs (tavernStageProps.js DIMS and anchors; the checker gates that they agree) */
    props: { bass: { pin: [0, -0.04, -1.40], pluck: [0, 0.095, -0.32], top: 0.40 }, spoon: { bowl: 0.30 } },
    /* the bass: where its endpin stands (from his pivot: x right, y ahead; scaled to the arm), how its axis leans (up the neck) and where its
       front faces; how the body keeps time; the pluck (the hand springs off the string along the piece's own right, front and up, over the
       first `off` of the bar, hangs, and is back on the string from `back` to the next downbeat); the left hand's shift down the neck in the
       second bar; the elbows' poles */
    bass: { sway: 1.2, dip: 0.003, nod: 2.5, pin: [-0.22, 0.36], axis: [0.03, -0.20, 1.0], front: [0.50, 0.85, 0], chestYaw: -8, headYaw: -12, headPitch: 5,
      pluck: { out: [0.075, 0.035, 0.05], off: 0.10, back: 0.70 }, shift: 0.07, elL: [-0.7, -0.5, -0.5], elR: [0.6, -0.6, -0.5] },
    /* the keeper at the range (tavern-stage-and-kitchen-kit kitchenRange, cookPot): the range's top, its front edge ahead of his pivot, the
       pot's centre (x right, y ahead; scaled to the arm), the pot's size; his lean and his look down into the pot; the stir (the bowl's
       circle, how far under the rim it runs, the spoon's attitude from the hand down to the bowl, turns a loop, the shoulders' turn with
       it); the taste (the bowl's place from the mouth, the spoon's attitude there, the lift on the way, the head back to sip, the nod
       after, and the clock as shares of the clip) */
    cook: { topZ: TT.room.stoveTopZ, edge: 0.21, pot: [0.10, 0.47], potR: 0.15, potH: 0.20, lean: 9, headPitch: 14,
      stir: { r: 0.07, under: 0.05, dir: [-0.10, 0.17, -0.22], turns: 2, chestYaw: 2.5 },
      taste: { at: [0, 0.035, -0.012], dir: [-0.40, -0.85, 0.30], arc: 0.05, headBack: 7, nod: 6, clock: { lift: [0.06, 0.36], sip: [0.38, 0.60], nod: [0.58, 0.74], lower: [0.66, 0.96] } },
      elR: [0.7, -0.6, -0.4], elTaste: [0.8, 0.1, -0.6] },
    reachRef: TT.reachRef,
    /* the ages a clip is not made for, and why */
    notFor: { bass: { ages: ['child'], why: 'the bass stands 1.8 m and the left hand\'s place on its neck is 1.37 m up: over a child\'s head; a child needs a smaller instrument' },
      range: { ages: ['child'], why: 'the pot\'s rim on the range is 1.02 m up, at a child\'s chest: a child cannot stir down into it' } },
  };

  /* ---- the clip table ---- */
  const T0 = TUNABLES.tempo, BEAT_MS = TV.BEAT_MS, BEAT_FRAMES = TV.BEAT_FRAMES, BPL = T0.beatsPerBar * T0.bars;
  const CLIPS = {
    playBass:   { frames: BEAT_FRAMES, ms: BEAT_MS, group: 'band', base: 'stand', props: ['upright_bass'], beats: BPL, plucksOnBeats: [1, 4], notFor: 'bass' },
    stirPot:    { frames: BEAT_FRAMES, ms: BEAT_MS, group: 'kitchen', base: 'stand', props: ['spoon'], beats: BPL, notFor: 'range' },
    tasteSpoon: { frames: 22, ms: 100, oneShot: true, group: 'kitchen', base: 'stand', props: ['spoon'], ends: ['stirPot f0', 'stirPot f0'], notFor: 'range' },
  };
  const CLIP_NAMES = Object.keys(CLIPS);
  const fits = (clip, build) => { const c = CLIPS[clip]; if (!c) throw new Error('characterIsoRig12.tavernStage.js: no clip ' + clip); if (!c.notFor) return true;
    const B = C.buildOf(build), age = B.b && B.b.age; return TUNABLES.notFor[c.notFor].ages.indexOf(age) < 0; };
  const groups = {}; for (const n of CLIP_NAMES) (groups[CLIPS[n].group] = groups[CLIPS[n].group] || []).push(n);

  // ---- install: the names in the rig's tables now, the poses when the library registers ----
  for (const n of CLIP_NAMES) { if (C.ANIMS[n]) throw new Error('characterIsoRig12.tavernStage.js: rig 12 already has ' + n);
    const c = CLIPS[n]; C.ANIMS[n] = c.oneShot ? { frames: c.frames, ms: c.ms, oneShot: true } : { frames: c.frames, ms: c.ms }; C.ANIM_MOUNT[n] = 'free'; }
  let L = null, BASE = null;
  const define = C.definePoses;
  C.definePoses = function (fn) {
    return define.call(C, function (lib) {
      const out = fn(lib); L = lib; BASE = out.POSES;
      if (!BASE.idle) throw new Error('characterIsoRig12.tavernStage.js: the pose library has no idle');
      out.POST = out.POST || {};
      for (const n of CLIP_NAMES) {
        if (out.POSES[n] || out.POST[n]) throw new Error('characterIsoRig12.tavernStage.js: the pose library already has ' + n);
        out.POSES[n] = (u, I, K) => POSE[n](u, I, K); out.POST[n] = (S, P, H) => post(n, S, P, H);
      }
      return out;
    });
  };

  // ---- small maths and the library's helpers, as the tavern add-on writes them (it keeps its own private) ----
  const A3 = mat3.ap, add = (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]], sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
  const mulv = (a, s) => [a[0] * s, a[1] * s, a[2] * s], len = (a) => Math.hypot(a[0], a[1], a[2]), lerp3 = (a, b, t) => [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t];
  const clamp01 = (x) => Math.max(0, Math.min(1, x)), sm = (x) => { x = clamp01(x); return x * x * (3 - 2 * x); };
  const seg = (t, a, b) => sm((t - a) / (b - a)), r4 = (v) => v.map((x) => +x.toFixed(4)), G = (s) => s === 'L' ? -1 : 1;
  const bell = (t, a, b) => (t <= a || t >= b) ? 0 : Math.sin(Math.PI * (t - a) / (b - a));
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], nrm = (a) => mulv(a, 1 / len(a));
  const cols = (X, Y, Z) => [X[0], Y[0], Z[0], X[1], Y[1], Z[1], X[2], Y[2], Z[2]];
  /* a piece's attitude from where its +y points and roughly where its +z points */
  const frameY = (y, zHint) => { const Y = nrm(y), X = nrm(cross(Y, zHint)), Z = cross(X, Y); return cols(X, Y, Z); };
  /* a piece's attitude from where its +z points and roughly where its +y (its front) points */
  const frameZ = (z, yHint) => { const Z = nrm(z), X = nrm(cross(yHint, Z)), Y = cross(Z, X); return cols(X, Y, Z); };
  const colOf = (R, i) => [R[i], R[3 + i], R[6 + i]];
  const cp = (o) => JSON.parse(JSON.stringify(o));
  function copyIntent(I, J) { for (const k of ['pelvis', 'spine', 'chest', 'neck', 'head', 'legs', 'arms', 'face', 'pins']) I[k] = cp(J[k]);
    for (const k of ['pelvis', 'spine', 'chest', 'neck', 'head']) for (const a of ['yaw', 'pitch', 'roll']) if (typeof I[k][a] !== 'number') I[k][a] = 0;
    I.plant = { L: true, R: true }; }
  const base = (K, name, u) => { const J = L.baseIntent(K.D); BASE[name](u || 0, J, K); for (const k of ['pelvis', 'spine', 'chest', 'neck', 'head']) for (const a of ['yaw', 'pitch', 'roll']) if (typeof J[k][a] !== 'number') J[k][a] = 0; return J; };
  const stooped = (I, K) => { const so = K.stoop || 0; if (!so) return I; const o = {};
    for (const k of ['pelvis', 'spine', 'chest', 'neck', 'head']) o[k] = Object.assign({}, I[k]);
    o.spine.pitch = (o.spine.pitch || 0) + so * 0.5; o.chest.pitch = (o.chest.pitch || 0) + so * 0.5; o.neck.pitch = (o.neck.pitch || 0) - so * 0.6; o.head.pitch = (o.head.pitch || 0) - so * 0.25; return o; };
  const chestW = (I, K) => L.bodyOf(stooped(I, K), K.B).Wc;
  function headW(I, K) { const J = stooped(I, K), sk = K.B.sk, Wc = L.bodyOf(J, K.B).Wc;
    const Wn = L.fk(Wc, { p: sk.rest[sk.ix.neck], R: L.eul(J.neck) }); return L.fk(Wn, { p: sk.rest[sk.ix.head], R: L.eul(J.head) }); }
  const mouthOf = (I, K) => L.fkp(headW(I, K), TT.mouth);
  const shoulderOf = (I, K, s) => { const sk = K.B.sk; return L.fkp(chestW(I, K), sk.rest[sk.ix['shoulder_' + s]]); };
  const armLen = (K) => K.D.upper + K.D.fore + K.D.palmLen, sc = (K) => Math.min(1, armLen(K) / TUNABLES.reachRef);
  function inReach(I, K, s, w) { const sh = shoulderOf(I, K, s), arm = armLen(K) - 0.004, d = sub(w, sh), dl = len(d); return dl > arm ? add(sh, mulv(d, arm / dl)) : w.slice(); }
  const reach = (I, K, s, w, el) => { I.arms[s] = { w: inReach(I, K, s, w), el: el || [G(s) * 0.5, -0.9, -0.3] }; I.want = I.want || {}; I.want[s] = w.slice(); };
  const face = (I, e, b, m) => { I.face = { eyes: e || 'open', brows: b || 'flat', mouth: m || 'flat' }; };
  const tOf = (u, n) => clamp01(u * n / Math.max(1, n - 1));     // one-shot clock: 0 on frame 0, 1 on the last frame
  function pin(I, extra) { I.pins.tavern = Object.assign({ props: [], contact: { L: null, R: null } }, extra || {}); return I.pins.tavern; }
  const propAt = (I, piece, hand, p, R, held) => { const o = { piece, hand: hand || null, held: !!held, p: r4(p), R: mat3.r4(R) }; I.pins.tavern.props.push(o); return o; };
  const gripFor = (w, R, a) => sub(w, A3(R, a));
  const beatOf = (u) => { const x = u * BPL + 1e-9, b = Math.floor(x) % BPL; return { b, ph: Math.max(0, x - Math.floor(x) - 1e-9), inBar: b % T0.beatsPerBar }; };
  const beatPin = (u) => { const q = beatOf(u); return { bpm: T0.bpm, meter: T0.meter, beatsPerLoop: BPL, framesPerBeat: T0.framesPerBeat, beat: q.b, phase: +q.ph.toFixed(3), downbeat: q.inBar === 0 && q.ph < 0.01 }; };
  /* the body keeps time: a sway once a bar and a dip and nod at each bar's downbeat (the band's own) */
  function keepTime(I, K, u, o) { const x = u * T0.bars, sw = Math.sin(2 * Math.PI * x), dip = 0.5 + 0.5 * Math.cos(2 * Math.PI * x);
    I.pelvis.p[0] += (o.sway || 0) * 0.01 * sw; I.spine.roll += (o.sway || 0) * sw; I.chest.roll += (o.sway || 0) * 0.5 * sw; I.head.roll -= (o.sway || 0) * 0.6 * sw;
    I.pelvis.p[2] -= (o.dip || 0) * K.k.l * dip; I.head.pitch += (o.nod || 0) * dip; }
  const PR = TUNABLES.props;

  // ---- the poses ----
  const POSE = {};

  /* ---------------- the upright bass: it stands on its endpin ahead and to his left, leaning back to him; he plucks each bar's downbeat ---------------- */
  POSE.playBass = (u, I, K) => { copyIntent(I, base(K, 'idle', 0)); const Bs = TUNABLES.bass, q = beatOf(u), s = sc(K);
    keepTime(I, K, u, Bs); I.chest.yaw += Bs.chestYaw; I.head.yaw += Bs.headYaw; I.head.pitch += Bs.headPitch;
    /* the bass does not move: its endpin on the floor, its neck up past his left shoulder, its front ahead and to his right */
    const R = frameZ(Bs.axis, Bs.front), pinW = [Bs.pin[0] * s, Bs.pin[1] * s, 0], p = gripFor(pinW, R, PR.bass.pin), X = colOf(R, 0), Y = colOf(R, 1), Z = colOf(R, 2);
    /* the left hand on the neck: up at the grip through the first bar, a hand's width down for the second, shifting on each bar's last beat */
    const sh = Bs.shift * (seg(u, 2 / BPL, 3 / BPL) - seg(u, 5 / BPL, 1)), gL = sub(p, mulv(Z, sh));
    reach(I, K, 'L', gL, Bs.elL);
    /* the right hand: on the string on the downbeat, sprung off it to the piece's right by the next frame, back on it for the next downbeat */
    const xb = (q.inBar + q.ph) / T0.beatsPerBar, off = seg(xb, 0, Bs.pluck.off) * (1 - seg(xb, Bs.pluck.back, 1)), onString = off < 0.02;
    const str = add(p, A3(R, PR.bass.pluck)), hand = add(str, add(add(mulv(X, Bs.pluck.out[0] * off), mulv(Y, Bs.pluck.out[1] * off)), mulv(Z, Bs.pluck.out[2] * off)));
    reach(I, K, 'R', hand, Bs.elR);
    face(I, q.inBar === 0 && q.ph < 0.3 ? 'half' : 'open', 'flat', 'flat');
    const P = pin(I, { phase: onString ? 'pluck' : xb < Bs.pluck.back ? 'ring' : 'return', progress: +u.toFixed(3), beat: beatPin(u),
      surface: { floor: { z: 0, bassPin: r4(pinW) }, bass: { top: r4(add(p, mulv(Z, PR.bass.top))), leans: r4(Z) } } });
    propAt(I, 'upright_bass', null, p, R, false);
    P.contact.L = { on: 'bass neck', at: r4(gL) }; if (onString) P.contact.R = { on: 'bass string', at: r4(str) };
    P.pluck = { string: r4(str), off: +off.toFixed(3) }; };

  /* ---------------- the keeper at the range: the pot ahead and a little to his right, the spoon in the right hand ----------------
     o.a      the stir's angle (radians): the bowl's place on its circle in the pot
     o.lift   0 with the bowl in the pot, 1 with it at his mouth; o.sip: the head back to take it; o.nod: the nod after */
  function cook(I, K, o) { copyIntent(I, base(K, 'idle', 0)); const Ck = TUNABLES.cook, s = sc(K), lift = o.lift || 0, sip = o.sip || 0, nod = o.nod || 0;
    const lean = Ck.lean * (1 - 0.7 * lift);
    I.spine.pitch += lean * 0.6; I.chest.pitch += lean * 0.4; I.chest.yaw += Ck.stir.chestYaw * Math.sin(o.a) * (1 - lift);
    I.head.pitch += Ck.headPitch * (1 - lift) - Ck.taste.headBack * sip + Ck.taste.nod * nod; I.neck.pitch -= 2 * sip;
    /* the pot on the range: its rim's centre */
    const rim = [Ck.pot[0] * s, Ck.pot[1] * s, Ck.topZ + Ck.potH];
    /* the bowl: round its circle under the rim, or up to the mouth; the spoon's attitude eases from the stir's to the taste's */
    const inPot = add(rim, [Ck.stir.r * Math.cos(o.a), Ck.stir.r * Math.sin(o.a), -Ck.stir.under]);
    const atMouth = add(mouthOf(I, K), Ck.taste.at), bowl = add(lerp3(inPot, atMouth, lift), [0, 0, Ck.taste.arc * Math.sin(Math.PI * lift)]);
    const R = frameY(lerp3(nrm(Ck.stir.dir), nrm(Ck.taste.dir), lift), [1, 0, 0]), p = gripFor(bowl, R, [0, PR.spoon.bowl, 0]);
    reach(I, K, 'R', p, lerp3(Ck.elR, Ck.elTaste, lift));
    return { rim, bowl, p, R, surface: { range: { topZ: Ck.topZ, edge: +(Ck.edge * s).toFixed(4), pot: { at: r4(rim), r: Ck.potR, h: Ck.potH } } } }; }
  const cookPins = (I, Q, extra, lift) => { const P = pin(I, Object.assign({ surface: Q.surface }, extra)); propAt(I, 'spoon', 'R', Q.p, Q.R, true);
    P.contact.R = { on: 'spoon', at: r4(Q.p) }; P.bowl = { at: r4(Q.bowl), inPot: lift < 0.02 }; return P; };

  POSE.stirPot = (u, I, K) => { const Ck = TUNABLES.cook, Q = cook(I, K, { a: 2 * Math.PI * Ck.stir.turns * u });
    face(I, 'open', 'flat', 'flat');
    cookPins(I, Q, { phase: 'stir', progress: +u.toFixed(3), beat: beatPin(u) }, 0); };

  POSE.tasteSpoon = (u, I, K) => { const Ck = TUNABLES.cook, at = Ck.taste.clock, t = tOf(u, CLIPS.tasteSpoon.frames);
    const lift = seg(t, at.lift[0], at.lift[1]) * (1 - seg(t, at.lower[0], at.lower[1])), sip = bell(t, at.sip[0], at.sip[1]), nod = bell(t, at.nod[0], at.nod[1]);
    const Q = cook(I, K, { a: 0, lift, sip, nod });
    if (sip > 0.3) face(I, 'half', 'flat', 'flat'); else if (nod > 0.3) face(I, 'open', 'up', 'smile'); else face(I, 'open', 'flat', 'flat');
    cookPins(I, Q, { phase: t < at.lift[1] && sip === 0 ? (lift > 0 ? 'lift' : 'stir') : sip > 0 ? 'sip' : nod > 0 ? 'nod' : lift > 0 ? 'lower' : 'stir', progress: +t.toFixed(3) }, lift);
    I.meta.handoff = { from: 'stirPot f0', to: 'stirPot f0' }; };

  /* ---- after the solve: a held piece rides the solved palm; the miss between the palm and where the clip wanted it is recorded ---- */
  function post(n, S, P, H) { const T = P.tavern; if (!T) return;
    const palm = { L: P.handL, R: P.handR }, want = S.I.want || {};
    T.miss_m = {}; for (const s of ['L', 'R']) if (want[s]) T.miss_m[s] = +len(sub(palm[s], want[s])).toFixed(4);
    for (const pr of T.props) if (pr.held && pr.hand) { const d = sub(palm[pr.hand], pr.p); pr.solvedOffset_m = +len(d).toFixed(4); pr.p = r4(palm[pr.hand]); } }

  /* ---- the props a frame draws, for sheets and checks: [{ piece, p, R }] ---- */
  function props(clip, k, build) { const B = C.buildOf(build), u = C.uOf(clip, k), S = C.evalClip(clip, u, B), P = C.pinsOf(S); return (P.tavern && P.tavern.props) || []; }

  C.TAVERN_STAGE = { VERSION, of: OF, CLIPS, clips: CLIP_NAMES.slice(), groups, TUNABLES, props, fits, BEAT_MS, BEAT_FRAMES };
})(typeof globalThis !== 'undefined' ? globalThis : window);

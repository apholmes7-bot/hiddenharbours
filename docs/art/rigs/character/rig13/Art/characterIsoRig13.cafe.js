/* RIG 13 ADD-ON: A CAFE'S MOVEMENTS (globalThis.CharacterIso13.CAFE).
   The same people, bones, sizes and shading: this file only adds names to rig 13's clip table and poses to its pose library, in the way of the
   tavern clips and beside them. Load order: characterIsoRig13.js, characterIsoRig13.tavern.js, THIS FILE, characterIsoRig13.poses.js.

   Every movement begins and ends on a pose that rig 13 already has (idle, sitIdle, twoHandIdle) or on one of its own loops, on frame 0, so the
   game can string them together without a jump.

   SOURCE: clips 1 to 6 are docs/art/rigs/shops-you-fit-out-1/people/cafeClips.js, written for rig 12, number for number; only the rig's name is another.
   NEW HERE, part 7: bowlIdle, bowlWalk (a bowl on the left palm), bowlBoth, bowlOne (into both hands and back), ladleBowl, washBowl, bowlTake, eatStanding (a bowl of soup on one's feet), cupSet, cupTake, cupSetSeated, cupTakeSeated, and soupRest (a pause between spoonfuls).
   The seated bowl is 0.42 m ahead of the seat, not 0.40, and the serving clips are for every body, the two small ones too.
   Rig 13's own twoHandIdle, twoHandWalk and twoHandStart carry a dish: nothing new is needed there.

   Each frame writes pins.tavern, in the tavern clips' form, so one reader does for both: props (piece, hand, held, p, R), contact, surface,
   phase, progress. New: a prop 'dish' is the kit's own dish picture, p the middle of its foot; 'stream' has len, how long it is, in metres. */
(function (root) {
  'use strict';
  const C = root.CharacterIso13;
  if (!C || !C.TAVERN) throw new Error('cafeClips.js: load characterIsoRig13.js and characterIsoRig13.tavern.js first');
  if (C.posesLoaded) throw new Error('cafeClips.js: load it BEFORE characterIsoRig13.poses.js');
  if (C.CAFE) return;
  const TT = C.TAVERN.TUNABLES, mat3 = C.TAVERN.mat3;
  /* ---- every number, in metres and degrees, from the figure's pivot (seated: from the seat point); x right, y ahead, z up ---- */
  const TUNABLES = {
    tableZ: 0.76, counterZ: 0.95, reachRef: TT.reachRef, palmUp: 0.012, leanMost: 52,
    eat: { bowl: [0, 0.42], rim: 0.05, spoonAt: [0.20, 0.36], palmL: [-0.20, 0.33], lean: 9, look: 13, scoop: 0.035, dip: [-0.10, 0.12, -0.10], mouth: [-0.75, -0.65, 0.02], mouthAt: [0, 0.03, -0.005], arc: 0.03, sit: 0.45,
      clock: { scoop: [0, 0.16], lift: [0.16, 0.42], bite: [0.36, 0.54], lower: [0.54, 0.80] }, elBowl: [0.5, -0.7, -0.5], elMouth: [0.5, 0.05, -0.85], elL: [0.45, -0.8, -0.4] },
    dish: { ahead: 0.44, under: 0.045, apart: 0.14, edge: 0.22, lean: 15, el: [0.75, -0.6, -0.4] },
    pour: { cup: [-0.02, 0.44], cupTop: 0.09, over: 0.10, tilt: 58, lean: 9, clock: { up: [0.02, 0.32], tip: [0.32, 0.44], back: [0.66, 0.76], down: [0.74, 0.98] }, el: [0.75, -0.45, -0.45] },
    wipe: { at: [0.06, 0.37], r: [0.19, 0.06], turns: 1, palmL: [-0.22, 0.29], lean: 15, sway: 4, el: [0.7, -0.7, -0.3] },
    coins: { pocket: [0.17, 0.10, -0.03], at: [0.08, 0.42], lean: 7, clock: { pocket: [0, 0.24], out: [0.32, 0.60], open: 0.64, home: [0.72, 1] }, el: [0.7, -0.8, -0.2], seatAt: [0.20, 0.40] },
    /* how a guest feels, by pose alone. wait: a look round, degrees and shares. drum: chin on the left hand, the right drumming on the table.
       tap: arms crossed, the toe going. pat: back in the chair, a hand on the belly. wave: a hand up in thanks. Places from the chest unless said */
    mood: { inOut: [0.14, 0.86], wait: { chest: 14, neck: 14, head: 30, up: 4, keys: [[0, 0], [0.12, -1], [0.36, -1], [0.54, 1], [0.80, 1], [0.94, 0], [1, 0]] },
      drum: { lean: 15, chin: [-0.035, 0.045, -0.105], palm: [0.20, 0.36], lift: 0.05, beats: 7, roll: -9, elL: [0.25, 0.35, -1], elR: [0.5, -0.7, -0.5], toe: 16 },
      tap: { back: 4, L: [0.12, 0.165, -0.13], R: [-0.13, 0.20, -0.09], el: [0.9, -0.1, -0.5], beats: 6, toe: 20, look: 18, hip: 0.02 },
      pat: { back: 13, belly: [0.02, 0.155, -0.26], out: 0.06, beats: 3, el: [0.8, -0.3, -0.5] },
      wave: { at: [0.36, 0.30, 0.30], swing: 0.08, beats: 2, el: [0.25, -0.35, -1], nod: 7 } },
    cloth: { t: TT.props.cloth.t }, jug: { spout: [0, 0.132, 0.10] }, spoon: { bowl: 0.15 },
    /* a bowl on the left palm: where, from the feet, for a grown body of 1.42 m to the shoulder; up: from the palm to the bowl's foot */
    bowl: { at: [-0.17, 0.30, 1.02], up: 0.03, el: [0.55, -0.75, -0.35] },
    /* eaten on his feet: the bowl on the left palm before him, his own spoon out of his pocket, four spoonfuls and the spoon away. Seconds; bite: the first, every: how long to the next */
    stand: { at: [-0.08, 0.30, 1.06], deep: 0.11, clock: { one: [0, 0.38], pocket: [0.16, 0.55], out: [0.60, 1.05], bite: 1.54, every: 1.21, bites: 4, away: [5.28, 5.66], home: [5.72, 6.20], two: [5.80, 6.25] }, half: 0.45 },
    /* at the big pot: its middle 0.70 ahead, rim 1.12 up, 0.30 round, full to the rim. rest: the ladle as the pot's own picture has it, cup and handle; a small body
       (small: how much of it, from the height of the shoulder) holds it flatter and lets the bowl hang lower */
    ladle: { len: 0.40, lean: 4, tip: 70, stir: 0.06, el: [0.9, -0.5, -0.6], small: [1.16, 0.96],
      art: { cup: [-0.06, 0.62, 1.10], dir: [-0.30, 0.55, -0.80] },
      grown: { rest: [-0.02, 0.61, 1.08], restDir: [-0.34, 0.50, -0.80], dip: [0.02, 0.62, 1.05], dipDir: [-0.30, 0.45, -0.84], high: [0.03, 0.54, 1.20], highDir: [-0.34, 0.45, -0.82], over: [-0.12, 0.29, 1.20], overDir: [-0.80, 0.16, -0.50], bowl: [-0.15, 0.27, 0.98] },
      little: { rest: [0.0, 0.56, 1.09], restDir: [-0.42, 0.84, -0.36], dip: [0.02, 0.56, 1.07], dipDir: [-0.42, 0.86, -0.30], high: [0.02, 0.50, 1.17], highDir: [-0.46, 0.86, -0.20], over: [-0.10, 0.29, 1.07], overDir: [-0.86, 0.22, -0.38], bowl: [-0.12, 0.26, 0.85] },
      clock: { reach: [0.02, 0.17], dip: [0.17, 0.27], stir: [0.22, 0.37], up: [0.35, 0.48], across: [0.42, 0.56], tip: [0.56, 0.63], back: [0.69, 0.74], home: [0.69, 0.81], let: 0.81, down: [0.81, 1], bowlOut: [0, 0.16], bowlIn: [0.78, 1], full: 0.64 } },
    /* at the sink: 0.90 up, its front edge 0.475 ahead. The left hand has the bowl by its rim, the right goes round in it with the cloth; rack: on the board at the right, where the clean bowls stand one in the other; hold: the right palm on the bowl from its middle and its foot */
    wash: { bowl: [0.17, 0.62, 0.90], side: 0.14, rim: [0.035, 0.58, 1.0], cloth: [0.19, 0.60, 1.01], r: [0.055, 0.035], turns: 2, clothLies: [0.36, 0.50, 0.93], lift: [0.19, 0.50, 1.10], rack: [0.48, 0.65, 0.90], hold: [-0.10, -0.09, 0.05], turn: 16, twist: 30, stack: 0.075, shift: [0.06, 0.04], lean: 8, el: [0.75, -0.55, -0.4],
      clock: { down: [0, 0.20], grip: [0.20, 0.31], rub: [0.31, 0.60], off: [0.60, 0.68], lift: [0.62, 0.74], over: [0.72, 0.83], leave: 0.84, home: [0.84, 1] } },
    /* a cup in the right hand: the palm beside it, out from its middle and up from its foot; where it goes on the table, and by the seat */
    cup: { out: 0.055, up: 0.05, at: [0.15, 0.46], seatAt: [0.21, 0.37], lean: 9, el: [0.8, -0.7, -0.3], clock: { go: [0.02, 0.50], set: 0.56, home: [0.60, 1] } },
    notFor: { serve: { ages: ['child'], why: 'a child does not wait on tables here, and the counter is at a child\'s chin' } },
  };
  const S = (frames, ms, o) => Object.assign({ frames, ms, group: 'serve', base: 'stand', props: [] }, o), once = (a, b) => ({ oneShot: true, ends: [a, b] });
  const CLIPS = {
    spoonUp: S(9, 100, Object.assign({ group: 'eat', base: 'seat', props: ['tableSpoon'] }, once('sitIdle f0', 'eatSeated f0'))),
    eatSeated: S(20, 110, { group: 'eat', base: 'seat', props: ['tableSpoon'] }),
    spoonDown: S(9, 100, Object.assign({ group: 'eat', base: 'seat', props: ['tableSpoon'] }, once('eatSeated f0', 'sitIdle f0'))),
    dishSet: S(12, 90, Object.assign({ props: ['dish'] }, once('twoHandIdle f0', 'idle f0'))),
    dishTake: S(12, 90, Object.assign({ props: ['dish'] }, once('idle f0', 'twoHandIdle f0'))),
    dishSetCounter: S(12, 90, Object.assign({ props: ['dish'] }, once('twoHandIdle f0', 'idle f0'))),
    dishTakeCounter: S(12, 90, Object.assign({ props: ['dish'] }, once('idle f0', 'twoHandIdle f0'))),
    pourAtTable: S(26, 100, Object.assign({ props: ['jugBlue', 'cup', 'stream'] }, once('idle f0', 'idle f0'))),
    wipeStart: S(8, 90, Object.assign({ props: ['cloth'] }, once('idle f0', 'wipeTable f0'))),
    wipeTable: S(16, 90, { props: ['cloth'] }),
    wipeEnd: S(8, 90, Object.assign({ props: ['cloth'] }, once('wipeTable f0', 'idle f0'))),
    coinsGive: S(18, 90, Object.assign({ group: 'pay', props: ['coin'] }, once('idle f0', 'idle f0'))),
    coinsTake: S(18, 90, Object.assign({ group: 'pay', props: ['coin'] }, once('idle f0', 'idle f0'))),
    coinsSeated: S(18, 90, Object.assign({ group: 'pay', base: 'seat', props: ['coin'] }, once('sitIdle f0', 'sitIdle f0'))),
    waitSeated: S(28, 130, { group: 'mood', base: 'seat' }),
    impatientSeated: S(32, 90, Object.assign({ group: 'mood', base: 'seat' }, once('sitIdle f0', 'sitIdle f0'))),
    impatientStanding: S(32, 90, Object.assign({ group: 'mood' }, once('idle f0', 'idle f0'))),
    happySeated: S(26, 100, Object.assign({ group: 'mood', base: 'seat' }, once('sitIdle f0', 'sitIdle f0'))),
    happyStanding: S(20, 100, Object.assign({ group: 'mood' }, once('idle f0', 'idle f0'))),
    soupRest: S(22, 110, Object.assign({ group: 'eat', base: 'seat', props: ['tableSpoon'] }, once('eatSeated f0', 'eatSeated f0'))),
    bowlIdle: S(C.ANIMS.idle.frames, C.ANIMS.idle.ms, { props: ['bowl'] }),
    bowlWalk: S(C.ANIMS.walk.frames, C.ANIMS.walk.ms, { props: ['bowl'], gait: 'walk' }),
    bowlBoth: S(8, 80, Object.assign({ props: ['bowl'] }, once('bowlIdle f0', 'twoHandIdle f0'))),
    bowlOne: S(8, 80, Object.assign({ props: ['bowl'] }, once('twoHandIdle f0', 'bowlIdle f0'))),
    eatStanding: S(58, 110, Object.assign({ group: 'eat', props: ['bowl', 'tableSpoon'] }, once('twoHandIdle f0', 'twoHandIdle f0'))),
    ladleBowl: S(32, 80, Object.assign({ props: ['bowl', 'ladle', 'soupStream'] }, once('twoHandIdle f0', 'twoHandIdle f0'))),
    washBowl: S(32, 80, Object.assign({ props: ['bowl', 'cloth'] }, once('twoHandIdle f0', 'idle f0'))),
    bowlTake: S(16, 80, Object.assign({ props: ['bowl'] }, once('idle f0', 'twoHandIdle f0'))),
    cupSet: S(14, 80, Object.assign({ props: ['cup'] }, once('idle f0', 'idle f0'))),
    cupTake: S(14, 80, Object.assign({ props: ['cup'] }, once('idle f0', 'idle f0'))),
    cupSetSeated: S(14, 80, Object.assign({ base: 'seat', props: ['cup'] }, once('sitIdle f0', 'sitIdle f0'))),
    cupTakeSeated: S(14, 80, Object.assign({ base: 'seat', props: ['cup'] }, once('sitIdle f0', 'sitIdle f0'))),
  };
  const NAMES = Object.keys(CLIPS), ageOf = (b) => { const B = C.buildOf(b); return B.b && B.b.age; };
  const fits = (n, b) => !CLIPS[n].notFor || TUNABLES.notFor[CLIPS[n].notFor].ages.indexOf(ageOf(b)) < 0;
  for (const n of NAMES) { if (C.ANIMS[n]) throw new Error('cafeClips.js: rig 13 already has ' + n); const c = CLIPS[n]; C.ANIMS[n] = c.oneShot ? { frames: c.frames, ms: c.ms, oneShot: true } : { frames: c.frames, ms: c.ms }; C.ANIM_MOUNT[n] = 'free'; }
  let L = null, BASE = null; const define = C.definePoses, POSE = {};
  C.definePoses = (fn) => define.call(C, (lib) => { const out = fn(lib); L = lib; BASE = out.POSES; out.POST = out.POST || {}; for (const n of NAMES) { out.POSES[n] = (u, I, K) => POSE[n](u, I, K); out.POST[n] = post; } return out; });

  // ---- helpers, as the tavern clips write them (theirs are private) ----
  const add = (a, b) => a.map((v, i) => v + b[i]), sub = (a, b) => a.map((v, i) => v - b[i]), mul = (a, s) => a.map((v) => v * s), len = (a) => Math.hypot(a[0], a[1], a[2]), nrm = (a) => mul(a, 1 / len(a)), mix = (a, b, t) => a.map((v, i) => v + (b[i] - v) * t);
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], c01 = (x) => Math.max(0, Math.min(1, x)), sm = (x) => { x = c01(x); return x * x * (3 - 2 * x); };
  const seg = (t, q) => sm((t - q[0]) / (q[1] - q[0])), bell = (t, q) => t <= q[0] || t >= q[1] ? 0 : Math.sin(Math.PI * (t - q[0]) / (q[1] - q[0])), r4 = (v) => v.map((x) => +x.toFixed(4)), cp = (o) => JSON.parse(JSON.stringify(o)), G = (s) => s === 'L' ? -1 : 1;
  const BONES = ['pelvis', 'spine', 'chest', 'neck', 'head'], AX = ['yaw', 'pitch', 'roll'], full = (I) => { for (const k of BONES) for (const a of AX) if (typeof I[k][a] !== 'number') I[k][a] = 0; return I; };
  const base = (K, name) => { const J = L.baseIntent(K.D); BASE[name](0, J, K); return full(J); };
  const take = (I, J) => { for (const k of BONES.concat('legs', 'arms', 'face', 'pins')) I[k] = cp(J[k]); full(I); delete I.pins.work; I.plant = { L: true, R: true }; };
  const lean = (I, d) => { I.spine.pitch += d * 0.6; I.chest.pitch += d * 0.4; };
  /* an elder's stoop comes after the pose, so a reach worked out here counts it in */
  const stoop = (I, K) => { const s = K.stoop || 0; if (!s) return I; const o = {}; for (const k of BONES) o[k] = Object.assign({}, I[k]); o.spine.pitch += s * 0.5; o.chest.pitch += s * 0.5; o.neck.pitch -= s * 0.6; o.head.pitch -= s * 0.25; return o; };
  const chestW = (I, K) => L.bodyOf(stoop(I, K), K.B).Wc, shoulder = (I, K, s) => L.fkp(chestW(I, K), K.B.sk.rest[K.B.sk.ix['shoulder_' + s]]);
  const mouthOf = (I, K) => { const J = stoop(I, K), k = K.B.sk, Wn = L.fk(chestW(I, K), { p: k.rest[k.ix.neck], R: L.eul(J.neck) }); return L.fkp(L.fk(Wn, { p: k.rest[k.ix.head], R: L.eul(J.head) }), TT.mouth); };
  const armLen = (K) => K.D.upper + K.D.fore + K.D.palmLen, sc = (K) => Math.min(1, armLen(K) / TUNABLES.reachRef);
  const reach = (I, K, s, w, el) => { const sh = shoulder(I, K, s), d = sub(w, sh), a = armLen(K) - 0.004, l = len(d); I.arms[s] = { w: l > a ? add(sh, mul(d, a / l)) : w.slice(), el: [G(s) * el[0], el[1], el[2]] }; I.want = I.want || {}; I.want[s] = w.slice(); };
  /* how far this body must bend from standing so that both hands come to these places: a tall one bends more. Never less than d, never over leanMost */
  const bend = (K, d, spots) => { for (let a = d; ; a += 1) { const J = base(K, 'idle'); lean(J, a); if (a >= TUNABLES.leanMost || spots.every(([s, w]) => len(sub(w, shoulder(J, K, s))) <= armLen(K) - 0.02)) return a; } };
  /* where a base pose has its palm, and its elbow's pole */
  const palmOf = (I, K, J, s) => J.arms[s].c ? L.fkp(chestW(I, K), J.arms[s].c) : J.arms[s].w, poleOf = (J, s) => { const e = J.arms[s].el || [G(s) * 0.12, -1, -0.1]; return [G(s) * e[0], e[1], e[2]]; };
  /* from a base's arm (k = 0: that arm exactly) to a place */
  const ease = (I, K, s, J, w, k, el) => { if (k <= 0) { I.arms[s] = cp(J.arms[s]); return; } reach(I, K, s, mix(palmOf(I, K, J, s), w, k), mix(poleOf(J, s), el, k)); };
  const face = (I, e, b, m) => { I.face = { eyes: e || 'open', brows: b || 'flat', mouth: m || 'flat' }; }, tOf = (u, n) => c01(u * CLIPS[n].frames / (CLIPS[n].frames - 1));
  const pin = (I, phase, t, surface) => I.pins.tavern = { props: [], contact: { L: null, R: null }, phase, progress: +t.toFixed(3), surface };
  const prop = (I, piece, hand, p, R, more) => { I.pins.tavern.props.push(Object.assign({ piece, hand, held: !!hand, p: r4(p), R: mat3.r4(R) }, more)); };
  const touch = (I, s, on, at) => { I.pins.tavern.contact[s] = { on, at: r4(at) }; }, hand = (I, n, a, b) => { I.meta.handoff = { from: a, to: b }; };
  const grip = (w, R, a) => sub(w, mat3.ap(R, a)), frameY = (y) => { const Y = nrm(y), X = nrm(cross(Y, [0, 0, 1])), Z = cross(X, Y); return [X[0], Y[0], Z[0], X[1], Y[1], Z[1], X[2], Y[2], Z[2]]; };

  // ---- 1. eating: the bowl or plate before the seat, the spoon in the right hand, the left by the plate ----
  /* not brought in for a short arm: the plate must lie on the table, and leaning to it is near enough */
  const seatP = (K, at, z) => { const s = 1, J = base(K, 'sitIdle'); return [at[0] * s, J.pins.seat.at[1] + at[1] * s, z]; };
  const E = TUNABLES.eat, tableAt = (K) => ({ table: { z: TUNABLES.tableZ, dish: r4(seatP(K, E.bowl, TUNABLES.tableZ)) }, seat: { z: TUNABLES.eat.sit } });
  function bite(I, K, o) { take(I, base(K, 'sitIdle')); const up = o.up, q = o.rest || 0; lean(I, E.lean * (1 - 0.35 * up) * (1 - 0.75 * q)); I.head.pitch += E.look * (1 - up) * (1 - 1.1 * q); I.neck.pitch += 3 * (1 - up) * (1 - q); I.head.yaw += (o.turn || 0);
    const bowl = seatP(K, E.bowl, TUNABLES.tableZ + E.rim), a = 2 * Math.PI * o.scoop, low = add(bowl, [E.scoop * Math.sin(a), E.scoop * (Math.cos(a) - 1), 0]), high = add(mouthOf(I, K), E.mouthAt), tip = add(mix(low, high, up), [0, E.arc * Math.sin(Math.PI * up), 0]);
    const R = frameY(mix(nrm(E.dip), nrm(E.mouth), up)), p = grip(tip, R, [0, TUNABLES.spoon.bowl, 0]), el = mix(E.elBowl, E.elMouth, up); reach(I, K, 'R', p, el); const pl = seatP(K, E.palmL, TUNABLES.tableZ + TUNABLES.palmUp); reach(I, K, 'L', pl, E.elL); return { p, R, el, pl, tip }; }
  POSE.eatSeated = (u, I, K) => { const q = E.clock, up = seg(u, q.lift) * (1 - seg(u, q.lower)), b = bite(I, K, { up, scoop: seg(u, q.scoop) }), open = u >= q.bite[0] && u < q.bite[1] - 0.06, chew = u > q.bite[1] && Math.floor(u * 20 + 1e-6) % 4 < 2; face(I, 'open', 'flat', open ? 'open' : chew && u < 0.95 ? 'grit' : 'flat');
    pin(I, u < q.lift[0] ? 'scoop' : u < q.bite[0] ? 'lift' : u < q.bite[1] ? 'bite' : 'chew', u, tableAt(K)); prop(I, 'tableSpoon', 'R', b.p, b.R, { full: u >= q.scoop[1] && u < q.bite[1] - 0.06 ? 1 : 0 }); touch(I, 'R', 'spoon', b.p); touch(I, 'L', 'table', b.pl); I.pins.tavern.spoonTip = r4(b.tip); };
  /* the pause: the spoon stays in the bowl, the back comes up, a look across the table, and down again */
  POSE.soupRest = (u, I, K) => { const n = 'soupRest', t = tOf(u, n), k = seg(t, [0, 0.26]) * (1 - seg(t, [0.74, 1])), b = bite(I, K, { up: 0, scoop: 0, rest: k, turn: 11 * bell(t, [0.28, 0.80]) }); face(I, t > 0.5 && t < 0.6 ? 'half' : 'open', 'flat', t < 0.24 && Math.floor(t * 21 + 1e-6) % 4 < 2 ? 'grit' : k > 0.9 && t > 0.44 ? 'smile' : 'flat'); pin(I, 'rest', t, tableAt(K)); prop(I, 'tableSpoon', 'R', b.p, b.R, { full: 0 }); touch(I, 'R', 'spoon', b.p); touch(I, 'L', 'table', b.pl); hand(I, n, ...CLIPS[n].ends); };
  function spoon(u, I, K, n, back) { const t0 = tOf(u, n), t = back ? 1 - t0 : t0, J0 = base(K, 'sitIdle'), T = L.baseIntent(K.D); full(T); const b = bite(T, K, { up: 0, scoop: 0 }); take(I, J0); for (const k of BONES) for (const a of AX) I[k][a] += (T[k][a] - J0[k][a]) * sm(t);
    const rest = seatP(K, E.spoonAt, TUNABLES.tableZ + 0.02), k = seg(t, [0, 0.45]), m = seg(t, [0.52, 1]), Rr = mat3.att(0, 0, 0), held = t >= 0.45, w = mix(rest, b.p, m), el = E.elBowl; if (t < 0.45) ease(I, K, 'R', J0, rest, k, el); else reach(I, K, 'R', w, el); ease(I, K, 'L', J0, b.pl, seg(t, [0.1, 0.8]), E.elL);
    face(I); pin(I, held ? 'carry' : 'reach', t0, tableAt(K)); const R = m > 0 ? frameY(mix([0, 1, 0], nrm(E.dip), m)) : Rr; prop(I, 'tableSpoon', held ? 'R' : null, held ? w : rest, R); if (held) touch(I, 'R', 'spoon', w); hand(I, n, ...CLIPS[n].ends); }
  POSE.spoonUp = (u, I, K) => spoon(u, I, K, 'spoonUp'); POSE.spoonDown = (u, I, K) => spoon(u, I, K, 'spoonDown', true);

  // ---- 2. a dish down on a table or a counter, or up from it: rig 13's two-hand carry at one end, idle at the other ----
  const H = TUNABLES.dish, NOLOAD = ['L', 'R'];
  function dish(u, I, K, n, z, back) { const t0 = tOf(u, n), t = back ? 1 - t0 : t0, J0 = base(K, 'twoHandIdle'), J1 = base(K, 'idle'), s = sc(K); take(I, J0); for (const k of BONES) for (const a of AX) I[k][a] += (J1[k][a] - J0[k][a]) * seg(t, [0, 0.5]);
    const down = seg(t, [0, 0.46]), off = seg(t, [0.58, 1]), b = seg(t, [0.02, 0.46]) * (1 - off), at = [0, H.ahead * s, z], held = t <= 0.52; lean(I, bend(K, H.lean, NOLOAD.map((q) => [q, add(at, [G(q) * H.apart * s, 0, H.under])])) * b); I.head.pitch += 10 * b;
    const el = H.el; if (down <= 0 || (t >= 1)) for (const q of NOLOAD) I.arms[q] = cp((t >= 1 ? J1 : J0).arms[q]); else for (const q of NOLOAD) { const w = add(at, [G(q) * H.apart * s, 0, H.under]); if (t < 0.52) ease(I, K, q, J0, w, down, el); else ease(I, K, q, J1, add(w, [G(q) * 0.05 * seg(t, [0.52, 0.64]), 0, 0]), 1 - off, el); }
    /* the foot of the dish hangs under the middle of the two palms */
    const mid = mul(add(palmOf(I, K, I, 'L'), palmOf(I, K, I, 'R')), 0.5), p = held ? add(mid, [0, 0, -H.under]) : at; face(I); pin(I, held ? (down > 0.98 ? 'set' : 'lower') : off < 0.05 ? 'let go' : 'stand', t0, { top: { z, edge: +(H.edge * s).toFixed(4), dish: r4(at) } }); prop(I, 'dish', held ? 'LR' : null, p, mat3.I()); if (held) for (const q of NOLOAD) touch(I, q, 'dish', palmOf(I, K, I, q)); hand(I, n, ...CLIPS[n].ends); }
  POSE.dishSet = (u, I, K) => dish(u, I, K, 'dishSet', TUNABLES.tableZ); POSE.dishTake = (u, I, K) => dish(u, I, K, 'dishTake', TUNABLES.tableZ, true);
  POSE.dishSetCounter = (u, I, K) => dish(u, I, K, 'dishSetCounter', TUNABLES.counterZ); POSE.dishTakeCounter = (u, I, K) => dish(u, I, K, 'dishTakeCounter', TUNABLES.counterZ, true);

  // ---- 3. pouring at a table: the jug hangs in the right hand, comes up over the cup, tips, and goes home ----
  POSE.pourAtTable = (u, I, K) => { const n = 'pourAtTable', Q = TUNABLES.pour, q = Q.clock, t = tOf(u, n), J = base(K, 'idle'), s = sc(K), k = seg(t, q.up) * (1 - seg(t, q.down)), tip = Q.tilt * seg(t, q.tip) * (1 - seg(t, q.back)); take(I, J);
    const cup = [Q.cup[0], Q.cup[1] * s, TUNABLES.tableZ], over = add(cup, [0.02, 0, Q.cupTop + Q.over]), R = mat3.mul(mat3.Ry(-tip), mat3.att(-90 * k, 0, 0)), w = grip(over, R, TUNABLES.jug.spout), far = grip(over, mat3.att(-90, 0, 0), TUNABLES.jug.spout), far2 = grip(over, mat3.mul(mat3.Ry(-Q.tilt), mat3.att(-90, 0, 0)), TUNABLES.jug.spout); lean(I, bend(K, Q.lean, [['R', far], ['R', far2]]) * k); I.head.pitch += 11 * k; I.head.yaw -= 5 * k; if (k <= 0) I.arms.R = cp(J.arms.R); else ease(I, K, 'R', J, w, k, Q.el);
    const p = palmOf(I, K, I, 'R'); face(I); pin(I, tip > 40 ? 'pour' : k < 0.02 ? 'hold' : t < 0.5 ? 'up' : 'down', t, { top: { z: TUNABLES.tableZ, edge: +(H.edge * s).toFixed(4), cup: r4(cup) } }); prop(I, 'cup', null, cup, mat3.I()); prop(I, 'jugBlue', 'R', p, R); touch(I, 'R', 'jug', p);
    if (tip > 40) { const a = add(p, mat3.ap(R, TUNABLES.jug.spout)); prop(I, 'stream', null, a, mat3.I(), { len: +(a[2] - cup[2] - Q.cupTop + 0.02).toFixed(4) }); } hand(I, n, ...CLIPS[n].ends); };

  // ---- 4. wiping a table: the cloth goes round, the left hand on the table's edge ----
  const W = TUNABLES.wipe, clothAt = (K, u) => { const s = sc(K), a = 2 * Math.PI * W.turns * u; return [W.at[0] * s - W.r[0] * s * Math.cos(a), W.at[1] * s + W.r[1] * s * Math.sin(a), TUNABLES.tableZ]; }, palmL = (K) => [W.palmL[0] * sc(K), W.palmL[1] * sc(K), TUNABLES.tableZ + TUNABLES.palmUp];
  const clothUp = TUNABLES.cloth.t + TUNABLES.palmUp, wipeTop = (K) => ({ top: { z: TUNABLES.tableZ, edge: +(H.edge * sc(K)).toFixed(4) } });
  function wiping(I, K, u) { take(I, base(K, 'idle')); const a = 2 * Math.PI * W.turns * u; lean(I, bend(K, W.lean, [0, 0.125, 0.25, 0.375, 0.5, 0.625, 0.75, 0.875].map((v) => ['R', add(clothAt(K, v), [0, 0, clothUp])]).concat([['L', palmL(K)]]))); I.chest.yaw -= W.sway * Math.cos(a); I.head.pitch += 9; const c = clothAt(K, u), w = add(c, [0, 0, clothUp]); reach(I, K, 'R', w, W.el); reach(I, K, 'L', palmL(K), [0.7, -0.7, -0.3]); return { c, w }; }
  POSE.wipeTable = (u, I, K) => { const q = wiping(I, K, u); face(I); pin(I, 'wipe', u, wipeTop(K)); prop(I, 'cloth', 'R', q.w, mat3.att(0, 0, 0)); touch(I, 'R', 'cloth on table', q.c); touch(I, 'L', 'table', palmL(K)); };
  function toWipe(u, I, K, n, back) { const t0 = tOf(u, n), t = back ? 1 - t0 : t0, J = base(K, 'idle'), T = full(L.baseIntent(K.D)), q = wiping(T, K, 0), k = sm(t); take(I, J); for (const b of BONES) for (const a of AX) I[b][a] += (T[b][a] - J[b][a]) * k; ease(I, K, 'R', J, q.w, k, W.el); ease(I, K, 'L', J, palmL(K), k, [0.7, -0.7, -0.3]);
    face(I); pin(I, back ? 'up' : 'down', t0, wipeTop(K)); prop(I, 'cloth', 'R', palmOf(I, K, I, 'R'), mat3.att(0, -75 * (1 - k), 0)); touch(I, 'R', 'cloth', palmOf(I, K, I, 'R')); hand(I, n, ...CLIPS[n].ends); }
  POSE.wipeStart = (u, I, K) => toWipe(u, I, K, 'wipeStart'); POSE.wipeEnd = (u, I, K) => toWipe(u, I, K, 'wipeEnd', true);

  // ---- 5. coins: from the pocket to the counter or the table; coinsTake runs the other way, from the counter to the pocket ----
  const M = TUNABLES.coins;
  function coins(u, I, K, n, o) { const t0 = tOf(u, n), t = o.back ? 1 - t0 : t0, q = M.clock, J = base(K, o.seat ? 'sitIdle' : 'idle'), s = sc(K); take(I, J); const z = o.seat ? TUNABLES.tableZ : TUNABLES.counterZ, at = o.seat ? seatP(K, M.seatAt, z) : [M.at[0] * s, M.at[1] * s, z], over = add(at, [0, 0, 0.045]);
    const a = seg(t, q.pocket), b = seg(t, q.out), c = seg(t, q.home), k = b * (1 - c); lean(I, (o.seat ? M.lean : bend(K, M.lean, [['R', over]])) * k); I.head.pitch += 8 * k + 4 * a * (1 - b); const hip = add(I.pelvis.p, [M.pocket[0] * s, M.pocket[1] * s, M.pocket[2] * s]);
    if (t < q.out[0]) ease(I, K, 'R', J, hip, a, M.el); else if (t < q.home[0]) reach(I, K, 'R', add(mix(hip, over, b), [0, 0, 0.05 * Math.sin(Math.PI * b)]), M.el); else ease(I, K, 'R', J, over, 1 - c, M.el);
    const held = t >= q.out[0] && t < q.open, lying = t >= q.open; face(I, 'open', 'flat', !o.back && t > q.open && t < 0.9 ? 'smile' : 'flat'); pin(I, t < q.out[0] ? 'pocket' : t < q.open ? 'hand' : 'let go', t0, { top: { z, coins: r4(at) } }); if (held) { const p = palmOf(I, K, I, 'R'); prop(I, 'coin', 'R', p, mat3.I()); touch(I, 'R', 'coin', p); } if (lying) prop(I, 'coins', null, at, mat3.I()); hand(I, n, ...CLIPS[n].ends); }
  POSE.coinsGive = (u, I, K) => coins(u, I, K, 'coinsGive', {}); POSE.coinsTake = (u, I, K) => coins(u, I, K, 'coinsTake', { back: true }); POSE.coinsSeated = (u, I, K) => coins(u, I, K, 'coinsSeated', { seat: true });

  // ---- 6. how a guest feels: no sign over the head, only the body ----
  const Mo = TUNABLES.mood, inOut = (t) => seg(t, [0, Mo.inOut[0]]) * (1 - seg(t, [Mo.inOut[1], 1])), onChest = (I, K, p) => L.fkp(chestW(I, K), [p[0] * K.k.x, p[1] * K.k.x, p[2] * K.k.a]);
  const keyed = (t, q) => { for (let i = 1; i < q.length; i++) if (t <= q[i][0]) return q[i - 1][1] + (q[i][1] - q[i - 1][1]) * seg(t, [q[i - 1][0], q[i][0]]); return q[q.length - 1][1]; };
  /* the toe up and down, the heel where it stands (rig 13's own foot sizes) */
  const toe = (I, K, s, deg) => { if (deg <= 0) return; const g = I.legs[s], h = K.D.ankle, r = 0.083 * (K.D.footK || 1), a = deg * Math.PI / 180, c = Math.cos(a), n = Math.sin(a), p = g.p; I.legs[s] = Object.assign({}, g, { p: [p[0], p[1] - r + r * c - h * n, p[2] - h + r * n + h * c], pitch: (g.pitch || 0) - deg }); };
  const done = (I, n, t, phase, surface) => { pin(I, phase, t, surface); if (CLIPS[n].ends) hand(I, n, ...CLIPS[n].ends); };
  POSE.waitSeated = (u, I, K) => { const Q = Mo.wait, a = keyed(u, Q.keys), k = Math.abs(a); take(I, base(K, 'sitIdle')); I.chest.yaw += Q.chest * a; I.neck.yaw += Q.neck * a; I.head.yaw += Q.head * a; I.head.pitch -= Q.up * k; if (k > 0.6) face(I, a < 0 ? 'left' : 'right', 'up', 'flat'); done(I, 'waitSeated', u, k > 0.6 ? 'look' : 'turn'); };
  POSE.impatientSeated = (u, I, K) => { const n = 'impatientSeated', Q = Mo.drum, t = tOf(u, n), J = base(K, 'sitIdle'), k = inOut(t); take(I, J); lean(I, Q.lean * k); I.head.roll += Q.roll * k; const b = c01((t - Mo.inOut[0]) / (Mo.inOut[1] - Mo.inOut[0])), up = k > 0.999 ? Math.abs(Math.sin(Math.PI * Q.beats * b)) : 0;
    const m = mouthOf(I, K), chin = add(m, [Q.chin[0], Q.chin[1], Q.chin[2]]), at = seatP(K, Q.palm, TUNABLES.tableZ + TUNABLES.palmUp + 0.015), w = add(at, [0, 0, Q.lift * up]); ease(I, K, 'L', J, chin, k, Q.elL); ease(I, K, 'R', J, w, k, Q.elR); toe(I, K, 'R', Q.toe * up); face(I, k > 0.5 ? 'half' : 'open', k > 0.5 ? 'knit' : 'flat', 'flat');
    done(I, n, t, k > 0.999 ? 'drum' : 'turn', { table: { z: TUNABLES.tableZ } }); if (k > 0.999) { touch(I, 'L', 'chin', chin); if (up < 0.1) touch(I, 'R', 'table', at); } };
  POSE.impatientStanding = (u, I, K) => { const n = 'impatientStanding', Q = Mo.tap, t = tOf(u, n), J = base(K, 'idle'), k = inOut(t); take(I, J); lean(I, -Q.back * k); const b = c01((t - Mo.inOut[0]) / (Mo.inOut[1] - Mo.inOut[0])), up = k > 0.999 ? Math.abs(Math.sin(Math.PI * Q.beats * b)) : 0, look = Math.sin(Math.PI * c01((b - 0.35) / 0.5)); I.head.yaw += Q.look * look * k; I.head.pitch += 5 * k * (1 - look);
    for (const s of ['L', 'R']) ease(I, K, s, J, onChest(I, K, Q[s]), k, Q.el); toe(I, K, 'R', Q.toe * up); face(I, 'open', k > 0.5 ? 'knit' : 'flat', 'flat'); done(I, n, t, k > 0.999 ? 'tap' : 'turn'); };
  POSE.happySeated = (u, I, K) => { const n = 'happySeated', Q = Mo.pat, t = tOf(u, n), J = base(K, 'sitIdle'), k = inOut(t); take(I, J); lean(I, -Q.back * k); I.head.pitch += 3 * k; const b = c01((t - Mo.inOut[0]) / (Mo.inOut[1] - Mo.inOut[0])), off = k > 0.999 ? Math.abs(Math.sin(Math.PI * Q.beats * b)) : 0;
    ease(I, K, 'R', J, onChest(I, K, add(Q.belly, [0, Q.out * off, 0])), k, Q.el); face(I, k > 0.6 ? 'half' : 'open', k > 0.5 ? 'up' : 'flat', k > 0.5 ? 'smile' : 'flat'); done(I, n, t, k > 0.999 ? 'pat' : 'turn'); if (k > 0.999 && off < 0.1) touch(I, 'R', 'belly', onChest(I, K, Q.belly)); };
  POSE.happyStanding = (u, I, K) => { const n = 'happyStanding', Q = Mo.wave, t = tOf(u, n), J = base(K, 'idle'), k = seg(t, [0, 0.24]) * (1 - seg(t, [0.76, 1])), b = c01((t - 0.24) / 0.52), sw = Math.sin(2 * Math.PI * Q.beats * b); take(I, J); I.head.pitch += Q.nod * Math.sin(Math.PI * b) * k; ease(I, K, 'R', J, onChest(I, K, add(Q.at, [Q.swing * sw, 0, 0])), k, Q.el); face(I, 'open', k > 0.5 ? 'up' : 'flat', k > 0.3 ? 'smile' : 'flat'); done(I, n, t, k > 0.99 ? 'wave' : 'turn'); };

  // ---- 7. a bowl on one hand, the big pot, the sink ----
  const O = TUNABLES.bowl, tall = (K) => K.D.shZ / 1.42, holdAt = (K) => [O.at[0] * sc(K), O.at[1] * sc(K), O.at[2] * tall(K)], I3 = () => mat3.I(), low = (p) => add(p, [0, 0, -O.up]);
  const baseAt = (K, n, u) => { const J = L.baseIntent(K.D); BASE[n](u, J, K); return full(J); }, whole = (I, J) => { for (const k of Object.keys(J)) I[k] = cp(J[k]); full(I); };
  const bowl = (I, hand, p, R, more) => prop(I, 'bowl', hand, p, R || I3(), more);
  function holding(I, K, base0, u) { const J = baseAt(K, base0, u), Z = baseAt(K, base0, 0); whole(I, J); const w = add(holdAt(K), [J.pelvis.p[0] - Z.pelvis.p[0], J.pelvis.p[1] - Z.pelvis.p[1], J.pelvis.p[2] - Z.pelvis.p[2]]); reach(I, K, 'L', w, O.el); return w; }
  for (const [n, b] of [['bowlIdle', 'idle'], ['bowlWalk', 'walk']]) POSE[n] = (u, I, K) => { const w = holding(I, K, b, u); face(I); pin(I, 'hold', u, null); bowl(I, 'L', add(w, [0, 0, O.up])); touch(I, 'L', 'bowl', w); };
  function both(u, I, K, n, back) { const t0 = tOf(u, n), t = sm(back ? 1 - t0 : t0), J0 = base(K, 'idle'), J1 = base(K, 'twoHandIdle'), w0 = holdAt(K); take(I, J0); for (const k of BONES) for (const a of AX) I[k][a] += (J1[k][a] - J0[k][a]) * t; I.pelvis.p = mix(J0.pelvis.p, J1.pelvis.p, t); if (t >= 1) { I.legs = cp(J1.legs); I.arms = cp(J1.arms); } else { const a = (s) => palmOf(J1, K, J1, s); reach(I, K, 'L', mix(w0, a('L'), t), mix(O.el, poleOf(J1, 'L'), t)); if (t <= 0) I.arms.R = cp(J0.arms.R); else reach(I, K, 'R', mix(palmOf(J0, K, J0, 'R'), a('R'), t), mix(poleOf(J0, 'R'), poleOf(J1, 'R'), t)); }
    const l = palmOf(I, K, I, 'L'), m = add(mul(add(l, palmOf(I, K, I, 'R')), 0.5), [0, 0, -H.under]); face(I); pin(I, 'pass', t0, null); bowl(I, t > 0.6 ? 'LR' : 'L', mix(add(l, [0, 0, O.up]), m, t), null, { free: 1 }); touch(I, 'L', 'bowl', l); hand(I, n, ...CLIPS[n].ends); }
  POSE.bowlBoth = (u, I, K) => both(u, I, K, 'bowlBoth'); POSE.bowlOne = (u, I, K) => both(u, I, K, 'bowlOne', true);
  POSE.eatStanding = (u, I, K) => { const n = 'eatStanding', Q = TUNABLES.stand, q = Q.clock, t = tOf(u, n) * (CLIPS[n].frames - 1) * CLIPS[n].ms / 1000, J = base(K, 'twoHandIdle'), J1 = base(K, 'idle'), k = seg(t, q.one) * (1 - seg(t, q.two)), s = sc(K); take(I, J);
    for (const b of BONES) for (const a of AX) I[b][a] += (J1[b][a] - J[b][a]) * k; I.pelvis.p = mix(J.pelvis.p, J1.pelvis.p, k);
    const last = q.bite + q.every * (q.bites - 1), cyc = Math.max(0, Math.min(q.bites - 1, Math.round((t - q.bite) / q.every))), now = q.bite + q.every * cyc, d = t - now, up = seg(d, [-0.44, -0.06]) * (1 - seg(d, [0.06, 0.42])), next = Math.max(0, Math.min(q.bites - 1, Math.ceil((t - q.bite) / q.every - 1e-6))), round = 2 * Math.PI * seg(t - q.bite - q.every * next, [-0.80, -0.44]), at = seg(t, q.out) * (1 - seg(t, q.away));
    I.neck.pitch += 3 * k * (1 - up); I.head.pitch += E.look * k * (1 - 0.8 * up) * (1 - seg(t, q.away)); const wL = [Q.at[0] * s, Q.at[1] * s, Q.at[2] * tall(K)];
    if (k > 0) reach(I, K, 'L', mix(palmOf(I, K, J, 'L'), wL, k), mix(poleOf(J, 'L'), O.el, k)); const l = palmOf(I, K, I, 'L'), m = add(mul(add(palmOf(J, K, J, 'L'), palmOf(J, K, J, 'R')), 0.5), [0, 0, -H.under]), b = mix(m, add(l, [0, 0, O.up]), k);
    const lowT = add(b, [E.scoop * Math.sin(round), E.scoop * (Math.cos(round) - 1), Q.deep]), tip = add(mix(lowT, add(mouthOf(I, K), E.mouthAt), up), [0, E.arc * Math.sin(Math.PI * up), 0]), R = frameY(mix(mix([0, 0.3, -1], nrm(E.dip), at), nrm(E.mouth), up)), hip = add(I.pelvis.p, [M.pocket[0] * s, M.pocket[1] * s, M.pocket[2] * s]), eat = grip(tip, R, [0, TUNABLES.spoon.bowl, 0]), el = mix(M.el, mix(E.elBowl, E.elMouth, up), at);
    const held = t >= q.pocket[1] + 0.02 && t < q.away[1], w = add(mix(hip, eat, at), [0.05 * Math.sin(Math.PI * at), 0, 0.05 * Math.sin(Math.PI * at)]); if (t < q.out[0]) ease(I, K, 'R', J, hip, seg(t, q.pocket), M.el); else if (t < q.home[0]) reach(I, K, 'R', w, el); else ease(I, K, 'R', J, hip, 1 - seg(t, q.home), M.el);
    const chew = d > 0.1 && d < 0.55 && Math.floor(t * 9 + 1e-6) % 2 < 1; face(I, 'open', 'flat', up > 0.8 && d <= 0 ? 'open' : chew ? 'grit' : t > last + 0.55 && t < 6 ? 'smile' : 'flat'); pin(I, k < 1 ? 'pass' : !held ? 'pocket' : up > 0.9 ? 'bite' : 'scoop', t / 6.27, null);
    const gone = (t - q.bite + 1e-6) / (last - q.bite); bowl(I, k < 0.4 ? 'LR' : 'L', b, null, gone >= 1 ? { free: 1, used: 1 } : { free: 1, fill: gone >= Q.half ? 0.5 : 1 }); touch(I, 'L', 'bowl', l); if (held) { const p = palmOf(I, K, I, 'R'); prop(I, 'tableSpoon', 'R', p, R, { full: t > now - 0.42 && t < now - 1e-6 ? 1 : 0 }); touch(I, 'R', 'spoon', p); } hand(I, n, ...CLIPS[n].ends); };
  /* the ladle: the cup goes from place to place, the handle slants as it must, and the palm is at its other end */
  const Q7 = TUNABLES.ladle, small = (K) => c01((Q7.small[0] - K.D.shZ) / (Q7.small[0] - Q7.small[1])), blend = (I, A, B, k) => { take(I, A); for (const b of BONES) for (const a of AX) I[b][a] += (B[b][a] - A[b][a]) * k; I.pelvis.p = mix(A.pelvis.p, B.pelvis.p, k); };
  const two = (I, K) => add(mul(add(palmOf(I, K, I, 'L'), palmOf(I, K, I, 'R')), 0.5), [0, 0, -H.under]);
  POSE.ladleBowl = (u, I, K) => { const n = 'ladleBowl', q = Q7.clock, t = tOf(u, n), J = base(K, 'twoHandIdle'), c = small(K), G7 = Q7.grown, L7 = Q7.little, v = {}; for (const k of Object.keys(G7)) v[k] = mix(G7[k], L7[k], c); for (const k of ['restDir', 'dipDir', 'highDir', 'overDir']) v[k] = nrm(v[k]); take(I, J);
    const dip = seg(t, q.dip), up = seg(t, q.up), ac = seg(t, q.across), hm = seg(t, q.home), tip = Q7.tip * seg(t, q.tip) * (1 - seg(t, q.back)), a = 2 * Math.PI * seg(t, q.stir), st = bell(t, q.stir), slide = seg(t, q.reach), gone = seg(t, [q.let, q.let + 0.1]);
    let cup = mix(v.rest, v.dip, dip), dir = mix(v.restDir, v.dipDir, dip); cup = add(cup, [Q7.stir * Math.sin(a) * st, Q7.stir * (Math.cos(a) - 1) * 0.5 * st, 0]); cup = mix(mix(cup, v.high, up), v.over, ac); dir = mix(mix(dir, v.highDir, up), v.overDir, ac); if (hm > 0) { cup = add(mix(v.over, v.rest, hm), [0, 0, 0.09 * Math.sin(Math.PI * hm)]); dir = mix(v.overDir, v.restDir, hm); } dir = nrm(dir);
    const palm = (p, d) => add(p, mul(d, -Q7.len)), R0 = frameY(dir), R = tip ? mat3.mul(R0, mat3.Ry(-tip)) : R0, w = palm(cup, dir), got = t >= q.reach[1] && t < q.let, k = seg(t, q.reach) * (1 - seg(t, q.down)), side = seg(t, q.bowlOut) * (1 - seg(t, q.bowlIn));
    lean(I, bend(K, Q7.lean, [['R', palm(v.dip, v.dipDir)], ['R', palm(v.rest, v.restDir)], ['R', palm(v.high, v.highDir)], ['R', palm(v.over, v.overDir)]]) * seg(t, [0, 0.16]) * (1 - seg(t, [0.82, 1]))); I.head.pitch += 11 * k;
    ease(I, K, 'L', J, v.bowl, side, O.el); ease(I, K, 'R', J, w, got ? 1 : k, Q7.el); const pL = palmOf(I, K, I, 'L'), b = side >= 1 ? add(pL, [0, 0, O.up]) : mix(mix(two(I, K), add(pL, [0, 0, O.up]), side), add(v.bowl, [0, 0, O.up]), side * side);
    face(I); pin(I, t < q.reach[1] ? 'reach' : t < q.stir[1] ? 'dip' : t < q.tip[0] ? 'lift' : t < q.back[0] ? 'pour' : t < q.let ? 'back' : 'hold', t, { pot: { rim: 1.12, middle: [0, 0.70] } }); bowl(I, side < 0.3 ? 'LR' : 'L', b, null, { free: 1, fill: t >= q.full ? 1 : 0 }); touch(I, 'L', 'bowl', pL);
    if (got) { const full = t >= q.stir[1] - 0.04 && t < q.full ? 1 : 0; prop(I, 'ladle', 'R', w, R, { full }); touch(I, 'R', 'ladle', w); } else { const m = t < q.let ? slide : 1 - gone, d = nrm(mix(nrm(Q7.art.dir), v.restDir, m)), p = mix(Q7.art.cup, v.rest, m); prop(I, 'ladle', null, palm(p, d), frameY(d), { full: 0 }); }
    if (t >= q.tip[0] + 0.03 && t < q.back[0] + 0.01) { const top = add(cup, [-0.03, 0, 0]); prop(I, 'soupStream', null, top, I3(), { len: +Math.max(0.03, top[2] - b[2] - 0.05).toFixed(4) }); } hand(I, n, ...CLIPS[n].ends); };
  /* the sink: the used bowl goes in, twice round with the cloth, out, a look, and it is left on the board at the right */
  const W7 = TUNABLES.wash, sink = { sink: { z: 0.9, front: 0.475 } };
  POSE.washBowl = (u, I, K) => { const n = 'washBowl', q = W7.clock, t = tOf(u, n), J = base(K, 'twoHandIdle'), J1 = base(K, 'idle'), dn = seg(t, q.down), gr = seg(t, q.grip), off = seg(t, q.off), li = seg(t, q.lift), ov = seg(t, q.over), hm = seg(t, q.home), ru = c01((t - q.rub[0]) / (q.rub[1] - q.rub[0])), a = 2 * Math.PI * W7.turns * sm(ru);
    const at = (p, s) => add(p, [G(s) * W7.side, -0.02, H.under]), spots = [['L', at(W7.bowl, 'L')], ['R', at(W7.bowl, 'R')], ['L', W7.rim], ['R', add(W7.cloth, [0, W7.r[1], 0])], ['R', W7.clothLies]];
    blend(I, J, J1, seg(t, [0.1, 0.6])); lean(I, bend(K, W7.lean, spots) * dn * (1 - 0.3 * bell(t, [0.66, 0.84])) * (1 - hm)); I.head.pitch += 11 * dn * (1 - hm); const go = ov * (1 - hm); lean(I, Math.max(0, bend(K, W7.lean, [['R', add(W7.rack, [W7.hold[0] - 0.09, W7.hold[1], W7.hold[2]])]]) - bend(K, W7.lean, spots)) * go); I.pelvis.p = add(I.pelvis.p, [W7.shift[0] * go, W7.shift[1] * go, 0]); I.chest.yaw -= W7.turn * go; I.head.yaw -= W7.turn * 0.6 * go; I.chest.yaw -= 2.5 * Math.sin(a) * (ru > 0 && ru < 1 ? 1 : 0);
    const b0 = add(mul(add(palmOf(J, K, J, 'L'), palmOf(J, K, J, 'R')), 0.5), [0, 0, -H.under]); let b = mix(b0, W7.bowl, dn); if (li > 0) b = mix(mix(W7.bowl, W7.lift, li), W7.rack, ov); if (li > 0 && ov <= 0) b = add(b, [0, 0, 0.018 * Math.sin(4 * Math.PI * li) * (1 - li)]);
    const rub = add(W7.cloth, [W7.r[0] * Math.sin(a), W7.r[1] * (Math.cos(a) - 1), 0]), pR = t < q.grip[0] ? null : gr < 0.5 ? mix(at(W7.bowl, 'R'), W7.clothLies, gr * 2) : gr < 1 ? mix(W7.clothLies, W7.cloth, gr * 2 - 1) : off < 1 ? mix(rub, W7.clothLies, off) : null;
    const pL = mix(mix(at(b, 'L'), W7.rim, gr), at(b, 'L'), li), from = W7.clothLies, late = seg(t, [q.off[1], q.lift[1]]);
    if (dn < 1) { ease(I, K, 'L', J, at(W7.bowl, 'L'), dn, W7.el); ease(I, K, 'R', J, at(W7.bowl, 'R'), dn, W7.el); b = two(I, K); } else if (t < q.home[0]) { if (t < q.over[0]) reach(I, K, 'L', pL, W7.el); else ease(I, K, 'L', J1, at(W7.lift, 'L'), 1 - seg(t, [q.over[0], 1]), W7.el); reach(I, K, 'R', pR || mix(from, add(b, mix([W7.side, -0.02, H.under], W7.hold, ov)), late), W7.el); } else { ease(I, K, 'L', J1, at(W7.lift, 'L'), 1 - seg(t, [q.over[0], 1]), W7.el); ease(I, K, 'R', J1, add(W7.rack, W7.hold), 1 - hm, W7.el); }
    face(I, 'open', 'flat', t > 0.72 && t < 0.95 ? 'smile' : 'flat'); pin(I, t < q.down[1] ? 'in' : t < q.rub[0] ? 'grip' : t < q.rub[1] ? 'rub' : t < q.over[0] ? 'lift' : t < q.leave ? 'over' : 'home', t, sink);
    const heldC = gr >= 0.5 && off < 1; bowl(I, t < q.leave && (dn < 1 || li > 0) ? (ov > 0 ? 'R' : 'LR') : null, b, null, { free: 1, used: t < q.grip[1] ? 1 : 0, suds: t >= q.grip[0] + 0.05 && li < 0.5 ? 1 : 0, wet: li >= 0.5 && t < q.leave ? 1 : 0 }); if (t >= q.down[1] - 0.06 && t < q.home[1]) prop(I, 'cloth', heldC ? 'R' : null, heldC ? pR : W7.clothLies, mat3.att(0, 0, 0)); if (t < q.over[0]) touch(I, 'L', 'bowl', palmOf(I, K, I, 'L')); hand(I, n, ...CLIPS[n].ends); };
  /* a clean bowl off the stack, from the same place at the sink: the right hand lifts it, the left comes to it. up: how high in the stack it stood */
  POSE.bowlTake = (u, I, K) => { const n = 'bowlTake', t = tOf(u, n), J = base(K, 'idle'), J1 = base(K, 'twoHandIdle'), k = seg(t, [0, 0.40]), c = seg(t, [0.48, 1]), foot = add(W7.rack, [0, 0, W7.stack]), w = add(foot, W7.hold), g = k * (1 - c); blend(I, J, J1, c); lean(I, bend(K, W7.lean, [['R', add(w, [-0.03, 0, 0])]]) * g); I.chest.yaw -= W7.twist * g; I.head.yaw -= W7.turn * 0.5 * g; I.head.pitch += 9 * g; I.pelvis.p = add(I.pelvis.p, [W7.shift[0] * g, W7.shift[1] * g, 0]);
    if (c <= 0) { ease(I, K, 'R', J, w, k, W7.el); I.arms.L = cp(J.arms.L); } else if (c >= 1) I.arms = cp(J1.arms); else { ease(I, K, 'R', J1, add(w, [0, 0, 0.10 * bell(t, [0.48, 1])]), 1 - c, W7.el); reach(I, K, 'L', mix(palmOf(I, K, J, 'L'), palmOf(J1, K, J1, 'L'), c), mix(poleOf(J, 'L'), poleOf(J1, 'L'), c)); }
    const pR = palmOf(I, K, I, 'R'), held = t >= 0.44, b = !held ? foot : mix(sub(pR, W7.hold), two(I, K), c * c); face(I); pin(I, held ? 'lift' : 'reach', t, sink); bowl(I, held ? (c > 0.8 ? 'LR' : 'R') : null, b, null, { free: 1 }); if (held) touch(I, 'R', 'bowl', pR); hand(I, n, ...CLIPS[n].ends); };
  /* a cup, one hand */
  const U7 = TUNABLES.cup;
  function cupGo(u, I, K, n, o) { const t0 = tOf(u, n), t = o.back ? 1 - t0 : t0, q = U7.clock, J = base(K, o.seat ? 'sitIdle' : 'idle'), z = TUNABLES.tableZ; take(I, J); const foot = o.seat ? seatP(K, U7.seatAt, z) : [U7.at[0], U7.at[1], z], w = add(foot, [U7.out, -0.01, U7.up]), k = seg(t, q.go) * (1 - seg(t, q.home)), on = t >= q.set;
    lean(I, (o.seat ? U7.lean : bend(K, U7.lean, [['R', w]])) * k); I.head.pitch += 9 * k; ease(I, K, 'R', J, w, t >= q.go[1] && t <= q.home[0] ? 1 : k, U7.el); const p = palmOf(I, K, I, 'R'), free = add(p, [-U7.out, 0.01, -U7.up]);
    face(I); pin(I, on ? 'home' : 'go', t0, o.seat ? tableAt(K) : { table: { z } }); prop(I, 'cup', on ? null : 'R', on ? foot : mix(free, foot, t >= q.go[1] ? 1 : 0), I3(), { free: 1 }); if (!on) touch(I, 'R', 'cup', p); hand(I, n, ...CLIPS[n].ends); }
  for (const [n, o] of [['cupSet', {}], ['cupTake', { back: 1 }], ['cupSetSeated', { seat: 1 }], ['cupTakeSeated', { seat: 1, back: 1 }]]) POSE[n] = (u, I, K) => cupGo(u, I, K, n, o);

  /* after the bones are solved: what is held rides the palm (a dish: the middle of both), and how far a hand missed its mark is written down */
  function post(So, P) { const T = P.tavern; if (!T) return; const palm = { L: P.handL, R: P.handR }, want = So.I.want || {}; T.miss_m = {}; for (const s of ['L', 'R']) if (want[s]) T.miss_m[s] = +len(sub(palm[s], want[s])).toFixed(4);
    for (const q of T.props) if (q.held && !q.free) { const p = q.hand === 'LR' ? add(mul(add(palm.L, palm.R), 0.5), [0, 0, -H.under]) : q.piece === 'bowl' ? add(palm.L, [0, 0, O.up]) : palm[q.hand]; q.offset_m = +len(sub(p, q.p)).toFixed(4); q.p = r4(p); } }
  const pins = (clip, k, build) => C.pinsOf(C.evalClip(clip, C.uOf(clip, k), C.buildOf(build)));
  C.CAFE = { VERSION: '1.0.0', of: 'characterIsoRig13 ' + C.revision + ', tavern clips ' + C.TAVERN.VERSION, CLIPS, clips: NAMES, TUNABLES, fits, pins };
})(typeof globalThis !== 'undefined' ? globalThis : this);

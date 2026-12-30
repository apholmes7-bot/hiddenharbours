/* RIG 13 ADD-ON: THE WORK AT THE DECK STATIONS OF A POT BOAT (globalThis.CharacterIso13.DECKWORK).

     deckBait        a herring out of the tub, into a bag, the bag into the row            deckMeasure     the measure laid along the back shell
     deckHaul        the warp guided off the hauler (a loop)                               deckThrowBack   the short one over the rail
     deckLand        the pot in from the rail onto its table                               deckBand        down on the table, a band on each claw
     deckPick        a hand into the pot, the lobster out                                  deckStow        down into the live crate
     deckStack1..4   a pot onto the deck, onto the first, the second, the third.  The third and the fourth go in over the pile: they begin BEHIND
                     metres behind the stand, up with the pot there, three short steps in, down.  The body moves on by pins.travel.forward

   ONE ANIMAL, HAND TO HAND.  Every clip but the haul begins and ends at idle f0 (the stack begins at carryCrateIdle f0), so any follows any, and a walk
   goes in between.  An animal that is carried from one to the next hangs in the RIGHT hand by its back: CLIPS[name].carries says what is in the hand on
   the first frame and on the last.
   A HAND NEVER MEETS NOTHING: what each palm is on, and every thing with its place, is in pins.life (contact, props), as in the .work add-on.  The game
   draws its own lobster, bag, tool and pot there.  EVENTS names the frame on which a thing changes hands or changes state.
   NOTHING IS THERE TWICE: SHOWS[name] is how the station is drawn meanwhile, [from frame, state, options of DeckStations.faces]: a tool that is in the
   hand is off the table, a pot that is let go stands on it.
   WHERE THE WORK IS: the places are deckStations.js's, taken from the worker's feet (AT).  A shorter or taller body bends as much as it needs.

   LOAD ORDER: after .work, before .poses. */
(function (root) {
  'use strict';
  const C = root.CharacterIso13;
  if (!C || !C.WORK) throw new Error('characterIsoRig13.deckWork.js: load characterIsoRig13.work.js first');
  if (C.posesLoaded && C.posesLoaded()) throw new Error('characterIsoRig13.deckWork.js: load this file before characterIsoRig13.poses.js');
  if (C.DECKWORK) return;
  const X = C.LIFE.lib, { step, clip, add, lerp, lerp3, clamp01, sm, G, SIDES, cp, base, mix, palm, toward, handOf, bend, shift, look, face, pin, prop, TAU, DEG } = X;
  const VERSION = '1.0.0', EVENTS = {}, NAMES = [], CARRIES = {}, KEYS = {}, SHOWS = {}, BEHIND = {};
  const FLAT = [1, 0, 0, 0, 1, 0, 0, 0, 1], yawR = (d) => { const c = Math.cos(d * DEG), s = Math.sin(d * DEG); return [c, s, 0, -s, c, 0, 0, 0, 1]; };
  const EL = (s) => [G(s) * 0.62, -0.8, -0.42], HI = (s) => [G(s) * 0.85, -0.35, -0.55];

  /* the stations from the worker's feet: +x to the right, +y ahead, z over the deck.  The same numbers as deckStations.js (the checks compare them) */
  const AT = {
    bait: { stand: [-0.04, -0.47], tub: [0.36, 0.45], fill: 0.66, board: [-0.24, 0.41], top: 0.84, row: [-0.42, 0.635], step: 0.145 },
    rail: { stand: [-0.54, -0.51], stand2: [0.10, -0.51], stand3: [-0.14, -0.51], drum: [0.008, 0.383, 0.85], coil: [1.20, 0.38], table: 0.72, pot: [0.34, 0.511], hung: [-0.372, 1.083, 0.84], block: [-0.372, 1.063, 1.60], pot2: [0.10, 0.511] },
    sort: { stand: [0, -0.48], top: 0.80, hook: [-0.42, 0.38, 0.80], far: 0.71 },
    band: { stand: [0, -0.47], top: 0.84, tray: [0, 0.593], tool: [0.27, 0.42], animal: [-0.05, 0.44] },
    keep: { stand: [0, -0.54], rim: 0.812, inside: 0.66, near: 0.26 },
    stack: { stand: [0, -0.62], pot: [0, 0.62], step: 0.44 },
  };
  /* where the palms are on a pot, from the middle of its foot: on the near lath, a shoulder's width apart */
  const POTGRIP = { x: 0.275, y: -0.285, z: 0.24 };
  const nods = (J) => { J.pins = {}; J.tool = null; return J; }, stand = (K, n) => { const J = nods(cp(base(K, n || 'idle', 0))), D = K.D, r = X.armLen(K) - 1e-4; for (const s of SIDES) { const A = J.arms[s]; if (!A.c) continue; const sh = [G(s) * D.shX, 0, D.shZ - D.chestZ], d = [0, 1, 2].map((i) => A.c[i] - sh[i]), l = Math.hypot(...d); if (l > r) A.c = add(sh, d.map((v) => v * r / l)); } return J; };

  /* A job is a list of moments: [frame, { L, R (a palm's point, or nothing: the hand is at rest), drop, lean, turn, look: [yaw, pitch], up (how high the hands
     swing over on the way here), pose (another rest than idle) }].  The body bends as little as brings the hands there. */
  function poseOf(K, m) { const J = stand(K, m.pose); if (m.turn) { J.chest.yaw = (J.chest.yaw || 0) + m.turn * 0.6; J.spine.yaw = (J.spine.yaw || 0) + m.turn * 0.4; J.head.yaw = (J.head.yaw || 0) - m.turn * 0.3; } if (m.side) shift(J, K, m.side); const tg = {}; for (const s of SIDES) if (m[s]) tg[s] = m[s]; const I = Object.keys(tg).length ? bend(K, J, tg, Object.assign({ drop: 0.10, back: 0.07, lean: 62 }, m.bend || {})) : J; if (m.look) look(I, m.look[0], m.look[1]); return nods(I); }
  function job(name, o, keysOf, draw) {
    NAMES.push(name); KEYS[name] = keysOf; EVENTS[name] = o.events || {}; CARRIES[name] = o.carries || { first: null, last: null }; SHOWS[name] = o.shows; BEHIND[name] = o.behind || 0;
    clip(name, { frames: o.frames, ms: o.ms, oneShot: !o.loop, group: 'deck', bodies: 'whoever works a pot boat', mount: o.mount, ends: o.ends || ['idle f0', 'idle f0'], contact: o.contact }, (t, u, I, K) => {
      const n = o.loop ? o.frames : o.frames - 1, f = (o.loop ? u : t) * n, M = KEYS[name](K); let i = 0; while (i < M.length - 2 && f >= M[i + 1][0]) i++;
      const a = M[i][1], b = M[i + 1][1], raw = clamp01((f - M[i][0]) / (M[i + 1][0] - M[i][0])), q = o.loop ? raw : sm(raw), Ja = poseOf(K, a), Jb = poseOf(K, b); mix(I, Ja, Jb, q, K); I.pins = {}; I.tool = null; delete I.want; if (o.walk) o.walk(I, f, K);
      for (const s of SIDES) { const pa = a[s], pb = b[s], el = (b.el || a.el || EL)(s), up = (b.up || 0) * Math.sin(Math.PI * q);
        if (pa && pb) palm(I, K, s, add(lerp3(pa, pb, q), [0, 0, up]), el);
        else if (pa || pb) { const k = pa ? 1 - q : q; toward(I, K, s, (pa ? Jb : Ja).arms[s], add(pa || pb, [0, 0, up]), k, el); } }
      if (q <= 0 && !a.L && !a.R) for (const s of SIDES) I.arms[s] = cp(Ja.arms[s]);
      face(I, 'open', o.brow && f > 1 && f < n - 1 ? o.brow : 'flat', o.mouth && o.mouth(f) || 'flat'); if (!o.loop && (f <= 0 || f >= n)) I.face = cp(stand(K, (f <= 0 ? a : b).pose).face);
      const hand = { L: handOf(I, K, 'L', I.arms.L), R: handOf(I, K, 'R', I.arms.R) }; const tr = I.pins.travel; pin(I, { phase: '', contact: { L: null, R: null } }); if (tr) I.pins.travel = tr; draw(f + 1e-6, I, K, hand, (what, s) => { I.pins.life.contact[s] = { what }; }, q); }); }
  const phase = (I, f, list) => { let p = list[0][1]; for (const [k, w] of list) if (f >= k) p = w; I.pins.life.phase = p; };
  const under = (h, d) => add(h, [0, 0, -(d == null ? 0.02 : d)]);
  /* the animal in the right hand, by its back: turn, the way its head points from the way the worker faces */
  const inHand = (I, h, turn, more) => Object.assign(prop(I, 'animal', 'R', under(h), yawR(turn || 0), true), { pose: 'held', turn: turn || 0 }, more || {});
  const laid = (I, p, turn, more) => Object.assign(prop(I, 'animal', null, p, yawR(turn || 0), false), { pose: 'out', turn: turn || 0 }, more || {});

  /* ================= bait ================= */
  const B = AT.bait, zB = B.top + 0.03;
  job('deckBait', { frames: 18, ms: 95, events: { herring: 4, bag: 6, filled: 11, set: 14 }, shows: [[0, 'worked', { bags: 1 }], [15, 'worked', { bags: 2 }]], contact: 'frame 4 the herring, 6 the bag, 14 the bag set in the row' }, () => { const tub = [B.tub[0] - 0.06, B.tub[1] - 0.08, B.fill + 0.03], work = [-0.12, 0.34, zB + 0.07], BAGS = [-0.36, 0.29, zB + 0.03]; return [
    [0, {}], [3, { R: add(tub, [0, 0, 0.12]), L: BAGS, look: [24, 14], turn: 10 }], [4, { R: tub, L: BAGS, look: [26, 16], turn: 12 }], [7, { R: add(work, [0.08, 0, 0.06]), L: add(work, [-0.08, 0, 0]), up: 0.10, look: [-6, 14] }],
    [8.5, { R: add(work, [-0.03, 0.01, 0.09]), L: add(work, [-0.08, 0, 0]), look: [-6, 16] }], [10, { R: add(work, [-0.04, 0.01, 0.02]), L: add(work, [-0.08, 0, -0.01]), look: [-6, 16] }], [11, { R: add(work, [0.04, 0, 0.07]), L: add(work, [-0.08, 0, 0]), look: [-6, 14] }], [14, { R: add(work, [0.10, -0.03, 0]), L: [B.row[0] + B.step + 0.04, B.row[1] - 0.08, zB + 0.05], up: 0.05, look: [-22, 12] }], [17, {}]]; },
    (f, I, K, h, on) => { phase(I, f, [[0, 'to the tub'], [4, 'a herring'], [7, 'into the bag'], [11, 'the bag to the row'], [15, 'done']]); if (f >= 4 && f < 11) { on('herring', 'R'); prop(I, 'herring', 'R', under(h.R, 0.03), yawR(70), true); } if (f >= 6 && f < 14.5) { on('bag', 'L'); Object.assign(prop(I, 'bag', 'L', under(h.L, 0.06), FLAT, true), { full: f >= 11 }); } });

  /* ================= haul: the left hand on the hauler's valve, the right guides the warp off the plates, down and aft; two pulls a loop ================= */
  const H = AT.rail; const pull = [[0, [0.12, 0.36, 0.97]], [1, [0.19, 0.31, 0.86]], [2, [0.30, 0.22, 0.72]], [3, [0.33, 0.20, 0.82]], [4, [0.24, 0.30, 0.97]]];
  job('deckHaul', { frames: 10, ms: 105, loop: true, mount: 'free', ends: null, shows: [[0, 'worked', { noWarp: true }]], contact: 'frames 0 to 2 and 5 to 7, the warp in the right hand' }, () => { const L = [-0.17, 0.33, 0.95], out = []; for (let c = 0; c < 2; c++) for (const [k, p] of pull) out.push([c * 5 + k, { L, R: p, side: k < 3 ? 0.25 * k : 0.2, turn: 3 * k, look: [4 + 3 * k, 8 + 2 * k], bend: { drop: 0.08, back: 0.05, lean: 40 } }]); out.push([10, Object.assign({}, out[0][1])]); return out; },
    (f, I, K, h, on) => { const c = (f % 5); phase(I, c, [[0, 'pulls it clear'], [3, 'back for more']]); on('valve', 'L'); const has = c < 2.6; if (has) on('warp', 'R'); const p = prop(I, 'warp', has ? 'R' : null, has ? h.R : [0.26, 0.24, 0.62], null, has); p.from = [H.drum[0] + 0.02, H.drum[1] - 0.10, H.drum[2] + 0.10]; p.to = [H.coil[0] - 0.14, H.coil[1] - 0.06, 0.06]; });

  /* ================= land: the pot from the davit over the rail and down on its table ================= */
  const palms = (c, x) => ({ L: add(c, [-(x || POTGRIP.x), POTGRIP.y, POTGRIP.z]), R: add(c, [x || POTGRIP.x, POTGRIP.y, POTGRIP.z]) });
  const hung = H.hung, round = [0.42, 1.10, 0.88], take = [0.34, 0.68, 0.80], over = [0.34, 0.62, 0.82], down = [H.pot[0], H.pot[1], H.table];
  /* it swings aft on the davit's line, still outside the rail, and round behind the davit's post to the hands; they set it down on the table */
  const landAt = (f) => f <= 7 ? (() => { const t = sm(clamp01((f - 1) / 6)); return lerp3(lerp3(hung, round, t), lerp3(round, take, t), t); })() : f <= 9 ? lerp3(take, over, sm((f - 7) / 2)) : f <= 12 ? lerp3(over, down, sm((f - 9) / 3)) : down;
  job('deckLand', { frames: 17, ms: 95, brow: 'knit', events: { take: 7, down: 12 }, shows: [[0, 'empty'], [14, 'full']], contact: 'frame 7 the pot, 12 the pot on its table' }, () => { const B2 = { drop: 0.10, back: -0.03, lean: 80 }; return [[0, {}], [7, Object.assign(palms(take, 0.22), { turn: 14, look: [8, 0], bend: B2 })], [9, Object.assign(palms(over, 0.22), { turn: 18, look: [10, 4], bend: B2 })], [12, Object.assign(palms(down, 0.22), { turn: 22, look: [12, 0], bend: B2 })], [13, Object.assign(palms(down, 0.22), { turn: 22, look: [12, 0], bend: B2 })], [16, {}]]; },
    (f, I, K, h, on) => { phase(I, f, [[0, 'reaches for it'], [7, 'over the rail'], [9, 'down on the table'], [13, 'lets go']]); const has = f >= 7 && f < 13.5; if (has) { on('pot', 'L'); on('pot', 'R'); } const c = landAt(f); if (f < 14) prop(I, 'pot', has ? 'both' : null, c, FLAT, has); if (f < 12.5) { const y = prop(I, 'hoist', null, add(c, [0, 0, 0.50]), null, false); y.to = H.block; } });

  /* ================= pick: the left hand steadies the pot, the right goes in under the laths ================= */
  const PP = [H.pot2[0], H.pot2[1], H.table];
  job('deckPick', { frames: 17, ms: 95, events: { take: 8 }, shows: [[0, 'full']], carries: { first: null, last: 'animal' }, contact: 'frame 8 the animal, in the right hand to the end' }, () => { const L = [-0.17, 0.30, 1.04], door = [0.17, 0.27, 1.02], inn = [0.17, 0.42, 0.95]; return [[0, {}], [3, { L, R: door, look: [6, 12] }], [5.5, { L, R: add(inn, [0, 0, 0.03]), look: [8, 16], turn: -6 }], [8, { L, R: inn, look: [8, 16], turn: -8 }], [11, { L: add(L, [0, -0.01, 0]), R: [0.20, 0.27, 1.34], look: [12, 2] }], [13.5, { R: [0.20, 0.27, 1.36], look: [14, 2] }], [14.5, { R: [0.24, 0.02, 1.15], look: [12, 4] }], [16, {}]]; },
    (f, I, K, h, on) => { phase(I, f, [[0, 'to the pot'], [3, 'the door'], [5.5, 'a hand in'], [8, 'out with it'], [12, 'a look at it']]); if (f >= 3 && f < 12) on('pot', 'L'); if (f >= 8) { on('animal', 'R'); inHand(I, h.R, 0, { inside: f < 9.5 }); } });

  /* ================= measure: the animal up, the brass along its back from the eye to the shell's end ================= */
  const M0 = AT.sort;
  job('deckMeasure', { frames: 19, ms: 100, events: { gauge: 4, read: 9, back: 14 }, shows: [[0, 'empty'], [4, 'empty', { noGauge: true }], [15, 'empty']], carries: { first: 'animal', last: 'animal' }, contact: 'frame 4 the measure off its hook, 7 to 11 on the shell, 14 back on the hook' }, () => { const hook = [M0.hook[0] + 0.03, M0.hook[1] - 0.02, M0.hook[2] + 0.06], R = [0.12, 0.30, 1.04]; return [[0, {}], [4, { L: hook, R, look: [-12, 10] }], [7, { L: [0.00, 0.31, 1.10], R, up: 0.03, look: [4, 14] }], [9, { L: [0.03, 0.34, 1.09], R, look: [4, 16] }], [11, { L: [0.02, 0.32, 1.10], R, look: [4, 14] }], [14, { L: hook, R: add(R, [0.02, 0, 0.02]), up: 0.03, look: [-8, 6] }], [18, {}]]; },
    (f, I, K, h, on) => { phase(I, f, [[0, 'takes the measure'], [7, 'from the eye to the end of the shell'], [11, 'hangs it up'], [15, 'done']]); on('animal', 'R'); inHand(I, h.R, f >= 2.5 && f < 16 ? -45 : 0); if (f >= 4 && f < 14.5) { on('gauge', 'L'); /* held by its head end, so that it lies along the back: one jaw at the eye, one at the shell's end */ prop(I, 'gauge', 'L', add(under(h.L, 0.01), [0.045, -0.065, 0]), yawR(45), true); } });

  /* ================= throw back: low and easy, over the far edge of the table and the rail ================= */
  const GO = 6, FROM = [0.14, 0.50, 1.10];
  const flight = (f) => { const t = (f - GO) * 0.085, v = 1.9, w = 1.1; return [FROM[0] - 0.05 * t, FROM[1] + v * t, FROM[2] - 0.02 + w * t - 4.905 * t * t]; };
  job('deckThrowBack', { frames: 14, ms: 85, events: { release: GO, water: 13 }, shows: [[0, 'empty']], carries: { first: 'animal', last: null }, contact: 'the animal leaves the hand on frame 6' }, () => [[0, {}], [3, { R: [0.38, 0.06, 0.74], turn: 26, side: 0.4, look: [-6, 6], bend: { drop: 0.10, back: 0.02, lean: 50 } }], [GO, { R: FROM, turn: -14, side: -0.2, look: [0, 4], bend: { drop: 0.04, back: -0.02, lean: 50 } }], [8, { R: [0.12, 0.46, 1.24], turn: -18, look: [0, 6], bend: { drop: 0.03, back: -0.02, lean: 40 } }], [13, {}]],
    (f, I, K, h, on) => { phase(I, f, [[0, 'back'], [3, 'and over'], [GO, 'gone'], [9, 'watches it']]); if (f < GO + 0.01) { on('animal', 'R'); inHand(I, h.R, 0); } else { const p = flight(f); if (p[2] > -0.40) Object.assign(prop(I, 'animal', null, p, FLAT, false), { pose: 'held', turn: 0, flies: true }); } });

  /* ================= band: down on the table under the left hand; the tool, a band, a claw; the other claw ================= */
  const D0 = AT.band;
  job('deckBand', { frames: 26, ms: 95, brow: 'knit', events: { down: 3, tool: 7, band1: 12, band2: 17, toolDown: 20, up: 22 }, shows: [[0, 'empty'], [7, 'empty', { noTool: true }], [20, 'empty']], carries: { first: 'animal', last: 'animal' }, contact: 'frame 3 the animal on the table, 12 the first claw banded, 17 the second, 22 up again' }, () => { const z = D0.top, back = [D0.animal[0], D0.animal[1] - 0.05, z + 0.075], L = add(back, [-0.02, -0.03, 0.01]), tool = [D0.tool[0], D0.tool[1] - 0.05, z + 0.05], bands = (x) => [x, D0.tray[1] - 0.06, z + 0.10], c1 = [D0.animal[0] + 0.12, D0.animal[1] + 0.05, z + 0.09], c2 = [D0.animal[0] + 0.00, D0.animal[1] + 0.05, z + 0.10]; return [
    [0, {}], [3, { R: back, look: [-4, 14], up: 0.06 }], [5, { R: back, L, look: [-4, 16] }], [7, { R: tool, L, up: 0.05, look: [10, 14] }], [9, { R: bands(0.08), L, up: 0.05, look: [2, 12] }], [11, { R: c1, L, up: 0.03, look: [0, 16] }], [12, { R: add(c1, [0, -0.01, -0.015]), L, look: [0, 17] }], [14, { R: bands(0.02), L, up: 0.04, look: [0, 12] }], [16, { R: c2, L, up: 0.03, look: [-4, 16] }], [17, { R: add(c2, [0, -0.01, -0.015]), L, look: [-4, 17] }], [20, { R: tool, L, up: 0.05, look: [10, 14] }], [22, { R: back, L: add(L, [-0.10, -0.04, 0.03]), up: 0.04, look: [-4, 14] }], [25, {}]]; },
    (f, I, K, h, on) => { phase(I, f, [[0, 'down on the table'], [5, 'takes the tool'], [8, 'a band'], [11, 'the first claw'], [13, 'a band'], [16, 'the second claw'], [18, 'tool down'], [21, 'up again']]); const bands = f >= 17 ? 2 : f >= 12 ? 1 : 0; if (f < 3 || f >= 22) { on('animal', 'R'); inHand(I, h.R, 0, { bands }); } else { laid(I, [D0.animal[0], D0.animal[1], D0.top], 0, { bands }); if (f < 5) on('animal', 'R'); if (f >= 4.5 && f < 21) on('animal', 'L'); } if (f >= 7 && f < 20) { on('tool', 'R'); Object.assign(prop(I, 'tool', 'R', under(h.R, 0.03), yawR(-20), true), { band: (f >= 9 && f < 12) || (f >= 14 && f < 17) }); } });

  /* ================= stow: over the rim and down, never dropped ================= */
  const K0 = AT.keep;
  job('deckStow', { frames: 15, ms: 95, events: { release: 8 }, shows: [[0, 'worked', { count: 4 }], [9, 'worked', { count: 5 }]], carries: { first: 'animal', last: null }, contact: 'the animal leaves the hand on frame 8, on the others' }, () => { const L = [-0.20, K0.near + 0.02, K0.rim + 0.02]; return [[0, {}], [4, { R: [0.10, 0.42, K0.rim + 0.20], L, look: [6, 12] }], [7, { R: [0.08, 0.46, K0.inside + 0.08], L, look: [4, 18] }], [8, { R: [0.08, 0.46, K0.inside + 0.08], L, look: [4, 18] }], [11, { R: [0.12, 0.36, K0.rim + 0.14], L, look: [4, 12] }], [14, {}]]; },
    (f, I, K, h, on) => { phase(I, f, [[0, 'over the rim'], [4, 'down with it'], [8, 'lets go'], [11, 'up']]); if (f >= 3 && f < 11.5) on('crate', 'L'); if (f < 8.01) { on('animal', 'R'); inHand(I, h.R, 0, { bands: 2 }); } });

  /* ================= stack: a pot out of the arms onto the pile.  n: which pot of the pile it is, 1 the one on the deck.
     The arms hold a pot where the pile would be, so one that has to go higher than it is carried is lifted a pot's depth away and walked in over the pile */
  const S0 = AT.stack, NEAR = 0.72, STEPS = [['R', 4, 7, 0, 0.40], ['L', 6.5, 10, 0, NEAR], ['R', 9.5, 12.5, 0.40, NEAR]], GOES = [[0, 0], [4, 0], [7, 0.22], [10, 0.54], [12.5, NEAR], [99, NEAR]];
  const forward = (f) => { let i = 0; while (f > GOES[i + 1][0]) i++; const [a, p] = GOES[i], [b, q] = GOES[i + 1]; return p + (q - p) * clamp01((f - a) / (b - a)); };
  /* the feet: from the stance of carrying to the stance of rest, three steps on; then the hips over whichever foot stays */
  function walkIn(I, f, K) { const J0 = base(K, 'carryCrateIdle', 0).legs, J1 = base(K, 'idle', 0).legs, go = forward(f), at = (s, y) => { const k = y / NEAR, L = cp(y ? J1[s] : J0[s]); L.p = [lerp(J0[s].p[0], J1[s].p[0], k), lerp(J0[s].p[1], J1[s].p[1], k) + y - go, L.p[2]]; return L; }; let up = null;
    for (const s of SIDES) { const mine = STEPS.filter((q) => q[0] === s); let L = at(s, 0); for (const [, a, b, from, to] of mine) if (f >= b) L = at(s, to); else if (f > a) { L = step(at(s, from), at(s, to), (f - a) / (b - a), K, { lift: 0.05, pitch: 12 }); up = s; } I.legs[s] = L; }
    I.plant = { L: up !== 'L', R: up !== 'R' }; if (f > 4 && f < 12.5) { const b = Math.sin(Math.PI * clamp01((f - 4) / 8.5)); I.pelvis.p[2] -= 0.015 * b * K.k.l; if (up) { const o = up === 'L' ? 'R' : 'L'; I.pelvis.p[0] += (I.legs[o].p[0] - I.pelvis.p[0]) * 0.22 * b; } } I.pins.travel = { forward: +go.toFixed(4) }; }
  for (const n of [1, 2, 3, 4]) { const foot = [S0.pot[0], S0.pot[1], (n - 1) * S0.step], hi = Math.max(0.62, foot[2] + 0.14), far = n > 2, over = far ? 13 : 4, on1 = over + 3;
    const held = (K) => { const J = stand(K, 'carryCrateIdle'), a = handOf(J, K, 'L', J.arms.L), b = handOf(J, K, 'R', J.arms.R), m = lerp3(a, b, 0.5); return add(m, [0, -POTGRIP.y, -POTGRIP.z]); };
    /* the pot, from the feet */
    const path = (f, K) => { const c = held(K), o = [0, S0.pot[1] - 0.02, hi]; return f <= 0 ? c : f <= 4 ? lerp3(c, o, sm(f / 4)) : f <= over ? o : f <= on1 ? lerp3(o, foot, sm((f - over) / 3)) : foot; };
    job('deckStack' + n, { frames: far ? 22 : 13, ms: 95, mount: 'load', brow: n === 1 || n === 4 ? 'knit' : null, ends: ['carryCrateIdle f0', 'idle f0'], events: { down: on1 }, shows: [[0, 'empty', { tiers: n - 1 }], [on1 + 2, 'empty', { tiers: n }]], behind: far ? NEAR : 0, walk: far ? walkIn : null, carries: { first: 'pot', last: null }, contact: 'the pot is down on frame ' + on1 }, (K) => { const at = (f) => palms(path(f, K)), b = n === 1 ? { drop: 0.42, back: 0.14, lean: 84 } : { drop: 0.12, back: 0.05, lean: 60 }, el = n === 4 ? HI : EL, high = Object.assign(at(4), { bend: b, el }); return [[0, { pose: 'carryCrateIdle' }], [4, high], ...(far ? [[over, Object.assign(at(over), { bend: b, el })]] : []), [on1, Object.assign(at(on1), { bend: b, el, look: n === 4 ? [0, -10] : [0, 6] })], [on1 + 1, Object.assign(at(on1), { bend: b, el })], [on1 + 5, {}]]; },
      (f, I, K, h, on) => { phase(I, f, far ? [[0, 'up with it'], [4, 'in over the pile'], [over, 'down'], [on1, 'home'], [on1 + 1, 'lets go']] : [[0, 'up with it'], [4, 'down'], [on1, 'home'], [on1 + 1, 'lets go']]); const has = f < on1 + 1.01; if (has) { on('pot', 'L'); on('pot', 'R'); } const m = lerp3(h.L, h.R, 0.5); if (f < on1 + 2) prop(I, 'pot', has ? 'both' : null, f < 4 ? add(m, [0, -POTGRIP.y, -POTGRIP.z]) : path(f, K), FLAT, has).wet = false; }); }

  /* KEYS[name](K): the moments of a clip, with the point each palm is meant to be on: what a check measures the hands against */
  C.DECKWORK = { VERSION, NAMES, EVENTS, CARRIES, KEYS, SHOWS, BEHIND, AT, POTGRIP, FLIGHT: { release: GO, from: FROM, at: flight } };
})(typeof globalThis !== 'undefined' ? globalThis : window);
